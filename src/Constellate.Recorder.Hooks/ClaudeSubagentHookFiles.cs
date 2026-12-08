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
    internal static void RequireFile(string path, ValidationFileGuardPhases? validation = null) => Require(path, false, validation);
    private static void Require(string path, bool directory, ValidationFileGuardPhases? validation = null)
    {
        var pathStart = validation?.Path.Begin(); var pathCompleted = false;
        try
        {
            if (!Path.IsPathFullyQualified(path)) throw ClaudeSubagentHook.Invalid();
            StandardCliLaunch.RealPath(path);
            if (directory ? !Directory.Exists(path) : !File.Exists(path)) throw ClaudeSubagentHook.Invalid();
            pathCompleted = true;
        }
        finally { validation?.Path.Complete(pathStart, pathCompleted); }
        if (OperatingSystem.IsWindows())
        {
            FileSystemSecurity acl;
            var acquisitionStart = validation?.WindowsAclAcquisition?.Begin(); var acquisitionCompleted = false;
            try
            {
                acl = directory ? new DirectoryInfo(path).GetAccessControl() : new FileInfo(path).GetAccessControl();
                acquisitionCompleted = true;
            }
            finally { validation?.WindowsAclAcquisition?.Complete(acquisitionStart, acquisitionCompleted); }
            var validationStart = validation?.WindowsAclValidation?.Begin(); var validationCompleted = false;
            try
            {
                {
                    var raw = new RawSecurityDescriptor(acl.GetSecurityDescriptorBinaryForm(), 0);
                    using var identity = WindowsIdentity.GetCurrent(); var owner = identity.User ?? throw ClaudeSubagentHook.Invalid();
                    // The owner is the user, or an elevated token's exact default owner (WindowsOwnership); the access rules
                    // below still admit only the user.
                    if ((raw.ControlFlags & ControlFlags.DiscretionaryAclPresent) == 0 || raw.DiscretionaryAcl is null ||
                        acl.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier actual ||
                        !WindowsOwnership.Accepts(actual, WindowsOwnership.Of(identity)) ||
                        directory && !acl.AreAccessRulesProtected) throw ClaudeSubagentHook.Invalid();
                    var ownerAccess = false;
                    foreach (FileSystemAccessRule rule in acl.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                    {
                        if (rule.IdentityReference != owner || rule.AccessControlType != AccessControlType.Allow) throw ClaudeSubagentHook.Invalid();
                        if ((rule.FileSystemRights & FileSystemRights.FullControl) == FileSystemRights.FullControl) ownerAccess = true;
                    }
                    if (!ownerAccess) throw ClaudeSubagentHook.Invalid();
                } // The original fresh identity is disposed before successful validation is observed.
                validationCompleted = true;
            }
            finally { validation?.WindowsAclValidation?.Complete(validationStart, validationCompleted); }
        }
        else
        {
            var mode = File.GetUnixFileMode(path);
            if ((mode & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute |
                UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0) throw ClaudeSubagentHook.Invalid();
        }
    }

    // Per-journal context reaches only the existing whole-validation RequireFile sites.
    internal sealed class ValidationFileGuardPhases(TimeProvider clock)
    {
        internal CliOutboxJournal.ValidationPhase Path { get; } = new(clock);
        internal CliOutboxJournal.ValidationPhase? WindowsAclAcquisition { get; } = OperatingSystem.IsWindows() ? new(clock) : null;
        internal CliOutboxJournal.ValidationPhase? WindowsAclValidation { get; } = OperatingSystem.IsWindows() ? new(clock) : null;
        internal CliFileGuardObservation Snapshot() => new(
            Path.Snapshot("path", "existing fully-qualified, ancestry/reparse and existence checks"),
            WindowsAclAcquisition?.Snapshot("windows-acl-acquisition", "existing GetAccessControl call with original arguments"),
            WindowsAclValidation?.Snapshot("windows-acl-validation", "existing descriptor, fresh identity/owner and access-rule checks including original identity disposal"));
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
        Platform.Current.RestrictNewFile(options);
        await using (var output = new FileStream(temporary, options))
        { await output.WriteAsync(bytes, ct); await output.FlushAsync(ct); output.Flush(true); }
        Require(temporary, false);
        File.Move(temporary, path, overwrite: false);
    }
}
