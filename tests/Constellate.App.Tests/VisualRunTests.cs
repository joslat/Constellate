using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>The visual run: the replay controls and the motion of marks that arrive while a recording plays.</summary>
public sealed class VisualRunTests
{
    // --- Pure timing ---------------------------------------------------------------------------

    // The motion types read the app's resources: run inside the headless app, so this class also passes on its own.
    [AvaloniaFact]
    public void ProgressRunsFromTheStartTimestampAndIsClamped()
    {
        var started = 1_000_000L;
        var duration = TimeSpan.FromMilliseconds(600);
        Assert.Equal(0, ArrivalMotion.Progress(started, started, duration));
        Assert.Equal(0, ArrivalMotion.Progress(started, started - Stopwatch.Frequency, duration));
        Assert.Equal(.5, ArrivalMotion.Progress(started, started + Stopwatch.Frequency * 3 / 10, duration), 6);
        Assert.Equal(1, ArrivalMotion.Progress(started, started + Stopwatch.Frequency, duration));
        Assert.Equal(1, ArrivalMotion.Progress(started, started, TimeSpan.Zero));
    }

    // The motion types read the app's resources: run inside the headless app, so this class also passes on its own.
    [AvaloniaFact]
    public void EasingsStartAtZeroEndAtOneAndShapeTheMiddle()
    {
        foreach (var ease in new Func<double, double>[] { ArrivalMotion.EaseOut, ArrivalMotion.EaseInOut })
        {
            Assert.Equal(0, ease(0));
            Assert.Equal(1, ease(1));
            Assert.Equal(0, ease(-1));
            Assert.Equal(1, ease(2));
            var previous = 0d;
            for (var step = 1; step <= 100; step++)
            {
                var value = ease(step / 100d);
                Assert.True(value >= previous, "An easing never moves backwards.");
                previous = value;
            }
        }
        // Ease-out decelerates: it is ahead of linear time throughout.
        Assert.True(ArrivalMotion.EaseOut(.25) > .25);
        // Ease-in-out accelerates, then decelerates, and is symmetric about the middle.
        Assert.True(ArrivalMotion.EaseInOut(.2) < .2);
        Assert.True(ArrivalMotion.EaseInOut(.8) > .8);
        Assert.Equal(.5, ArrivalMotion.EaseInOut(.5), 9);
        Assert.Equal(1, ArrivalMotion.EaseInOut(.3) + ArrivalMotion.EaseInOut(.7), 9);
        var startSpeed = ArrivalMotion.EaseInOut(.05) - ArrivalMotion.EaseInOut(0);
        var middleSpeed = ArrivalMotion.EaseInOut(.525) - ArrivalMotion.EaseInOut(.475);
        var endSpeed = ArrivalMotion.EaseInOut(1) - ArrivalMotion.EaseInOut(.95);
        Assert.True(startSpeed < middleSpeed && endSpeed < middleSpeed);
    }

    // The motion types read the app's resources: run inside the headless app, so this class also passes on its own.
    [AvaloniaFact]
    public void ALineIsDrawnFromItsStartAndLabelsWaitForItsTip()
    {
        var from = new Point(530, 105);
        var to = new Point(382, 105);
        Assert.Equal(from, ArrivalMotion.PointAlong(from, to, 0));
        Assert.Equal(new Point(456, 105), ArrivalMotion.PointAlong(from, to, .5));
        Assert.Equal(to, ArrivalMotion.PointAlong(from, to, 1));
        Assert.Equal(to, ArrivalMotion.PointAlong(from, to, 3));

        var label = ArrivalMotion.FractionAlong(from, to, new Point(410, 83));
        Assert.Equal(120 / 148d, label, 9);
        Assert.Equal(0, ArrivalMotion.FractionAlong(from, from, new Point(1, 1)));
        Assert.Equal(1, ArrivalMotion.FractionAlong(new Point(0, 0), new Point(0, 10), new Point(0, 40)));

        Assert.Equal(0, ArrivalMotion.LabelOpacity(.3, label));
        Assert.InRange(ArrivalMotion.LabelOpacity(label - ArrivalMotion.LabelLead / 2, label), .4, .6);
        Assert.Equal(1, ArrivalMotion.LabelOpacity(label, label), 9);
        Assert.Equal(1, ArrivalMotion.LabelOpacity(1, 1));
        Assert.Equal(1, ArrivalMotion.LabelOpacity(0, 0));

        // Two segments of 30 and 10 are drawn in order along one path.
        Assert.Equal(.5, ArrivalMotion.SegmentReveal(.375, 0, 30, 40), 9);
        Assert.Equal(0, ArrivalMotion.SegmentReveal(.375, 30, 10, 40));
        Assert.Equal(1, ArrivalMotion.SegmentReveal(.75, 0, 30, 40));
        Assert.Equal(.5, ArrivalMotion.SegmentReveal(.875, 30, 10, 40), 9);
        Assert.Equal(1, ArrivalMotion.SegmentReveal(1, 30, 10, 40));
        Assert.Equal(1, ArrivalMotion.SegmentReveal(.2, 30, 0, 30));
    }

    // The motion types read the app's resources: run inside the headless app, so this class also passes on its own.
    [AvaloniaFact]
    public void TheHaloWidensFadesAndLeavesNothingAtTheEnd()
    {
        var (startRadius, startOpacity) = ArrivalMotion.Halo(13, 0);
        var (middleRadius, middleOpacity) = ArrivalMotion.Halo(13, .5);
        var (endRadius, endOpacity) = ArrivalMotion.Halo(13, 1);
        Assert.True(startRadius > 13 && middleRadius > startRadius && endRadius > middleRadius);
        Assert.True(startOpacity > middleOpacity && middleOpacity > endOpacity);
        Assert.Equal(0, endOpacity);
        // Ease-out: most of the spread happens in the first half.
        Assert.True(middleRadius - startRadius > endRadius - middleRadius);
        Assert.InRange(ArrivalMotion.GlowDuration.TotalMilliseconds, 600, 700);
        Assert.InRange(ArrivalMotion.LineDuration.TotalMilliseconds, 500, 650);
        Assert.Equal(ArrivalMotion.GlowDuration, ArrivalMotion.Duration);
        Assert.Equal(.15, InteractionVisuals.MarkOpacityAt(0));
        Assert.Equal(1, InteractionVisuals.MarkOpacityAt(1));
    }

    // --- Replay controls -----------------------------------------------------------------------

    [AvaloniaFact]
    public void ReplayControlsAreAlwaysShownAndGreyOutAtTheEndsOfTheRecording()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.Seek(8);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            var transport = Find<Grid>(window, "ReplayTransport");
            var (start, play, end) = Buttons(window);
            var layout = Layout();
            Assert.True(transport.IsEffectivelyVisible && transport.IsEnabled);
            AssertButton(start, MainWindow.GoToStartLabel, null);
            AssertButton(play, MainWindow.PlayLabel, null);
            AssertButton(end, MainWindow.GoToEndLabel, null);

            Assert.True(end.Focus(Avalonia.Input.NavigationMethod.Tab));
            Press(end);
            Assert.Equal(controller.Document.LastSequence, controller.Scene.Seq);
            // The control that greyed out under the keyboard hands focus to Play.
            Assert.True(play.IsFocused);
            AssertButton(start, MainWindow.GoToStartLabel, null);
            AssertButton(play, MainWindow.PlayLabel, null);
            AssertButton(end, MainWindow.GoToEndLabel, MainWindow.AtEndReason);
            Assert.Equal(layout, Layout());

            Press(start);
            Assert.Equal(0, controller.Scene.Seq);
            AssertButton(start, MainWindow.GoToStartLabel, MainWindow.AtStartReason);
            AssertButton(play, MainWindow.PlayLabel, null);
            AssertButton(end, MainWindow.GoToEndLabel, null);
            Assert.Equal(layout, Layout());
            // A greyed control does nothing even when its click is raised directly.
            Press(start);
            Assert.Equal(0, controller.Scene.Seq);

            Press(play);
            AssertButton(play, MainWindow.PauseLabel, null);
            window.AdvanceReplayPlayback(WalkthroughFixesTests.Playback(controller.Document, 1.125));
            Assert.True(controller.Scene.Seq > 0);
            AssertButton(start, MainWindow.GoToStartLabel, null);
            Assert.Equal(layout, Layout());
            window.AdvanceReplayPlayback(MainWindow.LongestReplay);
            Assert.Equal(controller.Document.LastSequence, controller.Scene.Seq);
            AssertButton(play, MainWindow.PlayLabel, null);
            AssertButton(end, MainWindow.GoToEndLabel, MainWindow.AtEndReason);

            controller.SetView(ReplayView.Timeline); Settle();
            Assert.True(transport.IsEffectivelyVisible && transport.IsEnabled);
            AssertButton(end, MainWindow.GoToEndLabel, MainWindow.AtEndReason);
            AssertButton(start, MainWindow.GoToStartLabel, null);
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }

        (Size, double, double, Rect, Rect, Rect) Layout()
        {
            Settle();
            return StripLayout(window);
        }
    }

    /// <summary>
    /// Following live work, Go to start and Play are the way into replay (7 December walkthrough: Go to start was greyed, so
    /// the obvious first click did nothing). Go to end, already at the latest moment, is greyed and says so.
    /// </summary>
    [AvaloniaFact]
    public void LiveWorkOffersGoToStartAndPlayWithoutMovingTheStrip()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.Connect("controlled workspace");
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            Assert.True(controller.FollowingLive);
            var transport = Find<Grid>(window, "ReplayTransport");
            var scrubber = Find<Slider>(window, "ReplayScrubber");
            var (start, play, end) = Buttons(window);
            var liveBounds = (StripLayout(window), scrubber.Bounds.Height, scrubber.Bounds.Y);
            Assert.True(transport.IsEffectivelyVisible && transport.IsHitTestVisible);
            Assert.True(transport.IsEnabled);
            AssertButton(start, MainWindow.GoToStartLabel, null, MainWindow.LeaveLiveStartHint);
            AssertButton(play, MainWindow.PlayLabel, null, MainWindow.LeaveLivePlayHint);
            AssertButton(end, MainWindow.GoToEndLabel, MainWindow.FollowingLiveReason);
            var sequence = controller.Scene.Seq;
            Press(end);
            Assert.Equal(sequence, controller.Scene.Seq);
            Assert.True(controller.FollowingLive);
            // Go to start leaves live work for the first recorded moment, as moving the clock there does.
            Press(start);
            Assert.False(controller.FollowingLive);
            Assert.Equal(0, controller.Scene.Seq);
            Assert.Equal(liveBounds, (StripLayout(window), scrubber.Bounds.Height, scrubber.Bounds.Y));
            Press(Find<Button>(window, "LiveButton"));
            Assert.True(controller.FollowingLive);

            controller.ShowMoment(StoryMoment.Waiting); Settle();
            Assert.False(controller.FollowingLive);
            Assert.True(transport.IsEnabled);
            AssertButton(start, MainWindow.GoToStartLabel, null);
            AssertButton(play, MainWindow.PlayLabel, null);
            AssertButton(end, MainWindow.GoToEndLabel, null);
            Assert.Equal(liveBounds, (StripLayout(window), scrubber.Bounds.Height, scrubber.Bounds.Y));

            Press(Find<Button>(window, "LiveButton"));
            Assert.True(controller.FollowingLive);
            AssertButton(play, MainWindow.PlayLabel, null, MainWindow.LeaveLivePlayHint);
            Assert.Equal(liveBounds, (StripLayout(window), scrubber.Bounds.Height, scrubber.Bounds.Y));

            controller.SetView(ReplayView.Timeline); Settle();
            Assert.True(transport.IsEffectivelyVisible);
            AssertButton(start, MainWindow.GoToStartLabel, null, MainWindow.LeaveLiveStartHint);
            AssertButton(play, MainWindow.PlayLabel, null, MainWindow.LeaveLivePlayHint);
            AssertButton(end, MainWindow.GoToEndLabel, MainWindow.FollowingLiveReason);
            // Play from live plays the run from its first recorded moment.
            Press(play);
            Assert.False(controller.FollowingLive);
            Assert.Equal(0, controller.Scene.Seq);
            AssertButton(play, MainWindow.PauseLabel, null);
            window.AdvanceReplayPlayback(WalkthroughFixesTests.Playback(controller.Document, 1.125));
            Assert.Equal(controller.Document.Events[0].Seq, controller.Scene.Seq);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TaskBrowsingAndAnEmptyRecordingGreyEveryControlAndSayWhy()
    {
        const string task = "task:controlled";
        var start = DateTimeOffset.UnixEpoch.AddDays(1);
        var created = new SceneEvent(1, TaskCreationEvent.SourcePrefix + "controlled", start, "workspace", null, HarnessId.None,
            SceneKind.TaskCreated, Observed.Observed, JsonSerializer.SerializeToElement(new { Task = new { id = task, goal = "Controlled goal" } }));
        var document = ReplayDocument.FromRecordedEvents([
            new(created, new("task-receipt", "workspace", created.SourceId, 1), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))]);
        var controller = new ReplayController(document);
        controller.Seek(1);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            Assert.NotEmpty(controller.Scene.TaskBriefs);
            var (first, play, end) = Buttons(window);
            Assert.True(Find<Grid>(window, "ReplayTransport").IsEffectivelyVisible);
            AssertButton(first, MainWindow.GoToStartLabel, MainWindow.BrowsingTasksReason);
            AssertButton(play, MainWindow.PlayLabel, MainWindow.BrowsingTasksReason);
            AssertButton(end, MainWindow.GoToEndLabel, MainWindow.BrowsingTasksReason);
            Press(Find<Button>(window, "WorkspaceActivity"));
            AssertButton(first, MainWindow.GoToStartLabel, null);
            AssertButton(play, MainWindow.PlayLabel, null);
            AssertButton(end, MainWindow.GoToEndLabel, MainWindow.AtEndReason);
        }
        finally { window.Close(); }

        var empty = new ReplayController(ReplayDocument.Connected("workspace", []));
        var emptyWindow = App.CreateWindow(empty); emptyWindow.Show();
        try
        {
            Settle();
            var (first, play, end) = Buttons(emptyWindow);
            Assert.True(Find<Grid>(emptyWindow, "ReplayTransport").IsEffectivelyVisible);
            AssertButton(first, MainWindow.GoToStartLabel, MainWindow.NoEventsReason);
            AssertButton(play, MainWindow.PlayLabel, MainWindow.NoEventsReason);
            AssertButton(end, MainWindow.GoToEndLabel, MainWindow.NoEventsReason);
        }
        finally { emptyWindow.Close(); }
    }

    // --- Arriving marks ------------------------------------------------------------------------

    [AvaloniaFact]
    public async Task PlayDrawsArrivingLinesAndHalosThenSettlesOnTheStillFrameAndStopsItsTimer()
    {
        const string file = "SummaryExport.cs@1";
        var controller = new ReplayController(ReplayTests.Story());
        controller.Seek(8);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            Assert.False(canvas.MarkMotionRunning);
            Press(Buttons(window).Play);
            window.AdvanceReplayPlayback(WalkthroughFixesTests.Playback(controller.Document, 1.125));
            Assert.Equal(9, controller.Scene.Seq);
            Press(Buttons(window).Play); // Pause where the file arrived; pausing is not navigation.
            Assert.Equal(9, controller.Scene.Seq);
            Assert.True(canvas.MarkMotionRunning);
            Assert.InRange(canvas.LineReveal(file), 0, .99);
            Assert.InRange(canvas.GlowProgress(file), 0, .99);
            Assert.Equal(1, canvas.LineReveal("chat-2", "live"));
            var moving = Frame(window, canvas);

            await Task.Delay(ArrivalMotion.Duration + TimeSpan.FromMilliseconds(250), TestContext.Current.CancellationToken);
            canvas.AdvanceMarkMotion(); Settle();
            Assert.False(canvas.MarkMotionRunning);
            Assert.Equal(1, canvas.LineReveal(file));
            Assert.Equal(1, canvas.GlowProgress(file));
            Assert.Equal(1, canvas.MarkOpacity(file));
            var settled = Frame(window, canvas);

            // The same moment opened fresh in a second window is drawn still. It must match the settled frame exactly.
            var fresh = new ReplayController(ReplayTests.Story());
            fresh.Seek(8); fresh.Seek(9);
            Assert.Equal(controller.Selection, fresh.Selection);
            var stillWindow = App.CreateWindow(fresh); stillWindow.Show();
            try
            {
                await Task.Delay(SurfaceTransition.Duration + TimeSpan.FromMilliseconds(150), TestContext.Current.CancellationToken);
                Settle();
                var stillCanvas = Find<WorkspaceCanvas>(stillWindow, "WorkspaceCanvas");
                Assert.False(stillCanvas.MarkMotionRunning);
                Assert.Equal(canvas.Bounds, stillCanvas.Bounds);
                var still = Frame(stillWindow, stillCanvas);
                Assert.Equal(still, settled);
                Assert.NotEqual(still, moving);
            }
            finally { stillWindow.Close(); }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SeeksAndHistoryMomentsOpenStillAndLessMotionLeavesNoTimer()
    {
        const string file = "SummaryExport.cs@1";
        var controller = new ReplayController(ReplayTests.Story());
        controller.Seek(8);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            controller.Seek(9); Settle();
            Assert.Contains(file, canvas.VisibleNodeIds);
            Assert.False(canvas.MarkMotionRunning);
            Assert.Equal(1, canvas.LineReveal(file));
            Press(Find<Button>(window, "PassingMoment"));
            Assert.False(canvas.MarkMotionRunning);
            Press(Buttons(window).Start);
            Press(Buttons(window).End);
            Assert.False(canvas.MarkMotionRunning);

            controller.Seek(8); Settle();
            Press(Buttons(window).Play);
            window.AdvanceReplayPlayback(WalkthroughFixesTests.Playback(controller.Document, 1.125));
            Assert.True(canvas.MarkMotionRunning);
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            Assert.False(canvas.MarkMotionRunning);
            Assert.Equal(1, canvas.LineReveal(file));
            Assert.Equal(1, canvas.GlowProgress(file));
            Assert.Equal(1, canvas.MarkOpacity(file));

            // With less motion the recording still plays, but each step arrives as a still frame.
            window.AdvanceReplayPlayback(WalkthroughFixesTests.Playback(controller.Document, 3.125)); Settle();
            Assert.True(controller.Scene.Seq > 9);
            Assert.False(canvas.MarkMotionRunning);
            Assert.All(canvas.VisibleNodeIds, id => Assert.Equal(1, canvas.LineReveal(id)));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void LiveArrivalsGlowAndDrawTheirLines()
    {
        var story = ReplayTests.Story();
        var controller = new ReplayController(Frame(8));
        controller.Connect(null);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle();
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            controller.Receive(Frame(9)); Settle();
            Assert.Contains("SummaryExport.cs@1", canvas.VisibleNodeIds);
            Assert.True(canvas.MarkMotionRunning);
            Assert.InRange(canvas.LineReveal("SummaryExport.cs@1"), 0, .99);
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            Assert.False(canvas.MarkMotionRunning);
            controller.Receive(Frame(10)); Settle();
            Assert.False(canvas.MarkMotionRunning);
        }
        finally { window.Close(); }

        ReplayDocument Frame(long seq) => ReplayDocument.Connected(story.Workspace,
            story.Events.Where(observed => observed.Seq <= seq).Select(observed => new RecordedEvent(observed,
                new("controlled-" + observed.Seq, observed.Workspace, observed.SourceId, observed.Seq),
                new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))).ToArray());
    }

    // --- Helpers -------------------------------------------------------------------------------

    private static (Button Start, Button Play, Button End) Buttons(Window window) =>
        (Find<Button>(window, "ReplayStart"), Find<Button>(window, "ReplayPlayPause"), Find<Button>(window, "ReplayEnd"));

    /// <summary>The strip's size, its horizontal place in the window, its vertical place in its bar and its buttons
    /// inside it. The strip is centred under the scrubber, so its horizontal place must not follow the Live/Latest text
    /// beside it. (The bar itself may rise when the pending-input banner opens below it.)</summary>
    private static (Size, double, double, Rect, Rect, Rect) StripLayout(Window window)
    {
        var (start, play, end) = Buttons(window);
        var transport = Find<Grid>(window, "ReplayTransport");
        return (transport.Bounds.Size, transport.TranslatePoint(default, window)!.Value.X, transport.Bounds.Y, start.Bounds, play.Bounds, end.Bounds);
    }

    private static void AssertButton(Button button, string label, string? unavailable, string? hint = null)
    {
        Assert.True(button.IsEffectivelyVisible);
        Assert.Equal(label, AutomationProperties.GetName(button));
        Assert.Equal(unavailable ?? hint, AutomationProperties.GetHelpText(button));
        Assert.Equal(unavailable is null, button.IsEnabled);
        Assert.Equal(unavailable is null, button.IsEffectivelyEnabled);
        Assert.True(ToolTip.GetShowOnDisabled(button));
        var tip = ToolTip.GetTip(button)?.ToString();
        Assert.StartsWith(label, tip, StringComparison.Ordinal);
        if ((unavailable ?? hint) is { } help) Assert.Contains(help, tip, StringComparison.Ordinal);
    }

    private static string Frame(Window window, Control area)
    {
        Settle();
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var buffer = frame.Lock();
        var scale = frame.PixelSize.Width / window.Bounds.Width;
        var origin = area.TranslatePoint(default, window)!.Value;
        var left = (int)Math.Round(origin.X * scale); var top = (int)Math.Round(origin.Y * scale);
        var width = (int)Math.Round(area.Bounds.Width * scale); var height = (int)Math.Round(area.Bounds.Height * scale);
        var row = new byte[width * 4];
        using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        for (var y = top; y < top + height; y++)
        {
            Marshal.Copy(buffer.Address + y * buffer.RowBytes + left * 4, row, 0, row.Length);
            hash.AppendData(row);
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static void Press(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);

    private static void Settle()
    {
        for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    }
}
