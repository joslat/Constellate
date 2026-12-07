using System.Text.RegularExpressions;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// docs/cross-platform/rules.md, rules 1, 3 and 4: the system is identified only in the platform layer, and Windows-only
/// calls live only there. The files below are the deliberate exceptions, each with its count and its reason; a count may
/// only fall. When one reaches zero, remove its line (docs/cross-platform/inventory.md says what remains).
/// </summary>
public sealed class PlatformArchitectureTests
{
    private static readonly Regex SystemCheck = new(@"OperatingSystem\.Is[A-Za-z]+\s*\(|RuntimeInformation\.IsOSPlatform|OSVersion\.Platform", RegexOptions.Compiled);
    private static readonly Regex WindowsCall = new(
        @"DllImport\(""(kernel32|user32|advapi32|ntdll|shell32|comctl32)|LibraryImport\(""(kernel32|user32|advapi32|ntdll|shell32|comctl32)|Microsoft\.Win32|\bRegistry\.|WindowsIdentity|CreateJobObject|AssignProcessToJobObject|icacls|cmd\.exe|conhost|powershell\.exe",
        RegexOptions.Compiled);
    private static readonly Regex ExecutableLiteral = new(@"\.exe""", RegexOptions.Compiled);

    /// <summary>The layer itself: the shared half and the app's window half.</summary>
    private static readonly string[] Layer = ["src/Shared/Platform/", "src/Constellate.App/Platform/"];

    /// <summary>Not moved yet, or not to be moved, with the reason. Counts are the most that may remain.</summary>
    internal static readonly IReadOnlyDictionary<string, (int Checks, int WindowsCalls, string Reason)> Exceptions =
        new Dictionary<string, (int, int, string)>(StringComparer.Ordinal)
        {
            ["src/Constellate.Store.Relate/MindPublicationAccess.cs"] = (24, 0,
                "Publishing the shared mind keeps each file's own access, an access list on Windows and mode bits on Unix, read back byte for byte. Security-reviewed; it moves with its own review (inventory step 3), not on the replay path."),
            ["src/Constellate.Mind.Host/WorkspaceInitialization.cs"] = (11, 2,
                "Initialising a workspace restores a replaced file's exact access list on Windows and its mode on Unix, through an atomic exchange. Security-reviewed; it moves with its own review (inventory step 3)."),
            ["src/Constellate.Recorder.Hooks/ClaudeSubagentHookFiles.cs"] = (4, 2,
                "The sub-agent hook journal measures its Windows access-list phases separately from the Unix path; kept until its own review."),
            ["src/Constellate.Mind.Host/OwnedStdioBridge.cs"] = (3, 1,
                "The bridge's own, stricter check of its run folder: exactly one access rule on Windows, exactly mode 700 on Unix."),
            ["src/Constellate.Mind.Host/UnixFileExchange.cs"] = (2, 0,
                "An atomic exchange of two files, renameat2 on Linux and renamex_np on macOS: Unix-only by name, used by workspace initialisation."),
            ["src/Constellate.Recorder.Ahp/AgentHostRpcConnection.cs"] = (1, 0,
                "The VS Code agent host publishes a named pipe on Windows and a Unix socket elsewhere; Copilot recording, not on the macOS path."),
            ["src/Shared/CliProcessCreation.cs"] = (3, 0,
                "The CLI hand-off's process identity, v2:<system>:..., is a wire format linked into both ends of the bridge."),
            ["src/Shared/WindowsInheritanceCarrier.cs"] = (0, 11,
                "Windows-only by construction ([SupportedOSPlatform(\"windows\")]): the access-list carrier the two security-reviewed files above use."),
        };

    [Fact]
    public void SystemChecksAndWindowsCallsStayInsideThePlatformLayer()
    {
        var root = RepositoryRoot();
        var failures = new List<string>();
        var seen = new Dictionary<string, (int Checks, int Calls)>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal)) continue;
            if (Layer.Any(folder => relative.StartsWith(folder, StringComparison.Ordinal))) continue;
            var text = File.ReadAllText(file);
            var checks = SystemCheck.Matches(text).Count;
            var calls = WindowsCall.Matches(text).Count;
            var executables = ExecutableLiteral.Matches(text).Count;
            if (executables != 0) failures.Add($"{relative}: {executables} \".exe\" literal(s); use Platform.Current.ExecutableName (rule 4).");
            if (checks == 0 && calls == 0) continue;
            seen[relative] = (checks, calls);
            if (!Exceptions.TryGetValue(relative, out var allowed))
                failures.Add($"{relative}: {checks} system check(s) and {calls} Windows call(s) outside the platform layer; ask Platform.Current instead (rules 1-3).");
            else if (checks > allowed.Checks || calls > allowed.WindowsCalls)
                failures.Add($"{relative}: {checks} system check(s) and {calls} Windows call(s), more than the {allowed.Checks} and {allowed.WindowsCalls} allowed.");
        }
        foreach (var stale in Exceptions.Keys.Where(file => !seen.ContainsKey(file)))
            failures.Add($"{stale}: no system check or Windows call remains; remove it from the exceptions.");
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void ThePlatformLayerIdentifiesTheSystemInOnePlace()
    {
        var folder = Path.Combine(RepositoryRoot(), "src", "Shared", "Platform");
        var checks = Directory.EnumerateFiles(folder, "*.cs")
            .Select(file => (Name: Path.GetFileName(file), Count: SystemCheck.Matches(File.ReadAllText(file)).Count))
            .Where(file => file.Count != 0).ToArray();
        var detect = Assert.Single(checks);
        Assert.Equal("Platform.cs", detect.Name);
        Assert.Equal(3, detect.Count);
    }

    [Fact]
    public void EachImplementationIsMarkedForItsSystem()
    {
        var folder = Path.Combine(RepositoryRoot(), "src", "Shared", "Platform");
        Assert.Contains("[SupportedOSPlatform(\"windows\")]\ninternal sealed class WindowsPlatform", Normalized(Path.Combine(folder, "WindowsPlatform.cs")), StringComparison.Ordinal);
        var unix = Normalized(Path.Combine(folder, "UnixPlatform.cs"));
        Assert.Contains("[SupportedOSPlatform(\"linux\")]\n[SupportedOSPlatform(\"macos\")]\ninternal abstract class UnixPlatform", unix, StringComparison.Ordinal);
        Assert.Contains("[SupportedOSPlatform(\"macos\")]\ninternal sealed class MacPlatform", unix, StringComparison.Ordinal);
        Assert.Contains("[SupportedOSPlatform(\"linux\")]\ninternal sealed class LinuxPlatform", unix, StringComparison.Ordinal);
        static string Normalized(string path) => File.ReadAllText(path).Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    internal static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Constellate.slnx"))) return directory.FullName;
        throw new DirectoryNotFoundException("The repository root (Constellate.slnx) was not found above the test output.");
    }
}
