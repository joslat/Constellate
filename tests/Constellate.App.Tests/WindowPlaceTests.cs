using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The window remembers its place (7 December 2026; the owner: "we also remember the size of the window and where it was located
/// so next time we reopen it it opens on the previous location ... we should do this for mac too"). The place is saved in the
/// app's settings file under "window" and restored when at least half of it is still on a screen's working area, moved inside
/// it; otherwise the window opens centred on the primary screen at its default size. Positions are pixels and sizes
/// device-independent, with the screen's scaling saved, so a change of scaling neither grows nor shrinks the window. Every test
/// here uses a temporary file or memory only, and the screens are given, not read from this machine.
/// </summary>
public sealed class WindowPlaceTests
{
    private static readonly Size Standard = new(1440, 900);
    private static readonly Size Minimum = new(1100, 760);
    // A 1920 by 1080 screen at 100 % with a 40-pixel taskbar, and a 2560 by 1440 screen at 150 % to its right.
    private static readonly ScreenArea Left = new(new PixelRect(0, 0, 1920, 1080), new PixelRect(0, 0, 1920, 1040), 1, true);
    private static readonly ScreenArea Right = new(new PixelRect(1920, 0, 2560, 1440), new PixelRect(1920, 0, 2560, 1400), 1.5, false);

    /// <summary>
    /// A form opens at the size it asks for wherever that fits, and smaller, never larger, on a screen whose working area is
    /// smaller (8 December, finding 7: the Start a session form asks for 540 by 700). The size is in device-independent pixels
    /// at the screen's scaling, with room for the form's frame on each side.
    /// </summary>
    [Fact]
    public void AFormKeepsItsSizeWhereItFitsAndIsMadeSmallerOnlyOnASmallerScreen()
    {
        var form = new Size(540, 700);
        // The fresh-install screen: 5120 by 1440 at 100 %, and the 2560 by 1440 screen at 175 % beside it.
        Assert.Equal(form, WindowPlace.DialogSize(form, new(new PixelRect(0, 0, 5120, 1440), new PixelRect(0, 0, 5120, 1392), 1, true)));
        Assert.Equal(form, WindowPlace.DialogSize(form, Left));
        Assert.Equal(form, WindowPlace.DialogSize(form, Right));
        var wide = new ScreenArea(new PixelRect(5120, 0, 2560, 1440), new PixelRect(5120, 0, 2560, 1392), 1.75, false);
        Assert.Equal(form, WindowPlace.DialogSize(form, wide));
        // A 1366 by 768 laptop at 100 % and a 1920 by 1080 one at 150 %: the form is shorter, as wide as it asks.
        Assert.Equal(new Size(540, 728 - 2 * WindowPlace.DialogMargin),
            WindowPlace.DialogSize(form, new(new PixelRect(0, 0, 1366, 768), new PixelRect(0, 0, 1366, 728), 1, true)));
        Assert.Equal(new Size(540, 1032 / 1.5 - 2 * WindowPlace.DialogMargin),
            WindowPlace.DialogSize(form, new(new PixelRect(0, 0, 1920, 1080), new PixelRect(0, 0, 1920, 1032), 1.5, true)));
        // No screen, or a size left to the content: the form as it asks.
        Assert.Equal(form, WindowPlace.DialogSize(form, null));
        var content = new Size(double.NaN, double.NaN);
        Assert.True(double.IsNaN(WindowPlace.DialogSize(content, Left).Width));
        // A tiny working area still leaves a usable form.
        Assert.Equal(new Size(200, 200), WindowPlace.DialogSize(form, new(new PixelRect(0, 0, 240, 240), new PixelRect(0, 0, 240, 240), 1, true)));
    }

    [Fact]
    public void ThePlaceIsSavedInTheSettingsFileAndReadBackAndDefaultsKeepIt()
    {
        var folder = Directory.CreateTempSubdirectory("constellate-place-").FullName;
        try
        {
            var path = Path.Combine(folder, "settings.json");
            var settings = new AppSettings(path, _ => null);
            Assert.False(settings.RemembersWindow);
            Assert.Null(settings.Place);
            var place = new WindowPlace(2100, 120, 1500, 880, 1.5, Maximized: true)
            {
                Screen = Right.Bounds, PanelOpen = false, PanelWidth = 420, Tab = InspectorTab.Conversation
            };
            settings.Set(SettingsCatalog.StartDetail, "full");
            settings.SetPlace(place);
            using (var saved = JsonDocument.Parse(File.ReadAllText(path)))
            {
                Assert.Equal(new[] { "display.detail", "window" }, saved.RootElement.EnumerateObject().Select(property => property.Name));
                var window = saved.RootElement.GetProperty("window");
                Assert.Equal((2100, 120, 1500d, 880d, 1.5, "maximized"), (window.GetProperty("x").GetInt32(), window.GetProperty("y").GetInt32(),
                    window.GetProperty("width").GetDouble(), window.GetProperty("height").GetDouble(), window.GetProperty("scaling").GetDouble(),
                    window.GetProperty("state").GetString()));
                Assert.Equal("conversation", window.GetProperty("panel").GetProperty("tab").GetString());
            }
            var again = new AppSettings(path, _ => null);
            Assert.Equal(place, again.Place);
            Assert.Equal("full", again.Value(SettingsCatalog.StartDetail));
            // Defaults forgets the choices, not the place.
            again.Reset();
            Assert.Equal(place, new AppSettings(path, _ => null).Place);
            Assert.Empty(new AppSettings(path, _ => null).Saved);
            // A place in another shape is ignored, and the choices beside it still read.
            File.WriteAllText(path, """{"display.detail":"full","window":{"x":"left","y":0,"width":-4,"height":900,"scaling":1}}""");
            var odd = new AppSettings(path, _ => null);
            Assert.Null(odd.Place);
            Assert.Equal("full", odd.Value(SettingsCatalog.StartDetail));
            // The desktop app's own settings are the ones that remember.
            Assert.True(AppSettings.OpenDefault().RemembersWindow);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void ASavedPlaceStillOnAScreenIsRestoredAndOneOffEveryScreenOpensCentredOnThePrimary()
    {
        // Round trip: where it was, as it was.
        var saved = new WindowPlace(200, 100, 1300, 820, 1, Maximized: false);
        Assert.Equal(new WindowPlacement(new PixelPoint(200, 100), 1300, 820, false, true),
            WindowPlace.Restore(saved, [Left, Right], Standard, Minimum));
        Assert.True(WindowPlace.Restore(saved with { Maximized = true }, [Left, Right], Standard, Minimum).Maximized);

        // The screen it was on is gone: nothing of it is on the screens there are now.
        var gone = new WindowPlace(5000, 200, 1300, 820, 1.5, Maximized: true);
        var centred = WindowPlace.Restore(gone, [Left], Standard, Minimum);
        Assert.Equal(new WindowPlacement(new PixelPoint((1920 - 1440) / 2, (1040 - 900) / 2), 1440, 900, false, false), centred);
        // Less than half on a screen counts as off it.
        var mostlyOff = new WindowPlace(1300, 100, 1300, 820, 1, Maximized: false);
        Assert.False(WindowPlace.Restore(mostlyOff, [Left], Standard, Minimum).Restored);
        // Nothing saved: centred on the primary, wherever it is listed.
        Assert.Equal(centred, WindowPlace.Restore(null, [Right, Left], Standard, Minimum));
    }

    [Fact]
    public void APlacePartlyOffItsScreenIsMovedInsideItsWorkingArea()
    {
        // Two thirds on the left screen, past its bottom edge into the taskbar: moved up and in, the size kept.
        var low = new WindowPlace(300, 600, 1200, 800, 1, Maximized: false);
        var placed = WindowPlace.Restore(low, [Left], Standard, Minimum);
        Assert.Equal(new WindowPlacement(new PixelPoint(300, 1040 - 800), 1200, 800, false, true), placed);
        // Larger than the working area: made to fit it, at its top left.
        var large = new WindowPlace(0, 0, 2400, 1400, 1, Maximized: false);
        Assert.Equal(new WindowPlacement(new PixelPoint(0, 0), 1920, 1040, false, true), WindowPlace.Restore(large, [Left], Standard, Minimum));
    }

    [Fact]
    public void AChangeOfScalingNeitherGrowsNorShrinksTheWindow()
    {
        // Saved on the 150 % screen at 1600 by 900 device-independent pixels: 2400 by 1350 pixels, which reach past its right edge.
        var onRight = new WindowPlace(2100, 20, 1600, 900, 1.5, Maximized: false);
        var placed = WindowPlace.Restore(onRight, [Left, Right], Standard, Minimum);
        Assert.Equal((1600d, 900d), (placed.Width, placed.Height));
        // Moved in by the pixels it is at 150 %, not at 100 %.
        Assert.Equal(new PixelPoint(1920 + 2560 - 2400, 20), placed.Position);
        // The same screen at 100 % now: the size in device-independent pixels is the same; the saved scaling found it on screen.
        var plain = Right with { Scaling = 1 };
        var after = WindowPlace.Restore(onRight, [Left, plain], Standard, Minimum);
        Assert.True(after.Restored);
        Assert.Equal((1600d, 900d), (after.Width, after.Height));
        // A window saved at 100 % opened on a screen now at 150 % keeps its size too, fitted only if it must be.
        var small = new WindowPlace(100, 100, 1200, 800, 1, Maximized: false);
        var scaled = WindowPlace.Restore(small, [Left with { Scaling = 1.25 }], Standard, Minimum);
        Assert.Equal((1200d, 800d), (scaled.Width, scaled.Height));
    }

    /// <summary>A headless window, even with the desktop app's own settings on a real file, neither reads nor writes the place.</summary>
    [AvaloniaFact]
    public void AHeadlessWindowNeitherReadsNorWritesThePlace()
    {
        var folder = Directory.CreateTempSubdirectory("constellate-place-").FullName;
        try
        {
            var path = Path.Combine(folder, "settings.json");
            var seeded = new AppSettings(path, _ => null);
            seeded.SetPlace(new WindowPlace(40, 30, 1200, 800, 1, Maximized: true) { PanelOpen = false, Tab = InspectorTab.Memory });
            var before = File.ReadAllText(path);
            var settings = new AppSettings(path, _ => null) { RemembersWindow = true };
            var controller = new ReplayController(ReplayTests.Story());
            var window = new MainWindow(controller, null, settings);
            window.Show();
            AppSettingsTests.Settle();
            // Not restored: the default size, state and panel.
            Assert.Equal((1440d, 900d, WindowState.Normal, InspectorTab.Inspector), (window.Width, window.Height, window.WindowState, controller.Tab));
            window.Width = 1200;
            window.Close();
            AppSettingsTests.Settle();
            Assert.Equal(before, File.ReadAllText(path));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    /// <summary>What the window applies and saves: the place, and the right-hand panel as you left it.</summary>
    [AvaloniaFact]
    public void TheWindowAppliesASavedPlaceAndItsPanelAndReportsThemBack()
    {
        var controller = new ReplayController(ReplayTests.Story());
        var window = new MainWindow(controller, null, new AppSettings(null, _ => null));
        try
        {
            window.ApplyWindowPlace(new WindowPlace(300, 200, 1300, 800, 1, Maximized: false) { PanelOpen = true, PanelWidth = 480, Tab = InspectorTab.Memory },
                [Left]);
            window.Show();
            AppSettingsTests.Settle();
            Assert.Equal((WindowStartupLocation.Manual, new PixelPoint(300, 200), 1300d, 800d),
                (window.WindowStartupLocation, window.Position, window.Width, window.Height));
            Assert.Equal(InspectorTab.Memory, controller.Tab);
            Assert.Equal(480, AppSettingsTests.Find<Border>(window, "InspectorRail").Width, 1);
            var reported = window.CurrentWindowPlace();
            Assert.Equal((true, 480d, InspectorTab.Memory), (reported.PanelOpen, reported.PanelWidth, reported.Tab));
            Assert.Equal((1300d, 800d, false), (reported.Width, reported.Height, reported.Maximized));

            // Folded by you, it reopens folded.
            AppSettingsTests.Click(AppSettingsTests.Find<Button>(window, "ToggleInspectorRail"));
            Assert.Equal(false, window.CurrentWindowPlace().PanelOpen);
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// The panel's own width, when you have not chosen one: 440 on a window at least 1800 wide, where the chat is read, and
    /// 360 on a smaller one, which cannot spare the 80 px (the build graph at 1440 by 900 lost legible labels at 440). A width
    /// you drag is yours: it is kept and saved; the default is not saved, so the next window chooses again by its own width.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(1900d, 1000d, 440d)]
    [InlineData(1440d, 900d, 360d)]
    public void ThePanelOpensWiderOnAWideWindowAndAsBeforeOnASmallOneUntilYouChooseAWidth(double width, double height, double expected)
    {
        var controller = new ReplayController(ReplayTests.Story());
        var window = new MainWindow(controller, null, new AppSettings(null, _ => null));
        try
        {
            window.ApplyWindowPlace(new WindowPlace(0, 0, width, height, 1, Maximized: false) { PanelOpen = true }, [Left]);
            window.Show();
            AppSettingsTests.Settle();
            Assert.Equal(width, window.Width, 1);
            Assert.Equal(expected, AppSettingsTests.Find<Border>(window, "InspectorRail").Width, 1);
            Assert.Null(window.CurrentWindowPlace().PanelWidth);

            typeof(MainWindow).GetMethod("ResizeInspector", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(window, [400d]);
            AppSettingsTests.Settle();
            Assert.Equal(400, AppSettingsTests.Find<Border>(window, "InspectorRail").Width, 1);
            Assert.Equal(400d, window.CurrentWindowPlace().PanelWidth);
        }
        finally { window.Close(); }
    }
}