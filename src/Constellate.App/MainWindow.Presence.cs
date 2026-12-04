using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Constellate.Budget;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly StackPanel _presenceContent = new() { Spacing = 16, Margin = new Thickness(24, 8, 24, 16) };
    private readonly ScrollViewer _presence = new() { Name = "PresenceView", IsVisible = false,
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    private HarnessId? _presenceHarness;
    internal Action? WorkspaceChooser { get; set; }
    private (PresenceProjection Projection, HarnessId? Selection, HarnessId? Filter)? _presencePresentation;
    private PresenceProjection PresenceAt(DateTimeOffset now)
    {
        var ownedCurrent = !_windowClosed && _workspace is not null && !_controller.IsReplay;
        return PresenceProjection.Create(_controller.Document, _controller.Scene,
            ownedCurrent ? PresenceProjection.SupportedReaders.ToDictionary(source => source, source => _workspace!.AllowanceFor(source)) : null,
            ownedCurrent ? _workspace!.PresenceFacts : null, now, _controller.HarnessFilter);
    }

    private void RefreshPresence(DateTimeOffset now)
    {
        if (_windowClosed || _controller.View != ReplayView.Presence) return;
        var model = PresenceAt(now);
        var filter = _controller.HarnessFilter;
        if (_presencePresentation is { } prior && prior.Selection == _presenceHarness && prior.Filter == filter && prior.Projection.HasSamePresentation(model)) return;
        // A silent clock tick must not replace the focused card or interrupt a pointer activation.
        _presencePresentation = (model, _presenceHarness, filter);
        var focusedName = _presence.IsKeyboardFocusWithin ? (FocusManager?.GetFocusedElement() as Button)?.Name : null;
        _presenceContent.Children.Clear();
        _presenceContent.Children.Add(PresenceText("HARNESSES · SUPPORTED READERS", 11, Night.Muted));
        var cards = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), ColumnSpacing = 12 };
        for (var i = 0; i < model.Harnesses.Count; i++)
        {
            var card = PresenceCard(model, model.Harnesses[i]); Grid.SetColumn(card, i); cards.Children.Add(card);
        }
        _presenceContent.Children.Add(cards);
        var workspaceTitle = PresenceText(WorkspaceChooser is null ? "WORKSPACES · KNOWN IN THIS WINDOW" : "WORKSPACE · THIS WINDOW", 11, Night.Muted);
        workspaceTitle.VerticalAlignment = VerticalAlignment.Center;
        var workspaceHeader = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { workspaceTitle } };
        if (WorkspaceChooser is { } choose)
        {
            var manage = ActionButton("Workspaces…", choose);
            manage.Name = "ChooseWorkspaces";
            ToolTip.SetTip(manage, "Switch to an open workspace or open another Git folder (Ctrl+Shift+O)");
            workspaceHeader.Children.Add(manage);
        }
        _presenceContent.Children.Add(workspaceHeader);
        var workspace = model.Workspace;
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("1.3*,1.1*,1.5*,1.4*,Auto"), ColumnSpacing = 14 };
        var identity = new StackPanel { Spacing = 4 };
        identity.Children.Add(PresenceText(workspace.Name, 14, Night.Text));
        identity.Children.Add(PresenceText(workspace.Task ?? "Task not reported", 11, Night.Muted)); row.Children.Add(identity);
        var harnesses = workspace.Harnesses.Count == 0 ? filter is null ? "Harness not reported" : "No sessions shown for " + HarnessPresentation.Name(filter.Value) :
            string.Join(" · ", workspace.Harnesses.Select(HarnessPresentation.Name));
        AddColumn(PresenceText(harnesses, 11, Night.Secondary), 1);
        AddColumn(PresenceText(SessionFacts(workspace.Sessions, workspace.Ended), 11, Night.Secondary), 2);
        AddColumn(PresenceText((filter is null ? "" : "Workspace review · ") + workspace.PendingProposals + " proposals · " + workspace.PendingFiles +
            " file edits to review\nUsed here today: not reported", 11, Night.Secondary), 3);
        var open = ActionButton("Open workspace", () =>
        {
            if (!_windowClosed && _controller.View == ReplayView.Presence && _controller.Document.Workspace == workspace.Id)
                _controller.SetView(ReplayView.Workspace);
        });
        open.Name = "OpenPresenceWorkspace"; AddColumn(open, 4);
        _presenceContent.Children.Add(new Border { Name = "PresenceWorkspaceRow", Background = Night.Panel,
            BorderBrush = Night.Strong, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(14), Child = row });
        _presenceContent.Children.Add(PresenceText("Last projected event: " + (workspace.LastProjectedAt is { } last ? Timestamp(last) : "not reported") +
            " · " + model.Source + " · through event " + model.ThroughSequence, 10, Night.Muted));
        var workspaceScope = WorkspaceChooser is null ? "One loaded workspace. Other workspaces are not loaded here. " : "";
        _presenceContent.Children.Add(PresenceText(workspaceScope + "Account allowance belongs to its harness; workspace usage and current activity are not reported.", 11, Night.Muted));
        if (focusedName is not null && !UsableKeyboardFocus(FocusManager?.GetFocusedElement() as Control))
        {
            var replacement = focusedName == open.Name ? open : workspaceHeader.Children.OfType<Button>().Concat(cards.Children.OfType<Button>())
                .FirstOrDefault(card => card.Name == focusedName);
            replacement?.Focus(NavigationMethod.Tab);
        }

        void AddColumn(Control control, int column) { Grid.SetColumn(control, column); row.Children.Add(control); }
    }

    private Button PresenceCard(PresenceProjection model, PresenceHarness source)
    {
        var body = new StackPanel { Spacing = 7 };
        body.Children.Add(PresenceText(HarnessPresentation.Monogram(source.Harness) + "  " + HarnessPresentation.Name(source.Harness), 14, Night.Text));
        body.Children.Add(PresenceText(source.Configuration, 10, Night.Secondary));
        body.Children.Add(PresenceText(SessionFacts(source.Sessions, source.Ended), 10, Night.Muted));
        var snapshot = source.Account; var valid = source.Allowance.Valid;
        var bitdeer = source.Harness == HarnessId.ClaudeCode && _workspace?.UsesClaudeBitdeerRoute is true;
        var state = !model.CurrentAccounts ? "Current account report not shown at this scope."
            : bitdeer ? BitdeerFiguresNotReported
            : snapshot?.Pending is true ? "Reading allowance · previous values not current."
            : snapshot?.Cancelled is true ? "Read interrupted · not reported."
            : snapshot?.Report?.ConfigurationNeeded is true ? "Account reader needs configuration."
            : source.Allowance.Future ? "Future acquisition · not current."
            : source.Allowance.Expired ? "Read expired · not current."
            : snapshot?.Reading is null ? "Allowance not read."
            : !snapshot.Reading.Available ? AccountFiguresUnavailable
            : valid ? "Account report · match to coding account unverified." : "Source fields not confirmed.";
        body.Children.Add(PresenceText(state, 10, Night.Secondary));
        var used = valid ? source.Allowance.Gauge?.UsedPercentage : null;
        body.Children.Add(AllowanceMeter(used, source.Allowance.Gauge?.State, "PresenceGauge" + source.Harness,
            "PresenceGaugeFill" + source.Harness, 180, source.Harness));
        if (valid && snapshot!.Reading is { } reading)
        {
            foreach (var window in reading.Windows)
            {
                var percentage = BudgetPolicy.Valid(window) && window.Unlimited is not true && window.RemainingPercentage is { } remaining ? 100 - remaining : (double?)null;
                body.Children.Add(PresenceText((window.DisplayLabel ?? window.Key) + " · " + Number(percentage) + (percentage is null ? "" : "% used") +
                    "\nReported reset: " + (window.ResetsAt is { } reset ? Timestamp(reset) : "not reported"), 10, Night.Secondary));
            }
            if (reading.Windows.Count == 0) body.Children.Add(PresenceText("Windows not reported.", 10, Night.Muted));
            body.Children.Add(PresenceText("Source: " + reading.Source + "\nAcquired " + Timestamp(reading.ReadAt) + " · backend freshness unverified", 9, Night.Muted));
        }
        if (source.Harness == HarnessId.Copilot) body.Children.Add(PresenceText("No reset balance for Copilot.", 10, Night.Muted));
        else if (source.Harness == HarnessId.ClaudeCode)
        {
            foreach (var kind in EnteredResetBalances.Kinds)
            {
                var entry = model.EnteredResets.FirstOrDefault(value => value.Kind == kind);
                AddReset(body, EnteredResetBalances.Label(kind), entry?.Count, source.Harness, "PresenceEntered" + kind);
                if (entry is not null) body.Children.Add(PresenceText("Entered by you · " + Timestamp(entry.EnteredAt) + " · " +
                    (entry.Expiry == "at" ? "expiry " + Timestamp(entry.ExpiresAt!.Value) + "; saved count unchanged"
                        : entry.Expiry == "non-expiring" ? "non-expiring (entered)" : "expiry not reported"), 9, Night.Muted));
            }
        }
        else
        {
            var inventory = valid ? snapshot?.Report?.Codex?.ResetCredits : null;
            AddReset(body, "Reported resets", inventory is { AvailableCount: >= 0 } ? inventory.AvailableCount : null, source.Harness, "PresenceReported");
            if (inventory is not null) body.Children.Add(PresenceText(!inventory.DetailsReported ? "Detail rows not reported."
                : inventory.Credits is null ? "Detail rows unavailable." : inventory.Credits.Count == 0 ? "No detail rows returned."
                : inventory.Credits.Count + " detail rows · list may be capped; count unchanged", 9, Night.Muted));
        }
        body.Children.Add(PresenceText("Open allowance details", 10, Night.Secondary));
        var button = new Button { Name = "PresenceHarness" + source.Harness, Content = body,
            Opacity = _controller.HarnessFilter is { } filter && source.Harness != filter ? 0.82 : 1,
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top, Padding = new Thickness(14), Background = Night.Panel,
            BorderBrush = _presenceHarness == source.Harness ? Night.Text : Night.Strong, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6) };
        button.Click += (_, _) =>
        {
            if (_windowClosed || _controller.View != ReplayView.Presence) return;
            _presenceHarness = source.Harness; _allowanceSource = source.Harness; _showAllowance = true;
            RevealInspector(); Refresh(this, EventArgs.Empty);
        };
        return button;
    }

    private static void AddReset(StackPanel body, string label, long? count, HarnessId harness, string prefix)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(PresenceText(label + ": " + (count?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "not reported"), 10, Night.Secondary));
        if (count is { } known) row.Children.Add(ResetHearts(known, harness, prefix, prefix + "Strike"));
        body.Children.Add(row);
    }
    private static string SessionFacts(int sessions, int ended) => sessions + " observed starts · " + ended + " ended · " + (sessions - ended) + " end not reported";
    private static TextBlock PresenceText(string text, double size, IBrush color) => new()
    { Text = text, FontSize = size, Foreground = color, TextWrapping = TextWrapping.Wrap, LineHeight = size + 5 };

    private void RenderPresenceDetails(DateTimeOffset now)
    {
        var model = PresenceAt(now);
        Section("PRESENCE · READ-ONLY");
        if (_presenceHarness is { } harness)
        {
            DetailTitle(HarnessPresentation.Name(harness));
            var source = model.Harnesses.Single(card => card.Harness == harness);
            Detail(source.Configuration); Detail(SessionFacts(source.Sessions, source.Ended));
            Detail("Configuration and account reports do not establish a coding attachment or current activity.");
            RenderAllowance(now);
            if (!model.CurrentAccounts) Detail("Current account reports are not shown in history, replay or borrowed connections.");
        }
        else
        {
            DetailTitle(model.Workspace.Name); Detail("Only this loaded workspace is known in this window.");
            if (model.Workspace.Checkout is { } checkout) Detail((model.Workspace.SelectedRepository is true ? "Selected repository: " : "Private workspace: ") + checkout, true);
            Detail("Workspace: " + model.Workspace.Id, true);
            Detail("Source: " + model.Source + " · through event " + model.ThroughSequence);
            Detail("Open workspace returns to the same clock and selection. No store or coding session is started.");
        }
        Detail("Open the workspace to answer a proposal or change an entered balance.");
    }
}
