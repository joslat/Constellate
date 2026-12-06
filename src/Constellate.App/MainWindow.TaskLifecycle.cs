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
    private readonly Dictionary<string, string?> _outcomeDrafts = new(StringComparer.Ordinal);
    private Task _endBriefAction = Task.CompletedTask;
    private (string Session, string Message)? _endBriefStatus;
    private (string Task, string Message)? _finishStatus;

    private void RenderTaskCompletion(string task)
    {
        var scene = _controller.Scene;
        if (scene.TaskCompletions.TryGetValue(task, out var completion))
        {
            Section("TASK OUTCOME");
            Detail("Finished " + ReplayTime.Format(completion.At, seconds: true));
            Detail(completion.Outcome, name: "RecordedTaskOutcome");
            if (completion.Evidence.Count == 0) Detail("Human outcome. No session, file, or check was attached.");
            foreach (var evidence in completion.Evidence)
            {
                if (_controller.HarnessFilter is { } filter && EvidenceHarness(scene, evidence) != filter) continue;
                Link(EvidenceText(scene, evidence), evidence.Id);
            }
            RenderTaskArchive(task);
            return;
        }
        if (_controller.IsReplay || _workspace is not { } workspace) return;
        if (_finishStatus is { } status && status.Task == task)
            Detail(status.Message, name: "TaskOutcomeStatus");
        if (!workspace.CanFinishTask(task)) return;
        var retry = workspace.IsFinishRetry(task);
        WorkflowButton("FinishTask", retry ? "Confirm original finish" : "Finish Task…", () =>
        {
            if (retry) SubmitFinish(task, null, []);
            else OpenFinishForm(task);
        });
    }

    private async void OpenFinishForm(string task)
    {
        if (_workspace is not { } workspace || !workspace.CanFinishTask(task) || _actionPending || _windowClosed) return;
        var input = new TextBox { Name = "TaskOutcomeInput", Text = _outcomeDrafts.GetValueOrDefault(task), AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap, MinHeight = 95, MaxLength = ContractLimits.MaxTaskBriefLength,
            PlaceholderText = "Describe the outcome" };
        AutomationProperties.SetName(input, "Task outcome");
        var button = new Button { Name = "ConfirmFinishTask", Content = "Finish Task", IsEnabled = !string.IsNullOrWhiteSpace(input.Text) };
        var cancel = new Button { Name = "CancelFinishTask", Content = "Cancel" };
        var status = Label("", 11, Night.Secondary);
        status.TextWrapping = TextWrapping.Wrap;
        var options = new StackPanel { Spacing = 3 };
        var evidence = TaskEvidence(_controller.Scene, task).Take(ContractLimits.MaxEvidenceReferences + 1).ToArray();
        var selectors = evidence.Take(ContractLimits.MaxEvidenceReferences).Select(item =>
        {
            var choice = new CheckBox { Content = new TextBlock { Text = item.Label, TextWrapping = TextWrapping.Wrap }, IsChecked = true };
            options.Children.Add(choice);
            return (item.Evidence, Choice: choice);
        }).ToArray();
        if (selectors.Length == 0) options.Children.Add(Label("The recorded task request stays in Timeline.", 11, Night.Secondary));
        if (evidence.Length > selectors.Length) options.Children.Add(Label("Showing up to 64 recorded items.", 11, Night.Secondary));
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { button, cancel } };
        var pane = new StackPanel { Spacing = 9, Margin = new Thickness(26), Children =
        {
            Label("Finish Task", 22), Label("Outcome", 12), input, Label("Attach evidence from this task", 12), options, status, toolbar
        } };
        var dialog = new Window { Name = "FinishTaskForm", Title = "Finish Task", Width = 540, Height = 480,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = new ScrollViewer { Content = pane } };
        string? outcome = null;
        input.TextChanged += (_, _) => { _outcomeDrafts[task] = input.Text; button.IsEnabled = !string.IsNullOrWhiteSpace(input.Text); };
        dialog.Opened += (_, _) => input.Focus(NavigationMethod.Tab);
        dialog.KeyDown += (_, key) => { if (key.Key == Key.Escape) { key.Handled = true; dialog.Close(); } };
        cancel.Click += (_, _) => dialog.Close();
        button.Click += (_, _) =>
        {
            if (_windowClosed || _actionPending || string.IsNullOrWhiteSpace(input.Text)) return;
            if (!workspace.CanFinishTask(task)) { status.Text = "Finishing this task is unavailable."; return; }
            outcome = input.Text;
            dialog.Close();
        };
        await dialog.ShowDialog(this);
        if (_windowClosed) return;
        if (outcome is null)
        {
            _details.Children.OfType<Button>().FirstOrDefault(control => control.Name == "FinishTask")?.Focus(NavigationMethod.Tab);
            return;
        }
        SubmitFinish(task, outcome, selectors.Where(item => item.Choice.IsChecked == true).Select(item => item.Evidence).ToArray());
    }

    private void SubmitFinish(string task, string? outcome, IReadOnlyList<TaskEvidenceReference> references)
    {
        if (_workspace is not { } workspace) return;
        _views[_controller.View].Focus(NavigationMethod.Tab);
        _finishStatus = (task, "Recording the task outcome…");
        BeginLiveAction("Recording the task outcome…", async ct =>
        {
            try { await workspace.FinishTaskAsync(task, outcome, references, ct).ConfigureAwait(false); }
            catch (Exception error) when (error is not (OperationCanceledException or OutOfMemoryException))
            {
                return () => _finishStatus = (task, workspace.IsFinishRetry(task)
                    ? "The receipt is unconfirmed. Confirm the original finish to check again."
                    : "The outcome was not saved. Your draft is kept.");
            }
            return () =>
            {
                _outcomeDrafts.Remove(task);
                _finishStatus = (task, "Task outcome recorded.");
            };
        });
    }

    private void RenderOwnedSessionEnd(SessionNode session)
    {
        if (_controller.Scene.SessionEndRequests.TryGetValue(session.Id, out var requested))
            Detail("End requested " + ReplayTime.Format(requested, seconds: true), name: "RecordedSessionEndRequest");
        if (_controller.IsReplay || _workspace is not { } workspace) return;
        if (_endBriefStatus is { } status && status.Session == session.Id)
            Detail(!_endBriefAction.IsCompleted && workspace.EndStopDispatched(session.Id)
                ? "Waiting for process exit…" : status.Message, name: "OwnedSessionEndStatus");
        if (!workspace.CanEndBrief(session))
        {
            RenderKeptChatEnd(workspace, session);
            return;
        }
        var action = ActionButton(workspace.IsEndRequestRetry(session.Id) ? "Confirm original end request" : "End Session",
            () => RequestSessionEnd(workspace, session));
        action.Name = "EndOwnedSession";
        action.IsEnabled = _endBriefAction.IsCompleted;
        _details.Children.Add(action);
    }

    private void RequestSessionEnd(LiveWorkspaceSession workspace, SessionNode session)
    {
        if (_windowClosed || !_endBriefAction.IsCompleted || !workspace.CanEndBrief(session)) return;
        Task<OwnedBriefOutcome> end;
        try { end = workspace.EndBriefAsync(session, _windowLifetime.Token); }
        catch (InvalidOperationException)
        {
            _endBriefStatus = (session.Id, "This session is no longer available to end.");
            _views[_controller.View].Focus(NavigationMethod.Tab);
            Refresh(this, EventArgs.Empty);
            return;
        }
        _views[_controller.View].Focus(NavigationMethod.Tab);
        _endBriefStatus = (session.Id, "Recording the end request…");
        _endBriefAction = PresentSessionEndAsync(workspace, session.Id, end);
        Refresh(this, EventArgs.Empty);
    }

    private async Task PresentSessionEndAsync(LiveWorkspaceSession workspace, string session, Task<OwnedBriefOutcome> end)
    {
        string status;
        try
        {
            var facts = (await end.ConfigureAwait(false)).Facts;
            status = facts.EndRecorded && facts.CleanupConfirmed
                ? "End requested and process exit recorded."
                : "End requested. Process exit is unconfirmed.";
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            status = workspace.EndStopDispatched(session)
                ? "End request recorded. Process exit is unconfirmed."
                : workspace.HasRecordedEndRequest(session)
                    ? "End request recorded. Confirm the original request to continue."
                    : "The end request is unconfirmed. The stop signal is held until the receipt is confirmed.";
        }
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed) return;
            _endBriefStatus = (session, status);
            Refresh(this, EventArgs.Empty);
        });
    }

    private static IEnumerable<(TaskEvidenceReference Evidence, string Label)> TaskEvidence(ReplayScene scene, string task)
    {
        var sessions = scene.Sessions.Values.Where(item => item.Task == task).Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        var files = scene.Artifacts.Values.Where(item => sessions.Contains(item.Session)).Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        return scene.Checks.Values.Where(item => files.Contains(item.Artifact)).OrderByDescending(item => item.At)
            .Select(item => new TaskEvidenceReference(TaskLifecycleEvent.CheckEvidence, item.Id))
            .Concat(scene.Artifacts.Values.Reverse().Where(item => files.Contains(item.Id))
                .Select(item => new TaskEvidenceReference(TaskLifecycleEvent.FileEvidence, item.Id)))
            .Concat(scene.Sessions.Values.Where(item => sessions.Contains(item.Id)).OrderByDescending(item => item.Started)
                .Select(item => new TaskEvidenceReference(TaskLifecycleEvent.SessionEvidence, item.Id)))
            .Select(item => (item, EvidenceText(scene, item)));
    }

    private static string EvidenceText(ReplayScene scene, TaskEvidenceReference evidence)
    {
        if (evidence.Kind == TaskLifecycleEvent.CheckEvidence && scene.Checks.TryGetValue(evidence.Id, out var check))
            return ReplayLabels.Result(check) + " · " + (scene.Artifacts.GetValueOrDefault(check.Artifact)?.Path ?? check.Artifact);
        if (evidence.Kind == TaskLifecycleEvent.FileEvidence && scene.Artifacts.TryGetValue(evidence.Id, out var file))
            return "File version · " + file.Path + " · " + file.Digest[..Math.Min(19, file.Digest.Length)];
        if (evidence.Kind == TaskLifecycleEvent.SessionEvidence && scene.Sessions.TryGetValue(evidence.Id, out var session))
            return "Session · " + HarnessPresentation.Name(session.Harness) + " · " + ReplayTime.Format(session.Started, seconds: true);
        return evidence.Id;
    }

    private static HarnessId? EvidenceHarness(ReplayScene scene, TaskEvidenceReference evidence)
    {
        var session = evidence.Kind switch
        {
            TaskLifecycleEvent.SessionEvidence => evidence.Id,
            TaskLifecycleEvent.FileEvidence => scene.Artifacts.GetValueOrDefault(evidence.Id)?.Session,
            TaskLifecycleEvent.CheckEvidence when scene.Checks.TryGetValue(evidence.Id, out var check) =>
                scene.Artifacts.GetValueOrDefault(check.Artifact)?.Session,
            _ => null
        };
        return session is null ? null : scene.Sessions.GetValueOrDefault(session)?.Harness;
    }
}
