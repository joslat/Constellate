using System.Diagnostics;
using System.Text;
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
        Process? child = null; Task? exit = null; Task? stderr = null; Task<ClaudeUsageResult>? stdout = null;
        ClaudeUsageResult? reading = null; var started = false; var forced = false; var settled = false;
        try
        {
            Directory.CreateDirectory(privateStateDirectory);
            var cwd = Path.Combine(privateStateDirectory, "claude-usage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cwd);
            var settings = Path.Combine(cwd, "settings.json");
            await using (var file = new FileStream(settings, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await file.WriteAsync("{\"disableAllHooks\":true,\"enabledPlugins\":{},\"autoMemoryEnabled\":false}"u8.ToArray(), bounded.Token);
            var start = new ProcessStartInfo(executable) { WorkingDirectory = cwd, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false),
                StandardOutputEncoding = new UTF8Encoding(false, true), StandardErrorEncoding = new UTF8Encoding(false, true) };
            foreach (var value in executablePrefix) start.ArgumentList.Add(value);
            foreach (var value in new[] { "--print", "--verbose", "--input-format", "stream-json", "--output-format", "stream-json",
                "--no-session-persistence", "--safe-mode", "--setting-sources", "", "--settings", settings, "--tools", "",
                "--strict-mcp-config", "--mcp-config", "{\"mcpServers\":{}}", "--disable-slash-commands", "--no-chrome", "--permission-prompts", "none" })
                start.ArgumentList.Add(value);
            child = new Process { StartInfo = start };
            RequireAcquisitionBudget();
            if (!child.Start()) throw new IOException("Owned usage process did not start.");
            started = true;
            exit = child.WaitForExitAsync(); // Keep the exact original process and wait through cleanup.
            RequireAcquisitionBudget(); // Synchronous OS launch cannot be preempted; reject a late launch before control I/O.
            stderr = DrainErrors(child.StandardError);
            stdout = ReadProtocol(child.StandardOutput, child.StandardInput, clock, RequireAcquisitionBudget, bounded.Token);
            await Task.WhenAll(stdout, stderr, exit).WaitAsync(bounded.Token);
            RequireAcquisitionBudget(); // An already completed await does not itself enforce the cancellation deadline.
            reading = await stdout;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { /* Only fixed lifecycle facts leave this boundary; never native diagnostics or identity. */ }
        finally
        {
            if (started)
            {
                try { child!.StandardInput.Close(); } catch (Exception error) when (error is not OutOfMemoryException) { }
                var original = Task.WhenAll(exit!, (Task?)stdout ?? Task.CompletedTask, stderr ?? Task.CompletedTask);
                try { await original.WaitAsync(closeGrace); }
                catch (Exception error) when (error is not OutOfMemoryException)
                {
                    try { if (!child!.HasExited) { forced = true; child.Kill(entireProcessTree: true); } }
                    catch (Exception failure) when (failure is not OutOfMemoryException) { }
                    // Closing our handles settles readers even if a descendant retained an inherited pipe.
                    try { child!.StandardOutput.Dispose(); } catch (Exception failure) when (failure is not OutOfMemoryException) { }
                    try { child!.StandardError.Dispose(); } catch (Exception failure) when (failure is not OutOfMemoryException) { }
                    try { await original; } catch (Exception failure) when (failure is not OutOfMemoryException) { }
                }
                settled = exit!.IsCompletedSuccessfully && stdout?.IsCompleted is true && stderr?.IsCompleted is true;
            }
        }
        var exited = started && exit!.IsCompletedSuccessfully;
        int? numericExit = exited ? child!.ExitCode : null;
        var pipesClosed = stdout?.IsCompleted is true && stderr?.IsCompleted is true;
        var result = !bounded.IsCancellationRequested && clock.GetElapsedTime(observedFrom) < deadline &&
            settled && !forced && numericExit == 0 && stdout!.IsCompletedSuccessfully && stderr!.IsCompletedSuccessfully && reading is not null
            ? reading : ClaudeUsageJson.Unavailable(clock.GetUtcNow());
        child?.Dispose();
        ct.ThrowIfCancellationRequested();
        return result with { ProcessStarted = started, ProcessExited = exited, PipesClosed = pipesClosed, ExitCode = numericExit, ForcedTermination = forced };
    }

    private static async Task<ClaudeUsageResult> ReadProtocol(StreamReader output, StreamWriter input, TimeProvider clock, Action requireBudget, CancellationToken ct)
    {
        var lines = new BoundedLines(output);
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

    private static async Task DrainErrors(StreamReader reader)
    {
        var buffer = new char[4096]; var total = 0; int read;
        while ((read = await reader.ReadAsync(buffer)) != 0)
            if ((total += read) > 65_536) throw new InvalidDataException("Owned usage diagnostics exceeded their bound.");
    }

    private sealed class BoundedLines(StreamReader reader)
    {
        private int total; private int count;
        internal async Task<JsonElement?> Read(CancellationToken ct)
        {
            var line = new StringBuilder(); var one = new char[1];
            while (true)
            {
                var read = await reader.ReadAsync(one.AsMemory(), ct);
                if (read == 0) { if (line.Length != 0) ClaudeUsageJson.Invalid(); return null; }
                if (++total > 262_144 || line.Length >= 65_536) ClaudeUsageJson.Invalid();
                if (one[0] == '\n') break;
                line.Append(one[0]);
            }
            if (++count > 128) ClaudeUsageJson.Invalid();
            using var document = JsonDocument.Parse(line.ToString(), new JsonDocumentOptions { MaxDepth = 16 });
            QuotaJson.ValidateStructure(document.RootElement);
            return document.RootElement.Clone();
        }
    }
}
