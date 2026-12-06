using System.Text;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeCodingLifetimeTests
{
    [Fact]
    public async Task CancellationPublishesOneCloseOwnerAndRetainsTheOriginalBridgeObserver()
    {
        var sink = new ClaudeCaptureTests.RecordingSink();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var observer = new TaskCompletionSource<ClaudeBridgeExitFacts>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task? reentered = null; ClaudeCodingRun? run = null; var observations = 0;
        var options = new ClaudeCodingOptions(ClaudeCaptureTests.LaunchOptions("wait"), ClaudeCodingRole.Importer, "qualification", "Synthetic task only.", Encoding.UTF8.GetBytes("ABI."),
            sink.Record, _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray()))
        {
            ObserveBridge = (_, ct) =>
            {
                Interlocked.Increment(ref observations);
                ct.Register(() => reentered = run!.DisposeAsync().AsTask()); entered.SetResult();
                return observer.Task; // Deliberately noncooperative, owned and explicitly released below.
            }
        };
        run = new(options); var original = run.ExecuteAsync();
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var close = run.DisposeAsync().AsTask(); Assert.Same(close, run.DisposeAsync().AsTask());
            Assert.Same(close, reentered); Assert.False(close.IsCompleted);
            var result = await original.WaitAsync(TimeSpan.FromSeconds(15));
            Assert.Equal(ClaudeCodingState.Unconfirmed, result.Facts.State); Assert.Null(result.Source);
            Assert.False(close.IsCompleted); Assert.Equal(1, observations);
            observer.SetResult(new(false, false, null, null, false)); await close.WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally { observer.TrySetResult(new(false, false, null, null, false)); await run.DisposeAsync(); }
    }

    /// <summary>
    /// The owner learns that the role's process has ended when its run of the process returns, after the exit and the drain of
    /// its output, while the bridge is still being settled: a window stops drawing the role's open call as work then, not only
    /// when the whole attempt completes.
    /// </summary>
    [Fact]
    public async Task TheProcessEndIsReportedBeforeTheAttemptSettlesItsBridge()
    {
        var sink = new ClaudeCaptureTests.RecordingSink();
        var observer = new TaskCompletionSource<ClaudeBridgeExitFacts>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reports = 0;
        var options = new ClaudeCodingOptions(ClaudeCaptureTests.LaunchOptions("fail"), ClaudeCodingRole.Importer, "qualification", "Synthetic task only.",
            Encoding.UTF8.GetBytes("ABI."), sink.Record, _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray()))
        {
            ObserveBridge = (_, _) => observer.Task, // Held until it is released below.
            ProcessEnded = () => { Interlocked.Increment(ref reports); ended.TrySetResult(); }
        };
        await using var run = new ClaudeCodingRun(options);
        var execution = run.ExecuteAsync();
        try
        {
            await ended.Task.WaitAsync(TimeSpan.FromSeconds(15));
            Assert.False(execution.IsCompleted, "The attempt is still settling its bridge.");
            observer.SetResult(new(true, true, 0, true, false));
            var result = await execution.WaitAsync(TimeSpan.FromSeconds(15));
            Assert.True(result.Facts.ProcessStarted);
            Assert.Equal(1, reports);
        }
        finally { observer.TrySetResult(new(false, false, null, null, false)); }
    }

    [Fact]
    public async Task FlushAfterPublishedDisposalCannotAdmitAnotherSinkAttempt()
    {
        var calls = 0;
        var run = FailingStart((_, _) => { Interlocked.Increment(ref calls); return Task.FromException<RecordedEvent>(new IOException("synthetic lost acknowledgement")); });
        await run.ExecuteAsync().WaitAsync(TimeSpan.FromSeconds(15)); Assert.Equal(1, calls);
        await run.DisposeAsync();
        Assert.Throws<ObjectDisposedException>(() => { _ = run.FlushRecordingAsync(); }); Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CloseJoinsAnAlreadyAdmittedNoncooperativeRetryAndRejectsLaterFlushes(bool synchronousEntry)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var blockingRelease = new ManualResetEventSlim(); SceneEvent? original = null; var calls = 0;
        var run = FailingStart((value, _) =>
        {
            var attempt = Interlocked.Increment(ref calls); original ??= value;
            if (attempt == 1) return Task.FromException<RecordedEvent>(new IOException("synthetic lost acknowledgement"));
            Assert.Equal(SceneEventJson.Serialize(original), SceneEventJson.Serialize(value));
            entered.SetResult();
            if (synchronousEntry) { blockingRelease.Wait(); return Task.FromResult(ClaudeCaptureTests.RecordingSink.Receipt(value, 1)); }
            return release.Task;
        });
        try
        {
            await run.ExecuteAsync().WaitAsync(TimeSpan.FromSeconds(15)); Assert.Equal(1, calls);
            var flush = run.FlushRecordingAsync(); await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            var close = run.DisposeAsync().AsTask(); Assert.Same(close, run.DisposeAsync().AsTask());
            Assert.Throws<ObjectDisposedException>(() => { _ = run.FlushRecordingAsync(); });
            await Assert.ThrowsAsync<InvalidDataException>(() => flush.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.False(close.IsCompleted); Assert.Equal(2, calls);
            release.SetResult(ClaudeCaptureTests.RecordingSink.Receipt(original!, 1)); blockingRelease.Set();
            await close.WaitAsync(TimeSpan.FromSeconds(10)); Assert.Equal(2, calls);
        }
        finally
        {
            if (original is not null) release.TrySetResult(ClaudeCaptureTests.RecordingSink.Receipt(original, 1));
            else release.TrySetException(new InvalidDataException("synthetic setup unavailable"));
            blockingRelease.Set(); await run.DisposeAsync();
        }
    }

    private static ClaudeCodingRun FailingStart(ClaudeEventSink sink) => new(new(ClaudeCaptureTests.LaunchOptions("fail"), ClaudeCodingRole.Importer,
        "qualification", "Synthetic task.", Encoding.UTF8.GetBytes("ABI."), sink, _ => Task.FromResult<IReadOnlyList<RecordedEvent>>([]))
    { EventTimeout = TimeSpan.FromSeconds(1), ObserveBridge = (_, _) => Task.FromResult(new ClaudeBridgeExitFacts(false, false, null, null, false)) });
}
