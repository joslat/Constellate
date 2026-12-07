using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Shared;
using Xunit;

#pragma warning disable CA1416 // A fake MacPlatform for the diagnostics; no macOS call is reached.

namespace Constellate.App.Tests;

/// <summary>The --smoke-test the macOS workflow runs through "open -n", run here headless: the same code on every system.</summary>
public sealed class SmokeTestTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void TheFlagStandsForTheKeylessRecordedReplayAndNothingElse()
    {
        Assert.Null(SmokeTest.Parse(["--recording", "x"], "/app", out var unchanged));
        Assert.Equal(["--recording", "x"], unchanged);

        var smoke = SmokeTest.Parse(["--smoke-test", "smoke-out"], AppContext.BaseDirectory, out var replay)!;
        Assert.Equal(Path.GetFullPath("smoke-out"), smoke.Folder);
        Assert.Null(smoke.RelateBinary);
        Assert.Equal(["--recording", SmokeTest.RecordingPath(AppContext.BaseDirectory), "--moment", "Passing"], replay);
        var launch = AppLaunchOptions.Parse(replay);
        Assert.Equal(AppLaunchMode.Replay, launch.Mode);
        Assert.Equal(SmokeTest.RecordingPath(AppContext.BaseDirectory), launch.Replay!.RecordingManifestPath);
        Assert.Equal(StoryMoment.Passing, launch.Replay.Moment);
        Assert.True(File.Exists(launch.Replay.RecordingManifestPath), "The recording ships beside the app.");

        var pinned = SmokeTest.Parse(["--relate-binary", "/r/relate", "--smoke-test", "out"], "/app", out var withBinary)!;
        Assert.Equal("/r/relate", pinned.RelateBinary);
        Assert.Equal(["--recording", SmokeTest.RecordingPath("/app"), "--moment", "Passing", "--relate-binary", "/r/relate"], withBinary);

        Assert.Throws<ArgumentException>(() => SmokeTest.Parse(["--smoke-test"], "/app", out _));
        Assert.Throws<ArgumentException>(() => SmokeTest.Parse(["--smoke-test", "--live"], "/app", out _));
        Assert.Throws<ArgumentException>(() => SmokeTest.Parse(["--smoke-test", "a", "--live"], "/app", out _));
        Assert.Throws<ArgumentException>(() => SmokeTest.Parse(["--smoke-test", "a", "--smoke-test", "b"], "/app", out _));
        Assert.Throws<ArgumentException>(() => SmokeTest.Parse(["--smoke-test", "a", "--recording", "b"], "/app", out _));
    }

    [Fact]
    public void DiagnosticsNameTheSystemTheToolsFoundAndTheRelateBinary()
    {
        var host = new PlatformHost
        {
            ReadVariable = name => name == "PATH" ? "/usr/bin:/bin" : name == "SHELL" ? "/bin/zsh" : null,
            WriteVariable = (_, _) => { },
            FileExists = path => path is "/usr/bin/git" or "/Users/ada/.local/bin/claude" or "/bin/zsh",
            DirectoryExists = _ => false,
            ProfileFolder = "/Users/ada",
            AppDataFolder = "/Users/ada/Library/Application Support",
            Architecture = Architecture.Arm64,
            RunForOutput = (_, _, _) => null
        };
        var relate = Environment.GetEnvironmentVariable("CONSTELLATE_RELATE_BINARY");
        Assert.SkipWhen(string.IsNullOrEmpty(relate) || !File.Exists(relate), "CONSTELLATE_RELATE_BINARY names the pinned Relate binary.");
        var text = SmokeTest.Diagnostics(new MacPlatform(host), relate, "/Applications/Constellate.app/Contents/MacOS/");
        Assert.Contains("System         macOS (osx-arm64)", text, StringComparison.Ordinal);
        Assert.Contains("Base folder    /Applications/Constellate.app/Contents/MacOS/", text, StringComparison.Ordinal);
        Assert.Contains("App data       /Users/ada/Library/Application Support", text, StringComparison.Ordinal);
        Assert.Contains("git            /usr/bin/git", text, StringComparison.Ordinal);
        Assert.Contains("claude         /Users/ada/.local/bin/claude", text, StringComparison.Ordinal);
        Assert.Contains("node           not found", text, StringComparison.Ordinal);
        Assert.Contains("dotnet         not found", text, StringComparison.Ordinal);
        Assert.Contains("Relate         " + Path.GetFullPath(relate!), text, StringComparison.Ordinal);
        foreach (var line in new[] { "OS ", "Architecture ", ".NET ", "PATH ", "PATH source ", "Searched " })
            Assert.Contains(Environment.NewLine + line, text, StringComparison.Ordinal);

        var missing = SmokeTest.Diagnostics(new MacPlatform(host), Path.Combine(Path.GetTempPath(), "no-relate-" + Guid.NewGuid().ToString("N")), "/x/");
        Assert.Contains("Relate         not found: Configured Relate binary is unavailable.", missing, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task TheRecordedReplayWindowIsRenderedByTheAppAndKeptAsAPicture()
    {
        var folder = Folder();
        var replayRoot = Folder();
        await using var replay = await ReplaySession.OpenAsync(new ReplayOptions("", ReplayRoot: replayRoot, Moment: StoryMoment.Passing)
            { RecordingManifestPath = SmokeTest.RecordingPath(AppContext.BaseDirectory) }, Ct);
        var window = App.CreateWindow(replay.Controller);
        window.Show(); Settle();
        try
        {
            var smoke = new SmokeTest(folder) { Settle = TimeSpan.FromSeconds(1) };
            Assert.Null(smoke.Step(window, TimeSpan.FromSeconds(5)));
            Assert.Null(smoke.Step(window, TimeSpan.FromSeconds(5.5)));
            Settle();
            Assert.Equal(0, smoke.Step(window, TimeSpan.FromSeconds(6)));
            Assert.True(smoke.Finished);
            Assert.Null(smoke.Step(window, TimeSpan.FromSeconds(7)));
            Assert.Equal("OK 1440x900", File.ReadAllText(Path.Combine(folder, SmokeTest.ResultFile)).TrimEnd());
            var picture = await File.ReadAllBytesAsync(Path.Combine(folder, SmokeTest.PictureFile), Ct);
            Assert.True(picture.Length > 20_000, $"The picture holds {picture.Length} bytes.");
            Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, picture[..4]);
        }
        finally { window.Close(); Settle(); Directory.Delete(folder, true); }
    }

    [AvaloniaFact]
    public void AWindowThatRendersAsOneColourFails()
    {
        var folder = Folder();
        var blank = new Window { Width = 320, Height = 200, Background = Brushes.Black, Content = new Border() };
        blank.Show(); Settle();
        try
        {
            var smoke = new SmokeTest(folder);
            Assert.Equal(1, smoke.Capture(blank));
            Assert.StartsWith("FAIL the window rendered as one colour at 320x200", File.ReadAllText(Path.Combine(folder, SmokeTest.ResultFile)), StringComparison.Ordinal);
        }
        finally { blank.Close(); Settle(); Directory.Delete(folder, true); }
    }

    [AvaloniaFact]
    public void AnUnavailableRecordingOrAMissingWindowFailsWithWhatTheScreenSaid()
    {
        var folder = Folder();
        try
        {
            var opening = new Window { Content = new TextBlock { Name = "OpeningStatus", Text = "Loading recording…" } };
            var smoke = new SmokeTest(folder) { Deadline = TimeSpan.FromSeconds(100) };
            Assert.Null(smoke.Step(opening, TimeSpan.FromSeconds(1)));
            ((TextBlock)opening.Content!).Text = "Recording unavailable";
            Assert.Equal(1, smoke.Step(opening, TimeSpan.FromSeconds(2)));
            Assert.Equal("FAIL the opening window says: Recording unavailable", File.ReadAllText(Path.Combine(folder, SmokeTest.ResultFile)).TrimEnd());

            var late = new SmokeTest(folder) { Deadline = TimeSpan.FromSeconds(100) };
            Assert.Null(late.Step(null, TimeSpan.FromSeconds(99)));
            Assert.Equal(1, late.Step(null, TimeSpan.FromSeconds(100)));
            Assert.Equal("FAIL the first screen did not appear within 100 s; no window was shown", File.ReadAllText(Path.Combine(folder, SmokeTest.ResultFile)).TrimEnd());

            Assert.Equal(1, new SmokeTest(folder).Fail("startup arguments: --x"));
            Assert.Equal("FAIL startup arguments: --x", File.ReadAllText(Path.Combine(folder, SmokeTest.ResultFile)).TrimEnd());
        }
        finally { Directory.Delete(folder, true); }
    }

    private static string Folder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "constellate-smoke-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static void Settle()
    {
        for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    }
}
