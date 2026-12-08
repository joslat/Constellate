using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace Constellate.App;

/// <summary>
/// The window remembers its place (7 December 2026): on close, its position, size and state, the screen it was on, and the
/// right-hand panel as you left it are saved in the app's settings file (<see cref="AppSettings.DefaultPath"/>, through the
/// platform layer); on start they are restored when the saved rectangle is still mostly on a screen (<see cref="WindowPlace"/>).
/// Only a window of the desktop app does this: a test's window, a headless one, and a window opened with the minimum size for
/// diagnostics neither read nor write it. Essential or Full detail is already a saved choice of its own.
/// </summary>
public sealed partial class MainWindow
{
    private PixelPoint? _normalPosition;
    private Size? _normalSize;
    private bool _placeTracked;

    /// <summary>The desktop app's own settings, a window of its desktop lifetime, and no size fixed for diagnostics.</summary>
    private bool RemembersPlace => _settings.RemembersWindow && _settings.Path is not null &&
        Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime &&
        Environment.GetEnvironmentVariable("CONSTELLATE_UI_DIAGNOSTICS") != "minimum";

    private void RestoreWindowPlace()
    {
        if (!RemembersPlace) return;
        TrackNormalBounds();
        ApplyWindowPlace(_settings.Place, Screens.All.Select(screen =>
            new ScreenArea(screen.Bounds, screen.WorkingArea, screen.Scaling, screen.IsPrimary)).ToArray());
    }

    /// <summary>Opens the window where <paramref name="saved"/> says, on these screens, with its panel as it was.</summary>
    internal void ApplyWindowPlace(WindowPlace? saved, IReadOnlyList<ScreenArea> screens)
    {
        var placement = WindowPlace.Restore(saved, screens, new Size(Width, Height), new Size(MinWidth, MinHeight));
        if (screens.Count > 0)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = placement.Position;
            Width = placement.Width;
            Height = placement.Height;
            _normalPosition = placement.Position;
            _normalSize = new Size(placement.Width, placement.Height);
            if (placement.Maximized) WindowState = WindowState.Maximized;
        }
        if (saved is null) return;
        if (saved.PanelWidth is { } width) _preferredInspectorWidth = Math.Max(MinInspectorWidth, width);
        if (saved.PanelOpen is { } open) _inspectorPreference = open;
        RefreshInspectorRail(_contextWantsInspector, animate: false);
        if (saved.Tab is { } tab && tab != _controller.Tab) _controller.SetTab(tab);
    }

    /// <summary>
    /// A form of this window opens whole on this window's screen, centred on this window (8 December): the size it asks for,
    /// made no larger than that screen's working area (<see cref="WindowPlace.DialogSize"/>). Avalonia then centres it on this
    /// window and keeps it on that screen.
    /// </summary>
    internal void FitDialog(Window dialog)
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        var size = WindowPlace.DialogSize(new Size(dialog.Width, dialog.Height),
            screen is null ? null : new ScreenArea(screen.Bounds, screen.WorkingArea, screen.Scaling, screen.IsPrimary));
        dialog.Width = size.Width;
        dialog.Height = size.Height;
        dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
    }

    /// <summary>What closing saves: the last normal bounds while maximized or full screen, which reopen maximized.</summary>
    internal WindowPlace CurrentWindowPlace()
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        var normal = WindowState == WindowState.Normal;
        var position = normal ? Position : _normalPosition ?? Position;
        var size = normal ? ClientSize : _normalSize ?? ClientSize;
        return new WindowPlace(position.X, position.Y, size.Width, size.Height, screen?.Scaling ?? DesktopScaling,
            WindowState is WindowState.Maximized or WindowState.FullScreen)
        {
            Screen = screen?.Bounds, PanelOpen = _inspectorPreference, PanelWidth = _preferredInspectorWidth, Tab = _controller.Tab
        };
    }

    private void SaveWindowPlace()
    {
        if (!RemembersPlace || ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
        _settings.SetPlace(CurrentWindowPlace());
    }

    /// <summary>Keeps the bounds of the normal window, which a maximized or full-screen window does not report.</summary>
    private void TrackNormalBounds()
    {
        if (_placeTracked) return;
        _placeTracked = true;
        PositionChanged += (_, e) => { if (WindowState == WindowState.Normal) _normalPosition = e.Point; };
        SizeChanged += (_, _) => { if (WindowState == WindowState.Normal && ClientSize.Width > 0) _normalSize = ClientSize; };
    }
}
