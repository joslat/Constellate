using Constellate.Contracts;
using Constellate.Memory;
using Microsoft.Extensions.AI;
using Neo4j.Driver;

namespace Constellate.Mind.Host;

/// <summary>Driver/generator/ledger are borrowed; Host owns the created G index and all work below.</summary>
public sealed record HostMemoryOptions(IDriver Driver, EmbeddingProfile Profile,
    IEmbeddingGenerator<string, Embedding<float>> Embeddings);
public enum HostMemoryState { Opening, CatchingUp, CaughtUp, Failed, Closing, Closed }
public sealed record HostMemoryStatus(HostMemoryState State, long IndexedThrough, long? ObservedThrough,
    DateTimeOffset? ObservedAt, long? PendingSequence, string? PendingInteractionId, MemoryFailure? Failure);
/// <summary>Null matches means unavailable/behind; an empty list is a completed empty search at this snapshot.</summary>
public sealed record HostMemoryQueryResult(HostMemoryStatus Status, IReadOnlyList<MemoryMatch>? Matches,
    MemoryFailure? Failure = null);

public sealed class HostInteractionMemory
{
    private readonly object sync = new();
    private readonly IMindStore store;
    private readonly string workspace;
    private readonly HostMemoryOptions options;
    private readonly CancellationTokenSource stop = new();
    private readonly SemaphoreSlim gate = new(1);
    private readonly SemaphoreSlim signal = new(0, 1);
    private readonly Dictionary<string, MemoryTurn> first = new(StringComparer.Ordinal);
    private readonly List<Task> callers = [];
    private readonly List<(long Cycle, TaskCompletionSource<HostMemoryStatus> Completion)> waiters = [];
    private readonly Task worker;
    private RelateMemoryIndex? index;
    private RecordedEvent? pending;
    private HostMemoryState state = HostMemoryState.Opening;
    private MemoryFailure? failure;
    private bool integrityBlocked;
    private long cursor;
    private long? observed;
    private DateTimeOffset? observedAt;
    private long cycle = 1;
    private long failureEpoch;
    private long? retryEpoch;
    private bool busy = true;
    private Task? close;

    internal HostInteractionMemory(IMindStore store, string workspace, HostMemoryOptions options)
    {
        ArgumentNullException.ThrowIfNull(options.Driver); ArgumentNullException.ThrowIfNull(options.Profile);
        ArgumentNullException.ThrowIfNull(options.Embeddings);
        this.store = store; this.workspace = workspace; this.options = options;
        var published = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        worker = Task.Run(async () => { await published.Task.ConfigureAwait(false); await WorkAsync().ConfigureAwait(false); });
        published.SetResult();
    }

    public HostMemoryStatus Snapshot() { lock (sync) return SnapshotLocked(); }
    internal bool CycleInProgress { get { lock (sync) return busy; } }
    private HostMemoryStatus SnapshotLocked() => new(state, cursor, observed, observedAt,
        pending?.Event.Seq, PendingInteraction(), failure);
    private string? PendingInteraction()
    {
        if (pending is { Event.Payload.ValueKind: System.Text.Json.JsonValueKind.Object } &&
            pending.Event.Payload.TryGetProperty("Interaction", out var i) && i.ValueKind == System.Text.Json.JsonValueKind.Object &&
            i.TryGetProperty("id", out var id) && id.ValueKind == System.Text.Json.JsonValueKind.String) return id.GetString();
        return null;
    }

    /// <summary>While an attempt runs, observes that original only. Once settled, explicitly admits one retry/scan.</summary>
    public Task<HostMemoryStatus> RetryAsync(CancellationToken ct = default)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(close is not null, this);
            ct.ThrowIfCancellationRequested();
            if (integrityBlocked) return OwnLocked(_ => Task.FromResult(Snapshot()), ct);
            var completion = new TaskCompletionSource<HostMemoryStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
            waiters.Add((busy ? cycle : cycle + 1, completion));
            if (!busy) { retryEpoch = failureEpoch; WakeLocked(); }
            return OwnLocked(async token => await completion.Task.WaitAsync(token).ConfigureAwait(false), ct);
        }
    }

    public Task<HostMemoryQueryResult> SearchAsync(string query, int limit = 10, CancellationToken ct = default)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(close is not null, this);
            return OwnLocked<HostMemoryQueryResult>(async token =>
            {
                if (Snapshot().State != HostMemoryState.CaughtUp) return new(Snapshot(), null);
                await gate.WaitAsync(token).ConfigureAwait(false);
                try
                {
                    if (Snapshot().State != HostMemoryState.CaughtUp || !await EmptyTailAsync(token).ConfigureAwait(false))
                        return new(Snapshot(), null);
                    var matches = await index!.SearchAsync(query, limit, token).ConfigureAwait(false);
                    foreach (var hit in matches)
                        if (!first.TryGetValue(hit.Source.InteractionId, out var original) ||
                            !original.HasSameCanonicalSource(hit.Source))
                        {
                            Fail(MemoryFailure.RebuildRequired);
                            return new(Snapshot(), null, MemoryFailure.RebuildRequired);
                        }
                    if (!await EmptyTailAsync(token).ConfigureAwait(false)) return new(Snapshot(), null);
                    return new(Snapshot(), matches.ToArray());
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                catch (Exception error)
                {
                    var code = Classify(error);
                    if (Integrity(code)) Fail(code);
                    return new(Snapshot(), null, code);
                }
                finally { gate.Release(); }
            }, ct);
        }
    }

    private async Task WorkAsync()
    {
        var initial = true;
        long? admittedRetryEpoch = null;
        try
        {
            while (true)
            {
                if (!initial)
                {
                    await signal.WaitAsync(Snapshot().State == HostMemoryState.Failed
                        ? Timeout.InfiniteTimeSpan : TimeSpan.FromMilliseconds(250), stop.Token).ConfigureAwait(false);
                    lock (sync)
                    {
                        if (close is not null) break;
                        admittedRetryEpoch = retryEpoch;
                        retryEpoch = null;
                        // A tail/poll wake is never authorization to repeat a failed model acquisition.
                        if (state == HostMemoryState.Failed && admittedRetryEpoch != failureEpoch) continue;
                        cycle++; busy = true;
                    }
                }
                initial = false;
                await gate.WaitAsync(stop.Token).ConfigureAwait(false);
                try
                {
                    // A query may have failed while this worker waited for its gate. Earlier retry intent
                    // cannot authorize work after that later failure either.
                    lock (sync) { if (state == HostMemoryState.Failed && admittedRetryEpoch != failureEpoch) continue; }
                    index ??= await RelateMemoryIndex.OpenAsync(options.Driver, workspace, options.Profile,
                        options.Embeddings, stop.Token).ConfigureAwait(false);
                    lock (sync) { state = HostMemoryState.CatchingUp; failure = null; }
                    await DrainAsync(stop.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested || IsClosing()) { break; }
                catch (Exception error) { Fail(Classify(error)); }
                finally
                {
                    gate.Release();
                    lock (sync)
                    {
                        busy = false;
                        foreach (var waiter in waiters.Where(w => w.Cycle <= cycle).ToArray())
                        { waiter.Completion.TrySetResult(SnapshotLocked()); waiters.Remove(waiter); }
                    }
                }
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
    }

    private async Task DrainAsync(CancellationToken ct)
    {
        while (true)
        {
            var retained = pending;
            var page = retained is null ? await store.ReadEventsAsync(cursor, 128, ct).ConfigureAwait(false) : null;
            ct.ThrowIfCancellationRequested();
            var readAt = DateTimeOffset.UtcNow;
            if (page is { Items.Count: 0 })
            {
                if (page.NextAfterSeq is not null) throw InvalidPage();
                lock (sync) { EnsureOpenLocked(); observed = cursor; observedAt = readAt; state = HostMemoryState.CaughtUp; }
                return;
            }
            if (page is not null)
                lock (sync) { observed = page.Items[^1].Event.Seq; observedAt = readAt; }
            var records = retained is null ? page!.Items : new[] { retained };
            foreach (var record in records)
            {
                if (record.Event.Seq <= cursor) throw InvalidPage();
                lock (sync)
                {
                    pending = record with { Event = record.Event with { Payload = record.Event.Payload.Clone() } };
                }
                var source = MemoryTurn.FromCanonical(pending!, workspace);
                if (source is not null && !first.ContainsKey(source.InteractionId) && first.Count >= 10000)
                    throw new MemoryIndexException(MemoryFailure.RebuildRequired, "Canonical memory capacity exceeded.");
                var result = await index!.IndexAsync(pending!, ct).ConfigureAwait(false);
                ct.ThrowIfCancellationRequested();
                if (result.Disposition is not (IndexDisposition.Indexed or IndexDisposition.AlreadyIndexed or IndexDisposition.NotApplicable))
                    throw InvalidPage();
                if (source is not null) first.TryAdd(source.InteractionId, source);
                lock (sync) { EnsureOpenLocked(); cursor = record.Event.Seq; pending = null; }
            }
            // Even a terminal page is followed by another read AFTER embeddings; commits may have arrived meanwhile.
        }
    }

    private async Task<bool> EmptyTailAsync(CancellationToken ct)
    {
        var page = await store.ReadEventsAsync(cursor, 1, ct).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        var readAt = DateTimeOffset.UtcNow;
        if (page.Items.Count == 0 && page.NextAfterSeq is null)
        {
            lock (sync) { observed = cursor; observedAt = readAt; }
            return true;
        }
        if (page.Items.Count == 0 || page.Items.Any(e => e.Event.Seq <= cursor)) throw InvalidPage();
        lock (sync) { observed = page.Items[^1].Event.Seq; observedAt = readAt; state = HostMemoryState.CatchingUp; WakeLocked(); }
        return false;
    }

    private Task<T> OwnLocked<T>(Func<CancellationToken, Task<T>> work, CancellationToken caller)
    {
        var published = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = Task.Run(async () =>
        {
            await published.Task.ConfigureAwait(false);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(caller, stop.Token);
            try
            {
                linked.Token.ThrowIfCancellationRequested();
                var result = await work(linked.Token).ConfigureAwait(false);
                lock (sync) { linked.Token.ThrowIfCancellationRequested(); EnsureOpenLocked(); return result; }
            }
            catch { linked.Token.ThrowIfCancellationRequested(); throw; }
        });
        callers.RemoveAll(task => task.IsCompleted);
        callers.Add(original); published.SetResult();
        return original;
    }

    internal Task CloseAsync()
    {
        lock (sync)
        {
            if (close is not null) return close;
            state = HostMemoryState.Closing;
            var originals = callers.ToArray();
            var published = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            close = Task.Run(async () =>
            {
                await published.Task.ConfigureAwait(false);
                var callbackFailed = false;
                var cleanupFailed = false;
                try { stop.Cancel(); } catch (AggregateException) { callbackFailed = true; }
                try
                {
                    try { await worker.ConfigureAwait(false); }
                    catch (OperationCanceledException) { }
                    catch { cleanupFailed = true; }
                    try { await Task.WhenAll(originals).ConfigureAwait(false); } catch { /* Original caller results retained. */ }
                    try { if (index is not null) await index.DisposeAsync().ConfigureAwait(false); }
                    catch { cleanupFailed = true; }
                }
                finally
                {
                    lock (sync) { state = HostMemoryState.Closed; }
                    signal.Dispose(); gate.Dispose(); stop.Dispose();
                }
                if (callbackFailed || cleanupFailed) throw new MemoryIndexException(MemoryFailure.Unavailable,
                    "Memory close reported a cleanup failure after joining original work.");
            });
            published.SetResult();
            return close;
        }
    }

    private void WakeLocked() { if (signal.CurrentCount == 0) signal.Release(); }
    private bool IsClosing() { lock (sync) return close is not null; }
    private void EnsureOpenLocked()
    {
        if (close is not null) throw new OperationCanceledException("The memory owner is closing.", stop.Token);
    }
    private void Fail(MemoryFailure code)
    {
        lock (sync)
        {
            failureEpoch++; failure = code; integrityBlocked |= Integrity(code);
            if (close is null) state = HostMemoryState.Failed;
        }
    }
    private static bool Integrity(MemoryFailure code) => code is MemoryFailure.InvalidSource or MemoryFailure.Conflict or MemoryFailure.RebuildRequired;
    private static MemoryFailure Classify(Exception error) => error is MemoryIndexException memory ? memory.Failure : MemoryFailure.Unavailable;
    private static MemoryIndexException InvalidPage() => new(MemoryFailure.InvalidSource, "Canonical memory page did not advance.");
}
