using System.Diagnostics;
using System.Text;
using System.Threading.Channels;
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
        foreach (var flag in new[] { "-pd", "-G", "-noshell", "-nosqm", "-sins", "-netsyms" }) Assert.Contains(flag, invocation.ArgumentList);
        foreach (var name in new[] { "_NT_SYMBOL_PATH", "_NT_ALT_SYMBOL_PATH", "_NT_SOURCE_PATH", "_NT_ALT_SOURCE_PATH" })
            Assert.False(invocation.Environment.ContainsKey(name));
        var script = invocation.ArgumentList[invocation.ArgumentList.IndexOf("-cf") + 1];
        Assert.Equal(ReadbackCdbCapture.Commands, await File.ReadAllTextAsync(script));
        Assert.Contains("kcnL 20", ReadbackCdbCapture.Commands);
        Assert.Contains("; gn\" av", ReadbackCdbCapture.Commands);
        Assert.DoesNotContain(".dump", ReadbackCdbCapture.Commands);
        // The target's original exit is not exposed through this interface or substituted by the helper.
        Assert.Equal("Native crash capture: attached; no second-chance access violation observed.", await capture.CompleteAsync());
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
        Assert.True(debugger.HasExited && debugger.Disposed);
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
        public Task Exit => exit.Task;
        internal bool DetachCompletes { get; init; } = true;
        internal bool ThrowOnDispose { get; init; }
        internal bool Disposed { get; private set; }
        internal int DetachRequests { get; private set; }
        internal int Kills { get; private set; }
        public void RequestDetach() { DetachRequests++; if (DetachCompletes) ExitNow(); }
        public void Kill() { Kills++; ExitNow(); }
        internal void ExitNow() { exit.TrySetResult(); Stdout.End(); Stderr.End(); }
        public void Dispose()
        {
            Disposed = true; Stdout.Dispose(); Stderr.Dispose();
            if (ThrowOnDispose) throw new IOException("C:\\private\\token-dispose-secret");
        }
    }

    private sealed class QueueStream : Stream
    {
        private readonly Channel<byte[]> queue = Channel.CreateUnbounded<byte[]>();
        private byte[] current = [];
        private int position;
        internal long BytesRead { get; private set; }
        internal IOException? ReadFailure { get; set; }
        internal void Write(string value) => queue.Writer.TryWrite(Encoding.ASCII.GetBytes(value));
        internal void End() => queue.Writer.TryComplete();
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (ReadFailure is { } failure) throw failure;
            if (position == current.Length)
            {
                try { current = await queue.Reader.ReadAsync(cancellationToken); position = 0; }
                catch (ChannelClosedException) { return 0; }
            }
            var count = Math.Min(buffer.Length, current.Length - position);
            current.AsMemory(position, count).CopyTo(buffer);
            position += count; BytesRead += count;
            return count;
        }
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
}
