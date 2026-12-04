using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

public enum BaselineGenerationState { NotStarted, GeneratingImporter, GeneratingControl, AwaitingSourceInspection, Unconfirmed, Closed }
public enum BaselineControlAudit { NotReported, NoViolationInRetainedEvidence, ViolationObserved }

/// <summary>Scalar observations only. Source bytes, paths, artifact/session identities and instructions stay private.</summary>
public sealed record BaselineGenerationStatus(BaselineGenerationState State, BaselineGenerationState? StoppedAt = null,
    CodingExecutionFacts? Importer = null, CodingExecutionFacts? Control = null, int? ImporterVersions = null,
    int? ControlVersions = null, BaselineControlAudit ControlAudit = BaselineControlAudit.NotReported,
    ClaudeCodingFacts? ImporterCli = null, ClaudeCodingFacts? ControlCli = null)
{
    public string NativeTailCompleteness => "not reported";
    public string Notice => "Audit covers retained generation observations.";
}

internal sealed record LiveSourceObservation(SceneEvent Event, string SnapshotPath, string Digest, string ArtifactId)
{
    public override string ToString() => "One private observed source version";
}
internal delegate Task<RecordedEvent> LiveSourceSink(LiveSourceObservation observation, CancellationToken ct);
internal sealed record BaselineSourceVersion(CodingRole Role, LiveSourceObservation Source, RecordedEvent Recorded)
{
    public override string ToString() => "One private confirmed source version";
}

public sealed partial class LiveWorkspaceSession
{
    private readonly CancellationTokenSource baselineLifetime = new();
    private Task<BaselineGenerationStatus>? baselineTask;
    private BaselineGenerationStatus baselineStatus = new(BaselineGenerationState.NotStarted);
    private IReadOnlyList<BaselineSourceVersion> baselineSources = [];
    private readonly Dictionary<CodingRole, string> codingSessions = [];
    private readonly BaselineSourceVersions sourceVersions;
    public BaselineGenerationStatus BaselineStatus
    { get { lock (sync) return closed && baselineTask is not null ? baselineStatus with { State = BaselineGenerationState.Closed } : baselineStatus; } }
    internal IReadOnlyList<BaselineSourceVersion> BaselineSources { get { lock (sync) return baselineSources; } }
    internal BaselineSourceVersion? BaselineImporter => BaselineSources.LastOrDefault(version => version.Role == CodingRole.Importer);
    internal BaselineSourceVersion? BaselineControl => BaselineSources.LastOrDefault(version => version.Role == CodingRole.Control);

    internal ReadOnlyMemory<byte> RecordedCheckpointSource(ArtifactNode artifact, long through, out long? sequence)
    {
        var version = BaselineSources.Concat(FixedSources).FirstOrDefault(candidate => candidate.Source.ArtifactId == artifact.Id &&
            candidate.Source.Digest == artifact.Digest && candidate.Recorded.Event.Seq <= through);
        sequence = version?.Recorded.Event.Seq;
        return version is null ? default : sourceVersions.Preview(version);
    }
    /// <summary>Explicit trusted application action. Generates two files, then stops before executing their bytes.</summary>
    public Task<BaselineGenerationStatus> GenerateBaselineOnceAsync(CancellationToken ct = default)
    {
        TaskCompletionSource<BaselineGenerationStatus> start;
        lock (sync)
        {
            if (baselineTask is not null) return baselineTask;
            ObjectDisposedException.ThrowIf(closed, this);
            if (CheckpointHistoryOnly)
                throw new InvalidOperationException("This app instance has checkpoint history, but no verified continuation of the earlier run.");
            RequireSourceWorkflowAdmission();
            start = new(TaskCreationOptions.RunContinuationsAsynchronously); baselineTask = start.Task;
        }
        _ = CompleteBaselineAsync(start, ct);
        return start.Task;
    }

    private async Task CompleteBaselineAsync(TaskCompletionSource<BaselineGenerationStatus> completion, CancellationToken ct)
    {
        var stage = BaselineGenerationState.GeneratingImporter;
        var importerStarted = false; var controlStarted = false;
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
            SetBaseline(new(stage)); cancellation.Token.ThrowIfCancellationRequested();
            var initial = await store!.ListDecisionsAsync(null, cancellation.Token).ConfigureAwait(false);
            if (initial.Count != 0) throw new BaselineEvidenceException(BaselineControlAudit.ViolationObserved);
            Task<LiveCodingExecution> execution;
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                importerStarted = true; execution = ExecuteCodingAsync(CodingRole.Importer, cancellation.Token);
            }
            var importer = await execution.ConfigureAwait(false);
            cancellation.Token.ThrowIfCancellationRequested(); BaselineEvidence.RequireExecution(importer);
            var records = await ReplaySession.ReadCanonicalAsync(store, cancellation.Token).ConfigureAwait(false);
            var heads = await store.ListDecisionsAsync(null, cancellation.Token).ConfigureAwait(false);
            if (heads.Count != 1 || heads[0].Key != "import.checkpoint")
                throw new BaselineEvidenceException(BaselineControlAudit.ViolationObserved);
            var sources = await sourceVersions.ReconcileAsync(records, new HashSet<CodingRole> { CodingRole.Importer }, cancellation.Token).ConfigureAwait(false);
            BaselineEvidence.RequireRole(records, codingSessions[CodingRole.Importer], CodingRole.Importer, heads[0], sources, Harness, importer.Claude);
            var originalHead = heads[0].Head;
            stage = BaselineGenerationState.GeneratingControl; SetBaseline(new(stage, Importer: importer.Copilot, ImporterCli: importer.Claude));
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                controlStarted = true; execution = ExecuteCodingAsync(CodingRole.Control, cancellation.Token);
            }
            var control = await execution.ConfigureAwait(false);
            cancellation.Token.ThrowIfCancellationRequested(); BaselineEvidence.RequireExecution(control);
            records = await ReplaySession.ReadCanonicalAsync(store, cancellation.Token).ConfigureAwait(false);
            heads = await store.ListDecisionsAsync(null, cancellation.Token).ConfigureAwait(false);
            if (heads.Count != 2 || heads.SingleOrDefault(head => head.Key == "import.checkpoint")?.Head != originalHead ||
                heads.SingleOrDefault(head => head.Key == "summary.format") is not { } controlHead)
                throw new BaselineEvidenceException(BaselineControlAudit.ViolationObserved);
            sources = await sourceVersions.ReconcileAsync(records, new HashSet<CodingRole> { CodingRole.Importer, CodingRole.Control }, cancellation.Token).ConfigureAwait(false);
            BaselineEvidence.RequireRole(records, codingSessions[CodingRole.Importer], CodingRole.Importer, heads.Single(head => head.Key == "import.checkpoint"), sources, Harness, importer.Claude);
            BaselineEvidence.RequireRole(records, codingSessions[CodingRole.Control], CodingRole.Control, controlHead, sources, Harness, control.Claude);
            cancellation.Token.ThrowIfCancellationRequested();
            if (!await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false))
                throw new BaselineEvidenceException(BaselineControlAudit.NotReported);
            cancellation.Token.ThrowIfCancellationRequested();
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                baselineSources = sources;
                baselineStatus = new(BaselineGenerationState.AwaitingSourceInspection, Importer: importer.Copilot, Control: control.Copilot,
                    ImporterVersions: sources.Count(source => source.Role == CodingRole.Importer),
                    ControlVersions: sources.Count(source => source.Role == CodingRole.Control), ControlAudit: BaselineControlAudit.NoViolationInRetainedEvidence,
                    ImporterCli: importer.Claude, ControlCli: control.Claude);
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            SetBaseline(new(BaselineGenerationState.Unconfirmed, stage,
                importerStarted ? Execution(CodingRole.Importer).Copilot : null, controlStarted ? Execution(CodingRole.Control).Copilot : null,
                ControlAudit: error is BaselineEvidenceException evidence ? evidence.Audit : BaselineControlAudit.NotReported,
                ImporterCli: importerStarted ? Execution(CodingRole.Importer).Claude : null,
                ControlCli: controlStarted ? Execution(CodingRole.Control).Claude : null));
        }
        catch (Exception error) { completion.TrySetException(error); return; }
        completion.TrySetResult(BaselineStatus);
    }

    private void SetBaseline(BaselineGenerationStatus status)
    { lock (sync) baselineStatus = closed ? status with { State = BaselineGenerationState.Closed } : status; }
}
