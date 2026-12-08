using System.Text.Json;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// Settings, defined once (7 December 2026): the catalog, the saved file and the panel. The pattern was learned from
/// DemoBrain's settings catalog; no code was taken. Every test here uses a temporary file or memory only: nothing is read from
/// or written to the profile's settings.
/// </summary>
public sealed class AppSettingsTests
{
    /// <summary>
    /// The run log's start lines show the value of every setting's variable (U3's check, 8 December: the Sessions group was missing
    /// there), and the walkthrough's Settings table names each setting with its variable.
    /// </summary>
    [Fact]
    public void EverySettingsVariableIsAValueTheRunLogShowsAndTheWalkthroughNames()
    {
        var guide = File.ReadAllText(Path.Combine(RepositoryRoot(), "docs", "walkthrough", "README.md"));
        foreach (var setting in SettingsCatalog.All)
        {
            if (setting.EnvironmentVariable is { } variable)
            {
                Assert.Contains(variable, AppRunLog.Switches);
                Assert.Contains("`" + variable + "`", guide, StringComparison.Ordinal);
            }
            Assert.Contains("**" + setting.Title, guide, StringComparison.Ordinal);
        }

        static string RepositoryRoot()
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
                if (File.Exists(Path.Combine(directory.FullName, "AGENTS.md")) && Directory.Exists(Path.Combine(directory.FullName, "docs", "walkthrough")))
                    return directory.FullName;
            throw new DirectoryNotFoundException("The repository root was not found above the test output.");
        }
    }

    [Fact]
    public void TheCatalogDefinesEachSettingOnceInItsFourGroups()
    {
        Assert.Equal(SettingsCatalog.All.Count, SettingsCatalog.All.Select(setting => setting.Key).Distinct().Count());
        // What a click opens is no longer a setting (7 December): the tab you are on decides. Sessions came on 8 December.
        Assert.Equal(new[] { "The Overseer", "Sessions", "Display", "Diagnostics" }, SettingsCatalog.All.Select(setting => setting.Group).Distinct());
        Assert.DoesNotContain(SettingsCatalog.All, setting => setting.Key == "click.opens" || setting.EnvironmentVariable == "CONSTELLATE_CLICK_OPENS");
        Assert.All(SettingsCatalog.All, setting =>
        {
            Assert.False(string.IsNullOrWhiteSpace(setting.Title));
            Assert.False(string.IsNullOrWhiteSpace(setting.Help));
            Assert.False(string.IsNullOrWhiteSpace(setting.Applies));
            Assert.Equal(setting.Default, setting.Normalize(setting.Default));
            // The setting that grants the Overseer a permission is changed in the panel only; every other one has its variable.
            if (setting.Key == SettingsCatalog.OverseerEveryWorkspace) Assert.Null(setting.EnvironmentVariable);
            else Assert.StartsWith("CONSTELLATE_", setting.EnvironmentVariable, StringComparison.Ordinal);
        });
        // No limit on the Overseer's messages (8 December): "Messages per session" is gone; the permission is the one choice.
        Assert.Equal(new[] { SettingsCatalog.OverseerEveryWorkspace },
            SettingsCatalog.All.Where(setting => setting.Group == SettingsCatalog.OverseerGroup).Select(setting => setting.Key));
        Assert.Equal("For every workspace: let the Overseer keep sessions going", SettingsCatalog.Get(SettingsCatalog.OverseerEveryWorkspace).Title);
        Assert.Equal("off", SettingsCatalog.Get(SettingsCatalog.OverseerEveryWorkspace).Default);
        var detail = SettingsCatalog.Get(SettingsCatalog.StartDetail);
        Assert.Equal(("essential", "Full detail"), (detail.Default, detail.Show("full")));
        // An owned session's limits (8 December): 15 minutes after its last turn with no new message, at most two hours in all.
        var idle = SettingsCatalog.Get(SettingsCatalog.SessionIdleMinutes);
        var longest = SettingsCatalog.Get(SettingsCatalog.SessionLongestMinutes);
        Assert.Equal(("Sessions", SettingKind.Number, "15", 1, 240, "CONSTELLATE_SESSION_IDLE_MINUTES"),
            (idle.Group, idle.Kind, idle.Default, idle.Min, idle.Max, idle.EnvironmentVariable));
        Assert.Equal(("Sessions", SettingKind.Number, "120", 5, 720, "CONSTELLATE_SESSION_LONGEST_MINUTES"),
            (longest.Group, longest.Kind, longest.Default, longest.Min, longest.Max, longest.EnvironmentVariable));
        Assert.Equal(("Stop an idle session after (minutes)", "Longest a session runs (minutes)"), (idle.Title, longest.Title));
    }

    /// <summary>
    /// The limits an owned Claude Code process is launched with come from the Sessions settings (8 December; before, three minutes
    /// from its start): the defaults, a saved choice, and a variable that overrides it. A value out of range is not taken.
    /// </summary>
    [Fact]
    public void AnOwnedProcessIsLaunchedWithTheSessionsLimits()
    {
        Assert.Equal((TimeSpan.FromMinutes(15), TimeSpan.FromHours(2)), LiveWorkspaceSession.OwnedProcessLimits(new AppSettings(null, _ => null)));
        var saved = new AppSettings(null, _ => null);
        saved.Set(SettingsCatalog.SessionIdleMinutes, "45");
        saved.Set(SettingsCatalog.SessionLongestMinutes, "300");
        Assert.Equal((TimeSpan.FromMinutes(45), TimeSpan.FromMinutes(300)), LiveWorkspaceSession.OwnedProcessLimits(saved));
        var fixedHere = new AppSettings(null, name => name switch
        {
            "CONSTELLATE_SESSION_IDLE_MINUTES" => "30", "CONSTELLATE_SESSION_LONGEST_MINUTES" => "721", _ => null
        });
        Assert.Equal((TimeSpan.FromMinutes(30), TimeSpan.FromHours(2)), LiveWorkspaceSession.OwnedProcessLimits(fixedHere));
        Assert.Equal("CONSTELLATE_SESSION_IDLE_MINUTES", fixedHere.OverriddenBy(SettingsCatalog.SessionIdleMinutes));
        Assert.Null(fixedHere.OverriddenBy(SettingsCatalog.SessionLongestMinutes));
        Assert.Throws<ArgumentException>(() => saved.Set(SettingsCatalog.SessionIdleMinutes, "0"));
        Assert.True(Constellate.Recorder.Hooks.ClaudeBriefOptions.LongestInteractiveRun >= TimeSpan.FromMinutes(SettingsCatalog.Get(SettingsCatalog.SessionLongestMinutes).Max));
    }

    [Fact]
    public void ChoicesAreSavedReadBackAndTheDefaultsRestoreThem()
    {
        using var folder = new Folder();
        var path = Path.Combine(folder.Root, "nested", "settings.json");
        var settings = new AppSettings(path, _ => null);
        // Defaults: nothing saved, nothing written.
        Assert.Equal(("off", 15, "essential"), (settings.Value(SettingsCatalog.OverseerEveryWorkspace),
            settings.Number(SettingsCatalog.SessionIdleMinutes), settings.Value(SettingsCatalog.StartDetail)));
        Assert.False(File.Exists(path));

        var changed = new List<string?>();
        settings.Changed += changed.Add;
        settings.Set(SettingsCatalog.OverseerEveryWorkspace, "on");
        settings.Set(SettingsCatalog.SessionIdleMinutes, "8");
        settings.Set(SettingsCatalog.StartDetail, "Full");
        settings.Set(SettingsCatalog.StartDetail, "full");
        Assert.Equal(new[] { SettingsCatalog.OverseerEveryWorkspace, SettingsCatalog.SessionIdleMinutes, SettingsCatalog.StartDetail }, changed);
        Assert.Throws<ArgumentException>(() => settings.Set(SettingsCatalog.SessionIdleMinutes, "241"));
        Assert.Throws<ArgumentException>(() => settings.Set(SettingsCatalog.StartDetail, "timeline"));

        // Only your choices are in the file, in their saved form, and a new reader finds them.
        using (var saved = JsonDocument.Parse(File.ReadAllText(path)))
            Assert.Equal(new[] { ("overseer.every-workspace", "on"), ("sessions.idle-minutes", "8"), ("display.detail", "full") },
                saved.RootElement.EnumerateObject().Select(property => (property.Name, property.Value.GetString()!)));
        var again = new AppSettings(path, _ => null);
        Assert.True(again.IsOn(SettingsCatalog.OverseerEveryWorkspace));
        Assert.Equal(8, again.Number(SettingsCatalog.SessionIdleMinutes));
        Assert.Equal("full", again.Value(SettingsCatalog.StartDetail));

        again.Reset();
        Assert.Empty(again.Saved);
        Assert.Equal("{}", File.ReadAllText(path).Trim());
        Assert.Equal(15, new AppSettings(path, _ => null).Number(SettingsCatalog.SessionIdleMinutes));
    }

    [Fact]
    public void AnEnvironmentVariableOverridesASavedChoiceAndUnknownOrUnreadableValuesAreIgnored()
    {
        using var folder = new Folder();
        var path = Path.Combine(folder.Root, "settings.json");
        File.WriteAllText(path, """
            {"sessions.idle-minutes":"7","overseer.messages-per-session":"7","display.detail":"full","display.less-motion":"sideways",
             "an.unknown.key":"on","click.opens":"conversation","overseer.every-workspace":true}
            """);
        var environment = new Dictionary<string, string>
        {
            ["CONSTELLATE_SESSION_IDLE_MINUTES"] = "3", ["CONSTELLATE_DETAIL"] = "everywhere",
            ["CONSTELLATE_OVERSEER_EVERY_WORKSPACE"] = "on"
        };
        var settings = new AppSettings(path, name => environment.GetValueOrDefault(name));
        // The variable wins and says so; a value the setting does not take is ignored, in the file or in the environment.
        Assert.Equal(3, settings.Number(SettingsCatalog.SessionIdleMinutes));
        Assert.Equal("CONSTELLATE_SESSION_IDLE_MINUTES", settings.OverriddenBy(SettingsCatalog.SessionIdleMinutes));
        Assert.Equal("full", settings.Value(SettingsCatalog.StartDetail));
        Assert.Null(settings.OverriddenBy(SettingsCatalog.StartDetail));
        Assert.Equal("off", settings.Value(SettingsCatalog.LessMotion));
        // No variable gives the Overseer a permission "from your general settings": that choice is made in the panel only.
        Assert.Equal("off", settings.Value(SettingsCatalog.OverseerEveryWorkspace));
        Assert.Null(settings.OverriddenBy(SettingsCatalog.OverseerEveryWorkspace));
        Assert.Equal(new[] { SettingsCatalog.StartDetail, SettingsCatalog.SessionIdleMinutes }, settings.Saved.Keys.Order(StringComparer.Ordinal));
        // Saving drops what is unknown, the old "click.opens" and "overseer.messages-per-session" (8 December) included, and keeps
        // your choice under the variable for when it is gone.
        settings.Set(SettingsCatalog.LessMotion, "on");
        using (var saved = JsonDocument.Parse(File.ReadAllText(path)))
            Assert.DoesNotContain(saved.RootElement.EnumerateObject(), property => property.Name is "an.unknown.key" or "click.opens" or "overseer.messages-per-session");
        Assert.Equal(7, new AppSettings(path, _ => null).Number(SettingsCatalog.SessionIdleMinutes));

        // An unreadable file means the defaults.
        File.WriteAllText(path, "not json");
        Assert.Empty(new AppSettings(path, _ => null).Saved);
        // Memory only: nothing is written anywhere.
        var memory = new AppSettings(null, _ => null);
        memory.Set(SettingsCatalog.LessMotion, "on");
        Assert.Null(memory.Path);
        Assert.True(memory.IsOn(SettingsCatalog.LessMotion));
    }

    /// <summary>
    /// The gear in the left rail opens the panel built from the catalog: each setting's title, one line of help, when it applies
    /// and its control; "set by" a variable that fixes one here, with its control disabled; a filter; Defaults; Escape closes it
    /// and gives the focus back to the gear. A change in the panel applies at once to the window, as the toolbar's does.
    /// </summary>
    [AvaloniaFact]
    public void TheGearOpensThePanelBuiltFromTheCatalogAndAChangeAppliesAtOnce()
    {
        var environment = new Dictionary<string, string> { ["CONSTELLATE_LESS_MOTION"] = "on" };
        var settings = new AppSettings(null, name => environment.GetValueOrDefault(name));
        var controller = new ReplayController(ReplayTests.Story());
        var window = new MainWindow(controller, null, settings);
        window.Show();
        try
        {
            Settle();
            var gear = Find<Button>(window, "SettingsButton");
            Assert.Equal("Settings", AutomationProperties.GetName(gear));
            Assert.True(gear.Focusable && gear.IsEffectivelyVisible);
            var panel = Find<Border>(window, "SettingsPanel");
            Assert.False(panel.IsVisible);
            // The variable fixed less motion for this window before the panel opened.
            Assert.True(Find<CheckBox>(window, "ReducedMotion").IsChecked);

            Click(gear);
            Assert.True(panel.IsVisible);
            Assert.True(Find<TextBox>(window, "SettingsFilter").IsFocused);
            var texts = panel.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text).ToArray();
            foreach (var setting in SettingsCatalog.All)
            {
                Assert.Contains(setting.Title, texts);
                Assert.Contains(setting.Help, texts);
            }
            Assert.Equal(new[] { "THE OVERSEER", "SESSIONS", "DISPLAY" }, texts.Where(text => text is "THE OVERSEER" or "SESSIONS" or "CLICKING THE PICTURE" or "DISPLAY"));
            // A replay window has no workspace to give a permission in, and says so.
            Assert.Equal("Open a workspace where you start Claude Code sessions to give the Overseer a permission there.",
                Find<TextBlock>(window, "SettingsOverseerWorkspaceState").Text);
            Assert.Equal("set by CONSTELLATE_LESS_MOTION", Find<TextBlock>(window, "SettingFixed:" + SettingsCatalog.LessMotion).Text);
            Assert.False(Find<ToggleSwitch>(window, "SettingToggle:" + SettingsCatalog.LessMotion).IsEnabled);
            Assert.Equal("Stop an idle session after (minutes)", AutomationProperties.GetName(Find<NumericUpDown>(window, "SettingNumber:" + SettingsCatalog.SessionIdleMinutes)));
            Assert.DoesNotContain("Messages per session", texts);
            OverseerPlanTests.Capture(window, "settings-panel-replay-1440x900.png");

            // A choice in the panel applies at once, and the toolbar shows it.
            Find<RadioButton>(window, "SettingChoice:" + SettingsCatalog.StartDetail + ":full").IsChecked = true;
            Settle();
            Assert.True(Find<Avalonia.Controls.Primitives.ToggleButton>(window, "FullDetail").IsChecked);

            // The filter narrows the list; a search with no match says so.
            Find<TextBox>(window, "SettingsFilter").Text = "detail";
            Settle();
            Assert.Contains(panel.GetLogicalDescendants().OfType<StackPanel>(), row => row.Name == "Setting:" + SettingsCatalog.StartDetail);
            Assert.DoesNotContain(panel.GetLogicalDescendants().OfType<StackPanel>(), row => row.Name == "Setting:" + SettingsCatalog.SessionIdleMinutes);
            Find<TextBox>(window, "SettingsFilter").Text = "zebra";
            Settle();
            Assert.Equal("No setting matches. Clear the search to see them all.", Find<TextBlock>(window, "SettingsNoMatch").Text);
            Find<TextBox>(window, "SettingsFilter").Text = "";
            Settle();

            // Defaults forgets your choices; the variable still applies.
            Click(Find<Button>(window, "SettingsDefaults"));
            Assert.Empty(settings.Saved);
            Assert.True(Find<Avalonia.Controls.Primitives.ToggleButton>(window, "EssentialDetail").IsChecked);
            Assert.True(Find<CheckBox>(window, "ReducedMotion").IsChecked);

            // Escape closes the panel and gives the focus back to the gear.
            Find<TextBox>(window, "SettingsFilter").Focus();
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
            window.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
            Settle();
            Assert.False(panel.IsVisible);
            Assert.True(gear.IsFocused);
        }
        finally { window.Close(); }
    }

    internal static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);

    internal static void Click(Button button)
    {
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, button.Name + " is not available.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    internal static void Settle()
    {
        for (var pass = 0; pass < 3; pass++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    private sealed class Folder : IDisposable
    {
        internal string Root { get; } = Directory.CreateTempSubdirectory("constellate-settings-").FullName;
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
