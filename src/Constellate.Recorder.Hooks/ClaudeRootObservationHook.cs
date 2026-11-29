using System.Text.Json;

namespace Constellate.Recorder.Hooks;

/// <summary>Observer only: stages bounded original stdin privately; no Host credentials, stdout or native decision.</summary>
internal static class ClaudeRootObservationHook
{
    internal static async Task<int> MainAsync(string[] args)
    {
        try { ClaudeFileHook.ClearInheritedEnvironment(); }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException) { return 0; }
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15)); ClaudeRootHookConfiguration? config = null;
        try
        {
            if (args is not ["claude-root-observation-hook", "--config", _]) return 0;
            config = await ClaudeRootHookFiles.ConfigurationAsync(args[2], timeout.Token);
            if (!ClaudeFileCaptureFiles.Same(typeof(ClaudeRootObservationHook).Assembly.Location, Path.Combine(config.HelperDirectory, "Constellate.Recorder.Hooks.dll"))) throw ClaudeRootHookObservation.Invalid();
            var receivedAt = DateTimeOffset.UtcNow;
            using var input = Console.OpenStandardInput(); using var original = new MemoryStream(); var buffer = new byte[8192]; int read;
            while ((read = await input.ReadAsync(buffer, timeout.Token)) != 0)
            {
                if (original.Length + read > 262144) throw ClaudeRootHookObservation.Invalid();
                await original.WriteAsync(buffer.AsMemory(0, read), timeout.Token);
            }
            var bytes = original.ToArray(); _ = ClaudeRootHookObservation.Parse(bytes, config.Checkout);
            await using var gate = await ClaudeFileCaptureFiles.LockAsync(config.Directory, timeout.Token);
            var closed = Path.Combine(config.Directory, "capture.closed");
            if (Path.Exists(closed))
            {
                if (!(await ClaudeFileCaptureFiles.ReadPrivateAsync(closed, 16, timeout.Token)).AsSpan().SequenceEqual("closed"u8)) throw ClaudeRootHookObservation.Invalid();
                return 0;
            }
            if (Path.Exists(Path.Combine(config.Directory, "capture.failed"))) throw ClaudeRootHookObservation.Invalid();
            var previous = await ClaudeRootHookFiles.ReadAsync(config, timeout.Token);
            var ordinal = previous.Count + 1; if (ordinal > 256) throw ClaudeRootHookObservation.Invalid();
            var prefix = ordinal.ToString("D8", System.Globalization.CultureInfo.InvariantCulture);
            var row = new ClaudeRootHookCandidate(1, config.Run, ordinal, receivedAt,
                previous.Count == 0 ? null : ClaudeFileCaptureFiles.Digest(previous[^1].Descriptor), ClaudeFileCaptureFiles.Digest(bytes), bytes.Length);
            var directory = Path.Combine(config.Directory, "candidates");
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(directory, prefix + ".bytes"), bytes, timeout.Token);
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(directory, prefix + ".json"), JsonSerializer.SerializeToUtf8Bytes(row, ClaudeRootHookFiles.Json), timeout.Token);
        }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException)
        {
            if (config is not null)
                try
                {
                    var path = Path.Combine(config.Directory, "capture.failed");
                    if (!Path.Exists(path)) await ClaudeSubagentHookFiles.WriteNewAsync(path, "unconfirmed"u8.ToArray(), CancellationToken.None);
                }
                catch (Exception markerError) when (markerError is not OutOfMemoryException and not StackOverflowException) { }
        }
        return 0;
    }
}
