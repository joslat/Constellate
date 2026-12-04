using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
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
            Assert.Equal("A unique recorded path to your words is unavailable for this check.", Find<WorkspaceCanvas>(window, "WorkspaceCanvas").PathGuidance);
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
            Assert.Equal("A unique recorded path to your words is unavailable for this check.", Find<WorkspaceCanvas>(window, "WorkspaceCanvas").PathGuidance);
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
            Assert.Equal("Select the passing check to light the recorded path back to your words.", canvas.PathGuidance);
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

    private static void ShowConnections(Window window)
    {
        Find<Button>(window, "ShowConnections").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle();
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
