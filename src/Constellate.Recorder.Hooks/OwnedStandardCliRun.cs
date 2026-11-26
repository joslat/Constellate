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

internal sealed record CliBoundedCleanupObservation(string WaitStage, string Disposition, string? ExceptionCategory,
    string? StdoutTaskStatus, bool? StdoutResult, string? StderrTaskStatus, bool? StderrResult,
    string? ExitTaskStatus, string? StartTaskStatus, int CaptureFailure, bool StopUncertain)
{
    public string Boundary => "captured at existing bounded cleanup point; sequential reads, not atomic; delivered after operational result is frozen";
}
/// <summary>One original process/capture/close task. No resume, fallback, adoption or implicit second attempt.</summary>
public sealed class OwnedStandardCliRun : IAsyncDisposable
{
    private readonly StandardCliLaunch launch;
    private readonly CliFrameConsumer? codingConsumer;
    private readonly Action<CliBoundedCleanupObservation>? observeBoundedCleanup;
    private readonly bool persistRawOutput;
    public OwnedStandardCliRun(StandardCliLaunch launch) : this(launch, null) { }
    internal OwnedStandardCliRun(StandardCliLaunch launch, CliFrameConsumer? consumer,
        Action<CliBoundedCleanupObservation>? observeBoundedCleanup = null, bool persistRawOutput = true)
    {
        // Schema qualification supplies its own sanitizing consumer. This controls only our raw sinks,
        // not anything that consumer or the native client independently persists.
        if (!persistRawOutput) ArgumentNullException.ThrowIfNull(consumer);
        this.launch = launch; codingConsumer = consumer; this.observeBoundedCleanup = observeBoundedCleanup;
        this.persistRawOutput = persistRawOutput;
    }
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
    internal DateTimeOffset? ExitObservedAt { get; private set; }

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
        var consumer = codingConsumer ?? new CliFrameConsumer((bytes, _, _) =>
        {
            protocol.Accept(new UTF8Encoding(false, true).GetString(bytes.Span).TrimEnd('\r'));
            return Task.CompletedTask;
        }, () => protocol.Failed, () => protocol.Observation is not null, () => protocol.Observation);
        var outcome = StandardCliOutcome.StartUnavailable;
        CliBoundedCleanupObservation? cleanupObservation = null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct, lifetime.Token); deadline.CancelAfter(launch.Options.Timeout);
        try
        {
            deadline.Token.ThrowIfCancellationRequested();
            child = Process.Start(launch.StartInfo()) ?? throw new IOException(); ProcessId = child.Id;
            originalStdout = CaptureAsync(child.StandardOutput.BaseStream, "stdout.jsonl", true, consumer);
            originalStderr = CaptureAsync(child.StandardError.BaseStream, "stderr.raw", false, consumer);
            originalExit = ObserveExitAsync(child);
            // The trusted owner records only this observed process start, before sending the first prompt.
            // Retain the original operation even if it ignores cancellation or blocks at synchronous entry.
            var token = deadline.Token;
            observedStart = Task.Run(() => recordObservedStart(token), CancellationToken.None);
            await observedStart.WaitAsync(token);
            await child.StandardInput.WriteAsync(launch.Stdin.AsMemory(), deadline.Token); child.StandardInput.Close();
            await originalExit.WaitAsync(deadline.Token);
            outcome = child.ExitCode == 0 ? StandardCliOutcome.Completed : StandardCliOutcome.NativeFailure;
        }
        catch (OperationCanceledException) { outcome = StandardCliOutcome.Cancelled; }
        catch { outcome = StandardCliOutcome.StartUnavailable; }
        finally
        {
            Stop();
            var waitStage = "none"; var disposition = "completed"; string? exceptionCategory = null;
            try
            {
                if (originalExit is not null) { waitStage = "exit"; await originalExit.WaitAsync(TimeSpan.FromSeconds(10)); }
                if (originalStdout is not null && originalStderr is not null)
                { waitStage = "pipes"; await Task.WhenAll(originalStdout, originalStderr).WaitAsync(TimeSpan.FromSeconds(10)); }
                if (observedStart is { IsCompleted: false }) { waitStage = "start"; await observedStart.WaitAsync(TimeSpan.FromSeconds(1)); }
            }
            catch (Exception error)
            {
                stopUncertain = true;
                disposition = error is TimeoutException ? "timeout" : "failure";
                exceptionCategory = error switch
                {
                    TimeoutException => nameof(TimeoutException), OperationCanceledException => nameof(OperationCanceledException),
                    UnauthorizedAccessException => nameof(UnauthorizedAccessException), IOException => nameof(IOException), _ => "OtherException"
                };
            }
            cleanupObservation = CaptureBoundedCleanup(waitStage, disposition, exceptionCategory);
        }
        var closed = child is null || child.HasExited;
        var drained = child is null || originalStdout?.IsCompletedSuccessfully == true && originalStdout.Result && originalStderr?.IsCompletedSuccessfully == true && originalStderr.Result;
        if (captureFailure == 1) outcome = StandardCliOutcome.CaptureLimit;
        else if (captureFailure == 2 || consumer.Failed() || outcome == StandardCliOutcome.Completed && !consumer.Completed()) outcome = StandardCliOutcome.InvalidProtocol;
        if (!closed || !drained || stopUncertain || observedStart is { IsCompleted: false }) outcome = StandardCliOutcome.CleanupUncertain;
        var observation = outcome == StandardCliOutcome.Completed ? consumer.Observation?.Invoke() : null;
        var result = new StandardCliResult(outcome, closed && child is not null ? child.ExitCode : null, closed, drained,
            stdoutBytes, stderrBytes, observation, ProcessId is not null && (codingConsumer is null ? observation is null : outcome != StandardCliOutcome.Completed));
        DeliverBoundedCleanup(cleanupObservation);
        return result;
    }

    private CliBoundedCleanupObservation? CaptureBoundedCleanup(string waitStage, string disposition, string? exceptionCategory)
    {
        if (observeBoundedCleanup is null) return null;
        try
        {
            var stdout = originalStdout; var stderr = originalStderr;
            return new(waitStage, disposition, exceptionCategory,
                stdout?.Status.ToString(), stdout?.IsCompletedSuccessfully == true ? stdout.Result : null,
                stderr?.Status.ToString(), stderr?.IsCompletedSuccessfully == true ? stderr.Result : null,
                originalExit?.Status.ToString(), observedStart?.Status.ToString(), captureFailure, stopUncertain);
        }
        catch { return null; } // Missing observation never changes the original cleanup.
    }
    private void DeliverBoundedCleanup(CliBoundedCleanupObservation? observation)
    {
        if (observation is null || observeBoundedCleanup is null) return;
        try { observeBoundedCleanup(observation); }
        catch { /* The original operational result is already frozen; diagnostics cannot qualify it. */ }
    }
    private async Task<bool> CaptureAsync(Stream source, string name, bool json, CliFrameConsumer consumer)
    {
        try
        {
            await using Stream file = persistRawOutput
                ? new FileStream(Path.Combine(launch.Directory, name), FileMode.CreateNew, FileAccess.Write, FileShare.Read)
                : Stream.Null;
            using var line = new MemoryStream(); var buffer = new byte[4096]; long total = 0; long ordinal = 0; int read; var parse = json;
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
                        if (line.Length > 0 || consumer.IncludeEmptyFrames)
                        {
                            try { await consumer.Accept(line.ToArray(), ++ordinal, DateTimeOffset.UtcNow); }
                            catch { protocolFailed(); }
                            if (consumer.Failed()) protocolFailed();
                        }
                        line.SetLength(0);
                    }
                    else { line.WriteByte(buffer[index]); if (line.Length > 262144) protocolFailed(); }
                    if (!parse) break;
                }
            }
            if (parse && line.Length != 0)
            {
                try { await consumer.Accept(line.ToArray(), ++ordinal, DateTimeOffset.UtcNow); if (consumer.Failed()) protocolFailed(); }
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

    private async Task ObserveExitAsync(Process original)
    { await original.WaitForExitAsync(); ExitObservedAt = DateTimeOffset.UtcNow; }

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

/// <summary>Internal frame-consumer seam; process/callback/pipe ownership remains in the original C14 owner.</summary>
internal sealed class CliFrameConsumer(Func<ReadOnlyMemory<byte>, long, DateTimeOffset, Task> accept,
    Func<bool> failed, Func<bool> completed, Func<CliMindReadObservation?>? observation = null)
{
    internal Func<ReadOnlyMemory<byte>, long, DateTimeOffset, Task> Accept { get; } = accept;
    internal Func<bool> Failed { get; } = failed;
    internal Func<bool> Completed { get; } = completed;
    internal Func<CliMindReadObservation?>? Observation { get; } = observation;
    internal bool IncludeEmptyFrames { get; init; }
}
