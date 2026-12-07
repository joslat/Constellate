using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Constellate.Shared;

/// <summary>Windows: .exe names, access lists, job objects, case-insensitive paths.</summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsPlatform(PlatformHost host) : IPlatform
{
    private readonly Lazy<bool> symbolicLinks = new(ProbeSymbolicLinks);

    public SystemKind Kind => SystemKind.Windows;
    public string DisplayName => "Windows";
    public string RuntimeKey => "win-" + host.Architecture.ToString().ToLowerInvariant();

    public string ExecutableName(string tool) =>
        Path.GetExtension(tool).Equals(".exe", StringComparison.OrdinalIgnoreCase) ? tool : tool + ".exe";

    public IReadOnlyList<string> ToolFolders
    {
        get
        {
            var profile = host.ProfileFolder;
            var programs = host.ReadVariable("ProgramFiles");
            return ToolSearch.Folders(PathRules.Windows, PathComparer,
                profile.Length == 0 ? [] : [Path.Combine(profile, ".local", "bin"), Path.Combine(profile, ".dotnet", "tools")],
                string.IsNullOrEmpty(programs) ? [] : [Path.Combine(programs, "dotnet")]);
        }
    }

    public IReadOnlyList<string> SearchFolders() =>
        ToolSearch.Folders(PathRules.Windows, PathComparer, ToolSearch.SplitPath(host.ReadVariable("PATH"), PathRules.Windows), ToolFolders);

    // Only native executables: the app starts its tools directly, never through cmd.exe, so .cmd and .bat do not count.
    public string? FindTool(string tool) => ToolSearch.Find(ExecutableName(tool), SearchFolders(), PathRules.Windows, host.FileExists);

    public string AppDataFolder => host.AppDataFolder;
    public string ProfileFolder => host.ProfileFolder;
    public string LogFolder => Path.Combine(host.AppDataFolder, "Constellate", "logs");
    public IReadOnlyList<string> ApplicationFolders(string baseDirectory) => [baseDirectory];
    public string NullDevice => "NUL";
    public StringComparison PathComparison => StringComparison.OrdinalIgnoreCase;
    public StringComparer PathComparer => StringComparer.OrdinalIgnoreCase;
    public StringComparison VolumePathComparison => StringComparison.OrdinalIgnoreCase;
    public StringComparer VolumePathComparer => StringComparer.OrdinalIgnoreCase;
    public string PathIdentity(string fullPath) => fullPath.ToUpperInvariant();
    public bool TrimsTrailingDotsAndSpaces => true;
    public bool CanCreateSymbolicLinks => symbolicLinks.Value;

    public bool IsReservedName(string name)
    {
        var suffix = name.IndexOf('.');
        var stem = (suffix < 0 ? name : name[..suffix]).TrimEnd().ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" ||
            stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) &&
            "123456789¹²³".Contains(stem[3]);
    }

    // The profile's own access list is the user's; a new folder keeps it.
    public void CreateOwnerDirectory(string path) => Directory.CreateDirectory(path);

    public void CreatePrivateDirectory(string path) => new DirectoryInfo(path).Create(PrivatePolicy());

    public void MakePrivate(string directory)
    {
        var info = new DirectoryInfo(directory);
        if (!info.Exists || (info.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("A real folder is required.");
        info.SetAccessControl(PrivatePolicy());
        if (!IsPrivate(directory)) throw new IOException("The folder could not be made private to the current user.");
    }

    public bool IsPrivate(string path)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var token = WindowsOwnership.Of(identity); var sid = token.User;
        var directory = Directory.Exists(path);
        FileSystemSecurity policy = directory ? new DirectoryInfo(path).GetAccessControl() : new FileInfo(path).GetAccessControl();
        // Read raw null/absent DACL semantics before an empty rule enumeration can hide unrestricted access.
        var raw = new RawSecurityDescriptor(policy.GetSecurityDescriptorBinaryForm(), 0);
        if (!raw.ControlFlags.HasFlag(ControlFlags.DiscretionaryAclPresent) || raw.DiscretionaryAcl is null) return false;
        if (directory && !policy.AreAccessRulesProtected) return false;
        // The user, or an elevated token's exact default owner (WindowsOwnership); never any other owner.
        if (policy.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || !WindowsOwnership.Accepts(owner, token)) return false;
        foreach (FileSystemAccessRule rule in policy.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            if (rule.AccessControlType == AccessControlType.Allow && rule.IdentityReference.Value != sid.Value) return false;
        return true;
    }

    public void CreateFreshDirectory(string path)
    {
        if (!CreateDirectoryW(LongPath(path), 0)) throw Failure("Could not reserve a fresh workspace staging directory.");
    }

    public void MoveDirectoryWithoutReplacing(string source, string destination)
    {
        if (!MoveFileW(LongPath(source), LongPath(destination))) throw Failure("Could not publish the checkout at its new location.");
    }

    public void RestrictNewFile(FileStreamOptions options) { }

    public bool IsSharingViolation(IOException error) => error.HResult == unchecked((int)0x80070020);

    public IProcessTree Start(ProcessStartInfo start) => WindowsJob.Start(start);

    public void PrepareEnvironment() { }

    public string EnvironmentNote => "PATH as inherited from the user's environment.";

    private static DirectorySecurity PrivatePolicy()
    {
        var sid = WindowsIdentity.GetCurrent().User!;
        var policy = new DirectorySecurity(); policy.SetOwner(sid); policy.SetAccessRuleProtection(true, false);
        policy.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        return policy;
    }

    private static bool ProbeSymbolicLinks()
    {
        var folder = Path.Combine(Path.GetTempPath(), "constellate-link-probe-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "target"), "");
            File.CreateSymbolicLink(Path.Combine(folder, "link"), Path.Combine(folder, "target"));
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
        finally { try { Directory.Delete(folder, recursive: true); } catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } }
    }

    private static string LongPath(string path) => path.StartsWith(@"\\?\", StringComparison.Ordinal) ? path
        : path.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + path[2..] : @"\\?\" + path;

    private static IOException Failure(string message) => new(message, new Win32Exception(Marshal.GetLastPInvokeError()));

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateDirectoryW(string path, nint securityAttributes);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MoveFileW(string existingPath, string newPath);

    /// <summary>A job object that kills every process in it when it is closed, so stopping the root stops the tree, and a
    /// crash of this process stops the children too. A child started before assignment is still found by the tree walk.</summary>
    private sealed class WindowsJob(Process root, nint job) : IProcessTree
    {
        private int disposed;
        public Process Root { get; } = root;

        internal static IProcessTree Start(ProcessStartInfo start)
        {
            var job = CreateJobObjectW(0, null);
            if (job == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
            try
            {
                var limits = new ExtendedLimitInformation { Basic = new BasicLimitInformation { LimitFlags = KillOnJobClose } };
                if (!SetInformationJobObject(job, ExtendedLimitInformationClass, ref limits, (uint)Marshal.SizeOf<ExtendedLimitInformation>()))
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                var process = Process.Start(start) ?? throw new InvalidOperationException("The process did not start.");
                // A process that has already exited cannot be assigned; the tree walk in StopAll still covers it.
                try { AssignProcessToJobObject(job, process.Handle); }
                catch (InvalidOperationException) { }
                return new WindowsJob(process, job);
            }
            catch
            {
                CloseHandle(job);
                throw;
            }
        }

        public void StopAll()
        {
            try { if (!Root.HasExited) Root.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { /* It exited between the check and the call. */ }
            TerminateJobObject(job, 1);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0) return;
            CloseHandle(job);
            Root.Dispose();
        }

        private const uint KillOnJobClose = 0x2000;
        private const int ExtendedLimitInformationClass = 9;

        [StructLayout(LayoutKind.Sequential)]
        private struct BasicLimitInformation
        {
            public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
            public uint LimitFlags;
            public nuint MinimumWorkingSetSize, MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public nuint Affinity;
            public uint PriorityClass, SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IoCounters
        {
            public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ExtendedLimitInformation
        {
            public BasicLimitInformation Basic;
            public IoCounters Io;
            public nuint ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern nint CreateJobObjectW(nint attributes, string? name);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetInformationJobObject(nint job, int infoClass, ref ExtendedLimitInformation info, uint length);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AssignProcessToJobObject(nint job, nint process);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool TerminateJobObject(nint job, uint exitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(nint handle);
    }
}
