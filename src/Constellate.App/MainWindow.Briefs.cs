using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly Button _startBrief;
    private readonly TextBlock _briefWorkbenchStatus;
    private string? _briefDraft;
    private string? _briefStatus;
    private (string SessionId, long Navigation)? _awaitedBriefSession;
    private Task _briefAction = Task.CompletedTask;

    private async void OpenBriefForm()
    {
        if (_workspace is not { CanStartBrief: true } workspace || _actionPending || _windowClosed) return;
        var input = new TextBox { Name = "OwnedSessionBriefInput", Text = _briefDraft, AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap, MinHeight = 120, MaxLength = ContractLimits.MaxTaskBriefLength,
            PlaceholderText = "Describe the work for this checkout" };
        AutomationProperties.SetName(input, "Task brief");
        // Where the session goes: on the open task, so that what was kept for that task reaches it, or on a new task. The open
        // task is the one whose session started last and that has no outcome; continuing it is the default when there is one.
        var open = workspace.OpenTask;
        var continueTask = new RadioButton { Name = "OwnedSessionContinueTask", GroupName = "OwnedSessionPlace", IsChecked = open is not null,
            IsEnabled = open is not null, Content = open is { } task ? "Continue: " + ReplayLabels.TaskBrief(task.Brief) : "Continue: no open task" };
        AutomationProperties.SetName(continueTask, open is { } named ? "Continue the open task: " + ReplayLabels.TaskBrief(named.Brief) : "Continue: no open task");
        var newTask = new RadioButton { Name = "OwnedSessionNewTask", GroupName = "OwnedSessionPlace", Content = "New task", IsChecked = open is null };
        AutomationProperties.SetName(newTask, "New task");
        var briefLabel = Label("Task brief", 12);
        briefLabel.Name = "OwnedSessionBriefLabel";
        var placeNote = Label("", 11, Night.Secondary);
        placeNote.Name = "OwnedSessionPlaceNote";
        placeNote.TextWrapping = TextWrapping.Wrap;
        void ShowPlace()
        {
            var continuing = continueTask.IsChecked == true;
            briefLabel.Text = continuing ? "Instruction for this session" : "Task brief";
            AutomationProperties.SetName(input, briefLabel.Text);
            input.PlaceholderText = continuing ? "What this session should do on the task" : "Describe the work for this checkout";
            placeNote.Text = continuing ? "The task's brief stays as written. This session is told your instruction and is given what was kept for this task."
                : "A new task, with this brief. What was kept for another task does not reach it.";
        }
        ShowPlace();
        continueTask.IsCheckedChanged += (_, _) => ShowPlace();
        newTask.IsCheckedChanged += (_, _) => ShowPlace();
        var model = new ComboBox { Name = "OwnedSessionModel", SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = workspace.UsesClaudeBitdeerRoute ? new[] { "Configured Bitdeer model" } : ["Sonnet", "Haiku"] };
        AutomationProperties.SetName(model, "Model");
        var ruleReview = new CheckBox { Name = "OwnedSessionRuleReadOnly", Content = "Review shared rules only" };
        ToolTip.SetTip(ruleReview, "Claude can look up shared rules by key. File tools are disabled.");
        // Off unless the owner asks: only then does Claude Code keep its own session for this chat.
        var keepChat = new CheckBox { Name = "OwnedSessionKeepChat", Content = ChatResumePresentation.OptIn, IsChecked = false };
        var keepChatNote = Label(ChatResumePresentation.OptInNote, 11, Night.Secondary);
        keepChatNote.Name = "OwnedSessionKeepChatNote";
        keepChatNote.TextWrapping = TextWrapping.Wrap;
        var status = Label("", 11, Night.Secondary);
        status.TextWrapping = TextWrapping.Wrap;
        var send = new Button { Name = "ConfirmOwnedSession", Content = "Start Claude Code", IsEnabled = !string.IsNullOrWhiteSpace(input.Text) };
        var cancel = new Button { Name = "CancelOwnedSession", Content = "Cancel" };
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { send, cancel } };
        var label = Label(workspace.PresenceFacts.Checkout, 11, Night.Secondary);
        label.TextWrapping = TextWrapping.Wrap;
        var pane = new StackPanel { Spacing = 9, Margin = new Thickness(26), Children =
        {
            Label("Start a session", 22), Label("Claude Code · " + workspace.ConfiguredWorkspaceName, 14), label,
            Label("Where the session goes", 12), continueTask, newTask, placeNote,
            Label("Model", 12), model, ruleReview, keepChat, keepChatNote, briefLabel, input, status, toolbar
        } };
        var dialog = new Window { Name = "OwnedSessionForm", Title = "Start a session", Width = 540, Height = 700,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = new ScrollViewer { Content = pane } };
        OwnedBriefRequest? submitted = null;
        input.TextChanged += (_, _) => { _briefDraft = input.Text; send.IsEnabled = !string.IsNullOrWhiteSpace(input.Text); };
        dialog.Opened += (_, _) => input.Focus(NavigationMethod.Tab);
        dialog.KeyDown += (_, key) => { if (key.Key == Key.Escape) { key.Handled = true; dialog.Close(); } };
        cancel.Click += (_, _) => dialog.Close();
        send.Click += (_, _) =>
        {
            if (_windowClosed || _actionPending || !workspace.CanStartBrief || string.IsNullOrWhiteSpace(input.Text)) return;
            var continuing = continueTask.IsChecked == true ? open?.Id : null;
            if (continueTask.IsChecked == true && (continuing is null || workspace.OpenTask?.Id != continuing))
            {
                status.Text = "The open task has changed. Close this form and start the session again.";
                return;
            }
            try { submitted = workspace.CaptureBrief(input.Text, model.SelectedIndex == 1 ? ClaudeBriefModel.Haiku : ClaudeBriefModel.Sonnet,
                ruleReview.IsChecked == true, keepChat.IsChecked == true, continuing); }
            catch (MindStoreException) { status.Text = continuing is null ? "Enter a valid task brief." : "Enter a valid instruction."; return; }
            dialog.Close();
        };
        FitDialog(dialog);
        await dialog.ShowDialog(this);
        if (_windowClosed) return;
        if (submitted is not { } request)
        {
            _startBrief.Focus(NavigationMethod.Tab);
            return;
        }
        _briefStatus = request.Task.Continues ? "Saving this session's instruction and starting Claude Code…" : "Saving the brief and starting Claude Code…";
        // The Conversation follows the session being started: its brief at once, and what it waits for (8 December, finding 11).
        _conversationSession = request.Task.SessionId;
        _chooseConversation = false;
        _conversationSelectedRow = null;
        _controller.SetView(ReplayView.Timeline);
        _views[ReplayView.Timeline].Focus(NavigationMethod.Tab);
        _awaitedBriefSession = (request.Task.SessionId, _controller.NavigationVersion);
        _briefAction = PresentBriefAsync(workspace, request);
        Refresh(this, EventArgs.Empty);
    }

    /// <param name="chatFrom">The session whose message box started this one, when it did: its words go back to that box if the
    /// session never starts.</param>
    private async Task PresentBriefAsync(LiveWorkspaceSession workspace, OwnedBriefRequest request, string? chatFrom = null)
    {
        ClaudeBriefResult? facts = null;
        var notStarted = false;
        try { facts = (await workspace.StartBriefAsync(request, _windowLifetime.Token).ConfigureAwait(false)).Facts; }
        catch (OwnedProcessNotStartedException) { notStarted = true; }
        catch (Exception error) when (error is not OutOfMemoryException) { /* The retained history carries the observed start and exit. */ }
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed) return;
            if (chatFrom is not null) ChatStartSettled(request.Task.SessionId, notStarted);
            // A session that never started is not left chosen in the Conversation: it shows the newest live one again.
            else if (_conversationSession == request.Task.SessionId && !_controller.Scene.Sessions.ContainsKey(request.Task.SessionId) &&
                _controller.FollowingLive) _conversationSession = null;
            _briefStatus = facts switch
            {
                null when notStarted => "Claude Code was not started.",
                null => "Session start or exit is unconfirmed. Check Timeline for recorded evidence.",
                { CleanupConfirmed: false } => "Claude Code cleanup is unconfirmed.",
                { StartRecorded: false } => request.Task.Continues ? "Instruction saved. Session start is unconfirmed." : "Brief saved. Session start is unconfirmed.",
                { SessionLeftOpen: true } => "Claude Code process exited. The chat is kept.",
                { EndRecorded: true, ExitCode: { } exit } => $"Claude Code process exited with code {exit}.",
                { EndRecorded: true } => "Claude Code process exited.",
                _ => "Claude Code started. Process exit is unconfirmed."
            };
            if (facts?.FileCaptureUnconfirmed == true) _briefStatus += " File evidence is incomplete.";
            if (facts?.ToolDenialsReported is > 0) _briefStatus += " Claude Code reported denied tool requests.";
            if (facts?.StartRecorded == true) _briefDraft = null;
            Refresh(this, EventArgs.Empty);
        });
    }

    private void OnOwnedBriefActivityChanged()
    {
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (!_windowClosed) Refresh(this, EventArgs.Empty);
        });
    }

    private void RefreshOwnedBrief(ReplayScene scene)
    {
        _startBrief.IsVisible = _workspace?.SupportsBriefs == true && !BrowsingArchive &&
            _controller.View is ReplayView.Workspace or ReplayView.Timeline;
        _startBrief.IsEnabled = !_actionPending && _workspace?.CanStartBrief == true;
        _briefWorkbenchStatus.IsVisible = _startBrief.IsVisible && !_controller.IsReplay && _briefStatus is not null;
        _briefWorkbenchStatus.Text = _workspace?.OwnedBriefLiveStatus ?? _briefStatus;
        if (_awaitedBriefSession is not { } awaited) return;
        if (awaited.Navigation != _controller.NavigationVersion || !_controller.FollowingLive ||
            _controller.HarnessFilter is { } harness && harness != HarnessId.ClaudeCode)
        { _awaitedBriefSession = null; return; }
        if (scene.Sessions.GetValueOrDefault(awaited.SessionId) is not { } session) return;
        _awaitedBriefSession = null;
        Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed || awaited.Navigation != _controller.NavigationVersion || !_controller.FollowingLive) return;
            if (!_briefAction.IsCompleted) _briefStatus = "Claude Code started. Follow its session in Timeline.";
            RevealInspector();
            // With the Conversation showing, it stays, on the new session (the tab you are on decides, 7 December); otherwise the
            // Inspector opens on it, as before.
            _controller.Select(session.Id, _controller.Tab == InspectorTab.Conversation && _conversationSession == session.Id
                ? InspectorTab.Conversation : InspectorTab.Inspector);
        });
    }

    private void RenderOwnedBriefDetails()
    {
        var scene = _controller.Scene;
        var nothingSelected = _controller.View == ReplayView.Timeline && (_controller.Selection is null || !scene.Sessions.ContainsKey(_controller.Selection)) &&
            (_controller.LedgerSelection is not { } selected || !scene.TaskBriefs.ContainsKey(selected));
        if (nothingSelected && scene.TaskBriefs.LastOrDefault() is { Key: { } task, Value: { } brief } && !scene.Sessions.Values.Any(session => session.Task == task))
        {
            Section("TASK BRIEF");
            Detail(brief, name: "UnstartedTaskBrief");
            Detail("Brief saved. Session start not reported.");
            OpenTaskMemoryAction(task);
            RenderTaskCompletion(task);
        }
        // A session requested on the open task whose start has not been recorded: the owner's words are, the start is not.
        if (nothingSelected && scene.TaskContinuations.LastOrDefault() is { Key: { } requested, Value: { } continued } &&
            !scene.Sessions.ContainsKey(requested) && scene.TaskBriefs.TryGetValue(continued.Task, out var continuedBrief))
        {
            Section("INSTRUCTION FOR THIS SESSION");
            Detail(continued.Instruction, name: "UnstartedSessionInstruction");
            Detail("Continues “" + ReplayLabels.TaskBrief(continuedBrief) + "”. Instruction saved. Session start not reported.");
        }
    }

    private void RenderTaskRequest(string task, string brief)
    {
        DetailTitle("Task request");
        FullDetail(task);
        var created = _controller.Document.ProjectedEvents.TakeWhile(item => item.Seq <= _controller.Scene.Seq)
            .FirstOrDefault(item => item.Kind == SceneKind.TaskCreated && item.Payload.GetProperty("Task").GetProperty("id").GetString() == task);
        if (created is not null) Detail("Recorded " + ReplayTime.Format(created.At, seconds: true));
        Detail(brief, name: "RecordedTaskBrief");
        var sessions = _controller.Scene.Sessions.Values.Where(session => session.Task == task &&
            (_controller.HarnessFilter is null || session.Harness == _controller.HarnessFilter)).ToArray();
        if (sessions.Length == 0) Detail("No session shown for this task at the selected time and harness filter.");
        foreach (var session in sessions)
            Link(HarnessPresentation.Name(session.Harness) + " · " + ReplayTime.Format(session.Started, seconds: true), session.Id);
        RenderTaskCompletion(task);
        if (_controller.View != ReplayView.Memory) OpenTaskMemoryAction(task);
    }

    private void OpenTaskMemoryAction(string task)
    {
        var open = ActionButton("Explore task in Memory", () =>
        {
            if (!_controller.Scene.TaskBriefs.ContainsKey(task)) return;
            _memory.ChooseRecordedTask(task);
            _controller.Select(task, InspectorTab.Inspector);
            _controller.SetView(ReplayView.Memory);
            _views[ReplayView.Memory].Focus(NavigationMethod.Tab);
        });
        open.Name = "OpenTaskInMemory";
        _details.Children.Add(open);
    }
}
