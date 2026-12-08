using System.Diagnostics;
using System.Text;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class SharedMindSourceTests
{
    [Fact]
    public async Task DigestFramesTheFileSetInsteadOfConcatenatingContentAndFollowingPaths()
    {
        var binary = TestStore.ResolveBinaryPath();
        await using var repo = await SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Known value."); await repo.CommitAsync();
        var source = await repo.BindAsync(binary);
        var before = await source.CaptureAsync();
        var root = source.MindDirectory;
        using var flattened = new MemoryStream();
        await flattened.WriteAsync(await File.ReadAllBytesAsync(Path.Combine(root, ".gitignore")));
        foreach (var relative in new[] { "Decision/rule.md", "Revision/revision.md" })
        {
            await flattened.WriteAsync(Encoding.UTF8.GetBytes(relative + "\0"));
            await flattened.WriteAsync(await File.ReadAllBytesAsync(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar))));
        }
        await File.WriteAllBytesAsync(Path.Combine(root, ".gitignore"), flattened.ToArray());
        File.Delete(Path.Combine(root, "Decision", "rule.md")); File.Delete(Path.Combine(root, "Revision", "revision.md"));
        var after = await source.CaptureAsync();
        Assert.Equal(2, before.Observed.Notes.Count); Assert.Empty(after.Observed.Notes);
        Assert.NotEqual(before.ObservedDigest, after.ObservedDigest);
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("missing-offset")]
    [InlineData("excess-precision")]
    public async Task InvalidTimestampsRejectWithFixedErrorsAndPreserveSourceAndCleanup(string shape)
    {
        var binary = TestStore.ResolveBinaryPath();
        await using var repo = await SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Known value.");
        const string marker = "PRIVATE-SYNTHETIC-AT-MARKER";
        var timestamp = shape switch
        {
            "malformed" => marker,
            "missing-offset" => "2026-11-16T12:00:00",
            "excess-precision" => "2026-11-16T12:00:00.123456789+02:00",
            _ => throw new InvalidOperationException("unknown_fixture_case")
        };
        var revision = Path.Combine(repo.Checkout, ".mind", "Revision", "revision.md");
        var text = await File.ReadAllTextAsync(revision);
        text = text.Replace("at:\n  __type: datetime\n  value: 2026-11-16T12:00:00+02:00", "at: \"" + timestamp + "\"", StringComparison.Ordinal);
        await File.WriteAllTextAsync(revision, text, new UTF8Encoding(false));
        await repo.CommitAsync();
        var source = await repo.BindAsync(binary);
        var original = await File.ReadAllBytesAsync(revision);
        var error = await Record.ExceptionAsync(() => source.CaptureAsync());
        Assert.NotNull(error);
        Assert.DoesNotContain(marker, error.ToString(), StringComparison.Ordinal);
        Assert.Equal(MindStoreError.InvalidInput, Assert.IsType<MindStoreException>(error).Error);
        var remaining = await File.ReadAllBytesAsync(revision);
        Assert.True(original.AsSpan().SequenceEqual(remaining), "source_bytes_changed");
        Assert.Empty(Directory.GetDirectories(repo.PrivateRoot));
    }

    [Fact]
    public async Task VerifiedUnbornAndCommittedAbsenceRemainDistinctEmptyBaselines()
    {
        var binary = TestStore.ResolveBinaryPath();
        await using var repo = await SourceRepository.CreateAsync();
        var unborn = await repo.BindAsync(binary);
        Assert.Null(unborn.Identity.BaselineCommit); Assert.Null(unborn.Identity.BaselineTree);
        var empty = await unborn.CaptureAsync();
        Assert.Empty(empty.Baseline.Revisions); Assert.Empty(empty.Observed.Revisions);
        await repo.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "--allow-empty", "-m", "Empty baseline");
        var committed = await repo.BindAsync(binary);
        Assert.NotNull(committed.Identity.BaselineCommit); Assert.Null(committed.Identity.BaselineTree);
        Assert.Empty((await committed.CaptureAsync()).Baseline.Revisions);
        var stillPinnedUnborn = await repo.BindAsync(binary, unborn.Identity);
        Assert.Null(stillPinnedUnborn.Identity.BaselineCommit); Assert.Null(stillPinnedUnborn.Identity.BaselineTree);
    }

    [Fact]
    public async Task NativeMarkdownMaterializationKeepsPinnedAndWorkingWordsSeparate()
    {
        var binary = TestStore.ResolveBinaryPath();
        await using var repo = await SourceRepository.CreateAsync();
        const string before = "  Exact historical words: é 🌟.\r\nSecond line\n\nTrailing.  ";
        await repo.WriteMindAsync(before); await repo.CommitAsync();
        var source = await repo.BindAsync(binary);
        var initial = await source.CaptureAsync();
        Assert.NotNull(source.Identity.BaselineCommit); Assert.NotNull(source.Identity.BaselineTree);
        Assert.Equal(before, Assert.Single(initial.Baseline.Revisions).Text);
        Assert.Equal(before, Assert.Single(initial.Observed.Revisions).Text);
        Assert.Equal(initial.BaselineDigest, initial.ObservedDigest);
        await repo.WriteMindAsync("Unapproved working edit.\r\n");
        var edited = await source.CaptureAsync();
        Assert.Equal(before, Assert.Single(edited.Baseline.Revisions).Text);
        Assert.Equal("Unapproved working edit.\r\n", Assert.Single(edited.Observed.Revisions).Text);
        Assert.NotEqual(edited.BaselineDigest, edited.ObservedDigest);
        Assert.Equal("workspace", Assert.Single(edited.Baseline.Decisions).Scope);
        Assert.Empty(edited.Baseline.Interactions);
        Assert.Empty(Directory.GetDirectories(repo.PrivateRoot));
    }

    [Fact]
    public async Task LinkedWorktreeHasOneHomeButItsOwnSourceAndCannotReuseAnotherBinding()
    {
        var binary = TestStore.ResolveBinaryPath();
        await using var repo = await SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Known rule."); await repo.CommitAsync();
        var home = await repo.BindAsync(binary);
        var linked = Path.Combine(repo.Root, "linked");
        await repo.GitAsync("worktree", "add", "--quiet", "--detach", linked);
        var discovered = await GitWorkspaceDiscovery.DiscoverAsync(linked);
        Assert.True(string.Equals(Path.GetFullPath(repo.Checkout), discovered.Home, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal),
            "linked_home_mismatch");
        var other = await SharedMindSourceBinding.OpenAsync("checkpoint-lab", linked, repo.PrivateRoot, binary);
        Assert.Equal(home.Identity.RepositoryIdentity, other.Identity.RepositoryIdentity);
        Assert.NotEqual(home.Identity.SourceId, other.Identity.SourceId);
        await Assert.ThrowsAsync<MindStoreException>(() => SharedMindSourceBinding.OpenAsync("checkpoint-lab", linked,
            repo.PrivateRoot, binary, home.Identity));
    }

    [Fact]
    public async Task MalformedUtf8AndUnknownFilesFailWithoutChangingTheOriginalSource()
    {
        var binary = TestStore.ResolveBinaryPath();
        await using var repo = await SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Original."); await repo.CommitAsync();
        var source = await repo.BindAsync(binary);
        var unknown = Path.Combine(repo.Checkout, ".mind", "unsupported.txt");
        await File.WriteAllTextAsync(unknown, "Keep exactly.");
        await Assert.ThrowsAsync<MindStoreException>(() => source.CaptureAsync());
        Assert.Equal("Keep exactly.", await File.ReadAllTextAsync(unknown));
        File.Delete(unknown);
        var path = Path.Combine(repo.Checkout, ".mind", "Revision", "revision.md");
        await File.WriteAllBytesAsync(path, [0xff, 0xfe, 0xff]);
        await Assert.ThrowsAsync<MindStoreException>(() => source.CaptureAsync());
        Assert.True((await File.ReadAllBytesAsync(path)).AsSpan().SequenceEqual(new byte[] { 0xff, 0xfe, 0xff }), "invalid_source_changed");
    }

    [Fact]
    public async Task OnlyRootEngineFilesAreExcludedAndNestedCacheNamesCannotHideUnsupportedInput()
    {
        var binary = TestStore.ResolveBinaryPath();
        await using var repo = await SourceRepository.CreateAsync();
        var source = await repo.BindAsync(binary);
        var rootCache = Path.Combine(source.MindDirectory, ".cypherlite"); Directory.CreateDirectory(rootCache);
        await File.WriteAllTextAsync(Path.Combine(rootCache, "manifest.json"), "Synthetic ignored engine cache.");
        await File.WriteAllTextAsync(Path.Combine(source.MindDirectory, ".cypherlite.writer"), "Synthetic ignored lease.");
        Assert.Empty((await source.CaptureAsync()).Observed.Revisions);
        var nestedCache = Path.Combine(source.MindDirectory, "Revision", ".cypherlite"); Directory.CreateDirectory(nestedCache);
        var unsupported = Path.Combine(nestedCache, "hidden.json"); await File.WriteAllTextAsync(unsupported, "Must not disappear.");
        await Assert.ThrowsAsync<MindStoreException>(() => source.CaptureAsync());
        Assert.Equal("Must not disappear.", await File.ReadAllTextAsync(unsupported));
    }

    [Fact]
    public async Task BaselineAndWorkingFilesShareOneCumulativeMaterializationBudget()
    {
        var binary = TestStore.ResolveBinaryPath();
        await using var repo = await SourceRepository.CreateAsync();
        var mind = Path.Combine(repo.Checkout, ".mind"); Directory.CreateDirectory(mind);
        var config = Path.Combine(mind, ".gitignore");
        await File.WriteAllTextAsync(config, new string('#', SharedMindLimits.MaxMaterializedBytes / 2 + 1), new UTF8Encoding(false));
        await repo.CommitAsync();
        var source = await repo.BindAsync(binary);
        await Assert.ThrowsAsync<MindStoreException>(() => source.CaptureAsync());
        Assert.False(Directory.Exists(repo.PrivateRoot));
        Assert.Equal(SharedMindLimits.MaxMaterializedBytes / 2 + 1, new FileInfo(config).Length);
    }

    internal sealed class SourceRepository : IAsyncDisposable
    {
        private readonly string physicalTemp;
        public string Root { get; }
        public string Checkout => Path.Combine(Root, "repository");
        public string PrivateRoot => Path.Combine(Checkout, ".relate", "mind-reads");
        private SourceRepository(string physicalTemp, string root) { this.physicalTemp = physicalTemp; Root = root; }

        internal static async Task<SourceRepository> CreateAsync()
        {
            var temp = PhysicalTemporaryRoot();
            var repo = new SourceRepository(temp, Path.Combine(temp, "constellate-mind-source-" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(repo.Checkout);
            var template = Path.Combine(repo.Root, "empty-template"); Directory.CreateDirectory(template);
            try { await repo.GitAsync("init", "--quiet", "--initial-branch=main", "--template=" + template); return repo; }
            catch { await repo.DisposeAsync(); throw; }
        }

        internal Task<SharedMindSourceBinding> BindAsync(string binary, MindSourceIdentity? pinned = null) =>
            SharedMindSourceBinding.OpenAsync("checkpoint-lab", Checkout, PrivateRoot, binary, pinned);

        internal async Task WriteMindAsync(string text)
        {
            var mind = Path.Combine(Checkout, ".mind");
            Directory.CreateDirectory(Path.Combine(mind, "Decision")); Directory.CreateDirectory(Path.Combine(mind, "Revision"));
            await File.WriteAllTextAsync(Path.Combine(mind, ".gitignore"), ".cypherlite/\n*.lock\n", new UTF8Encoding(false));
            await File.WriteAllTextAsync(Path.Combine(mind, "Decision", "rule.md"), "---\ntype: Decision\nname: rule\nkey: rule\nscope: workspace\nHEAD:\n  - \"[[Revision/revision]]\"\n---\n", new UTF8Encoding(false));
            await File.WriteAllTextAsync(Path.Combine(mind, "Revision", "revision.md"),
                "---\ntype: Revision\nname: revision\nid: r1\nbasis: tool-observed\nstate: approved\nat:\n  __type: datetime\n  value: 2026-11-16T12:00:00+02:00\ntext: " + YamlFixtureString(text) + "\n---\n", new UTF8Encoding(false));
        }

        internal async Task WriteRetractionAsync(Guid id, string reason, string revisionFile = "revision")
        {
            var folder = Path.Combine(Checkout, ".mind", "Retraction");
            Directory.CreateDirectory(folder);
            var filename = id.ToString("D");
            await File.WriteAllTextAsync(Path.Combine(folder, filename + ".md"),
                "---\ntype: Retraction\nname: " + filename + "\nid: " + filename +
                "\nat:\n  __type: datetime\n  value: 2026-11-16T12:00:00+02:00\nreason: " + YamlFixtureString(reason) +
                "\nRETRACTS:\n  - \"[[Revision/" + revisionFile + "]]\"\n---\n", new UTF8Encoding(false));
        }

        private static string YamlFixtureString(string text)
        {
            // Fixture emission only: YAML uses scalar \U escapes, not JSON's UTF-16 surrogate escapes.
            var encoded = new StringBuilder("\"");
            foreach (var rune in text.EnumerateRunes())
            {
                if (rune.Value == '"') encoded.Append("\\\"");
                else if (rune.Value == '\\') encoded.Append("\\\\");
                else if (rune.Value < 32) encoded.Append("\\u").Append(rune.Value.ToString("X4"));
                else if (rune.Value > 65535) encoded.Append("\\U").Append(rune.Value.ToString("X8"));
                else encoded.Append(rune.ToString());
            }
            return encoded.Append('"').ToString();
        }

        internal async Task CommitAsync()
        {
            await GitAsync("add", ".mind");
            await GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Known mind baseline");
        }

        internal async Task<string> GitAsync(params string[] arguments)
        {
            var start = new ProcessStartInfo("git") { WorkingDirectory = Checkout, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase)).ToArray()) start.Environment.Remove(key);
            start.Environment["GIT_CONFIG_NOSYSTEM"] = "1"; start.Environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
            foreach (var arg in new[] { "--no-optional-locks", "-c", "core.fsmonitor=false" }.Concat(arguments)) start.ArgumentList.Add(arg);
            using var process = Process.Start(start) ?? throw new IOException("fixture_git_unavailable");
            var output = process.StandardOutput.ReadToEndAsync(); var error = process.StandardError.ReadToEndAsync();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            try { await process.WaitForExitAsync(deadline.Token); await Task.WhenAll(output, error); Assert.True(process.ExitCode == 0, "fixture_git_failed"); return await output; }
            finally
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(); await Task.WhenAll(output, error);
            }
        }

        public async ValueTask DisposeAsync()
        {
            var target = Path.GetFullPath(Root);
            if (!string.Equals(Path.GetDirectoryName(target), physicalTemp, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) ||
                !Path.GetFileName(target).StartsWith("constellate-mind-source-", StringComparison.Ordinal)) throw new IOException("fixture_cleanup_boundary");
            if (Directory.Exists(target))
            {
                if ((File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0) throw new IOException("fixture_cleanup_redirect");
                var pending = new Stack<string>(); pending.Push(target);
                while (pending.TryPop(out var current))
                {
                    foreach (var entry in Directory.EnumerateFileSystemEntries(current))
                    {
                        var attributes = File.GetAttributes(entry);
                        if ((attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("fixture_cleanup_redirect");
                        if ((attributes & FileAttributes.Directory) != 0) pending.Push(entry);
                        else if ((attributes & FileAttributes.ReadOnly) != 0) File.SetAttributes(entry, attributes & ~FileAttributes.ReadOnly);
                    }
                }
                // On Windows a child process (git or relate) that has just ended can hold a handle in the repository for a
                // moment under load; the full runs of 8 December failed here twice while every assertion had passed. Retry the
                // delete briefly; any other failure, and a handle still held after two seconds, still fails the test.
                for (var attempt = 1; ; attempt++)
                {
                    try { Directory.Delete(target, recursive: true); break; }
                    catch (IOException) when (OperatingSystem.IsWindows() && attempt < 20) { await Task.Delay(100); }
                    catch (UnauthorizedAccessException) when (OperatingSystem.IsWindows() && attempt < 20) { await Task.Delay(100); }
                }
            }
        }

        private static string PhysicalTemporaryRoot()
        {
            var path = Path.GetFullPath(Path.GetTempPath()); var resolved = Path.GetPathRoot(path)!;
            foreach (var segment in path[resolved.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
            {
                var directory = new DirectoryInfo(Path.Combine(resolved, segment));
                resolved = (directory.Attributes & FileAttributes.ReparsePoint) != 0
                    ? directory.ResolveLinkTarget(true)?.FullName ?? throw new IOException("fixture_temp_unavailable") : directory.FullName;
            }
            return resolved;
        }
    }
}
