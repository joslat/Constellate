using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private string? _conversationSession;
    private bool _chooseConversation;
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

    private void OpenConversation(SessionNode session)
    {
        _conversationSession = session.Id;
        _chooseConversation = false;
        RevealInspector();
        _controller.SetTab(InspectorTab.Conversation);
        _detailsScroll.Offset = default;
        _tabs[InspectorTab.Conversation].Focus(NavigationMethod.Tab);
    }

    private void RenderConversation()
    {
        if (_controller.View == ReplayView.Presence) Section("PRESENCE · READ-ONLY");
        var scene = _controller.Scene;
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
            return;
        }
        Detail(ConversationLabel(session), name: "ConversationSessionLabel");
        if (_controller.IsReplay) Detail("Read-only at this point in history.");
        _details.Children.Add(switchThread);

        var lines = new List<(long Sequence, Action Render)>();
        var ownsSession = _workspace?.OwnsActiveConversation(session) == true;
        var userAuthor = ownsSession ? "You" : "Recorded author";
        var commands = scene.SessionCommands.Values.Where(command => command.Session == session.Id && command.Text is not null)
            .ToDictionary(command => command.Source, StringComparer.Ordinal);
        if (session.Task is { } task && scene.TaskBriefs.TryGetValue(task, out var brief))
            lines.Add((0, () => Bubble("Task brief", brief, "ConversationBrief")));
        var turns = MemorySearchPresentation.Sources(_controller.Document, scene.Seq)
            .Where(turn => turn.Session == session.Id && turn.Kind == SceneKind.TurnEnded).ToArray();
        var replyIds = turns.Select(turn => turn.InteractionId).ToHashSet(StringComparer.Ordinal);
        foreach (var turn in turns)
        {
            var author = turn.Author == "claude-code" ? "Claude Code" : turn.Author == "you" ? userAuthor : turn.Author;
            lines.Add((turn.Sequence, () => Bubble(author, turn.Text, "ConversationReply")));
        }
        foreach (var record in _controller.Document.Records.TakeWhile(item => item.Event.Seq <= scene.Seq))
        {
            var item = record.Event;
            if (commands.TryGetValue(item.SourceId, out var command))
            {
                var facts = scene.SessionCommandFacts.Where(fact => fact.Id == command.Id).ToArray();
                var status = facts.LastOrDefault(fact => fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed)?.Fact;
                var echoed = facts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho);
                var skipped = facts.Any(fact => fact.Fact == SessionCommandEvent.DispatchSkipped);
                var author = command.Overseer is null ? userAuthor : echoed ?
                    ownsSession ? "Overseer · sent on your behalf" : "Overseer · sent on the operator’s behalf" : "Overseer";
                var caption = skipped ? "Request skipped before dispatch" : status is not null ? SessionCommandPresentation.Fact(status) :
                    echoed ? "Delivered · reply pending" : "Requested · delivery unconfirmed";
                if (status is not null && !replyIds.Contains("claude-reply:" + command.Id.ToString("N"))) caption += " · reply text unavailable";
                lines.Add((item.Seq, () => Bubble(author, command.Text!, "RecordedFollowUpText", caption)));
            }
            if (item.Kind == SceneKind.CheckRecorded && item.Payload.TryGetProperty("Check", out var checkPayload) &&
                checkPayload.TryGetProperty("id", out var checkId) && checkId.GetString() is { } key && scene.Checks.GetValueOrDefault(key) is { } check &&
                scene.Artifacts.GetValueOrDefault(check.Artifact)?.Session == session.Id)
                lines.Add((item.Seq, () => Link(ReplayLabels.Result(check), check.Id)));
        }
        foreach (var file in scene.Artifacts.Values.Where(file => file.Session == session.Id))
            lines.Add((file.ObservationSequence, () => Link(file.Path, file.Id)));
        foreach (var line in lines.OrderBy(item => item.Sequence)) line.Render();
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
        RenderOwnedSessionCommands(session, includeLiveControls: true, showHistory: false);
    }

    private static string ConversationLabel(SessionNode session) =>
        HarnessPresentation.Name(session.Harness) + " · " + (session.Role ?? "Session") + " · " + ReplayTime.Format(session.Started);

    private void Bubble(string author, string words, string name, string? status = null)
    {
        var caption = Label(author, 12, Night.Secondary);
        caption.TextWrapping = TextWrapping.Wrap;
        var message = new StackPanel { Spacing = 4, Margin = new Thickness(9,6), Children = { caption } };
        Detail(words, name: name, parent: message);
        if (status is not null) message.Children.Add(Label(status, 10, Night.Muted));
        _details.Children.Add(Surface(message, Night.Raised, new Thickness(0)));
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
