using System.Collections;
using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Store.Relate.Tests;

public sealed class LocalProcessFailureObservationTests(ITestOutputHelper output)
{
    [Fact]
    public async Task CallerCancellationAndOwnedCleanupSettleWithoutTheInitiatingSynchronizationContext()
    {
        using var cancellation = new CancellationTokenSource();
        var held = new HeldSynchronizationContext();
        var previous = SynchronizationContext.Current;
        Task<(int Exit, byte[] Bytes)> original;
        try
        {
            SynchronizationContext.SetSynchronizationContext(held);
            original = GitWorkspaceDiscovery.ProcessAsync(WaitingChild(), null, 32768, TimeSpan.FromSeconds(20), cancellation.Token);
        }
        finally { SynchronizationContext.SetSynchronizationContext(previous); }

        Task? first = null;
        try
        {
            cancellation.Cancel();
            first = await Task.WhenAny(original, held.FirstPost).WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally
        {
            held.Release();
            var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                ProcessFailureOutput.ObserveAsync(() => original, output));
            var observation = Assert.IsType<LocalProcessFailureObservation>(LocalProcessFailureObservation.TryRead(error));
            Assert.True(observation.CallerCancellationRequested); Assert.True(observation.LinkedCancellationRequested);
            Assert.True(observation.CleanupJoined);
            Assert.Equal(TaskStatus.RanToCompletion, observation.ReapAfterCleanup);
            Assert.Equal(TaskStatus.RanToCompletion, observation.WriteAfterCleanup);
            Assert.Contains(observation.StdoutAfterCleanup, new TaskStatus?[] { TaskStatus.Canceled, TaskStatus.RanToCompletion });
            Assert.Contains(observation.StderrAfterCleanup, new TaskStatus?[] { TaskStatus.Canceled, TaskStatus.RanToCompletion });
            Assert.NotNull(observation.ExitCode);
        }
        Assert.Same(original, first);
        Assert.False(held.FirstPost.IsCompleted);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CanceledOriginalOperationRecordsFixedFactsOnlyAfterItsOwnedTasksJoin(bool callerCancels)
    {
        using var cancellation = new CancellationTokenSource();
        if (callerCancels) cancellation.CancelAfter(TimeSpan.FromMilliseconds(500));
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ProcessFailureOutput.ObserveAsync(async () =>
        {
            await GitWorkspaceDiscovery.ProcessAsync(WaitingChild(), null, 32768,
                callerCancels ? TimeSpan.FromSeconds(20) : TimeSpan.FromMilliseconds(500), cancellation.Token);
        }, output));

        var observation = Assert.IsType<LocalProcessFailureObservation>(LocalProcessFailureObservation.TryRead(error));
        Assert.Equal(callerCancels, observation.CallerCancellationRequested);
        Assert.True(observation.LinkedCancellationRequested);
        Assert.True(error.CancellationToken.IsCancellationRequested);
        Assert.True(observation.CleanupJoined);
        Assert.False(observation.ExitedBeforeStop);
        Assert.True(observation.StopRequested);
        Assert.Equal(TaskStatus.RanToCompletion, observation.ReapAfterCleanup);
        Assert.Equal(TaskStatus.RanToCompletion, observation.WriteAfterCleanup);
        Assert.Contains(observation.StdoutAfterCleanup, new TaskStatus?[] { TaskStatus.Canceled, TaskStatus.RanToCompletion });
        Assert.Contains(observation.StderrAfterCleanup, new TaskStatus?[] { TaskStatus.Canceled, TaskStatus.RanToCompletion });
        Assert.Contains(observation.ExitAfterCleanup, new TaskStatus?[] { TaskStatus.Canceled, TaskStatus.RanToCompletion });
        Assert.NotNull(observation.ExitCode);
        Assert.NotNull(observation.StartEnteredMs); Assert.NotNull(observation.StartReturnedMs);
        Assert.NotNull(observation.FailureObservedMs); Assert.NotNull(observation.CleanupEnteredMs); Assert.NotNull(observation.CleanupFinishedMs);
        Assert.True(observation.StartEnteredMs <= observation.StartReturnedMs);
        Assert.True(observation.StartReturnedMs <= observation.FailureObservedMs);
        Assert.True(observation.FailureObservedMs <= observation.CleanupEnteredMs);
        Assert.True(observation.CleanupEnteredMs <= observation.CleanupFinishedMs);
        Assert.DoesNotContain("private-controlled-output", ProcessFailureOutput.Format(observation), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FailureOutputKeepsTheSameErrorAndNeverFormatsUnknownDataOrLetsOutputReplaceIt()
    {
        var error = new IOException("private-controlled-message", new Exception("private-controlled-inner"));
        error.Data["private-controlled-path"] = "C:\\private-controlled-path";
        var observation = new LocalProcessFailureObservation { CallerCancellationRequested = false, LinkedCancellationRequested = true };
        LocalProcessFailureObservation.TryAttach(error, observation);
        var captured = new CapturedOutput();
        Assert.Same(error, await Assert.ThrowsAsync<IOException>(() => ProcessFailureOutput.ObserveAsync(() => Task.FromException(error), captured)));
        var line = Assert.Single(captured.Lines);
        Assert.Contains("start-return-ms=not reported", line, StringComparison.Ordinal);
        Assert.Contains("exit-code=not reported", line, StringComparison.Ordinal);
        Assert.DoesNotContain("private-controlled", line, StringComparison.Ordinal);
        Assert.True(line.Length < 2048);
        Assert.Same(error, await Assert.ThrowsAsync<IOException>(() => ProcessFailureOutput.ObserveAsync(() => Task.FromException(error), new UnavailableOutput())));

        var inaccessible = new InaccessibleDataException();
        LocalProcessFailureObservation.TryAttach(inaccessible, observation);
        Assert.Null(LocalProcessFailureObservation.TryRead(inaccessible));
        Assert.Same(inaccessible, await Assert.ThrowsAsync<InaccessibleDataException>(() =>
            ProcessFailureOutput.ObserveAsync(() => Task.FromException(inaccessible), new UnavailableOutput())));
        var quiet = new CapturedOutput();
        await ProcessFailureOutput.ObserveAsync(() => Task.CompletedTask, quiet);
        Assert.Empty(quiet.Lines);
    }

    private static ProcessStartInfo WaitingChild()
    {
        var start = new ProcessStartInfo(OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "ping.exe") : "/bin/sleep")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        if (OperatingSystem.IsWindows())
        {
            start.ArgumentList.Add("-n"); start.ArgumentList.Add("30"); start.ArgumentList.Add("127.0.0.1");
        }
        else start.ArgumentList.Add("30");
        return start;
    }

    private sealed class HeldSynchronizationContext : SynchronizationContext
    {
        private readonly object sync = new();
        private readonly Queue<(SendOrPostCallback Callback, object? State)> pending = new();
        private readonly TaskCompletionSource firstPost = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool released;
        internal Task FirstPost => firstPost.Task;
        public override void Post(SendOrPostCallback callback, object? state)
        {
            lock (sync)
            {
                if (!released) { pending.Enqueue((callback, state)); firstPost.TrySetResult(); return; }
            }
            Dispatch(callback, state);
        }
        internal void Release()
        {
            (SendOrPostCallback Callback, object? State)[] queued;
            lock (sync) { released = true; queued = pending.ToArray(); pending.Clear(); }
            foreach (var work in queued) Dispatch(work.Callback, work.State);
        }
        private static void Dispatch(SendOrPostCallback callback, object? state)
        {
            var previous = Current;
            try { SetSynchronizationContext(null); callback(state); }
            finally { SetSynchronizationContext(previous); }
        }
    }

    private sealed class CapturedOutput : ITestOutputHelper
    {
        public List<string> Lines { get; } = [];
        public void WriteLine(string message) => Lines.Add(message);
        public void WriteLine(string format, params object[] args) => Lines.Add(string.Format(format, args));
    }

    private sealed class UnavailableOutput : ITestOutputHelper
    {
        public void WriteLine(string message) => throw new IOException("private-controlled-output-failure");
        public void WriteLine(string format, params object[] args) => throw new IOException("private-controlled-output-failure");
    }

    private sealed class InaccessibleDataException : Exception
    {
        public override IDictionary Data => throw new IOException("private-controlled-data-failure");
    }
}
