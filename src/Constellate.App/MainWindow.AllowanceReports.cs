using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Shapes;
using Constellate.Budget;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private void RenderReportedResets(CodexUsageResult? report)
    {
        AllowanceText("RESETS YOU HOLD", title: true);
        if (report?.ResetCredits is not { AvailableCount: >= 0 } inventory)
        { AllowanceText("Resets: not reported. Refresh for a current source count."); return; }
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new TextBlock { Name = "ReportedResetCount", Text = inventory.AvailableCount.ToString(CultureInfo.InvariantCulture),
            FontSize = 15, Foreground = Night.Text, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(ResetHearts(inventory.AvailableCount, HarnessId.Codex, "ReportedReset", "EmptyResetStrike")); _allowanceFacts.Children.Add(row);
        AllowanceText("Count reported by Codex. Expiry and detail rows do not change this count.");
        if (!inventory.DetailsReported) AllowanceText("Reset details not reported.");
        else if (inventory.Credits is null) AllowanceText("Only the reset count was reported; detail rows unavailable.");
        else if (inventory.Credits.Count == 0) AllowanceText("No reset detail rows returned.");
        else
        {
            AllowanceText(inventory.Credits.Count + " detail rows reported; the list may be capped.");
            foreach (var credit in inventory.Credits)
            {
                AllowanceText(credit.Title ?? "Reported reset", title: true);
                AllowanceText("Status: " + credit.Status + " · granted " + UnixDate(credit.GrantedAt));
                AllowanceText(!credit.ExpiresAtReported ? "Expiry not reported." : credit.ExpiresAt is null ? "Non-expiring (reported)." : "Expires: " + UnixDate(credit.ExpiresAt.Value) + " (reported).");
                if (credit.Description is { } description) AllowanceText(description);
            }
        }
    }

    private static StackPanel ResetHearts(long count, HarnessId source, string prefix, string strikeName)
    {
        var hearts = new StackPanel { Name = prefix + "Hearts", Orientation = Orientation.Horizontal, Spacing = 4 };
        var filled = (int)Math.Min(4L, count); // Clamp the exact Int64 BEFORE conversion.
        var places = count == 0 ? 1 : 4;
        for (var index = 0; index < places; index++)
        {
            var heart = new Grid { Width = 16, Height = 15 };
            heart.Children.Add(new Avalonia.Controls.Shapes.Path { Name = prefix + "Heart" + index, Data = Geometry.Parse("M 8,14 C 6,12 1,8 1,5 C 1,1 6,0 8,4 C 10,0 15,1 15,5 C 15,8 10,12 8,14 Z"),
                Fill = index < filled ? AccountColor(source) : Brushes.Transparent, Stroke = index < filled ? AccountColor(source) : Night.Muted,
                StrokeThickness = 1.2, Stretch = Stretch.Uniform });
            if (count == 0) heart.Children.Add(new Line { Name = strikeName, StartPoint = new Point(1, 14), EndPoint = new Point(15, 1), Stroke = Night.Muted, StrokeThickness = 1.5 });
            hearts.Children.Add(heart);
        }
        return hearts;
    }

    private void RenderAllowanceExtras(AllowanceReport report, HarnessId source)
    {
        if (source == HarnessId.ClaudeCode && report.Claude?.ExtraUsage is { } extra)
        {
            AllowanceText("USAGE CREDITS · SEPARATE FROM QUOTA", title: true);
            AllowanceText("Enabled: " + YesNo(extra.IsEnabled) + " · used credits: " + Number(extra.UsedCredits) + " · monthly limit: " + Number(extra.MonthlyLimit));
            AllowanceText("Source utilization: " + Number(extra.Utilization) + " · unit: " + (extra.Currency ?? "not reported") + ". No spending action is enabled.");
        }
        if (source != HarnessId.Codex || report.Codex is not { } codex) return;
        AllowanceText("ACCOUNT PERMISSION · SEPARATE FROM QUOTA", title: true);
        AllowanceText("Ordinary usage allowed: " + YesNo(codex.OrdinaryUsageAllowed) + ". This does not confirm a session stopped or recovered.");
        IEnumerable<(string Key, CodexAllowanceBucket Bucket)> buckets = codex.Buckets is { Count: > 0 }
            ? codex.Buckets.Select(entry => (entry.Key, entry.Value)) : codex.Legacy is { } legacy ? [("Reported bucket", legacy)] : [];
        foreach (var (key, bucket) in buckets)
        {
            var metadata = new StackPanel { Spacing = 5 };
            AllowanceText("Primary duration: " + Minutes(bucket.Primary?.DurationMinutes) + " · secondary duration: " + Minutes(bucket.Secondary?.DurationMinutes), parent: metadata);
            if (bucket.Credits is { } credits)
                AllowanceText("Credits · balance: " + (credits.Balance ?? "not reported") + " · has credits: " + YesNo(credits.HasCredits) + " · unlimited credits: " + YesNo(credits.Unlimited), parent: metadata);
            else AllowanceText("Credits: not reported.", parent: metadata);
            AllowanceText("Spend control reached: " + YesNo(bucket.SpendControlReached), parent: metadata);
            if (bucket.IndividualLimit is { } limit)
                AllowanceText("Individual limit: " + limit.Limit + " · used: " + limit.Used + " · remaining: " + limit.RemainingPercent.ToString(CultureInfo.InvariantCulture) +
                    "% · source reset: " + UnixDate(limit.ResetsAt), parent: metadata);
            if (bucket.RateLimitReachedType is { } reached) AllowanceText("Reported limit state: " + reached, parent: metadata);
            _activeCreditKeys.Add(key);
            if (!_allowanceCreditExpanders.TryGetValue(key, out var section))
            {
                section = new Expander { Name = "AllowanceCreditDetails", HorizontalAlignment = HorizontalAlignment.Stretch };
                _allowanceCreditExpanders.Add(key, section); _allowanceCredits.Children.Add(section);
            }
            section.Header = new TextBlock { Text = (bucket.DisplayLabel ?? key) + " · credits and source limits", TextWrapping = TextWrapping.Wrap, MaxWidth = 240 };
            section.Content = metadata; section.IsVisible = true;
        }
    }

    private static string Minutes(long? minutes) => minutes is { } value ? value.ToString(CultureInfo.InvariantCulture) + " minutes (reported)" : "not reported";
    private static string UnixDate(long value)
    {
        if (value is < -62_135_596_800 or > 253_402_300_799) return "source timestamp " + value.ToString(CultureInfo.InvariantCulture);
        return Timestamp(DateTimeOffset.FromUnixTimeSeconds(value));
    }
}
