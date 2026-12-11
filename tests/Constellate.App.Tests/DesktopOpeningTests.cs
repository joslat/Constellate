using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Xunit;

namespace Constellate.App.Tests;

public sealed class DesktopOpeningTests
{
    [AvaloniaFact]
    public async Task ClosingAnOwnedWindowCompletesItsPresentationWhileAnotherWindowRemains()
    {
        var ct = TestContext.Current.CancellationToken;
        using var opening = new DesktopOpening(live: true, ct, closeWithWindow: true);
        Window? adopted = null;
        var shell = opening.CreateWindow(window => adopted = window);
        var retired = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        shell.Closed += (_, _) => retired.TrySetResult();
        var other = new Window();
        shell.Show();
        other.Show();
        try
        {
            var presented = opening.PresentAsync(() => App.CreateWindow(new ReplayController(ReplayTests.Story())));
            await retired.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            Assert.False(presented.IsCompleted);
            Assert.IsType<MainWindow>(adopted).Close();
            Assert.Equal(0, await presented.WaitAsync(TimeSpan.FromSeconds(5), ct));
            Assert.True(other.IsVisible);
            Assert.False(opening.Cancellation.IsCancellationRequested);
        }
        finally
        {
            shell.Close();
            other.Close();
            opening.FinishDesktop(0, TextWriter.Null);
        }
    }

    [AvaloniaFact]
    public async Task WorkspaceChooserWaitsForAValidSelectionAndRetainsKeyboardRetry()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var ct = TestContext.Current.CancellationToken;
        using var opening = new DesktopOpening(live: true, ct, chooseWorkspace: true);
        var pathsFromPicker = new Queue<string?>([null, paths.Root, paths.Root]);
        var shell = opening.CreateWindow(_ => { }, (_, _) => Task.FromResult(pathsFromPicker.Dequeue()));
        try
        {
            shell.Show();
            await opening.WaitForOpenAsync();
            var selection = opening.WaitForWorkspaceAsync();
            var open = Named<Button>(shell, "OpenWorkspace");
            var create = Named<Button>(shell, "CreateWorkspace");
            var name = Named<TextBox>(shell, "NewWorkspaceName");
            var feedback = Named<TextBlock>(shell, "WorkspaceChoiceStatus");
            var refused = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            feedback.PropertyChanged += (_, args) =>
            {
                if (args.Property == TextBlock.TextProperty && !string.IsNullOrEmpty(feedback.Text)) refused.TrySetResult();
            };
            Assert.Equal("Choose a workspace", Status(shell));
            Assert.True(open.IsFocused);
            Assert.False(create.IsEnabled);
            open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); // Dismissing the folder picker keeps the chooser open.
            Assert.False(selection.IsCompleted);
            Assert.True(open.IsFocused);
            open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await refused.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
            Assert.False(selection.IsCompleted);
            Assert.True(open.IsFocused);
            Assert.Equal("Choose the root folder of a local Git repository.", feedback.Text);

            name.Text = ".."; Dispatcher.UIThread.RunJobs();
            Assert.False(create.IsEnabled);
            name.Text = "Example workspace"; Dispatcher.UIThread.RunJobs();
            Assert.True(name.Focus(NavigationMethod.Tab));
            shell.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            shell.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            var chosen = await selection.WaitAsync(ct);
            Assert.True(chosen.Create);
            Assert.Equal(Path.Combine(paths.Root, "Example workspace"), chosen.Checkout);
            Assert.False(Path.Exists(chosen.Checkout)); // The worker owns creation after explicit selection.
            Assert.False(create.IsEffectivelyVisible);
            Assert.True(Named<Button>(shell, "OpeningAction").IsFocused);
        }
        finally { shell.Close(); opening.FinishDesktop(0, TextWriter.Null); }
    }

    [AvaloniaFact]
    public async Task ClosingTheChooserCancelsWaitingForItsFolderSelection()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var ct = TestContext.Current.CancellationToken;
        using var opening = new DesktopOpening(live: true, ct, chooseWorkspace: true);
        var delayedFolder = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var shell = opening.CreateWindow(_ => { }, (_, _) => delayedFolder.Task);
        try
        {
            shell.Show();
            await opening.WaitForOpenAsync();
            var selection = opening.WaitForWorkspaceAsync();
            Named<Button>(shell, "OpenWorkspace").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            shell.Close();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => selection);
            delayedFolder.SetResult(paths.Root);
            Dispatcher.UIThread.RunJobs();
            Assert.True(selection.IsCanceled);
            Assert.False(Directory.Exists(Path.Combine(paths.Root, ".relate")));
        }
        finally { shell.Close(); opening.FinishDesktop(0, TextWriter.Null); }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpeningWindowRetiresOnlyAfterThePreparedWindowIsShown(bool lifetimeFailed)
    {
        var ct = TestContext.Current.CancellationToken;
        using var opening = new DesktopOpening(live: true, ct);
        var shellClosed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Window? adopted = null;
        var shell = opening.CreateWindow(window => adopted = window);
        shell.Closed += (_, _) => shellClosed.TrySetResult();
        try
        {
            shell.Show();
            await opening.WaitForOpenAsync().WaitAsync(ct);
            Assert.True(shell.IsVisible);
            Assert.Equal("Opening workspace…", Status(shell));
            Assert.Null(adopted);

            var ownerWait = opening.PresentAsync(() => App.CreateWindow(new ReplayController(ReplayTests.Story())));
            await shellClosed.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            var window = Assert.IsType<MainWindow>(adopted);
            Assert.True(window.IsVisible);
            Assert.False(opening.Cancellation.IsCancellationRequested);
            Assert.False(ownerWait.IsCompleted);
            if (!lifetimeFailed) window.Close();
            var expected = lifetimeFailed ? 1 : 0;
            opening.FinishDesktop(expected, TextWriter.Null);
            Assert.False(window.IsVisible);
            Assert.Equal(expected, await ownerWait.WaitAsync(ct));
            Assert.False(opening.Cancellation.IsCancellationRequested);
        }
        finally
        {
            if (adopted?.IsVisible == true) adopted.Close();
            if (shell.IsVisible) shell.Close();
            opening.FinishDesktop(1, TextWriter.Null);
        }
    }

    [AvaloniaFact]
    public async Task CancelBeforeReadinessDiscardsTheLateWindowWithoutDroppingTheWorker()
    {
        var ct = TestContext.Current.CancellationToken;
        using var opening = new DesktopOpening(live: false, ct);
        var created = false;
        var adopted = false;
        var shell = opening.CreateWindow(_ => adopted = true);
        shell.Show();
        await opening.WaitForOpenAsync().WaitAsync(ct);
        Assert.Equal("Loading recording…", Status(shell));
        var cancel = shell.GetLogicalDescendants().OfType<Button>().Single();
        Assert.True(cancel.IsFocused);
        shell.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        shell.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        Assert.False(shell.IsVisible);
        Assert.True(opening.Cancellation.IsCancellationRequested);

        var lateWorker = opening.PresentAsync(() =>
        {
            created = true;
            return App.CreateWindow(new ReplayController(ReplayTests.Story()));
        });
        Dispatcher.UIThread.RunJobs();
        Assert.False(created);
        Assert.False(adopted);
        Assert.False(lateWorker.IsCompleted);
        opening.FinishDesktop(0, TextWriter.Null);
        Assert.Equal(0, await lateWorker.WaitAsync(ct));
    }

    [AvaloniaFact]
    public async Task UnavailableRecordingKeepsTheSafeOpeningWindowForTheUser()
    {
        using var opening = new DesktopOpening(live: false, TestContext.Current.CancellationToken);
        var shell = opening.CreateWindow(_ => throw new InvalidOperationException("An unavailable recording has no dashboard."));
        var unavailable = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var status = shell.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == "OpeningStatus");
        status.PropertyChanged += (_, changed) =>
        {
            if (changed.Property == TextBlock.TextProperty && status.Text == "Recording unavailable") unavailable.TrySetResult();
        };
        shell.Show();
        try
        {
            await opening.WaitForOpenAsync();
            opening.CompletePreparation();
            await unavailable.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            Assert.True(shell.IsVisible);
            Assert.Equal("Recording unavailable", Status(shell));
            Assert.Equal("Close", shell.GetLogicalDescendants().OfType<Button>().Single().Content);
        }
        finally { shell.Close(); opening.FinishDesktop(0, TextWriter.Null); }
        Assert.False(opening.Cancellation.IsCancellationRequested);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HarnessPreparationFailureNamesTheStageAndPreservesCleanup(bool failClose)
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        using var errors = new StringWriter();
        var ct = TestContext.Current.CancellationToken;
        LiveWorkspaceTests.ControlledCoding? coding = null;
        using var workspaces = new DesktopWorkspaces(paths.Options, errors, ct,
            inputs => coding = new(inputs) { Failure = "prepare", FailClose = failClose });
        using var opening = new DesktopOpening(live: true, ct, closeWithWindow: true);
        var shell = opening.CreateWindow(_ => throw new InvalidOperationException("A failed startup must not present a workspace."));
        var status = Named<TextBlock>(shell, "OpeningStatus");
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        status.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBlock.TextProperty) settled.TrySetResult();
        };
        shell.Show();
        try
        {
            await opening.WaitForOpenAsync().WaitAsync(ct);
            var attempt = Task.Run(async () =>
            {
                try { return await workspaces.RunWindowAsync(opening, paths.Options).ConfigureAwait(false); }
                finally { opening.CompletePreparation(); }
            }, ct);
            Assert.Equal(1, await attempt.WaitAsync(TimeSpan.FromSeconds(45), ct));
            await settled.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            Assert.Equal(1, coding!.Closes);
            Assert.Equal(4, coding.CloseReceipts.Count);
            var expected = "Workspace unavailable. The coding harness could not prepare its sessions." +
                (failClose ? " Cleanup could not be confirmed." : "");
            Assert.Equal(expected, status.Text);
            Assert.Equal("Close", Named<Button>(shell, "OpeningAction").Content);
            Assert.Contains("Preparation (NotReported / Io)", errors.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("Controlled startup fault", status.Text + errors);
            Assert.DoesNotContain(paths.Root, status.Text + errors);
            Assert.Equal(failClose, errors.ToString().Contains("cleanup was not fully confirmed", StringComparison.Ordinal));
        }
        finally { shell.Close(); opening.FinishDesktop(1, TextWriter.Null); }
        Assert.False(opening.Cancellation.IsCancellationRequested);
    }

    /// <summary>Issue 6: a folder named with --workspace that is not a Git repository's root says so, as the chooser does.</summary>
    [AvaloniaFact]
    public async Task AWorkspaceThatIsNotAGitRepositorySaysWhatToDo()
    {
        var ct = TestContext.Current.CancellationToken;
        using var opening = new DesktopOpening(live: true, ct, closeWithWindow: true);
        var shell = opening.CreateWindow(_ => throw new InvalidOperationException("A failed startup must not present a workspace."));
        var status = Named<TextBlock>(shell, "OpeningStatus");
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        status.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBlock.TextProperty) settled.TrySetResult();
        };
        shell.Show();
        try
        {
            await opening.WaitForOpenAsync().WaitAsync(ct);
            opening.CompleteLiveFailure(new LiveWorkspaceStartupException(LiveWorkspaceStage.Store, LiveStoreOperation.WorkspaceStorage,
                LiveStartupFailure.NotARepository));
            await settled.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            Assert.Equal("Workspace unavailable. " + GitCheck.NotARepository, status.Text);
            // Issue 7: the long message does not push the Close button out of the window.
            Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs();
            var close = Named<Button>(shell, "OpeningAction");
            Assert.Equal("Close", close.Content);
            var bottom = close.TranslatePoint(new Point(0, close.Bounds.Height), shell)!.Value.Y;
            Assert.True(bottom <= shell.ClientSize.Height, $"Close ends at {bottom}, the window at {shell.ClientSize.Height}.");
        }
        finally { shell.Close(); opening.FinishDesktop(1, TextWriter.Null); }
    }

    /// <summary>Issue 7: a failure longer than the window had room for grows the window, so its Close button stays in view.</summary>
    [AvaloniaFact]
    public async Task AFailureLongerThanTheWindowGrowsItSoItsCloseButtonStaysInView()
    {
        var ct = TestContext.Current.CancellationToken;
        using var opening = new DesktopOpening(live: true, ct, closeWithWindow: true);
        var shell = opening.CreateWindow(_ => throw new InvalidOperationException("A failed startup must not present a workspace."));
        var status = Named<TextBlock>(shell, "OpeningStatus");
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        status.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBlock.TextProperty) settled.TrySetResult();
        };
        shell.Show();
        try
        {
            await opening.WaitForOpenAsync().WaitAsync(ct);
            var before = shell.ClientSize.Height;
            var reason = "Workspace unavailable. " + string.Join(" ",
                Enumerable.Repeat("This sentence makes the reason long enough to need more room than the window had.", 4));
            opening.CompletePreparation(reason);
            await settled.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs();
            Assert.Equal(reason, status.Text);
            Assert.True(shell.ClientSize.Height > before, $"The window stayed {before} high for a reason that needs more.");
            var close = Named<Button>(shell, "OpeningAction");
            var bottom = close.TranslatePoint(new Point(0, close.Bounds.Height), shell)!.Value.Y;
            Assert.True(bottom <= shell.ClientSize.Height, $"Close ends at {bottom}, the window at {shell.ClientSize.Height}.");
        }
        finally { shell.Close(); opening.FinishDesktop(1, TextWriter.Null); }
    }

    [AvaloniaFact]
    public async Task AWorkspaceThatDidNotOpenBecauseGitDidNotAnswerSaysWhatToDo()
    {
        var ct = TestContext.Current.CancellationToken;
        using var opening = new DesktopOpening(live: true, ct, closeWithWindow: true);
        var shell = opening.CreateWindow(_ => throw new InvalidOperationException("A failed startup must not present a workspace."));
        var status = Named<TextBlock>(shell, "OpeningStatus");
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        status.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBlock.TextProperty) settled.TrySetResult();
        };
        shell.Show();
        try
        {
            await opening.WaitForOpenAsync().WaitAsync(ct);
            opening.CompleteLiveFailure(new LiveWorkspaceStartupException(LiveWorkspaceStage.Store, LiveStoreOperation.WorkspaceStorage,
                LiveStartupFailure.GitUnavailable));
            await settled.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            Assert.Equal("Workspace unavailable. " + GitCheck.WhatToDo, status.Text);
            Assert.Equal("Close", Named<Button>(shell, "OpeningAction").Content);
        }
        finally { shell.Close(); opening.FinishDesktop(1, TextWriter.Null); }
    }

    [Fact]
    public async Task FailedDesktopInitializationReleasesTheUnopenedStartGate()
    {
        using var opening = new DesktopOpening(live: false, TestContext.Current.CancellationToken);
        var worker = opening.WaitForOpenAsync();
        opening.FinishDesktop(1, TextWriter.Null);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => worker.WaitAsync(TestContext.Current.CancellationToken));
    }

    private static string? Status(Window shell) => shell.GetLogicalDescendants().OfType<TextBlock>()
        .Single(block => block.Name == "OpeningStatus").Text;

    private static T Named<T>(Window shell, string name) where T : Control =>
        shell.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);
}
