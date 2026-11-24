using System.Security.AccessControl;
using System.Security.Principal;
using Constellate.Shared;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class WindowsMetadataTests
{
    [Fact]
    public async Task ProjectedDuplicateAccessRulesProduceTheExactNativeCarrierPolicy()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var envelope = Path.Combine(repo.Root, "owned-metadata"); SharedMindSourceBinding.CreatePrivate(envelope);
        var owner = WindowsIdentity.GetCurrent().User!;
        var entries = new[]
        {
            (Sid: owner, Mask: (int)FileSystemRights.FullControl),
            (Sid: new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), Mask: (int)FileSystemRights.FullControl),
            (Sid: new SecurityIdentifier(WellKnownSidType.WorldSid, null), Mask: (int)FileSystemRights.ReadAndExecute),
            (Sid: new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), Mask: (int)FileSystemRights.ReadAndExecute)
        };
        var parent = new RawAcl(2, 7);
        var expected = new RawAcl(2, 5);
        for (var index = 0; index < entries.Length; index++)
        {
            var entry = entries[index]; var flags = AceFlags.ObjectInherit | AceFlags.ContainerInherit;
            parent.InsertAce(parent.Count, new CommonAce(flags | AceFlags.Inherited, AceQualifier.AccessAllowed, entry.Mask, entry.Sid, false, null));
            if (index < 3) parent.InsertAce(parent.Count, new CommonAce(flags, AceQualifier.AccessAllowed, entry.Mask, entry.Sid, false, null));
            expected.InsertAce(expected.Count, new CommonAce(flags | AceFlags.InheritOnly, AceQualifier.AccessAllowed, entry.Mask, entry.Sid, false, null));
        }
        expected.InsertAce(expected.Count, new CommonAce(AceFlags.None, AceQualifier.AccessAllowed, (int)FileSystemRights.FullControl, owner, false, null));
        var descriptor = new RawSecurityDescriptor(ControlFlags.SelfRelative | ControlFlags.DiscretionaryAclPresent | ControlFlags.DiscretionaryAclAutoInherited, null, null, null, parent);
        var bytes = new byte[descriptor.BinaryLength]; descriptor.GetBinaryForm(bytes, 0);
        var original = bytes.ToArray();
        var carrier = Path.Combine(envelope, "carrier"); WindowsInheritanceCarrier.Create(carrier, bytes);
        var actual = new RawSecurityDescriptor(WindowsInheritanceCarrier.ReadOwned(carrier), 0);
        Assert.Equal(ControlFlags.SelfRelative | ControlFlags.DiscretionaryAclPresent | ControlFlags.DiscretionaryAclProtected | ControlFlags.DiscretionaryAclAutoInherited, actual.ControlFlags);
        Assert.NotNull(actual.DiscretionaryAcl); Assert.Equal(5, actual.DiscretionaryAcl.Count);
        var expectedBytes = new byte[expected.BinaryLength]; expected.GetBinaryForm(expectedBytes, 0);
        var actualBytes = new byte[actual.DiscretionaryAcl.BinaryLength]; actual.DiscretionaryAcl.GetBinaryForm(actualBytes, 0);
        Assert.True(expectedBytes.AsSpan().SequenceEqual(actualBytes), "native_carrier_policy_changed");
        Assert.True(original.AsSpan().SequenceEqual(bytes), "parent_snapshot_changed");
    }
}
