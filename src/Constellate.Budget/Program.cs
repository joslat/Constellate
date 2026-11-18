using System.Text.Json;
using GitHub.Copilot;

namespace Constellate.Budget;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.FirstOrDefault() == "--read-codex-usage")
        {
            if (args is not ["--read-codex-usage", "--executable", var executable, "--state-directory", var directory] ||
                !Path.IsPathFullyQualified(executable) || !Path.IsPathFullyQualified(directory))
            { await Console.Error.WriteLineAsync("Usage: Constellate.Budget --read-codex-usage --executable ABSOLUTE_NATIVE_PATH --state-directory ABSOLUTE_PRIVATE_PATH"); return 2; }
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            try
            {
                var result = await CodexUsageReader.ReadOwnedAsync(executable, directory, deadline.Token);
                await Console.Error.WriteLineAsync(result.Reading.Available ? "Codex control-only allowance acquired; backend freshness and vendor-internal activity unverified."
                    : "Codex usage unavailable; no allowance values substituted.");
                await Console.Out.WriteLineAsync(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
                return result.Reading.Available ? 0 : 1;
            }
            catch (Exception error) when (error is not OutOfMemoryException) { await Console.Error.WriteLineAsync("codex_usage_not_reported"); return 1; }
        }
        if (args.FirstOrDefault() == "--read-claude-usage")
        {
            if (args is not ["--read-claude-usage", "--executable", var executable, "--state-directory", var directory] ||
                !Path.IsPathFullyQualified(executable) || !Path.IsPathFullyQualified(directory))
            {
                await Console.Error.WriteLineAsync("Usage: Constellate.Budget --read-claude-usage --executable ABSOLUTE_NATIVE_PATH --state-directory ABSOLUTE_PRIVATE_PATH");
                return 2;
            }
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                var result = await ClaudeUsageReader.ReadOwnedAsync(executable, directory, ct: deadline.Token);
                await Console.Error.WriteLineAsync(result.Reading.Available ? "Claude control-only allowance acquired; vendor startup activity and backend freshness unverified."
                    : "Claude usage unavailable; no allowance values substituted.");
                await Console.Out.WriteLineAsync(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
                return result.Reading.Available ? 0 : 1;
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            { await Console.Error.WriteLineAsync("claude_usage_not_reported"); return 1; }
        }
        if (args is not [var mode, "--state-directory", var state] ||
            mode is not ("--read-copilot-quota" or "--read-copilot-quota-strict") || !Path.IsPathFullyQualified(state))
        {
            await Console.Error.WriteLineAsync("Usage: Constellate.Budget --read-copilot-quota|--read-copilot-quota-strict --state-directory ABSOLUTE_PRIVATE_PATH");
            return 2;
        }
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            if (mode == "--read-copilot-quota-strict")
            {
                var strict = await StrictCopilotQuotaReader.ReadOwnedAsync(state, timeout.Token);
                await Console.Error.WriteLineAsync(strict.FieldPresenceVerified
                    ? "Strict quota field presence verified. Account continuity, reset semantics and comparison with Copilot's display remain unverified."
                    : "Strict quota source unavailable; no allowance values were substituted.");
                await Console.Out.WriteLineAsync(JsonSerializer.Serialize(strict, new JsonSerializerOptions { WriteIndented = true }));
                return strict.Available ? 0 : 1;
            }
            Directory.CreateDirectory(state);
            await using var client = new CopilotClient(new CopilotClientOptions
            { BaseDirectory = state, WorkingDirectory = state, UseLoggedInUser = true, LogLevel = CopilotLogLevel.Error });
            await client.StartAsync(timeout.Token);
            var reading = await new CopilotQuotaReader(client).ReadAsync(timeout.Token);
            await Console.Error.WriteLineAsync("Typed SDK diagnostics; wire field presence and account continuity are unverified. No live gauge is established.");
            await Console.Out.WriteLineAsync(JsonSerializer.Serialize(reading, new JsonSerializerOptions { WriteIndented = true }));
            return reading.Available ? 0 : 1;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            await Console.Error.WriteLineAsync("copilot_quota_not_reported");
            return 1;
        }
    }
}
