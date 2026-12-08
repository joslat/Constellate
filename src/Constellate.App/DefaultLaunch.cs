namespace Constellate.App;

/// <summary>
/// What a start with no arguments opens. A double-click gives none: Constellate.exe in the Windows download, Constellate.app
/// from the Finder, the Linux run script (tools/release/New-Bundle.ps1). When the recorded Claude Code run ships beside the
/// app (Story/ in every build output and bundle), the app opens it at the moment the fix passes, as
/// <c>demo/replay.ps1 -Recording ... -Moment Passing</c> does, with the stores derived from Git that a bundle carries in
/// <c>stores/</c>, offered read-only in the Memory Navigator's "Git history" scope. Without the recording nothing is added
/// and the authored story opens, as before. Any argument given is kept as it is.
/// </summary>
internal static class DefaultLaunch
{
    /// <summary>The outside repositories' stores, in the order demo/replay.ps1 offers them: Relate's own first.</summary>
    internal static readonly string[] OutsideStores = ["relate", "goose", "browser-use"];

    internal static string[] For(string[] args, string baseDirectory) =>
        // macOS can add a process serial number (-psn_0_...) to a Finder launch, for example the first after a download.
        args.All(value => value.StartsWith("-psn_", StringComparison.Ordinal)) ? Arguments(baseDirectory) : args;

    internal static string[] Arguments(string baseDirectory)
    {
        var recording = SmokeTest.RecordingPath(baseDirectory);
        if (!File.Exists(recording)) return [];
        List<string> arguments = ["--recording", recording, "--moment", nameof(StoryMoment.Passing)];
        if (StoresFolder(baseDirectory) is not { } stores) return [.. arguments];
        var build = Path.Combine(stores, "constellate-build.rl");
        if (File.Exists(build)) arguments.AddRange(["--build-store", build]);
        var outside = OutsideStores.Select(name => Path.Combine(stores, "outside", name + ".rl")).Where(File.Exists).ToArray();
        // The list is one value split at the path separator; a folder whose name holds one would split wrongly.
        if (outside.Length > 0 && !outside.Any(path => path.Contains(Path.PathSeparator)))
            arguments.AddRange(["--outside-stores", string.Join(Path.PathSeparator, outside)]);
        return [.. arguments];
    }

    /// <summary>A bundle's stores folder: beside the app on Windows, in Constellate.app/Contents/Resources on macOS, and one
    /// folder up on Linux, whose app sits in app/.</summary>
    private static string? StoresFolder(string baseDirectory)
    {
        var folders = Platform.Current.ApplicationFolders(baseDirectory).ToList();
        if (Directory.GetParent(Path.TrimEndingDirectorySeparator(Path.GetFullPath(baseDirectory))) is { } parent) folders.Add(parent.FullName);
        return folders.Select(folder => Path.Combine(folder, "stores")).FirstOrDefault(Directory.Exists);
    }
}
