using System.Security.Cryptography;
using System.Text;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class GitArtifactCommitProofTests
{
    [Fact]
    public async Task ExactUnicodeCrLfAndExecutableLiteralBracketPathProduceAnImmutableWitness()
    {
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        const string path = "literal/[name].txt";
        var bytes = Encoding.UTF8.GetBytes("first\r\n雪 🧠 café\r\n");
        await WriteAsync(repo.Checkout, ".gitattributes", "* -text\n"u8.ToArray());
        await WriteAsync(repo.Checkout, path, bytes);
        await WriteAsync(repo.Checkout, "literal/n.txt", "pathspec decoy\n"u8.ToArray());
        var executable = Path.Combine(repo.Checkout, path);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(executable, File.GetUnixFileMode(executable) | UnixFileMode.UserExecute);
        await repo.GitAsync("add", ".");
        await repo.GitAsync("update-index", "--chmod=+x", "--", path);
        var commit = await CommitAsync(repo);
        var blob = (await repo.GitAsync("rev-parse", commit + ":" + path)).Trim();
        var expectedRepository = (await HandoffGitStamp.CaptureAsync(repo.Checkout)).Repository;
        var before = DateTimeOffset.UtcNow;
        var proof = await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, path, Digest(bytes));
        Assert.NotNull(proof);
        Assert.Equal(expectedRepository, proof.Repository);
        Assert.Equal(path, proof.Path); Assert.Equal(commit, proof.Commit); Assert.Equal(blob, proof.Blob);
        Assert.Equal(Digest(bytes), proof.Digest); Assert.Equal(bytes.LongLength, proof.ByteLength);
        Assert.InRange(proof.ObservedAt, before, DateTimeOffset.UtcNow);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(repo.Checkout, path)));
    }

    [Fact]
    public async Task StagedDirtyLockedAndMissingWorkingFilesCannotReplaceThePastCommittedBytes()
    {
        await using var repo = await CommittedAsync("tracked.txt", "original\r\n"u8.ToArray());
        var commit = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        var file = Path.Combine(repo.Checkout, "tracked.txt");
        var staged = "staged\n"u8.ToArray(); var newer = "newer user edit\r\n"u8.ToArray();
        await File.WriteAllBytesAsync(file, staged); await repo.GitAsync("add", "tracked.txt");
        await File.WriteAllBytesAsync(file, newer);
        using (var held = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.NotNull(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", Digest("original\r\n"u8.ToArray())));
            Assert.Null(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", Digest(staged)));
            Assert.Null(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", Digest(newer)));
        }
        Assert.Equal(newer, await File.ReadAllBytesAsync(file));
        Assert.Equal(staged, Encoding.UTF8.GetBytes(await repo.GitAsync("show", ":tracked.txt")));
        File.Delete(file);
        Assert.NotNull(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", Digest("original\r\n"u8.ToArray())));
        Assert.False(File.Exists(file));
    }

    [Fact]
    public async Task MissingLiteralPathsAndMismatchedDigestsDoNotPublishAProof()
    {
        await using var repo = await CommittedAsync("tracked.txt", "original\n"u8.ToArray());
        var commit = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        Assert.Null(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "missing.txt", Digest("original\n"u8.ToArray())));
        Assert.Null(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", Digest("other\n"u8.ToArray())));
        await WriteAsync(repo.Checkout, "untracked.txt", "original\n"u8.ToArray());
        Assert.Null(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "untracked.txt", Digest("original\n"u8.ToArray())));
    }

    [Fact]
    public async Task LinkedWorktreeSharesRepositoryIdentityWhileAnIndependentRepositoryDoesNot()
    {
        await using var repo = await CommittedAsync("tracked.txt", "same committed bytes\n"u8.ToArray());
        await using var independent = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var commit = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        var linked = Path.Combine(repo.Root, "linked");
        await repo.GitAsync("worktree", "add", "--quiet", "-b", "proof-linked", linked);
        await independent.GitAsync("fetch", "--quiet", "--no-tags", repo.Checkout, commit);
        var digest = Digest("same committed bytes\n"u8.ToArray());
        var main = await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", digest);
        var other = await GitArtifactCommitProof.ReadAsync(linked, commit, "tracked.txt", digest);
        var separate = await GitArtifactCommitProof.ReadAsync(independent.Checkout, commit, "tracked.txt", digest);
        Assert.NotNull(main); Assert.NotNull(other); Assert.NotNull(separate);
        Assert.Equal(main.Repository, other.Repository); Assert.NotEqual(main.Repository, separate.Repository);
        Assert.Equal(main.Blob, other.Blob); Assert.Equal(main.Blob, separate.Blob);
    }

    [Fact]
    public async Task WorkingCrLfCannotBeUsedAsEvidenceForTheNormalizedCommittedLfBlob()
    {
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var crlf = "a\r\nb\r\n"u8.ToArray(); var lf = "a\nb\n"u8.ToArray();
        await WriteAsync(repo.Checkout, ".gitattributes", "tracked.txt text eol=lf\n"u8.ToArray());
        await WriteAsync(repo.Checkout, "tracked.txt", crlf);
        await repo.GitAsync("-c", "core.safecrlf=false", "add", ".");
        var commit = await CommitAsync(repo);
        Assert.Equal(lf, Encoding.UTF8.GetBytes(await repo.GitAsync("show", commit + ":tracked.txt")));
        Assert.Equal(crlf, await File.ReadAllBytesAsync(Path.Combine(repo.Checkout, "tracked.txt")));
        Assert.Null(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", Digest(crlf)));
        var proof = await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", Digest(lf));
        Assert.NotNull(proof); Assert.Equal(lf.LongLength, proof.ByteLength);
        Assert.Equal(crlf, await File.ReadAllBytesAsync(Path.Combine(repo.Checkout, "tracked.txt")));
    }

    [Fact]
    public async Task CommittedSymlinkGitlinkAndTreeEntriesAreNotRegularFileProofs()
    {
        await using var repo = await CommittedAsync("folder/tracked.txt", "target-text\n"u8.ToArray());
        var baseline = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        var blob = (await repo.GitAsync("rev-parse", "HEAD:folder/tracked.txt")).Trim();
        await repo.GitAsync("update-index", "--add", "--cacheinfo", "120000," + blob + ",link");
        await repo.GitAsync("update-index", "--add", "--cacheinfo", "160000," + baseline + ",module");
        var commit = await CommitAsync(repo);
        var digest = Digest("target-text\n"u8.ToArray());
        Assert.Null(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "link", digest));
        Assert.Null(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "module", digest));
        Assert.Null(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "folder", digest));
        Assert.False(File.Exists(Path.Combine(repo.Checkout, "link")));
        Assert.False(Directory.Exists(Path.Combine(repo.Checkout, "module")));
    }

    [Fact]
    public async Task CommitAndBlobReplacementRefsCannotChangeTheWitnessedOriginalObjects()
    {
        var original = "original immutable object\n"u8.ToArray(); var replacement = "replacement object\n"u8.ToArray();
        await using var repo = await CommittedAsync("tracked.txt", original);
        var commit = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        var blob = (await repo.GitAsync("rev-parse", commit + ":tracked.txt")).Trim();
        await WriteAsync(repo.Checkout, "tracked.txt", replacement); await repo.GitAsync("add", "tracked.txt");
        var next = await CommitAsync(repo);
        var nextBlob = (await repo.GitAsync("rev-parse", next + ":tracked.txt")).Trim();
        await repo.GitAsync("replace", commit, next); await repo.GitAsync("replace", blob, nextBlob);
        Assert.Equal(nextBlob, (await repo.GitAsync("rev-parse", commit + ":tracked.txt")).Trim());
        var proof = await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", Digest(original));
        Assert.NotNull(proof); Assert.Equal(commit, proof.Commit); Assert.Equal(blob, proof.Blob);
        Assert.Null(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", Digest(replacement)));
        Assert.Equal(replacement, await File.ReadAllBytesAsync(Path.Combine(repo.Checkout, "tracked.txt")));
    }

    [Fact]
    public async Task OwnedFilterAndTextconvCommandsAreNeverInvokedByObjectProofReads()
    {
        var bytes = "literal object\r\n"u8.ToArray();
        await using var repo = await CommittedAsync("tracked.txt", bytes);
        var commit = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        var clean = Path.Combine(repo.Root, "clean-ran"); var textconv = Path.Combine(repo.Root, "textconv-ran");
        await repo.GitAsync("config", "filter.owned.clean", "printf invoked > " + Quote(clean));
        await repo.GitAsync("config", "diff.owned.textconv", "printf invoked > " + Quote(textconv));
        await WriteAsync(repo.Checkout, ".gitattributes", "tracked.txt filter=owned diff=owned\n"u8.ToArray());
        Assert.NotNull(await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", Digest(bytes)));
        Assert.False(File.Exists(clean)); Assert.False(File.Exists(textconv));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(repo.Checkout, "tracked.txt")));
    }

    [Fact]
    public async Task MalformedFullIdsDigestsAndNonliteralRelativePathsAreRejected()
    {
        await using var repo = await CommittedAsync("tracked.txt", "bytes\n"u8.ToArray());
        var commit = (await repo.GitAsync("rev-parse", "HEAD")).Trim(); var digest = Digest("bytes\n"u8.ToArray());
        foreach (var invalid in new[] { "", "HEAD", commit[..12], commit + "^{tree}", new string('g', 40), commit + "\n" })
            await Assert.ThrowsAsync<MindStoreException>(() => GitArtifactCommitProof.ReadAsync(repo.Checkout, invalid, "tracked.txt", digest));
        foreach (var invalid in new[] { "", ".", "..", "../tracked.txt", "folder/../tracked.txt", "./tracked.txt", "/tracked.txt", "C:/tracked.txt",
            "folder\\tracked.txt", "folder//tracked.txt", "tracked.txt/", ".git/config", ":(glob)*", "line\nbreak" })
            await Assert.ThrowsAsync<MindStoreException>(() => GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, invalid, digest));
        foreach (var invalid in new[] { "", new string('0', 64), "sha256:" + new string('0', 63), "sha256:" + new string('g', 64), "sha1:" + new string('0', 40), digest + "\n" })
            await Assert.ThrowsAsync<MindStoreException>(() => GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "tracked.txt", invalid));
    }

    [Fact]
    public async Task UnavailableCommitNonCommitObjectAndUnboundCheckoutAreErrorsRatherThanAbsence()
    {
        await using var repo = await CommittedAsync("tracked.txt", "bytes\n"u8.ToArray());
        var commit = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        var blob = (await repo.GitAsync("rev-parse", "HEAD:tracked.txt")).Trim(); var digest = Digest("bytes\n"u8.ToArray());
        await Assert.ThrowsAsync<MindStoreException>(() => GitArtifactCommitProof.ReadAsync(repo.Checkout, new string('0', 40), "tracked.txt", digest));
        await Assert.ThrowsAsync<MindStoreException>(() => GitArtifactCommitProof.ReadAsync(repo.Checkout, blob, "tracked.txt", digest));
        await Assert.ThrowsAsync<MindStoreException>(() => GitArtifactCommitProof.ReadAsync(repo.Root, commit, "tracked.txt", digest));
        await using var unborn = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await Assert.ThrowsAsync<MindStoreException>(() => GitArtifactCommitProof.ReadAsync(unborn.Checkout, commit, "tracked.txt", digest));
    }

    [Fact]
    public async Task PrecancelledReadCannotPublishOrProbeAnUnavailableCheckout()
    {
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        var absent = Path.Combine(Path.GetTempPath(), "proof-not-created-" + Guid.NewGuid().ToString("N"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            GitArtifactCommitProof.ReadAsync(absent, new string('0', 40), "tracked.txt", Digest([]), cancellation.Token));
        Assert.False(Directory.Exists(absent));
    }

    [Fact]
    public async Task EmptyAndExactlyOneMegabyteRegularBlobsCanBeProvenWithoutUtf8Decoding()
    {
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var full = new byte[1_048_576]; Array.Fill(full, (byte)0xff);
        await WriteAsync(repo.Checkout, ".gitattributes", "* -text\n"u8.ToArray());
        await WriteAsync(repo.Checkout, "empty.bin", []); await WriteAsync(repo.Checkout, "full.bin", full);
        await repo.GitAsync("add", "."); var commit = await CommitAsync(repo);
        var emptyProof = await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "empty.bin", Digest([]));
        var fullProof = await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "full.bin", Digest(full));
        Assert.NotNull(emptyProof); Assert.NotNull(fullProof);
        Assert.Equal(0L, emptyProof.ByteLength); Assert.Equal(1_048_576L, fullProof.ByteLength);
        Assert.Equal(Digest(full), fullProof.Digest); Assert.Equal(1_048_576, GitArtifactCommitProof.MaxBlobBytes);
    }

    [Fact]
    public async Task OversizedCommittedBlobFailsTheBoundInsteadOfPublishingOrTruncatingIt()
    {
        var bytes = new byte[1_048_577]; Array.Fill(bytes, (byte)'x');
        await using var repo = await CommittedAsync("large.bin", bytes);
        var commit = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        await Assert.ThrowsAsync<MindStoreException>(() => GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "large.bin", Digest(bytes)));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(repo.Checkout, "large.bin")));
    }

    [Fact]
    public async Task Sha256ObjectFormatUsesFullSixtyFourDigitCommitAndBlobIds()
    {
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var nested = Path.Combine(repo.Root, "sha256-repository"); Directory.CreateDirectory(nested);
        var template = Path.Combine(repo.Root, "empty-template");
        await repo.GitAsync("-C", nested, "init", "--quiet", "--object-format=sha256", "--initial-branch=main", "--template=" + template);
        var bytes = "sha256 repository\r\n"u8.ToArray();
        await WriteAsync(nested, ".gitattributes", "* -text\n"u8.ToArray()); await WriteAsync(nested, "tracked.txt", bytes);
        await repo.GitAsync("-C", nested, "add", ".");
        await repo.GitAsync("-C", nested, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "SHA256 object fixture");
        var commit = (await repo.GitAsync("-C", nested, "rev-parse", "HEAD")).Trim();
        var blob = (await repo.GitAsync("-C", nested, "rev-parse", "HEAD:tracked.txt")).Trim();
        Assert.Equal(64, commit.Length); Assert.Equal(64, blob.Length);
        var proof = await GitArtifactCommitProof.ReadAsync(nested, commit, "tracked.txt", Digest(bytes));
        Assert.NotNull(proof); Assert.Equal(commit, proof.Commit); Assert.Equal(blob, proof.Blob); Assert.Equal(Digest(bytes), proof.Digest);
    }

    [Fact]
    public async Task MissingPromisorBlobDoesNotTriggerALazyFetchOrChangeTheObjectInventory()
    {
        var bytes = "owned partial clone payload\n"u8.ToArray();
        await using var repo = await CommittedAsync("tracked.txt", bytes);
        var commit = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        var blob = (await repo.GitAsync("rev-parse", "HEAD:tracked.txt")).Trim();
        await repo.GitAsync("config", "uploadpack.allowFilter", "true");
        var partial = Path.Combine(repo.Root, "partial");
        await repo.GitAsync("clone", "--quiet", "--no-checkout", "--no-local", "--filter=blob:none",
            new Uri(repo.Checkout + Path.DirectorySeparatorChar).AbsoluteUri, partial);
        Assert.Equal("true", (await repo.GitAsync("-C", partial, "config", "--get", "remote.origin.promisor")).Trim());
        var missing = await repo.GitAsync("--no-lazy-fetch", "--no-replace-objects", "-C", partial,
            "rev-list", "--objects", "--all", "--missing=print");
        Assert.Contains("?" + blob, missing.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
        var objects = Path.Combine(partial, ".git", "objects"); var before = ObjectInventory(objects);
        await Assert.ThrowsAsync<MindStoreException>(() => GitArtifactCommitProof.ReadAsync(partial, commit, "tracked.txt", Digest(bytes)));
        Assert.Equal(before, ObjectInventory(objects));
        Assert.False(File.Exists(Path.Combine(partial, "tracked.txt")));
    }

    [Fact]
    public async Task RegularFileTreeEntryReferencingATagCannotBecomeACommitProofByPeeling()
    {
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        static string Tag(string oid) => "object " + oid + "\ntype blob\ntag owned-proof\ntagger Fixture <fixture@example.invalid> 1 +0000\n\nowned tag\n";
        var bytes = new byte[Encoding.UTF8.GetByteCount(Tag(new string('0', 40)))]; Array.Fill(bytes, (byte)'x');
        var blobFile = Path.Combine(repo.Root, "blob.raw"); await File.WriteAllBytesAsync(blobFile, bytes);
        var blob = (await repo.GitAsync("hash-object", "-t", "blob", "--literally", "-w", "--", blobFile)).Trim();
        Assert.Equal(40, blob.Length);
        var tagBytes = Encoding.UTF8.GetBytes(Tag(blob)); Assert.Equal(bytes.Length, tagBytes.Length);
        var tagFile = Path.Combine(repo.Root, "tag.raw"); await File.WriteAllBytesAsync(tagFile, tagBytes);
        var tag = (await repo.GitAsync("hash-object", "-t", "tag", "--literally", "-w", "--", tagFile)).Trim();
        var treeFile = Path.Combine(repo.Root, "tree.raw");
        byte[] treeBytes = [.. Encoding.ASCII.GetBytes("100644 file.txt\0"), .. Convert.FromHexString(tag)];
        await File.WriteAllBytesAsync(treeFile, treeBytes);
        var tree = (await repo.GitAsync("hash-object", "-t", "tree", "--literally", "-w", "--", treeFile)).Trim();
        var commitFile = Path.Combine(repo.Root, "commit.raw");
        await File.WriteAllTextAsync(commitFile, "tree " + tree +
            "\nauthor Fixture <fixture@example.invalid> 1 +0000\ncommitter Fixture <fixture@example.invalid> 1 +0000\n\nOwned object-type fixture\n", new UTF8Encoding(false));
        var commit = (await repo.GitAsync("hash-object", "-t", "commit", "--literally", "-w", "--", commitFile)).Trim();
        Assert.Equal("100644 blob " + tag + "\tfile.txt\0", await repo.GitAsync("ls-tree", "-z", "--full-tree", commit, "--", "file.txt"));
        Assert.Equal("tag", (await repo.GitAsync("cat-file", "-t", tag)).Trim());
        Assert.Equal(bytes.Length.ToString(System.Globalization.CultureInfo.InvariantCulture), (await repo.GitAsync("cat-file", "-s", tag)).Trim());
        Assert.Equal(bytes, Encoding.UTF8.GetBytes(await repo.GitAsync("cat-file", "blob", tag)));
        await Assert.ThrowsAsync<MindStoreException>(() => GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "file.txt", Digest(bytes)));
    }
    private static string Digest(byte[] bytes) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static string Quote(string path) => "'" + path.Replace('\\', '/').Replace("'", "'\\''", StringComparison.Ordinal) + "'";
    private static string[] ObjectInventory(string root) => Directory.GetFiles(root, "*", SearchOption.AllDirectories)
        .Order(StringComparer.Ordinal).Select(path => Path.GetRelativePath(root, path) + ":" +
            Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)))).ToArray();

    private static async Task WriteAsync(string checkout, string path, byte[] bytes)
    {
        var file = Path.Combine(checkout, path); Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllBytesAsync(file, bytes);
    }

    private static async Task<SharedMindSourceTests.SourceRepository> CommittedAsync(string path, byte[] bytes)
    {
        var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        try
        {
            await WriteAsync(repo.Checkout, ".gitattributes", "* -text\n"u8.ToArray());
            await WriteAsync(repo.Checkout, path, bytes); await repo.GitAsync("add", ".");
            await CommitAsync(repo); return repo;
        }
        catch { await repo.DisposeAsync(); throw; }
    }

    private static async Task<string> CommitAsync(SharedMindSourceTests.SourceRepository repo)
    {
        await repo.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Owned immutable artifact fixture");
        return (await repo.GitAsync("rev-parse", "HEAD")).Trim();
    }
}
