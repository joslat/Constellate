using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit;

namespace Constellate.App.Tests;

public sealed class EnteredResetBalanceTests
{
    [Fact]
    public void CanonicalAppliedSequenceWinsPerKindAndClearNeverOverlaysEarlierHistory()
    {
        var records = Records(); var document = ReplayDocument.FromRecordedEvents(records);
        Assert.Empty(EnteredResetBalances.At(document, 0));
        Assert.Equal(2, EnteredResetBalances.At(document, 1)["weekly"].Count);
        Assert.Equal(0, EnteredResetBalances.At(document, 2)["five-hour"].Count);
        Assert.Equal(5, EnteredResetBalances.At(document, 3)["weekly"].Count); // Older enteredAt, later canonical Seq.
        Assert.Null(EnteredResetBalances.At(document, 4)["weekly"].Count);
        var last = EnteredResetBalances.At(document, 6);
        Assert.Equal(0, last["five-hour"].Count); // Raw-only 99 cannot replace the applied zero.
        Assert.Equal(long.MaxValue, last["fable"].Count); Assert.Equal("non-expiring", last["fable"].Expiry);
        Assert.Equal("not-reported", last["weekly"].Expiry); Assert.Equal(4, last["weekly"].Sequence);
        Assert.Empty(EnteredResetBalances.At(ReplayDocument.FromAuthoredEvents(records.Select(record => record.Event)), 6));
    }

    [AvaloniaFact]
    public async Task RecordedBalancesStayReadonlyAndKeepExactCountZeroBasisAndPastExpiry()
    {
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(Records())); controller.Seek(6);
        var window = App.CreateWindow(controller); window.Height = 1600; window.Show(); Settle();
        try
        {
            Expand(window);
            Assert.Equal(long.MaxValue.ToString(), Find<TextBlock>(window, "EnteredResetCountFable").Text);
            Assert.Equal(4, Named<Avalonia.Controls.Shapes.Path>(window, "EnteredResetFableHeart").Count());
            Assert.Equal("0", Find<TextBlock>(window, "EnteredResetCountFiveHour").Text);
            Assert.Single(Named<Avalonia.Controls.Shapes.Line>(window, "EnteredResetStrikeFiveHour"));
            Assert.Contains(Labels(window), text => text.Contains("Entered by you", StringComparison.Ordinal));
            Assert.Contains(Labels(window), text => text.Contains("past date; saved count is unchanged", StringComparison.Ordinal));
            Assert.Empty(Named<Button>(window, "SaveEnteredResetBalance")); Assert.Empty(Named<TextBox>(window, "EnteredResetCountInput"));
            Capture(window, "f9-recorded-balances-controlled-headless.png");
            controller.Seek(1); Settle(); Assert.Equal("2", Find<TextBlock>(window, "EnteredResetCountWeekly").Text);
            Assert.Empty(Named<TextBlock>(window, "EnteredResetCountFable"));
            controller.Seek(3); Settle(); Assert.Equal("5", Find<TextBlock>(window, "EnteredResetCountWeekly").Text);
            controller.Seek(4); Settle(); Assert.Empty(Named<TextBlock>(window, "EnteredResetCountWeekly"));
            Assert.Contains("Not reported · entry cleared.", Labels(window));
            controller.Seek(0); Settle(); Assert.Empty(Named<TextBlock>(window, "EnteredResetCountWeekly"));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task ExplicitSaveAndClearUseRealHostRefreshWhileDraftsHistoryAndBorrowedViewsCannotWrite()
    {
        await using var fixture = await Fixture.Open();
        var owner = fixture.Owner; var controller = owner.Controller;
        var window = App.CreateLiveWindow(owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            var initial = controller.Document.Records.Count; var sessions = controller.Scene.Sessions.Keys.ToArray();
            Expand(window); Draft(window, 1, "2");
            controller.SetView(ReplayView.Memory); controller.SetView(ReplayView.Workspace); Settle();
            Assert.Equal(initial, controller.Document.Records.Count); Assert.Empty(EnteredResetBalances.At(controller.Document, controller.Scene.Seq));
            Find<TextBox>(window, "EnteredResetCountInput").Text = "-1"; Click(window, "SaveEnteredResetBalance");
            Assert.Equal(initial, controller.Document.Records.Count); Assert.Contains("Enter a nonnegative whole count within Int64 range.", Labels(window));
            Draft(window, 1, "2"); await Save(window); var first = controller.Scene.Seq;
            Assert.Equal("2", Find<TextBlock>(window, "EnteredResetCountWeekly").Text);
            Draft(window, 0, "0", 1, "2020-01-01T00:00:00"); Click(window, "SaveEnteredResetBalance");
            Assert.Equal(first, controller.Scene.Seq); Assert.Contains("Enter an ISO date and time with an explicit UTC offset.", Labels(window));
            Draft(window, 0, "0", 1, "2020-01-01T00:00:00+01:00"); await Save(window);
            Draft(window, 2, long.MaxValue.ToString(), 2); await Save(window);
            Assert.Equal(long.MaxValue.ToString(), Find<TextBlock>(window, "EnteredResetCountFable").Text);
            Draft(window, 1, "5"); await Save(window); var edited = controller.Scene.Seq;
            Capture(window, "f9-owned-entry-controlled-headless.png");
            var oldSave = Find<Button>(window, "SaveEnteredResetBalance");
            controller.Seek(first); Settle(); Assert.Equal("2", Find<TextBlock>(window, "EnteredResetCountWeekly").Text);
            Assert.Empty(Named<Button>(window, "SaveEnteredResetBalance")); oldSave.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            await Assert.ThrowsAsync<InvalidOperationException>(() => owner.SaveResetBalanceAsync(new("weekly", 99, "not-reported", null), TestContext.Current.CancellationToken));
            Assert.Equal(edited, controller.Document.LastSequence);
            controller.ReturnToLive(); Settle(); Assert.Equal("5", Find<TextBlock>(window, "EnteredResetCountWeekly").Text);
            Draft(window, 1, "not a count", 1, "invalid"); Click(window, "ClearEnteredResetBalance"); await window.ActionCompletion; Settle();
            var cleared = controller.Scene.Seq; Assert.Empty(Named<TextBlock>(window, "EnteredResetCountWeekly"));
            controller.Seek(edited); Settle(); Assert.Equal("5", Find<TextBlock>(window, "EnteredResetCountWeekly").Text);
            controller.Seek(cleared); Settle(); Assert.Empty(Named<TextBlock>(window, "EnteredResetCountWeekly"));
            controller.ReturnToLive(); Settle();
            var added = controller.Document.Records.Skip(initial).ToArray(); Assert.Equal(5, added.Length);
            Assert.All(added, record => { Assert.Equal(SceneKind.SettingsChanged, record.Event.Kind); Assert.Equal(ProjectionDisposition.Applied, record.Metadata.Projection); Assert.Null(record.Event.Session); });
            Assert.Equal(sessions, controller.Scene.Sessions.Keys); Assert.Empty(controller.Scene.Words);
            var borrowed = App.CreateConnectedWindow(owner.Ledger); borrowed.Show(); Settle();
            try { Expand(borrowed); Assert.Empty(Named<Button>(borrowed, "SaveEnteredResetBalance")); Assert.Equal("0", Find<TextBlock>(borrowed, "EnteredResetCountFiveHour").Text); }
            finally { borrowed.Close(); await borrowed.ConnectionShutdown; }
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task FailedSaveRetainsOneImmutableAttemptAndExplicitRetryIgnoresChangedDraft()
    {
        var attempts = new List<ClaudeResetBalanceAttempt>();
        await using var fixture = await Fixture.Open((_, attempt, _) => { attempts.Add(attempt); throw new IOException("controlled uncertain save"); });
        var owner = fixture.Owner; var initial = owner.Controller.Document.LastSequence;
        var window = App.CreateLiveWindow(owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            Expand(window); Draft(window, 1, "2"); Assert.Empty(attempts); await Save(window);
            Assert.False(owner.ResetBalanceMutation.Pending); Assert.NotNull(owner.ResetBalanceMutation.Unconfirmed);
            var original = Assert.Single(attempts); Assert.Equal("weekly", original.Input.Kind); Assert.Equal(2, original.Input.Count);
            Assert.False(Find<TextBox>(window, "EnteredResetCountInput").IsEnabled);
            Assert.False(Find<Button>(window, "SaveEnteredResetBalance").IsEnabled); Assert.False(Find<Button>(window, "ClearEnteredResetBalance").IsEnabled);
            Draft(window, 2, "7", 2); Assert.Single(attempts); Click(window, "SaveEnteredResetBalance"); Click(window, "ClearEnteredResetBalance"); Assert.Single(attempts);
            Click(window, "RetryEnteredResetBalance"); await window.ActionCompletion; Settle();
            Assert.Equal(2, attempts.Count); Assert.Same(original, attempts[1]); Assert.Equal(original.EnteredAt, attempts[1].EnteredAt); Assert.Equal(original.SourceId, attempts[1].SourceId);
            Assert.Equal(initial, owner.Controller.Document.LastSequence); Assert.Empty(EnteredResetBalances.At(owner.Controller.Document, initial));
            Capture(window, "f9-uncertain-retry-controlled-headless.png");
            Assert.Same(original, owner.ResetBalanceMutation.Unconfirmed);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [Fact]
    public async Task UncertainAttemptRejectsChangedInputAndClearUntilOriginalAcknowledgement()
    {
        var attempts = new List<ClaudeResetBalanceAttempt>();
        await using var fixture = await Fixture.Open((_, attempt, _) => { attempts.Add(attempt); throw new IOException("controlled uncertain save"); }, action => action());
        Assert.False((await fixture.Owner.SaveResetBalanceAsync(new("weekly", 2, "not-reported", null), TestContext.Current.CancellationToken)).Saved);
        var retained = Assert.Single(attempts);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Owner.SaveResetBalanceAsync(new("fable", 7, "non-expiring", null), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Owner.SaveResetBalanceAsync(new("weekly", null, "not-reported", null), TestContext.Current.CancellationToken));
        Assert.Single(attempts); Assert.Same(retained, fixture.Owner.ResetBalanceMutation.Unconfirmed);
        Assert.False((await fixture.Owner.RetryResetBalanceAsync(TestContext.Current.CancellationToken)).Saved);
        Assert.Equal(2, attempts.Count); Assert.Same(retained, attempts[1]);
    }

    [Fact]
    public async Task ReaderExceptionAfterCallerCancellationCannotPublishSaveSuccessAndOriginalCanBeRetried()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = new List<ClaudeResetBalanceAttempt>();
        await using var fixture = await Fixture.Open(async (_, attempt, _) =>
        {
            Assert.Null(SynchronizationContext.Current);
            attempts.Add(attempt); entered.TrySetResult(); await release.Task.ConfigureAwait(false); throw new IOException("controlled throw after cancellation");
        }, action => action());
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var original = fixture.Owner.SaveResetBalanceAsync(new("weekly", 2, "not-reported", null), caller.Token);
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken); caller.Cancel(); release.TrySetResult();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
            var state = fixture.Owner.ResetBalanceMutation; Assert.True(state.Cancelled); Assert.False(state.Pending); Assert.NotNull(state.Unconfirmed);
            Assert.DoesNotContain("was saved", state.Message!); Assert.Empty(EnteredResetBalances.At(fixture.Owner.Controller.Document, fixture.Owner.Controller.Scene.Seq));
            Assert.False((await fixture.Owner.RetryResetBalanceAsync(TestContext.Current.CancellationToken)).Saved); Assert.Equal(2, attempts.Count); Assert.Same(attempts[0], attempts[1]);
        }
        finally { release.TrySetResult(); try { await original; } catch (OperationCanceledException) { } }
    }

    [Fact]
    public async Task OwnerClosureWaitsForOriginalMutationAndCannotAnnounceLateSuccess()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Fixture.Open(async (_, _, ct) =>
        {
            using var registration = ct.Register(() => cancelled.TrySetResult()); entered.TrySetResult();
            await release.Task.ConfigureAwait(false); throw new IOException("controlled close settlement");
        }, action => action());
        var original = fixture.Owner.SaveResetBalanceAsync(new("weekly", 2, "not-reported", null), TestContext.Current.CancellationToken);
        Task close = Task.CompletedTask;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            close = fixture.Owner.DisposeAsync().AsTask(); await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.False(close.IsCompleted); Assert.Equal(0, fixture.Coding.Closes);
            release.TrySetResult(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original); await close;
            Assert.True(fixture.Owner.ResetBalanceMutation.Cancelled); Assert.NotNull(fixture.Owner.ResetBalanceMutation.Unconfirmed); Assert.Equal(1, fixture.Coding.Closes);
        }
        finally { release.TrySetResult(); try { await original; } catch (OperationCanceledException) { } await close; }
    }

    [AvaloniaFact]
    public async Task HeldSaveKeepsDispatcherResponsiveAndWindowCloseJoinsOriginalWithoutUiPublication()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Fixture.Open(async (_, _, ct) =>
        {
            Assert.False(Dispatcher.UIThread.CheckAccess()); Assert.Null(SynchronizationContext.Current);
            using var registration = ct.Register(() => cancelled.TrySetResult()); entered.TrySetResult();
            await release.Task.ConfigureAwait(false); throw new IOException("controlled window settlement");
        });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Expand(window); Draft(window, 1, "2"); Click(window, "SaveEnteredResetBalance");
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.False(window.ActionCompletion.IsCompleted); Assert.False(Find<TextBox>(window, "EnteredResetCountInput").IsEnabled);
            var pulse = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Dispatcher.UIThread.Post(() => pulse.TrySetResult()); Settle(); Assert.True(pulse.Task.IsCompletedSuccessfully);
            window.Close(); await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.False(window.ConnectionShutdown.IsCompleted); release.TrySetResult(); await window.ConnectionShutdown;
            Assert.True(fixture.Owner.ResetBalanceMutation.Cancelled); Assert.NotNull(fixture.Owner.ResetBalanceMutation.Unconfirmed);
            Assert.DoesNotContain("was saved", fixture.Owner.ResetBalanceMutation.Message!);
        }
        finally { release.TrySetResult(); window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task ActualCommittedEntryWithLostAcknowledgementRetriesSameReceiptBeforeUnlockingEditor()
    {
        var attempts = new List<ClaudeResetBalanceAttempt>(); var receipts = new List<RecordedEvent>();
        await using var fixture = await Fixture.Open(async (service, attempt, ct) =>
        {
            attempts.Add(attempt); var saved = await service.SaveAsync(attempt, ct).ConfigureAwait(false); receipts.Add(saved);
            if (attempts.Count == 1) throw new IOException("controlled acknowledgement loss after actual commit");
            return saved;
        });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Expand(window); Draft(window, 1, "2"); await Save(window);
            Assert.NotNull(fixture.Owner.ResetBalanceMutation.Unconfirmed); Assert.Single(receipts);
            Assert.False(Find<Button>(window, "SaveEnteredResetBalance").IsEnabled); Assert.False(Find<Button>(window, "ClearEnteredResetBalance").IsEnabled);
            Click(window, "RetryEnteredResetBalance"); await window.ActionCompletion; Settle();
            Assert.Equal(2, attempts.Count); Assert.Same(attempts[0], attempts[1]); Assert.Equal(receipts[0].Receipt, receipts[1].Receipt);
            Assert.Null(fixture.Owner.ResetBalanceMutation.Unconfirmed); Assert.False(fixture.Owner.ResetBalanceMutation.Cancelled);
            Assert.True(Find<TextBox>(window, "EnteredResetCountInput").IsEnabled); Assert.True(Find<Button>(window, "ClearEnteredResetBalance").IsEnabled);
            Assert.Equal("2", Find<TextBlock>(window, "EnteredResetCountWeekly").Text);
            Assert.Single(fixture.Owner.Controller.Document.Records, record => record.Event.SourceId == attempts[0].SourceId);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    private static RecordedEvent[] Records() =>
    [
        Record(1, "weekly", 2, "not-reported"), Record(2, "five-hour", 0, "at"),
        Record(3, "weekly", 5, "non-expiring", entered: DateTimeOffset.UnixEpoch), Record(4, "weekly", null, "not-reported"),
        Record(5, "fable", long.MaxValue, "non-expiring"), Record(6, "five-hour", 99, "not-reported", projection: ProjectionDisposition.RawOnly)
    ];
    private static RecordedEvent Record(long seq, string kind, long? count, string expiry, DateTimeOffset? entered = null, ProjectionDisposition projection = ProjectionDisposition.Applied)
    {
        var at = entered ?? new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.FromHours(1)).AddMinutes(seq);
        var observed = new SceneEvent(seq, "controlled-entry-" + seq, at, "workspace", null, HarnessId.ClaudeCode, SceneKind.SettingsChanged, Observed.Observed,
            JsonSerializer.SerializeToElement(new { resetBalanceProtocol = "claude-user-reset-v1", ResetBalance = new { kind, count, expiry,
                expiresAt = expiry == "at" ? DateTimeOffset.UnixEpoch : (DateTimeOffset?)null, basis = "user-entered", enteredAt = at } }));
        return new(observed, new("controlled-receipt-" + seq, observed.Workspace, observed.SourceId, seq), new(projection, ExportStatus.NotApplicable, false));
    }
    private static void Expand(Window window) { Find<Expander>(window, "EnteredResetBalances").IsExpanded = true; Settle(); }
    private static void Draft(Window window, int kind, string count, int expiry = 0, string date = "")
    {
        Find<ComboBox>(window, "EnteredResetKind").SelectedIndex = kind;
        Find<TextBox>(window, "EnteredResetCountInput").Text = count;
        Find<ComboBox>(window, "EnteredResetExpiry").SelectedIndex = expiry; Settle();
        Find<TextBox>(window, "EnteredResetDateInput").Text = date; Settle();
    }
    private static async Task Save(MainWindow window) { Click(window, "SaveEnteredResetBalance"); await window.ActionCompletion; Settle(); }
    private static void Click(Window window, string name) { Find<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static IEnumerable<T> Named<T>(Window window, string prefix) where T : Control => window.GetLogicalDescendants().OfType<T>().Where(control => control.Name?.StartsWith(prefix, StringComparison.Ordinal) is true);
    private static T Find<T>(Window window, string name) where T : Control => Named<T>(window, name).Single(control => control.Name == name);
    private static string[] Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text ?? "").ToArray();
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static void Capture(Window window, string name)
    {
        var original = (Control)window.Content!; window.Content = null; var wrapper = new Grid { RowDefinitions = new RowDefinitions("30,*") };
        wrapper.Children.Add(new TextBlock { Text = "F9 · CONTROLLED HEADLESS · CONTROLLED USER ENTRY · NO VENDOR READ", Foreground = Brushes.White, Margin = new Thickness(12, 4) });
        Grid.SetRow(original, 1); wrapper.Children.Add(original); window.Content = wrapper;
        try { Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame); var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory); frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); }
        finally { window.Content = null; wrapper.Children.Remove(original); Grid.SetRow(original, 0); window.Content = original; Settle(); }
    }
    private sealed class Fixture : IAsyncDisposable
    {
        private readonly LiveWorkspaceTests.Paths paths = new(shortPath: true);
        internal LiveWorkspaceSession Owner { get; private set; } = null!;
        internal LiveWorkspaceTests.ControlledCoding Coding { get; private set; } = null!;
        internal static async Task<Fixture> Open(Func<EnteredResetBalanceService, ClaudeResetBalanceAttempt, CancellationToken, Task<RecordedEvent>>? saver = null, Action<Action>? dispatch = null)
        {
            var fixture = new Fixture();
            try
            {
                fixture.Owner = await LiveWorkspaceSession.OpenAsync(fixture.paths.Options, dispatch ?? (action => Dispatcher.UIThread.Post(action)),
                    inputs => fixture.Coding = new(inputs), TestContext.Current.CancellationToken, resetBalanceSaver: saver);
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        public async ValueTask DisposeAsync() { try { if (Owner is not null) await Owner.DisposeAsync(); } finally { paths.Dispose(); } }
    }
}
