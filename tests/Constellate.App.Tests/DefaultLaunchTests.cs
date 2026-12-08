using Xunit;

namespace Constellate.App.Tests;

/// <summary>A start with no arguments (a double-click on a downloaded bundle) opens the recorded run and the bundle's stores.</summary>
public sealed class DefaultLaunchTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("constellate-default-launch-").FullName;

    public void Dispose() => Directory.Delete(root, recursive: true);

    private string Recording(string app)
    {
        var path = Path.Combine(app, "Story", "recordings", "first-live-claude", "manifest.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{}");
        return path;
    }

    private static string Store(string stores, string relative)
    {
        var path = Path.Combine(stores, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, []);
        return path;
    }

    [Fact]
    public void WithoutTheRecordingNothingIsAddedAndGivenArgumentsAreKept()
    {
        Assert.Empty(DefaultLaunch.For([], root));
        string[] given = ["--events", Path.Combine(root, "story.jsonl")];
        Recording(root);
        Assert.Same(given, DefaultLaunch.For(given, root));
    }

    [Fact]
    public void TheRecordingOpensAtThePassingMoment()
    {
        var recording = Recording(root);
        string[] expected = ["--recording", recording, "--moment", "Passing"];
        Assert.Equal(expected, DefaultLaunch.For([], root));
        // A Finder launch may carry a process serial number and nothing else.
        Assert.Equal(expected, DefaultLaunch.For(["-psn_0_12345"], root));
        var launch = AppLaunchOptions.Parse(DefaultLaunch.For([], root));
        Assert.Equal(AppLaunchMode.Replay, launch.Mode);
        Assert.Equal(recording, launch.Replay!.RecordingManifestPath);
        Assert.Equal(StoryMoment.Passing, launch.Replay.Moment);
        Assert.Empty(launch.Replay.GitHistoryStorePaths);
    }

    [Fact]
    public void StoresBesideTheAppAreOfferedInReplayOrder()
    {
        Recording(root);
        var stores = Path.Combine(root, "stores");
        var build = Store(stores, "constellate-build.rl");
        var relate = Store(stores, Path.Combine("outside", "relate.rl"));
        var browser = Store(stores, Path.Combine("outside", "browser-use.rl"));
        var replay = AppLaunchOptions.Parse(DefaultLaunch.For([], root)).Replay!;
        Assert.Equal(build, replay.BuildStorePath);
        Assert.Equal([relate, browser], replay.OutsideStorePaths);
        Assert.Equal([build, relate, browser], replay.GitHistoryStorePaths);
    }

    [Fact]
    public void StoresOneFolderUpAreFoundForTheLinuxLayout()
    {
        var app = Path.Combine(root, "app");
        Recording(app);
        var goose = Store(Path.Combine(root, "stores"), Path.Combine("outside", "goose.rl"));
        var replay = AppLaunchOptions.Parse(DefaultLaunch.For([], app + Path.DirectorySeparatorChar)).Replay!;
        Assert.Null(replay.BuildStorePath);
        Assert.Equal([goose], replay.OutsideStorePaths);
    }
}
