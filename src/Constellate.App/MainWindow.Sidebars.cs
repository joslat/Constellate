using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private const double CompactRailWidth = 52;
    // The owner, 7 December: the right panel, where the chat is read, a little wider by default. 440 takes 80 px from the
    // views, which a small window cannot spare (the build graph at 1440 by 900 lost legible labels), so a window at least
    // 1800 wide opens it at 440 and a smaller one at 360, as before. A width you drag, or one saved, wins; the panel never
    // takes more than the stage can spare (MaxInspectorWidth).
    private const double InitialInspectorWidth = 360;
    private const double WideInspectorWidth = 440;
    private const double WideWindowWidth = 1800;
    private const double MinInspectorWidth = 304;
    private const double MinStageWidth = 576;
    private static readonly Geometry ChevronLeft = Geometry.Parse("M 11 1 L 8 1 L 2 7 L 8 13 L 11 13 L 5 7 Z");
    private static readonly Geometry ChevronRight = Geometry.Parse("M 2 1 L 5 1 L 11 7 L 5 13 L 2 13 L 8 7 Z");
    private readonly Border _navigationRail = new() { Name = "NavigationRail", ClipToBounds = true };
    private readonly Border _inspectorRail = new() { Name = "InspectorRail", ClipToBounds = true };
    private readonly Button _navigationToggle = new() { Name = "ToggleNavigationRail" };
    private readonly Button _inspectorToggle = new() { Name = "ToggleInspectorRail" };
    private readonly Border _inspectorResizeGrip = new() { Name = "ResizeInspectorRail", Focusable = true };
    private readonly List<TextBlock> _navigationLabels = [];
    private double _navigationWidth;
    private double? _chosenInspectorWidth;
    private bool _navigationCollapsed;
    private bool? _inspectorPreference;
    private bool _contextWantsInspector;
    private bool InspectorExpanded => _inspectorPreference ?? _contextWantsInspector;

    private void BuildNavigationRail(Grid body)
    {
        var rail = new StackPanel { Spacing = 12, Margin = new Thickness(4,4) };
        ConfigureRailToggle(_navigationToggle);
        _navigationToggle.HorizontalAlignment = HorizontalAlignment.Right;
        _navigationToggle.Click += (_, _) =>
        {
            _navigationCollapsed = !_navigationCollapsed;
            RefreshNavigationRail(true);
            ApplyInspectorWidth(true);
        };
        rail.Children.Add(_navigationToggle);

        // The number keys are the window's own shortcuts for the views (MainWindow's key handler): 1 to 4 with the command key.
        foreach (var (view, icon, label, purpose, key) in new[]
        {
            (ReplayView.Presence, "▦", "Presence", "See harness availability and reported allowances.", "1"),
            (ReplayView.Workspace, "⬡", "Workspace", "See the current task, sessions and recorded evidence.", "2"),
            (ReplayView.Timeline, "☰", "Timeline", "Review work and evidence in time order.", "3"),
            (ReplayView.Memory, "◇", "Memory", "Explore recorded rules by workspace, task and session.", "4")
        })
        {
            var text = NavigationLabel(label);
            var mark = Label(icon, 22);
            mark.Width = 24;
            mark.TextAlignment = TextAlignment.Center;
            var button = new Button
            {
                Name = view + "ViewButton", Height = 44, Padding = new Thickness(6,4),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
                Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { mark, text } }
            };
            button.Classes.Add("quiet");
            SetRailHelp(button, label, purpose, label + " (" + WindowPlatform.Current.KeyLabel(key) + ")");
            button.Click += (_, _) => _controller.SetView(view);
            _views[view] = button;
            rail.Children.Add(button);
        }
        rail.Children.Add(SettingsRailButton());
        _navigationWidth = Math.Ceiling(_navigationWidth) + NavigationRailFrame;
        _navigationRail.Background = Night.Panel;
        _navigationRail.BorderBrush = Night.Line;
        _navigationRail.BorderThickness = new Thickness(0,0,1,0);
        _navigationRail.Child = rail;
        body.Children.Add(_navigationRail);
        RefreshNavigationRail(false);
    }

    /// <summary>What the expanded navigation rail adds to its widest label: the icon lane, gap, button padding, frame and room for the focus outline.</summary>
    internal const double NavigationRailFrame = 57;

    /// <summary>
    /// A navigation label, measured in the font it is drawn in. It is measured before it joins the window, where it would take the
    /// system's default font instead of the window's Inter (8 December): Segoe UI made the rail 115 wide on Windows, narrower than
    /// its "Workspace" as drawn, and DejaVu Sans made it 123 on Linux, so the Timeline beside it had another width on each system.
    /// </summary>
    private TextBlock NavigationLabel(string label)
    {
        var text = Label(label, 12);
        text.FontFamily = Night.Inter;
        text.Measure(Size.Infinity);
        _navigationWidth = Math.Max(_navigationWidth, text.DesiredSize.Width);
        _navigationLabels.Add(text);
        return text;
    }

    private void BuildInspectorRail(Grid body, Grid content)
    {
        ConfigureRailToggle(_inspectorToggle);
        _inspectorToggle.HorizontalAlignment = HorizontalAlignment.Right;
        _inspectorToggle.VerticalAlignment = VerticalAlignment.Top;
        _inspectorToggle.Margin = new Thickness(0,4,5,0);
        _inspectorToggle.ZIndex = 2;
        _inspectorToggle.Click += (_, _) =>
        {
            _inspectorPreference = !InspectorExpanded;
            RefreshInspectorRail(_contextWantsInspector, true, animateWidth: true);
        };
        _inspectorPanel = Surface(content, Night.Panel, new Thickness(1,0,0,0));
        _inspectorPanel.Name = "InspectorPanel";
        _inspectorRail.Child = new Panel { Children = { _inspectorToggle, _inspectorPanel } };
        _inspectorRail.Background = Night.Panel;
        Grid.SetColumn(_inspectorRail, 3);
        body.Children.Add(_inspectorRail);

        _inspectorResizeGrip.Cursor = new Cursor(StandardCursorType.SizeWestEast);
        _inspectorResizeGrip.Background = Night.Panel;
        var gripMark = new Border { Width = 2, Height = 32, Background = Night.Strong };
        _inspectorResizeGrip.Child = gripMark;
        _inspectorResizeGrip.GotFocus += (_, _) => gripMark.Background = Night.Text;
        _inspectorResizeGrip.LostFocus += (_, _) => gripMark.Background = Night.Strong;
        SetRailHelp(_inspectorResizeGrip, "Resize contextual panel", "Drag left to widen or right to narrow. With keyboard focus, use Left and Right.");
        Grid.SetColumn(_inspectorResizeGrip, 2);
        body.Children.Add(_inspectorResizeGrip);

        double start = 0, startWidth = 0;
        _inspectorResizeGrip.PointerPressed += (_, e) =>
        {
            if (!InspectorExpanded || !e.GetCurrentPoint(body).Properties.IsLeftButtonPressed) return;
            start = e.GetPosition(body).X;
            startWidth = _inspectorRail.Width;
            e.Pointer.Capture(_inspectorResizeGrip);
            e.Handled = true;
        };
        _inspectorResizeGrip.PointerMoved += (_, e) =>
        {
            if (e.Pointer.Captured != _inspectorResizeGrip) return;
            ResizeInspector(startWidth + start - e.GetPosition(body).X);
            e.Handled = true;
        };
        _inspectorResizeGrip.PointerReleased += (_, e) =>
        {
            if (e.Pointer.Captured != _inspectorResizeGrip) return;
            e.Pointer.Capture(null);
            e.Handled = true;
        };
        _inspectorResizeGrip.KeyDown += (_, e) =>
        {
            if (e.Key is not (Key.Left or Key.Right)) return;
            ResizeInspector(_inspectorRail.Width + (e.Key == Key.Left ? 24 : -24));
            e.Handled = true;
        };
        SizeChanged += (_, _) => ApplyInspectorWidth(false);
    }

    private void RefreshNavigationRail(bool animate)
    {
        foreach (var label in _navigationLabels) label.IsVisible = !_navigationCollapsed;
        foreach (var button in _views.Values.Append(_settingsButton))
            button.HorizontalContentAlignment = _navigationCollapsed ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        ((PathIcon)_navigationToggle.Content!).Data = _navigationCollapsed ? ChevronRight : ChevronLeft;
        SetRailHelp(_navigationToggle, _navigationCollapsed ? "Expand navigation" : "Collapse navigation",
            "Show the view names or switch to icons only.");
        ApplyRailWidth(_navigationRail, _navigationCollapsed ? CompactRailWidth : _navigationWidth, animate);
    }

    private void RefreshInspectorRail(bool contextWantsInspector, bool animate, bool animateWidth = false)
    {
        _contextWantsInspector = contextWantsInspector;
        if (_inspectorPanel is null) return;
        var open = InspectorExpanded;
        ((PathIcon)_inspectorToggle.Content!).Data = open ? ChevronRight : ChevronLeft;
        SetRailHelp(_inspectorToggle, open ? "Collapse contextual panel" : "Expand contextual panel",
            "Show Inspector, Conversation and Memory for the current selection.");
        if (!open && _inspectorResizeGrip.IsFocused) _inspectorToggle.Focus(NavigationMethod.Tab);
        _inspectorResizeGrip.IsVisible = open;
        SetSurfaceVisible(_inspectorPanel, open, animate);
        // Give newly selected views their settled width before drawing their hit targets.
        ApplyInspectorWidth(animate && animateWidth, settle: !animate);
    }

    private void RevealInspector()
    {
        _storyInspecting = true;
        if (_inspectorPreference == false) _inspectorPreference = true;
    }

    private void ResizeInspector(double width)
    {
        _chosenInspectorWidth = Math.Clamp(width, MinInspectorWidth, MaxInspectorWidth());
        ApplyInspectorWidth(false, settle: true);
    }

    /// <summary>The width you chose (dragged or saved), or the default for this window's width.</summary>
    private double PreferredInspectorWidth => _chosenInspectorWidth ??
        ((ClientSize.Width > 0 ? ClientSize.Width : Width) >= WideWindowWidth ? WideInspectorWidth : InitialInspectorWidth);

    private double MaxInspectorWidth() => Math.Max(MinInspectorWidth,
        (ClientSize.Width > 0 ? ClientSize.Width : Width) - (_navigationCollapsed ? CompactRailWidth : _navigationWidth) - MinStageWidth - 8);

    private void ApplyInspectorWidth(bool animate, bool settle = false)
    {
        var width = InspectorExpanded ? Math.Clamp(PreferredInspectorWidth, MinInspectorWidth, MaxInspectorWidth()) : CompactRailWidth;
        if (settle || _inspectorRail.GetBaseValue(WidthProperty).GetValueOrDefault() != width)
            ApplyRailWidth(_inspectorRail, width, animate);
    }

    private void SettleRailWidths()
    {
        RefreshNavigationRail(false);
        ApplyInspectorWidth(false, settle: true);
    }

    private void ApplyRailWidth(Border rail, double width, bool animate)
    {
        if (!animate || !_windowOpened || _canvas.ReducedMotion) rail.Transitions = null;
        if (rail.GetBaseValue(WidthProperty).GetValueOrDefault() == width) return;
        if (animate && _windowOpened && !_canvas.ReducedMotion)
            rail.Transitions ??= [new DoubleTransition { Property = WidthProperty, Duration = SurfaceTransition.Duration, Easing = new CubicEaseInOut() }];
        rail.Width = width;
    }

    private static void ConfigureRailToggle(Button button)
    {
        button.Classes.Add("quiet");
        button.Width = 38;
        button.Height = 32;
        button.Padding = new Thickness(4);
        button.Content = new PathIcon { Height = 12, Width = 12 };
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
    }

    /// <param name="title">The tooltip's first line when it is not the name alone: the name with its shortcut.</param>
    private static void SetRailHelp(Control control, string name, string purpose, string? title = null)
    {
        AutomationProperties.SetName(control, name);
        AutomationProperties.SetHelpText(control, purpose);
        ToolTip.SetTip(control, (title ?? name) + "\n" + purpose);
    }
}
