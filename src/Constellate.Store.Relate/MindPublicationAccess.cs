using Constellate.Shared;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using Constellate.Contracts;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    internal enum PublicationAccessEntry { Root, Directory, File, Parent, Carrier }
    internal sealed record PublicationAccessDifference(PublicationAccessEntry Entry, int ExpectedControl, int ActualControl,
        bool RawAclEqual, int ExpectedAceCount, int ActualAceCount)
    {
        public int? LostInheritedCount { get; init; }
        public int? GainedInheritedCount { get; init; }
        public bool? OtherAclBytesEqual { get; init; }
    }
    internal PublicationAccessDifference? FirstPublicationAccessDifference { get; private set; }
    private sealed record PublicationAccess(byte[]? Parent, byte[]? Directory, UnixFileMode? ParentMode,
        UnixFileMode? DirectoryMode, bool Existed, IReadOnlyList<PublicationEntryAccess> Directories, IReadOnlyList<PublicationEntryAccess> Files);
    private sealed record PublicationEntryAccess(string Source, string Target, byte[]? Access, UnixFileMode? Mode);

    private static PublicationAccess CapturePublicationAccess(string directory, MindGraph observed, MindGraph target)
    {
        var parent = Path.GetDirectoryName(directory)!;
        GitWorkspaceDiscovery.RequireRealPath(parent); GitWorkspaceDiscovery.RequireRealPath(directory);
        var existed = System.IO.Directory.Exists(directory);
        byte[]? parentAccess = null, access = null; UnixFileMode? parentMode = null, mode = null;
        if (OperatingSystem.IsWindows())
        {
            parentAccess = WindowsDirectoryAccess(parent);
            if (existed) access = WindowsDirectoryAccess(directory);
            else
            {
                var probe = Path.Combine(parent, ".constellate-access-" + Guid.NewGuid().ToString("N"));
                System.IO.Directory.CreateDirectory(probe);
                try { access = WindowsDirectoryAccess(probe); }
                finally { System.IO.Directory.Delete(probe); } // Exact new empty sibling only; no recursive deletion.
            }
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            parentMode = File.GetUnixFileMode(parent);
            if (existed) mode = File.GetUnixFileMode(directory);
            else
            {
                var probe = Path.Combine(parent, ".constellate-access-" + Guid.NewGuid().ToString("N"));
                System.IO.Directory.CreateDirectory(probe);
                try { mode = File.GetUnixFileMode(probe); }
                finally { System.IO.Directory.Delete(probe); }
            }
        }
        else throw new PlatformNotSupportedException("Publication metadata is not supported on this platform.");
        var directories = new List<PublicationEntryAccess>();
        var parents = new HashSet<string>(StringComparer.Ordinal);
        foreach (var note in target.Notes)
            for (var relative = Path.GetDirectoryName(note.RelativePath)?.Replace('\\', '/'); !string.IsNullOrEmpty(relative);
                 relative = Path.GetDirectoryName(relative)?.Replace('\\', '/')) parents.Add(relative);
        foreach (var relative in parents.OrderBy(path => path.Count(c => c == '/')).ThenBy(path => path, StringComparer.Ordinal))
        {
            var path = Path.Combine(directory, relative.Replace('/', Path.DirectorySeparatorChar));
            GitWorkspaceDiscovery.RequireRealPath(path);
            if (!System.IO.Directory.Exists(path)) continue;
            if (OperatingSystem.IsWindows()) directories.Add(new(relative, relative, WindowsDirectoryAccess(path), null));
            else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()) directories.Add(new(relative, relative, null, File.GetUnixFileMode(path)));
        }
        var files = new List<PublicationEntryAccess>();
        var paths = target.Notes.Select(note => (Source: observed.Notes.SingleOrDefault(old => old.Label == note.Label && old.Identity == note.Identity)?.RelativePath,
            Target: note.RelativePath)).Prepend((Source: (string?)".gitignore", Target: ".gitignore"));
        foreach (var path in paths)
        {
            if (path.Source is null) continue;
            // Known notes retain their layout. Reject an unexpected ancestor relocation rather
            // than guessing how to merge the supported source directory policy into another path.
            if (Path.GetDirectoryName(path.Source) != Path.GetDirectoryName(path.Target)) throw Conflict();
            var source = Path.Combine(directory, path.Source.Replace('/', Path.DirectorySeparatorChar));
            GitWorkspaceDiscovery.RequireRealPath(source);
            if (!File.Exists(source)) continue;
            if (OperatingSystem.IsWindows()) files.Add(new(path.Source, path.Target, WindowsFileAccess(source), null));
            else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()) files.Add(new(path.Source, path.Target, null, File.GetUnixFileMode(source)));
        }
        return new(parentAccess, access, parentMode, mode, existed, directories, files);
    }

    private bool PublicationAccessMatches(string directory, PublicationAccess access, bool checkParent = true, string? parent = null)
    {
        GitWorkspaceDiscovery.RequireRealPath(directory);
        if (!PublicationCheck(System.IO.Directory.Exists(directory) == access.Existed, PublicationFailureCategory.ExistenceChanged)) return false;
        if (OperatingSystem.IsWindows())
        {
            if (checkParent && !CheckOriginalWindowsAccess(WindowsDirectoryAccess(parent ?? Path.GetDirectoryName(directory)!), access.Parent, PublicationAccessEntry.Parent) ||
                access.Existed && !CheckOriginalWindowsAccess(WindowsDirectoryAccess(directory), access.Directory, PublicationAccessEntry.Root)) return false;
            foreach (var entry in access.Directories)
            {
                var path = Path.Combine(directory, entry.Source.Replace('/', Path.DirectorySeparatorChar));
                GitWorkspaceDiscovery.RequireRealPath(path);
                if (!System.IO.Directory.Exists(path) || !CheckOriginalWindowsAccess(WindowsDirectoryAccess(path), entry.Access, PublicationAccessEntry.Directory)) return false;
            }
            foreach (var file in access.Files)
            {
                var path = Path.Combine(directory, file.Source.Replace('/', Path.DirectorySeparatorChar));
                GitWorkspaceDiscovery.RequireRealPath(path);
                if (!CheckOriginalWindowsAccess(WindowsFileAccess(path), file.Access, PublicationAccessEntry.File)) return false;
            }
            return true;
        }
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            if (checkParent && File.GetUnixFileMode(parent ?? Path.GetDirectoryName(directory)!) != access.ParentMode ||
                access.Existed && File.GetUnixFileMode(directory) != access.DirectoryMode) return false;
            foreach (var entry in access.Directories)
            {
                var path = Path.Combine(directory, entry.Source.Replace('/', Path.DirectorySeparatorChar));
                GitWorkspaceDiscovery.RequireRealPath(path);
                if (!System.IO.Directory.Exists(path) || File.GetUnixFileMode(path) != entry.Mode) return false;
            }
            foreach (var file in access.Files)
            {
                var path = Path.Combine(directory, file.Source.Replace('/', Path.DirectorySeparatorChar));
                GitWorkspaceDiscovery.RequireRealPath(path);
                if (File.GetUnixFileMode(path) != file.Mode) return false;
            }
            return true;
        }
        return false;
    }

    private void ApplyPublicationAccess(string stage, PublicationAccess access, MindGraph target)
    {
        GitWorkspaceDiscovery.RequireRealPath(stage);
        if (OperatingSystem.IsWindows())
        {
            // ValidatePublicationIntent confines this literal target parent to the owned envelope.
            // Modern application can propagate outside stage to private retained siblings too.
            // Freeze and verify the entire owned target subtree before its first parent setter.
            var targetParent = Path.GetDirectoryName(stage)!;
            GitWorkspaceDiscovery.RequireRealPath(targetParent);
            foreach (var path in System.IO.Directory.EnumerateFileSystemEntries(targetParent, "*", SearchOption.AllDirectories).Prepend(targetParent))
            {
                GitWorkspaceDiscovery.RequireRealPath(path);
                WindowsInheritanceCarrier.ProtectOwnedFromInheritance(path);
            }
            // The filesystem setter is intentionally nonpropagating: retain each captured
            // legacy DACL exactly, then give new entries their native creation policy.
            var parentPolicy = new DirectorySecurity();
            parentPolicy.SetSecurityDescriptorBinaryForm(access.Parent!, AccessControlSections.Access);
            parentPolicy.SetAccessRuleProtection(isProtected: true, preserveInheritance: true);
            SetOwnedWindowsAccess(targetParent, parentPolicy.GetSecurityDescriptorBinaryForm());
            SetOwnedWindowsAccess(stage, access.Directory!);
            CheckAppliedWindowsAccess(WindowsDirectoryAccess(stage), access.Directory!, PublicationAccessEntry.Root);
            var directories = new HashSet<string>(StringComparer.Ordinal);
            foreach (var note in target.Notes)
                for (var relative = Path.GetDirectoryName(note.RelativePath)?.Replace(Path.DirectorySeparatorChar, '/'); !string.IsNullOrEmpty(relative);
                    relative = Path.GetDirectoryName(relative)?.Replace(Path.DirectorySeparatorChar, '/')) directories.Add(relative);
            var templates = new Dictionary<(string Parent, bool Directory), byte[]>();
            foreach (var relative in directories.OrderBy(path => path.Count(c => c == '/')).ThenBy(path => path, StringComparer.Ordinal))
            {
                var path = Path.Combine(stage, relative.Replace('/', Path.DirectorySeparatorChar));
                GitWorkspaceDiscovery.RequireRealPath(path);
                var expected = access.Directories.SingleOrDefault(entry => entry.Target == relative)?.Access ?? CreationAccess(path, true);
                SetOwnedWindowsAccess(path, expected);
                CheckAppliedWindowsAccess(WindowsDirectoryAccess(path), expected, PublicationAccessEntry.Directory);
            }
            foreach (var relative in target.Notes.Select(note => note.RelativePath).Prepend(".gitignore"))
            {
                var path = Path.Combine(stage, relative.Replace('/', Path.DirectorySeparatorChar));
                GitWorkspaceDiscovery.RequireRealPath(path);
                var expected = access.Files.SingleOrDefault(file => file.Target == relative)?.Access ?? CreationAccess(path, false);
                SetOwnedWindowsAccess(path, expected);
                CheckAppliedWindowsAccess(WindowsFileAccess(path), expected, PublicationAccessEntry.File);
            }

            byte[] CreationAccess(string path, bool directory)
            {
                var parent = Path.GetDirectoryName(path)!;
                if (templates.TryGetValue((parent, directory), out var existing)) return existing;
                // Current-user effective access permits empty metadata-only template creation
                // even if the checked parent's inherited policy denies data writes.
                var carrier = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(stage)!)!, "access-" + Guid.NewGuid().ToString("N"));
                GitWorkspaceDiscovery.RequireRealPath(carrier);
                WindowsInheritanceCarrier.Create(carrier, WindowsDirectoryAccess(parent));
                GitWorkspaceDiscovery.RequireRealPath(carrier);
                var probe = Path.Combine(carrier, "template");
                if (directory) System.IO.Directory.CreateDirectory(probe);
                else WindowsInheritanceCarrier.CreateEmptyFile(probe);
                var created = directory ? WindowsDirectoryAccess(probe) : WindowsFileAccess(probe);
                if (directory) System.IO.Directory.Delete(probe); else File.Delete(probe);
                templates.Add((parent, directory), created);
                return created;
            }
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            File.SetUnixFileMode(stage, access.DirectoryMode!.Value);
            foreach (var entry in access.Directories)
            {
                var path = Path.Combine(stage, entry.Target.Replace('/', Path.DirectorySeparatorChar));
                File.SetUnixFileMode(path, entry.Mode!.Value);
                if (File.GetUnixFileMode(path) != entry.Mode) throw Conflict();
            }
            foreach (var file in access.Files) File.SetUnixFileMode(Path.Combine(stage, file.Target.Replace('/', Path.DirectorySeparatorChar)), file.Mode!.Value);
            if (File.GetUnixFileMode(stage) != access.DirectoryMode) throw Conflict();
            foreach (var file in access.Files)
                if (File.GetUnixFileMode(Path.Combine(stage, file.Target.Replace('/', Path.DirectorySeparatorChar))) != file.Mode) throw Conflict();
        }
        else throw Conflict();
    }

    [SupportedOSPlatform("windows")]
    private static void SetOwnedWindowsAccess(string path, byte[] access)
    {
        GitWorkspaceDiscovery.RequireRealPath(path);
        WindowsInheritanceCarrier.ApplyOwned(path, access);
    }

    private void PreparePublicationBackupParent(string path, PublicationAccess access)
    {
        GitWorkspaceDiscovery.RequireRealPath(path);
        if (OperatingSystem.IsWindows())
        {
            // Native creation produces the legacy marker representation. This is a NEW EMPTY
            // parent only: keep its full captured DACL/other controls, never rewrite backed-up data.
            var createdPolicy = PublicationBackupCreationPolicy(access);
            if (!System.IO.Directory.Exists(path))
            {
                var policy = new DirectorySecurity(); policy.SetSecurityDescriptorBinaryForm(createdPolicy, AccessControlSections.Access);
                new DirectoryInfo(path).Create(policy);
                WindowsInheritanceCarrier.ApplyOwned(path, createdPolicy); // Empty owned carrier: preserve exact legacy controls and ACEs.
            }
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            if (!System.IO.Directory.Exists(path))
            {
                System.IO.Directory.CreateDirectory(path, access.ParentMode!.Value);
                File.SetUnixFileMode(path, access.ParentMode.Value);
            }
        }
        else throw Conflict();
        if (!PublicationBackupParentMatches(path, access)) throw Conflict();
    }

    private bool PublicationParentsMatch(PublicationIntent intent)
    {
        var parent = Path.GetDirectoryName(sharedMind!.MindDirectory)!;
        GitWorkspaceDiscovery.RequireRealPath(parent);
        if (OperatingSystem.IsWindows())
        {
            if (!CheckOriginalWindowsAccess(WindowsDirectoryAccess(parent), intent.Access.Parent, PublicationAccessEntry.Parent)) return false;
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            if (!PublicationCheck(File.GetUnixFileMode(parent) == intent.Access.ParentMode, PublicationFailureCategory.AccessMismatch)) return false;
        }
        else return false;
        return LegacyPublicationBackup(intent) || PublicationBackupParentMatches(Path.GetDirectoryName(intent.Backup)!, intent.Access);
    }

    private bool PublicationBackupParentMatches(string path, PublicationAccess access)
    {
        GitWorkspaceDiscovery.RequireRealPath(path);
        if (!PublicationCheck(System.IO.Directory.Exists(path), PublicationFailureCategory.ExistenceChanged)) return false;
        if (OperatingSystem.IsWindows())
        {
            var expected = PublicationBackupCreationPolicy(access); var actual = WindowsDirectoryAccess(path);
            if (CreatedWindowsParentAccessMatches(actual, expected)) return true;
            FirstPublicationFailure ??= new(LastPublicationPhase, PublicationFailureCategory.AccessMismatch,
                DescribeWindowsAccess(actual, expected, PublicationAccessEntry.Carrier));
            return false;
        }
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            return PublicationCheck(File.GetUnixFileMode(path) == access.ParentMode, PublicationFailureCategory.AccessMismatch);
        return false;
    }

    [SupportedOSPlatform("windows")]
    private static byte[] PublicationBackupCreationPolicy(PublicationAccess access)
    {
        var descriptor = new RawSecurityDescriptor(access.Parent!, 0);
        descriptor.SetFlags(descriptor.ControlFlags & ~ControlFlags.DiscretionaryAclAutoInherited);
        var bytes = new byte[descriptor.BinaryLength]; descriptor.GetBinaryForm(bytes, 0); return bytes;
    }

    [SupportedOSPlatform("windows")]
    internal static bool CreatedWindowsParentAccessMatches(byte[] actual, byte[] expected)
    {
        if (actual.Length > 8192 || expected.Length > 8192) return false;
        RawSecurityDescriptor before, after;
        try { before = new(expected, 0); after = new(actual, 0); }
        catch (ArgumentException) { return false; }
        if (before.ControlFlags != after.ControlFlags || before.DiscretionaryAcl is null || after.DiscretionaryAcl is null) return false;
        var originalAcl = new byte[before.DiscretionaryAcl.BinaryLength]; before.DiscretionaryAcl.GetBinaryForm(originalAcl, 0);
        var createdAcl = new byte[after.DiscretionaryAcl.BinaryLength]; after.DiscretionaryAcl.GetBinaryForm(createdAcl, 0);
        return originalAcl.AsSpan().SequenceEqual(createdAcl);
    }
    [SupportedOSPlatform("windows")]
    private void CheckAppliedWindowsAccess(byte[] actual, byte[] expected, PublicationAccessEntry entry)
    {
        if (AppliedWindowsAccessMatches(actual, expected)) return;
        FirstPublicationAccessDifference ??= DescribeWindowsAccess(actual, expected, entry);
        FirstPublicationFailure ??= new(LastPublicationPhase, PublicationFailureCategory.AccessMismatch, FirstPublicationAccessDifference);
        throw Conflict();
    }
    [SupportedOSPlatform("windows")]
    private bool CheckOriginalWindowsAccess(byte[] actual, byte[]? expected, PublicationAccessEntry entry)
    {
        if (SameAccess(actual, expected)) return true;
        FirstPublicationFailure ??= new(LastPublicationPhase, PublicationFailureCategory.AccessMismatch,
            expected is null ? null : DescribeWindowsAccess(actual, expected, entry));
        return false;
    }
    [SupportedOSPlatform("windows")]
    private static PublicationAccessDifference DescribeWindowsAccess(byte[] actual, byte[] expected, PublicationAccessEntry entry)
    {
        var before = new RawSecurityDescriptor(expected, 0); var after = new RawSecurityDescriptor(actual, 0);
        static byte[] Bytes(RawAcl acl) { var bytes = new byte[acl.BinaryLength]; acl.GetBinaryForm(bytes, 0); return bytes; }
        var comparison = new PublicationAccessDifference(entry, (int)before.ControlFlags, (int)after.ControlFlags,
            before.DiscretionaryAcl is not null && after.DiscretionaryAcl is not null &&
            Bytes(before.DiscretionaryAcl).AsSpan().SequenceEqual(Bytes(after.DiscretionaryAcl)),
            before.DiscretionaryAcl?.Count ?? 0, after.DiscretionaryAcl?.Count ?? 0);
        if (before.DiscretionaryAcl is not null && after.DiscretionaryAcl is not null &&
            before.DiscretionaryAcl.Count == after.DiscretionaryAcl.Count)
        {
            var lost = 0; var gained = 0;
            for (var index = 0; index < before.DiscretionaryAcl.Count; index++)
            {
                var original = before.DiscretionaryAcl[index]; var observed = after.DiscretionaryAcl[index];
                if (original.AceFlags.HasFlag(AceFlags.Inherited) && !observed.AceFlags.HasFlag(AceFlags.Inherited)) lost++;
                if (!original.AceFlags.HasFlag(AceFlags.Inherited) && observed.AceFlags.HasFlag(AceFlags.Inherited)) gained++;
                original.AceFlags &= ~AceFlags.Inherited; observed.AceFlags &= ~AceFlags.Inherited;
            }
            comparison = comparison with { LostInheritedCount = lost, GainedInheritedCount = gained,
                OtherAclBytesEqual = Bytes(before.DiscretionaryAcl).AsSpan().SequenceEqual(Bytes(after.DiscretionaryAcl)) };
        }
        return comparison;
    }
    [SupportedOSPlatform("windows")]
    internal static bool AppliedWindowsAccessMatches(byte[] actual, byte[] expected)
    {
        if (actual.Length > 8192 || expected.Length > 8192) return false;
        RawSecurityDescriptor before, after;
        try { before = new(expected, 0); after = new(actual, 0); }
        catch (ArgumentException) { return false; }
        if (before.DiscretionaryAcl is null || after.DiscretionaryAcl is null) return false;
        var originalAcl = new byte[before.DiscretionaryAcl.BinaryLength]; before.DiscretionaryAcl.GetBinaryForm(originalAcl, 0);
        var appliedAcl = new byte[after.DiscretionaryAcl.BinaryLength]; after.DiscretionaryAcl.GetBinaryForm(appliedAcl, 0);
        if (!originalAcl.AsSpan().SequenceEqual(appliedAcl)) return false;
        if (before.ControlFlags == after.ControlFlags) return true;
        // Windows may convert a legacy descriptor when applying it to the owned stage.
        // Admit only that one-way marker addition; original source/backup checks stay exact.
        const ControlFlags excluded = ControlFlags.DiscretionaryAclProtected | ControlFlags.DiscretionaryAclAutoInheritRequired |
            ControlFlags.DiscretionaryAclAutoInherited;
        return (before.ControlFlags & excluded) == 0 &&
            after.ControlFlags == (before.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited);
    }
    [SupportedOSPlatform("windows")]
    private static byte[] WindowsDirectoryAccess(string path) => CheckedAccess(new DirectoryInfo(path).GetAccessControl(AccessControlSections.Access));
    [SupportedOSPlatform("windows")]
    private static byte[] WindowsFileAccess(string path) => CheckedAccess(new FileInfo(path).GetAccessControl(AccessControlSections.Access));
    [SupportedOSPlatform("windows")]
    private static byte[] CheckedAccess(FileSystemSecurity security)
    {
        var bytes = security.GetSecurityDescriptorBinaryForm();
        if (bytes.Length > 8192 || new RawSecurityDescriptor(bytes, 0).DiscretionaryAcl is null) throw Conflict();
        return bytes;
    }
    [SupportedOSPlatform("windows")]
    private static bool SameAccess(byte[] actual, byte[]? expected) => expected is not null &&
        new RawSecurityDescriptor(actual, 0).GetSddlForm(AccessControlSections.Access) == new RawSecurityDescriptor(expected, 0).GetSddlForm(AccessControlSections.Access);
}
