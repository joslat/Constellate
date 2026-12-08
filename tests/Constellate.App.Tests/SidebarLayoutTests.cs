using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Constellate.App.Tests;

public sealed class SidebarLayoutTests
{
    [AvaloniaFact]
    public void NavigationReturnsToItsLabelWidthAndKeepsItsKeyboardTargets()
    {
        var controller = new ReplayController(ReplayTests.Story());
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            var rail = Find<Border>(window, "NavigationRail");
            var toggle = Find<Button>(window, "ToggleNavigationRail");
            var memory = Find<Button>(window, "MemoryViewButton");
            var caption = Assert.Single(((StackPanel)memory.Content!).Children.OfType<TextBlock>(), child => child.Text == "Memory");
            var expanded = rail.Width;
            Assert.True(caption.IsVisible);
            // The rail is as wide as its widest label as drawn in the window, on every system (8 December: it was measured in the
            // system's default font, 115 wide on Windows, narrower than "Workspace" as drawn in Inter, and 123 on Linux).
            var labels = window.GetLogicalDescendants().OfType<Button>().Where(button => button.Name is "PresenceViewButton" or
                    "WorkspaceViewButton" or "TimelineViewButton" or "MemoryViewButton" or "SettingsButton")
                .Select(button => ((StackPanel)button.Content!).Children.OfType<TextBlock>().Last()).ToArray();
            Assert.Equal(5, labels.Length);
            Assert.Equal(Math.Ceiling(labels.Max(label => label.TextLayout.WidthIncludingTrailingWhitespace)) + MainWindow.NavigationRailFrame, expanded, 3);
            Assert.NotNull(window.Icon);
            var header = Find<Border>(window, "SharedMemoryHeader");
            var headerCaption = Find<TextBlock>(window, "SharedMemoryCaption");
            Assert.Equal("Shared memory", headerCaption.Text);
            Assert.Equal(32, header.Bounds.Height);
            var headerColumn = Assert.IsType<Grid>(header.Parent);
            Assert.True(header.Bounds.Right <= headerColumn.Bounds.Width);
            Assert.Contains(rail.GetLogicalAncestors(), ancestor => ancestor is Grid grid && Grid.GetRow(grid) == 1);

            Click(toggle);
            Assert.IsType<CubicEaseInOut>(Assert.Single(rail.Transitions!.OfType<DoubleTransition>()).Easing);
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true; Settle();
            Assert.False(caption.IsVisible);
            Assert.True(rail.Width < expanded);
            Assert.Equal("Memory", AutomationProperties.GetName(memory));
            Assert.Contains("recorded rules", Assert.IsType<string>(ToolTip.GetTip(memory)));
            Assert.True(memory.Focus(NavigationMethod.Tab));
            Click(memory);
            Assert.Equal(ReplayView.Memory, controller.View);

            Click(toggle);
            Assert.True(caption.IsVisible);
            Assert.Equal(expanded, rail.Width, 3);
            Assert.Null(rail.Transitions);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ContextRailRestoresDraggedWidthAndKeepsTabSelectionAndDraft()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            var motion = Find<CheckBox>(window, "ReducedMotion");
            motion.IsChecked = true; Settle();
            var rail = Find<Border>(window, "InspectorRail");
            var panel = Find<Border>(window, "InspectorPanel");
            var toggle = Find<Button>(window, "ToggleInspectorRail");
            var grip = Find<Border>(window, "ResizeInspectorRail");
            var draft = Find<TextBox>(window, "ComposerInput");
            draft.Text = "  An unsent draft  ";
            controller.SetTab(InspectorTab.Conversation);
            var original = rail.Width;
            var start = grip.TranslatePoint(new Point(grip.Bounds.Width / 2, grip.Bounds.Height / 2), window)!.Value;
            var end = new Point(start.X - 118, start.Y);
            window.MouseMove(start); window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton); window.MouseUp(end, MouseButton.Left); Settle();
            Assert.Equal(original + 118, rail.Width, 3);
            var dragged = rail.Width;

            Click(toggle);
            Assert.False(panel.IsVisible || panel.IsEnabled || grip.IsVisible);
            Assert.True(toggle.IsEffectivelyVisible);
            controller.SetView(ReplayView.Memory); Settle();
            Assert.False(panel.IsVisible);
            Click(toggle);
            Assert.Equal(dragged, rail.Width, 3);
            Assert.Equal(InspectorTab.Conversation, controller.Tab);
            Assert.Equal("  An unsent draft  ", draft.Text);

            Assert.True(grip.Focus(NavigationMethod.Tab));
            var seq = controller.Scene.Seq;
            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            window.KeyRelease(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null); Settle();
            Assert.Equal(dragged - 24, rail.Width, 3);
            Assert.Equal(seq, controller.Scene.Seq);

            var preferred = rail.Width;
            window.Width = 1100; Settle();
            Assert.True(rail.Width < preferred);
            var memoryTab = Find<Button>(window, "MemoryTab");
            var tabRight = memoryTab.TranslatePoint(new Point(memoryTab.Bounds.Width, 0), window)!.Value.X;
            var toggleLeft = toggle.TranslatePoint(default, window)!.Value.X;
            Assert.True(tabRight <= toggleLeft);
            window.Width = 1440; Settle();
            Assert.Equal(preferred, rail.Width, 3);

            controller.SetView(ReplayView.Workspace);
            controller.ShowMoment(StoryMoment.Passing); Settle();
            Click(toggle);
            Assert.False(panel.IsVisible);
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            // Switching to the summary and back to the graph does not reopen a collapsed Inspector.
            Click(Find<Button>(window, "ShowConnections"));
            Assert.False(panel.IsVisible);
            Assert.NotEqual(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            Click(Find<Button>(window, "ShowConnections"));
            Assert.False(panel.IsVisible);
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            Click(Find<Button>(window, "InspectPassingResult"));
            Assert.True(panel.IsVisible);
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
            Assert.Equal("r2-17-before", controller.Selection);

            controller.SetTab(InspectorTab.Conversation);
            Click(toggle);
            Assert.False(panel.IsVisible);
            Click(Find<Button>(window, "WaitingMoment"));
            Assert.True(panel.IsVisible);
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
            Assert.NotNull(controller.ComposerCandidate);
            Assert.False(Find<Button>(window, "SendButton").IsEnabled);

            motion.IsChecked = false;
            Click(toggle);
            var transition = Assert.Single(rail.Transitions!.OfType<DoubleTransition>());
            Assert.IsType<CubicEaseInOut>(transition.Easing);
            Assert.Equal(SurfaceTransition.Duration, transition.Duration);
        }
        finally { window.Close(); }
    }

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);

    private static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    private static void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }
}
