using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;

namespace Constellate.App;

/// <summary>One screen as the restore sees it: its bounds and working area in pixels, the units of a window's position, and its
/// scaling. The working area leaves out the Windows taskbar, and the macOS menu bar and Dock.</summary>
internal readonly record struct ScreenArea(PixelRect Bounds, PixelRect WorkingArea, double Scaling, bool Primary);

/// <summary>Where a window opens: its position in pixels, its size in device-independent pixels, and whether it is maximized.</summary>
internal readonly record struct WindowPlacement(PixelPoint Position, double Width, double Height, bool Maximized, bool Restored);

/// <summary>
/// Where the window was when it closed (7 December 2026; the owner: "we also remember the size of the window and where it was
/// located so next time we reopen it it opens on the previous location"): its position in pixels, as Avalonia gives a window's
/// position on every system; its size in device-independent pixels; the scaling and bounds of the screen it was on, so that a
/// move between a 100 % and a 150 % screen neither grows nor shrinks it; maximized or not (macOS full screen counts as
/// maximized); and the right-hand panel: folded or open as you left it, its width and its tab. Kept in the app's settings file.
/// </summary>
internal sealed record WindowPlace(int X, int Y, double Width, double Height, double Scaling, bool Maximized)
{
    internal const string Key = "window";

    /// <summary>The bounds of the screen the window was on, in pixels.</summary>
    internal PixelRect? Screen { get; init; }
    /// <summary>The right-hand panel as you left it: open or folded by your own choice; null when you never chose.</summary>
    internal bool? PanelOpen { get; init; }
    internal double? PanelWidth { get; init; }
    internal InspectorTab? Tab { get; init; }

    /// <summary>The share of the saved rectangle that must lie on one screen's working area for the window to open there.</summary>
    internal const double OnScreen = 0.5;

    /// <summary>
    /// Where the window opens: at its saved place when at least half of it is on one of the current screens' working areas,
    /// moved and, if need be, made smaller to fit inside that working area; otherwise centred on the primary screen at the
    /// default size. The saved size is kept in device-independent pixels on whatever scaling the screen has now.
    /// </summary>
    internal static WindowPlacement Restore(WindowPlace? saved, IReadOnlyList<ScreenArea> screens, Size standard, Size minimum)
    {
        if (screens.Count == 0) return new(default, standard.Width, standard.Height, false, false);
        if (saved is not null && saved.Width > 0 && saved.Height > 0 && saved.Scaling > 0)
        {
            var rect = new PixelRect(saved.X, saved.Y, Pixels(saved.Width, saved.Scaling), Pixels(saved.Height, saved.Scaling));
            var area = (double)rect.Width * rect.Height;
            var best = screens.MaxBy(screen => Overlap(rect, screen.WorkingArea));
            if (area > 0 && Overlap(rect, best.WorkingArea) >= OnScreen * area)
            {
                var (width, height, at) = Fit(best, saved.Width, saved.Height, minimum, new PixelPoint(saved.X, saved.Y));
                return new(at, width, height, saved.Maximized, true);
            }
        }
        var primary = screens.FirstOrDefault(screen => screen.Primary);
        if (!screens.Contains(primary)) primary = screens[0];
        var working = primary.WorkingArea;
        var (w, h, _) = Fit(primary, standard.Width, standard.Height, minimum, default);
        var centre = new PixelPoint(working.X + (working.Width - Pixels(Math.Max(w, minimum.Width), primary.Scaling)) / 2,
            working.Y + (working.Height - Pixels(Math.Max(h, minimum.Height), primary.Scaling)) / 2);
        return new(new PixelPoint(Math.Max(working.X, centre.X), Math.Max(working.Y, centre.Y)), w, h, false, false);
    }

    /// <summary>The size made no larger than the working area at this screen's scaling, and the position moved inside it.</summary>
    private static (double Width, double Height, PixelPoint At) Fit(ScreenArea screen, double width, double height, Size minimum, PixelPoint at)
    {
        var working = screen.WorkingArea;
        width = Math.Max(Math.Min(width, working.Width / screen.Scaling), Math.Min(minimum.Width, working.Width / screen.Scaling));
        height = Math.Max(Math.Min(height, working.Height / screen.Scaling), Math.Min(minimum.Height, working.Height / screen.Scaling));
        var pixelWidth = Pixels(Math.Max(width, minimum.Width), screen.Scaling);
        var pixelHeight = Pixels(Math.Max(height, minimum.Height), screen.Scaling);
        var x = Math.Max(working.X, Math.Min(at.X, working.Right - pixelWidth));
        var y = Math.Max(working.Y, Math.Min(at.Y, working.Bottom - pixelHeight));
        return (width, height, new PixelPoint(x, y));
    }

    /// <summary>The room a form leaves on each side of its owner's screen, in device-independent pixels; its frame fits in it.</summary>
    internal const double DialogMargin = 40;

    /// <summary>
    /// The size a form opens at (8 December): the size it asks for, made no larger than the working area of the screen it opens
    /// on, less <see cref="DialogMargin"/> on each side, in device-independent pixels at that screen's scaling. It never grows.
    /// Without a screen, or for a size left to the content, the size it asks for.
    /// </summary>
    internal static Size DialogSize(Size wanted, ScreenArea? screen)
    {
        if (screen is not { Scaling: > 0 } on || double.IsNaN(wanted.Width) || double.IsNaN(wanted.Height)) return wanted;
        var width = on.WorkingArea.Width / on.Scaling - 2 * DialogMargin;
        var height = on.WorkingArea.Height / on.Scaling - 2 * DialogMargin;
        return new(Math.Max(Math.Min(wanted.Width, width), Math.Min(wanted.Width, 200)),
            Math.Max(Math.Min(wanted.Height, height), Math.Min(wanted.Height, 200)));
    }

    private static int Pixels(double dips, double scaling) => (int)Math.Round(dips * scaling);

    private static double Overlap(PixelRect a, PixelRect b)
    {
        var width = Math.Min(a.Right, b.Right) - Math.Max(a.X, b.X);
        var height = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Y, b.Y);
        return width <= 0 || height <= 0 ? 0 : (double)width * height;
    }

    internal JsonObject ToJson()
    {
        var json = new JsonObject
        {
            ["x"] = X, ["y"] = Y, ["width"] = Width, ["height"] = Height, ["scaling"] = Scaling,
            ["state"] = Maximized ? "maximized" : "normal"
        };
        if (Screen is { } screen)
            json["screen"] = new JsonObject { ["x"] = screen.X, ["y"] = screen.Y, ["width"] = screen.Width, ["height"] = screen.Height };
        var panel = new JsonObject();
        if (PanelOpen is { } open) panel["open"] = open;
        if (PanelWidth is { } panelWidth) panel["width"] = panelWidth;
        if (Tab is { } tab) panel["tab"] = tab.ToString().ToLowerInvariant();
        if (panel.Count > 0) json["panel"] = panel;
        return json;
    }

    /// <summary>The saved place, or null when it is missing or not in this shape.</summary>
    internal static WindowPlace? Read(JsonElement json)
    {
        if (json.ValueKind != JsonValueKind.Object || Int(json, "x") is not { } x || Int(json, "y") is not { } y) return null;
        var (width, height, scaling) = (Number(json, "width") ?? 0, Number(json, "height") ?? 0, Number(json, "scaling") ?? 0);
        if (width <= 0 || height <= 0 || scaling <= 0) return null;
        var place = new WindowPlace(x, y, width, height, scaling, Text(json, "state") == "maximized");
        if (json.TryGetProperty("screen", out var screen) && Int(screen, "x") is { } sx && Int(screen, "y") is { } sy &&
            Int(screen, "width") is > 0 and { } sw && Int(screen, "height") is > 0 and { } sh)
            place = place with { Screen = new PixelRect(sx, sy, sw, sh) };
        if (json.TryGetProperty("panel", out var panel) && panel.ValueKind == JsonValueKind.Object)
            place = place with
            {
                PanelOpen = panel.TryGetProperty("open", out var open) && open.ValueKind is JsonValueKind.True or JsonValueKind.False ? open.GetBoolean() : null,
                PanelWidth = Number(panel, "width") is > 0 and { } panelWidth ? panelWidth : null,
                Tab = Text(panel, "tab") is { } tab && Enum.TryParse<InspectorTab>(tab, ignoreCase: true, out var chosen) && Enum.IsDefined(chosen) ? chosen : null
            };
        return place;
    }

    private static double? Number(JsonElement json, string name) =>
        json.ValueKind == JsonValueKind.Object && json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetDouble(out var number) && double.IsFinite(number) ? number : null;

    private static int? Int(JsonElement json, string name) =>
        json.ValueKind == JsonValueKind.Object && json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt32(out var number) ? number : null;

    private static string? Text(JsonElement json, string name) =>
        json.ValueKind == JsonValueKind.Object && json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    public override string ToString() => string.Create(CultureInfo.InvariantCulture,
        $"{X},{Y} {Width}x{Height} @{Scaling}{(Maximized ? " maximized" : "")}");
}
