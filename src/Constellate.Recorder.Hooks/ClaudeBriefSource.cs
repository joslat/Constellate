using System.Globalization;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Read-only access to bytes from a canonical owned Claude file observation.</summary>
public static class ClaudeBriefSource
{
    public static async Task<byte[]?> ReadAsync(string runsRoot, string checkout, RecordedEvent record, string artifactId,
        CancellationToken ct)
    {
        var observation = record.Event;
        if (record.Metadata.Projection != ProjectionDisposition.Applied || observation is not
            { Kind: SceneKind.FileWritten, Harness: HarnessId.ClaudeCode, How: Observed.Observed, Session: not null, Seq: > 0 } ||
            record.Receipt.Seq != observation.Seq || record.Receipt.SourceId != observation.SourceId ||
            record.Receipt.Workspace != observation.Workspace ||
            !observation.SourceId.StartsWith("cli:file:", StringComparison.Ordinal) ||
            observation.Payload.ValueKind != JsonValueKind.Object ||
            !observation.Payload.TryGetProperty("Artifact", out var artifact) || artifact.ValueKind != JsonValueKind.Object)
            return null;
        var identity = observation.SourceId["cli:file:".Length..];
        var digest = GetText(artifact, "digest");
        var path = GetText(artifact, "path");
        if (identity.Length != 64 || !identity.All(char.IsAsciiHexDigitLower) ||
            string.IsNullOrEmpty(path) || !SceneEventValidation.IsFullSha256Digest(digest) || GetText(artifact, "id") != artifactId ||
            artifactId != $"claude:{identity}:{digest}" || !Directory.Exists(runsRoot))
            return null;
        StandardCliLaunch.RealPath(runsRoot);
        foreach (var liveRun in Directory.EnumerateDirectories(runsRoot, "run-*"))
        {
            ct.ThrowIfCancellationRequested();
            if (!IsRun(liveRun, "run-")) continue;
            var briefs = Path.Combine(liveRun, "owned-briefs");
            if (!Directory.Exists(briefs)) continue;
            try
            {
                StandardCliLaunch.RealPath(briefs);
                foreach (var run in Directory.EnumerateDirectories(briefs, "standard-cli-*"))
                {
                    ct.ThrowIfCancellationRequested();
                    if (!IsRun(run, "standard-cli-")) continue;
                    var bytes = await ReadFromRunAsync(run, checkout, observation, identity, path, digest!, ct)
                        .ConfigureAwait(false);
                    if (bytes is not null) return bytes;
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException) { }
        }
        return null;
    }

    private static async Task<byte[]?> ReadFromRunAsync(string run, string checkout, SceneEvent observation,
        string identity, string path, string digest, CancellationToken ct)
    {
        try
        {
            var journalPath = Path.Combine(run, "cli-recording", "manifest.json");
            if (!File.Exists(journalPath)) return null;
            var journal = CliOutboxJournal.Read<CliOutboxManifest>(
                await ClaudeFileCaptureFiles.ReadPrivateAsync(journalPath, 16384, ct).ConfigureAwait(false));
            if (journal.Version != 1 || journal.Workspace != observation.Workspace || journal.Session != observation.Session ||
                journal.Run != Path.GetFileName(run) || string.IsNullOrWhiteSpace(journal.Directory) ||
                !ClaudeFileCaptureFiles.Same(journal.Directory, run))
                return null;
            var capture = Path.Combine(run, "file-capture");
            var config = await ClaudeFileCaptureFiles.ConfigurationAsync(Path.Combine(capture, "capture.json"), ct).ConfigureAwait(false);
            if (config.Run != journal.Run || !ClaudeFileCaptureFiles.Same(config.Checkout, checkout)) return null;
            var boundaries = Path.Combine(capture, "boundaries");
            ClaudeSubagentHookFiles.RequireDirectory(boundaries);
            foreach (var descriptor in Directory.EnumerateFiles(boundaries, "*.json").Take(ClaudeFileCaptureFiles.MaxBoundaries))
            {
                ct.ThrowIfCancellationRequested();
                var row = CliOutboxJournal.Read<ClaudeFileBoundary>(
                    await ClaudeFileCaptureFiles.ReadPrivateAsync(descriptor, 8 * ClaudeFileCaptureFiles.MaxVersionBytes, ct).ConfigureAwait(false));
                if (row is not { Version: 1, Phase: "post", Exists: true, EnvironmentCleared: true, Tool: "Write" or "Edit" } ||
                    row.Run != journal.Run || row.Digest != digest || row.Path != path || row.Ordinal is < 1 or > ClaudeFileCaptureFiles.MaxBoundaries ||
                    CliEventRecorder.Hash(row.Run + "\0" + row.NativeSession + "\0" + row.Call) != identity)
                    continue;
                var stem = row.Ordinal.ToString("D8", CultureInfo.InvariantCulture);
                if (Path.GetFileName(descriptor) != stem + ".json" || row.Snapshot != stem + ".bytes") return null;
                var bytes = await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(boundaries, row.Snapshot),
                    ClaudeFileCaptureFiles.MaxVersionBytes, ct).ConfigureAwait(false);
                return ClaudeFileCaptureFiles.Digest(bytes) == digest ? bytes : null;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or ArgumentException) { }
        return null;
    }

    private static bool IsRun(string path, string prefix)
    {
        var name = Path.GetFileName(path);
        return name.StartsWith(prefix, StringComparison.Ordinal) && Guid.TryParseExact(name[prefix.Length..], "N", out _);
    }

    private static string? GetText(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
