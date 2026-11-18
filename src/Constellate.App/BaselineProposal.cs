using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

public enum BaselineProposalState { NotStarted, VerifyingBaseline, Proposing, VerifyingProposal, AwaitingHumanReview, Unconfirmed, Closed }
/// <summary>Independent scalar observations; no candidate words, source, identity, path or native payload.</summary>
public sealed record BaselineProposalStatus(BaselineProposalState State, BaselineProposalState? StoppedAt = null,
    CodingExecutionFacts? Proposer = null, bool? HostResponseBuilt = null, bool? CanonicalConfirmed = null,
    bool? ProjectionConfirmed = null, ClaudeCodingFacts? ProposerCli = null)
{
    public string SourceConsumption => "not reported";
    public string ClientReceipt => "not reported";
    public string EvidenceUse => "not reported";
    public string ModelUnderstanding => "not reported";
    public string DurableReadProof => "not reported";
}

public sealed partial class LiveWorkspaceSession
{
    private Task<BaselineProposalStatus>? baselineProposalTask;
    private BaselineProposalStatus baselineProposalStatus = new(BaselineProposalState.NotStarted);
    private RecordedEvent? baselineProposal;
    private IReadOnlyList<RecordedEvent>? baselineProposalRecords;
    public BaselineProposalStatus BaselineProposalStatus
    { get { lock (sync) return closed && baselineProposalTask is not null ? baselineProposalStatus with { State = BaselineProposalState.Closed } : baselineProposalStatus; } }

    /// <summary>One fixed original Proposer attempt against the owner's confirmed failed baseline. Approves nothing.</summary>
    public Task<BaselineProposalStatus> ProposeBaselineRevisionOnceAsync(CancellationToken ct = default)
    {
        TaskCompletionSource<BaselineProposalStatus> start;
        EvidenceReadSnapshot bookmark;
        lock (sync)
        {
            if (baselineProposalTask is not null) return baselineProposalTask;
            ObjectDisposedException.ThrowIf(closed, this);
            RequireSourceWorkflowAdmission();
            if (!CanProposeBaseline)
                throw new InvalidOperationException("A confirmed failed baseline and untouched original Proposer are required.");
            bookmark = host!.EvidenceReads;
            start = new(TaskCreationOptions.RunContinuationsAsynchronously); baselineProposalTask = start.Task;
        }
        _ = CompleteBaselineProposalAsync(start, bookmark, ct);
        return start.Task;
    }

    private bool CanProposeBaseline => baselineCheckStatus is { State: BaselineCheckState.Recorded, MeasurementAvailable: true, Passed: false,
        ReceiptConfirmed: true, CanonicalConfirmed: true, ProjectionConfirmed: true } &&
        baselineRecovery is not null && baselineCheckReceipt is not null && Execution(CodingRole.Proposer) is { Copilot: null, Claude: null };

    private async Task<IReadOnlyList<RecordedEvent>> ReconcileProposalBaselineAsync(CancellationToken ct)
    {
        await ReconcileInspectionAsync(ct).ConfigureAwait(false);
        var records = await ReplaySession.ReadCanonicalAsync(store!, ct).ConfigureAwait(false);
        await RequireOriginalFailedCheckAsync(records, ct).ConfigureAwait(false);
        return records;
    }

    private async Task RequireOriginalFailedCheckAsync(IReadOnlyList<RecordedEvent> records, CancellationToken ct)
    {
        var measurement = baselineRecovery!.Recovery.Measurement;
        var source = BaselineImporter!;
        var artifact = source.Recorded.Event.Payload.GetProperty("Artifact");
        var registered = new Artifact(source.Source.ArtifactId, artifact.GetProperty("path").GetString(), source.Source.Digest);
        var evidence = await store!.ReadEvidenceAsync(measurement.Id, ct).ConfigureAwait(false);
        BaselineCheckEvidence.RequireCanonical(measurement, registered, baselineCheckReceipt!, records, evidence);
        BaselineCheckEvidence.RequireProjection(measurement, records, Workspace);
        if (measurement.Passed || records.Count(record => record.Event.Kind == SceneKind.CheckRecorded) != 1)
            throw new InvalidDataException("The original failed baseline check changed.");
    }

    private async Task CompleteBaselineProposalAsync(TaskCompletionSource<BaselineProposalStatus> completion,
        EvidenceReadSnapshot bookmark, CancellationToken ct)
    {
        var stage = BaselineProposalState.VerifyingBaseline;
        var status = new BaselineProposalStatus(stage);
        var started = false;
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
            SetBaselineProposal(status); cancellation.Token.ThrowIfCancellationRequested();
            if (!bookmark.Available || bookmark.Overflowed) throw new InvalidDataException("Host observation coverage is unavailable.");
            var before = await ReconcileProposalBaselineAsync(cancellation.Token).ConfigureAwait(false);
            var session = codingSessions[CodingRole.Proposer];
            BaselineProposalEvidence.RequireUntouched(before, session);
            var head = (await store!.ListDecisionsAsync(null, cancellation.Token).ConfigureAwait(false)).Single(item => item.Key == "import.checkpoint").Head.Id;
            stage = BaselineProposalState.Proposing; status = status with { State = stage }; SetBaselineProposal(status);
            Task<LiveCodingExecution> execution;
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                started = true;
                execution = ExecuteCodingAsync(CodingRole.Proposer, cancellation.Token, baselineRecovery!.Recovery.Measurement.Id, BaselineImporter!.Source.ArtifactId);
            }
            var facts = await execution.ConfigureAwait(false);
            status = status with { Proposer = facts.Copilot, ProposerCli = facts.Claude }; SetBaselineProposal(status);
            cancellation.Token.ThrowIfCancellationRequested(); BaselineEvidence.RequireExecution(facts);
            if (facts.Copilot is { EvidenceRead: not CodingEvidenceReadState.ConfirmedBeforeProposal })
                throw new InvalidDataException("Native evidence completion before proposal was not confirmed.");
            stage = BaselineProposalState.VerifyingProposal; status = status with { State = stage }; SetBaselineProposal(status);
            BaselineProposalEvidence.RequireHostReads(bookmark, host!.EvidenceReads, Workspace, session,
                baselineRecovery!.Recovery.Measurement.Id, BaselineImporter!.Source.ArtifactId);
            status = status with { HostResponseBuilt = true }; SetBaselineProposal(status);
            var after = await ReconcileProposalBaselineAsync(cancellation.Token).ConfigureAwait(false);
            var candidate = BaselineProposalEvidence.RequireCandidate(before, after, Workspace, session, head, baselineRecovery.Recovery.Measurement.Id, Harness, facts.Claude);
            lock (sync) baselineProposal = candidate;
            status = status with { CanonicalConfirmed = true }; SetBaselineProposal(status);
            BaselineProposalEvidence.RequireProjection(after, Workspace, candidate);
            lock (sync) baselineProposalRecords = Array.AsReadOnly(after.ToArray());
            status = status with { ProjectionConfirmed = true }; SetBaselineProposal(status);
            if (!await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false)) throw new IOException("Proposal presentation refresh was unavailable.");
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                ledger.SelectPendingProposal(candidate.Event.Payload.GetProperty("Revision").GetProperty("id").GetString()!);
                baselineProposalStatus = status with { State = BaselineProposalState.AwaitingHumanReview };
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            SetBaselineProposal(status with { State = BaselineProposalState.Unconfirmed, StoppedAt = stage,
                Proposer = started ? Execution(CodingRole.Proposer).Copilot ?? status.Proposer : null,
                ProposerCli = started ? Execution(CodingRole.Proposer).Claude ?? status.ProposerCli : null });
        }
        catch (Exception error) { completion.TrySetException(error); return; }
        completion.TrySetResult(BaselineProposalStatus);
    }

    private void SetBaselineProposal(BaselineProposalStatus status)
    { lock (sync) baselineProposalStatus = closed ? status with { State = BaselineProposalState.Closed } : status; }
}
