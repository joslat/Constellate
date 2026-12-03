using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Constellate.App;

/// <summary>Reserves owned staging and publishes a checkout without replacing a competing filesystem entry.</summary>
internal static class WorkspaceDirectory
{
    internal static void CreateStage(string path)
    {
        const ushort ownerOnly = 0x1c0; // 0700
        var created = OperatingSystem.IsWindows() ? CreateDirectoryW(WindowsPath(path), 0)
            : OperatingSystem.IsLinux() ? LinuxMkdir(path, ownerOnly) == 0
            : OperatingSystem.IsMacOS() ? MacMkdir(path, ownerOnly) == 0
            : throw new PlatformNotSupportedException("This platform cannot create workspace staging.");
        if (!created) throw Failure("Could not reserve a fresh workspace staging directory.");
    }

    internal static void Publish(string stage, string destination)
    {
        const int cwd = -100; // Linux AT_FDCWD. Both paths are absolute.
        const uint linuxNoReplace = 1;
        const uint macExclusive = 4;
        var moved = OperatingSystem.IsWindows() ? MoveFileW(WindowsPath(stage), WindowsPath(destination))
            : OperatingSystem.IsLinux() ? RenameAt2(cwd, stage, cwd, destination, linuxNoReplace) == 0
            : OperatingSystem.IsMacOS() ? RenameExclusive(stage, destination, macExclusive) == 0
            : throw new PlatformNotSupportedException("This platform cannot publish a new workspace.");
        if (!moved) throw Failure("Could not publish the checkout at its new location.");
    }

    private static string WindowsPath(string path) => path.StartsWith(@"\\?\", StringComparison.Ordinal) ? path
        : path.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + path[2..] : @"\\?\" + path;

    private static IOException Failure(string message) => new(message, new Win32Exception(Marshal.GetLastPInvokeError()));

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateDirectoryW(string path, nint securityAttributes);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MoveFileW(string existingPath, string newPath);

    [DllImport("libc", EntryPoint = "mkdir", SetLastError = true)]
    private static extern int LinuxMkdir([MarshalAs(UnmanagedType.LPUTF8Str)] string path, uint mode);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "mkdir", SetLastError = true)]
    private static extern int MacMkdir([MarshalAs(UnmanagedType.LPUTF8Str)] string path, ushort mode);

    [DllImport("libc", EntryPoint = "renameat2", SetLastError = true)]
    private static extern int RenameAt2(int oldDirectory, [MarshalAs(UnmanagedType.LPUTF8Str)] string oldPath,
        int newDirectory, [MarshalAs(UnmanagedType.LPUTF8Str)] string newPath, uint flags);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "renamex_np", SetLastError = true)]
    private static extern int RenameExclusive([MarshalAs(UnmanagedType.LPUTF8Str)] string oldPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string newPath, uint flags);
}
