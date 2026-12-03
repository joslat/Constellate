using Constellate.Contracts;

namespace Constellate.Store.Relate;

public sealed record RetractionReviewTarget(string Repository, string Branch);
public sealed record RetractionReviewDestination(RetractionReviewTarget Target, long RepositoryId);

public sealed partial class SharedMindSourceBinding
{
    internal async Task<RetractionReviewTarget?> ReadReviewTargetAsync(CancellationToken ct)
    {
        await ValidateAsync(ct);
        const string prefix = "refs/heads/";
        if (!location.Branch.StartsWith(prefix, StringComparison.Ordinal)) return null;
        var origin = await GitWorkspaceDiscovery.GitAsync(location.Checkout, ["config", "--local", "--null", "--get-all", "remote.origin.url"], ct);
        if (origin.Exit != 0) return null;
        var remote = GitWorkspaceDiscovery.Text(origin.Bytes);
        if (remote.Length < 2 || remote.IndexOf('\0') != remote.Length - 1) return null;
        try { return new(GitHubRetractionReview.RepositoryFromRemote(remote[..^1]), location.Branch[prefix.Length..]); }
        catch (MindStoreException error) when (error.Error == MindStoreError.Conflict) { return null; }
    }

    internal async Task<string?> ReadRetractionBaseAsync(CancellationToken ct)
    {
        var result = await GuardedGitAsync(["rev-parse", "--verify", "--quiet", "HEAD^{commit}"], ct);
        if (result.Exit == 1 && result.Bytes.Length == 0) return null;
        if (result.Exit != 0) throw GitWorkspaceDiscovery.Conflict();
        return Oid(GitWorkspaceDiscovery.Text(result.Bytes).TrimEnd('\r', '\n'));
    }

    internal async Task<(string Head, string Tree)> ReadRetractionCommitAsync(GitHubReviewedRetraction reviewed,
        string path, string digest, string? originalBase, CancellationToken ct)
    {
        var target = new RetractionReviewTarget(reviewed.Repository, reviewed.Branch);
        if (!SameReviewTarget(await ReadReviewTargetAsync(ct), target)) throw GitWorkspaceDiscovery.Conflict();
        var head = await ReadRetractionBaseAsync(ct) ?? throw GitWorkspaceDiscovery.Conflict();
        if (await IsAncestorAsync(reviewed.MergeCommit, head, ct) == false ||
            originalBase is not null && !await IsAncestorAsync(originalBase, reviewed.MergeCommit, ct))
            throw new MindStoreException(MindStoreError.Conflict, "The reviewed merge is not in the bound checkout history.");
        var merged = await GitArtifactCommitProof.ReadAsync(location.Checkout, reviewed.MergeCommit, path, digest, ct);
        var current = await GitArtifactCommitProof.ReadAsync(location.Checkout, head, path, digest, ct);
        if (merged?.Blob != reviewed.ChangedBlob || current?.Blob != reviewed.ChangedBlob)
            throw new MindStoreException(MindStoreError.Conflict, "The merged note and checked-out note must match the published bytes.");
        var tree = await GuardedGitAsync(["rev-parse", "--verify", reviewed.MergeCommit + ":.mind"], ct);
        if (tree.Exit != 0) throw GitWorkspaceDiscovery.Conflict();
        await ConfirmRetractionHeadAsync(target, head, ct);
        return (head, Oid(GitWorkspaceDiscovery.Text(tree.Bytes).TrimEnd('\r', '\n')));
    }

    internal async Task ConfirmRetractionHeadAsync(RetractionReviewTarget target, string head, CancellationToken ct)
    {
        if (!SameReviewTarget(await ReadReviewTargetAsync(ct), target) || await ReadRetractionBaseAsync(ct) != head)
            throw new MindStoreException(MindStoreError.Conflict, "The checkout changed during retraction verification.");
    }

    internal static bool SameReviewTarget(RetractionReviewTarget? first, RetractionReviewTarget second) =>
        first is not null && string.Equals(first.Repository, second.Repository, StringComparison.OrdinalIgnoreCase) && first.Branch == second.Branch;

    private async Task<bool> IsAncestorAsync(string ancestor, string descendant, CancellationToken ct)
    {
        var result = await GuardedGitAsync(["merge-base", "--is-ancestor", Oid(ancestor), Oid(descendant)], ct);
        return result.Exit == 0;
    }

    private Task<(int Exit, byte[] Bytes)> GuardedGitAsync(string[] arguments, CancellationToken ct) =>
        GitWorkspaceDiscovery.GitAsync(location.Checkout,
            ["--no-lazy-fetch", "--no-replace-objects", "--literal-pathspecs", "-c", "core.commitGraph=false", "-c", "advice.graftFileDeprecated=false", .. arguments],
            ct, ignoreGrafts: true);
}
