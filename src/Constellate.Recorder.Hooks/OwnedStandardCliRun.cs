using System.Diagnostics;
using System.Text;

namespace Constellate.Recorder.Hooks;

public enum StandardCliOutcome { Completed, NativeFailure, InvalidProtocol, CaptureLimit, Cancelled, StartUnavailable, CleanupUncertain }

public sealed class StandardCliResult(StandardCliOutcome outcome, int? exitCode, bool childClosed, bool pipesDrained,
    long stdoutBytes, long stderrBytes, CliMindReadObservation? observation, bool callOutcomeUncertain)
{
    public StandardCliOutcome Outcome { get; } = outcome;
    public int? ExitCode { get; } = exitCode;
    public bool ChildClosed { get; } = childClosed;
    public bool PipesDrained { get; } = pipesDrained;
    public string DescendantCleanup => "not reported";
    public long StdoutBytes { get; } = stdoutBytes;
    public long StderrBytes { get; } = stderrBytes;
    public CliMindReadObservation? Observation { get; } = observation;
    public bool CallOutcomeUncertain { get; } = callOutcomeUncertain;
    public override string ToString() => "One bounded CLI capture result";
}

/// <summary>One original process/capture/close task. No resume, fallback, adoption or implicit second attempt.</summary>
public sealed class OwnedStandardCliRun(StandardCliLaunch launch) : IAsyncDisposable
{
    private readonly object sync = new();
    private readonly CancellationTokenSource lifetime = new();
    private Process? child;
    private Task<StandardCliResult>? execution;
    private Task? disposal;
    private Task? observedStart;
    private Task? originalExit;
    private Task<bool>? originalStdout;
    private Task<bool>? originalStderr;
    private int captureFailure;
    private bool stopUncertain;
    private long stdoutBytes;
    private long stderrBytes;
    public int? ProcessId { get; private set; }

    public Task<StandardCliResult> ExecuteAsync(Func<CancellationToken, Task> recordObservedStart, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(recordObservedStart);
        TaskCompletionSource<StandardCliResult> completion;
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposal is not null, this);
            if (execution is not null) return execution;
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            execution = completion.Task;
        }
        _ = CompleteAsync(completion, recordObservedStart, ct);
        return completion.Task;
    }

    private async Task CompleteAsync(TaskCompletionSource<StandardCliResult> completion, Func<CancellationToken, Task> recordObservedStart, CancellationToken ct)
    {
        try { completion.SetResult(await ExecuteCoreAsync(recordObservedStart, ct)); }
        catch { completion.SetResult(new(StandardCliOutcome.CleanupUncertain, null, false, false, stdoutBytes, stderrBytes, null, ProcessId is not null)); }
    }

    private async Task<StandardCliResult> ExecuteCoreAsync(Func<CancellationToken, Task> recordObservedStart, CancellationToken ct)
    {
        var protocol = new CliMindReadProtocol(launch.Options.Harness, launch.Options.Key);
        var outcome = StandardCliOutcome.StartUnavailable;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct, lifetime.Token); deadline.CancelAfter(launch.Options.Timeout);
        try
        {
            deadline.Token.ThrowIfCancellationRequested();
            child = Process.Start(launch.StartInfo()) ?? throw new IOException(); ProcessId = child.Id;
            originalStdout = CaptureAsync(child.StandardOutput.BaseStream, "stdout.jsonl", true, protocol);
            originalStderr = CaptureAsync(child.StandardError.BaseStream, "stderr.raw", false, protocol);
            originalExit = child.WaitForExitAsync();
            // The trusted owner records only this observed process start, before sending the first prompt.
            // Retain the original operation even if it ignores cancellation or blocks at synchronous entry.
            var token = deadline.Token;
            observedStart = Task.Run(() => recordObservedStart(token), CancellationToken.None);
            await observedStart.WaitAsync(token);
            await child.StandardInput.WriteAsync((launch.Prompt + "\n").AsMemory(), deadline.Token); child.StandardInput.Close();
            await originalExit.WaitAsync(deadline.Token);
            outcome = child.ExitCode == 0 ? StandardCliOutcome.Completed : StandardCliOutcome.NativeFailure;
        }
        catch (OperationCanceledException) { outcome = StandardCliOutcome.Cancelled; }
        catch { outcome = StandardCliOutcome.StartUnavailable; }
        finally
        {
            Stop();
            try
            {
                if (originalExit is not null) await originalExit.WaitAsync(TimeSpan.FromSeconds(10));
                if (originalStdout is not null && originalStderr is not null) await Task.WhenAll(originalStdout, originalStderr).WaitAsync(TimeSpan.FromSeconds(10));
                if (observedStart is { IsCompleted: false }) await observedStart.WaitAsync(TimeSpan.FromSeconds(1));
            }
            catch { stopUncertain = true; }
        }
        var closed = child is null || child.HasExited;
        var drained = child is null || originalStdout?.IsCompletedSuccessfully == true && originalStdout.Result && originalStderr?.IsCompletedSuccessfully == true && originalStderr.Result;
        if (captureFailure == 1) outcome = StandardCliOutcome.CaptureLimit;
        else if (captureFailure == 2 || protocol.Failed || outcome == StandardCliOutcome.Completed && protocol.Observation is null) outcome = StandardCliOutcome.InvalidProtocol;
        if (!closed || !drained || stopUncertain || observedStart is { IsCompleted: false }) outcome = StandardCliOutcome.CleanupUncertain;
        var observation = outcome == StandardCliOutcome.Completed ? protocol.Observation : null;
        var result = new StandardCliResult(outcome, closed && child is not null ? child.ExitCode : null, closed, drained,
            stdoutBytes, stderrBytes, observation, ProcessId is not null && observation is null);
        return result;
    }

    private async Task<bool> CaptureAsync(Stream source, string name, bool json, CliMindReadProtocol protocol)
    {
        try
        {
            await using var file = new FileStream(Path.Combine(launch.Directory, name), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            using var line = new MemoryStream(); var buffer = new byte[4096]; long total = 0; int read; var parse = json;
            while ((read = await source.ReadAsync(buffer)) != 0)
            {
                var retain = (int)Math.Min(read, Math.Max(0, launch.Options.CaptureByteLimit - total));
                if (retain > 0) await file.WriteAsync(buffer.AsMemory(0, retain));
                total += read; if (json) stdoutBytes = total; else stderrBytes = total;
                if (total > launch.Options.CaptureByteLimit) { Interlocked.CompareExchange(ref captureFailure, 1, 0); Stop(); parse = false; }
                if (!parse) continue;
                for (var index = 0; index < read; index++)
                {
                    if (buffer[index] == (byte)'\n')
                    {
                        if (line.Length > 0)
                        {
                            try { protocol.Accept(new UTF8Encoding(false, true).GetString(line.GetBuffer(), 0, (int)line.Length).TrimEnd('\r')); }
                            catch { protocolFailed(); }
                            if (protocol.Failed) protocolFailed();
                        }
                        line.SetLength(0);
                    }
                    else { line.WriteByte(buffer[index]); if (line.Length > 262144) protocolFailed(); }
                    if (!parse) break;
                }
            }
            if (parse && line.Length != 0)
            {
                try { protocol.Accept(new UTF8Encoding(false, true).GetString(line.ToArray())); if (protocol.Failed) protocolFailed(); }
                catch { protocolFailed(); }
            }
            await file.FlushAsync();
            return true;
            void protocolFailed() { Interlocked.CompareExchange(ref captureFailure, 2, 0); parse = false; Stop(); }
        }
        catch { Interlocked.CompareExchange(ref captureFailure, 2, 0); Stop(); return false; }
    }

    private void Stop()
    {
        try { lock (sync) { if (child is not null && !child.HasExited) child.Kill(entireProcessTree: true); } }
        catch { stopUncertain = true; }
    }

    public ValueTask DisposeAsync()
    {
        TaskCompletionSource completion;
        lock (sync)
        {
            if (disposal is not null) return new(disposal);
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            disposal = completion.Task;
        }
        _ = CompleteCloseAsync(completion);
        return new(completion.Task);
    }
    private async Task CompleteCloseAsync(TaskCompletionSource completion)
    {
        try
        {
            try { lifetime.Cancel(); } catch { stopUncertain = true; }
            Stop();
            if (execution is not null) await execution;
            // A bounded result is an observation, not settlement. Keep the exact originals until they finish.
            var originals = new Task?[] { observedStart, originalExit, originalStdout, originalStderr }.OfType<Task>().ToArray();
            try { await Task.WhenAll(originals); } catch { /* Original failures are already unqualified; still join every original. */ }
            if (child is not null && (!child.HasExited || originalStdout?.IsCompletedSuccessfully != true || !originalStdout.Result ||
                originalStderr?.IsCompletedSuccessfully != true || !originalStderr.Result)) throw new InvalidDataException();
            Process? finished;
            lock (sync) { finished = child; child = null; }
            finished?.Dispose(); lifetime.Dispose();
            completion.SetResult();
        }
        catch { completion.SetException(new InvalidDataException("standard_cli_cleanup_unconfirmed")); }
    }
    public override string ToString() => "One original owned CLI process";
}
