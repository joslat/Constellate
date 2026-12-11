using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Constellate.Recorder.Hooks;

internal sealed record ClaudeFileHookConfiguration(int Version, string Run, string Checkout, string Directory,
    string HelperDirectory, Dictionary<string, string> HelperDigests);
internal sealed record ClaudeFileBoundary(int Version, string Run, long Ordinal, string? Previous,
    string Phase, string NativeSession, string Call, string Tool, JsonElement Input, string Path,
    bool Exists, string? Snapshot, string? Digest, bool EnvironmentCleared);
internal sealed record ClaudeFileBoundaryRow(ClaudeFileBoundary Value, string Name, byte[] Bytes, string Digest);

/// <summary>Private capture records, separate from the sealed CLI event journal. No ledger authority.</summary>
internal static class ClaudeFileCaptureFiles
{
    internal const int MaxVersionBytes = 1_048_576;
    // Per session. 16 paths and 64 versions were the track's first proposal (docs/tracks/C-owned-file-versions.md): on the
    // rented Mac, 11 December 2026, a real session wrote its 17th file and file recording stopped for the rest of it. The owner
    // chose 256 paths and 128 versions. Paths cost nothing; versions do, because each hook call reads every earlier boundary:
    // one full read at 256 boundaries took about 3 s on a busy Windows PC (an access-list check per file) and 0.1 s on a Mac.
    // A version stays at most 1 MiB and a session's capture at most 192 MiB. Every new path takes a version, so a session reaches
    // the version limit before this path limit: in practice, 128 files.
    internal const int MaxVersions = 128;
    internal const int MaxPaths = 256;
    internal const int MaxBoundaries = MaxVersions * 2;
    internal const long MaxCaptureBytes = 192L * 1024 * 1024;
    internal static readonly JsonSerializerOptions Json = new() { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
    internal static readonly UTF8Encoding Utf8 = new(false, true);

    internal static InvalidDataException Invalid() => new("claude_file_capture_unconfirmed");
    internal static string Digest(ReadOnlySpan<byte> bytes) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
    internal static string Full(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    internal static bool Same(string a, string b) => string.Equals(Full(a), Full(b),
        Platform.Current.PathComparison);
    internal static void Separate(string checkout, string other)
    {
        var relative = Path.GetRelativePath(Full(checkout), Full(other));
        var reverse = Path.GetRelativePath(Full(other), Full(checkout));
        if (Inside(relative) || Inside(reverse)) throw Invalid();
        static bool Inside(string relative) => !Path.IsPathFullyQualified(relative) &&
            relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
    internal static string Resolve(string checkout, string requested)
    {
        if (string.IsNullOrWhiteSpace(requested) || requested.Length > 8192 || requested.Any(char.IsControl)) throw Invalid();
        var full = Path.GetFullPath(requested, checkout);
        var relative = Path.GetRelativePath(checkout, full).Replace(Path.DirectorySeparatorChar, '/');
        var parts = relative.Split('/');
        if (Path.IsPathFullyQualified(relative) || relative.Contains('\\') || relative.Contains(':') ||
            parts.Any(part => part is "" or "." or ".." ||
                new[] { ".git", ".relate", ".mind", ".claude", ".codex", "AGENTS.md", "CLAUDE.md" }.Contains(part, StringComparer.OrdinalIgnoreCase) ||
                Platform.Current.TrimsTrailingDotsAndSpaces && (part.EndsWith(' ') || part.EndsWith('.')))) throw Invalid();
        StandardCliLaunch.RealPath(full);
        if (System.IO.Directory.Exists(full)) throw Invalid();
        return relative;
    }
    internal static async Task<byte[]> ReadPrivateAsync(string path, int limit, CancellationToken ct = default)
    {
        ClaudeSubagentHookFiles.RequireFile(path);
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length < 0 || stream.Length > limit) throw Invalid();
        var bytes = new byte[checked((int)stream.Length)];
        await stream.ReadExactlyAsync(bytes, ct);
        if (stream.ReadByte() != -1) throw Invalid();
        return bytes;
    }
    internal static async Task<byte[]> ReadWorkingAsync(string path, CancellationToken ct, bool requireUtf8 = true)
    {
        StandardCliLaunch.RealPath(path);
        var before = new FileInfo(path);
        if (!before.Exists || before.Length > MaxVersionBytes || (before.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) throw Invalid();
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > MaxVersionBytes) throw Invalid();
        var bytes = new byte[checked((int)file.Length)];
        await file.ReadExactlyAsync(bytes, ct);
        if (file.ReadByte() != -1) throw Invalid();
        if (requireUtf8) _ = Utf8.GetString(bytes);
        StandardCliLaunch.RealPath(path);
        var after = new FileInfo(path);
        if (!after.Exists || before.Length != after.Length || before.LastWriteTimeUtc != after.LastWriteTimeUtc ||
            (after.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) throw Invalid();
        return bytes;
    }
    internal static async Task<FileStream> LockAsync(string directory, CancellationToken ct)
    {
        var path = Path.Combine(directory, "capture.lock");
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            ClaudeSubagentHookFiles.RequireDirectory(directory);
            try { ClaudeSubagentHookFiles.RequireFile(path); return new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { await Task.Delay(10, ct); }
        }
    }
    internal static async Task<ClaudeFileHookConfiguration> ConfigurationAsync(string path, CancellationToken ct)
    {
        var bytes = await ReadPrivateAsync(path, 32768, ct);
        using var json = JsonDocument.Parse(bytes); CliJson.RejectDuplicates(json.RootElement);
        var config = json.RootElement.Deserialize<ClaudeFileHookConfiguration>(Json) ?? throw Invalid();
        if (config.Version != 1 || config.Run is null || !config.Run.StartsWith("standard-cli-", StringComparison.Ordinal) ||
            !Guid.TryParseExact(config.Run["standard-cli-".Length..], "N", out var run) || run == Guid.Empty ||
            !Path.IsPathFullyQualified(config.Checkout) || !Same(Path.GetDirectoryName(path)!, config.Directory) ||
            !Same(Path.Combine(config.Directory, "helper"), config.HelperDirectory) ||
            config.HelperDigests is null || config.HelperDigests.Count != 4) throw Invalid();
        Separate(config.Checkout, config.Directory);
        ClaudeSubagentHookFiles.RequireDirectory(config.Directory);
        ClaudeSubagentHookFiles.RequireDirectory(config.HelperDirectory);
        StandardCliLaunch.RealPath(config.Checkout);
        foreach (var pair in config.HelperDigests)
        {
            if (pair.Key != Path.GetFileName(pair.Key)) throw Invalid();
            var actual = await ReadPrivateAsync(Path.Combine(config.HelperDirectory, pair.Key), 16 * 1024 * 1024, ct);
            if (Digest(actual) != pair.Value) throw Invalid();
        }
        return config;
    }
    internal static async Task<IReadOnlyList<ClaudeFileBoundaryRow>> ReadRowsAsync(ClaudeFileHookConfiguration config, CancellationToken ct)
    {
        var directory = Path.Combine(config.Directory, "boundaries");
        ClaudeSubagentHookFiles.RequireDirectory(directory);
        var names = System.IO.Directory.GetFiles(directory).Select(path => Path.GetFileName(path)!).Order(StringComparer.Ordinal).ToArray();
        if (names.Length > MaxBoundaries * 2) throw Invalid();
        var records = names.Where(name => name!.EndsWith(".json", StringComparison.Ordinal)).ToArray();
        if (records.Length > MaxBoundaries) throw Invalid();
        var rows = new List<ClaudeFileBoundaryRow>();
        var expected = new HashSet<string>(StringComparer.Ordinal);
        string? previous = null;
        long totalBytes = 0;
        foreach (var name in records)
        {
            var ordinal = rows.Count + 1L;
            if (name != ordinal.ToString("D8") + ".json") throw Invalid();
            var bytes = await ReadPrivateAsync(Path.Combine(directory, name), 8 * MaxVersionBytes, ct);
            using var json = JsonDocument.Parse(bytes); CliJson.RejectDuplicates(json.RootElement);
            var row = json.RootElement.Deserialize<ClaudeFileBoundary>(Json) ?? throw Invalid();
            if (row.Version != 1 || row.Run != config.Run || row.Ordinal != ordinal || row.Previous != previous ||
                row.Phase is not ("pre" or "post") || row.Tool is not ("Write" or "Edit") || !row.EnvironmentCleared ||
                string.IsNullOrEmpty(row.NativeSession) || string.IsNullOrEmpty(row.Call) ||
                Resolve(config.Checkout, row.Input.GetProperty("file_path").GetString()!) != row.Path) throw Invalid();
            if (row.Exists)
            {
                if (row.Snapshot != ordinal.ToString("D8") + ".bytes" || row.Digest is null) throw Invalid();
                var snapshot = await ReadPrivateAsync(Path.Combine(directory, row.Snapshot), MaxVersionBytes, ct);
                _ = Utf8.GetString(snapshot);
                if (Digest(snapshot) != row.Digest) throw Invalid();
                totalBytes += snapshot.Length;
                expected.Add(row.Snapshot);
            }
            else if (row.Snapshot is not null || row.Digest is not null) throw Invalid();
            totalBytes += bytes.Length;
            if (totalBytes > MaxCaptureBytes) throw Invalid();
            if (rows.Any(old => old.Value.NativeSession == row.NativeSession && old.Value.Call == row.Call &&
                (old.Value.Phase == row.Phase || row.Phase == "pre")) ||
                row.Phase == "post" && !rows.Any(old => old.Value.NativeSession == row.NativeSession && old.Value.Call == row.Call && old.Value.Phase == "pre")) throw Invalid();
            expected.Add(name);
            var digest = Digest(bytes);
            rows.Add(new(row, name, bytes, digest)); previous = digest;
        }
        if (!expected.SetEquals(names!)) throw Invalid();
        return rows.AsReadOnly();
    }
    internal static void RequirePrefix(IReadOnlyList<ClaudeFileBoundaryRow> before, IReadOnlyList<ClaudeFileBoundaryRow> after)
    {
        if (after.Count < before.Count) throw Invalid();
        for (var i = 0; i < before.Count; i++)
            if (before[i].Name != after[i].Name || !before[i].Bytes.AsSpan().SequenceEqual(after[i].Bytes)) throw Invalid();
    }

    /// <summary>The same check against names and SHA-256 digests only, for what is kept between reads.</summary>
    internal static void RequirePrefix(IReadOnlyList<(string Name, string Digest)> before, IReadOnlyList<ClaudeFileBoundaryRow> after)
    {
        if (after.Count < before.Count) throw Invalid();
        for (var i = 0; i < before.Count; i++)
            if (before[i].Name != after[i].Name || before[i].Digest != after[i].Digest) throw Invalid();
    }
}
