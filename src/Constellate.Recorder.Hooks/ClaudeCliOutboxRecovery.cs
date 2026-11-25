using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Explicit reconciliation of one prospective outbox using externally retained reader/writer authority.
/// Metadata never restores credentials, launches a process, recaptures source, or promotes a coding result.</summary>
public sealed class ClaudeCliOutboxRecovery : IAsyncDisposable
{
    private readonly string directory;
    private readonly StandardCliBinding binding;
    private readonly ClaudeEventSink sink;
    private readonly Func<CancellationToken, Task<IReadOnlyList<RecordedEvent>>> readCanonical;
    private readonly TimeSpan timeout;
    private readonly object sync = new();
    private readonly CancellationTokenSource lifetime = new();
    private Task<IReadOnlyList<RecordedEvent>>? execution;
    private Task? disposal;
    private CliOutboxJournal? journal;

    public ClaudeCliOutboxRecovery(string directory, StandardCliBinding binding, ClaudeEventSink sink,
        Func<CancellationToken, Task<IReadOnlyList<RecordedEvent>>> readCanonical, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(binding); ArgumentNullException.ThrowIfNull(sink); ArgumentNullException.ThrowIfNull(readCanonical);
        if (timeout < TimeSpan.FromMilliseconds(10) || timeout > TimeSpan.FromMinutes(1)) throw CliOutboxJournal.Invalid();
        this.directory = directory; this.binding = binding; this.sink = sink; this.readCanonical = readCanonical; this.timeout = timeout;
    }
    public Task<IReadOnlyList<RecordedEvent>> RecoverAsync(CancellationToken ct = default)
    {
        Task<IReadOnlyList<RecordedEvent>> original;
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposal is not null, this);
            // Publish ownership before invoking any supplied callback, including synchronous callbacks.
            if (execution is null)
            {
                var completion = new TaskCompletionSource<IReadOnlyList<RecordedEvent>>(TaskCreationOptions.RunContinuationsAsynchronously);
                execution = completion.Task; _ = CompleteAsync(completion);
            }
            original = execution;
        }
        return ObserveAsync(original, ct);
    }
    private async Task<IReadOnlyList<RecordedEvent>> ObserveAsync(Task<IReadOnlyList<RecordedEvent>> original, CancellationToken ct)
    {
        try { return await original.WaitAsync(timeout, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch { throw CliOutboxJournal.Invalid(); }
    }
    private async Task CompleteAsync(TaskCompletionSource<IReadOnlyList<RecordedEvent>> completion)
    {
        try
        {
            journal = await CliOutboxJournal.OpenAsync(directory, binding);
            lifetime.Token.ThrowIfCancellationRequested();
            var entries = await journal.ReadEntriesAsync();
            lifetime.Token.ThrowIfCancellationRequested();
            var read = Task.Run(() => readCanonical(CancellationToken.None));
            var observed = await read;
            if (observed is null || observed.Count > 100_000) throw CliOutboxJournal.Invalid();
            // Freeze mutable caller-owned lists/JsonElements before validating or sending.
            var snapshot = JsonSerializer.Deserialize<RecordedEvent[]>(JsonSerializer.Serialize(observed, SceneEventJson.Options), SceneEventJson.Options)
                ?? throw CliOutboxJournal.Invalid();
            var bySource = new Dictionary<string, RecordedEvent>(StringComparer.Ordinal); long last = 0;
            foreach (var record in snapshot)
            {
                if (record?.Event is null || record.Receipt is null || record.Metadata is null || record.Event.Seq <= last ||
                    record.Event.Seq != record.Receipt.Seq || record.Event.SourceId != record.Receipt.SourceId ||
                    record.Event.Workspace != binding.Workspace || record.Event.Workspace != record.Receipt.Workspace || !bySource.TryAdd(record.Event.SourceId, record)) throw CliOutboxJournal.Invalid();
                last = record.Event.Seq;
            }
            var confirmed = new List<RecordedEvent>(); var gap = false; long previous = 0;
            // Validate every local claim and the entire journal-specific canonical prefix before any send or receipt publication.
            foreach (var entry in entries)
            {
                if (bySource.TryGetValue(entry.Intent.Event.SourceId, out var canonical))
                {
                    CliEventRecorder.RequireReceipt(entry.Intent.Event, canonical, entry.Intent.Projection);
                    if (gap || canonical.Event.Seq <= previous || entry.Receipt is not null && entry.Receipt != canonical.Receipt) throw CliOutboxJournal.Invalid();
                    previous = canonical.Event.Seq; confirmed.Add(canonical);
                }
                else { gap = true; if (entry.Receipt is not null) throw CliOutboxJournal.Invalid(); }
            }
            lifetime.Token.ThrowIfCancellationRequested();
            await journal.RequireUnchangedAsync();
            var result = new List<RecordedEvent>();
            for (var index = 0; index < entries.Count; index++)
            {
                lifetime.Token.ThrowIfCancellationRequested();
                var entry = entries[index]; RecordedEvent receipt;
                await journal.RequireUnchangedAsync();
                if (index < confirmed.Count) receipt = confirmed[index];
                else
                {
                    // No cancellation is substituted for an admitted original. Close joins this exact task before releasing its lock.
                    receipt = await Task.Run(() => sink(entry.Intent.Event, CancellationToken.None));
                    await journal.RequireUnchangedAsync();
                    try
                    {
                        CliEventRecorder.RequireReceipt(entry.Intent.Event, receipt, entry.Intent.Projection);
                        if (receipt.Event.Seq <= last) throw CliOutboxJournal.Invalid();
                    }
                    catch { await journal.RejectReceiptAsync(entry.Intent.Ordinal); throw; }
                    last = receipt.Event.Seq;
                }
                await journal.RequireUnchangedAsync();
                if (entry.Receipt is null) await journal.WriteReceiptAsync(entry.Intent.Ordinal, receipt.Receipt);
                await journal.RequireUnchangedAsync();
                result.Add(receipt);
            }
            await journal.RequireUnchangedAsync();
            completion.SetResult(result.ToArray());
        }
        catch { completion.SetException(CliOutboxJournal.Invalid()); }
    }
    public ValueTask DisposeAsync()
    {
        lock (sync)
        {
            if (disposal is not null) return new(disposal);
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); disposal = completion.Task;
            _ = CloseAsync(completion); return new(disposal);
        }
    }
    private async Task CloseAsync(TaskCompletionSource completion)
    {
        try
        {
            lifetime.Cancel();
            if (execution is not null) { try { await execution; } catch { } }
            journal?.Dispose(); lifetime.Dispose(); completion.SetResult();
        }
        catch { completion.SetException(CliOutboxJournal.Invalid()); }
    }
}
