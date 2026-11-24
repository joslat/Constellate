using Constellate.Shared;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;

[assembly: InternalsVisibleTo("Constellate.Mind.Host.Tests")]

namespace Constellate.Mind.Host;

/// <summary>Filesystem setup only; it neither opens a store nor attaches or authorizes a session.</summary>
public static class WorkspaceInitialization
{
    internal const int MaxFileBytes = 256 * 1024;

    public static async Task<WorkspaceInitializationPlan> PlanAsync(string workspace, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        GitWorkspaceLocation location;
        try { location = await GitWorkspaceDiscovery.DiscoverAsync(workspace, ct); }
        catch (MindStoreException) { throw WorkspaceConfiguration.Conflict(); }
        var checkout = location.Checkout;
        var home = location.Home;
        var targets = new[]
        {
            Path.Combine(home, ".relate", ".gitignore"), Path.Combine(checkout, ".mind", ".gitignore"),
            Path.Combine(checkout, "AGENTS.md"), Path.Combine(checkout, "CLAUDE.md"), Path.Combine(checkout, ".mcp.json")
        };
        var changes = new List<WorkspaceInitializationPlan.Change>();
        for (var id = 0; id < targets.Length; id++)
        {
            var original = await ReadAsync(targets[id], ct);
            var desired = WorkspaceConfiguration.Merge(id, original);
            if (desired.Length > MaxFileBytes) throw WorkspaceConfiguration.Conflict();
            UnixFileMode? mode = null;
            byte[]? access = null;
            if (original is not null && OperatingSystem.IsWindows()) access = WorkspaceInitializationPlan.ReadWindowsAccess(targets[id]);
            if (original is not null && !OperatingSystem.IsWindows())
            {
                if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS()) throw new PlatformNotSupportedException("atomic_exchange_unavailable");
                mode = File.GetUnixFileMode(targets[id]);
            }
            changes.Add(new(id, targets[id], original, desired, mode, access));
        }
        ct.ThrowIfCancellationRequested();
        return new(home, changes);
    }

    internal static async Task<byte[]?> ReadAsync(string path, CancellationToken ct)
    {
        RealPath(path);
        if (!File.Exists(path))
        {
            if (Directory.Exists(path)) throw WorkspaceConfiguration.Conflict();
            return null;
        }
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        if (stream.Length > MaxFileBytes) throw WorkspaceConfiguration.Conflict();
        using var buffer = new MemoryStream();
        var chunk = new byte[4096];
        int count;
        while ((count = await stream.ReadAsync(chunk, ct)) != 0)
        {
            if (buffer.Length + count > MaxFileBytes) throw WorkspaceConfiguration.Conflict();
            buffer.Write(chunk, 0, count);
        }
        ct.ThrowIfCancellationRequested();
        return buffer.ToArray();
    }

    internal static void RealPath(string path)
    {
        for (var current = Path.GetFullPath(path); current is not null; current = Path.GetDirectoryName(current))
        {
            FileAttributes attributes;
            try { attributes = File.GetAttributes(current); }
            catch (FileNotFoundException) { continue; }
            catch (DirectoryNotFoundException) { continue; }
            if ((attributes & FileAttributes.ReparsePoint) != 0) throw WorkspaceConfiguration.Conflict();
        }
    }

}

/// <summary>A single-use, all-target snapshot. Failure can leave a documented prefix applied.</summary>
public sealed class WorkspaceInitializationPlan
{
    internal enum Boundary { BeforeRecheck, BeforePublish, AfterReplace }
    internal sealed record Change(int Id, string Path, byte[]? Original, byte[] Desired, UnixFileMode? Mode, byte[]? Access)
    {
        internal bool Needed => Original is null || !Original.AsSpan().SequenceEqual(Desired);
    }
    private readonly string home;
    private readonly IReadOnlyList<Change> changes;
    private int begun;
    internal Action<string, string, string>? WindowsReplacement { private get; set; } // Per-plan native-failure test seam only.
    internal WorkspaceInitializationPlan(string home, IReadOnlyList<Change> changes) { this.home = home; this.changes = changes; }
    public int PendingFileCount => changes.Count(change => change.Needed);
    public Task<int> ApplyAsync(CancellationToken ct = default) => ApplyAsync(ct, null);

    // A narrow test boundary for deterministic filesystem races; no public injection or callbacks.
    internal async Task<int> ApplyAsync(CancellationToken ct, Action<int, Boundary>? boundary)
    {
        if (Interlocked.Exchange(ref begun, 1) != 0) throw WorkspaceConfiguration.Conflict();
        ct.ThrowIfCancellationRequested();
        foreach (var change in changes) await RequireUnchangedAsync(change, ct);
        if (PendingFileCount == 0) return 0;
        var recovery = Path.Combine(home, ".relate", "init", Guid.NewGuid().ToString("N"));
        WorkspaceInitialization.RealPath(recovery);
        Directory.CreateDirectory(Path.GetDirectoryName(recovery)!);
        CreatePrivateDirectory(recovery);
        // Even before the home ignore file is committed, recovery contents ignore themselves.
        await DurableAsync(Path.Combine(recovery, ".gitignore"), Encoding.UTF8.GetBytes("*\n"), ct);
        var applied = 0;
        try
        {
            await DurableAsync(Path.Combine(recovery, "manifest.json"), JsonSerializer.SerializeToUtf8Bytes(changes.Where(change => change.Needed).Select(change => new
            {
                target = change.Id,
                expected = change.Original is null ? null : Convert.ToHexString(SHA256.HashData(change.Original)),
                desired = Convert.ToHexString(SHA256.HashData(change.Desired)),
                unixMode = change.Mode is { } mode ? (int?)mode : null
            })), ct);
            foreach (var change in changes.Where(change => change.Needed))
            {
                await DurableAsync(Path.Combine(recovery, change.Id + ".desired"), change.Desired, ct);
                if (change.Original is not null) await DurableAsync(Path.Combine(recovery, change.Id + ".original"), change.Original, ct);
                if (change.Access is not null) await DurableAsync(Path.Combine(recovery, change.Id + ".windows-expected-access"), change.Access, ct);
            }
            if (changes.Any(change => change.Needed && change.Mode is not null)) UnixFileExchange.Probe(recovery, ct);
            foreach (var change in changes.Where(change => change.Needed))
            {
                boundary?.Invoke(change.Id, Boundary.BeforeRecheck);
                ct.ThrowIfCancellationRequested();
                await RequireUnchangedAsync(change, ct);
                WorkspaceInitialization.RealPath(change.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(change.Path)!);
                boundary?.Invoke(change.Id, Boundary.BeforePublish);
                ct.ThrowIfCancellationRequested();
                if (change.Original is null) await DurableAsync(change.Path, change.Desired, ct);
                else
                {
                    // File.Replace consumes its source. Keep the immutable desired evidence separate.
                    var staged = Path.Combine(recovery, change.Id + ".publish");
                    await DurableAsync(staged, change.Desired, ct);
                    string replaced;
                    if (OperatingSystem.IsWindows())
                    {
                        replaced = Path.Combine(recovery, change.Id + ".replaced");
                        await ReplaceWindowsAsync(change, staged, replaced, boundary, WindowsReplacement);
                    }
                    else
                    {
                        if (change.Mode is not { } mode) throw WorkspaceConfiguration.Conflict();
                        File.SetUnixFileMode(staged, mode);
                        if (File.GetUnixFileMode(staged) != mode) throw WorkspaceConfiguration.Conflict();
                        ct.ThrowIfCancellationRequested();
                        UnixFileExchange.Exchange(staged, change.Path);
                        replaced = staged; // The original inode is now in this private slot; never chmod it.
                        await DurableAsync(Path.Combine(recovery, change.Id + ".exchanged"), [], CancellationToken.None);
                    }
                    if (!OperatingSystem.IsWindows()) boundary?.Invoke(change.Id, Boundary.AfterReplace);
                    // Atomic replacement retains the actual displaced bytes, even in the final check/replace race.
                    if (!(await WorkspaceInitialization.ReadAsync(replaced, CancellationToken.None))!.AsSpan().SequenceEqual(change.Original) ||
                        !OperatingSystem.IsWindows() && File.GetUnixFileMode(replaced) != change.Mode)
                    {
                        // Never roll back over a still newer user edit. The actual displaced version is retained.
                        throw WorkspaceConfiguration.Conflict();
                    }
                }
                applied++;
                await DurableAsync(Path.Combine(recovery, change.Id + ".applied"), [], CancellationToken.None);
                ct.ThrowIfCancellationRequested();
            }
            await DurableAsync(Path.Combine(recovery, "complete"), [], CancellationToken.None);
            ct.ThrowIfCancellationRequested();
            return applied;
        }
        catch
        {
            // Originals, desired bytes, displaced versions and applied markers remain private for inspection.
            // A fresh plan converges from the current files; it never restores over newer user content.
            try { await DurableAsync(Path.Combine(recovery, "incomplete"), [], CancellationToken.None); } catch (IOException) { }
            throw;
        }
    }

    [SupportedOSPlatform("windows")]
    private static async Task ReplaceWindowsAsync(Change change, string staged, string replaced, Action<int, Boundary>? boundary, Action<string, string, string>? replacement)
    {
        var parent = Path.GetDirectoryName(change.Path)!;
        WorkspaceInitialization.RealPath(parent);
        var parentAccess = new DirectoryInfo(parent).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        var carrier = Path.Combine(Path.GetDirectoryName(staged)!, change.Id + ".backup-" + Guid.NewGuid().ToString("N"));
        WorkspaceInitialization.RealPath(carrier);
        WindowsInheritanceCarrier.Create(carrier, parentAccess);
        WorkspaceInitialization.RealPath(carrier);
        var displacedPath = Path.Combine(carrier, "original");
        // The retained handle still identifies our publisher after a later atomic user save.
        using var publisher = new FileInfo(staged).Create(FileMode.Open, FileSystemRights.ReadPermissions | FileSystemRights.ChangePermissions,
            FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.None, null);
        var restore = false;
        Exception? failure = null;
        var cleanup = new List<(string Stage, Exception Error)>();
        try
        {
            if (!SameWindowsAccess(parentAccess, new DirectoryInfo(parent).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm()))
                throw WorkspaceConfiguration.Conflict();
            byte[]? displaced = null;
            Exception? nativeFailure = null;
            try
            {
                if (replacement is null) File.Replace(staged, change.Path, displacedPath);
                else replacement(staged, change.Path, displacedPath);
            }
            catch (Exception error) { nativeFailure = error; throw; }
            finally
            {
                try
                {
                    // Native failure may still leave a backup. Capture before containment,
                    // without replacing a native primary error if metadata retention also fails.
                    if (File.Exists(displacedPath))
                    {
                        displaced = ReadRawWindowsAccess(displacedPath);
                        await DurableAsync(replaced + ".access", displaced, CancellationToken.None);
                    }
                }
                catch (Exception error)
                {
                    if (nativeFailure is null) throw;
                    CleanupFailures.TryAttach(nativeFailure, [("initialization.backup.capture", error)]);
                }
            }
            restore = displaced is not null && new RawSecurityDescriptor(displaced, 0).DiscretionaryAcl is not null &&
                change.Access is not null && MatchesDisplacedWindowsAccess(displaced, change.Access);
            if (!restore) throw WorkspaceConfiguration.Conflict();
            boundary?.Invoke(change.Id, Boundary.AfterReplace);
        }
        catch (Exception error) { failure = error; throw; }
        finally
        {
            try
            {
                var desired = PrivateWindowsAccess();
                if (restore) desired.SetSecurityDescriptorBinaryForm(change.Access!, AccessControlSections.Access);
                publisher.SetAccessControl(desired);
                if (!MatchesRestoredWindowsAccess(publisher.GetAccessControl().GetSecurityDescriptorBinaryForm(),
                    restore ? change.Access! : desired.GetSecurityDescriptorBinaryForm())) throw WorkspaceConfiguration.Conflict();
            }
            catch (Exception error) { cleanup.Add(("initialization.publisher.restore", error)); }
            var contained = false;
            try { ProtectDisplaced(displacedPath); contained = true; }
            catch (Exception error) { cleanup.Add(("initialization.backup.protect", error)); }
            if (contained && File.Exists(displacedPath))
            {
                try { File.Move(displacedPath, replaced); } // Never overwrite an existing recovery slot.
                catch (Exception error) { cleanup.Add(("initialization.backup.retain", error)); }
            }
            if (failure is not null) CleanupFailures.TryAttach(failure, cleanup);
            else if (cleanup.Count != 0)
            {
                var primary = cleanup[0].Error;
                CleanupFailures.TryAttach(primary, cleanup);
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(primary).Throw();
            }
        }
    }

    [SupportedOSPlatform("windows")]
    internal static byte[] ReadWindowsAccess(string path)
    {
        var access = ReadRawWindowsAccess(path);
        if (new RawSecurityDescriptor(access, 0).DiscretionaryAcl is null) throw WorkspaceConfiguration.Conflict();
        return access;
    }

    [SupportedOSPlatform("windows")]
    private static byte[] ReadRawWindowsAccess(string path) =>
        new FileInfo(path).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();

    [SupportedOSPlatform("windows")]
    private static bool SameWindowsAccess(byte[] first, byte[] second)
    {
        var left = new FileSecurity(); left.SetSecurityDescriptorBinaryForm(first, AccessControlSections.Access);
        var right = new FileSecurity(); right.SetSecurityDescriptorBinaryForm(second, AccessControlSections.Access);
        return left.GetSecurityDescriptorSddlForm(AccessControlSections.Access) == right.GetSecurityDescriptorSddlForm(AccessControlSections.Access);
    }

    [SupportedOSPlatform("windows")]
    internal static bool MatchesDisplacedWindowsAccess(byte[] observed, byte[] expected)
    {
        // Independent parsed copies: neither retained raw recovery buffer is normalized or changed.
        var before = new RawSecurityDescriptor(expected, 0);
        var after = new RawSecurityDescriptor(observed, 0);
        if (before.DiscretionaryAcl is not { } original || after.DiscretionaryAcl is not { } displaced) return false;
        var originalBytes = new byte[original.BinaryLength]; original.GetBinaryForm(originalBytes, 0);
        var displacedBytes = new byte[displaced.BinaryLength]; displaced.GetBinaryForm(displacedBytes, 0);
        if (before.ControlFlags == after.ControlFlags && originalBytes.AsSpan().SequenceEqual(displacedBytes)) return true;

        // The measured legacy backup transition loses only Inherited ACE markers. No other byte may differ.
        const ControlFlags excluded = ControlFlags.DiscretionaryAclProtected | ControlFlags.DiscretionaryAclAutoInherited |
            ControlFlags.DiscretionaryAclAutoInheritRequired;
        if ((before.ControlFlags & excluded) != 0 || before.ControlFlags != after.ControlFlags ||
            original.Revision != displaced.Revision || original.Count != displaced.Count) return false;
        var lostInherited = false;
        for (var index = 0; index < original.Count; index++)
        {
            var difference = original[index].AceFlags ^ displaced[index].AceFlags;
            if (difference == 0) continue;
            if (difference != AceFlags.Inherited || (displaced[index].AceFlags & AceFlags.Inherited) != 0) return false;
            original[index].AceFlags &= ~AceFlags.Inherited;
            lostInherited = true;
        }
        if (!lostInherited) return false;
        original.GetBinaryForm(originalBytes, 0);
        return originalBytes.AsSpan().SequenceEqual(displacedBytes);
    }

    [SupportedOSPlatform("windows")]
    internal static bool MatchesRestoredWindowsAccess(byte[] observed, byte[] expected)
    {
        var before = new RawSecurityDescriptor(expected, 0);
        var after = new RawSecurityDescriptor(observed, 0);
        if (before.DiscretionaryAcl is not { } original || after.DiscretionaryAcl is not { } restored) return false;
        if (before.ControlFlags == after.ControlFlags) return SameWindowsAccess(observed, expected);

        // SetSecurityInfo can convert a legacy unprotected DACL to the current inheritance model.
        // Only FINAL setter verification accepts that marker addition; backup uses its separate transition check.
        const ControlFlags excluded = ControlFlags.DiscretionaryAclProtected | ControlFlags.DiscretionaryAclAutoInherited |
            ControlFlags.DiscretionaryAclAutoInheritRequired;
        if ((before.ControlFlags & excluded) != 0 ||
            after.ControlFlags != (before.ControlFlags | ControlFlags.DiscretionaryAclAutoInherited)) return false;
        var originalBytes = new byte[original.BinaryLength]; original.GetBinaryForm(originalBytes, 0);
        var restoredBytes = new byte[restored.BinaryLength]; restored.GetBinaryForm(restoredBytes, 0);
        return originalBytes.AsSpan().SequenceEqual(restoredBytes);
    }

    private static void ProtectDisplaced(string path)
    {
        FileAttributes attributes;
        try { attributes = File.GetAttributes(path); }
        catch (FileNotFoundException) { return; }
        catch (DirectoryNotFoundException) { return; }
        if ((attributes & FileAttributes.ReparsePoint) != 0) throw WorkspaceConfiguration.Conflict();
        if (OperatingSystem.IsWindows())
        {
            // Renaming an original preserves its DACL; a private parent alone does not replace broad file access.
            new FileInfo(path).SetAccessControl(PrivateWindowsAccess());
        }
    }

    [SupportedOSPlatform("windows")]
    private static FileSecurity PrivateWindowsAccess()
    {
        var security = new FileSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
        return security;
    }

    private static async Task RequireUnchangedAsync(Change change, CancellationToken ct)
    {
        var current = await WorkspaceInitialization.ReadAsync(change.Path, ct);
        if ((current is null) != (change.Original is null) || current is not null && !current.AsSpan().SequenceEqual(change.Original))
            throw WorkspaceConfiguration.Conflict();
        if (!OperatingSystem.IsWindows() && change.Mode is { } mode && File.GetUnixFileMode(change.Path) != mode)
            throw WorkspaceConfiguration.Conflict();
        if (OperatingSystem.IsWindows() && change.Access is { } access && !SameWindowsAccess(ReadWindowsAccess(change.Path), access))
            throw WorkspaceConfiguration.Conflict();
    }

    private static async Task DurableAsync(string path, byte[] bytes, CancellationToken ct)
    {
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true);
        await stream.WriteAsync(bytes, ct);
        ct.ThrowIfCancellationRequested();
        stream.Flush(flushToDisk: true);
    }

    private static void CreatePrivateDirectory(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            var security = new DirectorySecurity();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(path).Create(security);
        }
        else Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
}
