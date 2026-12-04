using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;

namespace Constellate.App;

/// <summary>Declared source context, separate from canonical observations and runtime attestation.</summary>
public sealed record RecordedReplaySource(string Commit, string LaunchCommit, string OriginalEventsSha256,
    string AcceptanceProofSha256, IReadOnlyDictionary<string, string> Versions,
    IReadOnlyList<long> SelectedSeq, IReadOnlyList<string> Limitations);
public sealed record RecordedReplayArtifact(string File, string Sha256, string ArtifactId);
public sealed record RecordedReplayContext(string WorkspaceName, IReadOnlyList<TaskBootstrap> Tasks,
    IReadOnlyList<HarnessBootstrap> Harnesses, RecordedReplaySource Source, string EventsSha256,
    IReadOnlyList<RecordedReplayArtifact> Artifacts);

/// <summary>A bounded local package, fully read/validated before opening an isolated replay store.</summary>
internal sealed record RecordedReplayPackage(string Workspace, WorkspaceBootstrap Bootstrap,
    RecordedReplayContext Context, IReadOnlyList<RecordedEvent> Records,
    IReadOnlyDictionary<string, ReadOnlyMemory<byte>> SourceFiles)
{
    private const int MaxManifestBytes = 131_072, MaxEventsBytes = 16_777_216, MaxArtifactBytes = 1_048_576, MaxRecords = 10_000;

    internal static async Task<RecordedReplayPackage> LoadAsync(string manifestPath, CancellationToken ct = default)
    {
        try { return await LoadCoreAsync(manifestPath, ct).ConfigureAwait(false); }
        catch (OperationCanceledException) { throw; }
        catch (Exception error) when (error is not OutOfMemoryException)
        { ct.ThrowIfCancellationRequested(); throw Invalid(); }
    }

    private static async Task<RecordedReplayPackage> LoadCoreAsync(string manifestPath, CancellationToken ct)
    {
        var manifestFile = Path.GetFullPath(manifestPath);
        var root = Path.GetDirectoryName(manifestFile)!;
        using var manifest = Parse(await ReadAsync(manifestFile, MaxManifestBytes, ct).ConfigureAwait(false));
        var m = manifest.RootElement;
        Fields(m, ["schemaVersion", "eventsFile", "eventsSha256", "workspace", "source"], ["artifacts"]);
        if (!m.GetProperty("schemaVersion").TryGetInt32(out var version) || version != 1) throw Invalid();
        var eventsPath = Confined(root, Text(m, "eventsFile", 1024));
        var eventsHash = Hash(m, "eventsSha256");
        var w = m.GetProperty("workspace"); Fields(w, ["id", "name", "tasks", "harnesses"]);
        var workspace = Identifier(w, "id"); var name = Text(w, "name", ContractLimits.MaxIdentifierLength);
        var tasks = Items(w.GetProperty("tasks"), 64).Select(t =>
        { Fields(t, ["id", "goal"]); return new TaskBootstrap(Identifier(t, "id"), Text(t, "goal", ContractLimits.MaxRevisionTextLength)); }).ToArray();
        var harnesses = Items(w.GetProperty("harnesses"), 4).Select(h =>
        {
            Fields(h, ["harness", "name"]);
            var value = Text(h, "harness", 32);
            if (!Enum.TryParse<HarnessId>(value, out var id) || !Enum.IsDefined(id) || id.ToString() != value) throw Invalid();
            return new HarnessBootstrap(id, Text(h, "name", ContractLimits.MaxIdentifierLength));
        }).ToArray();
        if (tasks.Length == 0 || harnesses.Length == 0 || tasks.DistinctBy(t => t.Id, StringComparer.Ordinal).Count() != tasks.Length ||
            harnesses.DistinctBy(h => h.Harness).Count() != harnesses.Length) throw Invalid();
        var source = m.GetProperty("source");
        Fields(source, ["commit", "launchCommit", "originalEventsSha256", "acceptanceProofSha256", "versions", "selectedSeq", "limitations"]);
        var commit = Commit(source, "commit"); var launch = Commit(source, "launchCommit");
        var originalHash = Hash(source, "originalEventsSha256"); var proofHash = Hash(source, "acceptanceProofSha256");
        var versions = source.GetProperty("versions");
        if (versions.ValueKind != JsonValueKind.Object || versions.EnumerateObject().Count() is < 1 or > 16) throw Invalid();
        var declaredVersions = new ReadOnlyDictionary<string, string>(versions.EnumerateObject().ToDictionary(v =>
        { if (string.IsNullOrWhiteSpace(v.Name) || v.Name.Length > 64 || v.Name.Any(char.IsControl)) throw Invalid(); return v.Name; },
            v => ScalarText(v.Value, 256), StringComparer.Ordinal));
        var selected = Items(source.GetProperty("selectedSeq"), MaxRecords).Select(v => v.TryGetInt64(out var seq) && seq > 0 ? seq : throw Invalid()).ToArray();
        var limitations = Items(source.GetProperty("limitations"), 32).Select(v => ScalarText(v, 4096)).ToArray();
        var declaredArtifacts = m.TryGetProperty("artifacts", out var assets) ? Items(assets, 16).Select(a =>
        {
            Fields(a, ["file", "sha256", "artifactId"]);
            var relative = Text(a, "file", 1024);
            if (!relative.EndsWith(".cs.txt", StringComparison.Ordinal)) throw Invalid();
            _ = Confined(root, relative);
            return new RecordedReplayArtifact(relative, Hash(a, "sha256"), Identifier(a, "artifactId"));
        }).ToArray() : [];
        if (declaredArtifacts.DistinctBy(a => a.File, StringComparer.OrdinalIgnoreCase).Count() != declaredArtifacts.Length ||
            declaredArtifacts.DistinctBy(a => a.ArtifactId, StringComparer.Ordinal).Count() != declaredArtifacts.Length) throw Invalid();

        var bytes = await ReadAsync(eventsPath, MaxEventsBytes, ct).ConfigureAwait(false); VerifyHash(bytes, eventsHash);
        using var input = Parse(bytes);
        var records = Items(input.RootElement, MaxRecords).Select(item =>
        {
            Fields(item, ["Event", "Receipt", "Metadata"]);
            Fields(item.GetProperty("Receipt"), ["Id", "Workspace", "SourceId", "Seq", "State"]);
            Fields(item.GetProperty("Metadata"), ["Projection", "Export", "Late"]);
            if (item.GetProperty("Receipt").GetProperty("State").GetString() != "committed") throw Invalid();
            // The shared contract options preserve enum/type/member strictness; the Host checks semantic admission below.
            return item.Deserialize<RecordedEvent>(SceneEventJson.Options) ?? throw Invalid();
        }).ToArray();
        if (records.Length == 0 || !selected.SequenceEqual(records.Select(r => r.Event.Seq))) throw Invalid();
        RecordingReplay.ValidateRecorded(workspace, records, ct);
        var sourceFiles = new Dictionary<string, ReadOnlyMemory<byte>>(StringComparer.Ordinal);
        foreach (var artifact in declaredArtifacts)
        {
            var content = await ReadAsync(Confined(root, artifact.File), MaxArtifactBytes, ct).ConfigureAwait(false);
            VerifyHash(content, artifact.Sha256);
            var versionsOfFile = records.Where(r => r.Metadata.Projection == ProjectionDisposition.Applied && r.Event.Kind == SceneKind.FileWritten &&
                r.Event.Payload.GetProperty("Artifact").GetProperty("id").GetString() == artifact.ArtifactId).ToArray();
            if (versionsOfFile.Length != 1 || !string.Equals(versionsOfFile[0].Event.Payload.GetProperty("Artifact").GetProperty("digest").GetString(),
                "sha256:" + artifact.Sha256, StringComparison.OrdinalIgnoreCase)) throw Invalid();
            sourceFiles.Add(artifact.ArtifactId, content);
        }
        ct.ThrowIfCancellationRequested();
        var taskList = Array.AsReadOnly(tasks); var harnessList = Array.AsReadOnly(harnesses);
        var context = new RecordedReplayContext(name, taskList, harnessList,
            new(commit, launch, originalHash, proofHash, declaredVersions, Array.AsReadOnly(selected), Array.AsReadOnly(limitations)),
            eventsHash, Array.AsReadOnly(declaredArtifacts));
        return new(workspace, new(name, taskList, harnessList), context, Array.AsReadOnly(records),
            new ReadOnlyDictionary<string, ReadOnlyMemory<byte>>(sourceFiles));
    }

    private static JsonDocument Parse(byte[] bytes)
    {
        try
        {
            var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 48 });
            try { UniqueProperties(document.RootElement); return document; }
            catch { document.Dispose(); throw; }
        }
        catch (JsonException) { throw Invalid(); }
    }
    private static void UniqueProperties(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in e.EnumerateObject()) { if (!names.Add(p.Name)) throw Invalid(); UniqueProperties(p.Value); }
        }
        else if (e.ValueKind == JsonValueKind.Array) foreach (var item in e.EnumerateArray()) UniqueProperties(item);
    }
    private static void Fields(JsonElement e, string[] required, string[]? optional = null)
    {
        if (e.ValueKind != JsonValueKind.Object || required.Any(p => !e.TryGetProperty(p, out _)) ||
            e.EnumerateObject().Any(p => !required.Contains(p.Name, StringComparer.Ordinal) && optional?.Contains(p.Name, StringComparer.Ordinal) != true)) throw Invalid();
    }
    private static JsonElement[] Items(JsonElement e, int max)
    {
        if (e.ValueKind != JsonValueKind.Array || e.GetArrayLength() > max) throw Invalid(); return e.EnumerateArray().ToArray();
    }
    private static string Text(JsonElement e, string key, int max) => ScalarText(e.GetProperty(key), max);
    private static string ScalarText(JsonElement e, int max)
    {
        if (e.ValueKind != JsonValueKind.String || e.GetString() is not { } value || string.IsNullOrWhiteSpace(value) || value.Length > max || value.Contains('\0')) throw Invalid();
        return value;
    }
    private static string Identifier(JsonElement e, string key)
    { var value = Text(e, key, ContractLimits.MaxIdentifierLength); SceneEventValidation.Identifier(value); return value; }
    private static string Hash(JsonElement e, string key)
    { var value = Text(e, key, 64); if (value.Length != 64 || !value.All(Uri.IsHexDigit)) throw Invalid(); return value; }
    private static string Commit(JsonElement e, string key)
    { var value = Text(e, key, 64); if (value.Length is not (40 or 64) || !value.All(Uri.IsHexDigit)) throw Invalid(); return value; }
    private static string Confined(string root, string relative)
    {
        var parts = relative.Split('/');
        if (Path.IsPathRooted(relative) || relative.Contains('\\') || relative.Contains(':') ||
            parts.Any(p => p.Length == 0 || p is "." or ".." || p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)) throw Invalid();
        var path = root;
        foreach (var part in parts)
        {
            path = Path.Combine(path, part);
            if (Path.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw Invalid();
        }
        return path;
    }
    private static async Task<byte[]> ReadAsync(string path, int max, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) throw Invalid();
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        if (input.Length is < 1 || input.Length > max) throw Invalid();
        var bytes = new byte[(int)input.Length]; await input.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
        if (await input.ReadAsync(new byte[1], ct).ConfigureAwait(false) != 0) throw Invalid();
        return bytes;
    }
    private static void VerifyHash(byte[] bytes, string expected)
    { if (!string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), expected, StringComparison.OrdinalIgnoreCase)) throw Invalid(); }
    private static InvalidDataException Invalid() => new("Recorded replay package is invalid or does not match its declared files.");
}
