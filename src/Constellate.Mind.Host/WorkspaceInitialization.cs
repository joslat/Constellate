using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

[assembly: InternalsVisibleTo("Constellate.Mind.Host.Tests")]

namespace Constellate.Mind.Host;

/// <summary>Filesystem setup only; it neither opens a store nor attaches or authorizes a session.</summary>
public static class WorkspaceInitialization
{
    internal const int MaxFileBytes = 256 * 1024;

    public static async Task<WorkspaceInitializationPlan> PlanAsync(string workspace, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(workspace) || workspace.Length > 8192 || workspace.Any(char.IsControl)) throw WorkspaceConfiguration.Conflict();
        var requested = Path.GetFullPath(workspace);
        RealPath(requested);
        if (!Directory.Exists(requested)) throw WorkspaceConfiguration.Conflict();
        var (checkout, home) = await DiscoverAsync(requested, ct);
        var relative = Path.GetRelativePath(checkout, requested);
        if (Path.IsPathFullyQualified(relative) || relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw WorkspaceConfiguration.Conflict();
        RealPath(checkout); RealPath(home); RealPath(Path.Combine(checkout, ".git")); RealPath(Path.Combine(home, ".git"));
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

    private static async Task<(string Checkout, string Home)> DiscoverAsync(string directory, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        var start = new ProcessStartInfo("git")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            WorkingDirectory = directory
        };
        // Git repository/config overrides must not redirect discovery to unrelated user state.
        foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase)).ToArray()) start.Environment.Remove(key);
        start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        start.Environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        foreach (var argument in new[] { "--no-optional-locks", "-c", "core.fsmonitor=false", "-C", directory,
                     "rev-parse", "--path-format=absolute", "--show-toplevel", "--git-common-dir", "--git-dir" }) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw WorkspaceConfiguration.Conflict();
        var output = BoundedTextAsync(process.StandardOutput, timeout.Token);
        var error = BoundedTextAsync(process.StandardError, timeout.Token);
        try
        {
            await Task.WhenAll(output, error, process.WaitForExitAsync(timeout.Token));
            timeout.Token.ThrowIfCancellationRequested();
            if (process.ExitCode != 0) throw WorkspaceConfiguration.Conflict();
            var lines = (await output).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')).ToArray();
            if (lines.Length != 3 || lines.Any(line => !Path.IsPathFullyQualified(line) || line.Any(char.IsControl))) throw WorkspaceConfiguration.Conflict();
            var checkout = Path.TrimEndingDirectorySeparator(Path.GetFullPath(lines[0]));
            var common = Path.TrimEndingDirectorySeparator(Path.GetFullPath(lines[1]));
            var gitDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(lines[2]));
            if (Path.GetFileName(common) != ".git" || !Directory.Exists(common)) throw WorkspaceConfiguration.Conflict();
            await RequireLayoutAsync(checkout, common, gitDirectory, timeout.Token);
            return (checkout, Path.GetDirectoryName(common)!);
        }
        finally
        {
            // Both original reads and the one owned read-only Git process settle before returning.
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            try { await Task.WhenAll(output, error); } catch { /* Original operation above retains the failure. */ }
        }
    }

    private static async Task RequireLayoutAsync(string checkout, string common, string gitDirectory, CancellationToken ct)
    {
        var marker = Path.Combine(checkout, ".git");
        RealPath(marker); RealPath(common); RealPath(gitDirectory);
        if (Directory.Exists(marker))
        {
            if (!SamePath(marker, common) || !SamePath(gitDirectory, common)) throw WorkspaceConfiguration.Conflict();
        }
        else if (File.Exists(marker))
        {
            // A supported linked worktree must have matching forward, common-dir and administrative back pointers.
            var pointer = await PointerAsync(marker, "gitdir: ", ct);
            if (!SamePath(Path.GetFullPath(pointer, checkout), gitDirectory) ||
                !SamePath(Path.GetDirectoryName(gitDirectory)!, Path.Combine(common, "worktrees"))) throw WorkspaceConfiguration.Conflict();
            var commonPointer = await PointerAsync(Path.Combine(gitDirectory, "commondir"), "", ct);
            var backPointer = await PointerAsync(Path.Combine(gitDirectory, "gitdir"), "", ct);
            if (!SamePath(Path.GetFullPath(commonPointer, gitDirectory), common) ||
                !SamePath(Path.GetFullPath(backPointer, gitDirectory), marker)) throw WorkspaceConfiguration.Conflict();
        }
        else throw WorkspaceConfiguration.Conflict();
        ct.ThrowIfCancellationRequested();
    }

    private static bool SamePath(string first, string second) => string.Equals(
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)),
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    private static async Task<string> PointerAsync(string path, string prefix, CancellationToken ct)
    {
        var bytes = await ReadAsync(path, ct);
        if (bytes is null || bytes.Length > 8192) throw WorkspaceConfiguration.Conflict();
        var text = new UTF8Encoding(false, true).GetString(bytes).TrimEnd('\r', '\n');
        if (!text.StartsWith(prefix, StringComparison.Ordinal) || text.Length == prefix.Length || text.Any(char.IsControl)) throw WorkspaceConfiguration.Conflict();
        return text[prefix.Length..];
    }

    private static async Task<string> BoundedTextAsync(StreamReader reader, CancellationToken ct)
    {
        var text = new StringBuilder();
        var chars = new char[1024];
        int count;
        while ((count = await reader.ReadAsync(chars, ct)) != 0)
        {
            if (text.Length + count > 32 * 1024) throw WorkspaceConfiguration.Conflict();
            text.Append(chars, 0, count);
        }
        return text.ToString();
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
                        await ReplaceWindowsAsync(change, staged, replaced, boundary);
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
    private static async Task ReplaceWindowsAsync(Change change, string staged, string replaced, Action<int, Boundary>? boundary)
    {
        // No data/delete access is requested: ReplaceFile opens the replacement with share0.
        // The retained security-only handle identifies our publisher even if a later user save replaces its path.
        using var publisher = new FileInfo(staged).Create(FileMode.Open, FileSystemRights.ReadPermissions | FileSystemRights.ChangePermissions,
            FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.None, null);
        var restore = false;
        try
        {
            byte[]? displaced = null;
            try { File.Replace(staged, change.Path, replaced); }
            finally
            {
                // Native failure can still create a backup. Capture its observed metadata before privacy protection.
                if (File.Exists(replaced))
                {
                    displaced = ReadRawWindowsAccess(replaced);
                    await DurableAsync(replaced + ".access", displaced, CancellationToken.None);
                }
            }
            restore = displaced is not null && new RawSecurityDescriptor(displaced, 0).DiscretionaryAcl is not null &&
                change.Access is not null && MatchesDisplacedWindowsAccess(displaced, change.Access);
            if (!restore) throw WorkspaceConfiguration.Conflict();
            boundary?.Invoke(change.Id, Boundary.AfterReplace);
        }
        finally
        {
            try
            {
                if (restore)
                {
                    var desired = new FileSecurity();
                    desired.SetSecurityDescriptorBinaryForm(change.Access!, AccessControlSections.Access);
                    publisher.SetAccessControl(desired);
                    if (!MatchesRestoredWindowsAccess(publisher.GetAccessControl().GetSecurityDescriptorBinaryForm(), change.Access!))
                        throw WorkspaceConfiguration.Conflict();
                }
            }
            finally { ProtectDisplaced(replaced); } // Also runs if native replacement or metadata preservation fails.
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
            var security = new FileSecurity();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
            new FileInfo(path).SetAccessControl(security);
        }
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
