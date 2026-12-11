using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>
/// The app's part of the run log (docs/cross-platform/diagnostics.md): it opens the file in the platform's log folder at
/// startup, writes the start lines (version, commit, system, runtime, platform, the CONSTELLATE_* switches, the tools found),
/// follows the "Write a run log" setting and CONSTELLATE_LOG, writes every unhandled exception, each window opened and closed
/// with its screen, and the stop line with its reason. What the store, the mind host and the sessions do is written where it
/// happens; nothing here ever reads a rule, a chat, a brief or a file.
/// </summary>
internal static class AppRunLog
{
    /// <summary>The CONSTELLATE_* switches whose values the log may hold: each setting's variable, and the binary and diagnostics
    /// switches. Any other CONSTELLATE_ variable (a token, a connection) is named as set, never with its value.</summary>
    internal static readonly string[] Switches =
    [
        RunLog.LevelVariable, "CONSTELLATE_RELATE_BINARY", "CONSTELLATE_UI_DIAGNOSTICS",
        "CONSTELLATE_SESSION_IDLE_MINUTES", "CONSTELLATE_SESSION_LONGEST_MINUTES", "CONSTELLATE_LESS_MOTION", "CONSTELLATE_DETAIL",
        "CONSTELLATE_MEMORY_LIST"
    ];

    private static int processHooks;
    private static int desktopHooks;
    private static int screensWritten;

    /// <summary>Starts the run log for this process: the file (created by its first line), the start lines and the process-wide
    /// handlers for unhandled exceptions. Dispose the result, after <see cref="Run.Stop"/>, to close the file.</summary>
    internal static Run Start(AppSettings settings, string mode, RunLogFile? file = null, Func<string, string?>? environment = null)
    {
        var read = environment ?? Environment.GetEnvironmentVariable;
        var level = RunLog.ResolveLevel(read(RunLog.LevelVariable), settings.IsOn(SettingsCatalog.WriteRunLog));
        file ??= RunLogFile.ForThisProcess(level);
        file.Level = level;
        var run = new Run(file, RunLog.Install(file), settings, mode, read);
        HookProcess();
        run.WriteStart();
        return run;
    }

    /// <summary>One run's log, from <see cref="Start"/> to its stop line.</summary>
    internal sealed class Run : IDisposable
    {
        private readonly IDisposable installed;
        private readonly AppSettings settings;
        private readonly string mode;
        private bool? gitAnswers;
        private readonly Func<string, string?> environment;
        private readonly long started = Stopwatch.GetTimestamp();
        private int stopped;

        internal Run(RunLogFile file, IDisposable installed, AppSettings settings, string mode, Func<string, string?> environment)
        {
            File = file; this.installed = installed; this.settings = settings; this.mode = mode; this.environment = environment;
            settings.Changed += OnSettingChanged;
        }

        internal RunLogFile File { get; }

        /// <summary>The switch that fixes the level here, when CONSTELLATE_LOG names one.</summary>
        private bool FixedByEnvironment => RunLog.ParseLevel(environment(RunLog.LevelVariable)) is not null;

        internal void WriteStart()
        {
            var assembly = typeof(AppRunLog).Assembly;
            var (version, commit) = VersionAndCommit(assembly);
            RunLog.Info("app", "start", "Constellate started.", ("mode", mode), ("version", version), ("commit", commit),
                ("pid", Environment.ProcessId), ("os", RuntimeInformation.OSDescription), ("osVersion", Environment.OSVersion.VersionString),
                ("osArchitecture", RuntimeInformation.OSArchitecture), ("processArchitecture", RuntimeInformation.ProcessArchitecture),
                ("dotnet", RuntimeInformation.FrameworkDescription), ("runtime", RuntimeInformation.RuntimeIdentifier),
                ("level", RunLogFile.LevelName(File.Level)), ("levelFrom", FixedByEnvironment ? RunLog.LevelVariable : "settings"),
                ("culture", CultureInfo.CurrentCulture.Name));
            var platform = Platform.Current;
            var path = environment("PATH") ?? "";
            RunLog.Info("app", "start.platform", "The platform layer chose " + platform.DisplayName + ".", ("platform", platform.DisplayName),
                ("runtimeKey", platform.RuntimeKey), ("pathNote", platform.EnvironmentNote), ("pathLength", path.Length),
                ("searchFolders", platform.SearchFolders().Count), ("git", platform.FindTool("git") ?? "not found"),
                ("claude", platform.FindTool("claude") ?? "not found"), ("node", platform.FindTool("node") ?? "not found"),
                ("dotnetTool", platform.FindTool("dotnet") ?? "not found"), ("logFolder", File.Folder));
            // "git" above is where Git was found, not whether it works: on a Mac without Apple's Command Line Tools /usr/bin/git is
            // a stub. Live mode needs Git, so a live run asks Git itself (GitCheck); the recorded run does not need it and does not ask.
            // Asked once per run: turning the log back on in Settings writes these lines again without asking Git again.
            if (mode == "live")
            {
                var answers = gitAnswers ??= GitCheck.AnswersAsync().GetAwaiter().GetResult();
                RunLog.Write(answers ? RunLogLevel.Info : RunLogLevel.Warn, "app", "start.git",
                    answers ? "Git answered." : "Git did not answer: live mode needs it.", null, ("answers", answers));
            }
            var named = Environment.GetEnvironmentVariables().Keys.OfType<string>()
                .Where(name => name.StartsWith("CONSTELLATE_", StringComparison.OrdinalIgnoreCase)).Order(StringComparer.Ordinal).ToArray();
            var entries = named.Select(name => (name, (object?)(Switches.Contains(name, StringComparer.OrdinalIgnoreCase) ? environment(name) : "set")))
                .ToArray();
            RunLog.Info("app", "start.environment", named.Length == 0 ? "No CONSTELLATE_ switch is set." : named.Length + " CONSTELLATE_ variables are set.",
                entries);
        }

        /// <summary>Writes the stop line, once: the exit code, why the app ended, and how long it ran.</summary>
        internal void Stop(int exitCode, string reason)
        {
            if (Interlocked.Exchange(ref stopped, 1) != 0) return;
            RunLog.Write(exitCode is 0 or 130 ? RunLogLevel.Info : RunLogLevel.Warn, "app", "stop", "Constellate is ending.", null,
                ("exitCode", exitCode), ("reason", reason), ("ms", RunLog.Since(started)));
            File.Flush();
        }

        private void OnSettingChanged(string? key)
        {
            if (key is not (null or SettingsCatalog.WriteRunLog) || FixedByEnvironment) return;
            var on = settings.IsOn(SettingsCatalog.WriteRunLog);
            if (on == (File.Level != RunLogLevel.Off)) return;
            if (!on)
            {
                RunLog.Info("app", "log-off", "Write a run log was turned off in Settings; nothing more is written in this run.");
                File.Flush();
                File.Level = RunLogLevel.Off;
                return;
            }
            File.Level = RunLogLevel.Info;
            RunLog.Info("app", "log-on", "Write a run log was turned on in Settings.");
            WriteStart();
        }

        public void Dispose()
        {
            settings.Changed -= OnSettingChanged;
            installed.Dispose();
            File.Dispose();
        }
    }

    /// <summary>The run mode a command line asks for, for the start line: never the arguments themselves.</summary>
    internal static string ModeOf(IReadOnlyList<string> args) =>
        args.Contains(SmokeTest.Flag) ? "smoke-test" :
        args.Contains("--verify-replay") ? "verify-replay" :
        args.Contains("--run-live-cohort") ? "live-cohort" :
        args.Contains("--verify-live-startup") ? "verify-live-startup" :
        args.Contains("--live") ? "live" :
        args.Contains("--recording") || args.Contains("--replay") ? "replay" : "desktop";

    /// <summary>The informational version, split at "+" into the version and the Git commit the SDK stamped, when it did.</summary>
    internal static (string Version, string Commit) VersionAndCommit(Assembly assembly)
    {
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrEmpty(informational)) return (assembly.GetName().Version?.ToString() ?? "not reported", "not reported");
        var plus = informational.IndexOf('+');
        return plus < 0 ? (informational, "not reported") : (informational[..plus], informational[(plus + 1)..]);
    }

    /// <summary>An exception that reached no handler: its type, message and stack, and whether the process ends with it.</summary>
    internal static void Unhandled(string source, Exception? error, bool terminating)
    {
        RunLog.Error("app", "unhandled", "An exception reached no handler (" + source + ").", error ?? new InvalidOperationException("No exception object."),
            ("source", source), ("terminating", terminating));
        if (terminating)
        {
            RunLog.Error("app", "stop", "Constellate is ending because of an unhandled exception.", null, ("reason", "unhandled exception"));
            RunLog.Current?.Flush();
        }
    }

    private static void HookProcess()
    {
        if (Interlocked.Exchange(ref processHooks, 1) != 0) return;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Unhandled("AppDomain", e.ExceptionObject as Exception, e.IsTerminating);
        TaskScheduler.UnobservedTaskException += (_, e) => Unhandled("TaskScheduler.UnobservedTaskException", e.Exception, false);
    }

    /// <summary>The UI thread's unhandled exceptions, and each window opened and closed. Called once Avalonia runs, on its thread.
    /// Nothing here handles an exception: the app behaves as it did, and the log says what happened.</summary>
    internal static void HookDesktop()
    {
        if (Interlocked.Exchange(ref desktopHooks, 1) != 0) return;
        Dispatcher.UIThread.UnhandledException += (_, e) => Unhandled("Dispatcher.UnhandledException", e.Exception, false);
        // Avalonia raises this event as Show begins, before it gives the window its size and its place: at that moment a window on
        // Windows still has the system's default for a new window (three quarters of the screen, at a cascade position), which is
        // what the log once said of every window (8 December). The line is written once Show has applied them.
        Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) => Dispatcher.UIThread.Post(() => WindowOpened(window)),
            RoutingStrategies.Direct | RoutingStrategies.Bubble);
        Window.WindowClosedEvent.AddClassHandler<Window>((window, _) =>
            RunLog.Info("window", "closed", "A window closed.", ("window", WindowName(window)),
                ("size", Size(window.ClientSize.Width, window.ClientSize.Height))), RoutingStrategies.Direct | RoutingStrategies.Bubble);
    }

    /// <summary>The desktop lifetime's own words for why the app is ending.</summary>
    internal static void Attach(IClassicDesktopStyleApplicationLifetime desktop)
    {
        HookDesktop();
        desktop.ShutdownRequested += (_, e) => RunLog.Info("app", "shutdown-requested", "The system or the app asked to quit.",
            ("cancelled", e.Cancel));
        desktop.Exit += (_, e) => RunLog.Info("app", "exit", "The desktop lifetime ended.", ("exitCode", e.ApplicationExitCode));
    }

    internal static void WindowOpened(Window window)
    {
        // The line is posted, so the window may have closed before it is written: a closed window has no platform window to ask
        // its size, place or screen of, and nothing is written for it (8 December).
        if (!RunLog.IsEnabled(RunLogLevel.Info) || window.PlatformImpl is null) return;
        var screens = window.Screens;
        if (Interlocked.Exchange(ref screensWritten, 1) == 0 && screens is not null)
        {
            var all = screens.All;
            RunLog.Info("app", "start.screens", all.Count + " screens.", all.Select((screen, index) => ("screen" + (index + 1),
                (object?)(Size(screen.Bounds.Width, screen.Bounds.Height) + " at " + screen.Bounds.X + "," + screen.Bounds.Y +
                " scale " + screen.Scaling.ToString("0.##", CultureInfo.InvariantCulture) + (screen.IsPrimary ? " primary" : "")))).ToArray());
        }
        var on = screens?.ScreenFromWindow(window);
        RunLog.Info("window", "opened", "A window opened.", ("window", WindowName(window)),
            ("size", Size(window.ClientSize.Width, window.ClientSize.Height)), ("position", window.Position.X + "," + window.Position.Y),
            ("scale", Math.Round(window.RenderScaling, 2)), ("state", window.WindowState),
            ("screen", on is null ? "not reported" : Size(on.Bounds.Width, on.Bounds.Height) + " scale " +
                on.Scaling.ToString("0.##", CultureInfo.InvariantCulture) + (on.IsPrimary ? " primary" : "")));
    }

    /// <summary>The text "Copy a run summary" puts on the clipboard: the start lines and the last warnings and errors.</summary>
    internal static string Summary(RunLogFile? file = null)
    {
        var log = file ?? RunLog.Current;
        if (log is null || !System.IO.File.Exists(log.Path))
            return "Constellate run summary · no run log was written in this run (Write a run log is off, or CONSTELLATE_LOG=off).";
        return RunLogSummary.Text(log.ReadLines(), Path.GetFileName(log.Path));
    }

    private static string WindowName(Window window) => string.IsNullOrEmpty(window.Name) ? window.GetType().Name : window.Name;

    private static string Size(double width, double height) =>
        string.Create(CultureInfo.InvariantCulture, $"{width:0}x{height:0}");
}
