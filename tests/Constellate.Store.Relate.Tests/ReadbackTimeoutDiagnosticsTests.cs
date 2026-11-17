using Xunit;
using Constellate.Contracts;

namespace Constellate.Store.Relate.Tests;

// Controlled original-task settlement only. No Process, Relate, debugger, Git, store or source fixture.
public sealed class ReadbackTimeoutDiagnosticsTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReceiptObservationFailureReturnsMissingFactsInsteadOfPreventingTheOriginalReadback(bool synchronous)
    {
        Task<EventPage> Read(CancellationToken _)
        {
            if (synchronous) throw new IOException("PRIVATE_RECEIPT_FAILURE");
            return Task.FromException<EventPage>(new IOException("PRIVATE_RECEIPT_FAILURE"));
        }
        var result = await StoreBehaviorTests.ObserveReadbackReceiptsAsync(Read);
        Assert.Equal(StoreBehaviorTests.ReadbackReceiptState.Failed, result.State);
        Assert.Null(result.Complete); Assert.Null(result.Events); Assert.Null(result.Approvals); Assert.Null(result.Succeeded);
        var original = await StoreBehaviorTests.CompleteReadbackAsync(() => Task.CompletedTask,
            Task.FromResult("original output"), Task.FromResult(""), () => { });
        Assert.True(original.Reaped); Assert.Equal("original output", original.Output);
    }

    [Fact]
    public async Task ReceiptCancellationRetainsItsOriginalReadAndSettlesBeforeCreatingTheNativeBudget()
    {
        var cancelled = NewSignal(); var releaseOriginal = NewSignal();
        Task<EventPage>? original = null; CancellationToken? receiptToken = null;
        async Task<EventPage> HeldRead(CancellationToken ct)
        {
            receiptToken = ct;
            using var registration = ct.Register(() => cancelled.TrySetResult());
            await releaseOriginal.Task;
            ct.ThrowIfCancellationRequested();
            return new([], null);
        }
        var observation = StoreBehaviorTests.ObserveReadbackReceiptsAsync(ct => original = HeldRead(ct), TimeSpan.Zero);
        await cancelled.Task;
        Assert.NotNull(original); Assert.False(original.IsCompleted); Assert.False(observation.IsCompleted);
        releaseOriginal.SetResult();
        var result = await observation;
        Assert.True(original.IsCompleted); Assert.True(receiptToken!.Value.IsCancellationRequested);
        Assert.Equal(StoreBehaviorTests.ReadbackReceiptState.Cancelled, result.State);
        Assert.Null(result.Events); Assert.Null(result.Applied);
        using var nativeBudget = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        Assert.False(nativeBudget.IsCancellationRequested); Assert.NotEqual(receiptToken.Value, nativeBudget.Token);
    }

    [Fact]
    public async Task AlreadyCompletedOriginalStreamsAreObservedAfterTheOriginalReap()
    {
        var reaped = false;
        var result = await StoreBehaviorTests.CompleteReadbackAsync(() => { reaped = true; return Task.CompletedTask; },
            Task.FromResult("stdout"), Task.FromResult("stderr"), () => throw new InvalidOperationException("must_not_close"));
        Assert.True(reaped); Assert.True(result.Reaped); Assert.False(result.CleanupFailed); Assert.False(result.ForcedPipeClose);
        Assert.Equal(StoreBehaviorTests.ReadbackDrainState.Completed, result.OutputState);
        Assert.Equal(StoreBehaviorTests.ReadbackDrainState.Completed, result.ErrorState);
        Assert.Equal("stdout", result.Output); Assert.Equal("stderr", result.Error);
    }

    [Fact]
    public async Task CompletionJoinsBothOriginalReadsAndTheOriginalReap()
    {
        var entered = NewSignal(); var release = NewSignal();
        var stdout = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stderr = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var completion = StoreBehaviorTests.CompleteReadbackAsync(async () => { entered.SetResult(); await release.Task; },
            stdout.Task, stderr.Task, () => throw new InvalidOperationException("must_not_close"));
        await entered.Task;
        stdout.SetResult("original output"); Assert.False(completion.IsCompleted);
        release.SetResult(); Assert.False(completion.IsCompleted);
        stderr.SetResult("original error");
        var result = await completion;
        Assert.True(result.Reaped); Assert.False(result.ForcedPipeClose);
        Assert.Equal("original output", result.Output); Assert.Equal("original error", result.Error);
    }

    [Fact]
    public async Task CleanupObservationTimeoutClosesOnlyOriginalPipesAndStillRetainsBothReads()
    {
        var closeEntered = NewSignal();
        var stdout = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stderr = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var completion = StoreBehaviorTests.CompleteReadbackAsync(() => Task.CompletedTask, stdout.Task, stderr.Task,
            () => closeEntered.SetResult(), TimeSpan.Zero);
        await closeEntered.Task;
        Assert.False(completion.IsCompleted);
        stdout.SetResult("partial retained output"); Assert.False(completion.IsCompleted);
        stderr.SetResult("");
        var result = await completion;
        Assert.True(result.ForcedPipeClose); Assert.False(result.CleanupFailed); Assert.True(result.Reaped);
        Assert.Equal("partial retained output", result.Output); Assert.Equal("", result.Error);
    }

    [Fact]
    public async Task FaultedAndCancelledReadsRemainDistinctFromSuccessfulEmptyStreams()
    {
        var result = await StoreBehaviorTests.CompleteReadbackAsync(() => Task.CompletedTask,
            Task.FromException<string>(new IOException("PRIVATE_FAULT")), Task.FromCanceled<string>(new CancellationToken(true)), () => { });
        Assert.True(result.Reaped); Assert.False(result.ForcedPipeClose);
        Assert.Equal(StoreBehaviorTests.ReadbackDrainState.Faulted, result.OutputState);
        Assert.Equal(StoreBehaviorTests.ReadbackDrainState.Cancelled, result.ErrorState);
        Assert.Null(result.Output); Assert.Null(result.Error);
        Assert.Equal(StoreBehaviorTests.ReadbackDrainState.NotStarted, StoreBehaviorTests.DrainState(null));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CleanupAndStreamFailuresNeverReplaceTheOriginalExceptionOrItsThrowSite(bool cancelled)
    {
        Exception original = cancelled ? new OperationCanceledException("primary cancellation") : new IOException("primary IO");
        StoreBehaviorTests.ReadbackCompletion? completion = null;
        async Task OriginalOperation()
        {
            try { ThrowOriginal(original); }
            finally
            {
                completion = await StoreBehaviorTests.CompleteReadbackAsync(() => Task.FromException(new IOException("private reap failure")),
                    Task.FromException<string>(new IOException("private stream failure")), Task.FromResult(""), () => { });
            }
        }
        var observed = await Record.ExceptionAsync(OriginalOperation);
        Assert.Same(original, observed); Assert.Contains(nameof(ThrowOriginal), observed!.StackTrace, StringComparison.Ordinal);
        Assert.NotNull(completion); Assert.False(completion.Reaped); Assert.True(completion.CleanupFailed);
        Assert.Equal(StoreBehaviorTests.ReadbackDrainState.Faulted, completion.OutputState);
        Assert.Equal(StoreBehaviorTests.ReadbackDrainState.Completed, completion.ErrorState);
    }

    [Fact]
    public async Task ForcedPipeCloseFailureIsSeparateAndOriginalReadsStillSettle()
    {
        var stdout = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stderr = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var result = await StoreBehaviorTests.CompleteReadbackAsync(() => Task.CompletedTask, stdout.Task, stderr.Task, () =>
        {
            stdout.SetException(new IOException("private output close")); stderr.SetCanceled();
            throw new IOException("private close failure");
        }, TimeSpan.Zero);
        Assert.True(result.Reaped); Assert.True(result.CleanupFailed); Assert.True(result.ForcedPipeClose);
        Assert.Equal(StoreBehaviorTests.ReadbackDrainState.Faulted, result.OutputState);
        Assert.Equal(StoreBehaviorTests.ReadbackDrainState.Cancelled, result.ErrorState);
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static void ThrowOriginal(Exception error) => throw error;
}
