using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Constellate.App;

/// <summary>
/// What only the app's window needs from the system (docs/cross-platform/platform-layer.md): whose window buttons are
/// drawn and where, the title bar's free corner, the command key and the menu. Chosen from <see cref="Platform.Current"/>,
/// so the system is still identified once.
/// </summary>
internal interface IWindowPlatform
{
    /// <summary>True on Windows and Linux, where the framework draws minimise, maximise and close at the top right.
    /// False on macOS, whose traffic lights are the system's own, at the top left.</summary>
    bool DrawOwnWindowButtons { get; }

    /// <summary>The part of the 40-pixel title bar the system's or the framework's buttons use: the right on Windows and
    /// Linux, the left on macOS. The app's own title-bar content stays out of it.</summary>
    Thickness TitleBarSafeArea { get; }

    /// <summary>Control on Windows and Linux; Meta, the Command key, on macOS.</summary>
    KeyModifiers CommandModifier { get; }

    /// <summary>The command key as a shortcut label says it: "Ctrl" or "Cmd".</summary>
    string CommandKeyName { get; }

    /// <summary>True on macOS, where the app's menu is the menu bar's.</summary>
    bool UseNativeMenu { get; }

    /// <summary>Anything the window needs from the system once it exists; on Windows, the minimum-size correction.</summary>
    void Attach(Window window);
}

internal static class WindowPlatform
{
    // Three standard 45-DIP caption buttons, two 2-DIP gaps and frame clearance.
    internal const double CaptionButtonsWidth = 3 * 45 + 2 * 2 + 4;
    // The traffic lights take about 70 DIPs from the left edge; the rest is clearance.
    internal const double TrafficLightsWidth = 78;
    private static readonly AsyncLocal<IWindowPlatform?> Replaced = new();

    internal static IWindowPlatform Current => Replaced.Value ?? For(Platform.Current.Kind);

    internal static IWindowPlatform For(SystemKind kind) => kind switch
    {
        SystemKind.MacOS => MacWindow.Instance,
        SystemKind.Windows => WindowsWindow.Instance,
        _ => LinuxWindow.Instance
    };

    /// <summary>Tests only: the window rules of another system, for the current asynchronous flow.</summary>
    internal static IDisposable UseForTests(IWindowPlatform platform)
    {
        var previous = Replaced.Value;
        Replaced.Value = platform;
        return new Restore(() => Replaced.Value = previous);
    }

    /// <summary>"Ctrl+Shift+O" or "Cmd+Shift+O".</summary>
    internal static string Shortcut(this IWindowPlatform platform, string keys) => platform.CommandKeyName + "+" + keys;

    /// <summary>A command-key shortcut as a tooltip names it (7 December): "Ctrl+," on Windows and Linux, "⌘," on macOS, as the
    /// system's own menus write it.</summary>
    internal static string KeyLabel(this IWindowPlatform platform, string keys) =>
        platform.CommandModifier == KeyModifiers.Meta ? "⌘" + keys : platform.CommandKeyName + "+" + keys;

    private sealed class Restore(Action restore) : IDisposable
    {
        private int disposed;
        public void Dispose() { if (Interlocked.Exchange(ref disposed, 1) == 0) restore(); }
    }

    private sealed class WindowsWindow : IWindowPlatform
    {
        internal static readonly WindowsWindow Instance = new();
        public bool DrawOwnWindowButtons => true;
        public Thickness TitleBarSafeArea => new(0, 0, CaptionButtonsWidth, 0);
        public KeyModifiers CommandModifier => KeyModifiers.Control;
        public string CommandKeyName => "Ctrl";
        public bool UseNativeMenu => false;
        public void Attach(Window window) => WindowsClientMinimum.Attach(window);
    }

    private sealed class LinuxWindow : IWindowPlatform
    {
        internal static readonly LinuxWindow Instance = new();
        public bool DrawOwnWindowButtons => true;
        public Thickness TitleBarSafeArea => new(0, 0, CaptionButtonsWidth, 0);
        public KeyModifiers CommandModifier => KeyModifiers.Control;
        public string CommandKeyName => "Ctrl";
        public bool UseNativeMenu => false;
        public void Attach(Window window) { }
    }

    private sealed class MacWindow : IWindowPlatform
    {
        internal static readonly MacWindow Instance = new();
        public bool DrawOwnWindowButtons => false;
        public Thickness TitleBarSafeArea => new(TrafficLightsWidth, 0, 0, 0);
        public KeyModifiers CommandModifier => KeyModifiers.Meta;
        public string CommandKeyName => "Cmd";
        public bool UseNativeMenu => true;
        public void Attach(Window window) { }
    }
}
