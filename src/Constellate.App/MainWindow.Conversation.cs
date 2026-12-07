using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private string? _conversationSession;
    private bool _chooseConversation;
    private long? _conversationClock;
    private long _conversationNavigation;
    private (SceneKind Kind, string Id)? _conversationSelectedRow;
    private Border _conversationFoot = null!;
    private readonly TextBox _conversationInput = new()
    {
        Name = "OwnedFollowUpInput", PlaceholderText = "Message this session", AcceptsReturn = true,
        MinHeight = 58, MaxHeight = 138, MaxLength = ContractLimits.MaxTaskBriefLength, TextWrapping = TextWrapping.Wrap
    };
    private readonly Button _conversationSend = new() { Name = "SendOwnedFollowUp", Content = "Send", HorizontalAlignment = HorizontalAlignment.Right };
    private readonly TextBlock _conversationStatus = new() { Name = "ConversationStatus", FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap };

    private Border BuildConversationComposer()
    {
        AutomationProperties.SetName(_conversationInput, "Message this session");
        _conversationInput.TextChanged += (_, _) =>
        {
            if (_conversationSession is { } id) _followUpDrafts[id] = _conversationInput.Text ?? "";
            RefreshConversationSend();
        };
        _conversationInput.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None && _conversationSend.IsEnabled)
            {
                e.Handled = true;
                SendConversationMessage();
            }
        };
        _conversationSend.Click += (_, _) => SendConversationMessage();
        return Surface(new StackPanel { Margin = new Thickness(16,10), Spacing = 8, Children =
            { _conversationInput, _conversationStatus, _conversationSend } }, Night.Panel, new Thickness(0,1,0,0));
    }

    /// <summary>
    /// Opens the session's Conversation: at its top, or, given a row (the turn selected in the Timeline, the Workspace, Memory
    /// or the Inspector), with that row marked selected and scrolled into view.
    /// </summary>
    private void OpenConversation(SessionNode session, (SceneKind Kind, string Id)? at = null)
    {
        _conversationSession = session.Id;
        _chooseConversation = false;
        _conversationSelectedRow = null;
        RevealInspector();
        _detailsScroll.Transitions = null;
        _detailsScroll.Offset = default;
        if (at is { } row) _controller.OpenConversationAt(session.Id, row);
        else
        {
            _controller.SetTab(InspectorTab.Conversation);
            _detailsScroll.Offset = default;
        }
        _tabs[InspectorTab.Conversation].Focus(NavigationMethod.Tab);
    }

    private void RenderConversation()
    {
        if (_controller.View == ReplayView.Presence) Section("PRESENCE · READ-ONLY");
        var scene = _controller.Scene;
        var jump = _controller.ConversationSelection is { } selection && selection.Navigation == _controller.NavigationVersion &&
            selection.Navigation != _conversationNavigation;
        if (jump && _controller.ConversationSelection is { } target)
        {
            _conversationNavigation = target.Navigation;
            _conversationSession = target.Session;
            _conversationSelectedRow = target.Row;
            _chooseConversation = false;
        }
        var followHistory = _controller.IsReplay && _conversationClock is { } prior && prior != scene.Seq && !jump;
        _conversationClock = scene.Seq;
        var available = scene.Sessions.Values.OrderByDescending(item => item.Started).ToArray();
        if (_conversationSession is null && !_chooseConversation)
        {
            _conversationSession = available.FirstOrDefault(item => item.Id == _controller.LedgerSelection)?.Id ??
                available.FirstOrDefault(item => _workspace?.OwnsActiveConversation(item) == true)?.Id ??
                (available.Length == 1 ? available[0].Id : null);
        }
        if (_chooseConversation || _conversationSession is null)
        {
            DetailTitle("Choose a session");
            if (available.Length == 0) Detail("Sessions appear here when they start or when you load a recording.");
            foreach (var option in available)
                _details.Children.Add(ActionButton(ConversationLabel(option), () => OpenConversation(option)));
            return;
        }

        var switchThread = ActionButton("Switch session…", () =>
        {
            _chooseConversation = true;
            Refresh(this, EventArgs.Empty);
            _tabs[InspectorTab.Conversation].Focus(NavigationMethod.Tab);
        });
        switchThread.Name = "SwitchConversationSession";
        if (!scene.Sessions.TryGetValue(_conversationSession, out var session))
        {
            Detail("This session has not appeared at the selected time.");
            _details.Children.Add(switchThread);
            if (followHistory)
            {
                _conversationSelectedRow = null;
                ScrollConversation();
            }
            return;
        }
        Detail(ConversationLabel(session), name: "ConversationSessionLabel");
        if (_controller.IsReplay) Detail("Read-only at this point in history.");
        _details.Children.Add(switchThread);

        var lines = new List<(long Sequence, (SceneKind Kind, string Id) Key, Func<Control> Render)>();
        var ownsSession = _workspace?.OwnsActiveConversation(session) == true;
        var userAuthor = ownsSession ? "You" : "Recorded author";
        var commands = scene.SessionCommands.Values.Where(command => command.Session == session.Id && command.Text is not null)
            .ToDictionary(command => command.Source, StringComparer.Ordinal);
        if (session.Task is { } task && scene.TaskBriefs.TryGetValue(task, out var brief))
            lines.Add((0, (SceneKind.TaskCreated, task), () => Bubble("Task brief", brief, "ConversationBrief")));
        // A session that continued the task was told its own instruction; the task's brief above stays as written.
        if (scene.TaskContinuations.GetValueOrDefault(session.Id) is { } continued && continued.Task == session.Task)
            lines.Add((continued.Sequence, (SceneKind.TaskContinued, session.Id),
                () => Bubble(userAuthor + " · instruction for this session", continued.Instruction, "ConversationInstruction")));
        var turns = MemorySearchPresentation.Sources(_controller.Document, scene.Seq)
            .Where(turn => turn.Session == session.Id && turn.Kind == SceneKind.TurnEnded).ToArray();
        var replyIds = turns.Select(turn => turn.InteractionId).ToHashSet(StringComparer.Ordinal);
        foreach (var turn in turns)
        {
            var author = turn.Author == "claude-code" ? "Claude Code" : turn.Author == "you" ? userAuthor : turn.Author;
            lines.Add((turn.Sequence, (SceneKind.TurnEnded, turn.InteractionId), () => Bubble(author, turn.Text, "ConversationReply")));
        }
        foreach (var item in _controller.Document.ProjectedEvents.TakeWhile(item => item.Seq <= scene.Seq))
        {
            if (commands.TryGetValue(item.SourceId, out var command))
            {
                var facts = scene.SessionCommandFacts.Where(fact => fact.Id == command.Id).ToArray();
                var status = facts.LastOrDefault(fact => fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed)?.Fact;
                var echoed = facts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho);
                var skipped = facts.Any(fact => fact.Fact == SessionCommandEvent.DispatchSkipped);
                var author = !command.ByOverseer ? userAuthor : echoed ?
                    ownsSession ? "Overseer · sent on your behalf" : "Overseer · sent on the operator’s behalf" : "Overseer";
                // Sent with no click under the owner's workspace permission (7 December): which one, and its place under the cap.
                if (echoed && command.OverseerPlan is { Grant: not null } underGrant)
                    author += (ownsSession ? " · under your workspace permission · " : " · under the workspace permission · ") +
                        underGrant.Ordinal + " of " + underGrant.Cap;
                var caption = skipped ? "Request skipped before dispatch" : status is not null ? SessionCommandPresentation.Fact(status) :
                    echoed ? "Delivered · reply pending" : "Requested · delivery unconfirmed";
                if (status is not null && !replyIds.Contains("claude-reply:" + command.Id.ToString("N"))) caption += " · reply text unavailable";
                lines.Add((item.Seq, (SceneKind.SessionCommandRequested, command.Source), () => Bubble(author, command.Text!, "RecordedFollowUpText", caption)));
            }
            if (item.Kind == SceneKind.CheckRecorded && item.Payload.TryGetProperty("Check", out var checkPayload) &&
                checkPayload.TryGetProperty("id", out var checkId) && checkId.GetString() is { } key && scene.Checks.GetValueOrDefault(key) is { } check &&
                scene.Artifacts.GetValueOrDefault(check.Artifact)?.Session == session.Id)
                lines.Add((item.Seq, (SceneKind.CheckRecorded, check.Id), () => Link(ReplayLabels.Result(check), check.Id, SceneKind.CheckRecorded)));
        }
        foreach (var file in scene.Artifacts.Values.Where(file => file.Session == session.Id))
            lines.Add((file.ObservationSequence, (SceneKind.FileWritten, file.Id), () => Link(file.Path, file.Id, SceneKind.FileWritten)));
        // Each recorded tool call folded to one line, in the order the calls were made, as far as this window knows its process runs.
        foreach (var call in _controller.ToolCalls.For(session.Id))
            lines.Add((call.CalledSequence, (SceneKind.ToolCalled, call.Id), () => ToolCallRow(call, ownsSession)));
        // Added last, so that it follows every row the ledger had recorded when Claude Code was started again.
        if (!_controller.IsReplay && _workspace is { } resumeOwner)
            foreach (var after in resumeOwner.ChatContinuations(session.Id))
                lines.Add((after, (SceneKind.SessionContinued, "chat-continuation:" + after), ConversationResumeMarker));
        var ordered = lines.OrderBy(item => item.Sequence).ToArray();
        var previousRow = _conversationSelectedRow;
        if (followHistory) _conversationSelectedRow = ordered.Length > 0 ? ordered[^1].Key : null;
        foreach (var line in ordered)
        {
            var row = line.Render();
            // A message's mark is its session's: selecting it at this message selects the message's row (7 December).
            if (line.Key == _conversationSelectedRow) EmphasizeConversationRow(row, selected: line.Key.Id == _controller.Selection ||
                line.Key.Kind == SceneKind.SessionCommandRequested && _controller.Selection == session.Id &&
                _controller.ConversationSelection?.Row == line.Key);
        }
        if (jump || followHistory && previousRow != _conversationSelectedRow) ScrollConversation();
        if (lines.Count == 0) Detail("No messages were recorded for this session at this time.");

        var suggestion = OverseerGuidance.At(scene, session)?.Draft;
        if (!_controller.IsReplay && !BrowsingArchive && _workspace?.OwnedBriefControls(session).Activity.CanFollowUp == true && suggestion is not null)
        {
            Bubble("Overseer · suggested reply", suggestion, "OverseerFollowUpPreview");
            var draft = _followUpDrafts.GetValueOrDefault(session.Id);
            var use = ActionButton(string.IsNullOrWhiteSpace(draft) ? "Use suggestion" : "Replace draft with suggestion", () =>
            {
                _conversationInput.Text = suggestion;
                Refresh(this, EventArgs.Empty);
                _conversationInput.Focus(NavigationMethod.Tab);
            });
            use.Name = "UseOverseerSuggestion";
            use.IsEnabled = draft != suggestion;
            _details.Children.Add(use);
            Link("Review Overseer permissions in Inspector", session.Id);
        }
        RenderConversationClosed(session);
        RenderChatResume(session);
        RenderOwnedSessionCommands(session, includeLiveControls: true, showHistory: false);
    }

    private static string ConversationLabel(SessionNode session) =>
        HarnessPresentation.Name(session.Harness) + " · " + (session.Name ?? "Session") + " · " + ReplayTime.Format(session.Started);

    private Border Bubble(string author, string words, string name, string? status = null)
    {
        var caption = Label(author, 12, Night.Secondary);
        caption.TextWrapping = TextWrapping.Wrap;
        var message = new StackPanel { Spacing = 4, Margin = new Thickness(9,6), Children = { caption } };
        Detail(words, name: name, parent: message);
        if (status is not null) message.Children.Add(Label(status, 10, Night.Muted));
        var bubble = Surface(message, Night.Raised, new Thickness(1));
        bubble.BorderBrush = Brushes.Transparent;
        _details.Children.Add(bubble);
        return bubble;
    }

    /// <summary>
    /// The row the chat is at. When it is the selected item it carries the visual language's selection, the same 2-pixel
    /// outline in the text colour with rounded corners that marks a selection on the Timeline and the Workspace; otherwise
    /// (the latest row while the replay clock moves) it keeps the accent line.
    /// </summary>
    private static void EmphasizeConversationRow(Control row, bool selected)
    {
        row.Classes.Add("conversation-current");
        if (selected) row.Classes.Add("conversation-selected");
        var brush = selected ? Night.Text : Night.Copilot;
        if (row is Border bubble)
        {
            bubble.BorderBrush = brush;
            if (selected) { bubble.BorderThickness = new Thickness(2); bubble.CornerRadius = new CornerRadius(6); }
        }
        else if (row is Button link)
        {
            link.Classes.Remove("quiet");
            link.BorderBrush = brush;
            if (selected) { link.BorderThickness = new Thickness(2); link.CornerRadius = new CornerRadius(6); }
        }
    }

    private void ScrollConversation()
    {
        _detailsScroll.LayoutUpdated -= ScrollConversationAfterLayout;
        _detailsScroll.LayoutUpdated += ScrollConversationAfterLayout;
    }

    private void ScrollConversationAfterLayout(object? sender, EventArgs e)
    {
        _detailsScroll.LayoutUpdated -= ScrollConversationAfterLayout;
        Dispatcher.UIThread.Post(ApplyConversationScroll, DispatcherPriority.Background);
    }

    private void ApplyConversationScroll()
    {
        if (_windowClosed || _chooseConversation || _controller.Tab != InspectorTab.Conversation || !_detailsScroll.IsEffectivelyVisible) return;
        var row = _details.Children.FirstOrDefault(control => control.Classes.Contains("conversation-current"));
        if (row is null || !_windowOpened || _canvas.ReducedMotion)
        {
            _detailsScroll.Transitions = null;
            if (row is null) _detailsScroll.ScrollToHome();
            else row.BringIntoView();
            return;
        }
        var offset = row.TranslatePoint(default, _detailsRoot)?.Y ?? 0;
        var destination = new Vector(0, Math.Clamp(offset - 12, 0, _detailsScroll.ScrollBarMaximum.Y));
        if (_detailsScroll.Offset == destination) return;
        var duration = TimeSpan.FromMilliseconds(160);
        var transitions = new Transitions
        {
            new VectorTransition { Property = ScrollViewer.OffsetProperty, Duration = duration, Easing = new CubicEaseOut() }
        };
        _detailsScroll.Transitions = transitions;
        _detailsScroll.SetCurrentValue(ScrollViewer.OffsetProperty, destination);
        DispatcherTimer.RunOnce(() =>
        {
            if (ReferenceEquals(_detailsScroll.Transitions, transitions)) _detailsScroll.Transitions = null;
        }, duration);
    }

    private void RefreshConversationComposer()
    {
        var scene = _controller.Scene;
        var session = _conversationSession is { } id ? scene.Sessions.GetValueOrDefault(id) : null;
        _conversationFoot.IsVisible = _controller.Tab == InspectorTab.Conversation && !_chooseConversation && !_controller.IsReplay &&
            !BrowsingArchive && session is not null && _workspace?.OwnsActiveConversation(session) == true;
        if (_conversationFoot.IsVisible && session is not null)
        {
            var draft = _followUpDrafts.GetValueOrDefault(session.Id, "");
            if (_conversationInput.Text != draft) _conversationInput.Text = draft;
            var controls = _workspace!.OwnedBriefControls(session);
            _conversationStatus.Text = _sessionCommandStatus is { } status && status.Session == session.Id ? status.Message :
                controls.CanRetry ? "Confirm the original request to continue." :
                controls.Activity.CanFollowUp ? "Ready" : "Waiting for Claude";
        }
        RefreshConversationSend();
    }

    private void RefreshConversationSend() => _conversationSend.IsEnabled = _conversationFoot?.IsVisible == true &&
        !_windowClosed && _sessionCommandAction.IsCompleted && !string.IsNullOrWhiteSpace(_conversationInput.Text) &&
        _conversationSession is { } id && _controller.Scene.Sessions.TryGetValue(id, out var session) &&
        _workspace?.OwnedBriefControls(session).Activity.CanFollowUp == true;

    private void SendConversationMessage()
    {
        if (_conversationSend.IsEnabled && _workspace is { } owner && _conversationSession is { } id &&
            _controller.Scene.Sessions.TryGetValue(id, out var session) && _conversationInput.Text is { } message)
            SubmitOwnedCommand(owner, session, message, retry: false, keepChatFocus: true);
    }
}
