using System.Runtime.InteropServices;

namespace Constellate.Mind.Host;

/// <summary>One native atomic exchange, with no rename/copy/delete fallback.</summary>
internal static class UnixFileExchange
{
    internal static void Exchange(string publication, string target)
    {
        if (!Path.IsPathFullyQualified(publication) || !Path.IsPathFullyQualified(target) ||
            publication.Contains('\0') || target.Contains('\0') || publication == target)
            throw WorkspaceConfiguration.Conflict();
        try
        {
            var result = OperatingSystem.IsLinux() ? LinuxExchange(-100, publication, -100, target, 2) :
                OperatingSystem.IsMacOS() ? MacExchange(publication, target, 2) :
                throw new PlatformNotSupportedException("atomic_exchange_unavailable");
            if (result != 0) throw new IOException("atomic_exchange_failed");
        }
        catch (EntryPointNotFoundException) { throw new PlatformNotSupportedException("atomic_exchange_unavailable"); }
        catch (DllNotFoundException) { throw new PlatformNotSupportedException("atomic_exchange_unavailable"); }
    }

    // Probe only two exclusive owned files before any managed target is published. A filesystem
    // which rejects or fails to exchange both slots cannot be mistaken for supported replacement.
    internal static void Probe(string privateDirectory, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var left = Path.Combine(privateDirectory, "exchange-probe-left");
        var right = Path.Combine(privateDirectory, "exchange-probe-right");
        WriteProbe(left, 1);
        WriteProbe(right, 2);
        ct.ThrowIfCancellationRequested();
        Exchange(left, right);
        if (!IsProbe(left, 2) || !IsProbe(right, 1)) throw new IOException("atomic_exchange_unavailable");
        ct.ThrowIfCancellationRequested();
    }

    private static void WriteProbe(string path, byte value)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        file.WriteByte(value);
        file.Flush(flushToDisk: true);
    }

    private static bool IsProbe(string path, byte expected)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return file.ReadByte() == expected && file.ReadByte() == -1;
    }

    // Linux <stdio.h>: AT_FDCWD=-100, RENAME_EXCHANGE=2.
    [DllImport("libc", EntryPoint = "renameat2", SetLastError = true)]
    private static extern int LinuxExchange(int oldDirectory, [MarshalAs(UnmanagedType.LPUTF8Str)] string oldPath,
        int newDirectory, [MarshalAs(UnmanagedType.LPUTF8Str)] string newPath, uint flags);

    // Darwin <sys/stdio.h>: renamex_np is available since macOS 10.12, RENAME_SWAP=2.
    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "renamex_np", SetLastError = true)]
    private static extern int MacExchange([MarshalAs(UnmanagedType.LPUTF8Str)] string oldPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string newPath, uint flags);
}
