using System.Text;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class GitHeadObservationTests
{
    [Fact]
    public async Task OrdinaryLinkedAndDetachedHeadShareTheCapturedPhysicalRepositoryIdentity()
    {
        await using var repo = await CommittedAsync();
        var expected = await HandoffGitStamp.CaptureAsync(repo.Checkout);
        var observed = await GitWorkspaceDiscovery.ReadHeadAsync(repo.Checkout);
        Assert.Equal(expected.Repository, observed.Repository);
        Assert.Equal(expected.Commit, observed.Commit);
        Assert.Equal(40, observed.Commit.Length);
        var linked = Path.Combine(repo.Root, "linked");
        await repo.GitAsync("worktree", "add", "--quiet", "--detach", linked, observed.Commit);
        Assert.Equal(observed, await GitWorkspaceDiscovery.ReadHeadAsync(linked));
        await using var independent = await CommittedAsync();
        Assert.NotEqual(observed.Repository, (await GitWorkspaceDiscovery.ReadHeadAsync(independent.Checkout)).Repository);
    }

    [Fact]
    public async Task HeadObservationDoesNotReadLockedWorkingFilesOrIndexOrInvokeRepositoryCommands()
    {
        await using var repo = await CommittedAsync();
        var expected = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        var marker = Path.Combine(repo.Root, "repository-command-ran");
        var command = "printf invoked > '" + marker.Replace("\\", "/").Replace("'", "'\\''") + "'";
        await repo.GitAsync("config", "core.fsmonitor", command);
        await repo.GitAsync("config", "filter.owned.clean", command);
        await repo.GitAsync("config", "diff.owned.textconv", command);
        await File.WriteAllTextAsync(Path.Combine(repo.Checkout, ".gitattributes"), "tracked.txt filter=owned diff=owned\n");
        var file = Path.Combine(repo.Checkout, "tracked.txt");
        var newer = Encoding.UTF8.GetBytes("newer user edit\r\n雪\r\n");
        await File.WriteAllBytesAsync(file, newer);
        var index = Path.Combine(repo.Checkout, ".git", "index");
        var beforeIndex = await File.ReadAllBytesAsync(index);
        var indexLock = index + ".lock";
        await File.WriteAllTextAsync(indexLock, "owned lock sentinel");
        using (var heldFile = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        using (var heldIndex = new FileStream(index, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.Equal(expected, (await GitWorkspaceDiscovery.ReadHeadAsync(repo.Checkout)).Commit);
        Assert.Equal(beforeIndex, await File.ReadAllBytesAsync(index));
        Assert.Equal(newer, await File.ReadAllBytesAsync(file));
        Assert.Equal("owned lock sentinel", await File.ReadAllTextAsync(indexLock));
        Assert.False(File.Exists(marker));
    }

    [Fact]
    public async Task UnbornMissingAndPrecancelledRepositoriesDoNotProduceAnObservation()
    {
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await Assert.ThrowsAsync<MindStoreException>(() => GitWorkspaceDiscovery.ReadHeadAsync(repo.Checkout));
        await Assert.ThrowsAsync<MindStoreException>(() => GitWorkspaceDiscovery.ReadHeadAsync(Path.Combine(repo.Root, "absent")));
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            GitWorkspaceDiscovery.ReadHeadAsync(Path.Combine(repo.Root, "absent"), cancellation.Token));
        Assert.False(Directory.Exists(Path.Combine(repo.Root, "absent")));
    }

    [Fact]
    public async Task Sha256RepositoryProducesTheFullSixtyFourDigitCommit()
    {
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var checkout = Path.Combine(repo.Root, "sha256"); Directory.CreateDirectory(checkout);
        await repo.GitAsync("-C", checkout, "init", "--quiet", "--object-format=sha256", "--initial-branch=main",
            "--template=" + Path.Combine(repo.Root, "empty-template"));
        await File.WriteAllTextAsync(Path.Combine(checkout, "tracked.txt"), "committed bytes\n");
        await repo.GitAsync("-C", checkout, "add", ".");
        await repo.GitAsync("-C", checkout, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
            "commit", "--quiet", "-m", "HEAD fixture");
        var expected = (await repo.GitAsync("-C", checkout, "rev-parse", "HEAD")).Trim();
        var observed = await GitWorkspaceDiscovery.ReadHeadAsync(checkout);
        Assert.Equal(64, observed.Commit.Length); Assert.Equal(expected, observed.Commit);
        Assert.Equal((await HandoffGitStamp.CaptureAsync(checkout)).Repository, observed.Repository);
    }

    private static async Task<SharedMindSourceTests.SourceRepository> CommittedAsync()
    {
        var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        try
        {
            await File.WriteAllTextAsync(Path.Combine(repo.Checkout, "tracked.txt"), "committed bytes\n");
            await repo.GitAsync("add", ".");
            await repo.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "HEAD fixture");
            return repo;
        }
        catch { await repo.DisposeAsync(); throw; }
    }
}