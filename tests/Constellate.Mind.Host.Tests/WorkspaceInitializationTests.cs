using System.Diagnostics;
using System.Text.Json;
using System.Text;
using System.Security.AccessControl;
using System.Security.Principal;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class WorkspaceInitializationTests
{
    [Fact]
    public async Task InitCliCreatesOnlyUnboundConfigurationAndSecondInitIsByteIdentical()
    {
        await using var repo = await Repository.CreateAsync();
        var first = await repo.CliAsync("init", "--workspace", repo.Workspace);
        Assert.Equal(0, first.Exit);
        Assert.Equal("configured_unbound", first.Output.Trim());
        Assert.Empty(first.Error);
        var paths = new[] { ".relate/.gitignore", ".mind/.gitignore", "AGENTS.md", "CLAUDE.md", ".mcp.json" };
        var bytes = paths.ToDictionary(path => path, path => File.ReadAllBytes(repo.PathFor(path)));
        using var json = JsonDocument.Parse(bytes[".mcp.json"]);
        var entry = json.RootElement.GetProperty("mcpServers").GetProperty("constellate");
        Assert.Equal("dotnet", entry.GetProperty("command").GetString());
        Assert.Equal(new[] { "${CONSTELLATE_MIND_HOST_DLL}", "bridge", "--connection-env", "CONSTELLATE_MIND_CONNECTION" },
            entry.GetProperty("args").EnumerateArray().Select(value => value.GetString()));
        Assert.Equal(new[] { "list_decisions", "propose_revision", "read_decision", "read_evidence" },
            entry.GetProperty("tools").EnumerateArray().Select(value => value.GetString()).Order(StringComparer.Ordinal));
        Assert.Equal("*\n", File.ReadAllText(repo.PathFor(".relate/.gitignore")));
        Assert.False(File.Exists(repo.PathFor(".gitignore")));
        Assert.Equal(new[] { ".gitignore" }, Directory.GetFiles(repo.PathFor(".mind")).Select(Path.GetFileName));
        var second = await repo.CliAsync("init", "--workspace", repo.Workspace);
        Assert.Equal(0, second.Exit);
        foreach (var (path, expected) in bytes) Assert.Equal(expected, File.ReadAllBytes(repo.PathFor(path)));
        Assert.False(Directory.Exists(repo.PathFor(".github")));
    }

    [Fact]
    public async Task InitIgnoresExactEngineWriterSidecarButKeepsRuleNotesVisibleToGit()
    {
        await using var repo = await Repository.CreateAsync();
        await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync();
        await File.WriteAllTextAsync(repo.PathFor(".mind/.cypherlite.writer"), "synthetic engine lease\n");
        await File.WriteAllTextAsync(repo.PathFor(".mind/rule.md"), "Synthetic shared rule.\n");
        await File.WriteAllTextAsync(repo.PathFor(".mind/.cypherlite.writer.md"), "Synthetic note with a similar name.\n");

        await repo.GitAsync("check-ignore", "--", ".mind/.cypherlite.writer");
        var visible = (await repo.GitAsync("ls-files", "--others", "--exclude-standard", "--", ".mind"))
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains(".mind/rule.md", visible);
        Assert.Contains(".mind/.cypherlite.writer.md", visible);
        Assert.DoesNotContain(".mind/.cypherlite.writer", visible);
        Assert.Equal(0, await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
    }

    [Fact]
    public async Task MissingEnvironmentHandoffFailsWithoutPrintingItsValueOrSelectingASession()
    {
        await using var repo = await Repository.CreateAsync();
        var result = await repo.CliAsync("bridge", "--connection-env", "CONSTELLATE_TEST_ABSENT_HANDOFF");
        Assert.Equal(1, result.Exit);
        Assert.Empty(result.Output);
        Assert.Equal("bridge_start_failed", result.Error.Trim());
    }

    [Fact]
    public async Task ExistingConfigurationInstructionsAndHookBytesArePreserved()
    {
        await using var repo = await Repository.CreateAsync();
        const string json = "{\r\n  \"otherSetting\": [1, true],\r\n  \"mcpServers\": {\"other\": {\"command\": \"keep-me\", \"secret\": \"synthetic-private-value\"}}\r\n}\r\n";
        await File.WriteAllBytesAsync(repo.PathFor(".mcp.json"), [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(json)]);
        await File.WriteAllTextAsync(repo.PathFor("AGENTS.md"), "Keep my instructions exactly.\r\n");
        await File.WriteAllTextAsync(repo.PathFor("CLAUDE.md"), "Personal text.\r\n@AGENTS.md\r\n");
        Directory.CreateDirectory(repo.PathFor(".github/hooks"));
        await File.WriteAllTextAsync(repo.PathFor(".github/hooks/custom.json"), "unparsed-existing-hooks\r\n");
        Directory.CreateDirectory(repo.PathFor(".mind"));
        await File.WriteAllTextAsync(repo.PathFor(".mind/.gitignore"), "# user comment\r\nother\r\n");
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        Assert.Equal(4, await plan.ApplyAsync());
        var actual = await File.ReadAllBytesAsync(repo.PathFor(".mcp.json"));
        Assert.True(actual.AsSpan().StartsWith(Encoding.UTF8.Preamble));
        var text = Encoding.UTF8.GetString(actual.AsSpan(3));
        Assert.Contains("\"otherSetting\": [1, true]", text);
        Assert.Contains("\"other\": {\"command\": \"keep-me\", \"secret\": \"synthetic-private-value\"}", text);
        Assert.StartsWith("Keep my instructions exactly.\r\n", File.ReadAllText(repo.PathFor("AGENTS.md")));
        Assert.Equal("Personal text.\r\n@AGENTS.md\r\n", File.ReadAllText(repo.PathFor("CLAUDE.md")));
        Assert.Equal("unparsed-existing-hooks\r\n", File.ReadAllText(repo.PathFor(".github/hooks/custom.json")));
        Assert.Equal("# user comment\r\nother\r\n.cypherlite/\r\n*.lock\r\n.cypherlite.writer\r\n", File.ReadAllText(repo.PathFor(".mind/.gitignore")));
        Assert.Equal(0, await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
        Assert.Equal(actual, File.ReadAllBytes(repo.PathFor(".mcp.json")));
    }

    [Fact]
    public async Task JsonInsertionTargetsOnlyMcpServersEvenWhenAnotherObjectFollowsIt()
    {
        await using var repo = await Repository.CreateAsync();
        await File.WriteAllTextAsync(repo.PathFor(".mcp.json"), "{\"mcpServers\":{},\"after\":{\"keep\":true}}");
        await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync();
        using var json = JsonDocument.Parse(File.ReadAllBytes(repo.PathFor(".mcp.json")));
        Assert.True(json.RootElement.GetProperty("mcpServers").TryGetProperty("constellate", out _));
        Assert.Equal("{\"keep\":true}", json.RootElement.GetProperty("after").GetRawText());
    }

    [Fact]
    public async Task LinkedWorktreeUsesHomeWorkingDataButItsOwnMindAndInstructions()
    {
        await using var repo = await Repository.CreateAsync();
        await repo.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@invalid", "commit", "--allow-empty", "-m", "Synthetic fixture");
        var linked = Path.Combine(repo.Root, "linked checkout");
        await repo.GitAsync("worktree", "add", "-b", "fixture-linked", linked);
        await (await WorkspaceInitialization.PlanAsync(linked)).ApplyAsync();
        Assert.Equal("*\n", File.ReadAllText(repo.PathFor(".relate/.gitignore")));
        Assert.False(Directory.Exists(Path.Combine(linked, ".relate")));
        Assert.False(File.Exists(repo.PathFor("AGENTS.md")));
        Assert.False(Directory.Exists(repo.PathFor(".mind")));
        Assert.True(File.Exists(Path.Combine(linked, ".mind", ".gitignore")));
        Assert.True(File.Exists(Path.Combine(linked, "AGENTS.md")));
        Assert.Equal(0, await (await WorkspaceInitialization.PlanAsync(linked)).ApplyAsync());
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("{\"mcpServers\":null}")]
    [InlineData("{\"mcpServers\":{},\"mcpServers\":{}}")]
    [InlineData("{\"unrelated\":{\"key\":1,\"key\":2}}")]
    [InlineData("{\"mcpServers\":{\"constellate\":{\"command\":\"somebody-else\"}}}")]
    public async Task MalformedDuplicateAndConflictingJsonIsRefusedBeforeAnyManagedWrite(string json)
    {
        await using var repo = await Repository.CreateAsync();
        await File.WriteAllTextAsync(repo.PathFor(".mcp.json"), json);
        await Assert.ThrowsAnyAsync<Exception>(() => WorkspaceInitialization.PlanAsync(repo.Workspace));
        Assert.Equal(json, File.ReadAllText(repo.PathFor(".mcp.json")));
        Assert.False(Directory.Exists(repo.PathFor(".relate")));
        Assert.False(Directory.Exists(repo.PathFor(".mind")));
        Assert.False(File.Exists(repo.PathFor("AGENTS.md")));
    }

    [Theory]
    [InlineData("<!-- constellate:begin -->")]
    [InlineData("<!-- constellate:end -->")]
    [InlineData("<!-- constellate:begin -->changed<!-- constellate:end -->")]
    public async Task ExistingConflictingManagedInstructionsAreNeverReplaced(string text)
    {
        await using var repo = await Repository.CreateAsync();
        await File.WriteAllTextAsync(repo.PathFor("AGENTS.md"), text);
        await Assert.ThrowsAsync<InvalidDataException>(() => WorkspaceInitialization.PlanAsync(repo.Workspace));
        Assert.Equal(text, File.ReadAllText(repo.PathFor("AGENTS.md")));
        Assert.False(Directory.Exists(repo.PathFor(".relate")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidEncodingOrExcessiveInputIsRefusedBeforeWrites(bool tooLarge)
    {
        await using var repo = await Repository.CreateAsync();
        await File.WriteAllBytesAsync(repo.PathFor("CLAUDE.md"), tooLarge ? new byte[256 * 1024 + 1] : [0xff, 0xfe, 0x61]);
        await Assert.ThrowsAnyAsync<Exception>(() => WorkspaceInitialization.PlanAsync(repo.Workspace));
        Assert.False(Directory.Exists(repo.PathFor(".relate")));
    }

    [Fact]
    public async Task ChangedTargetAfterPlanningPreservesNewerBytesAndWritesNothing()
    {
        await using var repo = await Repository.CreateAsync();
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        await File.WriteAllTextAsync(repo.PathFor("CLAUDE.md"), "Newer human instructions.");
        await Assert.ThrowsAsync<InvalidDataException>(() => plan.ApplyAsync());
        Assert.Equal("Newer human instructions.", File.ReadAllText(repo.PathFor("CLAUDE.md")));
        Assert.False(Directory.Exists(repo.PathFor(".relate")));
    }

    [Fact]
    public async Task CancellationBeforeApplyWritesNothing()
    {
        await using var repo = await Repository.CreateAsync();
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => plan.ApplyAsync(cancellation.Token));
        Assert.False(Directory.Exists(repo.PathFor(".relate")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterruptedPrefixRetainsRecoveryEvidenceAndFreshPlanConvergesWithoutLosingNewerEdits(bool cancel)
    {
        await using var repo = await Repository.CreateAsync();
        await File.WriteAllTextAsync(repo.PathFor("AGENTS.md"), "Original instructions.\n");
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        using var cancellation = new CancellationTokenSource();
        async Task Apply() => await plan.ApplyAsync(cancellation.Token, (id, boundary) =>
        {
            if (id != 2 || boundary != WorkspaceInitializationPlan.Boundary.BeforeRecheck) return;
            if (cancel) cancellation.Cancel();
            else File.WriteAllText(repo.PathFor("AGENTS.md"), "Newer instructions.\n");
        });
        if (cancel) await Assert.ThrowsAnyAsync<OperationCanceledException>(Apply);
        else await Assert.ThrowsAsync<InvalidDataException>(Apply);
        Assert.True(File.Exists(repo.PathFor(".relate/.gitignore")));
        Assert.True(File.Exists(repo.PathFor(".mind/.gitignore")));
        Assert.Equal(cancel ? "Original instructions.\n" : "Newer instructions.\n", File.ReadAllText(repo.PathFor("AGENTS.md")));
        var recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
        Assert.True(File.Exists(Path.Combine(recovery, "incomplete")));
        Assert.Equal("Original instructions.\n", File.ReadAllText(Path.Combine(recovery, "2.original")));
        Assert.True(File.Exists(Path.Combine(recovery, "2.desired")));
        await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync();
        Assert.StartsWith(cancel ? "Original instructions.\n" : "Newer instructions.\n", File.ReadAllText(repo.PathFor("AGENTS.md")));
        Assert.Equal(0, await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
    }

    [Fact]
    public async Task FinalExistingFileRaceRetainsTheActualDisplacedNewerBytesAndStops()
    {
        await using var repo = await Repository.CreateAsync();
        await File.WriteAllTextAsync(repo.PathFor("AGENTS.md"), "Expected A.\n");
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        await Assert.ThrowsAsync<InvalidDataException>(() => plan.ApplyAsync(CancellationToken.None, (id, boundary) =>
        {
            if (id == 2 && boundary == WorkspaceInitializationPlan.Boundary.BeforePublish)
                File.WriteAllText(repo.PathFor("AGENTS.md"), "Newer B.\n");
            if (id == 2 && boundary == WorkspaceInitializationPlan.Boundary.AfterReplace)
                File.WriteAllText(repo.PathFor("AGENTS.md"), "Still newer C.\n");
        }));
        var recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
        Assert.Equal("Newer B.\n", File.ReadAllText(DisplacedPath(recovery, 2)));
        Assert.Equal("Expected A.\n", File.ReadAllText(Path.Combine(recovery, "2.original")));
        Assert.True(File.Exists(Path.Combine(recovery, "2.desired")), "The desired recovery version must survive publication.");
        Assert.StartsWith("Expected A.\n", File.ReadAllText(Path.Combine(recovery, "2.desired")));
        Assert.Equal("Still newer C.\n", File.ReadAllText(repo.PathFor("AGENTS.md")));
        Assert.True(File.Exists(Path.Combine(recovery, "incomplete")));
        Assert.False(File.Exists(repo.PathFor("CLAUDE.md")));
    }

    [Fact]
    public async Task FinalMissingFileCreationRaceNeverOverwritesTheNewUserFile()
    {
        await using var repo = await Repository.CreateAsync();
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        await Assert.ThrowsAsync<IOException>(() => plan.ApplyAsync(CancellationToken.None, (id, boundary) =>
        {
            if (id == 2 && boundary == WorkspaceInitializationPlan.Boundary.BeforePublish)
                File.WriteAllText(repo.PathFor("AGENTS.md"), "Created by user.\n");
        }));
        Assert.Equal("Created by user.\n", File.ReadAllText(repo.PathFor("AGENTS.md")));
        Assert.False(File.Exists(repo.PathFor("CLAUDE.md")));
        var recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
        Assert.True(File.Exists(Path.Combine(recovery, "incomplete")));
    }

    [Fact]
    public async Task RedirectedManagedDirectoryIsRefusedWithoutTouchingItsOwnedDecoy()
    {
        await using var repo = await Repository.CreateAsync();
        var decoy = Path.Combine(repo.Root, "decoy");
        Directory.CreateDirectory(decoy);
        await File.WriteAllTextAsync(Path.Combine(decoy, "keep"), "unchanged");
        var link = repo.PathFor(".mind");
        if (OperatingSystem.IsWindows()) await repo.JunctionAsync(link, decoy);
        else Directory.CreateSymbolicLink(link, decoy);
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => WorkspaceInitialization.PlanAsync(repo.Workspace));
            Assert.Equal("unchanged", File.ReadAllText(Path.Combine(decoy, "keep")));
            Assert.False(File.Exists(Path.Combine(decoy, ".gitignore")));
            Assert.False(Directory.Exists(repo.PathFor(".relate")));
        }
        finally { Directory.Delete(link); } // Remove only the known link, never recursively follow it.
    }

    [Fact]
    public async Task CliFailureReportsOnlyClosedStatusWithoutConfigurationSecrets()
    {
        await using var repo = await Repository.CreateAsync();
        await File.WriteAllTextAsync(repo.PathFor(".mcp.json"), "{\"secret\":\"synthetic-private-token\",");
        var result = await repo.CliAsync("init", "--workspace", repo.Workspace);
        Assert.Equal(1, result.Exit);
        Assert.Empty(result.Output);
        Assert.Equal("init_failed", result.Error.Trim());
    }

    [Theory]
    [InlineData("The string @AGENTS.md is an example.\n")]
    [InlineData("```text\n@AGENTS.md\n```\n")]
    [InlineData("<!--\n@AGENTS.md\n-->\n")]
    [InlineData("````text\n```\n@AGENTS.md\n```\n````\n")]
    [InlineData("````text\n<!--\n```\n@AGENTS.md\n```\n````\n")]
    public async Task ExamplesAndCommentedImportsDoNotReplaceARealStandaloneClaudeImport(string text)
    {
        await using var repo = await Repository.CreateAsync();
        await File.WriteAllTextAsync(repo.PathFor("CLAUDE.md"), text);
        await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync();
        Assert.Equal(text + "@AGENTS.md\n", File.ReadAllText(repo.PathFor("CLAUDE.md")));
        Assert.Equal(0, await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
    }

    [Fact]
    public async Task DuplicateManagedMarkersAndUnsafeEngineUnignoreAreConflicts()
    {
        await using var repo = await Repository.CreateAsync();
        await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync();
        var agents = File.ReadAllText(repo.PathFor("AGENTS.md"));
        await File.AppendAllTextAsync(repo.PathFor("AGENTS.md"), agents);
        await Assert.ThrowsAsync<InvalidDataException>(() => WorkspaceInitialization.PlanAsync(repo.Workspace));
        await File.WriteAllTextAsync(repo.PathFor("AGENTS.md"), agents);
        await File.AppendAllTextAsync(repo.PathFor(".mind/.gitignore"), "!*.lock\n");
        await Assert.ThrowsAsync<InvalidDataException>(() => WorkspaceInitialization.PlanAsync(repo.Workspace));
        Assert.EndsWith("!*.lock\n", File.ReadAllText(repo.PathFor(".mind/.gitignore")));
    }

    [Fact]
    public async Task AmbientGitOverridesCannotRedirectInitToAnOwnedDecoyRepository()
    {
        await using var repo = await Repository.CreateAsync();
        await using var decoy = await Repository.CreateAsync();
        var result = await repo.CliWithEnvironmentAsync(new Dictionary<string, string>
        {
            ["GIT_DIR"] = decoy.PathFor(".git"), ["GIT_WORK_TREE"] = decoy.Workspace,
            ["GIT_CONFIG_COUNT"] = "1", ["GIT_CONFIG_KEY_0"] = "core.worktree", ["GIT_CONFIG_VALUE_0"] = decoy.Workspace
        }, "init", "--workspace", repo.Workspace);
        Assert.Equal(0, result.Exit);
        Assert.True(File.Exists(repo.PathFor(".mcp.json")));
        Assert.False(File.Exists(decoy.PathFor(".mcp.json")));
        Assert.False(Directory.Exists(decoy.PathFor(".relate")));
    }

    [Fact]
    public async Task ARepositoryConfigThatRedirectsTheRequestedWorktreeIsRefused()
    {
        await using var repo = await Repository.CreateAsync();
        var decoy = Path.Combine(repo.Root, "decoy");
        Directory.CreateDirectory(decoy);
        await repo.GitAsync("config", "core.worktree", decoy);
        await Assert.ThrowsAsync<InvalidDataException>(() => WorkspaceInitialization.PlanAsync(repo.Workspace));
        Assert.False(Directory.Exists(repo.PathFor(".relate")));
        Assert.False(File.Exists(Path.Combine(decoy, "AGENTS.md")));
    }

    [Fact]
    public async Task AnAncestorWorktreeRedirectCannotWriteOutsideTheActualRepository()
    {
        await using var repo = await Repository.CreateAsync();
        await repo.GitAsync("config", "core.worktree", repo.Root);
        await Assert.ThrowsAsync<InvalidDataException>(async () =>
            await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
        foreach (var name in new[] { "AGENTS.md", "CLAUDE.md", ".mcp.json", ".mind" })
        {
            Assert.False(File.Exists(Path.Combine(repo.Root, name)));
            Assert.False(Directory.Exists(Path.Combine(repo.Root, name)));
        }
        Assert.False(Directory.Exists(repo.PathFor(".relate")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DisplacedWindowsBackupHasPrivateAclWhileOriginalTargetAclIsPreserved(bool failAfterReplace)
    {
        if (!OperatingSystem.IsWindows()) return; // The ACL requirement is Windows-specific.
        await using var repo = await Repository.CreateAsync();
        var path = repo.PathFor("AGENTS.md");
        await File.WriteAllTextAsync(path, "Synthetic original content.\n");
        var currentUser = WindowsIdentity.GetCurrent().User!;
        var broad = new FileSecurity();
        broad.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        broad.AddAccessRule(new FileSystemAccessRule(currentUser, FileSystemRights.FullControl, AccessControlType.Allow));
        broad.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.Read, AccessControlType.Allow));
        new FileInfo(path).SetAccessControl(broad);
        var originalAcl = new FileInfo(path).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        if (failAfterReplace)
            await Assert.ThrowsAsync<IOException>(() => plan.ApplyAsync(CancellationToken.None, (id, boundary) =>
            {
                if (id == 2 && boundary == WorkspaceInitializationPlan.Boundary.AfterReplace) throw new IOException("controlled_failure");
            }));
        else await plan.ApplyAsync();
        Assert.True(originalAcl == new FileInfo(path).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access),
            "Original target access rules changed.");
        var recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
        var backup = Path.Combine(recovery, "2.replaced");
        var carrier = Assert.Single(Directory.GetDirectories(recovery, "2.backup-*"));
        var effective = new DirectoryInfo(carrier).GetAccessControl(AccessControlSections.Access).GetAccessRules(true, true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>().Where(rule => OperatingSystem.IsWindows() && (rule.PropagationFlags & PropagationFlags.InheritOnly) == 0).ToArray();
        var effectiveOwner = Assert.Single(effective);
        Assert.True(currentUser.Equals(effectiveOwner.IdentityReference), "carrier_effective_identity_changed");
        Assert.Equal(AccessControlType.Allow, effectiveOwner.AccessControlType);
        Assert.Equal(FileSystemRights.FullControl, effectiveOwner.FileSystemRights);
        Assert.Equal("Synthetic original content.\n", File.ReadAllText(backup));
        var backupAcl = new FileInfo(backup).GetAccessControl();
        Assert.True(backupAcl.AreAccessRulesProtected);
        var rules = backupAcl.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();
        Assert.True(rules.Length == 1, "Private backup has unexpected access entries.");
        var rule = rules[0];
        Assert.True(currentUser == rule.IdentityReference, "Private backup access is not restricted to its owner.");
        Assert.Equal(AccessControlType.Allow, rule.AccessControlType);
        Assert.Equal(FileSystemRights.FullControl, rule.FileSystemRights);
    }

    [Fact]
    public async Task WindowsInheritedTargetAccessAndInheritanceSurvivePrivateStageReplacement()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await Repository.CreateAsync();
        var currentUser = WindowsIdentity.GetCurrent().User!;
        var parent = new DirectorySecurity();
        parent.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (var (identity, rights) in new[]
        {
            (currentUser, FileSystemRights.FullControl),
            (new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.ReadAndExecute)
        })
            parent.AddAccessRule(new FileSystemAccessRule(identity, rights, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(repo.Workspace).SetAccessControl(parent);
        var target = repo.PathFor("AGENTS.md");
        await File.WriteAllTextAsync(target, "Inherited-access fixture.\n");
        var before = new FileInfo(target).GetAccessControl();
        Assert.False(before.AreAccessRulesProtected);
        Assert.Empty(before.GetAccessRules(true, false, typeof(SecurityIdentifier)));
        Assert.True(before.GetAccessRules(false, true, typeof(SecurityIdentifier)).Count == 2, "Fixture inherited access was not established.");
        var signature = before.GetSecurityDescriptorSddlForm(AccessControlSections.Access);
        await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync();
        var after = new FileInfo(target).GetAccessControl();
        Assert.True(signature == after.GetSecurityDescriptorSddlForm(AccessControlSections.Access), "Inherited target access changed during replacement.");
        Assert.False(after.AreAccessRulesProtected);
        Assert.Empty(after.GetAccessRules(true, false, typeof(SecurityIdentifier)));
        var recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
        var backup = new FileInfo(Path.Combine(recovery, "2.replaced")).GetAccessControl();
        Assert.True(backup.AreAccessRulesProtected);
        var backupRules = backup.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();
        Assert.True(backupRules.Length == 1 && backupRules[0].IdentityReference == currentUser, "Backup access is not private.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WindowsAccessRestorationCannotChangeALaterAtomicUserReplacement(bool failAfterUserSave)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md");
        await File.WriteAllTextAsync(target, "Original A.\n");
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        string? currentAccess = null;
        var userSaved = false;
        var error = await Record.ExceptionAsync(() => plan.ApplyAsync(CancellationToken.None, (id, boundary) =>
        {
            if (id != 2) return;
            if (boundary == WorkspaceInitializationPlan.Boundary.BeforePublish) File.WriteAllText(target, "Concurrent B.\n");
            if (boundary != WorkspaceInitializationPlan.Boundary.AfterReplace) return;
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
            var save = repo.PathFor("owned-save-C");
            File.WriteAllText(save, "Later atomic C.\n");
            var access = new FileSecurity();
            access.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            access.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
            // Windows MoveFileEx refuses the held-open destination in this fixture (access/80070005).
            // An editor-style ReplaceFile is supported and atomically installs the separate user object.
            File.Replace(save, target, repo.PathFor("owned-user-previous-publication"));
            new FileInfo(target).SetAccessControl(access); // The simulated user owns C's final access policy.
            currentAccess = new FileInfo(target).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);
            userSaved = true;
            if (failAfterUserSave) throw new IOException("controlled_failure");
        }));
        var category = error is UnauthorizedAccessException ? "access" : error is IOException ? "io" : error is InvalidDataException ? "conflict" : "other";
        Assert.True(userSaved, $"Controlled atomic user-save did not complete: {category}/{error?.HResult:X8}.");
        Assert.True(error is InvalidDataException or IOException or UnauthorizedAccessException, "Concurrent replacement must remain unconfirmed.");
        Assert.Equal("Later atomic C.\n", File.ReadAllText(target));
        Assert.NotNull(currentAccess);
        Assert.True(currentAccess == new FileInfo(target).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access),
            "The later user's access descriptor changed.");
        var recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
        Assert.Equal("Concurrent B.\n", File.ReadAllText(Path.Combine(recovery, "2.replaced")));
        Assert.True(File.Exists(Path.Combine(recovery, "2.windows-expected-access")));
        Assert.True(File.Exists(Path.Combine(recovery, "2.replaced.access")));
        Assert.True(new FileInfo(Path.Combine(recovery, "2.replaced")).GetAccessControl().AreAccessRulesProtected);
    }

    [Fact]
    public async Task WindowsAccessOnlyConcurrentEditIsRefusedBeforeManagedWrites()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md");
        await File.WriteAllTextAsync(target, "Same bytes.\n");
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        var access = new FileSecurity();
        access.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        access.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
        new FileInfo(target).SetAccessControl(access);
        var expected = new FileInfo(target).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);
        await Assert.ThrowsAsync<InvalidDataException>(() => plan.ApplyAsync());
        Assert.Equal("Same bytes.\n", File.ReadAllText(target));
        Assert.True(expected == new FileInfo(target).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access), "Newer access rules changed.");
        Assert.False(Directory.Exists(repo.PathFor(".relate")));
    }

    [Fact]
    public async Task WindowsLateDisplacedAccessConflictRetainsObservedMetadataAndPrivateBackup()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md");
        await File.WriteAllTextAsync(target, "Original A.\n");
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        await Assert.ThrowsAsync<InvalidDataException>(() => plan.ApplyAsync(CancellationToken.None, (id, boundary) =>
        {
            if (id != 2 || boundary != WorkspaceInitializationPlan.Boundary.BeforePublish) return;
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
            var changed = new FileSecurity();
            changed.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            changed.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
            new FileInfo(target).SetAccessControl(changed);
        }));
        var recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
        var expected = new FileSecurity();
        expected.SetSecurityDescriptorBinaryForm(File.ReadAllBytes(Path.Combine(recovery, "2.windows-expected-access")), AccessControlSections.Access);
        var observed = new FileSecurity();
        observed.SetSecurityDescriptorBinaryForm(File.ReadAllBytes(Path.Combine(recovery, "2.replaced.access")), AccessControlSections.Access);
        Assert.False(expected.AreAccessRulesProtected);
        Assert.True(observed.AreAccessRulesProtected);
        Assert.Equal("Original A.\n", File.ReadAllText(Path.Combine(recovery, "2.replaced")));
        Assert.True(File.Exists(Path.Combine(recovery, "incomplete")));
        Assert.False(File.Exists(repo.PathFor("CLAUDE.md")));
    }

    [Fact]
    public async Task WindowsLateNullDaclIsRetainedRawBeforeRejectionAndBackupHardening()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md");
        await File.WriteAllTextAsync(target, "Original A.\n");
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        var advanced = false;
        await Assert.ThrowsAsync<InvalidDataException>(() => plan.ApplyAsync(CancellationToken.None, (id, boundary) =>
        {
            if (id != 2) return;
            if (boundary == WorkspaceInitializationPlan.Boundary.AfterReplace) advanced = true;
            if (boundary != WorkspaceInitializationPlan.Boundary.BeforePublish) return;
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
            File.WriteAllText(target, "Actual displaced B.\n");
            var changed = new FileSecurity();
            changed.SetSecurityDescriptorSddlForm("D:NO_ACCESS_CONTROL", AccessControlSections.Access);
            new FileInfo(target).SetAccessControl(changed); // Only this owned fixture simulates a user's late unsupported descriptor.
            Assert.True(new RawSecurityDescriptor(new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), 0).DiscretionaryAcl is null,
                "The controlled late descriptor was not null.");
        }));
        var recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
        Assert.True(File.Exists(Path.Combine(recovery, "2.replaced.access")), "Observed raw access metadata was lost before validation.");
        Assert.True(new RawSecurityDescriptor(File.ReadAllBytes(Path.Combine(recovery, "2.replaced.access")), 0).DiscretionaryAcl is null,
            "The retained observation did not preserve null semantics.");
        Assert.NotNull(new RawSecurityDescriptor(File.ReadAllBytes(Path.Combine(recovery, "2.windows-expected-access")), 0).DiscretionaryAcl);
        Assert.Equal("Original A.\n", File.ReadAllText(Path.Combine(recovery, "2.original")));
        Assert.StartsWith("Original A.\n", File.ReadAllText(Path.Combine(recovery, "2.desired")));
        Assert.Equal("Actual displaced B.\n", File.ReadAllText(Path.Combine(recovery, "2.replaced")));
        Assert.Equal(File.ReadAllBytes(Path.Combine(recovery, "2.desired")), File.ReadAllBytes(target));
        var backup = new FileInfo(Path.Combine(recovery, "2.replaced")).GetAccessControl();
        var rules = backup.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();
        Assert.True(backup.AreAccessRulesProtected && rules.Length == 1 && rules[0].IdentityReference == WindowsIdentity.GetCurrent().User,
            "Observed backup was not restricted privately.");
        Assert.False(advanced);
        Assert.True(File.Exists(Path.Combine(recovery, "incomplete")));
        Assert.False(File.Exists(repo.PathFor("CLAUDE.md")));
    }

    [Fact]
    public async Task WindowsMetadataOnlyHandleTemporarilyBlocksMoveOverwriteWithoutLosingEitherFile()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("owned-target");
        var save = repo.PathFor("owned-save");
        var access = new FileSecurity();
        access.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        access.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
        await File.WriteAllTextAsync(target, "Target A.");
        await File.WriteAllTextAsync(save, "Save C.");
        new FileInfo(target).SetAccessControl(access);
        new FileInfo(save).SetAccessControl(access);
        File.Move(save, target, overwrite: true); // Control: same access policy, no retained handle.
        Assert.Equal("Save C.", File.ReadAllText(target));
        await File.WriteAllTextAsync(target, "Target A.");
        await File.WriteAllTextAsync(save, "Save C.");
        new FileInfo(save).SetAccessControl(access);
        var targetAccess = new FileInfo(target).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);
        var saveAccess = new FileInfo(save).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);
        using (new FileInfo(target).Create(FileMode.Open, FileSystemRights.ReadPermissions | FileSystemRights.ChangePermissions,
                   FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.None, null))
        {
            var error = Record.Exception(() => File.Move(save, target, overwrite: true));
            Assert.True(error is UnauthorizedAccessException && error.HResult == unchecked((int)0x80070005),
                "The controlled held-handle Move outcome changed.");
            Assert.Equal("Target A.", File.ReadAllText(target));
            Assert.Equal("Save C.", File.ReadAllText(save));
            Assert.True(targetAccess == new FileInfo(target).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access), "Target access changed on refused Move.");
            Assert.True(saveAccess == new FileInfo(save).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access), "Save access changed on refused Move.");
        }
        File.Move(save, target, overwrite: true); // Same surviving source/target, only the metadata handle is now closed.
        Assert.Equal("Save C.", File.ReadAllText(target));
        Assert.False(File.Exists(save));
        Assert.True(saveAccess == new FileInfo(target).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access), "Installed save access changed.");
    }

    [Fact]
    public async Task UnixExistingInitializationPreservesRestrictiveModeAndAllRecoveryVersions()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md");
        const UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        await File.WriteAllTextAsync(target, "Original A.\n");
        File.SetUnixFileMode(target, mode);
        await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync();
        Assert.Equal(mode, File.GetUnixFileMode(target));
        var recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
        Assert.Equal("Original A.\n", File.ReadAllText(Path.Combine(recovery, "2.original")));
        Assert.Equal("Original A.\n", File.ReadAllText(DisplacedPath(recovery, 2)));
        Assert.Equal(File.ReadAllBytes(target), File.ReadAllBytes(Path.Combine(recovery, "2.desired")));
        Assert.True(File.Exists(Path.Combine(recovery, "2.exchanged")));
        Assert.Equal(0, await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
    }

    [Fact]
    public async Task UnixAtomicSaveRaceRetainsActualDisplacedBAndDoesNotRollBackOverC()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md");
        const UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        await File.WriteAllTextAsync(target, "Original A.\n");
        File.SetUnixFileMode(target, mode);
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        await Assert.ThrowsAsync<InvalidDataException>(() => plan.ApplyAsync(CancellationToken.None, (id, boundary) =>
        {
            if (id != 2) return;
            var replacement = boundary switch
            {
                WorkspaceInitializationPlan.Boundary.BeforePublish => "Atomic B.\n",
                WorkspaceInitializationPlan.Boundary.AfterReplace => "Later atomic C.\n",
                _ => null
            };
            if (replacement is null) return;
            if (OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("unix_test_only");
            var save = repo.PathFor("owned-save-" + Guid.NewGuid().ToString("N"));
            File.WriteAllText(save, replacement);
            File.SetUnixFileMode(save, mode);
            File.Move(save, target, overwrite: true); // Same-directory atomic user save; no cross-volume fallback.
        }));
        var recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
        Assert.Equal("Original A.\n", File.ReadAllText(Path.Combine(recovery, "2.original")));
        Assert.StartsWith("Original A.\n", File.ReadAllText(Path.Combine(recovery, "2.desired")));
        Assert.Equal("Atomic B.\n", File.ReadAllText(DisplacedPath(recovery, 2)));
        Assert.Equal("Later atomic C.\n", File.ReadAllText(target));
        Assert.Equal(mode, File.GetUnixFileMode(target));
        Assert.True(File.Exists(Path.Combine(recovery, "incomplete")));
    }

    [Fact]
    public async Task UnixModeOnlyConcurrentEditIsAConflictBeforeManagedWrites()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md");
        const UnixFileMode original = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        const UnixFileMode changed = original | UnixFileMode.GroupRead;
        await File.WriteAllTextAsync(target, "Unchanged bytes.\n");
        File.SetUnixFileMode(target, original);
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        File.SetUnixFileMode(target, changed);
        await Assert.ThrowsAsync<InvalidDataException>(() => plan.ApplyAsync());
        Assert.Equal("Unchanged bytes.\n", File.ReadAllText(target));
        Assert.Equal(changed, File.GetUnixFileMode(target));
        Assert.False(Directory.Exists(repo.PathFor(".relate")));
    }

    [Fact]
    public async Task UnixExchangeFailureLeavesCurrentBytesAndModeUntouched()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md");
        const UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead;
        await File.WriteAllTextAsync(target, "Keep current bytes.\n");
        File.SetUnixFileMode(target, mode);
        Assert.Throws<IOException>(() => UnixFileExchange.Exchange(repo.PathFor("missing-publication"), target));
        Assert.Equal("Keep current bytes.\n", File.ReadAllText(target));
        Assert.Equal(mode, File.GetUnixFileMode(target));
        Assert.False(File.Exists(repo.PathFor("missing-publication")));
    }

    [Fact]
    public async Task UnixNativeExchangeSwapsBothExistingSlotsWithTheirModes()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS()) return;
        await using var repo = await Repository.CreateAsync();
        var left = repo.PathFor("left");
        var right = repo.PathFor("right");
        const UnixFileMode leftMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        const UnixFileMode rightMode = leftMode | UnixFileMode.GroupRead;
        await File.WriteAllTextAsync(left, "Left original.");
        await File.WriteAllTextAsync(right, "Right original.");
        File.SetUnixFileMode(left, leftMode);
        File.SetUnixFileMode(right, rightMode);
        UnixFileExchange.Exchange(left, right);
        Assert.Equal("Right original.", File.ReadAllText(left));
        Assert.Equal("Left original.", File.ReadAllText(right));
        Assert.Equal(rightMode, File.GetUnixFileMode(left));
        Assert.Equal(leftMode, File.GetUnixFileMode(right));
    }

    private static string DisplacedPath(string recovery, int id) => Path.Combine(recovery,
        id + (OperatingSystem.IsWindows() ? ".replaced" : ".publish"));

    [Fact]
    public async Task FixtureTempAncestorAliasIsResolvedButProductionStillRejectsTheAliasPath()
    {
        await using var outer = await Repository.CreateAsync();
        var physical = Path.Combine(outer.Root, "actual temporary base");
        var alias = Path.Combine(outer.Root, "temporary ancestor alias");
        Directory.CreateDirectory(physical);
        if (OperatingSystem.IsWindows()) await outer.JunctionAsync(alias, physical);
        else Directory.CreateSymbolicLink(alias, physical);
        try
        {
            await using var nested = await Repository.CreateAsync(alias);
            await (await WorkspaceInitialization.PlanAsync(nested.Workspace)).ApplyAsync();
            Assert.True(nested.Root.StartsWith(physical + Path.DirectorySeparatorChar, StringComparison.Ordinal),
                "The fixture must use the physical temporary base.");
            var before = File.ReadAllBytes(nested.PathFor(".mcp.json"));
            var aliasedWorkspace = Path.Combine(alias, Path.GetRelativePath(physical, nested.Workspace));
            await Assert.ThrowsAsync<InvalidDataException>(() => WorkspaceInitialization.PlanAsync(aliasedWorkspace));
            Assert.Equal(before, File.ReadAllBytes(nested.PathFor(".mcp.json")));
        }
        finally { Directory.Delete(alias); } // Remove only this owned link, never its target recursively.
        Assert.Empty(Directory.EnumerateFileSystemEntries(physical));
    }

    [Theory]
    [InlineData("invalid-name")]
    [InlineData("name=value")]
    [InlineData("with space")]
    public async Task InvalidEnvironmentVariableNamesFailWithOnlyTheClosedBridgeError(string variable)
    {
        await using var repo = await Repository.CreateAsync();
        var result = await repo.CliAsync("bridge", "--connection-env", variable);
        Assert.Equal(1, result.Exit);
        Assert.Empty(result.Output);
        Assert.Equal("bridge_start_failed", result.Error.Trim());
    }

    [Fact]
    public async Task OriginalPostReplaceFailureSurvivesRetentionFailureWithPrivateActualBackup()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md"); await File.WriteAllTextAsync(target, "Actual displaced A.\n");
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        var primary = new InvalidOperationException("controlled_primary");
        string? recovery = null;
        var error = await Record.ExceptionAsync(() => plan.ApplyAsync(default, (id, boundary) =>
        {
            if (id != 2) return;
            if (boundary == WorkspaceInitializationPlan.Boundary.BeforePublish)
            {
                recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
                File.WriteAllText(Path.Combine(recovery, "2.replaced"), "Existing recovery slot.\n");
            }
            if (boundary == WorkspaceInitializationPlan.Boundary.AfterReplace) throw primary;
        }));
        Assert.Same(primary, error);
        var failures = Assert.IsAssignableFrom<IReadOnlyList<string>>(primary.Data["Constellate.CleanupFailures/v1"]);
        Assert.Contains("initialization.backup.retain:System.IO.IOException", failures);
        Assert.NotNull(recovery);
        Assert.Equal("Existing recovery slot.\n", File.ReadAllText(Path.Combine(recovery, "2.replaced")));
        var actual = Path.Combine(Assert.Single(Directory.GetDirectories(recovery, "2.backup-*")), "original");
        Assert.Equal("Actual displaced A.\n", File.ReadAllText(actual));
        var policy = new FileInfo(actual).GetAccessControl(AccessControlSections.Access);
        Assert.True(policy.AreAccessRulesProtected);
        var owner = Assert.Single(policy.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>());
        Assert.True(WindowsIdentity.GetCurrent().User!.Equals(owner.IdentityReference), "retained_backup_identity_changed");
        Assert.True(File.Exists(Path.Combine(recovery, "incomplete")));
    }

    [Fact]
    public async Task NativeReplacementFailureSurvivesBackupSnapshotFailureAndStillRetainsActualBackup()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md"); await File.WriteAllTextAsync(target, "Actual native backup A.\n");
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        var primary = new IOException("controlled_native_primary");
        plan.WindowsReplacement = (staged, destination, backup) => { File.Replace(staged, destination, backup); throw primary; };
        string? recovery = null;
        var error = await Record.ExceptionAsync(() => plan.ApplyAsync(default, (id, boundary) =>
        {
            if (id != 2 || boundary != WorkspaceInitializationPlan.Boundary.BeforePublish) return;
            recovery = Assert.Single(Directory.GetDirectories(repo.PathFor(".relate/init")));
            File.WriteAllText(Path.Combine(recovery, "2.replaced.access"), "Existing snapshot slot.\n");
        }));
        Assert.Same(primary, error); Assert.NotNull(recovery);
        var failures = Assert.IsAssignableFrom<IReadOnlyList<string>>(primary.Data["Constellate.CleanupFailures/v1"]);
        Assert.Contains("initialization.backup.capture:System.IO.IOException", failures);
        Assert.Equal("Existing snapshot slot.\n", File.ReadAllText(Path.Combine(recovery, "2.replaced.access")));
        var backup = Path.Combine(recovery, "2.replaced");
        Assert.Equal("Actual native backup A.\n", File.ReadAllText(backup));
        var access = new FileInfo(backup).GetAccessControl(AccessControlSections.Access);
        Assert.True(access.AreAccessRulesProtected);
        Assert.True(File.Exists(Path.Combine(recovery, "incomplete")));
    }

    internal sealed class Repository(string root, string workspace, string temporaryRoot) : IAsyncDisposable
    {
        public string Root { get; } = root;
        public string Workspace { get; } = workspace;
        public string PathFor(string relative) => Path.Combine(Workspace, relative.Replace('/', Path.DirectorySeparatorChar));
        public static async Task<Repository> CreateAsync(string? temporaryBase = null)
        {
            var temporaryRoot = PhysicalTemporaryBase(temporaryBase ?? Path.GetTempPath());
            var root = Path.Combine(temporaryRoot, "constellate-init-" + Guid.NewGuid().ToString("N"));
            var workspace = Path.Combine(root, "main checkout");
            Directory.CreateDirectory(workspace);
            var repo = new Repository(root, workspace, temporaryRoot);
            try { await repo.GitAsync("init", "--template=", workspace); return repo; }
            catch { await repo.DisposeAsync(); throw; }
        }

        private static string PhysicalTemporaryBase(string value)
        {
            // System temp may have a linked ancestor (for example macOS /var). Resolve only
            // fixture setup paths; production must still refuse a caller's redirected workspace.
            var path = Path.GetFullPath(value);
            for (var links = 0; links < 40; links++)
            {
                var current = Path.GetPathRoot(path)!;
                var parts = path[current.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
                var redirected = false;
                for (var index = 0; index < parts.Length; index++)
                {
                    var directory = new DirectoryInfo(Path.Combine(current, parts[index]));
                    if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                    {
                        var target = directory.ResolveLinkTarget(returnFinalTarget: true)
                            ?? throw new IOException("Cannot resolve the fixture temporary base.");
                        path = Path.Combine([target.FullName, .. parts[(index + 1)..]]);
                        redirected = true;
                        break; // Also resolve any ancestor links in the target's own path.
                    }
                    current = directory.FullName;
                }
                if (!redirected) return Path.TrimEndingDirectorySeparator(current);
            }
            throw new IOException("Cannot resolve the fixture temporary base.");
        }
        public async Task<string> GitAsync(params string[] arguments)
        {
            var start = new ProcessStartInfo("git") { WorkingDirectory = Workspace };
            foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase)).ToArray()) start.Environment.Remove(key);
            start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
            start.Environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
            foreach (var argument in arguments) start.ArgumentList.Add(argument);
            var result = await RunAsync(start);
            Assert.True(result.Exit == 0, "Synthetic Git fixture setup failed.");
            return result.Output;
        }
        public Task<(int Exit, string Output, string Error)> CliAsync(params string[] arguments) => CliWithEnvironmentAsync(new Dictionary<string, string>(), arguments);
        public Task<(int Exit, string Output, string Error)> CliWithEnvironmentAsync(IReadOnlyDictionary<string, string> environment, params string[] arguments)
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet") { WorkingDirectory = Workspace };
            start.ArgumentList.Add(typeof(MindHost).Assembly.Location);
            foreach (var argument in arguments) start.ArgumentList.Add(argument);
            start.Environment.Remove("CONSTELLATE_TEST_ABSENT_HANDOFF");
            foreach (var (key, value) in environment) start.Environment[key] = value;
            return RunAsync(start);
        }
        public async Task JunctionAsync(string link, string target)
        {
            var start = new ProcessStartInfo("cmd.exe");
            foreach (var arg in new[] { "/d", "/c", "mklink", "/J", link, target }) start.ArgumentList.Add(arg);
            var result = await RunAsync(start);
            Assert.True(result.Exit == 0, "Synthetic owned junction setup failed.");
        }
        private static async Task<(int Exit, string Output, string Error)> RunAsync(ProcessStartInfo start)
        {
            start.UseShellExecute = false; start.CreateNoWindow = true;
            start.RedirectStandardOutput = true; start.RedirectStandardError = true;
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            try { await process.WaitForExitAsync(timeout.Token); }
            finally
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
                await Task.WhenAll(output, error);
            }
            return (process.ExitCode, await output, await error);
        }
        public async ValueTask DisposeAsync()
        {
            var root = Path.GetFullPath(Root);
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!string.Equals(Path.GetDirectoryName(root), temporaryRoot, comparison) ||
                !Path.GetFileName(root).StartsWith("constellate-init-", StringComparison.Ordinal) ||
                (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("Invalid fixture cleanup scope.");
            // Git marks owned fixture objects read-only on Windows. Never traverse a redirected entry.
            foreach (var file in Directory.EnumerateFiles(root, "*", new EnumerationOptions
                         { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }))
            {
                var attributes = File.GetAttributes(file);
                if ((attributes & FileAttributes.ReadOnly) != 0) File.SetAttributes(file, attributes & ~FileAttributes.ReadOnly);
            }
            // On Windows a child process (git, or a watcher's git) that has just ended can hold a handle in the checkout for a
            // moment under load: RealLedgerFlowTests.GitWatcherLostOrRawAcknowledgement… failed here, in its cleanup only, in the
            // full runs of 7 and 8 December. Retry briefly, as the store's source fixture does; a handle still held after two
            // seconds, and any other failure, still fail the test.
            for (var attempt = 1; ; attempt++)
            {
                try { Directory.Delete(root, recursive: true); break; }
                catch (IOException) when (OperatingSystem.IsWindows() && attempt < 20) { await Task.Delay(100); }
                catch (UnauthorizedAccessException) when (OperatingSystem.IsWindows() && attempt < 20) { await Task.Delay(100); }
            }
        }
    }
}
