using System.Text.Json;

namespace Constellate.Budget;

/// <summary>One owned control-only usage read. No user message, inference, tool, login or retry route.</summary>
public static class ClaudeUsageReader
{
    public static Task<ClaudeUsageResult> ReadOwnedAsync(string executable, string privateStateDirectory,
        IReadOnlyList<string>? executablePrefix = null, CancellationToken ct = default) =>
        ReadOwnedAsync(executable, privateStateDirectory, executablePrefix ?? [], TimeProvider.System, ct,
            TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(2));

    internal static async Task<ClaudeUsageResult> ReadOwnedAsync(string executable, string privateStateDirectory,
        IReadOnlyList<string> executablePrefix, TimeProvider clock, CancellationToken ct, TimeSpan deadline, TimeSpan closeGrace)
    {
        if (!Path.IsPathFullyQualified(executable) || !Path.IsPathFullyQualified(privateStateDirectory))
            throw new ArgumentException("Absolute executable and private state paths are required.");
        if (executablePrefix.Count > 16 || executablePrefix.Any(value => value is null || value.Length > 4096 || value.Contains('\0')) ||
            deadline <= TimeSpan.Zero || closeGrace <= TimeSpan.Zero) throw new ArgumentException("Invalid owned usage launch options.");
        ct.ThrowIfCancellationRequested();
        var observedFrom = clock.GetTimestamp();
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bounded.CancelAfter(deadline);
        void RequireAcquisitionBudget()
        {
            bounded.Token.ThrowIfCancellationRequested();
            if (clock.GetElapsedTime(observedFrom) >= deadline) throw new TimeoutException("Owned usage acquisition deadline expired.");
        }
        OwnedUsageExit<ClaudeUsageResult>? owned = null;
        try
        {
            Directory.CreateDirectory(privateStateDirectory);
            var cwd = Path.Combine(privateStateDirectory, "claude-usage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cwd);
            var settings = Path.Combine(cwd, "settings.json");
            await using (var file = new FileStream(settings, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await file.WriteAsync("{\"disableAllHooks\":true,\"enabledPlugins\":{},\"autoMemoryEnabled\":false}"u8.ToArray(), bounded.Token);
            var start = OwnedUsageProcess.StartInfo(executable, cwd, executablePrefix,
                ["--print", "--verbose", "--input-format", "stream-json", "--output-format", "stream-json",
                 "--no-session-persistence", "--safe-mode", "--setting-sources", "", "--settings", settings, "--tools", "",
                 "--strict-mcp-config", "--mcp-config", "{\"mcpServers\":{}}", "--disable-slash-commands", "--no-chrome", "--permission-prompts", "none"]);
            owned = await OwnedUsageProcess.Run(start, (output, input) => ReadProtocol(output, input, clock, RequireAcquisitionBudget, bounded.Token),
                RequireAcquisitionBudget, bounded.Token, closeGrace);
        }
        catch (Exception error) when (error is not OutOfMemoryException) { }
        var result = !bounded.IsCancellationRequested && clock.GetElapsedTime(observedFrom) < deadline && owned?.Value is { } reading
            ? reading : ClaudeUsageJson.Unavailable(clock.GetUtcNow());
        ct.ThrowIfCancellationRequested();
        return result with { ProcessStarted = owned?.Started ?? false, ProcessExited = owned?.Exited ?? false,
            PipesClosed = owned?.PipesClosed ?? false, ExitCode = owned?.ExitCode, ForcedTermination = owned?.ForcedTermination ?? false };
    }
    private static async Task<ClaudeUsageResult> ReadProtocol(StreamReader output, StreamWriter input, TimeProvider clock, Action requireBudget, CancellationToken ct)
    {
        var lines = new UsageJsonLines(output);
        await Send("constellate-initialize", new { subtype = "initialize", hooks = new { }, sdkMcpServers = Array.Empty<string>() });
        var initialized = await Reply("constellate-initialize");
        ClaudeUsageResult result;
        if (ClaudeUsageJson.SubscriptionAccount(initialized))
        {
            await Send("constellate-usage", new { subtype = "get_usage", skip_behaviors = true });
            result = ClaudeUsageJson.Parse(await Reply("constellate-usage"), clock.GetUtcNow());
        }
        else result = ClaudeUsageJson.Unavailable(clock.GetUtcNow());
        input.Close(); // EOF, not an undocumented shutdown request or a graceful-ACK claim.
        while (await lines.Read(ct) is { } trailing) Metadata(trailing);
        return result;

        async Task Send(string id, object request)
        {
            requireBudget();
            await input.WriteLineAsync(JsonSerializer.Serialize(new { type = "control_request", request_id = id, request }).AsMemory(), ct);
            await input.FlushAsync(ct);
            requireBudget();
        }
        async Task<JsonElement> Reply(string id)
        {
            while (await lines.Read(ct) is { } message)
            {
                if (ClaudeUsageJson.Member(message, "type", JsonValueKind.String).GetString() != "control_response") { Metadata(message); continue; }
                var response = ClaudeUsageJson.Member(message, "response", JsonValueKind.Object);
                if (ClaudeUsageJson.Member(response, "request_id", JsonValueKind.String).GetString() != id ||
                    ClaudeUsageJson.Member(response, "subtype", JsonValueKind.String).GetString() != "success") ClaudeUsageJson.Invalid();
                return ClaudeUsageJson.Member(response, "response", JsonValueKind.Object);
            }
            ClaudeUsageJson.Invalid(); return default;
        }
    }

    private static void Metadata(JsonElement message)
    {
        var type = ClaudeUsageJson.Member(message, "type", JsonValueKind.String).GetString();
        if (type == "keep_alive") return;
        if (type != "system") ClaudeUsageJson.Invalid();
        var subtype = ClaudeUsageJson.Member(message, "subtype", JsonValueKind.String).GetString();
        if (subtype is not ("init" or "hook_started" or "hook_progress" or "hook_response")) ClaudeUsageJson.Invalid();
        if (subtype == "init")
            foreach (var name in new[] { "tools", "mcp_servers" })
                if (message.TryGetProperty(name, out var entries) && (entries.ValueKind != JsonValueKind.Array || entries.GetArrayLength() != 0)) ClaudeUsageJson.Invalid();
    }

}
