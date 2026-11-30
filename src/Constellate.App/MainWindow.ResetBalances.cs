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

    private Expander? _enteredSection;
    private readonly StackPanel _enteredReports = new() { Spacing = 8 };
    private readonly Border _enteredEditorHost = new();
    private TextBox? _enteredCountBox;
    private TextBox? _enteredDateBox;
    private ComboBox? _enteredKinds;
    private ComboBox? _enteredExpiryBox;
    private StackPanel? _enteredNotices;
    private StackPanel? _enteredActions;
    private Button? _enteredSave;
    private Button? _enteredClear;
    private Button? _enteredRetry;

    private bool EnteredBalancesVisible => !_windowClosed && _controller.View != ReplayView.Presence && (_fullDetails || _showAllowance);

    private void RenderEnteredResetBalances()
    {
        if (_enteredSection is null)
        {
            var content = new StackPanel { Spacing = 8 };
            content.Children.Add(_enteredReports); content.Children.Add(_enteredEditorHost);
            _enteredSection = new Expander { Name = "EnteredResetBalances", Header = new TextBlock { Text = "Claude resets · entered by you", TextWrapping = TextWrapping.Wrap },
                Content = content, IsExpanded = _showEnteredBalances, HorizontalAlignment = HorizontalAlignment.Stretch };
            _enteredSection.Expanded += (_, _) => _showEnteredBalances = true;
            _enteredSection.Collapsed += (_, _) => _showEnteredBalances = false;
        }
        _enteredBalancesHost.Child = _enteredSection;
        _enteredBalancesHost.IsVisible = EnteredBalancesVisible;
        _enteredReports.Children.Clear();
        var body = _enteredReports;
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
        if (!ownedLive)
        {
            SuspendEnteredResetEditor();
            AllowanceText("Recorded entries only · read-only at this clock position.", parent: body);
            return;
        }
        if (_enteredEditorHost.Child is null) CreateResetBalanceEditor();
        UpdateResetBalanceEditor();
    }

    private void SuspendEnteredResetEditor()
    {
        if (_enteredEditorHost.Child is null) return;
        ++_enteredEditorGeneration;
        _enteredEditorHost.Child = null;
    }

    private bool CanEditResetBalance(int generation) => generation == _enteredEditorGeneration && _enteredEditorHost.Child is not null &&
        !_windowClosed && _workspace is not null && _controller.IsConnected && _controller.FollowingLive && _controller.FeedAvailable &&
        _controller.View != ReplayView.Presence;

    private void CreateResetBalanceEditor()
    {
        var generation = ++_enteredEditorGeneration;
        var body = new StackPanel { Spacing = 8 };
        AllowanceText("ENTER A BALANCE", title: true, parent: body);
        AllowanceText("Only Save or Clear records a change. This does not spend a reset.", parent: body);
        var kinds = _enteredKinds = new ComboBox { Name = "EnteredResetKind", ItemsSource = EnteredResetBalances.Kinds.Select(EnteredResetBalances.Label).ToArray(),
            SelectedIndex = _enteredKind, HorizontalAlignment = HorizontalAlignment.Stretch };
        kinds.SelectionChanged += (_, _) => { if (CanEditResetBalance(generation) && kinds.SelectedIndex >= 0) _enteredKind = kinds.SelectedIndex; }; body.Children.Add(kinds);
        var count = _enteredCountBox = new TextBox { Name = "EnteredResetCountInput", Text = _enteredCount, PlaceholderText = "Count · whole number, including 0", MaxLength = 24 };
        count.PropertyChanged += (_, change) => { if (change.Property == TextBox.TextProperty && CanEditResetBalance(generation)) _enteredCount = count.Text ?? ""; }; body.Children.Add(count);
        var expiry = _enteredExpiryBox = new ComboBox { Name = "EnteredResetExpiry", ItemsSource = new[] { "Expiry not reported", "Expires at a date", "Non-expiring" },
            SelectedIndex = _enteredExpiry, HorizontalAlignment = HorizontalAlignment.Stretch };
        expiry.SelectionChanged += (_, _) =>
        {
            if (!CanEditResetBalance(generation) || expiry.SelectedIndex < 0) return;
            _enteredExpiry = expiry.SelectedIndex; UpdateResetBalanceEditor();
        }; body.Children.Add(expiry);
        var date = _enteredDateBox = new TextBox { Name = "EnteredResetDateInput", Text = _enteredDate, PlaceholderText = "ISO date with offset · 2026-12-01T12:00:00+01:00", MaxLength = 64 };
        date.PropertyChanged += (_, change) => { if (change.Property == TextBox.TextProperty && CanEditResetBalance(generation)) _enteredDate = date.Text ?? ""; }; body.Children.Add(date);
        _enteredNotices = new StackPanel { Spacing = 8 }; body.Children.Add(_enteredNotices);
        _enteredActions = new StackPanel { Spacing = 8 }; body.Children.Add(_enteredActions);
        bool CanMutate() => CanEditResetBalance(generation) && !_actionPending && !_workspace!.ResetBalanceMutation.Pending;
        _enteredSave = ActionButton("Save entered balance", () =>
        {
            if (!CanMutate() || _workspace!.ResetBalanceMutation.Unconfirmed is not null) return;
            if (!TryEnteredBalanceInput(out var input)) { UpdateResetBalanceEditor(); return; }
            _enteredDraftNotice = null;
            BeginLiveAction("Saving entered balance…", async ct => { await _workspace.SaveResetBalanceAsync(input!, ct).ConfigureAwait(false); return null; });
        });
        _enteredSave.Name = "SaveEnteredResetBalance"; _enteredActions.Children.Add(_enteredSave);
        _enteredClear = ActionButton("Clear this kind", () =>
        {
            if (!CanMutate() || _workspace!.ResetBalanceMutation.Unconfirmed is not null) return;
            var input = new ClaudeResetBalanceInput(EnteredResetBalances.Kinds[_enteredKind], null, "not-reported", null);
            _enteredDraftNotice = null;
            BeginLiveAction("Clearing entered balance…", async ct => { await _workspace.SaveResetBalanceAsync(input, ct).ConfigureAwait(false); return null; });
        });
        _enteredClear.Name = "ClearEnteredResetBalance"; _enteredActions.Children.Add(_enteredClear);
        _enteredRetry = ActionButton("Retry original entry acknowledgement", () =>
        {
            if (!CanMutate() || _workspace!.ResetBalanceMutation.Unconfirmed is null) return;
            BeginLiveAction("Retrying the original entry…", async ct => { await _workspace.RetryResetBalanceAsync(ct).ConfigureAwait(false); return null; });
        });
        _enteredRetry.Name = "RetryEnteredResetBalance";
        foreach (var button in new[] { _enteredSave, _enteredClear, _enteredRetry }) button.HorizontalAlignment = HorizontalAlignment.Stretch;
        _enteredEditorHost.Child = body;
    }

    private void UpdateResetBalanceEditor()
    {
        if (_enteredEditorHost.Child is null) return;
        var state = _workspace!.ResetBalanceMutation;
        var available = CanEditResetBalance(_enteredEditorGeneration) && !_actionPending && !state.Pending;
        var enabled = available && state.Unconfirmed is null;
        _enteredKinds!.IsEnabled = _enteredCountBox!.IsEnabled = _enteredExpiryBox!.IsEnabled = enabled;
        _enteredDateBox!.IsEnabled = enabled && _enteredExpiry == 1;
        _enteredSave!.IsEnabled = _enteredClear!.IsEnabled = enabled;
        _enteredNotices!.Children.Clear();
        if (_enteredDraftNotice is not null) AllowanceText(_enteredDraftNotice, parent: _enteredNotices);
        if (state.Message is not null) AllowanceText(state.Message, parent: _enteredNotices);
        var retry = state.Unconfirmed is not null && !state.Pending;
        if (retry && !_enteredActions!.Children.Contains(_enteredRetry!)) _enteredActions.Children.Add(_enteredRetry!);
        if (!retry) _enteredActions!.Children.Remove(_enteredRetry!);
        _enteredRetry!.IsEnabled = available;
        if (state.Unconfirmed is { } retained && !state.Pending)
            AllowanceText("Unconfirmed original: " + EnteredResetBalances.Label(retained.Input.Kind) + " · " +
                (retained.Input.Count?.ToString(CultureInfo.InvariantCulture) ?? "clear") + " · entered " + retained.EnteredAt.ToString("O", CultureInfo.InvariantCulture) +
                ". Retry uses these original fields, independently of the draft above.", parent: _enteredNotices);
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
