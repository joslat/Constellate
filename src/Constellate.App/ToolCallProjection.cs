using System.Text.Json;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

internal enum ToolCallState { Open, Returned, ReturnNotReported }

/// <summary>
/// One recorded top-level tool call of a Claude Code session: the tool's name, the digest of the frame that reported it and
/// the time it was received. Its arguments and its output are never recorded, so they are never shown.
/// </summary>
internal sealed record ToolCallNode(string Id, string Session, string? Tool, DateTimeOffset CalledAt, long CalledSequence, string CalledDigest)
{
    /// <summary>The Claude Code process that reported the call.</summary>
    internal required string Run { get; init; }
    /// <summary>When Claude Code's frame with this call's result was received.</summary>
    internal DateTimeOffset? ReturnedAt { get; init; }
    internal long? ReturnedSequence { get; init; }
    internal string? ReturnedDigest { get; init; }
    /// <summary>The rule the mind host gave this session while this call to read_decision was open: the host's own record of its return.</summary>
    internal DeliveryNode? Delivery { get; init; }
    /// <summary>The file named by the recorded file observation of this Write or Edit call.</summary>
    internal string? File { get; init; }
    internal ToolCallState State { get; init; }
    internal string Label => ToolCallProjection.Label(Tool, File);
    /// <summary>When the call stopped being open: Claude Code's result frame, or the mind host's delivery, whichever was recorded.</summary>
    internal DateTimeOffset? ClosedAt => Delivery is { } given && (ReturnedAt is not { } returned || given.At < returned) ? given.At : ReturnedAt;
}

/// <summary>The recorded tool calls of every session at one clock position. A pure projection of recorded frames.</summary>
internal sealed class ToolCallProjection
{
    internal const string ReadDecision = "mcp__constellate__read_decision";
    internal static readonly ToolCallProjection Empty = new([]);
    private readonly Dictionary<string, IReadOnlyList<ToolCallNode>> bySession;

    private ToolCallProjection(IReadOnlyList<ToolCallNode> calls)
    {
        Calls = calls;
        bySession = calls.GroupBy(call => call.Session, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<ToolCallNode>)group.ToArray(), StringComparer.Ordinal);
    }

    internal IReadOnlyList<ToolCallNode> Calls { get; }
    internal IReadOnlyList<ToolCallNode> For(string session) => bySession.GetValueOrDefault(session) ?? [];
    internal IReadOnlyList<ToolCallNode> OpenFor(string session) => For(session).Where(call => call.State == ToolCallState.Open).ToArray();

    /// <summary>"read_decision" for a Constellate tool, "Write ImportBatch.cs" when the file of a write is recorded, else the tool's name.</summary>
    internal static string Label(string? tool, string? file)
    {
        if (tool is null) return "Tool name not reported";
        var name = tool;
        if (tool.StartsWith("mcp__", StringComparison.Ordinal) && tool.IndexOf("__", 5, StringComparison.Ordinal) is var split and > 5 &&
            split + 2 < tool.Length) name = tool[(split + 2)..];
        return file is not null && tool is "Write" or "Edit" ? name + " " + file : name;
    }

    internal static ToolCallProjection Create(ReplayDocument document, ReplayScene scene)
    {
        var prefix = document.Events.TakeWhile(item => item.Seq <= scene.Seq).ToArray();
        // The native session each run reported, for the file observation of an owned session's call.
        var natives = new Dictionary<(string Session, string Run), string>();
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in prefix)
        {
            if (item.Kind == SceneKind.FileWritten && document.HasAppliedProjection(item) && item.Payload.TryGetProperty("Artifact", out var artifact) &&
                artifact.ValueKind == JsonValueKind.Object && Text(artifact, "path") is { } path)
                files[item.SourceId] = Path.GetFileName(path.Replace('\\', '/'));
            else if (item.Kind == SceneKind.HarnessObserved && Frame(item) is { } frame && Text(frame, "type") == "system" &&
                Text(frame, "subtype") == "init" && Text(frame, "run") is { } run && Text(frame, "nativeSessionId") is { } native)
                natives.TryAdd((item.Session!, run), native);
        }

        var calls = new List<ToolCallNode>();
        var open = new Dictionary<(string Session, string Run, string Call), int>();
        // The last observation that ended a turn of each session, and the last run of each session.
        var turnEnded = new Dictionary<string, long>(StringComparer.Ordinal);
        var runs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in prefix)
        {
            if (item.Session is not { } session) continue;
            if (Frame(item) is { } frame && Text(frame, "run") is { } run)
            {
                runs[session] = run;
                if (item.Kind == SceneKind.HarnessObserved && Text(frame, "type") == "result") turnEnded[session] = item.Seq;
                if (item.Kind == SceneKind.ToolCalled)
                {
                    var call = Text(frame, "toolCallId");
                    var tool = Text(frame, "toolName");
                    string? file = null;
                    if (call is not null && tool is "Write" or "Edit")
                    {
                        var identities = natives.TryGetValue((session, run), out var native)
                            ? [ClaudeToolCalls.OwnedFileIdentity(run, native, call), ClaudeToolCalls.FixedFileIdentity(run, call)]
                            : new[] { ClaudeToolCalls.FixedFileIdentity(run, call) };
                        file = identities.Select(identity => files.GetValueOrDefault(ClaudeToolCalls.FileObservationSource(identity)))
                            .FirstOrDefault(name => name is not null);
                    }
                    if (call is not null) open[(session, run, call)] = calls.Count;
                    calls.Add(new(item.SourceId, session, tool, item.At, item.Seq, Text(frame, "frameDigest")!) { Run = run, File = file });
                }
                else if (item.Kind == SceneKind.ToolReturned && Text(frame, "toolCallId") is { } returned &&
                    open.Remove((session, run, returned), out var index))
                    calls[index] = calls[index] with { ReturnedAt = item.At, ReturnedSequence = item.Seq, ReturnedDigest = Text(frame, "frameDigest") };
            }
            else if (item.Kind == SceneKind.SessionCommandObserved && document.HasAppliedProjection(item) &&
                item.Payload.TryGetProperty("Command", out var command) &&
                Text(command, "fact") is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed)
                turnEnded[session] = item.Seq;
            else if (item.Kind == SceneKind.TurnEnded && document.HasAppliedProjection(item)) turnEnded[session] = item.Seq;
        }

        // The mind host records a rule it gave as the call returned it. That delivery closes the read_decision call it answered:
        // the latest one started at or before it, not yet answered, whose own result frame, if any, came no earlier.
        var given = scene.Deliveries.Where(delivery => delivery.Basis == "tool returned")
            .GroupBy(delivery => (delivery.Session, delivery.Packet)).Select(group => group.First()).OrderBy(delivery => delivery.At).ToArray();
        foreach (var delivery in given)
        {
            var answered = calls.Select((call, index) => (call, index))
                .Where(pair => pair.call.Session == delivery.Session && pair.call.Tool == ReadDecision && pair.call.Delivery is null &&
                    pair.call.CalledAt <= delivery.At && (pair.call.ReturnedAt is not { } returned || returned >= delivery.At))
                .OrderByDescending(pair => pair.call.CalledAt).Select(pair => (int?)pair.index).FirstOrDefault();
            if (answered is { } found) calls[found] = calls[found] with { Delivery = delivery };
        }

        for (var index = 0; index < calls.Count; index++)
        {
            var call = calls[index];
            // A call without a recorded return stops being open when its session ends, its turn ends, or another process of
            // its session reports. From then on its return is not reported.
            var ended = scene.Sessions.GetValueOrDefault(call.Session)?.Ended is not null ||
                turnEnded.GetValueOrDefault(call.Session) > call.CalledSequence ||
                runs.TryGetValue(call.Session, out var latest) && latest != call.Run;
            calls[index] = call with
            {
                State = call.ClosedAt is not null ? ToolCallState.Returned : ended ? ToolCallState.ReturnNotReported : ToolCallState.Open
            };
        }
        return calls.Count == 0 ? Empty : new(calls.ToArray());
    }

    private static JsonElement? Frame(SceneEvent item) =>
        item.How == Observed.Observed && item.Harness == HarnessId.ClaudeCode && item.Payload.ValueKind == JsonValueKind.Object &&
        item.Payload.TryGetProperty("Cli", out var cli) && cli.ValueKind == JsonValueKind.Object ? cli : null;

    private static string? Text(JsonElement value, string name) =>
        value.TryGetProperty(name, out var item) && item.ValueKind == JsonValueKind.String ? item.GetString() : null;
}
