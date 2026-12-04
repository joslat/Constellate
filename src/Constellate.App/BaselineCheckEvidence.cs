using System.Security.Cryptography;
using CheckpointLab;
using Constellate.Checks;
using Constellate.Contracts;

namespace Constellate.App;

internal static class BaselineCheckEvidence
{
    internal static async Task<byte[]> VerifiedBytesAsync(string path, string digest, string parent, CancellationToken ct)
    {
        RequireWithin(path, parent);
        LiveWorkspaceOptions.RequireRealDirectory(Path.GetDirectoryName(path)!);
        var file = new FileInfo(path);
        if (!file.Exists || file.Length is < 1 or > 1_048_576 || (file.Attributes & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("The inspected source snapshot is unavailable.");
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        if (input.Length is < 1 or > 1_048_576) throw new InvalidDataException("The inspected source snapshot is unavailable.");
        var bytes = new byte[(int)input.Length];
        await input.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
        if (await input.ReadAsync(new byte[1], ct).ConfigureAwait(false) != 0 ||
            "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes)) != digest)
            throw new InvalidDataException("The exact inspected bytes changed.");
        return bytes;
    }

    internal static async Task RequireResultAsync(SourceRecoveryResult result, SourceArtifact importer, SourceArtifact control,
        string ownedDirectory, CancellationToken ct)
    {
        var measured = result.Recovery.Measurement;
        var exported = result.Recovery.Exporter;
        RequireWithin(result.RunDirectory, ownedDirectory); LiveWorkspaceOptions.RequireRealDirectory(result.RunDirectory);
        if (measured.Artifact.Id != importer.Id || measured.Artifact.Digest != importer.Digest ||
            exported.Id != control.Id || exported.Digest != control.Digest || measured.FaultRow != 17 || measured.Boundary != "before" ||
            result.Recovery.InterruptedExitCode != RecoveryExperiment.InterruptedExitCode || result.Recovery.ResumedExitCode != 0 ||
            result.InterruptedProcessId <= 0 || result.ResumedProcessId <= 0 || result.InterruptedProcessId == result.ResumedProcessId ||
            measured.Artifact.Path != Path.Combine(result.RunDirectory, "ImportBatch.cs") || exported.Path != Path.Combine(result.RunDirectory, "SummaryExport.cs"))
            throw new InvalidDataException("The runner result does not identify the inspected baseline experiment.");
        CheckRecorder.CreateCheckEvent(measured, "validation", HarnessId.Copilot);
        await VerifiedBytesAsync(measured.Artifact.Path, importer.Digest, result.RunDirectory, ct).ConfigureAwait(false);
        await VerifiedBytesAsync(exported.Path, control.Digest, result.RunDirectory, ct).ConfigureAwait(false);
        var assembly = Path.Combine(result.RunDirectory, "output", "ObservedRecovery.dll");
        RequireWithin(assembly, result.RunDirectory); LiveWorkspaceOptions.RequireRealDirectory(Path.GetDirectoryName(assembly)!);
        if ((File.GetAttributes(assembly) & FileAttributes.ReparsePoint) != 0) throw new IOException("The tested assembly is redirected.");
        await using var input = File.OpenRead(assembly);
        if ("sha256:" + Convert.ToHexStringLower(await SHA256.HashDataAsync(input, ct).ConfigureAwait(false)) != result.AssemblyDigest)
            throw new InvalidDataException("The tested assembly changed.");
    }

    internal static void RequireCanonical(RecoveryMeasurement measurement, Artifact registered, RecordedEvent receipt,
        IReadOnlyList<RecordedEvent> canonical, Evidence evidence)
    {
        var matching = canonical.Where(item => item.Event.SourceId == receipt.Event.SourceId).ToArray();
        if (matching.Length != 1 || matching[0].Receipt != receipt.Receipt || matching[0].Metadata.Projection != ProjectionDisposition.Applied ||
            matching[0].Event.How != Observed.Observed || receipt.Event.How != Observed.Observed ||
            SceneEventJson.CanonicalContent(matching[0].Event, Observed.Observed) != SceneEventJson.CanonicalContent(receipt.Event, Observed.Observed) ||
            evidence.Artifact != registered || evidence.Check.Id != measurement.Id || evidence.Check.Passed != measurement.Passed ||
            evidence.Check.RowCount != measurement.RowCount || evidence.Check.FaultRow != 17 || evidence.Check.Boundary != "before" ||
            evidence.Check.At != measurement.At || evidence.Check.Missing is null || !evidence.Check.Missing.SequenceEqual(measurement.Missing))
            throw new InvalidDataException("Canonical check evidence did not match the measured receipt.");
    }

    internal static void RequireProjection(RecoveryMeasurement measurement, IReadOnlyList<RecordedEvent> canonical, string workspace)
    {
        var document = ReplayDocument.Connected(workspace, canonical.ToArray());
        var scene = document.At(document.LastSequence);
        if (!scene.Checks.TryGetValue(measurement.Id, out var check) || check.Artifact != measurement.Artifact.Id ||
            check.Passed != measurement.Passed || check.Rows != measurement.RowCount || check.Missing is null ||
            !check.Missing.SequenceEqual(measurement.Missing) || check.FaultRow != 17 || check.Boundary != "before" || check.At != measurement.At)
            throw new InvalidDataException("Pure check presentation differs from canonical evidence.");
    }

    private static void RequireWithin(string path, string parent)
    {
        if (!Path.IsPathFullyQualified(path)) throw new InvalidDataException("An owned absolute path is required.");
        var relative = Path.GetRelativePath(parent, path);
        if (Path.IsPathRooted(relative) || relative is ".." or "." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidDataException("The runner path is outside this owned check.");
    }
}
