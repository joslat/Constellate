using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media.Transformation;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>Docks a surface, or fades it in place with an entrance glow.</summary>
internal sealed class SurfaceTransition(Control surface, Action<bool>? reserveSpace, Control? entranceGlow = null)
{
    internal static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(120);
    private static readonly TimeSpan GlowDuration = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan GlowFadeDuration = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan InitialGlowDelay = TimeSpan.FromMilliseconds(100);
    private static readonly TransformOperations Below = TransformOperations.Parse("translateY(6px)");
    private static readonly TransformOperations Docked = TransformOperations.Parse("translateY(0px)");
    private bool? shown;
    private IDisposable? deferred;
    private CancellationTokenSource? glowMotion;

    public void SetVisible(bool visible, bool animate)
    {
        if (shown == visible)
        {
            if (!animate && surface.Transitions is not null) Settle();
            return;
        }
        var initialized = shown is not null;
        shown = visible;
        CancelDeferred();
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
        if (!visible) deferred = DispatcherTimer.RunOnce(Settle, FadeDuration);
    }

    public void AnimateOpen(bool delayForWindow = false)
    {
        if (shown != true) return;
        CancelDeferred();
        StopGlow();
        PrepareEntrance();
        if (delayForWindow && entranceGlow is not null)
            deferred = DispatcherTimer.RunOnce(() => AnimateTo(true), InitialGlowDelay);
        else AnimateTo(true);
    }

    public void Settle()
    {
        CancelDeferred();
        var visible = shown == true;
        surface.Transitions = null;
        surface.Opacity = visible ? 1 : 0;
        surface.RenderTransform = null;
        surface.IsVisible = visible;
        StopGlow();
        reserveSpace?.Invoke(visible);
    }

    private void PrepareEntrance()
    {
        surface.Transitions = null;
        surface.Opacity = 0;
        if (entranceGlow is null) surface.RenderTransform = Below;
    }

    private void AnimateTo(bool visible)
    {
        if (surface.Transitions is null)
        {
            var fade = InteractionVisuals.EaseIn(Visual.OpacityProperty, FadeDuration);
            if (entranceGlow is not null) fade.Easing = new CubicEaseInOut();
            var transitions = new Transitions { fade };
            if (entranceGlow is null)
            {
                surface.RenderTransform ??= Docked;
                transitions.Add(new TransformOperationsTransition
                {
                    Property = Visual.RenderTransformProperty,
                    Duration = Duration,
                    Easing = new CubicEaseOut()
                });
            }
            surface.Transitions = transitions;
        }
        surface.Opacity = visible ? 1 : 0;
        if (entranceGlow is null) surface.RenderTransform = visible ? Docked : Below;
        else if (visible) _ = AnimateGlowAsync(entranceGlow);
        else StopGlow();
    }

    private async Task AnimateGlowAsync(Control glow)
    {
        using var motion = new CancellationTokenSource();
        glowMotion = motion;
        glow.IsVisible = true;
        var animation = new Animation
        {
            Duration = GlowDuration,
            Children = { GlowFrame(0, 0), GlowFrame(.3, .85), GlowFrame(.54, .66), GlowFrame(1, 0) }
        };
        try { await animation.RunAsync(glow, motion.Token); }
        catch (OperationCanceledException) when (motion.IsCancellationRequested) { }
        finally
        {
            if (ReferenceEquals(glowMotion, motion))
            {
                glowMotion = null;
                glow.IsVisible = false;
            }
        }

        static KeyFrame GlowFrame(double cue, double opacity) => new()
        {
            Cue = new Cue(cue), Setters = { new Setter(Visual.OpacityProperty, opacity) }
        };
    }

    private void StopGlow()
    {
        if (entranceGlow is null) return;
        entranceGlow.IsVisible = false;
        var motion = glowMotion;
        glowMotion = null;
        motion?.Cancel();
    }

    private TimeSpan FadeDuration => entranceGlow is null ? Duration : GlowFadeDuration;

    private void CancelDeferred()
    {
        deferred?.Dispose();
        deferred = null;
    }
}
