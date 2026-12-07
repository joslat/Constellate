using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Constellate.Contracts;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(Constellate.App.Tests.HeadlessApp))]

namespace Constellate.App.Tests;

public static class HeadlessApp
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().WithInterFont().UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

public sealed class WindowTests
{
    [AvaloniaFact]
    public void ContextTabsShowDifferentContentInEveryViewAndKeepTheSelection()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var selection = controller.Selection;
        var clock = controller.Scene.Seq;
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            foreach (var view in Enum.GetValues<ReplayView>())
            {
                controller.SetView(view);
                SelectTab("InspectorTab");
                Assert.Contains(view == ReplayView.Presence ? "PRESENCE · READ-ONLY" : "INSPECTOR", Labels(window));

                SelectTab("ConversationTab");
                Assert.Contains("Choose a session", Labels(window));
                Assert.DoesNotContain("Proposed by Session.", Labels(window));
                Assert.False(Find<Button>(window, "SendOwnedFollowUp").IsEnabled);
                Assert.DoesNotContain("LINKED RULES", Labels(window));

                SelectTab("MemoryTab");
                Assert.Contains(view == ReplayView.Presence ? "WORKSPACE RULES" : "LINKED RULES", Labels(window));
                var navigator = Find<Button>(window, "OpenContextMemoryNavigator");
                Assert.True(navigator.IsEnabled);
                Assert.DoesNotContain("Choose a session", Labels(window));
                Assert.Equal(selection, controller.Selection);
                Assert.Equal(clock, controller.Scene.Seq);
                Assert.False(controller.CanCompose);
                if (view is ReplayView.Presence or ReplayView.Workspace)
                {
                    navigator.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal(ReplayView.Memory, controller.View);
                    Assert.Equal(clock, controller.Scene.Seq);
                }
            }
        }
        finally { window.Close(); }

        void SelectTab(string name)
        {
            Find<Button>(window, name).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Settle();
        }
    }

    [AvaloniaFact]
    public void ContextMemoryShowsTheSelectedPacketRatherThanOtherDeliveriesToTheSameSession()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.Select("ctx-review-01", InspectorTab.Memory);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            var labels = Find<Border>(window, "InspectorPanel").GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text).ToArray();
            Assert.Contains("LINKED RULES", labels);
            Assert.Contains(controller.Scene.Rules["checkpoint-r1"].Text, labels);
            Assert.DoesNotContain(controller.Scene.Rules["checkpoint-r2"].Text, labels);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void WorkspaceResizesProportionallyAndThePassingMarkStaysClickable()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Width = 1440; window.Height = 900; window.Show(); ShowConnections(window);
        try
        {
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            var wide = MarkSpacing();
            window.Width = 1100; window.Height = 1020; Settle();
            var narrow = MarkSpacing();
            Assert.True(narrow.X < wide.X);
            Assert.Equal(wide.X / wide.Y, narrow.X / narrow.Y, 6);

            controller.Select(null);
            Settle();
            var check = canvas.PositionOf("r2-17-before")!.Value;
            Assert.Equal("r2-17-before", canvas.NodeAt(check));
            var point = canvas.TranslatePoint(check, window)!.Value;
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal("r2-17-before", controller.Selection);

            Vector MarkSpacing() => canvas.PositionOf("chat-2")!.Value - canvas.PositionOf("checkpoint-r1")!.Value;
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void InstalledAssumptionHasNeutralStrokeWhileWaitingReplacementHasAmberStroke()
    {
        var controller = new ReplayController(ReplayTests.AssumptionAndPendingReplacement());
        controller.Seek(3);
        controller.Select("checkpoint-r1");
        var window = App.CreateWindow(controller);
        window.Show(); ShowConnections(window);
        try
        {
            Settle();
            Assert.Equal(0, AmberPixelsAtRule(160));
            controller.ShowMoment(StoryMoment.Waiting);
            Settle();
            Assert.True(AmberPixelsAtRule(570) > 0, "The actual waiting replacement must retain its amber stroke.");
        }
        finally { window.Close(); }

        int AmberPixelsAtRule(double sceneX)
        {
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            var center = canvas.TranslatePoint(new Point(sceneX, 105).Transform(canvas.SceneToCanvas), window)!.Value;
            using var frame = window.CaptureRenderedFrame()!;
            using var stream = new MemoryStream();
            frame.Save(stream, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            using var bitmap = SkiaSharp.SKBitmap.Decode(stream.ToArray());
            var scale = frame.PixelSize.Width / window.ClientSize.Width;
            var count = 0;
            for (var y = (int)((center.Y - 18) * scale); y <= (int)((center.Y + 18) * scale); y++)
            for (var x = (int)((center.X - 18) * scale); x <= (int)((center.X + 18) * scale); x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                if (pixel.Red > 230 && pixel.Green is > 130 and < 205 && pixel.Blue < 60) count++;
            }
            return count;
        }
    }

    [AvaloniaFact]
    public void PassingCheckWithoutAppliedDeliveryDoesNotClaimAFreshSessionGotTheRule()
    {
        var records = RecordedStory(rawDeliveries: true);
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records));
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Show(); ShowConnections(window);
        try
        {
            Settle();
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            var labels = Labels(window);
            Assert.DoesNotContain(labels, text => text.Contains("fresh session", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(labels, text => text == "The recovery check passes · a unique recorded path is unavailable");
            Assert.Equal("A unique recorded path to your sentence is unavailable for this check.", Find<WorkspaceCanvas>(window, "WorkspaceCanvas").PathGuidance);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void AmbiguousAppliedPathsDoNotDenyTheDeliveriesOrPromiseAHighlight()
    {
        var records = RecordedStory(rawDeliveries: false).ToList();
        var original = records.Single(item => item.Event.Seq == 19).Event;
        var payload = System.Text.Json.Nodes.JsonNode.Parse(original.Payload.GetRawText())!;
        payload["Packet"]!["id"] = "second-valid-packet";
        var another = original with { Seq = 22, SourceId = "test:another-delivery", Payload = System.Text.Json.JsonSerializer.SerializeToElement(payload) };
        records.Add(new RecordedEvent(another, new EventReceipt("receipt-22", another.Workspace, another.SourceId, another.Seq),
            new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records));
        controller.Seek(22);
        controller.Select("ImportBatch.cs@2");
        Assert.Equal(2, controller.Scene.Deliveries.Count(delivery => delivery.Session == "chat-4"));
        Assert.Empty(controller.Scene.Trace("r2-17-before"));
        var window = App.CreateWindow(controller);
        window.Show(); ShowConnections(window);
        try
        {
            Settle();
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            var labels = Labels(window);
            Assert.Contains(labels, text => text == "The recovery check passes · a unique recorded path is unavailable");
            Assert.DoesNotContain(labels, text => text.Contains("rule delivery is not reported", StringComparison.Ordinal));
            Assert.Equal("A unique recorded path to your sentence is unavailable for this check.", Find<WorkspaceCanvas>(window, "WorkspaceCanvas").PathGuidance);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void PassingCheckOffersHighlightOnlyWhenUniqueAndNotAlreadySelected()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Show(); ShowConnections(window);
        try
        {
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            Assert.Null(canvas.PathGuidance);
            controller.Select("ImportBatch.cs@2");
            Assert.Equal("Select the passing check to light the recorded path back to your sentence.", canvas.PathGuidance);
            controller.Select("r2-17-before");
            Assert.Null(canvas.PathGuidance);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CanonicalRecordingKeepsItsOriginAndRecoveryMetadataInTheRenderedWindow()
    {
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(RecordedStory(rawDeliveries: true)));
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            Find<Avalonia.Controls.Primitives.ToggleButton>(window, "FullDetail").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle();
            var labels = Labels(window);
            Assert.DoesNotContain(labels, text => text.Contains("authored", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain("design preview", window.Title, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(labels, text => text.Contains("STORE RECORDING", StringComparison.Ordinal));
            Assert.Contains(labels, text => text.Contains("raw-only", StringComparison.Ordinal));
            Assert.Contains(labels, text => text.Contains("export pending", StringComparison.Ordinal));
            Assert.Contains(labels, text => text.Contains("late", StringComparison.Ordinal));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EarlierReplayMomentsCannotClaimTheControlDeliveryThatHasNotHappened()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.Seek(4);
        controller.Select("checkpoint-r1", InspectorTab.Inspector);
        var window = App.CreateWindow(controller);
        window.Show(); ShowConnections(window);
        try
        {
            Settle();
            var labels = Labels(window);
            Assert.DoesNotContain(labels, text => text.Contains("Chat 2 received", StringComparison.Ordinal));
            Assert.DoesNotContain(labels, text => text.Contains("received a separate rule about summary formatting", StringComparison.Ordinal));
            Assert.Contains(labels, text => text.Contains("summary-format rule delivery is not reported at this selected time", StringComparison.Ordinal));
            controller.Seek(8);
            Assert.Contains(Labels(window), text => text.Contains("received a separate rule about summary formatting", StringComparison.Ordinal));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void OffsetObservationsAreConvertedBeforeLabellingTheirTimesUtc()
    {
        var document = ReplayDocument.FromAuthoredEvents(ReplayTests.Story().Events.Select(item => item with { At = item.At.ToOffset(TimeSpan.FromHours(1)) }));
        var controller = new ReplayController(document);
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Show(); ShowConnections(window);
        try
        {
            Settle();
            Assert.Contains("10:58:00 UTC", Labels(window));
            Assert.DoesNotContain("11:58:00 UTC", Labels(window));
            controller.Select("chat-4");
            Assert.Contains("Started 10:49 UTC", Labels(window));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task StartupShowsAnUnavailableWindowForInvalidRecordingsAndUndefinedMoments()
    {
        var story = ReplayTests.Story().Events;
        var directory = Path.Combine(AppContext.BaseDirectory, "InvalidRecordings");
        Directory.CreateDirectory(directory);
        var cases = new Dictionary<string, string[]>
        {
            ["malformed"] = ["{bad"], ["empty"] = [],
            ["reordered"] = story.Reverse().Select(SceneEventJson.Serialize).ToArray()
        };
        foreach (var (name, lines) in cases)
        {
            var path = Path.Combine(directory, name + ".jsonl");
            File.WriteAllLines(path, lines);
            var error = await Assert.ThrowsAsync<InvalidDataException>(() => ReplaySession.OpenAsync(ReplayOptions.Parse(["--events", path])));
            var window = App.CreateUnavailableWindow(error.Message);
            window.Show();
            try { Assert.Equal("Constellate — recording unavailable", window.Title); }
            finally { window.Close(); }
        }
        var invalidMomentError = Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--moment", "99"]));
        var invalidMoment = App.CreateUnavailableWindow(invalidMomentError.Message);
        invalidMoment.Show();
        try
        {
            Assert.Equal("Constellate — recording unavailable", invalidMoment.Title);
            Assert.Contains(Labels(invalidMoment), text => text.Contains("--moment requires Waiting, Impact or Passing", StringComparison.Ordinal));
        }
        finally { invalidMoment.Close(); }
    }

    [AvaloniaFact]
    public void RenderTheActualWindowAtEachCheckpointMoment()
    {
        var previousDiagnostics = Environment.GetEnvironmentVariable("CONSTELLATE_UI_DIAGNOSTICS");
        try
        {
            foreach (var mode in new string?[] { null, "1", "minimum" })
            {
                Environment.SetEnvironmentVariable("CONSTELLATE_UI_DIAGNOSTICS", mode);
                var request = App.CreateWindow(new ReplayController(ReplayTests.Story()));
                try
                {
                    Assert.Equal(mode == "minimum" ? request.MinWidth : 1440, request.Width);
                    Assert.Equal(mode == "minimum" ? request.MinHeight : 900, request.Height);
                    Assert.Equal(1100, request.MinWidth); Assert.Equal(760, request.MinHeight);
                }
                finally { request.Close(); }
            }
        }
        finally { Environment.SetEnvironmentVariable("CONSTELLATE_UI_DIAGNOSTICS", previousDiagnostics); }
        var controller = new ReplayController(ReplayTests.Story());
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            foreach (var moment in Enum.GetValues<StoryMoment>())
            {
                controller.ShowMoment(moment);
                Settle();
                Assert.False(Find<TextBox>(window, "ComposerInput").IsEnabled);
                Assert.False(Find<Button>(window, "SendButton").IsEnabled);
                Assert.NotNull(window.CaptureRenderedFrame());
                var folder = Path.Combine(AppContext.BaseDirectory, "Rendered");
                Directory.CreateDirectory(folder);
                using var frame = window.CaptureRenderedFrame()!;
                Assert.True(frame.PixelSize.Width >= 1400);
                Assert.True(frame.PixelSize.Height >= 800);
                frame.Save(Path.Combine(folder, moment.ToString().ToLowerInvariant() + ".png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
                var labels = window.GetLogicalDescendants().OfType<TextBlock>().Select(label => label.Text).Where(text => text is not null).ToArray();
                Assert.Contains(labels, text => text!.Contains("not reported", StringComparison.Ordinal));
                Assert.Contains(labels, text => text!.Contains("AUTHORED DESIGN PREVIEW", StringComparison.Ordinal));
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void PointerSelectsArtifactAndNativeTabsAndScrubberRetainItsSelection()
    {
        var controller = new ReplayController(ReplayTests.Story());
        var window = App.CreateWindow(controller);
        window.Show(); ShowConnections(window);
        try
        {
            Settle();
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            var point = canvas.TranslatePoint(new Point(140, 427).Transform(canvas.SceneToCanvas), window)!.Value;
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal("ImportBatch.cs@1", controller.Selection);
            var memory = Find<Button>(window, "MemoryTab");
            var tabPoint = memory.TranslatePoint(new Point(memory.Bounds.Width / 2, memory.Bounds.Height / 2), window)!.Value;
            window.MouseDown(tabPoint, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(tabPoint, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal(InspectorTab.Memory, controller.Tab);
            Find<Slider>(window, "ReplayScrubber").Value = 21;
            Assert.Equal(21, controller.Scene.Seq);
            Assert.Equal("ImportBatch.cs@1", controller.Selection);
            Assert.False(Find<TextBox>(window, "ComposerInput").IsEnabled);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ConversationTracksExactChartEvidenceAndReplayClock()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            controller.SetTab(InspectorTab.Conversation);
            ShowConnections(window);
            var workspace = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            SelectAt(workspace, workspace.PositionOf("ImportBatch.cs@1"));
            Assert.Equal(InspectorTab.Conversation, controller.Tab);
            Assert.Equal("ImportBatch.cs@1", CurrentRow().Tag);

            controller.SetView(ReplayView.Timeline);
            Settle();
            var timeline = Find<TimelineCanvas>(window, "TimelineCanvas");
            SelectAt(timeline, timeline.PositionOf("ImportBatch.cs@2"));
            Assert.Equal(InspectorTab.Conversation, controller.Tab);
            Assert.Contains("Implementer", Find<TextBlock>(window, "ConversationSessionLabel").Text);
            Assert.Equal("ImportBatch.cs@2", CurrentRow().Tag);
            Click("ToggleInspectorRail");
            Assert.False(Find<Border>(window, "InspectorPanel").IsEffectivelyVisible);
            using (var frame = window.CaptureRenderedFrame()) Assert.NotNull(frame);
            var checkPoint = timeline.PositionOf("r2-17-before")!.Value;
            timeline.BringIntoView(new Rect(checkPoint.X - 12, checkPoint.Y - 12, 24, 24));
            Settle();
            SelectAt(timeline, checkPoint);
            // Folded, the panel stays folded and the chat does not move (7 December): the selection follows the click.
            Assert.Equal("r2-17-before", controller.Selection);
            Assert.False(Find<Border>(window, "InspectorPanel").IsEffectivelyVisible);
            Assert.Equal((InspectorTab.Conversation, "ImportBatch.cs@2"), (controller.Tab, CurrentRow().Tag));
            // Unfolded, the same click takes the chat to the check (the Timeline is narrower now, so its place is read again).
            Click("ToggleInspectorRail");
            checkPoint = timeline.PositionOf("r2-17-before")!.Value;
            timeline.BringIntoView(new Rect(checkPoint.X - 12, checkPoint.Y - 12, 24, 24));
            Settle();
            SelectAt(timeline, checkPoint);
            Assert.True(Find<Border>(window, "InspectorPanel").IsEffectivelyVisible);
            Assert.Equal("r2-17-before", CurrentRow().Tag);

            Click("ReplayStart");
            Assert.Equal(0, controller.Scene.Seq);
            Assert.Contains("This session has not appeared at the selected time.", Labels(window));
            Assert.DoesNotContain(Find<ScrollViewer>(window, "ContextDetailsScroll").GetLogicalDescendants().OfType<Button>(),
                button => button.IsEffectivelyVisible && Equals(button.Tag, "ImportBatch.cs@2"));
            Click("ReplayPlayPause");
            window.AdvanceReplayPlayback(MainWindow.LongestReplay);
            Settle();
            Assert.Equal(controller.Document.LastSequence, controller.Scene.Seq);
            Assert.Equal("r2-17-before", CurrentRow().Tag);
            Click("ReplayStart");
            Click("ReplayEnd");
            Assert.Equal("r2-17-before", CurrentRow().Tag);
            Assert.False(Find<TextBox>(window, "OwnedFollowUpInput").IsEffectivelyVisible);
            Assert.False(Find<Button>(window, "SendOwnedFollowUp").IsEnabled);

            CurrentRow().RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
            Assert.Equal("r2-17-before", controller.Selection);
        }
        finally { window.Close(); }

        Button CurrentRow() => Assert.Single(window.GetLogicalDescendants().OfType<Button>(),
            row => row.Classes.Contains("conversation-current"));

        void Click(string name)
        {
            Find<Button>(window, name).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Settle();
        }

        void SelectAt(Control canvas, Point? location)
        {
            Assert.NotNull(location);
            var point = canvas.TranslatePoint(location.Value, window)!.Value;
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Settle();
        }
    }

    [AvaloniaFact]
    public void ScrubberKeepsKeyboardFocusOnItsThumbWithoutTheFullFocusOverlay()
    {
        var controller = new ReplayController(ReplayTests.Story());
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            var scrubber = Find<Slider>(window, "ReplayScrubber");
            var thumb = Assert.Single(scrubber.GetVisualDescendants().OfType<Thumb>());
            Assert.Null(scrubber.FocusAdorner);
            Assert.Null(thumb.RenderTransform);
            Assert.True(scrubber.Focus(NavigationMethod.Tab));
            Settle();
            Assert.NotNull(thumb.RenderTransform);
            Assert.True(thumb.RenderTransform!.Value.M11 > 1);
            var start = controller.Scene.Seq;
            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            Assert.Equal(start + 1, controller.Scene.Seq);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ConversationRoutesAnIdentifierSharedByAFileAndCheckToTheVisualKind()
    {
        var story = ReplayTests.Story();
        var check = story.Events[^1];
        var payload = System.Text.Json.Nodes.JsonNode.Parse(check.Payload.GetRawText())!;
        payload["Check"]!["id"] = "ImportBatch.cs@1";
        var controller = new ReplayController(ReplayDocument.FromAuthoredEvents(
            [.. story.Events.Take(story.Events.Count - 1), check with { Payload = JsonSerializer.SerializeToElement(payload) }]));
        controller.Seek(check.Seq);
        controller.SetView(ReplayView.Timeline);
        controller.SetTab(InspectorTab.Conversation);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            CheckRoute(SceneKind.FileWritten, "chat-1");
            Assert.True(Find<TextBlock>(window, "ArtifactSourceUnavailable").IsEffectivelyVisible);
            Assert.False(Find<Border>(window, "SelectedEvidenceFirst").IsEffectivelyVisible);
            CheckRoute(SceneKind.CheckRecorded, "chat-4");
            Assert.True(Find<Border>(window, "SelectedEvidenceFirst").IsEffectivelyVisible);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBlock>(), item =>
                item.Name == "ArtifactSourceUnavailable" && item.IsEffectivelyVisible);
        }
        finally { window.Close(); }

        void CheckRoute(SceneKind kind, string session)
        {
            controller.SetTab(InspectorTab.Conversation);
            controller.SelectVisual("ImportBatch.cs@1", ReplaySelectionKind.LedgerItem, kind);
            Assert.Equal(session, controller.ConversationSelection!.Value.Session);
            var row = Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => button.Classes.Contains("conversation-current"));
            row.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
            Assert.Equal(kind, controller.SelectedLedgerObservation);
        }
    }

    [AvaloniaFact]
    public async Task ConversationScrollsToEvidenceAndSnapsWithLessMotion()
    {
        var story = ReplayTests.Story();
        var file = story.Events.Single(item => item.Seq == 20);
        var extraFiles = Enumerable.Range(1, 30).Select(index => file with
        {
            Seq = story.LastSequence + index, SourceId = "more-files:" + index, At = file.At.AddSeconds(index),
            Payload = JsonSerializer.SerializeToElement(new { Artifact = new { id = "file-" + index, path = "file-" + index + ".txt", digest = "sha256:9a7e" } })
        });
        var controller = new ReplayController(ReplayDocument.FromAuthoredEvents(story.Events.Concat(extraFiles)));
        controller.Seek(controller.Document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        controller.SetTab(InspectorTab.Conversation);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            var scroll = Find<ScrollViewer>(window, "ContextDetailsScroll");
            controller.SelectVisual("file-30", ReplaySelectionKind.LedgerItem, SceneKind.FileWritten);
            Settle();
            Assert.True(scroll.ScrollBarMaximum.Y > 0);
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            double destination = scroll.ScrollBarMaximum.Y;
            var sawMotion = false;
            while (elapsed.Elapsed < TimeSpan.FromSeconds(2) && scroll.Offset.Y < destination - 1)
            {
                sawMotion |= scroll.Offset.Y > 1;
                await Task.Delay(12, TestContext.Current.CancellationToken);
                Settle();
            }
            Assert.True(sawMotion);
            Assert.InRange(scroll.Offset.Y, destination - 1, destination);
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            controller.Seek(0);
            Settle();
            Assert.Equal(0, scroll.Offset.Y);
            controller.Seek(controller.Document.LastSequence);
            Settle();
            var selected = Assert.Single(scroll.GetLogicalDescendants().OfType<Button>(), row => row.Classes.Contains("conversation-current"));
            var bottom = selected.TranslatePoint(new Point(0, selected.Bounds.Height), scroll)!.Value.Y;
            Assert.InRange(bottom, 1, scroll.Viewport.Height + 1);
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// "Open in Conversation" on a recorded turn (a words mark or a memory search result) opens that session's conversation at
    /// that turn: the turn is marked and scrolled into view, not left somewhere below the top of a long chat.
    /// </summary>
    [AvaloniaFact]
    public void OpenInConversationOnARecordedTurnMarksThatTurnAndScrollsToIt()
    {
        var events = ReplayTests.Story().Events.ToList();
        var at = events[^1].At;
        var seq = events[^1].Seq;
        // Thirty recorded replies of one session: its conversation is longer than the panel.
        for (var index = 1; index <= 30; index++)
        {
            var when = at.AddSeconds(index);
            events.Add(events[^1] with
            {
                Seq = ++seq, SourceId = "test:reply-" + index, Session = "chat-1", At = when, Kind = SceneKind.TurnEnded, How = Observed.Observed,
                Payload = JsonSerializer.SerializeToElement(new { Interaction = new { id = "reply-" + index, author = "claude-code", text = "Reply number " + index + ".", at = when } })
            });
        }
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(events.Select(item => new RecordedEvent(item,
            new EventReceipt("receipt:" + item.SourceId, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)))));
        controller.Seek(controller.Document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        window.Width = 1440; window.Height = 900;
        window.Show();
        try
        {
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            Settle();
            var scroll = Find<ScrollViewer>(window, "ContextDetailsScroll");
            foreach (var (id, words) in new[] { ("reply-27", "Reply number 27."), ("reply-12", "Reply number 12."), ("reply-27", "Reply number 27.") })
            {
                // Selecting the words, as a click on their mark does, shows the turn with the action.
                controller.SetTab(InspectorTab.Inspector);
                controller.SelectWords(id);
                Settle();
                Assert.Contains("Recorded source turn", Labels(window));
                Find<Button>(window, "OpenRecordedTurnConversation").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                Settle(); Settle();

                Assert.Equal(InspectorTab.Conversation, controller.Tab);
                var marked = Assert.Single(window.GetLogicalDescendants().OfType<Border>(), row => row.Classes.Contains("conversation-current"));
                Assert.Contains(words, marked.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text));
                var top = marked.TranslatePoint(default, scroll)!.Value.Y;
                Assert.True(scroll.Offset.Y > 0, "The conversation did not scroll to the turn.");
                Assert.InRange(top, -1, scroll.Viewport.Height - marked.Bounds.Height + 1);
            }
            // Opening the session's conversation from the session itself still starts at the top, with no row marked.
            controller.Select("chat-1", InspectorTab.Inspector);
            Settle();
            Find<Button>(window, "OpenConversationSession").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Settle(); Settle();
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Control>(), row => row.Classes.Contains("conversation-current"));
            Assert.Equal(0, scroll.Offset.Y);
        }
        finally { window.Close(); }
    }

    private static void ShowConnections(Window window)
    {
        // The Workspace opens on the graph; the toggle then offers the summary cards.
        Settle(); Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
    }

    private static T Find<T>(Window window, string name) where T : Control => window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);
    private static string[] Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>()
        .Select(label => label.Text).OfType<string>().ToArray();
    private static RecordedEvent[] RecordedStory(bool rawDeliveries) => ReplayTests.Story().Events.Select(item =>
        new RecordedEvent(item with { How = Observed.Observed },
            new EventReceipt("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(rawDeliveries && item.Kind == SceneKind.ToolReturned ? ProjectionDisposition.RawOnly : ProjectionDisposition.Applied,
                item.Seq == 15 ? ExportStatus.Pending : ExportStatus.NotApplicable, item.Seq == 21))).ToArray();
    private static void Settle()
    {
        for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    }
}
