using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The query behind the path (gap 2) and the behaviour check beside the file (gap 9), against the recorded run loaded
/// into the pinned Relate binary. The test owns the Relate child so that it can also run the demo queries and the shown
/// statements on the very store the window queries.
/// </summary>
public sealed class StoreQueryTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static string PublicManifest => Path.Combine(AppContext.BaseDirectory, "Story", "recordings", "first-live-claude", "manifest.json");
    private const string Rule = "import.checkpoint";

    [Fact]
    public async Task RecordedRunRowsFromTheStoreCallsEqualDemoQueriesOneAndTwo()
    {
        await using var run = await RecordedRun.OpenAsync();
        var scene = run.Document.At(run.Document.LastSequence);

        // demo/queries/01-stale-work.cypher and the store's FindStaleAsync, on the same store.
        var demoStale = await run.QueryAsync(DemoQuery("01-stale-work.cypher"));
        var stale = await run.Store.FindStaleAsync(Rule, Ct);
        Assert.Equal(["Importer", "Proposer"], demoStale.Select(row => row["session"].As<string>()));
        Assert.Equal(demoStale.Select(row => row["session"].As<string>()), stale.Select(holder => holder.Role!).Order(StringComparer.Ordinal));
        foreach (var row in demoStale)
        {
            var holder = Assert.Single(stale, holder => holder.Role == row["session"].As<string>());
            Assert.Equal(row["replacedRule"].As<string>(), scene.Rules[holder.Holds].Text);
            var produced = row["produced"].As<string?>();
            Assert.Equal(produced is null ? Array.Empty<string>() : [produced], holder.Produced.Select(id => scene.Artifacts[id].Path));
            var passed = row["checkPassed"].As<bool?>();
            Assert.Equal(passed is null ? Array.Empty<bool>() : [passed.Value], holder.Checks);
        }
        var importer = Assert.Single(demoStale, row => row["session"].As<string>() == "Importer");
        Assert.Equal(23, importer["rows"].As<long>()); Assert.Equal([17L], importer["missingRows"].As<List<long>>());

        // demo/queries/02-path-to-your-words.cypher and the store's TraceAsync for the passing check.
        var demoPath = Assert.Single(await run.QueryAsync(DemoQuery("02-path-to-your-words.cypher")));
        var passing = Assert.Single(scene.Checks.Values, check => check.Passed && !check.IsFileDigest);
        var path = Assert.Single(await run.Store.TraceAsync(passing.Id, Ct));
        Assert.True(path.Passed);
        Assert.Equal<long?>(demoPath["rows"].As<long>(), passing.Rows); Assert.Equal<long?>(24L, passing.Rows);
        Assert.Equal(demoPath["file"].As<string>(), scene.Artifacts[path.Artifact].Path);
        Assert.Equal(demoPath["session"].As<string>(), scene.Sessions[path.Session].Role); Assert.Equal("Fixer", scene.Sessions[path.Session].Role);
        Assert.Equal(demoPath["packet"].As<string>(), path.Packet);
        Assert.Equal(demoPath["saidBy"].As<string>(), path.SaidBy); Assert.Equal("you", path.SaidBy);
        Assert.Equal(demoPath["words"].As<string>(), path.Words);
        Assert.Equal("The importer must save each row and its checkpoint together.", path.Words);

        // What the Inspector draws from events agrees with both.
        Assert.Equal((true, "Agrees with the list drawn above: the same 2 sessions and 1 file."), StoreQueryPresentation.CompareStale(scene, Rule, stale));
        Assert.True(StoreQueryPresentation.CompareTrace(scene, passing.Id, [path]).Agrees);
        // A store answer that leaves out a drawn session is reported as a difference, not hidden.
        var partial = StoreQueryPresentation.CompareStale(scene, Rule, stale.Where(holder => holder.Role == "Importer").ToArray());
        Assert.False(partial.Agrees); Assert.StartsWith("Differs from the list drawn above. Drawn, not returned by the store: Proposer (", partial.Text, StringComparison.Ordinal);
        // The right sessions with different files is a difference too.
        Assert.False(StoreQueryPresentation.CompareStale(scene, Rule, stale.Select(holder => holder with { Produced = [] }).ToArray()).Agrees);
        // A path whose words differ from the drawn sentence is reported, not called agreement.
        var otherWords = StoreQueryPresentation.CompareTrace(scene, passing.Id, [path with { Words = "other" }]);
        Assert.False(otherWords.Agrees); Assert.StartsWith("Differs from the path drawn:", otherWords.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// Three revisions of one rule, the third current. The first session received revision 1, wrote a file, was sent
    /// revision 2 by you, and wrote another; the second received only revision 1. The store lists the first session once,
    /// for revision 2, with the file written after revision 2 arrived, and the drawing counts the same files.
    /// </summary>
    [Fact]
    public void DrawnFilesOfAHolderComeFromTheNewestReplacedRevisionItReceived()
    {
        var at = DateTimeOffset.Parse("2026-11-16T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
        SceneEvent Event(long seq, SceneKind kind, string? session, object payload) => new(seq, "live:" + seq, at,
            "checkpoint-lab", session, HarnessId.Copilot, kind, Observed.Observed, System.Text.Json.JsonSerializer.SerializeToElement(payload));
        object Approval(string revision, string text, string? candidate) => candidate is null
            ? new { Decision = new { key = Rule }, Revision = new { id = revision, text, basis = "user-stated", state = "approved", at },
                Interaction = new { id = "words-" + revision, author = "you", text, at } }
            : new { Decision = new { key = Rule }, Candidate = new { id = candidate }, Revision = new { id = revision, text, basis = "user-stated", state = "approved", at },
                Interaction = new { id = "words-" + revision, author = "you", text, at } };
        SceneEvent[] events =
        [
            Event(1, SceneKind.SettingsChanged, null, new { Workspace = new { id = "checkpoint-lab", name = "Checkpoint Lab" },
                Task = new { id = "resume-import", goal = "Recover every input row" }, Harness = new { id = "copilot", name = "GitHub Copilot" } }),
            Event(2, SceneKind.SessionStarted, "moved-past", new { role = "Importer", Task = new { id = "resume-import" } }),
            Event(3, SceneKind.SessionStarted, "only-first", new { role = "Proposer", Task = new { id = "resume-import" } }),
            Event(4, SceneKind.InputNeeded, "moved-past", new { Decision = new { key = Rule },
                Revision = new { id = "r1", text = "Assumed.", basis = "agent-inferred", state = "proposed", at }, PROPOSED_BY = "moved-past", SUPPORTED_BY = Array.Empty<string>() }),
            Event(5, SceneKind.ToolReturned, "moved-past", new { tool = "read_decision", key = Rule, Packet = new { id = "p1" }, Revision = new { id = "r1" }, basis = "tool returned" }),
            Event(6, SceneKind.ToolReturned, "only-first", new { tool = "read_decision", key = Rule, Packet = new { id = "p2" }, Revision = new { id = "r1" }, basis = "tool returned" }),
            Event(7, SceneKind.FileWritten, "moved-past", new { Artifact = new { id = "under-r1", path = "ImportBatch.cs", digest = "digest-1" } }),
            Event(8, SceneKind.InputAnswered, null, Approval("r2", "Second.", "r1")),
            Event(9, SceneKind.FileWritten, "moved-past", new { Artifact = new { id = "under-r2", path = "ImportBatch.cs", digest = "digest-2" } }),
            Event(10, SceneKind.InputAnswered, null, Approval("r3", "Third.", null))
        ];
        var scene = ReplayDocument.FromRecordedEvents(events.Select(item => new RecordedEvent(item,
            new EventReceipt("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)))).At(10);
        // Revision 2 sent by you between the two files, acknowledged at sequence 8, as a session command's echo records it.
        scene.Deliveries.Add(new DeliveryNode("sent-r2", "moved-past", "r2", "sent by you", at) { AcknowledgedSequence = 8 });
        Assert.Equal("r3", scene.Heads[Rule]);

        var drawn = StoreQueryPresentation.DrawnStale(scene, Rule);
        Assert.Equal(["moved-past: under-r2", "only-first: "],
            drawn.Select(item => item.Holder.Id + ": " + string.Join(",", item.Files.Select(file => file.Id))).Order(StringComparer.Ordinal));
        // The rows the store's step 3 returns for this history: one per holder, for the newest replaced revision it received.
        StaleHolder[] rows = [new("moved-past", "Importer", "r2", "sent-r2", ["under-r2"], []), new("only-first", "Proposer", "r1", "p2", [], [])];
        Assert.Equal((true, "Agrees with the list drawn above: the same 2 sessions and 1 file."), StoreQueryPresentation.CompareStale(scene, Rule, rows));
    }

    [AvaloniaFact]
    public async Task InspectorShowsTheStatementsTheStoreRunsAndTheRowsItReturned()
    {
        await using var run = await RecordedRun.OpenAsync();
        var controller = new ReplayController(run.Document);
        controller.Seek(run.Document.LastSequence);
        // Tall enough that the whole Inspector is in the captured frame.
        var window = App.CreateWindow(controller); window.Height = 2400; window.AttachLedgerStore(run.Store); window.Show(); Settle();
        try
        {
            var scene = controller.Scene;
            // A rule: the sessions that still hold a replaced revision.
            controller.Select(scene.Heads[Rule]); Settle();
            Click(window, "ShowStoreCypher");
            Assert.Equal([LedgerStatements.StaleHead, LedgerStatements.StaleSupersedes, LedgerStatements.StaleHolders], Texts<SelectableTextBlock>(window, "StoreCypherStatement"));
            Assert.Equal("Step 1: $workspace = \"" + run.Document.Workspace + "\", $key = \"import.checkpoint\"", Texts<TextBlock>(window, "StoreCypherParameter")[0]);
            // The shown text, run as shown, gives what the store call gives.
            var stale = await run.Store.FindStaleAsync(Rule, Ct);
            Assert.Equal(stale.Select(StoreQueryPresentation.Row), await run.StaleAsShownAsync(Texts<SelectableTextBlock>(window, "StoreCypherStatement"), Rule));
            Assert.Empty(Texts<SelectableTextBlock>(window, "StoreQueryRow"));
            Click(window, "RunOnStore");
            await window.StoreQueryRun!; Settle();
            Assert.Equal(stale.Select(StoreQueryPresentation.Row), Texts<SelectableTextBlock>(window, "StoreQueryRow"));
            Assert.Matches(@"^The store call returned 2 rows in \d+(\.\d)? ms, measured by the app's wall clock around the call \(not Relate's own timing\)\.$",
                Assert.Single(Texts<TextBlock>(window, "StoreQueryTiming")));
            Assert.Equal("Agrees with the list drawn above: the same 2 sessions and 1 file.", Assert.Single(Texts<TextBlock>(window, "StoreQueryAgreement")));
            Capture(window, "stale-run");

            // The passing check: the path back to the words.
            var passing = Assert.Single(scene.Checks.Values, check => check.Passed && !check.IsFileDigest);
            controller.Select(passing.Id); Settle();
            Assert.Empty(Texts<SelectableTextBlock>(window, "StoreCypherStatement"));
            Click(window, "ShowStoreCypher");
            var shown = Assert.Single(Texts<SelectableTextBlock>(window, "StoreCypherStatement"));
            Assert.Equal(LedgerStatements.Trace, shown);
            Assert.Equal("$check = \"" + passing.Id + "\"", Assert.Single(Texts<TextBlock>(window, "StoreCypherParameter")));
            var trace = await run.Store.TraceAsync(passing.Id, Ct);
            Assert.Equal(trace.Select(StoreQueryPresentation.Row), (await run.QueryAsync(shown, new { check = passing.Id })).Select(ProvenanceRow));
            Click(window, "RunOnStore");
            await window.StoreQueryRun!; Settle();
            Assert.Equal(trace.Select(StoreQueryPresentation.Row), Texts<SelectableTextBlock>(window, "StoreQueryRow"));
            Assert.StartsWith("The store call returned 1 row in ", Assert.Single(Texts<TextBlock>(window, "StoreQueryTiming")), StringComparison.Ordinal);
            Assert.Equal("Agrees with the path drawn: the same check result, file, session, packet, revision and words.",
                Assert.Single(Texts<TextBlock>(window, "StoreQueryAgreement")));
            // Beside the passing check: the behaviour check for the Fixer's file, with its caveat.
            Assert.Equal("Rule issued before this file was written: passed", Assert.Single(Texts<TextBlock>(window, "RuleIssuedBeforeWrite")));
            Assert.Equal(RuleIssuancePresentation.Caveat, Assert.Single(Texts<TextBlock>(window, "RuleIssuedBeforeWriteCaveat")));
            Capture(window, "trace-run");

            // Before the last position the store would answer for a later moment than the one drawn, so it is not run there.
            controller.Seek(103); controller.Select(scene.Heads[Rule]); Settle();
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "RunOnStore");
            Assert.StartsWith("The store holds the whole record, so the query runs only at its last position", Assert.Single(Texts<TextBlock>(window, "StoreQueryUnavailable")), StringComparison.Ordinal);
            Assert.Empty(Texts<SelectableTextBlock>(window, "StoreQueryRow"));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task WithoutAStoreTheCypherIsShownAndRunningSaysNotAvailable()
    {
        var package = await RecordedReplayPackage.LoadAsync(PublicManifest, Ct);
        var controller = new ReplayController(ReplayDocument.FromPackage(package.Records.ToArray(), package.Context, package.Records));
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "RunOnStore");
            Assert.Equal("Running it on the store is not available in this view.", Assert.Single(Texts<TextBlock>(window, "StoreQueryUnavailable")));
            Click(window, "ShowStoreCypher");
            Assert.Equal(LedgerStatements.Trace, Assert.Single(Texts<SelectableTextBlock>(window, "StoreCypherStatement")));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [Fact]
    public async Task RuleIssuedBeforeWriteIsComputedForTheImporterAndTheFixerFiles()
    {
        await using var run = await RecordedRun.OpenAsync();
        var scene = run.Document.At(run.Document.LastSequence);
        var imports = scene.Artifacts.Values.Where(file => file.Path.EndsWith("ImportBatch.cs", StringComparison.Ordinal)).ToArray();
        foreach (var role in new[] { "Importer", "Fixer" })
        {
            var file = Assert.Single(imports, file => scene.Sessions[file.Session].Role == role);
            var line = Assert.Single(RuleIssuancePresentation.For(run.Document, scene, file));
            Assert.Equal("Rule issued before this file was written: passed", line.Text);
            Assert.StartsWith("Host-issued the required revision before this observed write; model use", line.Notice, StringComparison.Ordinal);
            var delivery = Assert.Single(scene.Deliveries, item => item.Session == file.Session);
            Assert.Equal(delivery.Packet, line.Packet);
            Assert.Equal(role == "Importer" ? scene.Ancestors(scene.Heads[Rule]).Single() : scene.Heads[Rule], delivery.Revision);
            // Only what is loaded at a position is used: just after the write, the same answer; before it, no file to check.
            Assert.Equal(line.Text, Assert.Single(RuleIssuancePresentation.For(run.Document, run.Document.At(file.ObservationSequence), file)).Text);
        }
        // An authored design preview has no canonical records: the line stays "not reported".
        var authored = ReplayDocument.LoadAuthoredFixture(Path.Combine(AppContext.BaseDirectory, "Story", "checkpoint-story.events.jsonl"));
        var preview = authored.At(authored.LastSequence);
        var previewFile = preview.Artifacts.Values.First(file => file.Path.EndsWith("ImportBatch.cs", StringComparison.Ordinal));
        Assert.Equal("Rule issued before this file was written: not reported", Assert.Single(RuleIssuancePresentation.For(authored, preview, previewFile)).Text);
    }

    [AvaloniaFact]
    public async Task SelectedFileVersionShowsTheIssuanceLine()
    {
        await using var run = await RecordedRun.OpenAsync();
        var controller = new ReplayController(run.Document);
        controller.Seek(run.Document.LastSequence);
        var window = App.CreateWindow(controller); window.AttachLedgerStore(run.Store); window.Show(); Settle();
        try
        {
            var importer = controller.Scene.Artifacts.Values.Single(file => file.Path.EndsWith("ImportBatch.cs", StringComparison.Ordinal) &&
                controller.Scene.Sessions[file.Session].Role == "Importer");
            controller.Select(importer.Id); Settle();
            Assert.Equal("Rule issued before this file was written: passed", Assert.Single(Texts<TextBlock>(window, "RuleIssuedBeforeWrite")));
            Assert.Equal(RuleIssuancePresentation.Caveat, Assert.Single(Texts<TextBlock>(window, "RuleIssuedBeforeWriteCaveat")));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    private static string ProvenanceRow(IRecord row) => StoreQueryPresentation.Row(new Provenance(row["passed"].As<bool>(), row["artifact"].As<string>(),
        row["session"].As<string>(), row["packet"].As<string>(), row["revision"].As<string>(), row["saidBy"].As<string>(), row["words"].As<string>(),
        row["proposedBy"].As<string?>(), row["evidence"].As<string?>()));

    private static string DemoQuery(string file)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, "demo", "queries", file);
            if (File.Exists(path)) return File.ReadAllText(path);
        }
        throw new FileNotFoundException("demo/queries/" + file);
    }

    private static void Click(Window window, string name)
    {
        Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    private static string[] Texts<T>(Window window, string name) where T : TextBlock =>
        window.GetLogicalDescendants().OfType<T>().Where(text => text.Name == name && text.IsEffectivelyVisible).Select(text => text.Text ?? "").ToArray();

    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }

    /// <summary>A headless frame for review, beside the other rendered test frames; no desktop window is opened.</summary>
    private static void Capture(Window window, string state)
    {
        Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, "store-query-HEADLESS-" + state + ".png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    /// <summary>The recorded run loaded the way <see cref="ReplaySession.OpenAsync"/> loads it, into a Relate child this test owns.</summary>
    private sealed class RecordedRun : IAsyncDisposable
    {
        private readonly LiveWorkspaceTests.Paths paths;
        private readonly RelateProcess process;
        internal RelateMindStore Store { get; }
        internal ReplayDocument Document { get; }

        private RecordedRun(LiveWorkspaceTests.Paths paths, RelateProcess process, RelateMindStore store, ReplayDocument document)
        { this.paths = paths; this.process = process; Store = store; Document = document; }

        internal static async Task<RecordedRun> OpenAsync()
        {
            var package = await RecordedReplayPackage.LoadAsync(PublicManifest, Ct);
            var paths = new LiveWorkspaceTests.Paths(shortPath: true);
            var process = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), Path.Combine(paths.Root, "store")), Ct);
            var store = await RelateMindStore.OpenAsync(process.Driver, new(package.Workspace, Replay: true, Bootstrap: package.Bootstrap), Ct);
            await RecordingReplay.LoadRecordedAsync(store, package.Workspace, package.Records, Ct);
            var records = await ReplaySession.ReadCanonicalAsync(store, Ct);
            Assert.Equal(package.Records.Count, records.Count);
            return new(paths, process, store, ReplayDocument.FromPackage(records.ToArray(), package.Context, package.Records, package.SourceFiles));
        }

        internal async Task<IReadOnlyList<IRecord>> QueryAsync(string cypher, object? parameters = null)
        {
            await using var session = process.Driver.AsyncSession();
            return await (await session.RunAsync(cypher, parameters ?? new { })).ToListAsync();
        }

        /// <summary>Runs the three shown statements as their shown parameters describe, following SUPERSEDES back from the head.</summary>
        internal async Task<IReadOnlyList<string>> StaleAsShownAsync(IReadOnlyList<string> statements, string key)
        {
            var head = Assert.Single(await QueryAsync(statements[0], new { workspace = Document.Workspace, key }))["id"].As<string>();
            var pairs = (await QueryAsync(statements[1])).Select(row => (Newer: row["newer"].As<string>(), Older: row["older"].As<string>())).ToArray();
            var ancestors = new HashSet<string>(StringComparer.Ordinal);
            var frontier = new Queue<string>([head]);
            while (frontier.TryDequeue(out var newer))
                foreach (var pair in pairs.Where(pair => pair.Newer == newer))
                    if (ancestors.Add(pair.Older)) frontier.Enqueue(pair.Older);
            return (await QueryAsync(statements[2], new { ancestors = ancestors.ToArray() })).Select(row => StoreQueryPresentation.Row(new StaleHolder(
                row["session"].As<string>(), row["role"].As<string?>(), row["holds"].As<string>(), row["packet"].As<string>(),
                row["produced"].As<List<string>>().Order(StringComparer.Ordinal).ToArray(), row["checks"].As<List<bool>>().Order().ToArray()))).ToArray();
        }

        public async ValueTask DisposeAsync()
        {
            try { await Store.DisposeAsync(); }
            finally
            {
                try { await process.DisposeAsync(); }
                finally { paths.Dispose(); }
            }
        }
    }
}
