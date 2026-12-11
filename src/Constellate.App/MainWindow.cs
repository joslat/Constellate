using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow : Window
{
    private readonly ReplayController _controller;
    private readonly WorkspaceCanvas _canvas;
    private readonly ScrollViewer _workspaceScroll;
    private readonly TimelineView _timeline;
    private readonly MemoryView _memory;
    private readonly Grid _stage;
    private readonly StackPanel _footer;
    private Border? _inspectorPanel;
    private readonly Border _detailChoicesHost = new();
    private Button? _dictation;
    private static Bitmap? _appMark;
    private static Bitmap? _titleBand;
    private readonly Dictionary<ReplayView, Button> _views = [];
    private readonly StackPanel _details = new() { Spacing = 10 };
    private readonly StackPanel _detailsRoot = new() { Spacing = 12, Margin = new Thickness(20) };
    private readonly ScrollViewer _detailsScroll;
    private readonly StackPanel _fileSource = new() { Name = "SelectedFileSource", Spacing = 9, IsVisible = false };
    private (ArtifactNode? File, ReadOnlyMemory<byte> Bytes) _presentedFile;
    private readonly Border _recordedDetailsHost = new() { IsVisible = false };
    private readonly Border _allowanceHost = new() { IsVisible = false };
    private readonly Border _enteredBalancesHost = new() { Name = "EnteredBalancesHost", IsVisible = false };
    private RecordedReplayContext? _recordedDetailsContext;
    private bool _detailsPresenceOrder;
    private readonly TextBlock _heading = new() { Name = "ViewHeading", FontSize = 20, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _viewLabel = new() { FontSize = 11, Foreground = Night.Muted };
    private readonly TextBlock _subtitle = new() { Name = "ViewSubtitle", Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _clock = new() { FontFamily = Night.Mono, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _breadcrumb = new() { Name = "ScopeBreadcrumb", VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _attentionText = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _source = new() { Name = "SourceContext", Foreground = Night.Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _control = new() { Foreground = Night.Secondary, FontSize = 12, TextWrapping = TextWrapping.Wrap };
    /// <summary>The Control line and "Explain Control": the checkpoint demo's, shown only where it applies.</summary>
    private readonly Grid _controlRow;
    private readonly TextBlock _footerNote = Label("Above: what a session was given. Below: what it made.", 11, Night.Muted);
    private readonly Grid _center;
    private readonly Border _attention;
    private readonly Slider _scrubber;
    private readonly Dictionary<InspectorTab, Button> _tabs = [];
    private readonly LiveLedgerSession? _live;
    private readonly TextBlock _mode = Label("◷ Replay", 13);
    private readonly Button _liveButton;
    private readonly TextBlock _composerTitle = Label("COMPOSER · REPLAY", 11, Night.Muted);
    private readonly TextBlock _composerState = new() { Name = "ComposerState", FontSize = 11, Foreground = Night.Muted, TextWrapping = TextWrapping.Wrap };
    private readonly Border _ruleApprovalFoot;
    private readonly TextBox _input;
    private readonly Button _send;
    private readonly Button _reviewHandover;
    private bool _updating;
    public Task ConnectionShutdown { get; private set; } = Task.CompletedTask;

    internal MainWindow(LiveWorkspaceSession workspace, AppSettings? settings = null) : this(workspace.Controller, workspace.Ledger, settings)
    {
        _workspace = workspace;
        _allowanceSource = workspace.Harness;
        workspace.OwnedBriefActivityChanged += OnOwnedBriefActivityChanged;
        // A call of a session this window owns is drawn open only while its own process runs.
        workspace.Controller.OwnedProcessRunning = workspace.OwnedProcessRunning;
        // Only a live workspace has an Overseer permission to show and take back; a recording has no such control.
        BuildOverseerStanding(_header);
        BuildOverseerAlert(_header);
        Refresh(this, EventArgs.Empty);
        _ = AnnounceHomeRegistrationAsync(workspace);
        // Opening a live workspace applies the owner's general Overseer setting once, when the workspace has no permission of its own.
        ApplyGeneralOverseerPermission();
    }

    public MainWindow(ReplayController controller, LiveLedgerSession? live = null) : this(controller, live, null) { }

    internal MainWindow(ReplayController controller, LiveLedgerSession? live, AppSettings? settings)
    {
        if (live is not null && !ReferenceEquals(live.Controller, controller)) throw new ArgumentException("The connection must own this controller.", nameof(live));
        _controller = controller;
        _settings = settings ?? AppSettings.Current;
        _live = live;
        _canvas = new WorkspaceCanvas(controller, RevealInspector) { Name = "WorkspaceCanvas", FocusAdorner = null };
        _timeline = new TimelineView(controller, RevealInspector) { Name = "TimelineView", IsVisible = false };
        _memory = new MemoryView(controller) { IsVisible = false };
        _presence.Content = _presenceContent;
        _memory.AskRequested += question => BeginMemoryAction(question, retry: false);
        _memory.RetryRequested += () => BeginMemoryAction(null, retry: true);
        _memory.RetentionRequested += BeginRuleRetention;
        _memory.TaskTimelineOpened += () => _views[ReplayView.Timeline].Focus(NavigationMethod.Tab);
        _memory.BuildScopeChanged += () => RefreshComprehension();
        _memory.PersonalReadRequested += BeginPersonalRead;
        _memory.ListContentChosen += records => SaveSetting(SettingsCatalog.MemoryList, records ? SettingsCatalog.Records : SettingsCatalog.Rules);
        _memory.KeepPersonalRequested += OpenKeepPersonal;
        _memory.RemovePersonalRequested += OpenRemovePersonal;
        Width = 1440;
        Height = 900;
        MinWidth = 1100;
        MinHeight = 760;
        if (Environment.GetEnvironmentVariable("CONSTELLATE_UI_DIAGNOSTICS") == "minimum")
        { Width = MinWidth; Height = MinHeight; }
        Classes.Add("integrated-scope");
        WindowDecorations = WindowDecorations.Full;
        ExtendClientAreaToDecorationsHint = true;
        ExtendClientAreaTitleBarHeightHint = 40;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var root = new Grid { RowDefinitions = new RowDefinitions("40,*") };
        // The title bar leaves the system's corner free: the caption buttons at the right on Windows and Linux, the
        // traffic lights at the left on macOS (docs/cross-platform/rules.md, rule 11).
        var safe = WindowPlatform.Current.TitleBarSafeArea;
        var scope = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), Margin = new Thickness(12 + safe.Left,0,12,0), ColumnSpacing = 20 };
        _appMark ??= LoadArtwork("Constellate.png");
        _titleBand ??= LoadArtwork("TitleBand.png");
        var artwork = new Image { Source = _titleBand, Width = 500, Stretch = Stretch.Fill,
            HorizontalAlignment = HorizontalAlignment.Right, IsHitTestVisible = false };
        Grid.SetColumnSpan(artwork, 4); scope.Children.Add(artwork);
        Icon = new WindowIcon(_appMark);
        scope.Children.Add(new Image { Source = _appMark, Width = 30, Height = 30, VerticalAlignment = VerticalAlignment.Center });
        var memoryHeader = CreateMemoryHeader();
        var workspaceContext = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10, ClipToBounds = true };
        Grid.SetColumn(memoryHeader, 1);
        workspaceContext.Children.Add(_breadcrumb); workspaceContext.Children.Add(memoryHeader);
        Grid.SetColumn(workspaceContext, 1); scope.Children.Add(workspaceContext);
        SetSurfaceVisible(memoryHeader, true, animate: false);
        var harness = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Spacing = 8 };
        harness.Children.Add(HarnessChoices()); harness.Children.Add(_unreportedHarness); harness.Children.Add(_allowanceChip);
        Grid.SetColumn(harness, 2); scope.Children.Add(harness);
        _allowanceChip.Click += (_, _) =>
        {
            if (_workspace is null || _controller.IsReplay || _windowClosed) return;
            if (_controller.View == ReplayView.Presence) _presenceHarness = _allowanceSource;
            _showAllowance = !_showAllowance;
            if (_showAllowance) RevealInspector();
            Refresh(this, EventArgs.Empty);
        };
        _mode.Margin = new Thickness(10,0,safe.Right,0); Grid.SetColumn(_mode, 3); scope.Children.Add(_mode);
        var scopeSurface = Surface(scope, Night.Panel, new Thickness(0,0,0,1));
        WindowDecorationProperties.SetElementRole(scopeSurface, WindowDecorationsElementRole.TitleBar);
        WindowDecorationProperties.SetElementRole(_allowanceChip, WindowDecorationsElementRole.User);
        root.Children.Add(scopeSurface);

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,8,Auto") };
        Grid.SetRow(body, 1); root.Children.Add(body);
        BuildNavigationRail(body);

        var center = _center = new Grid { RowDefinitions = new RowDefinitions("*,64,40") };
        Grid.SetColumn(center, 1); body.Children.Add(center);
        var stage = _stage = new Grid { RowDefinitions = new RowDefinitions("Auto,*,86") };
        var header = new StackPanel { Margin = new Thickness(24,18,24,0), Spacing = 7 };
        header.Children.Add(_viewLabel);
        header.Children.Add(_heading); header.Children.Add(_ruleMeaning); header.Children.Add(_subtitle); header.Children.Add(_source); header.Children.Add(_historyState);
        _header = header;
        var viewTools = new WrapPanel { Orientation = Orientation.Horizontal };
        _detailChoicesHost.Margin = new Thickness(0,0,8,0); _connections.Margin = new Thickness(0,0,8,0);
        viewTools.Children.Add(_detailChoicesHost);
        _connections.Click += (_, _) => { _showConnections = !_showConnections; Refresh(this, EventArgs.Empty); _canvas.InvalidateVisual(); };
        ToolTip.SetTip(_connections, "Switch between the graph of who received which rule and what they made, and the three-card summary. Your selection, time, filters and draft stay as they are.");
        viewTools.Children.Add(_connections);
        _returnToCheckpoint.Click += (_, _) => ReturnToCheckpoint();
        viewTools.Children.Add(_returnToCheckpoint);
        _resultAction.Click += (_, _) =>
        {
            if (WorkspaceStory.Read(_controller.Document, _controller.Scene, _controller.HarnessFilter).Latest is { Passed: true } result)
            { RevealInspector(); _controller.Select(result.Id, InspectorTab.Inspector); }
        };
        header.Children.Add(_resultAction);
        var handover = _reviewHandover = ActionButton("Review hand-over", OpenHandover); handover.Name = "ReviewHandover";
        handover.HorizontalAlignment = HorizontalAlignment.Left; viewTools.Children.Add(handover); header.Children.Add(viewTools);
        _startBrief = ActionButton("Start session…", OpenBriefForm);
        _startBrief.Name = "StartOwnedSession"; _startBrief.Margin = new Thickness(8, 0, 0, 0); viewTools.Children.Add(_startBrief);
        // While a turn runs it cannot be pressed, and its tip says why, as the line beside it does (8 December).
        ToolTip.SetShowOnDisabled(_startBrief, true);
        _briefWorkbenchStatus = Label("", 11, Night.Secondary);
        _briefWorkbenchStatus.Name = "OwnedSessionStatus"; _briefWorkbenchStatus.TextWrapping = TextWrapping.Wrap;
        header.Children.Add(_briefWorkbenchStatus);
        stage.Children.Add(header);
        var views = new Grid();
        _workspaceScroll = new ScrollViewer { Content = _canvas, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        _storyView.Content = _storyContent;
        views.Children.Add(_workspaceScroll); views.Children.Add(_timeline); views.Children.Add(_memory); views.Children.Add(_presence); views.Children.Add(_storyView);
        BuildTaskBrowser(viewTools, views);
        Grid.SetRow(views, 1); stage.Children.Add(views);
        var footer = _footer = new StackPanel { Margin = new Thickness(36,8,24,0), Spacing = 9 };
        var comparison = ActionButton("Explain Control", () => { RevealInspector(); _showComparison = true; _controller.Select(null, InspectorTab.Inspector); });
        comparison.Name = "InspectComparison";
        ToolTip.SetTip(comparison, "Explain the Control session: the separate summary rule it received, its deliveries and its file. This does not start work.");
        var comparisonRow = _controlRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
        comparisonRow.Children.Add(_control); Grid.SetColumn(comparison, 1); comparisonRow.Children.Add(comparison); footer.Children.Add(comparisonRow);
        _footerNote.Name = "WorkspaceFooterNote"; footer.Children.Add(_footerNote);
        Grid.SetRow(footer, 2); stage.Children.Add(footer); center.Children.Add(stage); center.Children.Add(_handoverSheet);
        BuildSettings(body);
        KeyboardNavigation.SetTabNavigation(_handoverSheet, KeyboardNavigationMode.Cycle);
        _handoverSheet.KeyDown += CloseHandoverOnEscape;

        var time = _clockRow = new Grid { Name = "ReplayClockRow", ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(16,4), ColumnSpacing = 16 };
        // The slider keeps a usable width beside the story buttons (7 December walkthrough: it was squeezed to about 80 pixels).
        time.ColumnDefinitions[1].MinWidth = MinScrubberWidth;
        time.LayoutUpdated += (_, _) => FitStoryMoments();
        _clock.Width = 92; time.Children.Add(_clock);
        _scrubber = new Slider { Name = "ReplayScrubber", Minimum = 0, Maximum = controller.Document.LastSequence,
            TickFrequency = 1, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
        _scrubber.Classes.Add("replay-scrubber");
        _scrubber.ValueChanged += (_, _) => { if (!_updating) controller.Seek((long)Math.Round(_scrubber.Value)); };
        var scrubberAndTransport = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };
        scrubberAndTransport.Children.Add(_scrubber);
        var regularScrubber = _scrubber.Resources;
        var compactScrubber = new ResourceDictionary
        {
            ["SliderHorizontalHeight"] = 24d,
            ["SliderPreContentMargin"] = new GridLength(2),
            ["SliderPostContentMargin"] = new GridLength(2)
        };
        var moments = _momentsPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        var replayTransport = BuildReplayTransport(visible =>
        {
            time.Margin = new Thickness(16, visible ? 0 : 4);
            _scrubber.Resources = visible ? compactScrubber : regularScrubber;
            // One-line jump buttons share the play controls' bottom edge while the strip shows.
            moments.VerticalAlignment = visible ? VerticalAlignment.Bottom : VerticalAlignment.Center;
            moments.Margin = new Thickness(0, 0, 0, visible ? 8 : 0);
        });
        Grid.SetRow(replayTransport, 1); scrubberAndTransport.Children.Add(replayTransport);
        Grid.SetColumn(scrubberAndTransport, 1); time.Children.Add(scrubberAndTransport);
        _liveButton = ActionButton("Latest", ReturnToLatest);
        _liveButton.Name = "LiveButton"; moments.Children.Add(_liveButton);
        // Wide enough for "Latest", so the play strip does not move sideways when the text changes between Live and Latest.
        _liveButton.MinWidth = 88; _liveButton.HorizontalContentAlignment = HorizontalAlignment.Center;
        // Greyed at the latest moment, it still says why on hover (U1).
        ToolTip.SetShowOnDisabled(_liveButton, true);
        foreach (var moment in Enum.GetValues<StoryMoment>())
        {
            var button = ActionButton(moment.ToString(), () =>
            {
                if (moment == StoryMoment.Waiting) RevealInspector();
                controller.ShowMoment(moment);
            });
            var (label, help) = MomentLabel(moment);
            var text = new TextBlock { Text = label, TextAlignment = TextAlignment.Center, FontSize = 11, TextWrapping = TextWrapping.NoWrap };
            button.Content = text;
            Avalonia.Automation.AutomationProperties.SetName(button, label);
            ToolTip.SetTip(button, label + "\n" + help);
            button.Name = moment + "Moment"; moments.Children.Add(button);
            _storyMoments.Add(new(button, text, label, label[..label.IndexOf(' ')]));
        }
        Grid.SetColumn(moments, 2); time.Children.Add(moments);
        var timeBorder = Surface(time, Night.Panel, new Thickness(0,1,0,0)); Grid.SetRow(timeBorder, 1); center.Children.Add(timeBorder);
        var attentionContent = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(18,0) };
        attentionContent.Children.Add(_attentionText);
        var inspect = ActionButton("Inspect pending input", () =>
        {
            RevealInspector();
            if (Pending() is { } proposal) controller.Select(proposal.Id, InspectorTab.Inspector);
            else if (PendingFile() is { } file) { controller.SetView(ReplayView.Memory); controller.SelectFileCandidate(file.Id, InspectorTab.Inspector); }
        });
        inspect.Classes.Add("quiet"); Grid.SetColumn(inspect, 1); attentionContent.Children.Add(inspect);
        _attention = Surface(attentionContent, Night.Panel, new Thickness(0,1,0,0)); Grid.SetRow(_attention, 2); center.Children.Add(_attention);
        _attention.Name = "PendingInputBanner";

        var side = new Grid { RowDefinitions = new RowDefinitions("40,*,Auto") };
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Margin = new Thickness(8,0,44,0) };
        var scroll = _detailsScroll = new ScrollViewer { Name = "ContextDetailsScroll", Content = _detailsRoot, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        foreach (var tab in Enum.GetValues<InspectorTab>())
        {
            var button = ActionButton(tab.ToString(), () =>
            {
                if (controller.Tab == tab) return;
                controller.SetTab(tab);
                scroll.Offset = default;
            });
            button.Name = tab + "Tab"; button.Classes.Add("quiet"); _tabs[tab] = button; tabs.Children.Add(button);
        }
        side.Children.Add(Surface(tabs, Night.Panel, new Thickness(0,0,0,1)));
        _detailChoicesHost.Child = DetailChoices();
        Grid.SetRow(scroll, 1); side.Children.Add(scroll);
        var composer = new StackPanel { Margin = new Thickness(16,10), Spacing = 8 };
        composer.Children.Add(_composerTitle);
        _input = new TextBox { Name = "ComposerInput", IsEnabled = false, IsReadOnly = true,
            PlaceholderText = "Your sentence becomes the rule, word for word", AcceptsReturn = true, MinHeight = 64, TextWrapping = TextWrapping.Wrap, MaxLines = 6, MaxHeight = 140 };
        ToolTip.SetTip(_input, controller.ComposerReason); composer.Children.Add(_input);
        _input.TextChanged += (_, _) => RefreshComposer();
        var composerFoot = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 6 };
        composerFoot.Children.Add(_composerState);
        var mic = _dictation = new Button { Content = "◉", IsEnabled = false, Name = "DictationButton" }; Grid.SetColumn(mic, 1); composerFoot.Children.Add(mic);
        // A greyed control says what it is and why (U1): there is no dictation in this version.
        AutomationProperties.SetName(mic, "Dictation");
        AutomationProperties.SetHelpText(mic, DictationUnavailable);
        ToolTip.SetTip(mic, "Dictation\n" + DictationUnavailable); ToolTip.SetShowOnDisabled(mic, true);
        _send = new Button { Content = "Approve rule", IsEnabled = false, Name = "SendButton" }; Grid.SetColumn(_send, 2); composerFoot.Children.Add(_send);
        _send.Click += (_, _) => Send();
        composer.Children.Add(composerFoot);
        _ruleApprovalFoot = Surface(composer, Night.Panel, new Thickness(0,1,0,0)); Grid.SetRow(_ruleApprovalFoot, 2); side.Children.Add(_ruleApprovalFoot);
        _conversationFoot = BuildConversationComposer(); Grid.SetRow(_conversationFoot, 2); side.Children.Add(_conversationFoot);
        BuildInspectorRail(body, side);
        AttachRelateWrites(root);
        Content = root;
        controller.Changed += Refresh;
        // A click on a mark moves the chat only while the person can see it: the right-hand panel unfolded (7 December).
        Func<bool> chatInView = () => InspectorExpanded;
        controller.ChatInView = chatInView;
        if (live is not null) Opened += (_, _) => live.Start();
        Opened += (_, _) => StartAllowanceClock();
        Opened += (_, _) => StartSurfaceMotion();
        Closing += (_, _) => SaveWindowPlace();
        Closed += (_, _) =>
        {
            controller.Changed -= Refresh;
            if (ReferenceEquals(controller.ChatInView, chatInView)) controller.ChatInView = null;
            StopChatMotion();
            _settings.Changed -= OnSettingChanged;
            _settingsPanel.Detach();
            StopReplayPlayback();
            StopWriteLine();
            SettleSurfaces();
            CloseConnection();
            StopPageServer();
        };
        AddHandler(KeyDownEvent, FocusSelectedViewOnFirstTab, RoutingStrategies.Tunnel);
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && WindowState == WindowState.FullScreen)
            {
                WindowState = WindowState.Normal;
                e.Handled = true;
                return;
            }
            // Ctrl on Windows and Linux, Cmd on macOS (rule 12).
            var command = WindowPlatform.Current.CommandModifier;
            if (e.Key == Key.F12 && e.KeyModifiers == (command | KeyModifiers.Shift) &&
                Environment.GetEnvironmentVariable("CONSTELLATE_UI_DIAGNOSTICS") is "1" or "minimum")
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() => Console.Error.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
                { ClientWidth = ClientSize.Width, ClientHeight = ClientSize.Height, RenderScaling })), Avalonia.Threading.DispatcherPriority.Background);
                e.Handled = true; return;
            }
            if (e.Key == Key.O && e.KeyModifiers == (command | KeyModifiers.Shift) && WorkspaceChooser is { } choose)
            {
                choose(); e.Handled = true; return;
            }
            if (ToggleSettingsKey(e)) return;
            if (_input.IsKeyboardFocusWithin || _conversationInput.IsKeyboardFocusWithin || _handoverSheet.IsKeyboardFocusWithin ||
                _settingsPanel.IsKeyboardFocusWithin) return;
            if (e.KeyModifiers.HasFlag(command))
            {
                ReplayView? view = e.Key switch { Key.D1 => ReplayView.Presence, Key.D2 => ReplayView.Workspace, Key.D3 => ReplayView.Timeline, Key.D4 => ReplayView.Memory, _ => null };
                if (view is not null) { controller.SetView(view.Value); e.Handled = true; return; }
            }
            if (ReplayKey(e)) return;
            if (e.Key == Key.Left) controller.Step(-1);
            if (e.Key == Key.Right) controller.Step(1);
        };
        Refresh(this, EventArgs.Empty);
        WindowPlatform.Current.Attach(this);
        RestoreWindowPlace();
    }

    /// <summary>The three jump buttons name the loop's steps, in order, on one line each.</summary>
    internal static (string Label, string Help) MomentLabel(StoryMoment moment) => moment switch
    {
        StoryMoment.Waiting => ("1 Proposal waits", "Go to the recorded moment when a proposed rule change waits for an answer. The composer is read-only while viewing history."),
        StoryMoment.Impact => ("2 Rule changed", "Go to the recorded moment when the answer changed the rule. The composer is read-only while viewing history."),
        StoryMoment.Passing => ("3 Fix passes", "Go to the recorded moment of the latest passing check. The composer is read-only while viewing history."),
        _ => (moment.ToString(), "Go to this recorded moment. The composer is read-only while viewing history.")
    };

    private RuleNode? Pending() => _controller.Scene.PendingProposals.LastOrDefault();
    private FileCandidateNode? PendingFile() => _controller.Scene.FileCandidates.Values.LastOrDefault(file => file.IsPending);

    private void Send()
    {
        if (_live is null || !_send.IsEnabled) return;
        var words = _input.Text ?? "";
        BeginLiveAction("Saving your exact sentence…", async ct =>
        {
            var result = await _live.SendAsync(words, ct).ConfigureAwait(false);
            return () => { if (result.Saved && _input.Text == words) _input.Text = ""; };
        });
    }

    private void RefreshComposer()
    {
        _ruleApprovalFoot.IsVisible = _controller.Tab != InspectorTab.Conversation;
        var historyBlocked = false;
        var retryAvailable = _live?.CanRetryFileAcknowledgement == true;
        var retryOnly = retryAvailable && !_controller.CanCompose;
        var enabled = _ruleApprovalFoot.IsVisible && !_windowClosed && !_actionPending && !BrowsingArchive && _live is not null && (_controller.CanCompose || retryAvailable) &&
            (_workspace is null || _workspace.ComposerReadyForSelection);
        _input.IsEnabled = enabled;
        _input.IsReadOnly = !enabled;
        _send.IsEnabled = enabled && !string.IsNullOrWhiteSpace(_input.Text) && _input.Text.Length <= ContractLimits.MaxRevisionTextLength &&
            (_controller.CanCompose || _live!.MatchesFileAcknowledgement(_input.Text));
        var kind = MemoryProjection.KindName(_controller.ComposerCandidate?.Kind ?? DecisionKind.Rule);
        // An item kept for one task says so where it is approved (W5): "Approve practice for this task".
        var scope = MemoryProjection.ForScope(_controller.ComposerCandidate);
        _send.Content = retryOnly ? "Retry" : "Approve " + kind.ToLowerInvariant() + scope;
        _composerTitle.Text = _controller.IsReplay ? "COMPOSER · REPLAY" : retryOnly ? "COMPOSER · ACKNOWLEDGEMENT RETRY"
            : "COMPOSER · " + kind.ToUpperInvariant() + " APPROVAL" + scope.ToUpperInvariant();
        _composerState.Text = _controller.ComposerStatus ?? (_controller.IsConnected ? _controller.ComposerReason : "Replay is read-only");
        if (retryOnly) _composerState.Text = _live!.MatchesFileAcknowledgement(_input.Text ?? "")
            ? "Retry the original approval acknowledgement with the unchanged sentence. Its interaction and capture time are retained."
            : "The draft differs from the unconfirmed sentence. Restore its exact text to retry the original acknowledgement.";
        if (_actionPending) _composerState.Text = _actionNotice;
        else if (_workspace is not null && _controller.CanCompose && !_workspace.ComposerReadyForSelection)
        {
            historyBlocked = _workspace.CheckpointHistoryOnly;
            _composerState.Text = historyBlocked
                ? "Checkpoint history is preserved. Continuation is unavailable in this app instance. Your draft is kept."
                : "The proposal has not completed its evidence checks. Your draft is kept.";
        }
        // A proposal from a session the owner started in this app is not checkpoint history; it can be answered (W4).
        var chatProposal = _controller.ComposerCandidate is { } candidate && _controller.Scene.ProposedInChat(candidate);
        if (_workspace?.CheckpointHistoryOnly == true && _controller.SelectionKind != ReplaySelectionKind.FileCandidate && !chatProposal)
        {
            _composerTitle.Text = "CHECKPOINT HISTORY · REVIEW ONLY";
            if (!_actionPending && !_controller.IsSending && _controller.FeedAvailable)
                _composerState.Text = "Checkpoint generation cannot resume here. Inspect recorded evidence. Your draft is kept.";
        }
        else if (_controller.SelectionKind == ReplaySelectionKind.FileCandidate && !enabled && !retryOnly)
            _composerTitle.Text = "FILE EDIT · REVIEW ONLY";
        if (_controller.View == ReplayView.Presence)
        {
            _composerTitle.Text = "COMPOSER · PRESENCE · READ-ONLY";
            _composerState.Text = "Presence is read-only. Open the workspace to answer.";
        }
        if (BrowsingArchive)
        {
            _composerTitle.Text = "COMPOSER · ARCHIVE";
            _composerState.Text = "Archived task evidence is read-only.";
        }
        ToolTip.SetTip(_input, BrowsingArchive || historyBlocked && _controller.View != ReplayView.Presence ? _composerState.Text : _controller.ComposerReason);
    }

    private void Refresh(object? sender, EventArgs args)
    {
        ObserveRelateWrites();
        RestoreLedgerHeader();
        RefreshReplayTransport();
        // The owner's own message first: a held Resume and send, and the words of a session the box started (8 December).
        AdvanceResumeSend();
        AdvanceChatStart();
        AdvanceOverseerGrant();
        _planRefresh++;
        AdvanceOverseerPlan();
        AdvanceOverseerWorkspace();
        RefreshOverseerStanding();
        var navigationFocus = NavigationActionFocus();
        var animateSurfaces = BeginSurfaceRefresh();
        var scene = _controller.Scene;
        var pending = Pending();
        var pendingFile = PendingFile();
        var narrative = ReplayNarrative.For(scene, PackagedRecording, _controller.HarnessFilter);
        var currentContext = _workspace is not null && !_controller.IsReplay;
        var recording = _controller.Document.RecordingContext;
        // A live workspace goes by its configured name in replay too (8 December): its ledger's recorded name is its id ("live:…").
        var workspaceName = _workspace?.ConfiguredWorkspaceName ?? (recording is not null ? recording.WorkspaceName : scene.WorkspaceName);
        // The configured checkpoint task is named only where the demo applies; a workspace of the owner's own has no such task.
        var task = currentContext ? CheckpointDemoApplies ? _workspace!.TaskId : null : scene.Task;
        // The window of a live workspace is titled with the workspace's name in replay too, as it is live (8 December): the
        // recorded name of a connected ledger is its id ("live:…"), which names no workspace a person would know.
        Title = "Constellate — " + workspaceName + " · " + _controller.Document.OriginLabel.ToLowerInvariant() +
            (_controller.IsReplay ? " replay" : " live");
        _mode.Text = !_controller.IsConnected ? "◷ Replay" : !_controller.FeedAvailable ? "○ Connection unavailable"
            : _controller.FollowingLive ? "● Live" : "◷ Replay · connected";
        _liveButton.IsVisible = _controller.IsConnected;
        _liveButton.IsEnabled = !_controller.FollowingLive;
        _liveButton.Content = _controller.FollowingLive ? "Live" : "Live · " + _controller.Document.Events.Count(item => item.Seq > scene.Seq) + " newer";
        var viewName = _controller.View == ReplayView.Workspace ? "Workspace now" : _controller.View.ToString();
        _viewLabel.Text = viewName.ToUpperInvariant() + " · " + _controller.Document.OriginLabel.ToUpperInvariant();
        _heading.Text = _controller.View == ReplayView.Presence ? "Known in this window" : _controller.View == ReplayView.Memory ? "Workspace mind · " + workspaceName : task ?? workspaceName;
        _breadcrumb.Text = _controller.View == ReplayView.Presence ? "Constellate  ›  Known in this window" : "Constellate  ›  " + workspaceName + (task is null ? "" : "  ›  " + task);
        _subtitle.Text = _controller.View == ReplayView.Timeline ? "Sessions in time order · select a delivery, file or check"
            : _controller.View == ReplayView.Memory ? "Recorded rules, sessions, file versions and evidence at the selected time"
            : _controller.View == ReplayView.Presence ? "3 supported harness readers · 1 loaded workspace · current activity not reported"
            : narrative.Summary;
        if (currentContext && _controller.View == ReplayView.Workspace && scene.Goal is null && scene.Words.Count == 0 &&
            !scene.Checks.Values.Any(check => !check.IsFileDigest && check.Passed) && CheckpointDemoApplies)
            _subtitle.Text = _workspace!.ConfiguredTaskGoal + " · current configured task";
        _source.Text = "Source: " + (scene.Bases.Count == 0 ? "not reported" : string.Join(", ", scene.Bases)) + " · " + _controller.Document.OriginLabel.ToLowerInvariant() + " · timing shown in UTC";
        if (recording is not null) _source.Text += "\nDeclared recording context: " + recording.WorkspaceName +
            " · source " + recording.Source.Commit[..8] + " · selected recorded observations";
        if (_controller.Document.MetadataSummary(scene.Seq) is { } metadata) _source.Text += "\n" + metadata;
        // The connection notice and a feed error, as the source line carries them. The Git history header appends the same text.
        _sourceNoticesFull = (_controller.ConnectionNotice is { } notice ? " · " + notice : "") + (_controller.FeedError is { } error ? "\n" + error : "");
        _source.Text += _sourceNoticesFull;
        if (currentContext) _source.Text += "\nCurrent configured context · workspace " + _workspace!.Workspace + (task is null ? "" : " · task " + task);
        var savedCheckpoint = _workspace?.CheckpointHistoryOnly == true;
        var essentialNotice = savedCheckpoint && _controller.ConnectionNotice is "Selected local repository · fresh coding run" or "Live private workspace"
            ? null : _controller.ConnectionNotice;
        var exportConflict = _controller.Document.Records.Any(item => item.Event.Seq <= scene.Seq && item.Metadata.Export == ExportStatus.Conflict);
        var exportPending = !exportConflict && _controller.Document.Records.Any(item => item.Event.Seq <= scene.Seq && item.Metadata.Export == ExportStatus.Pending);
        var packageLine = recording is not null ? "\nThe package declares its source and limits." : "";
        var rawOnlyLine = _controller.Document.Records.Any(item => item.Event.Seq <= scene.Seq && item.Metadata.Projection == ProjectionDisposition.RawOnly)
            ? "\nSome captured events do not establish rule facts." : "";
        // Only a store recording with no inferred observation may say "Recorded, not inferred". Live ledgers and
        // authored previews keep their source line. For such a recording, Essential keeps that one caveat line; its
        // other caveats are here, at Full detail, and in the Inspector's Full-detail caveats.
        var recordedNotInferred = _controller.Document.Origin == ReplayOrigin.StoreRecording && scene.Bases.Count > 0 && !scene.Bases.Contains(Observed.Inferred);
        if (recordedNotInferred) _source.Text += packageLine + (exportConflict ? "\nAn export conflict is recorded." : exportPending ? "\nSome exports remain unconfirmed." : "") + rawOnlyLine;
        _sourceFull = _source.Text;
        _sourceNoticesEssential = (essentialNotice is { } connectionNotice ? " · " + connectionNotice : "") + (_controller.FeedError is { } feedError ? "\n" + feedError : "");
        _sourceEssential = (recordedNotInferred
                ? "Recorded, not inferred. What could not be observed is listed in Full detail."
                : "Source: " + (scene.Bases.Count == 0 ? "not reported" : string.Join(", ", scene.Bases)) + " · " + _controller.Document.OriginLabel.ToLowerInvariant() + packageLine +
                    (exportConflict ? "\nAn export conflict is recorded; review Full detail." : exportPending ? "\nSome exports remain unconfirmed; review Full detail." : "") + rawOnlyLine) +
            _sourceNoticesEssential +
            (currentContext && !savedCheckpoint ? "\nConfigured context is separate from historical observations." : "");
        _clock.Text = ReplayTime.Format(scene.At, seconds: true);
        _updating = true; _scrubber.Maximum = _controller.Document.LastSequence; _scrubber.Value = scene.Seq; _updating = false;
        if (pending is not null)
        {
            var chat = _workspace is not null && scene.ProposedInChat(pending);
            _attentionText.Text = (_controller.IsReplay || _workspace?.CheckpointHistoryOnly == true && !chat ? "◇  Recorded proposal · read-only · "
                : _workspace?.ProposalReadyForComposer == true || chat ? "◇  Waiting on your explicit answer · " : "◇  Proposal recorded · select to review · ") +
                (pending.Kind == DecisionKind.Rule ? "" : MemoryProjection.KindName(pending.Kind) + " · ") + ReplayLabels.Rule(pending.Key);
        }
        else if (pendingFile is not null)
            _attentionText.Text = (_controller.IsReplay ? "○  Recorded file edit · read-only · " : "○  File edit · inspect source and permission checks · ") + (pendingFile.Key ?? "rule not reported");
        else _attentionText.Text = "No input to review at this position";
        SetSurfaceVisible(_attention, !BrowsingArchive && (pending is not null || pendingFile is not null), animateSurfaces,
            visible => _center.RowDefinitions[2].Height = new GridLength(visible ? 40 : 0));
        _control.Text = narrative.ControlSummary;
        _controlRow.IsVisible = CheckpointDemoApplies;
        FitStoryMoments();
        _workspaceScroll.VerticalScrollBarVisibility = scene.Worktrees.Bands.Count > 0 ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        _canvas.InvalidateMeasure();
        _reviewHandover.IsVisible = _controller.View != ReplayView.Presence;
        RefreshOwnedBrief(scene);
        RefreshFileCheck(scene);
        RefreshHarnessChoices();
        RefreshPresence(DateTimeOffset.UtcNow);
        _footer.IsVisible = _controller.View == ReplayView.Workspace;
        _stage.RowDefinitions[0].Height = GridLength.Auto;
        _stage.RowDefinitions[2].Height = _footer.IsVisible ? GridLength.Auto : new GridLength(0);
        foreach (var (view, button) in _views)
        {
            button.Background = view == _controller.View ? Night.Raised : Brushes.Transparent;
        }
        _timeline.Refresh();
        _memory.SetSearch(_workspace?.MemorySearch, _workspace?.MemoryIndexStatus,
            !_windowClosed && _workspace is not null && _workspace.MemoryEnabled && _controller.IsConnected &&
            _controller.FollowingLive && _controller.FeedAvailable && _controller.View == ReplayView.Memory, _actionPending || _memoryPending);
        UpdateRuleRetention();
        UpdatePersonalMind();
        _memory.Refresh();
        foreach (var (tab, button) in _tabs)
        {
            button.FontWeight = tab == _controller.Tab ? FontWeight.SemiBold : FontWeight.Normal;
            button.BorderThickness = tab == _controller.Tab ? new Thickness(0,0,0,2) : new Thickness(0);
            button.BorderBrush = Night.Text;
        }
        RenderDetails(animateSurfaces);
        RefreshComposer();
        RefreshConversationComposer();
        RefreshComprehension(animateSurfaces);
        _focusedSurfaceBeforeRefresh = null;
        _canvas.PresentSelection();
        _canvas.PresentMarks(_workspaceScroll.IsEnabled && _controller.View == ReplayView.Workspace, animateSurfaces);
        _canvas.PresentWork(_workspaceScroll.IsEnabled && _controller.View == ReplayView.Workspace, animateSurfaces);
        _canvas.RefreshKeyboardAccess();
        _canvas.InvalidateVisual();
        RestoreNavigationFocus(navigationFocus);
    }

    private void RenderDetails(bool animateSurfaces)
    {
        _details.Children.Clear();
        var presence = _controller.View == ReplayView.Presence;
        if (_detailsRoot.Children.Count == 0 || presence != _detailsPresenceOrder)
        {
            _detailsPresenceOrder = presence;
            _detailsRoot.Children.Clear(); // Explicit navigation only, never a background refresh.
            _detailsRoot.Children.Add(_selectionLead);
            _detailsRoot.Children.Add(_fileSource);
            _detailsRoot.Children.Add(_harnessSelectionNote);
            _detailsRoot.Children.Add(_recordedDetailsHost);
            _detailsRoot.Children.Add(_ruleExplanation);
            _detailsRoot.Children.Add(_fullCaveats);
            if (presence) _detailsRoot.Children.Add(_details);
            _detailsRoot.Children.Add(_allowanceHost);
            _detailsRoot.Children.Add(_enteredBalancesHost);
            if (!presence) _detailsRoot.Children.Add(_details);
        }
        if (presence && _presenceHarness is null) { _allowanceHost.Child = null; _allowanceHost.IsVisible = false; _allowanceSourcePicker = null; }
        if (!ReferenceEquals(_recordedDetailsContext, _controller.Document.RecordingContext))
        {
            _recordedDetailsContext = _controller.Document.RecordingContext;
            _recordedDetailsHost.Child = null;
            _recordedDetailsHost.IsVisible = _recordedDetailsContext is not null;
            if (_recordedDetailsContext is { } recording)
            {
                var declared = new StackPanel { Spacing = 6 };
                declared.Children.Add(Label("Declared recording context · not runtime attestation", 11, Night.Muted));
                declared.Children.Add(new TextBlock { Text = recording.WorkspaceName + " · " + string.Join("; ", recording.Tasks.Select(task => task.Id + ": " + task.Goal)),
                    TextWrapping = TextWrapping.Wrap, Foreground = Night.Secondary });
                declared.Children.Add(new TextBlock { Text = "Source " + recording.Source.Commit + "\nLaunch " + recording.Source.LaunchCommit + "\n" +
                    string.Join(" · ", recording.Source.Versions.Select(version => version.Key + ": " + version.Value)), TextWrapping = TextWrapping.Wrap, Foreground = Night.Muted, FontSize = 10 });
                foreach (var limitation in recording.Source.Limitations) declared.Children.Add(new TextBlock { Text = limitation, TextWrapping = TextWrapping.Wrap, Foreground = Night.Muted, FontSize = 10 });
                _recordedDetailsHost.Child = new Expander { Name = "RecordedSourceContext", Header = "Recording source and limits", Content = declared };
            }
        }
        RenderHandover(animateSurfaces);
        var conversation = _controller.Tab == InspectorTab.Conversation;
        _recordedDetailsHost.IsVisible = !conversation && _recordedDetailsContext is not null;
        if (conversation)
        {
            RenderSelectedSource(null);
            SuspendEnteredResetEditor();
            _allowanceHost.IsVisible = false;
            _enteredBalancesHost.IsVisible = false;
            RenderConversation();
            return;
        }
        _detailsScroll.Transitions = null;
        _conversationClock = null;
        StopChatMotion();
        if (_controller.View == ReplayView.Presence)
        {
            RenderSelectedSource(null);
            SuspendEnteredResetEditor();
            _enteredBalancesHost.Child = null;
            _enteredBalancesHost.IsVisible = false;
            var now = DateTimeOffset.UtcNow;
            var model = PresenceAt(now);
            Section("PRESENCE · READ-ONLY");
            DetailTitle(_presenceHarness is { } harness ? HarnessPresentation.Name(harness) : model.Workspace.Name);
            switch (_controller.Tab)
            {
                case InspectorTab.Inspector:
                    RenderPresenceDetails(model, now);
                    if (_presenceHarness is { } selectedHarness) RenderSelectedTurns(null, selectedHarness);
                    return;
                case InspectorTab.Memory: RenderContextMemory(null, _presenceHarness); break;
            }
            if (_presenceHarness is not null) RenderAllowance(now);
            return;
        }
        RenderAllowance(DateTimeOffset.UtcNow);
        RenderEnteredResetBalances();
        var scene = _controller.Scene;
        var id = SelectionMatchesTaskMode() ? _controller.Selection : null;
        var observation = _controller.SelectedLedgerObservation;
        var showMemory = _controller.Tab == InspectorTab.Memory;
        var selectedFile = _controller.Tab == InspectorTab.Inspector && _controller.SelectionKind == ReplaySelectionKind.LedgerItem &&
            observation is null or SceneKind.FileWritten && id is not null && scene.Artifacts.ContainsKey(id);
        RenderSelectedSource(selectedFile ? scene.Artifacts[id!] : null);
        if (showMemory) RenderContextMemory(id);
        RenderOwnedBriefDetails();
        var checkpointTask = !selectedFile && !BrowsingArchive && (_controller.View != ReplayView.Timeline || scene.TaskBriefs.Count == 0);
        if (checkpointTask && CheckpointDemoApplies) RenderLiveWorkflow();
        // The graph is the Workspace default, so a live action's outcome must stay readable beside a selected file too, and in
        // a workspace the checkpoint demo does not apply to, where its task is not shown.
        else if (_workspace is not null && (checkpointTask || _controller.View == ReplayView.Workspace) && _actionNotice is not null)
            Detail(_actionNotice, name: "ActionNotice");
        if (showMemory) return;
        if (id is null)
        {
            if (_controller.View == ReplayView.Timeline)
            {
                var filter = _controller.HarnessFilter;
                Section(filter is { } harness ? "RECORDED DELIVERIES · " + HarnessPresentation.Name(harness) : "RECORDED DELIVERIES");
                Detail("Each delivery records host-side issuance, not acknowledgement or model use.");
                var deliveries = scene.Deliveries.Where(item => HarnessPresentation.IncludesSession(scene, filter, item.Session)).ToArray();
                foreach (var group in deliveries.GroupBy(item => (item.Session, item.Packet)).OrderBy(group => group.First().At))
                {
                    var delivery = group.First();
                    Link(ReplayTime.Format(delivery.At) + " · " + TraceLabel(delivery.Session) + " · " + delivery.Basis, delivery.Packet);
                    FullDetail("Session: " + delivery.Session + " · packet: " + delivery.Packet);
                }
                if (deliveries.Length == 0)
                    Detail(filter is null ? "Delivery not reported at this clock position." : "No deliveries shown for this harness at the selected time.");
            }
            else Detail("Select a rule, session, file or check.");
            return;
        }
        Section(_controller.Tab.ToString().ToUpperInvariant());
        if (_controller.SelectionKind == ReplaySelectionKind.RecordedTurn)
            RenderRecordedTurn();
        else if (_controller.SelectionKind is ReplaySelectionKind.ObservedRun or ReplaySelectionKind.ObservedMember)
            RenderObservedSelection(id);
        else if (_controller.SelectionKind == ReplaySelectionKind.FileCandidate)
        {
            if (scene.FileCandidates.TryGetValue(id, out var file)) RenderFileCandidate(file);
            else { DetailTitle(id); Detail("This file edit is not available at the current clock position."); }
        }
        else if (observation is null && scene.Rules.TryGetValue(id, out var rule)) RenderRule(rule);
        else if (observation is null && scene.PersonalRevisions.TryGetValue(id, out var personalCopy)) RenderPersonalCopy(personalCopy);
        else if (observation is null && scene.TaskBriefs.TryGetValue(id, out var brief)) RenderTaskRequest(id, brief);
        else if (observation is null or SceneKind.CheckRecorded && scene.Checks.TryGetValue(id, out var check)) RenderCheck(check);
        else if (observation is null or SceneKind.SessionStarted or SceneKind.FileCaptureStopped && scene.Sessions.TryGetValue(id, out var session))
            RenderSession(session);
        else if (observation is null && scene.Handovers.TryGetValue(id, out var handover))
        {
            DetailTitle("Observed hand-over");
            Detail(handover.Details.GetProperty("goal").GetString()!);
            Link("Source · " + handover.From, handover.From); Link("Recipient · " + handover.To, handover.To);
            Detail("Native rule receipt confirmation: " + ReplayTime.Format(handover.ConfirmedAt));
            Detail("Exact note: " + handover.Details.GetProperty("note").GetString());
            Detail("Task success and file capture: not reported.");
        }
        else if (observation is null or SceneKind.FileWritten && scene.Artifacts.TryGetValue(id, out var artifact))
        {
            FullDetail(artifact.Id); FullDetail("Digest: " + artifact.Digest);
            FullDetail("Commit: " + (artifact.Commit ?? "not reported"));
            Link("Produced by " + TraceLabel(artifact.Session), artifact.Session); FullDetail("Session: " + artifact.Session);
            RenderRuleIssuance(artifact);
            if (_workspace is { } owner && owner.CanVerifyFile(artifact))
                WorkflowButton("VerifyRecordedFile", owner.IsFileCheckRetry(artifact) ? "Retry recording file check" : "Verify checkout file against this version",
                    () => VerifyRecordedFile(artifact));
            foreach (var result in scene.Checks.Values.Where(result => result.Artifact == id))
            { Link(TraceLabel(result.Id), result.Id); FullDetail(result.Id); }
            RenderArtifactCommits(id, scene.ArtifactCommits.GetValueOrDefault(id) ?? Array.Empty<ObservedArtifactCommit>());
        }
        else if (observation is null && scene.Words.TryGetValue(id, out var words))
        { DetailTitle(words.Author == "you" ? SentenceCaption(words) : "Recorded words"); Detail(RecordedAuthorPrefix + words.Author); Detail(words.Text); FullDetail(words.Id); Detail(ReplayTime.Format(words.At)); }
        else if (observation is null && scene.Deliveries.FirstOrDefault(delivery => delivery.Packet == id) is { } delivery)
        {
            DetailTitle("Delivery"); FullDetail(delivery.Packet); Detail(delivery.Basis + " · " + ReplayTime.Format(delivery.At, seconds: true));
            Link("Given to " + (scene.Sessions.GetValueOrDefault(delivery.Session)?.Name ?? "role not reported"), delivery.Session);
            FullDetail("Session: " + delivery.Session);
            foreach (var revision in scene.Deliveries.Where(item => item.Packet == id).Select(item => item.Revision).Distinct(StringComparer.Ordinal))
            { Link(DeliveredLabel(revision), revision); FullDetail("Revision: " + revision); }
            Detail(delivery.InputAcknowledged ? "Claude acknowledged these exact words. Model use is unreported."
                : "The host recorded issuing this packet. Acknowledgement and model use are unreported.");
        }
        else { DetailTitle(id); Detail("This selection is not available at the current clock position."); }
        if (_controller.SelectionKind == ReplaySelectionKind.LedgerItem &&
            (scene.Artifacts.ContainsKey(id) || scene.Checks.ContainsKey(id) || scene.Sessions.ContainsKey(id) || scene.TaskBriefs.ContainsKey(id)))
            RenderSelectedTurns(id);
        Divider(); Section("OBSERVATION"); Detail(_controller.Document.OriginLabel + " · " + string.Join(", ", scene.Bases));
        FullDetail("Budget and request telemetry: not reported.");
    }

    private const string ImportedRuleBasis = "Imported shared-mind history · original state is a source claim";

    private void RenderRule(RuleNode rule)
    {
        var scene = _controller.Scene;
        var pending = scene.PendingProposals.Any(candidate => candidate.Id == rule.Id);
        var headingStart = _details.Children.Count;
        Section("◇  " + MemoryProjection.KindName(rule.Kind).ToUpperInvariant() + " · " + rule.Key);
        DetailTitle(rule.Text ?? "Proposal wording not reported");
        FullDetail(rule.Id);
        Detail(RuleTimeCaption(rule), name: "RuleTimeCaption");
        Detail(rule.ImportedOrigins is { Count: > 0 } ? ImportedRuleBasis
            : pending ? (rule.Kind == DecisionKind.Rule ? "Agent proposal · not the current rule"
                : MemoryProjection.KindName(rule.Kind) + " proposal · kept only when you approve it") : rule.Basis == "user-stated" ? MemoryProjection.Basis(rule, PackagedRecording) + " · " + ReplayTime.Format(rule.At)
            : rule.Basis == "agent-inferred" ? "An assumption" : "Basis: " + (rule.Basis ?? "not reported"), name: "RuleBasisCaption");
        // Current selection determines the matching lead; never consult the previous rendered lead.
        if (SelectedRuleForLead?.Id == rule.Id)
            foreach (var control in _details.Children.Skip(headingStart)) { control.Classes.Add("full-detail"); control.IsVisible = _fullDetails; }
        RenderRuleScope(rule);
        if (pending)
        {
            // A key that has no head yet holds nothing until the owner approves (W4); otherwise the existing rule stays.
            Detail("Proposed by " + (rule.Proposer is { } proposer ? TraceLabel(proposer) : "not reported") +
                (scene.Heads.ContainsKey(rule.Key) ? ". The existing rule remains in place." : ". Nothing is kept for this key until you approve it."));
            if (rule.Proposer is not null) FullDetail("Proposer: " + rule.Proposer);
            Detail(_controller.Document.Origin == ReplayOrigin.AuthoredFixture
                ? "Proposal time and duration: not reported. The fixture stages this gate at the approval anchor."
                : "Proposal time: " + ReplayTime.Format(rule.At) + ". Duration: not reported.");
            if (rule.Evidence is not null) { Link("Evidence · " + TraceLabel(rule.Evidence), rule.Evidence); FullDetail(rule.Evidence); }
            Detail("Only your explicit approval in an eligible live workspace can save the exact sentence as a " +
                MemoryProjection.KindName(rule.Kind).ToLowerInvariant() + ".");
        }
        else
        {
            if (rule.WordsId is not null) WordsLink(SentenceCaption(scene.Words.GetValueOrDefault(rule.WordsId)), rule.WordsId);
            RenderGiveRule(rule);
            RenderRuleRetraction(rule);
            if (rule.Proposer is not null) { Link("Proposed by " + TraceLabel(rule.Proposer), rule.Proposer); FullDetail(rule.Proposer); }
            if (rule.Evidence is not null) { Link("Supported by " + TraceLabel(rule.Evidence), rule.Evidence); FullDetail(rule.Evidence); }
        }
        Divider();
        // The same in-memory answer the "From Relate" block compares the store's rows with.
        var stale = StoreQueryPresentation.DrawnStale(scene, rule.Key);
        Section("RECEIVED AN EARLIER REVISION · " + stale.Count);
        foreach (var (holder, files) in stale)
        {
            Link(holder.Name ?? "Role not reported", holder.Id); FullDetail(holder.Id);
            foreach (var file in files) { Link(file.Path, file.Id); FullDetail(file.Id); }
        }
        RenderFromRelate(StoreQueryKind.Stale, rule.Key);
        if (scene.Heads.TryGetValue(rule.Key, out var head))
        {
            Section(rule.Id == head ? "GIVEN THE CURRENT REVISION" : "RECEIPTS FOR THE RULE IN EFFECT");
            foreach (var delivery in scene.Deliveries.Where(delivery => delivery.Revision == head))
            { Link((scene.Sessions.GetValueOrDefault(delivery.Session)?.Name ?? "Role not reported") + " · " + delivery.Basis, delivery.Packet); FullDetail(delivery.Packet); }
        }
        if (!CheckpointDemoApplies) return;
        Section(_controller.HarnessFilter is null ? "CONTROL" : "CONTROL · WHOLE WORKSPACE");
        Detail(ReplayNarrative.For(scene).ControlSummary);
    }

    private void RenderFileCandidate(FileCandidateNode file)
    {
        Section("EDITED SHARED FILE · " + (file.Key ?? "rule not reported"));
        DetailTitle(file.Candidate.ProposedText);
        Detail(file.Id, true);
        Detail("Operational file edit · not a revision or an agent proposal", name: "FileCandidateKindCaption");
        Detail("Source: " + file.SourceId, true);
        Detail("Note: " + file.Candidate.NoteIdentity + " · generation " + file.Candidate.NoteGeneration, true);
        Detail("State: " + file.Candidate.State);
        Link("Expected head · " + file.Candidate.ExpectedHead, file.Candidate.ExpectedHead);
        Detail("Proposed-text digest: " + file.Candidate.TextDigest, true);
        Detail("Observed-note digest: " + (file.ObservedNoteDigest ?? "not reported"), true);
        Detail("Observed-source digest: " + (file.ObservedSourceDigest ?? "not reported"), true);
        Detail("Published-source digest: " + (file.PublishedSourceDigest ?? "not reported"), true);
        Detail("Publication blocked: " + (file.PublicationBlocked is { } blocked ? blocked ? "yes" : "no" : "not reported"));
        Detail("Proposer, evidence, basis and observation time: not reported.");
        if (file.Candidate.ResultRevision is { } result) Link("Approved result · " + result, result);
        if (file.Candidate.Interaction is { } words) WordsLink("Your recorded approval words", words);
        Detail(_controller.FileCandidateReason(file));
        Detail("Approval saves your exact sentence. Publication remains separate and may be blocked by another edit.");
        Detail("File edits are discovered when this workspace opens; ledger refresh does not reread disk.");
    }

    private void RenderCheck(CheckNode check)
    {
        if (check.IsFileDigest)
        {
            DetailTitle(ReplayLabels.Result(check));
            Detail("Measured " + ReplayTime.Format(check.At, seconds: true));
            Detail("Observed digest · " + check.ObservedDigest, true);
            if (_controller.Scene.Artifacts.GetValueOrDefault(check.Artifact) is { } version)
                Detail("Recorded version digest · " + version.Digest, true);
            Link("File version · " + TraceLabel(check.Artifact), check.Artifact);
            return;
        }
        var auditStart = _details.Children.Count;
        DetailTitle((check.Passed ? "✓ Passed" : "× Failed") + (check.Rows is null ? " · row count not reported" : $": {check.Rows} rows"));
        FullDetail(check.Id);
        Detail(ReplayLabels.InjectedStop(check, boundary: true) + (check.FaultRow is null ? "" : "."));
        Detail(ReplayLabels.MissingRows(check.Missing));
        var human = HumanSentence(check);
        Divider(); Section(human is null ? "RECORDED ASSOCIATIONS · HUMAN SENTENCE NOT REPORTED"
            : PackagedRecording ? "RECORDED PATH TO THE SENTENCE" : "RECORDED PATH TO " + ReplayLabels.OwnerSentence(human).ToUpperInvariant());
        var path = _controller.Scene.Trace(check.Id);
        if (path.Count == 0) { Detail("A unique path to human words is not reported for this check."); Link(TraceLabel(check.Artifact), check.Artifact); FullDetail(check.Artifact); }
        else foreach (var step in path)
        {
            if (step == path[^1] && _controller.Scene.Words.ContainsKey(step)) WordsLink("○  " + TraceLabel(step), step);
            else Link("○  " + TraceLabel(step), step);
            FullDetail(step);
        }
        if (human is { } words)
            _details.Children.Add(new Border { Background = Night.Raised, BorderBrush = Night.Strong, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(12),
                Child = new TextBlock { Text = words.Text, TextWrapping = TextWrapping.Wrap } });
        Detail("This path shows recorded associations and issuance, not model causality.");
        FullDetail("Task-id-only startup: not reported.");
        // Only the redundant selected-check audit is on demand. Workflow actions and other selections stay untouched.
        foreach (var control in _details.Children.Skip(auditStart)) { control.Classes.Add("full-detail"); control.IsVisible = _fullDetails; }
        // The query behind the path, and the behaviour check for the checked file, stay visible at either detail level.
        RenderFromRelate(StoreQueryKind.Trace, check.Id);
        if (_controller.Scene.Artifacts.GetValueOrDefault(check.Artifact) is { } checkedFile) RenderRuleIssuance(checkedFile);
    }

    private void RenderSession(SessionNode session)
    {
        DetailTitle(session.Name ?? "Role not reported"); FullDetail(session.Id);
        var conversation = ActionButton("Open in Conversation", () => OpenConversation(session));
        conversation.Name = "OpenConversationSession";
        _details.Children.Add(conversation);
        Detail(HarnessPresentation.Name(session.Harness));
        Detail("Started " + ReplayTime.Format(session.Started));
        FullDetail("Ended: " + ReplayTime.Format(session.Ended));
        // The running process's stop, said at once; and each stop the ledger holds for the session's earlier processes (issue 2).
        var liveStop = !_controller.IsReplay && !BrowsingArchive ? _workspace?.FileCaptureStopped(session.Id) : null;
        if (liveStop is not null) Detail(CaptureStoppedLine(session.Name, liveStop), name: "SessionCaptureStopped");
        foreach (var recorded in _controller.Scene.CaptureStops.Where(stop => stop.Session == session.Id && stop.Stop.At != liveStop?.At))
            Detail(RecordedCaptureStopLine(recorded.Stop), name: "SessionRecordedCaptureStop");
        if (session.Task is { } task && _controller.Scene.TaskBriefs.TryGetValue(task, out var brief))
        {
            FullDetail("Task id: " + task);
            Section("TASK BRIEF");
            Detail(brief, name: "OwnedSessionBrief");
            // A session started on a task that already existed: the task's brief above, and the words this session was told.
            if (_controller.Scene.TaskContinuations.GetValueOrDefault(session.Id) is { } continued && continued.Task == task)
            {
                Section("INSTRUCTION FOR THIS SESSION");
                Detail(continued.Instruction, name: "OwnedSessionInstruction");
                Detail("Continues this task. Recorded " + ReplayTime.Format(continued.At, seconds: true), name: "OwnedSessionContinues");
            }
            Detail(ChatResumePresentation.ExitLine(session.Ended,
                _controller.IsReplay || BrowsingArchive ? null : _workspace?.KeptChatLastExit(session)));
            RenderOwnedSessionCommands(session);
            RenderOwnedSessionEnd(session);
            RenderChatResume(session);
            RenderTaskCompletion(task);
            if (_controller.View != ReplayView.Memory) OpenTaskMemoryAction(task);
        }
        else Detail("Explicit task: " + (session.Task ?? "not reported"));
        RenderOverseerGuidance(session);
        if (session.Task is { } planned && _controller.Scene.TaskBriefs.ContainsKey(planned)) RenderWorkPlan(session);
        foreach (var handover in _controller.Scene.Handovers.Values.Where(handover => handover.From == session.Id || handover.To == session.Id))
        {
            Section("HAND-OVER CONTEXT");
            Detail(handover.Details.GetProperty("goal").GetString()!);
            Detail("From " + handover.From + " · to " + handover.To);
            Detail("Request: " + ReplayTime.Format(handover.RequestedAt) + " · context receipt: " + (handover.ContextSourceId ?? "not reported"));
            Detail("Native rule receipt confirmation: " + ReplayTime.Format(handover.ConfirmedAt));
            Detail("Exact note: " + handover.Details.GetProperty("note").GetString());
            Detail("Transcript pointer, task success and file capture: not reported. Context issuance is not a delivery.");
        }
        if (_controller.Scene.Worktrees.Sessions.TryGetValue(session.Id, out var checkout))
        {
            Section("OBSERVED CHECKOUT SNAPSHOT"); Detail(checkout.Caption);
            FullDetail("Physical checkout: " + checkout.Id); FullDetail("Repository: " + checkout.Repository);
            Detail("Observed: " + ReplayTime.Format(checkout.ObservedAt));
            Detail("Folder and branch are this session's immutable observation, not current Git state.");
        }
        else Detail("Worktree, folder and branch: not reported.");
        foreach (var group in _controller.Scene.Runs.Groups.Where(group => group.RootSession == session.Id))
            ObservedLink(group.Counts + " · derived ROOT grouping", group.Id);
        Section("GIVEN");
        foreach (var delivery in _controller.Scene.Deliveries.Where(delivery => delivery.Session == session.Id))
        { Link("Delivery · " + delivery.Basis, delivery.Packet); FullDetail(delivery.Packet); }
        Section("PRODUCED");
        foreach (var artifact in _controller.Scene.Artifacts.Values.Where(artifact => artifact.Session == session.Id))
        { Link(artifact.Path, artifact.Id); FullDetail(artifact.Id); }
        RenderSessionSettings(session);
        Detail("Transcript: not reported.");
    }

    private string TraceLabel(string id)
    {
        var scene = _controller.Scene;
        if (scene.Checks.TryGetValue(id, out var check)) return check.IsFileDigest ? ReplayLabels.Result(check)
            : "Check · " + (check.Passed ? "passed" : "failed") + (check.Rows is null ? "" : " · " + check.Rows + " rows");
        if (scene.Artifacts.TryGetValue(id, out var artifact)) return "File · " + artifact.Path;
        if (scene.Sessions.TryGetValue(id, out var session)) return "Session · " + (session.Name ?? "role not reported");
        if (scene.Rules.TryGetValue(id, out var rule)) return MemoryProjection.KindName(rule.Kind) + " · " + rule.Key;
        if (scene.Words.TryGetValue(id, out var words)) return words.Author == "you" ? SentenceCaption(words) : "Words · " + words.Author;
        if (scene.Deliveries.Any(delivery => delivery.Packet == id)) return "Delivery · recorded issuance";
        return id;
    }

    private void Section(string text, StackPanel? parent = null) => (parent ?? _details).Children.Add(new TextBlock { Text = text, FontSize = 11, Foreground = Night.Muted, TextWrapping = TextWrapping.Wrap });
    private string? artifactCommitSelection;
    private int artifactCommitPage;
    private void RenderArtifactCommits(string artifact, IReadOnlyList<ObservedArtifactCommit> memberships)
    {
        const int pageSize = 3;
        if (artifactCommitSelection != artifact) { artifactCommitSelection = artifact; artifactCommitPage = 0; }
        var lastPage = Math.Max(0, (memberships.Count - 1) / pageSize);
        artifactCommitPage = Math.Clamp(artifactCommitPage, 0, lastPage);
        if (memberships.Count == 0) { Detail("Observed in commit: not reported"); return; }
        var offset = artifactCommitPage * pageSize;
        Detail("Observed commit memberships · " + memberships.Count + " · showing " + (offset + 1) + "–" +
            Math.Min(offset + pageSize, memberships.Count), name: "ArtifactCommitPageStatus");
        foreach (var membership in memberships.Skip(offset).Take(pageSize))
        {
            FullDetail("Observed in commit: " + membership.Commit);
            FullDetail("Repository: " + membership.Repository); FullDetail("Blob: " + membership.Blob);
            Detail("Bytes: " + membership.ByteLength + " · observed " + ReplayTime.Format(membership.ObservedAt, seconds: true));
            FullDetail("Source event: " + membership.SourceId);
        }
        if (memberships.Count > pageSize)
        {
            var pages = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            void AddPage(string name, string text, int page, bool enabled)
            {
                var button = ActionButton(text, () => { artifactCommitPage = page; Refresh(this, EventArgs.Empty); });
                button.Name = name; button.IsEnabled = enabled; button.Classes.Add("quiet"); pages.Children.Add(button);
            }
            AddPage("FirstArtifactCommits", "First", 0, artifactCommitPage != 0);
            AddPage("PreviousArtifactCommits", "Previous", artifactCommitPage - 1, artifactCommitPage != 0);
            AddPage("NextArtifactCommits", "Next", artifactCommitPage + 1, artifactCommitPage < lastPage);
            AddPage("LatestArtifactCommits", "Latest", lastPage, artifactCommitPage < lastPage);
            _details.Children.Add(pages);
        }
        Detail("Exact committed bytes were observed. Commit author, commit time and task success are not reported.");
    }
    private void DetailTitle(string text, StackPanel? parent = null) => (parent ?? _details).Children.Add(new TextBlock { Text = text, FontSize = 15, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
    private void Detail(string text, bool literal = false, string? name = null, bool fullOnly = false, StackPanel? parent = null)
    {
        var row = new TextBlock { Name = name, Text = text, Foreground = Night.Secondary, FontFamily = literal ? Night.Mono : Night.Inter, TextWrapping = TextWrapping.Wrap, LineHeight = 20 };
        if (fullOnly) { row.Classes.Add("full-detail"); row.IsVisible = _fullDetails; }
        (parent ?? _details).Children.Add(row);
    }
    private void Divider() => _details.Children.Add(new Border { Height = 1, Background = Night.Line, Margin = new Thickness(0,8) });
    private Button Link(string text, string target, SceneKind? observation = null)
        => DetailLink(text, target, () => _controller.SelectLedger(target, InspectorTab.Inspector, observation), observation);
    private void WordsLink(string text, string target) => DetailLink(text, target, () => _controller.SelectWords(target));
    private Button DetailLink(string text, string target, Action select, SceneKind? observation = null)
    {
        var timelineLink = BrowsingArchive && !TaskModeIncludes(target, observation);
        if (timelineLink) text += " · Timeline";
        var button = ActionButton(text, () =>
        {
            if (timelineLink) _controller.SetView(ReplayView.Timeline);
            select();
            if (timelineLink) _views[ReplayView.Timeline].Focus(NavigationMethod.Tab);
        });
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Left;
        button.Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        button.Tag = target; ToolTip.SetTip(button, ReplayLabels.Tip(_controller.Scene, target, _fullDetails, PackagedRecording));
        button.Classes.Add("quiet"); _details.Children.Add(button);
        return button;
    }
    private static TextBlock Label(string text, double size = 13, IBrush? brush = null) => new() { Text = text, FontSize = size, Foreground = brush ?? Night.Text, VerticalAlignment = VerticalAlignment.Center };
    private static Border Surface(Control child, IBrush brush, Thickness border) => new() { Background = brush, BorderBrush = Night.Line, BorderThickness = border, Child = child };
    private static Button ActionButton(string text, Action action)
    { var button = new Button { Content = text }; button.Click += (_, _) => action(); return button; }
    private static Bitmap LoadArtwork(string file)
    {
        using var resource = AssetLoader.Open(new Uri("avares://Constellate.App/Assets/" + file));
        return new Bitmap(resource);
    }
}

internal static class Night
{
    public static IBrush Ground => Resource("GroundBrush");
    public static IBrush Panel => Resource("PanelBrush");
    public static IBrush Raised => Resource("RaisedBrush");
    public static IBrush Line => Resource("LineBrush");
    public static IBrush Strong => Resource("StrongLineBrush");
    public static IBrush Text => Resource("TextBrush");
    public static IBrush Secondary => Resource("SecondaryBrush");
    public static IBrush Muted => Resource("MutedBrush");
    public static IBrush Copilot => Resource("CopilotBrush");
    public static IBrush Amber => Resource("AmberBrush");
    public static IBrush Red => Resource("RedBrush");
    public static IBrush Green => Resource("GreenBrush");
    /// <summary>The chat's tints (7 December 2026), as in the design preview the owner approved
    /// (docs/design/previews/overseer-and-chat.html): the agent's blue, a darker step of it while it works, your green, the
    /// Overseer's violet with its violet line. Text, Secondary and the violet caption keep WCAG AA on each; the sides part by
    /// position and the Overseer also by its dashed line.</summary>
    public static IBrush AgentBubble => Resource("AgentBubbleBrush");
    public static IBrush AgentWorkingBubble => Resource("AgentWorkingBubbleBrush");
    public static IBrush YouBubble => Resource("YouBubbleBrush");
    public static IBrush OverseerBubble => Resource("OverseerBubbleBrush");
    public static IBrush OverseerLine => Resource("OverseerLineBrush");
    public static readonly FontFamily Inter = new("avares://Avalonia.Fonts.Inter/Assets#Inter");
    public static readonly FontFamily Mono = new("avares://Constellate.App/Assets/Fonts#JetBrains Mono");
    private static IBrush Resource(string key) => Application.Current!.Resources.TryGetResource(key,
        Application.Current.ActualThemeVariant, out var value) && value is IBrush brush ? brush
        : throw new InvalidOperationException("Missing Night chart resource: " + key);
}
