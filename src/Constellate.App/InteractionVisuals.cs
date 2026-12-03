using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Media;

namespace Constellate.App;

internal static class InteractionVisuals
{
    private static readonly Pen Focus = new(Night.Text, 2);
    private static readonly Pen Hover = new(Night.Strong, 1);

    internal static void Outline(DrawingContext context, Rect bounds, bool selected) =>
        context.DrawRectangle(null, selected ? Focus : Hover, bounds, 6, 6);

    internal static DoubleTransition EaseIn(AvaloniaProperty property, TimeSpan? duration = null) => new()
    {
        Property = property,
        Duration = duration ?? TimeSpan.FromMilliseconds(180),
        Easing = new CubicEaseOut()
    };
}
