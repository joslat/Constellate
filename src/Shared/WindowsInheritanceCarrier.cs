using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Constellate.Shared;

// Private effective access; only independent copies of the checked parent's inheritable
// rules reach children. This projection is never an original/backup admission comparison.
[SupportedOSPlatform("windows")]
internal static class WindowsInheritanceCarrier
{
    internal static void Create(string path, byte[] parentAccess)
    {
        if (Path.Exists(path) || parentAccess.Length > 8192) throw new IOException("access_carrier_invalid");
        var parent = new RawSecurityDescriptor(parentAccess, 0);
        if (parent.DiscretionaryAcl is not { } inherited) throw new IOException("access_carrier_invalid");
        var acl = new RawAcl(inherited.Revision, inherited.Count + 1);
        var projected = new HashSet<string>(StringComparer.Ordinal);
        foreach (GenericAce original in inherited)
        {
            if ((original.AceFlags & (AceFlags.ObjectInherit | AceFlags.ContainerInherit)) == 0) continue;
            var bytes = new byte[original.BinaryLength]; original.GetBinaryForm(bytes, 0);
            var copy = GenericAce.CreateFromBinaryForm(bytes, 0);
            copy.AceFlags = (copy.AceFlags & ~AceFlags.Inherited) | AceFlags.InheritOnly;
            // Explicit and inherited copies can become byte-identical after projection.
            // Remove only redundant noncallback CommonAce copies on this NEW owned carrier.
            if (copy is CommonAce { IsCallback: false, AceQualifier: AceQualifier.AccessAllowed or AceQualifier.AccessDenied })
            {
                var key = new byte[copy.BinaryLength]; copy.GetBinaryForm(key, 0);
                if (!projected.Add(Convert.ToHexString(key))) continue;
            }
            acl.InsertAce(acl.Count, copy);
        }
        acl.InsertAce(acl.Count, new CommonAce(AceFlags.None, AceQualifier.AccessAllowed,
            (int)FileSystemRights.FullControl, WindowsIdentity.GetCurrent().User!, false, null));
        var flags = ControlFlags.SelfRelative | ControlFlags.DiscretionaryAclPresent | ControlFlags.DiscretionaryAclProtected |
            (parent.ControlFlags & (ControlFlags.DiscretionaryAclAutoInherited | ControlFlags.DiscretionaryAclAutoInheritRequired));
        var descriptor = new RawSecurityDescriptor(flags, null, null, null, acl);
        var policyBytes = new byte[descriptor.BinaryLength]; descriptor.GetBinaryForm(policyBytes, 0);
        var privatePolicy = new DirectorySecurity(); privatePolicy.SetAccessRuleProtection(true, false);
        privatePolicy.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(path).Create(privatePolicy);
        // Do not round-trip the projected ACL through CommonAcl: it sorts explicit ACEs.
        // Preserve the parent's relative inheritance order and verify raw native readback.
        ApplyOwned(path, policyBytes);
        var actual = new RawSecurityDescriptor(ReadOwned(path), 0);
        if (actual.ControlFlags != descriptor.ControlFlags || actual.DiscretionaryAcl is not { } observed)
            throw CarrierDifference(descriptor, actual, acl);
        var actualBytes = new byte[observed.BinaryLength]; observed.GetBinaryForm(actualBytes, 0);
        var expectedBytes = new byte[acl.BinaryLength]; acl.GetBinaryForm(expectedBytes, 0);
        if (!actualBytes.AsSpan().SequenceEqual(expectedBytes)) throw CarrierDifference(descriptor, actual, acl);
    }
    private static IOException CarrierDifference(RawSecurityDescriptor expected, RawSecurityDescriptor actual, RawAcl acl)
    {
        var error = new IOException("access_carrier_invalid");
        error.Data["Constellate.CarrierComparison/v1"] = new[] { (int)expected.ControlFlags, (int)actual.ControlFlags, acl.Count, actual.DiscretionaryAcl?.Count ?? -1 };
        return error;
    }

    // SetFileSecurity is the documented nonpropagating filesystem API. SetSecurityInfo's
    // modern reinheritance changes measured legacy descriptors. These paths must be owned,
    // unpublished objects; Host public publisher restoration always remains handle-based.
    internal static void ApplyOwned(string path, byte[] access)
    {
        if (!Path.IsPathFullyQualified(path) || access.Length > 8192 ||
            new RawSecurityDescriptor(access, 0).DiscretionaryAcl is null) throw new IOException("owned_access_invalid");
        for (var current = path; current is not null; current = Path.GetDirectoryName(current))
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new IOException("owned_access_invalid");
        var descriptor = new RawSecurityDescriptor(access, 0);
        if ((descriptor.ControlFlags & ControlFlags.DiscretionaryAclAutoInherited) != 0)
        {
            // Already-modern policies require the modern API to retain their control marker.
            // Populated stage descendants are frozen before any parent application.
            var flags = (File.GetAttributes(path) & FileAttributes.Directory) != 0 ? 0x02000000u : 0x80u;
            using var handle = CreateFile(NativePath(path), 0x00060000, 7, IntPtr.Zero, 3, flags, IntPtr.Zero);
            if (handle.IsInvalid) throw new IOException("owned_access_open_failed", new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastPInvokeError()));
            var acl = descriptor.DiscretionaryAcl!; var bytes = new byte[acl.BinaryLength]; acl.GetBinaryForm(bytes, 0);
            var pin = System.Runtime.InteropServices.GCHandle.Alloc(bytes, System.Runtime.InteropServices.GCHandleType.Pinned);
            try
            {
                var protection = (descriptor.ControlFlags & ControlFlags.DiscretionaryAclProtected) != 0 ? 0x80000000u : 0x20000000u;
                var error = SetSecurityInfo(handle, 1, 4 | protection, IntPtr.Zero, IntPtr.Zero, pin.AddrOfPinnedObject(), IntPtr.Zero);
                if (error != 0) throw new IOException("owned_access_failed", new System.ComponentModel.Win32Exception((int)error));
            }
            finally { pin.Free(); }
            return;
        }
        if (!SetFileSecurity(NativePath(path), 4, access))
            throw new IOException("owned_access_failed", new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastPInvokeError()));
    }

    internal static void ProtectOwnedFromInheritance(string path)
    {
        var descriptor = new RawSecurityDescriptor(ReadOwned(path), 0);
        if (descriptor.DiscretionaryAcl is null) throw new IOException("owned_access_invalid");
        // Change only inheritance control on this unpublished object. Its ordered ACL and
        // effective access stay intact while parent policies are applied top-down later.
        descriptor.SetFlags((descriptor.ControlFlags | ControlFlags.DiscretionaryAclProtected) & ~ControlFlags.DiscretionaryAclAutoInherited);
        var bytes = new byte[descriptor.BinaryLength]; descriptor.GetBinaryForm(bytes, 0);
        ApplyOwned(path, bytes);
        var observed = new RawSecurityDescriptor(ReadOwned(path), 0);
        if (observed.ControlFlags != descriptor.ControlFlags || observed.DiscretionaryAcl is not { } actual)
            throw new IOException("owned_freeze_failed");
        var expectedAcl = new byte[descriptor.DiscretionaryAcl.BinaryLength]; descriptor.DiscretionaryAcl.GetBinaryForm(expectedAcl, 0);
        var actualAcl = new byte[actual.BinaryLength]; actual.GetBinaryForm(actualAcl, 0);
        if (!expectedAcl.AsSpan().SequenceEqual(actualAcl)) throw new IOException("owned_freeze_failed");
    }

    [System.Runtime.InteropServices.DllImport("advapi32.dll")]
    private static extern uint SetSecurityInfo(Microsoft.Win32.SafeHandles.SafeFileHandle handle, int kind, uint information,
        IntPtr owner, IntPtr group, IntPtr dacl, IntPtr sacl);

    internal static void CreateEmptyFile(string path)
    {
        // Metadata-only CREATE_NEW works even when inherited policy denies data writes.
        using var handle = CreateFile(NativePath(path), 0x00020000, 7, IntPtr.Zero, 1, 0x80, IntPtr.Zero);
        if (handle.IsInvalid)
            throw new IOException("access_template_failed", new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastPInvokeError()));
    }

    internal static byte[] ReadOwned(string path)
    {
        var flags = (File.GetAttributes(path) & FileAttributes.Directory) != 0 ? 0x02000000u : 0x80u;
        using var handle = CreateFile(NativePath(path), 0x00020000, 7, IntPtr.Zero, 3, flags, IntPtr.Zero);
        if (handle.IsInvalid)
            throw new IOException("access_carrier_invalid", new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastPInvokeError()));
        // GetFileSecurity's legacy view can hide stored Inherited ACE flags. Read the actual
        // DACL through the metadata-only handle, without CommonAcl normalization or writes.
        var error = GetSecurityInfo(handle, 1, 4, out _, out _, out _, out _, out var descriptor);
        try
        {
            if (error != 0) throw new IOException("access_carrier_invalid", new System.ComponentModel.Win32Exception((int)error));
            if (descriptor == IntPtr.Zero) throw new IOException("access_carrier_invalid");
            var length = GetSecurityDescriptorLength(descriptor);
            if (length is < 20 or > 8192) throw new IOException("access_carrier_invalid");
            var bytes = new byte[length]; System.Runtime.InteropServices.Marshal.Copy(descriptor, bytes, 0, bytes.Length);
            return bytes;
        }
        finally { if (descriptor != IntPtr.Zero) LocalFree(descriptor); }
    }

    // Validation, stored paths and identity comparisons keep their original spelling.
    // Only native call arguments need the documented extended drive/UNC representation.
    internal static string NativePath(string path)
    {
        if (!Path.IsPathFullyQualified(path)) throw new IOException("owned_access_invalid");
        var full = Path.GetFullPath(path);
        if (full.StartsWith(@"\\?\", StringComparison.Ordinal) || full.StartsWith(@"\\.\", StringComparison.Ordinal)) return full;
        return full.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + full[2..] : @"\\?\" + full;
    }

    [System.Runtime.InteropServices.DllImport("advapi32.dll")]
    private static extern uint GetSecurityInfo(Microsoft.Win32.SafeHandles.SafeFileHandle handle, int kind, uint information,
        out IntPtr owner, out IntPtr group, out IntPtr dacl, out IntPtr sacl, out IntPtr descriptor);
    [System.Runtime.InteropServices.DllImport("advapi32.dll")]
    private static extern uint GetSecurityDescriptorLength(IntPtr descriptor);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr allocation);

    [System.Runtime.InteropServices.DllImport("advapi32.dll", EntryPoint = "SetFileSecurityW", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool SetFileSecurity(string path, uint securityInformation, byte[] descriptor);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string path, uint access, uint share,
        IntPtr attributes, uint disposition, uint flags, IntPtr template);
}
