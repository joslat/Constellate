using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Shapes;
using Avalonia.Threading;
using Constellate.Budget;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private static readonly TimeSpan AllowanceMaxAge = TimeSpan.FromMinutes(5);
    private static readonly HarnessId[] AllowanceSources = [HarnessId.Copilot, HarnessId.ClaudeCode, HarnessId.Codex];
    private const string BitdeerFiguresNotReported = "Bitdeer account usage and resets are not reported.";
    private const string AccountFiguresUnavailable = "Account usage figures unavailable.";
    private readonly TextBlock _unreportedHarness = Label("Harness · not reported   ·   usage not reported", 12);
    private readonly Button _allowanceChip = new() { Name = "AllowanceChip", IsVisible = false, Padding = new Thickness(8, 3), MinHeight = 30 };
    private readonly StackPanel _allowanceDetails = new() { Name = "AllowanceDetails", Spacing = 10 };
    private HarnessId _allowanceSource = HarnessId.Copilot;
    private ComboBox? _allowanceSourcePicker;
    private ComboBox? _allowanceSelector;
    private bool _updatingAllowanceSelector;
    private readonly StackPanel _allowanceFacts = new() { Spacing = 10 };
    private readonly StackPanel _allowanceCredits = new() { Spacing = 10 };
    private readonly Dictionary<string, Expander> _allowanceCreditExpanders = new(StringComparer.Ordinal);
    private readonly HashSet<string> _activeCreditKeys = new(StringComparer.Ordinal);
    private Expander? _allowanceSourceDetails;
    private TextBlock? _allowanceIdentity;
    private Button? _allowanceRefresh;
    private HarnessId? _allowanceRefreshSource;
    private readonly Border _allowanceRefreshHost = new();
    private bool _showAllowance;
    private DispatcherTimer? _allowanceClock;
    private (AllowanceSnapshot? Snapshot, HarnessId Source, bool Current, bool Details, bool Busy, bool Feed,
        bool Future, bool Expired, DateTimeOffset? Reset)? _allowancePresentation;

    private void StartAllowanceClock()
    {
        if (_live is null || _windowClosed) return;
        _allowanceClock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _allowanceClock.Tick += (_, _) => TickAllowanceClock(DateTimeOffset.UtcNow); _allowanceClock.Start();
    }
    internal void TickAllowanceClock(DateTimeOffset now)
    {
        RefreshAllowancePresentation(now);
        if (_controller.View == ReplayView.Presence) RefreshPresence(now);
        else if (_enteredSection is not null) RenderEnteredResetBalances();
        if (_handoverSheet.IsVisible) RenderHandover();
    }
    private void RenderAllowance(DateTimeOffset now)
    {
        RefreshAllowancePresentation(now);
        _allowanceHost.Child = _allowanceDetails.IsVisible ? _allowanceDetails : null;
        _allowanceHost.IsVisible = _allowanceHost.Child is not null;
        _allowanceSourcePicker = _allowanceHost.Child is null ? null : _allowanceSelector;
    }

    // The "usage not reported" caveat is kept at Full detail; Essential names the harnesses only.
    private string UnreportedHarnessText()
    {
        var reported = _controller.Scene.Sessions.Values.Select(session => session.Harness).Distinct().Order().ToArray();
        return (reported.Length == 0 ? "Harness · not reported"
            : string.Join(" · ", reported.Select(harness => HarnessPresentation.Monogram(harness) + "  " + HarnessPresentation.Name(harness)))) +
            (_fullDetails ? "   ·   usage not reported" : "");
    }

    internal void RefreshAllowancePresentation(DateTimeOffset now)
    {
        if (_windowClosed) return;
        _unreportedHarness.Text = UnreportedHarnessText();
        var current = _workspace is not null && !_controller.IsReplay;
        var snapshot = current ? _workspace!.AllowanceFor(_allowanceSource) : null;
        var reading = snapshot?.Reading;
        var observed = AllowanceDisplay.At(snapshot, now, AllowanceMaxAge);
        var gauge = observed.Gauge;
        var expired = observed.Expired;
        var future = observed.Future;
        var presentation = (snapshot, _allowanceSource, current, _showAllowance, _actionPending, _controller.FeedAvailable, future, expired, gauge?.UsableResetAt);
        if (_allowancePresentation == presentation) return;
        _allowancePresentation = presentation;
        _unreportedHarness.IsVisible = !current && !_harnessChoices.IsVisible; _allowanceChip.IsVisible = current;
        _allowanceDetails.IsVisible = current && _showAllowance;
        if (!_allowanceDetails.IsVisible) { _allowanceHost.Child = null; _allowanceHost.IsVisible = false; _allowanceSourcePicker = null; }
        if (snapshot is null) { _allowanceChip.Content = null; return; }
        var source = _allowanceSource;
        var bitdeer = source == HarnessId.ClaudeCode && _workspace!.UsesClaudeBitdeerRoute;
        var valid = observed.Valid;
        var used = valid ? gauge?.UsedPercentage : null;
        var state = bitdeer ? "Bitdeer figures not reported" :
            snapshot.Pending ? "reading…" : snapshot.Cancelled ? "read interrupted" : snapshot.Report?.ConfigurationNeeded is true ? "configuration needed" :
            reading is null ? "not reported" : !reading.Available ? "account figures unavailable" : expired ? "read expired" : used is null ? "not reported" :
            "account " + Number(used) + "% used · reset " + (gauge!.UsableResetAt is null ? "—" : "reported");
        var contents = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        contents.Children.Add(Label(HarnessPresentation.Monogram(source) + " · " + state, 12));
        contents.Children.Add(AllowanceMeter(used, gauge?.State, "AllowanceMeter", "AccountTotalFill", 64, source));
        _allowanceChip.Content = contents;
        ToolTip.SetTip(_allowanceChip, bitdeer ? BitdeerFiguresNotReported : HarnessPresentation.Name(source) + " account report; select for windows and explicit refresh.");
        if (!_allowanceDetails.IsVisible) return;
        EnsureAllowanceControls();
        EnsureAllowanceRefresh(source);
        _allowanceFacts.Children.Clear();
        _activeCreditKeys.Clear();
        foreach (var expander in _allowanceCreditExpanders.Values) expander.IsVisible = false;
        _allowanceSourceDetails!.IsVisible = false;
        _updatingAllowanceSelector = true;
        try { if (_allowanceSelector!.SelectedIndex != Array.IndexOf(AllowanceSources, source)) _allowanceSelector.SelectedIndex = Array.IndexOf(AllowanceSources, source); }
        finally { _updatingAllowanceSelector = false; }
        _allowanceSelector!.IsEnabled = !_actionPending && _controller.FeedAvailable;
        _allowanceSourcePicker = _allowanceHost.Child is null ? null : _allowanceSelector;
        _allowanceIdentity!.Text = bitdeer ? "Configured Bitdeer route" : source == _workspace!.Harness ? "Account report · coding account match unverified." : "Account report only · no coding attachment added.";
        _allowanceRefreshHost.IsVisible = !bitdeer;
        _allowanceRefresh!.IsEnabled = !bitdeer && !snapshot.Pending && !_actionPending && _controller.FeedAvailable;
        AllowanceText(bitdeer ? BitdeerFiguresNotReported :
            snapshot.Pending ? "Reading allowance. Previous values are not current." : snapshot.Cancelled ? "Read interrupted; current allowance not reported." :
            snapshot.Report?.ConfigurationNeeded is true ? "Configure this account reader's native executable before refreshing. No login was started." :
            reading is null ? "Allowance not read. Refresh to request a report." : !reading.Available ? AccountFiguresUnavailable :
            future ? "Acquisition time is in the future; current allowance not reported." : expired ? "Acquisition is older than five minutes; current allowance not reported." :
            used is not null ? "Reported account allowance." : gauge?.Notice ?? "Allowance not reported.");
        if (!bitdeer) AllowanceText("Separate default logged-in account report; match to coding account is unverified. Backend freshness is unverified.");
        AllowanceText("Account total is unsplit. Used before this session: not reported. Added by this session: not reported.");
        AllowanceText("Usable reset: " + (gauge?.UsableResetAt is { } reset && valid ? Timestamp(reset) : "not reported") + ".");
        if (valid)
        {
            if (reading!.Windows.Count == 0) AllowanceText("Windows: not reported.");
            foreach (var window in reading.Windows) RenderAllowanceWindow(window, source);
        }
        if (source == HarnessId.Codex) RenderReportedResets(valid ? snapshot.Report?.Codex : null);
        else if (source == HarnessId.ClaudeCode) AllowanceText(bitdeer ? "Workspace-entered Claude reset balances are separate from Bitdeer allowance." : "Claude Code does not supply this balance. Workspace entries are shown below.");
        if (valid) RenderAllowanceExtras(snapshot.Report!, source);
        if (valid && source == HarnessId.Codex)
            foreach (var key in _allowanceCreditExpanders.Keys.Where(key => !_activeCreditKeys.Contains(key)).ToArray())
            { _allowanceCredits.Children.Remove(_allowanceCreditExpanders[key]); _allowanceCreditExpanders.Remove(key); }
        if (!bitdeer && reading is not null && !snapshot.Pending)
        {
            var details = new StackPanel { Spacing = 6 };
            AllowanceText("Source: " + reading.Source, parent: details); AllowanceText("Acquired: " + Timestamp(reading.ReadAt) + " · local age limit: five minutes.", parent: details);
            AllowanceText("Original fields verified: " + (reading.FieldPresenceVerified ? "yes" : "not confirmed") + ". Reset semantics: " + (reading.ResetSemanticsVerified ? "verified" : "not verified") + ".", parent: details);
            if (valid) foreach (var window in reading.Windows)
            {
                AllowanceText("Reported remaining: " + Percentage(window.RemainingPercentage) + " · entitlementRequests: " + (window.EntitlementRequests?.ToString(CultureInfo.InvariantCulture) ?? "not reported") +
                    " · usedRequests: " + (window.UsedRequests?.ToString(CultureInfo.InvariantCulture) ?? "not reported"), parent: details);
                AllowanceText("Unlimited: " + YesNo(window.Unlimited) + " · overage: " + Number(window.Overage) + ".", parent: details);
                AllowanceText("Overage allowed: " + YesNo(window.OverageAllowed) + " · usage allowed when exhausted: " + YesNo(window.UsageAllowedWhenExhausted) + ".", parent: details);
                AllowanceText("Source reset date: " + (window.ResetsAt is { } raw ? Timestamp(raw) : "not reported") + " · source metadata only.", parent: details);
            }
            _allowanceSourceDetails!.Content = details;
            _allowanceSourceDetails.IsVisible = true;
        }
    }

    private void EnsureAllowanceControls()
    {
        if (_allowanceSelector is not null) return;
        _allowanceDetails.Children.Add(Label("ACCOUNT ALLOWANCE", 11));
        var picker = _allowanceSelector = new ComboBox { Name = "AllowanceSourceSelector", ItemsSource = AllowanceSources.Select(HarnessPresentation.Name).ToArray(),
            SelectedIndex = Array.IndexOf(AllowanceSources, _allowanceSource), HorizontalAlignment = HorizontalAlignment.Stretch };
        picker.SelectionChanged += (_, _) =>
        {
            if (_updatingAllowanceSelector || !ReferenceEquals(_allowanceSourcePicker, picker) || _windowClosed || _actionPending ||
                _controller.IsReplay || !_controller.FeedAvailable || picker.SelectedIndex < 0) return;
            _allowanceSource = AllowanceSources[picker.SelectedIndex];
            _presenceHarness = _allowanceSource; Refresh(this, EventArgs.Empty);
        };
        _allowanceDetails.Children.Add(picker);
        _allowanceIdentity = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Night.Secondary, FontSize = 12 };
        _allowanceDetails.Children.Add(_allowanceIdentity);
        _allowanceDetails.Children.Add(_allowanceRefreshHost);
        _allowanceDetails.Children.Add(_allowanceFacts); _allowanceDetails.Children.Add(_allowanceCredits);
        _allowanceSourceDetails = new Expander { Name = "AllowanceSourceDetails", Header = "Source details", HorizontalAlignment = HorizontalAlignment.Stretch, IsVisible = false };
        _allowanceDetails.Children.Add(_allowanceSourceDetails);
    }

    private void EnsureAllowanceRefresh(HarnessId source)
    {
        if (_allowanceRefresh is not null && _allowanceRefreshSource == source) return;
        Button? button = null;
        button = ActionButton("Refresh account allowance", () =>
        {
            if (!ReferenceEquals(_allowanceRefresh, button) || _allowanceSource != source || _windowClosed || _actionPending ||
                _workspace is null || _controller.IsReplay || !_controller.FeedAvailable || _allowanceSourcePicker is null ||
                !_allowanceRefreshHost.IsVisible || _workspace.AllowanceFor(source).Pending) return;
            BeginLiveAction("Reading reported account allowance…", async ct =>
            {
                var original = _workspace.RefreshAllowanceAsync(source, ct);
                RefreshAllowancePresentation(DateTimeOffset.UtcNow);
                await original.ConfigureAwait(false); return null;
            }, allowPresence: true);
        });
        button.Name = "RefreshAllowanceButton"; button.HorizontalAlignment = HorizontalAlignment.Stretch;
        _allowanceRefreshSource = source; _allowanceRefresh = button; _allowanceRefreshHost.Child = button;
    }

    private void RenderAllowanceWindow(BudgetWindow window, HarnessId source)
    {
        var card = new StackPanel { Spacing = 6, Margin = new Thickness(0, 6) };
        var title = window.DisplayLabel ?? window.Key;
        if (source == HarnessId.Codex) title = (window.DisplayLabel is { } label ? label + " · " : "") +
            (window.Key.EndsWith("/secondary", StringComparison.Ordinal) ? "Secondary window" : "Primary window");
        else if (source == HarnessId.ClaudeCode) title = window.DisplayLabel is { } model ? "7 days · " + model : window.Key switch
        { "five_hour" => "5 hours", "seven_day" => "7 days", "seven_day_oauth_apps" => "7 days · apps", "seven_day_opus" => "7 days · Opus", "seven_day_sonnet" => "7 days · Sonnet", _ => title };
        AllowanceText(title, title: true, parent: card);
        var used = BudgetPolicy.Valid(window) && window.Unlimited is not true && window.RemainingPercentage is { } remaining ? 100 - remaining : (double?)null;
        card.Children.Add(AllowanceMeter(used, used >= 80 ? GaugeState.Low : GaugeState.Plenty, "AllowanceWindowMeter", "AllowanceWindowFill", 272, source));
        AllowanceText(used is null ? "Percentage not reported." : Number(used) + "% used · " + Percentage(window.RemainingPercentage) + " left", parent: card);
        AllowanceText("Reported reset: " + (window.ResetsAt is { } reset ? Timestamp(reset) : "not reported"), parent: card);
        _allowanceFacts.Children.Add(new Border { BorderBrush = Night.Line, BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 0, 0, 8), Child = card });
    }

    private static Grid AllowanceMeter(double? used, GaugeState? state, string name, string fillName, double width, HarnessId source)
    {
        var meter = new Grid { Name = name, Width = width, Height = 5, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        meter.Children.Add(new Rectangle { Stroke = Night.Muted, StrokeThickness = used is null ? 1 : 0,
            StrokeDashArray = used is null ? new Avalonia.Collections.AvaloniaList<double> { 2, 2 } : null, Fill = used is null ? Brushes.Transparent : Night.Line });
        if (used is not null) meter.Children.Add(new Rectangle { Name = fillName, Width = used.Value * width / 100, Height = 5,
            HorizontalAlignment = HorizontalAlignment.Left, Fill = state == GaugeState.Low ? Night.Amber : AccountColor(source) });
        if (used is not null) meter.Children.Add(new Line { StartPoint = new Point(width * .8, -1), EndPoint = new Point(width * .8, 6), Stroke = Night.Muted, StrokeThickness = 1 });
        return meter;
    }

    private static IBrush AccountColor(HarnessId source) => HarnessPresentation.Brush(source);
    private void AllowanceText(string text, bool title = false, StackPanel? parent = null) => (parent ?? _allowanceFacts).Children.Add(new TextBlock
    { Text = text, FontSize = title ? 11 : 12, FontWeight = title ? FontWeight.SemiBold : FontWeight.Normal,
        Foreground = title ? Night.Text : Night.Secondary, TextWrapping = TextWrapping.Wrap, LineHeight = 19 });
    private static string Number(double? value) => value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "not reported";
    private static string Percentage(double? value) => value is null ? "not reported" : Number(value) + "%";
    private static string YesNo(bool? value) => value switch { true => "yes", false => "no", null => "not reported" };
    private static string Timestamp(DateTimeOffset value) => value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
}
