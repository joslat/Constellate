using System.Security.AccessControl;
using System.Security.Principal;
using System.Runtime.Versioning;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class WindowsPublicationTests
{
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
    public Task StageSetterAllowanceNeverAdmitsAnOriginalSourceOrDisplacedMarkerChange(string entry, string boundary) => ExerciseLegacyAsync(entry, boundary);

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
            "owned_publication_access:" + System.Text.Json.JsonSerializer.Serialize(fixture.Store.FirstPublicationAccessDifference));
        var actual = entry == "configuration" ? new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm() :
            new DirectoryInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        var before = new RawSecurityDescriptor(expected, 0); var after = new RawSecurityDescriptor(actual, 0);
        if (entry != "ambient") Assert.Equal(before.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited, after.ControlFlags);
        else Assert.True(after.ControlFlags == before.ControlFlags ||
            after.ControlFlags == (before.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited), "ambient_access_control_changed");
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
    private static byte[] DescriptorBytes(RawSecurityDescriptor descriptor)
    { var bytes = new byte[descriptor.BinaryLength]; descriptor.GetBinaryForm(bytes, 0); return bytes; }
    [SupportedOSPlatform("windows")]
    private static byte[] AclBytes(RawAcl acl)
    { var bytes = new byte[acl.BinaryLength]; acl.GetBinaryForm(bytes, 0); return bytes; }
}
