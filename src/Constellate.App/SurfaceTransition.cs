using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>Fades an existing surface without leaving its departing controls interactive.</summary>
internal sealed class SurfaceTransition(Control surface, Action<bool>? reserveSpace)
{
    internal static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(120);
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
            surface.Transitions = null;
            surface.Opacity = 0;
            reserveSpace?.Invoke(true);
            surface.IsVisible = true;
        }
        FadeTo(visible ? 1 : 0);
        if (!visible) exit = DispatcherTimer.RunOnce(Settle, Duration);
    }

    public void AnimateOpen()
    {
        if (shown != true) return;
        surface.Transitions = null;
        surface.Opacity = 0;
        FadeTo(1);
    }

    public void Settle()
    {
        CancelExit();
        var visible = shown == true;
        surface.Transitions = null;
        surface.Opacity = visible ? 1 : 0;
        surface.IsVisible = visible;
        reserveSpace?.Invoke(visible);
    }

    private void FadeTo(double opacity)
    {
        surface.Transitions ??= new Transitions { InteractionVisuals.EaseIn(Visual.OpacityProperty, Duration) };
        surface.Opacity = opacity;
    }

    private void CancelExit()
    {
        exit?.Dispose();
        exit = null;
    }
}
