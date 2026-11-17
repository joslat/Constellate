using Constellate.Contracts;
using Constellate.Mind.Host;

namespace Constellate.App;

/// <summary>
/// Borrows a workspace-bound store and its host composer. Owns only its reader/send cancellation;
/// the application that connected them retains ownership of the host and store.
/// Publication is serialized by the caller's UI dispatcher. No live CLI or harness is implied.
/// </summary>
public sealed class LiveLedgerSession : IAsyncDisposable
{
    private readonly IMindStore store;
    private readonly ComposerService composer;
    private readonly string workspace;
    private readonly Action<Action> dispatch;
    private readonly CancellationTokenSource lifetime = new();
    private readonly SemaphoreSlim reads = new(1, 1);
    private readonly SemaphoreSlim sends = new(1, 1);
    private readonly object sync = new();
    private RecordedEvent[] previous;
    private long? lifecycleVersion;
    private Task? reader;
    private Task? shutdown;
    private Attempt? attempt;
    public ReplayController Controller { get; }
    internal IReadOnlyList<RecordedEvent> CanonicalSnapshot => Array.AsReadOnly(Volatile.Read(ref previous).ToArray());

    private sealed record Attempt(string Candidate, string Words, string Interaction, DateTimeOffset CapturedAt);
    public sealed record SendResult(bool Saved, string Message);

    private LiveLedgerSession(IMindStore store, ComposerService composer, string workspace,
        Action<Action> dispatch, RecordedEvent[] records, string? notice, SharedMindState? mind)
    {
        this.store = store; this.composer = composer; this.workspace = workspace; this.dispatch = dispatch;
        previous = records;
        lifecycleVersion = mind?.LifecycleVersion;
        Controller = new(ReplayDocument.Connected(workspace, records, mind));
        Controller.Connect(notice);
    }

    /// <summary>The trusted application supplies the store and composer for the same workspace.</summary>
    public static async Task<LiveLedgerSession> ConnectAsync(IMindStore store, ComposerService composer,
        string workspace, Action<Action> dispatch, string? notice = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(dispatch);
        SceneEventValidation.Identifier(workspace);
        var snapshot = await ReadSnapshotAsync(store, workspace, ct).ConfigureAwait(false);
        return new(store, composer, workspace, dispatch, snapshot.Records, notice, snapshot.Mind);
    }

    public void Start(TimeSpan? interval = null)
    {
        var period = interval ?? TimeSpan.FromSeconds(1);
        if (period < TimeSpan.FromMilliseconds(10)) throw new ArgumentOutOfRangeException(nameof(interval));
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(shutdown is not null, this);
            reader ??= Task.Run(async () =>
            {
                try
                {
                    using var timer = new PeriodicTimer(period);
                    while (await timer.WaitForNextTickAsync(lifetime.Token).ConfigureAwait(false))
                        await RefreshAsync(lifetime.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
            });
        }
    }

    /// <summary>Re-reads metadata as well as the tail: export recovery can change without a new event.</summary>
    public async Task<bool> RefreshAsync(CancellationToken ct = default)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, lifetime.Token);
        await reads.WaitAsync(cancellation.Token).ConfigureAwait(false);
        try
        {
            var snapshot = await ReadSnapshotAsync(store, workspace, cancellation.Token).ConfigureAwait(false);
            var records = snapshot.Records;
            if (lifecycleVersion is { } version && (snapshot.Mind is null || snapshot.Mind.LifecycleVersion < version))
                throw new InvalidDataException("The lifecycle version regressed.");
            if (records.Length < previous.Length) throw new InvalidDataException("The ledger prefix was removed.");
            for (var i = 0; i < previous.Length; i++)
                if (records[i].Receipt != previous[i].Receipt || records[i].Metadata.Projection != previous[i].Metadata.Projection ||
                    records[i].Metadata.Late != previous[i].Metadata.Late ||
                    SceneEventJson.Serialize(records[i].Event) != SceneEventJson.Serialize(previous[i].Event))
                    throw new InvalidDataException("The ledger prefix changed.");
            var document = ReplayDocument.Connected(workspace, records, snapshot.Mind);
            lifecycleVersion = snapshot.Mind?.LifecycleVersion;
            Volatile.Write(ref previous, records);
            Publish(() => Controller.Receive(document));
            return true;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { throw; }
        catch (Exception)
        {
            Publish(() => Controller.FeedUnavailable("Ledger refresh unavailable; the last verified observations are shown."));
            return false;
        }
        finally { reads.Release(); }
    }

    /// <summary>Called only for an explicit user Send. Keeps retry identity after an uncertain failure.</summary>
    public async Task<SendResult> SendAsync(string exactWords, CancellationToken ct = default)
    {
        if (!await sends.WaitAsync(0, ct).ConfigureAwait(false)) return new(false, "A sentence is already being saved.");
        try
        {
            if (lifetime.IsCancellationRequested || !Controller.CanCompose || Controller.ComposerCandidate is not { } candidate)
                return new(false, Controller.ComposerReason);
            if (string.IsNullOrWhiteSpace(exactWords) || exactWords.Length > ContractLimits.MaxRevisionTextLength)
                return new(false, "Enter a sentence of at most 8,000 characters.");
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, lifetime.Token);
            if (attempt is null || attempt.Candidate != candidate.Id || attempt.Words != exactWords)
                attempt = new(candidate.Id, exactWords, "interaction:" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow);
            Publish(() => Controller.ComposerState(true, null));
            try
            {
                await composer.ApproveAsync(attempt.Candidate, attempt.Interaction, attempt.Words, attempt.CapturedAt, cancellation.Token).ConfigureAwait(false);
                var refreshed = await RefreshAsync(cancellation.Token).ConfigureAwait(false);
                var message = refreshed ? "Your exact sentence was saved." : "Your sentence was saved; ledger refresh is unavailable.";
                attempt = null;
                Publish(() => Controller.ComposerState(false, message));
                return new(true, message);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                const string message = "Saving was interrupted. Check the ledger before retrying; your draft is kept.";
                Publish(() => Controller.ComposerState(false, message));
                return new(false, message);
            }
            catch (Exception error)
            {
                var message = error is MindStoreException { Error: MindStoreError.Conflict }
                    ? "The rule changed before approval. Review the current rule; your draft is kept."
                    : "Approval was not confirmed. Your draft is kept; retry uses the same interaction.";
                try { await RefreshAsync(cancellation.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
                Publish(() => Controller.ComposerState(false, message));
                return new(false, message);
            }
        }
        finally { sends.Release(); }
    }

    private void Publish(Action action)
    {
        if (!lifetime.IsCancellationRequested)
            dispatch(() => { if (!lifetime.IsCancellationRequested) action(); });
    }

    internal void SelectPendingProposal(string candidate) => Publish(() =>
    {
        if (Controller.Scene.PendingProposals.Any(item => item.Id == candidate)) Controller.Select(candidate, InspectorTab.Conversation);
    });

    private static async Task<RecordedEvent[]> ReadAsync(IMindStore store, string workspace, CancellationToken ct)
    {
        var records = new List<RecordedEvent>();
        var sources = new HashSet<string>(StringComparer.Ordinal);
        var receipts = new HashSet<string>(StringComparer.Ordinal);
        long after = 0;
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            var page = await store.ReadEventsAsync(after, ContractLimits.DefaultEventPageSize, ct).ConfigureAwait(false);
            foreach (var record in page.Items)
            {
                var item = record.Event;
                var recognized = SceneEventValidation.ValidatePayload(item);
                if (item.Workspace != workspace || item.Seq <= after || !sources.Add(item.SourceId) ||
                    record.Receipt.Workspace != workspace || record.Receipt.SourceId != item.SourceId ||
                    record.Receipt.Seq != item.Seq || string.IsNullOrWhiteSpace(record.Receipt.Id) || !receipts.Add(record.Receipt.Id) ||
                    !Enum.IsDefined(record.Metadata.Projection) || !Enum.IsDefined(record.Metadata.Export) ||
                    (!recognized && record.Metadata.Projection == ProjectionDisposition.Applied))
                    throw new InvalidDataException("Invalid canonical ledger page.");
                records.Add(record);
                after = item.Seq;
            }
            if (page.NextAfterSeq is null) return records.ToArray();
            if (page.Items.Count == 0 || page.NextAfterSeq != after)
                throw new InvalidDataException("Invalid ledger cursor.");
        }
    }

    private static async Task<(RecordedEvent[] Records, SharedMindState? Mind)> ReadSnapshotAsync(IMindStore store, string workspace, CancellationToken ct)
    {
        var mind = store is ISharedMindLifecycle lifecycle ? await lifecycle.ReadSharedMindStateAsync(ct).ConfigureAwait(false) : null;
        var records = await ReadAsync(store, workspace, ct).ConfigureAwait(false);
        if (mind is not null)
        {
            if (mind.LifecycleVersion < 0 || mind.CanonicalSeq < 0 || mind.Sources.Any(source => source.Identity.Workspace != workspace))
                throw new InvalidDataException("Lifecycle scope or fence is invalid.");
            // A later tail is re-read on refresh; it cannot be joined to an older source snapshot.
            records = records.Where(record => record.Event.Seq <= mind.CanonicalSeq).ToArray();
            if ((records.LastOrDefault()?.Event.Seq ?? 0) != mind.CanonicalSeq)
                throw new InvalidDataException("The canonical lifecycle prefix is incomplete.");
        }
        ct.ThrowIfCancellationRequested();
        return (records, mind);
    }

    public ValueTask DisposeAsync()
    {
        TaskCompletionSource? start = null;
        Exception? cancellationFailure = null;
        Task completion;
        lock (sync)
        {
            if (shutdown is null)
            {
                start = new(TaskCreationOptions.RunContinuationsAsynchronously);
                shutdown = start.Task;
                try { lifetime.Cancel(); }
                catch (Exception error) when (error is not OutOfMemoryException) { cancellationFailure = error; }
            }
            completion = shutdown;
        }
        if (start is not null) _ = CompleteStopAsync(start, cancellationFailure);
        return new(completion);
    }

    private async Task CompleteStopAsync(TaskCompletionSource completion, Exception? cancellationFailure)
    {
        try { await StopAsync(cancellationFailure).ConfigureAwait(false); completion.SetResult(); }
        catch (Exception error) { completion.SetException(error); }
    }

    private async Task StopAsync(Exception? failure)
    {
        try { dispatch(() => Controller.FeedUnavailable("Ledger connection closed; the last verified observations are shown.")); }
        catch (Exception error) when (error is not OutOfMemoryException) { failure ??= error; }
        try { if (reader is not null) await reader.ConfigureAwait(false); }
        catch (Exception error) when (error is not OutOfMemoryException) { failure ??= error; }
        await sends.WaitAsync().ConfigureAwait(false);
        sends.Release();
        await reads.WaitAsync().ConfigureAwait(false);
        reads.Release();
        if (failure is not null) throw new IOException("Ledger reader cleanup was not fully confirmed.", failure);
    }
}
