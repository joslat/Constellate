using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// A click on a Timeline item as a person makes it (issue 11). The pointer moves onto the item, the window settles, and the
/// press lands where the item is then, once two settled frames agree on its place in the window. The Timeline can lay itself
/// out again after a frame (its height follows its plan), so on a slow machine a click aimed at a place taken earlier landed
/// on a neighbouring mark. The place is one where the Timeline itself resolves a click to this id and this kind: two
/// targets can share an id, as a recorded turn and a colliding pending proposal do.
/// </summary>
internal static class TimelineClick
{
    internal static void On(Window window, TimelineCanvas timeline, string id, ReplaySelectionKind kind, Action settle)
    {
        Point? last = null;
        for (var attempt = 0; attempt < 30; attempt++)
        {
            settle();
            var onWindow = Place(timeline, id, kind) is { } inside ? timeline.TranslatePoint(inside, window) : null;
            if (onWindow is { } here) window.MouseMove(here, RawInputModifiers.None);
            if (onWindow is not null && onWindow == last)
            {
                window.MouseDown(last.Value, MouseButton.Left, RawInputModifiers.None);
                window.MouseUp(last.Value, MouseButton.Left, RawInputModifiers.None);
                settle();
                return;
            }
            last = onWindow;
        }
        Assert.Fail("No settled place selects " + id + " as " + kind + ": " + (last is null ? "it has none." : "it kept moving."));
    }

    /// <summary>The first place in the item's own hit area, centre first, where a click selects this id as this kind.</summary>
    private static Point? Place(TimelineCanvas timeline, string id, ReplaySelectionKind kind)
    {
        if (timeline.BoundsOf(id) is not { } area) return null;
        foreach (var y in new[] { 0.5, 0.3, 0.7, 0.15, 0.85 })
            foreach (var x in new[] { 0.5, 0.3, 0.7, 0.15, 0.85, 0.05, 0.95 })
            {
                var point = new Point(area.X + area.Width * x, area.Y + area.Height * y);
                if (timeline.SelectionAt(point) == (id, kind)) return point;
            }
        return null;
    }
}
