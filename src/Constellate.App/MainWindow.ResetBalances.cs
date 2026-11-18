using System.Globalization;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Constellate.Contracts;
using Constellate.Mind.Host;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private bool _showEnteredBalances;
    private int _enteredKind;
    private int _enteredExpiry;
    private string _enteredCount = "";
    private string _enteredDate = "";
    private string? _enteredDraftNotice;
    private int _enteredEditorGeneration;
    private static readonly string[] EnteredExpiryModes = ["not-reported", "at", "non-expiring"];

    private void RenderEnteredResetBalances()
    {
        var generation = ++_enteredEditorGeneration;
        var body = new StackPanel { Spacing = 8 };
        AllowanceText("Workspace entries · separate from vendor reports and coding-account match.", parent: body);
        var balances = EnteredResetBalances.At(_controller.Document, _controller.Scene.Seq);
        foreach (var kind in EnteredResetBalances.Kinds)
        {
            AllowanceText(EnteredResetBalances.Label(kind), title: true, parent: body);
            var suffix = kind switch { "five-hour" => "FiveHour", "weekly" => "Weekly", _ => "Fable" };
            if (balances.GetValueOrDefault(kind) is not { } balance)
            { AllowanceText("Not reported · no entry at this clock position.", parent: body); continue; }
            if (balance.Count is { } count)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                row.Children.Add(new TextBlock { Name = "EnteredResetCount" + suffix, Text = count.ToString(CultureInfo.InvariantCulture),
                    FontSize = 15, Foreground = Night.Text, VerticalAlignment = VerticalAlignment.Center });
                row.Children.Add(ResetHearts(count, HarnessId.ClaudeCode, "EnteredReset" + suffix, "EnteredResetStrike" + suffix));
                body.Children.Add(row);
            }
            else AllowanceText("Not reported · entry cleared.", parent: body);
            AllowanceText("Entered by you · " + balance.EnteredAt.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture), parent: body);
            AllowanceText(balance.Expiry switch
            {
                "at" => "Entered expiry: " + balance.ExpiresAt!.Value.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture) +
                    (balance.ExpiresAt <= DateTimeOffset.UtcNow ? " · past date; saved count is unchanged." : ". Saved count does not change automatically."),
                "non-expiring" => "Non-expiring · entered by you.",
                _ => "Expiry not reported."
            }, parent: body);
        }
        var ownedLive = _workspace is not null && _controller.IsConnected && _controller.FollowingLive && _controller.FeedAvailable && !_windowClosed;
        if (!ownedLive) AllowanceText("Recorded entries only · read-only at this clock position.", parent: body);
        else RenderResetBalanceEditor(body, generation);
        var section = new Expander { Name = "EnteredResetBalances", Header = new TextBlock { Text = "Claude resets · entered by you", TextWrapping = TextWrapping.Wrap },
            Content = body, IsExpanded = _showEnteredBalances, HorizontalAlignment = HorizontalAlignment.Stretch };
        section.Expanded += (_, _) => _showEnteredBalances = true;
        section.Collapsed += (_, _) => _showEnteredBalances = false;
        _details.Children.Add(section);
    }

    private void RenderResetBalanceEditor(StackPanel body, int generation)
    {
        var state = _workspace!.ResetBalanceMutation;
        var available = !_actionPending && !state.Pending;
        var enabled = available && state.Unconfirmed is null;
        AllowanceText("ENTER A BALANCE", title: true, parent: body);
        AllowanceText("Only Save or Clear records a change. This does not spend a reset.", parent: body);
        var kinds = new ComboBox { Name = "EnteredResetKind", ItemsSource = EnteredResetBalances.Kinds.Select(EnteredResetBalances.Label).ToArray(),
            SelectedIndex = _enteredKind, HorizontalAlignment = HorizontalAlignment.Stretch, IsEnabled = enabled };
        kinds.SelectionChanged += (_, _) => { if (generation == _enteredEditorGeneration && kinds.SelectedIndex >= 0) _enteredKind = kinds.SelectedIndex; };
        body.Children.Add(kinds);
        var count = new TextBox { Name = "EnteredResetCountInput", Text = _enteredCount, PlaceholderText = "Count · whole number, including 0", MaxLength = 24, IsEnabled = enabled };
        count.PropertyChanged += (_, change) => { if (change.Property == TextBox.TextProperty && generation == _enteredEditorGeneration) _enteredCount = count.Text ?? ""; }; body.Children.Add(count);
        var expiry = new ComboBox { Name = "EnteredResetExpiry", ItemsSource = new[] { "Expiry not reported", "Expires at a date", "Non-expiring" },
            SelectedIndex = _enteredExpiry, HorizontalAlignment = HorizontalAlignment.Stretch, IsEnabled = enabled };
        expiry.SelectionChanged += (_, _) =>
        {
            if (generation != _enteredEditorGeneration || expiry.SelectedIndex < 0) return;
            _enteredExpiry = expiry.SelectedIndex; Refresh(this, EventArgs.Empty);
        };
        body.Children.Add(expiry);
        var date = new TextBox { Name = "EnteredResetDateInput", Text = _enteredDate, PlaceholderText = "ISO date with offset · 2026-12-01T12:00:00+01:00",
            MaxLength = 64, IsEnabled = enabled && _enteredExpiry == 1 };
        date.PropertyChanged += (_, change) => { if (change.Property == TextBox.TextProperty && generation == _enteredEditorGeneration) _enteredDate = date.Text ?? ""; }; body.Children.Add(date);
        if (_enteredDraftNotice is not null) AllowanceText(_enteredDraftNotice, parent: body);
        if (state.Message is not null) AllowanceText(state.Message, parent: body);
        WorkflowButton("SaveEnteredResetBalance", "Save entered balance", () =>
        {
            if (generation != _enteredEditorGeneration) return;
            if (!TryEnteredBalanceInput(out var input)) { Refresh(this, EventArgs.Empty); return; }
            _enteredDraftNotice = null;
            BeginLiveAction("Saving entered balance…", async ct => { await _workspace.SaveResetBalanceAsync(input!, ct).ConfigureAwait(false); return null; });
        }, enabled, body);
        WorkflowButton("ClearEnteredResetBalance", "Clear this kind", () =>
        {
            if (generation != _enteredEditorGeneration) return;
            var input = new ClaudeResetBalanceInput(EnteredResetBalances.Kinds[_enteredKind], null, "not-reported", null);
            _enteredDraftNotice = null;
            BeginLiveAction("Clearing entered balance…", async ct => { await _workspace.SaveResetBalanceAsync(input, ct).ConfigureAwait(false); return null; });
        }, enabled, body);
        if (state.Unconfirmed is { } retained && !state.Pending)
        {
            AllowanceText("Unconfirmed original: " + EnteredResetBalances.Label(retained.Input.Kind) + " · " +
                (retained.Input.Count?.ToString(CultureInfo.InvariantCulture) ?? "clear") + " · entered " + retained.EnteredAt.ToString("O", CultureInfo.InvariantCulture) +
                ". Retry uses these original fields, independently of the draft above.", parent: body);
            WorkflowButton("RetryEnteredResetBalance", "Retry original entry acknowledgement", () =>
            {
                if (generation != _enteredEditorGeneration) return;
                BeginLiveAction("Retrying the original entry…", async ct => { await _workspace.RetryResetBalanceAsync(ct).ConfigureAwait(false); return null; });
            }, available, body);
        }
    }

    private bool TryEnteredBalanceInput(out ClaudeResetBalanceInput? input)
    {
        input = null;
        if (!long.TryParse(_enteredCount.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var count))
        { _enteredDraftNotice = "Enter a nonnegative whole count within Int64 range."; return false; }
        DateTimeOffset? at = null;
        if (_enteredExpiry == 1)
        {
            var text = _enteredDate.Trim();
            if ((!text.EndsWith('Z') && !(text.Length >= 6 && text[^6] is '+' or '-' && text[^3] == ':')) ||
                !JsonSerializer.SerializeToElement(text).TryGetDateTimeOffset(out var parsed))
            { _enteredDraftNotice = "Enter an ISO date and time with an explicit UTC offset."; return false; }
            at = parsed;
        }
        input = new(EnteredResetBalances.Kinds[_enteredKind], count, EnteredExpiryModes[_enteredExpiry], at);
        return true;
    }
}
