using System.Net.Http.Json;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class LiveWorkflowTests
{
    private const string Words = "  Save each row + checkpoint together.\r\n雪 🛰️ e\u0301  ";

    [AvaloniaTheory]
    [InlineData("initial-import")]
    [InlineData("initial-control")]
    [InlineData("pending-import")]
    [InlineData("approved-control")]
    public async Task InspectorDistinguishesInstalledAssumptionHeadsFromTheActualPendingReplacement(string selection)
    {
        await using var fixture = await UiBaseline(); var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            var importerHead = owner.Controller.Scene.Heads["import.checkpoint"];
            var controlHead = owner.Controller.Scene.Heads["summary.format"];
            if (selection is "pending-import" or "approved-control")
            {
                var inspected = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
                Assert.Equal(BaselineCheckState.Recorded, (await owner.RunBaselineCheckAfterInspectionOnceAsync(inspected,
                    (importer, control, directory, _, ct) => BaselineRecoveryTests.ControlledResult(importer, control, directory, ct),
                    TestContext.Current.CancellationToken)).State);
                Assert.Equal(BaselineProposalState.AwaitingHumanReview, (await owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken)).State);
                Settle();
                Assert.Equal(importerHead, owner.Controller.Scene.Heads["import.checkpoint"]);
                if (selection == "approved-control")
                {
                    Find<TextBox>(window, "ComposerInput").Text = Words; Settle();
                    await ClickAction(window, "SendButton");
                    Assert.NotEqual(importerHead, owner.Controller.Scene.Heads["import.checkpoint"]);
                    Assert.Equal(controlHead, owner.Controller.Scene.Heads["summary.format"]);
                    Assert.Equal(Words, Assert.Single(owner.Controller.Scene.Words.Values).Text);
                }
            }
            var pending = selection == "pending-import";
            var key = selection.EndsWith("control", StringComparison.Ordinal) ? "summary.format" : "import.checkpoint";
            var selected = pending ? Assert.Single(owner.Controller.Scene.PendingProposals).Id : owner.Controller.Scene.Heads[key];
            Assert.Equal("proposed", owner.Controller.Scene.Rules[selected].State); // The stored state alone cannot distinguish them.
            Assert.Equal(pending, owner.Controller.Scene.PendingProposals.Any(rule => rule.Id == selected));
            var before = owner.Controller.Document.Records.Select(item => SceneEventJson.Serialize(item.Event)).ToArray();
            owner.Controller.Select(selected, InspectorTab.Inspector); Settle();
            Assert.Equal(pending ? "Agent proposal · not the current rule" : "An assumption", Find<TextBlock>(window, "RuleBasisCaption").Text);
            Assert.Equal(before, owner.Controller.Document.Records.Select(item => SceneEventJson.Serialize(item.Event)));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task CompletePublicActionsUseDeliberatelyInspectedTestAuthoredSourcesAndExactHumanWords()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        BaselineProposalTests.ProposerCoding coding = null!;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => Dispatcher.UIThread.Post(action),
            inputs => coding = new(inputs, BaselineRecoveryTests.ControlledImporter, BaselineRecoveryTests.ControlledExporter), TestContext.Current.CancellationToken);
        FixedSourceGenerationTests.Fixer? fixer = null;
        coding.Fixer = ct => (fixer = new(coding, owner.BaselineImporter!.Source.ArtifactId) { Source = FixedSourceRecoveryTests.FixedImporter }).Run(ct);
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            await ClickAction(window, "StartTaskButton");
            Assert.Equal(new[] { "importer", "control" }, coding.Generation.Executions);
            Assert.Empty(owner.Controller.Scene.Checks); Assert.Empty(owner.Controller.Scene.Words);
            Assert.Equal("", Find<TextBox>(window, "ComposerInput").Text ?? "");
            Assert.False(Find<Button>(window, "SendButton").IsEnabled);
            owner.Controller.SetView(ReplayView.Timeline);
            owner.Controller.Select(owner.BaselineControl!.Source.ArtifactId, InspectorTab.Inspector);
            Settle();
            var earlyPreview = Find<TextBox>(window, "RecordedArtifactSource");
            Assert.Equal(BaselineRecoveryTests.ControlledExporter, earlyPreview.Text);
            Assert.True(earlyPreview.Focus());
            earlyPreview.SelectionStart = 0;
            earlyPreview.SelectionEnd = 7;
            owner.Controller.ComposerState(false, null); Settle();
            Assert.Same(earlyPreview, Find<TextBox>(window, "RecordedArtifactSource"));
            Assert.True(earlyPreview.IsKeyboardFocusWithin);
            Assert.Equal(7, earlyPreview.SelectionEnd);
            Assert.Empty(Buttons(window, "RunBaselineCheckButton"));
            await ClickAction(window, "ReturnToCheckpoint", startsTask: false);
            await ClickAction(window, "ReviewBaselineButton");
            Assert.Equal(BaselineRecoveryTests.ControlledImporter, Find<TextBox>(window, "ImporterSourcePreview").Text);
            Assert.Equal(BaselineRecoveryTests.ControlledExporter, Find<TextBox>(window, "ControlSourcePreview").Text);
            var proofDetails = window.GetLogicalDescendants().OfType<TextBlock>().Where(item =>
                item.Text?.Contains(owner.BaselineImporter!.Source.Digest, StringComparison.Ordinal) == true ||
                item.Text?.Contains(owner.BaselineControl!.Source.ArtifactId, StringComparison.Ordinal) == true).ToArray();
            Assert.NotEmpty(proofDetails);
            Assert.All(proofDetails, item => Assert.False(item.IsVisible));
            Find<ToggleButton>(window, "FullDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.All(proofDetails, item => Assert.True(item.IsVisible));
            Find<ToggleButton>(window, "EssentialDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.DoesNotContain(Labels(window), label => label.Contains(paths.Root, StringComparison.Ordinal));
            Assert.Equal(BaselineCheckState.NotStarted, owner.BaselineCheckStatus.State);
            owner.Controller.Seek(0); Settle();
            Assert.False(Find<Button>(window, "RunBaselineCheckButton").IsEnabled);
            Find<Button>(window, "RunBaselineCheckButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(BaselineCheckState.NotStarted, owner.BaselineCheckStatus.State);
            owner.Controller.ReturnToLive(); Settle();
            await ClickAction(window, "RunBaselineCheckButton");
            Assert.Equal(BaselineCheckState.Recorded, owner.BaselineCheckStatus.State);
            Assert.Equal(23, owner.BaselineCheckStatus.RowCount); Assert.Equal(new[] { 17 }, owner.BaselineCheckStatus.Missing);
            Assert.True(owner.BaselineCheckStatus.ReceiptConfirmed); Assert.True(owner.BaselineCheckStatus.CanonicalConfirmed);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBox>(), item => item.Name == "ImporterSourcePreview");
            OpenCheckFacts(window);
            Assert.Contains("Failed · 23 rows recovered. Missing row: 17", Labels(window));
            await ClickAction(window, "ShowReviewedFilesButton", startsTask: false);
            Assert.Equal(BaselineRecoveryTests.ControlledImporter, Find<TextBox>(window, "ImporterSourcePreview").Text);
            Assert.Equal(BaselineRecoveryTests.ControlledExporter, Find<TextBox>(window, "ControlSourcePreview").Text);
            Assert.Empty(Buttons(window, "RunBaselineCheckButton"));
            Assert.Single(owner.Controller.Scene.Checks);
            await ClickAction(window, "HideSourcePreviewButton", startsTask: false);
            owner.Controller.SetView(ReplayView.Timeline);
            owner.Controller.Seek(owner.BaselineCheckReceipt!.Event.Seq);
            owner.Controller.Select(owner.BaselineControl!.Source.ArtifactId, InspectorTab.Inspector);
            Settle();
            var selectedSource = Find<TextBox>(window, "RecordedArtifactSource");
            Assert.True(selectedSource.IsReadOnly);
            Assert.Equal(BaselineRecoveryTests.ControlledExporter, selectedSource.Text);
            Assert.False(owner.Controller.CanCompose);
            await ClickAction(window, "ReturnToCheckpoint", startsTask: false);
            Assert.Equal(ReplayView.Workspace, owner.Controller.View);
            Assert.True(owner.Controller.FollowingLive);
            Assert.Null(owner.Controller.Selection);
            Assert.Single(owner.Controller.Scene.Checks);
            await ClickAction(window, "ProposeRevisionButton");
            Assert.Equal(1, coding.Attempts);
            Assert.Equal(BaselineProposalState.AwaitingHumanReview, owner.BaselineProposalStatus.State);
            Assert.Equal(InspectorTab.Inspector, owner.Controller.Tab);
            Assert.Null(fixer); Assert.Empty(owner.Controller.Scene.Words);
            Assert.Empty(Buttons(window, "GenerateFixedSourceButton"));
            Assert.Equal("", Find<TextBox>(window, "ComposerInput").Text ?? "");
            Capture(window, "d10-waiting-headless-controlled.png");

            var input = Find<TextBox>(window, "ComposerInput");
            input.Focus(); window.KeyTextInput(Words); Settle();
            Assert.Equal("Approve rule", Find<Button>(window, "SendButton").Content);
            owner.Controller.Seek(0); Settle();
            Assert.False(Find<Button>(window, "SendButton").IsEnabled);
            Assert.Equal(Words, input.Text);
            owner.Controller.ReturnToLive(); Settle();
            await ClickAction(window, "SendButton");
            Assert.Equal(Words, Assert.Single(owner.Controller.Scene.Words.Values).Text);
            Assert.Equal("", input.Text);
            Assert.Null(fixer); // Saving a sentence never starts the original Fixer.
            owner.Controller.Seek(0); Settle();
            Assert.False(Find<Button>(window, "GenerateFixedSourceButton").IsEnabled);
            owner.Controller.ReturnToLive(); Settle();
            var rule = owner.Controller.Scene.Heads["import.checkpoint"];
            owner.Controller.Select(rule, InspectorTab.Inspector); Settle();
            Assert.Contains(owner.BaselineImporter!.Recorded.Event.Session!, owner.Controller.Scene.StaleHolders("import.checkpoint").Select(item => item.Id));
            Assert.DoesNotContain(owner.BaselineControl!.Recorded.Event.Session!, owner.Controller.Scene.StaleHolders("import.checkpoint").Select(item => item.Id));
            Capture(window, "d10-stale-headless-controlled.png");
            var originalControl = owner.BaselineControl;
            await ClickAction(window, "GenerateFixedSourceButton");
            Assert.Equal(1, fixer!.Attempts); Assert.Equal(Words, fixer.ReturnedWords);
            Assert.Equal(FixedSourceGenerationState.AwaitingFixedSourceInspection, owner.FixedSourceStatus.State);
            Assert.Equal(BaselineCheckState.NotStarted, owner.FixedCheckStatus.Recovery.State);
            Assert.Equal("Review corrected files", Assert.IsType<TextBlock>(Find<Button>(window, "ReviewFixedButton").Content).Text);
            Capture(window, "checkpoint-fixer-ready.png");
            // The Workspace shows the graph by default; the summary cards are one click away.
            await ClickAction(window, "ShowConnections", startsTask: false);
            Assert.Equal(MainWindow.ShowGraphLabel, Find<Button>(window, "ShowConnections").Content);
            var nextReview = Assert.Single(Find<ScrollViewer>(window, "WorkspaceStory").GetLogicalDescendants().OfType<Button>(),
                button => Equals(button.Content, "Review corrected files") && button.IsEffectivelyVisible);
            nextReview.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await window.ActionCompletion;
            Settle();
            Assert.Equal(FixedSourceRecoveryTests.FixedImporter, Find<TextBox>(window, "ImporterSourcePreview").Text);
            Assert.Equal(BaselineRecoveryTests.ControlledExporter, Find<TextBox>(window, "ControlSourcePreview").Text);
            Capture(window, "checkpoint-fixer-review.png");
            await ClickAction(window, "RunFixedCheckButton");
            Assert.Equal(BaselineCheckState.Recorded, owner.FixedCheckStatus.Recovery.State);
            Assert.True(owner.FixedCheckStatus.Recovery.Passed); Assert.Equal(24, owner.FixedCheckStatus.Recovery.RowCount);
            Assert.True(owner.FixedCheckStatus.TraceConfirmed); Assert.True(owner.FixedCheckStatus.StaleConfirmed);
            Assert.Same(originalControl, owner.BaselineControl); Assert.Equal(2, owner.Controller.Scene.Checks.Count);
            Assert.Equal(Words, Assert.Single(owner.FixedTrace).Words);
            Assert.Equal("you", Assert.Single(owner.FixedTrace).SaidBy);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBox>(), item => item.Name == "ImporterSourcePreview");
            await ClickAction(window, "ShowReviewedFilesButton", startsTask: false);
            Assert.Equal(FixedSourceRecoveryTests.FixedImporter, Find<TextBox>(window, "ImporterSourcePreview").Text);
            Assert.Equal(BaselineRecoveryTests.ControlledExporter, Find<TextBox>(window, "ControlSourcePreview").Text);
            Assert.Empty(Buttons(window, "RunFixedCheckButton"));
            Assert.Equal(2, owner.Controller.Scene.Checks.Count);
            await ClickAction(window, "HideSourcePreviewButton", startsTask: false);
            owner.Controller.Select(owner.BaselineImporter!.Source.ArtifactId, InspectorTab.Inspector);
            Assert.Equal(BaselineRecoveryTests.ControlledImporter, Find<TextBox>(window, "RecordedArtifactSource").Text);
            owner.Controller.Select(owner.FixedImporter!.Source.ArtifactId, InspectorTab.Inspector);
            Assert.Equal(FixedSourceRecoveryTests.FixedImporter, Find<TextBox>(window, "RecordedArtifactSource").Text);
            await ClickAction(window, "ReturnToCheckpoint", startsTask: false);
            await ClickAction(window, "InspectFixedCheckButton", startsTask: false);
            var finalId = owner.FixedRecovery!.Recovery.Measurement.Id;
            Assert.Equal(finalId, owner.Controller.Selection);
            var path = owner.Controller.Scene.Trace(finalId);
            Assert.Contains(Assert.Single(owner.Controller.Scene.Words.Values).Id, path);
            Assert.Contains(Labels(window), label => label == Words);
            Capture(window, "d10-passing-headless-controlled.png");
            // Back to checkpoint task lands on the graph, the Workspace default.
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            var graph = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            Assert.True(graph.IsEffectivelyVisible);
            Assert.True(Find<ToggleButton>(window, "EssentialDetail").IsChecked);
            Assert.Contains(finalId, graph.VisibleNodeIds);
            Capture(window, "checkpoint-passing-essential-graph.png");
            owner.Controller.SetView(ReplayView.Timeline); Settle();
            Capture(window, "d10-timeline-headless-controlled.png");
            owner.Controller.SetView(ReplayView.Memory); Settle();
            Capture(window, "d10-memory-headless-controlled.png");
            Assert.Equal(1, coding.Attempts); Assert.Equal(1, fixer.Attempts);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
        Assert.Equal(0, coding.Generation.Closes); // The window borrowed the whole-owner actions.
    }

    [AvaloniaFact]
    public async Task OpeningAndRefreshingOwnedWindowOfferExplicitStartWithoutGenerating()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        BaselineProposalTests.ProposerCoding coding = null!;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => Dispatcher.UIThread.Post(action),
            inputs => coding = new(inputs), TestContext.Current.CancellationToken);
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            Assert.True(await owner.RefreshAsync(TestContext.Current.CancellationToken)); Settle();
            Assert.Empty(coding.Generation.Executions);
            Assert.False(owner.CheckpointHistoryOnly);
            Assert.Equal(4, owner.Controller.Document.Records.Count(record => record.Event.Kind == SceneKind.SessionStarted));
            Assert.Equal(BaselineGenerationState.NotStarted, owner.BaselineStatus.State);
            Assert.Contains("Checkpoint Lab", window.Title, StringComparison.Ordinal);
            Assert.Contains(Labels(window), label => label.Contains("Configured context is separate from historical observations", StringComparison.Ordinal));
            Find<Avalonia.Controls.Primitives.ToggleButton>(window, "FullDetail").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Contains(Labels(window), label => label.StartsWith("Current configured context", StringComparison.Ordinal) || label.Contains("\nCurrent configured context", StringComparison.Ordinal));
            Find<Avalonia.Controls.Primitives.ToggleButton>(window, "EssentialDetail").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Null(owner.Controller.Scene.Task); Assert.Null(owner.Controller.Scene.Goal);
            Assert.Equal(owner.Workspace, owner.Controller.Scene.WorkspaceName);
            Assert.Empty(owner.Controller.Scene.Deliveries); Assert.Empty(owner.Controller.Scene.Rules);
            var canonical = owner.Controller.Document.Records.Select(item => SceneEventJson.Serialize(item.Event)).ToArray();
            Assert.True(Find<Button>(window, "StartTaskButton").IsEnabled);
            Assert.False(Find<Button>(window, "SendButton").IsEnabled);
            owner.Controller.Seek(0); Settle();
            Assert.False(Find<Button>(window, "StartTaskButton").IsEnabled);
            Assert.DoesNotContain(Labels(window), label => label.Contains("Current configured context", StringComparison.Ordinal));
            // In replay the window keeps the workspace's name, as live (the rehearsal of 8 December saw "live:…" there instead).
            Assert.StartsWith("Constellate — " + owner.ConfiguredWorkspaceName + " · ", window.Title, StringComparison.Ordinal);
            Assert.EndsWith(" replay", window.Title, StringComparison.Ordinal);
            Assert.DoesNotContain(owner.Workspace, window.Title, StringComparison.Ordinal);
            // So do the heading and the breadcrumb at Full detail (the independent check of 8 December saw "live:…" there).
            Find<Avalonia.Controls.Primitives.ToggleButton>(window, "FullDetail").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(owner.ConfiguredWorkspaceName, Find<TextBlock>(window, "ViewHeading").Text);
            Assert.Equal("Constellate  ›  " + owner.ConfiguredWorkspaceName, Find<TextBlock>(window, "ScopeBreadcrumb").Text);
            Find<Avalonia.Controls.Primitives.ToggleButton>(window, "EssentialDetail").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle();
            owner.Controller.ReturnToLive(); Settle();
            Assert.StartsWith("Constellate — " + owner.ConfiguredWorkspaceName + " · ", window.Title, StringComparison.Ordinal);
            Assert.EndsWith(" live", window.Title, StringComparison.Ordinal);
            Assert.True(Find<Button>(window, "StartTaskButton").IsEnabled);
            Assert.Equal(canonical, owner.Controller.Document.Records.Select(item => SceneEventJson.Serialize(item.Event)));
            Assert.Empty(owner.Controller.Scene.Deliveries); Assert.Empty(owner.Controller.Scene.Rules);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task ReviewingImmutableBaselineDoesNotAcknowledgeOrExecuteIt()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => Dispatcher.UIThread.Post(action),
            inputs => new BaselineProposalTests.ProposerCoding(inputs, BaselineRecoveryTests.ControlledImporter,
                BaselineRecoveryTests.ControlledExporter), TestContext.Current.CancellationToken);
        Assert.Equal(BaselineGenerationState.AwaitingSourceInspection, (await owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken)).State);
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            var review = Find<Button>(window, "ReviewBaselineButton");
            Assert.True(review.IsEnabled);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBox>(), item => item.Name == "ImporterSourcePreview");
            Assert.Equal(BaselineCheckState.NotStarted, owner.BaselineCheckStatus.State);
            review.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await window.ActionCompletion; Settle();
            Assert.Equal(BaselineRecoveryTests.ControlledImporter, Find<TextBox>(window, "ImporterSourcePreview").Text);
            Assert.True(Find<TextBox>(window, "ImporterSourcePreview").IsReadOnly);
            Assert.Equal(BaselineCheckState.NotStarted, owner.BaselineCheckStatus.State);
            Assert.Empty(owner.Controller.Scene.Checks);
            Assert.True(Find<Button>(window, "RunBaselineCheckButton").IsEnabled);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task ReplayAndBorrowedLedgerNeverAcquireSourceGenerationOrCheckActions()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => Dispatcher.UIThread.Post(action),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        foreach (var window in new[] { App.CreateConnectedWindow(owner.Ledger), App.CreateWindow(new(ReplayTests.Story())) })
        {
            window.Show(); Settle();
            try
            {
                Assert.DoesNotContain(Labels(window), label => label == "CHECKPOINT TASK");
                Assert.DoesNotContain(Labels(window), label => label.Contains("Current configured context", StringComparison.Ordinal));
                Assert.Empty(Buttons(window, "StartTaskButton"));
                Assert.Empty(Buttons(window, "RunBaselineCheckButton"));
                Assert.Empty(Buttons(window, "GenerateFixedSourceButton"));
            }
            finally { window.Close(); await window.ConnectionShutdown; }
        }
        Assert.Equal(BaselineGenerationState.NotStarted, owner.BaselineStatus.State);
    }

    [AvaloniaFact]
    public async Task RepeatedClicksRetainOneOriginalAttemptAndCloseCancelsItWithoutResending()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        BaselineGenerationTests.BaselineCoding coding = null!;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => Dispatcher.UIThread.Post(action),
            inputs => coding = new(inputs) { BlockImporter = true }, TestContext.Current.CancellationToken);
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            var start = Find<Button>(window, "StartTaskButton");
            start.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); var original = window.ActionCompletion;
            await coding.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            start.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Same(original, window.ActionCompletion); Assert.False(original.IsCompleted);
            Assert.Equal(new[] { "importer" }, coding.Executions);
            Assert.False(Find<Button>(window, "SendButton").IsEnabled);
            window.Close(); var close = window.ConnectionShutdown;
            await coding.CancellationSeen.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            await close; await original; Settle();
            Assert.Same(close, window.ConnectionShutdown); Assert.Equal(0, coding.Closes);
            Assert.False(owner.Controller.FeedAvailable);
            Assert.Equal(BaselineGenerationState.Unconfirmed, owner.BaselineStatus.State);
            Assert.Equal(new[] { "importer" }, coding.Executions);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task ClosingDuringHeldProposalRetainsOriginalWaitAndOwnerDrainsWithHttpStillAvailable()
    {
        await using var fixture = await BaselineProposalTests.Case.Open(dispatch: action => Dispatcher.UIThread.Post(action));
        var owner = fixture.Owner; fixture.Coding.Hold = true;
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        Task? ownerClose = null;
        try
        {
            Find<Button>(window, "ProposeRevisionButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var original = window.ActionCompletion;
            await fixture.Coding.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            window.Close(); var windowClose = window.ConnectionShutdown;
            ownerClose = owner.DisposeAsync().AsTask();
            await fixture.Coding.Closing.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.False(original.IsCompleted); Assert.False(windowClose.IsCompleted); Assert.False(ownerClose.IsCompleted);
            Assert.Same(ownerClose, owner.DisposeAsync().AsTask());
            fixture.Coding.Release.TrySetResult();
            // No RunJobs/dispatcher callback is needed for these original tasks to settle.
            await Task.WhenAll(original, windowClose, ownerClose).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.True(fixture.Coding.DrainHttpConfirmed); Assert.Equal(1, fixture.Coding.Attempts);
            Assert.Empty(owner.Controller.Scene.Words);
        }
        finally
        {
            fixture.Coding.Release.TrySetResult(); window.Close();
            await Task.WhenAll(window.ConnectionShutdown, ownerClose ?? owner.DisposeAsync().AsTask());
        }
    }

    [AvaloniaFact]
    public async Task PendingProposalCannotBeSentUntilOriginalProposerEvidenceCompletes()
    {
        await using var fixture = await BaselineProposalTests.Case.Open(dispatch: action => Dispatcher.UIThread.Post(action));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Coding.BeforeReturn = async ct =>
        {
            Assert.True(await fixture.Owner.RefreshAsync(ct)); entered.TrySetResult(); await release.Task;
        };
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Find<Button>(window, "ProposeRevisionButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken); Settle();
            fixture.Owner.Controller.Select(Assert.Single(fixture.Owner.Controller.Scene.PendingProposals).Id, InspectorTab.Inspector);
            Assert.False(window.ActionCompletion.IsCompleted);
            Find<TextBox>(window, "ComposerInput").Text = Words; Settle();
            Assert.False(Find<Button>(window, "SendButton").IsEnabled);
            Find<Button>(window, "SendButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Empty(fixture.Owner.Controller.Scene.Words);
            release.TrySetResult(); await window.ActionCompletion; Settle();
            Assert.True(Find<Button>(window, "SendButton").IsEnabled);
            Assert.Equal(Words, Find<TextBox>(window, "ComposerInput").Text);
        }
        finally { release.TrySetResult(); window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task ChangedInspectedBytesRemainUnconfirmedWithoutExecutionOrRetry()
    {
        await using var fixture = await UiBaseline(); var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            await ClickAction(window, "ReviewBaselineButton");
            var run = Find<Button>(window, "RunBaselineCheckButton");
            await File.AppendAllTextAsync(owner.BaselineImporter!.Source.SnapshotPath, "changed", TestContext.Current.CancellationToken);
            await ClickAction(window, "RunBaselineCheckButton");
            Assert.Equal(BaselineCheckState.Unconfirmed, owner.BaselineCheckStatus.State);
            Assert.Null(owner.BaselineCheckStatus.MeasurementAvailable); Assert.Empty(owner.Controller.Scene.Checks);
            Assert.Empty(Buttons(window, "RunBaselineCheckButton")); Assert.Empty(Buttons(window, "ProposeRevisionButton"));
            run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await window.ActionCompletion; Settle();
            Assert.Null(owner.BaselineRecovery); Assert.Empty(owner.Controller.Scene.Checks);
            await ClickAction(window, "ShowConnections", startsTask: false); // The summary holds the next step.
            await ClickAction(window, "ReviewUnconfirmedCheckButton", startsTask: false);
            Assert.Contains("Measurement: not reported.", Labels(window));
            Assert.Contains(Labels(window), label => label.Contains("not fully confirmed", StringComparison.Ordinal));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task FailedInspectionDoesNotExposeBytesOrAnAcknowledgementButton()
    {
        await using var fixture = await UiBaseline(); var owner = fixture.Owner;
        await File.AppendAllTextAsync(owner.BaselineControl!.Source.SnapshotPath, "private path/provider-secret", TestContext.Current.CancellationToken);
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            await ClickAction(window, "ReviewBaselineButton");
            Assert.Empty(Buttons(window, "RunBaselineCheckButton"));
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBox>(), item => item.Name == "ControlSourcePreview");
            Assert.False(Find<Button>(window, "ReviewBaselineButton").IsEnabled);
            Assert.DoesNotContain(Labels(window), label => label.Contains("provider-secret", StringComparison.Ordinal) || label.Contains(fixture.Paths.Root, StringComparison.Ordinal));
            Assert.Equal(BaselineCheckState.NotStarted, owner.BaselineCheckStatus.State);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task UnconfirmedRecordedCheckRetainsActualMeasurementWithoutARepostOrAdoptedReceipt()
    {
        var handler = new LostCheckResponse();
        await using var fixture = await UiBaseline(handler); var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            await ClickAction(window, "ReviewBaselineButton");
            await ClickAction(window, "RunBaselineCheckButton");
            Assert.NotNull(handler.Committed); Assert.Equal(1, handler.Posts);
            Assert.Equal(BaselineCheckState.Unconfirmed, owner.BaselineCheckStatus.State);
            Assert.Equal(23, owner.BaselineCheckStatus.RowCount); Assert.True(owner.BaselineCheckStatus.MeasurementAvailable);
            Assert.Null(owner.BaselineCheckStatus.ReceiptConfirmed); Assert.Null(owner.BaselineCheckStatus.CanonicalConfirmed);
            Assert.Contains("not fully confirmed", Assert.IsType<TextBlock>(Find<Button>(window, "TaskCheckFactsButton").Content).Text, StringComparison.Ordinal);
            Assert.True(await owner.RefreshAsync(TestContext.Current.CancellationToken)); Settle();
            Assert.Single(owner.Controller.Scene.Checks); // A tail packet cannot repair the lost returned receipt.
            await ClickAction(window, "ShowConnections", startsTask: false); // The summary holds the next step.
            Assert.Contains("The check outcome is unconfirmed. Review its details and receipt status.", Labels(window));
            await ClickAction(window, "ReviewUnconfirmedCheckButton", startsTask: false);
            Assert.Equal(InspectorTab.Inspector, owner.Controller.Tab);
            Assert.True(Find<StackPanel>(window, "TaskCheckFactsDetails").IsEffectivelyVisible);
            Assert.Contains("Failed · 23 rows recovered. Missing row: 17", Labels(window));
            Assert.Contains(Labels(window), label => label.StartsWith("Recording receipt: not reported.", StringComparison.Ordinal));
            Assert.Empty(Buttons(window, "RunBaselineCheckButton")); Assert.Empty(Buttons(window, "ProposeRevisionButton"));
            Assert.Empty(Buttons(window, "InspectBaselineCheckButton")); Assert.Equal(1, handler.Posts);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task ControlledNonStoryMeasurementIsDisplayedAsObserved()
    {
        await using var fixture = await BaselineProposalTests.Case.Open(dispatch: action => Dispatcher.UIThread.Post(action));
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Assert.Equal(22, fixture.Owner.BaselineCheckStatus.RowCount);
            OpenCheckFacts(window);
            Assert.Contains("Failed · 22 rows recovered. Missing rows: 17, 18", Labels(window));
            Assert.DoesNotContain(Labels(window), label => label.Contains("23 of 24", StringComparison.Ordinal));
            await ClickAction(window, "InspectBaselineCheckButton", startsTask: false);
            Assert.Equal(fixture.Owner.BaselineRecovery!.Recovery.Measurement.Id, fixture.Owner.Controller.Selection);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    private static async Task<UiFixture> UiBaseline(HttpMessageHandler? handler = null)
    {
        var fixture = new UiFixture();
        try
        {
            fixture.Owner = await LiveWorkspaceSession.OpenAsync(fixture.Paths.Options, action => Dispatcher.UIThread.Post(action),
                inputs => new BaselineProposalTests.ProposerCoding(inputs, BaselineRecoveryTests.ControlledImporter, BaselineRecoveryTests.ControlledExporter),
                TestContext.Current.CancellationToken, handler);
            Assert.Equal(BaselineGenerationState.AwaitingSourceInspection, (await fixture.Owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken)).State);
            return fixture;
        }
        catch { await fixture.DisposeAsync(); throw; }
    }
    private sealed class UiFixture : IAsyncDisposable
    {
        internal LiveWorkspaceTests.Paths Paths { get; } = new(shortPath: true);
        internal LiveWorkspaceSession Owner { get; set; } = null!;
        public async ValueTask DisposeAsync() { try { if (Owner is not null) await Owner.DisposeAsync(); } finally { Paths.Dispose(); } }
    }
    private sealed class LostCheckResponse() : DelegatingHandler(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false })
    {
        internal int Posts { get; private set; }
        internal RecordedEvent? Committed { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("/checks", request.RequestUri!.AbsolutePath); Posts++;
            using var response = await base.SendAsync(request, ct);
            Committed = await response.Content.ReadFromJsonAsync<RecordedEvent>(SceneEventJson.Options, ct);
            throw new IOException("private controlled receipt loss");
        }
    }

    private static IEnumerable<string> Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>().Select(item => item.Text ?? "");
    private static IEnumerable<Button> Buttons(Window window, string name) => window.GetLogicalDescendants().OfType<Button>().Where(item => item.Name == name);
    private static async Task ClickAction(MainWindow window, string name, bool startsTask = true)
    {
        if (name is "InspectFixedCheckButton" or "InspectBaselineCheckButton") OpenCheckFacts(window);
        var button = Find<Button>(window, name); Assert.True(button.IsEnabled);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (startsTask) await window.ActionCompletion;
        Settle();
    }
    private static void Capture(Window window, string name)
    {
        Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var folder = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
    private static void OpenCheckFacts(Window window)
    {
        if (window.GetLogicalDescendants().OfType<StackPanel>().Any(item => item.Name == "TaskCheckFactsDetails")) return;
        Find<Button>(window, "TaskCheckFactsButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
    }

    private static T Find<T>(Window window, string name) where T : Control
        => Assert.IsType<T>(Assert.Single(window.GetLogicalDescendants().OfType<T>(), item => item.Name == name));
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
}
