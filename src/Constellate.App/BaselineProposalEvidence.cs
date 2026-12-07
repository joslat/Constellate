using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

internal static class BaselineProposalEvidence
{
    internal static void RequireUntouched(IReadOnlyList<RecordedEvent> records, string session)
    {
        if (records.Any(record => record.Event.Session == session &&
            (record.Event.Kind is SceneKind.ToolCalled or SceneKind.ToolReturned or SceneKind.InputNeeded or SceneKind.InputAnswered or SceneKind.FileWritten or
                SceneKind.TurnStarted or SceneKind.TurnEnded or SceneKind.InterimWordsObserved or SceneKind.SessionEnded ||
                record.Event.Payload.TryGetProperty("Native", out var native) && Text(native, "kind") is "user.message" or "assistant.message")))
            throw new InvalidDataException("The original coding context has prior activity.");
    }

    internal static void RequireHostReads(EvidenceReadSnapshot before, EvidenceReadSnapshot after,
        string workspace, string session, string check, string artifact)
    {
        if (!before.Available || before.Overflowed || !after.Available || after.Overflowed || after.Items.Count < before.Items.Count ||
            !after.Items.Take(before.Items.Count).SequenceEqual(before.Items))
            throw new InvalidDataException("Host response observation coverage is unavailable.");
        var reads = after.Items.Skip(before.Items.Count).Where(item => item.Session == session).ToArray();
        if (reads.Length == 0 || reads.Any(item => item.Workspace != workspace || item.RequestedCheckId != check ||
            item.ReturnedCheckId != check || item.ArtifactId != artifact || item.Passed != false || !item.ResponseBuilt))
            throw new InvalidDataException("Exact scoped host evidence response was not confirmed.");
    }

    internal static RecordedEvent RequireCandidate(IReadOnlyList<RecordedEvent> before, IReadOnlyList<RecordedEvent> after,
        string workspace, string session, string head, string check, HarnessId harness = HarnessId.Copilot, ClaudeCodingFacts? cli = null)
    {
        if (after.Count < before.Count || !after.Take(before.Count).Zip(before).All(pair =>
            pair.First.Receipt == pair.Second.Receipt && pair.First.Metadata.Projection == pair.Second.Metadata.Projection &&
            SceneEventJson.Serialize(pair.First.Event) == SceneEventJson.Serialize(pair.Second.Event)))
            throw new InvalidDataException("The canonical baseline prefix changed.");
        var added = after.Skip(before.Count).ToArray();
        if (added.Any(record => record.Event.Workspace != workspace || record.Event.Session != session || record.Event.Harness != harness ||
            record.Receipt.Workspace != workspace || record.Receipt.SourceId != record.Event.SourceId || record.Receipt.Seq != record.Event.Seq ||
            record.Receipt.Seq <= 0 || string.IsNullOrWhiteSpace(record.Receipt.Id) ||
            record.Event.How != Observed.Observed || record.Metadata.Projection !=
                (SceneEventValidation.ValidatePayload(record.Event) ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly) ||
            record.Event.Kind is SceneKind.FileWritten or SceneKind.CheckRecorded or SceneKind.InputAnswered ||
            record.Event.Payload.TryGetProperty("Interaction", out _)))
            throw new InvalidDataException("Proposal observations escaped their original scope.");
        var candidate = added.Where(record => record.Event.Kind == SceneKind.InputNeeded).Single();
        var close = added.Where(record => record.Event.Kind == SceneKind.SessionEnded).Single();
        if (Text(close.Event.Payload, "origin") != (harness == HarnessId.ClaudeCode ? "owned-cli-exit" : "owned-delete-ack") || close.Event.Seq <= candidate.Event.Seq)
            throw new InvalidDataException("The original owned Proposer close was not recorded after its proposal.");
        var payload = candidate.Event.Payload; var revision = payload.GetProperty("Revision");
        var id = Text(revision, "id"); var text = Text(revision, "text");
        if (Text(payload.GetProperty("Decision"), "key") != "import.checkpoint" || Text(payload, "PROPOSED_BY") != session ||
            Text(revision, "state") != "proposed" || Text(revision, "basis") != "agent-inferred" ||
            string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(text) || text.Length > ContractLimits.MaxRevisionTextLength ||
            before.Any(record => record.Event.Payload.TryGetProperty("Revision", out var old) && Text(old, "id") == id) ||
            !payload.TryGetProperty("SUPPORTED_BY", out var support) || support.ValueKind != JsonValueKind.Array ||
            support.GetArrayLength() != 1 || support[0].GetString() != check)
            throw new InvalidDataException("The exact supported pending candidate was not confirmed.");
        var packets = added.Where(record => record.Event.Kind == SceneKind.ToolReturned && Text(record.Event.Payload, "tool") == "read_decision").ToArray();
        if (packets.Length == 0 || packets.Any(record => Text(record.Event.Payload, "key") != "import.checkpoint" ||
            Text(record.Event.Payload.GetProperty("Revision"), "id") != head || record.Event.Seq >= candidate.Event.Seq))
            throw new InvalidDataException("The unchanged importer head was not issued before proposal.");
        if (harness == HarnessId.ClaudeCode)
        {
            ClaudeWorkflowEvidence.RequireProposer(added, candidate.Event.Seq, cli);
            return candidate;
        }
        var calls = new List<string>();
        foreach (var record in added.Where(record => record.Event.Kind == SceneKind.ToolCalled))
        {
            if (!record.Event.Payload.TryGetProperty("Native", out var native) || Text(native, "kind") != "tool.execution_start")
                throw new InvalidDataException("Native call identity was not reported.");
            var server = Text(native, "mcpServerName"); var raw = Text(native, "mcpToolName"); var name = Text(native, "toolName");
            if (string.IsNullOrWhiteSpace(name) || Text(native, "agentId") is not null || Text(native, "parentToolCallId") is not null)
                throw new InvalidDataException("A root tool start identity was not confirmed.");
            if (server is null && raw is null && name == "read_source") { calls.Add(name); continue; }
            if (server != "constellate-private-mind" || raw is not ("read_decision" or "read_evidence" or "propose_revision"))
                throw new InvalidDataException("An unapproved or ambiguous call was observed.");
            calls.Add(raw);
        }
        var proposal = calls.IndexOf("propose_revision");
        if (calls.Count(name => name == "propose_revision") != 1 || proposal != calls.Count - 1 ||
            new[] { "read_decision", "read_evidence", "read_source" }.Any(name => calls.IndexOf(name) < 0 || calls.IndexOf(name) >= proposal))
            throw new InvalidDataException("The required permitted read starts before proposal were not observed.");
        return candidate;
    }

    internal static void RequireProjection(IReadOnlyList<RecordedEvent> records, string workspace, RecordedEvent candidate)
    {
        var scene = ReplayDocument.Connected(workspace, records.ToArray()).At(records[^1].Event.Seq);
        var revision = candidate.Event.Payload.GetProperty("Revision");
        var pending = scene.PendingProposals.Single();
        if (pending.Id != Text(revision, "id") || pending.Key != "import.checkpoint" || pending.State != "proposed" ||
            pending.Basis != "agent-inferred" || pending.Text != Text(revision, "text") || pending.Proposer != candidate.Event.Session ||
            pending.Evidence != candidate.Event.Payload.GetProperty("SUPPORTED_BY")[0].GetString())
            throw new InvalidDataException("Pure proposal presentation differs from the canonical candidate.");
    }

    private static string? Text(JsonElement value, string name) => value.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() : null;
}
