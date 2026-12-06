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

    private (Button? Action, Control? Fallback) NavigationActionFocus()
    {
        if (FocusManager?.GetFocusedElement() is not Button button || TopLevel.GetTopLevel(button) != this) return default;
        if (ReferenceEquals(button, _liveButton)) return (button, _scrubber);
        if (IsSessionAction(button))
            return (button, _tabs[InspectorTab.Inspector]);
        foreach (var parent in button.GetLogicalAncestors())
        {
            if (ReferenceEquals(parent, _selectionLead)) return (button, _tabs[InspectorTab.Inspector]);
            if (ReferenceEquals(parent, _storyContent)) return (button, null);
        }
        return default;
    }

    private static bool UsableKeyboardFocus(Control? control) => control is { Focusable: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true }
        && control is not TopLevel && TopLevel.GetTopLevel(control) is not null;

    private void RestoreNavigationFocus((Button? Action, Control? Fallback) navigation)
    {
        var (previous, fallback) = navigation;
        if (previous is null || UsableKeyboardFocus(previous)) return;
        // Layout attaches replacement actions. A deliberate new editor/popup focus always wins.
        Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed || !IsVisible || UsableKeyboardFocus(previous) ||
                UsableKeyboardFocus(FocusManager?.GetFocusedElement() as Control)) return;
            var action = IsSessionAction(previous)
                ? _details.GetLogicalDescendants().OfType<Button>().FirstOrDefault(button =>
                    button.Name == previous.Name && Equals(previous.Tag, button.Tag) && UsableKeyboardFocus(button))
                : _selectionLead.IsEffectivelyVisible
                    ? _selectionLead.GetLogicalDescendants().OfType<Button>().FirstOrDefault(UsableKeyboardFocus) : null;
            if (action?.Focus(NavigationMethod.Tab) == true) return;
            if (fallback is not null && UsableKeyboardFocus(fallback) && fallback.Focus(NavigationMethod.Tab)) return;
            _essentialDetail.Focus(NavigationMethod.Tab);
        }, DispatcherPriority.Background);
    }

    private static bool IsSessionAction(Button button) =>
        button.Name is "FollowUpOwnedSession" or "InterruptOwnedSession" or "ConfirmOwnedCommand" or "OverseerPrepareFollowUp" or
            "OverseerAllowRuleRead" or "OverseerRevoke" or "OverseerPlanSend" or "OverseerPlanKeepGoing" or "OverseerPlanRevoke" or
            "GiveRuleToSession" or "RuleRetractionAction";
}
