using System.Globalization;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>How a setting is changed in the Settings panel.</summary>
internal enum SettingKind { Toggle, Choice, Number }

/// <summary>
/// One app setting, defined once (7 December 2026). The Settings panel, the saved file and the help text are all built from
/// <see cref="SettingsCatalog.All"/>, so they cannot disagree. The pattern was learned from DemoBrain's settings catalog; no
/// code was taken (docs/reuse.md).
/// </summary>
/// <param name="Applies">When a change takes effect, in the words the panel shows.</param>
/// <param name="Label">What the panel shows for a choice, when that is not the saved value itself.</param>
/// <param name="FromEnvironment">Reads the environment variable's value as this setting's value, when the variable speaks another
/// language than the setting (CONSTELLATE_LOG names a level; "Write a run log" is on or off). <see cref="Normalize"/> when null.</param>
internal sealed record SettingDefinition(string Key, string Group, string Title, string Help, SettingKind Kind, string Default,
    string? EnvironmentVariable, string Applies, IReadOnlyList<string>? Choices = null, int Min = 0, int Max = 0,
    Func<string, string>? Label = null, Func<string?, string?>? FromEnvironment = null)
{
    /// <summary>The value an environment variable fixes, or null when it is unset or says nothing this setting takes.</summary>
    internal string? FromVariable(string? value) => FromEnvironment is { } read ? read(value) : Normalize(value);

    /// <summary>The value in its saved form ("on"/"off", a choice, a whole number in range), or null when this setting does not take it.</summary>
    internal string? Normalize(string? value)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        return Kind switch
        {
            SettingKind.Toggle => text.ToLowerInvariant() switch
            {
                "on" or "true" or "1" or "yes" => "on",
                "off" or "false" or "0" or "no" => "off",
                _ => null
            },
            SettingKind.Choice => Choices!.FirstOrDefault(choice => string.Equals(choice, text, StringComparison.OrdinalIgnoreCase)),
            _ => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number >= Min && number <= Max
                ? number.ToString(CultureInfo.InvariantCulture) : null
        };
    }

    /// <summary>What the panel shows for a value.</summary>
    internal string Show(string value) => Label?.Invoke(value) ?? value;
}

/// <summary>Every app setting, in the order the panel lists them.</summary>
internal static class SettingsCatalog
{
    internal const string OverseerGroup = "The Overseer";
    internal const string SessionsGroup = "Sessions";
    internal const string DisplayGroup = "Display";
    internal const string DiagnosticsGroup = "Diagnostics";

    internal const string OverseerEveryWorkspace = "overseer.every-workspace";
    internal const string OverseerMessagesPerSession = "overseer.messages-per-session";
    internal const string SessionIdleMinutes = "sessions.idle-minutes";
    internal const string SessionLongestMinutes = "sessions.longest-minutes";
    internal const string StartDetail = "display.detail";
    internal const string LessMotion = "display.less-motion";
    internal const string MemoryList = "display.memory-list";
    internal const string WriteRunLog = "diagnostics.run-log";

    internal const string Essential = "essential";
    internal const string Full = "full";
    internal const string Rules = "rules";
    internal const string Records = "records";

    internal static IReadOnlyList<SettingDefinition> All { get; } =
    [
        // A setting that grants a permission is the owner's choice in this panel only: no environment variable can set it, so a
        // process environment never records a grant "from your general settings".
        new(OverseerEveryWorkspace, OverseerGroup, "For every workspace: let the Overseer keep sessions going",
            "When a workspace opens with no Overseer permission of its own, it is given one, recorded there as from your general " +
            "settings; you can take it back in that workspace alone. Only you can change this, here.",
            SettingKind.Toggle, "off", null, "When a workspace opens"),
        new(OverseerMessagesPerSession, OverseerGroup, "Messages per session",
            "The most messages the Overseer sends to one session under a permission, each one a turn of that session. " +
            "A permission in force keeps the cap it was given with.",
            SettingKind.Number, OverseerPermissionEvent.DefaultCap.ToString(CultureInfo.InvariantCulture), "CONSTELLATE_OVERSEER_MESSAGES_PER_SESSION",
            "For the next permission you give", Min: OverseerPermissionEvent.MinCap, Max: OverseerPermissionEvent.MaxCap),
        // An owned Claude Code process ends when it has waited this long for a message after its last turn, or at its hard cap
        // (8 December; before, it was stopped after three minutes however active it was). docs/build-authority.md says why.
        new(SessionIdleMinutes, SessionsGroup, "Stop an idle session after (minutes)",
            "A Claude Code process Constellate started is stopped when its last turn ended this many minutes ago and no new " +
            "message came. A kept chat can be resumed, and the message box starts a new session on the task otherwise.",
            SettingKind.Number, "15", "CONSTELLATE_SESSION_IDLE_MINUTES", "For the next session that starts", Min: 1, Max: 240),
        new(SessionLongestMinutes, SessionsGroup, "Longest a session runs (minutes)",
            "A Claude Code process Constellate started is stopped this many minutes after it started, however active it is.",
            SettingKind.Number, "120", "CONSTELLATE_SESSION_LONGEST_MINUTES", "For the next session that starts", Min: 5, Max: 720),
        new(StartDetail, DisplayGroup, "Detail level",
            "Essential keeps warnings, exact words and approval controls; Full detail adds identifiers, audit notes and the limits " +
            "of what the record proves. Every event is kept either way.",
            SettingKind.Choice, Essential, "CONSTELLATE_DETAIL", "At once", [Essential, Full],
            Label: value => value == Full ? "Full detail" : "Essential"),
        new(LessMotion, DisplayGroup, "Less motion",
            "Lines and marks appear without moving; the pulses and the turning ring are left out. The chat jumps to a row without " +
            "scrolling or a glow, and Settings appear and go at once.",
            SettingKind.Toggle, "off", "CONSTELLATE_LESS_MOTION", "At once"),
        // A fresh install opens the Memory list on the rules, where Keep as a personal rule… is (8 December); the Rules and
        // Records button in the Memory view saves your choice here.
        new(MemoryList, DisplayGroup, "Memory list shows",
            "The rules, each with its kind and scope and Keep as a personal rule…, or the graph's records. The Rules and Records " +
            "button of the Memory view changes it too.",
            SettingKind.Choice, Rules, "CONSTELLATE_MEMORY_LIST", "At once", [Rules, Records],
            Label: value => value == Records ? "Records" : "Rules"),
        // CONSTELLATE_LOG names a level (debug, info, warn or off); any of them fixes this setting, off as off, the others as on.
        new(WriteRunLog, DiagnosticsGroup, "Write a run log",
            "One file per run on this machine: startup, Relate, the store, the mind host, the window, sessions and errors, with " +
            "durations. Never a rule's words, chat text, a brief, a key or your name. The newest 20 runs are kept.",
            SettingKind.Toggle, "on", RunLog.LevelVariable, "At once",
            FromEnvironment: value => RunLog.ParseLevel(value) is { } level ? level == RunLogLevel.Off ? "off" : "on" : null)
    ];

    internal static SettingDefinition Get(string key) => All.Single(setting => setting.Key == key);
}

/// <summary>
/// The saved app settings: <c>%LOCALAPPDATA%\Constellate\settings.json</c> on Windows (the platform's per-user data folder
/// elsewhere), holding only the choices you made. An environment variable named by a setting overrides a saved choice, and the
/// panel says so. Unknown keys and values a setting does not take are ignored; a missing or unreadable file means the defaults.
/// </summary>
internal sealed class AppSettings
{
    private readonly string? path;
    private readonly Func<string, string?> environment;
    private readonly Dictionary<string, string> saved = new(StringComparer.Ordinal);

    /// <param name="path">The settings file, or null to keep choices in memory only.</param>
    /// <param name="environment">Reads an environment variable; the process's own when null.</param>
    internal AppSettings(string? path, Func<string, string?>? environment = null)
    {
        this.path = path;
        this.environment = environment ?? Environment.GetEnvironmentVariable;
        if (path is null || !File.Exists(path)) return;
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllBytes(path));
            if (document.RootElement.ValueKind != JsonValueKind.Object) return;
            foreach (var property in document.RootElement.EnumerateObject())
                if (SettingsCatalog.All.FirstOrDefault(setting => setting.Key == property.Name) is { } setting &&
                    property.Value.ValueKind == JsonValueKind.String && setting.Normalize(property.Value.GetString()) is { } value)
                    saved[setting.Key] = value;
                else if (property.Name == WindowPlace.Key) Place = WindowPlace.Read(property.Value);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { saved.Clear(); Place = null; }
    }

    /// <summary>
    /// True for the desktop app's own settings (<see cref="OpenDefault"/>): its windows remember where they were. A test's
    /// settings, a file included, never do, and a headless window never reads or writes the place (MainWindow.WindowPlace.cs).
    /// </summary>
    internal bool RemembersWindow { get; init; }

    /// <summary>Where the window was, and how its right-hand panel was, when it last closed (7 December); null when not saved.
    /// Kept in the same file under "window"; it is not a choice, so Defaults keeps it.</summary>
    internal WindowPlace? Place { get; private set; }

    internal void SetPlace(WindowPlace place)
    {
        if (Place == place) return;
        Place = place;
        Save();
    }

    private static AppSettings? configured;

    /// <summary>
    /// The settings a window uses. The desktop app sets the saved file (<see cref="OpenDefault"/>) once, for all its windows;
    /// otherwise, a test included, each read gives fresh defaults in memory, with no environment override, that write no file
    /// and that no other window shares.
    /// </summary>
    internal static AppSettings Current
    {
        get => Volatile.Read(ref configured) ?? new AppSettings(null, _ => null);
        set => Volatile.Write(ref configured, value);
    }

    internal static string DefaultPath => System.IO.Path.Combine(Platform.Current.AppDataFolder, "Constellate", "settings.json");

    internal static AppSettings OpenDefault() => new(DefaultPath) { RemembersWindow = true };

    /// <summary>The file the choices are saved in, or null when they are kept in memory.</summary>
    internal string? Path => path;

    /// <summary>Raised after a change, with the setting's key, or null after <see cref="Reset"/>.</summary>
    internal event Action<string?>? Changed;

    /// <summary>The environment variable that fixes this setting here, when it is set to a value the setting takes.</summary>
    internal string? OverriddenBy(string key)
    {
        var setting = SettingsCatalog.Get(key);
        return setting.EnvironmentVariable is { } name && setting.FromVariable(environment(name)) is not null ? name : null;
    }

    /// <summary>The value in force: the environment's, else your saved choice, else the default.</summary>
    internal string Value(string key)
    {
        var setting = SettingsCatalog.Get(key);
        if (setting.EnvironmentVariable is { } name && setting.FromVariable(environment(name)) is { } fixedHere) return fixedHere;
        return saved.GetValueOrDefault(key) ?? setting.Default;
    }

    internal bool IsOn(string key) => Value(key) == "on";

    internal int Number(string key) => int.Parse(Value(key), NumberStyles.Integer, CultureInfo.InvariantCulture);

    /// <summary>Your saved choices, by key: only the settings you changed.</summary>
    internal IReadOnlyDictionary<string, string> Saved => saved;

    /// <summary>Saves your choice. A value the setting does not take is refused.</summary>
    internal void Set(string key, string value)
    {
        var normalized = SettingsCatalog.Get(key).Normalize(value) ?? throw new ArgumentException("The setting does not take this value.", nameof(value));
        if (saved.GetValueOrDefault(key) == normalized) return;
        saved[key] = normalized;
        Save();
        // A setting's key and value (on, off, a choice, a number) are never personal.
        RunLog.Info("settings", "changed", "A setting was changed.", ("key", key), ("value", normalized),
            ("overriddenBy", OverriddenBy(key)));
        Changed?.Invoke(key);
    }

    /// <summary>Forgets every saved choice: the defaults again. An environment variable still applies.</summary>
    internal void Reset()
    {
        if (saved.Count == 0) return;
        RunLog.Info("settings", "reset", "Every saved choice was forgotten: the defaults again.", ("keys", string.Join(",", saved.Keys)));
        saved.Clear();
        Save();
        Changed?.Invoke(null);
    }

    private void Save()
    {
        if (path is null) return;
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            var root = new System.Text.Json.Nodes.JsonObject();
            foreach (var setting in SettingsCatalog.All.Where(setting => saved.ContainsKey(setting.Key))) root[setting.Key] = saved[setting.Key];
            if (Place is { } place) root[WindowPlace.Key] = place.ToJson();
            var staged = path + ".saving";
            File.WriteAllText(staged, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            File.Move(staged, path, overwrite: true);
        }
        // A choice that could not be written still applies until the window closes; the next start uses what the file holds.
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }
}
