using System.Runtime.InteropServices;

namespace Constellate.Shared;

/// <summary>The one place where the system is identified (docs/cross-platform/rules.md, rule 1).</summary>
internal static class Platform
{
    private static readonly Lazy<IPlatform> Detected = new(() => Detect(new PlatformHost()));
    private static readonly AsyncLocal<IPlatform?> Replaced = new();

    /// <summary>The implementation for the system this process runs on.</summary>
    internal static IPlatform Current => Replaced.Value ?? Detected.Value;

    /// <summary>Windows, then macOS, then Linux; any other system stops with a sentence that names it.</summary>
    internal static IPlatform Detect(PlatformHost host) =>
        OperatingSystem.IsWindows() ? new WindowsPlatform(host) :
        OperatingSystem.IsMacOS() ? new MacPlatform(host) :
        OperatingSystem.IsLinux() ? new LinuxPlatform(host) :
        throw new PlatformNotSupportedException(
            "Constellate runs on Windows, macOS and Linux; this system is " + RuntimeInformation.OSDescription + ".");

    /// <summary>Tests only: a fake platform for callers, for the current asynchronous flow, restored on dispose.</summary>
    internal static IDisposable UseForTests(IPlatform platform)
    {
        var previous = Replaced.Value;
        Replaced.Value = platform;
        return new Restore(() => Replaced.Value = previous);
    }

    private sealed class Restore(Action restore) : IDisposable
    {
        private int disposed;
        public void Dispose() { if (Interlocked.Exchange(ref disposed, 1) == 0) restore(); }
    }
}

/// <summary>
/// The seams between a platform's rules and the machine: the environment, the file system and child processes.
/// The real values are the defaults; tests replace them, so the macOS and Linux rules are tested on Windows.
/// </summary>
internal sealed class PlatformHost
{
    internal Func<string, string?> ReadVariable { get; init; } = Environment.GetEnvironmentVariable;
    internal Action<string, string?> WriteVariable { get; init; } = Environment.SetEnvironmentVariable;
    internal Func<string, bool> FileExists { get; init; } = File.Exists;
    internal Func<string, bool> DirectoryExists { get; init; } = Directory.Exists;
    internal string ProfileFolder { get; init; } = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    internal string AppDataFolder { get; init; } = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    /// <summary>The architecture of this process, not of the machine: an Intel build running under Rosetta on Apple silicon
    /// must pick the Intel Relate binary its bundle ships, and .NET reports the machine as Arm64 there.</summary>
    internal Architecture Architecture { get; init; } = RuntimeInformation.ProcessArchitecture;

    /// <summary>Runs a program and returns its standard output, or null when it failed or did not finish in time.
    /// Null here means the platform's own runner, which starts the program as a stoppable tree.</summary>
    internal Func<string, IReadOnlyList<string>, TimeSpan, string?>? RunForOutput { get; init; }

    /// <summary>Unix only: reads and writes a path's permission bits. Null means the real file system.</summary>
    internal Func<string, UnixFileMode>? ReadUnixMode { get; init; }
    internal Action<string, UnixFileMode>? WriteUnixMode { get; init; }
}

/// <summary>How one system writes paths, as plain string rules, so that the macOS and Linux rules can be tested on Windows
/// (where System.IO.Path would read "/usr/bin" as drive-relative and join with a backslash).</summary>
internal sealed class PathRules(char separator, char listSeparator, Func<string, bool> isAbsolute)
{
    internal static readonly PathRules Windows = new('\\', ';', Path.IsPathFullyQualified);
    internal static readonly PathRules Unix = new('/', ':', path => path.StartsWith('/'));

    internal char Separator => separator;
    internal char ListSeparator => listSeparator;
    internal bool IsAbsolute(string path) => isAbsolute(path);

    internal string Combine(string folder, params string[] names)
    {
        var result = folder;
        foreach (var name in names)
            result = result.EndsWith(separator) || result.EndsWith('/') ? result + name : result + separator + name;
        return result;
    }

    /// <summary>The folder without trailing separators, except a root such as "/" or a drive's root.</summary>
    internal string TrimEnd(string folder)
    {
        var trimmed = folder.TrimEnd(separator, '/');
        return trimmed.Length == 0 || trimmed.EndsWith(':') ? folder : trimmed;
    }

    /// <summary>The last name of a path, or "" for a root.</summary>
    internal string Name(string path)
    {
        var trimmed = TrimEnd(path);
        var at = trimmed.LastIndexOfAny([separator, '/']);
        return at < 0 ? trimmed : trimmed[(at + 1)..];
    }

    /// <summary>The folder that holds a path, or null for a root or a bare name.</summary>
    internal string? Parent(string path)
    {
        var trimmed = TrimEnd(path);
        var at = trimmed.LastIndexOfAny([separator, '/']);
        return at < 0 || at == trimmed.Length - 1 ? null : at == 0 ? trimmed[..1] : trimmed[..at];
    }
}

/// <summary>The rules for looking a tool up, shared by every system. Pure functions over strings.</summary>
internal static class ToolSearch
{
    /// <summary>The entries of a PATH value, in order, without empty, quoted or relative entries: a tool is never
    /// resolved from whatever the current folder happens to be.</summary>
    internal static IEnumerable<string> SplitPath(string? value, PathRules rules) =>
        (value ?? "").Split(rules.ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(entry => entry.Trim('"'))
            .Where(entry => entry.Length != 0 && rules.IsAbsolute(entry));

    /// <summary>The folders in the order given, each once, compared as the system compares paths.</summary>
    internal static IReadOnlyList<string> Folders(PathRules rules, StringComparer comparer, params IEnumerable<string>[] lists)
    {
        var seen = new HashSet<string>(comparer);
        var result = new List<string>();
        foreach (var folder in lists.SelectMany(list => list))
        {
            var trimmed = rules.TrimEnd(folder);
            if (trimmed.Length != 0 && seen.Add(trimmed)) result.Add(trimmed);
        }
        return result.AsReadOnly();
    }

    /// <summary>The first folder that holds the file, as an absolute path.</summary>
    internal static string? Find(string fileName, IEnumerable<string> folders, PathRules rules, Func<string, bool> exists)
    {
        if (fileName.Length == 0 || fileName.IndexOfAny(['/', '\\']) >= 0) return null;
        foreach (var folder in folders)
        {
            var candidate = rules.Combine(folder, fileName);
            try { if (exists(candidate)) return candidate; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        return null;
    }

    /// <summary>The marker the login shell prints before its PATH, so anything its start-up files print is ignored.</summary>
    internal const string PathMarker = "__CONSTELLATE_PATH__";

    /// <summary>The PATH a login shell printed after <see cref="PathMarker"/>, or null.</summary>
    internal static string? LoginShellPath(string? output)
    {
        if (output is null) return null;
        var at = output.LastIndexOf(PathMarker, StringComparison.Ordinal);
        if (at < 0) return null;
        var value = output[(at + PathMarker.Length)..];
        var end = value.IndexOfAny(['\r', '\n']);
        value = (end < 0 ? value : value[..end]).Trim();
        return value.Length == 0 ? null : value;
    }

    internal static string NotFoundMessage(string tool, IReadOnlyList<string> folders) =>
        tool + " was not found. Looked in " + (folders.Count == 0 ? "no folder" : string.Join(", ", folders)) + ".";
}
