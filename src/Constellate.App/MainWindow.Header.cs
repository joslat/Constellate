using Avalonia;
using Avalonia.Animation;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Constellate.Contracts;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private static Bitmap? _relateMark;
    private static readonly Geometry HarnessRoutes = Geometry.Parse("M 9 17 L 14 23 L 66 23 L 76 14 L 86 14 M 34 17 L 39 23 M 59 17 L 64 23 M 81 10 L 86 14 L 81 18");
    private static readonly Geometry HeaderArrow = Geometry.Parse("M 1 14 L 32 14 M 27 10 L 32 14 L 27 18");
    private readonly Border _memoryRouteGlow = new()
    {
        Name = "SharedMemoryRouteGlow", Width = 5, Height = 5, CornerRadius = new CornerRadius(3),
        Background = Night.Text, Opacity = 0, IsVisible = false, IsHitTestVisible = false
    };
    private CancellationTokenSource? _memoryRouteMotion;

    private Border CreateMemoryHeader()
    {
        _relateMark ??= LoadArtwork("RelateMark.png");
        var constellation = new Canvas { Width = 88, Height = 26, VerticalAlignment = VerticalAlignment.Center };
        constellation.Children.Add(RouteStroke(HarnessRoutes));
        var harnessMarks = new[]
        {
            // The same harness-to-colour table as the canvases and the allowance chip.
            HarnessMark("CX", "Codex", HarnessPresentation.Brush(HarnessId.Codex)),
            HarnessMark("CC", "Claude Code", HarnessPresentation.Brush(HarnessId.ClaudeCode)),
            HarnessMark("CP", "GitHub Copilot", HarnessPresentation.Brush(HarnessId.Copilot))
        };
        for (var index = 0; index < harnessMarks.Length; index++)
        {
            Canvas.SetLeft(harnessMarks[index], index * 25);
            constellation.Children.Add(harnessMarks[index]);
        }

        var arrow = new Canvas { Width = 34, Height = 26, VerticalAlignment = VerticalAlignment.Center };
        arrow.Children.Add(RouteStroke(HeaderArrow));
        Canvas.SetTop(_memoryRouteGlow, 11.5);
        arrow.Children.Add(_memoryRouteGlow);
        var caption = Label("Shared memory", 9, Night.Secondary);
        caption.Name = "SharedMemoryCaption";
        var relate = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Label("Relate", 11), caption } };
        var route = new StackPanel
        {
            Name = "SharedMemoryRoute", Orientation = Orientation.Horizontal, Spacing = 5,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                constellation,
                new Image { Source = _appMark, Width = 15, Height = 15, VerticalAlignment = VerticalAlignment.Center },
                Label("Mind host", 11), arrow,
                new Image { Source = _relateMark, Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center },
                relate
            }
        };
        const string explanation = "The Constellate mind host connects Codex, Claude Code and GitHub Copilot to shared memory in Relate.";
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
        label.VerticalAlignment = VerticalAlignment.Center;
        label.FontFamily = Night.Mono;
        var mark = new Border
        {
            Width = 20, Height = 18, CornerRadius = new CornerRadius(6), Background = Night.Ground,
            BorderBrush = tone, BorderThickness = new Thickness(1), Child = label
        };
        ToolTip.SetTip(mark, name);
        return mark;
    }

    private static ShapePath RouteStroke(Geometry path) => new()
    {
        Data = path, Stroke = Night.Copilot, StrokeThickness = 1, IsHitTestVisible = false
    };

    private async Task AnimateMemoryRouteAsync()
    {
        using var motion = new CancellationTokenSource();
        _memoryRouteMotion = motion;
        _memoryRouteGlow.IsVisible = true;
        var animation = new Animation
        {
            Delay = SurfaceTransition.Duration,
            Duration = TimeSpan.FromMilliseconds(550),
            Children =
            {
                RouteFrame(0, -1, 0), RouteFrame(.2, 5, .9), RouteFrame(.76, 23, .9), RouteFrame(1, 29, 0)
            }
        };
        try { await animation.RunAsync(_memoryRouteGlow, motion.Token); }
        catch (OperationCanceledException) when (motion.IsCancellationRequested) { }
        finally
        {
            _memoryRouteMotion = null;
            _memoryRouteGlow.IsVisible = false;
        }

        static KeyFrame RouteFrame(double cue, double left, double opacity) => new()
        {
            Cue = new Cue(cue),
            Setters = { new Setter(Canvas.LeftProperty, left), new Setter(OpacityProperty, opacity) }
        };
    }

    private void StopMemoryRoute()
    {
        _memoryRouteGlow.IsVisible = false;
        _memoryRouteMotion?.Cancel();
    }
}
