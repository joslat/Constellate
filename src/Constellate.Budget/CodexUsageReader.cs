using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Constellate.Budget;

/// <summary>Owned MCP metadata, effective-policy verification, then one usage read; no model/login/tool route.</summary>
public static class CodexUsageReader
{
    internal static readonly string[] DisabledFeatures = ["apps", "plugins", "hooks", "multi_agent", "memories", "shell_tool", "view_image", "goals"];

    public static Task<CodexUsageResult> ReadOwnedAsync(string executable, string privateStateDirectory, CancellationToken ct = default) =>
        ReadOwnedAsync(executable, privateStateDirectory, [], TimeProvider.System, ct, TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(2));

    internal static async Task<CodexUsageResult> ReadOwnedAsync(string executable, string privateStateDirectory,
        IReadOnlyList<string> fixturePrefix, TimeProvider clock, CancellationToken ct, TimeSpan deadline, TimeSpan closeGrace)
    {
        if (!Path.IsPathFullyQualified(executable) || !Path.IsPathFullyQualified(privateStateDirectory))
            throw new ArgumentException("Absolute native executable and private state paths are required.");
        if (deadline <= TimeSpan.Zero || closeGrace <= TimeSpan.Zero) throw new ArgumentException("Invalid usage deadline.");
        ct.ThrowIfCancellationRequested();
        var began = clock.GetTimestamp(); using var bounded = CancellationTokenSource.CreateLinkedTokenSource(ct); bounded.CancelAfter(deadline);
        void Guard()
        {
            bounded.Token.ThrowIfCancellationRequested();
            if (clock.GetElapsedTime(began) >= deadline) throw new TimeoutException("Owned usage acquisition deadline expired.");
        }
        OwnedUsageExit<IReadOnlyList<string>>? inventory = null; OwnedUsageExit<CodexUsageResult>? usage = null;
        CodexUsageResult? result = null;
        try
        {
            var physicalState = OutsideCheckout(privateStateDirectory);
            Directory.CreateDirectory(physicalState);
            var cwd = Path.Combine(physicalState, "codex-usage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cwd); Guard();
            var policyArguments = DisabledFeatures.Select(feature => "features." + feature + "=false")
                .Concat(["web_search=\"disabled\"", "analytics.enabled=false", "skills.bundled.enabled=false", "project_doc_max_bytes=0"])
                .SelectMany(value => new[] { "-c", value }).ToArray();
            inventory = await OwnedUsageProcess.Run(OwnedUsageProcess.StartInfo(executable, cwd, fixturePrefix, new[] { "mcp", "list", "--json" }.Concat(policyArguments)),
                (output, input) => Inventory(output, input, bounded.Token), Guard, bounded.Token, closeGrace);
            Guard();
            if (inventory.Value is { } names)
            {
                var arguments = new List<string> { "app-server", "--listen", "stdio://" };
                arguments.AddRange(policyArguments);
                arguments.Add("-c"); arguments.Add("mcp_servers={" + string.Join(",", names.Select(name => TomlString(name) + "={enabled=false}")) + "}");
                usage = await OwnedUsageProcess.Run(OwnedUsageProcess.StartInfo(executable, cwd, fixturePrefix, arguments),
                    (output, input) => Exchange(output, input, names, cwd, clock, Guard, bounded.Token), Guard, bounded.Token, closeGrace);
                result = usage.Value;
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException) { }
        if (bounded.IsCancellationRequested || clock.GetElapsedTime(began) >= deadline) result = null;
        ct.ThrowIfCancellationRequested();
        return (result ?? CodexUsageJson.Unavailable(clock.GetUtcNow())) with { InventoryProcess = Facts(inventory), UsageProcess = Facts(usage) };
    }

    private static CodexProcessFacts? Facts<T>(OwnedUsageExit<T>? exit) where T : class => exit is null ? null :
        new(exit.Started, exit.Exited, exit.PipesClosed, exit.ExitCode, exit.ForcedTermination);

    private static string OutsideCheckout(string directory)
    {
        var physical = ResolvePhysical(directory);
        for (var ancestor = new DirectoryInfo(physical); ancestor is not null; ancestor = ancestor.Parent)
        {
            if (File.Exists(Path.Combine(ancestor.FullName, ".git")) || Directory.Exists(Path.Combine(ancestor.FullName, ".git")))
                throw new IOException("A private physical cwd outside Git checkouts is required.");
        }
        return physical;
    }

    private static string ResolvePhysical(string path, int links = 0)
    {
        if (links > 40) throw new IOException("Cannot resolve private directory aliases.");
        var full = Path.GetFullPath(path); var resolved = Path.GetPathRoot(full)!;
        foreach (var segment in full[resolved.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
        {
            var directory = new DirectoryInfo(Path.Combine(resolved, segment));
            resolved = directory.Exists && (directory.Attributes & FileAttributes.ReparsePoint) != 0
                ? ResolvePhysical(directory.ResolveLinkTarget(returnFinalTarget: true)?.FullName
                    ?? throw new IOException("Cannot resolve private directory aliases."), links + 1)
                : directory.FullName;
        }
        return resolved;
    }

    private static async Task<IReadOnlyList<string>> Inventory(StreamReader output, StreamWriter input, CancellationToken ct)
    {
        input.Close(); var text = new StringBuilder(); var buffer = new char[4096]; int read;
        while ((read = await output.ReadAsync(buffer.AsMemory(), ct)) != 0)
        { if (text.Length + read > 262_144) CodexUsageJson.Invalid(); text.Append(buffer, 0, read); }
        using var document = JsonDocument.Parse(text.ToString(), new JsonDocumentOptions { MaxDepth = 16 });
        QuotaJson.ValidateStructure(document.RootElement);
        if (document.RootElement.ValueKind != JsonValueKind.Array || document.RootElement.GetArrayLength() > 32) CodexUsageJson.Invalid();
        var names = new List<string>(); var unique = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in document.RootElement.EnumerateArray())
        {
            var name = CodexUsageJson.Member(item, "name", JsonValueKind.String).GetString()!;
            if (string.IsNullOrEmpty(name) || name.Length > 256 || !unique.Add(name)) CodexUsageJson.Invalid();
            _ = TomlString(name); // Validate Unicode scalars before any launch argument is constructed.
            if (CodexUsageJson.Member(item, "enabled").ValueKind is not (JsonValueKind.True or JsonValueKind.False)) CodexUsageJson.Invalid();
            names.Add(name); // Transport, environment and header fields are neither read nor retained.
        }
        return names.AsReadOnly();
    }

    internal static string TomlString(string value)
    {
        var text = new StringBuilder("\""); var span = value.AsSpan();
        while (!span.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(span, out var rune, out var consumed) != OperationStatus.Done) CodexUsageJson.Invalid();
            var code = rune.Value;
            if (code is '"' or '\\') text.Append('\\').Append((char)code);
            else if (code is >= 0x20 and <= 0x7e) text.Append((char)code);
            else text.Append(code <= 0xffff ? "\\u" : "\\U").Append(code.ToString(code <= 0xffff ? "X4" : "X8", CultureInfo.InvariantCulture));
            span = span[consumed..];
        }
        return text.Append('"').ToString();
    }

    private static async Task<CodexUsageResult> Exchange(StreamReader output, StreamWriter input, IReadOnlyList<string> names,
        string cwd, TimeProvider clock, Action guard, CancellationToken ct)
    {
        var lines = new UsageJsonLines(output);
        await Send(new { method = "initialize", id = 1, @params = new { clientInfo = new { name = "constellate_budget", version = "1" },
            capabilities = new { experimentalApi = true, explicitGatewayOauth = true } } });
        _ = await Reply(1);
        await Send(new { method = "initialized", @params = new { } });
        await Send(new { method = "config/read", id = 2, @params = new { cwd, includeLayers = false } });
        VerifyConfiguration(await Reply(2), names);
        await Send(new { method = "account/rateLimits/read", id = 3, @params = new { supportsLunaReserve = false } });
        var result = CodexUsageJson.Parse(await Reply(3), clock.GetUtcNow());
        input.Close();
        while (await lines.Read(ct) is { } trailing) Notification(trailing);
        return result;

        async Task Send(object request)
        { guard(); await input.WriteLineAsync(JsonSerializer.Serialize(request).AsMemory(), ct); await input.FlushAsync(ct); guard(); }
        async Task<JsonElement> Reply(int id)
        {
            while (await lines.Read(ct) is { } response)
            {
                if (response.TryGetProperty("method", out _)) { Notification(response); continue; }
                if (CodexUsageJson.Member(response, "id").ValueKind != JsonValueKind.Number || response.GetProperty("id").GetRawText() != id.ToString(CultureInfo.InvariantCulture) ||
                    response.TryGetProperty("error", out _)) CodexUsageJson.Invalid();
                return CodexUsageJson.Member(response, "result", JsonValueKind.Object);
            }
            CodexUsageJson.Invalid(); return default;
        }
    }

    private static void Notification(JsonElement value)
    {
        // Discard passive metadata only; it never supplies or updates an allowance snapshot.
        if (value.TryGetProperty("id", out _) || CodexUsageJson.Member(value, "method", JsonValueKind.String).GetString() is not
            ("remoteControl/status/changed" or "account/updated" or "account/rateLimits/updated") ||
            CodexUsageJson.Member(value, "params").ValueKind != JsonValueKind.Object)
            CodexUsageJson.Invalid();
    }

    private static void VerifyConfiguration(JsonElement result, IReadOnlyList<string> names)
    {
        var config = CodexUsageJson.Member(result, "config", JsonValueKind.Object);
        var servers = CodexUsageJson.Member(config, "mcp_servers", JsonValueKind.Object);
        var keys = servers.EnumerateObject().Select(entry => entry.Name).ToArray();
        if (!keys.Order(StringComparer.Ordinal).SequenceEqual(names.Order(StringComparer.Ordinal))) CodexUsageJson.Invalid();
        foreach (var entry in servers.EnumerateObject())
            if (CodexUsageJson.Member(entry.Value, "enabled").ValueKind != JsonValueKind.False) CodexUsageJson.Invalid();
        var features = CodexUsageJson.Member(config, "features", JsonValueKind.Object);
        foreach (var feature in DisabledFeatures) if (CodexUsageJson.Member(features, feature).ValueKind != JsonValueKind.False) CodexUsageJson.Invalid();
        if (CodexUsageJson.Member(config, "web_search", JsonValueKind.String).GetString() != "disabled" ||
            CodexUsageJson.Member(CodexUsageJson.Member(config, "analytics"), "enabled").ValueKind != JsonValueKind.False ||
            CodexUsageJson.Member(CodexUsageJson.Member(CodexUsageJson.Member(config, "skills"), "bundled"), "enabled").ValueKind != JsonValueKind.False ||
            CodexUsageJson.Member(config, "project_doc_max_bytes").GetRawText() != "0") CodexUsageJson.Invalid();
    }
}
