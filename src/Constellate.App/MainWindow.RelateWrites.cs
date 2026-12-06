using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>
/// Relate, visible on every write: when a store reports a write done, a pulse runs along the header's arrow into the
/// Relate mark and one line beside it names the store and the write for about three seconds. Hover or click on the
/// header opens the last twenty writes; each one selects its node, or says it is not on this view. Only writes a store
/// reported appear. Less motion keeps the line and drops the pulse.
/// </summary>
public sealed partial class MainWindow
{
    internal const string RouteExplanation = "The Constellate mind host connects Codex, Claude Code and GitHub Copilot to shared memory in Relate.";
    internal const string WriteClocks = "Times are UTC observation times. A workspace-ledger write shows when its event was observed, as recorded; " +
        "a shared-mind or personal-store write shows when this window saw its store report it.";
    internal const string SelectOnMemory = "On the Memory view, a write selects only a rule that its list of rules shows. Other writes are selected on the Workspace and Timeline views.";
    internal const string SelectOnPresence = "Writes are selected on the Workspace and Timeline views, and a rule's write on the Memory view.";
    internal const string NoNodeToSelect = "This write names nothing to select.";
    internal static readonly TimeSpan WriteLineDuration = TimeSpan.FromSeconds(3);
    private const double WriteListWidth = 470;
    private readonly RelateWriteFeed _relateWrites = new();
    private readonly TextBlock _writeLine = new()
    {
        Name = "RelateWriteLine", FontSize = 11, Foreground = Night.Secondary, VerticalAlignment = VerticalAlignment.Center,
        MaxWidth = 480, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(6, 0, 2, 0), IsVisible = false
    };
    private DispatcherTimer? _writeLineTimer;
    private DispatcherTimer? _writeListClose;
    private readonly StackPanel _writeItems = new() { Name = "RelateWriteItems", Spacing = 2 };
    private readonly TextBlock _writeListStatus = new()
    {
        Name = "RelateWriteListStatus", FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap, IsVisible = false
    };
    private readonly Border _writeList = new()
    {
        Name = "RelateWriteList", Width = WriteListWidth, Background = Night.Raised, BorderBrush = Night.Line, BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 10), IsVisible = false, ZIndex = 20,
        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
    };
    private Grid? _writeListHost;
    private bool _writeListPinned;

    /// <summary>The writes this window has seen reported, newest first.</summary>
    internal IReadOnlyList<RelateWrite> RelateWrites => _relateWrites.Recent;
    internal bool WriteListOpen => _writeList.IsVisible;

    /// <summary>The list sits over the window, under the header, so it is drawn in the window's own frame.</summary>
    private void AttachRelateWrites(Grid root)
    {
        _writeListHost = root;
        var title = new TextBlock
        {
            Text = "WRITES RELATE REPORTED · LAST " + RelateWriteFeed.Capacity + " · NEWEST REPORT FIRST", FontSize = 11, Foreground = Night.Muted,
            FontWeight = FontWeight.Medium, LetterSpacing = .4
        };
        var explanation = new TextBlock
        {
            Text = RouteExplanation + " A write appears here once its store reports it done; select one to find its node.",
            FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap
        };
        // Two clocks are in this list: this line says which kind of write uses which, and each time's tooltip says its own.
        var clocks = new TextBlock
        {
            Name = "RelateWriteClocks", Text = WriteClocks, FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap
        };
        _writeList.Child = new StackPanel
        {
            Spacing = 8,
            Children = { title, explanation, clocks, new ScrollViewer { MaxHeight = 420, Content = _writeItems }, _writeListStatus }
        };
        AutomationProperties.SetName(_writeList, "Writes Relate reported");
        _writeList.PointerEntered += (_, _) => _writeListClose?.Stop();
        _writeList.PointerExited += (_, _) => ScheduleWriteListClose();
        _writeList.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            CloseWriteList();
            _memoryHeader?.Focus(NavigationMethod.Tab);
            e.Handled = true;
        };
        Grid.SetRow(_writeList, 1);
        root.Children.Add(_writeList);
    }

    private void AttachWriteListTriggers(Border strip)
    {
        strip.Focusable = true;
        strip.Cursor = new Cursor(StandardCursorType.Hand);
        AutomationProperties.SetName(strip, RouteExplanation);
        AutomationProperties.SetHelpText(strip, "Hover, click or press Enter for the last twenty writes Relate reported.");
        strip.AttachedToVisualTree += (_, _) =>
        {
            if (strip.Parent is Control column) column.SizeChanged += (_, _) => { if (_writeLine.IsVisible) FitWriteLine(); };
        };
        // A new workspace or task name in the breadcrumb takes back its room from a showing line.
        _breadcrumb.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty && _writeLine.IsVisible) FitWriteLine(); };
        // The header is in the title bar; this part takes its own clicks instead of moving the window.
        WindowDecorationProperties.SetElementRole(strip, WindowDecorationsElementRole.User);
        strip.PointerEntered += (_, _) => { _writeListClose?.Stop(); if (!_writeList.IsVisible) OpenWriteList(pinned: false); };
        strip.PointerExited += (_, _) => ScheduleWriteListClose();
        strip.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(strip).Properties.IsLeftButtonPressed) return;
            ToggleWriteList();
            e.Handled = true;
        };
        strip.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Space) { ToggleWriteList(); e.Handled = true; }
            else if (e.Key == Key.Escape && _writeList.IsVisible) { CloseWriteList(); e.Handled = true; }
        };
    }

    /// <summary>A click pins the list open, or closes a pinned list.</summary>
    internal void ToggleWriteList()
    {
        if (_writeList.IsVisible && _writeListPinned) CloseWriteList();
        else OpenWriteList(pinned: true);
    }

    internal void OpenWriteList(bool pinned)
    {
        _writeListClose?.Stop();
        _writeListPinned |= pinned;
        if (!_writeList.IsVisible) _writeListStatus.IsVisible = false;
        RenderWriteList();
        PlaceWriteList();
        _writeList.IsVisible = true;
    }

    internal void CloseWriteList()
    {
        _writeListClose?.Stop();
        _writeList.IsVisible = false;
        _writeListPinned = false;
    }

    private void ScheduleWriteListClose()
    {
        if (_writeListPinned || !_writeList.IsVisible) return;
        _writeListClose ??= new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background, (_, _) =>
        {
            _writeListClose!.Stop();
            if (!_writeListPinned && !_writeList.IsPointerOver && _memoryHeader?.IsPointerOver != true) CloseWriteList();
        });
        _writeListClose.Stop();
        _writeListClose.Start();
    }

    /// <summary>Right-aligned under the header, inside the window.</summary>
    private void PlaceWriteList()
    {
        if (_memoryHeader is not { } header || _writeListHost is not { } host) return;
        var right = header.TranslatePoint(new Point(header.Bounds.Width, 0), host)?.X ?? host.Bounds.Width;
        var left = Math.Max(8, Math.Min(right, host.Bounds.Width - 8) - WriteListWidth);
        _writeList.Margin = new Thickness(left, 4, 0, 0);
    }

    private void RenderWriteList()
    {
        _writeItems.Children.Clear();
        if (_relateWrites.Recent.Count == 0)
        {
            _writeItems.Children.Add(new TextBlock
            {
                Name = "RelateWriteListEmpty", FontSize = 12, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap,
                Text = _controller.Document.Origin == ReplayOrigin.AuthoredFixture
                    ? "The authored design preview writes nothing to Relate."
                    : "No write has been reported since this window opened."
            });
            return;
        }
        foreach (var write in _relateWrites.Recent)
        {
            var dot = new Ellipse { Width = 7, Height = 7, Fill = Tone(write), VerticalAlignment = VerticalAlignment.Center };
            // One column width for every row; a write without a recorded time says so in two short lines.
            var time = new TextBlock
            {
                Name = "RelateWriteTime", Text = write.Time, FontFamily = write.At is null ? Night.Inter : Night.Mono,
                FontSize = write.At is null ? 10 : 11, Width = 58, TextWrapping = TextWrapping.Wrap,
                Foreground = write.At is null ? Night.Muted : Night.Secondary, VerticalAlignment = VerticalAlignment.Top
            };
            ToolTip.SetTip(time, write.TimeMeaning);
            var words = new TextBlock
            {
                Text = write.StoreName + " · " + write.Words + (write.Replayed ? " · replayed" : "") + (write.Late ? " · filed late" : ""),
                FontSize = 12, Foreground = Night.Text, TextWrapping = TextWrapping.Wrap
            };
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*"), ColumnSpacing = 8, Children = { dot, time, words } };
            Grid.SetColumn(time, 1); Grid.SetColumn(words, 2);
            var item = new Button
            {
                Name = "RelateWriteItem", Content = row, Tag = write, HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(6, 4)
            };
            item.Classes.Add("quiet");
            AutomationProperties.SetName(item, write.Line + ". " + write.TimeMeaning);
            ToolTip.SetTip(item, "Select its node on this view. Selecting starts nothing and approves nothing.");
            item.Click += (_, _) => SelectWrite(write);
            _writeItems.Children.Add(item);
        }
    }

    /// <summary>Selects the write's node when the current view draws it. The Workspace and Timeline views are asked which
    /// nodes they draw, and only there does the list say a write is not on the view. The Memory view's list of rules
    /// selects a rule it lists; elsewhere the list says where writes are selected, and denies nothing.</summary>
    internal void SelectWrite(RelateWrite write)
    {
        if (write.Node is not { } id)
        {
            WriteListStatus(NoNodeToSelect);
            return;
        }
        switch (_controller.View)
        {
            case ReplayView.Workspace or ReplayView.Timeline:
                var drawn = _controller.View == ReplayView.Workspace
                    ? _canvas.IsEffectivelyVisible && _canvas.VisibleNodeIds.Contains(id)
                    : _timeline.IsEffectivelyVisible && _timeline.VisibleNodeIds.Contains(id);
                if (!drawn) { WriteListStatus("Not on this view: " + write.Words + "."); return; }
                _writeListStatus.IsVisible = false;
                RevealInspector();
                // Your sentence is a recorded turn, selected as the canvas selects it; everything else is a ledger item.
                if (write.Observation == SceneKind.TurnEnded) _controller.SelectWords(id);
                else _controller.SelectLedger(id, InspectorTab.Inspector, write.Observation);
                return;
            case ReplayView.Memory when _memory.ListsRule(id):
                // As the Memory view's own revision links select it.
                _writeListStatus.IsVisible = false;
                RevealInspector();
                _controller.Select(id, InspectorTab.Inspector);
                return;
            case ReplayView.Memory:
                WriteListStatus(SelectOnMemory);
                return;
            default:
                WriteListStatus(SelectOnPresence);
                return;
        }
    }

    private void WriteListStatus(string text)
    {
        _writeListStatus.Text = text;
        _writeListStatus.IsVisible = true;
    }

    /// <summary>Called with every frame: the controller's document and clock say which writes are new.</summary>
    private void ObserveRelateWrites() => AnnounceWrites(_relateWrites.Observe(_controller));

    /// <summary>A write a store reported outside the ledger feed, such as the home store's.</summary>
    private void AnnounceWrite(RelateWrite write)
    {
        _relateWrites.Add(write);
        AnnounceWrites([write]);
    }

    private void AnnounceWrites(IReadOnlyList<RelateWrite> writes)
    {
        if (writes.Count == 0 || _windowClosed) return;
        var last = writes[^1];
        _writeLine.Text = last.Line;
        ToolTip.SetTip(_writeLine, last.Line);
        FitWriteLine();
        _writeLine.IsVisible = true;
        _writeLineTimer ??= new DispatcherTimer(WriteLineDuration, DispatcherPriority.Background, (_, _) =>
        {
            _writeLineTimer!.Stop();
            _writeLine.IsVisible = false;
        });
        _writeLineTimer.Stop();
        _writeLineTimer.Start();
        if (_writeList.IsVisible) RenderWriteList();
        // A late receipt is filed at its own time and does not move; a replayed write moves only on a deliberate step.
        var moving = writes.LastOrDefault(write => !write.Late && (!write.Replayed || _controller.IsReplayStepping));
        if (moving is not null && _windowOpened && !_canvas.ReducedMotion) _ = PulseWriteAsync(Tone(moving));
    }

    /// <summary>The header sits in a column sized to its content, so the line is given what the scope bar leaves once the
    /// rest of the header and the breadcrumb have their room. The breadcrumb keeps its whole measured width up to
    /// <see cref="BreadcrumbReserve"/>, so a write does not hide the workspace or task it names. The full words stay in the
    /// line's tooltip and in the list.</summary>
    private void FitWriteLine()
    {
        const double widest = 480;
        if (_memoryHeader is not { Parent: Grid column, Child: StackPanel route } || column.Bounds.Width <= 0) return;
        var rest = route.Children.Where(child => !ReferenceEquals(child, _writeLine) && child.IsVisible)
            .Sum(child => child.DesiredSize.Width + route.Spacing) + _memoryHeader.Padding.Left + _memoryHeader.Padding.Right +
            _memoryHeader.BorderThickness.Left + _memoryHeader.BorderThickness.Right + _writeLine.Margin.Left + _writeLine.Margin.Right;
        var breadcrumb = Math.Min(BreadcrumbWidth(), BreadcrumbReserve) + column.ColumnSpacing;
        _writeLine.MaxWidth = Math.Clamp(column.Bounds.Width - rest - breadcrumb, 0, widest);
    }

    /// <summary>The most of the scope bar the breadcrumb keeps from a write line: enough for "Constellate › workspace ›
    /// task" with names of ordinary length.</summary>
    internal const double BreadcrumbReserve = 300;

    /// <summary>The breadcrumb's whole width on one line, measured with its own font.</summary>
    internal double BreadcrumbWidth() => string.IsNullOrEmpty(_breadcrumb.Text) ? 0
        : new FormattedText(_breadcrumb.Text, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(_breadcrumb.FontFamily, _breadcrumb.FontStyle, _breadcrumb.FontWeight), _breadcrumb.FontSize, null).WidthIncludingTrailingWhitespace;

    /// <summary>Light says who: a session's harness hue, paper white for you, a quiet grey for neither.</summary>
    private static IBrush Tone(RelateWrite write) => write.Source switch
    {
        RelateWriteSource.Session => HarnessPresentation.Brush(write.Harness),
        RelateWriteSource.You => Night.Text,
        _ => Night.Secondary
    };

    /// <summary>Opening a live workspace records it in the home store; the line appears once that store says so.</summary>
    private async Task AnnounceHomeRegistrationAsync(LiveWorkspaceSession workspace)
    {
        if (workspace.HomeRoot is null) return;
        await workspace.HomeRegistration.ConfigureAwait(false); // Never faults.
        if (workspace.HomeRecordedWorkspace != true || Volatile.Read(ref _windowClosed)) return;
        var at = DateTimeOffset.UtcNow;
        Dispatcher.UIThread.Post(() =>
        {
            if (!_windowClosed) AnnounceWrite(new(RelateStore.PersonalStore, "this workspace recorded", at, Source: RelateWriteSource.You));
        });
    }

    private void StopWriteLine()
    {
        _writeLineTimer?.Stop();
        _writeListClose?.Stop();
    }
}
