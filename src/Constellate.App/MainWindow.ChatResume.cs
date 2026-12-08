using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

/// <summary>
/// The exact words for a kept Claude Code chat. They separate two things: what the ledger recorded, which the thread shows,
/// and what Claude Code saved for itself, which it does not. Nothing here says that this chat's model recalls anything: each
/// sentence is what Constellate did or observed. The opt-in's note says what one real Claude Code session showed, with its date
/// (docs/reviews/2026-12-08-chat-resume-real.md).
/// </summary>
internal static class ChatResumePresentation
{
    internal const string OptIn = "Keep this chat so it can be continued after a restart";
    internal const string OptInNote = "This starts Claude Code without --no-session-persistence, so that it can keep this chat. " +
        "Constellate keeps a note of Claude Code’s session id in its private run folder, not in the repository, the ledger or .mind. " +
        "Verified on 8 December 2026 with a real Claude Code session (Claude Code 2.1.337, Haiku): after the workspace was closed and " +
        "opened again, the kept chat answered with a codeword it had been told only in its earlier turn.";
    internal const string Section = "SAVED CHAT";
    internal const string Offer = "This chat was started so that Claude Code keeps its own context for it on this machine. " +
        "Constellate is running no Claude Code process for it now.";
    internal const string LedgerNote = "Resume session starts Claude Code again and asks it to continue that saved chat. " +
        "The messages in Conversation are the ledger’s record, not Claude Code’s saved context.";
    internal const string Resume = "Resume session";
    internal const string Busy = "Another owned session is open. Resume is available after it ends.";
    internal const string Starting = "Starting Claude Code with the saved chat…";
    internal const string Ready = "Claude Code was started with this chat’s saved id and accepts messages. " +
        "It has not yet reported which session it opened.";
    internal const string Confirmed = "Claude Code was started again for this chat and reported the saved session id.";
    internal const string Recall = "Context recall: not verified";
    internal const string Refused = "Claude Code did not resume this chat.";
    internal const string RefusedEarlier = "Resume session was refused in an earlier run of this app. The cause shown then was not kept.";
    internal const string EndUnconfirmed = "The end of this session is not confirmed, so the ledger records none.";
    internal const string NotStarted = "Claude Code could not be started. The saved chat is unchanged.";
    internal const string HistoryKept = "The recorded conversation is kept.";
    internal const string Blocked = "This chat cannot be continued here. A message sent to it has no recorded result, and the end " +
        "of the Claude Code process it was sent to was not observed, so the ledger takes no further turn.";

    /// <summary>The chat's last message has no reply because its process ended first (8 December). The chat goes on in a new turn.</summary>
    internal static string LastUnanswered(string? reason) => "The last message sent to this chat has no reply: " +
        SessionCommandPresentation.EndedBy(reason) + " before a reply was recorded. Resume session starts Claude Code again " +
        "for this chat, and the message can be sent again there.";

    /// <summary>
    /// A message left without a result by a process whose exit was observed after it was sent, in an earlier run of the app or
    /// before this change: Resume session records that its process ended first, then continues the chat.
    /// </summary>
    /// <remarks>It does not say the message was delivered: it may have been saved as its process ended and never given to it, so
    /// it says "sent to, or saved for", as the contract does (8 December).</remarks>
    internal static string EndedEarlier(DateTimeOffset exited) => "A message for this chat has no reply: the Claude Code process " +
        "it was sent to, or saved for, exited " + ReplayTime.Format(exited) + ", before a reply was recorded. Resume session records " +
        "that and starts Claude Code again for this chat.";
    internal const string Incomplete = "Resume did not complete. Whether Claude Code started is not reported. " +
        "Resume session can be tried again.";
    /// <summary>A resume that failed before any process was launched: it is known that Claude Code did not start (8 December).</summary>
    internal const string IncompleteNotStarted = "Resume did not complete. Claude Code was not started. Resume session can be tried again.";
    internal const string KeptChatEnded = "End requested. The exit of this chat’s last Claude Code process was recorded.";
    internal const string KeptChatEndUnconfirmed = "The end was not fully recorded. Use End Session again to confirm it.";
    internal const string Marker = "Claude Code was started again here to continue this chat. " +
        "The messages above are the ledger’s record. Claude Code’s saved context is not shown.";

    internal const string NoKeptChatEnd = "End Session is not offered here: no confirmed exit of this chat’s last Claude Code process is held.";
    internal const string KeptChatEndAfterResume = "It is offered after Resume session.";

    /// <summary>The exit Constellate observed and holds privately while the chat stays open in the ledger.</summary>
    internal static string LastExit(DateTimeOffset at) =>
        "Last Claude Code process exited " + ReplayTime.Format(at) + ". The chat is kept, so the ledger records no end.";

    /// <summary>A settled exit that is held for a chat which is refused or asked to end, and is not in the ledger.</summary>
    internal static string LastExitHeld(DateTimeOffset at) =>
        "Last Claude Code process exited " + ReplayTime.Format(at) + ". That exit is not in the ledger. End Session records it.";

    /// <summary>An exit that was seen while the cleanup of its process was not confirmed. It is shown and never recorded as an end.</summary>
    internal static string LastExitUnconfirmed(DateTimeOffset at, int code) =>
        "Last Claude Code process exited " + ReplayTime.Format(at) + " with code " + code +
        ". Its cleanup is unconfirmed, so the ledger records no end.";

    /// <summary>The Inspector's line about the exit of an owned session's process, from the ledger or from the private record.</summary>
    internal static string ExitLine(DateTimeOffset? ended, KeptChatExit? held) =>
        ended is { } recorded ? "Process exited " + ReplayTime.Format(recorded)
        : held is not { At: { } at } ? "Process exit not reported"
        : !held.Settled ? LastExitUnconfirmed(at, held.Code ?? 0)
        : held.Open ? LastExit(at) : LastExitHeld(at);

    /// <summary>
    /// Why a continued process was not accepted, in the words of what was observed. It promises nothing about what
    /// Claude Code did with a session of its own.
    /// </summary>
    internal static string RefusalCause(ClaudeBriefResult facts) =>
        (facts.ResumeSessionMismatch
            ? "Claude Code opened a different session than the saved one." + (facts.MessageWritten
                ? " Your message had already been sent to it. Constellate stopped that process and recorded none of its reply."
                : " Constellate stopped that process.")
            : (facts.ResumeFrameRefused ? "Claude Code sent output that Constellate did not accept, before the saved session was confirmed."
                : facts is { ProcessOutcome: StandardCliOutcome.NativeFailure, ExitCode: { } failed }
                    ? $"Claude Code exited with code {failed} before it reported the saved session."
                : facts is { ProcessOutcome: StandardCliOutcome.InvalidProtocol, ExitCode: 0 }
                    ? "Claude Code exited with code 0 before it reported the saved session."
                : "Claude Code’s process ended before it reported the saved session.") + " Constellate started nothing in its place.") +
        (facts.CleanupConfirmed ? "" : " Claude Code cleanup is unconfirmed.");

    internal static string Closed(DateTimeOffset requested) =>
        "Session closed. End requested " + ReplayTime.Format(requested, seconds: true) + ". " + HistoryKept;
}

public sealed partial class MainWindow
{
    private (string Session, string Message)? _resumeStatus;

    /// <summary>Shown only live: a recording and the archive offer nothing that starts a process.</summary>
    private void RenderChatResume(SessionNode session)
    {
        if (_controller.IsReplay || BrowsingArchive || _workspace is not { } workspace || workspace.ChatResume(session) is not { } view) return;
        Section(ChatResumePresentation.Section);
        switch (view.State)
        {
            case ChatResumeState.Available:
                Detail(ChatResumePresentation.Offer, name: "ChatResumeOffer");
                Detail(ChatResumePresentation.LedgerNote, name: "ChatResumeLedgerNote");
                // What the record says of the chat (a message its last process left without a reply, 8 December), then what this
                // window saw of an earlier press of Resume session.
                if (view.Detail is { } note) Detail(note, name: "ChatResumeStatus");
                if (_resumeStatus is { } status && status.Session == session.Id && status.Message != view.Detail)
                    Detail(status.Message, name: view.Detail is null ? "ChatResumeStatus" : "ChatResumeAttempt");
                var available = workspace.CanResumeChat(session);
                if (!available && workspace.OwnedBriefLiveStatus is not null) Detail(ChatResumePresentation.Busy, name: "ChatResumeBusy");
                var resume = ActionButton(ChatResumePresentation.Resume, () => ResumeChat(workspace, session));
                resume.Name = "ResumeOwnedChat";
                resume.Tag = session.Id;
                resume.IsEnabled = available && !_actionPending;
                _details.Children.Add(resume);
                break;
            case ChatResumeState.Blocked:
                Detail(ChatResumePresentation.Blocked, name: "ChatResumeStatus");
                break;
            case ChatResumeState.Starting:
                Detail(ChatResumePresentation.Starting, name: "ChatResumeStatus");
                break;
            case ChatResumeState.Ready:
                Detail(ChatResumePresentation.Ready, name: "ChatResumeStatus");
                Detail(ChatResumePresentation.Recall, name: "ChatResumeRecall");
                break;
            case ChatResumeState.Confirmed:
                Detail(ChatResumePresentation.Confirmed, name: "ChatResumeStatus");
                Detail(ChatResumePresentation.Recall, name: "ChatResumeRecall");
                break;
            case ChatResumeState.Refused:
                Detail(ChatResumePresentation.Refused, name: "ChatResumeStatus");
                if (view.Detail is { } cause) Detail(cause, name: "ChatResumeCause");
                if (view.EndUnconfirmed) Detail(ChatResumePresentation.EndUnconfirmed, name: "ChatResumeEndUnconfirmed");
                Detail(ChatResumePresentation.HistoryKept, name: "ChatResumeHistory");
                break;
        }
    }

    /// <summary>A session the owner ended stays readable and says that it is closed.</summary>
    private void RenderConversationClosed(SessionNode session)
    {
        if (session.Ended is not null && _controller.Scene.SessionEndRequests.TryGetValue(session.Id, out var requested))
            Detail(ChatResumePresentation.Closed(requested), name: "ConversationClosed");
    }

    /// <summary>End Session for a kept chat that has no running process. It starts none.</summary>
    private void RenderKeptChatEnd(LiveWorkspaceSession workspace, SessionNode session)
    {
        if (!workspace.CanEndKeptChat(session))
        {
            // A kept chat whose last process left no settled exit cannot be ended from here. The Inspector says why.
            if (!BrowsingArchive && workspace.KeptChatLastExit(session) is { Settled: false })
                Detail(workspace.ChatResume(session) is { State: ChatResumeState.Available }
                    ? ChatResumePresentation.NoKeptChatEnd + " " + ChatResumePresentation.KeptChatEndAfterResume
                    : ChatResumePresentation.NoKeptChatEnd, name: "KeptChatNoEnd");
            return;
        }
        var end = ActionButton("End Session", () =>
        {
            if (_windowClosed || !_endBriefAction.IsCompleted || !workspace.CanEndKeptChat(session)) return;
            Task ended;
            try { ended = workspace.EndKeptChatAsync(session, _windowLifetime.Token); }
            catch (InvalidOperationException)
            {
                _endBriefStatus = (session.Id, "This session is no longer available to end.");
                Refresh(this, EventArgs.Empty);
                return;
            }
            _views[_controller.View].Focus(Avalonia.Input.NavigationMethod.Tab);
            _endBriefStatus = (session.Id, "Recording the end request…");
            _endBriefAction = PresentKeptChatEndAsync(session.Id, ended);
            Refresh(this, EventArgs.Empty);
        });
        end.Name = "EndKeptChat";
        end.IsEnabled = _endBriefAction.IsCompleted;
        _details.Children.Add(end);
    }

    private async Task PresentKeptChatEndAsync(string session, Task ended)
    {
        var status = ChatResumePresentation.KeptChatEnded;
        try { await ended.ConfigureAwait(false); }
        catch (Exception error) when (error is not OutOfMemoryException) { status = ChatResumePresentation.KeptChatEndUnconfirmed; }
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed) return;
            _endBriefStatus = (session, status);
            Refresh(this, EventArgs.Empty);
        });
    }

    private Control ConversationResumeMarker()
    {
        var marker = new TextBlock
        {
            Name = "ConversationResumeMarker", Text = ChatResumePresentation.Marker, FontSize = 11, Foreground = Night.Muted,
            TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center
        };
        _details.Children.Add(marker);
        return marker;
    }

    private void ResumeChat(LiveWorkspaceSession workspace, SessionNode session)
    {
        if (_windowClosed || _actionPending || !workspace.CanResumeChat(session)) return;
        Task<OwnedBriefOutcome> resumed;
        try { resumed = workspace.ResumeChatAsync(session, _windowLifetime.Token); }
        catch (InvalidOperationException)
        {
            Refresh(this, EventArgs.Empty);
            return;
        }
        _resumeStatus = null;
        _ = PresentResumeAsync(session.Id, resumed);
        // The thread and its reply box are where the continued chat is used.
        OpenConversation(session);
        Refresh(this, EventArgs.Empty);
    }

    private async Task PresentResumeAsync(string session, Task<OwnedBriefOutcome> resumed)
    {
        string? failed = null;
        try { await resumed.ConfigureAwait(false); }
        catch (OwnedProcessNotStartedException) { failed = ChatResumePresentation.IncompleteNotStarted; }
        catch (Exception error) when (error is not OutOfMemoryException) { failed = ChatResumePresentation.Incomplete; }
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed) return;
            // What a process reported is read from the workspace. This line covers a resume that ended with no such report.
            if (failed is not null) _resumeStatus = (session, failed);
            ResumeSendSettled(session, failed);
            Refresh(this, EventArgs.Empty);
        });
    }
}
