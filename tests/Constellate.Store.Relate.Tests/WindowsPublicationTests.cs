using System.Security.AccessControl;
using System.Security.Principal;
using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Store.Relate.Tests;

public sealed class WindowsPublicationTests(ITestOutputHelper output)
{
    [Fact]
    public async Task ModernParentApplicationCannotBroadenRetainedPrivateEngineDescendants()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var source = fixture.Binding!; Directory.CreateDirectory(source.MindDirectory);
        var owner = WindowsIdentity.GetCurrent().User!;
        var publicParent = Path.GetDirectoryName(source.MindDirectory)!;
        var policy = new DirectorySecurity(); policy.SetAccessRuleProtection(false, false);
        policy.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        policy.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.ReadAndExecute,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(publicParent).SetAccessControl(policy);
        var originalParent = new DirectoryInfo(publicParent).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        var original = new DirectoryInfo(source.MindDirectory).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        Assert.True((new RawSecurityDescriptor(originalParent, 0).ControlFlags & ControlFlags.DiscretionaryAclAutoInherited) != 0, "modern_parent_fixture_not_established");
        Assert.True((new RawSecurityDescriptor(original, 0).ControlFlags & ControlFlags.DiscretionaryAclAutoInherited) != 0, "modern_root_fixture_not_established");
        await fixture.Store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 1), default);
        string? owned = null;
        var sentinels = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var beforeRename = 0;
        fixture.Store.PublicationProbe = async phase =>
        {
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
            if (phase == RelateMindStore.PublicationBoundary.IntentCommitted)
            {
                var stage = (await ReadIntentAsync(fixture))["Stage"]!.GetValue<string>();
                var targetParent = Path.GetDirectoryName(stage)!; owned = Path.GetDirectoryName(targetParent)!;
                var engine = Path.Combine(stage, ".cypherlite");
                var engineChild = Path.Combine(engine, "owned-containment");
                var sibling = Path.Combine(targetParent, "owned-private");
                foreach (var path in new[] { engine, engineChild, sibling })
                {
                    Directory.CreateDirectory(path);
                    var privatePolicy = new DirectorySecurity(); privatePolicy.SetAccessRuleProtection(false, false);
                    privatePolicy.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
                        InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                    new DirectoryInfo(path).SetAccessControl(privatePolicy);
                    Assert.False(new DirectoryInfo(path).GetAccessControl(AccessControlSections.Access).AreAccessRulesProtected);
                }
                foreach (var directory in new[] { engineChild, sibling })
                {
                    var sentinel = Path.Combine(directory, "sentinel.bin");
                    await File.WriteAllTextAsync(sentinel, "Synthetic private sentinel.\n");
                    var access = new FileInfo(sentinel).GetAccessControl(AccessControlSections.Access);
                    Assert.False(access.AreAccessRulesProtected);
                    foreach (FileSystemAccessRule rule in access.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                        Assert.True(rule.AccessControlType != AccessControlType.Allow || owner.Equals(rule.IdentityReference), "sentinel_fixture_not_private");
                    sentinels.Add(sentinel, AclBytes(new RawSecurityDescriptor(access.GetSecurityDescriptorBinaryForm(), 0).DiscretionaryAcl!));
                }
            }
            if (phase == RelateMindStore.PublicationBoundary.BeforeRename)
            { beforeRename++; throw new IOException("controlled_retained_stage"); }
        };
        await ApproveControlledAsync(fixture.Store);
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.NotEqual(ExportStatus.Succeeded, approval.Metadata.Export);
        await fixture.Store.RecoverExportsAsync(); // Reapplying the same retained intent must remain safe.
        var retried = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(approval.Receipt, retried.Receipt);
        Assert.Equal(2, beforeRename); Assert.Equal(2, sentinels.Count); Assert.NotNull(owned);
        foreach (var (path, before) in sentinels)
        {
            Assert.Equal("Synthetic private sentinel.\n", File.ReadAllText(path));
            var after = new FileInfo(path).GetAccessControl(AccessControlSections.Access);
            foreach (FileSystemAccessRule rule in after.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                Assert.True(rule.AccessControlType != AccessControlType.Allow || owner.Equals(rule.IdentityReference), "retained_private_access_broadened");
            Assert.True(before.AsSpan().SequenceEqual(AclBytes(new RawSecurityDescriptor(after.GetSecurityDescriptorBinaryForm(), 0).DiscretionaryAcl!)), "retained_private_policy_changed");
            Assert.True(after.AreAccessRulesProtected, "retained_private_inheritance_not_frozen");
        }
        Assert.True(original.AsSpan().SequenceEqual(new DirectoryInfo(source.MindDirectory).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "source_policy_changed");
        Assert.True(originalParent.AsSpan().SequenceEqual(new DirectoryInfo(publicParent).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "source_parent_policy_changed");
        foreach (FileSystemAccessRule rule in new DirectoryInfo(owned).GetAccessControl(AccessControlSections.Access).GetAccessRules(true, true, typeof(SecurityIdentifier)))
            Assert.True(rule.AccessControlType != AccessControlType.Allow || owner.Equals(rule.IdentityReference), "root_recovery_access_broadened");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NewVersionFilesInheritTheCheckedConceptAllowAndDenyPolicy(bool denyWrite)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var source = fixture.Binding!;
        Directory.CreateDirectory(source.MindDirectory);
        var concept = Path.Combine(source.MindDirectory, "Revision"); Directory.CreateDirectory(concept);
        await File.WriteAllTextAsync(Path.Combine(source.MindDirectory, ".gitignore"), "# controlled policy\n");
        var world = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
        var rights = denyWrite ? FileSystemRights.Write : FileSystemRights.ReadAndExecute;
        var kind = denyWrite ? AccessControlType.Deny : AccessControlType.Allow;
        var policy = new DirectorySecurity(); policy.SetAccessRuleProtection(true, false);
        policy.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        policy.AddAccessRule(new FileSystemAccessRule(world, rights,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, kind));
        new DirectoryInfo(concept).SetAccessControl(policy);
        var original = new DirectoryInfo(concept).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        await fixture.Store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 1), default);
        var existingRevisions = (await source.CaptureAsync()).Observed.Notes.Where(note => note.Label == "Revision").Select(note => note.Identity).ToHashSet(StringComparer.Ordinal);
        await ApproveControlledAsync(fixture.Store);
        Assert.True((await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export == ExportStatus.Succeeded,
            "concept_creation_policy:" + System.Text.Json.JsonSerializer.Serialize(new { Phase = fixture.Store.LastPublicationPhase, Failure = fixture.Store.FirstPublicationFailure, StageAccess = fixture.Store.FirstPublicationAccessDifference }));
        Assert.True(original.AsSpan().SequenceEqual(new DirectoryInfo(concept).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "concept_policy_changed");
        // Reserved index.md/log.md views are engine artifacts, not newly published revisions.
        var notes = (await source.CaptureAsync()).Observed.Notes.Where(note => note.Label == "Revision" && !existingRevisions.Contains(note.Identity)).ToArray();
        Assert.NotEmpty(notes);
        var files = notes.Select(note => Path.Combine(source.MindDirectory, note.RelativePath.Replace('/', Path.DirectorySeparatorChar))).ToArray();
        foreach (var file in files)
        {
            var rules = new FileInfo(file).GetAccessControl(AccessControlSections.Access).GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>();
            Assert.True(rules.Any(rule => OperatingSystem.IsWindows() && rule.IdentityReference.Equals(world) && rule.IsInherited && rule.AccessControlType == kind && (rule.FileSystemRights & rights) == rights), "new_version_inherited_policy_missing");
        }
    }

    [Theory]
    [InlineData("parent", "BeforeRename")]
    [InlineData("carrier", "OriginalMoved")]
    [InlineData("carrier", "BeforeAcknowledgement")]
    public async Task APositivelyChangedNonpropagatingPolicyCannotEscapeTheFinalReadOnlyGuards(string kind, string boundary)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        ProtectSourceDirectory(fixture.Binding!.MindDirectory);
        string? edited = null; byte[]? later = null;
        fixture.Store.PublicationProbe = async phase =>
        {
            if (phase.ToString() != boundary) return;
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
            edited = kind == "parent" ? fixture.Directory : Path.GetDirectoryName((await ReadIntentAsync(fixture))["Backup"]!.GetValue<string>())!;
            later = AddNonpropagatingAccess(edited);
        };
        await ApproveControlledAsync(fixture.Store);
        Assert.NotNull(edited); Assert.NotNull(later);
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(ExportStatus.Conflict, approval.Metadata.Export);
        Assert.True(later.AsSpan().SequenceEqual(new DirectoryInfo(edited).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "later_policy_overwritten");
        fixture.Store.PublicationProbe = null;
        await fixture.Store.RecoverExportsAsync();
        var retried = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(kind == "parent" ? ExportStatus.Succeeded : ExportStatus.Conflict, retried.Metadata.Export);
        Assert.Equal(approval.Receipt, retried.Receipt);
        Assert.Equal(SceneEventJson.Serialize(approval.Event), SceneEventJson.Serialize(retried.Event));
        Assert.True(later.AsSpan().SequenceEqual(new DirectoryInfo(edited).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "later_policy_overwritten_by_retry");
        if (kind == "carrier" && boundary == "OriginalMoved")
        {
            var intent = await ReadIntentAsync(fixture); var backup = intent["Backup"]!.GetValue<string>();
            Assert.False(Directory.Exists(fixture.Binding.MindDirectory));
            Directory.Move(backup, fixture.Binding.MindDirectory); // Explicit owned caller restores its retained original; no setter.
            await fixture.Store.RecoverExportsAsync(); // Discard only the stale private wrapper, retaining its later policy.
            await fixture.Store.RecoverExportsAsync(); // A separate explicit request prepares a fresh owned wrapper.
            var resolved = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
            Assert.Equal(ExportStatus.Succeeded, resolved.Metadata.Export);
            Assert.Equal(approval.Receipt, resolved.Receipt);
            Assert.Equal(SceneEventJson.Serialize(approval.Event), SceneEventJson.Serialize(resolved.Event));
            Assert.True(later.AsSpan().SequenceEqual(new DirectoryInfo(edited).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "caller_restore_overwrote_later_carrier_policy");
        }
    }

    [Theory]
    [InlineData("parent")]
    [InlineData("carrier")]
    public async Task AChangedPolicyBlocksCanonicalFenceFallbackBeforeRestoringTheOriginal(string kind)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var source = fixture.Binding!; ProtectSourceDirectory(source.MindDirectory);
        fixture.Store.PublicationProbe = phase => phase == RelateMindStore.PublicationBoundary.OriginalMoved
            ? throw new IOException("controlled_restore_interruption") : Task.CompletedTask;
        await ApproveControlledAsync(fixture.Store);
        fixture.Store.PublicationProbe = null;
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        var intent = await ReadIntentAsync(fixture); var backup = intent["Backup"]!.GetValue<string>();
        var backupPolicy = new DirectoryInfo(backup).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        var edited = kind == "parent" ? fixture.Directory : Path.GetDirectoryName(backup)!;
        var later = AddNonpropagatingAccess(edited);
        var usage = new SceneEvent(0, "restore-fence", DateTimeOffset.UtcNow, "checkpoint-lab", null, HarnessId.Copilot,
            SceneKind.UsageRead, Observed.Observed, System.Text.Json.JsonSerializer.SerializeToElement(new { controlled = true }));
        await fixture.Store.RecordAsync(usage, new(usage.Workspace, usage.Session, usage.Harness, "publisher-tests", usage.How, EventCapabilities.None), default);
        await fixture.Store.RecoverExportsAsync();
        var after = Assert.Single((await fixture.Store.ReadEventsAsync(0, 100, default)).Items, item => item.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(ExportStatus.Conflict, after.Metadata.Export);
        Assert.False(Directory.Exists(source.MindDirectory), "unknown_policy_restore_moved_original");
        Assert.True(backupPolicy.AsSpan().SequenceEqual(new DirectoryInfo(backup).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "backup_policy_changed");
        Assert.True(later.AsSpan().SequenceEqual(new DirectoryInfo(edited).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "later_restore_policy_changed");
        Assert.Equal(approval.Receipt, after.Receipt);
        Assert.Equal(SceneEventJson.Serialize(approval.Event), SceneEventJson.Serialize(after.Event));
    }

    [Theory]
    [InlineData("IntentCommitted")]
    [InlineData("OriginalMoved")]
    [InlineData("BeforeAcknowledgement")]
    [InlineData("UnknownVersion")]
    [InlineData("ContradictoryTopology")]
    public async Task PersistedLegacyBackupLayoutKeepsItsOriginalPathsOrRepreparesOnlyBeforeMove(string boundary)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var source = fixture.Binding!; Directory.CreateDirectory(source.MindDirectory);
        var access = new DirectorySecurity(); access.SetAccessRuleProtection(true, false);
        access.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(source.MindDirectory).SetAccessControl(access);
        var reached = false;
        var rejected = boundary is "UnknownVersion" or "ContradictoryTopology";
        var stopAt = rejected ? "IntentCommitted" : boundary;
        fixture.Store.PublicationProbe = phase => { if (phase.ToString() == stopAt) { reached = true; throw new IOException("controlled_legacy_interruption"); } return Task.CompletedTask; };
        await ApproveControlledAsync(fixture.Store);
        Assert.True(reached);
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(ExportStatus.Pending, approval.Metadata.Export);
        var intent = await ReadIntentAsync(fixture);
        var stage = intent["Stage"]!.GetValue<string>();
        var newBackup = intent["Backup"]!.GetValue<string>();
        var oldBackup = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(stage)!)!, "backup");
        Assert.True(GitWorkspaceDiscovery.Inside(oldBackup, Path.Combine(fixture.Directory, ".relate", "mind-exports")));
        if (Directory.Exists(newBackup)) Directory.Move(newBackup, oldBackup);
        var originalBackupPolicy = Directory.Exists(oldBackup) ? new DirectoryInfo(oldBackup).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm() : null;
        intent["Backup"] = oldBackup; intent.Remove("LayoutVersion");
        if (rejected) intent["LayoutVersion"] = boundary == "UnknownVersion" ? 99 : 2;
        await SaveIntentAsync(fixture, intent);
        await fixture.Store.DisposeAsync(); await fixture.Process.DisposeAsync();
        await using var process = await RelateProcess.StartAsync(new(fixture.BinaryPath, Path.Combine(fixture.Directory, ".relate", "store")));
        await using var recovered = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory,
            RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        var after = (await recovered.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(rejected ? ExportStatus.Conflict : ExportStatus.Succeeded, after.Metadata.Export);
        Assert.Equal(approval.Receipt, after.Receipt);
        Assert.Equal(SceneEventJson.Serialize(approval.Event), SceneEventJson.Serialize(after.Event));
        if (originalBackupPolicy is not null)
            Assert.True(originalBackupPolicy.AsSpan().SequenceEqual(new DirectoryInfo(oldBackup).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "legacy_backup_policy_changed");
        else if (!rejected)
        {
            Assert.False(Directory.Exists(oldBackup));
            Assert.True(Directory.GetDirectories(Path.Combine(fixture.Directory, ".relate", "mind-exports"), "publication-*")
                .Any(path => Directory.Exists(Path.Combine(path, "displaced", "backup"))), "legacy_intent_not_reprepared");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RecoveryReadsAnExistingBackupCarrierWithoutReapplyingItsPolicy(bool changeCarrier)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var source = fixture.Binding!; Directory.CreateDirectory(source.MindDirectory);
        var sourcePolicy = new DirectorySecurity(); sourcePolicy.SetAccessRuleProtection(true, false);
        sourcePolicy.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(source.MindDirectory).SetAccessControl(sourcePolicy);
        fixture.Store.PublicationProbe = phase => phase == RelateMindStore.PublicationBoundary.OriginalMoved
            ? throw new IOException("controlled_backup_interruption") : Task.CompletedTask;
        await ApproveControlledAsync(fixture.Store);
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(ExportStatus.Pending, approval.Metadata.Export);
        var intent = await ReadIntentAsync(fixture); var backup = intent["Backup"]!.GetValue<string>();
        var before = new DirectoryInfo(backup).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        byte[]? laterCarrier = null;
        if (changeCarrier)
        {
            var policy = new DirectorySecurity(); policy.SetAccessRuleProtection(true, false);
            policy.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
            new DirectoryInfo(Path.GetDirectoryName(backup)!).SetAccessControl(policy); // Noninheritable; does not alter backed-up data.
            laterCarrier = new DirectoryInfo(Path.GetDirectoryName(backup)!).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        }
        await fixture.Store.DisposeAsync(); await fixture.Process.DisposeAsync();
        await using var process = await RelateProcess.StartAsync(new(fixture.BinaryPath, Path.Combine(fixture.Directory, ".relate", "store")));
        await using var recovered = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory,
            RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        var after = (await recovered.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(changeCarrier ? ExportStatus.Conflict : ExportStatus.Succeeded, after.Metadata.Export);
        Assert.Equal(approval.Receipt, after.Receipt);
        Assert.Equal(SceneEventJson.Serialize(approval.Event), SceneEventJson.Serialize(after.Event));
        Assert.True(before.AsSpan().SequenceEqual(new DirectoryInfo(backup).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "backed_up_policy_changed_during_recovery");
        if (laterCarrier is not null)
            Assert.True(laterCarrier.AsSpan().SequenceEqual(new DirectoryInfo(Path.GetDirectoryName(backup)!).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "later_carrier_policy_overwritten");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("IntentCommitted")]
    [InlineData("BeforeRename")]
    public async Task PublicationFromAnOwnedUnprotectedLegacyCheckoutRetainsApprovalAndAccess(string? parentChange)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        MakeLegacyCheckout(repo);
        Directory.CreateDirectory(Path.Combine(repo.Checkout, ".mind"));
        var source = await repo.BindAsync(fixture.BinaryPath);
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory,
            RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 0), default);
        var at = DateTimeOffset.UtcNow;
        var start = new SceneEvent(0, "legacy-parent-start", at, "checkpoint-lab", "legacy-parent-session", HarnessId.Copilot,
            SceneKind.SessionStarted, Observed.Observed, System.Text.Json.JsonSerializer.SerializeToElement(new { Task = new { id = "resume-import" } }));
        await store.RecordAsync(start, new(start.Workspace, start.Session, start.Harness, "publisher-tests", start.How, EventCapabilities.Lifecycle), default);
        var candidate = await store.ProposeRevisionAsync(new("checkpoint-lab", start.Session!), "rule", "Assumption.", [], default);
        var words = new SceneEvent(0, "legacy-parent-words", at, "checkpoint-lab", null, HarnessId.Copilot, SceneKind.TurnEnded, Observed.Observed,
            System.Text.Json.JsonSerializer.SerializeToElement(new { Interaction = new { id = "legacy-parent-human", author = "you", text = "Actual legacy-parent approval.", at } }));
        await store.RecordAsync(words, new(words.Workspace, words.Session, words.Harness, "publisher-tests", words.How,
            EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity), default);
        var rootBefore = new DirectoryInfo(source.MindDirectory).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        var parentBefore = new DirectoryInfo(repo.Checkout).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        byte[]? changedParent = null;
        if (parentChange is not null) store.PublicationProbe = phase =>
        {
            if (phase.ToString() != parentChange) return Task.CompletedTask;
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
            var policy = new DirectorySecurity(); policy.SetSecurityDescriptorBinaryForm(parentBefore, AccessControlSections.Access);
            new DirectoryInfo(repo.Checkout).SetAccessControl(policy);
            changedParent = new DirectoryInfo(repo.Checkout).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
            Assert.False(parentBefore.AsSpan().SequenceEqual(changedParent), "controlled_parent_edit_was_a_noop");
            return Task.CompletedTask;
        };
        await store.ApproveRevisionAsync(candidate.Id, new("legacy-parent-human"), default);
        var approval = (await store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.True(approval.Metadata.Export == (parentChange is null ? ExportStatus.Succeeded : ExportStatus.Conflict),
            "legacy_parent_publication:" + System.Text.Json.JsonSerializer.Serialize(new { Phase = store.LastPublicationPhase,
                Failure = store.FirstPublicationFailure, StageAccess = store.FirstPublicationAccessDifference }));
        if (parentChange is not null)
        {
            Assert.NotNull(changedParent);
            var safeFailure = System.Text.Json.JsonSerializer.Serialize(store.FirstPublicationFailure);
            Assert.DoesNotContain(repo.Checkout, safeFailure, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(WindowsIdentity.GetCurrent().User!.Value, safeFailure, StringComparison.Ordinal);
            Assert.DoesNotContain("Actual legacy-parent approval.", safeFailure, StringComparison.Ordinal);
            Assert.True(changedParent.AsSpan().SequenceEqual(new DirectoryInfo(repo.Checkout).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "later_parent_policy_changed");
            Assert.Empty(Directory.GetFiles(source.MindDirectory, "*.md", SearchOption.AllDirectories));
            var laterRoot = new DirectoryInfo(source.MindDirectory).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
            store.PublicationProbe = null;
            await store.RecoverExportsAsync();
            var after = (await store.ReadEventsAsync(0, 100, default)).Items.Last();
            Assert.True(after.Metadata.Export == ExportStatus.Succeeded, "legacy_parent_retry:" +
                System.Text.Json.JsonSerializer.Serialize(new { Phase = store.LastPublicationPhase, Failure = store.FirstPublicationFailure, StageAccess = store.FirstPublicationAccessDifference }));
            Assert.Equal(approval.Receipt, after.Receipt);
            Assert.Equal(SceneEventJson.Serialize(approval.Event), SceneEventJson.Serialize(after.Event));
            Assert.True(changedParent.AsSpan().SequenceEqual(new DirectoryInfo(repo.Checkout).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "later_parent_policy_overwritten_by_retry");
            Assert.True(laterRoot.AsSpan().SequenceEqual(new DirectoryInfo(source.MindDirectory).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "later_root_policy_overwritten_by_retry");
        }
        else
        {
            var published = new RawSecurityDescriptor(new DirectoryInfo(source.MindDirectory).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), 0);
            var original = new RawSecurityDescriptor(rootBefore, 0);
            Assert.True(published.ControlFlags == original.ControlFlags ||
                published.ControlFlags == (original.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited), "published_root_control_changed");
            Assert.True(AclBytes(original.DiscretionaryAcl!).AsSpan().SequenceEqual(AclBytes(published.DiscretionaryAcl!)), "published_root_policy_changed");
        }
    }

    [Theory]
    [InlineData("ambient")]
    [InlineData("legacy-source")]
    [InlineData("legacy-checkout")]
    [InlineData("protected-parent")]
    public async Task OwnedDirectoryMoveRetainsTheObservedInheritedAccess(string shape)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        if (shape == "protected-parent")
        {
            var access = new DirectorySecurity(); access.SetAccessRuleProtection(true, false);
            access.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(repo.Checkout).SetAccessControl(access);
        }
        if (shape.StartsWith("legacy-checkout", StringComparison.Ordinal))
        {
            MakeLegacyCheckout(repo);
        }
        var source = Path.Combine(repo.Checkout, ".mind");
        if (shape == "legacy-source")
        {
            var template = Path.Combine(repo.Checkout, "owned-policy-template"); Directory.CreateDirectory(template);
            var legacy = new RawSecurityDescriptor(new DirectoryInfo(template).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), 0);
            legacy.SetFlags(legacy.ControlFlags & ~ControlFlags.DiscretionaryAclAutoInherited);
            var access = new DirectorySecurity(); access.SetSecurityDescriptorBinaryForm(DescriptorBytes(legacy), AccessControlSections.Access);
            new DirectoryInfo(source).Create(access);
        }
        else Directory.CreateDirectory(source);
        var expected = new DirectoryInfo(source).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        var privateParent = Path.Combine(repo.Checkout, ".relate", "owned-move");
        SharedMindSourceBinding.CreatePrivate(privateParent);
        var beforeMove = new DirectoryInfo(source).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        Assert.True(new RawSecurityDescriptor(expected, 0).GetSddlForm(AccessControlSections.Access) ==
            new RawSecurityDescriptor(beforeMove, 0).GetSddlForm(AccessControlSections.Access), "owned_directory_changed_before_move");
        var destinationParent = Path.Combine(privateParent, "logical-parent");
        var creation = new RawSecurityDescriptor(new DirectoryInfo(repo.Checkout).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), 0);
        creation.SetFlags(creation.ControlFlags & ~ControlFlags.DiscretionaryAclAutoInherited);
        var parentPolicy = new DirectorySecurity(); parentPolicy.SetSecurityDescriptorBinaryForm(DescriptorBytes(creation), AccessControlSections.Access);
        new DirectoryInfo(destinationParent).Create(parentPolicy);
        Assert.True(parentPolicy.GetSecurityDescriptorSddlForm(AccessControlSections.Access) ==
            new DirectoryInfo(destinationParent).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorSddlForm(AccessControlSections.Access),
            "owned_logical_parent_policy_changed");
        var target = Path.Combine(destinationParent, "backup");
        Directory.Move(source, target);
        var actual = new DirectoryInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        var before = new RawSecurityDescriptor(expected, 0); var after = new RawSecurityDescriptor(actual, 0);
        Assert.True(before.GetSddlForm(AccessControlSections.Access) == after.GetSddlForm(AccessControlSections.Access),
            "owned_directory_move:" + System.Text.Json.JsonSerializer.Serialize(new {
                ExpectedControl = (int)before.ControlFlags, ActualControl = (int)after.ControlFlags,
                ExpectedAceCount = before.DiscretionaryAcl?.Count, ActualAceCount = after.DiscretionaryAcl?.Count,
                RawAclEqual = before.DiscretionaryAcl is not null && after.DiscretionaryAcl is not null &&
                    AclBytes(before.DiscretionaryAcl).AsSpan().SequenceEqual(AclBytes(after.DiscretionaryAcl)) }));
    }

    [Fact]
    public Task DefaultInheritedPublicationReportsOnlyFixedStageFactsOnFailure() => ExerciseLegacyAsync("ambient", null);

    [Theory]
    [InlineData("root")]
    [InlineData("concept")]
    [InlineData("configuration")]
    public Task LegacyInheritedAccessSurvivesOwnedPublicationWithoutChangingTheSourcePolicy(string entry) => ExerciseLegacyAsync(entry, null);

    [Theory]
    [InlineData("root", "IntentCommitted")]
    [InlineData("concept", "IntentCommitted")]
    [InlineData("configuration", "IntentCommitted")]
    [InlineData("root", "BeforeRename")]
    [InlineData("concept", "BeforeRename")]
    [InlineData("configuration", "BeforeRename")]
    public Task StageSetterAllowanceNeverAdmitsAnOriginalSourceOrDisplacedMarkerChange(string entry, string boundary) =>
        ProcessFailureOutput.ObserveAsync(() => ExerciseLegacyAsync(entry, boundary), output);

    private static async Task ExerciseLegacyAsync(string entry, string? boundary)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var source = fixture.Binding!;
        var parent = new DirectorySecurity();
        parent.SetSecurityDescriptorSddlForm($"D:P(A;OICI;FA;;;{WindowsIdentity.GetCurrent().User!.Value})(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)", AccessControlSections.Access);
        if (entry != "ambient") new DirectoryInfo(fixture.Directory).SetAccessControl(parent);
        var template = Path.Combine(fixture.Directory, "owned-inherited-template");
        Directory.CreateDirectory(template);
        var legacy = new RawSecurityDescriptor(new DirectoryInfo(template).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), 0);
        legacy.SetFlags(legacy.ControlFlags & ~ControlFlags.DiscretionaryAclAutoInherited);
        var bytes = new byte[legacy.BinaryLength]; legacy.GetBinaryForm(bytes, 0);
        var legacyDirectory = new DirectorySecurity(); legacyDirectory.SetSecurityDescriptorBinaryForm(bytes, AccessControlSections.Access);
        if (entry == "root") new DirectoryInfo(source.MindDirectory).Create(legacyDirectory);
        else Directory.CreateDirectory(source.MindDirectory);
        var target = entry == "configuration" ? Path.Combine(source.MindDirectory, ".gitignore") :
            entry == "concept" ? Path.Combine(source.MindDirectory, "Revision") : source.MindDirectory;
        if (entry == "concept") new DirectoryInfo(target).Create(legacyDirectory);
        if (entry == "configuration")
        {
            var fileTemplate = Path.Combine(fixture.Directory, "owned-file-template");
            await File.WriteAllTextAsync(fileTemplate, "Controlled inherited template.");
            legacy = new RawSecurityDescriptor(new FileInfo(fileTemplate).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), 0);
            legacy.SetFlags(legacy.ControlFlags & ~ControlFlags.DiscretionaryAclAutoInherited);
            bytes = new byte[legacy.BinaryLength]; legacy.GetBinaryForm(bytes, 0);
            var access = new FileSecurity(); access.SetSecurityDescriptorBinaryForm(bytes, AccessControlSections.Access);
            using var file = new FileInfo(target).Create(FileMode.CreateNew, FileSystemRights.FullControl, FileShare.None, 4096, FileOptions.None, access);
            file.Write("# controlled configuration\r\n"u8); file.Flush(flushToDisk: true);
        }
        var expected = entry == "configuration" ? new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm() :
            new DirectoryInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        if (entry != "ambient") Assert.False(new RawSecurityDescriptor(expected, 0).ControlFlags.HasFlag(ControlFlags.DiscretionaryAclAutoInherited));
        await fixture.Store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 1), default);
        var started = new SceneEvent(0, "legacy-start", DateTimeOffset.UtcNow, "checkpoint-lab", "legacy-session", HarnessId.Copilot,
            SceneKind.SessionStarted, Observed.Observed, System.Text.Json.JsonSerializer.SerializeToElement(new { Task = new { id = "resume-import" } }));
        await fixture.Store.RecordAsync(started, new(started.Workspace, started.Session, started.Harness, "publisher-tests", started.How, EventCapabilities.Lifecycle), default);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "legacy-session"), "rule", "Assumption.", [], default);
        var at = DateTimeOffset.UtcNow;
        var words = new SceneEvent(0, "legacy-words", at, "checkpoint-lab", null, HarnessId.Copilot, SceneKind.TurnEnded, Observed.Observed,
            System.Text.Json.JsonSerializer.SerializeToElement(new { Interaction = new { id = "legacy-human", author = "you", text = "Exact controlled approval.", at } }));
        await fixture.Store.RecordAsync(words, new(words.Workspace, words.Session, words.Harness, "publisher-tests", words.How,
            EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity), default);
        var changed = false;
        if (boundary is not null) fixture.Store.PublicationProbe = phase =>
        {
            if (phase.ToString() != boundary) return Task.CompletedTask;
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
            if (entry == "configuration")
            {
                var access = new FileSecurity(); access.SetSecurityDescriptorBinaryForm(expected, AccessControlSections.Access);
                new FileInfo(target).SetAccessControl(access);
            }
            else
            {
                var access = new DirectorySecurity(); access.SetSecurityDescriptorBinaryForm(expected, AccessControlSections.Access);
                new DirectoryInfo(target).SetAccessControl(access);
            }
            changed = true;
            return Task.CompletedTask;
        };
        await fixture.Store.ApproveRevisionAsync(candidate.Id, new("legacy-human"), default);
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        if (boundary is not null)
        {
            Assert.True(changed, "controlled_metadata_boundary_not_reached");
            Assert.Equal(ExportStatus.Conflict, approval.Metadata.Export);
            Assert.Equal("Exact controlled approval.", Assert.Single(await fixture.Store.ListDecisionsAsync(null, default)).Head.Text);
            if (entry == "configuration") Assert.Equal("# controlled configuration\r\n", await File.ReadAllTextAsync(target));
            else Assert.Empty(Directory.GetFiles(target, "*.md", SearchOption.AllDirectories));
        }
        else Assert.True(approval.Metadata.Export == ExportStatus.Succeeded,
            "owned_publication_access:" + System.Text.Json.JsonSerializer.Serialize(new {
                Phase = fixture.Store.LastPublicationPhase, Failure = fixture.Store.FirstPublicationFailure,
                StageAccess = fixture.Store.FirstPublicationAccessDifference }));
        var actual = entry == "configuration" ? new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm() :
            new DirectoryInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        var before = new RawSecurityDescriptor(expected, 0); var after = new RawSecurityDescriptor(actual, 0);
        if (boundary is not null) Assert.Equal(before.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited, after.ControlFlags);
        else Assert.True(after.ControlFlags == before.ControlFlags ||
            (before.ControlFlags & (ControlFlags.DiscretionaryAclProtected | ControlFlags.DiscretionaryAclAutoInheritRequired | ControlFlags.DiscretionaryAclAutoInherited)) == 0 &&
            after.ControlFlags == (before.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited), "legacy_access_control_changed");
        Assert.True(AclBytes(before.DiscretionaryAcl!).AsSpan().SequenceEqual(AclBytes(after.DiscretionaryAcl!)), "legacy_acl_bytes_changed");
        if (boundary is not null)
        {
            fixture.Store.PublicationProbe = null;
            await fixture.Store.RecoverExportsAsync();
            var recovered = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
            Assert.Equal(ExportStatus.Succeeded, recovered.Metadata.Export);
            Assert.Equal(approval.Receipt, recovered.Receipt);
            Assert.Equal(SceneEventJson.Serialize(approval.Event), SceneEventJson.Serialize(recovered.Event));
            var retained = entry == "configuration" ? new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm() :
                new DirectoryInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
            Assert.True(actual.AsSpan().SequenceEqual(retained), "later_source_policy_was_overwritten");
        }
    }

    [Theory]
    [InlineData("exact", true)]
    [InlineData("marker", false)]
    [InlineData("protected", false)]
    [InlineData("request", false)]
    [InlineData("mask", false)]
    [InlineData("opaque", false)]
    [InlineData("null", false)]
    [InlineData("malformed", false)]
    [InlineData("oversize", false)]
    public void CreatedCarrierReadbackNeverUsesTheStageSetterAllowance(string change, bool matches)
    {
        if (!OperatingSystem.IsWindows()) return;
        var expected = new RawSecurityDescriptor("D:(A;OICIID;FR;;;WD)");
        var actual = new RawSecurityDescriptor(DescriptorBytes(expected), 0);
        switch (change)
        {
            case "exact": break;
            case "marker": actual.SetFlags(actual.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited); break;
            case "protected": actual.SetFlags(actual.ControlFlags | ControlFlags.DiscretionaryAclProtected); break;
            case "request": actual.SetFlags(actual.ControlFlags | ControlFlags.DiscretionaryAclAutoInheritRequired); break;
            case "mask": ((CommonAce)actual.DiscretionaryAcl![0]).AccessMask ^= 1; break;
            case "opaque": actual.DiscretionaryAcl![0] = new CommonAce(AceFlags.Inherited, AceQualifier.AccessAllowed, 1, new(WellKnownSidType.WorldSid, null), true, [1, 2, 3, 4]); break;
            case "null": expected.DiscretionaryAcl = null; actual.DiscretionaryAcl = null; break;
            case "malformed" or "oversize": break;
            default: throw new InvalidOperationException("unknown_controlled_case");
        }
        var expectedBytes = DescriptorBytes(expected);
        var actualBytes = change switch { "malformed" => "synthetic-private-value"u8.ToArray(), "oversize" => new byte[8193], _ => DescriptorBytes(actual) };
        var retained = expectedBytes.ToArray(); var observed = actualBytes.ToArray();
        Assert.Equal(matches, RelateMindStore.CreatedWindowsParentAccessMatches(actualBytes, expectedBytes));
        Assert.True(retained.AsSpan().SequenceEqual(expectedBytes), "carrier_expected_bytes_mutated");
        Assert.True(observed.AsSpan().SequenceEqual(actualBytes), "carrier_actual_bytes_mutated");
    }

    [Theory]
    [InlineData("exact-legacy", true)]
    [InlineData("exact-current", true)]
    [InlineData("exact-protected", true)]
    [InlineData("conversion", true)]
    [InlineData("reverse", false)]
    [InlineData("protected", false)]
    [InlineData("requested", false)]
    [InlineData("null", false)]
    [InlineData("other-control", false)]
    [InlineData("ace-flag", false)]
    [InlineData("order", false)]
    [InlineData("revision", false)]
    [InlineData("sid", false)]
    [InlineData("mask", false)]
    [InlineData("generic", false)]
    [InlineData("deny", false)]
    [InlineData("opaque", false)]
    [InlineData("malformed", false)]
    public void StageSetterVerificationAllowsOnlyTheObservedMarkerAddition(string change, bool matches)
    {
        if (!OperatingSystem.IsWindows()) return;
        var expected = new RawSecurityDescriptor("D:(A;ID;FR;;;WD)(A;ID;FW;;;AU)");
        var actual = new RawSecurityDescriptor("D:AI(A;ID;FR;;;WD)(A;ID;FW;;;AU)");
        switch (change)
        {
            case "exact-legacy": actual.SetFlags(expected.ControlFlags); break;
            case "exact-current": expected.SetFlags(actual.ControlFlags); break;
            case "exact-protected": expected.SetFlags(expected.ControlFlags | ControlFlags.DiscretionaryAclProtected); actual.SetFlags(expected.ControlFlags); break;
            case "conversion": break;
            case "reverse": expected.SetFlags(actual.ControlFlags); actual.SetFlags(expected.ControlFlags & ~ControlFlags.DiscretionaryAclAutoInherited); break;
            case "protected": expected.SetFlags(expected.ControlFlags | ControlFlags.DiscretionaryAclProtected); actual.SetFlags(expected.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited); break;
            case "requested": expected.SetFlags(expected.ControlFlags | ControlFlags.DiscretionaryAclAutoInheritRequired); actual.SetFlags(expected.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited); break;
            case "null": expected.DiscretionaryAcl = null; actual.DiscretionaryAcl = null; break;
            case "other-control": actual.SetFlags(actual.ControlFlags | ControlFlags.DiscretionaryAclDefaulted); break;
            case "ace-flag": actual.DiscretionaryAcl![0].AceFlags |= AceFlags.InheritOnly; break;
            case "order": (actual.DiscretionaryAcl![0], actual.DiscretionaryAcl[1]) = (actual.DiscretionaryAcl[1], actual.DiscretionaryAcl[0]); break;
            case "revision":
                var revised = new RawAcl(GenericAcl.AclRevisionDS, 2);
                foreach (GenericAce ace in actual.DiscretionaryAcl!) revised.InsertAce(revised.Count, ace);
                actual.DiscretionaryAcl = revised; break;
            case "sid": ((CommonAce)actual.DiscretionaryAcl![0]).SecurityIdentifier = new(WellKnownSidType.AnonymousSid, null); break;
            case "mask": ((CommonAce)actual.DiscretionaryAcl![0]).AccessMask ^= 1; break;
            case "generic": ((CommonAce)actual.DiscretionaryAcl![0]).AccessMask = unchecked((int)0x80000000); break;
            case "deny": actual.DiscretionaryAcl![0] = new CommonAce(AceFlags.Inherited, AceQualifier.AccessDenied, 1, new(WellKnownSidType.WorldSid, null), false, null); break;
            case "opaque": actual.DiscretionaryAcl![0] = new CommonAce(AceFlags.Inherited, AceQualifier.AccessAllowed, 1, new(WellKnownSidType.WorldSid, null), true, [1, 2, 3, 4]); break;
            case "malformed": break;
            default: throw new InvalidOperationException("unknown_controlled_case");
        }
        var expectedBytes = DescriptorBytes(expected); var actualBytes = change == "malformed" ? "synthetic-private-value"u8.ToArray() : DescriptorBytes(actual);
        var originalExpected = expectedBytes.ToArray(); var originalActual = actualBytes.ToArray();
        Assert.Equal(matches, RelateMindStore.AppliedWindowsAccessMatches(actualBytes, expectedBytes));
        Assert.True(originalExpected.AsSpan().SequenceEqual(expectedBytes), "expected_buffer_mutated");
        Assert.True(originalActual.AsSpan().SequenceEqual(actualBytes), "actual_buffer_mutated");
    }

    [SupportedOSPlatform("windows")]
    private static byte[] AddNonpropagatingAccess(string path)
    {
        var before = new DirectoryInfo(path).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        var policy = new DirectorySecurity(); policy.SetSecurityDescriptorBinaryForm(before, AccessControlSections.Access);
        policy.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ReadPermissions, AccessControlType.Allow));
        new DirectoryInfo(path).SetAccessControl(policy);
        var after = new DirectoryInfo(path).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        Assert.False(before.AsSpan().SequenceEqual(after), "controlled_nonpropagating_policy_edit_was_a_noop");
        return after;
    }
    [SupportedOSPlatform("windows")]
    private static void ProtectSourceDirectory(string path)
    {
        Directory.CreateDirectory(path);
        var access = new DirectorySecurity(); access.SetAccessRuleProtection(true, false);
        access.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(path).SetAccessControl(access);
    }
    [SupportedOSPlatform("windows")]
    private static async Task ApproveControlledAsync(RelateMindStore store)
    {
        var at = DateTimeOffset.UtcNow;
        var start = new SceneEvent(0, "backup-start", at, "checkpoint-lab", "backup-session", HarnessId.Copilot,
            SceneKind.SessionStarted, Observed.Observed, System.Text.Json.JsonSerializer.SerializeToElement(new { Task = new { id = "resume-import" } }));
        await store.RecordAsync(start, new(start.Workspace, start.Session, start.Harness, "publisher-tests", start.How, EventCapabilities.Lifecycle), default);
        var candidate = await store.ProposeRevisionAsync(new("checkpoint-lab", start.Session!), "rule", "Assumption.", [], default);
        var words = new SceneEvent(0, "backup-words", at, "checkpoint-lab", null, HarnessId.Copilot, SceneKind.TurnEnded, Observed.Observed,
            System.Text.Json.JsonSerializer.SerializeToElement(new { Interaction = new { id = "backup-human", author = "you", text = "Exact backup recovery approval.", at } }));
        await store.RecordAsync(words, new(words.Workspace, words.Session, words.Harness, "publisher-tests", words.How,
            EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity), default);
        await store.ApproveRevisionAsync(candidate.Id, new("backup-human"), default);
    }
    private static async Task<JsonObject> ReadIntentAsync(TestStore fixture)
    {
        await using var session = fixture.Driver.AsyncSession();
        var rows = await (await session.RunAsync("MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) RETURN s.publication AS intent",
            new { workspace = "checkpoint-lab", source = fixture.Binding!.Identity.SourceId })).ToListAsync();
        return JsonNode.Parse(Assert.Single(rows)["intent"].As<string>())!.AsObject();
    }
    private static async Task SaveIntentAsync(TestStore fixture, JsonObject intent)
    {
        await using var session = fixture.Driver.AsyncSession();
        await (await session.RunAsync("MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) SET s.publication=$intent",
            new { workspace = "checkpoint-lab", source = fixture.Binding!.Identity.SourceId, intent = intent.ToJsonString() })).ConsumeAsync();
    }
    [SupportedOSPlatform("windows")]
    private static void MakeLegacyCheckout(SharedMindSourceTests.SourceRepository repo)
    {
        var original = new RawSecurityDescriptor(new DirectoryInfo(repo.Checkout).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), 0);
        original.SetFlags(original.ControlFlags & ~ControlFlags.DiscretionaryAclAutoInherited);
        var legacyPolicy = new DirectorySecurity(); legacyPolicy.SetSecurityDescriptorBinaryForm(DescriptorBytes(original), AccessControlSections.Access);
        var heldGit = Path.Combine(repo.Root, "held-owned-git");
        Directory.Move(Path.Combine(repo.Checkout, ".git"), heldGit);
        Directory.Delete(repo.Checkout); // The known owned checkout contains no other entries.
        new DirectoryInfo(repo.Checkout).Create(legacyPolicy);
        Directory.Move(heldGit, Path.Combine(repo.Checkout, ".git"));
    }
    [SupportedOSPlatform("windows")]
    private static byte[] DescriptorBytes(RawSecurityDescriptor descriptor)
    { var bytes = new byte[descriptor.BinaryLength]; descriptor.GetBinaryForm(bytes, 0); return bytes; }
    [SupportedOSPlatform("windows")]
    private static byte[] AclBytes(RawAcl acl)
    { var bytes = new byte[acl.BinaryLength]; acl.GetBinaryForm(bytes, 0); return bytes; }
}
