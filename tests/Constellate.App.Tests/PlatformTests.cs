using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Constellate.Shared;
using Xunit;

// The macOS, Linux and Windows rules are constructed here with a fake host so that their logic runs on every system.
// No macOS or Linux call is reached: the file system, the environment and child processes go through PlatformHost.
// Tests that touch the real system are guarded and skipped, with the reason, on the other systems (rule 15).
#pragma warning disable CA1416

namespace Constellate.App.Tests;

public sealed class PlatformTests
{
    private const string Home = "/Users/ada";

    [Fact]
    public void TheSystemIsIdentifiedOnceAndMatchesThisMachine()
    {
        var expected = OperatingSystem.IsWindows() ? SystemKind.Windows : OperatingSystem.IsMacOS() ? SystemKind.MacOS : SystemKind.Linux;
        Assert.Equal(expected, Platform.Current.Kind);
        Assert.Same(Platform.Current, Platform.Current);
        var fake = new FakeHost();
        using (Platform.UseForTests(new LinuxPlatform(fake.Host)))
            Assert.Equal(SystemKind.Linux, Platform.Current.Kind);
        Assert.Equal(expected, Platform.Current.Kind);
    }

    [Fact]
    public void MacToolFoldersFollowTheDesignOrder()
    {
        var mac = new MacPlatform(new FakeHost().Host);
        Assert.Equal(["/opt/homebrew/bin", "/usr/local/bin", Home + "/.local/bin", Home + "/.npm-global/bin", Home + "/.dotnet/tools", "/usr/local/share/dotnet"],
            mac.ToolFolders);
        Assert.Equal("claude", mac.ExecutableName("claude"));
        Assert.Equal("/dev/null", mac.NullDevice);
    }

    [Fact]
    public void AFinderLaunchFindsClaudeThroughTheLoginShellAskedOnce()
    {
        var fake = new FakeHost
        {
            Path = "/usr/bin:/bin:/usr/sbin:/sbin",
            ShellOutput = "Last login: Sun Dec 6\n" + ToolSearch.PathMarker + "/opt/homebrew/bin:" + Home + "/.local/bin:/usr/bin\n",
            Files = { Home + "/.local/bin/claude", "/usr/bin/git", "/opt/homebrew/bin/git", "/opt/homebrew/bin/node" }
        };
        var mac = new MacPlatform(fake.Host);
        Assert.Equal(Home + "/.local/bin/claude", mac.FindTool("claude"));
        // The process's own PATH comes first (rule 5); the shell's adds what launchd's PATH lacks.
        Assert.Equal("/usr/bin/git", mac.FindTool("git"));
        Assert.Equal("/opt/homebrew/bin/node", mac.FindTool("node"));
        Assert.Null(mac.FindTool("dotnet"));
        Assert.Equal(["/usr/bin", "/bin", "/usr/sbin", "/sbin", "/opt/homebrew/bin", Home + "/.local/bin",
            "/usr/local/bin", Home + "/.npm-global/bin", Home + "/.dotnet/tools", "/usr/local/share/dotnet"], mac.SearchFolders());
        var asked = Assert.Single(fake.Runs);
        Assert.Equal("/bin/zsh", asked.Program);
        Assert.Equal(["-ilc", "printf '" + ToolSearch.PathMarker + "%s\\n' \"$PATH\""], asked.Arguments);
        Assert.Equal(MacPlatform.LoginShellTimeout, asked.Timeout);
        Assert.True(asked.Timeout <= TimeSpan.FromSeconds(5));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("zsh")]
    [InlineData("/opt/missing/fish")]
    public void AnUnusableShellVariableFallsBackToZsh(string? shell)
    {
        var fake = new FakeHost { Shell = shell, ShellOutput = null };
        new MacPlatform(fake.Host).FindTool("claude");
        Assert.Equal("/bin/zsh", Assert.Single(fake.Runs).Program);
    }

    [Fact]
    public void TheUsersOwnShellIsAskedWhenItExists()
    {
        var fake = new FakeHost { Shell = "/opt/homebrew/bin/bash", Files = { "/opt/homebrew/bin/bash" } };
        new MacPlatform(fake.Host).FindTool("claude");
        Assert.Equal("/opt/homebrew/bin/bash", Assert.Single(fake.Runs).Program);
    }

    [Fact]
    public void AShellThatGivesNoPathStillLeavesTheKnownFolders()
    {
        var fake = new FakeHost { Path = "/usr/bin:/bin", ShellOutput = null, Files = { Home + "/.local/bin/claude" }, Folders = { "/usr/local/bin" } };
        var mac = new MacPlatform(fake.Host);
        Assert.Equal(Home + "/.local/bin/claude", mac.FindTool("claude"));
        mac.PrepareEnvironment();
        Assert.Contains("gave no PATH within 3 s", mac.EnvironmentNote, StringComparison.Ordinal);
        Assert.Equal("/usr/bin:/bin:/usr/local/bin", fake.Written["PATH"]);
        var missing = new ToolNotFoundException("claude", mac.SearchFolders());
        Assert.Contains("claude was not found. Looked in /usr/bin, /bin, /opt/homebrew/bin, /usr/local/bin", missing.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PrepareEnvironmentMergesOnceWithOnlyExistingKnownFolders()
    {
        var fake = new FakeHost
        {
            Path = "/usr/bin:/bin:/usr/bin",
            ShellOutput = ToolSearch.PathMarker + "/opt/homebrew/bin:" + Home + "/.local/bin",
            Folders = { "/opt/homebrew/bin", Home + "/.dotnet/tools" }
        };
        var mac = new MacPlatform(fake.Host);
        mac.PrepareEnvironment();
        mac.PrepareEnvironment();
        Assert.Equal("/usr/bin:/bin:/opt/homebrew/bin:" + Home + "/.local/bin:" + Home + "/.dotnet/tools", fake.Written["PATH"]);
        Assert.Equal(1, fake.Writes);
        Assert.Single(fake.Runs);
        Assert.Contains("2 folders from the login shell (/bin/zsh)", mac.EnvironmentNote, StringComparison.Ordinal);
    }

    [Fact]
    public void RelativeEmptyAndQuotedEntriesAreNeverSearched()
    {
        var fake = new FakeHost { Path = ".:bin::\"/opt/tools\":/usr/bin/", ShellOutput = ToolSearch.PathMarker + "./x:sbin", Files = { "./claude", "bin/claude" } };
        var mac = new MacPlatform(fake.Host);
        Assert.Equal(["/opt/tools", "/usr/bin"], mac.SearchFolders().Take(2));
        Assert.DoesNotContain(mac.SearchFolders(), folder => !folder.StartsWith('/'));
        Assert.Null(mac.FindTool("claude"));
        Assert.Null(mac.FindTool("../claude"));
    }

    [Fact]
    public void AnAppStartedFromATerminalUsesItsPathAndDoesNotAskTheLoginShell()
    {
        var fake = new FakeHost
        {
            Path = "/opt/homebrew/bin:/usr/bin:/bin",
            Variables = { ["TERM"] = "xterm-256color" },
            ShellOutput = ToolSearch.PathMarker + "/should/not/be/used\n",
            Files = { "/opt/homebrew/bin/git", "/usr/bin/git" }
        };
        var mac = new MacPlatform(fake.Host);
        mac.PrepareEnvironment();
        Assert.Empty(fake.Runs);
        Assert.Equal("/opt/homebrew/bin/git", mac.FindTool("git"));
        Assert.Contains("login shell was not asked", mac.EnvironmentNote, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Architecture.Arm64, "osx-arm64")]
    [InlineData(Architecture.X64, "osx-x64")]
    public void TheMacRuntimeKeyNamesAPinnedRelateRelease(Architecture architecture, string key)
    {
        var mac = new MacPlatform(new FakeHost { Architecture = architecture }.Host);
        Assert.Equal(key, mac.RuntimeKey);
        Assert.True(PinnedRelease(key), key + " has no pinned Relate binary in tools/relate/releases.json.");
    }

    [Theory]
    [InlineData("/Applications/Constellate.app/Contents/MacOS/", "/Applications/Constellate.app/Contents/Resources")]
    [InlineData("/Applications/Constellate.app/Contents/MacOS", "/Applications/Constellate.app/Contents/Resources")]
    [InlineData("/Users/ada/constellate/src/Constellate.App/bin/Release/net10.0/", null)]
    [InlineData("/Users/ada/Contents/MacOS/", null)]
    public void FilesShippedInTheBundleAreLookedForInResources(string baseDirectory, string? resources)
    {
        var folders = new MacPlatform(new FakeHost().Host).ApplicationFolders(baseDirectory);
        Assert.Equal(baseDirectory, folders[0]);
        if (resources is null) Assert.Single(folders);
        else Assert.Equal(resources, folders[1]);
    }

    [Fact]
    public void MakePrivateSetsMode700AndVerifiesWhatItSet()
    {
        var fake = new FakeHost { Folders = { "/tmp/run" }, Modes = { ["/tmp/run"] = (UnixFileMode)0b111_101_101 } };
        var mac = new MacPlatform(fake.Host);
        Assert.False(mac.IsPrivate("/tmp/run"));
        mac.MakePrivate("/tmp/run");
        Assert.Equal(UnixPlatform.OwnerOnly, fake.Modes["/tmp/run"]);
        Assert.True(mac.IsPrivate("/tmp/run"));

        var refusing = new FakeHost { Folders = { "/tmp/shared" }, Modes = { ["/tmp/shared"] = (UnixFileMode)0b111_111_111 }, IgnoreModeWrites = true };
        Assert.Throws<IOException>(() => new MacPlatform(refusing.Host).MakePrivate("/tmp/shared"));
        Assert.Throws<IOException>(() => new MacPlatform(new FakeHost().Host).MakePrivate("/tmp/missing"));
    }

    [Fact]
    public void MacKeepsIdentityChecksExactWhileTheVolumeIgnoresCase()
    {
        var mac = new MacPlatform(new FakeHost().Host);
        Assert.Equal(StringComparison.Ordinal, mac.PathComparison);
        Assert.False(mac.PathComparer.Equals("/Users/Ada/Repo", "/users/ada/repo"));
        Assert.Equal(StringComparison.OrdinalIgnoreCase, mac.VolumePathComparison);
        Assert.True(mac.VolumePathComparer.Equals("/Users/Ada/Repo", "/users/ada/repo"));
        Assert.Equal("/Users/Ada/Repo", mac.PathIdentity("/Users/Ada/Repo"));
        Assert.False(mac.IsReservedName("CON"));
        Assert.False(mac.TrimsTrailingDotsAndSpaces);
        Assert.True(mac.CanCreateSymbolicLinks);
        Assert.Equal(Home + "/Library/Application Support", mac.AppDataFolder);
    }

    [Fact]
    public void LinuxSearchesItsOwnFoldersAndNeverAsksAShell()
    {
        var fake = new FakeHost { Profile = "/home/ada", Path = "/usr/bin", Files = { "/home/ada/.local/bin/claude", "/usr/bin/git" }, Folders = { "/home/ada/.local/bin" } };
        var linux = new LinuxPlatform(fake.Host);
        Assert.Equal(["/home/ada/.local/bin", "/home/ada/.npm-global/bin", "/home/ada/.dotnet/tools", "/usr/local/bin"], linux.ToolFolders);
        Assert.Equal("/home/ada/.local/bin/claude", linux.FindTool("claude"));
        Assert.Equal("/usr/bin/git", linux.FindTool("git"));
        linux.PrepareEnvironment();
        Assert.Equal("/usr/bin:/home/ada/.local/bin", fake.Written["PATH"]);
        Assert.Empty(fake.Runs);
        Assert.Equal(StringComparison.Ordinal, linux.VolumePathComparison);
        Assert.Equal(["/opt/app/"], linux.ApplicationFolders("/opt/app/"));
    }

    [Theory]
    [InlineData(Architecture.X64, "linux-x64")]
    [InlineData(Architecture.Arm64, "linux-arm64")]
    public void TheLinuxRuntimeKeyNamesAPinnedRelateRelease(Architecture architecture, string key)
    {
        Assert.Equal(key, new LinuxPlatform(new FakeHost { Architecture = architecture }.Host).RuntimeKey);
        Assert.True(PinnedRelease(key));
    }

    [Fact]
    public void PathRulesAreStringRulesForEachSystem()
    {
        Assert.Equal("/usr/local/bin/claude", PathRules.Unix.Combine("/usr/local/bin", "claude"));
        Assert.Equal("/claude", PathRules.Unix.Combine("/", "claude"));
        Assert.Equal("/", PathRules.Unix.TrimEnd("/"));
        Assert.Equal("/a/b", PathRules.Unix.TrimEnd("/a/b//"));
        Assert.Equal("Contents", PathRules.Unix.Name("/A.app/Contents/"));
        Assert.Equal("/A.app", PathRules.Unix.Parent("/A.app/Contents"));
        Assert.Equal("/", PathRules.Unix.Parent("/A.app"));
        Assert.Null(PathRules.Unix.Parent("/"));
        Assert.Null(ToolSearch.LoginShellPath("no marker"));
        Assert.Null(ToolSearch.LoginShellPath(ToolSearch.PathMarker + "\n"));
        Assert.Equal("/a:/b", ToolSearch.LoginShellPath("noise" + ToolSearch.PathMarker + "/x\n" + ToolSearch.PathMarker + "/a:/b\r\nmore"));
    }

    [Fact]
    public void WindowsFindsOnlyNativeExecutablesOnItsPath()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "WindowsPlatform's rules use System.IO.Path, which reads them only on Windows.");
        var fake = new FakeHost
        {
            Path = "\"C:\\Tools\\A\";relative;C:\\Tools\\B\\;C:\\tools\\b",
            Profile = "C:\\Users\\ada",
            Variables = { ["ProgramFiles"] = "C:\\Program Files" },
            Files = { "C:\\Tools\\A\\git.cmd", "C:\\Tools\\B\\git.exe", "C:\\Users\\ada\\.local\\bin\\claude.exe" }
        };
        var windows = new WindowsPlatform(fake.Host);
        Assert.Equal("dotnet.exe", windows.ExecutableName("dotnet"));
        Assert.Equal("relate-windows-amd64.exe", windows.ExecutableName("relate-windows-amd64.exe"));
        Assert.Equal("C:\\Tools\\B\\git.exe", windows.FindTool("git"));
        Assert.Equal("C:\\Users\\ada\\.local\\bin\\claude.exe", windows.FindTool("claude"));
        Assert.Equal(["C:\\Tools\\A", "C:\\Tools\\B", "C:\\Users\\ada\\.local\\bin", "C:\\Users\\ada\\.dotnet\\tools", "C:\\Program Files\\dotnet"], windows.SearchFolders());
        Assert.Null(windows.FindTool("node"));
        Assert.True(windows.IsReservedName("CON"));
        Assert.True(windows.IsReservedName("com1.txt"));
        Assert.True(windows.IsReservedName("LPT¹"));
        Assert.False(windows.IsReservedName("console"));
        Assert.Equal("C:\\USERS\\ADA", windows.PathIdentity("C:\\Users\\ada"));
        Assert.True(windows.PathComparer.Equals("C:\\Repo", "c:\\repo"));
        Assert.Equal("NUL", windows.NullDevice);
        Assert.Equal("win-x64", new WindowsPlatform(new FakeHost { Architecture = Architecture.X64 }.Host).RuntimeKey);
        Assert.True(PinnedRelease("win-x64"));
        windows.PrepareEnvironment();
        Assert.Empty(fake.Written);
    }

    [Fact]
    public void WindowsPrivateFoldersHaveOnlyTheCurrentUser()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Access lists are Windows'; MacPlatform's mode 700 is tested on the macOS runner.");
        var root = Path.Combine(Path.GetTempPath(), "constellate-platform-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var windows = Platform.Current;
            var created = Path.Combine(root, "private");
            windows.CreatePrivateDirectory(created);
            Assert.True(windows.IsPrivate(created));
            var ordinary = Path.Combine(root, "ordinary");
            Directory.CreateDirectory(ordinary);
            Assert.False(windows.IsPrivate(ordinary));
            windows.MakePrivate(ordinary);
            Assert.True(windows.IsPrivate(ordinary));
            var file = Path.Combine(created, "note.txt");
            File.WriteAllText(file, "private");
            Assert.True(windows.IsPrivate(file));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Fact]
    public void WindowsOwnerIsTheUserOrExactlyAnElevatedTokensAdministratorsDefaultOwner()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Security identifiers and token owners are Windows'.");
        var user = new System.Security.Principal.SecurityIdentifier("S-1-5-21-1000-2000-3000-1001");
        var otherUser = new System.Security.Principal.SecurityIdentifier("S-1-5-21-1000-2000-3000-1002");
        var administrators = new System.Security.Principal.SecurityIdentifier("S-1-5-32-544");
        var system = new System.Security.Principal.SecurityIdentifier("S-1-5-18");
        var users = new System.Security.Principal.SecurityIdentifier("S-1-5-32-545");

        // An ordinary token: a new file's owner is the user, and only the user is accepted.
        var ordinary = new WindowsOwnership.Token(user, user, Elevated: false);
        Assert.True(WindowsOwnership.Accepts(user, ordinary));
        foreach (var other in new[] { administrators, system, users, otherUser }) Assert.False(WindowsOwnership.Accepts(other, ordinary));
        // Not elevated, so BUILTIN\Administrators is refused even if it were named the default owner.
        Assert.False(WindowsOwnership.Accepts(administrators, ordinary with { DefaultOwner = administrators }));

        // An elevated token (GitHub's Windows runner): a new file's owner is BUILTIN\Administrators, its default owner.
        var elevated = new WindowsOwnership.Token(user, administrators, Elevated: true);
        Assert.True(WindowsOwnership.Accepts(user, elevated));
        Assert.True(WindowsOwnership.Accepts(administrators, elevated));
        foreach (var other in new[] { system, users, otherUser }) Assert.False(WindowsOwnership.Accepts(other, elevated));
        // Elevated with the user as default owner (the "object creator" policy): only the user.
        Assert.False(WindowsOwnership.Accepts(administrators, elevated with { DefaultOwner = user }));
        // Elevated with any default owner other than BUILTIN\Administrators: that owner is still refused.
        Assert.False(WindowsOwnership.Accepts(users, elevated with { DefaultOwner = users }));
        Assert.False(WindowsOwnership.Accepts(administrators, elevated with { DefaultOwner = null }));

        // This process's own token, whichever it is: what it writes in a private folder is accepted, and the facts agree.
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var current = WindowsOwnership.Of(identity);
        Assert.Equal(identity.User, current.User);
        if (!current.Elevated) Assert.False(WindowsOwnership.Accepts(administrators, current));
    }

    [Fact]
    public void UnixPrivateFoldersAreMode700()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Mode bits are Unix's; Windows' access lists are tested above.");
        var root = Path.Combine(Path.GetTempPath(), "constellate-platform-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var unix = Platform.Current;
            var created = Path.Combine(root, "private");
            unix.CreatePrivateDirectory(created);
            Assert.Equal(UnixPlatform.OwnerOnly, File.GetUnixFileMode(created));
            Assert.True(unix.IsPrivate(created));
            var shared = Path.Combine(root, "shared");
            Directory.CreateDirectory(shared);
            File.SetUnixFileMode(shared, (UnixFileMode)0b111_101_101);
            Assert.False(unix.IsPrivate(shared));
            unix.MakePrivate(shared);
            Assert.Equal(UnixPlatform.OwnerOnly, File.GetUnixFileMode(shared));
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            unix.RestrictNewFile(options);
            using (new FileStream(Path.Combine(created, "note"), options)) { }
            Assert.Equal(UnixPlatform.OwnerReadWrite, File.GetUnixFileMode(Path.Combine(created, "note")));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Fact]
    public void OnAMacTheLoginShellAnswersAndTheRunnersToolsAreFound()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "The real login shell and Homebrew folders exist only on a Mac (the macOS workflow).");
        var mac = Assert.IsType<MacPlatform>(Platform.Current);
        Assert.StartsWith("osx-", mac.RuntimeKey, StringComparison.Ordinal);
        Assert.True(PinnedRelease(mac.RuntimeKey));
        var (shell, path) = mac.LoginShell;
        Assert.True(path is not null, $"The login shell {shell} gave no PATH within {MacPlatform.LoginShellTimeout.TotalSeconds:0} s.");
        Assert.NotNull(mac.FindTool("git"));
        Assert.EndsWith("/Library/Application Support", mac.AppDataFolder, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRealPlatformCreatesFreshFoldersWithoutReplacing()
    {
        var root = Path.Combine(Path.GetTempPath(), "constellate-platform-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var platform = Platform.Current;
            var stage = Path.Combine(root, "stage");
            platform.CreateFreshDirectory(stage);
            Assert.True(Directory.Exists(stage));
            Assert.Throws<IOException>(() => platform.CreateFreshDirectory(stage));
            var destination = Path.Combine(root, "published");
            Directory.CreateDirectory(destination);
            Assert.Throws<IOException>(() => platform.MoveDirectoryWithoutReplacing(stage, destination));
            Directory.Delete(destination);
            platform.MoveDirectoryWithoutReplacing(stage, destination);
            Assert.True(Directory.Exists(destination));
            Assert.False(Directory.Exists(stage));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Fact]
    public void StoppingAProcessTreeStopsTheRootAndItsChildren()
    {
        var start = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("cmd.exe") { ArgumentList = { "/c", "ping -n 60 127.0.0.1 >NUL" } }
            : new ProcessStartInfo("/bin/sh") { ArgumentList = { "-c", "sleep 60 & wait" } };
        start.UseShellExecute = false; start.CreateNoWindow = true;
        using var tree = Platform.Current.Start(start);
        Assert.False(tree.Root.WaitForExit(300));
        tree.StopAll();
        Assert.True(tree.Root.WaitForExit(10_000));
    }

    private static bool PinnedRelease(string key)
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(PlatformArchitectureTests.RepositoryRoot(), "tools", "relate", "releases.json")));
        return manifest.RootElement.GetProperty("platforms").TryGetProperty(key, out _);
    }

    /// <summary>A machine described in strings: its environment, its files and folders, its modes and its login shell.</summary>
    private sealed class FakeHost
    {
        internal string? Path { get; init; } = "/usr/bin:/bin:/usr/sbin:/sbin";
        internal string? Shell { get; init; } = "/bin/zsh";
        internal string? ShellOutput { get; init; }
        internal string Profile { get; init; } = Home;
        internal Architecture Architecture { get; init; } = Architecture.Arm64;
        internal bool IgnoreModeWrites { get; init; }
        internal HashSet<string> Files { get; } = new(StringComparer.Ordinal) { "/bin/zsh" };
        internal HashSet<string> Folders { get; } = new(StringComparer.Ordinal);
        internal Dictionary<string, string?> Variables { get; } = new(StringComparer.Ordinal);
        internal Dictionary<string, UnixFileMode> Modes { get; } = new(StringComparer.Ordinal);
        internal Dictionary<string, string?> Written { get; } = new(StringComparer.Ordinal);
        internal int Writes { get; private set; }
        internal List<(string Program, IReadOnlyList<string> Arguments, TimeSpan Timeout)> Runs { get; } = [];

        internal PlatformHost Host => new()
        {
            ReadVariable = name => name switch { "PATH" => Path, "SHELL" => Shell, _ => Variables.GetValueOrDefault(name) },
            WriteVariable = (name, value) => { Written[name] = value; Writes++; },
            FileExists = Files.Contains,
            DirectoryExists = Folders.Contains,
            ProfileFolder = Profile,
            AppDataFolder = Profile + "/Library/Application Support",
            Architecture = Architecture,
            RunForOutput = (program, arguments, timeout) => { Runs.Add((program, arguments, timeout)); return ShellOutput; },
            ReadUnixMode = path => Modes[path],
            WriteUnixMode = (path, mode) => { if (!IgnoreModeWrites) Modes[path] = mode; }
        };
    }
}
