using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class HandoffGitStampTests
{
    [Fact]
    public async Task CleanOrdinaryAndLinkedCheckoutsShareOpaqueRepositoryAndKeepIndependentSnapshots()
    {
        await using var repository = await Committed();
        var main = await HandoffGitStamp.CaptureAsync(repository.Checkout); await main.RevalidateAsync();
        var linked = Path.Combine(repository.Root, "linked"); await repository.GitAsync("worktree", "add", "--quiet", "-b", "feature/nested", linked);
        var other = await HandoffGitStamp.CaptureAsync(linked);
        Assert.Equal(main.Repository, other.Repository); Assert.Equal("repository", main.Folder); Assert.Equal("linked", other.Folder);
        Assert.Equal("main", main.Branch); Assert.Equal("feature/nested", other.Branch); Assert.Equal(main.Commit, other.Commit);
        Assert.False(main.Dirty); Assert.False(main.DirtyOverride); Assert.InRange(main.Commit.Length, 40, 64);
        Assert.Equal(new[] { "repository", "folder", "branch", "commit", "dirty", "dirtyOverride" }, main.ToPayload().EnumerateObject().Select(property => property.Name));
        Assert.DoesNotContain(repository.Root, JsonSerializer.Serialize(main), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(repository.Root, main.ToString(), StringComparison.OrdinalIgnoreCase);
        await File.WriteAllTextAsync(Path.Combine(linked, "new.txt"), "controlled linked edit");
        await Assert.ThrowsAsync<MindStoreException>(() => other.RevalidateAsync()); await main.RevalidateAsync();
    }

    [Theory]
    [InlineData("untracked")]
    [InlineData("unstaged")]
    [InlineData("staged")]
    public async Task DirtyAdmissionNeedsExplicitOverrideAndEvenOverrideRejectsStatusDrift(string kind)
    {
        await using var repository = await Committed();
        var file = Path.Combine(repository.Checkout, kind == "untracked" ? "new.txt" : "tracked.txt");
        await File.WriteAllTextAsync(file, "changed\n");
        if (kind == "staged") await repository.GitAsync("add", "tracked.txt");
        await Assert.ThrowsAsync<MindStoreException>(() => HandoffGitStamp.CaptureAsync(repository.Checkout));
        var accepted = await HandoffGitStamp.CaptureAsync(repository.Checkout, allowDirty: true);
        Assert.True(accepted.Dirty); Assert.True(accepted.DirtyOverride); Assert.True(accepted.ToPayload().GetProperty("dirtyOverride").GetBoolean());
        await accepted.RevalidateAsync();
        await File.WriteAllTextAsync(Path.Combine(repository.Checkout, "later.txt"), "new status entry");
        await Assert.ThrowsAsync<MindStoreException>(() => accepted.RevalidateAsync());
    }

    [Fact]
    public async Task UnbornAndDetachedHeadsAreRefused()
    {
        await using (var unborn = await SharedMindSourceTests.SourceRepository.CreateAsync())
            await Assert.ThrowsAsync<MindStoreException>(() => HandoffGitStamp.CaptureAsync(unborn.Checkout));
        await using var repository = await Committed(); await repository.GitAsync("checkout", "--quiet", "--detach");
        await Assert.ThrowsAsync<MindStoreException>(() => HandoffGitStamp.CaptureAsync(repository.Checkout));
    }

    [Theory]
    [InlineData("branch")]
    [InlineData("head")]
    [InlineData("physical")]
    public async Task RevalidationRefusesBranchHeadAndPhysicalCheckoutDrift(string kind)
    {
        await using var repository = await Committed();
        var linked = Path.Combine(repository.Root, "linked"); await repository.GitAsync("worktree", "add", "--quiet", "-b", "other", linked);
        var stamp = await HandoffGitStamp.CaptureAsync(linked);
        if (kind == "branch") await repository.GitAsync("-C", linked, "checkout", "--quiet", "-b", "changed");
        else if (kind == "head") await repository.GitAsync("-C", linked, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "--allow-empty", "-m", "Owned HEAD drift");
        else
        {
            var moved = Path.Combine(repository.Root, "original-linked");
            var boundary = Path.GetFullPath(repository.Root) + Path.DirectorySeparatorChar;
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!Path.GetFullPath(linked).StartsWith(boundary, comparison) || !Path.GetFullPath(moved).StartsWith(boundary, comparison))
                throw new IOException("owned_worktree_move_boundary");
            await repository.GitAsync("worktree", "move", linked, moved);
            await repository.GitAsync("worktree", "add", "--quiet", "--force", linked, "other");
            var replacement = await HandoffGitStamp.CaptureAsync(linked);
            Assert.Equal(stamp.Branch, replacement.Branch); Assert.Equal(stamp.Commit, replacement.Commit); Assert.Equal(stamp.Dirty, replacement.Dirty);
        }
        await Assert.ThrowsAsync<MindStoreException>(() => stamp.RevalidateAsync());
    }

    [Fact]
    public async Task ConfiguredFilterIsUnsupportedAndItsOwnedMarkerCommandNeverRuns()
    {
        await using var repository = await Committed(); var marker = Path.Combine(repository.Root, "filter-ran");
        var quoted = "'" + marker.Replace('\\', '/').Replace("'", "'\\''", StringComparison.Ordinal) + "'";
        await repository.GitAsync("config", "filter.owned.clean", "printf invoked > " + quoted);
        await File.WriteAllTextAsync(Path.Combine(repository.Checkout, ".gitattributes"), "tracked.txt filter=owned\n");
        await File.WriteAllTextAsync(Path.Combine(repository.Checkout, "tracked.txt"), "must not run filter\n");
        await Assert.ThrowsAsync<MindStoreException>(() => HandoffGitStamp.CaptureAsync(repository.Checkout, allowDirty: true));
        Assert.False(File.Exists(marker));
        Assert.Equal("printf invoked > " + quoted, (await repository.GitAsync("config", "--get", "filter.owned.clean")).TrimEnd('\r', '\n'));
    }

    [Fact]
    public async Task GitlinkIsRefusedInsteadOfIgnoringSubmoduleDirtiness()
    {
        await using var repository = await Committed();
        var commit = (await repository.GitAsync("rev-parse", "HEAD")).TrimEnd('\r', '\n');
        await repository.GitAsync("update-index", "--add", "--cacheinfo", "160000," + commit + ",nested");
        await Assert.ThrowsAsync<MindStoreException>(() => HandoffGitStamp.CaptureAsync(repository.Checkout, allowDirty: true));
    }

    [Fact]
    public async Task PrecancelledCaptureAndRevalidationCannotPublishAStamp()
    {
        await using var repository = await Committed(); var stamp = await HandoffGitStamp.CaptureAsync(repository.Checkout);
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => HandoffGitStamp.CaptureAsync(repository.Checkout, ct: cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stamp.RevalidateAsync(cancellation.Token));
        await stamp.RevalidateAsync();
    }

    private static async Task<SharedMindSourceTests.SourceRepository> Committed()
    {
        var repository = await SharedMindSourceTests.SourceRepository.CreateAsync();
        try
        {
            await File.WriteAllTextAsync(Path.Combine(repository.Checkout, "tracked.txt"), "baseline\n");
            await repository.GitAsync("add", "tracked.txt");
            await repository.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Owned hand-over baseline");
            return repository;
        }
        catch { await repository.DisposeAsync(); throw; }
    }
}
