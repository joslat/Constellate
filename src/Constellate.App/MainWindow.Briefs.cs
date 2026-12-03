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
    private (string TaskId, long Navigation)? _awaitedBriefSession;

    private async void OpenBriefForm()
    {
        if (_workspace is not { CanStartBrief: true } workspace || _actionPending || _windowClosed) return;
        var input = new TextBox { Name = "OwnedSessionBriefInput", Text = _briefDraft, AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap, MinHeight = 120, MaxLength = ContractLimits.MaxTaskBriefLength,
            PlaceholderText = "Describe the work for this checkout" };
        AutomationProperties.SetName(input, "Task brief");
        var model = new ComboBox { Name = "OwnedSessionModel", SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = workspace.UsesClaudeBitdeerRoute ? new[] { "Configured Bitdeer model" } : ["Sonnet", "Haiku"] };
        AutomationProperties.SetName(model, "Model");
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
            Label("Model", 12), model, Label("Task brief", 12), input, status, toolbar
        } };
        var dialog = new Window { Name = "OwnedSessionForm", Title = "Start a session", Width = 540, Height = 464,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = new ScrollViewer { Content = pane } };
        OwnedBriefRequest? submitted = null;
        input.TextChanged += (_, _) => { _briefDraft = input.Text; send.IsEnabled = !string.IsNullOrWhiteSpace(input.Text); };
        dialog.Opened += (_, _) => input.Focus(NavigationMethod.Tab);
        dialog.KeyDown += (_, key) => { if (key.Key == Key.Escape) { key.Handled = true; dialog.Close(); } };
        cancel.Click += (_, _) => dialog.Close();
        send.Click += (_, _) =>
        {
            if (_windowClosed || _actionPending || !workspace.CanStartBrief || string.IsNullOrWhiteSpace(input.Text)) return;
            try { submitted = workspace.CaptureBrief(input.Text, model.SelectedIndex == 1 ? ClaudeBriefModel.Haiku : ClaudeBriefModel.Sonnet); }
            catch (MindStoreException) { status.Text = "Enter a valid task brief."; return; }
            dialog.Close();
        };
        await dialog.ShowDialog(this);
        if (_windowClosed) return;
        if (submitted is not { } request)
        {
            _startBrief.Focus(NavigationMethod.Tab);
            return;
        }
        _briefStatus = "Saving the brief and starting Claude Code…";
        _controller.SetView(ReplayView.Timeline);
        _views[ReplayView.Timeline].Focus(NavigationMethod.Tab);
        _awaitedBriefSession = (request.Task.TaskId, _controller.NavigationVersion);
        BeginLiveAction("Starting Claude Code…", async ct =>
        {
            OwnedBriefOutcome outcome;
            try { outcome = await workspace.StartBriefAsync(request, ct).ConfigureAwait(false); }
            catch (Exception error) when (error is not (OutOfMemoryException or OperationCanceledException))
            { return () => _briefStatus = "The start was unconfirmed. The original request may be recorded. Starting another session creates a new task."; }
            return () =>
            {
                var facts = outcome.Facts;
                _briefStatus = !facts.CleanupConfirmed ? "Claude Code cleanup is unconfirmed." : !facts.StartRecorded
                    ? "Brief saved. The start reply was unconfirmed. Check Timeline. Starting another session creates a new task."
                    : facts.EndRecorded ? "Claude Code process exited" + (facts.ExitCode is { } exit ? " with code " + exit : "") + "."
                    : "Claude Code started. Process exit is not recorded.";
                if (facts.FileCaptureUnconfirmed) _briefStatus += " File evidence is incomplete.";
                if (facts.ToolDenialsReported is > 0) _briefStatus += " Claude Code reported denied tool requests.";
                if (facts.StartRecorded) _briefDraft = null;
            };
        });
    }

    private void RefreshOwnedBrief(ReplayScene scene)
    {
        _startBrief.IsVisible = _workspace?.SupportsBriefs == true && !BrowsingArchive &&
            _controller.View is ReplayView.Workspace or ReplayView.Timeline;
        _startBrief.IsEnabled = !_actionPending && _workspace?.CanStartBrief == true;
        _briefWorkbenchStatus.IsVisible = _startBrief.IsVisible && !_controller.IsReplay && _briefStatus is not null;
        _briefWorkbenchStatus.Text = _briefStatus;
        if (_awaitedBriefSession is not { } awaited) return;
        if (awaited.Navigation != _controller.NavigationVersion || !_controller.FollowingLive ||
            _controller.HarnessFilter is { } harness && harness != HarnessId.ClaudeCode)
        { _awaitedBriefSession = null; return; }
        var session = scene.Sessions.Values.FirstOrDefault(candidate => candidate.Task == awaited.TaskId);
        if (session is null) return;
        _awaitedBriefSession = null;
        Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed || awaited.Navigation != _controller.NavigationVersion || !_controller.FollowingLive) return;
            if (_actionPending) _briefStatus = "Claude Code started. Follow its session in Timeline.";
            RevealInspector();
            _controller.Select(session.Id, InspectorTab.Inspector);
        });
    }

    private void RenderOwnedBriefDetails()
    {
        var scene = _controller.Scene;
        if (_controller.View == ReplayView.Timeline && (_controller.Selection is null || !scene.Sessions.ContainsKey(_controller.Selection)) &&
            (_controller.LedgerSelection is not { } selected || !scene.TaskBriefs.ContainsKey(selected)) &&
            scene.TaskBriefs.LastOrDefault() is { Key: { } task, Value: { } brief } && !scene.Sessions.Values.Any(session => session.Task == task))
        {
            Section("TASK BRIEF");
            Detail(brief, name: "UnstartedTaskBrief");
            Detail("Brief saved. Session start not reported.");
            OpenTaskMemoryAction(task);
            RenderTaskCompletion(task);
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
