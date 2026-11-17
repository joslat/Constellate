using System.Security.Cryptography;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;

namespace Constellate.App;

/// <summary>Private snapshot/receipt associations, admitted only after successful canonical host receipts.</summary>
internal sealed class BaselineSourceVersions(string runDirectory)
{
    private readonly object sync = new();
    private readonly Dictionary<string, BaselineSourceVersion> versions = new(StringComparer.Ordinal);

    internal async Task<RecordedEvent> RecordAsync(CodingRole role, LiveSourceObservation source,
        Func<Task<RecordedEvent>> post)
    {
        RequireShape(role, source);
        var receipt = await post().ConfigureAwait(false);
        Confirm(role, source, receipt);
        return receipt;
    }

    internal void Confirm(CodingRole role, LiveSourceObservation source, RecordedEvent receipt)
    {
        RequireShape(role, source);
        RequireReceipt(source.Event, receipt);
        var version = new BaselineSourceVersion(role, source, receipt);
        lock (sync)
        {
            if (versions.TryGetValue(source.Event.SourceId, out var existing) &&
                (existing.Source != source || existing.Recorded.Receipt != receipt.Receipt))
                throw new InvalidDataException("A source identity changed its retained association.");
            versions[source.Event.SourceId] = version;
        }
    }

    internal async Task<IReadOnlyList<BaselineSourceVersion>> ReconcileAsync(IReadOnlyList<RecordedEvent> records,
        IReadOnlySet<CodingRole> roles, CancellationToken ct)
    {
        BaselineSourceVersion[] snapshot;
        lock (sync) snapshot = versions.Values.Where(version => roles.Contains(version.Role)).OrderBy(version => version.Recorded.Event.Seq).ToArray();
        var canonicalFiles = records.Where(record => record.Metadata.Projection == ProjectionDisposition.Applied &&
            record.Event.Kind == SceneKind.FileWritten).ToArray();
        // All authoritative files in this private first stage must have an original source callback association.
        if (canonicalFiles.Length != snapshot.Length) throw new InvalidDataException("The canonical source associations are incomplete.");
        foreach (var version in snapshot)
        {
            ct.ThrowIfCancellationRequested(); RequireShape(version.Role, version.Source);
            var matches = canonicalFiles.Where(record => record.Event.SourceId == version.Source.Event.SourceId).ToArray();
            if (matches.Length != 1 || matches[0].Receipt != version.Recorded.Receipt)
                throw new InvalidDataException("The exact source receipt was not retained canonically.");
            RequireReceipt(version.Source.Event, matches[0]);
            var path = version.Source.SnapshotPath;
            LiveWorkspaceOptions.RequireRealDirectory(Path.GetDirectoryName(path)!);
            var file = new FileInfo(path);
            if (!file.Exists || file.Length is < 1 or > 1_048_576 || (file.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("The exact retained source snapshot is unavailable.");
            await using var input = File.OpenRead(path);
            var digest = "sha256:" + Convert.ToHexStringLower(await SHA256.HashDataAsync(input, ct).ConfigureAwait(false));
            if (digest != version.Source.Digest) throw new InvalidDataException("The retained source bytes changed.");
        }
        return Array.AsReadOnly(snapshot);
    }

    private void RequireShape(CodingRole role, LiveSourceObservation source)
    {
        var observed = source.Event;
        if (role is not (CodingRole.Importer or CodingRole.Control or CodingRole.Fixer) || observed.Kind != SceneKind.FileWritten ||
            observed.How != Observed.Observed || observed.Seq != 0 || !SceneEventValidation.ValidatePayload(observed) ||
            observed.Payload.GetProperty("Artifact").ValueKind != System.Text.Json.JsonValueKind.Object)
            throw new InvalidDataException("The source callback has no fixed file association.");
        var file = observed.Payload.GetProperty("Artifact");
        if (file.GetProperty("id").GetString() != source.ArtifactId || file.GetProperty("digest").GetString() != source.Digest ||
            file.GetProperty("path").GetString() != (role == CodingRole.Control ? "SummaryExport.cs" : "ImportBatch.cs") ||
            source.Digest.Length != 71 || !source.Digest.StartsWith("sha256:", StringComparison.Ordinal) ||
            source.Digest[7..].Any(character => !char.IsAsciiHexDigitLower(character)) || !Path.IsPathFullyQualified(source.SnapshotPath))
            throw new InvalidDataException("The immutable source fields did not match their original observation.");
        var relative = Path.GetRelativePath(Path.Combine(runDirectory, "coding"), source.SnapshotPath);
        if (Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidDataException("The snapshot is outside this owned coding run.");
    }

    internal static void RequireReceipt(SceneEvent expected, RecordedEvent actual)
    {
        if (actual?.Receipt is null || actual.Event is null || actual.Metadata is null || actual.Receipt.Seq <= 0 ||
            actual.Event.Seq != actual.Receipt.Seq || actual.Event.SourceId != expected.SourceId || actual.Receipt.SourceId != expected.SourceId ||
            actual.Receipt.Workspace != expected.Workspace || string.IsNullOrWhiteSpace(actual.Receipt.Id) ||
            actual.Metadata.Projection != ProjectionDisposition.Applied || actual.Event.How != Observed.Observed ||
            SceneEventJson.CanonicalContent(expected, Observed.Observed) != SceneEventJson.CanonicalContent(actual.Event, Observed.Observed))
            throw new InvalidDataException("The actual receipt did not confirm the exact source observation.");
    }
}
