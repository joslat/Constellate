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
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task LongOwnedPathsRetainExactAccessAndCreateNewProtection(bool modern, bool alreadyExtended)
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var parent = Path.Combine(repo.Root, "long-metadata", new string('a', 72), new string('b', 72), new string('c', 72));
        var policy = new DirectorySecurity(); policy.SetAccessRuleProtection(true, false);
        policy.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(parent).Create(policy);
        if (modern)
        {
            var fresh = new DirectorySecurity(); fresh.SetSecurityDescriptorBinaryForm(new DirectoryInfo(parent).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), AccessControlSections.Access);
            fresh.SetAccessRuleProtection(false, true); new DirectoryInfo(parent).SetAccessControl(fresh);
        }
        var parentBefore = new DirectoryInfo(parent).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        Assert.Equal(modern, (new RawSecurityDescriptor(parentBefore, 0).ControlFlags & ControlFlags.DiscretionaryAclAutoInherited) != 0);
        var input = parentBefore.ToArray(); var carrier = Path.Combine(parent, "carrier");
        Assert.True(carrier.Length > 300, "long_path_fixture_not_established");
        var carrierArgument = alreadyExtended ? "\\\\?\\" + carrier : carrier;
        WindowsInheritanceCarrier.Create(carrierArgument, input);
        AssertNativeEqualsIndependent(carrier, WindowsInheritanceCarrier.ReadOwned(carrierArgument));
        var file = Path.Combine(carrier, "new-note.txt");
        var fileArgument = alreadyExtended ? "\\\\?\\" + file : file;
        WindowsInheritanceCarrier.CreateEmptyFile(fileArgument);
        var original = new FileInfo(file).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        Assert.Equal(modern, (new RawSecurityDescriptor(original, 0).ControlFlags & ControlFlags.DiscretionaryAclAutoInherited) != 0);
        AssertNativeEqualsIndependent(file, WindowsInheritanceCarrier.ReadOwned(fileArgument));
        await File.WriteAllTextAsync(file, "Existing owned note.\n");
        Assert.Throws<IOException>(() => { if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only"); WindowsInheritanceCarrier.CreateEmptyFile(fileArgument); });
        Assert.Equal("Existing owned note.\n", await File.ReadAllTextAsync(file));
        AssertNativeEqualsIndependent(file, original);
        WindowsInheritanceCarrier.ProtectOwnedFromInheritance(fileArgument);
        var expected = new RawSecurityDescriptor(original, 0);
        expected.SetFlags((expected.ControlFlags | ControlFlags.DiscretionaryAclProtected) & ~ControlFlags.DiscretionaryAclAutoInherited);
        var bytes = new byte[expected.BinaryLength]; expected.GetBinaryForm(bytes, 0);
        AssertNativeEqualsIndependent(file, bytes);
        AssertNativeEqualsIndependent(file, WindowsInheritanceCarrier.ReadOwned(fileArgument));
        WindowsInheritanceCarrier.ApplyOwned(fileArgument, original);
        AssertNativeEqualsIndependent(file, original);
        AssertNativeEqualsIndependent(file, WindowsInheritanceCarrier.ReadOwned(fileArgument));
        Assert.True(input.AsSpan().SequenceEqual(parentBefore), "parent_input_changed");
        Assert.True(parentBefore.AsSpan().SequenceEqual(new DirectoryInfo(parent).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()), "parent_access_changed");
    }
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void AssertNativeEqualsIndependent(string path, byte[] expectedBytes)
    {
        // Independent raw API: BCL CommonAcl may merge/sort derived carrier ACEs.
        var error = ReadNamedAccess("\\\\?\\" + path, 1, 4, out _, out _, out _, out _, out var descriptor);
        byte[] observed;
        try
        {
            Assert.Equal(0u, error); Assert.True(descriptor != IntPtr.Zero, "native_descriptor_not_reported");
            var length = DescriptorLength(descriptor); Assert.InRange(length, 20u, 8192u);
            observed = new byte[length]; System.Runtime.InteropServices.Marshal.Copy(descriptor, observed, 0, observed.Length);
        }
        finally { if (descriptor != IntPtr.Zero) FreeDescriptor(descriptor); }
        var expected = new RawSecurityDescriptor(expectedBytes, 0); var actual = new RawSecurityDescriptor(observed, 0);
        Assert.True(expected.ControlFlags == actual.ControlFlags, "long_owned_controls_changed");
        Assert.NotNull(expected.DiscretionaryAcl); Assert.NotNull(actual.DiscretionaryAcl);
        var left = new byte[expected.DiscretionaryAcl.BinaryLength]; expected.DiscretionaryAcl.GetBinaryForm(left, 0);
        var right = new byte[actual.DiscretionaryAcl.BinaryLength]; actual.DiscretionaryAcl.GetBinaryForm(right, 0);
        var facts = new List<object>();
        for (var index = 0; index < Math.Min(expected.DiscretionaryAcl.Count, actual.DiscretionaryAcl.Count); index++)
        {
            var a = expected.DiscretionaryAcl[index]; var b = actual.DiscretionaryAcl[index];
            facts.Add(new { ExpectedFlags = (int)a.AceFlags, ActualFlags = (int)b.AceFlags,
                MaskEqual = a is KnownAce ka && b is KnownAce kb && ka.AccessMask == kb.AccessMask,
                SidEqual = a is KnownAce sa && b is KnownAce sb && sa.SecurityIdentifier.Equals(sb.SecurityIdentifier) });
        }
        Assert.True(left.AsSpan().SequenceEqual(right), "long_owned_acl_changed:" + System.Text.Json.JsonSerializer.Serialize(new {
            ExpectedControl = (int)expected.ControlFlags, ActualControl = (int)actual.ControlFlags,
            ExpectedCount = expected.DiscretionaryAcl.Count, ActualCount = actual.DiscretionaryAcl.Count, Aces = facts }));
    }
    [System.Runtime.InteropServices.DllImport("advapi32.dll", EntryPoint = "GetNamedSecurityInfoW", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern uint ReadNamedAccess(string path, int kind, uint information, out IntPtr owner, out IntPtr group,
        out IntPtr dacl, out IntPtr sacl, out IntPtr descriptor);
    [System.Runtime.InteropServices.DllImport("advapi32.dll", EntryPoint = "GetSecurityDescriptorLength")]
    private static extern uint DescriptorLength(IntPtr descriptor);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint = "LocalFree")]
    private static extern IntPtr FreeDescriptor(IntPtr allocation);
    [Fact]
    public void NativeSpellingPreservesDriveUncAndExistingNamespaceIdentity()
    {
        if (!OperatingSystem.IsWindows()) return;
        foreach (var (path, expected) in new[]
        {
            (@"C:\owned\note.txt", @"\\?\C:\owned\note.txt"),
            (@"\\server.invalid\share\owned\note.txt", @"\\?\UNC\server.invalid\share\owned\note.txt"),
            (@"\\?\C:\owned\note.txt", @"\\?\C:\owned\note.txt"),
            (@"\\?\UNC\server.invalid\share\owned\note.txt", @"\\?\UNC\server.invalid\share\owned\note.txt"),
            (@"\\.\C:\owned\note.txt", @"\\.\C:\owned\note.txt")
        }) Assert.Equal(expected, WindowsInheritanceCarrier.NativePath(path));
        Assert.Throws<IOException>(() => { if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only"); WindowsInheritanceCarrier.NativePath("relative.txt"); });
    }
}
