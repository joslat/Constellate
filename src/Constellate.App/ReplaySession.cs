using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;

namespace Constellate.App;

/// <summary>Owns one isolated presentation replay and its local child; it starts no tools, listeners or models.</summary>
public sealed class ReplaySession : IAsyncDisposable
{
    private readonly RelateProcess process;
    private readonly RelateMindStore store;
    private int disposed;
    public IMindStore Store => store;
    public ReplayDocument Document { get; }
    public ReplayController Controller { get; }
    public string RunDirectory { get; }
    public string DataDirectory { get; }
    public int ProcessId { get; }

    private ReplaySession(RelateProcess process, RelateMindStore store, ReplayDocument document, string runDirectory, string dataDirectory, StoryMoment moment)
    {
        this.process = process;
        this.store = store;
        Document = document;
        Controller = new ReplayController(document);
        Controller.ShowMoment(moment);
        RunDirectory = runDirectory;
        DataDirectory = dataDirectory;
        ProcessId = process.ProcessId;
    }

    public static async Task<ReplaySession> OpenAsync(ReplayOptions options, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(options.Moment)) throw new ArgumentException("Unknown replay moment.");
        ct.ThrowIfCancellationRequested();
        // The entire package and shared Host admission are checked before binary resolution or child startup.
        var package = options.RecordingManifestPath is { } manifest
            ? await RecordedReplayPackage.LoadAsync(manifest, ct).ConfigureAwait(false) : null;
        var authored = package is null ? ReplayDocument.LoadAuthoredFixture(options.EventsPath) : null;
        var workspace = package?.Workspace ?? authored!.Workspace;
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var binary = ReplayBinary.Resolve(options.RelateBinaryPath);
        var root = Path.GetFullPath(options.ReplayRoot ?? Path.Combine(Path.GetTempPath(), "Constellate", "replays"));
        var run = Path.Combine(root, "run-" + Guid.NewGuid().ToString("N"));
        var data = Path.Combine(run, "store");
        RelateProcess? process = null;
        RelateMindStore? store = null;
        try
        {
            process = await RelateProcess.StartAsync(new(binary, data), ct);
            // No .mind path or export binary is supplied. Replay never opens a user's shared mind/live store.
            store = await RelateMindStore.OpenAsync(process.Driver, new(workspace, Replay: true, Bootstrap: package?.Bootstrap), ct);
            if (package is not null) await RecordingReplay.LoadRecordedAsync(store, workspace, package.Records, ct);
            else await RecordingReplay.LoadAuthoredAsync(store, workspace, authored!.Events, ct);
            var records = await ReadCanonicalAsync(store, ct);
            if (records.Count != (package?.Records.Count ?? authored!.Events.Count)) throw new InvalidDataException("Replay did not retain every imported observation.");
            var document = package is null ? ReplayDocument.FromRecordedEvents(records, ReplayOrigin.AuthoredFixture)
                : ReplayDocument.FromPackage(records.ToArray(), package.Context, package.Records, package.SourceFiles);
            RunLog.Info("replay", "opened", package is null ? "The authored replay is loaded in its own store." : "The recording is loaded in its own store.",
                ("events", records.Count), ("moment", options.Moment), ("ms", RunLog.Since(started)));
            return new ReplaySession(process, store, document, run, data, options.Moment);
        }
        catch (Exception error)
        {
            if (error is not OperationCanceledException || !ct.IsCancellationRequested)
                RunLog.Error("replay", "failed", "The replay could not be opened.", error, ("ms", RunLog.Since(started)));
            error.Data["ReplayDataDirectory"] = data;
            if (process is not null) error.Data["ReplayProcessId"] = process.ProcessId;
            await CleanupFailedStartupAsync(error, store, process);
            throw;
        }
    }

    internal static async Task CleanupFailedStartupAsync(Exception startupFailure, IAsyncDisposable? store, IAsyncDisposable? process)
    {
        // Both owned resources must settle; a cleanup failure supplements the original import/startup failure.
        Exception? storeFailure = null, processFailure = null;
        try { if (store is not null) await store.DisposeAsync().ConfigureAwait(false); }
        catch (Exception error) { storeFailure = error; }
        try { if (process is not null) await process.DisposeAsync().ConfigureAwait(false); }
        catch (Exception error) { processFailure = error; }
        startupFailure.Data["ReplayCleanupConfirmed"] = storeFailure is null && processFailure is null;
        if (storeFailure is not null) startupFailure.Data["ReplayStoreCleanupFailure"] = storeFailure;
        if (processFailure is not null) startupFailure.Data["ReplayProcessCleanupFailure"] = processFailure;
    }

    public static async Task<IReadOnlyList<RecordedEvent>> ReadCanonicalAsync(IMindStore store, CancellationToken ct = default)
    {
        var result = new List<RecordedEvent>();
        long after = 0;
        while (true)
        {
            var page = await store.ReadEventsAsync(after, ContractLimits.DefaultEventPageSize, ct);
            result.AddRange(page.Items);
            if (page.NextAfterSeq is not { } next) return result.AsReadOnly();
            if (page.Items.Count == 0 || next <= after) throw new InvalidDataException("Store returned an invalid replay cursor.");
            after = next;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0) return;
        try { await store.DisposeAsync(); }
        finally { await process.DisposeAsync(); }
    }
}
