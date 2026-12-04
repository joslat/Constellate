using System.Collections.Concurrent;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class DesktopWorkspacesTests
{
    [AvaloniaFact]
    public async Task FreshOwnedWorkspaceLeadsWithSessionStartAndKeepsTheCheckpointDemo()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var ct = TestContext.Current.CancellationToken;
        var checkout = Path.Combine(paths.Root, "First workspace");
        await SelectedWorkspaceTests.InitializeAsync(checkout);
        var choice = await WorkspaceSelection.OpenAsync(checkout, ct);
        var options = paths.Options with { WorkspacePath = checkout, DesktopSelection = choice,
            Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath };
        await using var owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action),
            inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), ct);
        var window = App.CreateLiveWindow(owner);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.Contains("First workspace", Named<TextBlock>(window, "ScopeBreadcrumb").Text);
            Assert.True(Named<Button>(window, "StartOwnedSession").IsEffectivelyVisible);
            var initialStory = Named<ScrollViewer>(window, "WorkspaceStory").GetLogicalDescendants().ToArray();
            Assert.Contains(initialStory.OfType<TextBlock>(), label => label.Text == "Checkpoint demo");
            Assert.DoesNotContain(initialStory.OfType<TextBlock>(), label =>
                label.Text?.Contains("A linked importer check is not reported", StringComparison.Ordinal) == true);
            Assert.Single(initialStory.OfType<Button>(), button => button.Name == "StoryStartCheckpointTask");
            Assert.Empty(owner.Controller.Document.Events);

            var unconfirmed = await owner.GenerateBaselineOnceAsync(new CancellationToken(canceled: true));
            Assert.Equal(BaselineGenerationState.Unconfirmed, unconfirmed.State);
            owner.Controller.SetView(ReplayView.Workspace);

            var retainedStory = Named<ScrollViewer>(window, "WorkspaceStory").GetLogicalDescendants().ToArray();
            Assert.Contains(retainedStory.OfType<Button>(), button => (button.Content as string) == "Inspect the unconfirmed task");
            Assert.DoesNotContain(retainedStory.OfType<Button>(), button => button.Name == "StoryStartCheckpointTask");
            Assert.Empty(owner.Controller.Document.Events);
        }
        finally { window.Close(); Dispatcher.UIThread.RunJobs(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task OpenCreateAndSwitchKeepTheExistingHistoryAndUnsentDraft()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        using var errors = new StringWriter();
        var ct = TestContext.Current.CancellationToken;
        var options = paths.Options with { Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath };
        var firstCheckout = Path.Combine(paths.Root, "First workspace");
        await SelectedWorkspaceTests.InitializeAsync(firstCheckout);
        await SelectedWorkspaceTests.GitAsync(firstCheckout, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
            "commit", "--allow-empty", "--quiet", "-m", "Controlled first workspace");
        var firstChoice = await WorkspaceSelection.OpenAsync(firstCheckout, ct);
        var linked = Path.Combine(paths.Root, "Linked checkout");
        await SelectedWorkspaceTests.GitAsync(firstCheckout, "worktree", "add", "--quiet", "--detach", linked);
        var savedChoice = WorkspaceSelection.New(paths.Root, "Saved workspace");
        var newCheckout = Path.Combine(paths.Root, "New workspace");
        IReadOnlyList<RecordedEvent> savedHistory;
        string savedIdentity;
        ClaudeWorkflowTests.ControlledClaude? earlier = null;
        await using (var saved = await LiveWorkspaceSession.OpenAsync(
            options with { WorkspacePath = savedChoice.Checkout, DesktopSelection = savedChoice }, action => Dispatcher.UIThread.Post(action),
            inputs => earlier = new(inputs), ct))
        {
            await saved.GenerateBaselineOnceAsync(ct);
            savedIdentity = saved.Workspace;
            savedHistory = await earlier!.Inputs.ReadCanonical(ct);
            Assert.NotEmpty(savedHistory);
        }

        var opened = new ConcurrentQueue<ClaudeWorkflowTests.ControlledClaude>();
        ClaudeWorkflowTests.ControlledClaude Create(LiveCodingInputs inputs)
        {
            var coding = new ClaudeWorkflowTests.ControlledClaude(inputs);
            opened.Enqueue(coding);
            return coding;
        }
        var folderSelections = new Queue<string>([firstChoice.Checkout, linked, firstChoice.Checkout, savedChoice.Checkout, paths.Root, firstChoice.Checkout]);
        using var desktop = new DesktopWorkspaces(options, errors, ct, Create, (_, _) => Task.FromResult<string?>(folderSelections.Dequeue()));
        using var initial = new DesktopOpening(live: true, ct, closeWithWindow: true);
        Window? first = null;
        var startup = initial.CreateWindow(window => first = window);
        var startupClosed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        startup.Closed += (_, _) => startupClosed.TrySetResult();
        startup.Show();
        var firstRun = desktop.RunWindowAsync(initial, options with { WorkspacePath = firstChoice.Checkout, DesktopSelection = firstChoice });
        try
        {
            await startupClosed.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            var firstWindow = Assert.IsType<MainWindow>(first);
            Click(Named<Button>(firstWindow, "PresenceViewButton"));
            Assert.True(Named<Button>(firstWindow, "ChooseWorkspaces").IsVisible);
            Click(Named<Button>(firstWindow, "TimelineViewButton"));
            Click(Named<Button>(firstWindow, "ConversationTab"));
            var draft = Named<TextBox>(firstWindow, "ComposerInput");
            const string exactDraft = "Keep this wording.\nContinue here.";
            draft.Text = exactDraft;

            var duplicate = desktop.OpenChooser()!;
            Assert.Same(duplicate, desktop.OpenChooser());
            Assert.True(Named<Button>(duplicate, "SwitchToWorkspace").IsFocused);
            await ClickAndWaitForClose(duplicate, Named<Button>(duplicate, "OpenWorkspace"), ct);
            Assert.Single(opened);

            await RefusesSelection("A linked checkout already owns this workspace store.");
            var identityFile = Path.Combine(firstChoice.Checkout, ".relate", "workspace.identity");
            var identity = await File.ReadAllTextAsync(identityFile, ct);
            await File.WriteAllTextAsync(identityFile, "live:" + Guid.NewGuid().ToString("N"), ct);
            try
            {
                await RefusesSelection("The repository at that path changed while its workspace was open.");
                await RefusesSelection("The repository at that path changed while its workspace was open.", "SwitchToWorkspace");
            }
            finally { await File.WriteAllTextAsync(identityFile, identity, CancellationToken.None); }

            var reopen = desktop.OpenChooser()!;
            await ClickAndWaitForClose(reopen, Named<Button>(reopen, "OpenWorkspace"), ct);
            var reopened = opened.ToArray()[1];
            Assert.Equal(savedIdentity, reopened.Inputs.Workspace);
            Assert.Equal(savedHistory.Select(row => row.Receipt), (await reopened.Inputs.ReadCanonical(ct)).Select(row => row.Receipt));

            var switcher = desktop.OpenChooser()!;
            var rows = switcher.GetLogicalDescendants().OfType<Button>().Where(button => button.Name == "SwitchToWorkspace").ToArray();
            Assert.Equal(2, rows.Length);
            var firstChoiceButton = Assert.Single(rows, row => ((StackPanel)row.Content!).Children.OfType<TextBlock>()
                .Any(text => text.Text == firstChoice.Checkout));
            await ClickAndWaitForClose(switcher, firstChoiceButton, ct);
            Assert.True(firstWindow.IsVisible);
            Assert.Equal(exactDraft, draft.Text);
            Assert.True(Named<TimelineView>(firstWindow, "TimelineView").IsEffectivelyVisible);
            Assert.Equal(FontWeight.SemiBold, Named<Button>(firstWindow, "ConversationTab").FontWeight);

            var create = desktop.OpenChooser()!;
            Named<TextBox>(create, "NewWorkspaceName").Text = "New workspace";
            Dispatcher.UIThread.RunJobs();
            await ClickAndWaitForClose(create, Named<Button>(create, "CreateWorkspace"), ct);
            Assert.True(Directory.Exists(Path.Combine(newCheckout, ".git")));
            Assert.Equal(3, opened.Count);
            Assert.Equal(3, opened.Select(candidate => candidate.Inputs.Workspace).Distinct().Count());

            var old = opened.First();
            var disposing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            old.BeforeDispose = () => { disposing.TrySetResult(); return releaseFirst.Task; };
            firstWindow.Close();
            await disposing.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
            var pendingReopen = desktop.OpenChooser()!;
            var waiting = ReachesStatus(pendingReopen, "Finishing the previous workspace…");
            var reopenedWindow = ReachesClose(pendingReopen);
            Click(Named<Button>(pendingReopen, "OpenWorkspace"));
            await waiting.WaitAsync(TimeSpan.FromSeconds(10), ct);
            Assert.Equal(3, opened.Count);
            Assert.False(firstRun.IsCompleted);
            releaseFirst.TrySetResult();
            await reopenedWindow.WaitAsync(TimeSpan.FromSeconds(20), ct);
            Assert.Equal(4, opened.Count);
            Assert.Equal(old.Inputs.Workspace, opened.Last().Inputs.Workspace);
            Assert.All(opened, candidate => Assert.Equal(0, candidate.Attempts));
        }
        finally
        {
            releaseFirst.TrySetResult();
            startup.Close();
            initial.CompletePreparation();
            Assert.True(await desktop.FinishDesktopAsync().WaitAsync(TimeSpan.FromSeconds(15)));
        }
        Assert.Equal(0, await firstRun.WaitAsync(TimeSpan.FromSeconds(15), ct));
        Assert.Empty(errors.ToString());

        async Task RefusesSelection(string expected, string control = "OpenWorkspace")
        {
            var chooser = desktop.OpenChooser()!;
            try
            {
                var refused = ReachesStatus(chooser, expected);
                Click(Named<Button>(chooser, control));
                await refused.WaitAsync(TimeSpan.FromSeconds(10), ct);
                Assert.Single(opened);
            }
            finally { chooser.Close(); }
        }
    }

    private static T Named<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static Task ReachesStatus(Window window, string expected)
    {
        var status = Named<TextBlock>(window, "OpeningStatus");
        var observed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        status.PropertyChanged += (_, args) =>
        {
            if (args.Property == TextBlock.TextProperty && status.Text == expected) observed.TrySetResult();
        };
        return observed.Task;
    }

    private static Task ReachesClose(Window window)
    {
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.Closed += (_, _) => closed.TrySetResult();
        return closed.Task;
    }

    private static async Task ClickAndWaitForClose(Window window, Button button, CancellationToken ct)
    {
        var closed = ReachesClose(window);
        Click(button);
        await closed.WaitAsync(TimeSpan.FromSeconds(20), ct);
    }
}
