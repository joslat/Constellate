using Avalonia;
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
    private enum WorkspaceMode { Activity, Tasks, Archive }
    private sealed record TaskBrowserRow(string Id, string Title, string Status, string? Outcome);

    private readonly WrapPanel _taskBrowserTools = new() { Name = "WorkspaceTaskModes", IsVisible = false, ItemSpacing = 4, LineSpacing = 4 };
    private readonly Dictionary<WorkspaceMode, Button> _taskBrowserTabs = [];
    private readonly StackPanel _taskBrowserRows = new() { Name = "WorkspaceTaskRows", Margin = new Thickness(24, 10, 24, 16), Spacing = 8 };
    private readonly ScrollViewer _taskBrowser = new() { Name = "WorkspaceTaskBrowser", IsVisible = false };
    private WorkspaceMode _workspaceMode = WorkspaceMode.Tasks;
    private WorkspaceMode? _displayedMode;
    private long _taskModeNavigation;
    private TaskBrowserRow[]? _displayedTasks;
    private (string Task, string Message)? _archiveStatus;
    private (string Task, bool Archived, string? Source, long Navigation, long ModeNavigation)? _archiveLanding;

    private bool BrowsingTasks => _controller.View == ReplayView.Workspace && _workspaceMode != WorkspaceMode.Activity &&
        _controller.Scene.TaskBriefs.Count != 0;
    private bool BrowsingArchive => BrowsingTasks && _workspaceMode == WorkspaceMode.Archive;

    private void BuildTaskBrowser(Panel tools, Panel views)
    {
        AutomationProperties.SetName(_taskBrowserTools, "Workspace views");
        foreach (var mode in Enum.GetValues<WorkspaceMode>())
        {
            var button = ActionButton(mode.ToString(), () => ShowTaskBrowser(mode));
            button.Name = "Workspace" + mode;
            _taskBrowserTabs.Add(mode, button);
            _taskBrowserTools.Children.Add(button);
        }
        tools.Children.Add(_taskBrowserTools);
        _taskBrowser.Content = _taskBrowserRows;
        views.Children.Add(_taskBrowser);
    }

    private void ShowTaskBrowser(WorkspaceMode mode)
    {
        if (_workspaceMode != mode) _controller.MarkNavigation();
        _workspaceMode = mode;
        _taskModeNavigation++;
        if (_controller.View != ReplayView.Workspace) _controller.SetView(ReplayView.Workspace);
        if (!SelectionMatchesTaskMode()) _controller.Select(null, InspectorTab.Inspector);
        else Refresh(this, EventArgs.Empty);
        _taskBrowserTabs[mode].Focus(NavigationMethod.Tab);
    }

    private void RefreshTaskBrowser(bool animate)
    {
        var scene = _controller.Scene;
        ReconcileTaskSelection(scene);
        _taskBrowserTools.IsVisible = _controller.View == ReplayView.Workspace && scene.TaskBriefs.Count != 0;
        foreach (var (mode, tab) in _taskBrowserTabs)
        {
            tab.Background = mode == _workspaceMode ? Night.Raised : Brushes.Transparent;
            tab.FontWeight = mode == _workspaceMode ? FontWeight.SemiBold : FontWeight.Normal;
        }
        SetSurfaceVisible(_taskBrowser, BrowsingTasks, animate);
        if (!BrowsingTasks) return;
        var name = _workspace?.ConfiguredWorkspaceName ?? _controller.Document.RecordingContext?.WorkspaceName ?? scene.WorkspaceName;
        _heading.Text = BrowsingArchive ? "Archived tasks" : "Active tasks";
        _breadcrumb.Text = "Constellate  ›  " + name + "  ›  " + (BrowsingArchive ? "Archive" : "Tasks");
        _subtitle.Text = BrowsingArchive ? "Select a task to inspect its saved outcome and evidence." : "Select a task to inspect its work and outcome.";

        var rows = scene.TaskBriefs.Reverse().Where(pair => scene.IsArchivedTask(pair.Key) == BrowsingArchive).Select(pair =>
        {
            var completion = scene.TaskCompletions.GetValueOrDefault(pair.Key);
            var archive = scene.TaskArchives.GetValueOrDefault(pair.Key);
            var status = archive?.Archived == true ? "Archived " + ReplayTime.Format(archive.At, seconds: true)
                : completion is { } finished ? "Finished " + ReplayTime.Format(finished.At, seconds: true) : "Open task";
            return new TaskBrowserRow(pair.Key, ReplayLabels.TaskBrief(pair.Value), status, completion?.Outcome);
        }).ToArray();
        if (_displayedMode != _workspaceMode || _displayedTasks is null || !_displayedTasks.SequenceEqual(rows))
        {
            _displayedMode = _workspaceMode;
            _displayedTasks = rows;
            var focus = _taskBrowserRows.Children.OfType<Button>().FirstOrDefault(row => row.IsFocused)?.Tag;
            _taskBrowserRows.Children.Clear();
            if (rows.Length == 0)
                _taskBrowserRows.Children.Add(Label(BrowsingArchive ? "No archived tasks at this time." : "No active tasks at this time.", 13, Night.Secondary));
            foreach (var row in rows)
            {
                var card = new StackPanel { Spacing = 5, Children =
                {
                    Label(row.Title, 14), Label(row.Status, 11, Night.Secondary)
                } };
                if (row.Outcome is { } outcome) card.Children.Add(Label(ReplayLabels.TaskBrief(outcome), 12, Night.Text));
                var button = ActionButton(row.Title, () =>
                {
                    RevealInspector();
                    _controller.Select(row.Id, InspectorTab.Inspector);
                });
                button.Name = "WorkspaceTaskRow";
                button.Tag = row.Id;
                button.Content = card;
                button.HorizontalAlignment = HorizontalAlignment.Stretch;
                button.HorizontalContentAlignment = HorizontalAlignment.Left;
                button.Padding = new Thickness(12, 10);
                AutomationProperties.SetName(button, row.Title + " · " + row.Status);
                _taskBrowserRows.Children.Add(button);
                if (Equals(focus, row.Id)) button.Focus(NavigationMethod.Tab);
            }
        }
        foreach (var button in _taskBrowserRows.Children.OfType<Button>())
            button.Background = Equals(button.Tag, _controller.LedgerSelection) ? Night.Raised : Brushes.Transparent;
    }

    private bool SelectionMatchesTaskMode()
    {
        if (_controller.View != ReplayView.Workspace || _controller.Selection is null) return true;
        return TaskModeIncludes(_controller.LedgerSelection, _controller.SelectedLedgerObservation);
    }

    private bool TaskModeIncludes(string? id, SceneKind? observation = null)
    {
        var scene = _controller.Scene;
        if (id is not null && observation is not null)
        {
            var session = observation == SceneKind.SessionStarted ? id : ContextArtifact(id, observation)?.Session;
            return scene.IsArchivedTask(session is null ? null : scene.Sessions.GetValueOrDefault(session)?.Task) == BrowsingArchive;
        }
        var task = id is null ? null : scene.TaskBriefs.ContainsKey(id) ? id : scene.Sessions.GetValueOrDefault(id)?.Task;
        if (task is null && id is not null)
        {
            var file = scene.Checks.GetValueOrDefault(id)?.Artifact ?? id;
            if (scene.Artifacts.GetValueOrDefault(file) is { } artifact)
                task = scene.Sessions.GetValueOrDefault(artifact.Session)?.Task;
            else if (scene.Deliveries.FirstOrDefault(delivery => delivery.Packet == id) is { } packet)
                task = scene.Sessions.GetValueOrDefault(packet.Session)?.Task;
            else if (BrowsingArchive && scene.Rules.ContainsKey(id))
                return scene.Deliveries.Any(delivery => scene.IsArchivedTask(scene.Sessions.GetValueOrDefault(delivery.Session)?.Task) &&
                    (delivery.Revision == id || scene.Ancestors(delivery.Revision).Contains(id)));
        }
        return scene.IsArchivedTask(task) == BrowsingArchive;
    }

    private void ReconcileTaskSelection(ReplayScene scene)
    {
        var navigation = _controller.NavigationVersion;
        var modeNavigation = _taskModeNavigation;
        if (_archiveLanding is { } landing)
        {
            if (landing.Navigation != navigation || landing.ModeNavigation != modeNavigation || !_controller.FollowingLive)
                _archiveLanding = null;
            else if (landing.Source is null)
            {
                if (_actionPending) return;
                _archiveLanding = null;
            }
            else if (scene.TaskArchives.GetValueOrDefault(landing.Task)?.Source == landing.Source)
            {
                _archiveLanding = null;
                Dispatcher.UIThread.Post(() =>
                {
                    if (_windowClosed || navigation != _controller.NavigationVersion || modeNavigation != _taskModeNavigation) return;
                    ShowTaskBrowser(landing.Archived ? WorkspaceMode.Archive : WorkspaceMode.Tasks);
                    _controller.Select(landing.Task, InspectorTab.Inspector);
                });
                return;
            }
        }
        if (SelectionMatchesTaskMode()) return;
        Dispatcher.UIThread.Post(() =>
        {
            if (!_windowClosed && navigation == _controller.NavigationVersion && modeNavigation == _taskModeNavigation &&
                !SelectionMatchesTaskMode())
                _controller.Select(null, InspectorTab.Inspector);
        });
    }

    private void RenderTaskArchive(string task)
    {
        var scene = _controller.Scene;
        var archived = scene.IsArchivedTask(task);
        if (scene.TaskArchives.GetValueOrDefault(task) is { } state)
            Detail((state.Archived ? "Archived " : "Restored ") + ReplayTime.Format(state.At, seconds: true), name: "RecordedTaskArchiveState");
        if (_controller.IsReplay || _workspace is not { } workspace) return;
        if (_archiveStatus is { } status && status.Task == task)
            Detail(status.Message, name: "TaskArchiveStatus");
        if (!workspace.CanChangeTaskArchive(task, !archived))
        {
            if (!archived && scene.Sessions.Values.Any(session => session.Task == task && session.Ended is null))
                Detail("Archive becomes available after the linked sessions have a recorded exit.");
            return;
        }
        var caption = workspace.IsTaskArchiveRetry(task) ? "Confirm original archive change"
            : archived ? "Restore Task" : "Archive Task";
        WorkflowButton(archived ? "RestoreTask" : "ArchiveTask", caption, () => ChangeTaskArchive(workspace, task, !archived),
            allowArchive: archived);
    }

    private void ChangeTaskArchive(LiveWorkspaceSession workspace, string task, bool archived)
    {
        _views[_controller.View].Focus(NavigationMethod.Tab);
        var navigation = _controller.NavigationVersion;
        var modeNavigation = _taskModeNavigation;
        _archiveLanding = (task, archived, null, navigation, modeNavigation);
        _archiveStatus = (task, archived ? "Archiving the task…" : "Restoring the task…");
        BeginLiveAction(_archiveStatus.Value.Message, async ct =>
        {
            string source;
            try { source = await workspace.ChangeTaskArchiveAsync(task, archived, ct).ConfigureAwait(false); }
            catch (Exception error) when (error is not (OperationCanceledException or OutOfMemoryException))
            {
                return () =>
                {
                    _archiveLanding = null;
                    _archiveStatus = (task, workspace.IsTaskArchiveRetry(task)
                        ? "The receipt is unconfirmed. Confirm the original archive change to check again."
                        : "The archive change was unavailable.");
                };
            }
            return () =>
            {
                _archiveStatus = null;
                if (_controller.NavigationVersion == navigation && _taskModeNavigation == modeNavigation)
                    _archiveLanding = (task, archived, source, navigation, modeNavigation);
            };
        }, allowArchive: !archived);
    }
}
