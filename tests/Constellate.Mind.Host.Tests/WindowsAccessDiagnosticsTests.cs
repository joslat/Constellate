using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Mind.Host.Tests;

/// <summary>Fixed comparison evidence and narrowly scoped final-setter verification. Diagnostic mapping grants nothing.</summary>
public sealed class WindowsAccessDiagnosticsTests(ITestOutputHelper output)
{
    [Fact]
    public void BackupAdmissionAcceptsTheObservedTwoLostInheritedMarkersWithoutMutatingSnapshots()
    {
        if (!OperatingSystem.IsWindows()) return;
        var expected = Bytes("D:(A;ID;FR;;;WD)(A;ID;FW;;;AU)(A;ID;FX;;;AN)");
        var changed = new RawSecurityDescriptor(expected, 0);
        changed.DiscretionaryAcl![0].AceFlags &= ~AceFlags.Inherited;
        changed.DiscretionaryAcl[1].AceFlags &= ~AceFlags.Inherited;
        var observed = Binary(changed);
        var originalExpected = expected.ToArray(); var originalObserved = observed.ToArray();
        Assert.True(WorkspaceInitializationPlan.MatchesDisplacedWindowsAccess(observed, expected), "observed_loss_only_backup_rejected");
        Assert.True(expected.AsSpan().SequenceEqual(originalExpected), "expected_snapshot_changed");
        Assert.True(observed.AsSpan().SequenceEqual(originalObserved), "observed_snapshot_changed");
    }

    [Theory]
    [InlineData("exact", true)]
    [InlineData("exact-current", true)]
    [InlineData("exact-protected", true)]
    [InlineData("single-loss", true)]
    [InlineData("all-loss", true)]
    [InlineData("gain", false)]
    [InlineData("balanced-loss-gain", false)]
    [InlineData("other-flag", false)]
    [InlineData("control", false)]
    [InlineData("protected", false)]
    [InlineData("current", false)]
    [InlineData("inherit-request", false)]
    [InlineData("null-expected", false)]
    [InlineData("null-observed", false)]
    [InlineData("both-null", false)]
    [InlineData("order", false)]
    [InlineData("count", false)]
    [InlineData("revision", false)]
    [InlineData("sid", false)]
    [InlineData("rights", false)]
    [InlineData("generic-only", false)]
    [InlineData("type", false)]
    [InlineData("callback", false)]
    [InlineData("opaque", false)]
    [InlineData("object", false)]
    public void BackupAdmissionKeepsEveryOtherOrderedAccessFactExact(string change, bool matches)
    {
        if (!OperatingSystem.IsWindows()) return;
        var expected = new RawSecurityDescriptor("D:(A;ID;FR;;;WD)(A;ID;FW;;;AU)(A;;FX;;;AN)");
        var observed = new RawSecurityDescriptor(Binary(expected), 0);
        observed.DiscretionaryAcl![0].AceFlags &= ~AceFlags.Inherited;
        switch (change)
        {
            case "exact": observed = new RawSecurityDescriptor(Binary(expected), 0); break;
            case "exact-current":
                expected.SetFlags(expected.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited);
                observed = new RawSecurityDescriptor(Binary(expected), 0); break;
            case "exact-protected":
                expected.SetFlags(expected.ControlFlags | ControlFlags.DiscretionaryAclProtected);
                observed = new RawSecurityDescriptor(Binary(expected), 0); break;
            case "single-loss": break;
            case "all-loss": observed.DiscretionaryAcl[1].AceFlags &= ~AceFlags.Inherited; break;
            case "gain": observed.DiscretionaryAcl[0].AceFlags |= AceFlags.Inherited; observed.DiscretionaryAcl[2].AceFlags |= AceFlags.Inherited; break;
            case "balanced-loss-gain": observed.DiscretionaryAcl[2].AceFlags |= AceFlags.Inherited; break;
            case "other-flag": observed.DiscretionaryAcl[0].AceFlags |= AceFlags.InheritOnly; break;
            case "control": observed.SetFlags(observed.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited); break;
            case "protected":
                expected.SetFlags(expected.ControlFlags | ControlFlags.DiscretionaryAclProtected);
                observed.SetFlags(observed.ControlFlags | ControlFlags.DiscretionaryAclProtected); break;
            case "current":
                expected.SetFlags(expected.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited);
                observed.SetFlags(observed.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited); break;
            case "inherit-request":
                expected.SetFlags(expected.ControlFlags | ControlFlags.DiscretionaryAclAutoInheritRequired);
                observed.SetFlags(observed.ControlFlags | ControlFlags.DiscretionaryAclAutoInheritRequired); break;
            case "null-expected": expected.DiscretionaryAcl = null; break;
            case "null-observed": observed.DiscretionaryAcl = null; break;
            case "both-null": expected.DiscretionaryAcl = null; observed.DiscretionaryAcl = null; break;
            case "order":
                var first = observed.DiscretionaryAcl[1]; var second = observed.DiscretionaryAcl[2];
                observed.DiscretionaryAcl[1] = second; observed.DiscretionaryAcl[2] = first; break;
            case "count": observed.DiscretionaryAcl.RemoveAce(2); break;
            case "revision":
                var revised = new RawAcl(GenericAcl.AclRevisionDS, observed.DiscretionaryAcl.Count);
                foreach (GenericAce ace in observed.DiscretionaryAcl) revised.InsertAce(revised.Count, ace.Copy());
                observed.DiscretionaryAcl = revised; break;
            case "sid": ((KnownAce)observed.DiscretionaryAcl[0]).SecurityIdentifier = new SecurityIdentifier(WellKnownSidType.AnonymousSid, null); break;
            case "rights": ((KnownAce)observed.DiscretionaryAcl[0]).AccessMask = (int)FileSystemRights.FullControl; break;
            case "generic-only": ((KnownAce)observed.DiscretionaryAcl[0]).AccessMask = unchecked((int)0x80000000); break;
            case "type": observed.DiscretionaryAcl[0] = new CommonAce(AceFlags.None, AceQualifier.AccessDenied,
                (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), false, null); break;
            case "callback": observed.DiscretionaryAcl[0] = new CommonAce(AceFlags.None, AceQualifier.AccessAllowed,
                (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), true, null); break;
            case "opaque":
                expected.DiscretionaryAcl![0] = new CommonAce(AceFlags.Inherited, AceQualifier.AccessAllowed,
                    (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), true, [0, 0, 0, 0]);
                observed.DiscretionaryAcl[0] = new CommonAce(AceFlags.None, AceQualifier.AccessAllowed,
                    (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), true, [1, 0, 0, 0]); break;
            case "object":
                expected.DiscretionaryAcl = new RawAcl(GenericAcl.AclRevisionDS, 1);
                observed.DiscretionaryAcl = new RawAcl(GenericAcl.AclRevisionDS, 1);
                expected.DiscretionaryAcl.InsertAce(0, new ObjectAce(AceFlags.Inherited, AceQualifier.AccessAllowed,
                    (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), ObjectAceFlags.ObjectAceTypePresent,
                    Guid.Empty, Guid.Empty, false, null));
                observed.DiscretionaryAcl.InsertAce(0, new ObjectAce(AceFlags.None, AceQualifier.AccessAllowed,
                    (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), ObjectAceFlags.ObjectAceTypePresent,
                    new Guid("00000000-0000-0000-0000-000000000001"), Guid.Empty, false, null)); break;
            default: throw new InvalidOperationException("unknown_controlled_case");
        }
        var expectedBytes = Binary(expected); var observedBytes = Binary(observed);
        var retainedExpected = expectedBytes.ToArray(); var retainedObserved = observedBytes.ToArray();
        Assert.Equal(matches, WorkspaceInitializationPlan.MatchesDisplacedWindowsAccess(observedBytes, expectedBytes));
        Assert.True(expectedBytes.AsSpan().SequenceEqual(retainedExpected), "expected_snapshot_changed");
        Assert.True(observedBytes.AsSpan().SequenceEqual(retainedObserved), "observed_snapshot_changed");
    }

    [Fact]
    public async Task ControlledPlannedInheritedMarkerLossIsRejectedByPreflightWithoutWrites()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var target = repo.PathFor("AGENTS.md");
        var actual = await CreateLegacyTargetAsync(repo, firstExplicit: true);
        var expected = new RawSecurityDescriptor(actual, 0);
        Assert.Equal(AceFlags.None, expected.DiscretionaryAcl![0].AceFlags & AceFlags.Inherited);
        expected.DiscretionaryAcl[0].AceFlags |= AceFlags.Inherited;
        var plannedAccess = Binary(expected);
        var original = File.ReadAllBytes(target);
        // A controlled prior snapshot isolates the real preflight comparison, without claiming local native reproduction.
        var plan = new WorkspaceInitializationPlan(repo.Workspace,
            [new(2, target, original, [.. original, (byte)'x'], null, plannedAccess)]);
        Assert.True(WorkspaceInitializationPlan.MatchesDisplacedWindowsAccess(actual, plannedAccess));
        Assert.False(Describe(plannedAccess, actual).ExactAccessSddlEqual);
        await Assert.ThrowsAsync<InvalidDataException>(() => plan.ApplyAsync());
        Assert.False(Directory.Exists(repo.PathFor(".relate")));
        Assert.True(actual.AsSpan().SequenceEqual(new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()),
            "concurrent_access_changed");
        Assert.True(original.AsSpan().SequenceEqual(File.ReadAllBytes(target)), "current_bytes_changed");
    }

    [Fact]
    public async Task ControlledLegacyInheritedShapeSurvivesRealPrivateBackupReplacement()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var before = await CreateLegacyTargetAsync(repo);
        var target = repo.PathFor("AGENTS.md");
        output.WriteLine("legacy_before:" + JsonSerializer.Serialize(Describe(before, before)));
        var error = await Record.ExceptionAsync(async () => await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
        var runs = Runs(repo.PathFor(".relate/init"));
        var expected = runs.Length == 1 ? ReadSnapshot(Path.Combine(runs[0], "2.windows-expected-access")) : null;
        var observed = runs.Length == 1 ? ReadSnapshot(Path.Combine(runs[0], "2.replaced.access")) : null;
        var comparison = Describe(expected, observed);
        output.WriteLine("legacy_after:" + JsonSerializer.Serialize(comparison));
        output.WriteLine("legacy_publisher:" + JsonSerializer.Serialize(Describe(expected,
            new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm())));
        Assert.True(error is null, "controlled_legacy_init:" + JsonSerializer.Serialize(comparison));
        Assert.True(comparison.ExactAccessSddlEqual);
        Assert.Contains("<!-- constellate:begin -->", File.ReadAllText(target));
        Assert.Equal(0, await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
    }

    [SupportedOSPlatform("windows")]
    private static async Task<byte[]> CreateLegacyTargetAsync(WorkspaceInitializationTests.Repository repo, bool firstExplicit = false,
        string relativePath = "AGENTS.md", string contents = "Synthetic legacy-inherited instructions.\n")
    {
        var target = repo.PathFor(relativePath);
        var parent = new DirectorySecurity();
        parent.SetSecurityDescriptorSddlForm($"D:P(A;OICI;FA;;;{WindowsIdentity.GetCurrent().User!.Value})(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)", AccessControlSections.Access);
        new DirectoryInfo(repo.Workspace).SetAccessControl(parent);
        var access = new FileSecurity();
        var templatePath = repo.PathFor("owned-inherited-template");
        await File.WriteAllTextAsync(templatePath, "Synthetic inheritance template.");
        var legacy = new RawSecurityDescriptor(new FileInfo(templatePath).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), 0);
        legacy.SetFlags(legacy.ControlFlags & ~ControlFlags.DiscretionaryAclAutoInherited);
        if (firstExplicit) legacy.DiscretionaryAcl![0].AceFlags &= ~AceFlags.Inherited;
        var legacyBytes = new byte[legacy.BinaryLength];
        legacy.GetBinaryForm(legacyBytes, 0);
        access.SetSecurityDescriptorBinaryForm(legacyBytes, AccessControlSections.Access);
        using (var file = new FileInfo(target).Create(FileMode.CreateNew, FileSystemRights.FullControl, FileShare.None, 4096, FileOptions.None, access))
        {
            file.Write(System.Text.Encoding.UTF8.GetBytes(contents));
            file.Flush(flushToDisk: true);
        }
        return new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task NestedLegacyMindIgnorePreservesExactContentAndAccess(bool repositoryLocal, bool legacyAccess)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await NestedMindRepositoryAsync(repositoryLocal);
        var target = repo.PathFor(".mind/.gitignore");
        const string original = ".cypherlite/\n*.lock\n";
        if (legacyAccess) await CreateLegacyTargetAsync(repo, relativePath: ".mind/.gitignore", contents: original);
        else await File.WriteAllTextAsync(target, original);
        var before = WorkspaceInitializationPlan.ReadWindowsAccess(target);
        var error = await Record.ExceptionAsync(async () => await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
        var summary = DescribeOwnedInitializationFailure(repo, out var archive);
        var current = WorkspaceInitializationPlan.ReadWindowsAccess(target);
        output.WriteLine("nested_mind_ignore:" + JsonSerializer.Serialize(new
        {
            RepositoryLocal = repositoryLocal, LegacyAccess = legacyAccess, Succeeded = error is null,
            Recovery = JsonSerializer.Deserialize<JsonElement>(summary), Publisher = Describe(before, current)
        }));
        Assert.True(error is null, "nested_mind_initialization_failed:" + summary);
        Assert.NotNull(archive);
        Assert.True(before.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(archive!, "1.windows-expected-access"))),
            "nested_expected_snapshot_changed");
        Assert.True(WorkspaceInitializationPlan.MatchesDisplacedWindowsAccess(
            File.ReadAllBytes(Path.Combine(archive!, "1.replaced.access")), before), "nested_displaced_access_rejected");
        Assert.True(WorkspaceInitializationPlan.MatchesRestoredWindowsAccess(current, before), "nested_publisher_access_changed");
        var run = Assert.Single(Runs(repo.PathFor(".relate/init")));
        Assert.Equal(original, await File.ReadAllTextAsync(Path.Combine(run, "1.original")));
        Assert.Equal(original, await File.ReadAllTextAsync(Path.Combine(run, "1.replaced")));
        AssertPrivateBackup(Path.Combine(run, "1.replaced"));
        Assert.Equal(original + ".cypherlite.writer\n", await File.ReadAllTextAsync(target));
        Assert.True(File.Exists(Path.Combine(run, "complete")));
        Assert.False(File.Exists(Path.Combine(run, "incomplete")));
        await AssertUnrelatedMindFilesAsync(repo);
        Assert.Equal(0, await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NestedMindIgnoreRejectsAChangedDisplacedPolicyAndRetainsPrivateRecovery(bool repositoryLocal)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await NestedMindRepositoryAsync(repositoryLocal);
        var target = repo.PathFor(".mind/.gitignore");
        const string original = ".cypherlite/\n*.lock\n";
        await File.WriteAllTextAsync(target, original);
        var before = WorkspaceInitializationPlan.ReadWindowsAccess(target);
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        byte[]? concurrent = null;
        var error = await Record.ExceptionAsync(() => plan.ApplyAsync(CancellationToken.None, (id, boundary) =>
        {
            if (id != 1 || boundary != WorkspaceInitializationPlan.Boundary.BeforePublish) return;
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
            var changed = new FileSecurity(); changed.SetSecurityDescriptorBinaryForm(before, AccessControlSections.Access);
            changed.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                FileSystemRights.Read, AccessControlType.Allow));
            new FileInfo(target).SetAccessControl(changed);
            concurrent = WorkspaceInitializationPlan.ReadWindowsAccess(target);
        }));
        var summary = DescribeOwnedInitializationFailure(repo, out var archive);
        var current = WorkspaceInitializationPlan.ReadWindowsAccess(target);
        output.WriteLine("nested_mind_rejection:" + JsonSerializer.Serialize(new
        {
            RepositoryLocal = repositoryLocal, Recovery = JsonSerializer.Deserialize<JsonElement>(summary),
            ConcurrentToPublisher = Describe(concurrent, current), ExpectedToPublisher = Describe(before, current)
        }));
        Assert.IsType<InvalidDataException>(error);
        Assert.Equal("initialization_conflict", error!.Message);
        Assert.NotNull(concurrent);
        Assert.False(WorkspaceInitializationPlan.MatchesDisplacedWindowsAccess(concurrent!, before));
        Assert.NotNull(archive);
        Assert.True(before.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(archive!, "1.windows-expected-access"))),
            "nested_expected_snapshot_changed");
        Assert.True(concurrent!.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(archive!, "1.replaced.access"))),
            "nested_displaced_snapshot_changed");
        var run = Assert.Single(Runs(repo.PathFor(".relate/init")));
        Assert.True(File.Exists(Path.Combine(run, "incomplete")));
        Assert.False(File.Exists(Path.Combine(run, "complete")));
        Assert.False(File.Exists(Path.Combine(run, "1.applied")));
        Assert.Equal(original, await File.ReadAllTextAsync(Path.Combine(run, "1.original")));
        Assert.Equal(original, await File.ReadAllTextAsync(Path.Combine(run, "1.replaced")));
        AssertPrivateBackup(Path.Combine(run, "1.replaced"));
        Assert.Equal(original + ".cypherlite.writer\n", await File.ReadAllTextAsync(target));
        // Failed publication is a private incomplete prefix, not authority to import a newer policy.
        AssertPrivateBackup(target);
        Assert.False(File.Exists(repo.PathFor("AGENTS.md")));
        Assert.False(File.Exists(repo.PathFor("CLAUDE.md")));
        Assert.False(File.Exists(repo.PathFor(".mcp.json")));
        await AssertUnrelatedMindFilesAsync(repo);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RejectedMcpReplacementContainsStaleContentWithoutImportingTheNewerVersionsPolicy(bool nullAccess)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await NestedMindRepositoryAsync(repositoryLocal: true);
        var target = repo.PathFor(".mcp.json");
        const string original = "{\"synthetic-secret\":\"owned-private-value\",\"mcpServers\":{}}\n";
        const string newer = "{\"mcpServers\":{}}\n";
        await File.WriteAllTextAsync(target, original);
        var privateAccess = new FileSecurity();
        privateAccess.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        privateAccess.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
        new FileInfo(target).SetAccessControl(privateAccess);
        var before = WorkspaceInitializationPlan.ReadWindowsAccess(target);
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        byte[]? concurrent = null;
        var error = await Record.ExceptionAsync(() => plan.ApplyAsync(CancellationToken.None, (id, boundary) =>
        {
            if (id != 4 || boundary != WorkspaceInitializationPlan.Boundary.BeforePublish) return;
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
            File.WriteAllText(target, newer);
            var changed = new FileSecurity();
            if (nullAccess) changed.SetSecurityDescriptorSddlForm("D:NO_ACCESS_CONTROL", AccessControlSections.Access);
            else
            {
                changed.SetSecurityDescriptorBinaryForm(before, AccessControlSections.Access);
                changed.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                    FileSystemRights.Read, AccessControlType.Allow));
            }
            new FileInfo(target).SetAccessControl(changed);
            // Keep null semantics as raw evidence; production planning correctly refuses that policy.
            concurrent = new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        }));
        var summary = DescribeOwnedInitializationFailure(repo, out var archive);
        output.WriteLine("mcp_refusal_containment:" + summary);
        Assert.IsType<InvalidDataException>(error);
        Assert.Equal("initialization_conflict", error!.Message);
        Assert.NotNull(concurrent);
        Assert.NotNull(archive);
        Assert.True(concurrent!.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(archive!, "4.replaced.access"))),
            "mcp_displaced_snapshot_changed");
        var run = Assert.Single(Runs(repo.PathFor(".relate/init")));
        Assert.Equal(original, await File.ReadAllTextAsync(Path.Combine(run, "4.original")));
        Assert.Equal(newer, await File.ReadAllTextAsync(Path.Combine(run, "4.replaced")));
        Assert.Equal(await File.ReadAllBytesAsync(Path.Combine(run, "4.desired")), await File.ReadAllBytesAsync(target));
        AssertPrivateBackup(target);
        AssertPrivateBackup(Path.Combine(run, "4.replaced"));
        Assert.True(File.Exists(Path.Combine(run, "incomplete")));
        Assert.False(File.Exists(Path.Combine(run, "complete")));
        Assert.False(File.Exists(Path.Combine(run, "4.applied")));
        await AssertUnrelatedMindFilesAsync(repo);
    }

    private static async Task<WorkspaceInitializationTests.Repository> NestedMindRepositoryAsync(bool repositoryLocal)
    {
        string? temporaryBase = null;
        if (repositoryLocal)
        {
            temporaryBase = Path.Combine(RealLedgerFlowTests.RepositoryRoot(), ".relate", "host-source-integration");
            Directory.CreateDirectory(temporaryBase);
        }
        var repo = await WorkspaceInitializationTests.Repository.CreateAsync(temporaryBase);
        try
        {
            Directory.CreateDirectory(repo.PathFor(".relate"));
            await File.WriteAllTextAsync(repo.PathFor(".relate/.gitignore"), "*\n");
            Directory.CreateDirectory(repo.PathFor(".mind/Decision"));
            Directory.CreateDirectory(repo.PathFor(".mind/Revision"));
            await File.WriteAllTextAsync(repo.PathFor(".mind/Decision/owned.md"), "Synthetic unrelated decision.\r\n");
            await File.WriteAllTextAsync(repo.PathFor(".mind/Revision/owned.md"), "Synthetic unrelated revision.\r\n");
            return repo;
        }
        catch { await repo.DisposeAsync(); throw; }
    }

    private static async Task AssertUnrelatedMindFilesAsync(WorkspaceInitializationTests.Repository repo)
    {
        Assert.Equal("Synthetic unrelated decision.\r\n", await File.ReadAllTextAsync(repo.PathFor(".mind/Decision/owned.md")));
        Assert.Equal("Synthetic unrelated revision.\r\n", await File.ReadAllTextAsync(repo.PathFor(".mind/Revision/owned.md")));
    }

    [SupportedOSPlatform("windows")]
    private static void AssertPrivateBackup(string path)
    {
        var security = new FileInfo(path).GetAccessControl(AccessControlSections.Access);
        var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();
        Assert.True(security.AreAccessRulesProtected && rules.Length == 1 && rules[0].IdentityReference == WindowsIdentity.GetCurrent().User &&
            rules[0].AccessControlType == AccessControlType.Allow && rules[0].FileSystemRights == FileSystemRights.FullControl,
            "nested_backup_is_not_private");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SetterMarkerAllowanceCannotAdmitAConcurrentPreflightOrBackupChange(bool afterRecheck)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var before = await CreateLegacyTargetAsync(repo);
        var target = repo.PathFor("AGENTS.md");
        var plan = await WorkspaceInitialization.PlanAsync(repo.Workspace);
        void ChangeAccess()
        {
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
            var access = new FileSecurity(); access.SetSecurityDescriptorBinaryForm(before, AccessControlSections.Access);
            new FileInfo(target).SetAccessControl(access);
            var changed = new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
            var facts = Describe(before, changed);
            Assert.False(facts.ExactAccessSddlEqual);
            Assert.True(WorkspaceInitializationPlan.MatchesRestoredWindowsAccess(changed, before));
        }
        if (!afterRecheck) ChangeAccess();
        await Assert.ThrowsAsync<InvalidDataException>(() => plan.ApplyAsync(CancellationToken.None, (id, boundary) =>
        {
            if (afterRecheck && id == 2 && boundary == WorkspaceInitializationPlan.Boundary.BeforePublish) ChangeAccess();
        }));
        Assert.False(File.Exists(repo.PathFor("CLAUDE.md")));
        if (!afterRecheck) Assert.False(Directory.Exists(repo.PathFor(".relate")));
        else
        {
            var run = Assert.Single(Runs(repo.PathFor(".relate/init")));
            Assert.True(File.Exists(Path.Combine(run, "incomplete")));
            Assert.False(Describe(ReadSnapshot(Path.Combine(run, "2.windows-expected-access")),
                ReadSnapshot(Path.Combine(run, "2.replaced.access"))).ExactAccessSddlEqual);
            Assert.True(new FileInfo(Path.Combine(run, "2.replaced")).GetAccessControl().AreAccessRulesProtected);
        }
    }

    [Theory]
    [InlineData("exact-legacy", true)]
    [InlineData("exact-current", true)]
    [InlineData("exact-protected", true)]
    [InlineData("setter-addition", true)]
    [InlineData("reverse", false)]
    [InlineData("protected", false)]
    [InlineData("null", false)]
    [InlineData("inherit-request", false)]
    [InlineData("other-control", false)]
    [InlineData("inherited-flag", false)]
    [InlineData("other-ace-flag", false)]
    [InlineData("order", false)]
    [InlineData("sid", false)]
    [InlineData("mask", false)]
    [InlineData("generic-only", false)]
    [InlineData("deny", false)]
    [InlineData("opaque", false)]
    [InlineData("object", false)]
    public void FinalSetterVerificationAllowsOnlyTheMeasuredOneWayMarkerConversion(string change, bool matches)
    {
        if (!OperatingSystem.IsWindows()) return;
        var original = new RawSecurityDescriptor("D:(A;ID;FR;;;WD)(A;ID;FW;;;AU)");
        var observed = new RawSecurityDescriptor("D:AI(A;ID;FR;;;WD)(A;ID;FW;;;AU)");
        switch (change)
        {
            case "exact-legacy": observed.SetFlags(original.ControlFlags); break;
            case "exact-current": original.SetFlags(observed.ControlFlags); break;
            case "exact-protected":
                original.SetFlags(original.ControlFlags | ControlFlags.DiscretionaryAclProtected);
                observed.SetFlags(original.ControlFlags); break;
            case "setter-addition": break;
            case "reverse": original.SetFlags(observed.ControlFlags); observed.SetFlags(observed.ControlFlags & ~ControlFlags.DiscretionaryAclAutoInherited); break;
            case "protected":
                original.SetFlags(original.ControlFlags | ControlFlags.DiscretionaryAclProtected);
                observed.SetFlags(observed.ControlFlags | ControlFlags.DiscretionaryAclProtected); break;
            case "null": original.DiscretionaryAcl = null; observed.DiscretionaryAcl = null; break;
            case "inherit-request":
                original.SetFlags(original.ControlFlags | ControlFlags.DiscretionaryAclAutoInheritRequired);
                observed.SetFlags(observed.ControlFlags | ControlFlags.DiscretionaryAclAutoInheritRequired); break;
            case "other-control": observed.SetFlags(observed.ControlFlags | ControlFlags.DiscretionaryAclDefaulted); break;
            case "inherited-flag": observed.DiscretionaryAcl![0].AceFlags &= ~AceFlags.Inherited; break;
            case "other-ace-flag": observed.DiscretionaryAcl![0].AceFlags |= AceFlags.InheritOnly; break;
            case "order":
                var first = observed.DiscretionaryAcl![0]; var second = observed.DiscretionaryAcl[1];
                observed.DiscretionaryAcl[0] = second; observed.DiscretionaryAcl[1] = first; break;
            case "sid": ((KnownAce)observed.DiscretionaryAcl![0]).SecurityIdentifier = new SecurityIdentifier(WellKnownSidType.AnonymousSid, null); break;
            case "mask": ((KnownAce)observed.DiscretionaryAcl![0]).AccessMask = (int)FileSystemRights.FullControl; break;
            case "generic-only": ((KnownAce)observed.DiscretionaryAcl![0]).AccessMask = unchecked((int)0x80000000); break;
            case "deny": observed.DiscretionaryAcl![0] = new CommonAce(AceFlags.Inherited, AceQualifier.AccessDenied,
                (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), false, null); break;
            case "opaque":
                original.DiscretionaryAcl![0] = new CommonAce(AceFlags.Inherited, AceQualifier.AccessAllowed,
                    (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), true, [0, 0, 0, 0]);
                observed.DiscretionaryAcl![0] = new CommonAce(AceFlags.Inherited, AceQualifier.AccessAllowed,
                    (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), true, [1, 0, 0, 0]); break;
            case "object":
                original.DiscretionaryAcl = new RawAcl(GenericAcl.AclRevisionDS, 1);
                observed.DiscretionaryAcl = new RawAcl(GenericAcl.AclRevisionDS, 1);
                original.DiscretionaryAcl.InsertAce(0, new ObjectAce(AceFlags.Inherited, AceQualifier.AccessAllowed,
                    (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), ObjectAceFlags.ObjectAceTypePresent,
                    Guid.Empty, Guid.Empty, false, null));
                observed.DiscretionaryAcl.InsertAce(0, new ObjectAce(AceFlags.Inherited, AceQualifier.AccessAllowed,
                    (int)FileSystemRights.Read, new SecurityIdentifier(WellKnownSidType.WorldSid, null), ObjectAceFlags.ObjectAceTypePresent,
                    new Guid("00000000-0000-0000-0000-000000000001"), Guid.Empty, false, null)); break;
            default: throw new InvalidOperationException("unknown_controlled_case");
        }
        Assert.Equal(matches, WorkspaceInitializationPlan.MatchesRestoredWindowsAccess(Binary(observed), Binary(original)));
    }

    [Theory]
    [InlineData("lost", true, 1, 0)]
    [InlineData("added", true, 0, 1)]
    [InlineData("other", false, 1, 0)]
    [InlineData("same", true, 0, 0)]
    public void FlagDeltaDiagnosticsSeparateInheritedMarkersFromAllOtherFlagBits(string change, bool otherFlagsEqual, int lost, int added)
    {
        if (!OperatingSystem.IsWindows()) return;
        var original = change == "added" ? "D:(A;;FR;;;WD)" : "D:(A;ID;FR;;;WD)";
        var changed = change switch
        {
            "lost" => "D:(A;;FR;;;WD)", "added" or "same" => "D:(A;ID;FR;;;WD)",
            "other" => "D:(A;IO;FR;;;WD)", _ => throw new InvalidOperationException("unknown_controlled_case")
        };
        var facts = Describe(Bytes(original), Bytes(changed));
        Assert.Equal(otherFlagsEqual, facts.OtherFlagBitsEqual);
        Assert.Equal(otherFlagsEqual && lost + added != 0, facts.OnlyInheritedFlagDifferences);
        Assert.Equal(lost, facts.LostInheritedCount);
        Assert.Equal(added, facts.AddedInheritedCount);
    }

    [Fact]
    public async Task DefaultInheritedInitReportsOnlyFixedComparisonFactsOnFailure()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        await File.WriteAllTextAsync(repo.PathFor("AGENTS.md"), "Synthetic default-inherited instructions.\n");
        var error = await Record.ExceptionAsync(async () => await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
        if (error is null)
        {
            Assert.Contains("<!-- constellate:begin -->", File.ReadAllText(repo.PathFor("AGENTS.md")));
            return;
        }
        // Inspect only this owned repository's already-private buffers before its normal cleanup.
        // No raw descriptor, SID, path, exception message or opaque ACE data enters the test result.
        var runs = Runs(repo.PathFor(".relate/init"));
        var expected = runs.Length == 1 ? ReadSnapshot(Path.Combine(runs[0], "2.windows-expected-access")) : null;
        var observed = runs.Length == 1 ? ReadSnapshot(Path.Combine(runs[0], "2.replaced.access")) : null;
        var failure = error switch
        {
            InvalidDataException => Failure.Conflict,
            UnauthorizedAccessException => Failure.Access,
            IOException => Failure.Io,
            OperationCanceledException => Failure.Cancelled,
            _ => Failure.Other
        };
        Assert.Fail("default_inherited_access:" + JsonSerializer.Serialize(new
        {
            Failure = failure, ExpectedSnapshot = expected is not null, ObservedSnapshot = observed is not null,
            Comparison = Describe(expected, observed)
        }));
    }

    [Theory]
    [InlineData("control")]
    [InlineData("generic")]
    [InlineData("sid")]
    [InlineData("deny")]
    public void ClassifierSeparatesRepresentationalAndMaterialDifferencesWithoutGrantingAnything(string change)
    {
        if (!OperatingSystem.IsWindows()) return;
        var expected = Bytes("D:(A;;GR;;;WD)");
        var observed = Bytes(change switch
        {
            "control" => "D:AI(A;;GR;;;WD)", "generic" => "D:(A;;FR;;;WD)",
            "sid" => "D:(A;;GR;;;AN)", "deny" => "D:(D;;GR;;;WD)",
            _ => throw new InvalidOperationException("Unknown controlled case.")
        });
        var comparison = Describe(expected, observed);
        Assert.Equal(Availability.Available, comparison.State);
        Assert.False(comparison.ExactAccessSddlEqual);
        Assert.Equal(change != "sid", comparison.OrderedSidsEqual);
        Assert.Equal(change != "deny", comparison.OrderedTypesEqual);
        Assert.Equal(change != "generic", comparison.OrderedMasksEqual);
        Assert.True(comparison.OrderedFileMappedMasksEqual);
        Assert.Equal(change == "control", comparison.RawAclBytesEqual);
        Assert.Equal(change == "control", comparison.ExpectedControl != comparison.ObservedControl);
        var json = JsonSerializer.Serialize(comparison);
        Assert.DoesNotContain("S-1-", json, StringComparison.Ordinal);
        Assert.DoesNotContain("GR;", json, StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidOrMissingBuffersRemainUnavailableWithoutLeakingTheirContents()
    {
        if (!OperatingSystem.IsWindows()) return;
        var secret = System.Text.Encoding.UTF8.GetBytes("synthetic-secret-not-a-descriptor");
        var invalid = Describe(secret, secret);
        Assert.Equal(Availability.Invalid, invalid.State);
        Assert.Null(invalid.ExpectedControl);
        Assert.Null(invalid.OrderedSidsEqual);
        Assert.Null(invalid.RawAclBytesEqual);
        Assert.DoesNotContain("synthetic-secret", JsonSerializer.Serialize(invalid), StringComparison.Ordinal);
        Assert.Equal(Availability.Missing, Describe(null, secret).State);
    }

    [Fact]
    public async Task OwnedInitializationFailureFactsCoverEveryTargetAndRetainOnlyBoundedPrivateRawSnapshots()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var recovery = repo.PathFor(".relate/init/" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.GetDirectoryName(recovery)!); CreatePrivateDiagnosticDirectory(recovery);
        var expected = Bytes("D:(A;ID;FR;;;WD)"); var observed = Bytes("D:AI(A;ID;FR;;;WD)");
        var invalid = System.Text.Encoding.UTF8.GetBytes("synthetic-private-invalid-access-buffer");
        await File.WriteAllBytesAsync(Path.Combine(recovery, "1.windows-expected-access"), expected);
        await File.WriteAllBytesAsync(Path.Combine(recovery, "1.replaced.access"), observed);
        await File.WriteAllBytesAsync(Path.Combine(recovery, "3.windows-expected-access"), invalid);
        await File.WriteAllBytesAsync(Path.Combine(recovery, "3.replaced.access"), invalid);
        await File.WriteAllBytesAsync(Path.Combine(recovery, "4.windows-expected-access"), new byte[65537]);
        var summary = DescribeOwnedInitializationFailure(repo, out var archive);
        Assert.False(summary.Contains("S-1-", StringComparison.Ordinal), "diagnostic_sid_leaked");
        Assert.False(summary.Contains("D:AI", StringComparison.Ordinal), "diagnostic_sddl_leaked");
        Assert.False(summary.Contains("synthetic-private", StringComparison.Ordinal), "diagnostic_invalid_buffer_leaked");
        Assert.False(summary.Contains(repo.Root, StringComparison.Ordinal), "diagnostic_path_leaked");
        using var facts = JsonDocument.Parse(summary);
        var targets = facts.RootElement.GetProperty("Targets").EnumerateArray().ToArray();
        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, targets.Select(target => target.GetProperty("Target").GetInt32()));
        Assert.False(targets[0].GetProperty("ExpectedSnapshotAvailable").GetBoolean());
        Assert.True(targets[1].GetProperty("Comparison").GetProperty("RawAclBytesEqual").GetBoolean());
        Assert.NotEqual(targets[1].GetProperty("Comparison").GetProperty("ExpectedControl").GetInt32(),
            targets[1].GetProperty("Comparison").GetProperty("ObservedControl").GetInt32());
        Assert.Equal((int)Availability.Invalid, targets[3].GetProperty("Comparison").GetProperty("State").GetInt32());
        Assert.False(targets[4].GetProperty("ExpectedSnapshotAvailable").GetBoolean());
        Assert.NotNull(archive);
        Assert.True(expected.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(archive!, "1.windows-expected-access"))), "expected_archive_changed");
        Assert.True(observed.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(archive!, "1.replaced.access"))), "observed_archive_changed");
        Assert.True(invalid.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(archive!, "3.windows-expected-access"))), "invalid_archive_changed");
        Assert.True(invalid.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(archive!, "3.replaced.access"))), "invalid_observed_archive_changed");
        Assert.False(File.Exists(Path.Combine(archive!, "4.windows-expected-access")), "oversized_snapshot_was_archived");
        Assert.True(expected.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(recovery, "1.windows-expected-access"))), "expected_original_changed");
        Assert.True(observed.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(recovery, "1.replaced.access"))), "observed_original_changed");
        var security = new DirectoryInfo(archive!).GetAccessControl(AccessControlSections.Access);
        var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();
        Assert.True(security.AreAccessRulesProtected && rules.Length == 1 && rules[0].IdentityReference == WindowsIdentity.GetCurrent().User,
            "diagnostic_archive_is_not_private");
        foreach (var file in Directory.GetFiles(archive!))
        {
            var access = new FileInfo(file).GetAccessControl(AccessControlSections.Access).GetAccessRules(true, true, typeof(SecurityIdentifier))
                .Cast<FileSystemAccessRule>().ToArray();
            Assert.True(access.Length == 1 && access[0].IdentityReference == WindowsIdentity.GetCurrent().User,
                "diagnostic_snapshot_is_not_private");
        }
    }

    [Fact]
    public async Task OwnedInitializationFailureDiagnosticsRejectANestedRecoveryRedirectBeforeReadingItsOwnedDecoy()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var decoy = Path.Combine(repo.Root, "owned-recovery-decoy"); Directory.CreateDirectory(decoy);
        var run = Path.Combine(decoy, Guid.NewGuid().ToString("N")); CreatePrivateDiagnosticDirectory(run);
        var original = Bytes("D:(A;;FR;;;WD)"); var source = Path.Combine(run, "1.windows-expected-access");
        await File.WriteAllBytesAsync(source, original);
        Directory.CreateDirectory(repo.PathFor(".relate")); var redirected = repo.PathFor(".relate/init");
        await repo.JunctionAsync(redirected, decoy);
        try
        {
            var error = Record.Exception(() =>
            {
                if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
                _ = DescribeOwnedInitializationFailure(repo, out _);
            });
            Assert.True(error is InvalidDataException, "redirected_recovery_was_not_rejected");
            Assert.True(original.AsSpan().SequenceEqual(File.ReadAllBytes(source)), "owned_decoy_snapshot_changed");
        }
        finally { Directory.Delete(redirected); } // Remove only the known owned junction, never recurse into its decoy.
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CloneInitializationKeepsItsOriginalFailureWhenDiagnosticsOrOutputFail(bool failOutput)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        await File.WriteAllTextAsync(repo.PathFor("AGENTS.md"), "<!-- constellate:begin -->\nmalformed managed block\n");
        var recovery = repo.PathFor(".relate/init/controlled-not-an-owned-recovery-id");
        Directory.CreateDirectory(Path.GetDirectoryName(recovery)!); CreatePrivateDiagnosticDirectory(recovery);
        await File.WriteAllBytesAsync(Path.Combine(recovery, "2.windows-expected-access"), Bytes("D:(A;;FR;;;WD)"));
        var lines = new List<string>();
        var original = await Record.ExceptionAsync(() => RealLedgerFlowTests.InitializeCloneWorkspaceAsync(repo, line =>
        {
            lines.Add(line); if (failOutput) throw new IOException("synthetic-private-output-fault");
        }, CancellationToken.None));
        Assert.IsType<InvalidDataException>(original);
        Assert.Equal("initialization_conflict", original!.Message);
        Assert.True(lines.Count == 1 && lines[0] == "owned-initialization-diagnostics-unavailable", "diagnostic_failure_not_shielded");
        Assert.True("<!-- constellate:begin -->\nmalformed managed block\n" == await File.ReadAllTextAsync(repo.PathFor("AGENTS.md")), "fixture_original_bytes_changed");
        Assert.False(File.Exists(repo.PathFor("CLAUDE.md")));
    }

    [SupportedOSPlatform("windows")]
    internal static string DescribeOwnedInitializationFailure(WorkspaceInitializationTests.Repository repository, out string? archive)
    {
        archive = null;
        var workspace = Path.GetFullPath(repository.Workspace); var owned = Path.GetFullPath(repository.Root);
        if (!string.Equals(Path.GetDirectoryName(workspace), owned, StringComparison.OrdinalIgnoreCase) ||
            !Path.GetFileName(owned).StartsWith("constellate-init-", StringComparison.Ordinal))
            throw new InvalidOperationException("owned_diagnostic_scope_unavailable");
        WorkspaceInitialization.RealPath(workspace);
        var parent = Path.Combine(RealLedgerFlowTests.RepositoryRoot(), ".relate", "host-init-diagnostics");
        WorkspaceInitialization.RealPath(parent);
        var init = Path.Combine(workspace, ".relate", "init"); WorkspaceInitialization.RealPath(init);
        var runs = Runs(init); string? run = runs.Length == 1 ? runs[0] : null;
        if (run is not null)
        {
            if (!string.Equals(Path.GetDirectoryName(Path.GetFullPath(run)), init, StringComparison.OrdinalIgnoreCase) ||
                !Guid.TryParseExact(Path.GetFileName(run), "N", out _)) throw new InvalidOperationException("owned_recovery_scope_unavailable");
            WorkspaceInitialization.RealPath(run);
        }
        var samples = Enumerable.Range(0, 5).Select(id =>
        {
            var expectedPath = run is null ? null : Path.Combine(run, id + ".windows-expected-access");
            var observedPath = run is null ? null : Path.Combine(run, id + ".replaced.access");
            if (expectedPath is not null) WorkspaceInitialization.RealPath(expectedPath);
            if (observedPath is not null) WorkspaceInitialization.RealPath(observedPath);
            return (Id: id, Expected: expectedPath is null ? null : ReadSnapshot(expectedPath), Observed: observedPath is null ? null : ReadSnapshot(observedPath));
        }).ToArray();
        if (samples.Any(sample => sample.Expected is not null || sample.Observed is not null))
        {
            Directory.CreateDirectory(parent); WorkspaceInitialization.RealPath(parent);
            archive = Path.Combine(parent, Guid.NewGuid().ToString("N")); CreatePrivateDiagnosticDirectory(archive);
            foreach (var sample in samples)
            {
                if (sample.Expected is not null) PreserveSnapshot(Path.Combine(archive, sample.Id + ".windows-expected-access"), sample.Expected);
                if (sample.Observed is not null) PreserveSnapshot(Path.Combine(archive, sample.Id + ".replaced.access"), sample.Observed);
            }
        }
        return JsonSerializer.Serialize(new
        {
            UniqueRecoveryAvailable = run is not null, PrivateSnapshotsPreserved = archive is not null,
            Targets = samples.Select(sample => new { Target = sample.Id, ExpectedSnapshotAvailable = sample.Expected is not null,
                ObservedSnapshotAvailable = sample.Observed is not null, Comparison = Describe(sample.Expected, sample.Observed) }).ToArray()
        });
    }

    [SupportedOSPlatform("windows")]
    private static void CreatePrivateDiagnosticDirectory(string path)
    {
        WorkspaceInitialization.RealPath(path);
        if (Path.Exists(path)) throw new InvalidOperationException("diagnostic_directory_is_not_fresh");
        var security = new DirectorySecurity(); security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(path).Create(security); WorkspaceInitialization.RealPath(path);
    }

    private static void PreserveSnapshot(string path, byte[] bytes)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        file.Write(bytes); file.Flush(flushToDisk: true);
    }

    private enum Availability { Missing, Invalid, TooLarge, Available }
    private enum Failure { Conflict, Access, Io, Cancelled, Other }
    private sealed record Comparison
    {
        public Availability State { get; init; }
        public int? ExpectedControl { get; init; }
        public int? ObservedControl { get; init; }
        public bool? ExpectedNull { get; init; }
        public bool? ObservedNull { get; init; }
        public bool? ExpectedProtected { get; init; }
        public bool? ObservedProtected { get; init; }
        public int? ExpectedRevision { get; init; }
        public int? ObservedRevision { get; init; }
        public int? ExpectedCount { get; init; }
        public int? ObservedCount { get; init; }
        public int? ExpectedInheritedCount { get; init; }
        public int? ObservedInheritedCount { get; init; }
        public bool? OrderedTypesEqual { get; init; }
        public bool? OrderedFlagsEqual { get; init; }
        public bool? OtherFlagBitsEqual { get; init; }
        public bool? OnlyInheritedFlagDifferences { get; init; }
        public int? LostInheritedCount { get; init; }
        public int? AddedInheritedCount { get; init; }
        public bool? OrderedSidsEqual { get; init; }
        public bool? OrderedMasksEqual { get; init; }
        public bool? OrderedFileMappedMasksEqual { get; init; }
        public bool? OrderedOtherPayloadEqual { get; init; }
        public bool? SupportedAceShapes { get; init; }
        public bool? ExactAccessSddlEqual { get; init; }
        public bool? RawAclBytesEqual { get; init; }
    }

    private static string[] Runs(string path)
    {
        try { return Directory.Exists(path) ? Directory.GetDirectories(path) : []; }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }

    private static byte[]? ReadSnapshot(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (file.Length > 65536) return null;
            var bytes = new byte[(int)file.Length]; file.ReadExactly(bytes); return bytes;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    [SupportedOSPlatform("windows")]
    private static byte[] Bytes(string sddl)
    {
        var descriptor = new RawSecurityDescriptor(sddl);
        return Binary(descriptor);
    }

    [SupportedOSPlatform("windows")]
    private static byte[] Binary(RawSecurityDescriptor descriptor)
    {
        var bytes = new byte[descriptor.BinaryLength];
        descriptor.GetBinaryForm(bytes, 0);
        return bytes;
    }

    [SupportedOSPlatform("windows")]
    private static Comparison Describe(byte[]? expected, byte[]? observed)
    {
        if (expected is null || observed is null) return new() { State = Availability.Missing };
        if (expected.Length > 65536 || observed.Length > 65536) return new() { State = Availability.TooLarge };
        try
        {
            var left = new RawSecurityDescriptor(expected, 0);
            var right = new RawSecurityDescriptor(observed, 0);
            var a = left.DiscretionaryAcl;
            var b = right.DiscretionaryAcl;
            if (a?.Count > 64 || b?.Count > 64) return new() { State = Availability.TooLarge };
            var paired = a is not null && b is not null;
            bool? rawAclEqual = null;
            if (paired)
            {
                var leftAcl = new byte[a!.BinaryLength]; a.GetBinaryForm(leftAcl, 0);
                var rightAcl = new byte[b!.BinaryLength]; b.GetBinaryForm(rightAcl, 0);
                rawAclEqual = leftAcl.AsSpan().SequenceEqual(rightAcl);
            }
            var equalCount = paired && a!.Count == b!.Count;
            var types = equalCount; var flags = equalCount; var sids = equalCount;
            var masks = equalCount; var mapped = equalCount; var other = equalCount; var supported = equalCount;
            var otherFlagBits = equalCount; var lostInherited = 0; var addedInherited = 0;
            if (equalCount)
            {
                for (var index = 0; index < a!.Count; index++)
                {
                    types &= a[index].AceType == b![index].AceType;
                    flags &= a[index].AceFlags == b[index].AceFlags;
                    otherFlagBits &= ((a[index].AceFlags ^ b[index].AceFlags) & ~AceFlags.Inherited) == 0;
                    if ((a[index].AceFlags & AceFlags.Inherited) != 0 && (b[index].AceFlags & AceFlags.Inherited) == 0) lostInherited++;
                    if ((a[index].AceFlags & AceFlags.Inherited) == 0 && (b[index].AceFlags & AceFlags.Inherited) != 0) addedInherited++;
                    if (a[index] is not QualifiedAce x || b[index] is not QualifiedAce y) { supported = false; continue; }
                    sids &= x.SecurityIdentifier.Equals(y.SecurityIdentifier);
                    masks &= x.AccessMask == y.AccessMask;
                    mapped &= FileMask(unchecked((uint)x.AccessMask)) == FileMask(unchecked((uint)y.AccessMask));
                    other &= x.AceQualifier == y.AceQualifier && x.IsCallback == y.IsCallback && (x.GetOpaque() ?? []).AsSpan().SequenceEqual(y.GetOpaque() ?? []);
                    if (x is ObjectAce u && y is ObjectAce v)
                        other &= u.ObjectAceFlags == v.ObjectAceFlags && u.ObjectAceType == v.ObjectAceType && u.InheritedObjectAceType == v.InheritedObjectAceType;
                    else if (x is not CommonAce || y is not CommonAce) supported = false;
                }
            }
            var first = new FileSecurity(); first.SetSecurityDescriptorBinaryForm(expected, AccessControlSections.Access);
            var second = new FileSecurity(); second.SetSecurityDescriptorBinaryForm(observed, AccessControlSections.Access);
            return new()
            {
                State = Availability.Available, ExpectedControl = (int)left.ControlFlags, ObservedControl = (int)right.ControlFlags,
                ExpectedNull = a is null, ObservedNull = b is null, ExpectedRevision = a?.Revision, ObservedRevision = b?.Revision,
                ExpectedProtected = (left.ControlFlags & ControlFlags.DiscretionaryAclProtected) != 0,
                ObservedProtected = (right.ControlFlags & ControlFlags.DiscretionaryAclProtected) != 0,
                ExpectedCount = a?.Count, ObservedCount = b?.Count,
                ExpectedInheritedCount = a?.Cast<GenericAce>().Count(ace => (ace.AceFlags & AceFlags.Inherited) != 0),
                ObservedInheritedCount = b?.Cast<GenericAce>().Count(ace => (ace.AceFlags & AceFlags.Inherited) != 0),
                OrderedTypesEqual = paired ? types : null, OrderedFlagsEqual = paired ? flags : null,
                OtherFlagBitsEqual = equalCount ? otherFlagBits : null, OnlyInheritedFlagDifferences = equalCount ? !flags && otherFlagBits : null,
                LostInheritedCount = equalCount ? lostInherited : null, AddedInheritedCount = equalCount ? addedInherited : null,
                OrderedSidsEqual = supported ? sids : null, OrderedMasksEqual = supported ? masks : null,
                OrderedFileMappedMasksEqual = supported ? mapped : null, OrderedOtherPayloadEqual = supported ? other : null,
                SupportedAceShapes = equalCount ? supported : null,
                RawAclBytesEqual = rawAclEqual,
                ExactAccessSddlEqual = first.GetSecurityDescriptorSddlForm(AccessControlSections.Access) == second.GetSecurityDescriptorSddlForm(AccessControlSections.Access)
            };
        }
        catch (ArgumentException) { return new() { State = Availability.Invalid }; }
        catch (InvalidOperationException) { return new() { State = Availability.Invalid }; }
        catch (NotSupportedException) { return new() { State = Availability.Invalid }; }
    }

    // Diagnostic-only documented FILE_GENERIC_* mapping, never used by authorization/equality.
    private static uint FileMask(uint mask) => (mask & 0x0fffffff) |
        ((mask & 0x80000000) != 0 ? 0x00120089u : 0) |
        ((mask & 0x40000000) != 0 ? 0x00120116u : 0) |
        ((mask & 0x20000000) != 0 ? 0x001200a0u : 0) |
        ((mask & 0x10000000) != 0 ? 0x001f01ffu : 0);
}
