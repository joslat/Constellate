using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Constellate.Store.Relate.Tests;

// Explicit opt-in for ONE synthetic alias-test readback, never the server/exporter or a process name.
internal sealed class ReadbackCdbCapture : IAsyncDisposable
{
    internal const string EnvironmentVariable = "CONSTELLATE_TEST_CDB_PATH";
    internal static readonly TimeSpan AttachLimit = TimeSpan.FromSeconds(5);
    internal const string Commands = """
        sxd -c2 ".echo CONSTELLATE_AV_BEGIN; .lastevent; .exr -1; kcnL 20; .echo CONSTELLATE_AV_END; gn" av
        .echo CONSTELLATE_DEBUG_READY
        g
        """;
    private readonly ReadbackCdbOutput output = new();
    private readonly CancellationTokenSource readStop = new();
    private IReadbackDebugger? debugger;
    private Task pumps = Task.CompletedTask;
    private string? scratch;
    private bool enabled, settled, startupSnapshotTaken;
    private int? exitBeforeReadiness;

    internal static ReadbackCdbCapture Disabled() => new();
    internal string Report => enabled ? output.Report : "";
    internal string StartupReport => enabled ? "Native debugger startup: exit-before-readiness=" +
        (exitBeforeReadiness is { } code ? "0x" + unchecked((uint)code).ToString("X8", CultureInfo.InvariantCulture) : "not-reported") + "." : "";

    internal static Task<ReadbackCdbCapture> TryAttachAsync(int nativePid, string fixtureDirectory, CancellationToken ct) =>
        AttachAsync(nativePid, fixtureDirectory, Environment.GetEnvironmentVariable(EnvironmentVariable),
            OperatingSystem.IsWindows(), start => new CdbProcess(start), ct);

    // The controlled process seam exercises lifecycle failures without invoking a debugger/native crash.
    internal static async Task<ReadbackCdbCapture> AttachAsync(int nativePid, string fixtureDirectory,
        string? debuggerPath, bool windows, Func<ProcessStartInfo, IReadbackDebugger> startDebugger,
        CancellationToken ct, TimeSpan? attachLimit = null)
    {
        var capture = new ReadbackCdbCapture();
        if (debuggerPath is null) return capture; // Absent opt-in preserves existing behavior.
        capture.enabled = true;
        if (!windows) { capture.output.Unavailable(ReadbackCdbFailure.UnsupportedPlatform); return capture; }
        if (nativePid <= 0 || !Path.IsPathFullyQualified(debuggerPath)
            || debuggerPath.StartsWith(@"\\", StringComparison.Ordinal)
            || !Path.GetFileName(debuggerPath).Equals("cdb.exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(debuggerPath))
        {
            capture.output.Unavailable(ReadbackCdbFailure.InvalidPath);
            return capture;
        }
        try
        {
            ct.ThrowIfCancellationRequested();
            capture.scratch = Path.Combine(fixtureDirectory, "cdb-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(capture.scratch);
            var symbolDirectory = Path.Combine(capture.scratch, "symbols");
            Directory.CreateDirectory(symbolDirectory);
            var commands = Path.Combine(capture.scratch, "capture.cmd");
            await File.WriteAllTextAsync(commands, Commands, Encoding.ASCII, ct);
            var start = new ProcessStartInfo(debuggerPath)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
                RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = capture.scratch
            };
            foreach (var argument in new[] { "-p", nativePid.ToString(CultureInfo.InvariantCulture), "-G", "-pd",
                "-noshell", "-nosqm", "-sins", "-netsyms:no", "-y", symbolDirectory, "-cf", commands })
                start.ArgumentList.Add(argument);
            foreach (var name in new[] { "_NT_SYMBOL_PATH", "_NT_ALT_SYMBOL_PATH", "_NT_SOURCE_PATH", "_NT_ALT_SOURCE_PATH" })
                start.Environment.Remove(name);
            capture.debugger = startDebugger(start);
            capture.pumps = Task.WhenAll(capture.PumpAsync(capture.debugger.Output, true), capture.PumpAsync(capture.debugger.Errors, false));
            var limit = attachLimit is { } requested && requested > TimeSpan.Zero && requested < AttachLimit ? requested : AttachLimit;
            if (!await capture.output.Ready.Task.WaitAsync(limit, ct))
            {
                capture.output.Unavailable(ReadbackCdbFailure.AttachFailed);
                capture.ObserveExitBeforeReadiness();
                await capture.CompleteAsync();
            }
        }
        catch (TimeoutException)
        {
            capture.output.Unavailable(ReadbackCdbFailure.AttachTimeout);
            capture.ObserveExitBeforeReadiness();
            await capture.CompleteAsync();
        }
        catch (OperationCanceledException)
        {
            capture.output.Unavailable(ReadbackCdbFailure.AttachCancelled);
            capture.ObserveExitBeforeReadiness();
            await capture.CompleteAsync();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            capture.output.Unavailable(ReadbackCdbFailure.StartFailed);
            capture.ObserveExitBeforeReadiness();
            await capture.CompleteAsync();
        }
        return capture;
    }

    private void ObserveExitBeforeReadiness()
    {
        if (startupSnapshotTaken) return;
        startupSnapshotTaken = true;
        // A single observation on failed readiness, before any detach/kill. Never backfill it
        // with the cleanup exit, infer zero from an unavailable value, or report exception text.
        try { if (debugger is not null && debugger.HasExited) exitBeforeReadiness = debugger.ExitCode; }
        catch (Exception exception) when (exception is not OutOfMemoryException) { }
    }

    internal async Task PumpAsync(Stream stream, bool stdout)
    {
        var buffer = new byte[1024];
        try
        {
            int count;
            while ((count = await stream.ReadAsync(buffer, readStop.Token).ConfigureAwait(false)) != 0)
                output.Accept(buffer.AsSpan(0, count), stdout);
        }
        catch (OperationCanceledException) when (readStop.IsCancellationRequested) { }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            output.Unavailable(ReadbackCdbFailure.ReadFailed);
        }
        finally { if (stdout) output.EndOutput(); }
    }

    internal async Task<string> CompleteAsync()
    {
        if (settled) return Report;
        settled = true;
        try
        {
            if (debugger is not null)
            {
                // -pd specifies detach on debugger exit. Never kill the target or a process tree here.
                var observedExit = false;
                try { observedExit = debugger.HasExited; }
                catch (Exception exception) when (exception is not OutOfMemoryException) { }
                if (!observedExit)
                {
                    try { debugger.RequestDetach(); }
                    catch (Exception exception) when (exception is not OutOfMemoryException) { }
                    try { await debugger.Exit.WaitAsync(TimeSpan.FromMilliseconds(250)); observedExit = true; }
                    catch (Exception exception) when (exception is not OutOfMemoryException) { }
                    if (!observedExit)
                    {
                        try { debugger.Kill(); } // Exact owned debugger only; no entireProcessTree.
                        catch (Exception exception) when (exception is not OutOfMemoryException) { }
                        try { await debugger.Exit.WaitAsync(TimeSpan.FromSeconds(2)); observedExit = true; }
                        catch (Exception exception) when (exception is not OutOfMemoryException) { }
                    }
                }
                if (!observedExit) output.Unavailable(ReadbackCdbFailure.CleanupUnconfirmed);
                await pumps.WaitAsync(TimeSpan.FromSeconds(1));
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            output.Unavailable(ReadbackCdbFailure.CleanupUnconfirmed);
        }
        finally
        {
            readStop.Cancel();
            try { await pumps.WaitAsync(TimeSpan.FromSeconds(1)); }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                output.Unavailable(ReadbackCdbFailure.CleanupUnconfirmed);
            }
            try { debugger?.Dispose(); }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                output.Unavailable(ReadbackCdbFailure.CleanupUnconfirmed);
            }
            if (scratch is not null)
            {
                try
                {
                    File.Delete(Path.Combine(scratch, "capture.cmd"));
                    Directory.Delete(Path.Combine(scratch, "symbols"));
                    Directory.Delete(scratch); // Known owned empty paths only; no recursive removal.
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        return Report;
    }

    public async ValueTask DisposeAsync()
    {
        await CompleteAsync();
        readStop.Dispose();
    }

    private sealed class CdbProcess : IReadbackDebugger
    {
        private readonly Process process;
        public Stream Output => process.StandardOutput.BaseStream;
        public Stream Errors => process.StandardError.BaseStream;
        public bool HasExited => process.HasExited;
        public int? ExitCode => process.HasExited ? process.ExitCode : null;
        public Task Exit { get; }

        internal CdbProcess(ProcessStartInfo start)
        {
            process = Process.Start(start) ?? throw new IOException("Debugger did not start.");
            Exit = process.WaitForExitAsync();
        }
        public void RequestDetach() { process.StandardInput.WriteLine("qd"); process.StandardInput.Flush(); }
        public void Kill() => process.Kill();
        public void Dispose() => process.Dispose();
    }
}

internal interface IReadbackDebugger : IDisposable
{
    Stream Output { get; }
    Stream Errors { get; }
    bool HasExited { get; }
    int? ExitCode { get; }
    Task Exit { get; }
    void RequestDetach();
    void Kill();
}
