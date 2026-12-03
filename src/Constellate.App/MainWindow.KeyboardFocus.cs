using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private void FocusSelectedViewOnFirstTab(object? sender, KeyEventArgs key)
    {
        if (key.Key != Key.Tab || key.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift) ||
            FocusManager?.GetFocusedElement() is not (null or TopLevel)) return;
        key.Handled = _views[_controller.View].Focus(NavigationMethod.Tab, key.KeyModifiers);
    }

    private Button? NavigationActionFocus()
    {
        if (FocusManager?.GetFocusedElement() is not Button button || TopLevel.GetTopLevel(button) != this) return null;
        return ReferenceEquals(button, _liveButton) || button.GetLogicalAncestors().Any(parent =>
            ReferenceEquals(parent, _storyContent) || ReferenceEquals(parent, _selectionLead)) ? button : null;
    }

    private static bool UsableKeyboardFocus(Control? control) => control is { Focusable: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true }
        && control is not TopLevel && TopLevel.GetTopLevel(control) is not null;

    private void RestoreNavigationFocus(Button? previous)
    {
        if (previous is null || UsableKeyboardFocus(previous)) return;
        // Layout attaches replacement actions. A deliberate new editor/popup focus always wins.
        Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed || !IsVisible || UsableKeyboardFocus(previous) ||
                UsableKeyboardFocus(FocusManager?.GetFocusedElement() as Control)) return;
            var action = _selectionLead.IsEffectivelyVisible
                ? _selectionLead.GetLogicalDescendants().OfType<Button>().FirstOrDefault(UsableKeyboardFocus) : null;
            if (action?.Focus(NavigationMethod.Tab) == true) return;
            if (ReferenceEquals(previous, _liveButton) && _scrubber.Focus(NavigationMethod.Tab)) return;
            _essentialDetail.Focus(NavigationMethod.Tab);
        }, DispatcherPriority.Background);
    }
}
