using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

/// <summary>
/// The words of the message box at the foot of the Conversation (8 December, finding 10). The button names what it does before it
/// is pressed; the line under the box says why that is what it does. Nothing here says a message was delivered or answered.
/// </summary>
internal static class ChatBoxPresentation
{
    internal const string Send = "Send";
    internal const string ResumeAndSend = "Resume and send";
    internal const string StartAndSend = "Start session and send";

    internal const string ResumeOffer = "Resume and send starts it again on this chat and sends your message.";
    internal const string Resuming = "Starting Claude Code with the saved chat. Your message is sent as the next turn when it is ready.";
    internal const string Ending = "Claude Code’s process for this session is ending. Your message stays in the box.";
    internal const string Starting = "Claude Code is starting. Your message can be sent once its first turn has ended.";
    /// <summary>A coding session started without Bash: its test-command guard did not answer as it must before the launch (8 December).</summary>
    internal const string TestsOff = "Running tests is off for this session: the test-command guard did not start.";
    internal const string NotSent = "Your message was not sent; it is still in the box.";
    internal const string ResumeEndedFirst = "Claude Code’s process ended before it took your message.";
    internal const string StartRefused = "No session was started: the message is not a valid instruction. It is still in the box.";
    internal const string StartNotStarted = "The new session did not start: Claude Code was not started. Your message is still in the box.";
    internal const string StartUnconfirmed = "Whether the new session started is not reported. Your message is still in the box.";
    /// <summary>Words typed in the box of a session that never started, now in this box (8 December, U3's check, item d).</summary>
    internal const string CarriedDraft = "The new session did not start. What you typed for it is in this box.";

    /// <summary>The line the Conversation shows for a session whose start the ledger does not hold yet (8 December, finding 11).</summary>
    internal static string Waiting(TimeSpan waited) =>
        "Starting Claude Code… " + ((int)Math.Max(0, waited.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture) + " s";

    /// <summary>
    /// Why the session's Claude Code is not running, in plain words (8 December, U3's check, items a and c): the idle limit, the
    /// hard cap, a stop so that another session could start, another stop, or an exit, as this run of the app observed it, with
    /// the limit it reached. A process this run did not see end is only said not to be running.
    /// </summary>
    internal static string Ended(OwnedProcessEnd? end) => end switch
    {
        { Kind: OwnedProcessEndKind.IdleLimit } => "Its Claude Code stopped after " + Span(end.Limit) + " with no new message.",
        { Kind: OwnedProcessEndKind.LongestLimit } => "Its Claude Code stopped at its " + Span(end.Limit, adjective: true) + " limit.",
        { Kind: OwnedProcessEndKind.StoppedForAnother } => "Its Claude Code was stopped so that another session could start.",
        { Kind: OwnedProcessEndKind.Stopped } => "Constellate stopped its Claude Code.",
        { Kind: OwnedProcessEndKind.Exited, ExitCode: int code } when code != 0 => "Its Claude Code exited with code " +
            code.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".",
        { Kind: OwnedProcessEndKind.Exited } => "Its Claude Code exited.",
        _ => "Its Claude Code is not running."
    };

    /// <summary>A limit in whole minutes, as said: "15 minutes", "1 minute", "2 hours"; as an adjective "2-hour", "90-minute".</summary>
    internal static string Span(TimeSpan limit, bool adjective = false)
    {
        var minutes = (int)Math.Round(limit.TotalMinutes);
        var (count, unit) = minutes >= 60 && minutes % 60 == 0 ? (minutes / 60, "hour") : (minutes, "minute");
        var number = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return adjective ? number + "-" + unit : number + " " + unit + (count == 1 ? "" : "s");
    }

    internal static string Why(ChatBoxWhy why) => why switch
    {
        ChatBoxWhy.ProcessEnded => Ended(null),
        ChatBoxWhy.SessionEnded => "This session was ended.",
        ChatBoxWhy.ChatHeld => "This chat takes no further turn: a message sent to it has no recorded result.",
        ChatBoxWhy.ResumeRefused => "Claude Code did not resume this chat.",
        ChatBoxWhy.Busy => "Another Claude Code session is open here. Your message stays in the box until it ends.",
        ChatBoxWhy.CleanupUnconfirmed => "Claude Code cleanup is unconfirmed, so no session starts in this run of the app. Your message stays in the box.",
        ChatBoxWhy.NotLive => "The live ledger is not available. Your message stays in the box.",
        ChatBoxWhy.TaskFinished => "This task has a recorded outcome, so no session starts on it.",
        ChatBoxWhy.TaskArchived => "This task is archived. Restore it to start a session on it.",
        _ => ""
    };

    /// <summary>What Start session and send does, with how the new session is launched.</summary>
    internal static string StartOffer(ChatLaunchSettings settings, bool configuredRoute) =>
        "Start session and send starts a new session on this task with your message as its instruction (" +
        (configuredRoute ? "the configured Bitdeer model" : settings.Model == ClaudeBriefModel.Haiku ? "Haiku" : "Sonnet") +
        (settings.RuleReadOnly ? " · shared rules only" : " · may change files") + (settings.KeepChat ? " · chat kept" : "") +
        (settings.Known ? "" : " · the start form’s defaults") + ").";

    /// <summary>Why the box's session has no process: why its process ended, when that was seen, or why else.</summary>
    private static string Reason(ChatBoxState box) => box.Why == ChatBoxWhy.ProcessEnded ? Ended(box.Ended) : Why(box.Why);

    /// <summary>The line under the box for a session with no process, or whose process cannot take a message now.</summary>
    internal static string Status(ChatBoxState box, bool configuredRoute) => box.Kind switch
    {
        ChatBoxKind.Ending => Ending,
        ChatBoxKind.Resume => Reason(box) + " " + (box.CanAct ? ResumeOffer : Why(box.Blocker)),
        ChatBoxKind.StartInTask => Reason(box) + " " + (box.CanAct ? StartOffer(box.Settings!, configuredRoute) : Why(box.Blocker)),
        ChatBoxKind.Unavailable => Reason(box) + " " + Why(box.Blocker),
        _ => ""
    };
}

public sealed partial class MainWindow
{
    // A message the box sends once the chat it resumed is ready; Posted once its send is on its way.
    private (string Session, string Text, bool Posted)? _resumeSend;
    // A session the box started on a task, from the session it was typed in, with the words it was given.
    private (string Session, string From, string Text)? _chatStart;
    private (string Session, string Message)? _chatBoxStatus;
    private DispatcherTimer? _waitingTimer;
    private TextBlock? _conversationWaiting;

    /// <summary>Resume and send: the one visible thing the box does for a kept chat with no process.</summary>
    private void ResumeAndSend(LiveWorkspaceSession workspace, SessionNode session, string text)
    {
        if (_windowClosed || _actionPending || _resumeSend is not null || !workspace.CanResumeChat(session)) return;
        Task<OwnedBriefOutcome> resumed;
        try { resumed = workspace.ResumeChatAsync(session, _windowLifetime.Token); }
        catch (InvalidOperationException)
        {
            Refresh(this, EventArgs.Empty);
            return;
        }
        _chatBoxStatus = null;
        _resumeStatus = null;
        _resumeSend = (session.Id, text, false);
        RunLog.Info("chat", "resume-and-send", "The message box resumed a kept chat to send a message.", ("session", session.Id));
        _ = PresentResumeAsync(session.Id, resumed);
        Refresh(this, EventArgs.Empty);
    }

    /// <summary>
    /// Sends the message Resume and send holds once the continued process accepts it, as the next turn, exactly as the box's Send
    /// does. Before anything else in a refresh, so that the owner's message is the next turn.
    /// </summary>
    private void AdvanceResumeSend()
    {
        if (_resumeSend is not { Posted: false } pending || _windowClosed || _workspace is not { } owner || !_sessionCommandAction.IsCompleted ||
            _controller.IsReplay || !_controller.Scene.Sessions.TryGetValue(pending.Session, out var session) ||
            !owner.OwnedBriefControls(session).Activity.CanFollowUp) return;
        _resumeSend = pending with { Posted = true };
        Dispatcher.UIThread.Post(() =>
        {
            if (_resumeSend is not { Posted: true } posted || posted.Session != pending.Session) return;
            _resumeSend = null;
            if (_windowClosed) return;
            if (SubmitOwnedCommand(owner, session, posted.Text, retry: false, keepChatFocus: true) is null)
                _chatBoxStatus = (session.Id, ChatBoxPresentation.NotSent);
            Refresh(this, EventArgs.Empty);
        });
    }

    /// <summary>The resumed process has ended: a message still held for it was never sent, and says so; its words stay in the box.</summary>
    private void ResumeSendSettled(string session, string? failed)
    {
        if (_resumeSend is not { Posted: false } pending || pending.Session != session) return;
        _resumeSend = null;
        _chatBoxStatus = (session, (failed ?? ChatBoxPresentation.ResumeEndedFirst) + " " + ChatBoxPresentation.NotSent);
    }

    /// <summary>Start session and send: a new session on the task of a session no process can take a message for.</summary>
    private void StartFromChat(LiveWorkspaceSession workspace, SessionNode session, string text)
    {
        if (_windowClosed || _actionPending || _chatStart is not null) return;
        OwnedBriefRequest request;
        try { request = workspace.CaptureChatSession(session, text); }
        catch (Exception error) when (error is InvalidOperationException or MindStoreException)
        {
            _chatBoxStatus = (session.Id, error is MindStoreException ? ChatBoxPresentation.StartRefused : ChatBoxPresentation.NotSent);
            Refresh(this, EventArgs.Empty);
            return;
        }
        _chatBoxStatus = null;
        _chatStart = (request.Task.SessionId, session.Id, text);
        _latestBriefRequest = request.Task.SessionId;
        RunLog.Info("chat", "start-and-send", "The message box started a session on the task of a session with no process.",
            ("from", session.Id), ("session", request.Task.SessionId), ("task", request.Task.TaskId));
        _briefStatus = "Saving this session's instruction and starting Claude Code…";
        // The Conversation follows the new session at once: its instruction, and what it waits for.
        _conversationSession = request.Task.SessionId;
        _conversationSelectedRow = null;
        _briefAction = PresentBriefAsync(workspace, request, chatFrom: session.Id);
        Refresh(this, EventArgs.Empty);
    }

    /// <summary>Once the session the box started is in the ledger, its first turn has the words: the box they were typed in lets them go.</summary>
    private void AdvanceChatStart()
    {
        if (_chatStart is not { } start || !_controller.Scene.Sessions.ContainsKey(start.Session)) return;
        if (_followUpDrafts.GetValueOrDefault(start.From) == start.Text) _followUpDrafts.Remove(start.From);
        _chatStart = null;
    }

    /// <summary>The launch of the session the box started has ended. If its start was never recorded, the words go back where they were.</summary>
    private void ChatStartSettled(string started, bool notStarted)
    {
        if (_chatStart is not { } start || start.Session != started) return;
        if (_controller.Scene.Sessions.ContainsKey(started))
        {
            AdvanceChatStart();
            return;
        }
        _chatStart = null;
        _chatBoxStatus = (start.From, notStarted ? ChatBoxPresentation.StartNotStarted : ChatBoxPresentation.StartUnconfirmed);
        if (_conversationSession == started) _conversationSession = start.From;
    }

    /// <summary>
    /// Words typed in the box of a session that never started (8 December, U3's check, item d): they go to the box of the session the
    /// Conversation shows now, after what that box already holds, or, when it shows none yet, to the next one it shows. Never lost.
    /// </summary>
    private void CarryDraft(string typed, bool say)
    {
        if (_conversationSession is { } shown && _controller.Scene.Sessions.ContainsKey(shown)) MergeDraft(shown, typed, say);
        else _carriedDraft = _carriedDraft is null ? typed : _carriedDraft + "\n\n" + typed;
    }

    private void MergeDraft(string session, string typed, bool say)
    {
        var held = _followUpDrafts.GetValueOrDefault(session, "");
        _followUpDrafts[session] = string.IsNullOrWhiteSpace(held) || held == typed ? typed : held + "\n\n" + typed;
        if (say) _chatBoxStatus = (session, ChatBoxPresentation.CarriedDraft);
    }

    /// <summary>
    /// A session whose start the ledger does not hold yet (8 December, finding 11): its words at once, as typed and whether they are
    /// saved, and a line that says what it waits for, counting the seconds. Nothing of the session itself is drawn: none was recorded.
    /// </summary>
    private void RenderStartingConversation(StartingSession starting, Button switchThread)
    {
        var scene = _controller.Scene;
        Detail("Claude Code · " + (starting.Continues ? "new session on this task" : "new session") + " · starting", name: "ConversationSessionLabel");
        _details.Children.Add(switchThread);
        var saved = starting.Continues ? scene.TaskContinuations.ContainsKey(starting.Session) : scene.TaskBriefs.ContainsKey(starting.Task);
        var caption = saved ? "Saved" : "Saving…";
        if (starting.Continues)
        {
            if (scene.TaskBriefs.TryGetValue(starting.Task, out var brief)) Bubble("Task brief", brief, "ConversationBrief");
            Bubble("You · instruction for this session", starting.Words, "ConversationInstruction", caption);
        }
        else Bubble("Task brief", starting.Words, "ConversationBrief", caption);
        var waiting = new TextBlock
        {
            Name = "ConversationWaiting", Text = ChatBoxPresentation.Waiting(starting.Waited), FontSize = 11, Foreground = Night.Muted,
            TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center
        };
        _details.Children.Add(waiting);
        _conversationWaiting = waiting;
        if (_waitingTimer is null)
        {
            _waitingTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _waitingTimer.Tick += (_, _) => TickWaiting();
        }
        _waitingTimer.Start();
    }

    /// <summary>Counts the seconds on the waiting line; once the session is in the ledger, or its launch ended, draws what is known now.</summary>
    private void TickWaiting()
    {
        if (!_windowClosed && _conversationWaiting is { Parent: not null } line && !_controller.IsReplay &&
            _workspace?.Starting is { } starting && starting.Session == _conversationSession)
        {
            line.Text = ChatBoxPresentation.Waiting(starting.Waited);
            return;
        }
        _waitingTimer?.Stop();
        var shown = _conversationWaiting is { Parent: not null };
        _conversationWaiting = null;
        if (!_windowClosed && shown) Refresh(this, EventArgs.Empty);
    }

    /// <summary>The box's button and the line under it, for the session shown; null when no box is shown.</summary>
    private (string Button, string Status)? ChatBoxFace(SessionNode? session, StartingSession? starting)
    {
        if (_workspace is not { } owner) return null;
        if (session is null) return starting is null ? null : (ChatBoxPresentation.Send, ChatBoxPresentation.Starting);
        var box = owner.ChatBox(session);
        var note = _chatBoxStatus is { } held && held.Session == session.Id ? held.Message + " " : "";
        switch (box.Kind)
        {
            case ChatBoxKind.None:
                return null;
            case ChatBoxKind.Running:
                var controls = owner.OwnedBriefControls(session);
                // A session started without Bash says why, before what the box waits for.
                var testsOff = owner.TestsOff(session) ? ChatBoxPresentation.TestsOff + " " : "";
                return (ChatBoxPresentation.Send, testsOff + (_sessionCommandStatus is { } status && status.Session == session.Id ? status.Message :
                    _resumeSend is { } pending && pending.Session == session.Id ? ChatBoxPresentation.Resuming :
                    note.Length > 0 ? note.TrimEnd() :
                    controls.CanRetry ? "Confirm the original request to continue." :
                    controls.Activity.CanFollowUp ? "Ready" : "Waiting for Claude"));
            default:
                return (box.Kind switch
                {
                    ChatBoxKind.Resume => ChatBoxPresentation.ResumeAndSend,
                    ChatBoxKind.StartInTask => ChatBoxPresentation.StartAndSend,
                    _ => ChatBoxPresentation.Send
                }, note + ChatBoxPresentation.Status(box, owner.UsesClaudeBitdeerRoute));
        }
    }

    /// <summary>Whether the box's button does what it names now, for this session.</summary>
    private bool ChatBoxCanSend(LiveWorkspaceSession owner, SessionNode session) => owner.ChatBox(session) switch
    {
        { Kind: ChatBoxKind.Running } => _resumeSend is null && owner.OwnedBriefControls(session).Activity.CanFollowUp,
        { Kind: ChatBoxKind.Resume or ChatBoxKind.StartInTask, CanAct: true } => !_actionPending && _resumeSend is null && _chatStart is null,
        _ => false
    };
}
