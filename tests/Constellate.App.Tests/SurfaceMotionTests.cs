using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class SurfaceMotionTests
{
    [AvaloniaFact]
    public void LessMotionCheckMarkContrastsWithItsFillWhileEnabled()
    {
        var window = App.CreateWindow(new ReplayController(ReplayTests.Story()));
        window.Show(); Settle();
        try
        {
            var toggle = Find<CheckBox>(window, "ReducedMotion");
            toggle.IsChecked = true; Settle();
            var glyph = toggle.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single(path => path.Name == "CheckGlyph");
            var box = toggle.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "NormalRectangle");

            AssertReadable();
            Assert.True(toggle.Focus(NavigationMethod.Tab));
            AssertReadable();
            var point = toggle.TranslatePoint(new Point(10, 16), window)!.Value;
            window.MouseMove(point); Settle();
            Assert.True(toggle.IsPointerOver);
            AssertReadable();
            window.MouseDown(point, MouseButton.Left); Settle();
            Assert.True(toggle.IsPressed);
            AssertReadable();
            window.MouseUp(point, MouseButton.Left); Settle();
            Assert.False(toggle.IsChecked);

            void AssertReadable()
            {
                var mark = Assert.IsAssignableFrom<ISolidColorBrush>(glyph.Fill).Color;
                var fill = Assert.IsAssignableFrom<ISolidColorBrush>(box.Background).Color;
                var markLuminance = Luminance(mark);
                var fillLuminance = Luminance(fill);
                var contrast = (Math.Max(markLuminance, fillLuminance) + .05) / (Math.Min(markLuminance, fillLuminance) + .05);
                Assert.True(contrast >= 3, $"Checkmark {mark} against {fill} has {contrast:F2}:1 contrast.");
            }
        }
        finally { window.Close(); }

        static double Luminance(Color color) => .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        static double Linear(byte value)
        {
            var channel = value / 255d;
            return channel <= .04045 ? channel / 12.92 : Math.Pow((channel + .055) / 1.055, 2.4);
        }
    }

    [AvaloniaFact]
    public async Task OpeningAndViewChangesDockFromBelowAndLessMotionClearsTheOffset()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        // The Workspace opens on the graph, so the graph is the surface that docks first.
        var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
        var story = Assert.Single(window.GetLogicalDescendants().OfType<ScrollViewer>(), view => ReferenceEquals(view.Content, canvas));
        var timeline = Find<TimelineView>(window, "TimelineView");
        var memory = Find<MemoryView>(window, "LedgerMemoryView");
        var storyOffsets = ObserveOffsets(story);
        var timelineOffsets = ObserveOffsets(timeline);
        var memoryOffsets = ObserveOffsets(memory);
        window.Show(); Settle();
        try
        {
            Assert.Contains(6, storyOffsets);
            await FinishMotion();
            Assert.Equal(0, story.RenderTransform?.Value.M32 ?? 0, 4);

            controller.SetView(ReplayView.Timeline);
            Assert.Contains(6, timelineOffsets);
            Assert.False(story.IsHitTestVisible || story.IsEnabled);
            Assert.True(story.IsAnimating(Visual.RenderTransformProperty));
            Assert.Equal(6, story.GetBaseValue(Visual.RenderTransformProperty).GetValueOrDefault()?.Value.M32);

            controller.SetView(ReplayView.Memory);
            Assert.Contains(6, memoryOffsets);
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true; Settle();
            Assert.Equal(0, memory.RenderTransform?.Value.M32 ?? 0, 4);
            Assert.Equal(1, memory.Opacity, 4);
            Assert.False(timeline.IsVisible);
            Assert.Equal(0, timeline.RenderTransform?.Value.M32 ?? 0, 4);
        }
        finally { window.Close(); }

        static List<double> ObserveOffsets(Control surface)
        {
            var offsets = new List<double>();
            surface.PropertyChanged += (_, change) =>
            {
                if (change.Property == Visual.RenderTransformProperty && surface.RenderTransform is { } transform)
                    offsets.Add(transform.Value.M32);
            };
            return offsets;
        }
    }

    [AvaloniaFact]
    public async Task HeaderSignalMovesOnceAndLessMotionStopsItWithoutHidingTheRoute()
    {
        var window = App.CreateWindow(new ReplayController(ReplayTests.Story()));
        var signal = Find<Border>(window, "SharedMemoryRouteGlow");
        Assert.False(signal.IsVisible);
        Assert.False(signal.IsHitTestVisible);
        window.Show(); Settle();
        try
        {
            var header = Find<Border>(window, "SharedMemoryHeader");
            var toggle = Find<CheckBox>(window, "ReducedMotion");
            var started = System.Diagnostics.Stopwatch.StartNew();
            var first = double.NaN;
            var moved = false;
            while (started.Elapsed < TimeSpan.FromSeconds(1) && !moved)
            {
                await Task.Delay(16, TestContext.Current.CancellationToken);
                Settle();
                if (signal.Opacity <= 0) continue;
                var left = Canvas.GetLeft(signal);
                if (double.IsNaN(first)) first = left;
                else moved = left > first;
            }
            Assert.True(moved);
            toggle.IsChecked = true; Settle();
            Assert.False(signal.IsVisible);
            Assert.Equal(1, header.Opacity);
            toggle.IsChecked = false; Settle();
            Assert.False(signal.IsVisible);
            Assert.True(header.IsEffectivelyVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task ViewAndInspectorFadesLeaveOnlyTheCurrentSurfaceInteractive()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.Select(null);
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            var story = Find<ScrollViewer>(window, "WorkspaceStory");
            var timeline = Find<TimelineView>(window, "TimelineView");
            var inspector = Find<Border>(window, "InspectorPanel");
            var toggle = Find<CheckBox>(window, "ReducedMotion");
            // The Workspace opens on the graph; this test starts from the summary cards.
            Find<Button>(window, "ShowConnections").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            await FinishMotion();
            Assert.Equal(SurfaceTransition.Duration, Assert.Single(story.Transitions!.OfType<DoubleTransition>()).Duration);
            Assert.False(inspector.IsVisible);

            controller.SetView(ReplayView.Timeline);
            Assert.True(timeline.IsVisible && timeline.IsHitTestVisible && timeline.IsEnabled);
            Assert.True(inspector.IsVisible && inspector.IsHitTestVisible);
            Assert.True(story.IsVisible);
            Assert.False(story.IsHitTestVisible || story.IsEnabled);
            Assert.InRange(timeline.Opacity, 0, .99);
            await FinishMotion();
            Assert.False(story.IsVisible);
            Assert.Equal(1, timeline.Opacity, 4);
            Assert.Equal(1, inspector.Opacity, 4);

            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            Assert.True(canvas.Focus(NavigationMethod.Tab));
            controller.SetView(ReplayView.Memory); Settle();
            Assert.True(Find<Button>(window, "MemoryViewButton").IsFocused);
            Assert.True(Find<Button>(window, "MemoryDecision0").Focus(NavigationMethod.Tab));
            controller.SetView(ReplayView.Timeline); Settle();
            Assert.True(Find<Button>(window, "TimelineViewButton").IsFocused);
            await FinishMotion();
            Assert.True(timeline.IsVisible && timeline.IsHitTestVisible);
            Assert.Equal(1, timeline.Opacity, 4);

            controller.SetView(ReplayView.Workspace);
            Assert.True(inspector.IsVisible);
            Assert.False(inspector.IsEnabled || inspector.IsHitTestVisible);
            toggle.IsChecked = true; Settle();
            Assert.False(inspector.IsVisible);
            Assert.Null(inspector.Transitions);
            Assert.Equal(1, story.Opacity, 4);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task ReplayTransportGlowsOnEntryAndFadesInPlaceWhenItLeaves()
    {
        var controller = new ReplayController(ReplayTests.Story());
        var window = App.CreateWindow(controller);
        var transport = Find<Grid>(window, "ReplayTransport");
        var glow = Find<Border>(window, "ReplayEntranceGlow");
        window.Show(); Settle();
        try
        {
            Assert.False(glow.IsHitTestVisible);
            Assert.Null(transport.RenderTransform);

            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            var sawFade = false;
            var sawGlow = false;
            while (elapsed.Elapsed < TimeSpan.FromSeconds(2))
            {
                await Task.Delay(16, TestContext.Current.CancellationToken);
                Settle();
                sawFade |= transport.Opacity is > .05 and < .95;
                sawGlow |= glow.IsVisible && glow.Opacity > .2;
                if (sawGlow && !glow.IsVisible) break;
            }
            Assert.True(sawFade && sawGlow);
            Assert.Equal(1, transport.Opacity, 4);
            Assert.False(glow.IsVisible);
            controller.Seek(12);
            Assert.False(glow.IsVisible);
            controller.SetView(ReplayView.Timeline);
            Assert.True(glow.IsVisible);

            Assert.True(Find<Button>(window, "ReplayPlayPause").Focus(NavigationMethod.Tab));
            controller.SetView(ReplayView.Memory);
            Assert.True(transport.IsVisible);
            Assert.False(transport.IsEnabled || transport.IsHitTestVisible || glow.IsVisible);
            Assert.True(Find<Button>(window, "MemoryViewButton").IsFocused);
            Assert.Null(transport.RenderTransform);
            await FinishMotion();
            Assert.False(transport.IsVisible);

            controller.SetView(ReplayView.Timeline);
            Assert.True(transport.IsVisible && glow.IsVisible);
            controller.SetView(ReplayView.Memory);
            controller.SetView(ReplayView.Timeline);
            Assert.True(transport.IsVisible && glow.IsVisible);
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            Assert.False(glow.IsVisible);
            Assert.Equal(1, transport.Opacity);
            Assert.Null(transport.Transitions);
            controller.SetView(ReplayView.Memory);
            Assert.False(transport.IsVisible);
            controller.SetView(ReplayView.Timeline);
            Assert.True(transport.IsVisible);
            Assert.False(glow.IsVisible);
            Assert.Equal(1, transport.Opacity);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task PendingInputFadesAtClockChangesWithoutKeepingItsActionEnabled()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            var banner = Find<Border>(window, "PendingInputBanner");
            var result = Find<Button>(window, "InspectPassingResult");
            // The graph is the default; go to the summary and back so the result action fades in.
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            Find<Button>(window, "ShowConnections").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Find<Button>(window, "ShowConnections").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.True(result.IsVisible && result.IsEnabled);
            Assert.NotNull(result.Transitions);
            Assert.False(banner.IsVisible);
            controller.Seek(20); Settle();
            Assert.False(result.IsVisible);
            Assert.Null(result.Transitions);
            controller.Step(1); Settle();
            Assert.True(result.IsVisible && result.IsEnabled);
            Assert.NotNull(result.Transitions);
            controller.Step(-1); Settle();
            // Fading out, or already faded where the machine is slow (seen on GitHub's macOS runner): never clickable on the way.
            Assert.False(result.IsVisible && (result.IsEnabled || result.IsHitTestVisible));

            controller.Seek(13); Settle();
            Assert.False(result.IsVisible);
            Assert.False(banner.IsVisible);
            controller.Step(1); Settle();
            Assert.True(banner.IsVisible && banner.IsHitTestVisible);
            Assert.NotNull(banner.Transitions);
            await FinishMotion();
            Assert.Equal(1, banner.Opacity, 4);
            controller.Step(1); controller.Step(1); Settle();
            Assert.True(banner.IsVisible);
            Assert.False(banner.IsEnabled || banner.IsHitTestVisible);
            await FinishMotion();
            Assert.False(banner.IsVisible);
            Assert.Equal(0, banner.Opacity, 4);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task HandoverSheetTakesFocusAndRestoresItsTriggerWhileFadingOut()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Impact);
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            var review = Find<Button>(window, "ReviewHandover");
            var sheet = Find<Border>(window, "HandoverSheet");
            Assert.True(review.Focus(NavigationMethod.Tab));
            Press(Key.Enter, PhysicalKey.Enter);
            var firstClose = Find<Button>(window, "CloseHandover");
            Assert.True(firstClose.IsFocused);
            Assert.True(sheet.IsVisible && sheet.IsHitTestVisible);
            Assert.Equal(SurfaceTransition.Duration, Assert.Single(sheet.Transitions!.OfType<DoubleTransition>()).Duration);
            Assert.True(review.Focus(NavigationMethod.Tab));
            Press(Key.Enter, PhysicalKey.Enter);
            Assert.True(firstClose.IsFocused);
            Press(Key.Tab, PhysicalKey.Tab);
            Assert.True(firstClose.IsFocused);
            Press(Key.Tab, PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.True(firstClose.IsFocused);
            var sequence = controller.Scene.Seq;
            Press(Key.Left, PhysicalKey.ArrowLeft);
            Assert.Equal(sequence, controller.Scene.Seq);

            // The headless key driver drains dispatcher timers. Route dismissal before sampling the departing sheet.
            var escape = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape };
            firstClose.RaiseEvent(escape);
            Assert.True(escape.Handled);
            Assert.True(review.IsFocused && sheet.IsVisible);
            Assert.False(sheet.IsHitTestVisible || sheet.IsEnabled);
            Assert.False(firstClose.IsEffectivelyEnabled);

            review.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var reopenedClose = Find<Button>(window, "CloseHandover");
            Assert.NotSame(firstClose, reopenedClose);
            await FinishMotion();
            Assert.True(reopenedClose.IsFocused && sheet.IsHitTestVisible);
            Assert.Equal(1, sheet.Opacity, 4);

            reopenedClose.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(review.IsFocused && sheet.IsVisible);
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true; Settle();
            Assert.False(sheet.IsVisible);
            Assert.Null(sheet.Child);
            Press(Key.Enter, PhysicalKey.Enter);
            Assert.True(Find<Button>(window, "CloseHandover").IsFocused);
            Assert.Equal(1, sheet.Opacity, 4);
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }

        void Press(Key key, PhysicalKey physical, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            window.KeyPress(key, modifiers, physical, null);
            window.KeyRelease(key, modifiers, physical, null);
            Settle();
        }
    }

    [AvaloniaFact]
    public void LiveFrameFadesOnTimeChangesAndCutsLateOrReconnectedState()
    {
        var story = ReplayTests.Story();
        var controller = new ReplayController(Frame(13));
        controller.Connect(null);
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            var banner = Find<Border>(window, "PendingInputBanner");
            var result = Find<Button>(window, "InspectPassingResult");
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            controller.Receive(Frame(14)); Settle();
            Assert.True(banner.IsVisible);
            Assert.NotNull(banner.Transitions);

            controller.Receive(Frame(16, late: 16)); Settle();
            Assert.False(banner.IsVisible);
            Assert.Null(banner.Transitions);

            controller.FeedUnavailable("Controlled connection interruption");
            controller.Receive(Frame(21, late: 16)); Settle();
            Assert.True(result.IsVisible);
            Assert.Equal(1, result.Opacity, 4);
            Assert.Null(result.Transitions);
        }
        finally { window.Close(); }

        ReplayDocument Frame(long seq, long? late = null) => ReplayDocument.Connected(story.Workspace,
            story.Events.Where(observed => observed.Seq <= seq).Select(observed => new RecordedEvent(observed,
                new("controlled-" + observed.Seq, observed.Workspace, observed.SourceId, observed.Seq),
                new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, observed.Seq == late))).ToArray());
    }

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);

    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }

    private static async Task FinishMotion()
    {
        await Task.Delay(SurfaceTransition.Duration + TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken);
        Settle();
    }
}
