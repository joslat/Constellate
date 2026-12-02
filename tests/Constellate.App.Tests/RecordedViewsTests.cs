using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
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
        controller.Seek(22); controller.Select("assistant-turn"); controller.SetView(ReplayView.Timeline);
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
            ClickAt(window, timeline.TranslatePoint(point.Value, window)!.Value);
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
    private static void Settle()
    { for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); } }
}
