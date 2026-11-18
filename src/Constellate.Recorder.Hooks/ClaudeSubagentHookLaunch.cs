using System.Text.Json;
using System.Text.Json.Serialization;

namespace Constellate.Recorder.Hooks;

/// <summary>A separate opt-in overlay; never amends the checkpoint launcher or an existing user settings file.</summary>
public sealed class ClaudeSubagentHookLaunch
{
    public string Directory { get; }
    public string ConfigurationPath => Path.Combine(Directory, "observer.json");
    public string SettingsPath => Path.Combine(Directory, "settings.json");
    public string McpConfigurationPath => Path.Combine(Directory, "mcp.json");
    // Parent built-in availability is Agent-only; allowedTools would only change permission prompts.
    // Native qualification must use a fixed custom child with tools: [] and bounded turns;
    // arbitrary built-in/custom child confinement is not established by these launch arguments.
    public IReadOnlyList<string> IsolationArguments => ["--setting-sources", "", "--settings", SettingsPath,
        "--strict-mcp-config", "--mcp-config", McpConfigurationPath, "--tools", "Agent"];

    private ClaudeSubagentHookLaunch(string directory) => Directory = directory;

    public static async Task<ClaudeSubagentHookLaunch> PrepareAsync(string privateParent, string dotnetExecutable,
        string hooksAssembly, ClaudeSubagentHookBinding binding, CancellationToken ct = default)
    {
        binding.Validate();
        foreach (var path in new[] { privateParent, dotnetExecutable, hooksAssembly })
            if (!Path.IsPathFullyQualified(path) || path.Any(char.IsControl) || path.Contains("${", StringComparison.Ordinal))
                throw ClaudeSubagentHook.Invalid();
        foreach (var path in new[] { dotnetExecutable, hooksAssembly })
            if (!Path.IsPathFullyQualified(path) || !File.Exists(path) || Path.GetExtension(path).Equals(".cmd", StringComparison.OrdinalIgnoreCase) ||
                Path.GetExtension(path).Equals(".bat", StringComparison.OrdinalIgnoreCase)) throw ClaudeSubagentHook.Invalid();
        ClaudeSubagentHookFiles.RequireDirectory(privateParent);
        var root = Path.Combine(privateParent, "claude-subagent-observer-" + Guid.NewGuid().ToString("N"));
        ClaudeSubagentHookFiles.CreateDirectory(root);
        var launch = new ClaudeSubagentHookLaunch(root);
        var outbox = Path.Combine(root, "outbox"); ClaudeSubagentHookFiles.CreateDirectory(outbox);
        await ClaudeSubagentHookFiles.WriteNewAsync(launch.ConfigurationPath, JsonSerializer.SerializeToUtf8Bytes(
            new Configuration(1, binding, outbox), SceneEventOptions), ct);
        var handler = new { type = "command", command = dotnetExecutable,
            args = new[] { hooksAssembly, "claude-subagent-hook", "--config", launch.ConfigurationPath }, timeout = 20 };
        var hooks = new Dictionary<string, object>
        {
            ["SubagentStart"] = new[] { new { matcher = "*", hooks = new[] { handler } } },
            ["SubagentStop"] = new[] { new { matcher = "*", hooks = new[] { handler } } }
        };
        await ClaudeSubagentHookFiles.WriteNewAsync(launch.SettingsPath, JsonSerializer.SerializeToUtf8Bytes(new
        {
            disableAllHooks = false, enabledPlugins = new Dictionary<string, bool>(), autoMemoryEnabled = false, hooks,
            permissions = new { blockReadsOutsideWorkingDirectories = true, blockWritesOutsideWorkingDirectories = true,
                denyInsteadOfPrompting = true, deny = new[] { "Read(" + root.Replace('\\', '/') + "/**)", "Edit(" + root.Replace('\\', '/') + "/**)" } }
        }), ct);
        await ClaudeSubagentHookFiles.WriteNewAsync(launch.McpConfigurationPath, "{\"mcpServers\":{}}"u8.ToArray(), ct);
        return launch;
    }

    internal static async Task<ClaudeSubagentHook> OpenAsync(string configPath, CancellationToken ct)
    {
        var bytes = await ClaudeSubagentHookFiles.ReadAsync(configPath, ct);
        using var document = JsonDocument.Parse(bytes); CliJson.RejectDuplicates(document.RootElement);
        var config = document.RootElement.Deserialize<Configuration>(SceneEventOptions) ?? throw ClaudeSubagentHook.Invalid();
        if (config.Version != 1 || config.Binding is null || Path.GetDirectoryName(Path.GetFullPath(configPath)) != Path.GetDirectoryName(Path.GetFullPath(config.OutboxDirectory)))
            throw ClaudeSubagentHook.Invalid();
        return new(config.Binding, config.OutboxDirectory);
    }
    private static readonly JsonSerializerOptions SceneEventOptions = new() { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
    private sealed record Configuration(int Version, ClaudeSubagentHookBinding Binding, string OutboxDirectory);
    public override string ToString() => "One private opt-in subagent hook overlay";
}
