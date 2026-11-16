using System.Diagnostics;
using System.Text;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class ReadbackCdbCaptureTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "constellate-cdb-tests-" + Guid.NewGuid().ToString("N"));
    private string DebuggerPath => Path.Combine(directory, "cdb.exe");

    public ReadbackCdbCaptureTests()
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(DebuggerPath, "synthetic nonexecutable test fixture");
    }

    [Fact]
    public async Task AbsentOptInDoesNotStartDebuggerOrCreateScratch()
    {
        await using var capture = await ReadbackCdbCapture.AttachAsync(123, directory, null, true,
            _ => throw new InvalidOperationException("Must not start"), default);
        Assert.Empty(await capture.CompleteAsync());
        Assert.Empty(capture.StartupReport);
        Assert.Empty(Directory.GetDirectories(directory));
    }

    [Theory]
    [InlineData("")]
    [InlineData("cdb.exe")]
    [InlineData("C:relative-cdb.exe")]
    [InlineData(@"\\server\share\cdb.exe")]
    [InlineData("missing")]
    public async Task InvalidOptInReturnsFixedReasonWithoutLaunchingAnything(string path)
    {
        await using var capture = await ReadbackCdbCapture.AttachAsync(123, directory, path, true,
            _ => throw new InvalidOperationException("Must not start"), default);
        Assert.Equal("Native crash capture: not reported (invalid-debugger-path).", capture.Report);
    }

    [Fact]
    public async Task UnsupportedPlatformAndStartFailureContainNoExceptionOrPath()
    {
        await using var unsupported = await ReadbackCdbCapture.AttachAsync(123, directory, DebuggerPath, false,
            _ => throw new InvalidOperationException("Must not start"), default);
        Assert.Equal("Native crash capture: not reported (unsupported-platform).", unsupported.Report);
        await using var failed = await ReadbackCdbCapture.AttachAsync(123, directory, DebuggerPath, true,
            _ => throw new IOException("C:\\private\\token-secret"), default);
        Assert.Equal("Native crash capture: not reported (debugger-start-failed).", failed.Report);
        Assert.Empty(Directory.GetDirectories(directory));
    }

    [Fact]
    public async Task ReadinessPrecedesQueryAndOnlyExactPidIsPassedWithFixedPrivateCommands()
    {
        var debugger = new ControlledDebugger();
        ProcessStartInfo? invocation = null;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attach = ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true, start =>
        {
            invocation = start;
            started.SetResult();
            return debugger;
        }, default);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.False(attach.IsCompleted);
        debugger.Stdout.Write("CONSTELLATE_DEBUG_READY\n");
        await using var capture = await attach.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.NotNull(invocation);
        Assert.Equal("417", invocation.ArgumentList[1]);
        Assert.Equal(DebuggerPath, invocation.FileName);
        Assert.False(invocation.UseShellExecute);
        Assert.True(invocation.CreateNoWindow && invocation.RedirectStandardInput && invocation.RedirectStandardOutput && invocation.RedirectStandardError);
        Assert.DoesNotContain("-o", invocation.ArgumentList);
        Assert.DoesNotContain("-pn", invocation.ArgumentList);
        foreach (var flag in new[] { "-pd", "-G", "-noshell", "-nosqm", "-sins", "-netsyms:no" }) Assert.Contains(flag, invocation.ArgumentList);
        Assert.DoesNotContain("-netsyms", invocation.ArgumentList);
        Assert.DoesNotContain("no", invocation.ArgumentList);
        foreach (var name in new[] { "_NT_SYMBOL_PATH", "_NT_ALT_SYMBOL_PATH", "_NT_SOURCE_PATH", "_NT_ALT_SOURCE_PATH" })
            Assert.False(invocation.Environment.ContainsKey(name));
        var script = invocation.ArgumentList[invocation.ArgumentList.IndexOf("-cf") + 1];
        Assert.Equal(ReadbackCdbCapture.Commands, await File.ReadAllTextAsync(script));
        Assert.Contains("kcnL 20", ReadbackCdbCapture.Commands);
        Assert.Contains("; gn\" av", ReadbackCdbCapture.Commands);
        Assert.DoesNotContain(".dump", ReadbackCdbCapture.Commands);
        // The target's original exit is not exposed through this interface or substituted by the helper.
        Assert.Equal("Native crash capture: attached; no second-chance access violation observed.", await capture.CompleteAsync());
        Assert.Equal("Native debugger startup: exit-before-readiness=not-reported.", capture.StartupReport);
        Assert.Equal(0, debugger.ExitCodeReads);
        Assert.Equal(1, debugger.DetachRequests);
        Assert.Equal(0, debugger.Kills);
        Assert.True(debugger.HasExited && debugger.Disposed);
        Assert.Empty(Directory.GetDirectories(directory));
    }

    [Fact]
    public async Task AttachTimeoutSettlesOwnedDebuggerAndDoesNotWaitForQueryInput()
    {
        var debugger = new ControlledDebugger();
        await using var capture = await ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true,
            _ => debugger, default, TimeSpan.FromMilliseconds(20));
        Assert.Equal("Native crash capture: not reported (attach-timeout).", capture.Report);
        Assert.True(debugger.HasExited && debugger.Disposed);
        Assert.Equal(1, debugger.DetachRequests);
        Assert.Empty(Directory.GetDirectories(directory));
    }

    [Fact]
    public async Task ControlledExitSettlesBothPendingReadsWithoutTheInitiatingContext()
    {
        var debugger = new ControlledDebugger();
        var heldContext = new HeldSynchronizationContext();
        var previousContext = SynchronizationContext.Current;
        Task<int> stdout, stderr;
        try
        {
            SynchronizationContext.SetSynchronizationContext(heldContext);
            stdout = debugger.Output.ReadAsync(new byte[1]).AsTask();
            stderr = debugger.Errors.ReadAsync(new byte[1]).AsTask();
        }
        finally { SynchronizationContext.SetSynchronizationContext(previousContext); }
        debugger.ExitNow();
        try
        {
            Assert.True(debugger.HasExited);
            Assert.True(stdout.IsCompleted && stderr.IsCompleted,
                "A controlled exit must settle EOF reads without waiting for the test synchronization context.");
        }
        finally
        {
            heldContext.Drain();
            var reads = await Task.WhenAll(stdout, stderr).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Equal([0, 0], reads);
            debugger.Dispose();
        }
    }

    [Fact]
    public async Task PipePumpSettlesWithoutPostingBackToTheInitiatingContext()
    {
        await using var capture = ReadbackCdbCapture.Disabled();
        using var stream = new QueueStream();
        var heldContext = new HeldSynchronizationContext();
        var previousContext = SynchronizationContext.Current;
        Task pump;
        try
        {
            SynchronizationContext.SetSynchronizationContext(heldContext);
            pump = capture.PumpAsync(stream, stdout: true);
        }
        finally { SynchronizationContext.SetSynchronizationContext(previousContext); }
        stream.End();
        try { Assert.True(pump.IsCompleted, "EOF draining must not wait for the original test synchronization context."); }
        finally { heldContext.Drain(); await pump.WaitAsync(TimeSpan.FromSeconds(2)); }
    }

    [Fact]
    public async Task CancellationSettlesOwnedDebuggerWithoutChangingOriginalCancellation()
    {
        var debugger = new ControlledDebugger();
        using var cancellation = new CancellationTokenSource();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attach = ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true,
            _ => { started.SetResult(); return debugger; }, cancellation.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(2));
        cancellation.Cancel();
        await using var capture = await attach.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(cancellation.IsCancellationRequested);
        Assert.Equal("Native crash capture: not reported (attach-cancelled).", capture.Report);
        Assert.Equal("Native debugger startup: exit-before-readiness=not-reported.", capture.StartupReport);
        Assert.Equal(0, debugger.ExitCodeReads);
        Assert.True(debugger.HasExited && debugger.Disposed);
    }

    [Theory]
    [InlineData(0, "0x00000000")]
    [InlineData(1, "0x00000001")]
    [InlineData(-1073741819, "0xC0000005")]
    [InlineData(null, "not-reported")]
    public async Task EarlyDebuggerExitIsObservedBeforeCleanupWithoutReplacingPrimaryFailure(int? code, string formatted)
    {
        var debugger = new ControlledDebugger { ExitCodeAfterExit = code };
        debugger.ExitNow();
        await using var capture = await ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true,
            _ => debugger, default);
        Assert.Equal("Native crash capture: not reported (attach-failed).", capture.Report);
        Assert.Equal($"Native debugger startup: exit-before-readiness={formatted}.", capture.StartupReport);
        Assert.Equal(1, debugger.ExitCodeReads);
        Assert.True(debugger.ExitCodeReadBeforeCleanup);
        Assert.Equal(0, debugger.DetachRequests);
        Assert.Equal(0, debugger.Kills);
    }

    [Fact]
    public async Task UnavailableExitCodeRemainsUnknownWithoutLeakingGetterFailure()
    {
        var debugger = new ControlledDebugger { ThrowOnExitCodeRead = true };
        debugger.ExitNow();
        await using var capture = await ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true,
            _ => debugger, default);
        Assert.Equal("Native crash capture: not reported (attach-failed).", capture.Report);
        Assert.Equal("Native debugger startup: exit-before-readiness=not-reported.", capture.StartupReport);
        Assert.Equal(1, debugger.ExitCodeReads);
        Assert.True(debugger.ExitCodeReadBeforeCleanup);
    }

    [Fact]
    public async Task ExitDuringForcedCleanupCannotBecomeAPreReadinessObservation()
    {
        var debugger = new ControlledDebugger { DetachCompletes = false, ExitCodeAfterExit = -1 };
        await using var capture = await ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true,
            _ => debugger, default, TimeSpan.FromMilliseconds(20));
        Assert.Equal("Native crash capture: not reported (attach-timeout).", capture.Report);
        Assert.Equal("Native debugger startup: exit-before-readiness=not-reported.", capture.StartupReport);
        Assert.Equal(0, debugger.ExitCodeReads);
        Assert.Equal(1, debugger.DetachRequests);
        Assert.Equal(1, debugger.Kills);
        Assert.True(debugger.HasExited && debugger.Disposed);
        await capture.CompleteAsync();
        Assert.Equal(0, debugger.ExitCodeReads);
    }

    [Fact]
    public async Task OverflowContinuesDrainingBothPipesAndNeverRetainsRawOutput()
    {
        var debugger = new ControlledDebugger();
        var privateText = new string('X', ReadbackCdbOutput.InputLimit + 4096);
        debugger.Stdout.Write(privateText);
        debugger.Stderr.Write(privateText);
        await using var capture = await ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true,
            _ => debugger, default);
        Assert.Equal("Native crash capture: not reported (output-limit).", capture.Report);
        Assert.Equal(privateText.Length, debugger.Stdout.BytesRead);
        Assert.Equal(privateText.Length, debugger.Stderr.BytesRead);
        Assert.True(debugger.HasExited && debugger.Disposed);
    }

    [Fact]
    public async Task CleanupEscalatesToExactOwnedDebuggerOnlyAndIsIdempotent()
    {
        var debugger = new ControlledDebugger { DetachCompletes = false };
        debugger.Stdout.Write("CONSTELLATE_DEBUG_READY\n");
        await using var capture = await ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true,
            _ => debugger, default);
        await capture.CompleteAsync();
        await capture.CompleteAsync();
        Assert.Equal(1, debugger.DetachRequests);
        Assert.Equal(1, debugger.Kills);
        Assert.True(debugger.HasExited && debugger.Disposed);
    }

    [Fact]
    public async Task EarlyDebuggerExitReturnsFixedUnavailableReasonAndSettles()
    {
        var debugger = new ControlledDebugger();
        debugger.ExitNow();
        await using var capture = await ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true,
            _ => debugger, default);
        Assert.Equal("Native crash capture: not reported (attach-failed).", capture.Report);
        Assert.True(debugger.Disposed);
    }

    [Fact]
    public async Task ReadFailureSettlesDebuggerAndDisposalFailureIsReportedWithoutLeakingExceptions()
    {
        var debugger = new ControlledDebugger { ThrowOnDispose = true };
        debugger.Stdout.ReadFailure = new IOException("C:\\private\\token-read-secret");
        await using var capture = await ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true,
            _ => debugger, default);
        Assert.True(debugger.HasExited && debugger.Disposed);
        Assert.Equal("Native crash capture: not reported (debugger-cleanup-unconfirmed).", capture.Report);
        Assert.Equal(1, debugger.DetachRequests);
    }

    [Fact]
    public async Task CompletedCrashCaptureSurvivesOwnedDebuggerExitAndIsNeverAnExitSubstitute()
    {
        var debugger = new ControlledDebugger();
        debugger.Stdout.Write("CONSTELLATE_DEBUG_READY\nCONSTELLATE_AV_BEGIN\nExceptionCode: c0000005 (Access violation)\n00 ntdll!Fault+0x11\nCONSTELLATE_AV_END\n");
        debugger.ExitNow();
        await using var capture = await ReadbackCdbCapture.AttachAsync(417, directory, DebuggerPath, true,
            _ => debugger, default);
        Assert.Equal("Native crash capture: attached; exception 0xC0000005\n#00 ntdll!Fault+0x11", await capture.CompleteAsync());
        Assert.True(debugger.HasExited && debugger.Disposed);
        Assert.Equal(0, debugger.Kills);
    }

    public void Dispose()
    {
        File.Delete(DebuggerPath);
        Directory.Delete(directory); // Fails if owned lifecycle cleanup left anything behind.
    }

    private sealed class ControlledDebugger : IReadbackDebugger
    {
        private readonly TaskCompletionSource exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal QueueStream Stdout { get; } = new();
        internal QueueStream Stderr { get; } = new();
        public Stream Output => Stdout;
        public Stream Errors => Stderr;
        public bool HasExited => exit.Task.IsCompleted;
        public int? ExitCode
        {
            get
            {
                ExitCodeReads++;
                ExitCodeReadBeforeCleanup = DetachRequests == 0 && Kills == 0 && !Disposed;
                if (ThrowOnExitCodeRead) throw new IOException("C:\\private\\exit-code-token-secret");
                return HasExited ? ExitCodeAfterExit : null;
            }
        }
        public Task Exit => exit.Task;
        internal bool DetachCompletes { get; init; } = true;
        internal bool ThrowOnDispose { get; init; }
        internal int? ExitCodeAfterExit { get; init; } = 0;
        internal bool ThrowOnExitCodeRead { get; init; }
        internal int ExitCodeReads { get; private set; }
        internal bool ExitCodeReadBeforeCleanup { get; private set; }
        internal bool Disposed { get; private set; }
        internal int DetachRequests { get; private set; }
        internal int Kills { get; private set; }
        public void RequestDetach() { DetachRequests++; if (DetachCompletes) ExitNow(); }
        public void Kill() { Kills++; ExitNow(); }
        internal void ExitNow() { Stdout.End(); Stderr.End(); exit.TrySetResult(); }
        public void Dispose()
        {
            Disposed = true; Stdout.Dispose(); Stderr.Dispose();
            if (ThrowOnDispose) throw new IOException("C:\\private\\token-dispose-secret");
        }
    }

    private sealed class QueueStream : Stream
    {
        private readonly object gate = new();
        private readonly Queue<byte[]> queue = new();
        private byte[] current = [];
        private int position;
        private bool ended;
        private TaskCompletionSource<int>? pending;
        private Memory<byte> pendingBuffer;
        private CancellationTokenRegistration pendingCancellation;
        internal long BytesRead { get; private set; }
        internal IOException? ReadFailure { get; set; }
        internal void Write(string value)
        {
            lock (gate)
            {
                if (ended) throw new InvalidOperationException("Controlled stream already ended.");
                queue.Enqueue(Encoding.ASCII.GetBytes(value));
                if (pending is not null) CompletePending(CopyNext(pendingBuffer));
            }
        }
        internal void End()
        {
            lock (gate)
            {
                ended = true;
                if (pending is not null) CompletePending(0);
            }
        }
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            lock (gate)
            {
                if (ReadFailure is { } failure) throw failure;
                cancellationToken.ThrowIfCancellationRequested();
                if (position != current.Length || queue.Count != 0) return ValueTask.FromResult(CopyNext(buffer));
                if (ended) return ValueTask.FromResult(0);
                if (pending is not null) throw new InvalidOperationException("Only one controlled reader is supported.");
                // Deliberately inline: fixture EOF must settle before its exit acknowledgement,
                // independent of thread-pool scheduling and the initiating synchronization context.
                var completion = pending = new TaskCompletionSource<int>();
                pendingBuffer = buffer;
                pendingCancellation = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
                return new ValueTask<int>(completion.Task);
            }
        }
        private int CopyNext(Memory<byte> buffer)
        {
            if (position == current.Length) { current = queue.Dequeue(); position = 0; }
            var count = Math.Min(buffer.Length, current.Length - position);
            current.AsMemory(position, count).CopyTo(buffer);
            position += count; BytesRead += count;
            return count;
        }
        private void CompletePending(int count)
        {
            var completion = pending!;
            pending = null;
            pendingBuffer = default;
            pendingCancellation.Unregister();
            // Model an I/O completion outside xUnit's context. Otherwise even a context-free
            // consumer may defer its continuation merely because this callback runs inside xUnit.
            var previousContext = SynchronizationContext.Current;
            try { SynchronizationContext.SetSynchronizationContext(null); completion.TrySetResult(count); }
            finally { SynchronizationContext.SetSynchronizationContext(previousContext); }
        }
        protected override void Dispose(bool disposing) { if (disposing) End(); base.Dispose(disposing); }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class HeldSynchronizationContext : SynchronizationContext
    {
        private readonly System.Collections.Concurrent.ConcurrentQueue<(SendOrPostCallback Callback, object? State)> pending = new();
        public override void Post(SendOrPostCallback callback, object? state) => pending.Enqueue((callback, state));
        internal void Drain()
        {
            while (pending.TryDequeue(out var work)) work.Callback(work.State);
        }
    }
}
