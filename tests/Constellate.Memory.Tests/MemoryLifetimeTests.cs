using System.Reflection;
using System.Runtime.ExceptionServices;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Memory.Tests;

public sealed class MemoryLifetimeTests
{
    [Fact]
    public async Task ActualCommittedWriteWithLostAcknowledgementRetriesByReadWithoutAnotherEmbeddingOrWrite()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        var state = new AckState();
        var wrapped = ForwardingProxy.Wrap<IDriver>(fixture.Driver, state);
        await using var memory = await fixture.OpenAsync(embeddings, driver: wrapped);
        var canonical = await fixture.CaptureAsync();
        state.Armed = 1;
        await Assert.ThrowsAsync<IOException>(() => memory.IndexAsync(canonical));
        Assert.Equal(1, state.Injected);
        Assert.Single(await fixture.QueryAsync("MATCH (m:Message {id:'interaction'}) RETURN m"));
        var commits = state.Commits;
        Assert.Equal(IndexDisposition.AlreadyIndexed, (await memory.IndexAsync(canonical)).Disposition);
        Assert.Equal(commits, state.Commits);
        Assert.Equal(1, embeddings.Calls);
        var restored = Assert.Single(await memory.SearchAsync("checkpoint")).Source;
        Assert.Equal(canonical.Receipt.Id, restored.ReceiptId);
        Assert.Equal(canonical.Event.SourceId, restored.SourceId);
        Assert.Null(restored.Session);
    }

    [Fact]
    public async Task ConcurrentSameIdentityCallsSerializeAndCallerCancelledLateProviderCannotIndex()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        await using var memory = await fixture.OpenAsync(embeddings);
        var canonical = await fixture.CaptureAsync();
        var copies = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => memory.IndexAsync(canonical)));
        Assert.Single(copies, result => result.Disposition == IndexDisposition.Indexed);
        Assert.Equal(1, embeddings.Calls);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        embeddings.BeforeReturn = async _ => { entered.SetResult(); await release.Task; };
        using var caller = new CancellationTokenSource();
        var second = await fixture.CaptureAsync("cancelled");
        var original = memory.IndexAsync(second, caller.Token);
        await entered.Task;
        caller.Cancel();
        Assert.False(original.IsCompleted);
        release.SetResult();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
        Assert.Empty(await fixture.QueryAsync("MATCH (m:Message {id:'cancelled'}) RETURN m"));
        Assert.Equal(2, (await fixture.QueryAsync("MATCH (i:Interaction) RETURN i")).Count);
    }

    public sealed class AckState { public int Armed; public int Injected; public int Commits; }

    // The fixture changes only acknowledgement delivery: original real transaction Commit completes first.
    public class ForwardingProxy : DispatchProxy
    {
        private object target = null!;
        private AckState state = null!;
        public static T Wrap<T>(T target, AckState state) where T : class
        {
            var proxy = Create<T, ForwardingProxy>();
            var implementation = (ForwardingProxy)(object)proxy;
            implementation.target = target; implementation.state = state;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            object? result;
            try { result = targetMethod!.Invoke(target, args); }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); throw; }
            if (result is IAsyncSession session) return Wrap(session, state);
            if (result is Task<IAsyncTransaction> transaction) return WrapTransactionAsync(transaction);
            if (target is IAsyncTransaction && targetMethod!.Name == nameof(IAsyncTransaction.CommitAsync) && result is Task commit)
                return AcknowledgeAsync(commit);
            return result;
        }

        private async Task<IAsyncTransaction> WrapTransactionAsync(Task<IAsyncTransaction> original) =>
            Wrap(await original, state);
        private async Task AcknowledgeAsync(Task original)
        {
            await original;
            Interlocked.Increment(ref state.Commits);
            if (Interlocked.Exchange(ref state.Armed, 0) == 1)
            {
                Interlocked.Increment(ref state.Injected);
                throw new IOException("Controlled acknowledgement loss after real commit.");
            }
        }
    }
}
