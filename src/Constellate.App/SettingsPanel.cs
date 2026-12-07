using System.Globalization;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>
/// The Settings panel (7 December 2026), built from <see cref="SettingsCatalog"/>: for each setting its title, one line of
/// help, when it applies, its control, and "set by &lt;variable&gt;" when an environment variable fixes it here. A filter box
/// narrows the list; Defaults forgets every saved choice. The window adds the section "In this workspace", whose permission is
/// recorded in the workspace's ledger, not in the settings file. It slides in from the right over the right-hand panel and out
/// the same way, as DemoBrain's settings drawer does (the pattern only; docs/reuse.md); with Less motion it comes and goes at once.
/// </summary>
internal sealed class SettingsPanel : Border
{
    /// <summary>The panel's width, and how it moves: across its own width and its margin, eased in and out.</summary>
    internal const double PanelWidth = 430;
    internal static readonly TimeSpan SlideDuration = TimeSpan.FromMilliseconds(280);
    internal static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(200);
    internal static double Hidden => PanelWidth + 8;

    private readonly AppSettings settings;
    private readonly TextBox filter = new() { Name = "SettingsFilter", PlaceholderText = "Find a setting" };
    private readonly StackPanel rows = new() { Name = "SettingsRows", Spacing = 4 };
    private readonly ScrollViewer scroll;

    internal SettingsPanel(AppSettings settings)
    {
        this.settings = settings;
        Name = "SettingsPanel";
        IsVisible = false;
        IsHitTestVisible = false;
        Opacity = 0;
        RenderTransform = Slide(Hidden);
        Width = PanelWidth;
        HorizontalAlignment = HorizontalAlignment.Right;
        Margin = new Thickness(8);
        Background = Night.Panel;
        BorderBrush = Night.Strong;
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(8);
        ZIndex = 20;
        AutomationProperties.SetName(this, "Settings");
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);

        var title = new TextBlock { Text = "Settings", FontSize = 17, FontWeight = FontWeight.SemiBold, Foreground = Night.Text };
        var lead = new TextBlock
        {
            Text = "Saved on this machine. An environment variable still wins, and the panel says so. A permission in this workspace is recorded in its ledger.",
            FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap
        };
        var close = new Button { Name = "CloseSettings", Content = "Close", VerticalAlignment = VerticalAlignment.Top };
        AutomationProperties.SetName(close, "Close settings");
        close.Click += (_, _) => CloseRequested?.Invoke();
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10, Margin = new Thickness(18, 14, 14, 8) };
        head.Children.Add(new StackPanel { Spacing = 3, Children = { title, lead } });
        Grid.SetColumn(close, 1); head.Children.Add(close);

        AutomationProperties.SetName(filter, "Find a setting");
        filter.Margin = new Thickness(18, 0, 14, 10);
        filter.TextChanged += (_, _) => Rebuild();

        scroll = new ScrollViewer { Name = "SettingsScroll", Content = rows, Padding = new Thickness(18, 0, 14, 8),
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };

        var defaults = new Button { Name = "SettingsDefaults", Content = "Defaults" };
        ToolTip.SetTip(defaults, "Forget every saved choice: back to the defaults. An environment variable still applies; a permission recorded in a workspace stays there.");
        defaults.Click += (_, _) => settings.Reset();
        var saved = new TextBlock { Name = "SettingsSavedIn", FontSize = 10, Foreground = Night.Muted, TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Text = settings.Path is { } file ? "Saved in " + file : "Kept for this window only; nothing is written." };
        var foot = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10, Margin = new Thickness(18, 10, 14, 12) };
        foot.Children.Add(saved);
        Grid.SetColumn(defaults, 1); foot.Children.Add(defaults);

        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto") };
        layout.Children.Add(head);
        Grid.SetRow(filter, 1); layout.Children.Add(filter);
        Grid.SetRow(scroll, 2); layout.Children.Add(scroll);
        var footSurface = new Border { BorderBrush = Night.Line, BorderThickness = new Thickness(0, 1, 0, 0), Child = foot };
        Grid.SetRow(footSurface, 3); layout.Children.Add(footSurface);
        Child = layout;

        KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || e.KeyModifiers != KeyModifiers.None) return;
            CloseRequested?.Invoke();
            e.Handled = true;
        };
        settings.Changed += OnChanged;
    }

    /// <summary>A change made here keeps the panel and its focus as they are; one made elsewhere (the toolbar) is shown in place;
    /// Defaults rebuilds the list.</summary>
    private void OnChanged(string? key)
    {
        if (!IsVisible) return;
        if (key is null) { Rebuild(); return; }
        var value = settings.Value(key);
        foreach (var control in rows.GetLogicalDescendants().OfType<Control>().ToArray())
            switch (control)
            {
                case ToggleSwitch toggle when toggle.Name == "SettingToggle:" + key: toggle.IsChecked = value == "on"; break;
                case RadioButton option when option.Name == "SettingChoice:" + key + ":" + value: option.IsChecked = true; break;
                case NumericUpDown number when number.Name == "SettingNumber:" + key:
                    number.Value = decimal.Parse(value, CultureInfo.InvariantCulture); break;
            }
    }

    /// <summary>Stops following the settings, when the window closes; the settings outlive it.</summary>
    internal void Detach() => settings.Changed -= OnChanged;

    /// <summary>Raised by Close and by Escape.</summary>
    internal event Action? CloseRequested;

    /// <summary>The section "In this workspace" under The Overseer, built by the window; null when no live workspace is open.</summary>
    internal Func<Control?>? WorkspaceSection { get; set; }

    internal TextBox Filter => filter;

    internal void Rebuild()
    {
        rows.Children.Clear();
        var terms = (filter.Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool Matches(string text) => terms.All(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
        foreach (var group in SettingsCatalog.All.GroupBy(setting => setting.Group))
        {
            var shown = group.Where(setting => Matches(group.Key + " " + setting.Title + " " + setting.Help)).ToArray();
            var workspace = group.Key == SettingsCatalog.OverseerGroup && Matches("The Overseer In this workspace let the Overseer keep sessions going permission")
                ? WorkspaceSection?.Invoke() : null;
            var diagnostics = group.Key == SettingsCatalog.DiagnosticsGroup && Matches("Diagnostics run log Open the log folder Copy a run summary bug report")
                ? DiagnosticsActions() : null;
            if (shown.Length == 0 && workspace is null && diagnostics is null) continue;
            rows.Children.Add(new TextBlock
            {
                Text = group.Key.ToUpperInvariant(), FontSize = 11, FontWeight = FontWeight.SemiBold, Foreground = Night.Muted,
                Margin = new Thickness(0, rows.Children.Count == 0 ? 2 : 14, 0, 2)
            });
            if (workspace is not null) rows.Children.Add(workspace);
            foreach (var setting in shown) rows.Children.Add(Row(setting));
            if (diagnostics is not null) rows.Children.Add(diagnostics);
        }
        if (rows.Children.Count == 0)
            rows.Children.Add(new TextBlock { Name = "SettingsNoMatch", Text = "No setting matches. Clear the search to see them all.",
                Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap });
    }

    /// <summary>Under Diagnostics: where this run's log is, "Open the log folder" and "Copy a run summary" for a bug report.</summary>
    private Control DiagnosticsActions()
    {
        var log = RunLog.Current;
        var folder = log?.Folder ?? Platform.Current.LogFolder;
        var note = new TextBlock
        {
            Name = "SettingsDiagnosticsNote", FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap,
            Text = log is { Level: not RunLogLevel.Off } ? "This run's log: " + Path.GetFileName(log.Path) + " in " + folder + "."
                : "No run log is written in this run. Logs of earlier runs are in " + folder + "."
        };
        var open = new Button { Name = "OpenLogFolder", Content = "Open the log folder", FontSize = 12 };
        var copy = new Button { Name = "CopyRunSummary", Content = "Copy a run summary", FontSize = 12 };
        AutomationProperties.SetHelpText(copy, "The start lines and the warnings and errors among the last 200 lines, as text, for a bug report.");
        ToolTip.SetTip(copy, "The start lines and the warnings and errors among the last 200 lines, as text, for a bug report. Never a rule's words, chat text or your name.");
        open.Click += async (_, _) =>
        {
            try
            {
                Directory.CreateDirectory(folder);
                var launched = TopLevel.GetTopLevel(this)?.Launcher is { } launcher &&
                    await Avalonia.Platform.Storage.LauncherExtensions.LaunchDirectoryInfoAsync(launcher, new DirectoryInfo(folder));
                note.Text = launched ? "Opened " + folder + "." : "The folder could not be opened from here. It is " + folder + ".";
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
            { note.Text = "The folder could not be opened: " + error.Message; }
        };
        copy.Click += async (_, _) =>
        {
            try
            {
                var summary = AppRunLog.Summary();
                if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard) { note.Text = "No clipboard is available here."; return; }
                await Avalonia.Input.Platform.ClipboardExtensions.SetTextAsync(clipboard, summary);
                LastCopiedSummary = summary;
                note.Text = "Copied a run summary of " + summary.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length + " lines. Paste it into the bug report.";
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
            { note.Text = "The summary could not be copied: " + error.Message; }
        };
        return new StackPanel
        {
            Name = "SettingsDiagnostics", Spacing = 6, Margin = new Thickness(0, 2, 0, 8),
            Children = { new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { open, copy } }, note }
        };
    }

    /// <summary>The text "Copy a run summary" last put on the clipboard.</summary>
    internal string? LastCopiedSummary { get; private set; }

    private Control Row(SettingDefinition setting)
    {
        var fixedBy = settings.OverriddenBy(setting.Key);
        var value = settings.Value(setting.Key);
        var control = Editor(setting, value);
        control.IsEnabled = fixedBy is null;
        AutomationProperties.SetName(control, setting.Title);
        AutomationProperties.SetHelpText(control, setting.Help);
        var title = new TextBlock { Text = setting.Title, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Night.Text,
            TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        var line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10 };
        line.Children.Add(title);
        Grid.SetColumn(control, 1); line.Children.Add(control);
        var row = new StackPanel { Name = "Setting:" + setting.Key, Spacing = 3, Margin = new Thickness(0, 4, 0, 6), Children = { line } };
        row.Children.Add(new TextBlock { Text = setting.Help, FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap });
        row.Children.Add(new TextBlock { Text = "Applies: " + setting.Applies.ToLowerInvariant() + ".", FontSize = 10, Foreground = Night.Muted });
        if (fixedBy is not null)
            row.Children.Add(new TextBlock { Name = "SettingFixed:" + setting.Key, Text = "set by " + fixedBy, FontSize = 11, Foreground = Night.Amber });
        return row;
    }

    private Control Editor(SettingDefinition setting, string value)
    {
        switch (setting.Kind)
        {
            case SettingKind.Toggle:
                var toggle = new ToggleSwitch { Name = "SettingToggle:" + setting.Key, IsChecked = value == "on", OnContent = "On", OffContent = "Off", MinWidth = 0 };
                toggle.IsCheckedChanged += (_, _) => settings.Set(setting.Key, toggle.IsChecked == true ? "on" : "off");
                return toggle;
            case SettingKind.Choice:
                var choices = new StackPanel { Name = "SettingChoices:" + setting.Key, Orientation = Orientation.Vertical, Spacing = 2 };
                foreach (var choice in setting.Choices!)
                {
                    var option = new RadioButton
                    {
                        Name = "SettingChoice:" + setting.Key + ":" + choice, GroupName = "setting:" + setting.Key,
                        Content = setting.Show(choice), IsChecked = choice == value, FontSize = 12
                    };
                    option.IsCheckedChanged += (_, _) => { if (option.IsChecked == true) settings.Set(setting.Key, choice); };
                    choices.Children.Add(option);
                }
                return choices;
            default:
                var number = new NumericUpDown
                {
                    Name = "SettingNumber:" + setting.Key, Minimum = setting.Min, Maximum = setting.Max, Increment = 1, Width = 112,
                    FormatString = "0", Value = decimal.Parse(value, CultureInfo.InvariantCulture)
                };
                number.ValueChanged += (_, _) =>
                {
                    if (number.Value is { } chosen && chosen == decimal.Truncate(chosen) && chosen >= setting.Min && chosen <= setting.Max)
                        settings.Set(setting.Key, ((int)chosen).ToString(CultureInfo.InvariantCulture));
                };
                return number;
        }
    }

    /// <summary>Open, or opening; false while it slides out.</summary>
    internal bool IsOpen { get; private set; }

    /// <summary>Less motion: the panel appears and goes at once.</summary>
    internal bool ReducedMotion { get; set; }

    private long shown;

    /// <summary>The panel's slide and fade: translateX from its width to 0 over 0.28 s and opacity over 0.2 s, eased in and out.</summary>
    internal static Transitions Motion() =>
    [
        new TransformOperationsTransition { Property = RenderTransformProperty, Duration = SlideDuration, Easing = new CubicEaseInOut() },
        new DoubleTransition { Property = OpacityProperty, Duration = FadeDuration, Easing = new CubicEaseInOut() }
    ];

    private static ITransform Slide(double x) => TransformOperations.Parse("translateX(" + x.ToString("0.##", CultureInfo.InvariantCulture) + "px)");

    /// <summary>Slides the panel in with the search box focused, or out. It stays in the tree while it slides out, out of reach of
    /// the pointer, and leaves when the slide ends.</summary>
    internal void Show(bool open)
    {
        if (open == IsOpen) return;
        IsOpen = open;
        var turn = ++shown;
        if (open) Rebuild();
        Transitions = ReducedMotion ? null : Motion();
        IsHitTestVisible = open;
        if (open) IsVisible = true;
        RenderTransform = Slide(open ? 0 : Hidden);
        Opacity = open ? 1 : 0;
        if (open) filter.Focus(NavigationMethod.Tab);
        else if (ReducedMotion) IsVisible = false;
        else DispatcherTimer.RunOnce(() => { if (shown == turn && !IsOpen) IsVisible = false; }, SlideDuration);
    }
}
