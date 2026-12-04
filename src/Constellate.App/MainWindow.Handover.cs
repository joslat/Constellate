using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Budget;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly Border _handoverSheet = new() { Name = "HandoverSheet", IsVisible = false, Background = Night.Panel,
        BorderBrush = Night.Strong, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
        Margin = new Thickness(24,8), Padding = new Thickness(24), MaxWidth = 820, HorizontalAlignment = HorizontalAlignment.Center };
    private bool _showHandover;
    private bool _handoverPreviewing;
    private HandoverPreview? _handoverPreview;
    private string _handoverNote = "";
    private string? _handoverSource;
    private bool _handoverDirty;
    private TextBox? _handoverEditor;
    private int _handoverGeneration;

    private void OpenHandover()
    {
        if (_controller.View == ReplayView.Presence) return;
        _showHandover = true; RenderHandover();
        if (!_handoverSheet.IsKeyboardFocusWithin) _handoverControls?.Close.Focus(NavigationMethod.Tab);
        if (_workspace is null || _controller.IsReplay || !_controller.FeedAvailable || _actionPending || _windowClosed) return;
        HandoverAction(async ct =>
        {
            var preview = await _workspace.PreviewHandoverAsync(ct).ConfigureAwait(false);
            return () => _handoverPreview = preview;
        }, previewOnly: true);
    }

    private void CloseHandover()
    {
        _showHandover = false;
        if (!UsableKeyboardFocus(_reviewHandover) || !_reviewHandover.Focus(NavigationMethod.Tab))
            _views[_controller.View].Focus(NavigationMethod.Tab);
        RenderHandover();
    }

    private void CloseHandoverOnEscape(object? sender, KeyEventArgs key)
    {
        if (key.Key != Key.Escape || key.KeyModifiers != KeyModifiers.None) return;
        CloseHandover();
        key.Handled = true;
    }

    // The exact original workflow is ActionCompletion; no discarded executor or dispatcher wait on close.
    private void HandoverAction(Func<CancellationToken, Task<Action?>> action, string? failureNotice = null, bool previewOnly = false)
    {
        if (_windowClosed || _actionPending || _workspace is null || _controller.IsReplay || !_controller.FeedAvailable || _controller.View == ReplayView.Presence) return;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _actionPending = true; _handoverPreviewing = previewOnly;
        ActionCompletion = Task.Run(async () =>
        {
            await gate.Task.ConfigureAwait(false);
            Action? update = null; string? notice = null;
            try { update = await action(_windowLifetime.Token).ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException)
            { notice = failureNotice ?? "Hand-over not confirmed. Original observations are retained; no native work was repeated."; }
            if (!_windowClosed) Dispatcher.UIThread.Post(() =>
            {
                if (_windowClosed) return;
                update?.Invoke(); _actionNotice = notice; _actionPending = false; _handoverPreviewing = false; Refresh(this, EventArgs.Empty);
            });
        });
        RenderHandover(); gate.SetResult();
    }

    private void RenderHandover(bool animate = true)
    {
        if (_handoverEditor is { IsReadOnly: false } previous) _handoverNote = previous.Text ?? "";
        if (!_showHandover || _windowClosed || _controller.View == ReplayView.Presence)
        {
            if (_handoverControls is not null) { ++_handoverGeneration; _handoverControls = null; _handoverEditor = null; }
            SetSurfaceVisible(_handoverSheet, false, animate, ReleaseHiddenHandover);
            return;
        }
        var ownedLive = _workspace is not null && !_controller.IsReplay && _controller.FeedAvailable && !_windowClosed;
        var focusSheet = false;
        if (_handoverControls is null || _handoverControls.OwnedLive != ownedLive)
        {
            focusSheet = _handoverControls is null || _handoverSheet.IsKeyboardFocusWithin;
            ++_handoverGeneration;
            _handoverEditor = null;
            _handoverControls = CreateHandoverControls(ownedLive, _handoverGeneration);
            _handoverSheet.Child = _handoverControls.Layout;
        }
        var ui = _handoverControls;
        SetSurfaceVisible(_handoverSheet, true, animate, ReleaseHiddenHandover);
        if (focusSheet) ui.Close.Focus(NavigationMethod.Tab);
        var content = ui.SourceFacts;
        content.Children.Clear(); ui.AccountFacts.Children.Clear(); ui.ContextFacts.Children.Clear();
        var operationStatus = ui.Status;
        var task = _workspace is not null && !_controller.IsReplay ? _workspace.TaskId :
            _controller.Scene.Task ?? _controller.Scene.Handovers.Values.LastOrDefault()?.Details.GetProperty("task").GetString() ?? "task not reported";
        ui.Heading.Text = "Hand over · " + task;
        void Text(string text, bool title = false) => content.Children.Add(new TextBlock { Text = text,
            FontSize = title ? 18 : 12, Foreground = title ? Night.Text : Night.Secondary, FontWeight = title ? FontWeight.SemiBold : FontWeight.Normal,
            TextWrapping = TextWrapping.Wrap, LineHeight = title ? 25 : 19 });

        if (!ownedLive)
        {
            operationStatus.Text = "Read-only history · no hand-over request reported at this clock position.";
            foreach (var observed in _controller.Scene.Handovers.Values.TakeLast(3))
            {
                var handoff = observed.Details;
                var recipient = _controller.Scene.Sessions.GetValueOrDefault(observed.To);
                var lifecycle = recipient is null ? "recipient start not reported" : recipient.Ended is { } ended ? "recipient ended " + Timestamp(ended) : "recipient started; end not reported";
                operationStatus.Text = "Read-only · " + (observed.ConfirmedAt is null ? "request recorded" : "native rule receipts confirmed") + " · " + lifecycle + ". Task success not reported.";
                Text(handoff.GetProperty("goal").GetString()!);
                Text("From " + handoff.GetProperty("from").GetString() + " · to " + handoff.GetProperty("targetHarness").GetString());
                var git = handoff.GetProperty("Git");
                Text(git.GetProperty("folder").GetString() + " · " + git.GetProperty("branch").GetString() + " · " + git.GetProperty("commit").GetString());
                content.Children.Add(new TextBox { Text = handoff.GetProperty("note").GetString(), IsReadOnly = true, AcceptsReturn = true,
                    TextWrapping = TextWrapping.Wrap, FontFamily = Night.Mono, Name = "RecordedHandoverNote" });
                Text("Request recorded at " + Timestamp(observed.RequestedAt));
                Text(observed.ContextSourceId is null ? "Context receipt · not reported" : "Context issued · " + observed.RequiredKeys!.Count + " scoped keys. Context is not a rule packet.");
                var packets = _controller.Scene.Deliveries.Where(delivery => delivery.Session == observed.To).Select(delivery => delivery.Packet).Distinct(StringComparer.Ordinal).Count();
                Text("Host rule packets issued · " + packets + ". Native confirmation · " + (observed.ConfirmedAt is { } at ? Timestamp(at) : "not reported"));
            }
            return;
        }
        var owner = _workspace!;
        var status = owner.HandoverStatus;
        operationStatus.Text = status.Confirmed ? "Rule receipts confirmed · " + status.Recipient!.Observation!.RequiredKeys.Count + " keys · " +
            (status.Recipient.EndRecorded ? "recipient end observed" : "recipient end not reported") + ". Task success not reported." :
            _actionPending ? _handoverPreviewing ? "Reviewing hand-over options · nothing starts without explicit Start."
                : "Waiting for the current action to finish." : status.Message;
        var immutable = status.Attempt is not null || status.Stage != "Not started";
        var editable = !immutable && !_actionPending;
        var sources = _controller.Scene.Sessions.Values.Where(session => owner.HandoverSourceSessions.Contains(session.Id, StringComparer.Ordinal) &&
            session.Task == owner.TaskId && session.Harness == owner.Harness).ToArray();
        if (_handoverSource is null && sources.Length != 0) _handoverSource = sources[0].Id;
        Text("FROM · " + HarnessPresentation.Name(owner.Harness));
        UpdateHandoverSources(ui, sources.Select(session => session.Id).ToArray(), sources.Select(session => (session.Role ?? "Session") + " · " + session.Id).ToArray());
        ui.Source.IsEnabled = editable && sources.Length > 0;
        content = ui.AccountFacts;
        Text("TO · Claude Code");
        Text(owner.HandoverConfigured ? "Configured destination · fresh session on Start."
            : owner.Harness != HarnessId.Copilot ? "No supported different-harness destination for this source."
            : "Unavailable · configure the separate Claude coding executable.");
        Text("Codex · task destination unavailable");
        Text(owner.HandoverOffersFileTools ? "Offered scope: mind reads and selected-repository Read / Write / Edit. Verified file versions will be recorded; task success is not inferred."
            : "Offered scope: hand-over context and current rule reads only. File tools are disabled.");
        if (owner.HandoverOffersFileTools)
            Text("With file tools selected, committed bytes are observed read-only while this workspace is open, including after the recipient exits. The observer retains up to 1,024 observations; history completeness and authorship are not reported.");
        var gitObservation = owner.HandoverGitObservations;
        var gitState = gitObservation is null ? "not reported" : !gitObservation.Enabled ? "disabled" : gitObservation.Unavailable ? "unavailable" :
            gitObservation.Watching ? "watching" : "waiting for a confirmed file version";
        content.Children.Add(new TextBlock { Name = "HandoverGitObservationStatus", Text = "Committed-byte observations · " +
            (gitObservation?.ConfirmedCount.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "not reported") + " confirmed · " + gitState,
            Foreground = Night.Secondary, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        if (gitObservation?.LastObservedCommit is { } observedCommit) Text("Last observed HEAD · " + observedCommit);
        var now = DateTimeOffset.UtcNow;
        var sourceReading = CurrentAllowance(owner.Harness);
        var targetReading = CurrentAllowance(HarnessId.ClaudeCode);
        ShowAllowance("Source", sourceReading);
        ShowAllowance("Claude account", targetReading);
        var balances = EnteredResetBalances.At(_controller.Document, _controller.Scene.Seq).Values;
        foreach (var balance in balances)
        {
            Text(EnteredResetBalances.Label(balance.Kind) + " · " + (balance.Count?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "not reported") +
                " · entered by you " + Timestamp(balance.EnteredAt) + " · " + (balance.Expiry == "at" ? "expiry " + Timestamp(balance.ExpiresAt!.Value) : balance.Expiry == "non-expiring" ? "entered non-expiring" : "expiry not reported"));
            if (balance.Count is { } count) content.Children.Add(ResetHearts(count, HarnessId.ClaudeCode, "HandoverHeart" + balance.Kind, "HandoverStrike" + balance.Kind));
        }
        var held = owner.Harness == HarnessId.ClaudeCode ? balances.Select(balance => new HeldResetObservation(HarnessId.ClaudeCode,
            balance.Kind, balance.Count, ResetObservationBasis.UserEntered, balance.EnteredAt, balance.Expiry switch
            { "at" => ResetObservationExpiry.At, "non-expiring" => ResetObservationExpiry.NonExpiring, _ => ResetObservationExpiry.NotReported },
            balance.ExpiresAt, KnownResetKeys(balance.Kind))).ToArray() : [];
        var recommendation = HandoverPolicy.Recommend(new(_handoverSource ?? "unreported", owner.Harness, owner.HandoverTaskUnfinished,
                sourceReading), [new("fresh-claude", HarnessId.ClaudeCode, targetReading, Attached: false, TaskCapable: owner.HandoverConfigured)], held, now, AllowanceMaxAge);
        Text("Suggestion · " + recommendation.Move + ". " + recommendation.Reasons.Last().Message);
        var reasons = new StackPanel { Spacing = 5 };
        reasons.Children.Add(new TextBlock { Text = "Account reports do not establish coding attachment or account match. Backend freshness and task capacity are unverified. A suggestion grants no execution or spending authority.",
            TextWrapping = TextWrapping.Wrap, Foreground = Night.Secondary, FontSize = 12 });
        foreach (var reason in recommendation.Reasons) reasons.Children.Add(new TextBlock { Text = reason.Message +
            (reason.ObservedAt is { } observed ? " · " + Timestamp(observed) : ""), TextWrapping = TextWrapping.Wrap, Foreground = Night.Secondary, FontSize = 12 });
        ui.Reasons.Content = reasons;
        content = ui.ContextFacts;
        Text("GOES WITH IT", true);
        Text(owner.ConfiguredTaskGoal);
        Text("Rule scope preview · " + (_handoverPreview is null ? "not reported" : _handoverPreview.Rules.Count == 0 ? "no scoped keys reported" :
            string.Join(", ", _handoverPreview.Rules.Select(rule => rule.Key + " · " + rule.Head.Id))) + ". The recipient must read its own current packets.");
        Text("Selected repository · " + (_handoverPreview?.Checkout ?? "loading preview"));
        if (_handoverPreview?.Git is { } gitStamp)
            Text(gitStamp.Branch + " · " + gitStamp.Commit + (gitStamp.Dirty ? " · uncommitted changes observed" : " · clean at observation") + " · " + Timestamp(gitStamp.ObservedAt));
        else Text(_handoverPreview?.Unavailable ?? "Git state not reported.");
        Text("Earlier checkpoint artifacts came from private role fixtures and are not copied into this repository or commit.");
        Text("Transcript pointer · not reported. Local stdout capture is not a vendor transcript.");
        Text("This hand-over records tool activity and prompt/stop notices. Private raw logs may contain prompt and reply text; they stay in the local run folder.");
        if (status.Recipient is { } recorded)
        {
            Text("Recorded observations · tool events " + (recorded.ToolObservations?.Count.ToString() ?? "not reported") +
                " · root-hook notices " + (recorded.RootHookObservations?.Count.ToString() ?? "not reported"));
            Text("Confirmed file versions · " + (recorded.Files?.Versions.Count.ToString() ?? "not reported") +
                (recorded.Files is { CaptureUnavailable: true } ? " · capture incomplete" : "") + ".");
        }
        _updatingHandoverControls = true;
        try
        {
            if (ui.Dirty.IsChecked != _handoverDirty) ui.Dirty.IsChecked = _handoverDirty;
            if (ui.Note.Text != _handoverNote) ui.Note.Text = _handoverNote;
        }
        finally { _updatingHandoverControls = false; }
        ui.Dirty.IsEnabled = editable; ui.Note.IsReadOnly = !editable;
        UpdateHandoverActions(ui);
        BudgetReading? CurrentAllowance(HarnessId harness)
        { var snapshot = owner.AllowanceFor(harness); return snapshot.Pending || snapshot.Cancelled ? null : snapshot.Reading; }
        string[] KnownResetKeys(string kind)
        {
            var key = kind switch { "five-hour" => "five_hour", "weekly" => "seven_day", _ => null };
            return key is not null && sourceReading?.Windows.Any(window => window.Key == key) is true ? [key] : [];
        }
        void ShowAllowance(string label, BudgetReading? reading)
        {
            var gauge = reading is null ? null : BudgetPolicy.Gauge(reading, now, AllowanceMaxAge);
            Text(label + " · " + (gauge?.UsedPercentage is { } used ? Percentage(used) + " used" : "allowance not reported") +
                (reading is null ? "" : " · acquired " + Timestamp(reading.ReadAt)));
            if (reading is not null && gauge?.State != GaugeState.NotReported)
                foreach (var window in reading.Windows) Text((window.DisplayLabel ?? window.Key) + " · " + Percentage(window.RemainingPercentage) + " remaining · reset " +
                    (window.ResetsAt is { } reset ? Timestamp(reset) + " (reported metadata)" : "not reported"));
        }

    }
    private void ReleaseHiddenHandover(bool visible)
    {
        if (!visible) _handoverSheet.Child = null;
    }

    private HandoverControls? _handoverControls;
    private bool _updatingHandoverControls;

    private sealed class HandoverControls(bool ownedLive)
    {
        internal bool OwnedLive { get; } = ownedLive;
        internal Grid Layout { get; } = new() { RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 12 };
        internal TextBlock Heading { get; } = new() { FontSize = 18, FontWeight = FontWeight.SemiBold, Foreground = Night.Text };
        internal TextBlock Status { get; } = new() { Name = "HandoverOperationStatus", TextWrapping = TextWrapping.Wrap, Foreground = Night.Secondary, FontSize = 12 };
        internal StackPanel SourceFacts { get; } = new() { Spacing = 8 };
        internal StackPanel AccountFacts { get; } = new() { Spacing = 8 };
        internal StackPanel ContextFacts { get; } = new() { Spacing = 8 };
        internal ObservableCollection<string> SourceLabels { get; } = [];
        internal string[] SourceIds { get; set; } = [];
        internal ComboBox Source { get; } = new() { Name = "HandoverSource", HorizontalAlignment = HorizontalAlignment.Stretch };
        internal TextBlock SourceReadiness { get; } = new() { Name = "HandoverSourceReadiness",
            Text = "The source must be idle with its observations confirmed before hand-over.",
            Foreground = Night.Secondary, FontSize = 12, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        internal Expander Reasons { get; } = new() { Header = "Why this suggestion" };
        internal CheckBox Dirty { get; } = new() { Name = "HandoverAllowDirty", Content = "Explicitly allow these uncommitted changes for this action" };
        internal TextBox Note { get; } = new() { Name = "HandoverNote", AcceptsReturn = true, MinHeight = 80, MaxLength = 4096, TextWrapping = TextWrapping.Wrap, FontFamily = Night.Mono };
        internal Button Start { get; } = new() { Name = "StartHandover", Content = "Hand over to Claude Code" };
        internal Button Retry { get; } = new() { Name = "RetryHandoverAcknowledgement", Content = "Retry original acknowledgement" };
        internal Button GitRetry { get; } = new() { Name = "RetryGitObservations", Content = "Retry original Git observations" };
        internal Button Preview { get; } = new() { Name = "RefreshHandoverPreview", Content = "Refresh preview" };
        internal Button Close { get; } = new() { Name = "CloseHandover", Content = "Close" };
    }

    private bool HandoverEditable(HandoverControls ui) => ReferenceEquals(_handoverControls, ui) && ui.OwnedLive && !_windowClosed &&
        _controller.View != ReplayView.Presence && !_controller.IsReplay && _controller.FeedAvailable && !_actionPending &&
        _workspace is not null && _workspace.HandoverStatus is { Attempt: null, Stage: "Not started" };

    private bool CanStartHandover(HandoverControls ui, out bool sourceUnavailable)
    {
        sourceUnavailable = false;
        if (!HandoverEditable(ui) || !_workspace!.HandoverConfigured ||
            ui.Source.SelectedIndex < 0 || ui.Source.SelectedIndex >= ui.SourceIds.Length)
            return false;
        sourceUnavailable = !_workspace.IsHandoverSourceQuiescent(ui.SourceIds[ui.Source.SelectedIndex]);
        return !sourceUnavailable && _handoverPreview?.Git is { } stamp && (!stamp.Dirty || _handoverDirty);
    }

    private HandoverControls CreateHandoverControls(bool ownedLive, int generation)
    {
        var ui = new HandoverControls(ownedLive);
        var header = new StackPanel { Spacing = 6 }; header.Children.Add(ui.Heading); header.Children.Add(ui.Status);
        if (ownedLive) header.Children.Add(ui.SourceReadiness);
        ui.Layout.Children.Add(header);
        var body = new StackPanel { Spacing = 8 }; body.Children.Add(ui.SourceFacts);
        if (ownedLive)
        {
            ui.Source.ItemsSource = ui.SourceLabels;
            body.Children.Add(ui.Source); body.Children.Add(ui.AccountFacts); body.Children.Add(ui.Reasons); body.Children.Add(ui.ContextFacts);
            body.Children.Add(ui.Dirty); body.Children.Add(new TextBlock { Text = "Your note · kept exactly as entered", Foreground = Night.Secondary, FontSize = 12 });
            ui.Note.Text = _handoverNote; body.Children.Add(ui.Note); _handoverEditor = ui.Note;
            ui.Source.SelectionChanged += (_, _) =>
            {
                if (_updatingHandoverControls || generation != _handoverGeneration || !HandoverEditable(ui) || ui.Source.SelectedIndex < 0 || ui.Source.SelectedIndex >= ui.SourceIds.Length) return;
                _handoverSource = ui.SourceIds[ui.Source.SelectedIndex]; UpdateHandoverActions(ui);
            };
            ui.Dirty.IsCheckedChanged += (_, _) =>
            {
                if (_updatingHandoverControls || generation != _handoverGeneration || !HandoverEditable(ui)) return;
                _handoverDirty = ui.Dirty.IsChecked is true; UpdateHandoverActions(ui);
            };
            ui.Note.PropertyChanged += (_, change) =>
            {
                if (change.Property == TextBox.TextProperty && !_updatingHandoverControls && generation == _handoverGeneration && HandoverEditable(ui)) _handoverNote = ui.Note.Text ?? "";
            };
            ui.Start.Classes.Add("primary");
            ui.Start.Click += (_, _) =>
            {
                if (generation != _handoverGeneration || !CanStartHandover(ui, out _)) return;
                var source = ui.SourceIds[ui.Source.SelectedIndex]; var exact = ui.Note.Text ?? ""; var dirty = ui.Dirty.IsChecked is true;
                _handoverSource = source; _handoverNote = exact; _handoverDirty = dirty;
                HandoverAction(async ct => { await _workspace!.StartHandoverAsync(source, exact, dirty, ct).ConfigureAwait(false); return null; });
            };
            ui.Retry.Click += (_, _) =>
            {
                if (generation == _handoverGeneration && ReferenceEquals(_handoverControls, ui) && _workspace!.HandoverStatus.CanRetry)
                    HandoverAction(async ct => { await _workspace.RetryHandoverAcknowledgementAsync(ct).ConfigureAwait(false); return null; });
            };
            ui.GitRetry.Click += (_, _) =>
            {
                if (generation == _handoverGeneration && ReferenceEquals(_handoverControls, ui) && _workspace is { } owner)
                    HandoverAction(async ct => { await owner.RetryHandoverGitObservationsAsync(ct).ConfigureAwait(false); return null; }, "Git observations not confirmed. The hand-over state is unchanged; no recipient was relaunched.");
            };
            ui.Preview.Click += (_, _) =>
            {
                if (generation != _handoverGeneration || !HandoverEditable(ui)) return;
                HandoverAction(async ct => { var observed = await _workspace!.PreviewHandoverAsync(ct).ConfigureAwait(false); return () => _handoverPreview = observed; }, previewOnly: true);
            };
        }
        var scroll = new ScrollViewer { Name = "HandoverBody", Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        Grid.SetRow(scroll, 1); ui.Layout.Children.Add(scroll);
        var actions = new StackPanel { Name = "HandoverActions", Orientation = Orientation.Horizontal, Spacing = 8 };
        if (ownedLive) foreach (var button in new[] { ui.Start, ui.Retry, ui.GitRetry, ui.Preview }) actions.Children.Add(button);
        ui.Close.Click += (_, _) => { if (ReferenceEquals(_handoverControls, ui)) CloseHandover(); };
        actions.Children.Add(ui.Close);
        Grid.SetRow(actions, 2); ui.Layout.Children.Add(actions);
        return ui;
    }

    private void UpdateHandoverSources(HandoverControls ui, string[] ids, string[] labels)
    {
        _updatingHandoverControls = true;
        try
        {
            ui.SourceIds = ids;
            for (var i = 0; i < labels.Length; i++)
                if (i >= ui.SourceLabels.Count) ui.SourceLabels.Add(labels[i]); else if (ui.SourceLabels[i] != labels[i]) ui.SourceLabels[i] = labels[i];
            while (ui.SourceLabels.Count > labels.Length) ui.SourceLabels.RemoveAt(ui.SourceLabels.Count - 1);
            var selected = Array.IndexOf(ids, _handoverSource);
            if (ui.Source.SelectedIndex != selected) ui.Source.SelectedIndex = selected;
        }
        finally { _updatingHandoverControls = false; }
    }

    private void UpdateHandoverActions(HandoverControls ui)
    {
        if (_workspace is null) return;
        ui.Start.IsEnabled = CanStartHandover(ui, out var sourceUnavailable);
        ui.SourceReadiness.IsVisible = sourceUnavailable;
        ui.Retry.IsVisible = _workspace.HandoverStatus.CanRetry; ui.Retry.IsEnabled = ui.Retry.IsVisible && !_actionPending;
        ui.GitRetry.IsVisible = _workspace.HandoverGitObservations is { Enabled: true, Unavailable: true, Watching: false }; ui.GitRetry.IsEnabled = !_actionPending;
        ui.Preview.IsEnabled = HandoverEditable(ui);
    }
}
