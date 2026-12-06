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
    internal const string Offer = "Claude Code kept its own context for this chat on this machine. " +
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
    internal const string NotStarted = "Claude Code could not be started. The saved chat is unchanged.";
    internal const string Marker = "Claude Code was started again here to continue this chat. " +
        "The messages above are the ledger’s record. Claude Code’s saved context is not shown.";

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
            // What the process reported is read from the workspace. This line covers only a launch that never ran.
            if (!started) _resumeStatus = (session, ChatResumePresentation.NotStarted);
            Refresh(this, EventArgs.Empty);
        });
    }
}
