using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media.Transformation;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>Docks a surface into place and disables its departing controls immediately.</summary>
internal sealed class SurfaceTransition(Control surface, Action<bool>? reserveSpace)
{
    internal static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(120);
    private static readonly TransformOperations Below = TransformOperations.Parse("translateY(6px)");
    private static readonly TransformOperations Docked = TransformOperations.Parse("translateY(0px)");
    private bool? shown;
    private IDisposable? exit;

    public void SetVisible(bool visible, bool animate)
    {
        if (shown == visible)
        {
            if (!animate && surface.Transitions is not null) Settle();
            return;
        }
        var initialized = shown is not null;
        shown = visible;
        CancelExit();
        surface.IsEnabled = surface.IsHitTestVisible = visible;
        surface.ZIndex = visible ? 1 : 0;
        if (!animate || !initialized)
        {
            Settle();
            return;
        }
        if (visible && !surface.IsVisible)
        {
            PrepareEntrance();
            reserveSpace?.Invoke(true);
            surface.IsVisible = true;
        }
        AnimateTo(visible);
        if (!visible) exit = DispatcherTimer.RunOnce(Settle, Duration);
    }

    public void AnimateOpen()
    {
        if (shown != true) return;
        PrepareEntrance();
        AnimateTo(true);
    }

    public void Settle()
    {
        CancelExit();
        var visible = shown == true;
        surface.Transitions = null;
        surface.Opacity = visible ? 1 : 0;
        surface.RenderTransform = null;
        surface.IsVisible = visible;
        reserveSpace?.Invoke(visible);
    }

    private void PrepareEntrance()
    {
        surface.Transitions = null;
        surface.Opacity = 0;
        surface.RenderTransform = Below;
    }

    private void AnimateTo(bool visible)
    {
        surface.RenderTransform ??= Docked;
        surface.Transitions ??= new Transitions
        {
            InteractionVisuals.EaseIn(Visual.OpacityProperty, Duration),
            new TransformOperationsTransition
            {
                Property = Visual.RenderTransformProperty,
                Duration = Duration,
                Easing = new CubicEaseOut()
            }
        };
        surface.Opacity = visible ? 1 : 0;
        surface.RenderTransform = visible ? Docked : Below;
    }

    private void CancelExit()
    {
        exit?.Dispose();
        exit = null;
    }
}
