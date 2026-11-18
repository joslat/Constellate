using System.Text.Json;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

internal sealed class BaselineEvidenceException(BaselineControlAudit audit) : IOException("Baseline observations did not establish the required bounded evidence.")
{
    internal BaselineControlAudit Audit { get; } = audit;
}

internal static class BaselineEvidence
{
    internal static void RequireExecution(LiveCodingExecution facts)
    {
        if (facts is { Copilot: not null, Claude: null }) { RequireExecution(facts.Copilot); return; }
        if (facts is { Copilot: null, Claude: { } cli } && cli.State == ClaudeCodingState.Closed &&
            cli.ProcessOutcome == StandardCliOutcome.Completed && cli.ProcessStarted && cli.ChildClosed && cli.PipesDrained &&
            cli.NativeSessionReported && cli.NativeResultSuccessful && cli.MindReads == 1 && cli.RecordingConfirmed &&
            cli.CliExitObservedAt is not null && cli.Bridge is { IdentityMatched: true, ExitObserved: true } &&
            (cli.Role == ClaudeCodingRole.Proposer ? cli.FileWrites == 0 && !cli.SourceCaptured : cli.FileWrites == 1 && cli.SourceCaptured)) return;
        throw new BaselineEvidenceException(BaselineControlAudit.NotReported);
    }

    internal static void RequireExecution(CodingExecutionFacts facts)
    {
        if (facts.State != CodingExecutionState.Closed || !facts.SendAcknowledged || !facts.MessageCorrelated ||
            !facts.ResponseCorrelated || !facts.IdleObserved || !facts.SourceDrained || !facts.RecordingConfirmed ||
            !facts.SessionDeleted || facts.WasUncertain)
            throw new BaselineEvidenceException(BaselineControlAudit.NotReported);
    }

    internal static void RequireRole(IReadOnlyList<RecordedEvent> records, string session, CodingRole role,
        DecisionSummary head, IReadOnlyList<BaselineSourceVersion> versions, HarnessId harness = HarnessId.Copilot,
        ClaudeCodingFacts? cli = null)
    {
        var key = role == CodingRole.Importer ? "import.checkpoint" : "summary.format";
        var assumption = role == CodingRole.Importer
            ? harness == HarnessId.ClaudeCode ? LiveClaudeCodingRun.InitialImporterAssumption : "Save the checkpoint before each row."
            : "Export a summary of the imported rows.";
        if (head.Key != key || head.Head.Basis != "agent-inferred" || head.Head.Text != assumption || !head.Head.IsHead)
            throw new BaselineEvidenceException(BaselineControlAudit.ViolationObserved);
        if (records.Any(record => record.Event.Payload.TryGetProperty("Interaction", out _)))
            throw new BaselineEvidenceException(BaselineControlAudit.ViolationObserved);
        var scoped = records.Where(record => record.Event.Session == session).ToArray();
        if (scoped.Any(record => record.Event.Harness != harness)) throw new BaselineEvidenceException(BaselineControlAudit.ViolationObserved);
        var projected = scoped.Where(record => record.Metadata.Projection == ProjectionDisposition.Applied).Select(record => record.Event).ToArray();
        var packets = projected.Where(item => item.Kind == SceneKind.ToolReturned && Text(item.Payload, "tool") == "read_decision").ToArray();
        if (packets.Any(item => Text(item.Payload, "key") != key || Text(item.Payload.GetProperty("Revision"), "id") != head.Head.Id) ||
            projected.Where(item => item.Kind == SceneKind.InputNeeded).Any(item => Text(item.Payload.GetProperty("Decision"), "key") != key))
            throw new BaselineEvidenceException(BaselineControlAudit.ViolationObserved);
        var produced = versions.Where(version => version.Role == role).ToArray();
        if (produced.Length == 0 || packets.Length == 0 || produced.Any(version => !packets.Any(packet => packet.Seq < version.Recorded.Event.Seq)))
            throw new BaselineEvidenceException(BaselineControlAudit.NotReported);

        if (harness == HarnessId.ClaudeCode)
        {
            ClaudeWorkflowEvidence.RequireBaseline(scoped, role, produced[^1].Recorded.Event.Seq, cli);
            return;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var calls = new List<string>();
        foreach (var record in scoped.Where(record => record.Event.Kind == SceneKind.ToolCalled))
        {
            if (!record.Event.Payload.TryGetProperty("Native", out var native))
                throw new BaselineEvidenceException(BaselineControlAudit.NotReported);
            var server = Text(native, "mcpServerName"); var raw = Text(native, "mcpToolName"); var name = Text(native, "toolName");
            if (server is null && raw is null && name is "read_source" or "write_source") { seen.Add(name); calls.Add(name); continue; }
            if (server != "constellate-private-mind" || raw is null)
                throw new BaselineEvidenceException(BaselineControlAudit.NotReported);
            if (raw is not ("read_decision" or "propose_revision") && !(role == CodingRole.Importer && raw == "list_decisions"))
                throw new BaselineEvidenceException(BaselineControlAudit.ViolationObserved);
            seen.Add(raw); calls.Add(raw);
        }
        if (!seen.IsSupersetOf(role == CodingRole.Importer
                ? new[] { "list_decisions", "read_decision", "propose_revision", "write_source" }
                : ["read_decision", "propose_revision", "write_source"]))
            throw new BaselineEvidenceException(BaselineControlAudit.NotReported);
        var proposal = calls.IndexOf("propose_revision");
        var prerequisite = calls.IndexOf(role == CodingRole.Importer ? "list_decisions" : "read_decision");
        var postProposalRead = calls.FindIndex(proposal + 1, name => name == "read_decision");
        if (prerequisite < 0 || prerequisite >= proposal || postProposalRead < 0)
            throw new BaselineEvidenceException(BaselineControlAudit.NotReported);
        // Audit native starts separately from delayed canonical packet/file receipts. This proves no completed read.
        if (calls.FindIndex(name => name == "write_source") <= postProposalRead)
            throw new BaselineEvidenceException(BaselineControlAudit.ViolationObserved);
    }

    private static string? Text(JsonElement value, string name) => value.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() : null;
}
