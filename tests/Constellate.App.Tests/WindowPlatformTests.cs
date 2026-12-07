using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Shared;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>docs/cross-platform/rules.md, rules 11 to 13, headless for each system's window rules.</summary>
public sealed class WindowPlatformTests
{
    [AvaloniaFact]
    public void OnMacTheTitleBarLeavesTheTrafficLightCornerFreeAndReservesNoCaptionButtons()
    {
        using var mac = WindowPlatform.UseForTests(WindowPlatform.For(SystemKind.MacOS));
        var window = App.CreateWindow(new ReplayController(ReplayTests.Story()));
        window.Show(); Settle();
        try
        {
            Assert.False(WindowPlatform.Current.DrawOwnWindowButtons);
            var scope = ScopeGrid(window);
            Assert.Equal(12 + WindowPlatform.TrafficLightsWidth, scope.Margin.Left);
            var mark = Assert.IsType<Image>(scope.Children.First(child => child is Image { Width: 30 }));
            Assert.True(Avalonia.VisualExtensions.TranslatePoint(mark, default, window)!.Value.X >= WindowPlatform.TrafficLightsWidth,
                "The app mark must not sit under the traffic lights.");
            Assert.Equal(0, ModeLabel(scope).Margin.Right);
        }
        finally { window.Close(); Settle(); }
    }

    [AvaloniaTheory]
    [InlineData("Windows")]
    [InlineData("Linux")]
    public void OnWindowsAndLinuxTheCaptionButtonsKeepTheirCorner(string system)
    {
        using var rules = WindowPlatform.UseForTests(WindowPlatform.For(Enum.Parse<SystemKind>(system)));
        var window = App.CreateWindow(new ReplayController(ReplayTests.Story()));
        window.Show(); Settle();
        try
        {
            Assert.True(WindowPlatform.Current.DrawOwnWindowButtons);
            var scope = ScopeGrid(window);
            Assert.Equal(12, scope.Margin.Left);
            Assert.Equal(WindowPlatform.CaptionButtonsWidth, ModeLabel(scope).Margin.Right);
            Assert.Equal(3 * 45 + 2 * 2 + 4, WindowPlatform.CaptionButtonsWidth);
        }
        finally { window.Close(); Settle(); }
    }

    [AvaloniaFact]
    public void ViewShortcutsUseCmdOnMacAndCtrlElsewhere()
    {
        foreach (var (kind, command, other) in new[]
        {
            (SystemKind.MacOS, RawInputModifiers.Meta, RawInputModifiers.Control),
            (SystemKind.Windows, RawInputModifiers.Control, RawInputModifiers.Meta)
        })
        {
            using var rules = WindowPlatform.UseForTests(WindowPlatform.For(kind));
            var controller = new ReplayController(ReplayTests.Story());
            var window = App.CreateWindow(controller);
            window.Show(); Settle();
            try
            {
                controller.SetView(ReplayView.Workspace); Settle();
                window.KeyPress(Key.D3, other, PhysicalKey.Digit3, "3"); Settle();
                Assert.Equal(ReplayView.Workspace, controller.View);
                window.KeyPress(Key.D3, command, PhysicalKey.Digit3, "3"); Settle();
                Assert.Equal(ReplayView.Timeline, controller.View);
                window.KeyPress(Key.D1, command, PhysicalKey.Digit1, "1"); Settle();
                Assert.Equal(ReplayView.Presence, controller.View);
            }
            finally { window.Close(); Settle(); }
        }
    }

    [Fact]
    public void ShortcutLabelsNameEachSystemsCommandKey()
    {
        Assert.Equal("Cmd+Shift+O", WindowPlatform.For(SystemKind.MacOS).Shortcut("Shift+O"));
        Assert.Equal("Ctrl+Shift+O", WindowPlatform.For(SystemKind.Windows).Shortcut("Shift+O"));
        Assert.Equal("Ctrl+Shift+O", WindowPlatform.For(SystemKind.Linux).Shortcut("Shift+O"));
        Assert.True(WindowPlatform.For(SystemKind.MacOS).UseNativeMenu);
        Assert.False(WindowPlatform.For(SystemKind.Windows).UseNativeMenu);
        Assert.False(WindowPlatform.For(SystemKind.Linux).UseNativeMenu);
    }

    [AvaloniaFact]
    public void TheMacMenuBarNamesConstellateNotTheFramework()
    {
        var menu = App.CreateApplicationMenu();
        var item = Assert.IsType<NativeMenuItem>(Assert.Single(menu.Items));
        Assert.Equal("About Constellate", item.Header);
        var about = App.CreateAboutWindow();
        var text = Assert.IsType<TextBlock>(about.Content).Text!;
        Assert.StartsWith("Constellate\nVersion ", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Avalonia", text, StringComparison.Ordinal);
    }

    private static Grid ScopeGrid(MainWindow window)
    {
        var surface = Assert.Single(Assert.IsType<Grid>(window.Content).Children.OfType<Border>(), border => Grid.GetRow(border) == 0);
        return Assert.IsType<Grid>(surface.Child);
    }

    private static TextBlock ModeLabel(Grid scope) => Assert.Single(scope.Children.OfType<TextBlock>(), text => Grid.GetColumn(text) == 3);

    private static void Settle()
    {
        for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    }
}
