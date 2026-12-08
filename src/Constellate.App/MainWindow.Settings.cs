using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Constellate.App;

/// <summary>
/// Settings (7 December 2026): the gear in the left rail, or Ctrl+, (Cmd+, on macOS), slides in a panel built from
/// <see cref="SettingsCatalog"/> over the right-hand panel, as DemoBrain's settings drawer does (the pattern only; docs/reuse.md).
/// The window applies a change at once: the detail level, less motion. The Overseer's permission in this workspace is the
/// panel's one section that is not a saved choice: it is recorded in the workspace's ledger.
/// </summary>
public sealed partial class MainWindow
{
    private AppSettings _settings = null!;
    private SettingsPanel _settingsPanel = null!;
    private Button _settingsButton = null!;
    private bool _applyingSettings;

    /// <summary>"Settings (Ctrl+,)" on Windows and Linux, "Settings (⌘,)" on macOS: the gear's name with its shortcut.</summary>
    internal static string SettingsTip => "Settings (" + WindowPlatform.Current.KeyLabel(",") + ")";

    /// <summary>The panel sits over the stage's right edge and the right-hand panel, at the window's right, as DemoBrain's drawer does.</summary>
    private void BuildSettings(Grid body)
    {
        _settingsPanel = new SettingsPanel(_settings) { WorkspaceSection = SettingsWorkspaceSection };
        _settingsPanel.CloseRequested += () => ShowSettings(false);
        Grid.SetColumn(_settingsPanel, 1);
        Grid.SetColumnSpan(_settingsPanel, 3);
        body.Children.Add(_settingsPanel);
        _settings.Changed += OnSettingChanged;
        // Before any control under the focus has it: the panel lies over the rest, so Escape is the panel's while it is open.
        AddHandler(KeyDownEvent, CloseSettingsOnEscape, RoutingStrategies.Tunnel);
    }

    private Button SettingsRailButton()
    {
        var text = Label("Settings", 12);
        text.Measure(Size.Infinity);
        _navigationWidth = Math.Max(_navigationWidth, text.DesiredSize.Width);
        _navigationLabels.Add(text);
        var mark = Label("⚙", 22);
        mark.Width = 24;
        mark.TextAlignment = TextAlignment.Center;
        var button = _settingsButton = new Button
        {
            Name = "SettingsButton", Height = 44, Padding = new Thickness(6,4), Margin = new Thickness(0,14,0,0),
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { mark, text } }
        };
        button.Classes.Add("quiet");
        SetRailHelp(button, "Settings", "The Overseer's permissions and the display. Saved on this machine.", SettingsTip);
        button.Click += (_, _) => ShowSettings(!_settingsPanel.IsOpen);
        return button;
    }

    /// <summary>Slides the panel in, with the focus in its search box, or out, with the focus back on the gear.</summary>
    private void ShowSettings(bool open)
    {
        if (_windowClosed || open == _settingsPanel.IsOpen) return;
        _settingsPanel.ReducedMotion = _canvas.ReducedMotion || !_windowOpened;
        _settingsPanel.Show(open);
        if (!open && UsableKeyboardFocus(_settingsButton)) _settingsButton.Focus(NavigationMethod.Tab);
    }

    /// <summary>Ctrl+, (Cmd+, on macOS) opens and closes Settings from anywhere in the window, a text box included.</summary>
    private bool ToggleSettingsKey(KeyEventArgs e)
    {
        if (e.Key != Key.OemComma || e.KeyModifiers != WindowPlatform.Current.CommandModifier) return false;
        ShowSettings(!_settingsPanel.IsOpen);
        e.Handled = true;
        return true;
    }

    /// <summary>
    /// Escape closes Settings wherever the focus is, on the stage, the Timeline or in the panel itself, with the focus back on
    /// the gear. Only while the panel is open: with it closed, Escape keeps its other meanings (leaving full screen, closing a
    /// card or a list).
    /// </summary>
    private void CloseSettingsOnEscape(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || e.KeyModifiers != KeyModifiers.None || !_settingsPanel.IsOpen) return;
        ShowSettings(false);
        e.Handled = true;
    }

    /// <summary>Saves a choice made in the toolbar, unless an environment variable fixes it or the window is applying the settings.</summary>
    private void SaveSetting(string key, string value)
    {
        if (_applyingSettings || _settings.OverriddenBy(key) is not null) return;
        _settings.Set(key, value);
    }

    private void OnSettingChanged(string? key)
    {
        if (_windowClosed) return;
        if (key is null or SettingsCatalog.StartDetail or SettingsCatalog.LessMotion or SettingsCatalog.MemoryList) ApplySettings();
        if (key is null or SettingsCatalog.OverseerMessagesPerSession or SettingsCatalog.OverseerEveryWorkspace) RefreshOverseerStanding();
    }

    /// <summary>The detail level, less motion and what the Memory list shows, as the settings say now.</summary>
    private void ApplySettings()
    {
        _applyingSettings = true;
        try
        {
            var full = _settings.Value(SettingsCatalog.StartDetail) == SettingsCatalog.Full;
            if (full != _fullDetails) SetDetailLevel(full);
            var less = _settings.IsOn(SettingsCatalog.LessMotion);
            if ((_reducedMotion.IsChecked == true) != less) _reducedMotion.IsChecked = less;
            _memory.ListShowsRecords = _settings.Value(SettingsCatalog.MemoryList) == SettingsCatalog.Records;
        }
        finally { _applyingSettings = false; }
    }
}
