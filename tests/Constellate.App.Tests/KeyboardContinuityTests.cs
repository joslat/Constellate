using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Constellate.App.Tests;

// Real headless key input; native keyboard acceptance remains separate.
public sealed class KeyboardContinuityTests
{
    [AvaloniaTheory]
    [InlineData("story")]
    [InlineData("inspector")]
    [InlineData("latest")]
    public void ReplacedOrDisabledActionKeepsKeyboardNavigationAndWindowShortcuts(string route)
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(route == "latest" ? StoryMoment.Waiting : StoryMoment.Passing);
        if (route == "story") controller.Select("ImportBatch.cs@2");
        var document = controller.Document;
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            var input = Find<TextBox>(window, "ComposerInput"); input.Text = "  unsent draft stays  ";
            Assert.True(Find<Button>(window, "EssentialDetail").Focus(NavigationMethod.Tab));
            if (route == "inspector") { TabTo(Find<Button>(window, "ShowConnections")); Press(Key.Return); }
            var action = route == "latest" ? Find<Button>(window, "LiveButton")
                : route == "inspector" ? Find<Button>(window, "InspectResultSentence")
                : Find<ScrollViewer>(window, "WorkspaceStory").GetLogicalDescendants().OfType<Button>()
                    .Single(button => button.Content is string text && text.StartsWith("Inspect result", StringComparison.Ordinal));
            TabTo(action); Assert.True(action.IsFocused); Press(Key.Return);
            if (route == "latest") { Assert.Equal(document.LastSequence, controller.Scene.Seq); Assert.False(action.IsEnabled); }
            else if (route == "inspector") Assert.Equal("turn-10-47", controller.Selection);
            else Assert.Equal("r2-17-before", controller.Selection);
            var afterAction = UsableFocus();
            Press(Key.Tab); Assert.NotSame(afterAction, UsableFocus());
            Press(Key.D3, RawInputModifiers.Control); Assert.Equal(ReplayView.Timeline, controller.View);
            Assert.False(controller.CanCompose); Assert.False(Find<Button>(window, "SendButton").IsEnabled);
            Assert.Equal("  unsent draft stays  ", input.Text); Assert.Same(document, controller.Document);
        }
        finally { window.Close(); }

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
