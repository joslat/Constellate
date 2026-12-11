using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class RecordedViewsTests
{
    [Fact]
    public void CapturedNonUserWordsRetainTheirRecordedAuthorInTheTimeline()
    {
        var document = WithAssistantWords();
        var model = TimelineProjection.Create(document, document.At(22));
        var mark = Assert.Single(model.Marks, item => item.Id == "assistant-turn");
        var lane = Assert.Single(model.Lanes, item => item.Id == mark.Lane);
        Assert.NotEqual("You", lane.Label);
        Assert.Equal("assistant", lane.Author);
        Assert.Contains("assistant", lane.Label, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void InspectorAndTimelineLegendDoNotAttributeAnotherAuthorsWordsToTheUser()
    {
        var controller = new ReplayController(WithAssistantWords());
        controller.Seek(22); controller.Select("assistant-turn", InspectorTab.Inspector); controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            Assert.DoesNotContain(Labels(window), label => label == "Your recorded words");
            Assert.Contains(Labels(window), label => label == "Author: assistant");
            Assert.DoesNotContain(Labels(window), label => label.Contains("your recorded words", StringComparison.OrdinalIgnoreCase));
            Assert.Contains("assistant-turn", Find<TimelineCanvas>(window, "TimelineCanvas").VisibleNodeIds);
            Capture(window, "timeline-authors.png");
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData("you")]
    [InlineData("unattributed")]
    public void SourceSessionNamesCannotCollideWithInternalTimelineLanes(string session)
    {
        var document = ReplayDocument.FromAuthoredEvents(ReplayTests.Story().Events.Select(item =>
            item.Session == "chat-4" ? item with { Session = session } : item));
        var controller = new ReplayController(document);
        controller.ShowMoment(StoryMoment.Passing); controller.SetView(ReplayView.Timeline);
        var model = TimelineProjection.Create(document, controller.Scene);
        Assert.Equal(model.Lanes.Count, model.Lanes.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count());
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            Assert.Contains("ctx-import-02", canvas.VisibleNodeIds);
            Assert.Contains("r2-17-before", canvas.VisibleNodeIds);
            var point = canvas.PositionOf(session);
            Assert.NotNull(point);
            var scroll = canvas.GetLogicalAncestors().OfType<ScrollViewer>().First();
            scroll.Offset = new Vector(0, Math.Max(0, point.Value.Y - scroll.Viewport.Height / 2));
            Settle();
            Assert.InRange(canvas.TranslatePoint(point.Value, scroll)!.Value.Y, 0, scroll.Viewport.Height - 1);
            ClickAt(window, canvas.TranslatePoint(point.Value, window)!.Value);
            Assert.Equal(session, controller.Selection);
            Assert.Contains(Labels(window), label => label == controller.Scene.Sessions[session].Role);
            var identity = Assert.Single(window.GetLogicalDescendants().OfType<TextBlock>(), label => label.Text == session);
            Assert.False(identity.IsVisible);
            Find<Avalonia.Controls.Primitives.ToggleButton>(window, "FullDetail").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Settle(); Assert.True(identity.IsEffectivelyVisible);
            Assert.Equal(session, controller.Selection); Assert.False(controller.CanCompose);
            Assert.DoesNotContain(Labels(window), label => label.Contains("Your recorded words", StringComparison.Ordinal));
        }
        finally { window.Close(); }
    }

    [Fact]
    public void TimelineUsesAppliedPrefixAndKeepsUnknownProposalTimeOutOfTheTimeAxis()
    {
        var document = ReplayTests.Story();
        var waiting = TimelineProjection.Create(document, document.At(14));
        Assert.Equal(new[] { "chat-1", "chat-2", "chat-3" }, waiting.Lanes.Where(lane => lane.Kind == TimelineLaneKind.Session).Select(lane => lane.SessionId));
        Assert.Null(Assert.Single(waiting.Marks, mark => mark.Kind == TimelineMarkKind.Proposal).At);
        Assert.DoesNotContain(waiting.Marks, mark => mark.Id is "turn-10-47" or "ctx-import-02" or "r2-17-before");
        Assert.Equal(document.Events.Single(item => item.Kind == SceneKind.FileWritten && item.Session == "chat-1").At,
            Assert.Single(waiting.Marks, mark => mark.Id == "ImportBatch.cs@1").At);
        Assert.Contains("staging anchors", waiting.TimingNote);
        var finalAuthored = TimelineProjection.Create(document, document.At(21));
        Assert.Null(Assert.Single(finalAuthored.Marks, mark => mark.Kind == TimelineMarkKind.Proposal).At);
        Assert.Equal(3, finalAuthored.Rules.Count);

        var records = document.Events.Select(item => new RecordedEvent(item,
            new EventReceipt("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(item.Kind == SceneKind.ToolReturned ? ProjectionDisposition.RawOnly : ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
        var canonical = ReplayDocument.FromRecordedEvents(records);
        var final = TimelineProjection.Create(canonical, canonical.At(21));
        Assert.Equal("ctx-review-02", Assert.Single(final.Marks, mark => mark.Kind == TimelineMarkKind.Delivery).Id);
        Assert.DoesNotContain("authored", final.TimingNote, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReplacedDeliveryFilterPreservesTheControlAndCheckFactsWithoutInventingDeliveries()
    {
        var document = ReplayTests.Story();
        var scene = document.At(21);
        var all = TimelineProjection.Create(document, scene);
        var filtered = TimelineProjection.Create(document, scene, replacedDeliveriesOnly: true);
        Assert.Equal(5, all.Marks.Count(mark => mark.Kind == TimelineMarkKind.Delivery));
        Assert.Equal(new[] { "ctx-import-01", "ctx-review-01" }, filtered.Marks.Where(mark => mark.Kind == TimelineMarkKind.Delivery).Select(mark => mark.Id));
        Assert.Equal(all.Marks.Count(mark => mark.Kind == TimelineMarkKind.Check), filtered.Marks.Count(mark => mark.Kind == TimelineMarkKind.Check));
        Assert.Contains(filtered.Lanes, lane => lane.SessionId == "chat-2");
        Assert.Equal(21, scene.Seq);
    }

    [Fact]
    public void MemoryShowsOnlyRecordedRulesAndPreservesExactRevisionWordsAndAssociations()
    {
        var document = ReplayTests.Story();
        var before = MemoryProjection.Decisions(document.At(14));
        Assert.Equal(2, before.Count);
        var waiting = Assert.Single(before, item => item.Key == "import.checkpoint");
        Assert.Equal("checkpoint-r1", waiting.Head!.Id);
        Assert.Null(Assert.Single(waiting.Pending).Text);
        Assert.DoesNotContain(waiting.Revisions, revision => revision.WordsId is not null);

        var scene = document.At(21);
        var decision = Assert.Single(MemoryProjection.Decisions(scene), item => item.Key == "import.checkpoint");
        Assert.Equal("The importer must save each row and its checkpoint together.", decision.Head!.Text);
        Assert.Equal(2, decision.Recipients);
        Assert.Empty(decision.Pending);
        var old = MemoryProjection.Associations(scene, scene.Rules["checkpoint-r1"]);
        Assert.Equal(new[] { "chat-1", "chat-3" }, old.Deliveries.Select(item => item.Session));
        Assert.Equal("ImportBatch.cs@1", Assert.Single(old.Artifacts).Id);
        Assert.False(Assert.Single(old.Checks).Passed);
        var current = MemoryProjection.Associations(scene, decision.Head);
        Assert.Equal("ImportBatch.cs@2", Assert.Single(current.Artifacts).Id);
        Assert.True(Assert.Single(current.Checks).Passed);
        Assert.DoesNotContain(current.Artifacts, item => item.Session == "chat-2");
        Assert.Equal("import.checkpoint", MemoryProjection.SelectedKey(scene, "r2-17-before"));
    }

    [Fact]
    public void MultiRevisionPacketIsOneTimelineDeliveryAndAmbiguousHistoryDoesNotChooseAMemoryRule()
    {
        var story = ReplayTests.Story().Events;
        var recall = story[^1] with { Seq = 22, SourceId = "test:recall", Session = "chat-4", Kind = SceneKind.ToolReturned,
            Payload = System.Text.Json.JsonSerializer.SerializeToElement(new
            {
                tool = "recall", Packet = new { id = "multi-rule-packet" },
                Revision = new[] { new { id = "checkpoint-r2" }, new { id = "summary-format-r1" } }, basis = "hook returned"
            }) };
        var document = ReplayDocument.FromAuthoredEvents(story.Append(recall));
        var scene = document.At(22);
        var timeline = TimelineProjection.Create(document, scene);
        Assert.Equal(6, timeline.Marks.Count(mark => mark.Kind == TimelineMarkKind.Delivery));
        Assert.Equal(2, Assert.Single(timeline.Marks, mark => mark.Id == "multi-rule-packet").Revisions.Count);
        Assert.Null(MemoryProjection.SelectedKey(scene, "multi-rule-packet"));
        Assert.Null(MemoryProjection.SelectedKey(scene, "r2-17-before"));
    }

    [Fact]
    public void LateRawObservationKeepsThePrefixFactsAndDoesNotMoveKnownRevisionExtentBackwards()
    {
        var story = ReplayTests.Story().Events;
        var late = story[0] with { Seq = 22, SourceId = "test:late", Kind = SceneKind.UsageRead, At = story[0].At.AddHours(-1),
            Payload = System.Text.Json.JsonSerializer.SerializeToElement(new { notReported = true }) };
        var document = ReplayDocument.FromRecordedEvents(story.Append(late).Select(item => new RecordedEvent(item,
            new EventReceipt("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(item == late ? ProjectionDisposition.RawOnly : ProjectionDisposition.Applied, ExportStatus.NotApplicable, item == late))));
        var scene = document.At(22);
        var timeline = TimelineProjection.Create(document, scene);
        Assert.Equal(late.At, timeline.Clock);
        Assert.Equal(story[^1].At, timeline.ObservedThrough);
        Assert.True(timeline.From <= timeline.Clock);
        Assert.Equal(5, timeline.Marks.Count(mark => mark.Kind == TimelineMarkKind.Delivery));
        Assert.DoesNotContain(timeline.Marks, mark => mark.Id == late.SourceId);
    }

    [AvaloniaFact]
    public void NativeNavigationAndTimelineMarkersKeepTheSharedClockScopeAndSelection()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Click(window, Find<Button>(window, "TimelineViewButton"));
            Settle();
            var timeline = Find<TimelineCanvas>(window, "TimelineCanvas");
            var point = timeline.PositionOf("ctx-import-02");
            Assert.NotNull(point);
            // Scrolled to first, as a person would: where the legend above wraps onto more lines (a Mac's text, issue 4), the mark sits
            // below the Timeline's visible part, and a click at its place lands on what is shown there instead.
            timeline.BringIntoView(new Rect(point.Value, new Size(1, 1)).Inflate(12));
            ClickAt(window, timeline.TranslatePoint(SettledPosition(timeline, "ctx-import-02"), window)!.Value);
            Assert.Equal("ctx-import-02", controller.Selection);
            var scene = controller.Scene;
            Click(window, Find<Button>(window, "MemoryViewButton"));
            Assert.Equal(ReplayView.Memory, controller.View);
            Assert.Same(scene, controller.Scene);
            Assert.Equal("checkpoint-lab", controller.Scene.Workspace);
            Assert.Equal("resume-import", controller.Scene.Task);
            Assert.Equal("ctx-import-02", controller.Selection);
            Assert.False(Find<TextBox>(window, "AskMemoryInput").IsEnabled);
            Assert.False(Find<TextBox>(window, "ComposerInput").IsEnabled);
            Click(window, Find<Button>(window, "WorkspaceViewButton"));
            Assert.Equal("ctx-import-02", controller.Selection);
            Assert.Equal(21, controller.Scene.Seq);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void OverlappingTimelineMarkersUseTheNearestMarkForHoverAndSelection()
    {
        const string packet = "ctx-import-01";
        const string file = "ImportBatch.cs@1";
        var events = ReplayTests.Story().Events;
        var deliveryTime = events.Single(item => item.Session == "chat-1" && item.Kind == SceneKind.ToolReturned).At;
        var document = ReplayDocument.FromAuthoredEvents(events.Select(item => item.Session == "chat-1" && item.Kind == SceneKind.FileWritten
            ? item with { At = deliveryTime.AddSeconds(25) } : item));
        var controller = new ReplayController(document);
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Timeline);
        var scene = controller.Scene;
        var window = App.CreateWindow(controller);
        window.Width = 1100;
        window.Height = 760;
        window.Show();
        try
        {
            Settle();
            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            var packetPoint = Assert.IsType<Point>(canvas.PositionOf(packet));
            var filePoint = Assert.IsType<Point>(canvas.PositionOf(file));
            Assert.Equal(packetPoint.Y, filePoint.Y);
            Assert.InRange(filePoint.X - packetPoint.X, 1, 9);
            var scroll = canvas.GetLogicalAncestors().OfType<ScrollViewer>().First();
            scroll.Offset = new Vector(0, Math.Max(0, packetPoint.Y - scroll.Viewport.Height / 2));
            Settle();

            Inspect(packet, packetPoint);
            Inspect(file, filePoint);
            Assert.Same(scene, controller.Scene);
            Assert.False(controller.CanCompose);

            void Inspect(string id, Point point)
            {
                Assert.InRange(canvas.TranslatePoint(point, scroll)!.Value.Y, 0, scroll.Viewport.Height - 1);
                var location = canvas.TranslatePoint(point, window)!.Value;
                window.MouseMove(location);
                Settle();
                Assert.Equal(ReplayLabels.Tip(scene, id, false), ToolTip.GetTip(canvas));
                ClickAt(window, location);
                Assert.Equal(id, controller.Selection);
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CoincidentDeliveriesHaveSeparateSelectableCaptions()
    {
        const string earlier = "ctx-review-01";
        const string later = "ctx-review-02";
        var events = ReplayTests.Story().Events;
        var deliveryTime = events.Single(item => item.Session == "chat-3" && item.Kind == SceneKind.ToolReturned).At;
        var document = ReplayDocument.FromAuthoredEvents(events.Select(item => item.Seq == 16
            ? item with { At = deliveryTime } : item));
        var controller = new ReplayController(document);
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Timeline);
        var scene = controller.Scene;
        var window = App.CreateWindow(controller); window.Width = 1100; window.Height = 760; window.Show();
        try
        {
            Click(window, Find<Button>(window, "FullDetail"));
            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            var marker = Assert.IsType<Point>(canvas.PositionOf(earlier));
            Assert.Equal(marker, canvas.PositionOf(later));
            var scroll = canvas.GetLogicalAncestors().OfType<ScrollViewer>().First();
            scroll.Offset = new Vector(0, Math.Max(0, marker.Y - scroll.Viewport.Height / 2));
            Settle();

            var first = Assert.IsType<Rect>(canvas.CaptionBounds(earlier));
            var second = Assert.IsType<Rect>(canvas.CaptionBounds(later));
            Assert.False(first.Intersects(second));
            Inspect(earlier, first.Center);
            Inspect(later, second.Center);
            Assert.Equal(first, canvas.CaptionBounds(earlier));
            Assert.Equal(second, canvas.CaptionBounds(later));
            Assert.Same(scene, controller.Scene);
            Assert.False(controller.CanCompose);

            void Inspect(string id, Point point)
            {
                Assert.True(new Rect(scroll.Viewport).Contains(canvas.TranslatePoint(point, scroll)!.Value));
                ClickAt(window, canvas.TranslatePoint(point, window)!.Value);
                Assert.Equal(id, controller.Selection);
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TimelineKeyboardFocusAndSelectionAreSeparate()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Timeline);
        var scene = controller.Scene;
        var result = controller.Selection;
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            var nativeFocus = Find<Button>(window, "TimelineDeliveriesButton").FocusAdorner;
            Assert.NotNull(nativeFocus);
            Assert.Same(nativeFocus, Find<CheckBox>(window, "ReplacedDeliveriesFilter").FocusAdorner);
            Assert.Same(nativeFocus, Find<Button>(window, "FullDetail").FocusAdorner);
            Assert.True(canvas.Focus(NavigationMethod.Tab));
            Assert.Equal(result, controller.Selection);

            Press(Key.Enter);
            Assert.Equal(ReplaySelectionKind.RecordedTurn, controller.SelectionKind);
            var first = controller.Selection;
            Press(Key.Down);
            Assert.Equal(first, controller.Selection);
            Press(Key.Enter);
            Assert.NotEqual(first, controller.Selection);
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
            Assert.Same(scene, controller.Scene);
            Assert.False(controller.CanCompose);

            Press(Key.Up);
            var scroll = canvas.GetLogicalAncestors().OfType<ScrollViewer>().First();
            scroll.Offset = new Vector(0, scroll.Extent.Height);
            controller.Seek(12);
            Settle();
            Press(Key.Enter);
            Assert.Equal("checkpoint-r1", controller.Selection);
            var point = Assert.IsType<Point>(canvas.PositionOf("checkpoint-r1"));
            Assert.True(new Rect(scroll.Viewport).Contains(canvas.TranslatePoint(point, scroll)!.Value));
            controller.Seek(0);
            Settle();
            Assert.False(canvas.Focusable);
            Assert.True(Find<Button>(window, "TimelineDeliveriesButton").IsFocused);

            void Press(Key key) { window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null); Settle(); }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TimelineWithoutADrawableLaneLeavesFocusOnNativeControls()
    {
        var delivery = ReplayTests.Story().Events.Single(item => item.Seq == 13);
        var controller = new ReplayController(ReplayDocument.FromAuthoredEvents([delivery]));
        controller.Seek(delivery.Seq);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            var timeline = Find<TimelineView>(window, "TimelineView");
            Assert.Contains(timeline.Projection.Marks, mark => mark.Id == "ctx-review-01");
            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            Assert.Empty(canvas.VisibleNodeIds);
            Assert.False(canvas.Focusable);
            Assert.True(Find<Button>(window, "TimelineDeliveriesButton").Focus(NavigationMethod.Tab));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task TimelineClockStepsEaseMarksAndRemoveTheirHitTargetsImmediately()
    {
        const string id = "ctx-review-01";
        var controller = new ReplayController(ReplayTests.Story());
        controller.Seek(12); controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            Assert.Null(canvas.Transitions);
            controller.Step(1); Settle();
            Assert.Equal(13, controller.Scene.Seq);
            Assert.NotNull(canvas.Transitions);
            Assert.Contains(id, canvas.VisibleNodeIds);
            var arrival = canvas.PositionOf(id);
            await Task.Delay(InteractionVisuals.MarkMotionDuration + TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken); Settle();
            Assert.Equal(1, canvas.ObservationEmphasis, 5);
            Assert.Equal(arrival, canvas.PositionOf(id));

            controller.Step(-1);
            Assert.Null(canvas.PositionOf(id));
            Settle();
            Assert.NotNull(canvas.Transitions);
            Assert.DoesNotContain(id, canvas.VisibleNodeIds);
            Assert.Null(canvas.CaptionBounds(id));
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            Assert.Null(canvas.Transitions);
            Assert.Equal(1, canvas.ObservationEmphasis);
            controller.Step(1); Settle();
            Assert.Null(canvas.Transitions);
            Assert.Equal(arrival, canvas.PositionOf(id));

            Find<CheckBox>(window, "ReducedMotion").IsChecked = false;
            controller.Seek(12); Settle();
            controller.Seek(13); Settle();
            Assert.Null(canvas.Transitions);
            Assert.Equal(arrival, canvas.PositionOf(id));
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TimelineKeepsAnArrivingMarkInMotionAcrossConsecutiveClockFrames()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.Seek(12);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            var timeline = Find<TimelineView>(window, "TimelineView");
            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            controller.Step(1);
            var arrived = timeline.Projection.Marks.Single(mark => mark.Id == "ctx-review-01");
            Assert.InRange(canvas.AppearanceOf(arrived), .15, .99);
            controller.Step(1);
            Assert.InRange(canvas.AppearanceOf(arrived), .15, .99);
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            Assert.Equal(1, canvas.AppearanceOf(arrived));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void WorkspaceGraphFadesInNewMarksDuringPlayAndHonorsLessMotion()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.Seek(8);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            var play = Find<Button>(window, "ReplayPlayPause");
            Assert.DoesNotContain("SummaryExport.cs@1", canvas.VisibleNodeIds);
            Click(window, play);
            window.HoldReplayTimerForTests();
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            window.AdvanceReplayPlayback(WalkthroughFixesTests.Playback(controller.Document, 1.125));
            Settle();
            Assert.Equal(9, controller.Scene.Seq);
            Assert.Contains("SummaryExport.cs@1", canvas.VisibleNodeIds);
            Assert.InRange(canvas.MarkOpacity("SummaryExport.cs@1"), .15, .99);
            Assert.Equal(1, canvas.MarkOpacity("chat-2", "live"));
            window.AdvanceReplayPlayback(WalkthroughFixesTests.Playback(controller.Document, 2.125));
            Assert.InRange(canvas.MarkOpacity("SummaryExport.cs@1"), .15, .99);
            Capture(window, "workspace-play-mark-arrival.png");
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            Assert.Equal(1, canvas.MarkOpacity("SummaryExport.cs@1"));
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ReplayTransportPlaysObservedStepsPausesAndReachesTheEnd()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.SetView(ReplayView.Timeline);
        controller.Seek(12);
        controller.Select("ctx-review-01");
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            var transport = Find<Grid>(window, "ReplayTransport");
            var play = Find<Button>(window, "ReplayPlayPause");
            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            Assert.True(transport.IsEffectivelyVisible);
            Assert.True(play.Focus(NavigationMethod.Tab));
            Press(play);
            window.HoldReplayTimerForTests();
            Assert.Equal("Pause recording", Avalonia.Automation.AutomationProperties.GetName(play));
            window.AdvanceReplayPlayback(WalkthroughFixesTests.Playback(controller.Document, 1.125));
            Assert.Equal(13, controller.Scene.Seq);
            Assert.NotNull(canvas.Transitions);
            Assert.True(play.IsFocused);

            Press(play);
            window.AdvanceReplayPlayback(MainWindow.LongestReplay);
            Assert.Equal(13, controller.Scene.Seq);
            Press(play);
            window.AdvanceReplayPlayback(MainWindow.LongestReplay);
            Assert.Equal(controller.Document.LastSequence, controller.Scene.Seq);
            Assert.Equal("ctx-review-01", controller.Selection);
            Assert.Equal("Play recording", Avalonia.Automation.AutomationProperties.GetName(play));
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }

        static void Press(Button button) => button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
    }

    [AvaloniaFact]
    public void ConnectedTimelinePlaysHistoryAndReturnsToLiveOnlyOnRequest()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.Connect("controlled workspace");
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            var transport = Find<Grid>(window, "ReplayTransport");
            // Live work keeps the controls in place. Go to start and Play lead into replay; Go to end is greyed: live is the end.
            Assert.True(transport.IsVisible && transport.IsEnabled);
            Assert.True(Find<Button>(window, "ReplayPlayPause").IsEnabled && Find<Button>(window, "ReplayStart").IsEnabled);
            Assert.False(Find<Button>(window, "ReplayEnd").IsEnabled);

            controller.ShowMoment(StoryMoment.Waiting);
            Assert.True(transport.IsVisible && transport.IsEnabled);
            Assert.False(controller.CanCompose);
            var play = Find<Button>(window, "ReplayPlayPause");
            PressPlay();
            window.AdvanceReplayPlayback(MainWindow.LongestReplay);
            Assert.Equal(controller.Document.LastSequence, controller.Scene.Seq);
            Assert.True(controller.IsConnected && !controller.FollowingLive && !controller.CanCompose);

            controller.ShowMoment(StoryMoment.Waiting);
            var waiting = controller.Scene.Seq;
            PressPlay();
            var temporalTail = controller.Document.Events[^1];
            var arriving = temporalTail with
            {
                Seq = temporalTail.Seq + 1, SourceId = "connected-transport-arrival", At = temporalTail.At.AddSeconds(1),
                Kind = SceneKind.UsageRead, Payload = System.Text.Json.JsonSerializer.SerializeToElement(new { notReported = true })
            };
            controller.Receive(ReplayDocument.FromAuthoredEvents(controller.Document.Events.Append(arriving)));
            window.AdvanceReplayPlayback(MainWindow.LongestReplay);
            Assert.Equal(waiting, controller.Scene.Seq);
            Assert.Equal("Play recording", Avalonia.Automation.AutomationProperties.GetName(play));

            var live = Find<Button>(window, "LiveButton");
            Assert.Equal("Live", live.Content);
            Click(window, live);
            Assert.True(transport.IsVisible && transport.IsHitTestVisible);
            Assert.True(transport.IsEnabled && play.IsEnabled);
            Assert.False(Find<Button>(window, "ReplayEnd").IsEnabled);
            Assert.Equal("Play recording", Avalonia.Automation.AutomationProperties.GetName(play));
            Assert.True(controller.FollowingLive);

            void PressPlay() => play.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ReplayTransportJumpsAcrossSparseHistoryAndStopsForManualNavigation()
    {
        var document = ReplayDocument.FromAuthoredEvents(ReplayTests.Story().Events.Select(item => item with { Seq = item.Seq * 10 }));
        var controller = new ReplayController(document);
        controller.Seek(document.LastSequence);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            Press("ReplayPlayPause");
            Assert.Equal(0, controller.Scene.Seq);
            window.AdvanceReplayPlayback(WalkthroughFixesTests.Playback(document, 2.25));
            Assert.Equal(document.Events[1].Seq, controller.Scene.Seq);
            controller.ShowMoment(StoryMoment.Waiting);
            var waiting = controller.Scene.Seq;
            window.AdvanceReplayPlayback(MainWindow.LongestReplay);
            Assert.Equal(waiting, controller.Scene.Seq);
            Press("ReplayEnd");
            Assert.Equal(document.LastSequence, controller.Scene.Seq);
            Press("ReplayStart");
            Assert.Equal(0, controller.Scene.Seq);

            Assert.True(Find<Button>(window, "ReplayPlayPause").Focus(NavigationMethod.Tab));
            Press("ReplayPlayPause");
            controller.SetView(ReplayView.Memory);
            Assert.True(Find<Button>(window, "MemoryViewButton").IsFocused);
            window.AdvanceReplayPlayback(MainWindow.LongestReplay);
            Assert.Equal(0, controller.Scene.Seq);
            controller.Connect("controlled workspace");
            controller.SetView(ReplayView.Workspace);
            Assert.False(Find<Button>(window, "ReplayEnd").IsEnabled);
            Assert.True(Find<Button>(window, "ReplayStart").IsEnabled);
            Assert.True(controller.FollowingLive);
        }
        finally { window.Close(); }

        void Press(string name) => Find<Button>(window, name).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
    }

    [AvaloniaFact]
    public void ReplayTransportFitsAtMinimumWidthWithFullDetailAndWidenedInspector()
    {
        var story = ReplayTests.Story().Events;
        var tail = Enumerable.Range(22, 119).Select(sequence => story[^1] with
        {
            Seq = sequence, SourceId = "transport-layout:" + sequence, At = story[^1].At.AddSeconds(sequence),
            Kind = SceneKind.UsageRead, Payload = System.Text.Json.JsonSerializer.SerializeToElement(new { notReported = true })
        });
        var document = ReplayDocument.FromAuthoredEvents(story.Concat(tail));
        var controller = new ReplayController(document);
        controller.SetView(ReplayView.Timeline);
        controller.Seek(12);
        var window = App.CreateWindow(controller);
        window.Width = 1100; window.Height = 760; window.Show();
        try
        {
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            Click(window, Find<Avalonia.Controls.Primitives.ToggleButton>(window, "FullDetail"));
            var rail = Find<Border>(window, "InspectorRail");
            var initialWidth = rail.Width;
            var grip = Find<Border>(window, "ResizeInspectorRail");
            Assert.True(grip.Focus(NavigationMethod.Tab));
            for (var index = 0; index < 4; index++)
            {
                window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
                window.KeyRelease(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
            }
            Settle();
            Assert.True(rail.Width > initialWidth);

            var transport = Find<Grid>(window, "ReplayTransport");
            var scrubber = Find<Slider>(window, "ReplayScrubber");
            var sliderColumn = Assert.IsType<Grid>(transport.Parent);
            Assert.InRange(transport.Bounds.X, 0, sliderColumn.Bounds.Width);
            Assert.True(transport.Bounds.Right <= sliderColumn.Bounds.Width);
            Assert.True(transport.Bounds.Top >= scrubber.Bounds.Bottom);
            var thumb = scrubber.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.Thumb>().Single();
            var thumbTop = thumb.TranslatePoint(default, scrubber)!.Value.Y;
            Assert.InRange(thumbTop, 0, scrubber.Bounds.Height - thumb.Bounds.Height);
            var thumbBottom = thumb.TranslatePoint(new Point(0, thumb.Bounds.Height), window)!.Value.Y;
            var controlsTop = transport.TranslatePoint(default, window)!.Value.Y;
            Assert.True(controlsTop - thumbBottom >= 4, $"The drag thumb has {controlsTop - thumbBottom:F1} DIP of clearance.");
            Assert.True(transport.Bounds.Width <= 100);
            var controlsBottom = controlsTop + transport.Bounds.Height;
            var stripBottom = sliderColumn.TranslatePoint(new Point(0, sliderColumn.Bounds.Height), window)!.Value.Y;
            Assert.InRange(stripBottom - controlsBottom, 7, 9);
            var passing = Find<Button>(window, "PassingMoment");
            var historyBottom = passing.TranslatePoint(new Point(0, passing.Bounds.Height), window)!.Value.Y;
            Assert.InRange(Math.Abs(controlsBottom - historyBottom), 0, 6);
            var latest = Find<Button>(window, "LiveButton");
            Assert.Equal("Latest", latest.Content);
            Assert.Contains("128 newer recorded events", ToolTip.GetTip(latest)?.ToString(), StringComparison.Ordinal);
            Assert.True(transport.TranslatePoint(new Point(transport.Bounds.Width, 0), window)!.Value.X < latest.TranslatePoint(default, window)!.Value.X);
            Capture(window, "replay-transport-minimum.png");

            var dragFrom = thumb.TranslatePoint(new Rect(thumb.Bounds.Size).Center, window)!.Value;
            var dragTo = dragFrom + new Vector(scrubber.Bounds.Width / 4, 0);
            window.MouseDown(dragFrom, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal(12, controller.Scene.Seq);
            window.MouseMove(dragTo, RawInputModifiers.LeftMouseButton);
            Assert.True(controller.Scene.Seq > 12);
            window.MouseUp(dragTo, MouseButton.Left, RawInputModifiers.None);
            Settle();
            Click(window, Find<Button>(window, "ReplayEnd"));
            Assert.Equal(document.LastSequence, controller.Scene.Seq);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TimelineLiveArrivalsEaseAndLateReceiptsCut()
    {
        var events = ReplayTests.Story().Events;
        var input = events.Select(item => new RecordedEvent(item,
            new EventReceipt("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, item.Seq == 16))).ToArray();
        ReplayDocument At(int count) => ReplayDocument.FromRecordedEvents(input.Take(count), ReplayOrigin.ConnectedLedger);
        var controller = new ReplayController(At(12));
        controller.Connect("controlled");
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            controller.Receive(At(13)); Settle();
            Assert.NotNull(canvas.Transitions);
            Assert.Contains("ctx-review-01", canvas.VisibleNodeIds);
            controller.Receive(At(16)); Settle();
            Assert.Null(canvas.Transitions);
            Assert.Contains("ctx-review-02", canvas.VisibleNodeIds);
            Assert.True(controller.FollowingLive);
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void MemoryAndTimelineFollowScrubbingAndRenderActualViews()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            foreach (var view in new[] { ReplayView.Timeline, ReplayView.Memory })
            {
                controller.SetView(view);
                Settle();
                Click(window, Find<Button>(window, view == ReplayView.Timeline ? "TimelineDeliveriesButton" : "MemoryDecision0"));
                Capture(window, view.ToString().ToLowerInvariant() + ".png");
                Assert.Contains(Labels(window), text => text.Contains(view.ToString().ToUpperInvariant() + " · AUTHORED DESIGN PREVIEW", StringComparison.Ordinal));
            }
            var decision = Find<Button>(window, "MemoryDecision0");
            Click(window, decision);
            Assert.Equal("checkpoint-r2", controller.Selection);
            controller.Seek(14);
            Assert.Equal("checkpoint-r2", controller.Selection);
            Assert.Contains(Labels(window), text => text == "Proposal wording not reported");
            Assert.DoesNotContain(Labels(Find<MemoryView>(window, "LedgerMemoryView")), text => text == "Your exact recorded words");
            Assert.Contains(Labels(window), text => text.Contains("File marks use authored staging anchors", StringComparison.Ordinal));
            Capture(window, "memory-waiting.png");
            controller.Seek(0);
            Assert.Contains(Labels(window), text => text == "No decision observations at this clock position.");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void MemoryScopesShowOnlyTheRuleRevisionsReceivedByTheSelectedTaskOrSession()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Memory);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            var scope = Find<ComboBox>(window, "MemoryScopeChoice");
            var target = Find<ComboBox>(window, "MemoryScopeTarget");
            var original = controller.Selection;
            var old = controller.Scene.Rules["checkpoint-r1"].Text;
            var approved = controller.Scene.Rules["checkpoint-r2"].Text;
            var control = controller.Scene.Rules["summary-format-r1"].Text;
            var ask = Find<Button>(window, "AskMemory");
            var input = Find<TextBox>(window, "AskMemoryInput");
            var retry = Find<Button>(window, "RetryMemoryIndex");
            var searchRequests = 0;
            memory.AskRequested += _ => searchRequests++;
            memory.RetryRequested += () => searchRequests++;
            memory.SetSearch(new(MemorySearchState.Idle, null, null, null, null), null, allowed: true, pending: false);
            input.Text = "What was recorded?";
            Assert.True(ask.IsEnabled);

            Choose("Task");
            Assert.Equal(new[] { approved, old }.AsEnumerable(), Words());
            Assert.Contains(Labels(memory), text => text.EndsWith("Current rule at this clock", StringComparison.Ordinal));
            Assert.Contains(Labels(memory), text => text.EndsWith("Superseded revision", StringComparison.Ordinal));
            Assert.Equal(original, controller.Selection);
            Assert.False(input.IsEffectivelyVisible);
            Assert.False(ask.IsEnabled || retry.IsEnabled);
            ask.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            retry.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(0, searchRequests);

            Choose("Session");
            target.SelectedIndex = 1; Settle(); // Exporter has no recorded task, but is a recorded recipient.
            Assert.Equal(control, Assert.Single(Words()));
            var receipt = Assert.Single(memory.GetLogicalDescendants().OfType<Button>(), button => button.Tag is DeliveryNode);
            Assert.True(receipt.Focus(NavigationMethod.Tab));
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Settle();
            Assert.Equal("ctx-summary-01", controller.Selection);
            Assert.False(controller.CanCompose);
            var replacement = Assert.Single(memory.GetLogicalDescendants().OfType<Button>(), button => button.Tag is DeliveryNode);
            Assert.True(replacement.IsFocused);
            window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            window.KeyRelease(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            Assert.IsAssignableFrom<Control>(window.FocusManager?.GetFocusedElement());
            Assert.NotSame(window, window.FocusManager?.GetFocusedElement());
            Assert.True(replacement.Focus(NavigationMethod.Tab));

            controller.Seek(6); Settle();
            Assert.Empty(Words());
            Assert.Null(target.SelectedItem);
            Assert.True(scope.IsFocused);
            controller.Seek(21); Settle();
            Assert.Equal(control, Assert.Single(Words()));
            controller.SetHarnessFilter(HarnessId.ClaudeCode); Settle();
            Assert.Empty(Words());
            controller.SetHarnessFilter(null); Settle();
            Assert.Equal(control, Assert.Single(Words()));

            Choose("Personal");
            Assert.Contains(Labels(memory), text => text == "Personal memory is unavailable in this workspace.");
            Assert.Empty(Words());
            Choose("Workspace");
            Assert.True(Find<CheckBox>(window, "ShowReplacedRevisions").IsEffectivelyVisible);
            Assert.Equal(21, controller.Scene.Seq);

            string?[] Words() => memory.GetLogicalDescendants().OfType<SelectableTextBlock>()
                .Where(item => item.Name == "ScopedMemoryWords").Select(item => item.Text).ToArray();
            void Choose(string name) { scope.SelectedItem = name; Settle(); }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DeliveryOverviewAndReplacedFiltersUseTheSamePrefixWithoutChangingSelection()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            var selected = controller.Selection;
            Find<CheckBox>(window, "ReplacedDeliveriesFilter").IsChecked = true;
            Assert.Equal(selected, controller.Selection);
            Assert.Equal(2, Find<TimelineView>(window, "TimelineView").Projection.Marks.Count(mark => mark.Kind == TimelineMarkKind.Delivery));
            Click(window, Find<Button>(window, "TimelineDeliveriesButton"));
            Assert.Null(controller.Selection);
            Assert.Contains(Labels(window), text => text == "RECORDED DELIVERIES");
            Assert.Contains(Labels(window), text => text.Contains("ctx-summary-01", StringComparison.Ordinal));
            controller.SetView(ReplayView.Memory);
            Click(window, Find<Button>(window, "MemoryDecision0"));
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            Find<Avalonia.Controls.Primitives.ToggleButton>(window, "FullDetail").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Contains(Labels(memory), text => text == "checkpoint-r1");
            Find<CheckBox>(window, "ShowReplacedRevisions").IsChecked = false;
            Assert.DoesNotContain(Labels(memory), text => text == "checkpoint-r1");
            Assert.Equal("checkpoint-r2", controller.Selection);
            Assert.Equal(21, controller.Scene.Seq);
        }
        finally { window.Close(); }
    }

    private static void Capture(Window window, string name)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered");
        Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
    private static ReplayDocument WithAssistantWords()
    {
        var story = ReplayTests.Story().Events;
        var at = story[^1].At.AddMinutes(1);
        var turn = story[^1] with { Seq = 22, SourceId = "test:assistant-words", Session = null, At = at, Kind = SceneKind.TurnEnded,
            Payload = System.Text.Json.JsonSerializer.SerializeToElement(new
            { Interaction = new { id = "assistant-turn", author = "assistant", text = "An observed assistant response.", at } }) };
        return ReplayDocument.FromAuthoredEvents(story.Append(turn));
    }
    private static string[] Labels(Control root) => root.GetLogicalDescendants().OfType<TextBlock>().Select(item => item.Text).OfType<string>().ToArray();
    private static T Find<T>(Window window, string name) where T : Control => window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);
    private static void Click(Window window, Control control)
    {
        Settle();
        ClickAt(window, control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value);
    }
    private static void ClickAt(Window window, Point point)
    { window.MouseDown(point, MouseButton.Left, RawInputModifiers.None); window.MouseUp(point, MouseButton.Left, RawInputModifiers.None); Settle(); }
    // The mark's place once two settled frames agree (issue 11). Under a full run's load a later layout or render pass can
    // still move the marks after the first settle, and a click at the older place lands on a neighbouring mark.
    private static Point SettledPosition(TimelineCanvas timeline, string id)
    {
        Point? last = null;
        for (var i = 0; i < 20; i++)
        {
            Settle();
            var now = timeline.PositionOf(id);
            if (now is not null && now == last) return now.Value;
            last = now;
        }
        Assert.True(last.HasValue, id + " is not on the Timeline.");
        return last!.Value;
    }

    private static void Settle()
    { for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); } }
}
