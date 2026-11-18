using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>Opt-in local cohort entry. The actual route cannot select a controlled coding adapter.</summary>
public static class LiveCohortRun
{
    public static Task<int> RunAsync(LiveWorkspaceOptions options, bool allowActualModel, TextWriter output, CancellationToken ct = default)
    {
        Validate(options, allowActualModel);
        return RunCoreAsync(options, output, LiveWorkspaceSession.CreateCodingOwner, false, ct);
    }

    internal static Task<int> RunControlledAsync(LiveWorkspaceOptions options, TextWriter output,
        Func<LiveCodingInputs, ILiveCodingOwner> codingFactory, CancellationToken ct)
    {
        Validate(options, true);
        return RunCoreAsync(options, output, codingFactory, true, ct);
    }

    private static void Validate(LiveWorkspaceOptions options, bool allowActualModel)
    {
        if (!allowActualModel || options.Harness != HarnessId.ClaudeCode || options.WorkspacePath is not null ||
            options.RunRoot is null || !Path.IsPathFullyQualified(options.RunRoot) || options.RelateBinaryPath is null || !Path.IsPathFullyQualified(options.RelateBinaryPath))
            throw new ArgumentException("The actual cohort requires explicit model opt-in and fresh private Claude state.");
        _ = options.Validate(); // Resolve all trusted files before creating directories or opening a process.
    }

    private static async Task<int> RunCoreAsync(LiveWorkspaceOptions options, TextWriter output,
        Func<LiveCodingInputs, ILiveCodingOwner> codingFactory, bool controlled, CancellationToken ct)
    {
        LiveWorkspaceSession? owner = null; LiveCohortControl? control = null;
        string? failureType = null; var finalEvidenceSaved = false;
        var outcome = "unconfirmed"; var exit = 1; var disposalReturned = false; var closeConfirmed = false;
        try
        {
            ct.ThrowIfCancellationRequested();
            Directory.CreateDirectory(options.RunRoot!); LiveWorkspaceOptions.RequireRealDirectory(options.RunRoot!);
            var privateRoot = Path.Combine(options.RunRoot!, "cohort-" + Guid.NewGuid().ToString("N"));
            LiveCohortControl.CreatePrivate(privateRoot);
            owner = await LiveWorkspaceSession.OpenAsync(options with { RunRoot = privateRoot }, action => action(), codingFactory, ct).ConfigureAwait(false);
            if (!owner.Status.Ready) throw new InvalidDataException("Cohort startup is unavailable.");
            control = new(owner.RunDirectory);
            await owner.RunCohortAsync(control, controlled, ct).ConfigureAwait(false);
            outcome = "completed"; exit = 0;
        }
        catch (CohortNonStoryException) { outcome = "non-story"; failureType = nameof(CohortNonStoryException); }
        catch (OperationCanceledException error) when (ct.IsCancellationRequested) { outcome = "cancelled"; exit = 130; failureType = error.GetType().Name; }
        catch (Exception error) when (error is not OutOfMemoryException) { outcome = "unconfirmed"; failureType = error.GetType().Name; }
        finally
        {
            try
            {
                if (owner is not null && control is not null)
                    try
                    {
                        await owner.SaveCohortEvidenceAsync(control, "final", controlled, CancellationToken.None).ConfigureAwait(false);
                        finalEvidenceSaved = true;
                    }
                    catch (Exception error) when (error is not OutOfMemoryException) { outcome = "unconfirmed"; exit = 1; failureType ??= error.GetType().Name; }
            }
            finally
            {
                // Even a source/export exception must pass through the original whole-owner close.
                try
                {
                    if (owner is not null)
                    {
                        try { await owner.DisposeAsync().ConfigureAwait(false); disposalReturned = true; }
                        catch (Exception error) when (error is not OutOfMemoryException) { outcome = "cleanup-unconfirmed"; exit = 1; failureType ??= error.GetType().Name; }
                        closeConfirmed = owner.Status.CloseConfirmed(disposalReturned);
                        if (!closeConfirmed) { outcome = "cleanup-unconfirmed"; exit = 1; }
                    }
                }
                finally
                {
                    if (control is not null)
                    {
                        var validated = false; var handlesClosed = false;
                        try { await control.ValidateAsync(null, CancellationToken.None).ConfigureAwait(false); validated = true; }
                        catch (Exception error) when (error is not OutOfMemoryException) { outcome = "unconfirmed"; exit = 1; failureType ??= error.GetType().Name; }
                        finally
                        {
                            try { await control.DisposeAsync().ConfigureAwait(false); handlesClosed = true; }
                            catch (Exception error) when (error is not OutOfMemoryException) { outcome = "cleanup-unconfirmed"; exit = 1; failureType ??= error.GetType().Name; }
                            finally
                            {
                                // This final record follows settlement of every original owner and command handle.
                                try
                                {
                                    await control.WriteAsync("closure.json", new { Outcome = outcome, Stage = control.Stage, FailureType = failureType,
                                        FinalEvidenceSaved = finalEvidenceSaved, DisposalReturned = disposalReturned, CloseConfirmed = closeConfirmed,
                                        CommandHandlesClosed = handlesClosed, CommandsValidatedBeforeClose = validated, RelateProcessId = owner?.ProcessId,
                                        Closed = owner?.Status, Commands = control.Receipts }, CancellationToken.None).ConfigureAwait(false);
                                }
                                catch (Exception error) when (error is not OutOfMemoryException)
                                { if (outcome != "cleanup-unconfirmed") outcome = "unconfirmed"; exit = 1; }
                            }
                        }
                    }
                }
            }
        }
        // Fixed scalar report only. Paths, nonces, words, source, registrations and raw provider errors stay private.
        await output.WriteLineAsync(JsonSerializer.Serialize(new { Outcome = outcome, Stage = control?.Stage ?? "startup", UiInitialized = false,
            SourceRun = controlled ? "controlled-synthetic" : "production-Claude-headless", StrictSourceRun = !controlled && exit == 0,
            IndependentHumanOrigin = "not reported", DisposalReturned = disposalReturned, CloseConfirmed = closeConfirmed,
            CanonicalStarts = owner?.Status.Claude?.CanonicalStarts }, SceneEventJson.Options)).ConfigureAwait(false);
        return exit;
    }
}

internal sealed class CohortNonStoryException : IOException { }

public sealed partial class LiveWorkspaceSession
{
    internal async Task RunCohortAsync(LiveCohortControl control, bool controlled, CancellationToken ct)
    {
        await SaveCohortEvidenceAsync(control, "opened", controlled, ct).ConfigureAwait(false);
        await control.WaitAsync("start", null, ct).ConfigureAwait(false);
        await control.ValidateAsync(null, ct).ConfigureAwait(false);
        var baseline = await GenerateBaselineOnceAsync(ct).ConfigureAwait(false);
        await SaveCohortEvidenceAsync(control, "baseline-generated", controlled, ct).ConfigureAwait(false);
        if (baseline.State != BaselineGenerationState.AwaitingSourceInspection) throw new InvalidDataException("Baseline generation is unconfirmed.");
        var baselineInspection = await GetBaselineInspectionAsync(ct).ConfigureAwait(false);
        await SaveCohortInspectionAsync(control, "baseline", baselineInspection.Importer, baselineInspection.Control, ct).ConfigureAwait(false);
        await control.WaitAsync("run-baseline", Digests(baselineInspection.Importer, baselineInspection.Control), ct).ConfigureAwait(false);
        await control.ValidateAsync(null, ct).ConfigureAwait(false);
        await control.RequireSourceCopyAsync("baseline-importer.cs", baselineInspection.Importer.Digest, ct).ConfigureAwait(false);
        await control.RequireSourceCopyAsync("baseline-control.cs", baselineInspection.Control.Digest, ct).ConfigureAwait(false);
        var failed = await RunBaselineCheckAfterInspectionOnceAsync(baselineInspection, ct).ConfigureAwait(false);
        await SaveCohortEvidenceAsync(control, "baseline-checked", controlled, ct).ConfigureAwait(false);
        if (failed.State != BaselineCheckState.Recorded) throw new InvalidDataException("Baseline recording is unconfirmed.");
        if (failed.Passed != false || failed.RowCount != 23 || failed.Missing is null || !failed.Missing.SequenceEqual([17])) throw new CohortNonStoryException();

        await control.WaitAsync("propose", null, ct).ConfigureAwait(false);
        await control.ValidateAsync(null, ct).ConfigureAwait(false);
        var proposal = await ProposeBaselineRevisionOnceAsync(ct).ConfigureAwait(false);
        await SaveCohortEvidenceAsync(control, "proposed", controlled, ct).ConfigureAwait(false);
        if (proposal.State != BaselineProposalState.AwaitingHumanReview || Controller.ComposerCandidate is not { } candidate)
            throw new InvalidDataException("The actual proposal is unavailable.");
        var words = await control.WaitAsync("approve", new Dictionary<string, string> { ["candidate"] = candidate.Id }, ct).ConfigureAwait(false);
        await control.ValidateAsync(null, ct).ConfigureAwait(false);
        var sent = await SendAsync(words!, ct).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        if (!sent.Saved) throw new InvalidDataException("Composer save is unconfirmed.");
        var approval = RequireObservedFixerApproval(); // Existing canonical admission predicate, not Saved alone.
        if (approval.Words != words) throw new InvalidDataException("Canonical composer text differs from trusted local input.");
        await control.WriteAsync("evidence/approval.json", new { TrustedLocalText = true, CanonicalMatch = true,
            IndependentHumanOrigin = "not reported", TextDigest = LiveCohortControl.Digest(Encoding.UTF8.GetBytes(words!)),
            approval.Revision, approval.Previous, Capture = approval.Capture, Approval = approval.Approval }, ct).ConfigureAwait(false);
        await SaveCohortEvidenceAsync(control, "approved", controlled, ct).ConfigureAwait(false);

        // A second explicit command is required. Receiving words never automatically sends the Fixer task.
        await control.WaitAsync("fix", new Dictionary<string, string> { ["revision"] = approval.Revision }, ct).ConfigureAwait(false);
        await control.ValidateAsync(null, ct).ConfigureAwait(false);
        var fixedSource = await GenerateFixedSourceOnceAsync(ct).ConfigureAwait(false);
        await SaveCohortEvidenceAsync(control, "fixed-generated", controlled, ct).ConfigureAwait(false);
        if (fixedSource.State != FixedSourceGenerationState.AwaitingFixedSourceInspection) throw new InvalidDataException("Fixed source generation is unconfirmed.");
        var fixedInspection = await GetFixedSourceInspectionAsync(ct).ConfigureAwait(false);
        await SaveCohortInspectionAsync(control, "fixed", fixedInspection.Importer, fixedInspection.Control, ct).ConfigureAwait(false);
        await control.WaitAsync("run-fixed", Digests(fixedInspection.Importer, fixedInspection.Control), ct).ConfigureAwait(false);
        await control.ValidateAsync(null, ct).ConfigureAwait(false);
        await control.RequireSourceCopyAsync("fixed-importer.cs", fixedInspection.Importer.Digest, ct).ConfigureAwait(false);
        await control.RequireSourceCopyAsync("fixed-control.cs", fixedInspection.Control.Digest, ct).ConfigureAwait(false);
        var passed = await RunFixedCheckAfterInspectionOnceAsync(fixedInspection, ct).ConfigureAwait(false);
        await SaveCohortEvidenceAsync(control, "fixed-checked", controlled, ct).ConfigureAwait(false);
        if (passed.Recovery.State != BaselineCheckState.Recorded || passed.TraceConfirmed != true || passed.StaleConfirmed != true)
            throw new InvalidDataException("Final recording or provenance is unconfirmed.");
        if (passed.Recovery.Passed != true || passed.Recovery.RowCount != 24 || passed.Recovery.Missing is null || passed.Recovery.Missing.Count != 0)
            throw new CohortNonStoryException();
        await control.ValidateAsync(null, ct).ConfigureAwait(false);
        var check = FixedCheckReceipt!.Event.Payload.GetProperty("Check").GetProperty("id").GetString()!;
        Controller.Select(check, InspectorTab.Inspector);
        await control.WriteAsync("evidence/selected-result.json", new { Check = check, Path = Controller.Scene.Trace(check),
            ReturnedTrace = FixedTrace, Stale = await store!.FindStaleAsync("import.checkpoint", ct).ConfigureAwait(false),
            ProjectedStaleHolders = Controller.Scene.StaleHolders("import.checkpoint") }, ct).ConfigureAwait(false);
    }

    private static Dictionary<string, string> Digests(BaselineInspectionSource importer, BaselineInspectionSource control) =>
        new() { ["importerDigest"] = importer.Digest, ["controlDigest"] = control.Digest };

    private static async Task SaveCohortInspectionAsync(LiveCohortControl control, string phase,
        BaselineInspectionSource importer, BaselineInspectionSource exporter, CancellationToken ct)
    {
        async Task Save(string name, BaselineInspectionSource source)
        {
            var bytes = source.GetVerifiedBytes();
            if (bytes.Length > 4 * 1024 * 1024 || LiveCohortControl.Digest(bytes) != source.Digest)
                throw new InvalidDataException("Inspected source export is unavailable.");
            await control.WriteBytesAsync("evidence/" + phase + "-" + name + ".cs", bytes, ct).ConfigureAwait(false);
        }
        await Save("importer", importer).ConfigureAwait(false); await Save("control", exporter).ConfigureAwait(false);
        await control.WriteAsync("evidence/" + phase + "-inspection.json", new
        {
            Importer = new { importer.ArtifactId, importer.Digest, importer.CanonicalSequence },
            Control = new { exporter.ArtifactId, exporter.Digest, exporter.CanonicalSequence },
            SourceReadProof = "not reported", ExecutionAcknowledged = false
        }, ct).ConfigureAwait(false);
    }

    internal async Task SaveCohortEvidenceAsync(LiveCohortControl control, string phase, bool controlled, CancellationToken ct)
    {
        var records = await ReplaySession.ReadCanonicalAsync(store!, ct).ConfigureAwait(false);
        await control.WriteAsync("evidence/" + phase + ".facts.json", new { SourceRun = controlled ? "controlled-synthetic" : "production-Claude-headless",
            UiInitialized = false, CanonicalExportScope = "Fresh store read; does not confirm an unavailable returned acknowledgement.",
            ProjectedThroughSequence = Controller.Document.LastSequence, CanonicalExportThroughSequence = records.Count == 0 ? 0 : records[^1].Event.Seq,
            SourceVersions = BaselineSources.Concat(FixedSources).Select(version => new { version.Role,
                version.Source.ArtifactId, version.Source.SnapshotPath, version.Source.Digest, CanonicalSequence = version.Recorded.Event.Seq }).ToArray(),
            Status, Baseline = BaselineStatus, BaselineCheck = BaselineCheckStatus, Proposal = BaselineProposalStatus,
            Fixed = FixedSourceStatus, FixedCheck = FixedCheckStatus, BaselineCheckReceipt, FixedCheckReceipt,
            BaselineMeasurement = BaselineRecovery, FixedMeasurement = FixedRecovery, ActualTrace = FixedTrace }, ct).ConfigureAwait(false);
        await control.WriteAsync("evidence/" + phase + ".records.json", records, ct).ConfigureAwait(false);
        await control.WriteBytesAsync("evidence/" + phase + ".events.jsonl", Encoding.UTF8.GetBytes(
            records.Count == 0 ? "" : string.Join('\n', records.Select(record => SceneEventJson.Serialize(record.Event))) + "\n"), ct).ConfigureAwait(false);
    }
}
