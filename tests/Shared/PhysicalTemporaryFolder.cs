using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Constellate.Tests.Shared;

/// <summary>The temporary folder by its physical path, for the whole test process and the children it starts.
/// On macOS the temporary folder ($TMPDIR, /var/folders/...; or /tmp) sits under a link: /var and /tmp point to
/// /private/var and /private/tmp. The recorder refuses private state with a link anywhere in its path
/// (StandardCliLaunch.RealPath), as it should, and a child's working directory is reported by its physical path, so
/// state the tests keep under the temporary folder must use the physical path. Nothing changes where the temporary folder
/// has no link (Linux runners, this repository's Windows machines). Linked into each test project that needs it.</summary>
internal static class PhysicalTemporaryFolder
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255:The 'ModuleInitializer' attribute should not be used in libraries",
        Justification = "A test assembly sets its own process's temporary folder once, before any test reads it.")]
    internal static void Use()
    {
        if (OperatingSystem.IsWindows()) return;
        var current = Path.GetFullPath(Path.GetTempPath());
        var physical = Resolve(current, 0);
        if (!string.Equals(physical.TrimEnd('/'), current.TrimEnd('/'), StringComparison.Ordinal))
            Environment.SetEnvironmentVariable("TMPDIR", physical.TrimEnd('/') + "/");
    }

    internal static string Resolve(string path, int links)
    {
        if (links > 40) throw new IOException("The temporary folder's links do not end.");
        var full = Path.GetFullPath(path); var resolved = Path.GetPathRoot(full)!;
        foreach (var segment in full[resolved.Length..].Split(['/', Path.DirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
        {
            var entry = new DirectoryInfo(Path.Combine(resolved, segment));
            resolved = entry.Exists && entry.LinkTarget is not null
                ? Resolve(entry.ResolveLinkTarget(returnFinalTarget: true)?.FullName
                    ?? throw new IOException("The temporary folder's link has no target."), links + 1)
                : entry.FullName;
        }
        return resolved;
    }
}
