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
    /// <summary>When Claude Code's frame with this call's result was received.</summary>
    internal DateTimeOffset? ReturnedAt { get; init; }
    internal long? ReturnedSequence { get; init; }
    internal string? ReturnedDigest { get; init; }
    internal long? ReturnedOrdinal { get; init; }
    internal long? ReturnedBytes { get; init; }
    internal long? ReturnedBlock { get; init; }
    /// <summary>
    /// The rule the mind host gave this session while this call to read_decision was the only one of its process open: the
    /// host's own record of the return. When more than one such call was open, or none was, no delivery is named.
    /// </summary>
    internal DeliveryNode? Delivery { get; init; }
    /// <summary>The file named by the recorded file observation of this Write or Edit call.</summary>
    internal string? File { get; init; }
    internal ToolCallState State { get; init; }
    /// <summary>
    /// No return, no end and nothing later from the process that reported it is recorded at this position, so whether that
    /// process still runs is not in the record. The call reads "return not reported" until a window knows the process runs.
    /// </summary>
    internal bool RunningUnknown { get; init; }
    /// <summary>The session was started on the owned route (Start session…), which only the workspace's owner launches.</summary>
    internal bool OwnedLaunch { get; init; }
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

    /// <summary>
    /// The calls as a window can state them: a call whose process may or may not still run is open only when
    /// <paramref name="running"/> says that process is known to run; otherwise its return is not reported.
    /// </summary>
    internal ToolCallProjection Resolve(Func<ToolCallNode, bool> running)
    {
        if (!Calls.Any(call => call.RunningUnknown)) return this;
        var resolved = Calls.Select(call => call.RunningUnknown && running(call) ? call with { State = ToolCallState.Open } : call).ToArray();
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
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        var ownedLaunches = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in prefix)
        {
            if (item.Kind == SceneKind.FileWritten && document.HasAppliedProjection(item) && item.Payload.TryGetProperty("Artifact", out var artifact) &&
                artifact.ValueKind == JsonValueKind.Object && Text(artifact, "path") is { } path)
                files[item.SourceId] = Path.GetFileName(path.Replace('\\', '/'));
            else if (item.Kind == SceneKind.HarnessObserved && Frame(item) is { } frame && Text(frame, "type") == "system" &&
                Text(frame, "subtype") == "init" && Text(frame, "run") is { } run && Text(frame, "nativeSessionId") is { } native)
                natives.TryAdd((item.Session!, run), native);
            else if (item.Kind == SceneKind.SessionStarted && item.Session is { } started &&
                item.SourceId == OwnedLaunchSource(started) && document.HasAppliedProjection(item))
                ownedLaunches.Add(started);
        }

        var calls = new List<ToolCallNode>();
        var open = new Dictionary<(string Session, string Run, string Call), int>();
        // The last observation that ended a turn of each session, and the last run of each session.
        var turnEnded = new Dictionary<string, long>(StringComparer.Ordinal);
        var runs = new Dictionary<string, string>(StringComparer.Ordinal);
        var answered = new HashSet<(string Session, string Packet)>();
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
                    calls.Add(new(item.SourceId, session, tool, item.At, item.Seq, Text(frame, "frameDigest")!)
                    {
                        Run = run, File = file, CallId = call, CalledOrdinal = Number(frame, "ordinal"), Block = Number(frame, "blockIndex"),
                        CalledBytes = Number(frame, "frameBytes"), OwnedLaunch = ownedLaunches.Contains(session)
                    });
                }
                else if (item.Kind == SceneKind.ToolReturned && Text(frame, "toolCallId") is { } returned &&
                    open.Remove((session, run, returned), out var index))
                    calls[index] = calls[index] with
                    {
                        ReturnedAt = item.At, ReturnedSequence = item.Seq, ReturnedDigest = Text(frame, "frameDigest"),
                        ReturnedOrdinal = Number(frame, "ordinal"), ReturnedBytes = Number(frame, "frameBytes"), ReturnedBlock = Number(frame, "blockIndex")
                    };
            }
            // The mind host records a rule it gave as the call returned it. Nothing recorded links that packet to one call, so
            // it closes a call only when exactly one call to read_decision of the session's latest process is open at the
            // delivery's own position: made after the last turn end, with no return frame and no earlier delivery. Otherwise
            // no packet is named, and each call is left to its own return frame.
            else if (item.Kind == SceneKind.ToolReturned && document.HasAppliedProjection(item) && Text(item.Payload, "tool") == "read_decision" &&
                Text(item.Payload, "basis") == "tool returned" && item.Payload.TryGetProperty("Packet", out var packet) &&
                Text(packet, "id") is { } packetId && answered.Add((session, packetId)))
            {
                var latest = runs.GetValueOrDefault(session);
                var since = turnEnded.GetValueOrDefault(session);
                var candidates = open.Where(pair => pair.Key.Session == session && pair.Key.Run == latest).Select(pair => pair.Value)
                    .Where(index => calls[index] is { Tool: ReadDecision, Delivery: null } candidate && candidate.CalledSequence > since).Take(2).ToArray();
                if (candidates.Length == 1 && scene.Deliveries.FirstOrDefault(delivery => delivery.Session == session &&
                    delivery.Packet == packetId && delivery.Basis == "tool returned") is { } given)
                    calls[candidates[0]] = calls[candidates[0]] with { Delivery = given };
            }
            else if (item.Kind == SceneKind.SessionCommandObserved && document.HasAppliedProjection(item) &&
                item.Payload.TryGetProperty("Command", out var command) &&
                Text(command, "fact") is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed)
                turnEnded[session] = item.Seq;
            else if (item.Kind == SceneKind.TurnEnded && document.HasAppliedProjection(item)) turnEnded[session] = item.Seq;
        }

        // A process that reported a frame after this position was running at it: a call it had open then was open.
        var laterFrames = new HashSet<(string Session, string Run)>();
        foreach (var item in document.Events.SkipWhile(item => item.Seq <= scene.Seq))
            if (item.Session is { } session && Frame(item) is { } frame && Text(frame, "run") is { } run) laterFrames.Add((session, run));

        for (var index = 0; index < calls.Count; index++)
        {
            var call = calls[index];
            // A call without a recorded return stops being open when its session ends, its turn ends, or another process of
            // its session reports. From then on its return is not reported.
            var ended = scene.Sessions.GetValueOrDefault(call.Session)?.Ended is not null ||
                turnEnded.GetValueOrDefault(call.Session) > call.CalledSequence ||
                runs.TryGetValue(call.Session, out var latest) && latest != call.Run;
            var running = laterFrames.Contains((call.Session, call.Run));
            calls[index] = call with
            {
                State = call.ClosedAt is not null ? ToolCallState.Returned : !ended && running ? ToolCallState.Open : ToolCallState.ReturnNotReported,
                RunningUnknown = call.ClosedAt is null && !ended && !running
            };
        }
        return calls.Count == 0 ? Empty : new(calls.ToArray());
    }

    /// <summary>The source of a session start that the owned launcher records, and no other route does.</summary>
    internal static string OwnedLaunchSource(string session) => "task-run:" + session + ":" + SceneKind.SessionStarted;

    private static JsonElement? Frame(SceneEvent item) =>
        item.How == Observed.Observed && item.Harness == HarnessId.ClaudeCode && item.Payload.ValueKind == JsonValueKind.Object &&
        item.Payload.TryGetProperty("Cli", out var cli) && cli.ValueKind == JsonValueKind.Object ? cli : null;

    private static string? Text(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var item) && item.ValueKind == JsonValueKind.String ? item.GetString() : null;

    private static long? Number(JsonElement value, string name) =>
        value.TryGetProperty(name, out var item) && item.ValueKind == JsonValueKind.Number && item.TryGetInt64(out var number) ? number : null;
}
