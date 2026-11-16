using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Constellate.Recorder.Ahp;

/// <summary>The connection token is deliberately absent from public properties and string formatting.</summary>
public sealed class AgentHostEndpoint(string type, int processId, string instanceId, string protocolVersion, string path, string connectionToken)
{
    public string Type { get; } = type;
    public int ProcessId { get; } = processId;
    public string InstanceId { get; } = instanceId;
    public string ProtocolVersion { get; } = SafeProtocolVersion(protocolVersion);
    public string Path { get; } = path;
    internal string ConnectionToken { get; } = connectionToken;
    internal string Identity => $"{Type}\0{ProcessId}\0{InstanceId}";
    internal string EntryName => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Identity))) + ".json";
    public override string ToString() => $"{Type}, PID {ProcessId}, AHP {ProtocolVersion}";

    internal static string SafeProtocolVersion(string? value) =>
        Version.TryParse(value, out var version) && version.Build >= 0 && version.Revision < 0 && version.ToString(3) == value
            ? value : "not reported";
}

/// <summary>Reads the published schema-2 registry without deleting stale entries or modifying VS Code.</summary>
public static class LocalAgentHostRegistry
{
    public static async Task<IReadOnlyList<AgentHostEndpoint>> ReadAsync(
        string userDataDirectory, Func<int, bool>? isAlive = null, CancellationToken ct = default)
    {
        isAlive ??= IsAlive;
        var root = System.IO.Path.Combine(userDataDirectory, "agent-host", "local-endpoint");
        var entries = new Dictionary<string, AgentHostEndpoint>(StringComparer.Ordinal);
        var legacy = System.IO.Path.Combine(root, "metadata.json");
        foreach (var value in await ReadElementsAsync(legacy, array: true, ct))
        {
            var endpoint = Parse(value);
            if (endpoint is not null && isAlive(endpoint.ProcessId)) entries[endpoint.Identity] = endpoint;
        }
        var directory = System.IO.Path.Combine(root, "entries");
        if (Directory.Exists(directory))
            foreach (var file in Directory.EnumerateFiles(directory, "*.json").Order(StringComparer.Ordinal))
                foreach (var value in await ReadElementsAsync(file, array: false, ct))
                {
                    var endpoint = Parse(value);
                    if (endpoint is not null && System.IO.Path.GetFileName(file) == endpoint.EntryName && isAlive(endpoint.ProcessId))
                        entries[endpoint.Identity] = endpoint;
                }
        return entries.Values.OrderBy(entry => entry.Type, StringComparer.Ordinal).ThenBy(entry => entry.ProcessId)
            .ThenBy(entry => entry.InstanceId, StringComparer.Ordinal).ToArray();
    }

    private static async Task<JsonElement[]> ReadElementsAsync(string file, bool array, CancellationToken ct)
    {
        try
        {
            var info = new FileInfo(file);
            if (!info.Exists || info.Length > 1_048_576) return [];
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(file, ct));
            var root = document.RootElement;
            return array ? root.ValueKind == JsonValueKind.Array ? root.EnumerateArray().Select(item => item.Clone()).ToArray() : []
                : [root.Clone()];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { return []; }
    }

    private static AgentHostEndpoint? Parse(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty("schemaVersion", out var schema) ||
            schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var version) || version != 2 ||
            !value.TryGetProperty("pid", out var pid) || pid.ValueKind != JsonValueKind.Number ||
            !pid.TryGetInt32(out var processId) || processId <= 0 ||
            !Text(value, "type", out var type) || type is not ("editor" or "standalone") ||
            !Text(value, "instanceId", out var instance) || !Text(value, "protocolVersion", out var protocol) ||
            !Text(value, "connectionToken", out var token) || !value.TryGetProperty("endpoint", out var address) ||
            !Text(address, "type", out var transport) || transport != "socket" || !Text(address, "path", out var path)) return null;
        if (!(path.StartsWith(@"\\.\pipe\", StringComparison.Ordinal) || System.IO.Path.IsPathFullyQualified(path))) return null;
        return new AgentHostEndpoint(type, processId, instance, protocol, path, token);
    }

    private static bool Text(JsonElement value, string name, out string text)
    {
        text = "";
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(name, out var member) || member.ValueKind != JsonValueKind.String) return false;
        text = member.GetString()!;
        return !string.IsNullOrWhiteSpace(text) && text.Length <= 4096;
    }

    private static bool IsAlive(int processId)
    {
        try { using var process = Process.GetProcessById(processId); return !process.HasExited; }
        catch (ArgumentException) { return false; }
        catch (InvalidOperationException) { return false; }
        catch (System.ComponentModel.Win32Exception) { return true; }
    }
}
