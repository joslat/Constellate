using System.Diagnostics;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Budget;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit;

namespace Constellate.App.Tests;

public sealed class PresenceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset Now = new(2026, 11, 19, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void LoadedScopeCountsObservedEndsAndPendingApprovalsWithoutCallingUnendedStartsWorking()
    {
        var story = ReplayTests.Story();
        var waiting = PresenceProjection.Create(story, story.At(14), null, null, Now);
        Assert.Equal("checkpoint-lab", waiting.Workspace.Id); Assert.Equal(3, waiting.Workspace.Sessions);
        Assert.Equal(2, waiting.Workspace.Ended); Assert.Equal(1, waiting.Workspace.PendingProposals);
        Assert.Equal(0, waiting.Workspace.PendingFiles); Assert.Null(waiting.Workspace.Checkout);
        Assert.False(waiting.CurrentAccounts); Assert.Equal(3, waiting.Harnesses.Count);
        Assert.Equal(new[] { HarnessId.Copilot }, waiting.Workspace.Harnesses);
        var final = PresenceProjection.Create(story, story.At(21), null, null, Now);
        Assert.Equal(4, final.Workspace.Sessions); Assert.Equal(3, final.Workspace.Ended);
        Assert.Equal(0, final.Workspace.PendingProposals); Assert.Equal(story.Events[^1].At, final.Workspace.LastProjectedAt);
        Assert.All(final.Harnesses, h => { Assert.Null(h.Account); Assert.Null(h.Allowance.Gauge); });
        Assert.Equal("Authored design preview", final.Source);
    }

    [Fact]
    public void RawLifecycleAndFutureEventsDoNotChangeFencedWorkspaceFacts()
    {
        var story = ReplayTests.Story();
        var rawEnd = story.Events[5] with { Seq = 22, SourceId = "controlled-raw-end", Session = "chat-4", At = Now };
        var records = story.Events.Select(e => Record(e)).Append(Record(rawEnd, ProjectionDisposition.RawOnly)).ToArray();
        var document = ReplayDocument.FromRecordedEvents(records);
        var current = PresenceProjection.Create(document, document.At(22), null, null, Now);
        Assert.Equal(4, current.Workspace.Sessions); Assert.Equal(3, current.Workspace.Ended);
        Assert.Equal(story.Events[^1].At, current.Workspace.LastProjectedAt);
        var early = PresenceProjection.Create(document, document.At(5), null, null, Now);
        Assert.Equal(1, early.Workspace.Sessions); Assert.Equal(0, early.Workspace.Ended);
        Assert.Throws<ArgumentException>(() => PresenceProjection.Create(document, document.At(22), null,
            new("other", "Other", "unopened", true, HarnessId.Copilot, false, false, false), Now));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(100d, 0d)]
    [InlineData(0d, 100d)]
    [InlineData(17d, 83d)]
    public void MissingPercentageIsNotZeroAndGaugeUsesActualTightestWindow(double? remaining, double? expected)
    {
        var story = ReplayTests.Story();
        var reading = new BudgetReading(Now, [Window("short", remaining), Window("week", remaining is null ? null : 100)],
            "Controlled account report", FieldPresenceVerified: true);
        var snapshot = new AllowanceSnapshot(reading, false, false, new(reading));
        var model = PresenceProjection.Create(story, story.At(21), new Dictionary<HarnessId, AllowanceSnapshot> { [HarnessId.Copilot] = snapshot }, null, Now);
        var card = model.Harnesses[0]; Assert.Equal(expected, card.Allowance.Gauge!.UsedPercentage);
        Assert.Equal(4, model.Workspace.Sessions); // account percentage does not become workspace usage or attachment
        Assert.Equal(0, model.Harnesses.Single(h => h.Harness == HarnessId.Codex).Sessions);
    }

    [Theory]
    [InlineData("pending")]
    [InlineData("cancelled")]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("unavailable")]
    [InlineData("unverified")]
    public void NonCurrentReportsCannotSupplyCurrentCardValues(string state)
    {
        var reading = new BudgetReading(state == "expired" ? Now.AddMinutes(-6) : state == "future" ? Now.AddMinutes(1) : Now,
            [Window("window", 0)], Available: state != "unavailable", FieldPresenceVerified: state != "unverified");
        var display = AllowanceDisplay.At(new(reading, state == "pending", state == "cancelled"), Now, TimeSpan.FromMinutes(5));
        Assert.False(display.Valid);
    }

    [Fact]
    public void TaskDerivationRequiresOneExplicitTaskAcrossAllObservedSessions()
    {
        PresenceWorkspace Project(string? secondTask)
        {
            var first = new SceneEvent(1, "observed-one", Now, "workspace", "session-one", HarnessId.Copilot,
                SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { Task = new { id = "task-a" } }));
            var second = first with { Seq = 2, SourceId = "observed-two", Session = "session-two", Payload = secondTask is null
                ? JsonSerializer.SerializeToElement(new { }) : JsonSerializer.SerializeToElement(new { Task = new { id = secondTask } }) };
            var document = ReplayDocument.FromRecordedEvents([Record(first), Record(second)]);
            return PresenceProjection.Create(document, document.At(2), null, null, Now).Workspace;
        }
        Assert.Equal("task-a", Project("task-a").Task);
        Assert.Null(Project("task-b").Task); Assert.Null(Project(null).Task);
    }

    [Fact]
    public void EnteredBalancesUseOnlyAppliedSettingsAtTheFenceAndPreserveExplicitClear()
    {
        var records = ReplayTests.Story().Events.Select(e => Record(e)).Concat(new[]
        {
            Entry(22, "weekly", 2, "not-reported"), Entry(23, "weekly", null, "not-reported"),
            Entry(24, "fable", 99, "non-expiring", ProjectionDisposition.RawOnly)
        }).ToArray();
        var document = ReplayDocument.FromRecordedEvents(records);
        Assert.Empty(PresenceProjection.Create(document, document.At(21), null, null, Now).EnteredResets);
        var entered = Assert.Single(PresenceProjection.Create(document, document.At(22), null, null, Now).EnteredResets);
        Assert.Equal(2, entered.Count); Assert.Equal("not-reported", entered.Expiry); Assert.Equal(Now.AddSeconds(22), entered.EnteredAt);
        var cleared = Assert.Single(PresenceProjection.Create(document, document.At(24), null, null, Now).EnteredResets);
        Assert.Null(cleared.Count); Assert.Equal(23, cleared.Sequence);
    }

    [AvaloniaFact]
    public void UnchangedPresenceClockTicksRetainFocusedControlsAndNavigation()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            Click(window, "PresenceViewButton");
            var selected = controller.Selection; var sequence = controller.Scene.Seq;
            var card = Find<Button>(window, "PresenceHarnessCodex");
            var open = Find<Button>(window, "OpenPresenceWorkspace");
            Assert.True(card.Focus()); Assert.True(card.IsFocused);

            window.TickAllowanceClock(Now); Settle();
            window.TickAllowanceClock(Now.AddSeconds(1)); Settle();

            Assert.Same(card, Find<Button>(window, "PresenceHarnessCodex"));
            Assert.Same(open, Find<Button>(window, "OpenPresenceWorkspace"));
            Assert.True(card.IsFocused);
            Assert.Equal(selected, controller.Selection); Assert.Equal(sequence, controller.Scene.Seq);
            Assert.Equal(ReplayView.Presence, controller.View);

            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Settle();
            Assert.Equal("Codex", PresenceHeading(window));
            Assert.True(Find<Button>(window, "PresenceHarnessCodex").IsFocused);
            window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            window.KeyRelease(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            Settle();
            Assert.True(Find<Button>(window, "OpenPresenceWorkspace").IsFocused);
            Assert.Equal(selected, controller.Selection); Assert.Equal(sequence, controller.Scene.Seq);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CardsNeverSelectCollidingLedgerIdsAndOpenRestoresExactSelectionClockAndReadOnlyHistory()
    {
        // Windows' window rules on every system (issue 4): this test presses Ctrl and names Windows' shortcuts; a Mac uses Cmd.
        using var windows = WindowPlatform.UseForTests(WindowPlatform.For(Constellate.Shared.SystemKind.Windows));
        var events = ReplayTests.Story().Events.Take(14).ToArray();
        var candidate = events[^1]; var payload = System.Text.Json.Nodes.JsonNode.Parse(candidate.Payload.GetRawText())!;
        payload["Revision"]!["id"] = "Codex";
        events[^1] = candidate with { Payload = JsonSerializer.SerializeToElement(payload) };
        var controller = new ReplayController(ReplayDocument.FromAuthoredEvents(events)); controller.Connect("Controlled connected presentation");
        controller.Select("Codex", InspectorTab.Conversation); Assert.True(controller.CanCompose);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            window.KeyPress(Key.D1, RawInputModifiers.Control, PhysicalKey.None, "1"); Settle(); Assert.Equal(ReplayView.Presence, controller.View);
            Assert.Equal("Codex", controller.Selection); Assert.Equal(ReplaySelectionKind.LedgerItem, controller.SelectionKind);
            Assert.Null(controller.ComposerCandidate); Assert.Null(controller.ComposerTarget); Assert.False(controller.CanCompose);
            PointerClick(window, Find<Button>(window, "PresenceHarnessCodex"));
            Assert.Equal("Codex", controller.Selection); Assert.Equal(InspectorTab.Conversation, controller.Tab); Assert.Equal(14, controller.Scene.Seq);
            Assert.Contains("PRESENCE · READ-ONLY", Labels(window)); Assert.False(Find<Button>(window, "SendButton").IsEnabled);
            Assert.Empty(Named<Button>(window, "StartTaskButton"));
            Save(window, "presence-CONTROLLED-HEADLESS-unknown.png");
            PointerClick(window, Find<Button>(window, "OpenPresenceWorkspace")); Assert.Equal(ReplayView.Workspace, controller.View);
            Assert.Equal("Codex", controller.Selection); Assert.Equal(14, controller.Scene.Seq); Assert.True(controller.CanCompose);
            controller.Seek(13); Click(window, "PresenceViewButton"); Click(window, "OpenPresenceWorkspace");
            Assert.Equal(13, controller.Scene.Seq); Assert.False(controller.FollowingLive); Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task PresenceAccountPickerKeepsItsTypedHeadingAndReportContextCoherent()
    {
        await using var fixture = await Fixture.Open(); var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Click(window, "PresenceViewButton"); Click(window, "PresenceHarnessClaudeCode");
            Assert.Equal("Claude Code", PresenceHeading(window));
            Find<ComboBox>(window, "AllowanceSourceSelector").SelectedIndex = 2; Settle();
            Assert.Equal("Codex", PresenceHeading(window));
            Click(window, "RefreshAllowanceButton"); await window.ActionCompletion; Settle();
            Assert.Equal(new[] { HarnessId.Codex }, fixture.AccountCalls);
            Click(window, "OpenPresenceWorkspace"); Click(window, "PresenceViewButton");
            Assert.Equal("Codex", PresenceHeading(window));
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task DetachedEntryControlsCannotChangeTheRetainedDraftWhilePresenceIsOpen()
    {
        await using var fixture = await Fixture.Open(); var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Find<Expander>(window, "EnteredResetBalances").IsExpanded = true; Settle();
            Find<ComboBox>(window, "EnteredResetKind").SelectedIndex = 1;
            Find<ComboBox>(window, "EnteredResetExpiry").SelectedIndex = 1; Settle();
            var count = Find<TextBox>(window, "EnteredResetCountInput"); var date = Find<TextBox>(window, "EnteredResetDateInput");
            var kind = Find<ComboBox>(window, "EnteredResetKind"); var expiry = Find<ComboBox>(window, "EnteredResetExpiry");
            count.Text = "7"; date.Text = "2026-12-01T12:00:00+01:00";
            var canonical = Canonical(fixture.Owner); Click(window, "PresenceViewButton");
            count.Text = "999"; date.Text = "detached editor changed"; kind.SelectedIndex = 2; expiry.SelectedIndex = 2; Settle();
            Click(window, "OpenPresenceWorkspace");
            Assert.Equal("7", Find<TextBox>(window, "EnteredResetCountInput").Text);
            Assert.Equal("2026-12-01T12:00:00+01:00", Find<TextBox>(window, "EnteredResetDateInput").Text);
            Assert.Equal(1, Find<ComboBox>(window, "EnteredResetKind").SelectedIndex);
            Assert.Equal(1, Find<ComboBox>(window, "EnteredResetExpiry").SelectedIndex);
            Assert.Equal(canonical, Canonical(fixture.Owner)); Assert.Empty(fixture.AccountCalls);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task DetachedHandoverControlsCannotChangeRetainedSourceOrDirtyConsentFromPresence()
    {
        await using var fixture = await Fixture.Open(handover: true); var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Click(window, "ReviewHandover"); await window.ActionCompletion; Settle();
            var source = Find<ComboBox>(window, "HandoverSource"); var dirty = Find<CheckBox>(window, "HandoverAllowDirty");
            source.SelectedIndex = 1; dirty.IsChecked = true;
            Click(window, "PresenceViewButton");
            source.SelectedIndex = 2; dirty.IsChecked = false; Settle();
            Click(window, "OpenPresenceWorkspace");
            Assert.Equal(1, Find<ComboBox>(window, "HandoverSource").SelectedIndex);
            Assert.True(Find<CheckBox>(window, "HandoverAllowDirty").IsChecked);
            Assert.Equal("Not started", fixture.Owner.HandoverStatus.Stage);
            Assert.DoesNotContain(fixture.Owner.Controller.Document.Events, e => e.Kind == SceneKind.HandoffRequested);
            Assert.Empty(fixture.AccountCalls);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task OwnedPresenceUsesExplicitSourceRefreshAndBlocksStaleWorkflowEditorsWithoutChangingCodingAttachment()
    {
        await using var fixture = await Fixture.Open(); var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            var oldStart = Find<Button>(window, "StartTaskButton");
            Find<Expander>(window, "EnteredResetBalances").IsExpanded = true; Settle();
            var oldSave = Find<Button>(window, "SaveEnteredResetBalance"); var oldClear = Find<Button>(window, "ClearEnteredResetBalance");
            var initial = Canonical(owner); Click(window, "PresenceViewButton");
            Assert.Empty(fixture.AccountCalls); Assert.Equal(4, owner.Controller.Scene.Sessions.Count);
            Assert.Single(Named<Border>(window, "PresenceWorkspaceRow"));
            oldStart.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); oldSave.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); oldClear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(initial, Canonical(owner)); Assert.Empty(fixture.AccountCalls);
            Assert.Empty(Named<Button>(window, "SaveEnteredResetBalance")); Assert.Empty(Named<Button>(window, "StartTaskButton"));
            foreach (var harness in PresenceProjection.SupportedReaders)
            {
                var calls = fixture.AccountCalls.Count;
                Click(window, "PresenceHarness" + harness); Assert.Equal(calls, fixture.AccountCalls.Count);
                Click(window, "RefreshAllowanceButton"); await window.ActionCompletion; Settle();
                Assert.Equal(harness, fixture.AccountCalls.Last());
            }
            Assert.Equal(3, fixture.AccountCalls.Count); Assert.Equal(HarnessId.Copilot, owner.Harness);
            Assert.DoesNotContain(owner.Controller.Scene.Sessions.Values, session => session.Harness is HarnessId.Codex or HarnessId.ClaudeCode);
            Assert.Equal(initial, Canonical(owner)); Assert.Equal(new[] { "create", "record", "prepare" }, fixture.Coding.Calls);
            Click(window, "OpenPresenceWorkspace");
            await owner.SaveResetBalanceAsync(new("weekly", 2, "not-reported", null), Ct); Settle();
            var savedAt = owner.Controller.Scene.Seq; Click(window, "PresenceViewButton"); Click(window, "PresenceHarnessCodex");
            Assert.Contains("Reported resets: 9007199254740993", Labels(window));
            Assert.Equal(4, window.GetLogicalDescendants().OfType<Avalonia.Controls.Shapes.Path>().Count(p => p.Name?.StartsWith("PresenceReportedHeart", StringComparison.Ordinal) is true));
            Assert.Contains("Expiry not reported.", Labels(window)); Assert.Contains("Non-expiring (reported).", Labels(window));
            var cards = PresenceProjection.SupportedReaders.Select(h => Find<Button>(window, "PresenceHarness" + h)).ToArray();
            Assert.All(cards, card => Assert.Equal(cards[0].TranslatePoint(default, window)!.Value.Y, card.TranslatePoint(default, window)!.Value.Y, 3));
            Assert.True(Find<Button>(window, "OpenPresenceWorkspace").TranslatePoint(default, window)!.Value.Y + 35 < window.Height - 64);
            Save(window, "presence-CONTROLLED-HEADLESS-current.png");
            var retained = owner.AllowanceFor(HarnessId.Codex).Report;
            owner.Controller.FeedUnavailable("Controlled ledger connection unavailable");
            // Synchronous UI publication: an automatic reader cannot erase this admission boundary before the assertions.
            Assert.Contains("Reported resets: 9007199254740993", Labels(window));
            var pausedRefresh = Find<Button>(window, "RefreshAllowanceButton"); Assert.False(pausedRefresh.IsEnabled);
            pausedRefresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Assert.Equal(3, fixture.AccountCalls.Count);
            Assert.Same(retained, owner.AllowanceFor(HarnessId.Codex).Report);
            Assert.True(await owner.Ledger.RefreshAsync(Ct)); Settle();
            var oldRefresh = Find<Button>(window, "RefreshAllowanceButton");
            window.TickAllowanceClock(DateTimeOffset.UtcNow.AddMinutes(6));
            Assert.DoesNotContain(Labels(window), text => text == "Reported resets: 9007199254740993");
            Click(window, "OpenPresenceWorkspace"); await owner.SaveResetBalanceAsync(new("weekly", null, "not-reported", null), Ct); Settle();
            Click(window, "PresenceViewButton"); owner.Controller.Seek(savedAt); Settle();
            Assert.Empty(Named<Grid>(window, "PresenceGaugeFillCodex"));
            Assert.DoesNotContain(Labels(window), text => text.StartsWith("Reported resets: 9007199254740993", StringComparison.Ordinal));
            Assert.Contains("Weekly resets: 2", Labels(window));
            oldRefresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); Assert.Equal(3, fixture.AccountCalls.Count);
            Save(window, "presence-CONTROLLED-HEADLESS-history.png");
            Click(window, "OpenPresenceWorkspace"); Assert.Equal(savedAt, owner.Controller.Scene.Seq); Assert.False(owner.Controller.FollowingLive);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    private static RecordedEvent Record(SceneEvent e, ProjectionDisposition projection = ProjectionDisposition.Applied) =>
        new(e, new("controlled-receipt-" + e.Seq, e.Workspace, e.SourceId, e.Seq), new(projection, ExportStatus.NotApplicable, false));
    private static RecordedEvent Entry(long seq, string kind, long? count, string expiry, ProjectionDisposition projection = ProjectionDisposition.Applied) =>
        Record(new(seq, "controlled-entry-" + seq, Now.AddSeconds(seq), "checkpoint-lab", null, HarnessId.ClaudeCode, SceneKind.SettingsChanged,
            Observed.Observed, JsonSerializer.SerializeToElement(new { resetBalanceProtocol = "claude-user-reset-v1", ResetBalance = new
            { kind, count, expiry, expiresAt = (DateTimeOffset?)null, basis = "user-entered", enteredAt = Now.AddSeconds(seq) } })), projection);
    private static BudgetWindow Window(string key, double? remaining) => new(key, null, null, remaining, Now.AddHours(1), null, null, null, null);
    private static string Canonical(LiveWorkspaceSession owner) => JsonSerializer.Serialize(owner.Controller.Document.Records, SceneEventJson.Options);
    private static IEnumerable<T> Named<T>(Window window, string name) where T : Control => window.GetLogicalDescendants().OfType<T>().Where(c => c.Name == name);
    private static T Find<T>(Window window, string name) where T : Control => Assert.Single(Named<T>(window, name));
    private static string[] Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").ToArray();
    private static string? PresenceHeading(Window window) => window.GetLogicalDescendants().OfType<StackPanel>()
        .Single(panel => panel.Children.OfType<TextBlock>().Any(t => t.Text == "PRESENCE · READ-ONLY"))
        .Children.OfType<TextBlock>().ElementAt(1).Text;
    private static void Click(Window window, string name) { Find<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void PointerClick(Window window, Button button)
    {
        var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
        window.MouseMove(point); window.MouseDown(point, MouseButton.Left); window.MouseUp(point, MouseButton.Left); Settle();
    }
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static void Save(Window window, string name)
    {
        Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly LiveWorkspaceTests.Paths paths = new(shortPath: true);
        internal LiveWorkspaceSession Owner { get; private set; } = null!;
        internal LiveWorkspaceTests.ControlledCoding Coding { get; private set; } = null!;
        internal List<HarnessId> AccountCalls { get; } = [];
        internal static async Task<Fixture> Open(bool handover = false)
        {
            var fixture = new Fixture();
            try
            {
                fixture.Owner = await LiveWorkspaceSession.OpenAsync(fixture.paths.Options with
                    { ClaudeAllowanceExecutablePath = fixture.paths.Options.DotnetPath, CodexAllowanceExecutablePath = fixture.paths.Options.DotnetPath,
                        AllowanceStateRoot = Path.Combine(fixture.paths.Root, "account-state"),
                        HandoverClaudeExecutablePath = handover ? fixture.paths.Options.DotnetPath : null },
                    action => Dispatcher.UIThread.Post(action), inputs => fixture.Coding = new(inputs), Ct,
                    accountAllowanceReader: (source, _, _) =>
                    {
                        fixture.AccountCalls.Add(source); var now = DateTimeOffset.UtcNow;
                        var reading = new BudgetReading(now, [Window("short", 82), Window("weekly", 31)], "Controlled " + source + " account report", FieldPresenceVerified: true);
                        return Task.FromResult(source == HarnessId.Codex ? new AllowanceReport(reading, Codex: new(reading)
                        { OrdinaryUsageAllowed = false, ResetCreditsReported = true, ResetCredits = new(9_007_199_254_740_993L, true,
                            [new("known-null", "type", "available", 1, true, null, null, null), new("omitted", "type", "available", 1, false, null, null, null)]) }) : new(reading));
                    });
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        public async ValueTask DisposeAsync()
        {
            try
            {
                if (Owner is not null)
                {
                    var pid = Owner.ProcessId; await Owner.DisposeAsync();
                    Assert.Equal(4, Coding.CloseReceipts.Count);
                    Assert.Throws<ArgumentException>(() => { using var absent = Process.GetProcessById(pid); });
                }
            }
            finally { paths.Dispose(); }
        }
    }
}
