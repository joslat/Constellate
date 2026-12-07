using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Xunit;

namespace Constellate.App.Tests;

public sealed class BuildHistoryTests
{
    private const string Harness = "agents.loop.first-harness";
    private const string Order = "execution.02-order";

    // A store path in this system's own form (C:\fixture\demo\... on Windows, /fixture/demo/... elsewhere): the screen names
    // a store by its folder and file name, which a Windows-only literal does not have on Linux or macOS.
    private static string FixtureStore(params string[] names) =>
        Path.Combine([Path.GetPathRoot(AppContext.BaseDirectory)!, "fixture", "demo", .. names]);

    private static BuildHistory Fixture(long nodes = 40, long relationships = 60) => new(
        FixtureStore("constellate-build.rl"), "1795fbcac88520db7bba7490ec9edf0269981a1d", "git", nodes, relationships,
        [
            new(Harness, "The harness the loop must work on first", "AGENTS.md", Harness + "#1", 1, "2026-11-16T02:02:07Z",
                "Everything else waits until this works on one harness, GitHub Copilot.", "f7fff53", false, null),
            new(Harness, "The harness the loop must work on first", "AGENTS.md", Harness + "#2", 2, "2026-11-17T16:33:59Z",
                "Everything else waits until this works on one harness, now Claude Code.", "121df27", true, Harness + "#1"),
            new(Order, "Execution order", "docs/execution-rules.md", Order + "#1", 1, "2026-11-16T02:02:07Z", "First order.", null, false, null),
            new(Order, "Execution order", "docs/execution-rules.md", Order + "#2", 2, "2026-11-18T09:00:00Z", "Second order.", "aaaaaaa", false, Order + "#1"),
            new(Order, "Execution order", "docs/execution-rules.md", Order + "#3", 3, "2026-11-20T09:00:00Z", "Third order.", "bbbbbbb", true, Order + "#2"),
            new("agents.code-defaults", "Defaults for the code", "AGENTS.md", "agents.code-defaults#1", 1, "2026-11-16T02:02:07Z", "Defaults.", "f7fff53", true, null)
        ],
        [new(Harness + "#1", 40, "2026-11-16", "2026-11-17"), new(Harness + "#2", 900, "2026-11-17", "2026-12-05"), new(Order + "#3", 12, "2026-11-20", "2026-12-01")],
        [
            new(Harness + "#1", "docs/reviews", 69), new(Harness + "#1", "src/Constellate.App", 16), new(Harness + "#1", "root", 1),
            new(Order + "#1", "docs/reviews", 3), new(Order + "#2", "tools", 2)
        ],
        BuildStoreReader.Statements.Select((statement, index) => new BuildStatementTiming(statement, 100 + index, 10.5 + index, 6)).ToArray());

    [Fact]
    public void RowsBecomeRulesRevisionsAreasAndOnlyTheFocusedQueryResultLines()
    {
        var history = Fixture();
        var graph = BuildHistoryGraph.Create(history, new(Order, null));
        Assert.Equal(3, graph.Nodes.Keys.Count(key => key.Kind == MemoryGraphKind.Decision));
        Assert.Equal(6, graph.Nodes.Keys.Count(key => key.Kind == MemoryGraphKind.Revision));
        Assert.Equal(["docs/reviews", "root", "src/Constellate.App", "tools"],
            graph.Nodes.Keys.Where(key => key.Kind == MemoryGraphKind.Area).Select(key => key.Id).Order(StringComparer.Ordinal));

        var rule = graph.Nodes[new(MemoryGraphKind.Decision, Order)];
        Assert.Equal("Execution order", rule.Label);
        Assert.Contains(("Rule key", (string?)Order), rule.Facts);
        Assert.Contains(("Brief file", (string?)"docs/execution-rules.md"), rule.Facts);

        var first = graph.Nodes[new(MemoryGraphKind.Revision, Order + "#1")];
        Assert.Equal("R1 · replaced", first.Label);
        Assert.Equal("First order.", first.Words);
        Assert.Contains(("Introduced by", (string?)"commit not reported on 2026-11-16"), first.Facts);
        Assert.Contains(("Commits made under a brief that held these words", (string?)"0"), first.Facts);
        Assert.Contains(("Basis", (string?)"recorded in Git"), first.Facts);
        var current = graph.Nodes[new(MemoryGraphKind.Revision, Order + "#3")];
        Assert.Equal("R3 · current", current.Label);
        Assert.Contains(("Introduced by", (string?)"bbbbbbb on 2026-11-20"), current.Facts);
        Assert.Contains(("Commits made under a brief that held these words", (string?)"12 (2026-11-20 to 2026-12-01)"), current.Facts);

        // HEAD and SUPERSEDES are stored, described as Git facts; the three revisions of one rule form one chain.
        Assert.Equal(3, graph.Edges.Count(edge => edge.Type == "HEAD"));
        Assert.Contains(graph.Edges, edge => edge is { Type: "HEAD", From.Id: Order, To.Id: Order + "#3" });
        Assert.Equal([(Harness + "#2", Harness + "#1"), (Order + "#2", Order + "#1"), (Order + "#3", Order + "#2")],
            graph.Edges.Where(edge => edge.Type == "SUPERSEDES").Select(edge => (edge.From.Id, edge.To.Id)).Order());
        Assert.All(graph.Edges.Where(edge => edge.Type is "HEAD" or "SUPERSEDES"), edge =>
        {
            Assert.Contains("derived from Git", MemoryGraph.Describe(edge), StringComparison.Ordinal);
            Assert.DoesNotContain("clock", MemoryGraph.Describe(edge), StringComparison.Ordinal);
        });

        // Only the focused rule's replaced revisions draw their query-result lines, each captioned with its row's count.
        var lines = graph.Edges.Where(edge => edge.Type == BuildHistoryGraph.QueryResult).ToArray();
        Assert.Equal([(Order + "#1", "docs/reviews", "3 files"), (Order + "#2", "tools", "2 files")],
            lines.Select(edge => (edge.From.Id, edge.To.Id, edge.Caption)).Order());
        Assert.All(lines, edge => Assert.Equal("Query result, not a stored relationship: files still in the tree changed by commits " +
            "whose first parent held these words, and by no commit whose first parent held the rule's current words.", MemoryGraph.Describe(edge)));
        Assert.Equal(BuildHistoryGraph.QueryResultDescription, BuildHistoryGraph.Relationships[BuildHistoryGraph.QueryResult]);

        var headline = BuildHistoryGraph.Create(history, new(Harness, null));
        Assert.Equal(["1 file", "16 files", "69 files"], headline.Edges.Where(edge => edge.Type == BuildHistoryGraph.QueryResult)
            .Select(edge => edge.Caption!).Order(StringComparer.Ordinal));
        Assert.Equal("Query-result lines drawn for the rule The harness the loop must work on first: 3 of 5 rows, 86 files changed by commits whose first parent held " +
            Harness + "#1 (R1 · replaced), and by no commit whose first parent held the rule's current words. 3 replaced revisions have such areas; select a rule, a revision or an area to draw its lines.",
            BuildHistoryGraph.FocusSentence(history, new(Harness, null), headline));
        var area = BuildHistoryGraph.Create(history, new(null, "docs/reviews"));
        Assert.Equal([Harness + "#1", Order + "#1"], area.Edges.Where(edge => edge.Type == BuildHistoryGraph.QueryResult).Select(edge => edge.From.Id).Order());
        Assert.DoesNotContain(BuildHistoryGraph.Create(history, BuildHistoryFocus.None).Edges, edge => edge.Type == BuildHistoryGraph.QueryResult);

        // A selection names the focus: its rule, or the area itself.
        Assert.Equal(new BuildHistoryFocus(Order, null), BuildHistoryGraph.FocusOf(history, new(new(MemoryGraphKind.Revision, Order + "#2"), null), default));
        Assert.Equal(new BuildHistoryFocus(null, "tools"), BuildHistoryGraph.FocusOf(history, new(new(MemoryGraphKind.Area, "tools"), null), default));
        var kept = new BuildHistoryFocus(Harness, null);
        Assert.Equal(kept, BuildHistoryGraph.FocusOf(history, new(null, lines[0]), kept));

        // Every node has a place; areas stand on two flanks with their names outside.
        Assert.NotNull(graph.Layout);
        Assert.All(graph.Nodes.Keys, key => Assert.True(graph.Layout!.Positions.ContainsKey(key)));
        Assert.All(graph.Nodes.Keys.Where(key => key.Kind == MemoryGraphKind.Area), key =>
            Assert.Equal(Math.Sign(graph.Layout!.Positions[key].X), graph.Layout.SideLabels[key]));
    }

    [Fact]
    public void ReplayOptionsAcceptAnAbsoluteBuildStoreOnly()
    {
        var store = Path.Combine(Path.GetTempPath(), "demo", "constellate-build.rl");
        Assert.Equal(store, ReplayOptions.Parse(["--build-store", store]).BuildStorePath);
        Assert.Equal(store, ReplayOptions.Parse(["--recording", "x.json", "--build-store", store]).BuildStorePath);
        Assert.Null(ReplayOptions.Parse(["--events", "x.jsonl"]).BuildStorePath);
        Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--build-store", "demo/constellate-build.rl"]));
        Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--build-store"]));
        Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--build-store", store, "--build-store", store]));
        Assert.Equal(AppLaunchMode.VerifyReplay, AppLaunchOptions.Parse(["--verify-replay", "--build-store", store]).Mode);
    }

    [Fact]
    public async Task TheCommittedStoreIsReadWholeAndLeftUnchanged()
    {
        var store = CommittedStore();
        var folder = Path.GetDirectoryName(store)!;
        var before = Hash(store);
        var listing = Directory.GetFileSystemEntries(folder).Order(StringComparer.Ordinal).ToArray();
        var clock = Stopwatch.StartNew();
        var load = await new BuildStoreReader(store).LoadAsync(CancellationToken.None);
        var elapsed = clock.ElapsedMilliseconds;
        Assert.Null(load.Failure);
        var history = load.History!;
        Assert.True(history.WithinLimit);

        // Separate count statements against the same store, each run the same read-only way.
        var binary = ReplayBinary.Resolve(null);
        Assert.Equal(await Count(binary, store, "MATCH (n) RETURN count(n) AS value"), history.Nodes);
        Assert.Equal(await Count(binary, store, "MATCH ()-[r]->() RETURN count(r) AS value"), history.Relationships);
        var decisions = await Count(binary, store, "MATCH (d:Decision) RETURN count(d) AS value");
        var revisions = await Count(binary, store, "MATCH (v:Revision) RETURN count(v) AS value");
        const string replaced = "MATCH (d:Decision)-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(old:Revision) " +
            "MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(:Commit)-[:TOUCHED]->(f:File {inTree: true}) " +
            "WHERE NOT EXISTS { (f)<-[:TOUCHED]-(:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(current) } ";
        var areas = await Count(binary, store, replaced + "RETURN count(DISTINCT f.area) AS value");
        var rows = await Count(binary, store, replaced + "WITH DISTINCT old.id AS revision, f.area AS area RETURN count(*) AS value");

        // The CLI's default cuts answers at 100 rows; every row arrived.
        Assert.True(rows > 100, "the count makes the truncation check meaningful");
        Assert.Equal(rows, history.Areas.Count);
        Assert.Equal(revisions, history.Rules.Count);

        var focusesOfEveryRule = history.Rules.Select(row => row.Decision).Distinct().Select(rule => BuildHistoryGraph.Create(history, new(rule, null))).ToArray();
        var graph = focusesOfEveryRule[0];
        Assert.Equal(decisions, graph.Nodes.Keys.Count(key => key.Kind == MemoryGraphKind.Decision));
        Assert.Equal(revisions, graph.Nodes.Keys.Count(key => key.Kind == MemoryGraphKind.Revision));
        Assert.Equal(areas, graph.Nodes.Keys.Count(key => key.Kind == MemoryGraphKind.Area));
        Assert.Equal(rows, focusesOfEveryRule.SelectMany(item => item.Edges).Where(edge => edge.Type == BuildHistoryGraph.QueryResult).Distinct().Count());
        Assert.Equal(await Count(binary, store, "MATCH (:Decision)-[r:HEAD]->(:Revision) RETURN count(r) AS value"), graph.Edges.Count(edge => edge.Type == "HEAD"));
        Assert.Equal(await Count(binary, store, "MATCH (:Revision)-[r:SUPERSEDES]->(:Revision) RETURN count(r) AS value"), graph.Edges.Count(edge => edge.Type == "SUPERSEDES"));
        Assert.Equal(BuildStoreReader.Statements, history.Timings.Select(timing => timing.Statement));
        Assert.All(history.Timings, timing => Assert.True(timing.Milliseconds > 0));
        // Every rule of the build store has a HEAD, so each revision is current or replaced, as many of each as the store holds.
        var states = graph.Nodes.Values.Where(node => node.Key.Kind == MemoryGraphKind.Revision)
            .Select(node => node.Facts.Single(fact => fact.Label == "State").Value).ToArray();
        Assert.Equal(await Count(binary, store, "MATCH (:Decision)-[:HEAD]->(v:Revision) RETURN count(v) AS value"), states.Count(state => state == "current"));
        Assert.Equal(await Count(binary, store, "MATCH (v:Revision) WHERE EXISTS { (:Revision)-[:SUPERSEDES]->(v) } RETURN count(v) AS value"),
            states.Count(state => state == "replaced"));
        Assert.Equal(states.Length, states.Count(state => state is "current" or "replaced"));

        Assert.Equal(before, Hash(store));
        Assert.Equal(listing, Directory.GetFileSystemEntries(folder).Order(StringComparer.Ordinal).ToArray());
        TestContext.Current.TestOutputHelper?.WriteLine("Build history first load: " + elapsed + " ms; statements: " +
            string.Join(", ", history.Timings.Select(timing => timing.Rows + " rows in " + timing.Milliseconds + " ms (Relate " + timing.RelateMilliseconds + " ms)")));
    }

    [Fact]
    public async Task AChildThatPrintsItsAnswerAndHangsIsStoppedAndAnIncompleteAnswerIsRefused()
    {
        var shell = OperatingSystem.IsWindows() ? "powershell.exe" : "/bin/sh";
        ProcessStartInfo Start(string script)
        {
            var start = new ProcessStartInfo(shell) { UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in OperatingSystem.IsWindows() ? new[] { "-NoProfile", "-Command", script } : ["-c", script]) start.ArgumentList.Add(argument);
            return start;
        }
        var complete = OperatingSystem.IsWindows()
            ? "[Console]::Out.Write('{\"data\":[{\"a\":1}]}'); [Console]::Out.Flush(); Start-Sleep -Seconds 60"
            : "printf '{\"data\":[{\"a\":1}]}'; sleep 60";
        var clock = Stopwatch.StartNew();
        var answer = await ChildOutput.RunAsync(Start(complete), 4096, TimeSpan.FromSeconds(20), TimeSpan.FromMilliseconds(300), BuildStoreReader.Complete, CancellationToken.None);
        Assert.Null(answer.Failure);
        Assert.True(answer.Stopped);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(15));
        Assert.Equal("{\"data\":[{\"a\":1}]}", System.Text.Encoding.UTF8.GetString(answer.Bytes));

        var partial = OperatingSystem.IsWindows()
            ? "[Console]::Out.Write('{\"data\":[{\"a\":1}'); [Console]::Out.Flush(); Start-Sleep -Seconds 60"
            : "printf '{\"data\":[{\"a\":1}'; sleep 60";
        var refused = await ChildOutput.RunAsync(Start(partial), 4096, TimeSpan.FromSeconds(3), TimeSpan.FromMilliseconds(300), BuildStoreReader.Complete, CancellationToken.None);
        Assert.Equal(ChildFailure.Timeout, refused.Failure);
        Assert.Empty(refused.Bytes);
    }

    [AvaloniaFact]
    public void WithoutABuildStoreTheScopeChooserIsUnchanged()
    {
        var (window, memory, _) = Open(null);
        try
        {
            Assert.Equal(["Workspace", "Task", "Session", "Personal"], Find<ComboBox>(memory, "MemoryScopeChoice").ItemsSource!.Cast<string>());
            Assert.False(Find<StackPanel>(memory, "BuildHistoryPanel").IsVisible);
            Assert.False(Find<MemoryGraphCanvas>(memory, "BuildHistoryCanvas").IsVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task ChoosingBuildHistoryDrawsTheStoreAndSaysWhereItCameFrom()
    {
        var source = new FakeSource(new(Fixture(), null));
        var (window, memory, controller) = Open(source);
        try
        {
            memory.ReducedMotion = true;
            var scope = Find<ComboBox>(memory, "MemoryScopeChoice");
            Assert.Equal(["Workspace", "Task", "Session", "Personal", "Git history"], scope.ItemsSource!.Cast<string>());
            Assert.Equal(0, source.Loads);
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            scope.SelectedItem = "Git history";
            Settle();
            Assert.Equal("Reading demo/constellate-build.rl, read-only…", Find<TextBlock>(memory, "MemoryGraphEmpty").Text);
            // With one store there is nothing to choose between.
            Assert.False(Find<ComboBox>(memory, "BuildHistoryStoreChoice").IsVisible);
            await Loaded(memory);

            var canvas = Find<MemoryGraphCanvas>(memory, "BuildHistoryCanvas");
            Assert.True(canvas.IsEffectivelyVisible);
            Assert.False(Find<MemoryGraphCanvas>(memory, "MemoryGraphCanvas").IsEffectivelyVisible);
            var headline = new MemoryGraphKey(MemoryGraphKind.Revision, Harness + "#1");
            Assert.NotNull(canvas.PositionOf(headline));
            Assert.NotNull(canvas.PositionOf(new(MemoryGraphKind.Area, "docs/reviews")));
            Assert.Equal(new MemoryGraphSelection(headline, null), memory.CurrentGraphSelection);
            Assert.False(Find<Border>(memory, "MemoryGraphCard").IsVisible);
            Assert.False(Find<TextBlock>(memory, "MemoryGraphEmpty").IsVisible);

            var provenance = Find<TextBlock>(memory, "BuildHistoryProvenance");
            Assert.Equal("Build history · 40 nodes and 60 relationships in demo/constellate-build.rl, built from commit 1795fbc · derived from Git, " +
                "not the workspace ledger · read-only · not tied to the replay clock", provenance.Text);
            Assert.Equal(Avalonia.Media.TextWrapping.Wrap, provenance.TextWrapping);
            Assert.True(provenance.IsEffectivelyVisible);
            Assert.StartsWith("Query-result lines drawn for the rule The harness", Find<TextBlock>(memory, "BuildHistoryFocus").Text, StringComparison.Ordinal);
            Find<ToggleButton>(window, "FullDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.True(provenance.IsEffectivelyVisible);
            Find<ToggleButton>(window, "FullDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.True(provenance.IsEffectivelyVisible);

            // The Cypher, exactly as run, with this session's timings; reachable by keyboard and named for a screen reader.
            var cypher = Find<Button>(memory, "BuildHistoryShowCypher");
            Assert.True(cypher.IsEffectivelyVisible && cypher.Focusable && cypher.IsTabStop);
            Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(cypher)));
            Assert.True(cypher.Focus(NavigationMethod.Tab));
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Settle();
            Assert.Equal("Hide the Cypher", cypher.Content);
            var statements = memory.GetLogicalDescendants().OfType<SelectableTextBlock>().Where(item => item.Name == "BuildHistoryStatement").ToArray();
            Assert.Equal(BuildStoreReader.Statements.Select(statement => statement.Cypher), statements.Select(item => item.Text));
            Assert.All(statements, item => Assert.True(item.IsEffectivelyVisible));
            Assert.Contains(memory.GetLogicalDescendants().OfType<TextBlock>(), item => item.Text == "6 rows · answered in 100 ms (Relate's own timing: 10.5 ms)");

            // Choosing another rule redraws its query-result lines; describing them never claims a stored relationship.
            Click(Find<Button>(memory, "MemoryLayoutMixed"));
            Click(Find<Button>(memory, "MemoryGraphRelationships"));
            var row = Find<StackPanel>(memory, "MemoryGraphRecords").Children.OfType<Button>()
                .First(button => button.Tag is MemoryGraphSelection { Edge.Type: BuildHistoryGraph.QueryResult });
            Click(row);
            Assert.Contains(Find<StackPanel>(memory, "MemoryGraphDetails").GetLogicalDescendants().OfType<TextBlock>(),
                item => item.Text == BuildHistoryGraph.QueryResultDescription);
            Click(Find<Button>(memory, "MemoryGraphNodes"));
            Click(Find<StackPanel>(memory, "MemoryGraphRecords").Children.OfType<Button>()
                .Single(button => Equals(button.Tag, new MemoryGraphSelection(new(MemoryGraphKind.Decision, Order), null))));
            Assert.StartsWith("Query-result lines drawn for the rule Execution order: 2 of 5 rows", Find<TextBlock>(memory, "BuildHistoryFocus").Text, StringComparison.Ordinal);

            var legend = Find<Expander>(memory, "MemoryGraphRelationshipLegend");
            legend.IsExpanded = true; Settle();
            Assert.Contains(legend.GetLogicalDescendants().OfType<TextBlock>(), item => item.Text == "QUERY_RESULT · " + BuildHistoryGraph.QueryResultDescription);
            Assert.Contains(legend.GetLogicalDescendants().OfType<TextBlock>(), item => item.Text == "HEAD · " + BuildHistoryGraph.HeadDescription);
            Assert.DoesNotContain(legend.GetLogicalDescendants().OfType<TextBlock>(), item => item.Text!.StartsWith("RECEIVED", StringComparison.Ordinal));
            legend.IsExpanded = false;
            Assert.Equal(1, source.Loads);
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task AMissingStoreShowsItsFailureAsASentenceAndDrawsNothing()
    {
        var missing = Path.Combine(Path.GetTempPath(), "constellate-missing-" + Guid.NewGuid().ToString("N"), "constellate-build.rl");
        var (window, memory, _) = Open(new BuildStoreReader(missing));
        try
        {
            Find<ComboBox>(memory, "MemoryScopeChoice").SelectedItem = "Git history";
            Settle();
            await Loaded(memory);
            var empty = Find<TextBlock>(memory, "MemoryGraphEmpty");
            Assert.Equal("Git history unavailable: no store file at " + missing + ".", empty.Text);
            Assert.False(Find<TextBlock>(memory, "BuildHistoryProvenance").IsVisible);
            Assert.False(Find<Button>(memory, "BuildHistoryShowCypher").IsVisible);
            Assert.Null(Find<MemoryGraphCanvas>(memory, "BuildHistoryCanvas").PositionOf(new(MemoryGraphKind.Revision, Harness + "#1")));
            Assert.False(Directory.Exists(Path.GetDirectoryName(missing)));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task AnUnreadableStoreShowsItsFailureAsASentenceAndIsLeftAsItWas()
    {
        var folder = Path.Combine(Path.GetTempPath(), "constellate-unreadable-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var store = Path.Combine(folder, "constellate-build.rl");
        await File.WriteAllTextAsync(store, "this is not a Relate store");
        var before = Hash(store);
        var (window, memory, _) = Open(new BuildStoreReader(store));
        try
        {
            Find<ComboBox>(memory, "MemoryScopeChoice").SelectedItem = "Git history";
            Settle();
            await Loaded(memory);
            var empty = Find<TextBlock>(memory, "MemoryGraphEmpty");
            Assert.StartsWith("Git history unavailable: ", empty.Text, StringComparison.Ordinal);
            Assert.False(Find<TextBlock>(memory, "BuildHistoryProvenance").IsVisible);
            Assert.False(Find<MemoryGraphCanvas>(memory, "BuildHistoryCanvas").Focusable);
            Assert.Equal(before, Hash(store));
            Assert.Equal([store], Directory.GetFileSystemEntries(folder));
        }
        finally { window.Close(); Directory.Delete(folder, recursive: true); }
    }

    [AvaloniaFact]
    public async Task AStoreOverTheOwnersLimitIsNotDrawnAndTheScreenSaysWhy()
    {
        var (window, memory, _) = Open(new FakeSource(new(Fixture(nodes: 9_000, relationships: 11_001), null)));
        try
        {
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Find<ComboBox>(memory, "MemoryScopeChoice").SelectedItem = "Git history";
            Settle();
            await Loaded(memory);
            Assert.Equal("Git history not drawn: demo/constellate-build.rl holds 20,001 entries (nodes plus relationships), and this view draws " +
                "stores of up to 20,000 entries.", Find<TextBlock>(memory, "MemoryGraphEmpty").Text);
            Assert.True(Find<TextBlock>(memory, "MemoryGraphEmpty").IsEffectivelyVisible);
            var canvas = Find<MemoryGraphCanvas>(memory, "BuildHistoryCanvas");
            Assert.All(Fixture().Rules, row => Assert.Null(canvas.PositionOf(new(MemoryGraphKind.Revision, row.Revision))));
            Assert.False(canvas.Focusable);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task TheReplayClockNeitherReloadsNorMovesBuildHistoryAndLeavingRestoresTheLedgerGraph()
    {
        var source = new FakeSource(new(Fixture(), null));
        var (window, memory, controller) = Open(source);
        try
        {
            memory.ReducedMotion = true;
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            var ledger = Find<MemoryGraphCanvas>(memory, "MemoryGraphCanvas");
            var revision = new MemoryGraphKey(MemoryGraphKind.Revision, "checkpoint-r2");
            Assert.NotNull(ledger.PositionOf(revision));
            Click(Find<Button>(memory, "MemoryGraphZoomIn"));
            var ledgerAt = ledger.PositionOf(revision);
            var ledgerSelection = memory.CurrentGraphSelection;
            var ledgerGraph = memory.CurrentGraph;
            var scope = Find<ComboBox>(memory, "MemoryScopeChoice");
            scope.SelectedItem = "Git history";
            Settle();
            await Loaded(memory);
            // Leaving with the clock where it was finds the ledger graph, its camera and its selection exactly as they were.
            scope.SelectedItem = "Workspace";
            Settle();
            Assert.Equal(ledgerAt, ledger.PositionOf(revision));
            Assert.Equal(ledgerSelection, memory.CurrentGraphSelection);
            Assert.Same(ledgerGraph, memory.CurrentGraph);
            scope.SelectedItem = "Git history";
            Settle();
            var canvas = Find<MemoryGraphCanvas>(memory, "BuildHistoryCanvas");
            Click(Find<Button>(memory, "MemoryGraphZoomIn"));
            var headline = new MemoryGraphKey(MemoryGraphKind.Revision, Harness + "#1");
            var at = canvas.PositionOf(headline);
            var selection = memory.CurrentGraphSelection;

            foreach (var moment in new[] { StoryMoment.Waiting, StoryMoment.Impact, StoryMoment.Passing })
            {
                controller.ShowMoment(moment);
                controller.Seek(Math.Max(1, controller.Scene.Seq - 3));
                Settle();
                Assert.Equal(at, canvas.PositionOf(headline));
                Assert.Equal(selection, memory.CurrentGraphSelection);
            }
            Assert.Equal(1, source.Loads);

            scope.SelectedItem = "Workspace";
            Settle();
            Assert.True(ledger.IsEffectivelyVisible);
            Assert.False(canvas.IsEffectivelyVisible);
            // The clock moved meanwhile, so the ledger graph is the one at the new clock, as it would have been without the visit.
            Assert.True(MemoryGraph.At(controller.Scene, controller.Document, MemoryScope.Workspace, null, controller.HarnessFilter).Nodes.Keys
                .ToHashSet().SetEquals(memory.CurrentGraph.Nodes.Keys));
            Assert.False(Find<StackPanel>(memory, "BuildHistoryPanel").IsVisible);

            // Back again: the store is not read twice and its camera is where it was.
            scope.SelectedItem = "Git history";
            Settle();
            Assert.Equal(at, canvas.PositionOf(headline));
            Assert.Equal(selection, memory.CurrentGraphSelection);
            Assert.Equal(1, source.Loads);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task TheBuildGraphArrivesInLevelsAndLessMotionTurnsItOff()
    {
        var (window, memory, _) = Open(new FakeSource(new(Fixture(), null)));
        try
        {
            memory.ReducedMotion = false;
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Find<ComboBox>(memory, "MemoryScopeChoice").SelectedItem = "Git history";
            Settle();
            await Loaded(memory);
            var canvas = Find<MemoryGraphCanvas>(memory, "BuildHistoryCanvas");
            Assert.True(canvas.IsRevealing);
            Assert.True(canvas.MotionRunning);
            memory.ReducedMotion = true;
            Assert.False(canvas.IsRevealing);
            Assert.False(canvas.MotionRunning);
            Click(Find<Button>(memory, "MemoryLayoutMixed"));
            Click(Find<StackPanel>(memory, "MemoryGraphRecords").Children.OfType<Button>()
                .Single(button => Equals(button.Tag, new MemoryGraphSelection(new(MemoryGraphKind.Decision, Order), null))));
            Assert.False(canvas.IsRevealing);
            Assert.False(canvas.MotionRunning);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task TheCommittedStoreRendersLegiblyAt1440By900()
    {
        var store = CommittedStore();
        var before = Hash(store);
        var (window, memory, _) = Open(new BuildStoreReader(store), 1440, 900);
        try
        {
            memory.ReducedMotion = true;
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Find<ComboBox>(memory, "MemoryScopeChoice").SelectedItem = "Git history";
            Settle();
            await Loaded(memory);
            Settle();
            var canvas = Find<MemoryGraphCanvas>(memory, "BuildHistoryCanvas");
            Assert.True(Find<TextBlock>(memory, "BuildHistoryProvenance").IsEffectivelyVisible);
            Assert.NotNull(memory.BuildHistoryLoadMilliseconds);
            TestContext.Current.TestOutputHelper?.WriteLine("Build history scope, first open, all statements: " + memory.BuildHistoryLoadMilliseconds + " ms");
            var headline = new MemoryGraphKey(MemoryGraphKind.Revision, Harness + "#1");
            Assert.NotNull(canvas.PositionOf(headline));
            var viewport = new Rect(canvas.Bounds.Size);
            using (var frame = window.CaptureRenderedFrame())
            {
                Assert.NotNull(frame);
                var folder = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(folder);
                frame.Save(Path.Combine(folder, "build-history-graph-1440x900.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            }

            // The finding is legible: every area the headline revision left files in is named and every line carries its count.
            var lines = memory.CurrentGraph.Edges.Where(edge => edge.Type == BuildHistoryGraph.QueryResult).ToArray();
            Assert.NotEmpty(lines);
            Assert.All(lines, edge => Assert.Equal(headline, edge.From));
            Assert.All(memory.CurrentGraph.Nodes.Keys.Where(key => key.Kind == MemoryGraphKind.Area), key =>
                Assert.Contains(canvas.LabelBounds, label => label.Node == key && viewport.Contains(label.Bounds)));
            Assert.Equal(lines.Length, canvas.EdgeCaptions.Count(caption => caption.Edge.Type == BuildHistoryGraph.QueryResult));
            Assert.Contains(canvas.LabelBounds, label => label.Node == headline);
            Assert.Equal(0, canvas.HiddenCaptions);
            Assert.False(Find<TextBlock>(memory, "BuildHistoryHiddenCounts").IsVisible);

            // Nothing overlaps: names, counts and the nodes they describe.
            foreach (var (node, bounds) in canvas.LabelBounds)
                Assert.DoesNotContain(canvas.LabelBounds, other => other.Node != node && other.Bounds.Intersects(bounds));
            foreach (var caption in canvas.EdgeCaptions)
            {
                Assert.True(viewport.Contains(caption.Bounds));
                Assert.DoesNotContain(canvas.EdgeCaptions, other => other.Edge != caption.Edge && other.Bounds.Intersects(caption.Bounds));
                Assert.DoesNotContain(canvas.LabelBounds, label => label.Bounds.Intersects(caption.Bounds));
            }

            // Full detail with the Cypher open: the statements as run and this session's timings.
            Find<ToggleButton>(window, "FullDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Click(Find<Button>(memory, "BuildHistoryShowCypher"));
            Assert.True(Find<TextBlock>(memory, "BuildHistoryProvenance").IsEffectivelyVisible);
            Assert.Equal(BuildStoreReader.Statements.Count, memory.GetLogicalDescendants().OfType<TextBlock>().Count(item =>
                item.Name == "BuildHistoryAnswered" && item.Text!.Contains(" · answered in ", StringComparison.Ordinal)));
            // The open Cypher leaves the graph less room. Counts that no longer fit are said, never silently dropped.
            Settle();
            var note = Find<TextBlock>(memory, "BuildHistoryHiddenCounts");
            Assert.Equal(canvas.HiddenCaptions > 0, note.IsVisible);
            if (note.IsVisible) Assert.StartsWith(canvas.HiddenCaptions + " of " + lines.Length + " file counts are not shown", note.Text, StringComparison.Ordinal);
            foreach (var (node, bounds) in canvas.LabelBounds)
                Assert.DoesNotContain(canvas.LabelBounds, other => other.Node != node && other.Bounds.Intersects(bounds));
            using (var frame = window.CaptureRenderedFrame())
            {
                Assert.NotNull(frame);
                frame.Save(Path.Combine(AppContext.BaseDirectory, "Rendered", "build-history-cypher-1440x900.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            }
            Assert.Equal(before, Hash(store));
        }
        finally { window.Close(); }
    }

    private const string Toolchain = "AGENTS.md|## Toolchain";

    private static BuildHistory OutsideFixture() => new(
        FixtureStore("outside", "relate.rl"), "bd56080d070f730d76c90dc3d85ba3daef1478b1", "git", 6472, 8585,
        [
            new(Toolchain, "## Toolchain", "AGENTS.md", Toolchain + "#1", 1, "2026-01-10T09:00:00Z", "- MSRV: Rust 1.88", "1111111", false, null),
            new(Toolchain, "## Toolchain", "AGENTS.md", Toolchain + "#2", 2, "2026-11-24T09:00:00Z", "- MSRV: Rust 1.99, pinned 1.99.1 (ADR-0671)", "deb659e", true, Toolchain + "#1")
        ],
        [new(Toolchain + "#1", 300, "2026-01-10", "2026-11-24")],
        [new(Toolchain + "#1", "relate/relate-executor", 134), new(Toolchain + "#1", "surfaces/relate-cli", 52)],
        BuildStoreReader.OutsideStatements.Select((statement, index) => new BuildStatementTiming(statement, 200 + index, 20.5 + index, 2)).ToArray())
    { Outside = new("https://github.com/relatedb/relate", "Apache-2.0", null) };

    [Fact]
    public void EveryStatementIsAConstantReadOnlyAndUnboundedInRows()
    {
        // Both kinds share three statements; only the per-area one differs, because an outside store has LAST_CHANGED_BY and no TOUCHED.
        Assert.Equal(BuildStoreReader.Statements.Take(3), BuildStoreReader.OutsideStatements.Take(3));
        Assert.Contains("TOUCHED", BuildStoreReader.Statements[3].Cypher, StringComparison.Ordinal);
        Assert.Contains("LAST_CHANGED_BY", BuildStoreReader.OutsideStatements[3].Cypher, StringComparison.Ordinal);
        Assert.DoesNotContain("TOUCHED", BuildStoreReader.OutsideStatements[3].Cypher, StringComparison.Ordinal);
        foreach (var statement in BuildStoreReader.Statements.Concat(BuildStoreReader.OutsideStatements).Distinct())
        {
            // No parameter and no write clause: the text is what the app was built with, and it only reads.
            Assert.DoesNotContain("$", statement.Cypher, StringComparison.Ordinal);
            foreach (var write in new[] { "CREATE", "MERGE", "SET ", "DELETE", "REMOVE", "DROP", "LOAD CSV" })
                Assert.DoesNotContain(write, statement.Cypher, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(["query", statement.Cypher, "-d", @"C:\store.rl", "--read-only", "--json", "--max-rows", "0"],
                BuildStoreReader.Arguments(statement, @"C:\store.rl"));
        }
    }

    [Fact]
    public void ReplayOptionsAcceptAbsoluteOutsideStoresAfterTheBuildStore()
    {
        var build = Path.Combine(Path.GetTempPath(), "demo", "constellate-build.rl");
        var relate = Path.Combine(Path.GetTempPath(), "demo", "outside", "relate.rl");
        var goose = Path.Combine(Path.GetTempPath(), "demo", "outside", "goose.rl");
        var both = ReplayOptions.Parse(["--build-store", build, "--outside-stores", relate + Path.PathSeparator + goose]);
        Assert.Equal([relate, goose], both.OutsideStorePaths);
        Assert.Equal([build, relate, goose], both.GitHistoryStorePaths);
        Assert.Equal([relate], ReplayOptions.Parse(["--outside-stores", relate]).GitHistoryStorePaths);
        Assert.Empty(ReplayOptions.Parse(["--events", "x.jsonl"]).GitHistoryStorePaths);
        Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--outside-stores", "demo/outside/relate.rl"]));
        Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--outside-stores", relate + Path.PathSeparator + "goose.rl"]));
        Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--outside-stores", Path.PathSeparator.ToString()]));
        Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--outside-stores", relate, "--outside-stores", goose]));
    }

    [Fact]
    public void AnOutsideStoreSaysWhichRepositoryItIsAndThatItIsNotTheLedger()
    {
        var history = OutsideFixture();
        Assert.Equal("Agent instructions of relatedb/relate · 6,472 nodes and 8,585 relationships in outside/relate.rl, built from commit bd56080 · " +
            "Apache-2.0 · derived from Git, not the workspace ledger · no person's name is stored · read-only · not tied to the replay clock",
            MemoryView.Provenance(history));
        var scoped = history with { Outside = new("https://github.com/block/goose", "Apache-2.0", "2025-09-01") };
        Assert.Contains("Agent instructions of block/goose · ", MemoryView.Provenance(scoped), StringComparison.Ordinal);
        Assert.Contains(", built from commit bd56080, commits since 2025-09-01 · ", MemoryView.Provenance(scoped), StringComparison.Ordinal);
        var unreported = history with { Outside = new(null, null, null) };
        Assert.StartsWith("Agent instructions of a repository not reported · ", MemoryView.Provenance(unreported), StringComparison.Ordinal);
        Assert.Contains(" · licence not reported · ", MemoryView.Provenance(unreported), StringComparison.Ordinal);
        // The build store keeps its own line.
        Assert.StartsWith("Build history · ", MemoryView.Provenance(Fixture()), StringComparison.Ordinal);

        // Its query-result lines say what an outside store can know: a file's last change, not every change.
        var graph = BuildHistoryGraph.Create(history, new(Toolchain, null));
        var lines = graph.Edges.Where(edge => edge.Type == BuildHistoryGraph.QueryResult).ToArray();
        Assert.Equal(["134 files", "52 files"], lines.Select(edge => edge.Caption!).Order(StringComparer.Ordinal));
        Assert.All(lines, edge => Assert.Equal(BuildHistoryGraph.OutsideQueryResultDescription, MemoryGraph.Describe(edge)));
        Assert.Contains("last change", BuildHistoryGraph.OutsideQueryResultDescription, StringComparison.Ordinal);
        Assert.Equal(Toolchain + "#1", BuildHistoryGraph.HeadlineOf(history));
        Assert.Null(BuildHistoryGraph.HeadlineOf(history with { Outside = new("https://example.org/other", null, null) }));
        Assert.Equal(Harness + "#1", BuildHistoryGraph.HeadlineOf(Fixture()));
    }

    [Fact]
    public void ARuleWhoseHeadingLeftTheTreeIsNotCalledReplaced()
    {
        const string Gone = "AGENTS.md|## Old section";
        var history = OutsideFixture();
        history = history with
        {
            Rules =
            [
                .. history.Rules.Select(row => row with { InTree = true }),
                new(Gone, "## Old section", "AGENTS.md", Gone + "#1", 1, "2026-02-01T09:00:00Z", "First words.", "2222222", false, null) { InTree = false },
                new(Gone, "## Old section", "AGENTS.md", Gone + "#2", 2, "2026-03-01T09:00:00Z", "Second words.", "3333333", false, Gone + "#1") { InTree = false },
                new("AGENTS.md|## Lone", "## Lone", "AGENTS.md", "AGENTS.md|## Lone#1", 1, "2026-04-01T09:00:00Z", "Only words.", "4444444", false, null) { InTree = false }
            ]
        };
        var graph = BuildHistoryGraph.Create(history, BuildHistoryFocus.None);
        MemoryGraphNode Revision(string id) => graph.Nodes[new(MemoryGraphKind.Revision, id)];

        // Newer words replaced R1; no revision is newer than R2 and the rule is not in the tree. A lone revision of an ended rule is not replaced either.
        // The label does not say these were the rule's last words: revisions are distinct texts, and earlier words can come back.
        Assert.Equal("R1 · replaced", Revision(Gone + "#1").Label);
        Assert.Contains(("State", (string?)"replaced"), Revision(Gone + "#1").Facts);
        foreach (var ended in new[] { Gone + "#2", "AGENTS.md|## Lone#1" })
        {
            Assert.EndsWith(" · rule ended", Revision(ended).Label, StringComparison.Ordinal);
            Assert.Contains(("State", (string?)BuildHistoryGraph.Ended), Revision(ended).Facts);
            Assert.DoesNotContain(Revision(ended).Facts, fact => fact.Label == "State" && fact.Value is "replaced" or "superseded" or "current");
        }
        Assert.Equal("R2 · current", Revision(Toolchain + "#2").Label);
        Assert.Equal("R1 · replaced", Revision(Toolchain + "#1").Label);
        Assert.DoesNotContain(graph.Edges, edge => edge.Type == "HEAD" && edge.From.Id is Gone or "AGENTS.md|## Lone");
        Assert.Contains(("Rule in the tree of the built commit", (string?)"no, so the rule has no HEAD"), graph.Nodes[new(MemoryGraphKind.Decision, Gone)].Facts);
        Assert.Contains(("Rule in the tree of the built commit", (string?)"yes"), graph.Nodes[new(MemoryGraphKind.Decision, Toolchain)].Facts);
        // SUPERSEDES is described as both importers make it: distinct texts in first-seen order.
        Assert.All(graph.Edges.Where(edge => edge.Type == "SUPERSEDES"), edge => Assert.Equal(BuildHistoryGraph.SupersedesDescription, MemoryGraph.Describe(edge)));
        Assert.Contains("distinct texts in the order each was first seen", BuildHistoryGraph.SupersedesDescription, StringComparison.Ordinal);
        Assert.Equal(BuildHistoryGraph.SupersedesDescription, BuildHistoryGraph.OutsideRelationships["SUPERSEDES"]);

        // The build store records no inTree: its rule cards say nothing about it, and a revision the store neither points to
        // nor replaces is not reported rather than given a state.
        var build = BuildHistoryGraph.Create(Fixture(), BuildHistoryFocus.None);
        Assert.DoesNotContain(build.Nodes.Values.SelectMany(node => node.Facts), fact => fact.Label == "Rule in the tree of the built commit");
        Assert.Equal(("not reported", "not reported"), BuildHistoryGraph.State(Fixture().Rules[0] with { Supersedes = null }, superseded: false));
    }

    public static TheoryData<string, string, long, long, string?, int> OutsideStores => new()
    {
        // Name, repository, nodes, relationships and scope as demo/outside/README.md records them; the per-area rows as its query 02b observed.
        { "relate", "https://github.com/relatedb/relate", 6472, 8585, null, 2006 },
        { "goose", "https://github.com/block/goose", 6977, 12011, "2025-09-01", 781 },
        { "browser-use", "https://github.com/browser-use/browser-use", 5713, 14148, "2025-09-01", 10 }
    };

    [Theory]
    [MemberData(nameof(OutsideStores))]
    public async Task EachCommittedOutsideStoreIsReadWholeAndLeftUnchanged(string name, string repository, long nodes, long relationships, string? since, int areaRows)
    {
        var store = OutsideStore(name);
        var folder = Path.GetDirectoryName(store)!;
        var before = Hash(store);
        var listing = Directory.GetFileSystemEntries(folder).Order(StringComparer.Ordinal).ToArray();
        var load = await new BuildStoreReader(store).LoadAsync(CancellationToken.None);
        Assert.Null(load.Failure);
        var history = load.History!;
        Assert.True(history.WithinLimit);
        Assert.Equal(new OutsideOrigin(repository, history.Outside!.Licence, since), history.Outside);
        Assert.False(string.IsNullOrEmpty(history.Outside.Licence));
        Assert.Equal((nodes, relationships), (history.Nodes, history.Relationships));
        Assert.Equal(BuildStoreReader.OutsideStatements, history.Timings.Select(timing => timing.Statement));

        // Separate statements, each run the same read-only way, count what the view must have read whole.
        var binary = ReplayBinary.Resolve(null);
        Assert.Equal(await Count(binary, store, "MATCH (v:Revision) RETURN count(v) AS value"), history.Rules.Count);
        const string replaced = "MATCH (d:Decision)-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(old:Revision) " +
            "MATCH (newer:Revision)-[:SUPERSEDES]->(old) MATCH (newer)-[:INTRODUCED_BY]->(replacing:Commit) " +
            "MATCH (old)<-[:INCLUDES]-(b:Brief)<-[:MADE_UNDER]-(c:Commit)<-[:LAST_CHANGED_BY]-(f:File) " +
            "WHERE c <> replacing AND NOT EXISTS { (b)-[:INCLUDES]->(current) } ";
        Assert.Equal(await Count(binary, store, replaced + "WITH DISTINCT old.id AS revision, f.area AS area RETURN count(*) AS value"), history.Areas.Count);
        Assert.Equal(areaRows, history.Areas.Count);

        var graph = BuildHistoryGraph.Create(history, BuildHistoryFocus.None);
        Assert.Equal(await Count(binary, store, "MATCH (d:Decision) WHERE EXISTS { (:Revision {decision: d.key}) } RETURN count(d) AS value"),
            graph.Nodes.Keys.Count(key => key.Kind == MemoryGraphKind.Decision));
        Assert.Equal(await Count(binary, store, "MATCH (:Decision)-[r:HEAD]->(:Revision) RETURN count(r) AS value"), graph.Edges.Count(edge => edge.Type == "HEAD"));
        Assert.Equal(await Count(binary, store, "MATCH (:Revision)-[r:SUPERSEDES]->(:Revision) RETURN count(r) AS value"), graph.Edges.Count(edge => edge.Type == "SUPERSEDES"));
        Assert.NotNull(BuildHistoryGraph.HeadlineOf(history));

        // Each revision's state is what the store holds: replaced only when newer words SUPERSEDE it; where a rule is not in
        // the tree, its revision with no newer one says so and is not called replaced; no revision is left without a state.
        var states = graph.Nodes.Values.Where(node => node.Key.Kind == MemoryGraphKind.Revision)
            .Select(node => node.Facts.Single(fact => fact.Label == "State").Value).ToArray();
        Assert.Equal(await Count(binary, store, "MATCH (v:Revision) WHERE EXISTS { (:Revision)-[:SUPERSEDES]->(v) } RETURN count(v) AS value"),
            states.Count(state => state == "replaced"));
        Assert.Equal(await Count(binary, store, "MATCH (d:Decision {inTree: false}) MATCH (v:Revision {decision: d.key}) " +
            "WHERE NOT EXISTS { (:Revision)-[:SUPERSEDES]->(v) } RETURN count(v) AS value"), states.Count(state => state == BuildHistoryGraph.Ended));
        Assert.Equal(await Count(binary, store, "MATCH (:Decision)-[:HEAD]->(v:Revision) RETURN count(v) AS value"), states.Count(state => state == "current"));
        Assert.DoesNotContain("not reported", states);

        var provenance = MemoryView.Provenance(history);
        Assert.StartsWith("Agent instructions of " + repository["https://github.com/".Length..] + " · ", provenance, StringComparison.Ordinal);
        Assert.Contains("derived from Git, not the workspace ledger · no person's name is stored · read-only", provenance, StringComparison.Ordinal);
        Assert.Contains(", built from commit " + history.BuiltFrom[..7], provenance, StringComparison.Ordinal);

        Assert.Equal(before, Hash(store));
        Assert.Equal(listing, Directory.GetFileSystemEntries(folder).Order(StringComparer.Ordinal).ToArray());
        TestContext.Current.TestOutputHelper?.WriteLine(name + ": " +
            string.Join(", ", history.Timings.Select(timing => timing.Rows + " rows in " + timing.Milliseconds + " ms (Relate " + timing.RelateMilliseconds + " ms)")));
    }

    [AvaloniaFact]
    public async Task TheStoreChooserSwitchesStoresAndReadsEachOnce()
    {
        var build = new FakeSource(new(Fixture(), null));
        var relate = new FakeSource(new(OutsideFixture(), null));
        var (window, memory, _) = OpenStores([build, relate]);
        try
        {
            memory.ReducedMotion = true;
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Find<ComboBox>(memory, "MemoryScopeChoice").SelectedItem = "Git history";
            Settle();
            await Loaded(memory);
            var stores = Find<ComboBox>(memory, "BuildHistoryStoreChoice");
            Assert.True(stores.IsEffectivelyVisible);
            Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(stores)));
            Assert.Equal(["demo/constellate-build.rl", "outside/relate.rl"], stores.ItemsSource!.Cast<string>());
            Assert.Equal((1, 0), (build.Loads, relate.Loads));
            var provenance = Find<TextBlock>(memory, "BuildHistoryProvenance");
            Assert.StartsWith("Build history · ", provenance.Text, StringComparison.Ordinal);

            stores.SelectedIndex = 1;
            Settle();
            Assert.Equal("Reading outside/relate.rl, read-only…", Find<TextBlock>(memory, "MemoryGraphEmpty").Text);
            await Loaded(memory);
            Assert.Equal((1, 1), (build.Loads, relate.Loads));
            Assert.Equal(MemoryView.Provenance(OutsideFixture()), provenance.Text);
            Assert.True(provenance.IsEffectivelyVisible);
            var canvas = Find<MemoryGraphCanvas>(memory, "BuildHistoryCanvas");
            var headline = new MemoryGraphKey(MemoryGraphKind.Revision, Toolchain + "#1");
            Assert.NotNull(canvas.PositionOf(headline));
            Assert.Null(canvas.PositionOf(new(MemoryGraphKind.Revision, Harness + "#1")));
            Assert.Equal(new MemoryGraphSelection(headline, null), memory.CurrentGraphSelection);
            Assert.StartsWith("Query-result lines drawn for the rule ## Toolchain: 2 of 2 rows, 186 files last changed while " + Toolchain + "#1 (R1 · replaced) stood, not counting files last changed by the commit that replaced these words.",
                Find<TextBlock>(memory, "BuildHistoryFocus").Text, StringComparison.Ordinal);

            // The Cypher shown is the outside form, as run against this store.
            Click(Find<Button>(memory, "BuildHistoryShowCypher"));
            Assert.Equal(BuildStoreReader.OutsideStatements.Select(statement => statement.Cypher),
                memory.GetLogicalDescendants().OfType<SelectableTextBlock>().Where(item => item.Name == "BuildHistoryStatement").Select(item => item.Text));
            Assert.Contains(memory.GetLogicalDescendants().OfType<TextBlock>(), item => item.Text != null && item.Text.EndsWith("against outside/relate.rl. The text is fixed in the app; no input is placed in it.", StringComparison.Ordinal));
            var legend = Find<Expander>(memory, "MemoryGraphRelationshipLegend");
            legend.IsExpanded = true; Settle();
            Assert.Contains(legend.GetLogicalDescendants().OfType<TextBlock>(), item => item.Text == "QUERY_RESULT · " + BuildHistoryGraph.OutsideQueryResultDescription);
            legend.IsExpanded = false; Settle();

            // Back to the build store: its answer is kept, not read again, and its own words return.
            stores.SelectedIndex = 0;
            Settle();
            Assert.Equal((1, 1), (build.Loads, relate.Loads));
            Assert.StartsWith("Build history · ", provenance.Text, StringComparison.Ordinal);
            Assert.NotNull(canvas.PositionOf(new(MemoryGraphKind.Revision, Harness + "#1")));
            Assert.Null(canvas.PositionOf(headline));
            Assert.Equal(new MemoryGraphSelection(new(MemoryGraphKind.Revision, Harness + "#1"), null), memory.CurrentGraphSelection);
            Assert.False(Find<ScrollViewer>(memory, "BuildHistoryCypherScroll").IsVisible);
            legend.IsExpanded = true; Settle();
            Assert.Contains(legend.GetLogicalDescendants().OfType<TextBlock>(), item => item.Text == "QUERY_RESULT · " + BuildHistoryGraph.QueryResultDescription);

            // Leaving the scope restores the ledger; the chooser is part of the scope only.
            Find<ComboBox>(memory, "MemoryScopeChoice").SelectedItem = "Workspace";
            Settle();
            Assert.False(stores.IsEffectivelyVisible);
            Assert.True(Find<MemoryGraphCanvas>(memory, "MemoryGraphCanvas").IsEffectivelyVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task RelatesOwnRepositoryRendersAt1440By900AndIsLeftUnchanged()
    {
        var build = CommittedStore();
        var relate = OutsideStore("relate");
        var before = (Hash(build), Hash(relate));
        var (window, memory, _) = OpenStores([new BuildStoreReader(build), new BuildStoreReader(relate)], 1440, 900);
        try
        {
            memory.ReducedMotion = true;
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Find<ComboBox>(memory, "MemoryScopeChoice").SelectedItem = "Git history";
            Settle();
            await Loaded(memory);
            Find<ComboBox>(memory, "BuildHistoryStoreChoice").SelectedIndex = 1;
            Settle();
            await Loaded(memory);
            Settle();
            Assert.Null(Find<TextBlock>(memory, "MemoryGraphEmpty") is { IsVisible: true } empty ? empty.Text : null);
            var canvas = Find<MemoryGraphCanvas>(memory, "BuildHistoryCanvas");
            var provenance = Find<TextBlock>(memory, "BuildHistoryProvenance");
            Assert.True(provenance.IsEffectivelyVisible);
            Assert.Equal("Agent instructions of relatedb/relate · 6,472 nodes and 8,585 relationships in outside/relate.rl, built from commit bd56080 · " +
                "Apache-2.0 · derived from Git, not the workspace ledger · no person's name is stored · read-only · not tied to the replay clock", provenance.Text);
            var headline = new MemoryGraphKey(MemoryGraphKind.Revision, "AGENTS.md|## Toolchain#1");
            Assert.NotNull(canvas.PositionOf(headline));
            var lines = memory.CurrentGraph.Edges.Where(edge => edge.Type == BuildHistoryGraph.QueryResult).ToArray();
            Assert.NotEmpty(lines);
            Assert.All(lines, edge => Assert.Equal(headline, edge.From));
            // The README's finding: 1,452 files in all were last changed while the 1.88 words stood, and not since.
            Assert.EndsWith("1,452 files last changed while AGENTS.md|## Toolchain#1 (R1 · replaced) stood, not counting files last changed by the commit that replaced these words. 45 replaced revisions have such areas; " +
                "select a rule, a revision or an area to draw its lines.", Find<TextBlock>(memory, "BuildHistoryFocus").Text, StringComparison.Ordinal);
            // Both row counts are written with thousands separators, as the file count is.
            Assert.Contains(": " + lines.Length + " of 2,006 rows, 1,452 files last changed while ", Find<TextBlock>(memory, "BuildHistoryFocus").Text, StringComparison.Ordinal);
            using (var frame = window.CaptureRenderedFrame())
            {
                Assert.NotNull(frame);
                var folder = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(folder);
                frame.Save(Path.Combine(folder, "git-history-relate-1440x900.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            }

            // Nothing overlaps; counts that find no room are said, never silently dropped.
            foreach (var (node, bounds) in canvas.LabelBounds)
                Assert.DoesNotContain(canvas.LabelBounds, other => other.Node != node && other.Bounds.Intersects(bounds));
            foreach (var caption in canvas.EdgeCaptions)
                Assert.DoesNotContain(canvas.EdgeCaptions, other => other.Edge != caption.Edge && other.Bounds.Intersects(caption.Bounds));
            var note = Find<TextBlock>(memory, "BuildHistoryHiddenCounts");
            Assert.Equal(canvas.HiddenCaptions > 0, note.IsVisible);
            if (note.IsVisible) Assert.StartsWith(canvas.HiddenCaptions + " of " + lines.Length + " file counts are not shown", note.Text, StringComparison.Ordinal);
            TestContext.Current.TestOutputHelper?.WriteLine("relate: " + lines.Length + " lines, " + canvas.HiddenCaptions + " counts hidden, first open " +
                memory.BuildHistoryLoadMilliseconds + " ms, graph area " + canvas.Bounds.Width + " x " + canvas.Bounds.Height);
            // The page around the store says what it is: not the ledger's heading, explanation or "Recorded, not inferred".
            Assert.Equal((MainWindow.GitHistoryHeading, MainWindow.GitHistoryHeadingTip, MainWindow.GitHistorySubtitle, MainWindow.GitHistorySource, false), Header(window));
        }
        finally { window.Close(); }
        Assert.Equal(before, (Hash(build), Hash(relate)));
    }

    [AvaloniaFact]
    public async Task TheHeaderAboveGitHistorySaysWhatTheStoresAreAndLeavingRestoresTheLedgersWords()
    {
        var (window, memory, controller) = Open(new FakeSource(new(Fixture(), null)));
        try
        {
            memory.ReducedMotion = true;
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            var scope = Find<ComboBox>(memory, "MemoryScopeChoice");
            var git = ("Agent instructions in Git history", "Stores derived from Git commits, opened read-only. They are not this workspace's ledger.",
                "Read-only stores derived from Git commits. This is not the workspace ledger.",
                "Derived from Git. No session, agent or person is recorded in these stores.", false);
            Assert.Equal(git, (MainWindow.GitHistoryHeading, MainWindow.GitHistoryHeadingTip, MainWindow.GitHistorySubtitle, MainWindow.GitHistorySource, false));

            // The ledger's header, as it stands today in the Memory view at Essential.
            var essential = Header(window);
            Assert.Equal("Shared rules and revision history", essential.Heading);
            Assert.StartsWith("This task at a glance: the rule, its result and the next step;", essential.HeadingTip, StringComparison.Ordinal);
            Assert.Equal("Rules and their recorded history.", essential.Subtitle);
            Assert.True(essential.Explanation);
            Assert.StartsWith("Explanation: the importer writes rows", Find<TextBlock>(window, "RuleMeaning").Text, StringComparison.Ordinal);
            var ledgerHeight = memory.Bounds.Height;

            scope.SelectedItem = "Git history";
            Settle();
            await Loaded(memory);
            Assert.Equal(git, Header(window));
            // Without the explanation paragraph the header is shorter, so the view below it is taller.
            Assert.True(memory.Bounds.Height > ledgerHeight, memory.Bounds.Height + " > " + ledgerHeight);
            scope.SelectedItem = "Workspace";
            Settle();
            Assert.Equal(essential, Header(window));
            Assert.Equal(ledgerHeight, memory.Bounds.Height);

            // Full detail: the ledger's header there, the same Git history words, and the ledger's header back.
            var detail = Find<ToggleButton>(window, "FullDetail");
            detail.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            var full = Header(window);
            Assert.NotEqual(essential.Heading, full.Heading);
            scope.SelectedItem = "Git history";
            Settle();
            Assert.Equal(git, Header(window));
            scope.SelectedItem = "Workspace";
            Settle();
            Assert.Equal(full, Header(window));

            // Changing the level inside the scope keeps the Git history words; leaving shows what that level shows without the visit.
            scope.SelectedItem = "Git history";
            Settle();
            Find<ToggleButton>(window, "EssentialDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(git, Header(window));
            detail.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(git, Header(window));
            scope.SelectedItem = "Workspace";
            Settle();
            Assert.Equal(full, Header(window));
            Find<ToggleButton>(window, "EssentialDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(essential, Header(window));

            // Another view has its own header while the scope stays chosen; coming back shows the Git history words again.
            scope.SelectedItem = "Git history";
            Settle();
            controller.SetView(ReplayView.Timeline);
            Settle();
            var timeline = Header(window);
            Assert.Equal("Recorded work in time", timeline.Heading);
            Assert.NotEqual(MainWindow.GitHistoryHeadingTip, timeline.HeadingTip);
            Assert.NotEqual(MainWindow.GitHistorySubtitle, timeline.Subtitle);
            Assert.NotEqual(MainWindow.GitHistorySource, timeline.Source);
            Assert.True(timeline.Explanation);
            controller.SetView(ReplayView.Memory);
            Settle();
            Assert.Equal(git, Header(window));
            scope.SelectedItem = "Workspace";
            Settle();
            Assert.Equal(essential, Header(window));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task AboveGitHistoryTheLedgersConnectionNoticeAndFeedErrorStillShow()
    {
        const string Notice = "Controlled connected workspace", Lost = "Controlled ledger connection unavailable";
        var controller = new ReplayController(ReplayTests.Story());
        controller.Connect(Notice);
        controller.SetView(ReplayView.Memory);
        var window = App.CreateWindow(controller);
        window.AttachBuildHistory(new FakeSource(new(Fixture(), null)));
        window.Show();
        Settle();
        try
        {
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            memory.ReducedMotion = true;
            var scope = Find<ComboBox>(memory, "MemoryScopeChoice");
            var detail = Find<ToggleButton>(window, "FullDetail");
            Assert.EndsWith(" · " + Notice, Header(window).Source, StringComparison.Ordinal);
            scope.SelectedItem = "Git history";
            Settle();
            await Loaded(memory);
            Assert.Equal(MainWindow.GitHistorySource + " · " + Notice, Header(window).Source);

            // The feed fails while the scope is shown: the error follows the Git sentence, as it follows the ledger's source line.
            controller.FeedUnavailable(Lost);
            Settle();
            var carried = " · " + Notice + "\n" + Lost;
            Assert.Equal(MainWindow.GitHistorySource + carried, Header(window).Source);
            detail.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(MainWindow.GitHistorySource + carried, Header(window).Source);
            scope.SelectedItem = "Workspace";
            Settle();
            Assert.StartsWith("Source: ", Header(window).Source, StringComparison.Ordinal);
            Assert.EndsWith(carried, Header(window).Source, StringComparison.Ordinal);
            Find<ToggleButton>(window, "EssentialDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.StartsWith("Source: ", Header(window).Source, StringComparison.Ordinal);
            Assert.EndsWith(carried, Header(window).Source, StringComparison.Ordinal);
        }
        finally { window.Close(); }
    }

    /// <summary>The page's heading block: heading and its tooltip, subtitle, source line, and whether the importer explanation paragraph shows.</summary>
    private static (string? Heading, string? HeadingTip, string? Subtitle, string? Source, bool Explanation) Header(MainWindow window) =>
        (Find<TextBlock>(window, "ViewHeading").Text, ToolTip.GetTip(Find<TextBlock>(window, "ViewHeading")) as string,
            Find<TextBlock>(window, "ViewSubtitle").Text, Find<TextBlock>(window, "SourceContext").Text,
            Find<TextBlock>(window, "RuleMeaning").IsEffectivelyVisible);

    private static string OutsideStore(string name) =>
        Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(CommittedStore())!)!, "demo", "outside", name + ".rl");

    private sealed class FakeSource(BuildHistoryLoad load) : IBuildHistorySource
    {
        private int loads;
        public int Loads => loads;
        public string StorePath => load.History?.StorePath ?? FixtureStore("constellate-build.rl");
        public Task<BuildHistoryLoad> LoadAsync(CancellationToken ct) { Interlocked.Increment(ref loads); return Task.FromResult(load); }
    }

    private static (MainWindow Window, MemoryView Memory, ReplayController Controller) Open(IBuildHistorySource? source, double width = 1440, double height = 900) =>
        OpenStores(source is null ? [] : [source], width, height);

    private static (MainWindow Window, MemoryView Memory, ReplayController Controller) OpenStores(IBuildHistorySource[] sources, double width = 1440, double height = 900)
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Memory);
        var window = App.CreateWindow(controller);
        if (sources.Length > 0) window.AttachBuildHistory(sources);
        window.Width = width; window.Height = height;
        window.Show();
        Settle();
        return (window, Find<MemoryView>(window, "LedgerMemoryView"), controller);
    }

    private static async Task Loaded(MemoryView memory)
    {
        var loading = memory.BuildHistoryLoading ?? throw new InvalidOperationException("The scope did not start reading.");
        var clock = Stopwatch.StartNew();
        while (!loading.IsCompleted && clock.Elapsed < TimeSpan.FromSeconds(90)) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(loading.IsCompleted);
        Settle();
    }

    internal static string CommittedStore()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "demo", "constellate-build.rl");
            if (File.Exists(candidate)) return candidate;
        }
        throw new FileNotFoundException("demo/constellate-build.rl is not above the test folder.");
    }

    private static string Hash(string path) { using var file = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(file)); }

    private static async Task<long> Count(string binary, string store, string cypher)
    {
        var start = new ProcessStartInfo(binary) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
            RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Path.GetTempPath() };
        foreach (var argument in new[] { "query", cypher, "-d", store, "--read-only", "--json", "--max-rows", "0" }) start.ArgumentList.Add(argument);
        var answer = await ChildOutput.RunAsync(start, 1 << 20, TimeSpan.FromSeconds(60), TimeSpan.FromMilliseconds(400), BuildStoreReader.Complete, CancellationToken.None);
        Assert.Null(answer.Failure);
        using var json = JsonDocument.Parse(answer.Bytes);
        return json.RootElement.GetProperty("data")[0].GetProperty("value").GetInt64();
    }

    private static T Find<T>(Control control, string name) where T : Control =>
        control.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);
    private static void Click(Button button) { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); }
}
