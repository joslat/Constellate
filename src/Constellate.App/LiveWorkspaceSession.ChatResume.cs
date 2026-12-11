using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

internal enum ChatResumeState
{
    /// <summary>Kept, open in the ledger, and no process is running for it.</summary>
    Available,
    /// <summary>Kept, but the ledger takes no further turn on it.</summary>
    Blocked,
    /// <summary>A continuing process was started and has not yet acknowledged its input channel.</summary>
    Starting,
    /// <summary>The continuing process accepts messages. It has not yet reported which native session it opened.</summary>
    Ready,
    /// <summary>The continuing process reported the saved native session.</summary>
    Confirmed,
    /// <summary>Claude Code did not continue the saved chat.</summary>
    Refused
}

/// <param name="Detail">The observed cause of a refusal, or of a continuing process that could not be started.</param>
/// <param name="EndUnconfirmed">For a refusal: the ledger holds no end for the session.</param>
internal sealed record ChatResumeView(ChatResumeState State, string? Detail = null, bool EndUnconfirmed = false);

/// <summary>What the private record holds about the exit of a kept chat's last process, while no process runs for it.</summary>
/// <param name="At">When that exit was observed, or null when none was.</param>
/// <param name="Settled">The cleanup of that process was confirmed, so End Session can record the exit as the session's end.</param>
/// <param name="Open">The chat is neither refused nor asked to end.</param>
internal sealed record KeptChatExit(DateTimeOffset? At, int? Code, bool Settled, bool Open);

/// <summary>
/// Continuing an opted-in Claude Code chat after its process has gone, on the ledger session it already has.
/// The ledger gets no second session and no second start. Claude Code's saved context stays in Claude Code's own storage;
/// the only thing kept here is the private record that says where it is.
/// </summary>
public sealed partial class LiveWorkspaceSession
{
    private sealed record ChatResumeOutcome(bool Refused, string Detail, bool EndRecorded);

    private readonly Dictionary<string, ClaudeChatResumeRecord> keptChats = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ChatResumeOutcome> resumeOutcomes = new(StringComparer.Ordinal);
    private readonly List<(string Session, long After)> chatContinuations = [];
    private string? resumingChat;
    private string? confirmedChat;
    // Kept chats whose being held back the run log has said, once in this run of the app.
    private readonly HashSet<string> blockedChatsLogged = new(StringComparer.Ordinal);
    private (string Session, WorkspaceTaskLifecycleAttempt Attempt)? pendingKeptEnd;
    private Task? keptChatEnd;

    /// <summary>The app's private run root. Resume records live beside the run folders, never in a workspace repository.</summary>
    private string ChatResumeRoot => Path.GetDirectoryName(RunDirectory)!;

    private void LoadKeptChats()
    {
        if (briefExecutable is null) return;
        foreach (var record in ClaudeChatResumeRecords.Read(ChatResumeRoot, Workspace, storage.Checkout))
            keptChats[record.Session] = record;
    }

    /// <summary>What can be said about continuing this session now, or null when it was not kept or is closed.</summary>
    internal ChatResumeView? ChatResume(SessionNode session)
    {
        lock (sync)
        {
            if (closed || session.Harness != HarnessId.ClaudeCode || ledger?.Controller is not { } current) return null;
            if (activeBriefSession == session.Id && latestBrief?.IsCompleted == false)
                return resumingChat != session.Id ? null
                    : confirmedChat == session.Id ? new(ChatResumeState.Confirmed)
                    : activeBriefInteraction?.InputAcknowledged == true ? new(ChatResumeState.Ready) : new(ChatResumeState.Starting);
            var outcome = resumeOutcomes.GetValueOrDefault(session.Id);
            if (outcome is { Refused: true }) return new(ChatResumeState.Refused, outcome.Detail, !outcome.EndRecorded);
            if (!keptChats.TryGetValue(session.Id, out var record) || record.Task != session.Task ||
                current.Scene.Sessions.GetValueOrDefault(session.Id) is not { Ended: null } ||
                current.Scene.SessionEndRequests.ContainsKey(session.Id) || !current.Scene.TaskBriefs.ContainsKey(record.Task))
                return null;
            // Refused in an earlier run of the app, with no session end in the ledger. It is not offered again.
            if (record.ResumeRefused) return new(ChatResumeState.Refused, ChatResumePresentation.RefusedEarlier, true);
            var unsettled = UnsettledCommands(current.Scene, session.Id);
            if (unsettled.Count == 0)
                return new(ChatResumeState.Available, outcome?.Detail ?? LastUnanswered(current.Scene, session.Id));
            // A message left without a result by a process whose exit the private record holds, after it was sent (8 December):
            // Resume session first records that the process ended before a result was recorded, then continues the chat.
            if (EndedEarlier(record, unsettled) is { } exited)
                return new(ChatResumeState.Available, outcome?.Detail ?? ChatResumePresentation.EndedEarlier(exited));
            if (blockedChatsLogged.Add(session.Id))
                RunLog.Warn("session", "chat-blocked", "A kept chat cannot be continued: a message sent to it has no recorded result.",
                    ("session", session.Id), ("reason", "the end of the process it was sent to was not observed"));
            return new(ChatResumeState.Blocked);
        }
    }

    /// <summary>The exit the private record holds when every command left without a result was sent before it, else null.</summary>
    private static DateTimeOffset? EndedEarlier(ClaudeChatResumeRecord record, IReadOnlyList<SessionCommandRequest> unsettled) =>
        record.LastExitAt is { } exited && unsettled.All(command => command.At <= exited) ? exited : null;

    /// <summary>What the Inspector says when the chat's last message has no reply because its process ended first.</summary>
    private static string? LastUnanswered(ReplayScene scene, string session) =>
        scene.SessionCommands.Values.Where(command => command.Session == session).MaxBy(command => command.Sequence) is { } last &&
        scene.SessionCommandFacts.LastOrDefault(fact => fact.Id == last.Id && fact.Fact == SessionCommandEvent.ProcessEnded) is { } ended
            ? ChatResumePresentation.LastUnanswered(ended.Reason) : null;

    internal bool CanResumeChat(SessionNode session)
    {
        lock (sync) return CanStartBrief && keptChatEnd?.IsCompleted != false && ChatResume(session) is { State: ChatResumeState.Available };
    }

    /// <summary>
    /// A kept chat with no running process can be ended as it is: the held exit of its last process becomes its end.
    /// Only a settled exit can: one whose cleanup was not confirmed is never recorded as a session end.
    /// </summary>
    internal bool CanEndKeptChat(SessionNode session)
    {
        lock (sync)
            return !closed && keptChatEnd?.IsCompleted != false && briefEnd?.IsCompleted != false &&
                !(activeBriefSession == session.Id && latestBrief?.IsCompleted == false) &&
                keptChats.GetValueOrDefault(session.Id) is { LastExitAt: not null, LastExitCode: not null, LastExitUnsettled: false } record &&
                record.Task == session.Task &&
                ledger?.Controller is { FollowingLive: true, FeedAvailable: true } current &&
                current.Scene.Sessions.GetValueOrDefault(session.Id) is { Ended: null };
    }

    /// <summary>Trusted human action only. Starts no process: it records the owner's end request and the held exit.</summary>
    internal Task EndKeptChatAsync(SessionNode session, CancellationToken ct)
    {
        lock (sync)
        {
            if (!CanEndKeptChat(session)) throw new InvalidOperationException("A kept chat without a running process is required.");
            ct.ThrowIfCancellationRequested();
            var record = keptChats[session.Id];
            // An end request the ledger already holds, from an end whose exit was not recorded then, is not asked for twice.
            var requested = pendingKeptEnd?.Session != session.Id && ledger!.Controller.Scene.SessionEndRequests.ContainsKey(session.Id);
            if (!requested && pendingKeptEnd?.Session != session.Id)
                pendingKeptEnd = (session.Id, host!.WorkspaceTasks.CaptureEndRequest(record.Task, session.Id));
            var attempt = requested ? null : pendingKeptEnd!.Value.Attempt;
            return keptChatEnd = Task.Run(() => EndKeptChatCoreAsync(record, attempt, ct), CancellationToken.None);
        }
    }

    private async Task EndKeptChatCoreAsync(ClaudeChatResumeRecord record, WorkspaceTaskLifecycleAttempt? attempt, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        if (attempt is not null) await host!.WorkspaceTasks.SaveLifecycleAsync(attempt, cancellation.Token).ConfigureAwait(false);
        await AwaitEarlierCaptureStopsAsync().ConfigureAwait(false);
        using var scope = host!.ReopenTaskSession(record.Task, record.Session, record.RuleReadOnly);
        // The observation the launcher made when that process exited, recorded now that the owner has ended the chat.
        await scope.RecordAsync(new(0, "task-run:" + record.Session + ":" + SceneKind.SessionEnded, record.LastExitAt!.Value, Workspace,
            record.Session, HarnessId.ClaudeCode, SceneKind.SessionEnded, Observed.Observed,
            JsonSerializer.SerializeToElement(new { origin = "owned-cli-exit", exitCode = record.LastExitCode!.Value })),
            cancellation.Token).ConfigureAwait(false);
        lock (sync)
        {
            pendingKeptEnd = null;
            if (keptChats.Remove(record.Session)) ClaudeChatResumeRecords.Delete(ChatResumeRoot, Workspace, record.Session);
        }
    }

    /// <summary>
    /// What is held privately about the exit of a kept chat's last process, while the ledger has no end for the session and no
    /// process runs for it. Null when the session was not kept.
    /// </summary>
    internal KeptChatExit? KeptChatLastExit(SessionNode session)
    {
        lock (sync)
        {
            if (closed || session.Ended is not null || activeBriefSession == session.Id && latestBrief?.IsCompleted == false ||
                keptChats.GetValueOrDefault(session.Id) is not { } record || record.Task != session.Task) return null;
            var open = !record.ResumeRefused && resumeOutcomes.GetValueOrDefault(session.Id) is not { Refused: true } &&
                ledger?.Controller.Scene.SessionEndRequests.ContainsKey(session.Id) != true;
            return new(record.LastExitAt, record.LastExitCode, record.LastExitAt is not null && !record.LastExitUnsettled, open);
        }
    }

    /// <summary>
    /// The ledger sequences after which a continuing process of this session is marked in its thread. A continuation that
    /// recorded a frame is read from the ledger: its frames carry another run than the frames before them, so it is still
    /// marked after the app is closed and opened again. One that has recorded no frame yet is known to this app run only.
    /// </summary>
    internal IReadOnlyList<long> ChatContinuations(string session)
    {
        lock (sync)
        {
            var marks = new List<long>();
            string? run = null;
            long lastFrame = 0, waiting = 0;
            foreach (var record in ledger?.Controller.Document.Records ?? [])
            {
                var item = record.Event;
                if (item.Payload.ValueKind != JsonValueKind.Object) continue;
                if (item.Kind == SceneKind.SessionCommandRequested)
                {
                    // The message that is waiting for its first observation when a process reports its first frame was sent to that process.
                    if (item.Payload.TryGetProperty("Session", out var target) && target.ValueKind == JsonValueKind.Object &&
                        target.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() == session)
                        waiting = item.Seq;
                }
                else if (item.Session != session) continue;
                else if (item.Kind == SceneKind.SessionCommandObserved) waiting = 0;
                else if (item.Kind == SceneKind.HarnessObserved && item.Payload.TryGetProperty("Cli", out var frame) &&
                    frame.ValueKind == JsonValueKind.Object && frame.TryGetProperty("run", out var named) &&
                    named.ValueKind == JsonValueKind.String && named.GetString() is { } reported)
                {
                    if (run is not null && reported != run) marks.Add((waiting != 0 ? waiting : item.Seq) - 1);
                    run = reported;
                    lastFrame = item.Seq;
                }
            }
            marks.AddRange(chatContinuations.Where(item => item.Session == session && item.After >= lastFrame).Select(item => item.After));
            return marks.Distinct().ToArray();
        }
    }

    /// <summary>Trusted human action only. Starts Claude Code with its own resume mechanism for exactly the saved native session.</summary>
    internal Task<OwnedBriefOutcome> ResumeChatAsync(SessionNode session, CancellationToken ct)
    {
        lock (sync)
        {
            if (!CanResumeChat(session)) throw new InvalidOperationException("This chat cannot be resumed at this position.");
            ct.ThrowIfCancellationRequested();
            var record = keptChats[session.Id];
            // The commands the chat's last process left without a result. Resume is offered with them only when that process's
            // exit came after each was sent, and it records that before it starts Claude Code again.
            var endedEarlier = UnsettledCommands(ledger!.Controller.Scene, session.Id).Select(command => command.Id).ToArray();
            // A session that continued a task was told its own instruction, not the task's brief.
            var brief = ledger!.Controller.Scene.TaskContinuations.GetValueOrDefault(session.Id)?.Instruction ??
                ledger.Controller.Scene.TaskBriefs[record.Task];
            briefStop?.Dispose();
            var stop = new CancellationTokenSource();
            briefStop = stop;
            activeBriefTask = record.Task;
            activeBriefRuleReadOnly = record.RuleReadOnly;
            activeBriefSession = session.Id;
            var interaction = ClaudeBriefSession.Continue(record.NativeSession);
            activeBriefInteraction = interaction;
            pendingSessionCommand = null;
            pendingEnd = null;
            endDispatched = false;
            resumingChat = session.Id;
            confirmedChat = null;
            startingBrief = null;
            ownedLaunches[session.Id] = new(record.Model == "haiku" ? ClaudeBriefModel.Haiku : ClaudeBriefModel.Sonnet, record.RuleReadOnly, true, true);
            resumeOutcomes.Remove(session.Id);
            chatContinuations.Add((session.Id, ledger.Controller.Scene.Seq));
            var framesBefore = HighestFrameOrdinal(ledger.Controller.Document.Records, session.Id);
            var started = Task.Run(async () =>
            {
                try { return await RunBriefAsync(null, record, framesBefore, brief, interaction, stop.Token, ct, endedEarlier).ConfigureAwait(false); }
                catch
                {
                    // No process reported anything here, so the thread marks no continuation.
                    lock (sync) ForgetLastContinuation(session.Id);
                    throw;
                }
            }, CancellationToken.None);
            return latestBrief = started;
        }
    }

    /// <summary>The highest native frame ordinal the ledger holds for this session, from its CLI frames and its command observations.</summary>
    private static long HighestFrameOrdinal(IReadOnlyList<RecordedEvent> records, string session)
    {
        long highest = 0;
        foreach (var record in records)
        {
            if (record.Event.Session != session || record.Event.Payload.ValueKind != JsonValueKind.Object) continue;
            foreach (var holder in (ReadOnlySpan<string>)["Cli", "Native"])
                if (record.Event.Payload.TryGetProperty(holder, out var frame) && frame.ValueKind == JsonValueKind.Object &&
                    frame.TryGetProperty("ordinal", out var ordinal) && ordinal.TryGetInt64(out var value) && value > highest)
                    highest = value;
        }
        return highest;
    }

    private void ForgetLastContinuation(string session)
    {
        if (chatContinuations.FindLastIndex(item => item.Session == session) is var last and >= 0) chatContinuations.RemoveAt(last);
    }

    private async Task ObserveKeptChatAsync(string session, string task, string native, ClaudeBriefModel model, bool ruleReadOnly,
        ClaudeChatResumeRecord? resume, CancellationToken ct)
    {
        if (resume is null)
        {
            var record = new ClaudeChatResumeRecord(1, Workspace, session, task, ClaudeChatResumeRecords.HarnessName, native,
                storage.Checkout, model == ClaudeBriefModel.Haiku ? "haiku" : "sonnet", ruleReadOnly);
            await ClaudeChatResumeRecords.WriteAsync(ChatResumeRoot, record, ct).ConfigureAwait(false);
            lock (sync) keptChats[session] = record;
        }
        else lock (sync) confirmedChat = session; // The launcher has already refused any other native session.
        OnOwnedBriefActivityChanged();
    }

    private async Task SettleKeptChatAsync(string session, bool resumed, ClaudeBriefResult facts)
    {
        ClaudeChatResumeRecord? held = null;
        lock (sync)
        {
            if (facts.ResumeRefused)
                resumeOutcomes[session] = new(true, ChatResumePresentation.RefusalCause(facts), facts.EndRecorded);
            else if (resumed && !facts.ResumeConfirmed && facts.ProcessOutcome == StandardCliOutcome.StartUnavailable)
                resumeOutcomes[session] = new(false, ChatResumePresentation.NotStarted, false);
            // The thread marks only a process that was started and not refused.
            if (resumed && resumeOutcomes.ContainsKey(session)) ForgetLastContinuation(session);
            // The ledger holds the session's end, after the owner's request or a refusal: nothing is left to continue or to end.
            if (facts.EndRecorded)
            {
                if (keptChats.Remove(session)) ClaudeChatResumeRecords.Delete(ChatResumeRoot, Workspace, session);
            }
            // No end was recorded, so the record stays, with what was observed of this process. Without a process it stays as it was.
            else if (facts.ProcessStarted && keptChats.TryGetValue(session, out var record))
                held = record with
                {
                    LastExitAt = facts.ProcessExitAt, LastExitCode = facts.ProcessExitAt is null ? null : facts.ExitCode,
                    LastExitUnsettled = facts.ProcessExitAt is not null && facts.ExitObservedAt is null,
                    ResumeRefused = record.ResumeRefused || facts.ResumeRefused
                };
        }
        if (held is null) return;
        // The ledger has no end for this session. What was observed of the exit is held privately: a settled exit until the owner
        // ends the chat, an unsettled one only to be shown.
        try { await ClaudeChatResumeRecords.WriteAsync(ChatResumeRoot, held, CancellationToken.None).ConfigureAwait(false); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException) { return; }
        lock (sync) if (keptChats.ContainsKey(session)) keptChats[session] = held;
    }

    /// <summary>The session's commands with no concluding fact: a result, a control reply, a skip, or the end of their process.</summary>
    private static IReadOnlyList<SessionCommandRequest> UnsettledCommands(ReplayScene scene, string session) =>
        scene.SessionCommands.Values.Where(command => command.Session == session).Where(command =>
        {
            var facts = scene.SessionCommandFacts.Where(fact => fact.Id == command.Id).Select(fact => fact.Fact).ToArray();
            return !facts.Any(fact => fact is SessionCommandEvent.DispatchSkipped or SessionCommandEvent.ProcessEnded) &&
                (command.Action == SessionCommandEvent.FollowUp
                    ? !facts.Any(fact => fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed)
                    : !facts.Any(fact => fact is SessionCommandEvent.ControlAccepted or SessionCommandEvent.ControlRejected));
        }).ToArray();
}
