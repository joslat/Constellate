using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>
/// The "Git history" scope: further Relate stores, each derived from one repository's Git history (Constellate's own
/// build store, and the outside repositories' stores), drawn read-only with the Memory graph. None is the workspace
/// ledger, and nothing in them moves with the replay clock. When more than one store is offered, a chooser inside the
/// scope picks the store; each is read once, when it is first shown.
/// </summary>
public sealed partial class MemoryView
{
    internal const string BuildHistoryScopeName = "Git history";
    private IReadOnlyList<IBuildHistorySource> buildSources = [];
    private int buildIndex;
    private readonly CancellationTokenSource buildCancellation = new();
    private BuildHistoryLoad?[] buildLoads = [];
    private long?[] buildLoadTimes = [];
    private Task?[] buildLoadings = [];
    private BuildHistoryLoad? buildLoad => buildIndex < buildLoads.Length ? buildLoads[buildIndex] : null;
    private long? buildLoadMilliseconds => buildIndex < buildLoadTimes.Length ? buildLoadTimes[buildIndex] : null;
    private BuildHistoryFocus buildFocus;
    private MemoryGraph buildGraph = MemoryGraph.Empty;
    private MemoryGraphSelection buildSelection;
    private bool buildShowEdges;
    private bool buildCardDeferred;
    private (MemoryGraph Graph, MemoryGraphSelection Selection, bool ShowEdges, string? Empty, bool EmptyShown) ledgerState;
    private readonly StackPanel buildPanel = new() { Name = "BuildHistoryPanel", Spacing = 6, IsVisible = false };
    private readonly ComboBox storeChoice = new() { Name = "BuildHistoryStoreChoice", MinWidth = 220, FontSize = 12, IsVisible = false };
    private readonly TextBlock buildProvenance = new() { Name = "BuildHistoryProvenance", FontSize = 12, Foreground = Night.Text,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TextBlock buildFocusLine = new() { Name = "BuildHistoryFocus", FontSize = 11, Foreground = Night.Secondary,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TextBlock buildCaptionNote = new() { Name = "BuildHistoryHiddenCounts", FontSize = 11, Foreground = Night.Amber,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly Button showCypher =new() { Name = "BuildHistoryShowCypher", Content = "Show the Cypher", FontSize = 11, IsVisible = false };
    private readonly StackPanel cypherStatements = new() { Name = "BuildHistoryCypher", Spacing = 6 };
    private readonly ScrollViewer cypherScroll = new() { Name = "BuildHistoryCypherScroll", MaxHeight = 150, IsVisible = false,
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };

    /// <summary>Completes when the chosen store's answers are on screen; null until that store is first shown.</summary>
    internal Task? BuildHistoryLoading => buildIndex < buildLoadings.Length ? buildLoadings[buildIndex] : null;
    internal long? BuildHistoryLoadMilliseconds => buildLoadMilliseconds;

    /// <summary>Offers the "Git history" scope with one store or more, the first shown first. Without a call nothing in the view changes.</summary>
    internal void SetBuildHistory(IReadOnlyList<IBuildHistorySource> sources)
    {
        if (sources.Count == 0) return;
        var chosen = scopeChoice.SelectedIndex;
        buildSources = sources.ToArray();
        buildLoads = new BuildHistoryLoad?[buildSources.Count];
        buildLoadTimes = new long?[buildSources.Count];
        buildLoadings = new Task?[buildSources.Count];
        buildIndex = 0;
        storeChoice.ItemsSource = buildSources.Select(source => DisplayPath(source.StorePath)).ToArray();
        storeChoice.SelectedIndex = 0;
        storeChoice.IsVisible = buildSources.Count > 1;
        scopeChoice.ItemsSource = ScopeNames();
        scopeChoice.SelectedIndex = chosen;
    }

    private Control CreateBuildHistoryPanel()
    {
        AutomationProperties.SetName(storeChoice, "Store derived from Git");
        AutomationProperties.SetName(buildProvenance, "Git history provenance");
        AutomationProperties.SetName(buildFocusLine, "Query-result lines drawn");
        AutomationProperties.SetName(showCypher, "Show the Cypher statements run against the store");
        AutomationProperties.SetName(cypherScroll, "Cypher statements as run");
        cypherScroll.Content = cypherStatements;
        showCypher.Click += (_, _) =>
        {
            cypherScroll.IsVisible = !cypherScroll.IsVisible;
            showCypher.Content = cypherScroll.IsVisible ? "Hide the Cypher" : "Show the Cypher";
        };
        storeChoice.SelectionChanged += (_, _) => ChooseBuildStore(storeChoice.SelectedIndex);
        buildPanel.Children.Add(storeChoice);
        buildPanel.Children.Add(buildProvenance);
        var focusRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10, Children = { buildFocusLine, showCypher } };
        Grid.SetColumn(showCypher, 1);
        showCypher.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top;
        buildPanel.Children.Add(focusRow);
        buildPanel.Children.Add(buildCaptionNote);
        buildPanel.Children.Add(cypherScroll);
        buildCanvas.HiddenCaptionsChanged += PresentHiddenCounts;
        DetachedFromVisualTree += (_, _) => buildCancellation.Cancel();
        return buildPanel;
    }

    private void EnterBuildHistory()
    {
        ledgerState = (memoryGraph, graphSelection, showGraphEdges, graphEmpty.Text, graphEmpty.IsVisible);
        graphCanvas.CancelGesture();
        buildActive = true;
        memoryGraph = buildGraph; graphSelection = buildSelection; showGraphEdges = buildShowEdges;
        ledgerCanvas.IsVisible = false; buildCanvas.IsVisible = true;
        UpdateGraphCardOcclusion();
    }

    private void LeaveBuildHistory()
    {
        buildSelection = graphSelection; buildShowEdges = showGraphEdges;
        graphCanvas.CancelGesture();
        buildActive = false;
        string? empty; bool emptyShown;
        (memoryGraph, graphSelection, showGraphEdges, empty, emptyShown) = ledgerState;
        graphEmpty.Text = empty; graphEmpty.IsVisible = emptyShown;
        buildCanvas.IsVisible = false; ledgerCanvas.IsVisible = true;
        ledgerCanvas.SetSelection(graphSelection);
        locate.IsEnabled = VisibleGraphItem(graphSelection);
        UpdateGraphCardOcclusion();
    }

    /// <summary>Shows another store in the scope. Its graph starts afresh; a store already read is not read again.</summary>
    private void ChooseBuildStore(int index)
    {
        if (index < 0 || index >= buildSources.Count || index == buildIndex) return;
        if (IsBuildScope) graphCanvas.CancelGesture();
        buildIndex = index;
        buildFocus = BuildHistoryFocus.None;
        buildGraph = MemoryGraph.Empty;
        buildSelection = default; buildShowEdges = false; buildCardDeferred = false;
        buildCanvas.SetGraph(buildGraph, null);
        cypherScroll.IsVisible = false; showCypher.Content = "Show the Cypher";
        if (!IsBuildScope) return;
        memoryGraph = buildGraph; graphSelection = default; showGraphEdges = false;
        buildCanvas.SetSelection(default);
        FillGraphLegends(true);
        Refresh();
    }

    private void RefreshBuildHistory()
    {
        if (buildIndex >= buildSources.Count) return;
        var source = buildSources[buildIndex];
        if (buildLoad is null)
        {
            if (BuildHistoryLoading is null) StartBuildHistoryLoad(buildIndex, source);
            ShowBuildHistoryState("Reading " + DisplayPath(source.StorePath) + ", read-only…");
        }
        else if (buildLoad.History is not { } history) ShowBuildHistoryState(buildLoad.Failure ?? "Git history unavailable.");
        else if (!history.WithinLimit)
        {
            ShowBuildHistoryState("Git history not drawn: " + DisplayPath(history.StorePath) + " holds " + Count(history.Entries) +
                " entries (nodes plus relationships), and this view draws stores of up to " + Count(BuildStoreReader.EntryLimit) + " entries.");
            buildProvenance.Text = Provenance(history); buildProvenance.IsVisible = true;
        }
        else if (history.Rules.Count == 0)
        {
            ShowBuildHistoryState("Git history: " + DisplayPath(history.StorePath) + " answered with no rules or revisions, so there is nothing to draw.");
            buildProvenance.Text = Provenance(history); buildProvenance.IsVisible = true;
        }
        else
        {
            if (buildGraph.Nodes.Count == 0) DrawBuildHistory(history);
            graphEmpty.IsVisible = false;
            buildProvenance.Text = Provenance(history); buildProvenance.IsVisible = true;
            buildFocusLine.Text = BuildHistoryGraph.FocusSentence(history, buildFocus, buildGraph); buildFocusLine.IsVisible = true;
            showCypher.IsVisible = true;
            PresentHiddenCounts();
        }
        locate.IsEnabled = VisibleGraphItem(graphSelection);
        RenderGraphRows(); RenderGraphDetail();
    }

    private void ShowBuildHistoryState(string sentence)
    {
        graphEmpty.Text = sentence;
        graphEmpty.IsVisible = true;
        buildProvenance.IsVisible = buildFocusLine.IsVisible = showCypher.IsVisible = cypherScroll.IsVisible = buildCaptionNote.IsVisible = false;
    }

    /// <summary>A file count that found no room on screen is still data: the view says how many are not shown and where to read them.</summary>
    private void PresentHiddenCounts()
    {
        var hidden = buildCanvas.HiddenCaptions;
        var counted = buildGraph.Edges.Count(edge => edge.Caption is not null);
        buildCaptionNote.IsVisible = IsBuildScope && memoryLayout != MemoryLayout.List && buildGraph.Nodes.Count > 0 && hidden > 0;
        buildCaptionNote.Text = hidden.ToString(CultureInfo.InvariantCulture) + " of " + counted.ToString(CultureInfo.InvariantCulture) +
            " file counts are not shown at this zoom and size; zoom or pan the graph, or read every count in the Relationships list of the Mixed layout.";
    }

    private void StartBuildHistoryLoad(int index, IBuildHistorySource source)
    {
        var clock = Stopwatch.StartNew();
        var token = buildCancellation.Token;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        buildLoadings[index] = completion.Task;
        // The store is read once, off the UI thread; the answer is applied on it.
        _ = Task.Run(async () =>
        {
            BuildHistoryLoad result;
            try { result = await source.LoadAsync(token).ConfigureAwait(false); }
            catch (OperationCanceledException) { result = new(null, "Git history unavailable: reading the store was stopped."); }
            catch (Exception error) when (error is not OutOfMemoryException)
            { result = new(null, "Git history unavailable: the store could not be read."); }
            var elapsed = clock.ElapsedMilliseconds;
            Dispatcher.UIThread.Post(() =>
            {
                buildLoads[index] = result; buildLoadTimes[index] = elapsed;
                // A store that finishes reading while another is shown waits for its turn.
                if (IsBuildScope && index == buildIndex) Refresh();
                completion.TrySetResult();
            });
        }, CancellationToken.None);
    }

    private void DrawBuildHistory(BuildHistory history)
    {
        var initial = BuildHistoryGraph.HeadlineOf(history) is { } headline
            ? new MemoryGraphSelection(new(MemoryGraphKind.Revision, headline), null) : default;
        buildFocus = BuildHistoryGraph.FocusOf(history, initial, BuildHistoryFocus.None);
        buildGraph = BuildHistoryGraph.Create(history, buildFocus);
        memoryGraph = buildGraph;
        buildCanvas.SetGraph(buildGraph, null);
        if (graphSelection == default && initial != default) { graphSelection = initial; buildCardDeferred = true; showGraphEdges = false; }
        buildCanvas.SetSelection(graphSelection);
        FillGraphLegends(true);
        RenderBuildHistoryCypher(history);
    }

    /// <summary>Redraws the query-result lines for the rule or area a selection belongs to. Returns true when they changed.</summary>
    private bool FocusBuildHistory(MemoryGraphSelection selection)
    {
        buildCardDeferred = false;
        if (buildLoad?.History is not { WithinLimit: true } history) return false;
        var next = BuildHistoryGraph.FocusOf(history, selection, buildFocus);
        if (next == buildFocus) return false;
        buildFocus = next;
        buildGraph = memoryGraph = BuildHistoryGraph.Create(history, buildFocus);
        buildCanvas.SetGraph(buildGraph, null, continuing: true, keepCamera: true);
        buildFocusLine.Text = BuildHistoryGraph.FocusSentence(history, buildFocus, buildGraph);
        return true;
    }

    private void RenderBuildHistoryCypher(BuildHistory history)
    {
        cypherStatements.Children.Clear();
        cypherStatements.Children.Add(Text("Each statement ran once, read-only, with relate query --read-only --json --max-rows 0 against " +
            DisplayPath(history.StorePath) + ". The text is fixed in the app; no input is placed in it.", 11, Night.Secondary));
        foreach (var timing in history.Timings)
        {
            cypherStatements.Children.Add(Text(char.ToUpperInvariant(timing.Statement.Name[0]) + timing.Statement.Name[1..], 11, Night.Text));
            var statement = new SelectableTextBlock { Name = "BuildHistoryStatement", Text = timing.Statement.Cypher, FontFamily = Night.Mono,
                FontSize = 10.5, Foreground = Night.Text, TextWrapping = TextWrapping.Wrap };
            AutomationProperties.SetName(statement, "Cypher for " + timing.Statement.Name);
            cypherStatements.Children.Add(statement);
            var answered = Text(Rows(timing.Rows) + " · answered in " + timing.Milliseconds.ToString(CultureInfo.InvariantCulture) + " ms" +
                (timing.RelateMilliseconds is { } engine ? " (Relate's own timing: " + engine.ToString("0.#", CultureInfo.InvariantCulture) + " ms)" : ""), 11, Night.Secondary);
            answered.Name = "BuildHistoryAnswered";
            cypherStatements.Children.Add(answered);
        }
        if (buildLoadMilliseconds is { } total)
            cypherStatements.Children.Add(Text("All statements, first open, including starting Relate for each: " +
                total.ToString(CultureInfo.InvariantCulture) + " ms.", 11, Night.Secondary));
    }

    /// <summary>What the store is: whose history, its size, the commit it was built from, and that it is derived from Git and
    /// is not the workspace ledger. An outside store also names its repository, its licence, its scope when it has one, and
    /// that no person's name is stored in it (the outside importer keeps none).</summary>
    internal static string Provenance(BuildHistory history)
    {
        var commit = history.BuiltFrom.Length > 7 ? history.BuiltFrom[..7] : history.BuiltFrom;
        var derived = " · derived from " + (history.Source == "git" ? "Git" : history.Source) + ", not the workspace ledger";
        var size = Count(history.Nodes) + " nodes and " + Count(history.Relationships) + " relationships in " + DisplayPath(history.StorePath);
        if (history.Outside is not { } outside)
            return "Build history · " + size + ", built from commit " + commit + derived + " · read-only · not tied to the replay clock";
        return "Agent instructions of " + RepositoryName(outside.Repository) + " · " + size + ", built from commit " + commit +
            (outside.Since is { } since ? ", commits since " + since : "") + " · " + (outside.Licence ?? "licence not reported") + derived +
            " · no person's name is stored · read-only · not tied to the replay clock";
    }

    /// <summary>A GitHub repository as owner/name; any other address as it is.</summary>
    internal static string RepositoryName(string? repository) =>
        repository is null ? "a repository not reported"
        : repository.StartsWith("https://github.com/", StringComparison.Ordinal) ? repository["https://github.com/".Length..] : repository;

    /// <summary>The store's folder and file name, as a reader of the repository would write it.</summary>
    internal static string DisplayPath(string path) =>
        Path.GetFileName(Path.GetDirectoryName(path)) is { Length: > 0 } folder ? folder + "/" + Path.GetFileName(path) : Path.GetFileName(path);

    private static string Count(long value) => value.ToString("N0", CultureInfo.InvariantCulture);
    private static string Rows(int rows) => rows.ToString(CultureInfo.InvariantCulture) + (rows == 1 ? " row" : " rows");
}
