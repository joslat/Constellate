using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Budget;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class AllowanceTests
{
    [AvaloniaFact]
    public async Task OwnedLiveScopeOffersDeliberateAllowanceRefreshWithoutChangingTheLedger()
    {
        var calls = 0;
        await using var fixture = await Case.Open((_, _) => { calls++; return Task.FromResult(Reported()); });
        var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            var before = owner.Controller.Document.Records.Select(item => SceneEventJson.Serialize(item.Event)).ToArray();
            var chip = Find<Button>(window, "AllowanceChip");
            Assert.Contains("not reported", Text(chip), StringComparison.OrdinalIgnoreCase);
            chip.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.True(Find<Button>(window, "RefreshAllowanceButton").IsEnabled);
            Assert.Contains(Labels(window), label => label.Contains("match to coding account is unverified", StringComparison.Ordinal));
            Assert.Equal(before, owner.Controller.Document.Records.Select(item => SceneEventJson.Serialize(item.Event)));
            owner.Controller.SetView(ReplayView.Timeline); owner.Controller.SetView(ReplayView.Memory);
            Assert.True(await owner.RefreshAsync(TestContext.Current.CancellationToken)); Settle();
            Assert.Equal(0, calls);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task ExplicitRefreshShowsLiteralAllWindowValuesAsAnUnsplitAccountReport()
    {
        var reading = Reported() with { Windows = [Window(), Window() with { Key = "unlimited-other", Unlimited = true, EntitlementRequests = -1 } ] };
        var calls = 0;
        await using var fixture = await Case.Open((_, _) => { calls++; return Task.FromResult(reading); });
        var owner = fixture.Owner;
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); var before = Events(owner);
            await ClickRefresh(window);
            Assert.Equal(1, calls);
            Assert.Contains("37.5% used", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.Contains("reset —", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.Equal(24, Find<Avalonia.Controls.Shapes.Rectangle>(window, "AccountTotalFill").Width);
            Assert.Contains("unlimited-other", Labels(window)); Assert.Contains("bucket-observed", Labels(window));
            Assert.Contains(Labels(window), text => text.Contains("9007199254740993", StringComparison.Ordinal));
            Assert.Contains(Labels(window), text => text.Contains("Used before this session: not reported. Added by this session: not reported.", StringComparison.Ordinal));
            Assert.Contains(Labels(window), text => text.Contains("Usable reset: not reported.", StringComparison.Ordinal));
            Assert.Contains(Labels(window), text => text == "Source: Copilot account.getQuota");
            Assert.Contains(Labels(window), text => text.StartsWith("Acquired: ", StringComparison.Ordinal));
            AssertPlainAllowancePane(window);
            Assert.Equal(before, Events(owner)); Assert.Equal(BaselineGenerationState.NotStarted, owner.BaselineStatus.State);
            Capture(window, "f4-account-headless-controlled.png");
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData(62.5)]
    public async Task MissingWindowFieldsAreReportedIndependentlyWithoutInventingCountsOrFlags(double? remaining)
    {
        var reading = Reported() with { Windows = [new("percent-only", null, null, remaining, null, null, null, null, null)] };
        await using var fixture = await Case.Open((_, _) => Task.FromResult(reading));
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); var before = Events(fixture.Owner); await ClickRefresh(window);
            Assert.Contains("Reported remaining: " + (remaining is null ? "not reported" : "62.5%") +
                " · entitlementRequests: not reported · usedRequests: not reported", Labels(window));
            Assert.Contains("Unlimited: not reported · overage: not reported.", Labels(window));
            Assert.Contains("Overage allowed: not reported · usage allowed when exhausted: not reported.", Labels(window));
            Assert.Contains(Labels(window), text => text.StartsWith("Source reset date: not reported", StringComparison.Ordinal));
            Assert.Contains(remaining is null ? "not reported" : "37.5% used", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.Equal(remaining is null ? 0 : 1, Named<Avalonia.Controls.Shapes.Rectangle>(window, "AccountTotalFill").Count());
            Assert.Equal(before, Events(fixture.Owner));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task LiteralZeroAndFalseWindowFieldsRemainVisible()
    {
        var reading = Reported() with { Windows = [new("literal-zero", 0, 0, 0, null, false, 0, false, false)] };
        await using var fixture = await Case.Open((_, _) => Task.FromResult(reading));
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); var before = Events(fixture.Owner); await ClickRefresh(window);
            Assert.Contains("Reported remaining: 0% · entitlementRequests: 0 · usedRequests: 0", Labels(window));
            Assert.Contains("Unlimited: no · overage: 0.", Labels(window));
            Assert.Contains("Overage allowed: no · usage allowed when exhausted: no.", Labels(window));
            Assert.Contains("100% used", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.Equal(before, Events(fixture.Owner));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaTheory]
    [InlineData("stale", "read expired")]
    [InlineData("future", "not reported")]
    [InlineData("unavailable", "unavailable")]
    [InlineData("unverified", "not reported")]
    [InlineData("unlimited", "not reported")]
    [InlineData("missing", "not reported")]
    public async Task UnknownAcquisitionsHaveNoCurrentNumericMeter(string kind, string label)
    {
        var reading = kind switch
        {
            "stale" => Reported() with { ReadAt = DateTimeOffset.UtcNow.AddMinutes(-6) },
            "future" => Reported() with { ReadAt = DateTimeOffset.UtcNow.AddMinutes(6) },
            "unavailable" => new BudgetReading(DateTimeOffset.UtcNow, [], Available: false),
            "unverified" => Reported() with { FieldPresenceVerified = false },
            "unlimited" => Reported() with { Windows = [Window() with { Unlimited = true }] },
            _ => Reported() with { Windows = [] }
        };
        var calls = 0;
        await using var fixture = await Case.Open((_, _) => { calls++; return Task.FromResult(reading); });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); await ClickRefresh(window);
            var chip = Text(Find<Button>(window, "AllowanceChip")); Assert.Contains(label, chip, StringComparison.Ordinal);
            Assert.DoesNotContain('%', chip); Assert.Empty(Named<Avalonia.Controls.Shapes.Rectangle>(window, "AccountTotalFill"));
            Assert.Equal(1, calls);
            if (kind == "unavailable")
            {
                Assert.Contains("Account usage figures unavailable.", Labels(window));
                AssertPlainAllowancePane(window); Capture(window, "f4-unavailable-headless-controlled.png");
            }
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task LocalExpiryRemovesCurrentNumberWithoutReadingOrChangingCanonicalEvents()
    {
        var reading = Reported(); var calls = 0;
        await using var fixture = await Case.Open((_, _) => { calls++; return Task.FromResult(reading); });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); await ClickRefresh(window); var before = Events(fixture.Owner);
            window.RefreshAllowancePresentation(reading.ReadAt.AddMinutes(6));
            Assert.Contains("read expired", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.Empty(Named<Avalonia.Controls.Shapes.Rectangle>(window, "AccountTotalFill"));
            Assert.Contains(Labels(window), text => text.StartsWith("Acquisition is older than five minutes", StringComparison.Ordinal));
            Assert.Equal(1, calls); Assert.Equal(before, Events(fixture.Owner));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task ExhaustionIsAccountTotalAndNeverAStoppedSessionOrSessionColoredSegment()
    {
        await using var fixture = await Case.Open((_, _) => Task.FromResult(Reported() with { Windows = [Window() with { RemainingPercentage = 0 }] }));
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); var before = Events(fixture.Owner); await ClickRefresh(window);
            Assert.Contains("100% used", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.Equal(Night.Amber, Find<Avalonia.Controls.Shapes.Rectangle>(window, "AccountTotalFill").Fill);
            Assert.Equal(4, fixture.Owner.Controller.Scene.Sessions.Count);
            Assert.DoesNotContain("Out", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.Equal(before, Events(fixture.Owner));
            Capture(window, "f4-exhausted-headless-controlled.png");
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task PendingAndFailedRefreshNeverReuseThePreviousNumberAsCurrent()
    {
        var held = new TaskCompletionSource<BudgetReading>(TaskCreationOptions.RunContinuationsAsynchronously); var calls = 0;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Case.Open((_, _) =>
        {
            if (Interlocked.Increment(ref calls) == 1) return Task.FromResult(Reported());
            entered.TrySetResult(); return held.Task;
        });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); await ClickRefresh(window);
            Assert.Contains("37.5%", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            var refresh = Find<Button>(window, "RefreshAllowanceButton"); refresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            var original = window.ActionCompletion;
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.False(original.IsCompleted); Assert.Contains("reading", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.False(Find<Button>(window, "RefreshAllowanceButton").IsEnabled);
            AssertPlainAllowancePane(window);
            Assert.DoesNotContain('%', Text(Find<Button>(window, "AllowanceChip")));
            refresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Assert.Same(original, window.ActionCompletion); Assert.Equal(2, calls);
            Capture(window, "f4-reading-headless-controlled.png");
            held.SetResult(new(DateTimeOffset.UtcNow, [], Available: false)); await original; Settle();
            Assert.Contains("unavailable", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.DoesNotContain("37.5%", string.Join(" ", Labels(window)), StringComparison.Ordinal);
        }
        finally { held.TrySetResult(new(DateTimeOffset.UtcNow, [], Available: false)); window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task HistoryBorrowedAndReplayDoNotReceiveOwnedAllowanceNumbersOrActions()
    {
        var calls = 0;
        await using var fixture = await Case.Open((_, _) => { calls++; return Task.FromResult(Reported()); });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); await ClickRefresh(window); var oldRefresh = Find<Button>(window, "RefreshAllowanceButton");
            fixture.Owner.Controller.Seek(0); Settle();
            Assert.False(Find<Button>(window, "AllowanceChip").IsVisible);
            Assert.Empty(Named<Button>(window, "RefreshAllowanceButton")); Assert.DoesNotContain("37.5%", string.Join(" ", Labels(window)), StringComparison.Ordinal);
            oldRefresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); Assert.Equal(1, calls);
            fixture.Owner.Controller.ReturnToLive(); Settle(); Assert.Contains("37.5%", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
        await using var borrowedFixture = await Case.Open((_, _) => Task.FromResult(Reported()));
        await borrowedFixture.Owner.RefreshAllowanceAsync(TestContext.Current.CancellationToken);
        var borrowed = App.CreateConnectedWindow(borrowedFixture.Owner.Ledger); borrowed.Show(); Settle();
        try
        {
            Assert.False(Find<Button>(borrowed, "AllowanceChip").IsVisible); Assert.Empty(Named<Button>(borrowed, "RefreshAllowanceButton"));
            Assert.DoesNotContain("37.5%", string.Join(" ", Labels(borrowed)), StringComparison.Ordinal);
        }
        finally { borrowed.Close(); await borrowed.ConnectionShutdown; }
        var replay = App.CreateWindow(new ReplayController(ReplayTests.AssumptionAndPendingReplacement())); replay.Show(); Settle();
        try { Assert.False(Find<Button>(replay, "AllowanceChip").IsVisible); Assert.Empty(Named<Button>(replay, "RefreshAllowanceButton")); }
        finally { replay.Close(); await replay.ConnectionShutdown; }
    }

    [Fact]
    public async Task ConcurrentRefreshesJoinOriginalWhileLaterExplicitRefreshGetsFreshPrivateState()
    {
        var release = new TaskCompletionSource<BudgetReading>(TaskCreationOptions.RunContinuationsAsynchronously); var directories = new List<string>();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Case.Open((directory, _) => { directories.Add(directory); entered.TrySetResult(); return release.Task; }, dispatch: action => action());
        var owner = fixture.Owner;
        try
        {
            var first = owner.RefreshAllowanceAsync(TestContext.Current.CancellationToken);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            using var other = new CancellationTokenSource(); other.Cancel();
            Assert.Same(first, owner.RefreshAllowanceAsync(other.Token)); Assert.Single(directories);
            Assert.StartsWith(owner.RunDirectory + Path.DirectorySeparatorChar, directories[0], StringComparison.Ordinal);
            Assert.True(Directory.Exists(directories[0])); Assert.Empty(Directory.EnumerateFileSystemEntries(directories[0]));
            release.SetResult(Reported()); await first;
            var second = owner.RefreshAllowanceAsync(TestContext.Current.CancellationToken); Assert.NotSame(first, second); await second;
            Assert.Equal(2, directories.Count); Assert.NotEqual(directories[0], directories[1]);
            Assert.True(Directory.Exists(directories[0])); // Never delete/adopt the old private state to refresh.
        }
        finally { release.TrySetResult(Reported()); }
    }

    [Fact]
    public async Task PreCancellationDoesNotReserveOrCreateQuotaStateAndPrivateFailureIsSanitized()
    {
        var calls = 0;
        await using var fixture = await Case.Open((_, _) => { calls++; throw new IOException("private-path-provider-token"); }, dispatch: action => action());
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Owner.RefreshAllowanceAsync(cancelled.Token));
        Assert.Equal(0, calls); Assert.Empty(Directory.EnumerateDirectories(fixture.Owner.RunDirectory, "allowance-*"));
        var result = await fixture.Owner.RefreshAllowanceAsync(TestContext.Current.CancellationToken); Assert.False(result.Available); Assert.Empty(result.Windows);
        Assert.DoesNotContain("private-path-provider-token", System.Text.Json.JsonSerializer.Serialize(fixture.Owner.Allowance), StringComparison.Ordinal);
        Assert.Equal(1, calls);
        await fixture.Owner.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => fixture.Owner.RefreshAllowanceAsync(TestContext.Current.CancellationToken));
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CloseJoinsOriginalAcquisitionAndHeldCleanupWithoutDispatcherSettlement(bool windowInitiated)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Case.Open(async (_, ct) =>
        {
            using var registration = ct.Register(() => cancelled.TrySetResult()); entered.TrySetResult();
            await release.Task.ConfigureAwait(false); ct.ThrowIfCancellationRequested(); return Reported();
        });
        var owner = fixture.Owner; var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        Task close = Task.CompletedTask; Task action = Task.CompletedTask;
        try
        {
            OpenAllowance(window); Find<Button>(window, "RefreshAllowanceButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            action = window.ActionCompletion; await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            if (windowInitiated) window.Close();
            close = Task.Run(() => Program.DisposeOwnedReplay(owner));
            await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.False(action.IsCompleted); Assert.False(close.IsCompleted); Assert.Equal(0, fixture.Coding.Closes);
            Assert.True(Directory.Exists(owner.RunDirectory));
            using var http = new HttpClient(); Assert.Equal(System.Net.HttpStatusCode.Unauthorized,
                (await http.GetAsync(fixture.Coding.Inputs.HostAddress, TestContext.Current.CancellationToken)).StatusCode);
            var originalClose = owner.DisposeAsync().AsTask(); Assert.False(originalClose.IsCompleted);
            release.SetResult();
            // Do not pump the UI dispatcher: original tasks must settle even when posted updates are unseen.
            await Task.WhenAll(close, action, originalClose).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.True(owner.Allowance.Cancelled); Assert.Equal(1, fixture.Coding.Closes);
            Assert.Same(originalClose, owner.DisposeAsync().AsTask());
            if (windowInitiated) await window.ConnectionShutdown;
        }
        finally
        {
            release.TrySetResult(); window.Close();
            await Task.WhenAll(close, action, window.ConnectionShutdown); await owner.DisposeAsync();
        }
    }

    [AvaloniaFact]
    public async Task ContextCapturingReaderMustDrainAfterCloseWithoutPumpingTheUi()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Case.Open(async (_, ct) =>
        {
            entered.TrySetResult();
            // Deliberately match the actual strict adapter: its own await captures its caller's context.
            await release.Task;
            ct.ThrowIfCancellationRequested(); return Reported();
        });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        Task join = Task.CompletedTask;
        using var drained = new ManualResetEventSlim();
        try
        {
            OpenAllowance(window); Find<Button>(window, "RefreshAllowanceButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            var action = window.ActionCompletion; window.Close();
            var ownerClose = Task.Run(() => Program.DisposeOwnedReplay(fixture.Owner));
            join = Task.Run(async () =>
            {
                try { await Task.WhenAll(action, window.ConnectionShutdown, ownerClose).ConfigureAwait(false); }
                finally { drained.Set(); }
            });
            ThreadPool.QueueUserWorkItem(_ => release.TrySetResult());
            // Hold the real headless UI thread like desktop shutdown. No dispatcher jobs can run here.
            Assert.True(drained.Wait(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken),
                "The original quota action and owner close must drain without the UI dispatcher.");
            await join;
            Assert.True(fixture.Owner.Allowance.Cancelled); Assert.Equal(1, fixture.Coding.Closes);
        }
        finally
        {
            // On RED only, normal async UI pumping resumes here so the captured original is never abandoned.
            release.TrySetResult(); window.Close();
            await Task.WhenAll(join, window.ConnectionShutdown); await fixture.Owner.DisposeAsync();
        }
    }

    [AvaloniaFact]
    public async Task UnseenSuccessfulCompletionCannotPublishIntoAClosedWindow()
    {
        var release = new TaskCompletionSource<BudgetReading>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Case.Open((_, _) => { entered.TrySetResult(); return release.Task; });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); Find<Button>(window, "RefreshAllowanceButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            var original = window.ActionCompletion; var before = Text(Find<Button>(window, "AllowanceChip"));
            window.Close(); release.SetResult(Reported());
            await Task.WhenAll(original, window.ConnectionShutdown).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Settle(); // Even queued timer/completion work must not alter controls after close.
            Assert.Equal(before, Text(Find<Button>(window, "AllowanceChip")));
            Assert.DoesNotContain("37.5%", string.Join(" ", Labels(window)), StringComparison.Ordinal);
        }
        finally { release.TrySetResult(Reported()); window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task UnchangedClockKeepsTheFocusedRefreshActionAndNoNewAcquisition()
    {
        var reading = Reported(); var calls = 0;
        await using var fixture = await Case.Open((_, _) => { calls++; return Task.FromResult(reading); });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); await ClickRefresh(window);
            var refresh = Find<Button>(window, "RefreshAllowanceButton"); Assert.True(refresh.Focus()); Assert.True(refresh.IsFocused);
            window.TickAllowanceClock(reading.ReadAt.AddSeconds(1)); Settle();
            Assert.True(refresh.IsFocused); Assert.Equal(1, calls);
            refresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await window.ActionCompletion; Settle(); Assert.Equal(2, calls);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaTheory]
    [InlineData("future")]
    [InlineData("reset")]
    public async Task LocalClockUpdatesSourceTimeValidityWithoutAnotherAcquisition(string transition)
    {
        var now = DateTimeOffset.UtcNow;
        var reading = transition == "future" ? Reported() with { ReadAt = now.AddMinutes(1) } :
            Reported() with { ResetSemanticsVerified = true, Windows = [Window() with { ResetsAt = now.AddMinutes(1) }] };
        var calls = 0;
        await using var fixture = await Case.Open((_, _) => { calls++; return Task.FromResult(reading); });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); await ClickRefresh(window);
            if (transition == "future") Assert.DoesNotContain('%', Text(Find<Button>(window, "AllowanceChip")));
            else Assert.DoesNotContain("reset —", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            window.TickAllowanceClock(now.AddMinutes(1).AddSeconds(1));
            Assert.Contains("37.5% used", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.Contains("reset —", Text(Find<Button>(window, "AllowanceChip")), StringComparison.Ordinal);
            Assert.Equal(1, calls);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task FeedAvailabilityChangesDisableThePreviouslyFocusedRefreshControl()
    {
        var calls = 0;
        await using var fixture = await Case.Open((_, _) => { calls++; return Task.FromResult(Reported()); });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            OpenAllowance(window); var refresh = Find<Button>(window, "RefreshAllowanceButton"); Assert.True(refresh.Focus());
            await fixture.Owner.Ledger.DisposeAsync(); Settle();
            Assert.False(Find<Button>(window, "RefreshAllowanceButton").IsEnabled);
            refresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); Assert.Equal(0, calls);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    private static BudgetWindow Window() => new("bucket-observed", long.MaxValue, 9_007_199_254_740_993, 62.5,
        DateTimeOffset.UtcNow.AddDays(2), false, 1.25, false, false);
    private static BudgetReading Reported() => new(DateTimeOffset.UtcNow, [Window()], FieldPresenceVerified: true);
    private static string[] Events(LiveWorkspaceSession owner) => owner.Controller.Document.Records.Select(item => SceneEventJson.Serialize(item.Event)).ToArray();
    private static void AssertPlainAllowancePane(Window window)
    {
        Assert.DoesNotContain(Labels(window), text => text.Contains("runtime-close", StringComparison.Ordinal) || text.Contains("inference entitlement", StringComparison.Ordinal));
        Assert.True(Labels(window).Count(text => text.Contains("backend freshness", StringComparison.OrdinalIgnoreCase)) <= 1);
    }
    private static void OpenAllowance(Window window) { Find<Button>(window, "AllowanceChip").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static async Task ClickRefresh(MainWindow window)
    {
        var refresh = Find<Button>(window, "RefreshAllowanceButton"); Assert.True(refresh.IsEnabled);
        refresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await window.ActionCompletion; Settle();
    }
    private sealed class Case : IAsyncDisposable
    {
        internal LiveWorkspaceTests.Paths Paths { get; } = new(shortPath: true);
        internal LiveWorkspaceSession Owner { get; private set; } = null!;
        internal LiveWorkspaceTests.ControlledCoding Coding { get; private set; } = null!;
        internal static async Task<Case> Open(Func<string, CancellationToken, Task<BudgetReading>> reader, Action<Action>? dispatch = null)
        {
            var fixture = new Case();
            try
            {
                fixture.Owner = await LiveWorkspaceSession.OpenAsync(fixture.Paths.Options, dispatch ?? (action => Dispatcher.UIThread.Post(action)),
                    inputs => fixture.Coding = new(inputs), TestContext.Current.CancellationToken, allowanceReader: reader);
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        public async ValueTask DisposeAsync() { try { if (Owner is not null) await Owner.DisposeAsync(); } finally { Paths.Dispose(); } }
    }

    private static void Capture(Window window, string name)
    {
        Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var folder = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
    private static IEnumerable<T> Named<T>(Window window, string name) where T : Control => window.GetLogicalDescendants().OfType<T>().Where(item => item.Name == name);

    private static string Text(Button button) => string.Join(" ", button.GetLogicalDescendants().OfType<TextBlock>().Select(item => item.Text));
    private static IEnumerable<string> Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>().Select(item => item.Text ?? "");
    private static T Find<T>(Window window, string name) where T : Control =>
        Assert.IsType<T>(Assert.Single(window.GetLogicalDescendants().OfType<T>(), item => item.Name == name));
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
}
