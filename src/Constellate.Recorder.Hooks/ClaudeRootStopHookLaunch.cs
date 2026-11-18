using System.Text.Json;
using System.Text.Json.Serialization;

namespace Constellate.Recorder.Hooks;

/// <summary>Private opt-in Stop overlay. The trusted owner supplies its explicit strict MCP configuration separately.</summary>
public sealed class ClaudeRootStopHookLaunch
{
    public string Directory { get; }
    public string ConfigurationPath => Path.Combine(Directory, "root-stop.json");
    public string SettingsPath => Path.Combine(Directory, "settings.json");
    public IReadOnlyList<string> IsolationArguments => ["--setting-sources", "", "--settings", SettingsPath, "--tools", ""];
    private ClaudeRootStopHookLaunch(string directory) => Directory = directory;

    public static async Task<ClaudeRootStopHookLaunch> PrepareAsync(string privateParent, string dotnetExecutable, string hooksAssembly,
        ClaudeRootStopHookBinding binding, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(binding); binding.Validate();
        foreach (var path in new[] { privateParent, dotnetExecutable, hooksAssembly })
            if (!Path.IsPathFullyQualified(path) || path.Any(char.IsControl) || path.Contains("${", StringComparison.Ordinal)) throw ClaudeRootStopHook.Invalid();
        foreach (var file in new[] { dotnetExecutable, hooksAssembly })
            if (!File.Exists(file) || Path.GetExtension(file).Equals(".cmd", StringComparison.OrdinalIgnoreCase) || Path.GetExtension(file).Equals(".bat", StringComparison.OrdinalIgnoreCase))
                throw ClaudeRootStopHook.Invalid();
        ClaudeSubagentHookFiles.RequireDirectory(privateParent);
        var directory = Path.Combine(privateParent, "claude-root-stop-" + Guid.NewGuid().ToString("N")); ClaudeSubagentHookFiles.CreateDirectory(directory);
        var launch = new ClaudeRootStopHookLaunch(directory);
        await ClaudeSubagentHookFiles.WriteNewAsync(launch.ConfigurationPath, JsonSerializer.SerializeToUtf8Bytes(new Configuration(1, binding), Options), ct);
        var handler = new { type = "command", command = dotnetExecutable, args = new[] { hooksAssembly, "claude-root-stop-hook", "--config", launch.ConfigurationPath }, timeout = 20 };
        await ClaudeSubagentHookFiles.WriteNewAsync(launch.SettingsPath, JsonSerializer.SerializeToUtf8Bytes(new
        {
            disableAllHooks = false, enabledPlugins = new Dictionary<string, bool>(), autoMemoryEnabled = false,
            hooks = new { Stop = new[] { new { hooks = new[] { handler } } } },
            permissions = new { blockReadsOutsideWorkingDirectories = true, blockWritesOutsideWorkingDirectories = true, denyInsteadOfPrompting = true }
        }), ct);
        return launch;
    }
    internal static async Task<ClaudeRootStopHook> OpenAsync(string path, CancellationToken ct)
    {
        var bytes = await ClaudeSubagentHookFiles.ReadAsync(path, ct);
        using var document = JsonDocument.Parse(bytes); CliJson.RejectDuplicates(document.RootElement);
        var configuration = document.RootElement.Deserialize<Configuration>(Options) ?? throw ClaudeRootStopHook.Invalid();
        if (configuration.Version != 1 || configuration.Binding is null) throw ClaudeRootStopHook.Invalid();
        return new(configuration.Binding);
    }
    private static readonly JsonSerializerOptions Options = new() { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
    private sealed record Configuration(int Version, ClaudeRootStopHookBinding Binding);
    public override string ToString() => "One private opt-in Claude root Stop overlay";
}
