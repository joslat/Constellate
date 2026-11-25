using System.Security.AccessControl;
using System.Security.Principal;

namespace Constellate.Recorder.Hooks;

/// <summary>Private owned metadata only: no reparse traversal, permissive DACL, inherited foreign access, or partial publication.</summary>
internal static class ClaudeSubagentHookFiles
{
    internal static void CreateDirectory(string path)
    {
        StandardCliLaunch.RealPath(path);
        if (!Path.IsPathFullyQualified(path) || Path.Exists(path)) throw ClaudeSubagentHook.Invalid();
        if (OperatingSystem.IsWindows())
        {
            using var identity = WindowsIdentity.GetCurrent(); var owner = identity.User ?? throw ClaudeSubagentHook.Invalid();
            var acl = new DirectorySecurity(); acl.SetOwner(owner); acl.SetAccessRuleProtection(true, false);
            acl.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(path).Create(acl);
        }
        else Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        RequireDirectory(path);
    }

    internal static void RequireDirectory(string path) => Require(path, true);
    internal static void RequireFile(string path) => Require(path, false);
    private static void Require(string path, bool directory)
    {
        if (!Path.IsPathFullyQualified(path)) throw ClaudeSubagentHook.Invalid();
        StandardCliLaunch.RealPath(path);
        if (directory ? !Directory.Exists(path) : !File.Exists(path)) throw ClaudeSubagentHook.Invalid();
        if (OperatingSystem.IsWindows())
        {
            FileSystemSecurity acl = directory ? new DirectoryInfo(path).GetAccessControl() : new FileInfo(path).GetAccessControl();
            var raw = new RawSecurityDescriptor(acl.GetSecurityDescriptorBinaryForm(), 0);
            using var identity = WindowsIdentity.GetCurrent(); var owner = identity.User ?? throw ClaudeSubagentHook.Invalid();
            if ((raw.ControlFlags & ControlFlags.DiscretionaryAclPresent) == 0 || raw.DiscretionaryAcl is null ||
                acl.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier actual || actual != owner ||
                directory && !acl.AreAccessRulesProtected) throw ClaudeSubagentHook.Invalid();
            var ownerAccess = false;
            foreach (FileSystemAccessRule rule in acl.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            {
                if (rule.IdentityReference != owner || rule.AccessControlType != AccessControlType.Allow) throw ClaudeSubagentHook.Invalid();
                if ((rule.FileSystemRights & FileSystemRights.FullControl) == FileSystemRights.FullControl) ownerAccess = true;
            }
            if (!ownerAccess) throw ClaudeSubagentHook.Invalid();
        }
        else
        {
            var mode = File.GetUnixFileMode(path);
            if ((mode & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute |
                UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0) throw ClaudeSubagentHook.Invalid();
        }
    }

    internal static async Task<byte[]> ReadAsync(string path, CancellationToken ct)
    {
        Require(path, false);
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return await ClaudeSubagentHook.ReadBoundedAsync(input, ct);
    }

    internal static async Task WriteNewAsync(string path, byte[] bytes, CancellationToken ct)
    {
        RequireDirectory(Path.GetDirectoryName(path) ?? throw ClaudeSubagentHook.Invalid());
        StandardCliLaunch.RealPath(path);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        await using (var output = new FileStream(temporary, options))
        { await output.WriteAsync(bytes, ct); await output.FlushAsync(ct); output.Flush(true); }
        Require(temporary, false);
        File.Move(temporary, path, overwrite: false);
    }
}
