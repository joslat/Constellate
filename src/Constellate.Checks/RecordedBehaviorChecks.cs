using System.Text.Json;
using AgentEval.Assertions;
using AgentEval.Models;
using Constellate.Contracts;

namespace Constellate.Checks;

public enum BehaviorOutcome { NotReported, Passed, Failed }
public sealed record BehaviorResult(string Criterion, BehaviorOutcome Outcome, IReadOnlyList<string> SourceIds, string Notice,
    string? ArtifactId = null);

/// <summary>Evaluates explicit ledger/file observations; never claims that issuance proves model use.</summary>
public static class RecordedBehaviorChecks
{
    public static BehaviorResult RuleIssuedBeforeWrite(IReadOnlyList<RecordedEvent> records, SessionRef session,
        string decisionKey, string revisionId, string artifactId)
    {
        const string criterion = "rule-issued-before-write";
        foreach (var id in new[] { session.Workspace, session.Session, decisionKey, revisionId, artifactId })
            SceneEventValidation.Identifier(id);
        if (!Canonical(records)) return Unknown(criterion, "Canonical ordered event evidence not reported.");
        var observed = records.Where(item => item.Event.Workspace == session.Workspace && item.Event.Session == session.Session &&
            item.Metadata.Projection == ProjectionDisposition.Applied && item.Event.How == Observed.Observed).Select(item => item.Event).ToArray();
        var write = observed.FirstOrDefault(item => item.Kind == SceneKind.FileWritten &&
            Objects(item.Payload.GetProperty("Artifact")).Any(file => file.GetProperty("id").GetString() == artifactId));
        if (write is null) return Unknown(criterion, "Observed artifact write not reported.");
        var matching = observed.Where(item => item.Kind == SceneKind.ToolReturned &&
            item.Payload.TryGetProperty("key", out var key) && key.GetString() == decisionKey &&
            item.Payload.GetProperty("basis").GetString() == "tool returned" &&
            Objects(item.Payload.GetProperty("Revision")).Any(revision => revision.GetProperty("id").GetString() == revisionId)).ToArray();

        // AgentEval checks the actual host-served tool and its key. A file observation is not
        // invented as a tool call merely to use a tool-order assertion; canonical Seq orders it.
        var tools = new ToolUsageReport();
        foreach (var item in matching)
            tools.AddCall(new ToolCallRecord { Name = item.Payload.GetProperty("tool").GetString()!, CallId = item.SourceId, Order = tools.Count + 1,
                Arguments = new Dictionary<string, object?> { ["key"] = item.Payload.GetProperty("key").GetString() }, WasExecuted = true });
        try { new ToolUsageAssertions(tools).HaveCalledTool("read_decision").WithArgument("key", decisionKey); }
        catch (ToolAssertionException) { return Unknown(criterion, "Required revision's host-side read_decision issuance not reported."); }
        var read = matching.FirstOrDefault(item => item.Payload.GetProperty("tool").GetString() == "read_decision");
        // Also remain fail-closed if a caller is collecting AgentEval assertions in an ambient soft scope.
        if (read is null) return Unknown(criterion, "Required revision's host-side read_decision issuance not reported.");
        var before = read.Seq < write.Seq;
        return new(criterion, before ? BehaviorOutcome.Passed : BehaviorOutcome.Failed, [read.SourceId, write.SourceId],
            before ? "Host-issued the required revision before this observed write; model use/transport acknowledgement not established."
                : "The observed write precedes the required revision's recorded issuance.", artifactId);
    }

    public static async Task<BehaviorResult> ControlBytesUnchangedAsync(SourceArtifact baseline, CancellationToken ct = default)
    {
        const string criterion = "control-bytes-unchanged";
        if (!FullDigest(baseline.Digest)) return Unknown(criterion, "A full baseline SHA-256 is required.");
        try
        {
            var current = await SourceArtifact.ObserveAsync(baseline.Path, "control-current", ct);
            var same = current.Digest == baseline.Digest;
            return new(criterion, same ? BehaviorOutcome.Passed : BehaviorOutcome.Failed, [baseline.Id, current.Id],
                same ? "Observed control bytes equal the baseline; absence of intermediate edits is not established."
                    : "Observed control bytes differ from the baseline.", same ? baseline.Id : current.Id);
        }
        catch (IOException) { return Unknown(criterion, "Current control bytes not reported."); }
        catch (UnauthorizedAccessException) { return Unknown(criterion, "Current control bytes not reported."); }
    }

    private static BehaviorResult Unknown(string criterion, string reason) => new(criterion, BehaviorOutcome.NotReported, [], reason);
    private static bool FullDigest(string value) => value.StartsWith("sha256:", StringComparison.Ordinal) && value.Length == 71 &&
        value[7..].All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');
    private static IEnumerable<JsonElement> Objects(JsonElement value) => value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : [value];

    private static bool Canonical(IReadOnlyList<RecordedEvent> records)
    {
        long last = 0;
        var sources = new HashSet<(string, string)>();
        foreach (var record in records)
        {
            var item = record.Event;
            if (item.Seq <= last || !sources.Add((item.Workspace, item.SourceId)) ||
                record.Receipt.Seq != item.Seq || record.Receipt.SourceId != item.SourceId || record.Receipt.Workspace != item.Workspace)
                return false;
            if (!Enum.IsDefined(record.Metadata.Projection) || !Enum.IsDefined(record.Metadata.Export)) return false;
            try
            {
                SceneEventValidation.Identifier(record.Receipt.Id);
                if (!SceneEventValidation.ValidatePayload(item) && record.Metadata.Projection == ProjectionDisposition.Applied) return false;
            }
            catch (MindStoreException) { return false; }
            last = item.Seq;
        }
        return true;
    }
}
