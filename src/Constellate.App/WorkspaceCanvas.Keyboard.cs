using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Input;
using Avalonia.Media;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>Keyboard and screen-reader access to the graph, following the Timeline: the canvas takes focus when it
/// has marks, Up and Down move through them, Enter or Space selects one, and its help text names the current mark.</summary>
public sealed partial class WorkspaceCanvas
{
    internal const string AccessibleName = "Workspace graph";
    internal const string KeyboardHelp = "Use Up and Down to move through the rules, sessions, files and checks. Enter selects one.";
    private (string Id, ReplaySelectionKind Kind, SceneKind? Observation)? _keyboardTarget;

    protected override AutomationPeer OnCreateAutomationPeer() => new ControlAutomationPeer(this);

    /// <summary>The marks in keyboard order: each selectable item once, in the order the graph draws them.</summary>
    internal IReadOnlyList<(string Id, ReplaySelectionKind Kind, SceneKind? Observation)> KeyboardTargets =>
        _targets.Select(target => (target.Id, target.Kind, target.Observation)).Distinct().ToArray();

    /// <summary>The mark the keyboard is on, or the first mark.</summary>
    internal string? KeyboardTargetId => FocusTarget()?.Id;

    /// <summary>Focusable only when the scene draws something to select; called on every refresh.</summary>
    internal void RefreshKeyboardAccess()
    {
        var scene = controller.Scene;
        var marks = scene.Rules.Values.Any(rule => rule.Key == "import.checkpoint") || scene.Sessions.Values.Any(IsActiveSession);
        Focusable = marks;
        if (!marks) _keyboardTarget = null;
        AutomationProperties.SetName(this, AccessibleName);
        if (!IsFocused) AutomationProperties.SetHelpText(this, marks ? KeyboardHelp : null);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsFocusedProperty) { if (IsFocused) Describe(FocusTarget()); InvalidateVisual(); }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || FocusTarget() is not { } focused) return;
        if (e.Key is Key.Enter or Key.Space)
        {
            controller.SelectVisual(focused.Id, focused.Kind, focused.Observation, revealInspector);
            PresentSelection();
        }
        else if (e.Key is Key.Up or Key.Down)
        {
            var items = KeyboardTargets;
            var index = Math.Max(0, items.ToList().IndexOf(focused));
            _keyboardTarget = items[Math.Clamp(index + (e.Key == Key.Up ? -1 : 1), 0, items.Count - 1)];
            Describe(_keyboardTarget);
            InvalidateVisual();
        }
        else return;
        e.Handled = true;
    }

    private (string Id, ReplaySelectionKind Kind, SceneKind? Observation)? FocusTarget()
    {
        var items = KeyboardTargets;
        if (items.Count == 0) return null;
        return _keyboardTarget is { } current && items.Contains(current) ? current : items[0];
    }

    private void Describe((string Id, ReplaySelectionKind Kind, SceneKind? Observation)? target) =>
        AutomationProperties.SetHelpText(this, target is { } item
            ? ReplayLabels.Item(controller.Scene, item.Id, controller.Document.RecordingContext is not null) + ". Enter selects it. Up and Down move to the next mark."
            : KeyboardHelp);

    /// <summary>The keyboard's place, outlined while the canvas has focus. Drawn in scene coordinates.</summary>
    private void DrawKeyboardFocus(DrawingContext context)
    {
        if (!IsFocused || FocusTarget() is not { } focused) return;
        var bounds = _targets.First(target => (target.Id, target.Kind, target.Observation) == focused).Bounds;
        InteractionVisuals.Outline(context, bounds.Inflate(2), true);
    }
}
