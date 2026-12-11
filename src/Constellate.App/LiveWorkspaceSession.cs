using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;
using Constellate.Store.Relate;

namespace Constellate.App;

public enum LiveWorkspaceStage { Store, Host, CodingCreation, Recording, Preparation, Ledger }
public enum LiveStoreOperation { NotReported, WorkspaceStorage, SourceBinding, RelateStart, StoreOpen, MindState, PinnedSourceBinding, SourceCapture, Reconcile, ExportRecovery }
public enum LiveStartupFailure { NotReported, Cancelled, Timeout, InvalidData, AccessDenied, Io, InvalidOperation, Driver, Other, GitUnavailable, NotARepository }

public sealed class LiveWorkspaceStartupException(LiveWorkspaceStage stage,
    LiveStoreOperation operation, LiveStartupFailure failure)
    : IOException("Live workspace startup was not verified at " + stage + " (" + operation + " / " + failure + ").")
{
    public LiveWorkspaceStartupException(LiveWorkspaceStage stage)
        : this(stage, LiveStoreOperation.NotReported, LiveStartupFailure.NotReported) { }
    public LiveWorkspaceStage Stage { get; } = stage;
    public LiveStoreOperation Operation { get; } = operation;
    public LiveStartupFailure Failure { get; } = failure;
    // Only fixed categories cross this boundary: never underlying messages, query text or InnerException.
    internal static LiveWorkspaceStartupException Create(LiveWorkspaceStage stage, LiveStoreOperation operation, Exception error) =>
        new(stage, operation, error switch
        {
            OperationCanceledException => LiveStartupFailure.Cancelled,
            TimeoutException => LiveStartupFailure.Timeout,
            InvalidDataException => LiveStartupFailure.InvalidData,
            UnauthorizedAccessException => LiveStartupFailure.AccessDenied,
            IOException => LiveStartupFailure.Io,
            InvalidOperationException => LiveStartupFailure.InvalidOperation,
            _ when error.GetType().Namespace?.StartsWith("Neo4j.Driver", StringComparison.Ordinal) is true => LiveStartupFailure.Driver,
            _ => LiveStartupFailure.Other
        });
}

public sealed record LiveWorkspaceStatus(bool Ready, string Message, CodingRunStatus? Coding, CodingRecordingStatus? Recording,
    LiveClaudeCodingStatus? Claude = null, HarnessId Harness = HarnessId.Copilot)
{
    // Existing coding/recording close facts only; this is not an independent quota-runtime process-absence proof.
    internal bool CloseConfirmed(bool disposalReturned) => disposalReturned && (Harness == HarnessId.ClaudeCode
        ? Coding is null && Recording is null && Claude is { DisposalReturned: true, WasUncertain: false }
        : Coding is { ShutdownReturned: true, WasUncertain: false, ObservationOverflowed: false } &&
          Recording is { AcceptedObservationsDrained: true, ReceiptsConfirmed: true });
}

/// <summary>
/// Owns the selected store lease, fresh run, host and four original coding contexts; never owns a selected repository's files.
/// Opening performs no model send.
/// Explicit baseline generation uses two fixed original attempts and stops before executing their source bytes.
/// The application calls SendAsync only after an explicit human composer Send.
/// </summary>
public sealed partial class LiveWorkspaceSession : IAsyncDisposable
{
    private RelateProcess? process;
    private RelateMindStore? store;
    private MindHost? host;
    private ILiveCodingRun? coding;
    private ILiveClaudeCodingRun? claudeCoding;
    private ILiveCodingOwner? codingOwner;
    private LiveLedgerSession? ledger;
    private readonly LiveWorkspaceStorage storage;
    private HttpClient? checkClient;
    private readonly string dotnetPath;
    private const string CheckpointTaskId = "resume-import";
    private readonly WorkspaceBootstrap workspaceBootstrap;
    public HarnessId Harness { get; }
    internal bool UsesClaudeBitdeerRoute { get; }
    private readonly Dictionary<CodingRole, HttpClient> clients = [];
    private readonly object sync = new();
    private Task? shutdown;
    private bool closed;
    public string RunDirectory { get; }
    public string DataDirectory { get; }
    public string Workspace { get; }
    internal PresenceOwnerFacts PresenceFacts { get; }
    internal GitWorkspaceLocation CheckoutLocation => storage.Location;
    internal Task<bool> MatchesCheckoutAsync(WorkspaceSelection selection, CancellationToken ct) => storage.MatchesAsync(selection, ct);
    public string TaskId => CheckpointTaskId;
    public int ProcessId { get; private set; }
    public ReplayController Controller => ledger!.Controller;
    // The window borrows only the reader/composer connection; Program retains this whole owner.
    internal LiveLedgerSession Ledger => ledger!;
    public LiveWorkspaceStatus Status
    {
        get
        {
            var state = coding?.Status;
            var recording = coding?.RecordingStatus;
            var cli = claudeCoding?.Status;
            var codingReady = Harness == HarnessId.ClaudeCode
                ? cli is { Prepared: true, CanonicalStarts: 0, WasUncertain: false, DisposalReturned: false }
                : state is { Created: true, WasUncertain: false, ObservationOverflowed: false } &&
                  recording is { Started: true, StartsCommitted: 4, Unavailable: false, ReceiptsConfirmed: true };
            var ready = !Volatile.Read(ref closed) && baselineTask is null && codingOwner!.Prepared && codingReady && ledger?.Controller.FeedAvailable == true;
            return new(ready, ready ? Harness == HarnessId.ClaudeCode ? "Ready to start Claude Code sessions." : "Four coding contexts prepared." :
                closed ? "Live workspace closed; retained observations describe only confirmed receipts." :
                baselineTask is not null ? "Baseline generation: " + BaselineStatus.State + "." : "Live workspace readiness is unavailable.", state, recording, cli, Harness);
        }
    }

    private LiveWorkspaceSession(string run, LiveWorkspaceStorage storage, string dotnetPath, LiveWorkspaceOptions options,
        Func<string, CancellationToken, Task<Constellate.Budget.BudgetReading>>? allowanceReader,
        Func<HarnessId, string, CancellationToken, Task<AllowanceReport>>? accountAllowanceReader)
    {
        this.storage = storage;
        Harness = options.Harness; UsesClaudeBitdeerRoute = options.BitdeerRoute is not null;
        briefExecutable = options.WorkspacePath is not null && Harness == HarnessId.ClaudeCode ? options.ClaudeExecutablePath : null;
        briefRoute = options.BitdeerRoute;
        var harness = Harness;
        workspaceBootstrap = new("Checkpoint Lab", [new(CheckpointTaskId, "Resume the checkpoint import safely")],
            options.HandoverClaudeExecutablePath is not null
                ? [new(harness, "GitHub Copilot"), new(HarnessId.ClaudeCode, "Claude Code")]
                : [new(harness, harness == HarnessId.ClaudeCode ? "Claude Code" : "GitHub Copilot")]);
        handoverExecutable = options.HandoverClaudeExecutablePath; handoverFileTools = options.HandoverFileTools;
        var displayName = options.WorkspacePath is null ? workspaceBootstrap.Name : Path.GetFileName(storage.Checkout);
        PresenceFacts = new(storage.Workspace, displayName, storage.Checkout, options.WorkspacePath is not null,
            options.Harness, !UsesClaudeBitdeerRoute && (options.ClaudeAllowanceExecutablePath is not null || options.ClaudeExecutablePath is not null),
            options.CodexAllowanceExecutablePath is not null, options.HandoverClaudeExecutablePath is not null);
        RunDirectory = run; DataDirectory = storage.DataDirectory; Workspace = storage.Workspace; sourceVersions = new(run); this.dotnetPath = dotnetPath;
        InitializeAllowance(options, allowanceReader, accountAllowanceReader);
        LoadKeptChats();
    }

    /// <summary>The folder can be read and has no .git entry, a folder or a worktree's file; false when it cannot be read.</summary>
    private static bool HoldsNoGit(string folder)
    {
        try { return !Directory.EnumerateFileSystemEntries(folder, ".git").Any(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return false; }
    }

    public static Task<LiveWorkspaceSession> OpenAsync(LiveWorkspaceOptions options, Action<Action> dispatch, CancellationToken ct = default)
        => OpenAsync(options, dispatch, CreateCodingOwner, ct);

    internal static ILiveCodingOwner CreateCodingOwner(LiveCodingInputs inputs) => inputs.Harness == HarnessId.ClaudeCode
        ? new LiveClaudeCodingRun(inputs) : new LiveCodingRun(inputs);

    internal static async Task<LiveWorkspaceSession> OpenAsync(LiveWorkspaceOptions options, Action<Action> dispatch,
        Func<LiveCodingInputs, ILiveCodingOwner> codingFactory, CancellationToken ct = default, HttpMessageHandler? checkHandler = null,
        Func<string, CancellationToken, Task<Constellate.Budget.BudgetReading>>? allowanceReader = null,
        Func<HarnessId, string, CancellationToken, Task<AllowanceReport>>? accountAllowanceReader = null,
        Func<EnteredResetBalanceService, ClaudeResetBalanceAttempt, CancellationToken, Task<RecordedEvent>>? resetBalanceSaver = null,
        Func<HandoverRecipientInputs, CancellationToken, Task<IHandoverRecipient>>? handoverFactory = null,
        Func<HandoffService, HandoffAttempt, CancellationToken, Task<RecordedEvent>>? handoverAuthorizer = null,
        Func<HandoffService, HandoffAttempt, string, IReadOnlyList<HandoffPacket>, CancellationToken, Task<RecordedEvent>>? handoverConfirmer = null,
        Func<HandoffService, string, string, bool, CancellationToken, Task<HandoffAttempt>>? handoverCapture = null,
        Func<Uri, Microsoft.Extensions.AI.IEmbeddingGenerator<string, Microsoft.Extensions.AI.Embedding<float>>>? memoryEmbeddingFactory = null)
    {
        ArgumentNullException.ThrowIfNull(options); ArgumentNullException.ThrowIfNull(dispatch); ArgumentNullException.ThrowIfNull(codingFactory);
        ct.ThrowIfCancellationRequested();
        var paths = options.Validate();
        var opening = System.Diagnostics.Stopwatch.GetTimestamp();
        // The folder's name only: never its full path, the brief or anything in it.
        var folder = options.WorkspacePath is null ? "private workspace" : Path.GetFileName(Path.TrimEndingDirectorySeparator(options.WorkspacePath));
        RunLog.Info("workspace", "opening", "A workspace is opening.", ("folder", folder), ("harness", options.Harness),
            ("selected", options.WorkspacePath is not null));
        // Verify before creating any run directories or starting an owned process.
        await RelateProcess.VerifyBinaryAsync(paths.Binary, ct).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        Directory.CreateDirectory(paths.Root); LiveWorkspaceOptions.RequireRealDirectory(paths.Root);
        var run = Path.Combine(paths.Root, "run-" + Guid.NewGuid().ToString("N"));
        if (Path.Exists(run)) throw new IOException("The fresh live run path already exists.");
        Platform.Current.CreateOwnerDirectory(run);
        LiveWorkspaceOptions.RequireRealDirectory(run);
        LiveWorkspaceStorage storage;
        try { storage = await LiveWorkspaceStorage.OpenAsync(run, options.WorkspacePath, options.DesktopSelection, ct).ConfigureAwait(false); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            RunLog.Error("workspace", "open-failed", "The workspace's storage did not open.", error, ("folder", folder),
                ("stage", LiveWorkspaceStage.Store), ("operation", LiveStoreOperation.WorkspaceStorage), ("ms", RunLog.Since(opening)));
            // A workspace needs Git: when Git does not answer, the window says so instead of a storage failure (GitCheck).
            var cancelled = error is OperationCanceledException && ct.IsCancellationRequested;
            var gitMissing = !cancelled && await GitCheck.SurelyMissingAsync(ct).ConfigureAwait(false);
            if (gitMissing) RunLog.Warn("workspace", "git-unavailable", "Git did not answer: live mode needs it.");
            // A folder named with --workspace that is in no Git repository: said as the chooser says it (issue 6). Only Git's own refusal
            // (the discovery's Conflict), only for --workspace (the chooser checks its own choice), and only when the folder can be
            // read and holds no .git: a folder that cannot be read, or a failure for another reason, keeps the general message.
            var notRepository = !cancelled && !gitMissing && options.DesktopSelection is null && options.WorkspacePath is { } chosen &&
                error is MindStoreException { Error: MindStoreError.Conflict } && HoldsNoGit(chosen);
            if (notRepository) RunLog.Warn("workspace", "not-a-repository", "The selected folder is not the root of a Git repository.", ("folder", folder));
            Exception reported = cancelled ? error : gitMissing
                ? new LiveWorkspaceStartupException(LiveWorkspaceStage.Store, LiveStoreOperation.WorkspaceStorage, LiveStartupFailure.GitUnavailable)
                : notRepository
                ? new LiveWorkspaceStartupException(LiveWorkspaceStage.Store, LiveStoreOperation.WorkspaceStorage, LiveStartupFailure.NotARepository)
                : LiveWorkspaceStartupException.Create(LiveWorkspaceStage.Store, LiveStoreOperation.WorkspaceStorage, error);
            reported.Data["LiveRunDirectory"] = run;
            throw reported;
        }
        var session = new LiveWorkspaceSession(run, storage, paths.Dotnet, options, allowanceReader, accountAllowanceReader);
        session.resetBalanceSaver = resetBalanceSaver;
        session.handoverFactory = handoverFactory ?? PrepareHandoverRecipientAsync;
        session.handoverAuthorizer = handoverAuthorizer;
        session.handoverConfirmer = handoverConfirmer;
        session.handoverCapture = handoverCapture;
        session.ConfigureHome(options, paths.Binary);
        var stage = LiveWorkspaceStage.Store;
        var operation = LiveStoreOperation.SourceBinding;
        try
        {
            var binding = await SharedMindSourceBinding.OpenAsync(session.Workspace, storage.Checkout, storage.PrivateDirectory, paths.Binary, ct: ct).ConfigureAwait(false);
            operation = LiveStoreOperation.RelateStart;
            session.process = await RelateProcess.StartAsync(new(paths.Binary, session.DataDirectory), ct).ConfigureAwait(false);
            session.ProcessId = session.process.ProcessId; ct.ThrowIfCancellationRequested();
            operation = LiveStoreOperation.StoreOpen;
            session.store = await RelateMindStore.OpenAsync(session.process.Driver,
                new(session.Workspace, MindDirectory: binding.MindDirectory, RelateBinaryPath: paths.Binary,
                    Bootstrap: session.workspaceBootstrap, SharedMind: binding), ct).ConfigureAwait(false);
            operation = LiveStoreOperation.MindState;
            var state = await session.store.ReadSharedMindStateAsync(ct).ConfigureAwait(false);
            var pinned = state.Sources.SingleOrDefault(source => source.Identity.SourceId == binding.Identity.SourceId);
            if (pinned is not null)
            {
                operation = LiveStoreOperation.PinnedSourceBinding;
                binding = await SharedMindSourceBinding.OpenAsync(session.Workspace, storage.Checkout, storage.PrivateDirectory, paths.Binary, pinned.Identity, ct).ConfigureAwait(false);
            }
            operation = LiveStoreOperation.SourceCapture;
            var capturedSource = await binding.CaptureAsync(ct).ConfigureAwait(false);
            operation = LiveStoreOperation.Reconcile;
            await session.store.ReconcileMindAsync(capturedSource, new(binding.Identity, pinned?.Version ?? 0), ct).ConfigureAwait(false);
            // A fresh observation may unblock an original export; recover before coding scopes exist.
            operation = LiveStoreOperation.ExportRecovery;
            await session.store.RecoverExportsAsync(ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested(); stage = LiveWorkspaceStage.Host; operation = LiveStoreOperation.NotReported;
            var scopes = Enum.GetValues<CodingRole>().ToDictionary(role => role, role => new LiveCodingScope(role,
                "session:" + Guid.NewGuid().ToString("N"), "coding:" + Guid.NewGuid().ToString("N"),
                MintedSecret.New(), options.Harness, session.TaskId));
            foreach (var scope in scopes.Values) session.codingSessions.Add(scope.Role, scope.Session);
            var checkSecret = MintedSecret.New();
            var checkRegistration = new SourceRegistration(checkSecret, "baseline-check:" + Guid.NewGuid().ToString("N"), null,
                options.Harness, EventCapabilities.Checks);
            var registrations = scopes.Values.SelectMany(scope => scope.ObserverRegistration is { } observer
                ? new[] { scope.Registration, observer } : [scope.Registration]).Append(checkRegistration).ToList();
            var handoff = session.ConfigureHandover(paths.HostDll, scopes.Values.Select(scope => scope.Session).ToArray());
            if (session.handoverRegistration is not null) registrations.Add(session.handoverRegistration);
            var memory = session.ConfigureMemory(options, memoryEmbeddingFactory);
            session.host = await MindHost.StartAsync(session.store, new(session.Workspace,
                registrations) { ComposerHarness = options.Harness, Handoff = handoff, Memory = memory }, ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            session.checkClient = new HttpClient(checkHandler ?? new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false })
            { BaseAddress = session.host.Address, Timeout = TimeSpan.FromSeconds(30) };
            session.checkClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", checkSecret);
            foreach (var scope in scopes.Values)
            {
                var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false })
                { BaseAddress = session.host.Address, Timeout = TimeSpan.FromSeconds(20) };
                session.clients.Add(scope.Role, client);
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", scope.ObserverSecret);
            }
            async Task<RecordedEvent> PostAsync(LiveCodingScope scope, SceneEvent observed, CancellationToken cancellation)
            {
                if (observed.Workspace != session.Workspace || observed.Session != scope.Session || observed.Harness != session.Harness ||
                    observed.Seq != 0 || observed.How != Observed.Observed)
                    throw new InvalidDataException("Coding observation does not match its fixed application scope.");
                using var content = new StringContent(SceneEventJson.Serialize(observed), Encoding.UTF8, "application/json");
                using var response = await session.clients[scope.Role].PostAsync("events", content, cancellation).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<RecordedEvent>(SceneEventJson.Options, cancellation).ConfigureAwait(false)
                    ?? throw new InvalidDataException("The host returned no committed receipt.");
            }
            Task<RecordedEvent> EventSink(CodingRole role, SceneEvent observed, CancellationToken cancellation)
            {
                if (!scopes.TryGetValue(role, out var scope)) throw new InvalidDataException("Unknown coding role.");
                return PostAsync(scope, observed, cancellation);
            }
            Task<RecordedEvent> ArtifactSink(LiveSourceObservation observation, CancellationToken cancellation)
            {
                var observed = observation.Event;
                // C supplies this immutable observed file event from its already bound original context.
                // The event can select an existing route; it cannot create or change a registration.
                var scope = scopes.Values.SingleOrDefault(value => value.Session == observed.Session);
                if (scope is null || observed.Kind != SceneKind.FileWritten || !SceneEventValidation.ValidatePayload(observed))
                    throw new InvalidDataException("The observed file has no fixed application scope.");
                return session.sourceVersions.RecordAsync(scope.Role, observation, () => PostAsync(scope, observed, cancellation));
            }
            var codingParent = Path.Combine(run, "coding"); Directory.CreateDirectory(codingParent);
            LiveWorkspaceOptions.RequireRealDirectory(codingParent);
            stage = LiveWorkspaceStage.CodingCreation;
            var inputs = new LiveCodingInputs(codingParent, session.Workspace, session.TaskId, scopes, paths.Dotnet, paths.HostDll,
                session.host.Address, EventSink, ArtifactSink)
            {
                Harness = session.Harness, ClaudeExecutable = options.ClaudeExecutablePath, BitdeerRoute = options.BitdeerRoute,
                ProcessesChanged = session.OnOwnedBriefActivityChanged,
                ReadCanonical = token => ReplaySession.ReadCanonicalAsync(session.store!, token),
                ReadHeads = token => session.store!.ListDecisionsAsync(null, token),
                ReadEvidence = (check, token) => session.store!.ReadEvidenceAsync(check, token),
                FailedImporter = () => session.BaselineImporter is { } importer
                    ? new ClaudeSourceInput(importer.Source.SnapshotPath, importer.Source.Digest, importer.Source.ArtifactId)
                    : throw new InvalidDataException("The retained failed importer is unavailable."),
                ConfirmSource = (role, observation, receipt) =>
                {
                    if (!scopes.TryGetValue(role, out var scope) || observation.Event.Session != scope.Session ||
                        observation.Event.Workspace != session.Workspace || observation.Event.Harness != session.Harness)
                        throw new InvalidDataException("The original CLI source has no fixed application scope.");
                    session.sourceVersions.Confirm(role, observation, receipt);
                }
            };
            session.codingOwner = codingFactory(inputs);
            session.coding = session.codingOwner as ILiveCodingRun;
            session.claudeCoding = session.codingOwner as ILiveClaudeCodingRun;
            if (session.Harness == HarnessId.ClaudeCode ? session.claudeCoding is null || session.coding is not null : session.coding is null || session.claudeCoding is not null)
                throw new InvalidDataException("The coding owner does not match the trusted harness.");
            ct.ThrowIfCancellationRequested();
            await session.codingOwner.CreateAsync(ct).ConfigureAwait(false); ct.ThrowIfCancellationRequested();
            stage = LiveWorkspaceStage.Recording;
            await session.codingOwner.StartRecordingAsync(ct).ConfigureAwait(false); ct.ThrowIfCancellationRequested();
            stage = LiveWorkspaceStage.Preparation;
            await session.codingOwner.PrepareAsync(ct).ConfigureAwait(false); ct.ThrowIfCancellationRequested();
            stage = LiveWorkspaceStage.Ledger;
            session.ledger = await LiveLedgerSession.ConnectOwnedAsync(session.store, session.host.Composer, session.Workspace, binding.Identity.SourceId, dispatch,
                options.WorkspacePath is null ? "Live private workspace" : "Selected local repository · fresh coding run", ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            if (!session.Status.Ready) throw new IOException("Coding readiness was not confirmed.");
            // The workspace is open. Recording it in the home store runs beside the window and cannot fail the opening.
            session.StartHomeRegistration();
            // So do the file recording stops that earlier processes left in their run folders (issue 2).
            session.StartEarlierCaptureStops();
            RunLog.Info("workspace", "opened", "The workspace is open.", ("folder", folder), ("harness", session.Harness),
                ("briefs", session.SupportsBriefs), ("ms", RunLog.Since(opening)));
            return session;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            if (error is OperationCanceledException && ct.IsCancellationRequested)
                RunLog.Info("workspace", "open-cancelled", "The workspace's opening was cancelled.", ("folder", folder), ("stage", stage),
                    ("ms", RunLog.Since(opening)));
            else RunLog.Error("workspace", "open-failed", "The workspace did not open.", error, ("folder", folder), ("stage", stage),
                ("operation", operation), ("ms", RunLog.Since(opening)));
            Exception reported = error is OperationCanceledException && ct.IsCancellationRequested ? error : LiveWorkspaceStartupException.Create(stage, operation, error);
            reported.Data["LiveRunDirectory"] = session.RunDirectory;
            if (session.ProcessId != 0) reported.Data["LiveProcessId"] = session.ProcessId;
            try { await session.DisposeAsync().ConfigureAwait(false); }
            catch (Exception cleanup) when (cleanup is not OutOfMemoryException) { reported.Data["LiveCleanupConfirmed"] = false; }
            throw reported;
        }
    }

    public void StartReader(TimeSpan? interval = null) => ledger!.Start(interval);
    public Task<bool> RefreshAsync(CancellationToken ct = default) => ledger!.RefreshAsync(ct);
    /// <summary>Trusted human action only; this method is never exposed through a model tool or network route.</summary>
    public Task<LiveLedgerSession.SendResult> SendAsync(string exactWords, CancellationToken ct = default) => ledger!.SendAsync(exactWords, ct);

    public ValueTask DisposeAsync()
    {
        TaskCompletionSource? start = null;
        Task completion;
        lock (sync)
        {
            closed = true;
            if (shutdown is null)
            {
                start = new(TaskCreationOptions.RunContinuationsAsynchronously);
                shutdown = start.Task;
            }
            completion = shutdown;
        }
        if (start is not null) _ = CompleteCloseAsync(start);
        return new(completion);
    }

    private async Task CompleteCloseAsync(TaskCompletionSource completion)
    {
        try { await CloseAsync().ConfigureAwait(false); completion.SetResult(); }
        catch (Exception error) { completion.SetException(error); }
    }

    private async Task CloseAsync()
    {
        var failed = false;
        async Task Close(IAsyncDisposable? resource)
        {
            if (resource is null) return;
            try { await resource.DisposeAsync().ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        }
        // Cancel owned work and its Git observer before joining readers/native drains. Keep Host receipt APIs alive.
        try { baselineLifetime.Cancel(); }
        catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        await Close(ledger).ConfigureAwait(false);
        // The quota adapter returns only after its original disposal path settles. It exposes no independent runtime-close ACK.
        foreach (var originalAllowance in AllowanceTasks())
            try { await originalAllowance.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        foreach (var originalMutation in ResetBalanceTasks())
            try { await originalMutation.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        if (retentionTask is not null)
            try { await retentionTask.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        if (retractionTask is not null)
            try { await retractionTask.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* The original retraction may need receipt readback. */ }
        foreach (var originalHandover in HandoverTasks())
            try { await originalHandover.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        foreach (var originalMemory in MemoryTasks())
            try { await originalMemory.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        foreach (var originalPersonal in PersonalTasks())
            try { await originalPersonal.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            catch (Exception error) when (error is not OutOfMemoryException) { /* The window showed the home store's own failure. */ }
        // The reading of earlier runs' file recording stops (issue 2) writes through the host: it ends before the host closes.
        await AwaitEarlierCaptureStopsAsync().ConfigureAwait(false);
        if (latestBrief is not null)
            try { await latestBrief.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            // A launch refused before any process started left nothing to clean up (8 December).
            catch (OwnedProcessNotStartedException) { }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        if (originalSessionCommand is not null)
            try { await originalSessionCommand.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* The original command may have unconfirmed evidence. */ }
        if (briefEnd is not null)
            try { await briefEnd.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* Request failures are shown by the original action. */ }
        if (keptChatEnd is not null)
            try { await keptChatEnd.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* Request failures are shown by the original action. */ }
        if (taskFinish is not null)
            try { await taskFinish.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* The original save may need receipt readback. */ }
        if (taskArchive is not null)
            try { await taskArchive.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* The original save may need receipt readback. */ }
        briefStop?.Dispose();
        if (fileDigestCheck is not null)
            try { await fileDigestCheck.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* The original measurement or its receipt failed. */ }
        await Close(handoverRecipient).ConfigureAwait(false);
        // C drains files/native observations and retains its original ACK tasks while all receipts remain usable.
        await Close(codingOwner).ConfigureAwait(false);
        if (baselineTask is not null)
            try { await baselineTask.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        if (baselineCheckTask is not null)
            try { await baselineCheckTask.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        if (baselineProposalTask is not null)
            try { await baselineProposalTask.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        if (fixedSourceTask is not null)
            try { await fixedSourceTask.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        if (fixedCheckTask is not null)
            try { await fixedCheckTask.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        await inspectionReads.WaitAsync().ConfigureAwait(false);
        inspectionReads.Release();
        try { checkClient?.Dispose(); } catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        foreach (var client in clients.Values)
            try { client.Dispose(); } catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        await Close(host).ConfigureAwait(false);
        try { memoryEmbeddings?.Dispose(); } catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        await Close(store).ConfigureAwait(false);
        var processClosed = process is null;
        try { if (process is not null) await process.DisposeAsync().ConfigureAwait(false); processClosed = true; }
        catch (Exception error) when (error is not OutOfMemoryException) { failed = true; }
        if (processClosed && !briefCleanupUnconfirmed) storage.Dispose(); // A competing owner cannot start before original process closure is confirmed.
        if (failed || briefCleanupUnconfirmed) throw new IOException("Live workspace cleanup was not fully confirmed.");
    }

    public override string ToString() => "One live workspace owner";
}
