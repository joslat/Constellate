using CheckpointLab;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;

namespace Constellate.App;

public sealed record FixedCheckStatus(BaselineCheckStatus Recovery, bool? TraceConfirmed = null, bool? StaleConfirmed = null);

public sealed partial class LiveWorkspaceSession
{
    private readonly RecoveryCheckAttempt fixedCheckAttempt = new();
    private Task<FixedCheckStatus>? fixedCheckTask;
    private bool? fixedTraceConfirmed;
    private bool? fixedStaleConfirmed;
    private IReadOnlyList<Provenance> fixedTrace = [];
    internal SourceRecoveryResult? FixedRecovery { get { lock (sync) return fixedCheckAttempt.Result; } }
    internal RecordedEvent? FixedCheckReceipt { get { lock (sync) return fixedCheckAttempt.Receipt; } }
    internal IReadOnlyList<Provenance> FixedTrace { get { lock (sync) return fixedTrace; } }
    public FixedCheckStatus FixedCheckStatus
    {
        get { lock (sync) return new(closed && fixedCheckTask is not null ? fixedCheckAttempt.Status with { State = BaselineCheckState.Closed }
            : fixedCheckAttempt.Status, fixedTraceConfirmed, fixedStaleConfirmed); }
    }

    public async Task<FixedSourceInspection> GetFixedSourceInspectionAsync(CancellationToken ct = default)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        await inspectionReads.WaitAsync(cancellation.Token).ConfigureAwait(false);
        try
        {
            lock (sync)
            {
                ObjectDisposedException.ThrowIf(closed, this);
                if (fixedCheckTask is not null || fixedSourceStatus.State != FixedSourceGenerationState.AwaitingFixedSourceInspection || fixedGenerationEvidence is null)
                    throw new InvalidOperationException("Confirmed fixed source is not awaiting inspection.");
            }
            await ReconcileFixedInspectionAsync(cancellation.Token).ConfigureAwait(false);
            var importer = FixedImporter!; var control = BaselineControl!;
            var importerBytes = await BaselineCheckEvidence.VerifiedBytesAsync(importer.Source.SnapshotPath, importer.Source.Digest, RunDirectory, cancellation.Token).ConfigureAwait(false);
            var controlBytes = await BaselineCheckEvidence.VerifiedBytesAsync(control.Source.SnapshotPath, control.Source.Digest, RunDirectory, cancellation.Token).ConfigureAwait(false);
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                if (fixedCheckTask is not null) throw new InvalidOperationException("The fixed check was already admitted.");
                return new(this, fixedGenerationEvidence!, importer, importerBytes, control, controlBytes);
            }
        }
        finally { inspectionReads.Release(); }
    }

    /// <summary>Explicit trusted local acknowledgement of these exact bytes; no human-reading or approval proof is created.</summary>
    public Task<FixedCheckStatus> RunFixedCheckAfterInspectionOnceAsync(FixedSourceInspection inspection, CancellationToken ct = default)
        => RunFixedCheckAfterInspectionOnceAsync(inspection, RunTrustedRecoveryAsync, ct);
    internal Task<FixedCheckStatus> RunFixedCheckAfterInspectionOnceAsync(FixedSourceInspection inspection, BaselineRecoveryRunner runner, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(inspection); ArgumentNullException.ThrowIfNull(runner);
        TaskCompletionSource<FixedCheckStatus> start;
        lock (sync)
        {
            if (!ReferenceEquals(inspection.Owner, this) || !ReferenceEquals(inspection.Evidence, fixedGenerationEvidence) ||
                !ReferenceEquals(inspection.ImporterVersion, FixedImporter) || !ReferenceEquals(inspection.ControlVersion, BaselineControl))
                throw new InvalidOperationException("The inspection does not identify this owner's accepted fixed source and original control.");
            if (fixedCheckTask is not null) return fixedCheckTask;
            ObjectDisposedException.ThrowIf(closed, this);
            RequireSourceWorkflowAdmission();
            if (fixedSourceStatus.State != FixedSourceGenerationState.AwaitingFixedSourceInspection)
                throw new InvalidOperationException("Confirmed fixed source is not awaiting inspection.");
            start = new(TaskCreationOptions.RunContinuationsAsynchronously); fixedCheckTask = start.Task;
        }
        _ = CompleteFixedCheckAsync(start, inspection, runner, ct);
        return start.Task;
    }

    private async Task ReconcileFixedInspectionAsync(CancellationToken ct, RecordedEvent? confirmedFinal = null)
    {
        var evidence = fixedGenerationEvidence!;
        var canonical = await ReplaySession.ReadCanonicalAsync(store!, ct).ConfigureAwait(false);
        IReadOnlyList<RecordedEvent> generation = canonical;
        if (confirmedFinal is not null)
        {
            if (fixedCheckAttempt.Status.CanonicalConfirmed != true || !ReferenceEquals(confirmedFinal, fixedCheckAttempt.Receipt))
                throw new InvalidDataException("Only the positively returned and canonical-confirmed final receipt may be excluded.");
            generation = FixedCheckEvidence.WithoutConfirmedFinal(canonical, baselineCheckReceipt!, confirmedFinal);
        }
        FixedSourceEvidence.RequirePrefix(evidence.After, generation);
        if (generation.Count != evidence.After.Count) throw new InvalidDataException("Activity after the accepted fixed generation changed its inspection scope.");
        var sources = await ReconcileFixedSourceAsync(evidence.Approval, generation, ct).ConfigureAwait(false);
        if (!sources.SequenceEqual(BaselineSources.Concat(FixedSources).OrderBy(version => version.Recorded.Event.Seq)))
            throw new InvalidDataException("The accepted fixed source selection changed.");
        var session = codingSessions[CodingRole.Fixer];
        FixedSourceEvidence.RequireWrites(evidence.Before, generation, Workspace, session, evidence.Approval, sources, BaselineImporter!.Source.ArtifactId, Harness, Execution(CodingRole.Fixer).Claude);
        FixedSourceEvidence.RequireProjectionAndStale(canonical, Workspace, evidence.Approval, sources, BaselineSources,
            codingSessions[CodingRole.Importer], codingSessions[CodingRole.Control], codingSessions[CodingRole.Proposer], session,
            await store!.FindStaleAsync("import.checkpoint", ct).ConfigureAwait(false));
    }

    private async Task CompleteFixedCheckAsync(TaskCompletionSource<FixedCheckStatus> completion, FixedSourceInspection inspection,
        BaselineRecoveryRunner runner, CancellationToken ct)
    {
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
            SetRecovery(fixedCheckAttempt, new(BaselineCheckState.VerifyingInspection)); cancellation.Token.ThrowIfCancellationRequested();
            await inspectionReads.WaitAsync(cancellation.Token).ConfigureAwait(false);
            try { await ReconcileFixedInspectionAsync(cancellation.Token).ConfigureAwait(false); }
            finally { inspectionReads.Release(); }
            await RunInspectedRecoveryAsync(fixedCheckAttempt, inspection.ImporterVersion, inspection.ControlVersion, "fixed-check-", runner,
                token => ReconcileFixedInspectionAsync(token), cancellation.Token).ConfigureAwait(false);
            await ReconcileFixedInspectionAsync(cancellation.Token, fixedCheckAttempt.Receipt!).ConfigureAwait(false);
            lock (sync) fixedStaleConfirmed = true;
            var canonical = fixedCheckAttempt.Canonical!;
            var measurement = fixedCheckAttempt.Result!.Recovery.Measurement;
            var paths = await store!.TraceAsync(measurement.Id, cancellation.Token).ConfigureAwait(false);
            lock (sync) fixedTrace = Array.AsReadOnly(paths.ToArray()); // Preserve every actual returned path before verification.
            FixedCheckEvidence.RequireTrace(paths, canonical, measurement, inspection.ImporterVersion, inspection.Evidence.Approval,
                Workspace, codingSessions[CodingRole.Fixer], codingSessions[CodingRole.Proposer], baselineRecovery!.Recovery.Measurement.Id, Harness);
            lock (sync) fixedTraceConfirmed = true;
            if (!await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false)) throw new IOException("Final check presentation refresh was unavailable.");
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                fixedCheckAttempt.Status = fixedCheckAttempt.Status with { State = BaselineCheckState.Recorded };
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException) { UnconfirmRecovery(fixedCheckAttempt); }
        catch (Exception error) { completion.TrySetException(error); return; }
        completion.TrySetResult(FixedCheckStatus);
    }
}
