using Constellate.Contracts;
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
        lock (sync) return CanStartBrief && ChatResume(session) is { State: ChatResumeState.Available };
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
            var started = Task.Run(() => RunBriefAsync(null, record, brief, interaction, stop.Token, ct), CancellationToken.None);
            return latestBrief = started;
        }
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

    private void SettleKeptChat(string session, bool resumed, ClaudeBriefResult facts)
    {
        lock (sync)
        {
            if (facts.ResumeRefused)
                resumeOutcomes[session] = new(true, (facts.ResumeSessionMismatch ? "Claude Code reported a different session than the saved one."
                    : facts.ExitCode is { } code ? $"Claude Code exited with code {code} before it reported the saved session."
                    : "Claude Code stopped before it reported the saved session.") +
                    (facts.CleanupConfirmed ? "" : " Claude Code cleanup is unconfirmed."));
            else if (resumed && !facts.ResumeConfirmed && facts.ProcessOutcome == StandardCliOutcome.StartUnavailable)
                resumeOutcomes[session] = new(false, "Claude Code could not be started. The saved chat is unchanged.");
            // The thread marks only a process that was started and not refused.
            if (resumed && resumeOutcomes.ContainsKey(session) && chatContinuations.FindLastIndex(item => item.Session == session) is var last and >= 0)
                chatContinuations.RemoveAt(last);
            // Ended by the owner, or refused by Claude Code: nothing is left to continue.
            if (!facts.SessionLeftOpen && keptChats.Remove(session))
                ClaudeChatResumeRecords.Delete(ChatResumeRoot, Workspace, session);
        }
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
