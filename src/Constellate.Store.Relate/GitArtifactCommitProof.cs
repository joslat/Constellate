using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Constellate.Contracts;

namespace Constellate.Store.Relate;

/// <summary>A read-only witness that exact artifact bytes occur at one path in an immutable commit.
/// This does not establish who wrote the file or associate a later commit with an existing ledger artifact.</summary>
public sealed class GitArtifactCommitProof
{
    public const int MaxBlobBytes = 1_048_576;
    public string Repository { get; }
    public string Path { get; }
    public string Commit { get; }
    public string Blob { get; }
    public string Digest { get; }
    public long ByteLength { get; }
    public DateTimeOffset ObservedAt { get; }

    private GitArtifactCommitProof(string repository, string path, string commit, string blob, string digest,
        long byteLength, DateTimeOffset observedAt)
    {
        Repository = repository; Path = path; Commit = commit; Blob = blob; Digest = digest;
        ByteLength = byteLength; ObservedAt = observedAt;
    }

    public static async Task<GitArtifactCommitProof?> ReadAsync(string checkout, string commit, string path, string digest,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            if (!Oid(commit) || string.IsNullOrWhiteSpace(path) || path.Length > 8192 ||
                path.Any(char.IsControl) || path.Contains('\\') || path.Contains(':') ||
                path.Split('/').Any(segment => segment.Length == 0 || segment is "." or ".." || segment.Equals(".git", StringComparison.OrdinalIgnoreCase)) ||
                digest is null || digest.Length != 71 || !digest.StartsWith("sha256:", StringComparison.Ordinal) ||
                !digest.AsSpan(7).ToString().All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f')) throw Refused();
            // Reject invalid UTF-16 rather than allowing replacement characters in a native path argument.
            if (new UTF8Encoding(false, true).GetByteCount(path) > 8192) throw Refused();
            commit = commit.ToLowerInvariant();
            var first = await GitWorkspaceDiscovery.DiscoverAsync(checkout, ct).ConfigureAwait(false);
            var format = await ObjectReadAsync(first.Checkout, ["rev-parse", "--show-object-format"], ct).ConfigureAwait(false);
            var objectFormat = GitWorkspaceDiscovery.Text(format.Bytes).TrimEnd('\r', '\n');
            if (format.Exit != 0 || objectFormat != (commit.Length == 40 ? "sha1" : "sha256")) throw Refused();
            var type = await ObjectReadAsync(first.Checkout, ["cat-file", "-t", commit], ct).ConfigureAwait(false);
            if (type.Exit != 0 || GitWorkspaceDiscovery.Text(type.Bytes).TrimEnd('\r', '\n') != "commit") throw Refused();
            var tree = await ObjectReadAsync(first.Checkout, ["ls-tree", "-z", "--full-tree", commit, "--", path], ct).ConfigureAwait(false);
            if (tree.Exit != 0) throw Refused();
            if (tree.Bytes.Length == 0) return null;
            var row = GitWorkspaceDiscovery.Text(tree.Bytes);
            var separator = row.IndexOf('\t');
            if (separator < 0 || row.IndexOf('\0') != row.Length - 1 || row[(separator + 1)..^1] != path) throw Refused();
            var header = row[..separator].Split(' ');
            if (header.Length != 3 || !Oid(header[2]) || header[2].Length != commit.Length) throw Refused();
            if (header[0] == "040000" && header[1] == "tree" || header[0] == "120000" && header[1] == "blob" ||
                header[0] == "160000" && header[1] == "commit") return null;
            if (header[0] is not ("100644" or "100755") || header[1] != "blob") throw Refused();
            var blob = header[2].ToLowerInvariant();
            var blobType = await ObjectReadAsync(first.Checkout, ["cat-file", "-t", blob], ct).ConfigureAwait(false);
            if (blobType.Exit != 0 || GitWorkspaceDiscovery.Text(blobType.Bytes).TrimEnd('\r', '\n') != "blob") throw Refused();
            var size = await ObjectReadAsync(first.Checkout, ["cat-file", "-s", blob], ct).ConfigureAwait(false);
            if (size.Exit != 0 || !long.TryParse(GitWorkspaceDiscovery.Text(size.Bytes).TrimEnd('\r', '\n'),
                NumberStyles.None, CultureInfo.InvariantCulture, out var length) || length > MaxBlobBytes) throw Refused();
            var content = await ObjectReadAsync(first.Checkout, ["cat-file", "blob", blob], ct, MaxBlobBytes).ConfigureAwait(false);
            if (content.Exit != 0 || content.Bytes.LongLength != length) throw Refused();
            var actualDigest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(content.Bytes));
            if (actualDigest != digest) return null;
            // A historical commit remains valid amid working-file, index, branch and HEAD changes.
            // Re-discovery binds a positive result to the same supported physical repository/worktree.
            var last = await GitWorkspaceDiscovery.DiscoverAsync(first.Checkout, ct).ConfigureAwait(false);
            if (!GitWorkspaceDiscovery.SamePath(first.Checkout, last.Checkout) ||
                !GitWorkspaceDiscovery.SamePath(first.CommonDirectory, last.CommonDirectory) ||
                !GitWorkspaceDiscovery.SamePath(first.GitDirectory, last.GitDirectory)) throw Refused();
            ct.ThrowIfCancellationRequested();
            var common = System.IO.Path.GetFullPath(last.CommonDirectory);
            var repository = "repo:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
                OperatingSystem.IsWindows() ? common.ToUpperInvariant() : common)));
            return new(repository, path, commit, blob, actualDigest, length, DateTimeOffset.UtcNow);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or
            NotSupportedException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            throw Refused();
        }
    }

    private static bool Oid(string? value) => value is { Length: 40 or 64 } && value.All(char.IsAsciiHexDigit);
    private static Task<(int Exit, byte[] Bytes)> ObjectReadAsync(string checkout, string[] arguments, CancellationToken ct,
        int maxBytes = 32768) => GitWorkspaceDiscovery.GitAsync(checkout,
            ["--no-lazy-fetch", "--no-replace-objects", "--literal-pathspecs", .. arguments], ct, maxBytes);
    private static MindStoreException Refused() => new(MindStoreError.Conflict, "Artifact commit proof could not be verified.");
}
