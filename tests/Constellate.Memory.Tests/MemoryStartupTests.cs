using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Memory.Tests;

public sealed class MemoryStartupTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SchemaStartupSurvivesACanonicalCommitWithoutRepeatingCanonicalOrProviderWork(bool concurrentCommit)
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        var state = new SchemaGate();
        var opening = fixture.OpenAsync(embeddings, driver: GateProxy.Wrap<IDriver>(fixture.Driver, state));
        RelateMemoryIndex? memory = null;
        try
        {
            await state.Entered.Task.WaitAsync(TimeSpan.FromSeconds(20));
            Assert.False(opening.IsCompleted);
            if (concurrentCommit) await fixture.CaptureAsync("startup-overlap");
            var before = await fixture.Ledger.ReadEventsAsync(0, 100, default);
            Assert.Equal(concurrentCommit ? 1 : 0, before.Items.Count);
            state.Release.TrySetResult();
            memory = await opening;
            Assert.Equal(concurrentCommit ? 1 : 0, state.OutdatedCommits);
            Assert.Equal(0, embeddings.Calls);
            Assert.False(embeddings.Disposed);
            Assert.Equal(JsonSerializer.Serialize(before),
                JsonSerializer.Serialize(await fixture.Ledger.ReadEventsAsync(0, 100, default)));
            var indexes = await fixture.QueryAsync("SHOW VECTOR INDEXES YIELD options RETURN options['indexConfig']['vector.dimensions'] AS dimensions");
            Assert.NotEmpty(indexes);
            Assert.All(indexes, row => Assert.Equal(MemoryFixture.Profile.Dimensions, row["dimensions"].As<int>()));
            if (concurrentCommit)
            {
                var canonical = Assert.Single(before.Items);
                Assert.Equal(IndexDisposition.Indexed, (await memory.IndexAsync(canonical)).Disposition);
                var hit = Assert.Single(await memory.SearchAsync("checkpoint"));
                Assert.Equal(canonical.Receipt.Id, hit.Source.ReceiptId);
                Assert.Equal(canonical.Event.Payload.GetProperty("Interaction").GetProperty("text").GetString(), hit.Source.Text);
            }
        }
        finally
        {
            state.Release.TrySetResult();
            if (memory is null) try { memory = await opening; } catch { }
            if (memory is not null) await memory.DisposeAsync();
        }
        Assert.False(embeddings.Disposed);
        await fixture.Driver.VerifyConnectivityAsync();
    }

    public sealed class SchemaGate
    {
        public int Held;
        public int OutdatedCommits;
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    // Hold the first actual schema statement after BEGIN acknowledgement, before dispatch.
    // All statements/commits still execute against the real owned Relate process.
    public class GateProxy : DispatchProxy
    {
        private object target = null!;
        private SchemaGate state = null!;
        public static T Wrap<T>(T target, SchemaGate state) where T : class
        {
            var value = Create<T, GateProxy>();
            var proxy = (GateProxy)(object)value;
            proxy.target = target; proxy.state = state;
            return value;
        }
        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            var query = args?.FirstOrDefault() switch { string text => text, Query q => q.Text, _ => null };
            if (target is IAsyncTransaction && method!.Name == nameof(IAsyncQueryRunner.RunAsync) &&
                query is not null && query.StartsWith("CREATE CONSTRAINT ", StringComparison.Ordinal) &&
                query.Contains(" IF NOT EXISTS ", StringComparison.Ordinal) && Interlocked.CompareExchange(ref state.Held, 1, 0) == 0)
                return HoldAsync(method, args);
            var result = Forward(method!, args);
            if (result is IAsyncSession session) return Wrap(session, state);
            if (result is Task<IAsyncTransaction> transaction) return WrapTransactionAsync(transaction);
            if (target is IAsyncTransaction && method!.Name == nameof(IAsyncTransaction.CommitAsync) && result is Task commit)
                return ObserveCommitAsync(commit);
            return result;
        }
        private object? Forward(MethodInfo method, object?[]? args)
        {
            try { return method.Invoke(target, args); }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); throw; }
        }
        private async Task<IResultCursor> HoldAsync(MethodInfo method, object?[]? args)
        {
            state.Entered.TrySetResult();
            await state.Release.Task;
            return await (Task<IResultCursor>)Forward(method, args)!;
        }
        private async Task<IAsyncTransaction> WrapTransactionAsync(Task<IAsyncTransaction> original) => Wrap(await original, state);
        private async Task ObserveCommitAsync(Task original)
        {
            try { await original; }
            catch (TransientException error) when (error.Code == "Neo.TransientError.Transaction.Outdated")
            { Interlocked.Increment(ref state.OutdatedCommits); throw; }
        }
    }
}