using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

public enum FixedSourceGenerationState { NotStarted, VerifyingApproval, Generating, VerifyingSource, AwaitingFixedSourceInspection, Unconfirmed, Closed }
/// <summary>Independent scalar observations only; words, source, paths and identities remain private.</summary>
public sealed record FixedSourceGenerationStatus(FixedSourceGenerationState State, FixedSourceGenerationState? StoppedAt = null,
    CodingExecutionFacts? Fixer = null, int? Versions = null, bool? CanonicalConfirmed = null,
    bool? ProjectionConfirmed = null, bool? StaleConfirmed = null, ClaudeCodingFacts? FixerCli = null)
{
    public string SourceConsumption => "not reported";
    public string ClientReceipt => "not reported";
    public string ModelUse => "not reported";
    public string DurableReadProof => "not reported";
}

public sealed partial class LiveWorkspaceSession
{
    private Task<FixedSourceGenerationStatus>? fixedSourceTask;
    private FixedSourceGenerationStatus fixedSourceStatus = new(FixedSourceGenerationState.NotStarted);
    private IReadOnlyList<BaselineSourceVersion> fixedSources = [];
    private FixedGenerationEvidence? fixedGenerationEvidence;
    internal IReadOnlyList<BaselineSourceVersion> FixedSources { get { lock (sync) return fixedSources; } }
    internal BaselineSourceVersion? FixedImporter => FixedSources.LastOrDefault();
    public FixedSourceGenerationStatus FixedSourceStatus
    { get { lock (sync) return closed && fixedSourceTask is not null ? fixedSourceStatus with { State = FixedSourceGenerationState.Closed } : fixedSourceStatus; } }

    /// <summary>Generates through the untouched original Fixer after an observed exact composer approval. Executes no source bytes.</summary>
    public Task<FixedSourceGenerationStatus> GenerateFixedSourceOnceAsync(CancellationToken ct = default)
    {
        TaskCompletionSource<FixedSourceGenerationStatus> start;
        FixedSourceApproval observed;
        lock (sync)
        {
            if (fixedSourceTask is not null) return fixedSourceTask;
            ObjectDisposedException.ThrowIf(closed, this);
            RequireSourceWorkflowAdmission();
            observed = RequireObservedFixerApproval();
            start = new(TaskCreationOptions.RunContinuationsAsynchronously); fixedSourceTask = start.Task;
        }
        _ = CompleteFixedSourceAsync(start, observed, ct);
        return start.Task;
    }

    private FixedSourceApproval RequireObservedFixerApproval()
    {
        if (baselineProposalStatus.State != BaselineProposalState.AwaitingHumanReview || baselineProposal is null || baselineProposalRecords is null ||
            Execution(CodingRole.Fixer) is not { Copilot: null, Claude: null })
            throw new InvalidOperationException("The retained proposal's composer approval and untouched original Fixer are required.");
        // This verified private copy admits no work from UI mutation or a queued presentation update.
        // Fresh canonical/head/source/check validation still precedes the original send.
        try { return FixedSourceEvidence.RequireApproval(baselineProposalRecords, baselineProposal, ledger!.CanonicalSnapshot, Workspace, codingSessions[CodingRole.Fixer], Harness); }
        catch (Exception error) when (error is not OutOfMemoryException)
        { throw new InvalidOperationException("The retained proposal's canonical composer approval has not been observed."); }
    }

    private async Task<(IReadOnlyList<RecordedEvent> Records, IReadOnlyList<BaselineSourceVersion> Sources)> ReconcileFixedSourceAsync(
        FixedSourceApproval expected, CancellationToken ct)
    {
        var records = await ReplaySession.ReadCanonicalAsync(store!, ct).ConfigureAwait(false);
        return (records, await ReconcileFixedSourceAsync(expected, records, ct).ConfigureAwait(false));
    }

    private async Task<IReadOnlyList<BaselineSourceVersion>> ReconcileFixedSourceAsync(FixedSourceApproval expected,
        IReadOnlyList<RecordedEvent> records, CancellationToken ct)
    {
        var approval = FixedSourceEvidence.RequireApproval(baselineProposalRecords!, baselineProposal!, records, Workspace, codingSessions[CodingRole.Fixer], Harness);
        if (approval.Revision != expected.Revision || approval.Words != expected.Words || approval.Previous != expected.Previous ||
            approval.Approval.Receipt != expected.Approval.Receipt || approval.Capture.Receipt != expected.Capture.Receipt ||
            SceneEventJson.Serialize(approval.Approval.Event) != SceneEventJson.Serialize(expected.Approval.Event) ||
            SceneEventJson.Serialize(approval.Capture.Event) != SceneEventJson.Serialize(expected.Capture.Event))
            throw new InvalidDataException("The admitted approval identity changed.");
        FixedSourceEvidence.RequireHeads(await store!.ListDecisionsAsync(null, ct).ConfigureAwait(false), approval, baselineProposalRecords!, Workspace);
        var sources = await sourceVersions.ReconcileAsync(records, new HashSet<CodingRole> { CodingRole.Importer, CodingRole.Control, CodingRole.Fixer }, ct).ConfigureAwait(false);
        if (!sources.Where(version => version.Role != CodingRole.Fixer).SequenceEqual(BaselineSources))
            throw new InvalidDataException("The original baseline or control versions changed.");
        await RequireOriginalFailedCheckAsync(records, ct).ConfigureAwait(false);
        return sources;
    }

    private async Task CompleteFixedSourceAsync(TaskCompletionSource<FixedSourceGenerationStatus> completion, FixedSourceApproval approval, CancellationToken ct)
    {
        var stage = FixedSourceGenerationState.VerifyingApproval;
        var status = new FixedSourceGenerationStatus(stage); var started = false;
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
            SetFixedSource(status); cancellation.Token.ThrowIfCancellationRequested();
            var before = await ReconcileFixedSourceAsync(approval, cancellation.Token).ConfigureAwait(false);
            var session = codingSessions[CodingRole.Fixer];
            BaselineProposalEvidence.RequireUntouched(before.Records, session);
            if (before.Sources.Any(version => version.Role == CodingRole.Fixer)) throw new InvalidDataException("The original Fixer already has source.");
            stage = FixedSourceGenerationState.Generating; status = status with { State = stage }; SetFixedSource(status);
            Task<LiveCodingExecution> execution;
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                started = true; execution = ExecuteCodingAsync(CodingRole.Fixer, cancellation.Token);
            }
            var facts = await execution.ConfigureAwait(false);
            status = status with { Fixer = facts.Copilot, FixerCli = facts.Claude }; SetFixedSource(status);
            cancellation.Token.ThrowIfCancellationRequested(); BaselineEvidence.RequireExecution(facts);
            stage = FixedSourceGenerationState.VerifyingSource; status = status with { State = stage }; SetFixedSource(status);
            var after = await ReconcileFixedSourceAsync(approval, cancellation.Token).ConfigureAwait(false);
            FixedSourceEvidence.RequireWrites(before.Records, after.Records, Workspace, session, approval, after.Sources, BaselineImporter!.Source.ArtifactId, Harness, facts.Claude);
            status = status with { CanonicalConfirmed = true }; SetFixedSource(status);
            var stale = await store!.FindStaleAsync("import.checkpoint", cancellation.Token).ConfigureAwait(false);
            FixedSourceEvidence.RequireProjectionAndStale(after.Records, Workspace, approval, after.Sources, BaselineSources,
                codingSessions[CodingRole.Importer], codingSessions[CodingRole.Control], codingSessions[CodingRole.Proposer], session, stale);
            status = status with { ProjectionConfirmed = true, StaleConfirmed = true }; SetFixedSource(status);
            if (!await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false)) throw new IOException("Fixed source presentation refresh was unavailable.");
            lock (sync)
            {
                cancellation.Token.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
                fixedSources = Array.AsReadOnly(after.Sources.Where(version => version.Role == CodingRole.Fixer).ToArray());
                fixedGenerationEvidence = new(approval, Array.AsReadOnly(before.Records.ToArray()), Array.AsReadOnly(after.Records.ToArray()));
                fixedSourceStatus = status with { State = FixedSourceGenerationState.AwaitingFixedSourceInspection, Versions = fixedSources.Count };
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            SetFixedSource(status with { State = FixedSourceGenerationState.Unconfirmed, StoppedAt = stage,
                Fixer = started ? Execution(CodingRole.Fixer).Copilot ?? status.Fixer : null,
                FixerCli = started ? Execution(CodingRole.Fixer).Claude ?? status.FixerCli : null });
        }
        catch (Exception error) { completion.TrySetException(error); return; }
        completion.TrySetResult(FixedSourceStatus);
    }

    private void SetFixedSource(FixedSourceGenerationStatus status)
    { lock (sync) fixedSourceStatus = closed ? status with { State = FixedSourceGenerationState.Closed } : status; }
}
