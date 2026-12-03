using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class SurfaceMotionTests
{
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
            Assert.Equal(SurfaceTransition.Duration, Assert.IsType<DoubleTransition>(Assert.Single(story.Transitions!)).Duration);
            Assert.False(inspector.IsVisible);

            controller.SetView(ReplayView.Timeline); Settle();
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

            controller.SetView(ReplayView.Workspace); Settle();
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
            Assert.True(result.IsVisible);
            Assert.False(result.IsEnabled || result.IsHitTestVisible);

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
            Find<Button>(window, "ShowConnections").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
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
