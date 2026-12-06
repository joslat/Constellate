using System.Text.Json.Serialization;
using Constellate.Recorder.Hooks;
using Constellate.Mind.Host;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>Trusted local launch configuration. Each open creates fresh run/session ownership.</summary>
public sealed record LiveWorkspaceOptions(string DotnetPath, string? RelateBinaryPath = null, string? RunRoot = null,
    string? WorkspacePath = null)
{
    public HarnessId Harness { get; init; } = HarnessId.Copilot;
    public string? ClaudeExecutablePath { get; init; }
    [JsonIgnore]
    public ClaudeBitdeerRoute? BitdeerRoute { get; init; }
    public string? ClaudeAllowanceExecutablePath { get; init; }
    public string? CodexAllowanceExecutablePath { get; init; }
    public string? AllowanceStateRoot { get; init; }
    public string? HandoverClaudeExecutablePath { get; init; }
    public bool HandoverFileTools { get; init; }
    public Uri? MemoryOllamaEndpoint { get; init; }
    [JsonIgnore]
    internal WorkspaceSelection? DesktopSelection { get; init; }
    /// <summary>The folder of the home store, which holds the personal mind. Null opens no home store: nothing is read or
    /// written outside the workspace. The desktop launch supplies the profile default; see <see cref="HomeStore.DefaultRoot()"/>.
    /// The folder is in the owner's profile, so it is never written into a report.</summary>
    [JsonIgnore]
    public string? HomeRoot { get; init; }

    internal (string Binary, string Root, string Dotnet, string HostDll) Validate()
    {
        if (BitdeerRoute is not null && (Harness != HarnessId.ClaudeCode || ClaudeAllowanceExecutablePath is not null ||
            HandoverClaudeExecutablePath is not null || HandoverFileTools))
            throw new ArgumentException("A scoped Bitdeer route requires Claude Code without a first-party allowance reader or hand-over route.");
        if (MemoryOllamaEndpoint is { } endpoint) ValidateMemoryEndpoint(endpoint);
        if (Harness is not (HarnessId.Copilot or HarnessId.ClaudeCode)) throw new ArgumentException("This live workflow supports Copilot or Claude Code.");
        if (Harness == HarnessId.ClaudeCode)
        {
            var executable = RealFile(ClaudeExecutablePath ?? throw new ArgumentException("Claude Code requires its absolute native executable path."));
            if (Path.GetExtension(executable).ToLowerInvariant() is ".cmd" or ".ps1" or ".bat") throw new ArgumentException("Claude Code requires its native executable, not a shell wrapper.");
        }
        else if (ClaudeExecutablePath is not null) throw new ArgumentException("A Claude executable requires the Claude Code harness.");
        if (HandoverClaudeExecutablePath is not null)
        {
            if (Harness != HarnessId.Copilot) throw new ArgumentException("This hand-over route requires a Copilot source.");
            var recipient = RealFile(HandoverClaudeExecutablePath);
            if (Path.GetExtension(recipient).ToLowerInvariant() is ".cmd" or ".ps1" or ".bat")
                throw new ArgumentException("The hand-over recipient requires a native executable.");
        }
        else if (HandoverFileTools) throw new ArgumentException("Hand-over file tools require an explicit coding executable.");
        var binary = ReplayBinary.Resolve(RelateBinaryPath);
        var dotnet = RealFile(DotnetPath, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
        var host = RealFile(typeof(MindHost).Assembly.Location, "Constellate.Mind.Host.dll");
        RealFile(binary);
        var root = Path.GetFullPath(RunRoot ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Constellate", "live"));
        RequireRealDirectory(root, allowMissing: true);
        if (DesktopSelection is { } selection && (WorkspacePath is null || !WorkspaceSelection.SameCheckout(selection.Checkout, WorkspacePath)))
            throw new ArgumentException("The workspace path must match the desktop selection.");
        if (WorkspacePath is not null)
        {
            if (!Path.IsPathFullyQualified(WorkspacePath)) throw new ArgumentException("A selected workspace requires an absolute path.");
            if (DesktopSelection?.Create == true) WorkspaceSelection.RequireNewCheckout(WorkspacePath);
            else RequireRealDirectory(WorkspacePath);
        }
        if (HomeRoot is not null)
        {
            if (!Path.IsPathFullyQualified(HomeRoot)) throw new ArgumentException("The home store requires an absolute folder.");
            // Personal rules never enter a repository: the home store cannot be a workspace's folder or lie inside one.
            if (WorkspacePath is not null && (HomeStore.IsWithin(HomeRoot, WorkspacePath) || HomeStore.IsWithin(WorkspacePath, HomeRoot)))
                throw new ArgumentException("The home store must be outside the workspace repository.");
            RequireRealDirectory(HomeRoot, allowMissing: true);
        }
        return (binary, root, dotnet, host);
    }

    internal static void ValidateMemoryEndpoint(Uri endpoint)
    {
        if (!endpoint.IsAbsoluteUri || endpoint.Scheme != "http" || !endpoint.IsLoopback ||
            endpoint.UserInfo.Length != 0 || endpoint.AbsolutePath != "/" || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0)
            throw new ArgumentException("Memory requires an HTTP loopback origin.");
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
