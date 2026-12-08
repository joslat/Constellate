using System.Text.Json;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

internal enum ToolCallState { Open, Returned, ReturnNotReported }

/// <summary>
/// One recorded top-level tool call of a Claude Code session: the tool's name, its native call id, the type, protocol, digest,
/// size and position of the frame that reported it, and the time that frame was received. Its arguments and its output are
/// never recorded, so they are never shown.
/// </summary>
internal sealed record ToolCallNode(string Id, string Session, string? Tool, DateTimeOffset CalledAt, long CalledSequence, string CalledDigest)
{
    /// <summary>The Claude Code process that reported the call.</summary>
    internal required string Run { get; init; }
    /// <summary>Claude Code's own id for the call, which its return frame repeats.</summary>
    internal string? CallId { get; init; }
    /// <summary>Where the call frame sits: its ordinal in the run, its block in that frame, and its size.</summary>
    internal long? CalledOrdinal { get; init; }
    internal long? Block { get; init; }
    internal long? CalledBytes { get; init; }
    /// <summary>When Claude Code's own frame with this call's result was received. Only that frame closes the call.</summary>
    internal DateTimeOffset? ReturnedAt { get; init; }
    internal long? ReturnedSequence { get; init; }
    internal string? ReturnedDigest { get; init; }
    internal long? ReturnedOrdinal { get; init; }
    internal long? ReturnedBytes { get; init; }
    internal long? ReturnedBlock { get; init; }
    /// <summary>The file named by the recorded file observation of this Write or Edit call.</summary>
    internal string? File { get; init; }
    /// <summary>The sequence of that file observation: the file version this call wrote, as recorded.</summary>
    internal long? FileSequence { get; init; }
    internal ToolCallState State { get; init; }
    /// <summary>
    /// No return frame, and nothing recorded at this position ends its turn, its session or its process. The record cannot say
    /// whether the call is still in progress: only the app that runs its process can, while that process runs.
    /// </summary>
    internal bool AwaitingReturn { get; init; }
    internal string Label => ToolCallProjection.Label(Tool, File);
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

    /// <summary>
    /// The calls as a window can state them: a call awaiting its return is open only while <paramref name="running"/> says the
    /// process that reported it runs now. Otherwise its return is not reported.
    /// </summary>
    internal ToolCallProjection Resolve(Func<ToolCallNode, bool> running)
    {
        if (!Calls.Any(call => call.AwaitingReturn)) return this;
        var resolved = Calls.Select(call => call.AwaitingReturn && running(call) ? call with { State = ToolCallState.Open } : call).ToArray();
        return resolved.SequenceEqual(Calls) ? this : new(resolved);
    }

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
        var files = new Dictionary<string, (string Name, long Sequence)>(StringComparer.Ordinal);
        foreach (var item in prefix)
        {
            if (item.Kind == SceneKind.FileWritten && document.HasAppliedProjection(item) && item.Payload.TryGetProperty("Artifact", out var artifact) &&
                artifact.ValueKind == JsonValueKind.Object && Text(artifact, "path") is { } path)
                files[item.SourceId] = (Path.GetFileName(path.Replace('\\', '/')), item.Seq);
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
                    (string Name, long Sequence)? file = null;
                    if (call is not null && tool is "Write" or "Edit")
                    {
                        var identities = natives.TryGetValue((session, run), out var native)
                            ? [ClaudeToolCalls.OwnedFileIdentity(run, native, call), ClaudeToolCalls.FixedFileIdentity(run, call)]
                            : new[] { ClaudeToolCalls.FixedFileIdentity(run, call) };
                        file = identities.Select(identity => files.TryGetValue(ClaudeToolCalls.FileObservationSource(identity), out var seen)
                            ? seen : ((string, long)?)null).FirstOrDefault(seen => seen is not null);
                    }
                    if (call is not null) open[(session, run, call)] = calls.Count;
                    calls.Add(new(item.SourceId, session, tool, item.At, item.Seq, Text(frame, "frameDigest")!)
                    {
                        Run = run, File = file?.Name, FileSequence = file?.Sequence, CallId = call, CalledOrdinal = Number(frame, "ordinal"), Block = Number(frame, "blockIndex"),
                        CalledBytes = Number(frame, "frameBytes")
                    });
                }
                // Only Claude Code's own frame with the call's result closes it. The mind host's record of a rule it gave says
                // which packet it returned, not which call asked for it, so it is drawn as a delivery and never closes a call.
                else if (item.Kind == SceneKind.ToolReturned && Text(frame, "toolCallId") is { } returned &&
                    open.Remove((session, run, returned), out var index))
                    calls[index] = calls[index] with
                    {
                        ReturnedAt = item.At, ReturnedSequence = item.Seq, ReturnedDigest = Text(frame, "frameDigest"),
                        ReturnedOrdinal = Number(frame, "ordinal"), ReturnedBytes = Number(frame, "frameBytes"), ReturnedBlock = Number(frame, "blockIndex")
                    };
            }
            else if (item.Kind == SceneKind.SessionCommandObserved && document.HasAppliedProjection(item) &&
                item.Payload.TryGetProperty("Command", out var command) &&
                Text(command, "fact") is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed or SessionCommandEvent.ProcessEnded)
                turnEnded[session] = item.Seq;
            else if (item.Kind == SceneKind.TurnEnded && document.HasAppliedProjection(item)) turnEnded[session] = item.Seq;
        }

        for (var index = 0; index < calls.Count; index++)
        {
            var call = calls[index];
            // Without its return frame, a call can be in progress only until its turn ends, its session ends, or another process
            // of its session reports. From then on its return is not reported.
            var ended = scene.Sessions.GetValueOrDefault(call.Session)?.Ended is not null ||
                turnEnded.GetValueOrDefault(call.Session) > call.CalledSequence ||
                runs.TryGetValue(call.Session, out var latest) && latest != call.Run;
            calls[index] = call with
            {
                State = call.ReturnedAt is not null ? ToolCallState.Returned : ToolCallState.ReturnNotReported,
                AwaitingReturn = call.ReturnedAt is null && !ended
            };
        }
        return calls.Count == 0 ? Empty : new(calls.ToArray());
    }

    private static JsonElement? Frame(SceneEvent item) =>
        item.How == Observed.Observed && item.Harness == HarnessId.ClaudeCode && item.Payload.ValueKind == JsonValueKind.Object &&
        item.Payload.TryGetProperty("Cli", out var cli) && cli.ValueKind == JsonValueKind.Object ? cli : null;

    private static string? Text(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var item) && item.ValueKind == JsonValueKind.String ? item.GetString() : null;

    private static long? Number(JsonElement value, string name) =>
        value.TryGetProperty(name, out var item) && item.ValueKind == JsonValueKind.Number && item.TryGetInt64(out var number) ? number : null;
}
