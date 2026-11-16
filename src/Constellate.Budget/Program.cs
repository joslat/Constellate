using System.Text.Json;
using GitHub.Copilot;

namespace Constellate.Budget;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args is not ["--read-copilot-quota", "--state-directory", var state] || !Path.IsPathFullyQualified(state))
        {
            await Console.Error.WriteLineAsync("Usage: Constellate.Budget --read-copilot-quota --state-directory ABSOLUTE_PRIVATE_PATH");
            return 2;
        }
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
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
