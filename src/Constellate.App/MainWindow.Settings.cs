using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Constellate.App;

/// <summary>
/// Settings (7 December 2026): the gear in the left rail opens a panel built from <see cref="SettingsCatalog"/>. The window
/// applies a change at once: what a click opens, the detail level, less motion. The Overseer's permission in this workspace is
/// the panel's one section that is not a saved choice: it is recorded in the workspace's ledger.
/// </summary>
public sealed partial class MainWindow
{
    private AppSettings _settings = null!;
    private SettingsPanel _settingsPanel = null!;
    private Button _settingsButton = null!;
    private bool _applyingSettings;

    private void BuildSettings(Grid center)
    {
        _settingsPanel = new SettingsPanel(_settings) { WorkspaceSection = SettingsWorkspaceSection };
        _settingsPanel.CloseRequested += () => ShowSettings(false);
        Grid.SetRowSpan(_settingsPanel, 3);
        center.Children.Add(_settingsPanel);
        _settings.Changed += OnSettingChanged;
    }

    private Button SettingsRailButton()
    {
        var text = Label("Settings", 12);
        text.Measure(Size.Infinity);
        _navigationWidth = Math.Max(_navigationWidth, text.DesiredSize.Width);
        _navigationLabels.Add(text);
        var mark = Label("⚙", 20);
        mark.Width = 24;
        mark.TextAlignment = TextAlignment.Center;
        var button = _settingsButton = new Button
        {
            Name = "SettingsButton", Height = 44, Padding = new Thickness(6,4), Margin = new Thickness(0,14,0,0),
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { mark, text } }
        };
        button.Classes.Add("quiet");
        SetRailHelp(button, "Settings", "The Overseer's permissions, what a click opens, and the display. Saved on this machine.");
        button.Click += (_, _) => ShowSettings(!_settingsPanel.IsVisible);
        return button;
    }

    private void ShowSettings(bool open)
    {
        if (_windowClosed) return;
        _settingsPanel.Show(open);
        if (!open && UsableKeyboardFocus(_settingsButton)) _settingsButton.Focus(NavigationMethod.Tab);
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
        if (key is null or SettingsCatalog.ClickOpens or SettingsCatalog.StartDetail or SettingsCatalog.LessMotion) ApplySettings();
        if (key is null or SettingsCatalog.OverseerMessagesPerSession or SettingsCatalog.OverseerEveryWorkspace) RefreshOverseerStanding();
    }

    /// <summary>What a click opens, the detail level and less motion, as the settings say now.</summary>
    private void ApplySettings()
    {
        _applyingSettings = true;
        try
        {
            SetClickOpens(_settings.Value(SettingsCatalog.ClickOpens) == SettingsCatalog.Conversation);
            var full = _settings.Value(SettingsCatalog.StartDetail) == SettingsCatalog.Full;
            if (full != _fullDetails) SetDetailLevel(full);
            var less = _settings.IsOn(SettingsCatalog.LessMotion);
            if ((_reducedMotion.IsChecked == true) != less) _reducedMotion.IsChecked = less;
        }
        finally { _applyingSettings = false; }
    }
}
