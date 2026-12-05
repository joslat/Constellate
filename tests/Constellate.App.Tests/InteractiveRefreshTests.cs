using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Constellate.Budget;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

// Controlled engineering: real Host/Relate and headless input, no native GUI or model calls.
public sealed class InteractiveRefreshTests
{
    [AvaloniaFact]
    public async Task UnchangedValidatedPollKeepsTheOpenResetExpanderAndDropdownAttached()
    {
        await using var fixture = await Case.Open();
        var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            Click(window, "AllowanceChip");
            var section = Find<Expander>(window, "EnteredResetBalances"); section.IsExpanded = true; Settle();
            var picker = Find<ComboBox>(window, "EnteredResetKind"); picker.IsDropDownOpen = true; Settle();
            Assert.True(picker.IsDropDownOpen);
            var notifications = 0; owner.Controller.Changed += (_, _) => notifications++;
            for (var i = 0; i < 3; i++) { Assert.True(await owner.Ledger.RefreshAsync(TestContext.Current.CancellationToken)); Settle(); }
            Assert.Equal(0, notifications);
            Assert.Same(section, Find<Expander>(window, "EnteredResetBalances"));
            Assert.Same(picker, Find<ComboBox>(window, "EnteredResetKind"));
            Assert.True(section.IsExpanded); Assert.True(picker.IsDropDownOpen);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task GenuineBalanceUpdateKeepsTheResetDraftFocusAndPopupWhileUpdatingReportedFacts()
    {
        await using var fixture = await Case.Open();
        var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            Click(window, "AllowanceChip");
            var section = Find<Expander>(window, "EnteredResetBalances"); section.IsExpanded = true; Settle();
            var draft = Find<TextBox>(window, "EnteredResetCountInput"); draft.Text = "27"; draft.Focus(); draft.CaretIndex = 1; Settle();
            await owner.SaveResetBalanceAsync(new("weekly", 9, "not-reported", null), TestContext.Current.CancellationToken); Settle();
            Assert.Same(section, Find<Expander>(window, "EnteredResetBalances"));
            Assert.Same(draft, Find<TextBox>(window, "EnteredResetCountInput"));
            Assert.Equal("27", draft.Text); Assert.True(draft.IsKeyboardFocusWithin); Assert.Equal(1, draft.CaretIndex);
            Assert.Equal("9", Find<TextBlock>(window, "EnteredResetCountWeekly").Text);
            var picker = Find<ComboBox>(window, "EnteredResetExpiry"); picker.IsDropDownOpen = true; Settle();
            await owner.SaveResetBalanceAsync(new("five-hour", 3, "not-reported", null), TestContext.Current.CancellationToken); Settle();
            Assert.Same(picker, Find<ComboBox>(window, "EnteredResetExpiry")); Assert.True(picker.IsDropDownOpen);
            Assert.Equal("3", Find<TextBlock>(window, "EnteredResetCountFiveHour").Text);
            var oldSave = Find<Button>(window, "SaveEnteredResetBalance"); var before = owner.Controller.Document.LastSequence;
            owner.Controller.FeedUnavailable("Controlled interruption"); Settle();
            oldSave.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(before, owner.Controller.Document.LastSequence);
            Assert.True(await owner.Ledger.RefreshAsync(TestContext.Current.CancellationToken)); Settle();
            Assert.True(owner.Controller.FeedAvailable);
            Assert.Equal("27", Find<TextBox>(window, "EnteredResetCountInput").Text);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task AllowancePollReportAndExpiryKeepTheSelectorAndSourceExpanderAlive()
    {
        await using var fixture = await Case.Open(); var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            Click(window, "AllowanceChip");
            await owner.RefreshAllowanceAsync(owner.Harness, TestContext.Current.CancellationToken);
            window.RefreshAllowancePresentation(DateTimeOffset.UtcNow); Settle();
            var picker = Find<ComboBox>(window, "AllowanceSourceSelector");
            var section = Find<Expander>(window, "AllowanceSourceDetails"); section.IsExpanded = true;
            picker.IsDropDownOpen = true; Settle(); Assert.True(picker.IsDropDownOpen);
            Assert.True(await owner.Ledger.RefreshAsync(TestContext.Current.CancellationToken)); Settle();
            Assert.Same(picker, Find<ComboBox>(window, "AllowanceSourceSelector")); Assert.True(picker.IsDropDownOpen);
            await owner.RefreshAllowanceAsync(owner.Harness, TestContext.Current.CancellationToken);
            window.RefreshAllowancePresentation(DateTimeOffset.UtcNow); Settle();
            Assert.Same(picker, Find<ComboBox>(window, "AllowanceSourceSelector")); Assert.True(picker.IsDropDownOpen);
            Assert.Same(section, Find<Expander>(window, "AllowanceSourceDetails")); Assert.True(section.IsExpanded);
            window.TickAllowanceClock(DateTimeOffset.UtcNow.AddMinutes(6));
            Assert.Contains(window.GetLogicalDescendants().OfType<TextBlock>(), text => text.Text?.Contains("older than five minutes", StringComparison.Ordinal) is true);
            Settle(); // The real clock may now legitimately replace the injected future-time presentation.
            Assert.Same(picker, Find<ComboBox>(window, "AllowanceSourceSelector")); Assert.True(picker.IsDropDownOpen);
            Assert.Same(section, Find<Expander>(window, "AllowanceSourceDetails")); Assert.True(section.IsExpanded);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task HandoverKeepsItsNoteSourceDropdownAndReasonsOnUnrelatedRealLedgerUpdates()
    {
        await using var fixture = await Case.Open(); var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content); Click(window, "ReviewHandover"); await window.ActionCompletion; Settle();
            var note = Find<TextBox>(window, "HandoverNote"); note.Text = "  exact draft é\nkeep it  "; note.Focus(); note.CaretIndex = 4; Settle();
            var reasons = Assert.Single(window.GetLogicalDescendants().OfType<Expander>(), value => Equals(value.Header, "Why this suggestion")); reasons.IsExpanded = true;
            await owner.SaveResetBalanceAsync(new("weekly", 1, "not-reported", null), TestContext.Current.CancellationToken); Settle();
            Assert.Same(note, Find<TextBox>(window, "HandoverNote")); Assert.True(note.IsKeyboardFocusWithin); Assert.Equal(4, note.CaretIndex);
            Assert.Equal("  exact draft é\nkeep it  ", note.Text); Assert.Same(reasons, Assert.Single(window.GetLogicalDescendants().OfType<Expander>(), value => Equals(value.Header, "Why this suggestion")));
            Assert.True(reasons.IsExpanded);
            var picker = Find<ComboBox>(window, "HandoverSource"); picker.IsDropDownOpen = true; Settle(); Assert.True(picker.IsDropDownOpen);
            await owner.SaveResetBalanceAsync(new("five-hour", 2, "not-reported", null), TestContext.Current.CancellationToken); Settle();
            Assert.Same(picker, Find<ComboBox>(window, "HandoverSource")); Assert.True(picker.IsDropDownOpen);
            Assert.Equal("  exact draft é\nkeep it  ", note.Text);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task CreditMetadataRefreshKeepsTheExpandedBucketAndUpdatesItsFacts()
    {
        var reads = 0;
        await using var fixture = await Case.Open(_ =>
        {
            var reading = new BudgetReading(DateTimeOffset.UtcNow, [], "Controlled metadata report", FieldPresenceVerified: true);
            return new(reading, Codex: new(reading) { Legacy = new("codex", "Controlled bucket", null, null,
                new(true, false, (++reads).ToString(CultureInfo.InvariantCulture)), false, null, null) });
        });
        var owner = fixture.Owner; var window = App.CreateLiveWindow(owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            Click(window, "AllowanceChip"); Find<ComboBox>(window, "AllowanceSourceSelector").SelectedIndex = 2; Settle();
            await owner.RefreshAllowanceAsync(HarnessId.Codex, TestContext.Current.CancellationToken); window.RefreshAllowancePresentation(DateTimeOffset.UtcNow); Settle();
            var section = Find<Expander>(window, "AllowanceCreditDetails"); section.IsExpanded = true; Settle();
            await owner.RefreshAllowanceAsync(HarnessId.Codex, TestContext.Current.CancellationToken); window.RefreshAllowancePresentation(DateTimeOffset.UtcNow); Settle();
            Assert.Same(section, Find<Expander>(window, "AllowanceCreditDetails")); Assert.True(section.IsExpanded);
            Assert.Contains(section.GetLogicalDescendants().OfType<TextBlock>(), text => text.Text?.Contains("balance: 2", StringComparison.Ordinal) is true);
            Assert.Equal(2, reads);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task RecordedContextExpanderSurvivesClockAndInspectorUpdates()
    {
        var manifest = Path.Combine(AppContext.BaseDirectory, "Story", "recordings", "first-live-claude", "manifest.json");
        var package = await RecordedReplayPackage.LoadAsync(manifest, TestContext.Current.CancellationToken);
        var controller = new ReplayController(ReplayDocument.FromPackage(package.Records.ToArray(), package.Context, package.Records));
        controller.Seek(1); var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            var section = Find<Expander>(window, "RecordedSourceContext"); section.IsExpanded = true; Settle();
            controller.Seek(18); controller.SetTab(InspectorTab.Conversation); Settle();
            Assert.Same(section, Find<Expander>(window, "RecordedSourceContext")); Assert.True(section.IsExpanded);
            Assert.Equal(18, controller.Scene.Seq); Assert.Equal(InspectorTab.Conversation, controller.Tab);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task BorrowedConnectedWindowAutomaticallyAgesReadOnlyExpiryWhileUnchangedFeedStaysSilent()
    {
        await using var fixture = await Case.Open(); var owner = fixture.Owner;
        var expires = DateTimeOffset.UtcNow.AddSeconds(3);
        await owner.SaveResetBalanceAsync(new("weekly", 9, "at", expires), TestContext.Current.CancellationToken);
        var window = App.CreateConnectedWindow(owner.Ledger); window.Height = 1600; window.Show(); Settle();
        try
        {
            Click(window, "FullDetail");
            var section = Find<Expander>(window, "EnteredResetBalances"); section.IsExpanded = true; Settle();
            bool Aged() => window.GetLogicalDescendants().OfType<TextBlock>().Any(text => text.Text?.Contains("past date; saved count is unchanged", StringComparison.Ordinal) is true);
            Assert.False(Aged());
            var changed = 0; owner.Controller.Changed += (_, _) => changed++;
            while (!Aged() && DateTimeOffset.UtcNow < expires.AddSeconds(3))
            { await Task.Delay(50, TestContext.Current.CancellationToken); Settle(); }
            Assert.True(Aged()); Assert.Equal(0, changed);
            Assert.Same(section, Find<Expander>(window, "EnteredResetBalances")); Assert.True(section.IsExpanded);
            Assert.Equal("9", Find<TextBlock>(window, "EnteredResetCountWeekly").Text);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Control>(), control => control.Name == "SaveEnteredResetBalance");
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task DetailChoiceKeepsLiveDraftFocusPopupSelectionAndPermissionAcrossPolling()
    {
        await using var fixture = await Case.Open(); var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            Click(window, "AllowanceChip");
            var section = Find<Expander>(window, "EnteredResetBalances"); section.IsExpanded = true; Settle();
            var draft = Find<TextBox>(window, "EnteredResetCountInput"); draft.Text = "27"; draft.Focus(); draft.CaretIndex = 1;
            var input = Find<TextBox>(window, "ComposerInput"); input.Text = "  exact draft é\nkeep it  ";
            var selection = owner.Controller.Selection; var sequence = owner.Controller.Document.LastSequence;
            var canCompose = owner.Controller.CanCompose; var canSend = Find<Button>(window, "SendButton").IsEnabled;
            Click(window, "FullDetail");
            Assert.True(draft.IsKeyboardFocusWithin); Assert.Equal(1, draft.CaretIndex);
            var picker = Find<ComboBox>(window, "EnteredResetKind"); picker.IsDropDownOpen = true; Settle();
            Click(window, "EssentialDetail"); Click(window, "FullDetail");
            Assert.Same(section, Find<Expander>(window, "EnteredResetBalances")); Assert.True(section.IsExpanded);
            Assert.Same(picker, Find<ComboBox>(window, "EnteredResetKind")); Assert.True(picker.IsDropDownOpen);
            Assert.True(await owner.Ledger.RefreshAsync(TestContext.Current.CancellationToken));
            owner.Controller.SetTab(InspectorTab.Memory); Settle();
            Assert.True(Find<Avalonia.Controls.Primitives.ToggleButton>(window, "FullDetail").IsChecked);
            Assert.Equal("27", draft.Text); Assert.Same(input, Find<TextBox>(window, "ComposerInput"));
            Assert.Equal("  exact draft é\nkeep it  ", input.Text);
            Assert.Equal(selection, owner.Controller.Selection); Assert.Equal(sequence, owner.Controller.Document.LastSequence);
            Assert.Equal(canCompose, owner.Controller.CanCompose); Assert.Equal(canSend, Find<Button>(window, "SendButton").IsEnabled);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task ClockRenderKeepsEssentialResetControlsHiddenUntilFullOrExplicitOpenWithoutLosingDrafts()
    {
        await using var fixture = await Case.Open(); var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            var section = Find<Expander>(window, "EnteredResetBalances"); var host = Find<Border>(window, "EnteredBalancesHost");
            Assert.False(host.IsVisible); Assert.False(host.GetVisualAncestors().Contains(window) && host.IsEffectivelyVisible);
            window.TickAllowanceClock(DateTimeOffset.UtcNow); Settle();
            Assert.False(host.IsVisible); Assert.False(host.GetVisualAncestors().Contains(window) && host.IsEffectivelyVisible);
            Click(window, "FullDetail"); Assert.True(section.IsEffectivelyVisible); section.IsExpanded = true; Settle();
            var draft = Find<TextBox>(window, "EnteredResetCountInput"); draft.Text = "27"; draft.Focus(); draft.CaretIndex = 1;
            var picker = Find<ComboBox>(window, "EnteredResetKind");
            window.TickAllowanceClock(DateTimeOffset.UtcNow); Settle();
            Assert.Same(section, Find<Expander>(window, "EnteredResetBalances")); Assert.Same(draft, Find<TextBox>(window, "EnteredResetCountInput"));
            Assert.True(draft.IsKeyboardFocusWithin); Assert.Equal(1, draft.CaretIndex);
            Click(window, "EssentialDetail"); window.TickAllowanceClock(DateTimeOffset.UtcNow); Settle();
            Assert.False(host.IsVisible); Assert.False(host.GetVisualAncestors().Contains(window) && host.IsEffectivelyVisible); Assert.Equal("27", draft.Text);
            Click(window, "AllowanceChip"); Assert.True(section.IsEffectivelyVisible);
            Assert.Same(draft, Find<TextBox>(window, "EnteredResetCountInput")); Assert.Same(picker, Find<ComboBox>(window, "EnteredResetKind"));
            picker.IsDropDownOpen = true; Settle(); window.TickAllowanceClock(DateTimeOffset.UtcNow); Settle();
            Assert.True(picker.IsDropDownOpen); Assert.True(section.IsExpanded); Assert.Equal("27", draft.Text);
            Click(window, "FullDetail"); owner.Controller.SetView(ReplayView.Presence); Settle();
            window.TickAllowanceClock(DateTimeOffset.UtcNow); Settle();
            Assert.Null(section.Parent);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Expander>(), control => ReferenceEquals(control, section));
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    private static T Find<T>(Window window, string name) where T : Control => Assert.Single(window.GetLogicalDescendants().OfType<T>(), control => control.Name == name);
    private static void Click(Window window, string name) { Find<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private sealed class Case : IAsyncDisposable
    {
        private readonly LiveWorkspaceTests.Paths paths = new(shortPath: true);
        public LiveWorkspaceSession Owner { get; private set; } = null!;
        public static async Task<Case> Open(Func<HarnessId, AllowanceReport>? report = null)
        {
            var fixture = new Case();
            try
            {
                fixture.Owner = await LiveWorkspaceSession.OpenAsync(fixture.paths.Options, action => Dispatcher.UIThread.Post(action),
                    inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken,
                    accountAllowanceReader: (source, _, _) => Task.FromResult(report?.Invoke(source) ?? new AllowanceReport(new(DateTimeOffset.UtcNow, [], "Controlled report"))));
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        public async ValueTask DisposeAsync() { try { if (Owner is not null) await Owner.DisposeAsync(); } finally { paths.Dispose(); } }
    }
}
