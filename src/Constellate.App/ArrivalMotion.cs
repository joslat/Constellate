using System.Diagnostics;
using Avalonia;
using Avalonia.Media;

namespace Constellate.App;

/// <summary>
/// Timing and drawing for marks that arrive while a recording plays or live work lands.
/// Every function ends on the still frame: at progress 1 nothing extra is drawn, a line is whole
/// and a label is fully opaque, so the last frame is the frame a still scene draws.
/// </summary>
internal static class ArrivalMotion
{
    /// <summary>The halo in the mark's own colour widens and fades over this time.</summary>
    internal static readonly TimeSpan GlowDuration = TimeSpan.FromMilliseconds(650);
    /// <summary>A connecting line is drawn from its start to its end over this time.</summary>
    internal static readonly TimeSpan LineDuration = TimeSpan.FromMilliseconds(600);
    /// <summary>How far before the line's tip a label begins to appear, as a share of the line.</summary>
    internal const double LabelLead = .12;
    private const double HaloSpread = 15;
    private const double HaloStrength = .6;

    /// <summary>The longest arrival motion. A mark stops moving, and its timer may stop, after this.</summary>
    /// Computed once: it is read for every arriving mark on every frame.
    internal static readonly TimeSpan Duration = new[] { GlowDuration, LineDuration, InteractionVisuals.MarkMotionDuration }.Max();

    /// <summary>Linear progress, 0 to 1, of a motion that started at a <see cref="Stopwatch"/> timestamp.</summary>
    internal static double Progress(long started, long now, TimeSpan duration) => duration <= TimeSpan.Zero ? 1
        : Math.Clamp(Stopwatch.GetElapsedTime(started, now) / duration, 0, 1);

    /// <summary>Cubic ease-out: fast at first, settling at the end.</summary>
    internal static double EaseOut(double progress)
    {
        var t = Math.Clamp(progress, 0, 1);
        return 1 - Math.Pow(1 - t, 3);
    }

    /// <summary>Cubic ease-in-out: accelerates, then decelerates.</summary>
    internal static double EaseInOut(double progress)
    {
        var t = Math.Clamp(progress, 0, 1);
        return t < .5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
    }

    /// <summary>The point a share <paramref name="progress"/> of the way from <paramref name="from"/> to <paramref name="to"/>.</summary>
    internal static Point PointAlong(Point from, Point to, double progress)
    {
        var t = Math.Clamp(progress, 0, 1);
        return t >= 1 ? to : new Point(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
    }

    /// <summary>Where a point projects onto a line, as a share of the line from its start.</summary>
    internal static double FractionAlong(Point from, Point to, Point point)
    {
        var dx = to.X - from.X; var dy = to.Y - from.Y;
        var length = dx * dx + dy * dy;
        return length <= 0 ? 0 : Math.Clamp(((point.X - from.X) * dx + (point.Y - from.Y) * dy) / length, 0, 1);
    }

    /// <summary>The opacity of a label at <paramref name="fraction"/> of a line drawn to <paramref name="reveal"/>.</summary>
    internal static double LabelOpacity(double reveal, double fraction)
    {
        if (reveal >= 1) return 1;
        var at = Math.Clamp(fraction, 0, 1);
        return Math.Clamp((reveal - (at - LabelLead)) / LabelLead, 0, 1);
    }

    /// <summary>How much of one segment of a path is drawn when the whole path is drawn to <paramref name="reveal"/>.</summary>
    internal static double SegmentReveal(double reveal, double before, double length, double total) =>
        reveal >= 1 || total <= 0 || length <= 0 ? 1 : Math.Clamp((reveal * total - before) / length, 0, 1);

    /// <summary>The halo's radius and opacity at a linear progress. Opacity is 0 at the end.</summary>
    internal static (double Radius, double Opacity) Halo(double radius, double progress)
    {
        var eased = EaseOut(progress);
        return (radius + 3 + HaloSpread * eased, HaloStrength * (1 - eased));
    }

    /// <summary>A soft bloom and a widening ring, both in the mark's colour. Draws nothing at progress 1.</summary>
    internal static void Glow(DrawingContext context, Point centre, double radius, IBrush mark, double progress)
    {
        var (ring, opacity) = Halo(radius, progress);
        if (progress >= 1 || opacity <= 0) return;
        var colour = mark is ISolidColorBrush solid ? solid.Color : Colors.White;
        // Nested discs whose alpha adds up towards the mark read as light, not as another shape.
        for (var layer = 3; layer >= 1; layer--)
        {
            var bloom = radius + (ring - radius) * layer / 3;
            context.DrawEllipse(new SolidColorBrush(colour, opacity * .12), null, centre, bloom, bloom);
        }
        context.DrawEllipse(null, new Pen(new SolidColorBrush(colour, opacity), 1.5), centre, ring, ring);
    }
}
