using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Constellate.Shared;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// Comfort (7 December 2026). Settings slide in over the right-hand panel and out again, as DemoBrain's settings drawer does (the
/// pattern only): about 430 pixels wide, across its width in 0.28 s eased in and out, fading in over 0.2 s; with Less motion
/// they come and go at once. Ctrl+, opens and closes them, Cmd+, on macOS; Escape closes them; the focus goes into the panel
/// and back to the gear. In a replay, Space plays or pauses, Home goes to the start and End to the latest moment, unless the
/// focus is in a text box. The tooltips name the keys.
/// </summary>
public sealed class ComfortTests
{
    [AvaloniaFact]
    public async Task SettingsSlideInAndOutAndComeAndGoAtOnceWithLessMotion()
    {
        // Windows' window rules on every system (issue 4): this test presses Ctrl and names Windows' shortcuts; a Mac uses Cmd.
        using var windows = WindowPlatform.UseForTests(WindowPlatform.For(Constellate.Shared.SystemKind.Windows));
        var window = Open(new ReplayController(ReplayTests.Story()));
        try
        {
            await QuietAsync();
            var panel = Find<SettingsPanel>(window, "SettingsPanel");
            var gear = Find<Button>(window, "SettingsButton");
            Assert.StartsWith("Settings (Ctrl+,)\n", ToolTip.GetTip(gear) as string, StringComparison.Ordinal);
            Assert.Equal("Settings", AutomationProperties.GetName(gear));
            Assert.Equal(430, panel.Width);
            Assert.False(panel.IsVisible);
            Assert.Equal((SettingsPanel.Hidden, 0d), (X(panel), panel.Opacity));
            // Over the right-hand panel, at the window's right.
            Assert.Equal(Avalonia.Layout.HorizontalAlignment.Right, panel.HorizontalAlignment);
            Assert.Equal((1, 3), (Grid.GetColumn(panel), Grid.GetColumnSpan(panel)));

            // Ctrl+, slides it in, with the focus in its search box; on its way it passes through the places between.
            var path = new List<double>();
            panel.PropertyChanged += (_, change) => { if (change.Property == Visual.RenderTransformProperty) path.Add(X(panel)); };
            Press(window, Key.OemComma, RawInputModifiers.Control);
            Assert.True(panel.IsOpen && panel.IsVisible && panel.IsHitTestVisible);
            Assert.True(Find<TextBox>(window, "SettingsFilter").IsFocused);
            var slide = Assert.Single(panel.Transitions!.OfType<TransformOperationsTransition>());
            Assert.Equal((TimeSpan.FromMilliseconds(280), typeof(CubicEaseInOut)), (slide.Duration, slide.Easing.GetType()));
            var fade = Assert.Single(panel.Transitions!.OfType<DoubleTransition>());
            Assert.Equal((Visual.OpacityProperty, TimeSpan.FromMilliseconds(200), typeof(CubicEaseInOut)), (fade.Property, fade.Duration, fade.Easing.GetType()));
            await UntilAsync(() => X(panel) < 0.01 && panel.Opacity > 0.999);
            Assert.Contains(path, x => x > 0.5 && x < SettingsPanel.Hidden - 0.5);
            ClickFollowsTabTests.Render(window, "settings-open-1440x900.png");
            // Eased in and out: slow to start, half-way at half its time, slow to arrive.
            Assert.True(slide.Easing.Ease(0.25) < 0.1 && slide.Easing.Ease(0.75) > 0.9);
            Assert.Equal(0.5, slide.Easing.Ease(0.5), 3);
            // The frame half-way through the slide, 140 ms in, drawn from the transitions' own easing: a headless frame can take as
            // long as the whole slide on the window's clock, so this one moment is set, drawn and put back.
            panel.Transitions = null;
            panel.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Parse("translateX(" +
                (SettingsPanel.Hidden * (1 - slide.Easing.Ease(0.5))).ToString(System.Globalization.CultureInfo.InvariantCulture) + "px)");
            panel.Opacity = fade.Easing.Ease(140d / 200);
            AppSettingsTests.Settle();
            ClickFollowsTabTests.Render(window, "settings-half-way-in-1440x900.png");
            panel.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Parse("translateX(0px)");
            panel.Opacity = 1;
            panel.Transitions = SettingsPanel.Motion();
            AppSettingsTests.Settle();

            // Escape slides it out the same way; the focus goes back to the gear; out of reach while it goes, and in the tree until
            // its slide has had its time, then gone.
            var pressed = System.Diagnostics.Stopwatch.StartNew();
            TimeSpan? left = null;
            panel.PropertyChanged += (_, change) =>
            {
                if (change.Property == Visual.IsVisibleProperty && change.NewValue is false) left ??= pressed.Elapsed;
            };
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
            window.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.False(panel.IsOpen);
            Assert.False(panel.IsHitTestVisible);
            Assert.True(gear.IsFocused);
            // Where it is going: off to the right, unseen.
            Assert.Equal((SettingsPanel.Hidden, 0d), (panel.GetBaseValue(Visual.RenderTransformProperty).GetValueOrDefault()!.Value.M31,
                panel.GetBaseValue(Visual.OpacityProperty).GetValueOrDefault()));
            await UntilAsync(() => !panel.IsVisible);
            Assert.True(left >= SettingsPanel.SlideDuration - TimeSpan.FromMilliseconds(20), "It left after " + left);

            // Ctrl+, from its own text box closes it, as it opens it.
            Press(window, Key.OemComma, RawInputModifiers.Control);
            Assert.True(panel.IsOpen && Find<TextBox>(window, "SettingsFilter").IsFocused);
            Press(window, Key.OemComma, RawInputModifiers.Control);
            Assert.False(panel.IsOpen);
            Assert.True(gear.IsFocused);
            await UntilAsync(() => !panel.IsVisible);

            // Less motion: at once, both ways, with no transition.
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            AppSettingsTests.Click(gear);
            Assert.True(panel.IsOpen && panel.IsVisible);
            Assert.Null(panel.Transitions);
            Assert.Equal((0d, 1d), (X(panel), panel.Opacity));
            AppSettingsTests.Click(Find<Button>(window, "CloseSettings"));
            Assert.False(panel.IsVisible);
            Assert.True(gear.IsFocused);
        }
        finally { window.Close(); }
    }

    /// <summary>On macOS the command key is Cmd: Cmd+, opens Settings, Ctrl+, does nothing, and the tooltips write ⌘.</summary>
    [AvaloniaFact]
    public void OnMacOSCmdCommaOpensSettingsAndTheTooltipsWriteTheCommandKey()
    {
        using var mac = WindowPlatform.UseForTests(WindowPlatform.For(SystemKind.MacOS));
        var window = Open(new ReplayController(ReplayTests.Story()));
        try
        {
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            var panel = Find<SettingsPanel>(window, "SettingsPanel");
            Assert.StartsWith("Settings (⌘,)\n", ToolTip.GetTip(Find<Button>(window, "SettingsButton")) as string, StringComparison.Ordinal);
            Assert.StartsWith("Timeline (⌘3)\n", ToolTip.GetTip(Find<Button>(window, "TimelineViewButton")) as string, StringComparison.Ordinal);
            Press(window, Key.OemComma, RawInputModifiers.Control);
            Assert.False(panel.IsOpen);
            Press(window, Key.OemComma, RawInputModifiers.Meta);
            Assert.True(panel.IsOpen && panel.IsVisible);
            Press(window, Key.OemComma, RawInputModifiers.Meta);
            Assert.False(panel.IsVisible);
        }
        finally { window.Close(); }
    }

    /// <summary>The rail's views name their shortcuts on Windows and Linux: Ctrl and the view's number.</summary>
    [AvaloniaFact]
    public void TheRailNamesItsShortcuts()
    {
        using var windows = WindowPlatform.UseForTests(WindowPlatform.For(SystemKind.Windows));
        var window = Open(new ReplayController(ReplayTests.Story()));
        try
        {
            foreach (var (name, title) in new[] { ("PresenceViewButton", "Presence (Ctrl+1)"), ("WorkspaceViewButton", "Workspace (Ctrl+2)"),
                ("TimelineViewButton", "Timeline (Ctrl+3)"), ("MemoryViewButton", "Memory (Ctrl+4)"), ("SettingsButton", "Settings (Ctrl+,)") })
                Assert.StartsWith(title + "\n", ToolTip.GetTip(Find<Button>(window, name)) as string, StringComparison.Ordinal);
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// In a replay: Space plays and pauses, Home goes to the start, End to the latest loaded moment, and the buttons' tooltips
    /// name the keys. With the focus in a text box the keys are the text box's own.
    /// </summary>
    [AvaloniaFact]
    public void SpaceHomeAndEndDriveTheReplayAndTheButtonsNameThem()
    {
        var controller = new ReplayController(ReplayTests.Story());
        var window = Open(controller);
        try
        {
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            controller.SetView(ReplayView.Timeline);
            controller.Seek(5);
            AppSettingsTests.Settle();
            var play = Find<Button>(window, "ReplayPlayPause");
            Assert.StartsWith(MainWindow.PlayLabel + " (Space in replay)", ToolTip.GetTip(play) as string, StringComparison.Ordinal);
            Assert.StartsWith(MainWindow.GoToStartLabel + " (Home in replay)", ToolTip.GetTip(Find<Button>(window, "ReplayStart")) as string, StringComparison.Ordinal);
            Assert.StartsWith(MainWindow.GoToEndLabel + " (End)", ToolTip.GetTip(Find<Button>(window, "ReplayEnd")) as string, StringComparison.Ordinal);
            Assert.EndsWith("\nKey: End", ToolTip.GetTip(Find<Button>(window, "LiveButton")) as string, StringComparison.Ordinal);

            Find<Button>(window, "TimelineViewButton").Focus(NavigationMethod.Tab);
            Press(window, Key.Home, RawInputModifiers.None);
            Assert.Equal(0, controller.Scene.Seq);
            Press(window, Key.End, RawInputModifiers.None);
            Assert.Equal(controller.Document.LastSequence, controller.Scene.Seq);
            Press(window, Key.Home, RawInputModifiers.None);
            // The focus on something that takes no Space of its own (the panel's resize grip), so Space is the window's.
            Find<Border>(window, "ResizeInspectorRail").Focus(NavigationMethod.Tab);
            Press(window, Key.Space, RawInputModifiers.None);
            Assert.Equal(MainWindow.PauseLabel, AutomationProperties.GetName(play));
            Assert.StartsWith(MainWindow.PauseLabel + " (Space in replay)", ToolTip.GetTip(play) as string, StringComparison.Ordinal);
            Press(window, Key.Space, RawInputModifiers.None);
            Assert.Equal(MainWindow.PlayLabel, AutomationProperties.GetName(play));

            // In a text box, Home and End move the caret: the replay stays where it is.
            controller.Seek(5);
            AppSettingsTests.Settle();
            AppSettingsTests.Click(Find<Button>(window, "SettingsButton"));
            var filter = Find<TextBox>(window, "SettingsFilter");
            Assert.True(filter.IsFocused);
            Press(window, Key.Home, RawInputModifiers.None);
            Press(window, Key.End, RawInputModifiers.None);
            Assert.Equal(5, controller.Scene.Seq);
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// Space and Home act in replay only. In a window that follows live work, with the focus on a control that takes no Space of
    /// its own, a stray Space or Home changes nothing: the window stays live, at the same moment, and nothing plays. The buttons
    /// say "in replay" and still lead into it. In replay the same keys play, pause and go to the start; End returns to live work.
    /// </summary>
    [AvaloniaFact]
    public void SpaceAndHomeDoNothingWhileTheWindowFollowsLiveWork()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.Connect("controlled live workspace");
        controller.SetView(ReplayView.Timeline);
        var window = Open(controller);
        try
        {
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            AppSettingsTests.Settle();
            var play = Find<Button>(window, "ReplayPlayPause");
            var start = Find<Button>(window, "ReplayStart");
            var live = controller.Scene.Seq;
            Assert.True(controller.FollowingLive && play.IsEnabled && start.IsEnabled);
            Assert.StartsWith(MainWindow.PlayLabel + " (Space in replay)\n", ToolTip.GetTip(play) as string, StringComparison.Ordinal);
            Assert.StartsWith(MainWindow.GoToStartLabel + " (Home in replay)\n", ToolTip.GetTip(start) as string, StringComparison.Ordinal);

            var grip = Find<Border>(window, "ResizeInspectorRail");
            grip.Focus(NavigationMethod.Tab);
            Assert.True(grip.IsFocused);
            Press(window, Key.Space, RawInputModifiers.None);
            Press(window, Key.Home, RawInputModifiers.None);
            Press(window, Key.Space, RawInputModifiers.None);
            Assert.True(controller.FollowingLive);
            Assert.Equal(live, controller.Scene.Seq);
            Assert.Equal(MainWindow.PlayLabel, AutomationProperties.GetName(play));
            window.AdvanceReplayPlayback(MainWindow.LongestReplay);
            Assert.True(controller.FollowingLive);
            Assert.Equal(live, controller.Scene.Seq);

            // In replay: Space plays and pauses, Home goes to the start, End returns to live work.
            controller.Seek(5);
            AppSettingsTests.Settle();
            Assert.False(controller.FollowingLive);
            grip.Focus(NavigationMethod.Tab);
            Press(window, Key.Space, RawInputModifiers.None);
            Assert.Equal(MainWindow.PauseLabel, AutomationProperties.GetName(play));
            Press(window, Key.Space, RawInputModifiers.None);
            Assert.Equal(MainWindow.PlayLabel, AutomationProperties.GetName(play));
            Press(window, Key.Home, RawInputModifiers.None);
            Assert.Equal(0, controller.Scene.Seq);
            Press(window, Key.End, RawInputModifiers.None);
            Assert.True(controller.FollowingLive);
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// Escape closes Settings wherever the focus is: after a click on the stage or in the Timeline, not only in the panel, with
    /// the focus back on the gear. Only while they are open: closed, Escape keeps its other meanings, here leaving full screen.
    /// </summary>
    [AvaloniaFact]
    public void EscapeClosesSettingsWhereverTheFocusIsAndKeepsItsOtherMeaningsWhenTheyAreClosed()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.Seek(controller.Document.LastSequence);
        var window = Open(controller);
        try
        {
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            var panel = Find<SettingsPanel>(window, "SettingsPanel");
            var gear = Find<Button>(window, "SettingsButton");
            foreach (var (view, stage) in new[] { (ReplayView.Workspace, "WorkspaceCanvas"), (ReplayView.Timeline, "TimelineCanvas") })
            {
                controller.SetView(view);
                AppSettingsTests.Settle();
                AppSettingsTests.Click(gear);
                Assert.True(panel.IsOpen && panel.IsKeyboardFocusWithin);
                var away = Find<Control>(window, stage);
                Assert.True(away.Focus(NavigationMethod.Pointer), stage + " did not take the focus.");
                AppSettingsTests.Settle();
                Assert.False(panel.IsKeyboardFocusWithin);
                Press(window, Key.Escape, RawInputModifiers.None);
                Assert.False(panel.IsOpen);
                Assert.False(panel.IsVisible);
                Assert.True(gear.IsFocused, "The focus is not back on the gear after Escape in " + stage + ".");
            }

            // Open over full screen, Escape closes Settings and leaves the window as it is; closed, Escape leaves full screen.
            window.WindowState = WindowState.FullScreen;
            AppSettingsTests.Settle();
            AppSettingsTests.Click(gear);
            Find<Control>(window, "TimelineCanvas").Focus(NavigationMethod.Pointer);
            AppSettingsTests.Settle();
            Press(window, Key.Escape, RawInputModifiers.None);
            Assert.False(panel.IsOpen);
            Assert.Equal(WindowState.FullScreen, window.WindowState);
            Press(window, Key.Escape, RawInputModifiers.None);
            Assert.Equal(WindowState.Normal, window.WindowState);
            Assert.False(panel.IsOpen);
        }
        finally { window.Close(); }
    }

    private static MainWindow Open(ReplayController controller)
    {
        var window = new MainWindow(controller, null, new AppSettings(null, _ => null)) { Width = 1440, Height = 900 };
        window.Show();
        AppSettingsTests.Settle();
        return window;
    }

    private static void Press(Window window, Key key, RawInputModifiers modifiers)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        window.KeyRelease(key, modifiers, PhysicalKey.None, null);
        AppSettingsTests.Settle();
    }

    /// <summary>How far right the panel stands now, in pixels.</summary>
    private static double X(SettingsPanel panel) => panel.RenderTransform?.Value.M31 ?? 0;

    private static async Task UntilAsync(Func<bool> reached)
    {
        for (var pass = 0; pass < 200 && !reached(); pass++)
        {
            await Task.Delay(5, TestContext.Current.CancellationToken);
            AppSettingsTests.Settle();
        }
        Assert.True(reached());
    }

    private static async Task QuietAsync()
    {
        for (var pass = 0; pass < 30; pass++)
        {
            AppSettingsTests.Settle();
            await Task.Delay(25, TestContext.Current.CancellationToken);
        }
    }

    private static T Find<T>(Window window, string name) where T : Control => AppSettingsTests.Find<T>(window, name);
}
