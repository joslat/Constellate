using System.Text.Json;
using Constellate.Checks;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

internal sealed record FixedSourceApproval(RecordedEvent Capture, RecordedEvent Approval, string Revision, string Words, string Previous)
{
    public override string ToString() => "One private observed composer approval";
}

internal static class FixedSourceEvidence
{
    internal static void RequirePrefix(IReadOnlyList<RecordedEvent> prefix, IReadOnlyList<RecordedEvent> records)
    {
        if (records.Count < prefix.Count || !records.Take(prefix.Count).Zip(prefix).All(pair =>
            pair.First.Receipt == pair.Second.Receipt && pair.First.Metadata.Projection == pair.Second.Metadata.Projection &&
            pair.First.Metadata.Late == pair.Second.Metadata.Late && SceneEventJson.Serialize(pair.First.Event) == SceneEventJson.Serialize(pair.Second.Event)))
            throw new InvalidDataException("The previously confirmed canonical prefix changed.");
    }

    internal static FixedSourceApproval RequireApproval(IReadOnlyList<RecordedEvent> accepted, RecordedEvent candidate,
        IReadOnlyList<RecordedEvent> records, string workspace, string? fixer = null, HarnessId harness = HarnessId.Copilot)
    {
        RequirePrefix(accepted, records);
        var added = records.Skip(accepted.Count).ToArray();
        if (added.Any(record => !(fixer is not null && record.Event.Session == fixer) &&
            !(record.Event.Session is null && record.Event.Kind == SceneKind.TurnEnded && record.Event.Payload.TryGetProperty("Interaction", out _)) &&
            !(record.Event.Kind == SceneKind.InputAnswered && record.Event.Payload.TryGetProperty("Decision", out _))))
            throw new InvalidDataException("A closed original context acquired activity after the retained proposal.");
        if (added.Any(record => record.Event.Kind == SceneKind.InputNeeded)) throw new InvalidDataException("Another proposal changed the approved scope.");
        var id = Text(candidate.Event.Payload.GetProperty("Revision"), "id");
        var approvals = added.Where(record => record.Event.Kind == SceneKind.InputAnswered && record.Event.Payload.TryGetProperty("Decision", out _)).ToArray();
        if (approvals.Length != 1) throw new InvalidDataException("One exact canonical composer approval is required.");
        var approval = approvals[0]; var item = approval.Event; var payload = item.Payload; var revision = payload.GetProperty("Revision");
        var mappedCandidate = payload.TryGetProperty("Candidate", out var reference) ? Text(reference, "id") : Text(revision, "id");
        var interaction = payload.GetProperty("Interaction"); var words = Text(interaction, "text"); var approved = Text(revision, "id");
        if (mappedCandidate != id || Text(payload.GetProperty("Decision"), "key") != "import.checkpoint" ||
            item.Session != candidate.Event.Session || item.Harness != harness || item.Workspace != workspace ||
            Text(interaction, "author") != "you" || string.IsNullOrWhiteSpace(words) || words.Length > ContractLimits.MaxRevisionTextLength ||
            Text(revision, "text") != words || Text(revision, "basis") != "user-stated" || Text(revision, "state") != "approved" ||
            string.IsNullOrWhiteSpace(approved) || item.Seq <= candidate.Event.Seq)
            throw new InvalidDataException("Approval does not map the retained candidate to the exact user words.");
        BaselineSourceVersions.RequireReceipt(item with { Seq = 0 }, approval);
        var captures = added.Where(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session is null &&
            record.Event.Payload.TryGetProperty("Interaction", out var capture) && Text(capture, "id") == Text(interaction, "id")).ToArray();
        if (captures.Length != 1) throw new InvalidDataException("The actual composer capture was not confirmed.");
        var captured = captures[0]; var capturedWords = captured.Event.Payload.GetProperty("Interaction");
        BaselineSourceVersions.RequireReceipt(captured.Event with { Seq = 0 }, captured);
        if (captured.Event.Workspace != workspace || captured.Event.Harness != harness || captured.Event.Seq >= item.Seq ||
            Text(capturedWords, "author") != "you" || Text(capturedWords, "text") != words ||
            capturedWords.GetProperty("at").GetDateTimeOffset() != interaction.GetProperty("at").GetDateTimeOffset())
            throw new InvalidDataException("Approval differs from its composer-origin capture.");
        var originalScene = Scene(accepted, workspace); var scene = Scene(records, workspace);
        var previous = originalScene.Heads["import.checkpoint"];
        if (scene.Heads.Count != 2 || scene.Heads.GetValueOrDefault("import.checkpoint") != approved ||
            scene.Heads.GetValueOrDefault("summary.format") != originalScene.Heads["summary.format"] ||
            !scene.Rules.TryGetValue(approved, out var head) || head.Text != words || head.State != "approved" || head.Basis != "user-stated" ||
            head.WordsId != Text(interaction, "id") || head.Supersedes != previous || head.Proposer != candidate.Event.Session ||
            head.Evidence != originalScene.Rules[id!].Evidence || !scene.ResolvedCandidates.Contains(id!))
            throw new InvalidDataException("Pure approval mapping differs from the confirmed canonical head.");
        return new(captured, approval, approved, words, previous);
    }

    internal static void RequireHeads(IReadOnlyList<DecisionSummary> heads, FixedSourceApproval approval,
        IReadOnlyList<RecordedEvent> accepted, string workspace)
    {
        var expectedControl = Scene(accepted, workspace).Rules.Values.Single(rule => rule.Id == Scene(accepted, workspace).Heads["summary.format"]);
        var current = heads.Single(head => head.Key == "import.checkpoint").Head;
        var control = heads.Single(head => head.Key == "summary.format").Head;
        if (heads.Count != 2 || !current.IsHead || current.Id != approval.Revision || current.Text != approval.Words ||
            current.Basis != "user-stated" || current.State != "approved" || current.At != approval.Approval.Event.At ||
            !control.IsHead || control.Id != expectedControl.Id || control.Text != expectedControl.Text ||
            control.Basis != expectedControl.Basis || control.State != expectedControl.State || control.At != expectedControl.At)
            throw new InvalidDataException("The approved or control head changed.");
    }

    internal static void RequireWrites(IReadOnlyList<RecordedEvent> before, IReadOnlyList<RecordedEvent> after, string workspace,
        string session, FixedSourceApproval approval, IReadOnlyList<BaselineSourceVersion> versions, string originalImporter,
        HarnessId harness = HarnessId.Copilot, ClaudeCodingFacts? cli = null)
    {
        RequirePrefix(before, after);
        var added = after.Skip(before.Count).ToArray();
        if (added.Any(record => record.Event.Session != session || record.Event.Workspace != workspace || record.Event.Harness != harness ||
            record.Event.How != Observed.Observed || record.Event.Kind is SceneKind.InputNeeded or SceneKind.InputAnswered or SceneKind.CheckRecorded ||
            record.Event.Payload.TryGetProperty("Interaction", out _) || record.Metadata.Projection !=
                (SceneEventValidation.ValidatePayload(record.Event) ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly) ||
            record.Receipt.Workspace != workspace || record.Receipt.SourceId != record.Event.SourceId || record.Receipt.Seq != record.Event.Seq))
            throw new InvalidDataException("Fixer observations escaped the original approved scope.");
        var files = versions.Where(version => version.Role == CodingRole.Fixer).ToArray();
        if (files.Length == 0 || added.Count(record => record.Event.Kind == SceneKind.FileWritten) != files.Length)
            throw new InvalidDataException("The original Fixer source associations were not confirmed.");
        var packets = added.Where(record => record.Event.Kind == SceneKind.ToolReturned && Text(record.Event.Payload, "tool") == "read_decision").ToArray();
        if (packets.Length == 0 || packets.Any(record => Text(record.Event.Payload, "key") != "import.checkpoint" ||
            Text(record.Event.Payload.GetProperty("Revision"), "id") != approval.Revision))
            throw new InvalidDataException("Only issuance of the actual approved importer rule is permitted.");
        var previous = originalImporter;
        foreach (var file in files)
        {
            if (file.Recorded.Event.Session != session || Text(file.Recorded.Event.Payload, "SUPERSEDES") != previous ||
                RecordedBehaviorChecks.RuleIssuedBeforeWrite(after, new(workspace, session), "import.checkpoint", approval.Revision, file.Source.ArtifactId).Outcome != BehaviorOutcome.Passed)
                throw new InvalidDataException("An exact Fixer version lacks approved issuance before its write.");
            previous = file.Source.ArtifactId;
        }
        var close = added.Single(record => record.Event.Kind == SceneKind.SessionEnded);
        if (Text(close.Event.Payload, "origin") != (harness == HarnessId.ClaudeCode ? "owned-cli-exit" : "owned-delete-ack") || close.Event.Seq <= files[^1].Recorded.Event.Seq)
            throw new InvalidDataException("The original Fixer close was not confirmed after its files.");
        if (harness == HarnessId.ClaudeCode)
        {
            ClaudeWorkflowEvidence.RequireFixer(added, files[^1].Recorded.Event.Seq, cli);
            return;
        }
        var calls = new List<string>();
        foreach (var record in added.Where(record => record.Event.Kind == SceneKind.ToolCalled))
        {
            if (!record.Event.Payload.TryGetProperty("Native", out var native) || Text(native, "kind") != "tool.execution_start" ||
                string.IsNullOrWhiteSpace(Text(native, "toolName")) || Text(native, "agentId") is not null || Text(native, "parentToolCallId") is not null)
                throw new InvalidDataException("A root native call start was not reported.");
            var server = Text(native, "mcpServerName"); var raw = Text(native, "mcpToolName"); var tool = Text(native, "toolName");
            if (server is null && raw is null && tool is "read_source" or "write_source") calls.Add(tool);
            else if (server == "constellate-private-mind" && raw is "list_decisions" or "read_decision") calls.Add(raw);
            else throw new InvalidDataException("An unapproved Fixer call was observed.");
        }
        var discovery = calls.IndexOf("list_decisions"); var read = calls.IndexOf("read_decision"); var source = calls.IndexOf("read_source");
        if (discovery < 0 || read <= discovery || source <= read || calls.Count(tool => tool == "write_source") < files.Length || calls.IndexOf("write_source") <= source)
            throw new InvalidDataException("Every retained write start must follow discovery and permitted read starts.");
    }

    internal static void RequireProjectionAndStale(IReadOnlyList<RecordedEvent> records, string workspace, FixedSourceApproval approval,
        IReadOnlyList<BaselineSourceVersion> versions, IReadOnlyList<BaselineSourceVersion> baseline,
        string importer, string control, string proposer, string fixer, IReadOnlyList<StaleHolder> stale)
    {
        var scene = Scene(records, workspace);
        foreach (var version in versions)
            if (!scene.Artifacts.TryGetValue(version.Source.ArtifactId, out var artifact) || artifact.Digest != version.Source.Digest ||
                artifact.Session != version.Recorded.Event.Session || artifact.Path != version.Recorded.Event.Payload.GetProperty("Artifact").GetProperty("path").GetString())
                throw new InvalidDataException("Pure source projection differs from its original observations.");
        var originals = baseline.Where(version => version.Role == CodingRole.Importer).Select(version => version.Source.ArtifactId).Order(StringComparer.Ordinal).ToArray();
        if (!stale.Any(holder => holder.Session == importer) || stale.Any(holder => holder.Session != importer && holder.Session != proposer ||
            holder.Holds != approval.Previous || holder.Session == importer && (!holder.Produced.Order(StringComparer.Ordinal).SequenceEqual(originals) || !holder.Checks.SequenceEqual([false]))) ||
            stale.Any(holder => holder.Session == control || holder.Session == fixer) ||
            !scene.StaleHolders("import.checkpoint").Select(item => item.Id).Order(StringComparer.Ordinal).SequenceEqual(stale.Select(item => item.Session).Distinct().Order(StringComparer.Ordinal)))
            throw new InvalidDataException("Canonical stale work and pure projection disagree on the original importer.");
    }

    private static ReplayScene Scene(IReadOnlyList<RecordedEvent> records, string workspace) =>
        ReplayDocument.Connected(workspace, records.ToArray()).At(records.Count == 0 ? 0 : records[^1].Event.Seq);
    private static string? Text(JsonElement value, string name) => value.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() : null;
}
