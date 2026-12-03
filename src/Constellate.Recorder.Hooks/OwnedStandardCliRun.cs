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

internal sealed record CliStdoutProgress(string LastRegion, long LastAttemptedOrdinal, bool EofObserved);

internal sealed record CliBoundedCleanupObservation(string WaitStage, string Disposition, string? ExceptionCategory,
    string? StdoutTaskStatus, bool? StdoutResult, string? StderrTaskStatus, bool? StderrResult,
    string? ExitTaskStatus, string? StartTaskStatus, int CaptureFailure, bool StopUncertain)
{
    public CliStdoutProgress? Stdout { get; init; }
    public string Boundary => "captured at existing bounded cleanup point; sequential reads, not atomic; delivered after operational result is frozen";
}
/// <summary>One original process/capture/close task. No resume, fallback, adoption or implicit second attempt.</summary>
public sealed class OwnedStandardCliRun : IAsyncDisposable
{
    private readonly StandardCliLaunch launch;
    private readonly CliFrameConsumer? codingConsumer;
    private readonly Action<CliBoundedCleanupObservation>? observeBoundedCleanup;
    private readonly bool persistRawOutput;
    private readonly Func<StreamWriter, CancellationToken, Task>? interactiveInput;
    public OwnedStandardCliRun(StandardCliLaunch launch) : this(launch, null) { }
    internal OwnedStandardCliRun(StandardCliLaunch launch, CliFrameConsumer? consumer,
        Action<CliBoundedCleanupObservation>? observeBoundedCleanup = null, bool persistRawOutput = true,
        Func<StreamWriter, CancellationToken, Task>? interactiveInput = null)
    {
        // Schema qualification supplies its own sanitizing consumer. This controls only our raw sinks,
        // not anything that consumer or the native client independently persists.
        if (!persistRawOutput) ArgumentNullException.ThrowIfNull(consumer);
        this.launch = launch; codingConsumer = consumer; this.observeBoundedCleanup = observeBoundedCleanup;
        this.persistRawOutput = persistRawOutput;
        this.interactiveInput = interactiveInput;
    }
    private readonly object sync = new();
    private readonly CancellationTokenSource lifetime = new();
    private Process? child;
    private Task<StandardCliResult>? execution;
    private Task? disposal;
    private bool standaloneCaptureAdmitted;
    private Task<bool>? standaloneCapture;
    private Task? observedStart;
    private Task? originalExit;
    private Task<bool>? originalStdout;
    private Task<bool>? originalStderr;
    private Task? originalInput;
    private int captureFailure;
    private bool stopUncertain;
    private long stdoutBytes;
    private long stderrBytes;
    private int stdoutRegion;
    private long stdoutAttemptedOrdinal;
    private int stdoutEof;
    public int? ProcessId { get; private set; }
    internal DateTimeOffset? ExitObservedAt { get; private set; }
    internal Task? OriginalExitForTest => originalExit;

    public Task<StandardCliResult> ExecuteAsync(Func<CancellationToken, Task> recordObservedStart, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(recordObservedStart);
        TaskCompletionSource<StandardCliResult> completion;
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposal is not null, this);
            if (standaloneCaptureAdmitted) throw new InvalidOperationException("standalone_capture_already_admitted");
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
        using var inputStop = interactiveInput is null ? null : CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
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
            if (interactiveInput is null)
            {
                await child.StandardInput.WriteAsync(launch.Stdin.AsMemory(), deadline.Token);
                child.StandardInput.Close();
            }
            else
            {
                var input = child.StandardInput;
                originalInput = Task.Run(async () =>
                {
                    try { await interactiveInput(input, inputStop!.Token); }
                    finally { input.Close(); }
                }, CancellationToken.None);
                if (await Task.WhenAny(originalInput, originalExit).WaitAsync(token) == originalInput)
                    await originalInput;
            }
            await originalExit.WaitAsync(deadline.Token);
            await Task.WhenAll(originalStdout, originalStderr).WaitAsync(deadline.Token);
            deadline.Token.ThrowIfCancellationRequested();
            outcome = child.ExitCode == 0 ? StandardCliOutcome.Completed : StandardCliOutcome.NativeFailure;
        }
        catch (OperationCanceledException) { outcome = StandardCliOutcome.Cancelled; }
        catch { outcome = StandardCliOutcome.StartUnavailable; }
        finally
        {
            try { inputStop?.Cancel(); }
            catch (Exception error) when (error is not OutOfMemoryException) { stopUncertain = true; }
            if (originalInput is not null && originalExit is { IsCompleted: false } &&
                deadline.IsCancellationRequested && Volatile.Read(ref captureFailure) == 0)
            {
                // Let EOF reach this child and its bridge before applying the existing forced-stop fallback.
                try { await originalExit.WaitAsync(TimeSpan.FromSeconds(2)); }
                catch (TimeoutException) { }
            }
            Stop();
            var waitStage = "none"; var disposition = "completed"; string? exceptionCategory = null;
            try
            {
                if (originalExit is not null) { waitStage = "exit"; await originalExit.WaitAsync(TimeSpan.FromSeconds(10)); }
                if (originalStdout is not null && originalStderr is not null)
                { waitStage = "pipes"; await Task.WhenAll(originalStdout, originalStderr).WaitAsync(TimeSpan.FromSeconds(10)); }
                if (observedStart is { IsCompleted: false }) { waitStage = "start"; await observedStart.WaitAsync(TimeSpan.FromSeconds(1)); }
                if (originalInput is not null)
                {
                    waitStage = "input";
                    try { await originalInput.WaitAsync(TimeSpan.FromSeconds(10)); }
                    catch (OperationCanceledException) when (inputStop!.IsCancellationRequested) { }
                }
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
                originalExit?.Status.ToString(), observedStart?.Status.ToString(), captureFailure, stopUncertain)
            { Stdout = SnapshotStdoutProgress() };
        }
        catch { return null; } // Missing observation never changes the original cleanup.
    }
    private void DeliverBoundedCleanup(CliBoundedCleanupObservation? observation)
    {
        if (observation is null || observeBoundedCleanup is null) return;
        try { observeBoundedCleanup(observation); }
        catch { /* The original operational result is already frozen; diagnostics cannot qualify it. */ }
    }
    // Controlled-stream proof only: no process authority, wrapper task or implicit disposal join.
    internal Task<bool> CaptureStdoutForTest(Stream source, CliFrameConsumer consumer)
    {
        ArgumentNullException.ThrowIfNull(source); ArgumentNullException.ThrowIfNull(consumer);
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposal is not null, this);
            if (execution is not null || standaloneCaptureAdmitted)
                throw new InvalidOperationException("standalone_capture_already_admitted");
            standaloneCaptureAdmitted = true;
            standaloneCapture = CaptureAsync(source, "stdout.jsonl", true, consumer);
            return standaloneCapture;
        }
    }
    internal CliStdoutProgress? SnapshotStdoutProgressForTest() => SnapshotStdoutProgress();

    private CliStdoutProgress? SnapshotStdoutProgress()
    {
        try
        {
            var region = Volatile.Read(ref stdoutRegion);
            if (region == 0) return null;
            var label = region switch
            {
                1 => "output-open", 2 => "read", 3 => "retain-output", 4 => "line-processing",
                5 => "consumer", 6 => "flush-or-output-disposal", _ => "unavailable"
            };
            return new(label, Interlocked.Read(ref stdoutAttemptedOrdinal), Volatile.Read(ref stdoutEof) != 0);
        }
        catch { return null; }
    }

    private async Task<bool> CaptureAsync(Stream source, string name, bool json, CliFrameConsumer consumer)
    {
        try
        {
            Region(1);
            await using var file = OpenCaptureOutput(name);
            try
            {
                using var line = new MemoryStream(); var buffer = new byte[4096]; long total = 0; long ordinal = 0; int read; var parse = json;
                while (true)
                {
                    Region(2);
                    read = await source.ReadAsync(buffer);
                    if (read == 0) { if (json) Volatile.Write(ref stdoutEof, 1); break; }
                    Region(3);
                    var retain = (int)Math.Min(read, Math.Max(0, launch.Options.CaptureByteLimit - total));
                    if (retain > 0) await file.WriteAsync(buffer.AsMemory(0, retain));
                    total += read; if (json) stdoutBytes = total; else stderrBytes = total;
                    if (total > launch.Options.CaptureByteLimit) { Interlocked.CompareExchange(ref captureFailure, 1, 0); Stop(); parse = false; }
                    if (!parse) continue;
                    Region(4);
                    for (var index = 0; index < read; index++)
                    {
                        if (buffer[index] == (byte)'\n')
                        {
                            if (line.Length > 0 || consumer.IncludeEmptyFrames)
                            {
                                try { await consumer.Accept(line.ToArray(), ObserveOrdinal(++ordinal), DateTimeOffset.UtcNow); }
                                catch { protocolFailed(); }
                                if (consumer.Failed()) protocolFailed();
                                Region(4);
                            }
                            line.SetLength(0);
                        }
                        else { line.WriteByte(buffer[index]); if (line.Length > 262144) protocolFailed(); }
                        if (!parse) break;
                    }
                }
                if (parse && line.Length != 0)
                {
                    try { await consumer.Accept(line.ToArray(), ObserveOrdinal(++ordinal), DateTimeOffset.UtcNow); if (consumer.Failed()) protocolFailed(); }
                    catch { protocolFailed(); }
                }
                Region(6);
                await file.FlushAsync();
                return true;
                void protocolFailed() { Interlocked.CompareExchange(ref captureFailure, 2, 0); parse = false; Stop(); }
            }
            finally { Region(6); } // Inclusive flush/output-disposal boundary, never a claim that disposal completed.
        }
        catch { Interlocked.CompareExchange(ref captureFailure, 2, 0); Stop(); return false; }

        void Region(int value) { if (json) Volatile.Write(ref stdoutRegion, value); }
        long ObserveOrdinal(long value)
        {
            if (json) { Interlocked.Exchange(ref stdoutAttemptedOrdinal, value); Region(5); }
            return value; // Same argument position: after ToArray/increment and before received time/Accept.
        }
    }

    private Stream OpenCaptureOutput(string name)
    {
        if (!persistRawOutput) return Stream.Null;
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.Read };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        return new FileStream(Path.Combine(launch.Directory, name), options);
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
            if (standaloneCaptureAdmitted && standaloneCapture?.IsCompleted != true)
                throw new InvalidOperationException("standalone_capture_original_not_joined");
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
            var originals = new Task?[] { observedStart, originalExit, originalStdout, originalStderr, originalInput }.OfType<Task>().ToArray();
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
