using System.Collections.Concurrent;
using Xunit;

namespace Constellate.App.Tests;

public sealed class ShutdownTests
{
    [Fact]
    public async Task SynchronousShutdownDoesNotDependOnAStoppedDispatcherContext()
    {
        var context = new NonPumpingContext();
        var disposal = new AsynchronousDisposal();
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var shutdownThread = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(context);
            try { Program.DisposeOwnedReplay(disposal); completed.TrySetResult(); }
            catch (Exception error) { completed.TrySetException(error); }
        }) { IsBackground = true };
        shutdownThread.Start();
        try
        {
            var outcome = await Task.WhenAny(completed.Task, context.Posted.Task)
                .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.Same(completed.Task, outcome);
            await completed.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.True(disposal.Finished);
            Assert.Equal(0, context.PostCount);
        }
        finally
        {
            // Release the old implementation's captured continuation even when this regression fails.
            context.ReleaseForCleanup();
            Assert.True(shutdownThread.Join(TimeSpan.FromSeconds(5)), "The shutdown test thread must not remain blocked.");
        }
    }

    private sealed class AsynchronousDisposal : IAsyncDisposable
    {
        public bool Finished { get; private set; }
        public async ValueTask DisposeAsync()
        {
            await Task.Yield();
            Finished = true;
        }
    }

    private sealed class NonPumpingContext : SynchronizationContext
    {
        private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> pending = new();
        private int posts;
        public int PostCount => Volatile.Read(ref posts);
        public TaskCompletionSource Posted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override void Post(SendOrPostCallback callback, object? state)
        {
            pending.Enqueue((callback, state));
            Interlocked.Increment(ref posts);
            Posted.TrySetResult();
        }
        public void ReleaseForCleanup()
        {
            while (pending.TryDequeue(out var item)) item.Callback(item.State);
        }
    }
}
