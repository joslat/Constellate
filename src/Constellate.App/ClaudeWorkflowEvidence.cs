using System.Text.Json;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

/// <summary>Canonical CLI observations are audited with their own tool/lifetime vocabulary.</summary>
internal static class ClaudeWorkflowEvidence
{
    internal static void RequireBaseline(IReadOnlyList<RecordedEvent> records, CodingRole role, long file, ClaudeCodingFacts? facts)
    {
        if (facts?.Role != (role == CodingRole.Importer ? ClaudeCodingRole.Importer : ClaudeCodingRole.Control)) throw Invalid();
        RequireClose(records, file, facts);
        var calls = Calls(records, role == CodingRole.Importer
            ? ["Read", "Write", "list_decisions", "read_decision", "propose_revision"]
            : ["Read", "Write", "read_decision", "propose_revision"]);
        var proposal = calls.Single(call => call.Name == "propose_revision");
        var read = calls.Single(call => call.Name == "read_decision" && call.Start > proposal.Returned);
        var write = calls.Single(call => call.Name == "Write");
        if (write.Start <= read.Returned ||
            !calls.Any(call => call.Name == "Read" && call.Returned < write.Start) ||
            role == CodingRole.Importer && !calls.Any(call => call.Name == "list_decisions" && call.Returned < proposal.Start))
            throw Invalid();
    }

    internal static void RequireProposer(IReadOnlyList<RecordedEvent> records, long candidate, ClaudeCodingFacts? facts)
    {
        if (facts?.Role != ClaudeCodingRole.Proposer) throw Invalid();
        RequireClose(records, candidate, facts);
        var calls = Calls(records, ["Read", "read_decision", "read_evidence", "propose_revision"]);
        var proposal = calls.Single(call => call.Name == "propose_revision");
        if (calls[^1] != proposal || new[] { "Read", "read_decision", "read_evidence" }
            .Any(name => !calls.Any(call => call.Name == name && call.Returned < proposal.Start))) throw Invalid();
    }

    internal static void RequireFixer(IReadOnlyList<RecordedEvent> records, long file, ClaudeCodingFacts? facts)
    {
        if (facts?.Role != ClaudeCodingRole.Fixer) throw Invalid();
        RequireClose(records, file, facts);
        var calls = Calls(records, ["Read", "Write", "list_decisions", "read_decision"]);
        var discovery = calls.Single(call => call.Name == "list_decisions");
        var read = calls.Single(call => call.Name == "read_decision");
        var write = calls.Single(call => call.Name == "Write");
        if (read.Start <= discovery.Returned || write.Start <= read.Returned ||
            !calls.Any(call => call.Name == "Read" && call.Returned < write.Start)) throw Invalid();
    }

    private static void RequireClose(IReadOnlyList<RecordedEvent> records, long after, ClaudeCodingFacts? facts)
    {
        if (facts is null) throw Invalid();
        BaselineEvidence.RequireExecution(new LiveCodingExecution(null, facts));
        var start = records.Single(record => record.Event.Kind == SceneKind.SessionStarted);
        var close = records.Single(record => record.Event.Kind == SceneKind.SessionEnded);
        if (start.Metadata.Projection != ProjectionDisposition.Applied || close.Metadata.Projection != ProjectionDisposition.Applied ||
            start.Event.Seq >= after || close.Event.Seq <= after || Text(close.Event.Payload, "origin") != "owned-cli-exit" ||
            close.Event.Payload.GetProperty("exitCode").GetInt32() != 0 || !close.Event.At.EqualsExact(facts.CliExitObservedAt!.Value)) throw Invalid();
    }

    private static IReadOnlyList<Call> Calls(IReadOnlyList<RecordedEvent> records, string[] allowed)
    {
        var result = new List<Call>();
        foreach (var record in records.Where(record => record.Event.Kind == SceneKind.ToolCalled))
        {
            var value = record.Event;
            if (record.Metadata.Projection != ProjectionDisposition.RawOnly || value.Harness != HarnessId.ClaudeCode ||
                value.How != Observed.Observed || !value.Payload.TryGetProperty("Cli", out var cli) ||
                Text(cli, "protocol") != "claude-code-stream-json-v1" ||
                cli.TryGetProperty("parentToolUseId", out var parent) && parent.ValueKind != JsonValueKind.Null) throw Invalid();
            var nativeName = Text(cli, "toolName"); var id = Text(cli, "toolCallId");
            if (string.IsNullOrWhiteSpace(id) || result.Any(call => call.Id == id)) throw Invalid();
            if (nativeName == "EndConversation") continue;
            var name = nativeName?.StartsWith("mcp__constellate__", StringComparison.Ordinal) == true ? nativeName["mcp__constellate__".Length..] : nativeName;
            if (name is null || !allowed.Contains(name, StringComparer.Ordinal)) throw Invalid();
            var returned = records.Where(item => item.Event.Kind == SceneKind.ToolReturned && item.Event.Payload.TryGetProperty("Cli", out var response) &&
                Text(response, "toolCallId") == id).ToArray();
            if (returned.Length != 1 || returned[0].Metadata.Projection != ProjectionDisposition.RawOnly ||
                returned[0].Event.Harness != HarnessId.ClaudeCode || returned[0].Event.Seq <= value.Seq ||
                Text(returned[0].Event.Payload.GetProperty("Cli"), "toolName") != nativeName) throw Invalid();
            result.Add(new(id, name, value.Seq, returned[0].Event.Seq));
        }
        return result;
    }

    private sealed record Call(string Id, string Name, long Start, long Returned);
    private static string? Text(JsonElement value, string name) => value.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() : null;
    private static InvalidDataException Invalid() => new("Canonical Claude workflow observations are unavailable.");
}
