using System.Diagnostics;

namespace Constellate.Shared;

/// <summary>The systems Constellate runs on. Identified once, in <see cref="Platform"/>, and nowhere else.</summary>
internal enum SystemKind { Windows, MacOS, Linux }

/// <summary>
/// Everything that differs by system, behind one interface (docs/cross-platform/platform-layer.md). A caller asks
/// <see cref="Platform.Current"/> for what it needs and never tests the system itself.
/// </summary>
internal interface IPlatform
{
    SystemKind Kind { get; }

    /// <summary>"Windows", "macOS" or "Linux", as the screen says it.</summary>
    string DisplayName { get; }

    /// <summary>The runtime key of this system and processor, as tools/relate/releases.json names it: "win-x64", "osx-arm64".</summary>
    string RuntimeKey { get; }

    /// <summary>The file name of a native executable: "dotnet.exe" on Windows, "dotnet" elsewhere.</summary>
    string ExecutableName(string tool);

    /// <summary>The system's known tool folders, searched after PATH, in order.</summary>
    IReadOnlyList<string> ToolFolders { get; }

    /// <summary>Every folder <see cref="FindTool"/> looks in, in order: PATH (and on macOS the login shell's PATH), then <see cref="ToolFolders"/>.</summary>
    IReadOnlyList<string> SearchFolders();

    /// <summary>The absolute path of a native executable, or null. Never throws; never resolves from the current folder.</summary>
    string? FindTool(string tool);

    /// <summary>Per-user application data: %LOCALAPPDATA%, ~/Library/Application Support, ~/.local/share.</summary>
    string AppDataFolder { get; }

    /// <summary>The user's profile folder: %USERPROFILE% or $HOME.</summary>
    string ProfileFolder { get; }

    /// <summary>Where the run log is kept (docs/cross-platform/diagnostics.md): %LOCALAPPDATA%\Constellate\logs on Windows,
    /// ~/Library/Logs/Constellate on macOS (the folder Console.app reads), $XDG_STATE_HOME/constellate/logs or
    /// ~/.local/state/constellate/logs on Linux.</summary>
    string LogFolder { get; }

    /// <summary>Where files shipped beside the app are looked for: the app's folder and, in a macOS bundle, Contents/Resources.</summary>
    IReadOnlyList<string> ApplicationFolders(string baseDirectory);

    /// <summary>The null device a child is pointed at, for example for GIT_CONFIG_GLOBAL: NUL or /dev/null.</summary>
    string NullDevice { get; }

    /// <summary>How two absolute paths are judged to name the same file in a check: case-insensitive on Windows;
    /// exact on macOS and Linux, because a Mac volume may be case-sensitive and a check that must hold fails closed.</summary>
    StringComparison PathComparison { get; }

    /// <summary>The comparer for <see cref="PathComparison"/>.</summary>
    StringComparer PathComparer { get; }

    /// <summary>How the system's default volume compares names: case-insensitive on Windows and macOS, exact on Linux.
    /// For lists the person sees and for conservative "is it inside" tests, never for an identity that admits access.</summary>
    StringComparison VolumePathComparison { get; }

    /// <summary>The comparer for <see cref="VolumePathComparison"/>.</summary>
    StringComparer VolumePathComparer { get; }

    /// <summary>The form of a full path that is hashed as its identity: upper case on Windows, as given elsewhere.</summary>
    string PathIdentity(string fullPath);

    /// <summary>True for a name the system reserves for a device (CON, NUL, COM1 on Windows); never elsewhere.</summary>
    bool IsReservedName(string name);

    /// <summary>True where the file system drops a trailing dot or space from a name (Windows), so such a name is refused.</summary>
    bool TrimsTrailingDotsAndSpaces { get; }

    /// <summary>Whether this process can create a symbolic link: on Windows only with the privilege or Developer Mode.</summary>
    bool CanCreateSymbolicLinks { get; }

    /// <summary>Creates a folder and its missing parents. A new folder is its owner's only on Unix (mode 700); on Windows it
    /// keeps its parent's access list, which under the profile is the user's.</summary>
    void CreateOwnerDirectory(string path);

    /// <summary>Creates a folder that only the current user can open: a protected access list owned by the user on
    /// Windows, mode 700 on Unix. Callers that need the folder to be fresh check that first.</summary>
    void CreatePrivateDirectory(string path);

    /// <summary>Makes an existing folder private to the current user and verifies it.</summary>
    void MakePrivate(string directory);

    /// <summary>True when only the current user can open the folder or file: owner and allow rules on Windows,
    /// no group or other bits on Unix.</summary>
    bool IsPrivate(string path);

    /// <summary>Reserves a new owner-only folder; fails if anything already has the name (no race with a competitor).</summary>
    void CreateFreshDirectory(string path);

    /// <summary>Moves a folder to a name that must not exist; never replaces a competing entry.</summary>
    void MoveDirectoryWithoutReplacing(string source, string destination);

    /// <summary>Makes a file created with these options readable and writable by its owner only (Unix mode 600). On
    /// Windows the new file takes its private parent's access list, so nothing is set.</summary>
    void RestrictNewFile(FileStreamOptions options);

    /// <summary>True when the error says another handle holds the file (a Windows sharing violation).</summary>
    bool IsSharingViolation(IOException error);

    /// <summary>Starts a process whose whole tree can be stopped: a job object on Windows; on Unix the tree is walked.</summary>
    IProcessTree Start(ProcessStartInfo start);

    /// <summary>Merges the system's tool folders (and on macOS the login shell's PATH) into this process's PATH, once, so
    /// that children started by name find their tools when the app was opened from Finder or the Dock.</summary>
    void PrepareEnvironment();

    /// <summary>Where this process's PATH came from, for the diagnostics.</summary>
    string EnvironmentNote { get; }
}

/// <summary>A started process and everything it starts.</summary>
internal interface IProcessTree : IDisposable
{
    Process Root { get; }

    /// <summary>Stops the root and every process it started.</summary>
    void StopAll();
}

/// <summary>A tool that was not found, with every folder that was searched, so the screen can say both.</summary>
internal sealed class ToolNotFoundException(string tool, IReadOnlyList<string> folders)
    : FileNotFoundException(ToolSearch.NotFoundMessage(tool, folders))
{
    public string Tool { get; } = tool;
    public IReadOnlyList<string> Folders { get; } = folders;
}
