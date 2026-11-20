using Xunit;
using Constellate.Contracts;

namespace Constellate.Store.Relate.Tests;

// Controlled original-task settlement only. No Process, Relate, debugger, Git, store or source fixture.
public sealed class ReadbackTimeoutDiagnosticsTests
{
    [Fact]
    public async Task FirstLfTerminatedLineIsObservedWhileTheOneReaderStillWaitsForEofAndAllTextIsPreserved()
    {
        string[] chunks = ["first\r", "\n{\"json\":\"星 \uD83C", "\uDF0C\"}\r", "\nfinal Ω without terminator"];
        var expected = string.Concat(chunks);
        using var reader = new HeldOutputReader(chunks);
        var clockCalls = 0;
        var observation = new StoreBehaviorTests.ReadbackOutputObservation(() => { clockCalls++; return 37; });
        var original = StoreBehaviorTests.ReadObservedOutputAsync(reader, observation);
        string captured;
        try
        {
            await reader.EofEntered.Task;
            Assert.False(original.IsCompleted);
            var beforeCleanup = observation.Snapshot();
            Assert.Equal(37, beforeCleanup.FirstLfTerminatedLineMs);
            Assert.Equal(expected.Length, beforeCleanup.Characters);
            Assert.Equal(1, clockCalls);
            Assert.Equal(chunks.Length + 1, reader.ReadCalls);
        }
        finally
        {
            reader.ReleaseEof.TrySetResult();
            captured = await original;
        }
        Assert.Equal(expected, captured); // CRLF, Unicode and the final unterminated text remain exact.
    }

    [Theory]
    [InlineData("")]
    [InlineData("unfinished Ω\r🌌")]
    public async Task OutputWithoutACompleteLfLineKeepsItsTimeUnknownEvenAfterEof(string text)
    {
        using var reader = new HeldOutputReader(text.Length == 0 ? [] : [text]);
        var observation = new StoreBehaviorTests.ReadbackOutputObservation(() => throw new InvalidOperationException("must_not_sample"));
        var original = StoreBehaviorTests.ReadObservedOutputAsync(reader, observation);
        string captured;
        try
        {
            await reader.EofEntered.Task;
            Assert.False(original.IsCompleted);
            Assert.Null(observation.Snapshot().FirstLfTerminatedLineMs);
            Assert.Equal(text.Length, observation.Snapshot().Characters);
        }
        finally
        {
            reader.ReleaseEof.TrySetResult();
            captured = await original;
        }
        Assert.Equal(text, captured);
        Assert.Null(observation.Snapshot().FirstLfTerminatedLineMs);
    }

    [Fact]
    public async Task FailedTimestampObservationCannotReplaceTheOriginalReaderFailureOrInventALaterTime()
    {
        var failure = new IOException("original controlled reader failure");
        using var reader = new HeldOutputReader(["first\n", "second\r\n尾"], failure);
        var clockCalls = 0;
        var observation = new StoreBehaviorTests.ReadbackOutputObservation(() =>
        {
            clockCalls++;
            throw new IOException("controlled observation failure");
        });
        var original = StoreBehaviorTests.ReadObservedOutputAsync(reader, observation);
        Exception? observed = null;
        try
        {
            await reader.EofEntered.Task;
            Assert.False(original.IsCompleted);
            Assert.Null(observation.Snapshot().FirstLfTerminatedLineMs);
            Assert.Equal("first\nsecond\r\n尾".Length, observation.Snapshot().Characters);
            Assert.Equal(1, clockCalls); // A later line cannot replace the unknown first-line time.
        }
        finally
        {
            reader.ReleaseEof.TrySetResult();
            observed = await Record.ExceptionAsync(() => original);
        }
        Assert.Same(failure, observed);
    }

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

    private sealed class HeldOutputReader(string[] chunks, Exception? failure = null) : TextReader
    {
        private int next;
        internal TaskCompletionSource EofEntered { get; } = NewSignal();
        internal TaskCompletionSource ReleaseEof { get; } = NewSignal();
        internal int ReadCalls { get; private set; }

        public override async ValueTask<int> ReadAsync(Memory<char> buffer, CancellationToken cancellationToken = default)
        {
            ReadCalls++;
            if (next < chunks.Length)
            {
                var text = chunks[next++];
                text.AsMemory().CopyTo(buffer);
                return text.Length;
            }
            EofEntered.TrySetResult();
            await ReleaseEof.Task;
            if (failure is not null) throw failure;
            return 0;
        }
    }
}
