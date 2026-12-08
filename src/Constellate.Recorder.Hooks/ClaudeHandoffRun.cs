using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

public sealed record ClaudeHandoffResult(bool ReadsCorrelated, StandardCliResult? Process, ClaudeBridgeExitFacts? Bridge,
    bool StartRecorded, bool EndRecorded, ClaudeHandoffObservation? Observation)
{
    public string TaskSuccess => "not reported";
    public ClaudeHandoffFilesSnapshot? Files { get; init; }
    // Immutable confirmed metadata-only observations; null means unselected or not reported.
    public IReadOnlyList<RecordedEvent>? ToolObservations { get; init; }
    // Confirmed literal notifications only; null means unselected or not reported.
    public IReadOnlyList<RecordedEvent>? RootHookObservations { get; init; }
    public string FileCapture => Files is { Versions.Count: > 0 } ? "observed" : "not reported";
    public override string ToString() => "One task-only recipient observation; task success not reported";
}

/// <summary>One prepared recipient and one retained original execution. Authorization/admission remain with its trusted owner.</summary>
public sealed class ClaudeHandoffRun : IAsyncDisposable
{
    private readonly ClaudeHandoffOptions options;
    private readonly StandardCliLaunch launch;
    private readonly object sync = new();
    private readonly CancellationTokenSource lifetime = new();
    private readonly List<Task> originals = [];
    private Task<ClaudeHandoffResult>? execution;
    private Task? disposal;
    private bool closed;
    private bool cleanupUncertain;
    private ClaudeFileCapture? files;
    private CliEventRecorder? toolRecorder;
    private ClaudeRootHookCapture? rootHooks;
    public string PrivateDirectory => launch.Directory;
    internal StandardCliLaunch PreparedLaunch => launch; // Trusted owner inspects this exact original, never another preparation.
    private ClaudeHandoffRun(ClaudeHandoffOptions options, StandardCliLaunch launch) { this.options = options; this.launch = launch; }

    /// <summary>Timestamped owner snapshot; later flush/recovery never changes an older result.</summary>
    public ClaudeHandoffFilesSnapshot? CaptureFilesSnapshot() { lock (sync) return files?.Snapshot(); }
    public Task FlushFileObservationsAsync()
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (execution is null || !execution.IsCompleted) throw Invalid();
            var capture = files ?? throw Invalid();
            return RunOwned(async () => { await capture.FlushAsync().ConfigureAwait(false); return true; });
        }
    }

    /// <summary>Private configuration only; never starts a CLI, model turn, Git operation or Host mutation.</summary>
    public static async Task<ClaudeHandoffRun> PrepareAsync(ClaudeHandoffOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(options); ct.ThrowIfCancellationRequested();
        var prepared = await StandardCliLaunch.PrepareRecipientAsync(options, ct).ConfigureAwait(false); ct.ThrowIfCancellationRequested();
        return new(options, prepared);
    }

    /// <summary>Call only after the owner has authorized and freshly admitted this exact captured hand-over.</summary>
    public Task<ClaudeHandoffResult> ExecuteAsync(CancellationToken ct = default)
    {
        var admitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<ClaudeHandoffResult> original;
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this); ct.ThrowIfCancellationRequested();
            if (execution is not null) return execution;
            original = Task.Run(async () => { await admitted.Task.ConfigureAwait(false); return await ExecuteCoreAsync(ct).ConfigureAwait(false); });
            execution = original; originals.Add(original);
        }
        admitted.SetResult(); return original;
    }

    private async Task<ClaudeHandoffResult> ExecuteCoreAsync(CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, lifetime.Token);
        var token = cancellation.Token;
        var cliSettled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var protocol = new ClaudeHandoffProtocol(options);
        OwnedStandardCliRun? owner = null; Task<ClaudeBridgeExitFacts>? bridge = null;
        StandardCliResult? process = null; ClaudeBridgeExitFacts? bridgeFacts = null;
        var startRecorded = false; var endRecorded = false; var endAttempted = false; var correlated = false;
        var lifecycle = new List<RecordedEvent>(); var rootValid = true;
        try
        {
            var before = await ReadCanonicalAsync(token).ConfigureAwait(false); token.ThrowIfCancellationRequested();
            ClaudeHandoffCorrelation.RequireRequest(options, before);
            if (Path.Exists(Path.Combine(launch.Directory, CliBridgeProtocol.StartFile)) || Path.Exists(Path.Combine(launch.Directory, CliBridgeProtocol.CompletionFile))) throw Invalid();
            if (options.ToolObservations is { } observeTools)
            {
                var root = Path.Combine(launch.Directory, "tool-observations");
                ClaudeSubagentHookFiles.CreateDirectory(root);
                var recorder = new CliEventRecorder(root, Path.GetFileName(launch.Directory), options.Binding,
                    (observation, readToken) => RunOwned(() => observeTools(observation, readToken)), TimeSpan.FromSeconds(10));
                lock (sync) toolRecorder = recorder;
                protocol = new(options, recorder);
            }
            if (launch.FileCapture is { } filePlan)
            {
                await filePlan.RequireAsync(token).ConfigureAwait(false);
                var selected = options.FileObservations ?? throw Invalid();
                var capture = new ClaudeFileCapture(options.Binding, filePlan, selected.ObserveFile, token, async observationToken =>
                {
                    var observedReads = protocol.ReadsObservation ?? throw Invalid();
                    var after = await ReadCanonicalAsync(observationToken);
                    await ClaudeHandoffCorrelation.RequireAsync(options, observedReads, before, after,
                        (packet, readToken) => RunOwned(() => options.ReadIssuedPacket(packet, readToken)), observationToken);
                }, selected.AcquirePublicationLock, selected.ReadSemanticsSnapshot);
                lock (sync) files = capture;
                protocol.AttachFileCapture(capture);
            }
            if (launch.RootHooks is { } rootPlan)
            {
                await rootPlan.RequireFreshAsync(token).ConfigureAwait(false);
                var selected = options.RootHookObservations ?? throw Invalid();
                var capture = new ClaudeRootHookCapture(rootPlan, options.Binding, () => protocol.ValidatedRootSession,
                    (observation, readToken) => RunOwned(() => selected.ObserveHook(observation, readToken)), launch.Directory);
                lock (sync) rootHooks = capture;
            }
            owner = new(launch, new CliFrameConsumer(protocol.AcceptAsync, () => protocol.Failed, () => protocol.Complete) { IncludeEmptyFrames = true }, persistRawOutput: options.PersistRawOutput);
            var scope = new ClaudeBridgeScope(launch.Directory, Path.GetFileName(launch.Directory), cliSettled.Task);
            bridge = RunOwned(() => options.ObserveBridge(scope, token));
            process = await ExecuteOwnerAsync(owner, rootHooks, async startedToken =>
            {
                if (owner.ProcessId is null) throw Invalid();
                var at = DateTimeOffset.UtcNow;
                var saved = await RunOwned(() => options.ObserveStarted(at, startedToken)).ConfigureAwait(false);
                startedToken.ThrowIfCancellationRequested();
                ClaudeHandoffCorrelation.RequireLifecycle(options, saved, SceneKind.SessionStarted, at); startRecorded = true; lifecycle.Add(saved);
            }, token).ConfigureAwait(false);
            try { await owner.DisposeAsync().ConfigureAwait(false); cliSettled.TrySetResult(); }
            catch { lock (sync) cleanupUncertain = true; cliSettled.TrySetException(Invalid()); throw; }
            if (files is not null) await files.JoinSinksAsync().ConfigureAwait(false);
            if (rootHooks is not null) rootValid = await rootHooks.CompleteAsync().ConfigureAwait(false);
            if (toolRecorder is not null) await toolRecorder.DisposeAsync().ConfigureAwait(false);
            bridgeFacts = await bridge.ConfigureAwait(false);
            if (owner.ExitObservedAt is { } exitAt)
            {
                endAttempted = true;
                var saved = await RunOwned(() => options.ObserveEnded(exitAt, CancellationToken.None)).ConfigureAwait(false);
                ClaudeHandoffCorrelation.RequireLifecycle(options, saved, SceneKind.SessionEnded, exitAt); endRecorded = true; lifecycle.Add(saved);
            }
            token.ThrowIfCancellationRequested();
            if (process is { Outcome: StandardCliOutcome.Completed, ChildClosed: true, PipesDrained: true } && bridgeFacts.OwnedClosed &&
                startRecorded && endRecorded && rootValid && protocol.Observation is { } observed)
            {
                var after = await ReadCanonicalAsync(token).ConfigureAwait(false);
                foreach (var saved in lifecycle)
                    if (!after.Any(record => record.Receipt == saved.Receipt && record.Metadata.Projection == ProjectionDisposition.Applied &&
                        SceneEventJson.Serialize(record.Event) == SceneEventJson.Serialize(saved.Event))) throw Invalid();
                foreach (var saved in protocol.ToolObservations ?? [])
                    if (!after.Any(record => record.Receipt == saved.Receipt && record.Metadata.Projection == ProjectionDisposition.RawOnly &&
                        SceneEventJson.Serialize(record.Event) == SceneEventJson.Serialize(saved.Event))) throw Invalid();
                foreach (var saved in rootHooks?.Snapshot() ?? [])
                    if (!after.Any(record => record.Receipt == saved.Receipt && record.Metadata.Projection == ProjectionDisposition.RawOnly &&
                        SceneEventJson.Serialize(record.Event) == SceneEventJson.Serialize(saved.Event))) throw Invalid();
                await ClaudeHandoffCorrelation.RequireAsync(options, observed, before, after,
                    (packet, readToken) => RunOwned(() => options.ReadIssuedPacket(packet, readToken)), token).ConfigureAwait(false);
                correlated = true;
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException) { correlated = false; }
        finally
        {
            if (owner is not null)
            {
                try { await owner.DisposeAsync().ConfigureAwait(false); cliSettled.TrySetResult(); }
                catch { lock (sync) cleanupUncertain = true; cliSettled.TrySetException(Invalid()); correlated = false; }
                if (files is not null) await files.JoinSinksAsync().ConfigureAwait(false);
                if (toolRecorder is not null)
                    try { await toolRecorder.DisposeAsync().ConfigureAwait(false); }
                    catch (Exception error) when (error is not OutOfMemoryException) { lock (sync) cleanupUncertain = true; correlated = false; }
                if (rootHooks is not null)
                    try { rootValid = await rootHooks.CompleteAsync().ConfigureAwait(false); if (!rootValid) correlated = false; }
                    catch (Exception error) when (error is not OutOfMemoryException) { lock (sync) cleanupUncertain = true; correlated = false; }
                if (!endAttempted && owner.ExitObservedAt is { } exitAt)
                {
                    endAttempted = true;
                    try
                    {
                        var saved = await RunOwned(() => options.ObserveEnded(exitAt, CancellationToken.None)).ConfigureAwait(false);
                        ClaudeHandoffCorrelation.RequireLifecycle(options, saved, SceneKind.SessionEnded, exitAt); endRecorded = true;
                    }
                    catch (Exception error) when (error is not OutOfMemoryException) { correlated = false; }
                }
            }
            else cliSettled.TrySetResult();
            if (owner is null && rootHooks is not null)
                try { _ = await rootHooks.CompleteAsync().ConfigureAwait(false); }
                catch (Exception error) when (error is not OutOfMemoryException) { lock (sync) cleanupUncertain = true; correlated = false; }
            if (bridge is not null)
                try { bridgeFacts = await bridge.ConfigureAwait(false); }
                catch (Exception error) when (error is not OutOfMemoryException) { lock (sync) cleanupUncertain = true; correlated = false; }
        }
        lock (sync)
        {
            if (closed || ct.IsCancellationRequested || lifetime.IsCancellationRequested) correlated = false;
            return new(correlated, process, bridgeFacts, startRecorded, endRecorded, correlated ? protocol.Observation : null)
            { Files = files?.Snapshot(), ToolObservations = protocol.ToolObservations, RootHookObservations = rootHooks?.Snapshot() };
        }
    }

    // Root-hook helpers run inside the CLI tree that a stop kills. On cancellation, close their admission first: a helper
    // inside its two-file candidate commit holds the capture lock, so the commit is whole before the tree stop, and the
    // strict proof of rows already admitted is not broken by a half-written later candidate.
    private static async Task<StandardCliResult> ExecuteOwnerAsync(OwnedStandardCliRun owner, ClaudeRootHookCapture? rootHooks,
        Func<CancellationToken, Task> recordObservedStart, CancellationToken token)
    {
        if (rootHooks is null) return await owner.ExecuteAsync(recordObservedStart, token).ConfigureAwait(false);
        using var stop = new CancellationTokenSource();
        var requested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = token.Register(() => requested.TrySetResult());
        if (token.IsCancellationRequested) stop.Cancel(); // Never start a CLI after cancellation, as before.
        var running = owner.ExecuteAsync(recordObservedStart, stop.Token);
        if (await Task.WhenAny(running, requested.Task).ConfigureAwait(false) != running)
        {
            try { await rootHooks.CloseAdmissionAsync().ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* CompleteAsync joins this same original and reports it. */ }
            stop.Cancel();
        }
        return await running.ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<RecordedEvent>> ReadCanonicalAsync(CancellationToken ct)
    {
        var records = await RunOwned(() => options.ReadCanonical(ct)).ConfigureAwait(false); ct.ThrowIfCancellationRequested();
        return JsonSerializer.Deserialize<RecordedEvent[]>(JsonSerializer.Serialize(records, SceneEventJson.Options), SceneEventJson.Options) ?? throw Invalid();
    }
    private Task<T> RunOwned<T>(Func<Task<T>> operation)
    {
        var admitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); Task<T> original;
        lock (sync)
        {
            original = Task.Run(async () => { await admitted.Task.ConfigureAwait(false); return await operation().ConfigureAwait(false); });
            originals.Add(original);
        }
        admitted.SetResult(); return original;
    }
    public ValueTask DisposeAsync()
    {
        var admitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); Task original;
        lock (sync)
        {
            if (disposal is not null) return new(disposal);
            closed = true;
            original = Task.Run(async () =>
            {
                await admitted.Task.ConfigureAwait(false);
                try
                {
                    var failed = false;
                    try { lifetime.Cancel(); } catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
                    if (execution is not null)
                        try { await execution.ConfigureAwait(false); } catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
                    Task[] retained; lock (sync) retained = originals.ToArray();
                    try { await Task.WhenAll(retained).ConfigureAwait(false); }
                    catch (Exception error) when (error is not OutOfMemoryException) { /* Known operation faults remain unconfirmed; every original has still settled. */ }
                    if (files is not null)
                        try { await files.DisposeAsync().ConfigureAwait(false); } catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
                    if (toolRecorder is not null)
                        try { await toolRecorder.DisposeAsync().ConfigureAwait(false); } catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
                    if (rootHooks is not null)
                        try { await rootHooks.DisposeAsync().ConfigureAwait(false); } catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
                    lock (sync) failed |= cleanupUncertain;
                    if (failed) throw new InvalidDataException("claude_handoff_cleanup_unconfirmed");
                }
                finally { lifetime.Dispose(); }
            });
            disposal = original;
        }
        admitted.SetResult(); return new(original);
    }
    private static InvalidDataException Invalid() => new("claude_handoff_unconfirmed");
    public override string ToString() => "One original task-only Claude recipient";
}
