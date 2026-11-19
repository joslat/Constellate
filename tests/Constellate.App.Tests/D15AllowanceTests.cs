using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Budget;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class D15AllowanceTests
{
    [AvaloniaFact]
    public async Task DeliberateSourceSelectionKeepsAccountsWindowsAndCodingAttachmentIsolated()
    {
        var calls = new List<HarnessId>();
        await using var fixture = await Case.Open((source, _, _) => { lock (calls) calls.Add(source); return Task.FromResult(source == HarnessId.Codex ? Codex(8) : Claude()); });
        var owner = fixture.Owner; var window = App.CreateLiveWindow(owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            var events = Events(owner); Open(window); Select(window, HarnessId.ClaudeCode);
            owner.Controller.SetView(ReplayView.Memory); owner.Controller.SetView(ReplayView.Workspace); window.TickAllowanceClock(DateTimeOffset.UtcNow); Settle();
            Assert.Empty(calls); await Refresh(window); Assert.Equal(new[] { HarnessId.ClaudeCode }, calls);
            Assert.Contains("69% used", Chip(window)); Assert.Equal(3, Named<Grid>(window, "AllowanceWindowMeter").Count());
            Assert.Contains(Labels(window), label => label.Contains("Claude Code does not supply this balance", StringComparison.Ordinal));
            Assert.Empty(Named<TextBlock>(window, "ReportedResetCount")); Capture(window, "d15-claude-windows-controlled-headless.png");
            var oldAction = Find<Button>(window, "RefreshAllowanceButton"); Select(window, HarnessId.Codex);
            Assert.DoesNotContain('%', Chip(window)); oldAction.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); Assert.Single(calls);
            await Refresh(window); Assert.Equal(2, calls.Count); Assert.Contains("23% used", Chip(window)); Assert.Equal("8", Find<TextBlock>(window, "ReportedResetCount").Text);
            Assert.Equal(HarnessId.Copilot, owner.Harness); Assert.DoesNotContain(owner.Controller.Scene.Sessions.Values, session => session.Harness == HarnessId.Codex);
            Assert.Contains("Account report only · no coding attachment added.", Labels(window)); Assert.Equal(events, Events(owner));
            Capture(window, "d15-codex-reported-resets-controlled-headless.png");
            Select(window, HarnessId.ClaudeCode); Assert.Contains("69% used", Chip(window)); Assert.Empty(Named<TextBlock>(window, "ReportedResetCount")); Assert.Equal(2, calls.Count);
            Select(window, HarnessId.Copilot); Assert.DoesNotContain('%', Chip(window)); Assert.Empty(Named<StackPanel>(window, "ReportedResetHearts"));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData(0L)]
    [InlineData(8L)]
    [InlineData(9_007_199_254_740_993L)]
    public async Task AuthoritativeCountIsNotTheCappedRowLengthOrLocalExpiryAndZeroIsDistinct(long? count)
    {
        await using var fixture = await Case.Open((_, _, _) => Task.FromResult(Codex(count)));
        var window = App.CreateLiveWindow(fixture.Owner); window.Height = 1600; window.Show(); Settle();
        try
        {
            Open(window); Select(window, HarnessId.Codex); await Refresh(window);
            if (count is null)
            { Assert.Empty(Named<TextBlock>(window, "ReportedResetCount")); Assert.Empty(Named<StackPanel>(window, "ReportedResetHearts")); }
            else
            {
                Assert.Equal(count.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), Find<TextBlock>(window, "ReportedResetCount").Text);
                var hearts = window.GetLogicalDescendants().OfType<Avalonia.Controls.Shapes.Path>().Where(path => path.Name?.StartsWith("ReportedResetHeart", StringComparison.Ordinal) is true).ToArray();
                Assert.Equal(count == 0 ? 1 : 4, hearts.Length);
                Assert.Equal((int)Math.Min(count.Value, 4), hearts.Count(path => ((ISolidColorBrush)path.Fill!).Color.A != 0));
                Assert.Equal(count == 0 ? 1 : 0, Named<Avalonia.Controls.Shapes.Line>(window, "EmptyResetStrike").Count());
                Assert.Contains("Expiry not reported.", Labels(window)); Assert.Contains("Non-expiring (reported).", Labels(window));
                window.TickAllowanceClock(DateTimeOffset.UtcNow.AddMinutes(2)); Settle(); Assert.Equal(count.Value.ToString(), Find<TextBlock>(window, "ReportedResetCount").Text);
                if (count == 0) Capture(window, "d15-codex-zero-resets-controlled-headless.png");
            }
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaTheory]
    [InlineData("absent", "Reset details not reported.")]
    [InlineData("null", "Only the reset count was reported; detail rows unavailable.")]
    [InlineData("empty", "No reset detail rows returned.")]
    public async Task MissingNullAndEmptyResetDetailListsAreNotInventedCounts(string state, string expected)
    {
        var report = Codex(8); var reset = report.Codex!.ResetCredits! with { DetailsReported = state != "absent", Credits = state == "empty" ? [] : null };
        report = report with { Codex = report.Codex with { ResetCredits = reset } };
        await using var fixture = await Case.Open((_, _, _) => Task.FromResult(report));
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try { Open(window); Select(window, HarnessId.Codex); await Refresh(window); Assert.Equal("8", Find<TextBlock>(window, "ReportedResetCount").Text); Assert.Contains(expected, Labels(window)); }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task PendingFailedAndExpiredReportsCannotKeepCurrentHeartsOrOldSourceNumbers()
    {
        var held = new TaskCompletionSource<AllowanceReport>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var calls = 0;
        await using var fixture = await Case.Open((_, _, _) => { if (++calls == 1) return Task.FromResult(Codex(8)); entered.TrySetResult(); return held.Task; });
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Open(window); Select(window, HarnessId.Codex); await Refresh(window); Assert.Equal("8", Find<TextBlock>(window, "ReportedResetCount").Text);
            window.TickAllowanceClock(DateTimeOffset.UtcNow.AddMinutes(6)); Settle(); Assert.Empty(Named<TextBlock>(window, "ReportedResetCount")); Assert.DoesNotContain('%', Chip(window)); Assert.Equal(1, calls);
            Click(window, "RefreshAllowanceButton"); await entered.Task; Assert.Empty(Named<TextBlock>(window, "ReportedResetCount")); Assert.Contains("reading", Chip(window));
            var report = Codex(8); held.SetResult(report with { Reading = report.Reading with { Available = false } }); await window.ActionCompletion; Settle();
            Assert.Contains("unavailable", Chip(window)); Assert.Empty(Named<TextBlock>(window, "ReportedResetCount")); Assert.Empty(Named<Grid>(window, "AllowanceWindowMeter"));
            Capture(window, "d15-unavailable-controlled-headless.png");
        }
        finally { held.TrySetResult(Codex(null)); window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task EveryPublishedSourceOriginalIsJoinedAndLateSuccessCannotPublishAfterOwnerClosure()
    {
        var sources = new[] { HarnessId.Copilot, HarnessId.ClaudeCode, HarnessId.Codex };
        var entered = sources.ToDictionary(source => source, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
        var cancelled = sources.ToDictionary(source => source, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
        var releases = sources.ToDictionary(source => source, _ => new TaskCompletionSource<AllowanceReport>(TaskCreationOptions.RunContinuationsAsynchronously));
        await using var fixture = await Case.Open(async (source, directory, ct) =>
        {
            try
            {
                Assert.False(Dispatcher.UIThread.CheckAccess()); Assert.Null(SynchronizationContext.Current);
                Assert.True(Directory.Exists(directory));
            }
            catch (Exception error) { entered[source].TrySetException(error); throw; }
            using var registration = ct.Register(() => cancelled[source].TrySetResult()); entered[source].TrySetResult();
            return await releases[source].Task.ConfigureAwait(false); // Deliberately return success after cancellation.
        }, dispatch: action => action());
        var originals = sources.Select(source => fixture.Owner.RefreshAllowanceAsync(source, TestContext.Current.CancellationToken)).ToArray();
        Task close = Task.CompletedTask;
        try
        {
            await Task.WhenAll(entered.Values.Select(signal => signal.Task)).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.Same(originals[2], fixture.Owner.RefreshAllowanceAsync(HarnessId.Codex, TestContext.Current.CancellationToken));
            close = fixture.Owner.DisposeAsync().AsTask();
            await Task.WhenAll(cancelled.Values.Select(signal => signal.Task)).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken); Assert.False(close.IsCompleted);
            releases[HarnessId.Copilot].SetResult(Claude()); releases[HarnessId.ClaudeCode].SetResult(Claude());
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Task.WhenAll(originals.Take(2))); Assert.False(close.IsCompleted); Assert.Equal(0, fixture.Coding.Closes);
            releases[HarnessId.Codex].SetResult(Codex(8)); await close;
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => originals[2]);
            foreach (var source in sources) { Assert.True(fixture.Owner.AllowanceFor(source).Cancelled); Assert.Null(fixture.Owner.AllowanceFor(source).Reading); }
        }
        finally { foreach (var signal in releases.Values) signal.TrySetResult(Claude()); try { await Task.WhenAll(originals); } catch (OperationCanceledException) { } await close; }
    }

    [Fact]
    public async Task VendorCollectionsAreFrozenAndCodexStateDoesNotUseTheWorkspaceRunDirectory()
    {
        var report = Codex(8); var windows = report.Reading.Windows.ToArray(); var rows = report.Codex!.ResetCredits!.Credits!.ToList();
        var buckets = new Dictionary<string, CodexAllowanceBucket> { ["original"] = new(null, "original", null, null, null, null, null, null) };
        report = report with { Reading = report.Reading with { Windows = windows }, Codex = report.Codex with { Buckets = buckets, ResetCredits = report.Codex.ResetCredits with { Credits = rows } } };
        string? directory = null; await using var fixture = await Case.Open((_, path, _) => { directory = path; return Task.FromResult(report); }, dispatch: action => action());
        await fixture.Owner.RefreshAllowanceAsync(HarnessId.Codex, TestContext.Current.CancellationToken);
        Assert.NotNull(directory); Assert.False(directory.StartsWith(fixture.Owner.RunDirectory + Path.DirectorySeparatorChar, StringComparison.Ordinal));
        windows[0] = windows[0] with { RemainingPercentage = 0 }; rows.Clear(); buckets.Clear();
        var snapshot = fixture.Owner.AllowanceFor(HarnessId.Codex); Assert.Equal(93, snapshot.Reading!.Windows[0].RemainingPercentage);
        Assert.Equal(2, snapshot.Report!.Codex!.ResetCredits!.Credits!.Count); Assert.Single(snapshot.Report.Codex.Buckets!);
    }

    [Fact]
    public async Task ReaderThrowAfterCallerCancellationCannotPublishUnavailableOrAffectAnotherSource()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Case.Open(async (source, _, _) =>
        {
            if (source == HarnessId.Codex) return Codex(8);
            entered.TrySetResult(); await release.Task.ConfigureAwait(false);
            throw new IOException("controlled throw after cancellation");
        }, dispatch: action => action());
        await fixture.Owner.RefreshAllowanceAsync(HarnessId.Codex, TestContext.Current.CancellationToken);
        var untouched = fixture.Owner.AllowanceFor(HarnessId.Codex);
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var original = fixture.Owner.RefreshAllowanceAsync(HarnessId.ClaudeCode, caller.Token);
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            caller.Cancel(); Assert.False(original.IsCompleted); release.TrySetResult();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
            var cancelled = fixture.Owner.AllowanceFor(HarnessId.ClaudeCode);
            Assert.True(cancelled.Cancelled); Assert.False(cancelled.Pending); Assert.Null(cancelled.Reading); Assert.Null(cancelled.Report);
            Assert.Equal(untouched, fixture.Owner.AllowanceFor(HarnessId.Codex));
            Assert.Null(fixture.Owner.Allowance.Reading);
        }
        finally { release.TrySetResult(); try { await original; } catch (OperationCanceledException) { } }
    }

    [AvaloniaFact]
    public async Task HistoryHidesForeignAccountValuesAndMissingExecutablesNeedConfigurationWithoutLogin()
    {
        await using var fixture = await Case.Open(null);
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Open(window); Select(window, HarnessId.Codex); await Refresh(window); Assert.Contains("configuration needed", Chip(window));
            Assert.True(fixture.Owner.AllowanceFor(HarnessId.Codex).Report!.ConfigurationNeeded); Assert.Empty(Named<TextBlock>(window, "ReportedResetCount"));
            var old = Find<Button>(window, "RefreshAllowanceButton"); fixture.Owner.Controller.Seek(0); Settle();
            Assert.False(Find<Button>(window, "AllowanceChip").IsVisible); Assert.Empty(Named<ComboBox>(window, "AllowanceSourceSelector")); old.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.DoesNotContain(fixture.Owner.Controller.Scene.Sessions.Values, session => session.Harness == HarnessId.Codex);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [Fact]
    public void AccountExecutableOptionsDoNotCreateACodingAttachmentOrChangeItsHarness()
    {
        var native = Path.Combine(Path.GetTempPath(), "controlled-native.exe");
        var options = AppLaunchOptions.Parse(["--live", "--dotnet", native, "--claude-allowance-executable", native, "--codex-allowance-executable", native, "--allowance-root", Path.GetTempPath()]).Live!;
        Assert.Equal(HarnessId.Copilot, options.Harness); Assert.Null(options.ClaudeExecutablePath); Assert.Equal(native, options.CodexAllowanceExecutablePath);
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--dotnet", native, "--codex-allowance-executable", "relative"]));
    }

    private static AllowanceReport Claude()
    {
        var reading = new BudgetReading(DateTimeOffset.UtcNow, [Window("five_hour", 82), Window("seven_day", 59), Window("model_scoped:Controlled model", 31) with { DisplayLabel = "Controlled model" }], "Controlled Claude account report", FieldPresenceVerified: true);
        return new(reading, Claude: new(reading, new(false, null, null, null, null)));
    }
    private static AllowanceReport Codex(long? count)
    {
        var reading = new BudgetReading(DateTimeOffset.UtcNow, [Window("bucket:codex/primary", 93), Window("bucket:codex/secondary", 77)], "Controlled Codex account report", FieldPresenceVerified: true);
        CodexResetCredits? resets = count is null ? null : new(count.Value, true,
            [new("no-expiry", "codexRateLimits", "available", 1, true, null, "Controlled non-expiring reset", null),
             new("unreported-expiry", "codexRateLimits", "available", 2, false, null, "Controlled unknown-expiry reset", null)]);
        return new(reading, Codex: new(reading) { ResetCreditsReported = true, ResetCredits = resets, OrdinaryUsageAllowed = false,
            Legacy = new("codex", "Controlled bucket", new(7, 300, null), new(23, 10080, null), new(false, true, "000.000"), false, new("100.000", "2.500", 97, 1), null) });
    }
    private static BudgetWindow Window(string key, double? remaining) => new(key, null, null, remaining, DateTimeOffset.UtcNow.AddHours(1), null, null, null, null);
    private static string[] Events(LiveWorkspaceSession owner) => owner.Controller.Document.Records.Select(item => SceneEventJson.Serialize(item.Event)).ToArray();
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static IEnumerable<T> Named<T>(Window window, string name) where T : Control => window.GetLogicalDescendants().OfType<T>().Where(control => control.Name == name);
    private static T Find<T>(Window window, string name) where T : Control => Assert.Single(Named<T>(window, name));
    private static IEnumerable<string> Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text ?? "");
    private static string Chip(Window window) => string.Join(" ", Find<Button>(window, "AllowanceChip").GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text));
    private static void Click(Window window, string name) { Find<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Open(Window window) => Click(window, "AllowanceChip");
    private static void Select(Window window, HarnessId source) { Find<ComboBox>(window, "AllowanceSourceSelector").SelectedIndex = source switch { HarnessId.Copilot => 0, HarnessId.ClaudeCode => 1, _ => 2 }; Settle(); }
    private static async Task Refresh(MainWindow window) { Click(window, "RefreshAllowanceButton"); await window.ActionCompletion; Settle(); }
    private static void Capture(Window window, string name)
    {
        var original = (Control)window.Content!; window.Content = null;
        var wrapper = new Grid { RowDefinitions = new RowDefinitions("30,*") };
        wrapper.Children.Add(new TextBlock { Text = "D15 · CONTROLLED HEADLESS · SYNTHETIC ACCOUNT DATA · NO VENDOR READ", Foreground = Brushes.White, Margin = new Thickness(12, 4) });
        Grid.SetRow(original, 1); wrapper.Children.Add(original); window.Content = wrapper;
        try { Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame); var dir = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(dir); frame.Save(Path.Combine(dir, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); }
        finally { window.Content = null; wrapper.Children.Remove(original); Grid.SetRow(original, 0); window.Content = original; Settle(); }
    }
    private sealed class Case : IAsyncDisposable
    {
        private LiveWorkspaceTests.Paths Paths { get; } = new(shortPath: true);
        internal LiveWorkspaceSession Owner { get; private set; } = null!;
        internal LiveWorkspaceTests.ControlledCoding Coding { get; private set; } = null!;
        internal static async Task<Case> Open(Func<HarnessId, string, CancellationToken, Task<AllowanceReport>>? reader, Action<Action>? dispatch = null)
        {
            var fixture = new Case();
            try
            {
                fixture.Owner = await LiveWorkspaceSession.OpenAsync(fixture.Paths.Options with { AllowanceStateRoot = Path.Combine(fixture.Paths.Root, "account-state") },
                    dispatch ?? (action => Dispatcher.UIThread.Post(action)), inputs => fixture.Coding = new(inputs), TestContext.Current.CancellationToken,
                    allowanceReader: (_, _) => Task.FromResult(Claude().Reading), accountAllowanceReader: reader);
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        public async ValueTask DisposeAsync() { try { if (Owner is not null) await Owner.DisposeAsync(); } finally { Paths.Dispose(); } }
    }
}
