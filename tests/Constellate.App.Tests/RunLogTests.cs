using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Shared;
using Xunit;

#pragma warning disable CA1416 // The macOS and Linux rules are built with a fake host; no macOS or Linux call is reached.

namespace Constellate.App.Tests;

/// <summary>
/// The run log (docs/cross-platform/diagnostics.md) as a file: its format, levels, rotation, cap, thread safety, flushing,
/// scrubbing and its folder on each system. These tests write only into their own temporary folders and never install the log
/// for the process; the tests that do are in <see cref="RunLogProcessTests"/>, which run alone.
/// </summary>
public sealed class RunLogTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 7, 10, 11, 12, 345, TimeSpan.Zero);

    [Fact]
    public void EachEventIsOneJsonObjectWithTheNamedFieldsAFlatDataObjectAndItsDuration()
    {
        using var folder = new Folder();
        using var log = folder.Log(RunLogLevel.Info);
        log.Write(RunLogLevel.Info, "relate", "ready", "Relate answered on its port.", Data(("port", 51234), ("ms", 812.4), ("pid", 77L),
            ("matches", true), ("missing", null), ("kind", HarnessId.ClaudeCode), ("took", TimeSpan.FromMilliseconds(12.5))));
        log.Write(RunLogLevel.Error, "store", "open-failed", "The ledger store did not open.", Data(("replay", false)),
            new InvalidOperationException("outer", new IOException("inner")));

        var lines = log.ReadLines();
        Assert.Equal(2, lines.Length);
        Assert.Equal(log.Path, Path.Combine(folder.Root, "constellate-20261207-101112-4242.jsonl"));
        using (var ready = JsonDocument.Parse(lines[0]))
        {
            var root = ready.RootElement;
            Assert.Equal(new[] { "t", "lvl", "area", "evt", "msg", "data", "ms" }, root.EnumerateObject().Select(property => property.Name));
            Assert.Equal("2026-12-07T10:11:12.345Z", root.GetProperty("t").GetString());
            Assert.Matches(new Regex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z$"), root.GetProperty("t").GetString());
            Assert.Equal(("info", "relate", "ready", "Relate answered on its port."), (root.GetProperty("lvl").GetString(),
                root.GetProperty("area").GetString(), root.GetProperty("evt").GetString(), root.GetProperty("msg").GetString()));
            Assert.Equal(812.4, root.GetProperty("ms").GetDouble());
            var data = root.GetProperty("data");
            Assert.All(data.EnumerateObject(), value => Assert.True(value.Value.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array), "data is flat"));
            Assert.Equal((51234, 77L, true, JsonValueKind.Null, "ClaudeCode", 12.5), (data.GetProperty("port").GetInt32(), data.GetProperty("pid").GetInt64(),
                data.GetProperty("matches").GetBoolean(), data.GetProperty("missing").ValueKind, data.GetProperty("kind").GetString(), data.GetProperty("took").GetDouble()));
            Assert.False(data.TryGetProperty("ms", out _));
        }
        using (var failed = JsonDocument.Parse(lines[1]))
        {
            var data = failed.RootElement.GetProperty("data");
            Assert.Equal("error", failed.RootElement.GetProperty("lvl").GetString());
            Assert.Equal(("System.InvalidOperationException", "outer", "System.IO.IOException: inner"),
                (data.GetProperty("exception").GetString(), data.GetProperty("message").GetString(), data.GetProperty("inner").GetString()));
            Assert.False(failed.RootElement.TryGetProperty("ms", out _));
        }
        // Raw bytes: UTF-8 without a byte order mark, one object per line, each line ended by \n alone.
        byte[] bytes;
        using (var raw = new FileStream(log.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            bytes = new byte[raw.Length];
            raw.ReadExactly(bytes);
        }
        Assert.NotEqual(0xEF, bytes[0]);
        Assert.Equal(2, bytes.Count(value => value == (byte)'\n'));
        Assert.DoesNotContain((byte)'\r', bytes);
    }

    [Fact]
    public void TheLevelIsInfoByDefaultCONSTELLATE_LOGOverridesItAndOffWritesNothing()
    {
        Assert.Equal(RunLogLevel.Info, RunLog.ResolveLevel(null, writeRunLog: true));
        Assert.Equal(RunLogLevel.Off, RunLog.ResolveLevel(null, writeRunLog: false));
        Assert.Equal(RunLogLevel.Debug, RunLog.ResolveLevel("debug", writeRunLog: false));
        Assert.Equal(RunLogLevel.Warn, RunLog.ResolveLevel(" WARN ", writeRunLog: true));
        Assert.Equal(RunLogLevel.Off, RunLog.ResolveLevel("off", writeRunLog: true));
        Assert.Equal(RunLogLevel.Info, RunLog.ResolveLevel("loud", writeRunLog: true));

        using var folder = new Folder();
        using (var warn = folder.Log(RunLogLevel.Warn))
        {
            warn.Write(RunLogLevel.Debug, "a", "debug", "kept only at debug");
            warn.Write(RunLogLevel.Info, "a", "info", "kept from info");
            warn.Write(RunLogLevel.Warn, "a", "warn", "kept from warn");
            warn.Write(RunLogLevel.Error, "a", "error", "always kept");
            Assert.Equal(new[] { "warn", "error" }, warn.ReadLines().Select(Event));
            warn.Level = RunLogLevel.Debug;
            warn.Write(RunLogLevel.Debug, "a", "debug", "kept now");
            Assert.Equal("debug", Event(warn.ReadLines()[^1]));
        }
        using var other = new Folder();
        using var off = other.Log(RunLogLevel.Off);
        off.Write(RunLogLevel.Error, "a", "error", "not kept");
        Assert.False(off.Created);
        Assert.Empty(Directory.GetFiles(other.Root));

        // The setting "Write a run log" is fixed by CONSTELLATE_LOG, and the panel says so; a level that is not one leaves it alone.
        var environment = new Dictionary<string, string> { [RunLog.LevelVariable] = "off" };
        var settings = new AppSettings(null, name => environment.GetValueOrDefault(name));
        Assert.Equal(("off", RunLog.LevelVariable), (settings.Value(SettingsCatalog.WriteRunLog), settings.OverriddenBy(SettingsCatalog.WriteRunLog)));
        environment[RunLog.LevelVariable] = "debug";
        Assert.Equal(("on", RunLog.LevelVariable), (settings.Value(SettingsCatalog.WriteRunLog), settings.OverriddenBy(SettingsCatalog.WriteRunLog)));
        environment[RunLog.LevelVariable] = "loud";
        Assert.Equal(("on", (string?)null), (settings.Value(SettingsCatalog.WriteRunLog), settings.OverriddenBy(SettingsCatalog.WriteRunLog)));
        var definition = SettingsCatalog.Get(SettingsCatalog.WriteRunLog);
        Assert.Equal((SettingsCatalog.DiagnosticsGroup, "Write a run log", "on", SettingKind.Toggle),
            (definition.Group, definition.Title, definition.Default, definition.Kind));
    }

    [Fact]
    public void TheNewestTwentyRunLogsAreKeptAndNothingElseInTheFolderIsTouched()
    {
        using var folder = new Folder();
        for (var day = 1; day <= 25; day++)
            File.WriteAllText(Path.Combine(folder.Root, RunLogFile.FileName(new DateTimeOffset(2026, 11, day, 9, 0, 0, TimeSpan.Zero), 100 + day)), "{}\n");
        File.WriteAllText(Path.Combine(folder.Root, "notes.txt"), "mine");
        File.WriteAllText(Path.Combine(folder.Root, "constellate-settings.json"), "mine");
        using (var log = folder.Log(RunLogLevel.Info))
        {
            // Nothing is rotated until the run's first line creates its file.
            Assert.Equal(25, Directory.GetFiles(folder.Root, "constellate-*.jsonl").Length);
            log.Write(RunLogLevel.Info, "app", "start", "Constellate started.");
        }
        var kept = Directory.GetFiles(folder.Root, "constellate-*.jsonl").Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(RunLogFile.KeepFiles, kept.Length);
        Assert.Equal(RunLogFile.FileName(new DateTimeOffset(2026, 11, 7, 9, 0, 0, TimeSpan.Zero), 107), kept[0]);
        Assert.Contains("constellate-20261207-101112-4242.jsonl", kept);
        Assert.True(File.Exists(Path.Combine(folder.Root, "notes.txt")) && File.Exists(Path.Combine(folder.Root, "constellate-settings.json")));
    }

    [Fact]
    public void AtTheCapOneLineSaysSoThenOnlyWarningsAndErrorsAreKeptAndAtTwiceTheCapItStops()
    {
        using var folder = new Folder();
        const long cap = 4096;
        using var log = folder.Log(RunLogLevel.Info, cap);
        var filler = new string('x', 200);
        for (var index = 0; index < 40; index++) log.Write(RunLogLevel.Info, "test", "fill", filler, Data(("index", index)));
        log.Write(RunLogLevel.Warn, "test", "warn-after-cap", "kept");
        log.Write(RunLogLevel.Info, "test", "info-after-cap", "not kept");
        var lines = log.ReadLines();
        Assert.Single(lines, line => Event(line) == "cap-reached");
        var capLine = Array.FindIndex(lines, line => Event(line) == "cap-reached");
        Assert.All(lines[..capLine], line => Assert.Equal("fill", Event(line)));
        Assert.Equal(new[] { "cap-reached", "warn-after-cap" }, lines[capLine..].Select(Event));
        Assert.Contains("keeps only warnings and errors", lines[capLine], StringComparison.Ordinal);
        Assert.True(new FileInfo(log.Path).Length <= cap + 512, "The file stops near its cap.");
        Assert.False(log.Keeps(RunLogLevel.Info));
        Assert.True(log.Keeps(RunLogLevel.Warn));

        for (var index = 0; index < 40; index++) log.Write(RunLogLevel.Error, "test", "error", filler);
        var after = log.ReadLines();
        Assert.Equal("stopped", Event(after[^1]));
        Assert.True(new FileInfo(log.Path).Length <= 2 * cap + 512, "Nothing is written past twice the cap.");
        log.Write(RunLogLevel.Error, "test", "error", "after the stop");
        Assert.Equal(after.Length, log.ReadLines().Length);
        Assert.Equal(10L * 1024 * 1024, RunLogFile.CapBytes);
    }

    [Fact]
    public void WritesFromManyThreadsAreWholeLinesAndNoneIsLost()
    {
        using var folder = new Folder();
        using var log = folder.Log(RunLogLevel.Info);
        const int threads = 8, each = 400;
        Parallel.For(0, threads, new ParallelOptions { MaxDegreeOfParallelism = threads }, thread =>
        {
            for (var index = 0; index < each; index++)
                log.Write(index % 50 == 0 ? RunLogLevel.Warn : RunLogLevel.Info, "thread", "write", "line " + index,
                    Data(("thread", thread), ("index", index), ("text", new string((char)('a' + thread), 64))));
        });
        var lines = log.ReadLines();
        Assert.Equal(threads * each, lines.Length);
        var seen = new HashSet<(int, int)>();
        foreach (var line in lines)
        {
            using var json = JsonDocument.Parse(line);
            var data = json.RootElement.GetProperty("data");
            var thread = data.GetProperty("thread").GetInt32();
            Assert.Equal(new string((char)('a' + thread), 64), data.GetProperty("text").GetString());
            Assert.True(seen.Add((thread, data.GetProperty("index").GetInt32())));
        }
    }

    [Fact]
    public void AWarningOrAnErrorIsOnDiskAtOnceWithoutAFlushOrADispose()
    {
        using var folder = new Folder();
        using var log = folder.Log(RunLogLevel.Info);
        log.Write(RunLogLevel.Info, "app", "start", "Constellate started.");
        log.Write(RunLogLevel.Error, "relate", "start-failed", "Relate did not become ready.");
        // Read with a handle of our own, as Console.app or tail would: the error and the line before it are there.
        using var reader = new StreamReader(new FileStream(log.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        Assert.Equal(new[] { "start", "start-failed" }, reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(Event));
    }

    [Fact]
    public void TheLogFolderOnEachSystemComesFromThePlatformLayer()
    {
        PlatformHost Host(string? xdg = null) => new()
        {
            ReadVariable = name => name == "XDG_STATE_HOME" ? xdg : null, WriteVariable = (_, _) => { }, FileExists = _ => false,
            DirectoryExists = _ => false, ProfileFolder = "/Users/ada", AppDataFolder = "/Users/ada/Library/Application Support",
            Architecture = Architecture.Arm64, RunForOutput = (_, _, _) => null
        };
        Assert.Equal("/Users/ada/Library/Logs/Constellate", new MacPlatform(Host()).LogFolder);
        Assert.Equal("/Users/ada/.local/state/constellate/logs", new LinuxPlatform(Host()).LogFolder);
        Assert.Equal("/var/state/constellate/logs", new LinuxPlatform(Host("/var/state/")).LogFolder);
        // A relative XDG_STATE_HOME is ignored, as the specification says.
        Assert.Equal("/Users/ada/.local/state/constellate/logs", new LinuxPlatform(Host("state")).LogFolder);
        // Windows joins with System.IO.Path, which reads Windows paths only on Windows.
        if (OperatingSystem.IsWindows())
            Assert.Equal(@"C:\Users\ada\AppData\Local\Constellate\logs",
                new WindowsPlatform(new PlatformHost { AppDataFolder = @"C:\Users\ada\AppData\Local", ProfileFolder = @"C:\Users\ada" }).LogFolder);
        // This machine's folder is the one its platform names.
        var expected = OperatingSystem.IsWindows() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Constellate", "logs")
            : OperatingSystem.IsMacOS() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Logs", "Constellate")
            : null;
        if (expected is not null) Assert.Equal(expected, Platform.Current.LogFolder);
        Assert.Equal(Platform.Current.LogFolder, RunLogFile.ForThisProcess(RunLogLevel.Off).Folder);
    }

    [Fact]
    public void SecretsTheHomeFolderAndTheUsersNameNeverReachTheFile()
    {
        var environment = new Hashtable
        {
            ["ANTHROPIC_API_KEY"] = "sk-ant-api03-ABCDEFGHIJKLMNOP", ["CONSTELLATE_GITHUB_READ_TOKEN"] = "ghp_1234567890abcdef",
            ["SHORT_TOKEN"] = "abc", ["PATH"] = "/usr/bin:/bin:/a/long/path/that/is/not/secret", ["SESSIONNAME"] = "Console"
        };
        var secrets = RunLogScrubber.SecretValues(environment).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "ghp_1234567890abcdef", "sk-ant-api03-ABCDEFGHIJKLMNOP" }, secrets);
        var scrubber = new RunLogScrubber(@"C:\Users\ada", "ada", StringComparison.OrdinalIgnoreCase, secrets);
        scrubber.Add("0123456789ABCDEF0123");
        scrubber.Add("short");
        Assert.Equal(@"~\AppData\Local\Constellate\logs", scrubber.Scrub(@"C:\Users\ada\AppData\Local\Constellate\logs"));
        Assert.Equal("~/AppData and ~", scrubber.Scrub("c:/users/ADA/AppData and C:\\Users\\ada"));
        Assert.Equal(@"the adapter in ~\x, not in D:\adapters", scrubber.Scrub(@"the adapter in C:\Users\ada\x, not in D:\adapters"));
        Assert.Equal("[user] said hello to the adapter", scrubber.Scrub("Ada said hello to the adapter"));
        Assert.Equal("Bearer [redacted] and [redacted] and [redacted]", scrubber.Scrub("Bearer sk-ant-api03-ABCDEFGHIJKLMNOP and ghp_1234567890abcdef and 0123456789ABCDEF0123"));
        Assert.Equal("short stays", scrubber.Scrub("short stays"));
        // Another account's folder, or Windows' short name of this one, carries no name either.
        Assert.Equal(@"C:\Users\[user]\AppData\Local\Temp", scrubber.Scrub(@"C:\Users\RUNNER~1\AppData\Local\Temp"));
        Assert.Equal("/Users/[user]/work and /home/[user]/x and /Users/Shared/y", scrubber.Scrub("/Users/runner/work and /home/someone/x and /Users/Shared/y"));

        using var folder = new Folder();
        using var log = new RunLogFile(folder.Root, RunLogLevel.Info, scrubber, Start, 4242, clock: () => Start);
        log.Write(RunLogLevel.Error, "app", "unhandled", @"At C:\Users\ada\x with sk-ant-api03-ABCDEFGHIJKLMNOP",
            Data(("path", @"C:\Users\ada\.constellate"), ("who", "ada")), new InvalidOperationException("token ghp_1234567890abcdef for ada"));
        var text = string.Join('\n', log.ReadLines());
        Assert.DoesNotContain("sk-ant", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ghp_", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ada", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[redacted]", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRunSummaryHoldsTheStartLinesAndTheLastWarningsAndErrors()
    {
        using var folder = new Folder();
        using var log = folder.Log(RunLogLevel.Info);
        log.Write(RunLogLevel.Info, "app", "start", "Constellate started.", Data(("version", "0.1.0")));
        log.Write(RunLogLevel.Info, "app", "start.platform", "The platform layer chose macOS.");
        log.Write(RunLogLevel.Warn, "relate", "exited", "An early warning that falls out of the tail.");
        for (var index = 0; index < 250; index++) log.Write(RunLogLevel.Info, "session", "noise", "noise");
        log.Write(RunLogLevel.Error, "relate", "start-failed", "Relate did not become ready.", Data(("port", 1234), ("ms", 15000)),
            new InvalidOperationException("Relate exited during startup."));
        var lines = log.ReadLines();
        var summary = RunLogSummary.Text(lines, Path.GetFileName(log.Path));
        Assert.StartsWith("Constellate run summary · constellate-20261207-101112-4242.jsonl · 254 lines", summary, StringComparison.Ordinal);
        Assert.Contains("app/start  Constellate started.  version=0.1.0", summary, StringComparison.Ordinal);
        Assert.Contains("app/start.platform", summary, StringComparison.Ordinal);
        Assert.Contains("ERROR relate/start-failed  Relate did not become ready.  port=1234 exception=System.InvalidOperationException", summary, StringComparison.Ordinal);
        Assert.Contains("(15000 ms)", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("early warning", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("noise", summary, StringComparison.Ordinal);
        Assert.Equal("relate/start-failed: Relate did not become ready. (System.InvalidOperationException)", RunLogSummary.LastProblem(lines));
        Assert.Null(RunLogSummary.LastProblem(lines[..2]));
    }

    /// <summary>
    /// The app a test starts as a child (here with arguments it refuses, as LiveLaunchTests and RuntimeTests do) writes no run
    /// log into the real log folder and rotates nothing there: a child's stop line with exit code 1 would otherwise be read by the
    /// Mac run's summary as a failed run, and twenty such children would rotate the owner's own logs away.
    /// </summary>
    [Fact]
    public async Task TheAppStartedAsATestsChildLeavesTheRealLogFolderAsItWas()
    {
        var existed = Directory.Exists(Platform.Current.LogFolder);
        var before = AppChild.RealLogFolder();
        var start = AppChild.StartInfo("dotnet", ["--verify-replay", "--moment", "99"]);
        Assert.Equal("off", start.Environment[RunLog.LevelVariable]);
        using var process = System.Diagnostics.Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        try { await process.WaitForExitAsync(TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(45), TestContext.Current.CancellationToken); }
        finally { if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(TestContext.Current.CancellationToken); } }
        Assert.Equal(1, process.ExitCode);
        Assert.Contains("--moment requires Waiting, Impact or Passing", await error, StringComparison.Ordinal);
        Assert.Empty(await output);
        AppChild.AssertLeftTheRealLogFolderAlone(process.Id, before);
        // A folder that was not there is still not there, unless another run (not this child) wrote a log meanwhile.
        if (!existed && AppChild.RealLogFolder().Length == 0) Assert.False(Directory.Exists(Platform.Current.LogFolder));
    }

    /// <summary>No test starts the app as a process except through <see cref="AppChild"/>, which turns its run log off.</summary>
    [Fact]
    public void EveryTestThatStartsTheAppAsAProcessStartsItThroughAppChild()
    {
        var folder = Path.Combine(PlatformArchitectureTests.RepositoryRoot(), "tests", "Constellate.App.Tests");
        var startsTheApp = new Regex(@"typeof\(Program\)\.Assembly\.Location|Constellate\.App\.(dll|exe)", RegexOptions.CultureInvariant);
        var offenders = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal) &&
                !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) &&
                Path.GetFileName(file) != "AppChild.cs" && startsTheApp.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(folder, file)).ToArray();
        Assert.Empty(offenders);
        Assert.Matches(startsTheApp, File.ReadAllText(Path.Combine(folder, "AppChild.cs")));
    }

    private static string Event(string line)
    {
        using var json = JsonDocument.Parse(line);
        return json.RootElement.GetProperty("evt").GetString()!;
    }

    internal static KeyValuePair<string, object?>[] Data(params (string Key, object? Value)[] entries) =>
        entries.Select(entry => KeyValuePair.Create(entry.Key, entry.Value)).ToArray();

    internal sealed class Folder : IDisposable
    {
        internal string Root { get; } = Directory.CreateTempSubdirectory("constellate-runlog-").FullName;

        internal RunLogFile Log(RunLogLevel level, long cap = RunLogFile.CapBytes) =>
            new(Root, level, new RunLogScrubber(null, null, StringComparison.Ordinal), Start, 4242, clock: () => Start, cap: cap);

        public void Dispose()
        {
            try { Directory.Delete(Root, recursive: true); }
            catch (IOException) { }
        }
    }
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class RunLogProcessCollection
{
    internal const string Name = "The run log installed for the process";
}

/// <summary>
/// The run log installed for the whole process, as the app installs it. These tests run alone (no other test writes into the
/// log they read) and restore the process's state after each one.
/// </summary>
[Collection(RunLogProcessCollection.Name)]
public sealed class RunLogProcessTests(ITestOutputHelper output)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [AvaloniaFact]
    public async Task UnhandledExceptionsFromTheUiThreadTasksAndTheProcessAreWrittenWithTypeMessageAndStack()
    {
        using var folder = new RunLogTests.Folder();
        var settings = new AppSettings(null, _ => null);
        using var run = AppRunLog.Start(settings, "test", Real(folder.Root), _ => null);
        AppRunLog.HookDesktop();

        // The UI thread: the app's own handler only writes; this test's handler keeps the test process alive.
        Avalonia.Threading.DispatcherUnhandledExceptionEventHandler keep = (_, e) => e.Handled = true;
        Dispatcher.UIThread.UnhandledException += keep;
        try
        {
            Dispatcher.UIThread.Post(() => throw new InvalidOperationException("probe from the UI thread"));
            Dispatcher.UIThread.RunJobs();
        }
        finally { Dispatcher.UIThread.UnhandledException -= keep; }

        // A task whose exception nobody observed.
        await LoseAFaultedTaskAsync();
        for (var attempt = 0; attempt < 40 && !(Text(run).Contains("probe from a task", StringComparison.Ordinal) &&
                 Text(run).Contains("probe from the UI thread", StringComparison.Ordinal)); attempt++)
        {
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            await Task.Delay(50, Ct);
        }

        // The process: AppDomain's handler cannot be raised by a test; it is the same method the hook calls.
        try { throw new NotSupportedException("probe from the process"); }
        catch (NotSupportedException error) { AppRunLog.Unhandled("AppDomain", error, terminating: true); }

        var events = Lines(run).Where(line => line.GetProperty("evt").GetString() == "unhandled").ToArray();
        // Another test's task may also be collected here: each probe is found by its own words.
        foreach (var line in events) output.WriteLine(line.GetRawText());
        JsonElement Probe(string words) => Assert.Single(events, line => line.GetRawText().Contains(words, StringComparison.Ordinal));
        // The UI thread's job: the dispatcher's event reports it, and the headless test platform may also keep a posted job's
        // exception in its task, which the task scheduler's event then reports (on this Windows machine, 7 December, both did).
        // Each hook that saw it writes it once, with its type and words.
        var ui = events.Where(line => line.GetRawText().Contains("probe from the UI thread", StringComparison.Ordinal)).ToArray();
        Assert.InRange(ui.Length, 1, 2);
        var sources = ui.Select(line => line.GetProperty("data").GetProperty("source").GetString()).ToArray();
        Assert.Equal(sources.Length, sources.Distinct().Count());
        Assert.All(sources, source => Assert.Contains(source, new[] { "Dispatcher.UnhandledException", "TaskScheduler.UnobservedTaskException" }));
        Assert.All(ui, line => Assert.Contains("System.InvalidOperationException", line.GetRawText(), StringComparison.Ordinal));
        var task = Probe("probe from a task");
        Assert.Equal(("TaskScheduler.UnobservedTaskException", "System.AggregateException", "System.IO.InvalidDataException: probe from a task"),
            (task.GetProperty("data").GetProperty("source").GetString(), Exception(task).Type, task.GetProperty("data").GetProperty("inner").GetString()));
        var process = Probe("probe from the process");
        Assert.Equal(("AppDomain", "System.NotSupportedException", "probe from the process"),
            (process.GetProperty("data").GetProperty("source").GetString(), Exception(process).Type, Exception(process).Message));
        Assert.True(process.GetProperty("data").GetProperty("terminating").GetBoolean());
        Assert.Contains(nameof(UnhandledExceptionsFromTheUiThreadTasksAndTheProcessAreWrittenWithTypeMessageAndStack),
            process.GetProperty("data").GetProperty("stack").GetString(), StringComparison.Ordinal);
        Assert.All(events, line => Assert.Equal("error", line.GetProperty("lvl").GetString()));
        // A terminating exception writes the stop line with its reason.
        Assert.Equal("unhandled exception", Lines(run).Last(line => line.GetProperty("evt").GetString() == "stop").GetProperty("data").GetProperty("reason").GetString());
    }

    [Fact]
    public void TheLogNeverThrowsIntoItsCallerAndALineAfterAFailureIsStillWritten()
    {
        using var folder = new RunLogTests.Folder();
        using var run = AppRunLog.Start(new AppSettings(null, _ => null), "test", Real(folder.Root), _ => null);
        // A lone surrogate, an object whose ToString throws, a disposed file: each is the caller's line lost at most.
        RunLog.Info("test", "surrogate", "half a character: \uD800", ("value", "\uDC00 alone"));
        RunLog.Info("test", "throwing", "a value that cannot be written", ("value", new Throwing()));
        RunLog.Info("test", "after", "still written");
        Assert.Contains(run.File.ReadLines(), line => line.Contains("\"evt\":\"after\"", StringComparison.Ordinal));
        run.File.Dispose();
        RunLog.Error("test", "disposed", "after the file closed", new InvalidOperationException("x"));
    }

    private sealed class Throwing
    {
        public override string ToString() => throw new InvalidOperationException("no text");
    }

    /// <summary>Every byte a run log could reach, locked by a second handle.</summary>
    private const long Locked = 1L << 40;

    private const string LockOnlyOnWindows =
        "A byte-range lock that makes another handle's writes fail is Windows'; FileStream.Lock is advisory on Linux and unsupported on macOS.";

    /// <summary>
    /// A second handle byte-range-locks the run log, so every write and the final flush fail: each line is lost, Write and
    /// Dispose return normally, and the app's exit code is the one it has with a log that works.
    /// </summary>
    [Fact]
    public void AFileAnotherHandleLockedLosesItsLinesAndNeitherWritingClosingNorTheExitCodeChanges()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), LockOnlyOnWindows);
        using var folder = new RunLogTests.Folder();
        string Sub(string name) => Directory.CreateDirectory(Path.Combine(folder.Root, name)).FullName;

        // The file alone: a line is buffered, the lock is taken, and a warning (flushed at once) and the close both fail.
        var file = Real(Sub("file"));
        file.Write(RunLogLevel.Info, "app", "start", "Constellate started.");
        using (var holder = new FileStream(file.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete))
        {
            holder.Lock(0, Locked);
            file.Write(RunLogLevel.Error, "relate", "start-failed", "Relate did not become ready.", null, new InvalidOperationException("probe"));
            file.Write(RunLogLevel.Info, "test", "after", "lost as well");
            file.Flush();
            file.Dispose();
            file.Dispose();
            holder.Unlock(0, Locked);
        }
        // Nothing reached the disk: the lock really made the writes fail, and the handle was closed all the same.
        Assert.Equal(0, new FileInfo(file.Path).Length);
        File.Delete(file.Path);

        // The app: the same arguments with a log that works, then with a log another handle has locked from its first byte.
        string[] args = ["--verify-replay", "--moment", "99"];
        var working = Program.RunLogged(args, new AppSettings(null, _ => null), Real(Sub("working")), _ => null);
        Assert.Equal(1, working);
        var locked = Real(Sub("locked"));
        using (var holder = new FileStream(locked.Path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete))
        {
            holder.Lock(0, Locked);
            Assert.Equal(working, Program.RunLogged(args, new AppSettings(null, _ => null), locked, _ => null));
            holder.Unlock(0, Locked);
        }
        Assert.Equal(0, new FileInfo(locked.Path).Length);
        Assert.Null(RunLog.Current);
    }

    /// <summary>The Relate binary's line names the manifest's version as "pinned": it is not the binary's own --version, which
    /// env.txt runs. A copy of the pinned binary is checked, so its path is new to this process and its line is written here.</summary>
    [Fact]
    public async Task TheRelateBinaryLineNamesTheManifestsVersionAsPinned()
    {
        using var folder = new RunLogTests.Folder();
        using var run = AppRunLog.Start(new AppSettings(null, _ => null), "test", Real(folder.Root), _ => null);
        var pinned = ReplayBinary.Resolve(null);
        var copy = Path.Combine(folder.Root, Path.GetFileName(pinned));
        File.Copy(pinned, copy);
        await Constellate.Store.Relate.RelateProcess.VerifyBinaryAsync(copy, Ct);
        var binary = Assert.Single(run.File.ReadLines().Select(line => JsonDocument.Parse(line).RootElement),
            line => line.GetProperty("area").GetString() == "relate" && line.GetProperty("evt").GetString() == "binary").GetProperty("data");
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(PlatformArchitectureTests.RepositoryRoot(), "tools", "relate", "releases.json")));
        Assert.Equal(("yes", manifest.RootElement.GetProperty("version").GetString(), false),
            (binary.GetProperty("matchesPin").GetString(), binary.GetProperty("pinned").GetString(), binary.TryGetProperty("version", out _)));
    }

    /// <summary>The smoke test writes result.txt even when the run log cannot be read, and says so in it.</summary>
    [Fact]
    public void ASmokeResultIsWrittenEvenWhenTheRunLogCannotBeRead()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), LockOnlyOnWindows);
        using var folder = new RunLogTests.Folder();
        var smokeFolder = Path.Combine(folder.Root, "smoke");
        using (var run = AppRunLog.Start(new AppSettings(null, _ => null), "smoke-test", Real(folder.Root), _ => null))
        {
            RunLog.Error("relate", "start-failed", "Relate did not become ready.", null, ("port", 1));
            using var holder = new FileStream(run.File.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);
            holder.Lock(0, Locked);
            Assert.Equal(1, new SmokeTest(smokeFolder).Fail("the first screen did not appear within 100 s; no window was shown"));
            holder.Unlock(0, Locked);
        }
        Assert.Equal("FAIL the first screen did not appear within 100 s; no window was shown; the run log could not be read (IOException)",
            File.ReadAllText(Path.Combine(smokeFolder, SmokeTest.ResultFile)).TrimEnd());
    }

    /// <summary>
    /// Every secret the app mints (a coding scope's, its observer's, the check recorder's, the hand-over's) is registered with
    /// the run log as it is made, so a line that carried one would carry [redacted]; and the app mints none another way.
    /// </summary>
    [Fact]
    public void EverySecretTheAppMintsIsRegisteredSoNoLineHoldsIt()
    {
        using var folder = new RunLogTests.Folder();
        using var run = AppRunLog.Start(new AppSettings(null, _ => null), "test", Real(folder.Root), _ => null);
        var minted = MintedSecret.New();
        var scope = new LiveCodingScope(Constellate.Recorder.Ahp.CodingRole.Importer, "session:probe", "coding:probe", MintedSecret.New(), HarnessId.ClaudeCode, "task-probe");
        Assert.NotEqual(scope.Secret, scope.ObserverSecret);
        RunLog.Info("test", "secrets", "minted " + minted, ("scope", scope.Secret), ("observer", "Bearer " + scope.ObserverSecret));
        var line = Assert.Single(run.File.ReadLines(), text => text.Contains("\"evt\":\"secrets\"", StringComparison.Ordinal));
        foreach (var secret in new[] { minted, scope.Secret, scope.ObserverSecret }) Assert.DoesNotContain(secret, line, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(3, Regex.Matches(line, Regex.Escape(RunLogScrubber.Redacted)).Count);

        // The app makes its secrets only through MintedSecret. The cohort control's nonce is not a credential: the person running
        // the cohort copies it from a request file into the command file, so it is meant to be read.
        var app = Path.Combine(PlatformArchitectureTests.RepositoryRoot(), "src", "Constellate.App");
        var elsewhere = Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories)
            .Where(file => Path.GetFileName(file) is not ("MintedSecret.cs" or "LiveCohortControl.cs") &&
                !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) &&
                File.ReadAllText(file).Contains("RandomNumberGenerator", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(app, file)).ToArray();
        Assert.Empty(elsewhere);
    }

    [AvaloniaFact]
    public async Task TheSmokeTestKeepsTheRunLogBesideItsResultAndAFailureNamesTheLastProblem()
    {
        using var folder = new RunLogTests.Folder();
        using var run = AppRunLog.Start(new AppSettings(null, _ => null), "smoke-test", Real(folder.Root), _ => null);
        var smokeFolder = Path.Combine(folder.Root, "smoke");
        var diagnostics = SmokeTest.Diagnostics(Platform.Current, null, AppContext.BaseDirectory, run.File.Path);
        Assert.Contains("Run log        " + run.File.Path, diagnostics, StringComparison.Ordinal);
        Assert.Contains("Run log        not written in this run", SmokeTest.Diagnostics(Platform.Current, null, AppContext.BaseDirectory), StringComparison.Ordinal);

        RunLog.Error("relate", "start-failed", "Relate did not become ready.", new InvalidOperationException("Relate exited during startup."), ("port", 1));
        var smoke = new SmokeTest(smokeFolder);
        Assert.Equal(1, smoke.Fail("the first screen did not appear within 100 s; no window was shown"));
        Assert.Equal("FAIL the first screen did not appear within 100 s; no window was shown; the run log's last warning or error: " +
            "relate/start-failed: Relate did not become ready. (System.InvalidOperationException)",
            File.ReadAllText(Path.Combine(smokeFolder, SmokeTest.ResultFile)).TrimEnd());
        var kept = File.ReadAllLines(Path.Combine(smokeFolder, SmokeTest.RunLogFile));
        Assert.Contains(kept, line => line.Contains("\"evt\":\"start\"", StringComparison.Ordinal));
        Assert.Contains(kept, line => line.Contains("\"area\":\"smoke\",\"evt\":\"result\"", StringComparison.Ordinal));

        // At the very end the copy is taken again, so it holds the stop line too.
        run.Stop(1, "ended with a failure");
        Assert.True(smoke.KeepRunLog());
        Assert.Contains("\"evt\":\"stop\"", File.ReadAllLines(Path.Combine(smokeFolder, SmokeTest.RunLogFile))[^1], StringComparison.Ordinal);
        await Task.CompletedTask;
    }

    [AvaloniaFact]
    public void TheDiagnosticsGroupTurnsTheLogOffAndOnOpensItsFolderAndCopiesARunSummary()
    {
        using var folder = new RunLogTests.Folder();
        var settings = new AppSettings(null, _ => null);
        using var run = AppRunLog.Start(settings, "test", Real(folder.Root), _ => null);
        AppRunLog.HookDesktop();
        var window = new MainWindow(new ReplayController(ReplayTests.Story()), null, settings);
        window.Show();
        try
        {
            AppSettingsTests.Settle();
            AppSettingsTests.Click(AppSettingsTests.Find<Button>(window, "SettingsButton"));
            var panel = AppSettingsTests.Find<SettingsPanel>(window, "SettingsPanel");
            Assert.Contains("DIAGNOSTICS", panel.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text));
            Assert.Equal("This run's log: " + Path.GetFileName(run.File.Path) + " in " + folder.Root + ".",
                AppSettingsTests.Find<TextBlock>(window, "SettingsDiagnosticsNote").Text);
            Assert.True(AppSettingsTests.Find<ToggleSwitch>(window, "SettingToggle:" + SettingsCatalog.WriteRunLog).IsChecked);

            // Copy a run summary: the start lines and the warnings and errors, as text.
            RunLog.Warn("relate", "exited", "Relate exited while the app still used it.", ("exitCode", 2));
            AppSettingsTests.Click(AppSettingsTests.Find<Button>(window, "CopyRunSummary"));
            AppSettingsTests.Settle();
            var summary = panel.LastCopiedSummary!;
            Assert.StartsWith("Constellate run summary · " + Path.GetFileName(run.File.Path), summary, StringComparison.Ordinal);
            Assert.Contains("app/start  Constellate started.", summary, StringComparison.Ordinal);
            Assert.Contains("WARN  relate/exited  Relate exited while the app still used it.  exitCode=2", summary, StringComparison.Ordinal);
            Assert.StartsWith("Copied a run summary of ", AppSettingsTests.Find<TextBlock>(window, "SettingsDiagnosticsNote").Text, StringComparison.Ordinal);
            // Open the log folder asks the system's launcher; headless there is none to say yes, and the note names the folder.
            AppSettingsTests.Click(AppSettingsTests.Find<Button>(window, "OpenLogFolder"));
            AppSettingsTests.Settle();
            Assert.Contains(folder.Root, AppSettingsTests.Find<TextBlock>(window, "SettingsDiagnosticsNote").Text, StringComparison.Ordinal);

            // Off in the panel: one line says so, then nothing; on again: the start lines again. Each change is a settings line.
            AppSettingsTests.Find<ToggleSwitch>(window, "SettingToggle:" + SettingsCatalog.WriteRunLog).IsChecked = false;
            AppSettingsTests.Settle();
            Assert.Equal(RunLogLevel.Off, run.File.Level);
            RunLog.Error("test", "while-off", "not written", null);
            AppSettingsTests.Find<ToggleSwitch>(window, "SettingToggle:" + SettingsCatalog.WriteRunLog).IsChecked = true;
            AppSettingsTests.Settle();
            Assert.Equal(RunLogLevel.Info, run.File.Level);
            var events = run.File.ReadLines().Select(line => JsonDocument.Parse(line).RootElement).ToArray();
            var names = events.Select(line => line.GetProperty("area").GetString() + "/" + line.GetProperty("evt").GetString()).ToArray();
            Assert.DoesNotContain("test/while-off", names);
            var off = Array.IndexOf(names, "app/log-off");
            Assert.Equal("settings/changed", names[off - 1]);
            Assert.Equal(new[] { "app/log-on", "app/start", "app/start.platform", "app/start.environment" }, names[(off + 1)..(off + 5)]);
            Assert.Equal(("diagnostics.run-log", "off"), (events[off - 1].GetProperty("data").GetProperty("key").GetString(),
                events[off - 1].GetProperty("data").GetProperty("value").GetString()));
            // The window that opened is in the log with its size and its screen.
            var opened = events.First(line => line.GetProperty("area").GetString() == "window" && line.GetProperty("evt").GetString() == "opened");
            Assert.Equal("MainWindow", opened.GetProperty("data").GetProperty("window").GetString());
            Assert.Matches(new Regex(@"^\d+x\d+$"), opened.GetProperty("data").GetProperty("size").GetString());
        }
        finally { window.Close(); AppSettingsTests.Settle(); }
    }

    /// <summary>
    /// A headless live run with the controlled Claude Code child: a brief, a reply, a follow-up in the chat, a rule proposed and
    /// approved in the composer with the owner's exact sentence, a setting changed, the session ended, all while a token-like
    /// value is in the environment. The run log holds what happened and none of those words, the token, the user's name or the
    /// home folder.
    /// </summary>
    [AvaloniaFact]
    public async Task ALiveRunsLogHoldsWhatHappenedAndNeverTheWordsTheTokenTheUserOrTheHome()
    {
        const string Token = "CONSTELLATE_RUNLOG_PROBE_TOKEN";
        const string TokenValue = "probe-token-7f3c9a1e5b2d4c6f8e0a";
        const string RuleKey = "project.database";
        const string RuleSaid = "Proposed: the ledger lives in Relate alone.";
        const string RuleApproved = "Approved words: Relate is the only database, quartz-lantern.";
        const string Brief = "Brief words: build the cooking page, saffron-meridian.\nWrite the plan in PLAN.md first.";
        const string ChatWords = "Chat words: and the tests too, cobalt-harbour.";
        var previous = Environment.GetEnvironmentVariable(Token);
        Environment.SetEnvironmentVariable(Token, TokenValue);
        using var folder = new RunLogTests.Folder();
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        WalkthroughEndToEndTests.Walk? walk = null;
        RunLogFile file;
        try
        {
            // As the app does it: the log is installed first, with this process's scrubber, while the token is in the environment.
            var settings = new AppSettings(null, _ => null);
            using (var run = AppRunLog.Start(settings, "live", Real(folder.Root), Environment.GetEnvironmentVariable))
            {
                file = run.File;
                AppRunLog.HookDesktop();
                var script = new WalkthroughEndToEndTests.Script(Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder));
                var first = WorkspaceSelection.New(paths.Root, "runlog-probe");
                var options = paths.Options with
                {
                    Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable,
                    HomeRoot = Path.Combine(paths.Root, "profile", ".constellate", "home"), WorkspacePath = first.Checkout, DesktopSelection = first
                };
                walk = await WalkthroughEndToEndTests.Walk.OpenAsync(output, options, script, controlled: true);
                script.Reset();
                script.SkipLookup(1);
                script.Calls(1, new { name = "propose_revision", arguments = new { key = RuleKey, text = RuleSaid, evidence = Array.Empty<object>(), kind = "rule" } });
                var session = await walk.StartSessionAsync(Brief, keepChat: true);
                await walk.SendAsync(session, ChatWords);
                await walk.ApproveAsync(RuleKey, RuleApproved, "Approve rule");
                settings.Set(SettingsCatalog.LessMotion, "on");
                await walk.EndAsync(session);
                await walk.DisposeAsync();
                walk = null;
                run.Stop(0, "ended normally");
            }
            var text = File.ReadAllText(file.Path);
            output.WriteLine(text);
            var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => JsonDocument.Parse(line).RootElement).ToArray();
            var names = lines.Select(line => line.GetProperty("area").GetString() + "/" + line.GetProperty("evt").GetString()).ToArray();

            // What happened is there, in order, with its durations.
            foreach (var expected in new[] { "app/start", "app/start.platform", "app/start.environment", "workspace/opening", "relate/start",
                         "relate/ready", "store/opened", "host/started", "workspace/opened", "window/opened", "session/started",
                         "settings/changed", "session/ended", "app/stop" })
                Assert.Contains(expected, names);
            Assert.True(Array.IndexOf(names, "relate/ready") < Array.IndexOf(names, "workspace/opened"));
            Assert.True(Array.IndexOf(names, "session/started") < Array.LastIndexOf(names, "session/ended"));
            Assert.True(lines.First(line => line.GetProperty("evt").GetString() == "ready").GetProperty("ms").GetDouble() > 0);
            Assert.Equal("runlog-probe", lines.First(line => line.GetProperty("evt").GetString() == "opened" &&
                line.GetProperty("area").GetString() == "workspace").GetProperty("data").GetProperty("folder").GetString());
            var ended = lines.Last(line => line.GetProperty("area").GetString() == "session" && line.GetProperty("evt").GetString() == "ended");
            Assert.Equal(2, ended.GetProperty("data").GetProperty("turns").GetInt32());
            // The session's limits (8 December): the Sessions settings' defaults; the owner ended it, so neither limit was reached.
            var started = lines.First(line => line.GetProperty("area").GetString() == "session" && line.GetProperty("evt").GetString() == "started");
            Assert.Equal((15d, 120d), (started.GetProperty("data").GetProperty("idleMinutes").GetDouble(),
                started.GetProperty("data").GetProperty("longestMinutes").GetDouble()));
            Assert.Equal("none", ended.GetProperty("data").GetProperty("timeLimit").GetString());
            Assert.Equal(2, lines.First(line => line.GetProperty("area").GetString() == "store").GetProperty("data").GetProperty("schemaNow").GetInt32());
            // The token's variable is named as set, never with its value.
            Assert.Equal("set", lines.First(line => line.GetProperty("evt").GetString() == "start.environment").GetProperty("data").GetProperty(Token).GetString());

            // What never is.
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var never in new[] { RuleSaid, RuleApproved, "quartz-lantern", "saffron-meridian", "cobalt-harbour", Brief.Split('\n')[0], ChatWords,
                         TokenValue, home, home.Replace('\\', '/'), home.Replace(@"\", @"\\") })
                Assert.DoesNotContain(never, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotMatch(new Regex(@"(?<![A-Za-z0-9])" + Regex.Escape(Environment.UserName) + @"(?![A-Za-z0-9])", RegexOptions.IgnoreCase), text);
            // A token the host minted for the session is never written either: nothing that looks like one is.
            Assert.DoesNotMatch(new Regex("[0-9A-F]{64}"), text.ToUpperInvariant().Replace(Hash(file), "", StringComparison.Ordinal));
        }
        finally
        {
            if (walk is not null) await walk.DisposeAsync();
            Environment.SetEnvironmentVariable(Token, previous);
        }

        // The Relate binary's SHA-256 is the one 64-digit value the log may hold; it is not a secret.
        static string Hash(RunLogFile log) => File.ReadAllLines(log.Path).Select(line => JsonDocument.Parse(line).RootElement)
            .Where(line => line.GetProperty("evt").GetString() == "binary").Select(line => line.GetProperty("data").GetProperty("sha256").GetString()!.ToUpperInvariant())
            .FirstOrDefault() ?? "no binary line";
    }

    /// <summary>
    /// The fresh-install walkthrough's run log said nothing when a chat locked (8 December, finding 4). A message whose process
    /// ends before its result is now a warning, with the session, the message's identity, who sent it and the reason, never its
    /// words; and a kept chat that cannot be continued is one too.
    /// </summary>
    [AvaloniaFact]
    public async Task AMessageLeftWithoutAResultAndAHeldChatAreWarningsWithTheSessionAndTheReasonNeverTheWords()
    {
        const string Brief = "Brief words: a plan first, cedar-orbit.";
        const string Words = "Unanswered words, amber-lighthouse: look it up with this exact input: {\"key\":\"nothing.here\"}";
        const string Late = "Late words, slate-harbour.";
        using var folder = new RunLogTests.Folder();
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        WalkthroughEndToEndTests.Walk? walk = null;
        RunLogFile file;
        string session;
        Guid message;
        try
        {
            var settings = new AppSettings(null, _ => null);
            using (var run = AppRunLog.Start(settings, "live", Real(folder.Root), _ => null))
            {
                file = run.File;
                AppRunLog.HookDesktop();
                var script = new WalkthroughEndToEndTests.Script(Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder));
                var first = WorkspaceSelection.New(paths.Root, "runlog-unanswered");
                var options = paths.Options with
                {
                    Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable,
                    HomeRoot = Path.Combine(paths.Root, "profile", ".constellate", "home"), WorkspacePath = first.Checkout, DesktopSelection = first
                };
                walk = await WalkthroughEndToEndTests.Walk.OpenAsync(output, options, script, controlled: true);
                script.Reset();
                var started = await walk.StartSessionAsync(Brief, keepChat: true);
                session = started.Id;
                File.WriteAllText(Path.Combine(script.Folder, ControlledOwnedClaudeChild.ToolFramesFile), "");
                File.WriteAllText(Path.Combine(script.Folder, ControlledOwnedClaudeChild.HoldToolFile(2)), "");
                walk.Inspect(started);
                walk.Click("OpenConversationSession");
                WalkthroughEndToEndTests.Walk.Find<TextBox>(walk.Window, "OwnedFollowUpInput").Text = Words;
                walk.Settle();
                walk.Click("SendOwnedFollowUp");
                await walk.UntilAsync(() => walk.Controller.Scene.SessionCommandFacts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho),
                    "the message was echoed");
                message = Assert.Single(walk.Controller.Scene.SessionCommands.Values).Id;
                // The process exits in the middle of the turn.
                File.WriteAllText(Path.Combine(script.Folder, ControlledOwnedClaudeChild.ExitToolFile(2)), "");
                await walk.UntilAsync(() => walk.Controller.Scene.SessionCommandFacts.Any(fact => fact.Fact == SessionCommandEvent.ProcessEnded) &&
                    walk.Owner.ChatResume(walk.Controller.Scene.Sessions[session])?.State == ChatResumeState.Available, "the message's end was recorded");

                // A request saved after that exit holds the chat; the log says so once, however often the window asks.
                var host = (Constellate.Mind.Host.MindHost)typeof(LiveWorkspaceSession)
                    .GetField("host", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(walk.Owner)!;
                await host.WorkspaceTasks.SaveSessionCommandAsync(host.WorkspaceTasks.CaptureFollowUp(started.Task!, session, Late), Ct);
                await walk.UntilAsync(() => walk.Controller.Scene.SessionCommands.Count == 2, "the late request was recorded");
                for (var ask = 0; ask < 3; ask++)
                    Assert.Equal(ChatResumeState.Blocked, walk.Owner.ChatResume(walk.Controller.Scene.Sessions[session])?.State);
                await walk.DisposeAsync();
                walk = null;
                run.Stop(0, "ended normally");
            }
            var text = File.ReadAllText(file.Path);
            output.WriteLine(text);
            var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => JsonDocument.Parse(line).RootElement).ToArray();
            var unanswered = Assert.Single(lines, line => line.GetProperty("evt").GetString() == "message-unanswered");
            Assert.Equal(("warn", "session"), (unanswered.GetProperty("lvl").GetString(), unanswered.GetProperty("area").GetString()));
            var data = unanswered.GetProperty("data");
            Assert.Equal((session, message.ToString("D"), "you", SessionCommandEvent.EndedExited, true, true),
                (data.GetProperty("session").GetString(), data.GetProperty("command").GetString(), data.GetProperty("from").GetString(),
                 data.GetProperty("reason").GetString(), data.GetProperty("exitObserved").GetBoolean(), data.GetProperty("outcomeRecorded").GetBoolean()));
            var held = Assert.Single(lines, line => line.GetProperty("evt").GetString() == "chat-blocked");
            Assert.Equal("warn", held.GetProperty("lvl").GetString());
            Assert.Equal((session, "the end of the process it was sent to was not observed"),
                (held.GetProperty("data").GetProperty("session").GetString(), held.GetProperty("data").GetProperty("reason").GetString()));
            foreach (var never in new[] { "amber-lighthouse", "cedar-orbit", "slate-harbour", "nothing.here" })
                Assert.DoesNotContain(never, text, StringComparison.Ordinal);
        }
        finally { if (walk is not null) await walk.DisposeAsync(); }
    }

    /// <summary>
    /// The fresh-install run log logged every window at 3824x984, at a cascade position (8 December, finding 7): Avalonia raises
    /// the opened event as Show begins, before it applies the window's size and place. The line is now written once they are
    /// applied, so a form shown over its window is logged at its own size, centred on that window.
    /// </summary>
    [AvaloniaFact]
    public async Task AWindowIsLoggedAtTheSizeAndPlaceItOpensWithAndTheSessionFormOpensCentredOnItsWindow()
    {
        using var folder = new RunLogTests.Folder();
        var settings = new AppSettings(null, _ => null);
        using var run = AppRunLog.Start(settings, "test", Real(folder.Root), _ => null);
        AppRunLog.HookDesktop();
        var window = new MainWindow(new ReplayController(ReplayTests.Story()), null, settings)
        {
            Width = 1440, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Position = new Avalonia.PixelPoint(300, 120)
        };
        window.Show();
        try
        {
            AppSettingsTests.Settle();
            var form = new Window { Name = "OwnedSessionForm", Width = 540, Height = 700, CanResize = false };
            window.FitDialog(form);
            Assert.Equal(WindowStartupLocation.CenterOwner, form.WindowStartupLocation);
            var shown = form.ShowDialog(window);
            AppSettingsTests.Settle();
            var frame = window.FrameSize ?? window.ClientSize;
            var formFrame = form.FrameSize ?? form.ClientSize;
            Assert.Equal(new Avalonia.Size(540, 700), form.ClientSize);
            var centre = (X: window.Position.X + (int)((frame.Width - formFrame.Width) / 2), Y: window.Position.Y + (int)((frame.Height - formFrame.Height) / 2));
            Assert.InRange(form.Position.X, centre.X - 1, centre.X + 1);
            Assert.InRange(form.Position.Y, centre.Y - 1, centre.Y + 1);
            var opened = Lines(run).Where(line => line.GetProperty("area").GetString() == "window" && line.GetProperty("evt").GetString() == "opened")
                .ToDictionary(line => line.GetProperty("data").GetProperty("window").GetString()!, line => line.GetProperty("data"));
            Assert.Equal("1440x900", opened["MainWindow"].GetProperty("size").GetString());
            Assert.Equal("300,120", opened["MainWindow"].GetProperty("position").GetString());
            Assert.Equal("540x700", opened["OwnedSessionForm"].GetProperty("size").GetString());
            Assert.Equal(form.Position.X + "," + form.Position.Y, opened["OwnedSessionForm"].GetProperty("position").GetString());
            form.Close();
            await shown;
        }
        finally { window.Close(); AppSettingsTests.Settle(); }
    }

    /// <summary>
    /// The opened-window line is posted, so the window may have closed before it is written (8 December, from the first-run check):
    /// a closed window has no platform window left to ask its size, place or screen of. Nothing is written for it, and nothing throws.
    /// </summary>
    [AvaloniaFact]
    public void AWindowClosedBeforeItsOpenedLineIsWrittenWritesNoLineAndThrowsNothing()
    {
        using var folder = new RunLogTests.Folder();
        using var run = AppRunLog.Start(new AppSettings(null, _ => null), "test", Real(folder.Root), _ => null);
        var window = new Window { Name = "ClosedFirst", Width = 320, Height = 200 };
        window.Show();
        AppRunLog.WindowOpened(window);
        window.Close();
        AppSettingsTests.Settle();
        Assert.Null(window.PlatformImpl);
        AppRunLog.WindowOpened(window);
        var opened = Lines(run).Where(line => line.GetProperty("area").GetString() == "window" && line.GetProperty("evt").GetString() == "opened" &&
            line.GetProperty("data").GetProperty("window").GetString() == "ClosedFirst").ToArray();
        // The one line is the one written while the window was open.
        Assert.Single(opened);
    }

    /// <summary>A run log in this test's folder that scrubs as the app's does: this machine's home, user and environment.</summary>
    private static RunLogFile Real(string folder) =>
        new(folder, RunLogLevel.Info, RunLogScrubber.ForThisProcess(Platform.Current), DateTimeOffset.UtcNow, Environment.ProcessId);

    private static async Task LoseAFaultedTaskAsync()
    {
        // The task is created and dropped in a frame of its own, so nothing keeps it alive for the collector.
        await Task.Run(() =>
        {
            var lost = Task.Run(new Action(() => throw new InvalidDataException("probe from a task")));
            ((IAsyncResult)lost).AsyncWaitHandle.WaitOne();
        });
    }

    private static string Text(AppRunLog.Run run) => string.Join("\n", run.File.ReadLines());

    private static JsonElement[] Lines(AppRunLog.Run run) => run.File.ReadLines().Select(line => JsonDocument.Parse(line).RootElement).ToArray();

    private static (string Type, string Message) Exception(JsonElement line) =>
        (line.GetProperty("data").GetProperty("exception").GetString()!, line.GetProperty("data").GetProperty("message").GetString()!);
}
