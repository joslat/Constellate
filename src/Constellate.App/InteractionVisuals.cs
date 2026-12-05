using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Media;
using System.Diagnostics;

namespace Constellate.App;

internal static class InteractionVisuals
{
    private static readonly Pen Focus = new(Night.Text, 2);
    private static readonly Pen Hover = new(Night.Strong, 1);
    internal static readonly TimeSpan MarkMotionDuration = TimeSpan.FromMilliseconds(420);

    internal static void Outline(DrawingContext context, Rect bounds, bool selected) =>
        context.DrawRectangle(null, selected ? Focus : Hover, bounds, 6, 6);

    internal static double MarkOpacity(long started) =>
        MarkOpacityAt(Math.Clamp(Stopwatch.GetElapsedTime(started) / MarkMotionDuration, 0, 1));

    /// <summary>The arrival fade's opacity at a linear progress: from .15 to 1 along a smoothstep.</summary>
    internal static double MarkOpacityAt(double progress)
    {
        var t = Math.Clamp(progress, 0, 1);
        return .15 + .85 * t * t * (3 - 2 * t);
    }

    /// <summary>The Timeline's arrival ring. The Workspace graph uses <see cref="ArrivalMotion.Glow"/>.</summary>
    internal static void ArrivalGlow(DrawingContext context, Point point, double radius, double opacity)
    {
        if (opacity >= 1) return;
        using var fade = context.PushOpacity(1 - opacity);
        context.DrawEllipse(null, new Pen(Night.Text, 1.5), point, radius, radius);
        using var outside = context.PushOpacity(.35);
        context.DrawEllipse(null, new Pen(Night.Text, 2.5), point, radius + 3, radius + 3);
    }

    internal static DoubleTransition EaseIn(AvaloniaProperty property, TimeSpan? duration = null) => new()
    {
        Property = property,
        Duration = duration ?? TimeSpan.FromMilliseconds(180),
        Easing = new CubicEaseOut()
    };
}
