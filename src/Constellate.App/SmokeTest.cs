using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>
/// <c>--smoke-test &lt;folder&gt;</c>: the same check on every system. It opens the keyless replay of the recorded
/// Claude Code run (demo/recordings/first-live-claude, as demo/replay.ps1 does), waits for the first screen, keeps a
/// picture of the window that the app renders itself (no Screen Recording permission is needed on a Mac), writes
/// diagnostics.txt and result.txt ("OK WxH" or "FAIL ..."), and exits with 0 or 1. No key, no model, no network.
/// The run's log is kept beside them as run-log.jsonl, and a failure names the log's last warning or error.
/// </summary>
internal sealed class SmokeTest
{
    internal const string Flag = "--smoke-test";
    internal const string PictureFile = "mainwindow.png";
    internal const string ResultFile = "result.txt";
    internal const string DiagnosticsFile = "diagnostics.txt";
    internal const string RunLogFile = "run-log.jsonl";
    private TimeSpan? firstSeen;
    private int finished;

    internal SmokeTest(string folder, string? relateBinary = null)
    {
        Folder = Path.GetFullPath(folder);
        RelateBinary = relateBinary;
    }

    internal string Folder { get; }
    internal string? RelateBinary { get; }

    /// <summary>How long the first screen may take: Relate starts and imports the recording before the window opens.</summary>
    internal TimeSpan Deadline { get; init; } = TimeSpan.FromSeconds(100);

    /// <summary>How long the first screen settles (layout and arrival motion) before its picture is taken.</summary>
    internal TimeSpan Settle { get; init; } = TimeSpan.FromSeconds(3);

    internal bool Finished => Volatile.Read(ref finished) != 0;

    /// <summary>The recording shipped beside the app (Story/... in the output and in Constellate.app/Contents/MacOS).</summary>
    internal static string RecordingPath(string baseDirectory) =>
        Path.Combine(baseDirectory, "Story", "recordings", "first-live-claude", "manifest.json");

    /// <summary>
    /// Null when the flag is absent. Otherwise the smoke test and the replay arguments it stands for. Only the folder and
    /// an optional <c>--relate-binary</c> are accepted, so every system runs the same check.
    /// </summary>
    internal static SmokeTest? Parse(string[] args, string baseDirectory, out string[] replayArguments)
    {
        replayArguments = args;
        if (!args.Contains(Flag, StringComparer.Ordinal)) return null;
        string? folder = null, relate = null;
        for (var index = 0; index < args.Length; index++)
        {
            var name = args[index];
            if (name is not (Flag or "--relate-binary")) throw new ArgumentException("The smoke test takes only " + Flag + " <folder> and --relate-binary <path>.");
            if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]) || args[index].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException(name + " requires a value.");
            if (name == Flag ? folder is not null : relate is not null) throw new ArgumentException(name + " cannot be repeated.");
            if (name == Flag) folder = args[index]; else relate = args[index];
        }
        replayArguments = relate is null
            ? ["--recording", RecordingPath(baseDirectory), "--moment", nameof(StoryMoment.Passing)]
            : ["--recording", RecordingPath(baseDirectory), "--moment", nameof(StoryMoment.Passing), "--relate-binary", relate];
        return new SmokeTest(folder!, relate);
    }

    /// <summary>Writes the diagnostics, then looks at the desktop four times a second until the result is decided.</summary>
    internal void Start(Func<Window?> mainWindow, Action<int> shutdown)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, DiagnosticsFile), Diagnostics(Platform.Current, RelateBinary, AppContext.BaseDirectory, RunLogPath()));
        RunLog.Info("smoke", "start", "The smoke test is waiting for the first screen.", ("deadlineSeconds", Deadline.TotalSeconds));
        AppDomain.CurrentDomain.UnhandledException += (_, error) => Finish(1, "FAIL unhandled: " + error.ExceptionObject);
        var clock = Stopwatch.StartNew();
        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(250), DispatcherPriority.Background, (sender, _) =>
        {
            int? exit;
            try { exit = Step(mainWindow(), clock.Elapsed); }
            catch (Exception error) when (error is not OutOfMemoryException) { exit = Finish(1, "FAIL " + error); }
            if (exit is not { } code) return;
            ((DispatcherTimer)sender!).Stop();
            shutdown(code);
        });
        timer.Start();
    }

    /// <summary>One look at the desktop: null to keep waiting, or the exit code once the result is written.</summary>
    internal int? Step(Window? current, TimeSpan elapsed)
    {
        if (Finished) return null;
        if (current is MainWindow { IsVisible: true } main && main.ClientSize is { Width: >= 1, Height: >= 1 })
        {
            firstSeen ??= elapsed;
            return elapsed - firstSeen.Value < Settle ? null : Capture(main);
        }
        // The opening window says when the recording could not be loaded; there is nothing to wait for then.
        if (OpeningStatus(current) is { } status && status.Contains("unavailable", StringComparison.OrdinalIgnoreCase))
            return Finish(1, "FAIL the opening window says: " + status);
        if (elapsed >= Deadline)
            return Finish(1, $"FAIL the first screen did not appear within {Deadline.TotalSeconds:0} s" +
                (OpeningStatus(current) is { } waiting ? "; the opening window says: " + waiting : "; no window was shown"));
        return null;
    }

    /// <summary>Renders the window into a bitmap, keeps it as a PNG and decides the result. A picture of one colour fails.</summary>
    internal int Capture(Window window)
    {
        var size = window.ClientSize;
        var scale = window.RenderScaling > 0 ? window.RenderScaling : 1;
        var pixels = new PixelSize(Math.Max(1, (int)Math.Ceiling(size.Width * scale)), Math.Max(1, (int)Math.Ceiling(size.Height * scale)));
        using var bitmap = new RenderTargetBitmap(pixels, new Vector(96 * scale, 96 * scale));
        bitmap.Render(window);
        bitmap.Save(Path.Combine(Folder, PictureFile), PngBitmapEncoderOptions.Default);
        var colours = DistinctColours(bitmap, pixels);
        var dimensions = string.Create(CultureInfo.InvariantCulture, $"{size.Width:0}x{size.Height:0}");
        return colours < 2
            ? Finish(1, "FAIL the window rendered as one colour at " + dimensions)
            : Finish(0, "OK " + dimensions);
    }

    /// <summary>What the machine looked like to the app: system, runtime, folders, PATH, the tools found and the Relate binary.</summary>
    internal static string Diagnostics(IPlatform platform, string? requestedRelate, string baseDirectory, string? runLog = null)
    {
        var text = new StringBuilder();
        void Line(string name, string? value) => text.Append(name.PadRight(15)).AppendLine(value ?? "(not reported)");
        Line("Smoke test", DateTimeOffset.UtcNow.ToString("u", CultureInfo.InvariantCulture));
        Line("System", platform.DisplayName + " (" + platform.RuntimeKey + ")");
        Line("OS", RuntimeInformation.OSDescription);
        Line("Architecture", "process " + RuntimeInformation.ProcessArchitecture + ", system " + RuntimeInformation.OSArchitecture);
        Line(".NET", RuntimeInformation.FrameworkDescription);
        Line("Base folder", baseDirectory);
        Line("App data", platform.AppDataFolder);
        Line("Profile", platform.ProfileFolder);
        Line("PATH", Environment.GetEnvironmentVariable("PATH"));
        Line("PATH source", platform.EnvironmentNote);
        Line("Searched", string.Join(Path.PathSeparator, platform.SearchFolders()));
        foreach (var tool in new[] { "git", "claude", "node", "dotnet" })
            Line(tool, platform.FindTool(tool) ?? "not found");
        string relate;
        try { relate = ReplayBinary.Resolve(requestedRelate); }
        catch (Exception error) when (error is IOException or PlatformNotSupportedException or InvalidOperationException) { relate = "not found: " + error.Message; }
        Line("Relate", relate);
        Line("Run log", runLog ?? "not written in this run (Write a run log is off, or CONSTELLATE_LOG=off); kept in " + platform.LogFolder);
        return text.ToString();
    }

    /// <summary>This run's log file, while the log is on.</summary>
    private static string? RunLogPath() => Constellate.Shared.RunLog.Current is { Level: not RunLogLevel.Off } log ? log.Path : null;

    /// <summary>Copies this run's log into the smoke folder as run-log.jsonl. Called when the result is decided and again at the
    /// very end, so the copy holds the stop line too.</summary>
    internal bool KeepRunLog()
    {
        if (Constellate.Shared.RunLog.Current is not { } log) return false;
        try { Directory.CreateDirectory(Folder); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
        return log.CopyTo(Path.Combine(Folder, RunLogFile));
    }

    /// <summary>Records a failure found before the desktop started, such as unusable arguments.</summary>
    internal int Fail(string reason) => Finish(1, "FAIL " + reason);

    private int Finish(int exit, string result)
    {
        if (Interlocked.Exchange(ref finished, 1) != 0) return exit;
        // A failure names what the run log saw last, before the smoke test's own line is added to it. A log that cannot be read
        // is said so; result.txt is written either way.
        if (exit != 0 && Constellate.Shared.RunLog.Current is { } log)
        {
            try
            {
                if (RunLogSummary.LastProblem(log.ReadLines()) is { } problem) result += "; the run log's last warning or error: " + problem;
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            { result += "; the run log could not be read (" + error.GetType().Name + ")"; }
        }
        Constellate.Shared.RunLog.Write(exit == 0 ? RunLogLevel.Info : RunLogLevel.Error, "smoke", "result",
            exit == 0 ? "The smoke test passed." : "The smoke test failed.", null, ("result", FirstLine(result)), ("exitCode", exit));
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, ResultFile), result + Environment.NewLine);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return 1; }
        KeepRunLog();
        return exit;
    }

    private static string FirstLine(string text) => text.Split('\n', 2)[0].TrimEnd('\r');

    private static string? OpeningStatus(Window? window) =>
        window?.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault(text => text.Name == "OpeningStatus")?.Text;

    private static int DistinctColours(Bitmap bitmap, PixelSize size)
    {
        var stride = size.Width * 4;
        var buffer = new byte[stride * size.Height];
        var pinned = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        try { bitmap.CopyPixels(new PixelRect(size), pinned.AddrOfPinnedObject(), buffer.Length, stride); }
        finally { pinned.Free(); }
        var seen = new HashSet<int>();
        // A coarse grid is enough to tell a drawn screen from an empty one.
        for (var y = 0; y < size.Height; y += Math.Max(1, size.Height / 64))
            for (var x = 0; x < size.Width; x += Math.Max(1, size.Width / 64))
                if (seen.Add(BitConverter.ToInt32(buffer, y * stride + x * 4)) && seen.Count > 8) return seen.Count;
        return seen.Count;
    }
}
