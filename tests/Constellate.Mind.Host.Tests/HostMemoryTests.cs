using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Constellate.Memory;
using Constellate.Store.Relate;
using Microsoft.Extensions.AI;
using Neo4j.Driver;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Mind.Host.Tests;

public sealed class HostMemoryTests(ITestOutputHelper output)
{
    [Fact]
    public async Task QueuedAutomaticTailWakeCannotRetryAFailedOriginalIndex()
    {
        await using var fixture = await Fixture.StartAsync();
        await fixture.CaptureAsync("a", "first capture"); await fixture.CatchUpAsync();
        var queryEntered = Signal(); var queryRelease = fixture.ReleaseSignal(); var automaticRetry = Signal();
        fixture.Embeddings.BeforeReturn = async _ =>
        {
            if (fixture.Embeddings.Calls == 2) { queryEntered.SetResult(); await queryRelease.Task; }
            else
            {
                if (fixture.Embeddings.Calls > 3) automaticRetry.TrySetResult();
                throw new IOException("controlled failed index");
            }
        };
        var query = fixture.Memory.SearchAsync("query");
        await queryEntered.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var second = await fixture.CaptureAsync("b", "second capture");
        Assert.True(SpinWait.SpinUntil(() => fixture.Memory.CycleInProgress, TimeSpan.FromSeconds(5)));
        var original = fixture.Memory.RetryAsync(); // joins that already-admitted worker, grants no subsequent retry
        queryRelease.SetResult();
        Assert.Null((await query).Matches);
        Assert.Equal(HostMemoryState.Failed, (await original).State);
        await Task.WhenAny(automaticRetry.Task, Task.Delay(TimeSpan.FromSeconds(1)));
        Assert.False(automaticRetry.Task.IsCompleted);
        Assert.Equal(3, fixture.Embeddings.Calls);
        Assert.Equal(second.Event.Seq, fixture.Memory.Snapshot().PendingSequence);
    }

    [Fact]
    public async Task HeldIndexCannotBlockRealComposerApprovalAndRawRememberIsNotAnInteraction()
    {
        await using var fixture = await Fixture.StartAsync();
        var entered = Signal(); var release = fixture.ReleaseSignal();
        fixture.Embeddings.BeforeReturn = async _ => { entered.TrySetResult(); await release.Task; };
        const string words = "  Save café rows + checkpoints.\r\nλ🙂  ";
        var stage = "proposal";
        try
        {
        var approval = fixture.ApproveAsync("rule", "human", words);
        stage = "provider-entry";
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(20));
        stage = "approval";
        var approved = await approval.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(words, approved.Text);
        Assert.NotEqual(HostMemoryState.CaughtUp, fixture.Memory.Snapshot().State);
        using var http = fixture.Http;
        stage = "raw-helper";
        using (var response = await http.PostAsJsonAsync("projects/workspace/remember", new
        { session = "session", turnId = "raw-turn", userText = "reported helper text", assistantText = (string?)null, commit = (string?)null, source = (string?)null }))
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        fixture.Embeddings.BeforeReturn = null; release.SetResult();
        stage = "receipt-fence";
        await fixture.CatchUpAsync();
        var before = await fixture.AllAsync();
        var hit = Assert.Single((await fixture.Memory.SearchAsync("checkpoint")).Matches!);
        Assert.Equal(words, hit.Source.Text); Assert.Null(hit.Source.Session);
        Assert.Equal("human", hit.Source.InteractionId);
        Assert.Equal(Observed.Observed, hit.Source.How);
        Assert.Equal(before.Select(e => e.Receipt), (await fixture.AllAsync()).Select(e => e.Receipt));
        Assert.Equal(0, await fixture.CountAsync("Packet"));
        Assert.Equal(1, await fixture.CountAsync("Message"));
        }
        catch (Exception error) { output.WriteLine("HELD_INDEX_ORIGINAL stage={0} type={1}", stage, error.GetType().Name); throw; }
    }

    [Fact]
    public async Task CommitsDuringEmbeddingAreReadBeforeCaughtUpAndEmptyTailIsObserved()
    {
        await using var fixture = await Fixture.StartAsync();
        var firstEntered = Signal(); var firstRelease = fixture.ReleaseSignal(); var secondEntered = Signal(); var secondRelease = fixture.ReleaseSignal();
        fixture.Embeddings.BeforeReturn = async _ =>
        {
            if (fixture.Embeddings.Calls == 1) { firstEntered.SetResult(); await firstRelease.Task; }
            else { secondEntered.SetResult(); await secondRelease.Task; }
        };
        var a = await fixture.CaptureAsync("a", "first words");
        await firstEntered.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var b = await fixture.CaptureAsync("b", "second words");
        var observing = fixture.Memory.RetryAsync();
        firstRelease.SetResult();
        await secondEntered.Task.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.Equal(HostMemoryState.CatchingUp, fixture.Memory.Snapshot().State);
        Assert.Equal(a.Event.Seq, fixture.Memory.Snapshot().IndexedThrough);
        Assert.Equal(b.Event.Seq, fixture.Memory.Snapshot().ObservedThrough);
        Assert.True(fixture.Memory.Snapshot().ObservedAt >= b.Event.At,
            "A newly observed sequence must not retain an observation timestamp from before that event existed.");
        fixture.Embeddings.BeforeReturn = null; secondRelease.SetResult();
        var caught = await observing;
        Assert.Equal(HostMemoryState.CaughtUp, caught.State);
        Assert.Equal(b.Event.Seq, caught.IndexedThrough);
        Assert.Equal(caught.IndexedThrough, caught.ObservedThrough);
        Assert.NotNull(caught.ObservedAt);
    }

    [Fact]
    public async Task FailedIndexStopsAutomaticAttemptsAndExplicitRetryKeepsCanonicalIdentity()
    {
        await using var fixture = await Fixture.StartAsync();
        var entered = Signal(); var release = fixture.ReleaseSignal();
        fixture.Embeddings.BeforeReturn = async _ => { entered.SetResult(); await release.Task; throw new IOException("controlled provider"); };
        var saved = await fixture.CaptureAsync("held", "exact retained words");
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var current = fixture.Memory.RetryAsync(); release.SetResult();
        var failed = await current;
        Assert.Equal(HostMemoryState.Failed, failed.State);
        Assert.Equal(saved.Event.Seq, failed.PendingSequence);
        Assert.True(failed.IndexedThrough < saved.Event.Seq);
        Assert.Null((await fixture.Memory.SearchAsync("words")).Matches);
        Assert.Equal(1, fixture.Embeddings.Calls);
        var revision = await fixture.ApproveAsync("independent", "approved-during-failure", "approval still commits");
        Assert.Equal("approval still commits", revision.Text);
        Assert.Equal(1, fixture.Embeddings.Calls);
        fixture.Embeddings.BeforeReturn = null;
        var retried = await fixture.Memory.RetryAsync();
        Assert.Equal(HostMemoryState.CaughtUp, retried.State);
        var hits = (await fixture.Memory.SearchAsync("words")).Matches!;
        var exact = Assert.Single(hits, h => h.Source.InteractionId == "held");
        Assert.Equal(saved.Receipt.Id, exact.Source.ReceiptId);
        Assert.Equal(saved.Event.SourceId, exact.Source.SourceId);
        Assert.Equal(2, await fixture.CountAsync("Message"));
    }

    [Fact]
    public async Task LostCommitAcknowledgementRetainsCursorThenRetriesWithoutAnotherEmbeddingAndReopensWithoutDuplication()
    {
        await using var fixture = await Fixture.StartAsync(wrapDriver: true);
        var entered = Signal(); var release = fixture.ReleaseSignal();
        fixture.Embeddings.BeforeReturn = async _ => { entered.SetResult(); await release.Task; };
        var saved = await fixture.CaptureAsync("ack", "committed words");
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var attempt = fixture.Memory.RetryAsync();
        fixture.Acknowledgements.Armed = 1; release.SetResult();
        Assert.Equal(HostMemoryState.Failed, (await attempt).State);
        Assert.Equal(1, fixture.Acknowledgements.Injected);
        Assert.Equal(saved.Event.Seq, fixture.Memory.Snapshot().PendingSequence);
        fixture.Embeddings.BeforeReturn = null;
        Assert.Equal(HostMemoryState.CaughtUp, (await fixture.Memory.RetryAsync()).State);
        Assert.Equal(1, fixture.Embeddings.Calls);
        await fixture.RestartHostAsync();
        Assert.Equal(1, fixture.Embeddings.Calls);
        Assert.Equal(saved.Event.Seq, fixture.Memory.Snapshot().IndexedThrough);
        Assert.Equal(saved.Receipt.Id, Assert.Single((await fixture.Memory.SearchAsync("committed")).Matches!).Source.ReceiptId);
        Assert.Equal(1, await fixture.CountAsync("Message"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CorruptMemoryCannotBeQuotedOrClaimRecoveryWithoutRepair(bool invalidProvenance)
    {
        await using var fixture = await Fixture.StartAsync();
        await fixture.CaptureAsync("original", "canonical exact words");
        await fixture.CatchUpAsync();
        var before = JsonSerializer.SerializeToUtf8Bytes(await fixture.AllAsync());
        await using (var session = fixture.Process.Driver.AsyncSession())
        {
            var row = Assert.Single(await (await session.RunAsync("MATCH (m:Message) RETURN m.metadata AS metadata")).ToListAsync());
            var outer = JsonNode.Parse(row["metadata"].As<string>())!;
            var inner = JsonNode.Parse(outer["constellate.memory.v1"]!.GetValue<string>())!;
            if (invalidProvenance) inner["Source"]!["SourceId"] = "";
            else inner["Source"]!["Text"] = "tampered consistent words";
            outer["constellate.memory.v1"] = inner.ToJsonString();
            await (await session.RunAsync("MATCH (m:Message) SET m.content=$text,m.metadata=$metadata",
                new { text = invalidProvenance ? "canonical exact words" : "tampered consistent words", metadata = outer.ToJsonString() })).ConsumeAsync();
        }
        var result = await fixture.Memory.SearchAsync("words");
        Assert.Null(result.Matches); Assert.Equal(MemoryFailure.RebuildRequired, result.Failure);
        Assert.Equal(HostMemoryState.Failed, result.Status.State);
        Assert.True(SpinWait.SpinUntil(() => !fixture.Memory.CycleInProgress, TimeSpan.FromSeconds(5)));
        var retriedWithoutRepair = await fixture.Memory.RetryAsync();
        Assert.Equal(HostMemoryState.Failed, retriedWithoutRepair.State);
        Assert.Equal(MemoryFailure.RebuildRequired, retriedWithoutRepair.Failure);
        Assert.Equal(before, JsonSerializer.SerializeToUtf8Bytes(await fixture.AllAsync()));
        Assert.Equal(0, await fixture.CountAsync("Packet"));
    }

    [Fact]
    public async Task EmptyReadySearchAndFailedInitializationRemainDistinctWhileApprovalWorks()
    {
        await using var fixture = await Fixture.StartAsync();
        Assert.Empty((await fixture.Memory.SearchAsync("empty")).Matches!);
        await fixture.RestartHostAsync(Fixture.Profile with { Dimensions = 32 }, expectReady: false);
        var status = await fixture.Memory.RetryAsync();
        Assert.Equal(HostMemoryState.Failed, status.State);
        Assert.Equal(MemoryFailure.RebuildRequired, status.Failure);
        Assert.Null((await fixture.Memory.SearchAsync("unavailable")).Matches);
        Assert.Equal("still approved", (await fixture.ApproveAsync("after-failure", "human", "still approved")).Text);
    }

    [Fact]
    public async Task DefaultDisabledAndFailedHttpBindPerformNoMemoryIo()
    {
        await using var fixture = await Fixture.StartAsync(enabled: false);
        Assert.Null(fixture.Host.Memory);
        await fixture.CaptureAsync("default", "default does not index");
        Assert.Equal(0, fixture.Embeddings.Calls); Assert.Equal(0, await fixture.CountAsync("Message"));
        using var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        var options = fixture.Options with { Port = ((IPEndPoint)listener.LocalEndpoint).Port,
            Memory = new(fixture.Process.Driver, Fixture.Profile, fixture.Embeddings) };
        await Assert.ThrowsAnyAsync<IOException>(() => MindHost.StartAsync(fixture.Store, options));
        Assert.Equal(0, fixture.Embeddings.Calls); Assert.Equal(0, await fixture.CountAsync("Message"));
        await fixture.Process.Driver.VerifyConnectivityAsync();
    }

    [Fact]
    public async Task CallerCancelledQueryCannotPublishLateSuccessOrPoisonAnotherQuery()
    {
        await using var fixture = await Fixture.StartAsync();
        await fixture.CaptureAsync("query", "query exact words"); await fixture.CatchUpAsync();
        var entered = Signal(); var release = fixture.ReleaseSignal();
        fixture.Embeddings.BeforeReturn = async _ => { entered.SetResult(); await release.Task; };
        using var caller = new CancellationTokenSource();
        var original = fixture.Memory.SearchAsync("query", ct: caller.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(20)); caller.Cancel();
        Assert.False(original.IsCompleted); release.SetResult();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
        fixture.Embeddings.BeforeReturn = null;
        Assert.Single((await fixture.Memory.SearchAsync("query")).Matches!);
    }

    [Fact]
    public async Task ReentrantThrowingCancellationCloseJoinsHeldIndexAndLeavesBorrowedResourcesAlive()
    {
        await using var fixture = await Fixture.StartAsync();
        var entered = Signal(); var cancelled = Signal(); var release = fixture.ReleaseSignal(); Task? reentrant = null;
        fixture.Embeddings.BeforeReturn = async token =>
        {
            using var registration = token.Register(() =>
            { reentrant = fixture.Host.DisposeAsync().AsTask(); cancelled.SetResult(); throw new InvalidOperationException("controlled cancellation callback"); });
            entered.SetResult(); await release.Task;
        };
        await fixture.CaptureAsync("close", "held words"); await entered.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var closing = fixture.Host.DisposeAsync().AsTask(); await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.Same(closing, reentrant); Assert.False(closing.IsCompleted);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => fixture.Memory.SearchAsync("late"));
        release.SetResult(); await Assert.ThrowsAsync<MemoryIndexException>(() => closing);
        fixture.ClosedWithExpectedFailure = true;
        Assert.Equal(HostMemoryState.Closed, fixture.Memory.Snapshot().State);
        Assert.False(fixture.Embeddings.Disposed); await fixture.Process.Driver.VerifyConnectivityAsync();
    }

    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private sealed class Fixture(RelateProcess process, RelateMindStore store, ControlledEmbeddings embeddings,
        MindHostOptions options, MindHost host, AckState acknowledgements) : IAsyncDisposable
    {
        internal static EmbeddingProfile Profile { get; } = new("controlled", "host-memory-fixture", 16, new('1', 64));
        internal RelateProcess Process { get; } = process;
        internal RelateMindStore Store { get; } = store;
        internal ControlledEmbeddings Embeddings { get; } = embeddings;
        internal MindHostOptions Options { get; } = options;
        internal MindHost Host { get; private set; } = host;
        internal HostInteractionMemory Memory => Host.Memory!;
        internal AckState Acknowledgements { get; } = acknowledgements;
        internal bool ClosedWithExpectedFailure;
        private readonly List<TaskCompletionSource> heldReleases = [];
        internal TaskCompletionSource ReleaseSignal()
        {
            var release = Signal(); heldReleases.Add(release); return release;
        }
        internal HttpClient Http => new() { BaseAddress = Host.Address,
            DefaultRequestHeaders = { Authorization = new AuthenticationHeaderValue("Bearer", "controlled-memory-source-token") } };

        internal static async Task<Fixture> StartAsync(bool enabled = true, bool wrapDriver = false)
        {
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root is not null && !File.Exists(Path.Combine(root.FullName, "Constellate.slnx"))) root = root.Parent;
            if (root is null) throw new InvalidOperationException("Test checkout missing.");
            var binary = Environment.GetEnvironmentVariable("CONSTELLATE_RELATE_BINARY");
            for (var cursor = root; binary is null && cursor is not null; cursor = cursor.Parent)
            {
                var candidate = Path.Combine(cursor.FullName, "lab", "09-agentmemory-on-relate", OperatingSystem.IsWindows() ? "relate.exe" : "relate");
                if (File.Exists(candidate)) binary = candidate;
            }
            var process = await RelateProcess.StartAsync(new(binary ?? throw new InvalidOperationException("Pinned binary required."),
                Path.Combine(root.FullName, ".relate", "g3", "tests", Guid.NewGuid().ToString("N"))));
            RelateMindStore? store = null; MindHost? host = null; var generator = new ControlledEmbeddings();
            try
            {
                store = await RelateMindStore.OpenAsync(process.Driver, new("workspace", Bootstrap:
                    new("Memory Host", [new("task", "Keep words")], [new(HarnessId.Copilot, "Controlled Copilot")])));
                await store.RecordAsync(new(0, "session-start", DateTimeOffset.UtcNow, "workspace", "session", HarnessId.Copilot,
                    SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { Task = new { id = "task" } })),
                    new("workspace", "session", HarnessId.Copilot, "memory-source", Observed.Observed, EventCapabilities.Lifecycle), default);
                var ack = new AckState();
                var driver = wrapDriver ? AckProxy.Wrap<IDriver>(process.Driver, ack) : process.Driver;
                var source = new SourceRegistration("controlled-memory-source-token", "memory-source", "session", HarnessId.Copilot,
                    EventCapabilities.Lifecycle | EventCapabilities.Words, canUseTools: true);
                var options = new MindHostOptions("workspace", [source]) { ComposerHarness = HarnessId.None,
                    Memory = enabled ? new(driver, Profile, generator) : null };
                host = await MindHost.StartAsync(store, options);
                var fixture = new Fixture(process, store, generator, options, host, ack);
                if (enabled) Assert.Equal(HostMemoryState.CaughtUp, (await fixture.Memory.RetryAsync()).State);
                return fixture;
            }
            catch
            {
                try { if (host is not null) await host.DisposeAsync(); }
                finally { try { if (store is not null) await store.DisposeAsync(); } finally { await process.DisposeAsync(); generator.Dispose(); } }
                throw;
            }
        }

        internal async Task<Revision> ApproveAsync(string key, string interaction, string text)
        {
            var proposal = await Store.ProposeRevisionAsync(new("workspace", "session"), key, "controlled proposal", [], default);
            return await Host.Composer.ApproveAsync(proposal.Id, interaction, text, DateTimeOffset.UtcNow);
        }
        internal Task<RecordedEvent> CaptureAsync(string id, string text)
        {
            var at = DateTimeOffset.UtcNow;
            return Store.RecordAsync(new(0, "capture-" + id, at, "workspace", null, HarnessId.None, SceneKind.TurnEnded,
                Observed.Observed, JsonSerializer.SerializeToElement(new { Interaction = new { id, author = "you", text, at } })),
                new("workspace", null, HarnessId.None, "constellate-composer", Observed.Observed,
                    EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity), default);
        }
        internal async Task<List<RecordedEvent>> AllAsync() => (await Store.ReadEventsAsync(0, 256, default)).Items.ToList();
        internal async Task CatchUpAsync()
        {
            var records = await AllAsync();
            var through = records.Count == 0 ? 0 : records[^1].Event.Seq;
            while (true)
            {
                var status = await Memory.RetryAsync();
                Assert.NotEqual(HostMemoryState.Failed, status.State); // never blindly retries a failed model attempt
                if (status.State == HostMemoryState.CaughtUp && status.IndexedThrough >= through) return;
            }
        }
        internal async Task<long> CountAsync(string label)
        {
            var query = label switch { "Packet" => "MATCH (n:Packet) RETURN count(n) AS count", "Message" => "MATCH (n:Message) RETURN count(n) AS count", _ => throw new ArgumentException(nameof(label)) };
            await using var session = Process.Driver.AsyncSession();
            return (await (await session.RunAsync(query)).SingleAsync())["count"].As<long>();
        }
        internal async Task RestartHostAsync(EmbeddingProfile? profile = null, bool expectReady = true)
        {
            await Host.DisposeAsync(); Assert.False(Embeddings.Disposed); await Process.Driver.VerifyConnectivityAsync();
            Host = await MindHost.StartAsync(Store, Options with { Memory = new(Options.Memory!.Driver, profile ?? Profile, Embeddings) });
            var status = await Memory.RetryAsync();
            if (expectReady) Assert.Equal(HostMemoryState.CaughtUp, status.State);
        }
        public async ValueTask DisposeAsync()
        {
            var pid = Process.ProcessId;
            foreach (var release in heldReleases) release.TrySetResult();
            try { try { await Host.DisposeAsync(); } catch (MemoryIndexException) when (ClosedWithExpectedFailure) { } }
            finally { try { await Store.DisposeAsync(); } finally { await Process.DisposeAsync(); Embeddings.Dispose(); } }
            Assert.Throws<ArgumentException>(() => System.Diagnostics.Process.GetProcessById(pid));
        }
    }

    private sealed class ControlledEmbeddings : IEmbeddingGenerator<string, Embedding<float>>
    {
        internal int Calls; internal bool Disposed;
        internal Func<CancellationToken, Task>? BeforeReturn;
        public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values,
            EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref Calls); if (BeforeReturn is not null) await BeforeReturn(cancellationToken);
            float[] vector = [1f, .. new float[15]];
            return new(values.Select(_ => new Embedding<float>(vector) { ModelId = "host-memory-fixture" }));
        }
        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() => Disposed = true;
    }
    public sealed class AckState { public int Armed; public int Injected; }
    public class AckProxy : DispatchProxy
    {
        private object target = null!; private AckState state = null!;
        public static T Wrap<T>(T target, AckState state) where T : class
        {
            var proxy = Create<T, AckProxy>(); var implementation = (AckProxy)(object)proxy;
            implementation.target = target; implementation.state = state; return proxy;
        }
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            object? result;
            try { result = targetMethod!.Invoke(target, args); }
            catch (TargetInvocationException error) when (error.InnerException is not null) { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); throw; }
            if (result is IAsyncSession session) return Wrap(session, state);
            if (result is Task<IAsyncTransaction> transaction) return TransactionAsync(transaction);
            if (target is IAsyncTransaction && targetMethod!.Name == nameof(IAsyncTransaction.CommitAsync) && result is Task commit) return CommitAsync(commit);
            return result;
        }
        private async Task<IAsyncTransaction> TransactionAsync(Task<IAsyncTransaction> original) => Wrap(await original, state);
        private async Task CommitAsync(Task original)
        {
            await original;
            if (Interlocked.Exchange(ref state.Armed, 0) == 1) { Interlocked.Increment(ref state.Injected); throw new IOException("controlled lost acknowledgement"); }
        }
    }
}
