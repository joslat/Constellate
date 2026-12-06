using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>
/// The exact words for a kept Claude Code chat. They separate two things: what the ledger recorded, which the thread shows,
/// and what Claude Code saved for itself, which it does not. Nothing here says that a model recalls anything.
/// </summary>
internal static class ChatResumePresentation
{
    internal const string OptIn = "Keep this chat so it can be continued after a restart";
    internal const string OptInNote = "Claude Code keeps this chat’s context on this machine so that it can be continued after the app restarts. " +
        "Constellate notes only where to find it, in its private run folder. " +
        "None of that context is written to the repository, the ledger or .mind.";
    internal const string Section = "SAVED CHAT";
    internal const string Offer = "This chat was started so that Claude Code keeps its own context for it on this machine. " +
        "Constellate is running no Claude Code process for it now.";
    internal const string LedgerNote = "Resume session starts Claude Code again on this session with that saved context. " +
        "The messages in Conversation are the ledger’s record, not Claude Code’s saved context.";
    internal const string Resume = "Resume session";
    internal const string Busy = "Another owned session is open. Resume is available after it ends.";
    internal const string Starting = "Starting Claude Code with the saved chat…";
    internal const string Ready = "Claude Code was started with this chat’s saved id and accepts messages. " +
        "It reports which session it opened when the first message is sent.";
    internal const string Confirmed = "This chat was continued with Claude Code’s saved context. Claude Code reported the saved session id.";
    internal const string Recall = "Context recall: not verified";
    internal const string Refused = "Claude Code did not resume this chat. No new chat was started in its place.";
    internal const string HistoryKept = "The recorded conversation is kept.";
    internal const string Blocked = "This chat cannot be continued here. A message sent to it has no recorded result, " +
        "and the ledger takes no further turn after that.";
    internal const string Incomplete = "Resume did not complete. Whether Claude Code started is not reported. " +
        "Resume session can be tried again.";
    internal const string KeptChatEnded = "End requested. The exit of this chat’s last Claude Code process was recorded.";
    internal const string KeptChatEndUnconfirmed = "The end was not fully recorded. Use End Session again to confirm it.";
    internal const string Marker = "Claude Code was started again here to continue this chat. " +
        "The messages above are the ledger’s record. Claude Code’s saved context is not shown.";

    /// <summary>The exit Constellate observed and holds privately while the chat stays open in the ledger.</summary>
    internal static string LastExit(DateTimeOffset at) =>
        "Last Claude Code process exited " + ReplayTime.Format(at) + ". The chat is kept, so the ledger records no end.";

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
                if ((view.Detail ?? (_resumeStatus is { } status && status.Session == session.Id ? status.Message : null)) is { } note)
                    Detail(note, name: "ChatResumeStatus");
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
        if (!workspace.CanEndKeptChat(session)) return;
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
            TextWrapping = TextWrapping.Wrap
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
        var started = true;
        try { await resumed.ConfigureAwait(false); }
        catch (Exception error) when (error is not OutOfMemoryException) { started = false; }
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed) return;
            // What a process reported is read from the workspace. This line covers a resume that ended with no such report.
            if (!started) _resumeStatus = (session, ChatResumePresentation.Incomplete);
            Refresh(this, EventArgs.Empty);
        });
    }
}
