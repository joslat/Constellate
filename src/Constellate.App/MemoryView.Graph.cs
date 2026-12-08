using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MemoryView
{
    private enum MemoryLayout { List, Graph, Mixed }
    internal const string FindSelectionTip = "Brings the selected item into view. Select an item in the graph or in the records first.";

    private readonly Grid memoryGraphPanel = new() { Name = "MemoryGraphPanel", IsVisible = false, ColumnSpacing = 8 };
    private readonly Grid graphStage = new() { RowDefinitions = new RowDefinitions("Auto,*,Auto"), ClipToBounds = true };
    private readonly MemoryGraphCanvas ledgerCanvas = new();
    /// <summary>The Build history scope draws on its own canvas, so leaving it finds the ledger's camera, wave and selection as they were.</summary>
    private readonly MemoryGraphCanvas buildCanvas = new() { Name = "BuildHistoryCanvas", IsVisible = false };
    private bool buildActive;
    private MemoryGraphCanvas graphCanvas => buildActive ? buildCanvas : ledgerCanvas;
    private readonly StackPanel nodeLegend = new() { Spacing = 5 };
    private readonly StackPanel relationshipLegend = new() { Spacing = 5 };
    private readonly Dictionary<MemoryLayout, Button> graphModes = [];
    private readonly StackPanel graphRows = new() { Spacing = 4, Name = "MemoryGraphRecords" };
    private readonly StackPanel graphDetails = new() { Spacing = 8, Name = "MemoryGraphDetails" };
    private readonly StackPanel cardDetails = new() { Spacing = 8, Name = "MemoryGraphCardDetails" };
    private readonly Border graphCard = new() { Name = "MemoryGraphCard", IsVisible = false };
    private readonly Grid mixedRecords = new() { Name = "MemoryGraphMixedRecords", IsVisible = false };
    private readonly TextBlock graphEmpty = new() { Name = "MemoryGraphEmpty", IsVisible = false, TextWrapping = TextWrapping.Wrap };
    private readonly Button nodesButton = new() { Name = "MemoryGraphNodes", Content = "Nodes", FontSize = 11 };
    private readonly Button edgesButton = new() { Name = "MemoryGraphRelationships", Content = "Relationships", FontSize = 11 };
    private readonly Button locate = new() { Name = "MemoryGraphLocate", Content = "Find selection", IsEnabled = false, FontSize = 11 };
    private readonly Button listContent = new() { Name = "MemoryListContent", Content = "Records", FontSize = 11 };
    private readonly TextBlock recordDetailTitle = new() { Text = "Selection", FontSize = 12, Margin = new Thickness(7, 1) };
    private ScrollViewer recordDetailScroll = null!;
    private MemoryLayout memoryLayout;
    private MemoryGraph memoryGraph = MemoryGraph.Empty;
    private MemoryGraphSelection graphSelection;
    private (ReplayScene Scene, ReplayDocument Document, MemoryScope Scope, string? Target, HarnessId? Filter)? presentedGraph;
    private bool personalLegends;
    private bool showGraphEdges;
    private bool graphSelectionInitialized;
    private bool syncGraphSelection;
    private bool listShowsRecords;
    // The ledger's selection when the rule list was last shown: leaving the list carries a selection made in it to the graph,
    // and keeps the graph's own selection when none was made there (8 December).
    private string? selectionAtRuleList;

    private bool LeavingRuleListWithNewSelection => ShowsRuleList && controller.LedgerSelection != selectionAtRuleList;

    private bool ShowsRuleList => memoryLayout == MemoryLayout.List && !listShowsRecords && !IsBuildScope;

    /// <summary>Raised when you choose what the List layout shows with its Rules and Records button: true for the records.</summary>
    internal event Action<bool>? ListContentChosen;

    /// <summary>
    /// What the List layout shows: the rule browser (false, the default since 8 December) or the graph's records. Set from your
    /// saved choice; the List layout shows it whatever was last selected in the graph.
    /// </summary>
    internal bool ListShowsRecords
    {
        get => listShowsRecords;
        set
        {
            if (value == listShowsRecords) return;
            syncGraphSelection = LeavingRuleListWithNewSelection;
            listShowsRecords = value;
            ApplyMemoryLayout();
        }
    }
    internal bool IsWorkspaceList => IsWorkspaceScope && ShowsRuleList;
    internal MemoryGraphSelection CurrentGraphSelection => graphSelection;
    internal MemoryGraph CurrentGraph => memoryGraph;
    internal bool ReducedMotion { get => ledgerCanvas.ReducedMotion; set => ledgerCanvas.ReducedMotion = buildCanvas.ReducedMotion = value; }

    private Control CreateMemoryLayoutChooser()
    {
        var bar = new StackPanel { Name = "MemoryLayoutControls", Orientation = Orientation.Horizontal, Spacing = 4 };
        AutomationProperties.SetName(bar, "Memory layout");
        foreach (var mode in Enum.GetValues<MemoryLayout>())
        {
            var button = new Button { Name = "MemoryLayout" + mode, Content = mode.ToString(), FontSize = 11 };
            graphModes.Add(mode, button); bar.Children.Add(button);
            button.Click += (_, _) => ShowMemoryLayout(mode);
        }
        listContent.Click += (_, _) =>
        {
            if (memoryLayout != MemoryLayout.List) return;
            syncGraphSelection = LeavingRuleListWithNewSelection;
            listShowsRecords = !listShowsRecords;
            ApplyMemoryLayout();
            ListContentChosen?.Invoke(listShowsRecords);
        };
        bar.Children.Add(listContent);
        UpdateMemoryLayoutButtons();
        return bar;
    }

    private void CreateMemoryGraph()
    {
        var stage = graphStage;
        stage.Background = Night.Ground;
        var zoomOut = new Button { Content = "−", Name = "MemoryGraphZoomOut", FontSize = 11 };
        var zoomIn = new Button { Content = "+", Name = "MemoryGraphZoomIn", FontSize = 11 };
        var fit = new Button { Content = "Fit graph", Name = "MemoryGraphFit", FontSize = 11 };
        AutomationProperties.SetName(zoomOut, "Zoom out"); AutomationProperties.SetName(zoomIn, "Zoom in");
        var controls = new WrapPanel { ItemSpacing = 5, LineSpacing = 5, Margin = new Thickness(8, 6), Children = { zoomOut, zoomIn, fit, locate } };
        stage.Children.Add(controls);
        zoomOut.Click += (_, _) => graphCanvas.Zoom(1 / 1.22);
        zoomIn.Click += (_, _) => graphCanvas.Zoom(1.22);
        fit.Click += (_, _) => graphCanvas.Fit();
        locate.Click += (_, _) => graphCanvas.Locate(memoryLayout == MemoryLayout.Graph);
        // Greyed until something is selected, it says so on hover (U1).
        ToolTip.SetTip(locate, FindSelectionTip); ToolTip.SetShowOnDisabled(locate, true);
        AutomationProperties.SetName(buildCanvas, "Git history graph, read-only");
        foreach (var canvas in new[] { ledgerCanvas, buildCanvas })
        {
            var ledger = ReferenceEquals(canvas, ledgerCanvas);
            canvas.Selected += item =>
            {
                SelectGraphItem(item, center: true);
                if (ledger) SelectLedgerNode(item);
            };
            Grid.SetRow(canvas, 1); stage.Children.Add(canvas);
            canvas.SizeChanged += (_, _) => ArrangeGraphCard();
        }
        graphEmpty.Margin = new Thickness(12);
        graphEmpty.Foreground = Night.Secondary;
        graphEmpty.HorizontalAlignment = HorizontalAlignment.Center;
        graphEmpty.VerticalAlignment = VerticalAlignment.Center;
        graphEmpty.IsHitTestVisible = false;
        Grid.SetRow(graphEmpty, 1); stage.Children.Add(graphEmpty);

        var close = new Button { Name = "MemoryGraphCloseCard", Content = "Close", FontSize = 11, HorizontalAlignment = HorizontalAlignment.Right };
        var card = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 6, Children = { close } };
        var cardScroll = GraphScroll(cardDetails);
        Grid.SetRow(cardScroll, 1); card.Children.Add(cardScroll);
        graphCard.Child = card;
        graphCard.Background = Night.Panel; graphCard.BorderBrush = Night.Copilot; graphCard.BorderThickness = new Thickness(1);
        graphCard.CornerRadius = new CornerRadius(7); graphCard.Padding = new Thickness(9); graphCard.Margin = new Thickness(8);
        graphCard.MaxWidth = 244; graphCard.MaxHeight = MemoryGraphCanvas.MaxCardHeight;
        graphCard.HorizontalAlignment = HorizontalAlignment.Right; graphCard.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetRow(graphCard, 1); stage.Children.Add(graphCard);
        graphCard.LayoutUpdated += (_, _) => UpdateGraphCardOcclusion();
        graphCard.PropertyChanged += (_, args) =>
        {
            if (args.Property == IsVisibleProperty) UpdateGraphCardOcclusion();
        };
        var legends = CreateGraphLegends();
        Grid.SetRow(legends, 2); stage.Children.Add(legends);
        close.Click += (_, _) => CloseCard();
        stage.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || !graphCard.IsVisible) return;
            e.Handled = true; CloseCard();
        };
        memoryGraphPanel.Children.Add(stage);

        mixedRecords.RowDefinitions = new RowDefinitions("Auto,*,Auto,*"); mixedRecords.RowSpacing = 6;
        mixedRecords.Background = Night.Panel;
        var categories = new WrapPanel { ItemSpacing = 4, LineSpacing = 4, Margin = new Thickness(7, 6, 7, 0), Children = { nodesButton, edgesButton } };
        mixedRecords.Children.Add(categories);
        var graphRecordScroll = GraphScroll(graphRows);
        Grid.SetRow(graphRecordScroll, 1); mixedRecords.Children.Add(graphRecordScroll);
        recordDetailTitle.Foreground = Night.Text;
        Grid.SetRow(recordDetailTitle, 2); mixedRecords.Children.Add(recordDetailTitle);
        recordDetailScroll = GraphScroll(graphDetails);
        Grid.SetRow(recordDetailScroll, 3); mixedRecords.Children.Add(recordDetailScroll);
        Grid.SetColumn(mixedRecords, 1); memoryGraphPanel.Children.Add(mixedRecords);
        nodesButton.Click += (_, _) => { showGraphEdges = false; RenderGraphRows(); };
        edgesButton.Click += (_, _) => { showGraphEdges = true; RenderGraphRows(); };

        void CloseCard() { SelectGraphItem(default, center: false); graphCanvas.Focus(NavigationMethod.Tab); }
    }

    private void ArrangeGraphCard()
    {
        var size = graphCanvas.Bounds.Size;
        if (size.Width <= 0 || size.Height <= 0) return;
        var narrow = size.Width < MemoryGraphCanvas.MinimumSideCardWidth;
        graphCard.HorizontalAlignment = narrow ? HorizontalAlignment.Center : HorizontalAlignment.Right;
        graphCard.VerticalAlignment = narrow ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        graphCard.MaxHeight = narrow ? Math.Min(MemoryGraphCanvas.MaxCardHeight, size.Height * .55) : MemoryGraphCanvas.MaxCardHeight;
    }

    private void UpdateGraphCardOcclusion() => graphCanvas.SetCardOcclusion(
        graphCard.IsVisible && graphCard.TranslatePoint(default, graphCanvas) is { } origin ? new Rect(origin, graphCard.Bounds.Size) : null);

    private Control CreateGraphLegends()
    {
        FillGraphLegends(build: false);
        var legends = new Grid { ColumnDefinitions = new ColumnDefinitions("4*,6*"), ColumnSpacing = 5, Margin = new Thickness(5),
            Children = { Legend("MemoryGraphNodeLegend", "Node legend", nodeLegend) } };
        var relationLegend = Legend("MemoryGraphRelationshipLegend", "Relationship legend", relationshipLegend);
        Grid.SetColumn(relationLegend, 1); legends.Children.Add(relationLegend);
        return legends;

        static Expander Legend(string name, string heading, Control content)
        {
            var scroll = GraphScroll(content); scroll.MaxHeight = 134;
            var title = Text(heading, 10, Night.Text); title.Name = name + "Heading";
            var expander = new Expander { Name = name, Header = title, Content = scroll, FontSize = 10,
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Stretch };
            AutomationProperties.SetName(expander, heading);
            return expander;
        }
    }

    /// <summary>The legends describe what the shown graph holds: the ledger's relationships, or the build store's Git facts and query results.</summary>
    private void FillGraphLegends(bool build)
    {
        nodeLegend.Children.Clear(); relationshipLegend.Children.Clear();
        // An outside repository's store has no manifest: its rules are the headings of its instruction files.
        var outside = build && buildLoad?.History?.Outside is not null;
        // The Personal scope of a home store draws what that store holds, so its legends say what is stored there.
        var home = personalLegends = !build && ShowsPersonalMind;
        var size = Text(build ? BuildNodeSizeLegend : NodeSizeLegend, 10, Night.Secondary);
        size.Name = "MemoryGraphNodeSizeLegend";
        nodeLegend.Children.Add(size);
        var kinds = nodeLegend;
        MemoryGraphKind[] shown = build ? [MemoryGraphKind.Decision, MemoryGraphKind.Revision, MemoryGraphKind.Area]
            : home ? PersonalMindGraph.NodeKinds.Select(entry => entry.Kind).ToArray()
            : Enum.GetValues<MemoryGraphKind>().Where(kind => kind is not (MemoryGraphKind.Area or MemoryGraphKind.PersonalItem or MemoryGraphKind.Instance)).ToArray();
        foreach (var kind in shown)
        {
            var row = new WrapPanel { ItemSpacing = 6, LineSpacing = 2 };
            row.Children.Add(Badge(MemoryGraphCanvas.Mark(kind), MemoryGraphCanvas.NodeTone(kind)));
            if (kind == MemoryGraphKind.Check) row.Children.Add(Badge(MemoryGraphCanvas.Mark(kind, failed: true), MemoryGraphCanvas.NodeTone(kind, failed: true)));
            if (kind == MemoryGraphKind.Revision) row.Children.Add(Badge(MemoryGraphCanvas.Mark(kind), MemoryGraphCanvas.NodeTone(kind, attention: true)));
            var label = kind switch
            {
                _ when home => PersonalMindGraph.NodeKinds.First(entry => entry.Kind == kind).Label,
                MemoryGraphKind.Revision when build => "Revision · amber when replaced",
                MemoryGraphKind.Decision when outside => "Rule · a heading of an instruction file",
                MemoryGraphKind.Decision when build => "Rule · its title, from the manifest",
                MemoryGraphKind.Area => "Area · a part of the repository, from the query",
                MemoryGraphKind.Revision => "Revision · amber when replaced or waiting",
                MemoryGraphKind.Session => "Session · tone follows harness",
                MemoryGraphKind.Harness => "Harness · CP, CC or CX",
                MemoryGraphKind.Check => "Check · passed or failed",
                _ => GraphNodeType(kind)
            };
            row.Children.Add(Text(label, 10, Night.Secondary)); kinds.Children.Add(row);
        }
        relationshipLegend.Children.Add(Text("Arrows point from source to target.", 10, Night.Secondary));
        foreach (var (relationship, meaning) in outside ? BuildHistoryGraph.OutsideRelationships : build ? BuildHistoryGraph.Relationships
            : home ? PersonalMindGraph.Relationships : MemoryGraph.Relationships)
            relationshipLegend.Children.Add(Text(relationship + " · " + meaning, 10, Night.Secondary));

        static Control Badge(string glyph, IBrush color) => new Border
        {
            Width = 18, Height = 18, CornerRadius = new CornerRadius(9), BorderBrush = color, BorderThickness = new Thickness(1),
            Child = new TextBlock { Text = glyph, Foreground = color, FontSize = 9, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center }
        };
    }

    private static ScrollViewer GraphScroll(Control child) => new() { Content = child, Margin = new Thickness(6, 0, 6, 5),
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    private void ShowMemoryLayout(MemoryLayout layout)
    {
        if (layout == memoryLayout) return;
        syncGraphSelection = LeavingRuleListWithNewSelection;
        // The List layout opens on what you chose, the rules unless you chose the records (8 December): a selection made in the
        // graph no longer turns it to the records, which left a fresh install's list without its rule cards.
        graphCanvas.CancelGesture();
        memoryLayout = layout;
        ApplyMemoryLayout();
        if (layout != MemoryLayout.List && graphSelection != default)
            Dispatcher.UIThread.Post(() =>
            {
                if (memoryLayout == layout && controller.View == ReplayView.Memory && graphCanvas.IsEffectivelyVisible)
                    graphCanvas.Locate(layout == MemoryLayout.Graph);
            }, DispatcherPriority.Loaded);
    }

    private void ApplyMemoryLayout()
    {
        UpdateMemoryLayoutButtons();
        var mixed = memoryLayout == MemoryLayout.Mixed;
        // Build history has no rule browser: its List layout lists the graph's records.
        var list = memoryLayout == MemoryLayout.List && (listShowsRecords || IsBuildScope);
        graphStage.IsVisible = memoryLayout != MemoryLayout.List;
        memoryGraphPanel.ColumnDefinitions = new ColumnDefinitions(mixed ? "*,225" : "*");
        mixedRecords.IsVisible = mixed || list;
        Grid.SetColumn(mixedRecords, mixed ? 1 : 0);
        mixedRecords.ColumnDefinitions = new ColumnDefinitions(list ? "*,*" : "*");
        mixedRecords.RowDefinitions = new RowDefinitions(list ? "Auto,*" : "Auto,*,Auto,*");
        Grid.SetColumn(recordDetailTitle, list ? 1 : 0); Grid.SetRow(recordDetailTitle, list ? 0 : 2);
        Grid.SetColumn(recordDetailScroll, list ? 1 : 0); Grid.SetRow(recordDetailScroll, list ? 1 : 3);
        Refresh();
        if (!ShowsRuleList) { RenderGraphRows(); RenderGraphDetail(); }
        else selectionAtRuleList = controller.LedgerSelection;
    }

    private void UpdateMemoryLayoutButtons()
    {
        listContent.IsVisible = memoryLayout == MemoryLayout.List && !IsBuildScope;
        listContent.Content = listShowsRecords ? "Rules" : "Records";
        AutomationProperties.SetHelpText(listContent, listShowsRecords ? "Show the workspace rule browser" : "Browse the graph records as a list");
        foreach (var (layout, button) in graphModes)
        {
            button.Background = layout == memoryLayout ? Night.Raised : Night.Panel;
            button.BorderBrush = layout == memoryLayout ? Night.Copilot : Night.Line;
            AutomationProperties.SetHelpText(button, layout == memoryLayout ? "Selected memory layout" : "Show this memory layout");
        }
    }

    private void RefreshMemoryGraph(ReplayScene scene, HarnessId? filter)
    {
        var target = memoryScope is MemoryScope.Task or MemoryScope.Session && scopeTarget.SelectedItem is ScopeTarget current ? current.Id : null;
        var scope = (scene, controller.Document, memoryScope, target, filter);
        // The Personal scope of a home store draws that store's answer. It does not move with the clock or the live feed.
        var homeGraph = ShowsPersonalMind;
        var snapshot = homeGraph ? personal.Snapshot : null;
        var changed = homeGraph ? presentedGraph?.Scope != MemoryScope.Personal || !ReferenceEquals(presentedPersonal, snapshot) : presentedGraph != scope;
        if (homeGraph != personalLegends) FillGraphLegends(false);
        if (!changed && !syncGraphSelection)
        {
            // The Personal scope says what its home store answered, or why there is none, whatever else is unchanged.
            if (memoryScope == MemoryScope.Personal) graphEmpty.Text = PersonalGraphEmptyText();
            return;
        }
        if (changed)
        {
            // Same workspace, scope, target and filter: only the clock moved or the live feed grew (each live update is a
            // new document), so what is already on screen stays and the wave paints only what is new.
            var continuing = presentedGraph is { } previous && previous.Document.Workspace == controller.Document.Workspace &&
                previous.Scope == memoryScope && previous.Target == target && previous.Filter == filter;
            presentedGraph = scope;
            presentedPersonal = snapshot;
            memoryGraph = homeGraph ? snapshot is null ? MemoryGraph.Empty : PersonalMindGraph.Create(snapshot)
                : MemoryGraph.At(scene, controller.Document, memoryScope, target, filter);
            var canvasFocused = graphCanvas.IsFocused;
            graphCanvas.SetGraph(memoryGraph, scene, continuing);
            if (canvasFocused && !graphCanvas.Focusable && controller.View == ReplayView.Memory) scopeChoice.Focus(NavigationMethod.Tab);
        }
        if (!VisibleGraphItem(graphSelection)) graphSelection = default;
        if (!graphSelectionInitialized || syncGraphSelection)
        {
            var matching = memoryGraph.Nodes.Keys.Where(key => key.Id == controller.LedgerSelection).Take(2).ToArray();
            if (matching.Length == 1)
            {
                graphSelection = new(matching[0], null);
                showGraphEdges = false;
            }
            graphSelectionInitialized = memoryGraph.Nodes.Count > 0;
            syncGraphSelection = false;
        }
        graphCanvas.SetSelection(graphSelection);
        locate.IsEnabled = VisibleGraphItem(graphSelection);
        graphEmpty.IsVisible = memoryGraph.Nodes.Count == 0;
        graphEmpty.Text = memoryScope == MemoryScope.Personal ? PersonalGraphEmptyText()
            : "No graph observations in this scope at the selected clock and harness filter.";
        RenderGraphRows(); RenderGraphDetail();
    }

    private bool VisibleGraphItem(MemoryGraphSelection selection) => selection.Node is { } node ? memoryGraph.Nodes.ContainsKey(node)
        : selection.Edge is { } edge && memoryGraph.Edges.Contains(edge);

    private void SelectGraphItem(MemoryGraphSelection selection, bool center)
    {
        if (controller.View != ReplayView.Memory || ShowsRuleList) return;
        if (selection != default && !VisibleGraphItem(selection)) return;
        graphSelection = selection;
        // In Build history the selection chooses whose query-result lines are drawn; the camera stays where it is.
        var refocused = IsBuildScope && FocusBuildHistory(selection);
        graphCanvas.SetSelection(selection);
        locate.IsEnabled = selection != default;
        if (selection != default && showGraphEdges != (selection.Edge is not null))
        {
            showGraphEdges = selection.Edge is not null;
            RenderGraphRows();
        }
        else if (refocused) RenderGraphRows();
        else PresentGraphRows();
        RenderGraphDetail();
        if (center && memoryLayout != MemoryLayout.List) graphCanvas.Locate(memoryLayout == MemoryLayout.Graph);
        if (mixedRecords.IsVisible && graphRows.Children.OfType<Button>().FirstOrDefault(row => Equals(row.Tag, graphSelection)) is { } row)
            row.BringIntoView();
    }

    /// <summary>
    /// The graph's selection is its own and read-only, as before. With the Conversation tab showing and the right-hand panel
    /// open (7 December), a click on a node of the workspace's graph also selects its ledger item, so the chat goes to where the
    /// item begins, as a click on a mark in the Workspace or the Timeline does. The personal mind and Git history are other
    /// stores; their nodes are never selected in the ledger.
    /// </summary>
    private void SelectLedgerNode(MemoryGraphSelection item)
    {
        if (IsBuildScope || ShowsPersonalMind || controller.View != ReplayView.Memory || item.Node is not { } node || graphSelection != item ||
            controller.Tab != InspectorTab.Conversation || controller.ChatInView?.Invoke() == false) return;
        var scene = controller.Scene;
        (string Id, SceneKind? Observation)? target = node.Kind switch
        {
            MemoryGraphKind.Session => (node.Id, SceneKind.SessionStarted),
            MemoryGraphKind.Artifact => (node.Id, SceneKind.FileWritten),
            MemoryGraphKind.Check => (node.Id, SceneKind.CheckRecorded),
            MemoryGraphKind.Revision or MemoryGraphKind.Packet or MemoryGraphKind.Task or MemoryGraphKind.Interaction => (node.Id, null),
            MemoryGraphKind.Decision when (scene.Heads.GetValueOrDefault(node.Id) ?? scene.Rules.Values.LastOrDefault(rule => rule.Key == node.Id)?.Id) is { } head
                => (head, null),
            _ => null
        };
        if (target is { } chosen) controller.SelectVisual(chosen.Id, ReplaySelectionKind.LedgerItem, chosen.Observation);
    }

    private void RenderGraphRows()
    {
        if (!mixedRecords.IsVisible) return;
        var previouslyFocused = graphRows.Children.OfType<Button>().FirstOrDefault(item => item.IsFocused)?.Tag;
        Control? replacement = null;
        graphRows.Children.Clear();
        var items = showGraphEdges ? memoryGraph.Edges.Select(edge => new MemoryGraphSelection(null, edge))
            : memoryGraph.Nodes.Keys.Select(node => new MemoryGraphSelection(node, null));
        foreach (var item in items)
        {
            var label = GraphItemLabel(item);
            var subtitle = item.Node is { } node ? GraphNodeType(node.Kind) : item.Edge!.Type;
            // Build history repeats short labels such as "R1 · current" across rules; its rows name the stored identity too.
            if (IsBuildScope)
                subtitle += item.Node is { Kind: not MemoryGraphKind.Area } shown ? " · " + shown.Id
                    : item.Edge is { } edge ? (edge.Caption is { } caption ? " · " + caption : "") + " · " + edge.From.Id : "";
            var row = GraphButton(label, subtitle);
            row.Name = "MemoryGraphRecord";
            row.Tag = item;
            row.Click += (_, _) =>
            {
                SelectGraphItem(item, center: true);
                SelectLedgerNode(item);
            };
            graphRows.Children.Add(row);
            if (Equals(previouslyFocused, item)) replacement = row;
        }
        if (graphRows.Children.Count == 0) graphRows.Children.Add(Text(memoryGraph.Nodes.Count == 0 ? graphEmpty.Text! : "No relationships in this scope.", 11, Night.Secondary));
        PresentGraphRows();
        if (previouslyFocused is not null && controller.View == ReplayView.Memory)
        {
            Control fallback = memoryGraph.Nodes.Count == 0 ? scopeChoice : showGraphEdges ? edgesButton : nodesButton;
            (replacement ?? fallback).Focus(NavigationMethod.Tab);
        }
    }

    private void PresentGraphRows()
    {
        nodesButton.BorderBrush = showGraphEdges ? Night.Line : Night.Copilot;
        edgesButton.BorderBrush = showGraphEdges ? Night.Copilot : Night.Line;
        foreach (var row in graphRows.Children.OfType<Button>())
        {
            var selected = Equals(row.Tag, graphSelection);
            row.Background = selected ? Night.Raised : Night.Ground;
            row.BorderBrush = selected ? Night.Copilot : Night.Line;
        }
    }

    private string GraphItemLabel(MemoryGraphSelection item) => item.Node is { } node ? memoryGraph.Nodes[node].Label
        : memoryGraph.Nodes[item.Edge!.From].Label + " → " + memoryGraph.Nodes[item.Edge.To].Label;

    private void RenderGraphDetail()
    {
        var graphOnly = memoryLayout == MemoryLayout.Graph;
        var body = graphOnly ? cardDetails : graphDetails;
        // Build history opens on its finding with the card closed, so the areas on the right stay readable; any choice opens it.
        graphCard.IsVisible = graphOnly && VisibleGraphItem(graphSelection) && !(IsBuildScope && buildCardDeferred);
        body.Children.Clear();
        if (!VisibleGraphItem(graphSelection))
        {
            if (!graphOnly) body.Children.Add(Text("Select a node or relationship to inspect its source.", 11, Night.Secondary));
            return;
        }
        var heading = Text(GraphItemLabel(graphSelection), 13, Night.Text);
        heading.Name = "MemoryGraphSelectionHeading";
        body.Children.Add(heading);
        if (graphSelection.Edge is { } edge)
        {
            body.Children.Add(Text(edge.Type, 11, Night.Copilot));
            if (edge.Caption is { } caption) body.Children.Add(Text(caption, 13, Night.Text));
            body.Children.Add(Text(MemoryGraph.Describe(edge), 11, Night.Secondary));
            if (edge.Basis is { } basis) body.Children.Add(Text("Basis · " + basis, 11, Night.Secondary));
            if (edge.At is { } at) body.Children.Add(Text("Recorded · " + at.ToString("O"), 11, Night.Secondary));
            AddGraphLinks(body, "Endpoints", [new(edge.From, null), new(edge.To, null)]);
            return;
        }
        var node = memoryGraph.Nodes[graphSelection.Node!.Value];
        body.Children.Add(Text(GraphNodeType(node.Key.Kind), 11, Night.Copilot));
        var drawnRelationships = MemoryGraphMotion.Relationships(memoryGraph)[node.Key];
        var relationshipCount = Text(IsBuildScope ? BuildRelationshipCountText(drawnRelationships) : RelationshipCountText(drawnRelationships), 11, Night.Secondary);
        relationshipCount.Name = "MemoryGraphRelationshipCount";
        body.Children.Add(relationshipCount);
        if (node.Words is { } words) body.Children.Add(new SelectableTextBlock { Name = "MemoryGraphExactWords", Text = words,
            Foreground = Night.Text, TextWrapping = TextWrapping.Wrap, FontSize = 13 });
        if (node.Key.Kind == MemoryGraphKind.Task && controller.Scene.TaskBriefs.ContainsKey(node.Key.Id))
        {
            var timeline = new Button { Name = "TaskMemoryOpenTimeline", Content = "Show in Timeline" };
            timeline.Click += (_, _) => OpenTaskTimeline(node.Key.Id);
            body.Children.Add(timeline);
        }
        foreach (var fact in node.Facts.Where(fact => fact.Value is not null))
            body.Children.Add(Text(fact.Label + " · " + fact.Value, 11, Night.Secondary));
        AddGraphLinks(body, "Relationships", memoryGraph.Edges.Where(edge => edge.From == node.Key || edge.To == node.Key)
            .Select(edge => new MemoryGraphSelection(null, edge)).ToArray());
    }

    private void AddGraphLinks(StackPanel body, string title, IReadOnlyList<MemoryGraphSelection> items)
    {
        if (items.Count == 0) return;
        var links = new StackPanel { Spacing = 4 };
        foreach (var item in items)
        {
            var button = GraphButton(item.Edge is { } edge ? edge.Type : GraphNodeType(item.Node!.Value.Kind), GraphItemLabel(item));
            button.Click += (_, _) =>
            {
                SelectGraphItem(item, center: true);
                var fallback = memoryLayout == MemoryLayout.Graph ? graphCanvas : graphRows.Children.OfType<Button>().FirstOrDefault(row => Equals(row.Tag, item)) as Control;
                fallback?.Focus(NavigationMethod.Tab);
            };
            links.Children.Add(button);
        }
        body.Children.Add(new Expander { Header = title + " (" + items.Count + ")", Content = links, FontSize = 11 });
    }

    private static Button GraphButton(string title, string description) => new() { HorizontalAlignment = HorizontalAlignment.Stretch,
        HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(6, 4),
        Content = new StackPanel { Spacing = 1, Children = { Text(title, 11, Night.Text), Text(description, 10, Night.Secondary) } } };

    internal const string NodeSizeLegend = "Larger nodes have more recorded relationships.";
    internal const string BuildNodeSizeLegend = "Larger nodes have more relationships drawn here, stored or query result.";

    internal static string BuildRelationshipCountText(int count) =>
        count + (count == 1 ? " relationship" : " relationships") + " drawn here, stored or query result · sets the node size";

    internal static string RelationshipCountText(int count) =>
        count + (count == 1 ? " recorded relationship" : " recorded relationships") + " in this graph · sets the node size";

    private string GraphNodeType(MemoryGraphKind kind) => kind switch
    {
        MemoryGraphKind.Artifact => "File version",
        MemoryGraphKind.Interaction => "Recorded words",
        MemoryGraphKind.Decision when IsBuildScope => "Rule",
        MemoryGraphKind.PersonalItem => "Personal rule",
        MemoryGraphKind.Instance => "Promoted revision",
        _ => kind.ToString()
    };
}
