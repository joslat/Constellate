using CheckpointLab;
using Constellate.Checks;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;

namespace Constellate.App;

public enum BaselineCheckState { NotStarted, VerifyingInspection, Running, Recording, Recorded, Unconfirmed, Closed }
public sealed record BaselineCheckStatus(BaselineCheckState State, BaselineCheckState? StoppedAt = null,
    bool? MeasurementAvailable = null, bool? Passed = null, long? RowCount = null, IReadOnlyList<int>? Missing = null,
    bool? ReceiptConfirmed = null, bool? CanonicalConfirmed = null, bool? ProjectionConfirmed = null);

internal delegate Task<SourceRecoveryResult> BaselineRecoveryRunner(SourceArtifact importer, SourceArtifact control,
    string ownedDirectory, string dotnetPath, CancellationToken ct);

public sealed partial class LiveWorkspaceSession
{
    private readonly SemaphoreSlim inspectionReads = new(1, 1);
    private Task<BaselineCheckStatus>? baselineCheckTask;
    private readonly RecoveryCheckAttempt baselineCheckAttempt = new();
    private BaselineCheckStatus baselineCheckStatus => baselineCheckAttempt.Status;
    private SourceRecoveryResult? baselineRecovery => baselineCheckAttempt.Result;
    private RecordedEvent? baselineCheckReceipt => baselineCheckAttempt.Receipt;
    internal SourceRecoveryResult? BaselineRecovery { get { lock (sync) return baselineRecovery; } }
    internal RecordedEvent? BaselineCheckReceipt { get { lock (sync) return baselineCheckReceipt; } }
    public BaselineCheckStatus BaselineCheckStatus
    { get { lock (sync) return closed && baselineCheckTask is not null ? baselineCheckStatus with { State = BaselineCheckState.Closed } : baselineCheckStatus; } }

    public async Task<BaselineInspection> GetBaselineInspectionAsync(CancellationToken ct = default)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        await inspectionReads.WaitAsync(cancellation.Token).ConfigureAwait(false);
        try
        {
            lock (sync)
            {
                ObjectDisposedException.ThrowIf(closed, this);
                if (baselineCheckTask is not null || baselineStatus.State != BaselineGenerationState.AwaitingSourceInspection)
                    throw new InvalidOperationException("Confirmed baseline source is not awaiting inspection.");
            }
            await ReconcileInspectionAsync(cancellation.Token).ConfigureAwait(false);
            var importer = BaselineImporter!; var control = BaselineControl!;
            var importerBytes = await BaselineCheckEvidence.VerifiedBytesAsync(importer.Source.SnapshotPath, importer.Source.Digest, RunDirectory, cancellation.Token).ConfigureAwait(false);
            var controlBytes = await BaselineCheckEvidence.VerifiedBytesAsync(control.Source.SnapshotPath, control.Source.Digest, RunDirectory, cancellation.Token).ConfigureAwait(false);
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                if (baselineCheckTask is not null) throw new InvalidOperationException("The baseline check was already admitted.");
                return new(this, importer, importerBytes, control, controlBytes);
            }
        }
        finally { inspectionReads.Release(); }
    }
    /// <summary>Explicit trusted local acknowledgement of these exact inspected sources; creates no human words.</summary>
    public Task<BaselineCheckStatus> RunBaselineCheckAfterInspectionOnceAsync(BaselineInspection inspection, CancellationToken ct = default)
        => RunBaselineCheckAfterInspectionOnceAsync(inspection, RunTrustedRecoveryAsync, ct);
    internal Task<BaselineCheckStatus> RunBaselineCheckAfterInspectionOnceAsync(BaselineInspection inspection,
        BaselineRecoveryRunner runner, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(inspection); ArgumentNullException.ThrowIfNull(runner);
        TaskCompletionSource<BaselineCheckStatus> start;
        lock (sync)
        {
            if (!ReferenceEquals(inspection.Owner, this) || !ReferenceEquals(inspection.ImporterVersion, BaselineImporter) ||
                !ReferenceEquals(inspection.ControlVersion, BaselineControl))
                throw new InvalidOperationException("The inspection does not identify this owner's selected baseline.");
            if (baselineCheckTask is not null) return baselineCheckTask;
            ObjectDisposedException.ThrowIf(closed, this);
            RequireSourceWorkflowAdmission();
            if (baselineStatus.State != BaselineGenerationState.AwaitingSourceInspection)
                throw new InvalidOperationException("Confirmed baseline source is not awaiting inspection.");
            start = new(TaskCreationOptions.RunContinuationsAsynchronously); baselineCheckTask = start.Task;
        }
        _ = CompleteBaselineCheckAsync(start, inspection, runner, ct);
        return start.Task;
    }

    private async Task ReconcileInspectionAsync(CancellationToken ct)
    {
        var records = await ReplaySession.ReadCanonicalAsync(store!, ct).ConfigureAwait(false);
        var sources = await sourceVersions.ReconcileAsync(records, new HashSet<CodingRole> { CodingRole.Importer, CodingRole.Control }, ct).ConfigureAwait(false);
        if (!sources.SequenceEqual(BaselineSources)) throw new InvalidDataException("The selected canonical baseline changed.");
        var heads = await store!.ListDecisionsAsync(null, ct).ConfigureAwait(false);
        if (heads.Count != 2) throw new InvalidDataException("The baseline rule scope changed.");
        foreach (var role in new[] { CodingRole.Importer, CodingRole.Control })
        {
            var key = role == CodingRole.Importer ? "import.checkpoint" : "summary.format";
            var head = heads.Single(item => item.Key == key);
            BaselineEvidence.RequireRole(records, codingSessions[role], role, head, sources, Harness, Execution(role).Claude);
            var artifact = role == CodingRole.Importer ? BaselineImporter! : BaselineControl!;
            var criterion = RecordedBehaviorChecks.RuleIssuedBeforeWrite(records, new(Workspace, codingSessions[role]), key, head.Head.Id, artifact.Source.ArtifactId);
            if (criterion.Outcome != BehaviorOutcome.Passed) throw new InvalidDataException("Canonical rule issuance was not confirmed.");
        }
    }

    private async Task CompleteBaselineCheckAsync(TaskCompletionSource<BaselineCheckStatus> completion,
        BaselineInspection inspection, BaselineRecoveryRunner runner, CancellationToken ct)
    {
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
            SetRecovery(baselineCheckAttempt, new(BaselineCheckState.VerifyingInspection)); cancellation.Token.ThrowIfCancellationRequested();
            await inspectionReads.WaitAsync(cancellation.Token).ConfigureAwait(false);
            try { await ReconcileInspectionAsync(cancellation.Token).ConfigureAwait(false); }
            finally { inspectionReads.Release(); }
            await RunInspectedRecoveryAsync(baselineCheckAttempt, inspection.ImporterVersion, inspection.ControlVersion,
                "baseline-check-", runner, ReconcileInspectionAsync, cancellation.Token).ConfigureAwait(false);
            cancellation.Token.ThrowIfCancellationRequested();
            if (!await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false)) throw new IOException("Check presentation refresh was unavailable.");
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                baselineCheckAttempt.Status = baselineCheckStatus with { State = BaselineCheckState.Recorded };
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            UnconfirmRecovery(baselineCheckAttempt);
        }
        catch (Exception error) { completion.TrySetException(error); return; }
        completion.TrySetResult(BaselineCheckStatus);
    }

}
