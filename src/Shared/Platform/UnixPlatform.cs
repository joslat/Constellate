using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Constellate.Shared;

/// <summary>What macOS and Linux share: plain executable names, '/' paths, mode 700, the null device, walked process trees.
/// Paths are built with <see cref="PathRules.Unix"/>, not System.IO.Path, so these rules are tested on Windows too.</summary>
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
internal abstract class UnixPlatform(PlatformHost host) : IPlatform
{
    internal const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    internal const UnixFileMode OwnerReadWrite = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode GroupOrOther = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute |
        UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;
    private static readonly PathRules Rules = PathRules.Unix;
    private readonly Lock environment = new();
    private string? environmentNote;

    protected PlatformHost Host => host;
    protected abstract string RuntimePrefix { get; }
    public abstract SystemKind Kind { get; }
    public abstract string DisplayName { get; }
    public string RuntimeKey => RuntimePrefix + "-" + host.Architecture.ToString().ToLowerInvariant();
    public string ExecutableName(string tool) => tool;
    public abstract IReadOnlyList<string> ToolFolders { get; }

    /// <summary>PATH entries this system adds after the process's own PATH; on macOS, the login shell's.</summary>
    protected virtual IEnumerable<string> AdditionalPath() => [];

    public IReadOnlyList<string> SearchFolders() =>
        ToolSearch.Folders(Rules, PathComparer, ToolSearch.SplitPath(host.ReadVariable("PATH"), Rules), AdditionalPath(), ToolFolders);

    public string? FindTool(string tool) => ToolSearch.Find(ExecutableName(tool), SearchFolders(), Rules, host.FileExists);

    public string AppDataFolder => host.AppDataFolder;
    public string ProfileFolder => host.ProfileFolder;
    public abstract string LogFolder { get; }
    public virtual IReadOnlyList<string> ApplicationFolders(string baseDirectory) => [baseDirectory];
    public string NullDevice => "/dev/null";
    public StringComparison PathComparison => StringComparison.Ordinal;
    public StringComparer PathComparer => StringComparer.Ordinal;
    public abstract StringComparison VolumePathComparison { get; }
    public StringComparer VolumePathComparer => StringComparer.FromComparison(VolumePathComparison);
    public string PathIdentity(string fullPath) => fullPath;
    public bool IsReservedName(string name) => false;
    public bool TrimsTrailingDotsAndSpaces => false;
    public bool CanCreateSymbolicLinks => true;

    /// <summary>Folders under the profile, joined with '/'; none when the profile is not known.</summary>
    protected IEnumerable<string> UnderProfile(params string[][] relative) =>
        host.ProfileFolder.Length == 0 ? [] : relative.Select(names => Rules.Combine(host.ProfileFolder, names));

    // CreateDirectory's Unix mode applies only to new folders; a caller-owned folder's mode is never reset.
    public void CreateOwnerDirectory(string path) => Directory.CreateDirectory(path, OwnerOnly);
    public void CreatePrivateDirectory(string path) => Directory.CreateDirectory(path, OwnerOnly);

    public void MakePrivate(string directory)
    {
        if (!host.DirectoryExists(directory)) throw new IOException("A real folder is required.");
        WriteMode(directory, OwnerOnly);
        if (!IsPrivate(directory)) throw new IOException("The folder could not be made private to the current user.");
    }

    public bool IsPrivate(string path) => (ReadMode(path) & GroupOrOther) == 0;

    public void CreateFreshDirectory(string path)
    {
        if (MakeDirectory(path, (uint)OwnerOnly) != 0) throw Failure("Could not reserve a fresh workspace staging directory.");
    }

    public void MoveDirectoryWithoutReplacing(string source, string destination)
    {
        if (RenameExclusive(source, destination) != 0) throw Failure("Could not publish the checkout at its new location.");
    }

    public void RestrictNewFile(FileStreamOptions options) => options.UnixCreateMode = OwnerReadWrite;
    public bool IsSharingViolation(IOException error) => false;

    // .NET's Process.Start offers no process group; Kill(entireProcessTree) walks the children instead.
    public IProcessTree Start(ProcessStartInfo start) =>
        new WalkedTree(Process.Start(start) ?? throw new InvalidOperationException("The process did not start."));

    public void PrepareEnvironment()
    {
        lock (environment)
        {
            if (environmentNote is not null) return;
            var inherited = ToolSearch.Folders(Rules, PathComparer, ToolSearch.SplitPath(host.ReadVariable("PATH"), Rules));
            var added = AdditionalPath().ToArray();
            var known = ToolFolders.Where(host.DirectoryExists).ToArray();
            var merged = ToolSearch.Folders(Rules, PathComparer, inherited, added, known);
            if (merged.Count > inherited.Count) host.WriteVariable("PATH", string.Join(Rules.ListSeparator, merged));
            environmentNote = DescribeEnvironment(inherited.Count, added.Length, known.Length, merged.Count - inherited.Count);
        }
    }

    public string EnvironmentNote
    {
        get { lock (environment) return environmentNote ?? "PATH as inherited; not merged yet."; }
    }

    protected virtual string DescribeEnvironment(int inherited, int fromShell, int knownFolders, int added) =>
        $"PATH: {inherited} inherited folders and {knownFolders} known tool folders that exist; {added} folders added.";

    protected UnixFileMode ReadMode(string path) => host.ReadUnixMode is { } read ? read(path) : File.GetUnixFileMode(path);

    protected void WriteMode(string path, UnixFileMode mode)
    {
        if (host.WriteUnixMode is { } write) write(path, mode);
        else File.SetUnixFileMode(path, mode);
    }

    /// <summary>Runs a program for its standard output, through the host's seam, or as a stoppable tree with a deadline.</summary>
    protected string? RunForOutput(string program, IReadOnlyList<string> arguments, TimeSpan timeout)
    {
        if (host.RunForOutput is { } run) return run(program, arguments, timeout);
        var start = new ProcessStartInfo(program)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        try
        {
            using var tree = Start(start);
            // An interactive shell reads nothing: its standard input ends at once.
            tree.Root.StandardInput.Close();
            var output = tree.Root.StandardOutput.ReadToEndAsync();
            _ = tree.Root.StandardError.ReadToEndAsync();
            if (!tree.Root.WaitForExit(timeout)) { tree.StopAll(); return null; }
            return output.Wait(timeout) ? output.Result : null;
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or IOException or AggregateException) { return null; }
    }

    protected abstract int MakeDirectory(string path, uint mode);
    protected abstract int RenameExclusive(string source, string destination);

    private static IOException Failure(string message) => new(message, new Win32Exception(Marshal.GetLastPInvokeError()));

    private sealed class WalkedTree(Process root) : IProcessTree
    {
        public Process Root { get; } = root;

        public void StopAll()
        {
            try { if (!Root.HasExited) Root.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { /* It exited between the check and the call. */ }
        }

        public void Dispose() => Root.Dispose();
    }
}

/// <summary>macOS: Homebrew's folders, the login shell's PATH for a Finder launch, Application Support, the bundle's Resources.</summary>
[SupportedOSPlatform("macos")]
internal sealed class MacPlatform : UnixPlatform
{
    internal static readonly TimeSpan LoginShellTimeout = TimeSpan.FromSeconds(3);
    private readonly Lazy<(string Shell, string? Path)> loginShell;

    public MacPlatform(PlatformHost host) : base(host) => loginShell = new(AskLoginShell);

    public override SystemKind Kind => SystemKind.MacOS;
    public override string DisplayName => "macOS";
    protected override string RuntimePrefix => "osx";

    // A volume is case-insensitive by default but may be case-sensitive: identity checks stay exact (PathComparison).
    public override StringComparison VolumePathComparison => StringComparison.OrdinalIgnoreCase;

    /// <summary>~/Library/Logs/Constellate, where Console.app shows a user's app logs.</summary>
    public override string LogFolder => PathRules.Unix.Combine(Host.ProfileFolder, "Library", "Logs", "Constellate");

    /// <summary>Homebrew on Apple silicon, then on Intel; the per-user folders of the native Claude Code installer, npm's
    /// user prefix and .NET tools; then the .NET installer's own folder.</summary>
    public override IReadOnlyList<string> ToolFolders => ToolSearch.Folders(PathRules.Unix, PathComparer,
        ["/opt/homebrew/bin", "/usr/local/bin"],
        UnderProfile([".local", "bin"], [".npm-global", "bin"], [".dotnet", "tools"]),
        ["/usr/local/share/dotnet"]);

    /// <summary>A Mac app opened from Finder or the Dock gets launchd's PATH (/usr/bin:/bin:/usr/sbin:/sbin), not the
    /// shell's. The login shell is asked once, with a short deadline, for the PATH the person sees in Terminal.</summary>
    protected override IEnumerable<string> AdditionalPath() => FromTerminal ? [] : ToolSearch.SplitPath(loginShell.Value.Path, PathRules.Unix);

    /// <summary>Started from a terminal (TERM is set): its PATH is already the shell's, so the login shell is not asked,
    /// which saves up to the deadline at every start and keeps an interactive shell off the terminal.</summary>
    private bool FromTerminal => !string.IsNullOrEmpty(Host.ReadVariable("TERM"));

    /// <summary>The login shell that was asked, and the PATH it answered with (null when it gave none in time).</summary>
    internal (string Shell, string? Path) LoginShell => loginShell.Value;

    /// <summary>Inside Constellate.app the executable runs from Contents/MacOS; files shipped with it sit in Contents/Resources.</summary>
    public override IReadOnlyList<string> ApplicationFolders(string baseDirectory)
    {
        var rules = PathRules.Unix;
        var contents = rules.Parent(baseDirectory);
        return rules.Name(baseDirectory) == "MacOS" && contents is not null && rules.Name(contents) == "Contents" &&
            rules.Parent(contents) is { } bundle && rules.Name(bundle).EndsWith(".app", StringComparison.OrdinalIgnoreCase)
            ? [baseDirectory, rules.Combine(contents, "Resources")] : [baseDirectory];
    }

    protected override string DescribeEnvironment(int inherited, int fromShell, int knownFolders, int added)
    {
        if (FromTerminal) return $"PATH: {inherited} inherited folders from the terminal that started the app (the login shell was not asked), {knownFolders} known tool folders that exist; {added} folders added.";
        var (shell, path) = loginShell.Value;
        var answer = path is null ? $"the login shell ({shell}) gave no PATH within {LoginShellTimeout.TotalSeconds:0} s"
            : $"{fromShell} folders from the login shell ({shell})";
        return $"PATH: {inherited} inherited folders, {answer}, {knownFolders} known tool folders that exist; {added} folders added.";
    }

    private (string Shell, string? Path) AskLoginShell()
    {
        var shell = Host.ReadVariable("SHELL");
        if (string.IsNullOrWhiteSpace(shell) || !PathRules.Unix.IsAbsolute(shell) || !Host.FileExists(shell)) shell = "/bin/zsh";
        // -i and -l, so both .zprofile (Homebrew) and .zshrc (nvm and the like) are read. The marker skips anything they print.
        var output = RunForOutput(shell, ["-ilc", "printf '" + ToolSearch.PathMarker + "%s\\n' \"$PATH\""], LoginShellTimeout);
        return (shell, ToolSearch.LoginShellPath(output));
    }

    protected override int MakeDirectory(string path, uint mode) => MacMkdir(path, (ushort)mode);
    protected override int RenameExclusive(string source, string destination) => RenameExclusiveNp(source, destination, Exclusive);

    private const uint Exclusive = 4; // RENAME_EXCL

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "mkdir", SetLastError = true)]
    private static extern int MacMkdir([MarshalAs(UnmanagedType.LPUTF8Str)] string path, ushort mode);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "renamex_np", SetLastError = true)]
    private static extern int RenameExclusiveNp([MarshalAs(UnmanagedType.LPUTF8Str)] string oldPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string newPath, uint flags);
}

/// <summary>Linux: the per-user tool folders and XDG data; no login shell is asked.</summary>
[SupportedOSPlatform("linux")]
internal sealed class LinuxPlatform(PlatformHost host) : UnixPlatform(host)
{
    public override SystemKind Kind => SystemKind.Linux;
    public override string DisplayName => "Linux";
    protected override string RuntimePrefix => "linux";
    public override StringComparison VolumePathComparison => StringComparison.Ordinal;

    /// <summary>$XDG_STATE_HOME/constellate/logs when that names an absolute folder, else ~/.local/state/constellate/logs (the XDG
    /// base directory specification's place for logs).</summary>
    public override string LogFolder =>
        Host.ReadVariable("XDG_STATE_HOME") is { Length: > 0 } state && PathRules.Unix.IsAbsolute(state)
            ? PathRules.Unix.Combine(PathRules.Unix.TrimEnd(state), "constellate", "logs")
            : PathRules.Unix.Combine(Host.ProfileFolder, ".local", "state", "constellate", "logs");

    public override IReadOnlyList<string> ToolFolders => ToolSearch.Folders(PathRules.Unix, PathComparer,
        UnderProfile([".local", "bin"], [".npm-global", "bin"], [".dotnet", "tools"]),
        ["/usr/local/bin"]);

    protected override int MakeDirectory(string path, uint mode) => LinuxMkdir(path, mode);
    protected override int RenameExclusive(string source, string destination) =>
        RenameAt2(AtCurrentDirectory, source, AtCurrentDirectory, destination, NoReplace);

    private const int AtCurrentDirectory = -100; // AT_FDCWD. Both paths are absolute.
    private const uint NoReplace = 1; // RENAME_NOREPLACE

    [DllImport("libc", EntryPoint = "mkdir", SetLastError = true)]
    private static extern int LinuxMkdir([MarshalAs(UnmanagedType.LPUTF8Str)] string path, uint mode);

    [DllImport("libc", EntryPoint = "renameat2", SetLastError = true)]
    private static extern int RenameAt2(int oldDirectory, [MarshalAs(UnmanagedType.LPUTF8Str)] string oldPath,
        int newDirectory, [MarshalAs(UnmanagedType.LPUTF8Str)] string newPath, uint flags);
}
