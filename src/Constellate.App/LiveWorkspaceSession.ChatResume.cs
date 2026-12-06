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
    /// <summary>Claude Code did not continue the saved chat. Nothing was started in its place.</summary>
    Refused
}

/// <param name="Detail">The observed cause of a refusal, or of a continuing process that could not be started.</param>
internal sealed record ChatResumeView(ChatResumeState State, string? Detail = null);

/// <summary>
/// Continuing an opted-in Claude Code chat after its process has gone, on the ledger session it already has.
/// The ledger gets no second session and no second start. Claude Code's saved context stays in Claude Code's own storage;
/// the only thing kept here is the private record that says where it is.
/// </summary>
public sealed partial class LiveWorkspaceSession
{
    private sealed record ChatResumeOutcome(bool Refused, string Detail);

    private readonly Dictionary<string, ClaudeChatResumeRecord> keptChats = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ChatResumeOutcome> resumeOutcomes = new(StringComparer.Ordinal);
    private readonly List<(string Session, long After)> chatContinuations = [];
    private string? resumingChat;
    private string? confirmedChat;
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
            if (outcome is { Refused: true }) return new(ChatResumeState.Refused, outcome.Detail);
            if (!keptChats.TryGetValue(session.Id, out var record) || record.Task != session.Task ||
                current.Scene.Sessions.GetValueOrDefault(session.Id) is not { Ended: null } ||
                current.Scene.SessionEndRequests.ContainsKey(session.Id) || !current.Scene.TaskBriefs.ContainsKey(record.Task))
                return null;
            return new(HasUnsettledCommand(current.Scene, session.Id) ? ChatResumeState.Blocked : ChatResumeState.Available, outcome?.Detail);
        }
    }

    internal bool CanResumeChat(SessionNode session)
    {
        lock (sync) return CanStartBrief && keptChatEnd?.IsCompleted != false && ChatResume(session) is { State: ChatResumeState.Available };
    }

    /// <summary>A kept chat with no running process can be ended as it is: the held exit of its last process becomes its end.</summary>
    internal bool CanEndKeptChat(SessionNode session)
    {
        lock (sync)
            return !closed && keptChatEnd?.IsCompleted != false && briefEnd?.IsCompleted != false &&
                !(activeBriefSession == session.Id && latestBrief?.IsCompleted == false) &&
                keptChats.GetValueOrDefault(session.Id) is { LastExitAt: not null, LastExitCode: not null } record && record.Task == session.Task &&
                ledger?.Controller is { FollowingLive: true, FeedAvailable: true } current &&
                current.Scene.Sessions.GetValueOrDefault(session.Id) is { Ended: null } &&
                (!current.Scene.SessionEndRequests.ContainsKey(session.Id) || pendingKeptEnd?.Session == session.Id);
    }

    /// <summary>Trusted human action only. Starts no process: it records the owner's end request and the held exit.</summary>
    internal Task EndKeptChatAsync(SessionNode session, CancellationToken ct)
    {
        lock (sync)
        {
            if (!CanEndKeptChat(session)) throw new InvalidOperationException("A kept chat without a running process is required.");
            ct.ThrowIfCancellationRequested();
            var record = keptChats[session.Id];
            if (pendingKeptEnd?.Session != session.Id)
                pendingKeptEnd = (session.Id, host!.WorkspaceTasks.CaptureEndRequest(record.Task, session.Id));
            var attempt = pendingKeptEnd.Value.Attempt;
            return keptChatEnd = Task.Run(() => EndKeptChatCoreAsync(record, attempt, ct), CancellationToken.None);
        }
    }

    private async Task EndKeptChatCoreAsync(ClaudeChatResumeRecord record, WorkspaceTaskLifecycleAttempt attempt, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        await host!.WorkspaceTasks.SaveLifecycleAsync(attempt, cancellation.Token).ConfigureAwait(false);
        using var scope = host.ReopenTaskSession(record.Task, record.RuleReadOnly);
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

    /// <summary>When the last process of an open kept chat was seen to exit, while no process runs for it. Held privately, not in the ledger.</summary>
    internal DateTimeOffset? KeptChatLastExit(SessionNode session)
    {
        lock (sync)
            return !closed && session.Ended is null && !(activeBriefSession == session.Id && latestBrief?.IsCompleted == false) &&
                keptChats.GetValueOrDefault(session.Id) is { } record && record.Task == session.Task ? record.LastExitAt : null;
    }

    /// <summary>The ledger sequence after which each continuing process of this session was started, in this app run.</summary>
    internal IReadOnlyList<long> ChatContinuations(string session)
    {
        lock (sync) return chatContinuations.Where(item => item.Session == session).Select(item => item.After).ToArray();
    }

    /// <summary>Trusted human action only. Starts Claude Code with its own resume mechanism for exactly the saved native session.</summary>
    internal Task<OwnedBriefOutcome> ResumeChatAsync(SessionNode session, CancellationToken ct)
    {
        lock (sync)
        {
            if (!CanResumeChat(session)) throw new InvalidOperationException("This chat cannot be resumed at this position.");
            ct.ThrowIfCancellationRequested();
            var record = keptChats[session.Id];
            var brief = ledger!.Controller.Scene.TaskBriefs[record.Task];
            briefStop?.Dispose();
            var stop = new CancellationTokenSource();
            briefStop = stop;
            activeBriefTask = record.Task;
            activeBriefSession = session.Id;
            var interaction = ClaudeBriefSession.Continue(record.NativeSession);
            activeBriefInteraction = interaction;
            pendingSessionCommand = null;
            pendingEnd = null;
            endDispatched = false;
            resumingChat = session.Id;
            confirmedChat = null;
            resumeOutcomes.Remove(session.Id);
            chatContinuations.Add((session.Id, ledger.Controller.Scene.Seq));
            var framesBefore = HighestFrameOrdinal(ledger.Controller.Document.Records, session.Id);
            var started = Task.Run(async () =>
            {
                try { return await RunBriefAsync(null, record, framesBefore, brief, interaction, stop.Token, ct).ConfigureAwait(false); }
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
                resumeOutcomes[session] = new(true, (facts.ResumeSessionMismatch ? "Claude Code reported a different session than the saved one. Constellate stopped that process and recorded nothing from it."
                    : facts.ProcessOutcome == StandardCliOutcome.NativeFailure && facts.ExitCode is { } code
                        ? $"Claude Code exited with code {code} before it reported the saved session."
                        : "Claude Code was stopped after an unexpected reply, before it reported the saved session.") +
                    (facts.CleanupConfirmed ? "" : " Claude Code cleanup is unconfirmed."));
            else if (resumed && !facts.ResumeConfirmed && facts.ProcessOutcome == StandardCliOutcome.StartUnavailable)
                resumeOutcomes[session] = new(false, "Claude Code could not be started. The saved chat is unchanged.");
            // The thread marks only a process that was started and not refused.
            if (resumed && resumeOutcomes.ContainsKey(session)) ForgetLastContinuation(session);
            // Ended by the owner, or refused by Claude Code: nothing is left to continue.
            if (!facts.SessionLeftOpen)
            {
                if (keptChats.Remove(session)) ClaudeChatResumeRecords.Delete(ChatResumeRoot, Workspace, session);
            }
            else if (keptChats.TryGetValue(session, out var record))
                held = record with { LastExitAt = facts.ExitObservedAt, LastExitCode = facts.ExitObservedAt is null ? null : facts.ExitCode };
        }
        if (held is null) return;
        // The chat stays open, so the ledger gets no end. The observed exit is held privately until the owner ends the chat.
        try { await ClaudeChatResumeRecords.WriteAsync(ChatResumeRoot, held, CancellationToken.None).ConfigureAwait(false); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException) { return; }
        lock (sync) if (keptChats.ContainsKey(session)) keptChats[session] = held;
    }

    private static bool HasUnsettledCommand(ReplayScene scene, string session) =>
        scene.SessionCommands.Values.Where(command => command.Session == session).Any(command =>
        {
            var facts = scene.SessionCommandFacts.Where(fact => fact.Id == command.Id).Select(fact => fact.Fact).ToArray();
            return command.Action == SessionCommandEvent.FollowUp
                ? !facts.Any(fact => fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed or SessionCommandEvent.DispatchSkipped)
                : !facts.Any(fact => fact is SessionCommandEvent.ControlAccepted or SessionCommandEvent.ControlRejected or SessionCommandEvent.DispatchSkipped);
        });
}
