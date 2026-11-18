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
    private readonly TextBlock _unreportedHarness = Label("Harness · not reported   ·   usage not reported", 12);
    private readonly Button _allowanceChip = new() { Name = "AllowanceChip", IsVisible = false, Padding = new Thickness(8, 3), MinHeight = 30 };
    private readonly StackPanel _allowanceDetails = new() { Name = "AllowanceDetails", Spacing = 10 };
    private bool _showAllowance;
    private DispatcherTimer? _allowanceClock;
    private (AllowanceSnapshot? Snapshot, bool Current, bool Details, bool Busy, bool Feed,
        bool Future, bool Expired, DateTimeOffset? Reset)? _allowancePresentation;

    private void StartAllowanceClock()
    {
        if (_workspace is null || _windowClosed) return;
        _allowanceClock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        // Local acquisition-age presentation only. This never starts a read or touches the ledger.
        _allowanceClock.Tick += (_, _) => TickAllowanceClock(DateTimeOffset.UtcNow);
        _allowanceClock.Start();
    }

    internal void TickAllowanceClock(DateTimeOffset now)
    {
        RefreshAllowancePresentation(now);
    }

    private void RenderAllowance(DateTimeOffset now)
    {
        RefreshAllowancePresentation(now);
        if (_allowanceDetails.IsVisible) { _details.Children.Add(_allowanceDetails); Divider(); }
    }

    internal void RefreshAllowancePresentation(DateTimeOffset now)
    {
        if (_windowClosed) return;
        var reported = _controller.Scene.Sessions.Values.Select(session => session.Harness).Distinct().Order().ToArray();
        _unreportedHarness.Text = reported.Length == 0 ? "Harness · not reported   ·   usage not reported"
            : string.Join(" · ", reported.Select(harness => HarnessPresentation.Monogram(harness) + "  " + HarnessPresentation.Name(harness))) + "   ·   usage not reported";
        if (reported.Length == 0 && _workspace is { Harness: HarnessId.ClaudeCode }) _unreportedHarness.Text = "CC  Claude Code · ready to start   ·   usage not reported";
        var current = _workspace is { Harness: HarnessId.Copilot } && !_controller.IsReplay && !_windowClosed;
        var snapshot = current ? _workspace!.Allowance : null;
        var reading = snapshot?.Reading;
        var gauge = reading is null ? null : BudgetPolicy.Gauge(reading, now, AllowanceMaxAge);
        var presentation = (snapshot, current, _showAllowance, _actionPending, _controller.FeedAvailable,
            reading is not null && reading.ReadAt > now, reading is not null && now - reading.ReadAt > AllowanceMaxAge, gauge?.UsableResetAt);
        if (_allowancePresentation == presentation) return;
        _allowancePresentation = presentation;
        _unreportedHarness.IsVisible = !current; _allowanceChip.IsVisible = current;
        _allowanceDetails.IsVisible = current && _showAllowance;
        _allowanceDetails.Children.Clear();
        if (!current) { _allowanceChip.Content = null; return; }
        var used = snapshot!.Pending ? null : gauge?.UsedPercentage;
        var state = snapshot.Pending ? "reading…" : snapshot.Cancelled ? "read interrupted" : reading is null ? "not reported" :
            !reading.Available ? "unavailable" : now >= reading.ReadAt && now - reading.ReadAt > AllowanceMaxAge ? "read expired" :
            used is null ? "not reported" : "account " + Number(used.Value) + "% used · reset " + (gauge!.UsableResetAt is null ? "—" : "reported");
        var contents = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        contents.Children.Add(Label("CP · " + state, 12));
        var meter = new Grid { Name = "AllowanceMeter", Width = 64, Height = 5, VerticalAlignment = VerticalAlignment.Center };
        meter.Children.Add(new Rectangle { Stroke = Night.Muted, StrokeThickness = used is null ? 1 : 0,
            StrokeDashArray = used is null ? new Avalonia.Collections.AvaloniaList<double> { 2, 2 } : null,
            Fill = used is null ? Brushes.Transparent : Night.Line });
        if (used is not null) meter.Children.Add(new Rectangle { Name = "AccountTotalFill", Width = used.Value * .64, Height = 5,
            HorizontalAlignment = HorizontalAlignment.Left, Fill = gauge!.State == GaugeState.Low ? Night.Amber : Night.Secondary });
        if (used is not null) meter.Children.Add(new Line { StartPoint = new Point(51.2, -1), EndPoint = new Point(51.2, 6), Stroke = Night.Muted, StrokeThickness = 1 });
        contents.Children.Add(meter); _allowanceChip.Content = contents;
        ToolTip.SetTip(_allowanceChip, "GitHub Copilot · reported account total, without a session split. Select for source details and explicit refresh.");
        if (!_allowanceDetails.IsVisible) return;
        AllowanceText("GITHUB COPILOT · ACCOUNT ALLOWANCE", title: true);
        WorkflowButton("RefreshAllowanceButton", "Refresh account allowance", () => BeginLiveAction("Reading reported account allowance…", async ct =>
        {
            var original = _workspace!.RefreshAllowanceAsync(ct);
            RefreshAllowancePresentation(DateTimeOffset.UtcNow);
            await original.ConfigureAwait(false); return null;
        }), parent: _allowanceDetails);
        AllowanceText(snapshot.Pending ? "Reading allowance. Previous values are not current." : snapshot.Cancelled ? "Read interrupted; current allowance not reported." :
            reading is null ? "Allowance not read. Refresh to request a report." : !reading.Available ? "Allowance unavailable. No values substituted." :
            now < reading.ReadAt ? "Acquisition time is in the future; current allowance not reported." : now - reading.ReadAt > AllowanceMaxAge
                ? "Acquisition is older than five minutes; current allowance not reported." : gauge!.UsedPercentage is not null
                    ? "Reported account allowance." : gauge.Notice ?? "Allowance not reported.");
        AllowanceText("Separate default logged-in account report; match to coding account is unverified. Backend freshness is unverified.");
        AllowanceText("Account total is unsplit. Used before this session: not reported. Added by this session: not reported.");
        AllowanceText("Usable reset: " + (gauge?.UsableResetAt is { } reset ? Timestamp(reset) : "not reported") + ".");
        if (reading is not null && !snapshot.Pending)
        {
            AllowanceText("Source: " + reading.Source);
            AllowanceText("Acquired: " + Timestamp(reading.ReadAt) + " · local age limit: five minutes.");
            AllowanceText("Original fields verified: " + (reading.FieldPresenceVerified ? "yes" : "not confirmed") + ". Reset semantics: " + (reading.ResetSemanticsVerified ? "verified" : "not verified") + ".");
            if (reading.Windows.Count == 0) AllowanceText("Windows: not reported.");
            foreach (var window in reading.Windows)
            {
                AllowanceText(window.Key, title: true);
                AllowanceText("Reported remaining: " + Percentage(window.RemainingPercentage) + " · entitlementRequests: " + (window.EntitlementRequests?.ToString(CultureInfo.InvariantCulture) ?? "not reported") +
                    " · usedRequests: " + (window.UsedRequests?.ToString(CultureInfo.InvariantCulture) ?? "not reported"));
                AllowanceText("Unlimited: " + YesNo(window.Unlimited) + " · overage: " + Number(window.Overage) + ".");
                AllowanceText("Overage allowed: " + YesNo(window.OverageAllowed) + " · usage allowed when exhausted: " + YesNo(window.UsageAllowedWhenExhausted) + ".");
                AllowanceText("Source reset date: " + (window.ResetsAt is { } raw ? Timestamp(raw) : "not reported") + " · source metadata only.");
            }
        }
    }

    private void AllowanceText(string text, bool title = false) => _allowanceDetails.Children.Add(new TextBlock
    { Text = text, FontSize = title ? 11 : 12, FontWeight = title ? FontWeight.SemiBold : FontWeight.Normal,
        Foreground = title ? Night.Text : Night.Secondary, TextWrapping = TextWrapping.Wrap, LineHeight = 19 });
    private static string Number(double? value) => value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "not reported";
    private static string Percentage(double? value) => value is null ? "not reported" : Number(value) + "%";
    private static string YesNo(bool? value) => value switch { true => "yes", false => "no", null => "not reported" };
    private static string Timestamp(DateTimeOffset value) => value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
}
