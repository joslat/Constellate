using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>
/// The "Build history" scope: a second Relate store, derived from this repository's Git history, drawn read-only with
/// the Memory graph. It is not the workspace ledger, and nothing in it moves with the replay clock.
/// </summary>
public sealed partial class MemoryView
{
    internal const string BuildHistoryScopeName = "Build history";
    private IBuildHistorySource? buildSource;
    private readonly CancellationTokenSource buildCancellation = new();
    private BuildHistoryLoad? buildLoad;
    private long? buildLoadMilliseconds;
    private BuildHistoryFocus buildFocus;
    private MemoryGraph buildGraph = MemoryGraph.Empty;
    private MemoryGraphSelection buildSelection;
    private bool buildShowEdges;
    private bool buildCardDeferred;
    private (MemoryGraph Graph, MemoryGraphSelection Selection, bool ShowEdges, string? Empty, bool EmptyShown) ledgerState;
    private readonly StackPanel buildPanel = new() { Name = "BuildHistoryPanel", Spacing = 6, IsVisible = false };
    private readonly TextBlock buildProvenance = new() { Name = "BuildHistoryProvenance", FontSize = 12, Foreground = Night.Text,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TextBlock buildFocusLine = new() { Name = "BuildHistoryFocus", FontSize = 11, Foreground = Night.Secondary,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TextBlock buildCaptionNote = new() { Name = "BuildHistoryHiddenCounts", FontSize = 11, Foreground = Night.Amber,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly Button showCypher =new() { Name = "BuildHistoryShowCypher", Content = "Show the Cypher", FontSize = 11, IsVisible = false };
    private readonly StackPanel cypherStatements = new() { Name = "BuildHistoryCypher", Spacing = 6 };
    private readonly ScrollViewer cypherScroll = new() { MaxHeight = 150, IsVisible = false,
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };

    /// <summary>Completes when the store's answers are on screen; null until the scope is first chosen.</summary>
    internal Task? BuildHistoryLoading { get; private set; }
    internal long? BuildHistoryLoadMilliseconds => buildLoadMilliseconds;

    /// <summary>Offers the "Build history" scope. Without a call nothing in the view changes.</summary>
    internal void SetBuildHistory(IBuildHistorySource source)
    {
        var chosen = scopeChoice.SelectedIndex;
        buildSource = source;
        scopeChoice.ItemsSource = ScopeNames();
        scopeChoice.SelectedIndex = chosen;
    }

    private Control CreateBuildHistoryPanel()
    {
        AutomationProperties.SetName(buildProvenance, "Build history provenance");
        AutomationProperties.SetName(buildFocusLine, "Query-result lines drawn");
        AutomationProperties.SetName(showCypher, "Show the Cypher statements run against the build store");
        AutomationProperties.SetName(cypherScroll, "Cypher statements as run");
        cypherScroll.Content = cypherStatements;
        showCypher.Click += (_, _) =>
        {
            cypherScroll.IsVisible = !cypherScroll.IsVisible;
            showCypher.Content = cypherScroll.IsVisible ? "Hide the Cypher" : "Show the Cypher";
        };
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

    private void RefreshBuildHistory()
    {
        if (buildSource is not { } source) return;
        if (buildLoad is null)
        {
            if (BuildHistoryLoading is null) StartBuildHistoryLoad(source);
            ShowBuildHistoryState("Reading the build store, read-only…");
        }
        else if (buildLoad.History is not { } history) ShowBuildHistoryState(buildLoad.Failure ?? "Build history unavailable.");
        else if (!history.WithinLimit)
        {
            ShowBuildHistoryState("Build history not drawn: " + DisplayPath(history.StorePath) + " holds " + Count(history.Entries) +
                " entries (nodes plus relationships), and this view draws stores of up to " + Count(BuildStoreReader.EntryLimit) + " entries.");
            buildProvenance.Text = Provenance(history); buildProvenance.IsVisible = true;
        }
        else if (history.Rules.Count == 0)
        {
            ShowBuildHistoryState("Build history: " + DisplayPath(history.StorePath) + " answered with no rules or revisions, so there is nothing to draw.");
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

    private void StartBuildHistoryLoad(IBuildHistorySource source)
    {
        var clock = Stopwatch.StartNew();
        var token = buildCancellation.Token;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        BuildHistoryLoading = completion.Task;
        // The store is read once, off the UI thread; the answer is applied on it.
        _ = Task.Run(async () =>
        {
            BuildHistoryLoad result;
            try { result = await source.LoadAsync(token).ConfigureAwait(false); }
            catch (OperationCanceledException) { result = new(null, "Build history unavailable: reading the store was stopped."); }
            catch (Exception error) when (error is not OutOfMemoryException)
            { result = new(null, "Build history unavailable: the store could not be read."); }
            var elapsed = clock.ElapsedMilliseconds;
            Dispatcher.UIThread.Post(() =>
            {
                buildLoad = result; buildLoadMilliseconds = elapsed;
                if (IsBuildScope) Refresh();
                completion.TrySetResult();
            });
        }, CancellationToken.None);
    }

    private void DrawBuildHistory(BuildHistory history)
    {
        var headline = new MemoryGraphKey(MemoryGraphKind.Revision, BuildHistoryGraph.Headline);
        var initial = history.Rules.Any(row => row.Revision == headline.Id) ? new MemoryGraphSelection(headline, null) : default;
        buildFocus = BuildHistoryGraph.FocusOf(history, initial, BuildHistoryFocus.None);
        buildGraph = BuildHistoryGraph.Create(history, buildFocus);
        memoryGraph = buildGraph;
        buildCanvas.SetGraph(buildGraph, null);
        if (graphSelection == default && initial != default) { graphSelection = initial; buildCardDeferred = true; showGraphEdges = false; }
        buildCanvas.SetSelection(graphSelection);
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

    internal static string Provenance(BuildHistory history) =>
        "Build history · " + Count(history.Nodes) + " nodes and " + Count(history.Relationships) + " relationships in " +
        DisplayPath(history.StorePath) + ", built from " + (history.BuiltFrom.Length > 7 ? history.BuiltFrom[..7] : history.BuiltFrom) +
        " · derived from " + (history.Source == "git" ? "Git" : history.Source) + ", not the workspace ledger · read-only · not tied to the replay clock";

    /// <summary>The store's folder and file name, as a reader of the repository would write it.</summary>
    internal static string DisplayPath(string path) =>
        Path.GetFileName(Path.GetDirectoryName(path)) is { Length: > 0 } folder ? folder + "/" + Path.GetFileName(path) : Path.GetFileName(path);

    private static string Count(long value) => value.ToString("N0", CultureInfo.InvariantCulture);
    private static string Rows(int rows) => rows.ToString(CultureInfo.InvariantCulture) + (rows == 1 ? " row" : " rows");
}
