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
        // A disc of the ground colour keeps the pulse apart from an arrow drawn in the same hue.
        Name = "SharedMemoryRouteGlow", Width = 8, Height = 8, CornerRadius = new CornerRadius(4),
        Background = Night.Text, BorderBrush = Night.Ground, BorderThickness = new Thickness(1.5),
        Opacity = 0, IsVisible = false, IsHitTestVisible = false
    };
    private CancellationTokenSource? _memoryRouteMotion;
    // A ring around the Relate mark that pings once when a write pulse arrives. Decorative: the line beside says what.
    private readonly Border _relatePing = new()
    {
        Name = "RelateWritePing", Width = 26, Height = 26, CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(1.5),
        BorderBrush = Night.Text, Opacity = 0, IsVisible = false, IsHitTestVisible = false,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };
    private Border? _memoryHeader;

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
        Canvas.SetTop(_memoryRouteGlow, 10);
        arrow.Children.Add(_memoryRouteGlow);
        var caption = Label("Shared memory", 9, Night.Secondary);
        caption.Name = "SharedMemoryCaption";
        var relate = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Label("Relate", 11), caption } };
        var relateMark = new Grid
        {
            Width = 26, Height = 26, VerticalAlignment = VerticalAlignment.Center,
            Children = { new Image { Source = _relateMark, Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center }, _relatePing }
        };
        var route = new StackPanel
        {
            Name = "SharedMemoryRoute", Orientation = Orientation.Horizontal, Spacing = 5,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                constellation,
                new Image { Source = _appMark, Width = 15, Height = 15, VerticalAlignment = VerticalAlignment.Center },
                Label("Mind host", 11), arrow, relateMark, relate, _writeLine
            }
        };
        AutomationProperties.SetName(route, RouteExplanation);
        var strip = _memoryHeader = Surface(route, Night.Ground, new Thickness(1));
        strip.Name = "SharedMemoryHeader";
        AttachWriteListTriggers(strip);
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

    private Task AnimateMemoryRouteAsync() => RunRouteAsync(Night.Text, SurfaceTransition.Duration, ping: false);

    /// <summary>One pulse along the arrow into the Relate mark, in the tone of whoever caused the write, then one ping
    /// on the mark. A newer pulse replaces a running one.</summary>
    private Task PulseWriteAsync(IBrush tone) => RunRouteAsync(tone, TimeSpan.Zero, ping: true);

    private async Task RunRouteAsync(IBrush tone, TimeSpan delay, bool ping)
    {
        _memoryRouteMotion?.Cancel();
        using var motion = new CancellationTokenSource();
        _memoryRouteMotion = motion;
        _memoryRouteGlow.Background = tone;
        _memoryRouteGlow.IsVisible = true;
        _relatePing.BorderBrush = tone;
        _relatePing.IsVisible = ping;
        var route = new Animation
        {
            Delay = delay,
            Duration = TimeSpan.FromMilliseconds(ping ? 700 : 550),
            Children =
            {
                RouteFrame(0, -2.5, 0), RouteFrame(.2, 3.5, .9), RouteFrame(.76, 21.5, .9), RouteFrame(1, 27.5, 0)
            }
        };
        var ring = new Animation
        {
            Delay = delay + TimeSpan.FromMilliseconds(520),
            Duration = TimeSpan.FromMilliseconds(480),
            Children = { PingFrame(0, 0), PingFrame(.25, .9), PingFrame(1, 0) }
        };
        try { await Task.WhenAll(route.RunAsync(_memoryRouteGlow, motion.Token), ping ? ring.RunAsync(_relatePing, motion.Token) : Task.CompletedTask); }
        catch (OperationCanceledException) when (motion.IsCancellationRequested) { }
        finally
        {
            // A newer pulse owns the marks once it started; this one only clears what it still owns.
            if (ReferenceEquals(_memoryRouteMotion, motion))
            {
                _memoryRouteMotion = null;
                _memoryRouteGlow.IsVisible = false;
                _relatePing.IsVisible = false;
            }
        }

        static KeyFrame RouteFrame(double cue, double left, double opacity) => new()
        {
            Cue = new Cue(cue),
            Setters = { new Setter(Canvas.LeftProperty, left), new Setter(OpacityProperty, opacity) }
        };
        static KeyFrame PingFrame(double cue, double opacity) => new() { Cue = new Cue(cue), Setters = { new Setter(OpacityProperty, opacity) } };
    }

    private void StopMemoryRoute()
    {
        _memoryRouteGlow.IsVisible = false;
        _relatePing.IsVisible = false;
        _memoryRouteMotion?.Cancel();
        _memoryRouteMotion = null;
    }
}
