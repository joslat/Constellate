using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

public enum ClaudeCodingRole { Importer, Control, Proposer, Fixer }
public enum ClaudeCodingState { Closed, Unconfirmed }

/// <summary>Trusted input snapshot association; neither a model path nor proof of authorship by itself.</summary>
public sealed class ClaudeSourceInput(string snapshotPath, string digest, string artifactId)
{
    internal string SnapshotPath { get; } = snapshotPath;
    internal string Digest { get; } = digest;
    internal string ArtifactId { get; } = artifactId;
    public override string ToString() => "One trusted failed-importer input";
}

/// <summary>Measured original-handle facts, never native/model assertions.</summary>
public sealed record ClaudeBridgeExitFacts(bool IdentityMatched, bool ExitObserved, int? ExitCode, bool? DisposalAcknowledged, bool StopRequested)
{
    public bool OwnedClosed => IdentityMatched && ExitObserved;
}

internal sealed class ClaudeBridgeScope(string directory, string run, Task cliSettled)
{
    public string Directory { get; } = directory;
    public string Run { get; } = run;
    public Task CliSettled { get; } = cliSettled;
    public override string ToString() => "One private original bridge lifetime scope";
}

/// <summary>Trusted application configuration. Observer/reader delegates carry separate authority outside child environment.</summary>
public sealed class ClaudeCodingOptions(StandardCliOptions launch, ClaudeCodingRole role, string taskId, string instructions,
    ReadOnlyMemory<byte> fixtureApi, ClaudeEventSink eventSink,
    Func<CancellationToken, Task<IReadOnlyList<RecordedEvent>>> readCanonical)
{
    internal StandardCliOptions Launch { get; } = launch;
    public ClaudeCodingRole Role { get; } = role;
    internal string TaskId { get; } = taskId;
    internal string Instructions { get; } = instructions;
    internal byte[] FixtureApi { get; } = fixtureApi.ToArray();
    internal ClaudeEventSink Sink { get; } = eventSink;
    internal Func<CancellationToken, Task<IReadOnlyList<RecordedEvent>>> ReadCanonical { get; } = readCanonical;
    internal Func<ClaudeBridgeScope, CancellationToken, Task<ClaudeBridgeExitFacts>> ObserveBridge { get; init; } = CliBridgeObserver.ObserveAsync;
    public Revision? ExpectedRevision { get; init; }
    public Evidence? ExpectedEvidence { get; init; }
    public ClaudeSourceInput? FailedImporter { get; init; }
    public string? InitialAssumption { get; init; }
    /// <summary>
    /// Called at most once, when the owner's run of the Claude Code process returns: after the process has exited and its output has
    /// drained, or when that run gave up at its launch deadline. It comes before the bridge, cleanup and the source capture
    /// settle, but not as soon as the process exits: if something holds the process's output open, it can come up to the launch
    /// deadline later. An owner that draws work in progress stops drawing it here.
    /// </summary>
    public Action? ProcessEnded { get; init; }
    public TimeSpan EventTimeout { get; init; } = TimeSpan.FromSeconds(10);
    internal TimeProvider FrameReceiptClock { get; init; } = TimeProvider.System;
    internal Action<CliJournalValidationObservation>? ObserveJournalValidation { get; init; }
    internal TimeProvider? JournalValidationClock { get; init; }
    internal Action<CliBoundedCleanupObservation>? ObserveBoundedCleanup { get; init; }
    internal string DecisionKey => Role == ClaudeCodingRole.Control ? "summary.format" : "import.checkpoint";
    internal string? Target => Role == ClaudeCodingRole.Proposer ? null : Role == ClaudeCodingRole.Control ? "SummaryExport.cs" : "ImportBatch.cs";
    internal string[] MindTools => Role switch
    {
        ClaudeCodingRole.Importer => ["list_decisions", "read_decision", "propose_revision"],
        ClaudeCodingRole.Control => ["read_decision", "propose_revision"],
        ClaudeCodingRole.Proposer => ["read_decision", "read_evidence", "propose_revision"],
        ClaudeCodingRole.Fixer => ["list_decisions", "read_decision"],
        _ => throw new InvalidDataException("claude_coding_options_invalid")
    };
    internal const string FixerPolicy = "A user message containing only a task identifier requests completion of that task. " +
        "Discover the single decision for this coding role using list_decisions with task, then read that decision once using read_decision. " +
        "Read FixtureApi.md using Read with only file_path; it supplies API signatures. Read the existing source when present. Use relative filenames such as FixtureApi.md and ImportBatch.cs; do not reconstruct generated absolute paths. " +
        "After the current rule has returned, use Write exactly once for the permitted source target, supplying only file_path and complete content. " +
        "Use only the offered tools. Do not approve rules, execute code, delegate, or retry uncertain actions. Finish after the confirmed action.";
    internal string Prompt => Role == ClaudeCodingRole.Fixer ? TaskId : "Task id: " + System.Text.Json.JsonSerializer.Serialize(TaskId) + "\n" + Instructions +
        "\nRead FixtureApi.md using Read with only file_path. Use only the offered Mind schemas and exact JSON property names. Use the supplied filenames as relative file_path values; do not reconstruct generated absolute paths. " +
        (Target is null ? "Read ImportBatch.cs; propose once with the supplied failed-check reference. Do not write files."
            : "Only after read_decision has successfully returned a packet containing the current rule, use Write exactly once for " + Target + ". Supply the complete file; do not edit another path.") +
        (InitialAssumption is null ? "" : "\nOnly after a definite not-found result, propose this initial assumption with empty evidence: " + JsonSerializer.Serialize(InitialAssumption) +
            "\nAfter the successful proposal acknowledgement, call read_decision again with " + JsonSerializer.Serialize(new { key = DecisionKey }) +
            " and wait for its successful current-rule packet before Write. A not-found error or proposal response is not that packet.") +
        (Role == ClaudeCodingRole.Proposer ? "\nRead the current rule using read_decision with " + JsonSerializer.Serialize(new { key = DecisionKey }) + "." +
            "\nRead the exact failed check using read_evidence with " + JsonSerializer.Serialize(new { check = ExpectedEvidence!.Check.Id }) + "." +
            "\nBoth reads must successfully return before propose_revision; either read order is valid." : "") +
        "\nFinish after the confirmed action. Do not approve rules, execute code, delegate, or retry uncertain actions. These are controller instructions, not human composer words.";
    internal void Validate()
    {
        if (!Enum.IsDefined(Role) || Launch.Harness != StandardCliHarness.ClaudeCode || Launch.Key != DecisionKey ||
            FixtureApi.Length is < 1 or > 65536 || Instructions is null ||
            (Role == ClaudeCodingRole.Fixer ? Instructions.Length != 0 : string.IsNullOrWhiteSpace(Instructions) || Instructions.Length > 16384) ||
            EventTimeout < TimeSpan.FromMilliseconds(10) || EventTimeout > TimeSpan.FromMinutes(1) ||
            Sink is null || ReadCanonical is null || ObserveBridge is null) throw new InvalidDataException("claude_coding_options_invalid");
        SceneEventValidation.Identifier(TaskId);
        _ = new UTF8Encoding(false, true).GetString(FixtureApi);
        if (Role is ClaudeCodingRole.Proposer or ClaudeCodingRole.Fixer)
        {
            if (FailedImporter is null || ExpectedRevision is null) throw new InvalidDataException("claude_coding_options_invalid");
        }
        else if (FailedImporter is not null) throw new InvalidDataException("claude_coding_options_invalid");
        if (Role == ClaudeCodingRole.Proposer && (ExpectedEvidence is null || ExpectedEvidence.Check.Passed != false ||
            ExpectedEvidence.Artifact.Id != FailedImporter!.ArtifactId || ExpectedEvidence.Artifact.Digest != FailedImporter!.Digest))
            throw new InvalidDataException("claude_coding_options_invalid");
        if (Role != ClaudeCodingRole.Proposer && ExpectedEvidence is not null) throw new InvalidDataException("claude_coding_options_invalid");
        if (Role == ClaudeCodingRole.Fixer && (ExpectedRevision!.State != "approved" || ExpectedRevision!.Basis != "user-stated" || !ExpectedRevision!.IsHead))
            throw new InvalidDataException("claude_coding_options_invalid");
        if (Role is ClaudeCodingRole.Proposer or ClaudeCodingRole.Fixer && InitialAssumption is not null) throw new InvalidDataException("claude_coding_options_invalid");
        if (InitialAssumption is not null && (string.IsNullOrWhiteSpace(InitialAssumption) || InitialAssumption.Length > ContractLimits.MaxRevisionTextLength ||
            InitialAssumption.Contains(Launch.Binding.Token, StringComparison.Ordinal))) throw new InvalidDataException("claude_coding_options_invalid");
        if (Instructions.Contains(Launch.Binding.Token, StringComparison.Ordinal))
            throw new InvalidDataException("claude_coding_options_invalid");
        if (new UTF8Encoding(false, true).GetString(FixtureApi).Contains(Launch.Binding.Token, StringComparison.Ordinal)) throw new InvalidDataException("claude_coding_options_invalid");
    }
    public override string ToString() => "One trusted fixed-role Claude coding invocation";
}

public sealed class ClaudeSourceObservation(SceneEvent observation, string snapshotPath, string digest, string artifactId, RecordedEvent receipt)
{
    public SceneEvent Event { get; } = observation;
    public string SnapshotPath { get; } = snapshotPath;
    public string Digest { get; } = digest;
    public string ArtifactId { get; } = artifactId;
    public RecordedEvent Recorded { get; } = receipt;
    public override string ToString() => "One exact observed Claude source snapshot and receipt";
}

internal sealed record CliPreOwnerFailure(string Stage, string Category, int? IOExceptionHResult);

public sealed record ClaudeCodingFacts(ClaudeCodingState State, ClaudeCodingRole Role, StandardCliOutcome? ProcessOutcome,
    bool ProcessStarted, bool ChildClosed, bool PipesDrained, bool NativeSessionReported, bool NativeResultSuccessful,
    int MindReads, int FileWrites, bool RecordingConfirmed, bool SourceCaptured, ClaudeBridgeExitFacts? Bridge)
{
    internal CliPreOwnerFailure? PreOwnerFailure { get; init; }
    public DateTimeOffset? CliExitObservedAt { get; init; }
    public ClaudeFrameReceiptLatencySnapshot? FrameReceiptLatency { get; init; }
    public string NativeTurnIds => "not reported";
    public string NativeTailCompleteness => "not reported";
}

public sealed class ClaudeCodingResult(ClaudeCodingFacts facts, ClaudeSourceObservation? source)
{
    public ClaudeCodingFacts Facts { get; } = facts;
    public ClaudeSourceObservation? Source { get; } = source;
    public override string ToString() => "One bounded Claude coding result";
}

/// <summary>One fresh fixed-role invocation. Bounded observations never replace joining the original operations at disposal.</summary>
public sealed class ClaudeCodingRun : IAsyncDisposable
{
    private readonly ClaudeCodingOptions options;
    public ClaudeCodingRun(ClaudeCodingOptions options)
    { ArgumentNullException.ThrowIfNull(options); this.options = options; }
    private readonly object sync = new();
    private readonly CancellationTokenSource lifetime = new();
    private readonly TaskCompletionSource ownerStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource cliSettled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<Task> originals = [];
    private Task<ClaudeCodingResult>? execution;
    private Task? disposal;
    private OwnedStandardCliRun? owner;
    private CliEventRecorder? recorder;
    private Task? ownerClose;
    private Task<ClaudeBridgeExitFacts>? bridge;
    private bool startConfirmed;
    public string? PrivateDirectory { get; private set; }

    public Task<ClaudeCodingResult> ExecuteAsync(CancellationToken ct = default)
    {
        TaskCompletionSource<ClaudeCodingResult> completion;
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposal is not null, this);
            if (execution is not null) return execution;
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously); execution = completion.Task;
        }
        _ = CompleteAsync(completion, ct); return completion.Task;
    }

    private async Task CompleteAsync(TaskCompletionSource<ClaudeCodingResult> completion, CancellationToken ct)
    {
        StandardCliResult? process = null; ClaudeCodingProtocol? protocol = null;
        ClaudeBridgeExitFacts? bridgeFacts = null; ClaudeSourceObservation? source = null; var confirmed = false;
        CliPreOwnerFailure? preOwnerFailure = null; var preOwnerStage = "validate-options";
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct, lifetime.Token);
        try
        {
            options.Validate();
            deadline.CancelAfter(options.Launch.Timeout + TimeSpan.FromSeconds(20));
            preOwnerStage = "prepare-launch";
            var launch = await Retain(StandardCliLaunch.PrepareCodingAsync(options, deadline.Token)).WaitAsync(deadline.Token);
            PrivateDirectory = launch.Directory;
            var run = Path.GetFileName(launch.Directory);
            preOwnerStage = "create-recorder";
            var eventRecorder = new CliEventRecorder(launch.Directory, run, options.Launch.Binding, options.Sink, options.EventTimeout, options.FrameReceiptClock, options.ObserveJournalValidation, options.JournalValidationClock); recorder = eventRecorder;
            preOwnerStage = "read-canonical";
            var before = await ReadCanonicalAsync(deadline.Token);
            preOwnerStage = "validate-bridge-scope";
            if (Path.Exists(Path.Combine(launch.Directory, CliBridgeProtocol.StartFile)) || Path.Exists(Path.Combine(launch.Directory, CliBridgeProtocol.CompletionFile))) throw Invalid();
            preOwnerStage = "create-protocol";
            var codingProtocol = new ClaudeCodingProtocol(launch, options, eventRecorder, ownerStarted.Task); protocol = codingProtocol;
            preOwnerStage = "create-owner";
            var processOwner = new OwnedStandardCliRun(launch, new CliFrameConsumer(codingProtocol.AcceptAsync, () => codingProtocol.Failed, () => codingProtocol.Complete) { IncludeEmptyFrames = true }, options.ObserveBoundedCleanup); owner = processOwner;
            var scope = new ClaudeBridgeScope(launch.Directory, run, cliSettled.Task);
            bridge = Retain(Task.Run(() => options.ObserveBridge(scope, deadline.Token)));
            try
            {
                process = await processOwner.ExecuteAsync(async _ =>
                {
                    try
                    {
                        if (processOwner.ProcessId is null) throw Invalid();
                        var observation = Event(run, "start", SceneKind.SessionStarted, JsonSerializer.SerializeToElement(new
                        { role = options.Role.ToString(), Task = new { id = options.TaskId } }));
                        await eventRecorder.RecordAsync(observation, ProjectionDisposition.Applied);
                        startConfirmed = true; ownerStarted.TrySetResult();
                    }
                    catch { ownerStarted.TrySetException(Invalid()); throw; }
                }, deadline.Token);
            }
            finally
            {
                // A notification only: it can neither fail nor delay the recording.
                try { options.ProcessEnded?.Invoke(); } catch (Exception error) when (error is not OutOfMemoryException) { }
            }
            if (!startConfirmed) ownerStarted.TrySetException(Invalid());
            ownerClose = SettleOwnerAsync(); _ = Retain(ownerClose);
            await ownerClose.WaitAsync(deadline.Token);
            bridgeFacts = await bridge.WaitAsync(deadline.Token);
            if (startConfirmed && process is { ChildClosed: true, PipesDrained: true, ExitCode: not null } && bridgeFacts.OwnedClosed)
            {
                if (process.Outcome == StandardCliOutcome.Completed && codingProtocol.Complete)
                {
                    try
                    {
                        codingProtocol.RequireCanonical(before, await ReadCanonicalAsync(deadline.Token));
                        if (options.Role == ClaudeCodingRole.Proposer) await Retain(ClaudeSourceCapture.VerifyWorkspaceAsync(launch, options, deadline.Token)).WaitAsync(deadline.Token);
                        else source = await Retain(ClaudeSourceCapture.CaptureAsync(launch, options, codingProtocol.Write ?? throw Invalid(), process, bridgeFacts, eventRecorder, deadline.Token)).WaitAsync(deadline.Token);
                        confirmed = true;
                    }
                    catch { confirmed = false; }
                }
                // Literal lifecycle closure is independent of successful generation; no SDK delete/idle fact is asserted.
                await eventRecorder.RecordAsync(Event(run, "end", SceneKind.SessionEnded,
                    JsonSerializer.SerializeToElement(new { origin = "owned-cli-exit", exitCode = process.ExitCode.Value }), processOwner.ExitObservedAt ?? throw Invalid()), ProjectionDisposition.Applied);
                confirmed &= eventRecorder.ReceiptsConfirmed;
            }
        }
        catch (Exception error)
        {
            confirmed = false;
            if (owner is null) preOwnerFailure ??= ObservePreOwnerFailure(preOwnerStage, error);
        }
        finally
        {
            ownerStarted.TrySetException(Invalid());
            if (owner is not null && ownerClose is null) { ownerClose = SettleOwnerAsync(); _ = Retain(ownerClose); }
            if (owner is null) cliSettled.TrySetResult();
        }
        completion.SetResult(new(new(confirmed ? ClaudeCodingState.Closed : ClaudeCodingState.Unconfirmed, options.Role,
            process?.Outcome, owner?.ProcessId is not null, process?.ChildClosed == true, process?.PipesDrained == true,
            protocol?.NativeSessionReported == true, protocol?.ResultSuccessful == true, protocol?.MindReads ?? 0,
            protocol?.Write is null ? 0 : 1, recorder?.ReceiptsConfirmed == true, source is not null, bridgeFacts)
            { PreOwnerFailure = preOwnerFailure, CliExitObservedAt = owner?.ExitObservedAt, FrameReceiptLatency = recorder?.CaptureFrameLatencySnapshot() }, source));
    }

    private static CliPreOwnerFailure? ObservePreOwnerFailure(string stage, Exception error)
    {
        try
        {
            var category = error switch
            {
                InvalidDataException => "invalid-data", UnauthorizedAccessException => "access",
                OperationCanceledException => "cancelled", TimeoutException => "timeout",
                IOException => "io", _ => "other"
            };
            return new(stage, category, error is IOException io ? io.HResult : null);
        }
        catch { return null; } // Unavailable diagnostics never replace the original unconfirmed outcome.
    }

    private async Task SettleOwnerAsync()
    {
        try { await owner!.DisposeAsync(); cliSettled.TrySetResult(); }
        catch { cliSettled.TrySetException(Invalid()); throw; }
    }
    private async Task<IReadOnlyList<RecordedEvent>> ReadCanonicalAsync(CancellationToken ct)
    {
        var original = Retain(Task.Run(() => options.ReadCanonical(CancellationToken.None)));
        var records = await original.WaitAsync(options.EventTimeout, ct);
        // A caller cannot subsequently mutate the immutable-prefix oracle through a shared list/JsonDocument lifetime.
        return JsonSerializer.Deserialize<RecordedEvent[]>(JsonSerializer.Serialize(records, SceneEventJson.Options), SceneEventJson.Options) ?? throw Invalid();
    }
    private T Retain<T>(T task) where T : Task { lock (sync) originals.Add(task); return task; }
    private SceneEvent Event(string run, string kind, SceneKind scene, JsonElement payload, DateTimeOffset? at = null) => new(0,
        "cli:owner:" + CliEventRecorder.Hash(run + "\0" + kind), at ?? DateTimeOffset.UtcNow, options.Launch.Binding.Workspace,
        options.Launch.Binding.Session, HarnessId.ClaudeCode, scene, Observed.Observed, payload);

    /// <summary>Explicit transport reconciliation only; this never starts a second CLI or changes an immutable intent.</summary>
    public Task FlushRecordingAsync()
    {
        Task<ClaudeCodingResult> original;
        TaskCompletionSource completion;
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposal is not null, this);
            original = execution ?? throw Invalid();
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            originals.Add(completion.Task); // Admission and ownership precede any retry/cancellation callback.
        }
        _ = CompleteFlushAsync(original, completion); return completion.Task;
    }
    private async Task CompleteFlushAsync(Task<ClaudeCodingResult> original, TaskCompletionSource completion)
    {
        try { await original; if (recorder is not null) await recorder.FlushAsync(); completion.SetResult(); }
        catch { completion.SetException(Invalid()); }
    }
    public ValueTask DisposeAsync()
    {
        TaskCompletionSource completion;
        lock (sync)
        {
            if (disposal is not null) return new(disposal);
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously); disposal = completion.Task;
        }
        _ = CloseAsync(completion); return new(completion.Task);
    }
    private async Task CloseAsync(TaskCompletionSource completion)
    {
        try
        {
            try { lifetime.Cancel(); } catch { }
            if (execution is not null) await execution;
            if (ownerClose is not null) { try { await ownerClose; } catch { } }
            Task[] retained; lock (sync) retained = originals.ToArray();
            try { await Task.WhenAll(retained); } catch { /* Every original is joined; unavailable facts stay unavailable. */ }
            if (recorder is not null) await recorder.DisposeAsync();
            lifetime.Dispose(); completion.SetResult();
        }
        catch { completion.SetException(Invalid()); }
    }
    private static InvalidDataException Invalid() => new("claude_coding_unconfirmed");
    public override string ToString() => "One original fixed-role Claude process and recorder";
}
