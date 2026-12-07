namespace Constellate.App;

/// <summary>
/// The chat's scroll to a clicked item (7 December 2026; the owner: "an acceleration and deceleration animation ... ease in &amp;
/// ease out"). The offset follows a cubic Hermite curve from where the chat is to the row: from rest it is the smoothstep
/// 3s² − 2s³, slow at both ends and fastest in the middle. A click during a scroll starts a new curve from the current offset
/// with the current speed, so the motion turns towards the new row without a jump or a stop. The duration grows with the
/// distance, from <see cref="Shortest"/> to <see cref="Longest"/>. Pure arithmetic: the window drives it with its clock.
/// </summary>
internal sealed class ChatScrollMotion
{
    internal static readonly TimeSpan Shortest = TimeSpan.FromMilliseconds(450);
    internal static readonly TimeSpan Longest = TimeSpan.FromMilliseconds(650);
    /// <summary>Each pixel of distance adds this many milliseconds to <see cref="Shortest"/>, up to <see cref="Longest"/>.</summary>
    internal const double MillisecondsPerPixel = 0.25;

    private double from, to, speed, startMs, durationMs;

    internal bool Running { get; private set; }
    internal double Target => to;

    internal static TimeSpan DurationFor(double distance) => TimeSpan.FromMilliseconds(
        Math.Min(Longest.TotalMilliseconds, Shortest.TotalMilliseconds + Math.Abs(distance) * MillisecondsPerPixel));

    /// <summary>Starts at <paramref name="offset"/>, or turns from the running curve's offset and speed at <paramref name="now"/>.</summary>
    internal void Start(double offset, double target, TimeSpan now)
    {
        var (current, velocity) = Running ? Sample(now) : (offset, 0d);
        from = current;
        to = target;
        speed = velocity;
        startMs = now.TotalMilliseconds;
        durationMs = DurationFor(target - current).TotalMilliseconds;
        Running = true;
    }

    internal void Stop() => Running = false;

    /// <summary>The offset at <paramref name="now"/>; done once the curve has reached its row.</summary>
    internal (double Offset, bool Done) At(TimeSpan now)
    {
        if (!Running) return (to, true);
        var (offset, _) = Sample(now);
        if (now.TotalMilliseconds - startMs < durationMs) return (offset, false);
        Running = false;
        return (to, true);
    }

    /// <summary>Position and speed (pixels per millisecond) on the Hermite curve from (from, speed) to (to, 0).</summary>
    private (double Offset, double Speed) Sample(TimeSpan now)
    {
        var s = Math.Clamp((now.TotalMilliseconds - startMs) / durationMs, 0, 1);
        double s2 = s * s, s3 = s2 * s;
        var offset = (2 * s3 - 3 * s2 + 1) * from + (s3 - 2 * s2 + s) * durationMs * speed + (-2 * s3 + 3 * s2) * to;
        var slope = ((6 * s2 - 6 * s) * from + (3 * s2 - 4 * s + 1) * durationMs * speed + (-6 * s2 + 6 * s) * to) / durationMs;
        return (offset, slope);
    }

    /// <summary>How long the glow on the reached row lasts, all told: it fades in, holds and fades out.</summary>
    internal static readonly TimeSpan GlowDuration = TimeSpan.FromMilliseconds(1200);
    private const double GlowIn = 250, GlowHold = 450;

    /// <summary>The glow's strength, 0 to 1, at <paramref name="elapsed"/> after the scroll ended: smoothstep in, hold, smoothstep out.</summary>
    internal static double Glow(TimeSpan elapsed)
    {
        var ms = elapsed.TotalMilliseconds;
        if (ms <= 0 || ms >= GlowDuration.TotalMilliseconds) return 0;
        if (ms < GlowIn) return Smooth(ms / GlowIn);
        if (ms < GlowIn + GlowHold) return 1;
        return 1 - Smooth((ms - GlowIn - GlowHold) / (GlowDuration.TotalMilliseconds - GlowIn - GlowHold));

        static double Smooth(double s) => s * s * (3 - 2 * s);
    }
}
