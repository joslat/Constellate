using CheckpointLab;
using Constellate.Checks;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class LiveWorkspaceSession
{
    // Shared observations of this concrete E/CheckRecorder sequence, not inspection authority.
    private sealed class RecoveryCheckAttempt
    {
        internal BaselineCheckStatus Status { get; set; } = new(BaselineCheckState.NotStarted);
        internal SourceRecoveryResult? Result { get; set; }
        internal RecordedEvent? Receipt { get; set; }
        internal IReadOnlyList<RecordedEvent>? Canonical { get; set; }
    }

    private static Task<SourceRecoveryResult> RunTrustedRecoveryAsync(SourceArtifact importer, SourceArtifact control,
        string directory, string dotnet, CancellationToken ct) =>
        SourceRecoveryExperiment.RunAsync(importer, control, directory, dotnet, 17, WriteBoundary.Before, ct: ct);

    private async Task RunInspectedRecoveryAsync(RecoveryCheckAttempt attempt, BaselineSourceVersion importerVersion,
        BaselineSourceVersion controlVersion, string directoryPrefix, BaselineRecoveryRunner runner,
        Func<CancellationToken, Task> revalidateAuthority, CancellationToken ct)
    {
        var directory = Path.Combine(RunDirectory, directoryPrefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory); LiveWorkspaceOptions.RequireRealDirectory(directory);
        var importer = new SourceArtifact(importerVersion.Source.ArtifactId, importerVersion.Source.SnapshotPath, importerVersion.Source.Digest);
        var control = new SourceArtifact(controlVersion.Source.ArtifactId, controlVersion.Source.SnapshotPath, controlVersion.Source.Digest);
        SetRecovery(attempt, attempt.Status with { State = BaselineCheckState.Running });
        Task<SourceRecoveryResult> execution;
        lock (sync)
        {
            ct.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this);
            execution = runner(importer, control, directory, dotnetPath, ct);
        }
        var result = await execution.ConfigureAwait(false);
        lock (sync) attempt.Result = result; // Retain the actual return even if later identity/recording checks fail.
        await BaselineCheckEvidence.RequireResultAsync(result, importer, control, directory, ct).ConfigureAwait(false);
        var measurement = result.Recovery.Measurement with { Missing = Array.AsReadOnly(result.Recovery.Measurement.Missing.ToArray()) };
        SetRecovery(attempt, attempt.Status with { MeasurementAvailable = true, Passed = measurement.Passed, RowCount = measurement.RowCount, Missing = measurement.Missing });
        await revalidateAuthority(ct).ConfigureAwait(false);
        SetRecovery(attempt, attempt.Status with { State = BaselineCheckState.Recording });
        var artifact = RegisteredArtifact(importerVersion);
        var receipt = await new CheckRecorder(checkClient!).SubmitAsync(measurement, artifact, Workspace, HarnessId.Copilot, ct).ConfigureAwait(false);
        lock (sync) attempt.Receipt = receipt;
        SetRecovery(attempt, attempt.Status with { ReceiptConfirmed = true });
        var canonical = await ReplaySession.ReadCanonicalAsync(store!, ct).ConfigureAwait(false);
        var evidence = await store!.ReadEvidenceAsync(measurement.Id, ct).ConfigureAwait(false);
        BaselineCheckEvidence.RequireCanonical(measurement, artifact, receipt, canonical, evidence);
        lock (sync) attempt.Canonical = Array.AsReadOnly(canonical.ToArray());
        SetRecovery(attempt, attempt.Status with { CanonicalConfirmed = true });
        BaselineCheckEvidence.RequireProjection(measurement, canonical, Workspace);
        SetRecovery(attempt, attempt.Status with { ProjectionConfirmed = true });
    }

    private static Artifact RegisteredArtifact(BaselineSourceVersion source) => new(source.Source.ArtifactId,
        source.Recorded.Event.Payload.GetProperty("Artifact").GetProperty("path").GetString(), source.Source.Digest);

    private void SetRecovery(RecoveryCheckAttempt attempt, BaselineCheckStatus status)
    { lock (sync) attempt.Status = status; }

    private void UnconfirmRecovery(RecoveryCheckAttempt attempt)
    {
        var status = attempt.Status; var stage = status.State;
        SetRecovery(attempt, status with { State = BaselineCheckState.Unconfirmed, StoppedAt = stage,
            MeasurementAvailable = status.MeasurementAvailable ?? (stage == BaselineCheckState.Running ? false : null) });
    }
}
