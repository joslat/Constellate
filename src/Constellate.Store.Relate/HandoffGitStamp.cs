using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Store.Relate;

/// <summary>An immutable, read-only observation of one supported physical checkout. Not a repository lock.</summary>
public sealed class HandoffGitStamp
{
    private sealed record Snapshot(GitWorkspaceLocation Location, string Commit, byte[] Status);
    private readonly Snapshot original;
    [JsonIgnore] public string Checkout => original.Location.Checkout;
    public string Repository { get; }
    public string Folder { get; }
    public string Branch { get; }
    public string Commit => original.Commit;
    public bool Dirty => original.Status.Length != 0;
    public bool DirtyOverride { get; }
    public DateTimeOffset ObservedAt { get; }

    private HandoffGitStamp(Snapshot snapshot, bool allowDirty)
    {
        original = snapshot; DirtyOverride = allowDirty; ObservedAt = DateTimeOffset.UtcNow;
        var common = Path.GetFullPath(snapshot.Location.CommonDirectory);
        Repository = "repo:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(OperatingSystem.IsWindows() ? common.ToUpperInvariant() : common))).ToLowerInvariant();
        Folder = Path.GetFileName(snapshot.Location.Checkout);
        Branch = snapshot.Location.Branch["refs/heads/".Length..];
    }

    public static async Task<HandoffGitStamp> CaptureAsync(string checkout, bool allowDirty = false, CancellationToken ct = default)
    {
        var first = await ReadAsync(checkout, ct).ConfigureAwait(false);
        var second = await ReadAsync(first.Location.Checkout, ct).ConfigureAwait(false);
        if (!Same(first, second) || !allowDirty && first.Status.Length != 0) throw Refused();
        ct.ThrowIfCancellationRequested();
        return new(first, allowDirty);
    }

    public async Task RevalidateAsync(CancellationToken ct = default)
    {
        var first = await ReadAsync(Checkout, ct).ConfigureAwait(false);
        var second = await ReadAsync(Checkout, ct).ConfigureAwait(false);
        if (!Same(original, first) || !Same(original, second)) throw Refused();
        ct.ThrowIfCancellationRequested();
    }

    public JsonElement ToPayload() => JsonSerializer.SerializeToElement(new
    { repository = Repository, folder = Folder, branch = Branch, commit = Commit, dirty = Dirty, dirtyOverride = DirtyOverride });

    private static async Task<Snapshot> ReadAsync(string checkout, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var location = await GitWorkspaceDiscovery.DiscoverAsync(checkout, ct).ConfigureAwait(false);
        if (!location.Branch.StartsWith("refs/heads/", StringComparison.Ordinal)) throw Refused();
        Label(Path.GetFileName(location.Checkout), folder: true); Label(location.Branch["refs/heads/".Length..], folder: false);
        // status may invoke configured clean/process filters. Refuse that unsupported state without reading command values.
        ct.ThrowIfCancellationRequested();
        var filters = await GitWorkspaceDiscovery.GitAsync(location.Checkout,
            ["config", "--includes", "--null", "--name-only", "--get-regexp", "^filter\\."], ct).ConfigureAwait(false);
        if (filters.Exit is not (0 or 1) || filters.Bytes.Length != 0) throw Refused();
        ct.ThrowIfCancellationRequested();
        var index = await GitWorkspaceDiscovery.GitAsync(location.Checkout, ["ls-files", "--stage", "-z"], ct, 1_048_576).ConfigureAwait(false);
        if (index.Exit != 0 || Encoding.UTF8.GetString(index.Bytes).Split('\0').Any(entry => entry.StartsWith("160000 ", StringComparison.Ordinal))) throw Refused();
        ct.ThrowIfCancellationRequested();
        var head = await GitWorkspaceDiscovery.GitAsync(location.Checkout, ["rev-parse", "--verify", "HEAD^{commit}"], ct).ConfigureAwait(false);
        var commit = GitWorkspaceDiscovery.Text(head.Bytes).TrimEnd('\r', '\n');
        if (head.Exit != 0 || commit.Length is not (40 or 64) || !commit.All(Uri.IsHexDigit)) throw Refused();
        ct.ThrowIfCancellationRequested();
        var status = await GitWorkspaceDiscovery.GitAsync(location.Checkout,
            ["-c", "core.untrackedCache=false", "status", "--porcelain=v1", "-z", "--untracked-files=all", "--ignored=no"], ct, 1_048_576).ConfigureAwait(false);
        if (status.Exit != 0) throw Refused();
        ct.ThrowIfCancellationRequested();
        return new(location, commit.ToLowerInvariant(), status.Bytes);
    }

    private static bool Same(Snapshot left, Snapshot right) =>
        GitWorkspaceDiscovery.SamePath(left.Location.Checkout, right.Location.Checkout) &&
        GitWorkspaceDiscovery.SamePath(left.Location.CommonDirectory, right.Location.CommonDirectory) &&
        GitWorkspaceDiscovery.SamePath(left.Location.GitDirectory, right.Location.GitDirectory) &&
        Path.GetFileName(left.Location.Checkout) == Path.GetFileName(right.Location.Checkout) &&
        left.Location.Branch == right.Location.Branch && left.Commit == right.Commit && left.Status.AsSpan().SequenceEqual(right.Status);

    private static void Label(string value, bool folder)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > ContractLimits.MaxIdentifierLength || value.Any(char.IsControl) ||
            value.Contains('\\') || value.Contains(':') || value.StartsWith('/') || folder && (value.Contains('/') || value is "." or "..")) throw Refused();
    }
    private static MindStoreException Refused() => new(MindStoreError.Conflict, "The hand-over checkout snapshot could not be verified.");
    public override string ToString() => "HandoffGitStamp { Captured = true }";
}
