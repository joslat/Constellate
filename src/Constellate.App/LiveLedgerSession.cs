using System.Text.Json;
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
    private readonly ComposerService? fileComposer;
    private readonly string workspace;
    private readonly Action<Action> dispatch;
    private readonly CancellationTokenSource lifetime = new();
    private readonly SemaphoreSlim reads = new(1, 1);
    private readonly SemaphoreSlim sends = new(1, 1);
    private readonly object sync = new();
    private RecordedEvent[] previous;
    /// <summary>The shared mind of the last read, as JSON, to tell an unchanged read from a changed one.</summary>
    private string previousMind;
    private long? lifecycleVersion;
    private Task? reader;
    private Task? shutdown;
    private Attempt? attempt;
    private Attempt? fileAcknowledgement;
    private Attempt? pendingRuleAcknowledgement;
    public ReplayController Controller { get; }
    /// <summary>The borrowed store, for explicit read-only queries the Inspector runs on request. The session keeps no other use.</summary>
    internal IMindStore Store => store;
    internal IReadOnlyList<RecordedEvent> CanonicalSnapshot => Array.AsReadOnly(Volatile.Read(ref previous).ToArray());

    private sealed record Attempt(ComposerTarget Target, ComposerService Route, string Words, string Interaction, DateTimeOffset CapturedAt, string? FileSource);
    public sealed record SendResult(bool Saved, string Message);

    // An acknowledgement retry repeats one explicit capture, never fresh pending-target authority.
    private Attempt? FileAcknowledgementForSelection
    {
        get
        {
            var retained = Volatile.Read(ref fileAcknowledgement);
            return !lifetime.IsCancellationRequested && Controller.View != ReplayView.Presence && Controller.IsConnected && Controller.FollowingLive && Controller.FeedAvailable && !Controller.IsSending &&
                retained is { Target.Kind: ReplaySelectionKind.FileCandidate } && ReferenceEquals(retained.Route, fileComposer) &&
                Controller.SelectionKind == retained.Target.Kind && Controller.Selection == retained.Target.Id &&
                (Controller.SelectedFileCandidate is not { } current || current.SourceId == retained.FileSource) ? retained : null;
        }
    }
    internal bool CanRetryFileAcknowledgement => FileAcknowledgementForSelection is not null;
    internal bool MatchesFileAcknowledgement(string exactWords) => FileAcknowledgementForSelection?.Words == exactWords;

    private LiveLedgerSession(IMindStore store, ComposerService composer, string workspace,
        Action<Action> dispatch, RecordedEvent[] records, string? notice, SharedMindState? mind,
        ComposerService? fileComposer = null, string? selectedFileSource = null)
    {
        this.store = store; this.composer = composer; this.workspace = workspace; this.dispatch = dispatch;
        this.fileComposer = fileComposer;
        previous = records;
        previousMind = JsonSerializer.Serialize(mind);
        lifecycleVersion = mind?.LifecycleVersion;
        Controller = new(ReplayDocument.Connected(workspace, records, mind));
        Controller.Connect(notice, selectedFileSource);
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

    /// <summary>Only the trusted owner supplies its validated selected source; borrowed connections do not gain this route.</summary>
    internal static async Task<LiveLedgerSession> ConnectOwnedAsync(IMindStore store, ComposerService composer,
        string workspace, string selectedFileSource, Action<Action> dispatch, string? notice = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(dispatch);
        SceneEventValidation.Identifier(workspace);
        SceneEventValidation.Identifier(selectedFileSource);
        var snapshot = await ReadSnapshotAsync(store, workspace, ct).ConfigureAwait(false);
        if (snapshot.Mind is null || !snapshot.Mind.Sources.Any(source => source.Identity.SourceId == selectedFileSource && source.Identity.Workspace == workspace))
            throw new InvalidDataException("The selected shared-mind source is unavailable.");
        return new(store, composer, workspace, dispatch, snapshot.Records, notice, snapshot.Mind,
            new ComposerService(store, workspace, HarnessId.None), selectedFileSource);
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
            // Nothing new since the last read: the same events (checked above), the same metadata and the same shared mind. This
            // reader decides it here, so an idle poll costs the window nothing; the window compared every event of the ledger once
            // a second on its own thread (U1, docs/performance.md). A window whose feed was unavailable still receives it.
            var mind = JsonSerializer.Serialize(snapshot.Mind);
            var unchanged = records.Length == previous.Length && mind == previousMind &&
                records.Select((record, index) => record.Metadata == previous[index].Metadata).All(same => same);
            var document = ReplayDocument.Connected(workspace, records, snapshot.Mind);
            lifecycleVersion = snapshot.Mind?.LifecycleVersion;
            Volatile.Write(ref previous, records);
            previousMind = mind;
            var pending = Volatile.Read(ref pendingRuleAcknowledgement);
            var saved = pending is null ? null : RecordedRuleApproval(pending, records);
            Publish(() =>
            {
                if (!unchanged || !Controller.FeedAvailable) Controller.Receive(document);
                if (pending is not null && saved is { } export && Controller.FollowingLive && !Controller.IsSending &&
                    Controller.View != ReplayView.Presence && Controller.SelectionKind == pending.Target.Kind && Controller.Selection == pending.Target.Id &&
                    ReferenceEquals(Interlocked.CompareExchange(ref pendingRuleAcknowledgement, null, pending), pending))
                    Controller.ComposerState(false, RuleSavedMessage(export, previousSend: true));
            });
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
            var retained = FileAcknowledgementForSelection;
            var acknowledgement = retained is not null && retained.Words == exactWords;
            if (lifetime.IsCancellationRequested || (!acknowledgement && !Controller.CanCompose))
                return new(false, retained is not null ? "Restore the exact unconfirmed sentence to retry its original acknowledgement." : Controller.ComposerReason);
            if (string.IsNullOrWhiteSpace(exactWords) || exactWords.Length > ContractLimits.MaxRevisionTextLength)
                return new(false, "Enter a sentence of at most 8,000 characters.");
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, lifetime.Token);
            if (acknowledgement) attempt = retained;
            else
            {
                if (Controller.ComposerTarget is not { } target) return new(false, Controller.ComposerReason);
                var route = target.Kind == ReplaySelectionKind.FileCandidate ? fileComposer : composer;
                if (route is null) return new(false, "File approval is unavailable on this connection.");
                if (attempt is null || attempt.Target != target || !ReferenceEquals(attempt.Route, route) || attempt.Words != exactWords)
                    attempt = new(target, route, exactWords, "interaction:" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow,
                        target.Kind == ReplaySelectionKind.FileCandidate ? Controller.SelectedFileCandidate!.SourceId : null);
                Volatile.Write(ref fileAcknowledgement, null);
            }
            var saving = attempt!;
            // A preference or a practice is named as what it is when it changed under the draft (W4).
            var item = saving.Target.Kind == ReplaySelectionKind.LedgerItem && Controller.Scene.Rules.GetValueOrDefault(saving.Target.Id) is { } candidate
                ? MemoryProjection.KindName(candidate.Kind).ToLowerInvariant() : "rule";
            Volatile.Write(ref pendingRuleAcknowledgement, null);
            Publish(() => Controller.ComposerState(true, null));
            try
            {
                await saving.Route.ApproveAsync(saving.Target.Id, saving.Interaction, saving.Words, saving.CapturedAt, cancellation.Token).ConfigureAwait(false);
                var refreshed = await RefreshAsync(cancellation.Token).ConfigureAwait(false);
                var message = refreshed ? "Your exact sentence was saved." : "Your sentence was saved; ledger refresh is unavailable.";
                attempt = null;
                Volatile.Write(ref fileAcknowledgement, null);
                Publish(() => Controller.ComposerState(false, message));
                return new(true, message);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                RetainFileAcknowledgement(saving);
                const string message = "Saving was interrupted. Check the ledger before retrying; your draft is kept.";
                Publish(() => Controller.ComposerState(false, message));
                return new(false, message);
            }
            catch (Exception error)
            {
                var conflict = error is MindStoreException { Error: MindStoreError.Conflict };
                if (conflict) Volatile.Write(ref fileAcknowledgement, null);
                else RetainFileAcknowledgement(saving);
                var refreshed = false;
                try
                {
                    refreshed = await RefreshAsync(cancellation.Token).ConfigureAwait(false);
                    if (refreshed && RecordedRuleApproval(saving, Volatile.Read(ref previous)) is { } export)
                    {
                        attempt = null;
                        var saved = RuleSavedMessage(export);
                        Publish(() => Controller.ComposerState(false, saved));
                        return new(true, saved);
                    }
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
                var file = saving.Target.Kind == ReplaySelectionKind.FileCandidate;
                var message = conflict && (refreshed || file)
                    ? "The " + item + " changed before approval. Review the current " + item + "; your draft is kept."
                    : file ? "Approval was not confirmed. Your draft is kept; retry uses the same interaction."
                    : "Approval was not confirmed. Your draft is kept. Check the ledger before retrying.";
                Publish(() =>
                {
                    if (!file && (!conflict || !refreshed) && ReferenceEquals(Volatile.Read(ref attempt), saving))
                        Volatile.Write(ref pendingRuleAcknowledgement, saving);
                    Controller.ComposerState(false, message);
                });
                return new(false, message);
            }
        }
        finally { sends.Release(); }
    }

    private static ExportStatus? RecordedRuleApproval(Attempt saving, RecordedEvent[] records)
    {
        if (saving.Target.Kind != ReplaySelectionKind.LedgerItem) return null;
        // Inspect the verified ledger records: a captured sentence can exist before approval commits.
        for (var index = records.Length - 1; index >= 0; index--)
        {
            var record = records[index];
            if (record.Metadata.Projection != ProjectionDisposition.Applied ||
                record.Event is not { Kind: SceneKind.InputAnswered, How: Observed.Observed, Session: not null } observed) continue;
            var payload = observed.Payload;
            if (!payload.TryGetProperty("Decision", out _) || !payload.TryGetProperty("Candidate", out var candidate) ||
                candidate.GetProperty("id").GetString() != saving.Target.Id) continue;
            var interaction = payload.GetProperty("Interaction");
            if (interaction.GetProperty("id").GetString() == saving.Interaction &&
                interaction.GetProperty("author").GetString() == "you" &&
                interaction.GetProperty("text").GetString() == saving.Words &&
                interaction.GetProperty("at").GetDateTimeOffset() == saving.CapturedAt)
                return record.Metadata.Export;
        }
        return null;
    }

    private static string RuleSavedMessage(ExportStatus export, bool previousSend = false)
    {
        var message = previousSend
            ? "Your previous approval was confirmed in the ledger. Your current draft was kept."
            : "Your exact sentence was saved in the ledger.";
        return export switch
        {
            ExportStatus.Pending => message + " The shared file export was pending when checked.",
            ExportStatus.Conflict => message + " The shared file export reported a conflict.",
            _ => message
        };
    }

    private void RetainFileAcknowledgement(Attempt saving)
    {
        if (saving.Target.Kind == ReplaySelectionKind.FileCandidate && ReferenceEquals(saving.Route, fileComposer))
            Volatile.Write(ref fileAcknowledgement, saving);
    }

    private void Publish(Action action)
    {
        if (!lifetime.IsCancellationRequested)
            dispatch(() => { if (!lifetime.IsCancellationRequested) action(); });
    }

    internal void SelectPendingProposal(string candidate) => Publish(() =>
    {
        if (Controller.Scene.PendingProposals.Any(item => item.Id == candidate)) Controller.Select(candidate, InspectorTab.Inspector);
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
