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
}
