using System.Diagnostics;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Consumes only this launch's private CO3 producer signals; never adopts a process by name.</summary>
internal static class CliBridgeObserver
{
    internal static Task<ClaudeBridgeExitFacts> ObserveAsync(ClaudeBridgeScope scope, CancellationToken ct) => ObserveAsync(scope, ct, null, TimeSpan.FromSeconds(2));

    internal static async Task<ClaudeBridgeExitFacts> ObserveAsync(ClaudeBridgeScope scope, CancellationToken ct, Action? identityBound, TimeSpan exitObservation)
    {
        StandardCliLaunch.RealPath(scope.Directory);
        if (Path.GetFileName(scope.Directory) != scope.Run || !scope.Run.StartsWith(CliBridgeProtocol.RunPrefix, StringComparison.Ordinal) ||
            !Guid.TryParseExact(scope.Run[CliBridgeProtocol.RunPrefix.Length..], "N", out var scopedRun) || scopedRun == Guid.Empty) throw Invalid();
        var start = Path.Combine(scope.Directory, CliBridgeProtocol.StartFile);
        while (!File.Exists(start))
        {
            if (ct.IsCancellationRequested || scope.CliSettled.IsCompleted) return new(false, false, null, null, false);
            await Task.Delay(20, ct);
        }
        var identity = ReadIdentity(await ReadFinalAsync(start));
        if (identity.Run != scope.Run) throw Invalid();
        Process process;
        try
        {
            process = Process.GetProcessById(identity.Pid);
            _ = process.SafeHandle;
            if (process.StartTime.ToUniversalTime().Ticks != identity.CreationTicks) { process.Dispose(); throw Invalid(); }
        }
        catch { throw Invalid(); }
        using (process)
        {
            var exit = process.WaitForExitAsync(); // Retain this exact creation-checked original wait.
            var stopRequested = false;
            try
            {
                identityBound?.Invoke();
                await scope.CliSettled.WaitAsync(ct);
                try { await exit.WaitAsync(exitObservation, ct); }
                catch (Exception error) when (error is TimeoutException or OperationCanceledException) { }
            }
            finally
            {
                // Cancellation bounds caller observation only. It never authorizes stopping a bridge while its CLI is unsettled.
                var cliClosed = false;
                try { await scope.CliSettled; cliClosed = true; } catch { }
                if (!exit.IsCompleted && cliClosed)
                {
                    try { if (!process.HasExited) { stopRequested = true; process.Kill(); } } catch { }
                }
                await exit; // No bounded observation is substituted for actual original settlement.
            }
            bool? acknowledged = null;
            var completion = Path.Combine(scope.Directory, CliBridgeProtocol.CompletionFile);
            if (File.Exists(completion))
            {
                var json = await ReadFinalAsync(completion);
                Exact(json, "Identity", "Disposed");
                if (ReadIdentity(json.GetProperty("Identity")) != identity || json.GetProperty("Disposed").ValueKind is not (JsonValueKind.True or JsonValueKind.False)) throw Invalid();
                acknowledged = json.GetProperty("Disposed").GetBoolean();
            }
            return new(true, true, process.ExitCode, acknowledged, stopRequested);
        }
    }

    private static CliBridgeIdentity ReadIdentity(JsonElement value)
    {
        Exact(value, "Run", "Pid", "CreationTicks");
        var run = value.GetProperty("Run").GetString();
        if (run is null || run.Length != CliBridgeProtocol.RunPrefix.Length + 32 || !run.StartsWith(CliBridgeProtocol.RunPrefix, StringComparison.Ordinal) ||
            !Guid.TryParseExact(run[CliBridgeProtocol.RunPrefix.Length..], "N", out var parsedRun) || parsedRun == Guid.Empty || !value.GetProperty("Pid").TryGetInt32(out var pid) || pid <= 0 ||
            !value.GetProperty("CreationTicks").TryGetInt64(out var ticks) || ticks <= 0 || ticks > DateTime.MaxValue.Ticks) throw Invalid();
        return new(run, pid, ticks);
    }
    private static async Task<JsonElement> ReadFinalAsync(string path)
    {
        StandardCliLaunch.RealPath(path);
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length is < 1 or > CliBridgeProtocol.MaxSignalBytes) throw Invalid();
        var bytes = new byte[checked((int)file.Length)]; await file.ReadExactlyAsync(bytes);
        if (file.ReadByte() != -1) throw Invalid();
        using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 8 });
        CliJson.RejectDuplicates(document.RootElement);
        return document.RootElement.Clone();
    }
    private static void Exact(JsonElement json, params string[] fields)
    {
        if (json.ValueKind != JsonValueKind.Object || !json.EnumerateObject().Select(property => property.Name).Order().SequenceEqual(fields.Order())) throw Invalid();
    }
    private static InvalidDataException Invalid() => new("cli_bridge_unconfirmed");
}
