using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Shared;
using Constellate.Store.Relate;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// U1 (7 December 2026): how fast the app answers a person, measured headless and written to docs/performance.md. Runs only
/// with CONSTELLATE_BENCH=1; every other run skips it. Each figure is the wall time, in milliseconds, from the act (a click, a
/// clock step, a live event, an opening) to the end of the next rendered frame (dispatcher jobs, layout and a Skia render).
/// Results go to CONSTELLATE_BENCH_OUT (default D:\Constellate-scratch\fast-smooth) under CONSTELLATE_BENCH_LABEL (default
/// "run"). Data: a temporary copy of the walkthrough's workspace (CONSTELLATE_BENCH_WORKSPACE, default
/// D:\Constellate\live\final-1, never opened itself), the checkpoint story, and synthetic ledgers written through the store's own
/// write path into the output folder (made once, then reused, so that "before" and "after" read the same ledgers, plus the few live events each run adds).
/// No model, no screen: controlled coding sessions and the headless platform only.
/// </summary>
public sealed class PerformanceBenchmarks
{
    private const string Switch = "CONSTELLATE_BENCH";
    private static string Label => Environment.GetEnvironmentVariable("CONSTELLATE_BENCH_LABEL") is { Length: > 0 } label ? label : "run";
    private static string Output => Environment.GetEnvironmentVariable("CONSTELLATE_BENCH_OUT") is { Length: > 0 } folder ? folder
        : OperatingSystem.IsWindows() ? @"D:\Constellate-scratch\fast-smooth" : Path.Combine(Path.GetTempPath(), "constellate-fast-smooth");
    private static string Walkthrough => Environment.GetEnvironmentVariable("CONSTELLATE_BENCH_WORKSPACE") is { Length: > 0 } path ? path
        : @"D:\Constellate\live\final-1";

    private static void RequireSwitch() =>
        Assert.SkipUnless(Environment.GetEnvironmentVariable(Switch) == "1", "Set " + Switch + "=1 to run the performance benchmark.");

    /// <summary>Opening and every interaction on the checkpoint story and on a copy of the walkthrough's workspace.</summary>
    [AvaloniaFact]
    public async Task RecordedData()
    {
        RequireSwitch();
        var ct = TestContext.Current.CancellationToken;
        var results = new Results("recorded");
        // The replay window on the checkpoint story: window created to its first frame. The first run includes JIT.
        var story = new List<double>();
        for (var run = 0; run < 8; run++)
        {
            var started = Stopwatch.GetTimestamp();
            var controller = new ReplayController(ReplayTests.Story());
            var window = App.CreateWindow(controller); window.Show(); Frame();
            story.Add(Since(started));
            window.Close(); Frame();
        }
        results.Add("Window opened to first frame (replay, in process; run 1 includes JIT)", "checkpoint story", story);

        // The walkthrough's ledger, from a copy of its store: a workspace's identity is its checkout's place on disk, so a copy of
        // the checkout is not the same workspace and does not open as one. Its ledger opens as a borrowed live connection does.
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var store = Path.Combine(paths.Root, "walkthrough-store");
        CopyFolder(Path.Combine(Walkthrough, ".relate", "store"), store);
        var workspace = File.ReadAllText(Path.Combine(Walkthrough, ".relate", "workspace.identity")).Trim();
        const string data = "walkthrough ledger";
        var opens = new List<double>(); var firstFrames = new List<double>();
        for (var run = 0; run < 3; run++)
        {
            var connected = await ConnectedLedger.OpenAsync(store, workspace, ct);
            opens.Add(connected.OpenMs);
            var started = Stopwatch.GetTimestamp();
            var window = App.CreateConnectedWindow(connected.Ledger); window.Show(); Frame();
            firstFrames.Add(Since(started));
            try { if (run == 2) await Measure(results, window, connected.Ledger.Controller, connected.Ledger, data, ct); }
            finally { window.Close(); Frame(); await window.ConnectionShutdown; await connected.DisposeAsync(); }
        }
        results.Add("Ledger opened (Relate, store, read, projection), off the UI thread", data, opens);
        results.Add("Window created to first frame", data, firstFrames);
        results.Write();
    }

    /// <summary>Opening a live workspace, and the same interactions, on synthetic ledgers of 1,000, 5,000 and 20,000 events.</summary>
    [AvaloniaFact]
    public async Task SyntheticCurve()
    {
        RequireSwitch();
        var ct = TestContext.Current.CancellationToken;
        var results = new Results("synthetic");
        foreach (var size in new[] { 1000, 5000, 20000 })
        {
            var checkout = await Synthetic.EnsureAsync("curve-" + size.ToString(CultureInfo.InvariantCulture), size, [], results, ct);
            using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
            var (owner, window, data) = await OpenLiveAsync(results, paths, checkout, size.ToString("N0", CultureInfo.InvariantCulture) + "-event ledger", ct);
            // Past about 20,000 entries every read of the ledger takes Relate several seconds, and the reader reads once a second:
            // that far end gets a light pass (fewer runs of each act), enough to draw the curve.
            try { await Measure(results, window, owner.Controller, owner.Ledger, data, ct, playback: size <= 5000, light: size >= 20000); }
            finally { window.Close(); Frame(); await window.ConnectionShutdown; await owner.DisposeAsync(); }
            results.Write();
        }
    }

    /// <summary>
    /// Opens the workspace at <paramref name="checkout"/> three times as the desktop app does (Relate, the store, the shared mind,
    /// the mind host, the ledger, then the window), keeping the run log's step times, and returns the last opening.
    /// </summary>
    private static async Task<(LiveWorkspaceSession Owner, MainWindow Window, string Data)> OpenLiveAsync(Results results,
        LiveWorkspaceTests.Paths paths, string checkout, string data, CancellationToken ct)
    {
        var opens = new List<double>(); var firstFrames = new List<double>();
        LiveWorkspaceSession? owner = null; MainWindow? window = null;
        var folder = Path.Combine(Output, Label + "-runlog");
        Directory.CreateDirectory(folder);
        using (var log = new RunLogFile(folder, RunLogLevel.Info, RunLogScrubber.ForThisProcess(Platform.Current), DateTimeOffset.UtcNow, Environment.ProcessId))
        using (RunLog.Install(log))
        {
            for (var run = 0; run < 3; run++)
            {
                if (window is not null) { window.Close(); Frame(); await window.ConnectionShutdown; }
                if (owner is not null) await owner.DisposeAsync();
                var started = Stopwatch.GetTimestamp();
                owner = await LiveWorkspaceSession.OpenAsync(LiveOptions(paths, checkout), action => Dispatcher.UIThread.Post(action),
                    inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), ct);
                opens.Add(Since(started));
                started = Stopwatch.GetTimestamp();
                window = App.CreateLiveWindow(owner); window.Show(); Frame();
                firstFrames.Add(Since(started));
            }
            results.RunLog.AddRange(log.ReadLines().Where(line => line.Contains("\"ms\"", StringComparison.Ordinal)));
        }
        results.Notes.Add(data + ": " + owner!.Controller.Document.Events.Count.ToString("N0", CultureInfo.InvariantCulture) + " events when opened");
        results.Add("Live workspace opened (Relate, store, shared mind, host, ledger), off the UI thread", data, opens);
        results.Add("Live window created to first frame", data, firstFrames);
        return (owner, window!, data);
    }

    private static LiveWorkspaceOptions LiveOptions(LiveWorkspaceTests.Paths paths, string checkout) => paths.Options with
    {
        WorkspacePath = checkout, Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath
    };

    /// <summary>The Conversation of one session with 50, 300 and 1,000 rows: first drawn, and one live event arriving.</summary>
    [AvaloniaFact]
    public async Task ConversationSizes()
    {
        RequireSwitch();
        var ct = TestContext.Current.CancellationToken;
        var results = new Results("conversation");
        int[] rows = [50, 300, 1000];
        var checkout = await Synthetic.EnsureAsync("chat", 0, rows, results, ct);
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var (owner, window, _) = await OpenLiveAsync(results, paths, checkout, "chat ledger", ct);
        var controller = owner.Controller;
        try
        {
            foreach (var size in rows)
            {
                var session = Synthetic.ChatSession(size);
                var first = new List<double>(); var refresh = new List<double>(); var refreshTotal = new List<double>();
                var drawn = 0;
                for (var run = 0; run < 5; run++)
                {
                    controller.Select(session, InspectorTab.Inspector); Quiet();
                    // As "Open in Conversation" on its last reply: the chat of this session, at that row.
                    var started = Stopwatch.GetTimestamp();
                    controller.OpenConversationAt(session, (SceneKind.TurnEnded, Synthetic.LastReply(size))); Frame();
                    first.Add(Since(started));
                    drawn = ChatRows(window);
                    Quiet();
                    var (ui, total) = await LiveEvent(owner.Ledger, owner.Ledger.Store, owner.Workspace, session, ct);
                    refresh.Add(ui); refreshTotal.Add(total);
                    Quiet();
                }
                var data = size.ToString("N0", CultureInfo.InvariantCulture) + " rows";
                results.Notes.Add(data + ": " + drawn.ToString(CultureInfo.InvariantCulture) + " rows drawn at the last run");
                results.Add("Conversation opened on the session, first frame", data, first);
                results.Add("Live event in the open Conversation: UI thread to frame", data, refresh);
                results.Add("Live event in the open Conversation: store read and UI", data, refreshTotal);
            }
        }
        finally { window.Close(); Frame(); await window.ConnectionShutdown; await owner.DisposeAsync(); }
        results.Write();
    }

    private static async Task Measure(Results results, MainWindow window, ReplayController controller, LiveLedgerSession ledger,
        string data, CancellationToken ct, bool playback = true, bool light = false)
    {
        int Runs(int full) => light ? Math.Max(2, full / 4) : full;
        window.Height = 900; window.Width = 1440; Quiet();
        var scene = controller.Scene;
        var events = controller.Document.Events;
        results.Notes.Add(data + ": " + events.Count + " events, " + scene.Sessions.Count + " sessions, " + scene.Artifacts.Count +
            " files, " + scene.Rules.Count + " revisions, " + scene.Deliveries.Count + " deliveries, " + controller.ToolCalls.Calls.Count + " tool calls");

        // An idle poll: the reader finds nothing new (once a second while the window follows live work).
        var idle = new List<double>();
        for (var run = 0; run < Runs(10); run++)
        {
            Assert.True(await ledger.RefreshAsync(ct));
            var started = Stopwatch.GetTimestamp(); Frame(); idle.Add(Since(started));
        }
        results.Add("Idle poll (nothing new): UI thread to frame", data, idle);
        // The floor: a frame with nothing new (the headless platform rasterizes in software on this thread).
        Show(window, controller, ReplayView.Workspace); Quiet();
        var still = new List<double>();
        for (var run = 0; run < 20; run++) { Thread.Sleep(16); var started = Stopwatch.GetTimestamp(); Frame(); still.Add(Since(started)); }
        results.Add("Frame with nothing new (Workspace)", data, still);

        // Clicks on marks, as a person clicks: the Inspector follows.
        foreach (var view in new[] { ReplayView.Workspace, ReplayView.Timeline })
        {
            controller.ReturnToLive(); Show(window, controller, view); controller.SetTab(InspectorTab.Inspector); Quiet();
            var (clicks, settle) = Clicks(window, controller, view, Runs(16));
            results.Add("Click on a mark to Inspector updated (" + view + ")", data, clicks);
            results.Add("Frames while the selection settles (" + view + ")", data, settle);
        }
        // The same with the Conversation tab showing: the chat goes to the row.
        controller.SetView(ReplayView.Timeline); controller.SetTab(InspectorTab.Conversation); Quiet();
        var (chat, scroll) = Clicks(window, controller, ReplayView.Timeline, Runs(12));
        results.Add("Click on a mark to chat scroll started (Timeline, Conversation tab)", data, chat);
        results.Add("Frames while the chat scrolls (Timeline, Conversation tab)", data, scroll);
        controller.SetTab(InspectorTab.Inspector); Quiet();

        // Scrubbing: one step of the clock.
        foreach (var view in new[] { ReplayView.Timeline, ReplayView.Workspace })
        {
            Show(window, controller, view); Quiet();
            var steps = new List<double>();
            var middle = Math.Max(0, events.Count / 2 - 12);
            var slider = Find<Slider>(window, "ReplayScrubber");
            foreach (var item in events.Skip(middle).Take(Runs(24)))
            {
                var started = Stopwatch.GetTimestamp();
                slider.Value = item.Seq; Frame();
                steps.Add(Since(started));
            }
            results.Add("Clock step while scrubbing (" + view + ")", data, steps);
            controller.ReturnToLive(); Quiet();
        }

        // Playing a replay: the frame of each step and the frames between steps.
        if (playback)
        {
            Show(window, controller, ReplayView.Workspace); controller.Select(null, InspectorTab.Inspector); Quiet();
            Find<Button>(window, "ReplayPlayPause").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Frame();
            var count = controller.Document.Events.Count;
            var duration = MainWindow.ReplayPlaybackDuration(count);
            var stepFrames = new List<double>(); var between = new List<double>();
            for (var step = 1; step <= Math.Min(count, 40); step++)
            {
                var started = Stopwatch.GetTimestamp();
                var before = controller.Scene.Seq;
                window.AdvanceReplayPlayback(duration * ((step + 0.5) / count)); Frame();
                if (controller.Scene.Seq <= before)
                {
                    // Playback keeps to its clock (MainWindow.ReplayPlaybackDuration): when a step takes longer than its share of
                    // that time, the window's own playback timer has already moved further on, and this step finds nothing to do.
                    results.Notes.Add(data + ": after " + (step - 1) + " timed steps the playback clock had moved past this harness's " +
                        "steps (a step took longer than the pace, so playback skips ahead); only those steps are timed.");
                    break;
                }
                stepFrames.Add(Since(started));
                for (var frame = 0; frame < 2; frame++)
                {
                    started = Stopwatch.GetTimestamp(); Frame(); between.Add(Since(started));
                }
            }
            if (Find<Button>(window, "ReplayPlayPause").IsEffectivelyEnabled)
                Find<Button>(window, "ReplayPlayPause").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Frame();
            results.Add("Replay playing: frame with a step (Workspace)", data, stepFrames);
            results.Add("Replay playing: frame between steps (Workspace)", data, between);
            controller.ReturnToLive(); Quiet();
        }

        // One live event arriving, in each view.
        var session = controller.Scene.Sessions.Values.OrderByDescending(item => item.Started).First(item => item.Harness == HarnessId.ClaudeCode).Id;
        foreach (var view in new[] { ReplayView.Workspace, ReplayView.Timeline, ReplayView.Memory })
        {
            Show(window, controller, view); Quiet();
            var ui = new List<double>(); var total = new List<double>();
            for (var run = 0; run < Runs(6); run++)
            {
                var (frame, all) = await LiveEvent(ledger, ledger.Store, controller.Document.Workspace, session, ct);
                ui.Add(frame); total.Add(all); Quiet();
            }
            results.Add("Live event arrives (" + view + "): UI thread to frame", data, ui);
            results.Add("Live event arrives (" + view + "): store read and UI", data, total);
        }

        // The Memory view: shown from the Workspace, then its list and its graph.
        var shown = new List<double>(); var list = new List<double>(); var graph = new List<double>();
        for (var run = 0; run < Runs(5); run++)
        {
            controller.SetView(ReplayView.Workspace); Quiet();
            var started = Stopwatch.GetTimestamp(); controller.SetView(ReplayView.Memory); Frame(); shown.Add(Since(started)); Quiet();
            started = Stopwatch.GetTimestamp(); Press(Find<Button>(window, "MemoryLayoutGraph")); Frame(); graph.Add(Since(started)); Quiet();
            started = Stopwatch.GetTimestamp(); Press(Find<Button>(window, "MemoryLayoutList")); Frame(); list.Add(Since(started)); Quiet();
        }
        results.Add("Memory view shown (list)", data, shown);
        results.Add("Memory layout to Graph", data, graph);
        results.Add("Memory layout to List", data, list);
        controller.SetView(ReplayView.Workspace); Quiet();
    }

    /// <summary>A view as a person sees it: the Workspace with its activity graph, not its task list.</summary>
    private static void Show(MainWindow window, ReplayController controller, ReplayView view)
    {
        controller.SetView(view); Frame();
        if (view == ReplayView.Workspace && window.GetLogicalDescendants().OfType<Button>().FirstOrDefault(button => button.Name == "WorkspaceActivity") is
            { IsEffectivelyVisible: true } activity) { Press(activity); Frame(); }
    }

    /// <summary>Real pointer clicks on the marks the view draws, through hit testing, timed to the next frame.</summary>
    private static (List<double> Click, List<double> Settle) Clicks(MainWindow window, ReplayController controller, ReplayView view, int count)
    {
        var times = new List<double>(); var settle = new List<double>();
        var attempts = 0;
        while (times.Count < count && attempts++ < count * 4)
        {
            Control? canvas = view == ReplayView.Workspace
                ? window.GetLogicalDescendants().Concat(window.GetVisualDescendants()).OfType<WorkspaceCanvas>().FirstOrDefault()
                : window.GetLogicalDescendants().Concat(window.GetVisualDescendants()).OfType<TimelineCanvas>().FirstOrDefault();
            Assert.NotNull(canvas);
            var ids = canvas is WorkspaceCanvas marks ? marks.VisibleNodeIds : ((TimelineCanvas)canvas).VisibleNodeIds;
            Point? Local(string id) => canvas is WorkspaceCanvas workspace ? workspace.PositionOf(id) : ((TimelineCanvas)canvas).PositionOf(id);
            var candidates = ids.Select(id => (Id: id, Local: Local(id)))
                .Where(item => item.Local is { } local && canvas.TranslatePoint(local, window) is { } point && point.X > 0 && point.Y > 48 &&
                    point.X < window.Bounds.Width - 4 && point.Y < window.Bounds.Height - 4 && item.Id != controller.Selection)
                .ToArray();
            if (candidates.Length == 0) break;
            var at = candidates[attempts * 7 % candidates.Length].Local!.Value;
            var navigation = controller.NavigationVersion;
            var started = Stopwatch.GetTimestamp();
            PressAt(canvas, at); Frame();
            var elapsed = Since(started);
            // Only a click that selected something is a click on a mark.
            if (controller.NavigationVersion == navigation) { Quiet(); continue; }
            times.Add(elapsed);
            // The frames that follow while the selection settles (its emphasis, a scroll), about a quarter of a second.
            var until = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 4;
            while (Stopwatch.GetTimestamp() < until)
            {
                Thread.Sleep(16);
                started = Stopwatch.GetTimestamp(); Frame(); settle.Add(Since(started));
            }
            Quiet();
        }
        return (times, settle);
    }

    /// <summary>A left click on <paramref name="target"/> at <paramref name="local"/>, raised on it as the input system does, without
    /// the headless window's own extra frames, so that the frame after it is the one timed.</summary>
    private static void PressAt(Control target, Point local)
    {
        var root = TopLevel.GetTopLevel(target)!;
        var position = target.TranslatePoint(local, root)!.Value;
        var pointer = new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true);
        target.RaiseEvent(new PointerPressedEventArgs(target, pointer, root, position, 0,
            new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed), KeyModifiers.None));
        target.RaiseEvent(new PointerReleasedEventArgs(target, pointer, root, position, 0,
            new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased), KeyModifiers.None, MouseButton.Left));
    }

    /// <summary>Records one line of an agent's words in <paramref name="session"/> through the store, then reads it as the live
    /// reader does. Returns the UI thread's part (from the read's end to the frame) and the whole.</summary>
    private static async Task<(double Ui, double Total)> LiveEvent(LiveLedgerSession ledger, IMindStore store, string workspace, string session,
        CancellationToken ct)
    {
        var at = Synthetic.Now();
        var source = "bench-live-" + Guid.NewGuid().ToString("N");
        await store.RecordAsync(new SceneEvent(0, source, at, workspace, session, HarnessId.ClaudeCode, SceneKind.InterimWordsObserved,
            Observed.Observed, JsonSerializer.SerializeToElement(new { Interaction = new { id = source, author = "claude-code",
                text = "Reading the importer before the next step.", at } })),
            new(workspace, session, HarnessId.ClaudeCode, "bench-recorder", Observed.Observed, EventCapabilities.Words), ct);
        var started = Stopwatch.GetTimestamp();
        Assert.True(await ledger.RefreshAsync(ct));
        var read = Stopwatch.GetTimestamp();
        Frame();
        return (Since(read), Since(started));
    }

    private static int ChatRows(MainWindow window) =>
        window.GetLogicalDescendants().OfType<Control>().Count(row => row.Name is "ChatRow" or "ConversationToolCallRow" || row.Classes.Contains("chat-system"));

    private static void Press(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().First(control => control.Name == name);

    /// <summary>The next rendered frame: queued jobs, then layout and render on a render tick, then what they queued.</summary>
    private static void Frame()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Lets motion from the last act end before the next is timed.</summary>
    private static void Quiet()
    {
        for (var pass = 0; pass < 12; pass++) { Frame(); Thread.Sleep(25); }
    }

    private static double Since(long started) => Stopwatch.GetElapsedTime(started).TotalMilliseconds;

    private static void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from)) File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        foreach (var folder in Directory.EnumerateDirectories(from)) CopyFolder(folder, Path.Combine(to, Path.GetFileName(folder)));
    }

    private sealed class Results(string name)
    {
        private readonly List<(string What, string Data, double[] Ms)> rows = [];
        internal List<string> Notes { get; } = [];
        internal List<string> RunLog { get; } = [];

        internal void Add(string what, string data, IReadOnlyList<double> ms) => rows.Add((what, data, ms.ToArray()));

        internal void Write()
        {
            Directory.CreateDirectory(Output);
            var stem = Path.Combine(Output, Label + "-" + name);
            var json = rows.Select(row => new
            {
                what = row.What, data = row.Data, median = row.Ms.Length == 0 ? (double?)null : Median(row.Ms),
                p95 = row.Ms.Length == 0 ? (double?)null : P95(row.Ms), runs = row.Ms.Length,
                ms = row.Ms.Select(value => Math.Round(value, 2)).ToArray()
            });
            File.WriteAllText(stem + ".json", JsonSerializer.Serialize(new
            {
                label = Label, at = DateTimeOffset.UtcNow, machine = Environment.MachineName.Length > 0 ? "this machine" : "",
                processors = Environment.ProcessorCount, notes = Notes, rows = json,
                runLog = RunLog.Where(line => line.Contains("\"ms\"", StringComparison.Ordinal)).ToArray()
            }, new JsonSerializerOptions { WriteIndented = true }));
            var table = new StringBuilder("| What | Data | Median ms | p95 ms | Runs |\n|---|---|---:|---:|---:|\n");
            foreach (var row in rows)
                table.Append(CultureInfo.InvariantCulture, $"| {row.What} | {row.Data} | {Median(row.Ms):0.0} | {P95(row.Ms):0.0} | {row.Ms.Length} |\n");
            foreach (var note in Notes) table.Append("\n- ").Append(note);
            File.WriteAllText(stem + ".md", table.ToString());
        }

        private static double Median(double[] values)
        {
            if (values.Length == 0) return double.NaN;
            var sorted = values.Order().ToArray();
            return sorted.Length % 2 == 1 ? sorted[sorted.Length / 2] : (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2;
        }

        private static double P95(double[] values)
        {
            if (values.Length == 0) return double.NaN;
            var sorted = values.Order().ToArray();
            return sorted[Math.Clamp((int)Math.Ceiling(0.95 * sorted.Length) - 1, 0, sorted.Length - 1)];
        }
    }

    /// <summary>A Relate store and a connected ledger reader over it, as a window that borrows a live connection has.</summary>
    private sealed class ConnectedLedger : IAsyncDisposable
    {
        private RelateProcess process = null!;
        internal RelateMindStore Store { get; private set; } = null!;
        internal LiveLedgerSession Ledger { get; private set; } = null!;
        internal string Workspace { get; private set; } = "";
        internal double OpenMs { get; private set; }
        internal int Count => Ledger.Controller.Document.Events.Count;

        internal static async Task<ConnectedLedger> OpenAsync(string directory, string workspace, CancellationToken ct)
        {
            var connected = new ConnectedLedger { Workspace = workspace };
            var started = Stopwatch.GetTimestamp();
            connected.process = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), directory), ct);
            connected.Store = await RelateMindStore.OpenAsync(connected.process.Driver, new(workspace), ct);
            connected.Ledger = await LiveLedgerSession.ConnectAsync(connected.Store, new ComposerService(connected.Store, workspace, HarnessId.ClaudeCode),
                workspace, action => Dispatcher.UIThread.Post(action), "Benchmark copy of a ledger · no harness attached", ct);
            connected.OpenMs = Since(started);
            return connected;
        }

        public async ValueTask DisposeAsync()
        {
            if (Ledger is not null) await Ledger.DisposeAsync();
            if (Store is not null) await Store.DisposeAsync();
            if (process is not null) await process.DisposeAsync();
        }
    }

    /// <summary>
    /// Synthetic workspaces of Claude Code sessions: a Git checkout opened once as a live workspace, whose ledger is written event by
    /// event through the store's own write path (RecordAsync, and ProposeRevisionAsync and ReadDecisionAsync for rules and their
    /// deliveries). A task is created for every four sessions. Each session starts, reads a rule, then works in turns: words while
    /// working, a tool call and its return, now and then a file, and a reply; then it ends.
    /// </summary>
    private static class Synthetic
    {
        private static long last;
        /// <summary>Now, to the millisecond, and later than every time given before.</summary>
        internal static DateTimeOffset Now() =>
            DateTimeOffset.FromUnixTimeMilliseconds(last = Math.Max(last + 1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
        internal static string ChatSession(int rows) => "bench-chat-" + rows.ToString(CultureInfo.InvariantCulture);
        internal static string LastReply(int rows) => ChatSession(rows) + "-r" + (TurnsFor(rows) - 1).ToString(CultureInfo.InvariantCulture);
        private static readonly string[] Keys = ["import.checkpoint", "summary.format", "practice-unit-tests"];

        /// <summary>The checkout of the named synthetic workspace, made and written on first use and reused after.</summary>
        internal static async Task<string> EnsureAsync(string name, int events, int[] chatRows, Results results, CancellationToken ct)
        {
            var checkout = Path.Combine(Output, "workspaces", name);
            var marker = checkout + ".complete";
            if (File.Exists(marker)) return checkout;
            if (Directory.Exists(checkout)) Directory.Delete(checkout, true);
            await SelectedWorkspaceTests.InitializeAsync(checkout);
            var started = Stopwatch.GetTimestamp();
            using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
            await using (var owner = await LiveWorkspaceSession.OpenAsync(LiveOptions(paths, checkout), _ => { },
                inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), ct))
            {
                var writer = new Writer(owner.Ledger.Store, owner.Workspace);
                if (chatRows.Length > 0)
                    foreach (var rows in chatRows) await writer.SessionAsync(ChatSession(rows), TurnsFor(rows), ct);
                else
                    for (var index = 0; writer.Count < events; index++)
                        await writer.SessionAsync("bench-s" + index.ToString(CultureInfo.InvariantCulture), 6 + index % 9, ct);
                results.Notes.Add($"Generated {name}: {writer.Count} events through the store in {Since(started) / 1000:0.0} s");
            }
            await File.WriteAllTextAsync(marker, name, ct);
            return checkout;
        }

        /// <summary>A turn draws about 10/3 rows: words while working, a tool call, a reply, and a file every third turn.</summary>
        private static int TurnsFor(int rows) => Math.Max(1, (int)Math.Round(rows * 3 / 10.0));

        private sealed class Writer(IMindStore store, string workspace)
        {
            private int sessions;
            internal int Count { get; private set; }

            internal async Task SessionAsync(string session, int turns, CancellationToken ct)
            {
                var task = "bench-task-" + (sessions / 4).ToString(CultureInfo.InvariantCulture);
                if (sessions % 4 == 0)
                {
                    await store.RecordAsync(new SceneEvent(0, TaskCreationEvent.Identity(workspace, task), Now(), workspace, null, HarnessId.None,
                        SceneKind.TaskCreated, Observed.Observed, JsonSerializer.SerializeToElement(new { Task = new { id = task,
                            goal = "Part " + (sessions / 4 + 1).ToString(CultureInfo.InvariantCulture) + " of the benchmark's work: build it, test it, keep the rules." } })),
                        new(workspace, null, HarnessId.None, TaskCreationEvent.Owner, Observed.Observed,
                            EventCapabilities.TaskCreation | EventCapabilities.HostIdentity), ct);
                    Count++;
                }
                await Record(session, SceneKind.SessionStarted, "start-" + session, new { role = "Coding", Task = new { id = task } },
                    EventCapabilities.Lifecycle, ct);
                if (sessions++ == 0)
                    foreach (var key in Keys)
                    { await store.ProposeRevisionAsync(new(workspace, session), key, "Synthetic rule " + key + " for the benchmark.", [], ct); Count++; }
                await store.ReadDecisionAsync(new(workspace, session), Keys[sessions % Keys.Length], ct); Count++;
                var run = "run-" + session;
                var ordinal = 0L;
                for (var turn = 0; turn < turns; turn++)
                {
                    var words = session + "-w" + turn.ToString(CultureInfo.InvariantCulture);
                    await Words(session, SceneKind.InterimWordsObserved, words,
                        "Looking at the importer and its checkpoint before the next change, as the rule says.", ct);
                    var call = "toolu_" + session.Replace("-", "", StringComparison.Ordinal) + "_" + turn.ToString(CultureInfo.InvariantCulture);
                    var tool = (turn % 4) switch { 0 => "Read", 1 => "Bash", 2 => "Edit", _ => "mcp__constellate__list_decisions" };
                    await Frame(session, SceneKind.ToolCalled, run, ++ordinal, "assistant", call, tool, ct);
                    await Frame(session, SceneKind.ToolReturned, run, ++ordinal, "user", call, null, ct);
                    if (turn % 3 == 2)
                    {
                        var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(session + turn)));
                        await Record(session, SceneKind.FileWritten, "file-" + words,
                            new { Artifact = new { id = "artifact-" + words, path = "src/Part" + (turn % 7).ToString(CultureInfo.InvariantCulture) + ".cs", digest } },
                            EventCapabilities.Files, ct);
                    }
                    await Words(session, SceneKind.TurnEnded, session + "-r" + turn.ToString(CultureInfo.InvariantCulture),
                        "Done with this step: the change is in place and the tests for it pass on this machine.", ct);
                }
                await Record(session, SceneKind.SessionEnded, "end-" + session, new { origin = "owned-cli-exit", exitCode = 0 }, EventCapabilities.Lifecycle, ct);
            }

            private Task Words(string session, SceneKind kind, string id, string text, CancellationToken ct)
            {
                var at = Now();
                return Record(session, kind, id, new { Interaction = new { id, author = "claude-code", text, at } }, EventCapabilities.Words, ct, at);
            }

            private Task Frame(string session, SceneKind kind, string run, long ordinal, string type, string call, string? tool, CancellationToken ct)
            {
                var at = Now();
                var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(run + ordinal)));
                object cli = tool is null
                    ? new { protocol = "claude-code-stream-json-v1", run, ordinal, receivedAt = at, frameDigest = digest, frameBytes = 900, type, toolCallId = call, blockIndex = 0 }
                    : new { protocol = "claude-code-stream-json-v1", run, ordinal, receivedAt = at, frameDigest = digest, frameBytes = 1200, type, toolCallId = call, toolName = tool, blockIndex = 0 };
                return Record(session, kind, SceneEventValidation.CliFrameSourceId(run, ordinal, kind, 0), new { Cli = cli }, EventCapabilities.Words, ct, at);
            }

            private async Task Record(string session, SceneKind kind, string source, object payload, EventCapabilities capabilities, CancellationToken ct,
                DateTimeOffset? at = null)
            {
                await store.RecordAsync(new SceneEvent(0, source, at ?? Now(), workspace, session, HarnessId.ClaudeCode, kind, Observed.Observed,
                    JsonSerializer.SerializeToElement(payload)), new(workspace, session, HarnessId.ClaudeCode, "bench-recorder", Observed.Observed, capabilities), ct);
                Count++;
            }
        }
    }
}
