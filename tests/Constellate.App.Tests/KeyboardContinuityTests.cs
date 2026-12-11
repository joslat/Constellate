using Avalonia.Automation.Peers;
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

// Real headless key input; native keyboard acceptance remains separate.
public sealed class KeyboardContinuityTests
{
    [AvaloniaTheory]
    [InlineData(ReplayView.Workspace, "WorkspaceCanvas", "Workspace graph", "Up and Down")]
    [InlineData(ReplayView.Timeline, "TimelineCanvas", "Timeline observations", "Up and Down")]
    [InlineData(ReplayView.Memory, "MemoryGraphCanvas", "Recorded memory graph", "Arrow keys")]
    public void RecordedCanvasesExposeKeyboardHelpToAssistiveTools(
        ReplayView view, string controlName, string accessibleName, string keyHelp)
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(view);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            if (view == ReplayView.Memory)
            {
                Find<Button>(window, "MemoryLayoutGraph").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Settle();
            }
            var canvas = Find<Control>(window, controlName);
            var peer = ControlAutomationPeer.CreatePeerForElement(canvas);
            Assert.True(peer.IsControlElement());
            Assert.True(peer.IsContentElement());
            Assert.True(peer.IsKeyboardFocusable());
            Assert.Equal(accessibleName, peer.GetName());
            Assert.Contains(keyHelp, peer.GetHelpText());
            peer.SetFocus();
            Assert.True(peer.HasKeyboardFocus());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(ReplayView.Workspace, ReplayView.Timeline, RawInputModifiers.None)]
    [InlineData(ReplayView.Memory, ReplayView.Timeline, RawInputModifiers.Shift)]
    public void FirstTabEntersTheSelectedViewRailAndContinuesNormalTraversal(
        ReplayView initialView, ReplayView nextFocus, RawInputModifiers modifiers)
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.Select("r2-17-before");
        controller.SetView(initialView);
        var fence = controller.Scene.Seq;
        var window = App.CreateWindow(controller);
        window.Show();
        Settle();
        try
        {
            var selected = Find<Button>(window, initialView + "ViewButton");
            NavigationMethod? focusMethod = null;
            selected.GotFocus += (_, change) => focusMethod = change.NavigationMethod;
            Assert.False(selected.IsFocused);
            Tab();
            Assert.True(selected.IsFocused);
            Assert.Equal(NavigationMethod.Tab, focusMethod);
            Tab();
            Assert.True(Find<Button>(window, nextFocus + "ViewButton").IsFocused);
            Assert.Equal(initialView, controller.View);
            Assert.Equal("r2-17-before", controller.Selection);
            Assert.Equal(fence, controller.Scene.Seq);
        }
        finally
        {
            window.Close();
        }

        void Tab()
        {
            window.KeyPress(Key.Tab, modifiers, PhysicalKey.Tab, null);
            window.KeyRelease(Key.Tab, modifiers, PhysicalKey.Tab, null);
            Settle();
        }
    }

    [AvaloniaTheory]
    [InlineData("story")]
    [InlineData("inspector")]
    [InlineData("inspector-compact")]
    [InlineData("latest")]
    public void ReplacedOrDisabledActionKeepsKeyboardNavigationAndWindowShortcuts(string route)
    {
        // Windows' window rules on every system (issue 4): this test presses Ctrl and names Windows' shortcuts; a Mac uses Cmd.
        using var windows = WindowPlatform.UseForTests(WindowPlatform.For(Constellate.Shared.SystemKind.Windows));
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(route is "latest" or "inspector-compact" ? StoryMoment.Waiting : StoryMoment.Passing);
        if (route == "story") controller.Select("ImportBatch.cs@2");
        var document = controller.Document;
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            var input = Find<TextBox>(window, "ComposerInput"); input.Text = "  unsent draft stays  ";
            Assert.True(Find<Button>(window, "EssentialDetail").Focus(NavigationMethod.Tab));
            var inspectorRoute = route is "inspector" or "inspector-compact";
            // The Workspace opens on the graph. The story routes reach the summary cards by keyboard.
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            if (route is "story" or "inspector-compact") { TabTo(Find<Button>(window, "ShowConnections")); Press(Key.Return); }
            if (route == "inspector-compact")
            {
                TabTo(StoryAction("Inspect the recorded proposal")); Press(Key.Return);
                TabTo(Find<Button>(window, "PassingMoment")); Press(Key.Return);
            }
            var action = route == "latest" ? Find<Button>(window, "LiveButton")
                : inspectorRoute ? Find<Button>(window, "InspectResultSentence")
                : StoryAction("Inspect result");
            TabTo(action); Assert.True(action.IsFocused); Press(Key.Return);
            if (route == "latest") { Assert.Equal(document.LastSequence, controller.Scene.Seq); Assert.False(action.IsEnabled); }
            else if (inspectorRoute)
            {
                Assert.Equal("turn-10-47", controller.Selection);
                Assert.Same(Find<Button>(window, "InspectorTab"), UsableFocus());
            }
            else Assert.Equal("r2-17-before", controller.Selection);
            var afterAction = UsableFocus();
            Press(Key.Tab); Assert.NotSame(afterAction, UsableFocus());
            Press(Key.D3, RawInputModifiers.Control); Assert.Equal(ReplayView.Timeline, controller.View);
            Assert.False(controller.CanCompose); Assert.False(Find<Button>(window, "SendButton").IsEnabled);
            Assert.Equal("  unsent draft stays  ", input.Text); Assert.Same(document, controller.Document);
        }
        finally { window.Close(); }

        Button StoryAction(string caption) => Find<ScrollViewer>(window, "WorkspaceStory")
            .GetLogicalDescendants().OfType<Button>()
            .Single(button => button.Content is string text && text.StartsWith(caption, StringComparison.Ordinal));

        void TabTo(Control target)
        {
            for (var index = 0; index < 80 && !target.IsFocused; index++) Press(Key.Tab);
            Assert.True(target.IsFocused, "Keyboard Tab must reach the intended attached action.");
        }
        Control UsableFocus()
        {
            var focused = Assert.IsAssignableFrom<Control>(window.FocusManager?.GetFocusedElement());
            Assert.NotSame(window, focused); Assert.Contains(window, focused.GetVisualAncestors());
            Assert.True(focused.IsEffectivelyVisible); Assert.True(focused.IsEffectivelyEnabled); Assert.True(focused.Focusable);
            return focused;
        }
        void Press(Key key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            window.KeyPress(key, modifiers, PhysicalKey.None, null);
            window.KeyRelease(key, modifiers, PhysicalKey.None, null); Settle();
        }
    }

    private static T Find<T>(Control control, string name) where T : Control => Assert.Single(control.GetLogicalDescendants().OfType<T>(), item => item.Name == name);
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
}
