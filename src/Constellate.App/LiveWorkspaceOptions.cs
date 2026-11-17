using Constellate.Mind.Host;

namespace Constellate.App;

/// <summary>Trusted local launch configuration. Each open creates fresh run/session ownership.</summary>
public sealed record LiveWorkspaceOptions(string DotnetPath, string? RelateBinaryPath = null, string? RunRoot = null,
    string? WorkspacePath = null)
{
    internal (string Binary, string Root, string Dotnet, string HostDll) Validate()
    {
        var binary = ReplayBinary.Resolve(RelateBinaryPath);
        var dotnet = RealFile(DotnetPath, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
        var host = RealFile(typeof(MindHost).Assembly.Location, "Constellate.Mind.Host.dll");
        RealFile(binary);
        var root = Path.GetFullPath(RunRoot ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Constellate", "live"));
        RequireRealDirectory(root, allowMissing: true);
        if (WorkspacePath is not null)
        {
            if (!Path.IsPathFullyQualified(WorkspacePath)) throw new ArgumentException("A selected workspace requires an absolute path.");
            RequireRealDirectory(WorkspacePath);
        }
        return (binary, root, dotnet, host);
    }

    private static string RealFile(string path, string? expectedName = null)
    {
        if (!Path.IsPathFullyQualified(path) || !File.Exists(path) ||
            expectedName is not null && Path.GetFileName(path) != expectedName ||
            (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new ArgumentException("A real absolute launch file is required.");
        RequireRealDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        return Path.GetFullPath(path);
    }

    internal static void RequireRealDirectory(string path, bool allowMissing = false)
    {
        for (var directory = new DirectoryInfo(path); directory is not null; directory = directory.Parent)
        {
            if (!directory.Exists)
            {
                if (File.Exists(directory.FullName) || !allowMissing) throw new IOException("A real directory is required.");
                continue;
            }
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Live workspace paths must have no redirected ancestors.");
        }
    }
}
