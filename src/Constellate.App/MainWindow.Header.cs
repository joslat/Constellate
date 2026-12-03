using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private static Bitmap? _relateMark;
    private static readonly Geometry HeaderArrow = Geometry.Parse("M 0 6 L 30 6 M 24 1 L 30 6 L 24 11");

    private static Border CreateMemoryHeader()
    {
        _relateMark ??= LoadArtwork("RelateMark.png");
        var caption = Label("Shared memory", 9, Night.Secondary);
        caption.Name = "SharedMemoryCaption";
        var relate = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Label("Relate", 11), caption } };
        var route = new StackPanel
        {
            Name = "SharedMemoryRoute", Orientation = Orientation.Horizontal, Spacing = 5,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                HarnessMark("CX", "Codex", Night.Copilot), HarnessMark("CC", "Claude Code", Night.Amber),
                HarnessMark("CP", "GitHub Copilot", Night.Green), Arrow(),
                Label("Mind host", 11), Arrow(),
                new Image { Source = _relateMark, Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center },
                relate
            }
        };
        const string explanation = "The Constellate mind host connects coding harnesses to shared memory in Relate.";
        AutomationProperties.SetName(route, explanation);
        ToolTip.SetTip(route, explanation);
        var strip = Surface(route, Night.Ground, new Thickness(1));
        strip.Name = "SharedMemoryHeader";
        strip.Height = 32;
        strip.Padding = new Thickness(7,0);
        strip.CornerRadius = new CornerRadius(8);
        strip.VerticalAlignment = VerticalAlignment.Center;
        strip.ClipToBounds = true;
        return strip;
    }

    private static Border HarnessMark(string initials, string name, IBrush tone)
    {
        var label = Label(initials, 9, tone);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.FontFamily = Night.Mono;
        var mark = new Border
        {
            Width = 21, Height = 21, CornerRadius = new CornerRadius(11),
            BorderBrush = tone, BorderThickness = new Thickness(1), Child = label
        };
        ToolTip.SetTip(mark, name);
        return mark;
    }

    private static ShapePath Arrow() => new()
    {
        Data = HeaderArrow, Stroke = Night.Strong, StrokeThickness = 1.5,
        Width = 22, Height = 10, VerticalAlignment = VerticalAlignment.Center, Stretch = Stretch.Uniform
    };
}
