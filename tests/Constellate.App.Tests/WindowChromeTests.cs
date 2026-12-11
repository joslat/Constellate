using System.Globalization;
using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Constellate.App.Tests;

// Controlled headless engineering checks. Native Win32 move/resize/caption acceptance is separate.
public sealed class WindowChromeTests
{
    [AvaloniaTheory]
    [InlineData(WindowState.Normal)]
    [InlineData(WindowState.Maximized)]
    public void StandardCaptionCannotEnterUnrecoverableFullscreen(WindowState state)
    {
        var window = App.CreateWindow(new ReplayController(ReplayTests.Story()));
        window.Show();
        try
        {
            window.WindowState = state;
            var decorations = InstallRealManagedDecorations(window);
            var overlay = Assert.IsAssignableFrom<Control>(decorations.Content!.Overlay);
            var fullscreen = Assert.Single(overlay.GetVisualDescendants().OfType<Button>(),
                control => control.Name == "PART_FullScreenButton");
            Assert.False(fullscreen.IsEffectivelyVisible);
            foreach (var name in new[] { "PART_MinimizeButton", "PART_MaximizeButton", "PART_CloseButton" })
            {
                var button = Assert.Single(overlay.GetVisualDescendants().OfType<Button>(),
                    control => control.Name == name);
                Assert.True(button.IsEffectivelyVisible);
                Assert.True(button.IsEnabled);
                AssertScopeFits(window);
            }
        }
        finally { window.Close(); Settle(); }
    }

    [AvaloniaFact]
    public void EscapeRestoresFullscreenWindowWithoutChangingTheStoryOrDraft()
    {
        var controller = new ReplayController(ReplayTests.Story());
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            var input = Named<TextBox>(window, "ComposerInput");
            input.Text = "Unsent draft remains unchanged";
            var sequence = controller.Scene.Seq;
            var events = controller.Document.Events.Count;
            window.WindowState = WindowState.FullScreen;
            Settle();
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
            Settle();
            Assert.Equal(WindowState.Normal, window.WindowState);
            Assert.Equal(sequence, controller.Scene.Seq);
            Assert.Equal(events, controller.Document.Events.Count);
            Assert.Equal("Unsent draft remains unchanged", input.Text);
        }
        finally { window.Close(); Settle(); }
    }

    [AvaloniaTheory]
    [InlineData(1100d, false)]
    [InlineData(1100d, true)]
    [InlineData(1440d, false)]
    [InlineData(1440d, true)]
    public void IntegratedScopeBackgroundAndBreadcrumbAreNativeDragRegions(double width, bool overBreadcrumb)
    {
        var window = App.CreateWindow(new ReplayController(ReplayTests.Story()));
        window.Width = width;
        window.Show();
        try
        {
            InstallRealManagedDecorations(window);
            var scope = ScopeSurface(window);
            Assert.Equal(40, scope.Bounds.Height);
            Assert.True(window.ExtendClientAreaToDecorationsHint);
            Assert.Equal(WindowDecorations.Full, window.WindowDecorations);
            Assert.False(string.IsNullOrWhiteSpace(window.Title));

            var breadcrumb = Named<TextBlock>(window, "ScopeBreadcrumb");
            Assert.False(string.IsNullOrWhiteSpace(breadcrumb.Text));
            var role = overBreadcrumb ? RoleAt(window, breadcrumb, Center(breadcrumb)) : RoleAt(window, scope, new Point(80, 35));
            Assert.Equal(WindowDecorationsElementRole.TitleBar, role);
        }
        finally { window.Close(); Settle(); }
    }

    [AvaloniaTheory]
    [InlineData(1100d)]
    [InlineData(1440d)]
    public void IntegratedScopeSuppressesOnlyFrameworkTitleAndRetainsAccessibleCaptionControls(double width)
    {
        // Windows' window rules on every system (issue 4): this test checks the window buttons Constellate draws itself, at the
        // right of the title bar, as on Windows and Linux; a Mac keeps its own buttons at the left.
        using var windows = WindowPlatform.UseForTests(WindowPlatform.For(Constellate.Shared.SystemKind.Windows));
        var window = App.CreateWindow(new ReplayController(ReplayTests.Story()));
        window.Width = width;
        window.Show();
        try
        {
            var title = window.Title;
            var decorations = InstallRealManagedDecorations(window);
            Assert.NotNull(window.WindowDecorationsTheme);
            Assert.Same(window.WindowDecorationsTheme, decorations.Theme);
            AssertScopeFits(window);
            var overlay = Assert.IsAssignableFrom<Control>(decorations.Content!.Overlay);
            var titlePanel = Assert.Single(overlay.GetVisualDescendants().OfType<Panel>(), control => control.Name == "PART_TitleTextPanel");
            Assert.False(titlePanel.IsVisible);
            Assert.Equal(title, window.Title);
            Assert.Contains("Constellate", window.Title, StringComparison.Ordinal);
            Assert.True(decorations.HasTitleBar);
            Assert.Equal(40, decorations.TitleBarHeight);
            Assert.True(window.CanResize);
            Assert.Equal(WindowDecorationsElementRole.ResizeW, RoleAt(window, ScopeSurface(window), new Point(5, 20)));
            foreach (var (name, label, role) in new[]
            {
                ("PART_MinimizeButton", "Minimize", WindowDecorationsElementRole.MinimizeButton),
                ("PART_MaximizeButton", "Maximize", WindowDecorationsElementRole.MaximizeButton),
                ("PART_CloseButton", "Close", WindowDecorationsElementRole.CloseButton)
            })
            {
                var button = Assert.Single(overlay.GetVisualDescendants().OfType<Button>(), control => control.Name == name);
                Assert.True(button.IsEffectivelyVisible);
                Assert.True(button.IsEnabled);
                Assert.Equal(label, AutomationProperties.GetName(button));
                Assert.Equal(role, RoleAt(window, button, Center(button)));
            }
            var mode = Assert.Single(Assert.IsType<Grid>(ScopeSurface(window).Child).Children.OfType<TextBlock>(), text => Grid.GetColumn(text) == 3);
            var caption = overlay.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible).ToArray();
            var modeRight = mode.TranslatePoint(new Point(mode.Bounds.Width, 0), overlay)!.Value.X;
            Assert.All(caption, button => Assert.True(modeRight <= button.TranslatePoint(default, overlay)!.Value.X,
                $"Scope status right={modeRight}; overlay={overlay.Bounds}; captions: {string.Join("; ", caption.Select(value => $"{value.Name} role={WindowDecorationProperties.GetElementRole(value)} bounds={value.Bounds} origin={value.TranslatePoint(default, overlay)}"))}"));
        }
        finally { window.Close(); Settle(); }
    }

    [AvaloniaTheory]
    [InlineData(1100d)]
    [InlineData(1440d)]
    public async Task AllowanceChipReceivesClientInputAndTogglesWithoutChangingLedgerOrCoding(double width)
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var reads = 0;
        LiveWorkspaceTests.ControlledCoding? coding = null;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options,
            action => Dispatcher.UIThread.Post(action), inputs => coding = new LiveWorkspaceTests.ControlledCoding(inputs),
            TestContext.Current.CancellationToken,
            accountAllowanceReader: (_, _, _) => { reads++; throw new InvalidOperationException("No account probe expected."); });
        var codingOwner = Assert.IsType<LiveWorkspaceTests.ControlledCoding>(coding);
        var window = App.CreateLiveWindow(owner);
        window.Width = width;
        window.Show();
        try
        {
            InstallRealManagedDecorations(window);
            var chip = Named<Button>(window, "AllowanceChip");
            AssertScopeFits(window);
            Assert.True(chip.IsEffectivelyVisible);
            Assert.Equal(WindowDecorationsElementRole.User, RoleAt(window, chip, Center(chip)));
            var before = owner.Controller.Document.Events.Count;
            var beforeStatus = owner.Status;
            var beforeCodingCalls = codingOwner.Calls.ToArray();
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Control>(), control => control.Name == "AllowanceDetails");
            Click(window, chip);
            Assert.True(Named<StackPanel>(window, "AllowanceDetails").IsVisible);
            Click(window, chip);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Control>(), control => control.Name == "AllowanceDetails");
            Assert.Equal(before, owner.Controller.Document.Events.Count);
            Assert.Equal(0, reads);
            Assert.Equal(beforeStatus, owner.Status);
            Assert.Equal(beforeCodingCalls, codingOwner.Calls);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    private static void AssertScopeFits(MainWindow window)
    {
        var surface = ScopeSurface(window);
        var scope = Assert.IsType<Grid>(surface.Child);
        var breadcrumb = Named<TextBlock>(window, "ScopeBreadcrumb");
        var memory = Named<Border>(window, "SharedMemoryHeader");
        var harness = Assert.Single(scope.Children, control => Grid.GetColumn(control) == 2);
        var mode = Assert.Single(scope.Children.OfType<TextBlock>(), control => Grid.GetColumn(control) == 3);
        var breadcrumbLeft = breadcrumb.TranslatePoint(default, surface)!.Value.X;
        var memoryLeft = memory.TranslatePoint(default, surface)!.Value.X;
        var harnessLeft = harness.TranslatePoint(default, surface)!.Value.X;
        var modeLeft = mode.TranslatePoint(default, surface)!.Value.X;
        Assert.True(breadcrumb.Bounds.Width > 0);
        Assert.True(breadcrumbLeft >= 0 && breadcrumbLeft + breadcrumb.Bounds.Width <= memoryLeft);
        Assert.True(memoryLeft + memory.Bounds.Width <= harnessLeft);
        Assert.True(harnessLeft + harness.Bounds.Width <= modeLeft);
        Assert.True(modeLeft + mode.Bounds.Width <= surface.Bounds.Width);
        // The breadcrumb trims, so its whole text is measured apart. The mode label does not trim: its own layout is what is
        // drawn, with the fallback font it chose for ◷ (on macOS a separately formatted text with a culture can fall back to
        // another font, of another width, than the label draws with).
        var glyphs = new FormattedText(breadcrumb.Text ?? "", CultureInfo.CurrentCulture, breadcrumb.FlowDirection,
            new Typeface(breadcrumb.FontFamily, breadcrumb.FontStyle, breadcrumb.FontWeight, breadcrumb.FontStretch), breadcrumb.FontSize,
            breadcrumb.Foreground ?? Brushes.White);
        Assert.True(glyphs.Width <= breadcrumb.Bounds.Width + 1, $"The current {breadcrumb.Text} label must fit its scope slot at width {window.Width}.");
        Assert.Equal(TextTrimming.None, mode.TextTrimming);
        Assert.All(mode.TextLayout.TextLines, line => Assert.False(line.HasCollapsed || line.HasOverflowed));
        Assert.True(mode.TextLayout.WidthIncludingTrailingWhitespace <= mode.Bounds.Width + 1,
            $"The current {mode.Text} label must fit its scope slot at width {window.Width}.");
    }

    private static Border ScopeSurface(MainWindow window) => Assert.Single(Assert.IsType<Grid>(window.Content).Children.OfType<Border>(), border => Grid.GetRow(border) == 0);
    private static T Named<T>(MainWindow window, string name) where T : Control => Assert.Single(window.GetLogicalDescendants().OfType<T>(), control => control.Name == name);
    private static Point Center(Control control) => new(control.Bounds.Width / 2, control.Bounds.Height / 2);
    private static void Click(MainWindow window, Control control)
    {
        var point = control.TranslatePoint(Center(control), window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Settle();
    }

    // Avalonia.Headless 12.1.6 never requests managed decorations. Exercise the real framework
    // composition path and hit tester using its internal seams, without a fake template or Win32 claims.
    private static WindowDrawnDecorations InstallRealManagedDecorations(MainWindow window)
    {
        var host = typeof(TopLevel).GetProperty("TopLevelHost", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
        var partsType = typeof(WindowDrawnDecorations).Assembly.GetType("Avalonia.Controls.Chrome.DrawnWindowDecorationParts", throwOnError: true)!;
        var parts = Enum.Parse(partsType, "TitleBar, Border, Shadow, ResizeGrips");
        host.GetType().GetMethod("UpdateDrawnDecorations", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(host, [parts, window.WindowState, window.WindowDecorationsTheme]);
        Settle();
        var decorations = (WindowDrawnDecorations)host.GetType().GetProperty("Decorations", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(host)!;
        typeof(WindowDrawnDecorations).GetProperty("TitleBarHeightOverride", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(decorations, window.ExtendClientAreaTitleBarHeightHint);
        Settle();
        Assert.NotNull(decorations.Content);
        return decorations;
    }

    private static WindowDecorationsElementRole? RoleAt(MainWindow window, Control control, Point point)
    {
        var source = (IInputRoot)typeof(TopLevel).GetProperty("InputRoot", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
        var root = (Visual)source.GetType().GetProperty("RootVisual", BindingFlags.Instance | BindingFlags.Public)!.GetValue(source)!;
        var rootPoint = control.TranslatePoint(point, root)!.Value;
        return (WindowDecorationsElementRole?)typeof(IInputRoot).GetMethod("HitTestChromeElement", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(source, [rootPoint]);
    }

    private static void Settle()
    {
        for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    }
}
