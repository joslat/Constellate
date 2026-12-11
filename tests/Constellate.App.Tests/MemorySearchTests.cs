using System.Diagnostics;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Memory;
using Constellate.Mind.Host;
using Constellate.Recorder.Ahp;
using Microsoft.Extensions.AI;
using Xunit;

namespace Constellate.App.Tests;

public sealed class MemorySearchTests(ITestOutputHelper output)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    internal const string ExactWords = "  Keep each imported row and its checkpoint together. é 🌟\r\nPreserve the exact sentence.  ";
    private const string Question = "  What was said about saving a row? λ  ";

    [Theory]
    [InlineData("https://localhost:11434")]
    [InlineData("http://example.invalid:11434")]
    [InlineData("http://localhost:11434/path")]
    [InlineData("http://user@localhost:11434")]
    [InlineData("http://localhost:11434/?x=1")]
    public void MemoryConfigurationRefusesNonLoopbackOriginsBeforeStartup(string endpoint)
    {
        using var paths = new LiveWorkspaceTests.Paths();
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--memory-ollama", endpoint]));
    }

    [Fact]
    public void MemoryConfigurationIsExplicitOrdinaryLiveOnlyAndFixedProfile()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var options = AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--memory-ollama", "http://127.0.0.1:11434"]);
        Assert.Equal(new Uri("http://127.0.0.1:11434"), options.Live!.MemoryOllamaEndpoint);
        Assert.Null(AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath]).Live!.MemoryOllamaEndpoint);
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--replay", "--memory-ollama", "http://localhost:11434"]));
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--verify-live-startup", "--dotnet", paths.Options.DotnetPath, "--memory-ollama", "http://localhost:11434"]));
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--run-live-cohort", "--allow-actual-model", "--dotnet", paths.Options.DotnetPath, "--memory-ollama", "http://localhost:11434"]));
    }

    [AvaloniaFact]
    public async Task AskControlsUseExactCanonicalSourceAndKeepHistoryAndBorrowedViewsReadOnly()
    {
        await using var fixture = await Fixture.Open();
        var owner = fixture.Owner; var controller = owner.Controller;
        var window = App.CreateLiveWindow(owner); window.Show(); Settle();
        try
        {
            controller.SetView(ReplayView.Memory); Settle();
            var before = fixture.Embeddings.Calls;
            Find<TextBox>(window, "AskMemoryInput").Text = Question; Settle();
            controller.SetView(ReplayView.Workspace); controller.SetView(ReplayView.Memory); Settle();
            Assert.Equal(before, fixture.Embeddings.Calls); // typing and navigation never request embeddings
            Assert.True(Find<Button>(window, "AskMemory").IsEnabled);
            Click(window, "AskMemory"); await window.ActionCompletion; Settle();
            Assert.Equal(MemorySearchState.Completed, owner.MemorySearch.State);
            Assert.Equal(Question, owner.MemorySearch.Question);
            var hit = Assert.Single(owner.MemorySearch.Matches!);
            Assert.Equal(ExactWords, hit.Source.Text); Assert.Null(hit.Source.Session);
            Assert.Equal(Observed.Observed, hit.Source.How); Assert.Equal("you", hit.Source.Author);
            Assert.Equal(ExactWords, Find<SelectableTextBlock>(window, "MemorySourceWords").Text);
            Assert.Equal(Question, fixture.Embeddings.Texts.Last());
            Save(window, "memory-search-CONTROLLED-HEADLESS-source.png");
            Click(window, "ShowMemorySource");
            Assert.Equal(ReplaySelectionKind.RecordedTurn, controller.SelectionKind);
            Assert.Null(controller.ComposerTarget); Assert.Null(controller.ComposerCandidate); Assert.False(controller.CanCompose);
            Assert.Contains(window.GetLogicalDescendants().OfType<TextBlock>(), t => t.Text == "Session: not reported");
            Save(window, "memory-search-CONTROLLED-HEADLESS-inspector.png");
            controller.Seek(hit.Source.Sequence - 1); Settle();
            Assert.Null(controller.SelectedRecordedTurn); Assert.Empty(Named<SelectableTextBlock>(window, "MemorySourceWords"));
            Assert.False(Find<Button>(window, "AskMemory").IsEnabled);
            Save(window, "memory-search-CONTROLLED-HEADLESS-history.png");
            controller.ReturnToLive(); Settle(); Assert.NotNull(controller.SelectedRecordedTurn);
            Assert.Equal(before + 1, fixture.Embeddings.Calls);
            var borrowed = App.CreateConnectedWindow(owner.Ledger); borrowed.Show(); Settle();
            try
            {
                controller.SetView(ReplayView.Memory); Settle();
                Assert.False(Find<Button>(borrowed, "AskMemory").IsEnabled);
                Assert.Empty(Named<SelectableTextBlock>(borrowed, "MemorySourceWords"));
            }
            finally { borrowed.Close(); Settle(); await borrowed.ConnectionShutdown; }
            Assert.Equal(fixture.CanonicalBefore, Canonical(owner));
            Assert.DoesNotContain(owner.Controller.Document.Events, e => e.Kind == SceneKind.ToolReturned);
            Assert.Empty(fixture.Coding.Calls.Except(["prepare", "create", "record"]));
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
        Assert.False(fixture.Embeddings.Disposed); // the window borrows; its workspace caller still owns resources
        await owner.DisposeAsync();
        Assert.True(fixture.Embeddings.Disposed); Assert.Equal(4, fixture.Coding.CloseReceipts.Count);
    }

    [AvaloniaTheory]
    [InlineData("clock")]
    [InlineData("view")]
    [InlineData("selection")]
    [InlineData("feed")]
    public async Task HeldQueryCannotPublishAcrossExplicitNavigationEvenAfterReturnToLive(string navigation)
    {
        await using var fixture = await Fixture.Open();
        var entered = Signal(); var release = fixture.ReleaseSignal();
        fixture.Embeddings.BeforeReturn = async _ => { entered.TrySetResult(); await release.Task; };
        var original = fixture.Owner.SearchMemoryAsync(Question, Ct);
        Assert.Same(entered.Task, await Task.WhenAny(entered.Task, original).WaitAsync(Ct));
        var controller = fixture.Owner.Controller;
        if (navigation == "clock") controller.Seek(0);
        else if (navigation == "view") controller.SetView(ReplayView.Timeline);
        else if (navigation == "selection") controller.Select(controller.Scene.Rules.Keys.First());
        else controller.Receive(controller.Document); // automatic feed publication does not invalidate a pending question
        if (navigation != "feed") controller.ReturnToLive();
        Assert.Equal(MemorySearchState.Pending, fixture.Owner.MemorySearch.State);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Owner.SearchMemoryAsync("replacement", Ct));
        release.TrySetResult(); await original; Settle();
        if (navigation == "feed") Assert.Equal(MemorySearchState.Completed, fixture.Owner.MemorySearch.State);
        else { Assert.NotEqual(MemorySearchState.Completed, fixture.Owner.MemorySearch.State); Assert.Null(fixture.Owner.MemorySearch.Matches); }
    }

    [AvaloniaFact]
    public void WordsLinksCannotConvertSourceSelectionIntoCollidingPendingApproval()
    {
        var story = ReplayTests.Story();
        var pending = story.Events.Single(e => e.Seq == 14) with
        {
            Seq = 22, SourceId = "controlled-collision-proposal", At = story.Events[^1].At.AddSeconds(1),
            Payload = JsonSerializer.SerializeToElement(new { Decision = new { key = "import.checkpoint" },
                Revision = new { id = "turn-10-47", state = "proposed", text = "unapproved collision" },
                PROPOSED_BY = "chat-3", SUPPORTED_BY = "r1-17-before" })
        };
        var records = story.Events.Append(pending).Select(e => new RecordedEvent(e,
            new("controlled-receipt-" + e.Seq, e.Workspace, e.SourceId, e.Seq),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))).ToArray();
        var document = ReplayDocument.FromRecordedEvents(records);
        var controller = new ReplayController(document); controller.Connect(null);
        var source = MemoryTurn.FromCanonical(records.Single(r => r.Event.Seq == 15), story.Workspace)!;
        controller.SelectRecordedTurn(source);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            var ruleLink = window.GetLogicalDescendants().OfType<Button>().Single(b => (b.Content as TextBlock)?.Text == "Recorded rule · import.checkpoint");
            ruleLink.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            var wordsLink = window.GetLogicalDescendants().OfType<Button>().Single(b => (b.Content as TextBlock)?.Text == "Your sentence");
            wordsLink.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(ReplaySelectionKind.RecordedTurn, controller.SelectionKind);
            Assert.Equal(source, controller.SelectedRecordedTurn);
            Assert.Null(controller.ComposerCandidate); Assert.Null(controller.ComposerTarget); Assert.False(controller.CanCompose);
            controller.SetView(ReplayView.Timeline); Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            using (var frame = window.CaptureRenderedFrame()) Assert.NotNull(frame);
            var point = ClickablePoint(timeline, source.InteractionId, ReplaySelectionKind.RecordedTurn);
            var onWindow = timeline.TranslatePoint(point, window)!.Value;
            // Issue 11: in a full Mac run this click has ended on a ledger item. Each selection change after it is recorded with
            // the app code that made it, so a failure says what replaced the turn.
            var history = new List<string>();
            var seen = (controller.Selection, controller.SelectionKind);
            void Record(object? sender, EventArgs args)
            {
                var now = (controller.Selection, controller.SelectionKind);
                if (now == seen) return;
                seen = now;
                var frames = Environment.StackTrace.Split('\n').Select(line => line.Trim())
                    .Where(line => line.StartsWith("at Constellate.App.", StringComparison.Ordinal) && !line.StartsWith("at Constellate.App.Tests", StringComparison.Ordinal))
                    .Take(8);
                history.Add(now.SelectionKind + " " + now.Selection + " <- " + string.Join(" <- ", frames));
            }
            var before = timeline.TargetsAt(point);
            controller.Changed += Record;
            window.MouseMove(onWindow); window.MouseDown(onWindow, MouseButton.Left); window.MouseUp(onWindow, MouseButton.Left); Settle();
            controller.Changed -= Record;
            Assert.True(controller.SelectionKind == ReplaySelectionKind.RecordedTurn, "After the click the selection is " + controller.SelectionKind + " " +
                controller.Selection + ". Targets at the point before the click: " + before + "; after: " + timeline.TargetsAt(point) + ". Changes: " + string.Join(" || ", history));
            Assert.Null(controller.ComposerTarget); Assert.False(controller.CanCompose);
            foreach (var tab in Enum.GetValues<InspectorTab>()) { controller.SetTab(tab); Assert.False(controller.CanCompose); }
            controller.Seek(14); Assert.Null(controller.SelectedRecordedTurn); Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task DefaultOffCreatesNoGeneratorAndNoSearchOnStartupOrNavigation()
    {
        await using var fixture = await Fixture.Open(enabled: false, capture: false);
        Assert.Equal(MemorySearchState.Off, fixture.Owner.MemorySearch.State);
        Assert.Null(fixture.Owner.MemoryIndexStatus); Assert.False(fixture.Owner.MemoryEnabled);
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            fixture.Owner.Controller.SetView(ReplayView.Memory); Settle();
            Find<TextBox>(window, "AskMemoryInput").Text = Question;
            Assert.False(Find<Button>(window, "AskMemory").IsEnabled); Assert.Equal(0, fixture.Embeddings.Calls);
            Assert.False(fixture.Embeddings.Disposed); // factory not called, owner never owned it
            Save(window, "memory-search-CONTROLLED-HEADLESS-off.png");
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task CompletedEmptyDiffersFromUnavailableAndExplicitRetryDoesNotRepeatQuestion()
    {
        await using var fixture = await Fixture.Open(capture: false);
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        var facts = new List<string>(3); string? lastFact = null; long totalFacts = 0;
        var stage = "empty-ask"; var throwHookEntries = 0;
        async Task Ask(string operation, bool expectThrow = false)
        {
            var attempt = 0;
            while (true)
            {
                Ct.ThrowIfCancellationRequested(); stage = operation; attempt++;
                var enabled = Find<Button>(window, "AskMemory").IsEnabled;
                var previous = window.ActionCompletion;
                var before = fixture.Owner.MemoryIndexStatus;
                var calls = Volatile.Read(ref fixture.Embeddings.Calls);
                var entries = Volatile.Read(ref throwHookEntries);
                MemorySearchSnapshot snapshot; int callDelta, hookDelta;
                Click(window, "AskMemory"); var action = window.ActionCompletion;
                try { await action; Settle(); }
                finally
                {
                    snapshot = fixture.Owner.MemorySearch;
                    callDelta = Volatile.Read(ref fixture.Embeddings.Calls) - calls;
                    hookDelta = Volatile.Read(ref throwHookEntries) - entries;
                    var fact = $"operation={operation} attempt={attempt} askEnabled={enabled} newAction={!ReferenceEquals(previous, action)} " +
                        $"actionState={action.Status} providerCallDelta={callDelta} " +
                        $"throwHookEntered={Volatile.Read(ref throwHookEntries) > 0} throwHookEntryDelta={hookDelta} " +
                        $"appState={snapshot.State} appFailure={snapshot.Failure?.ToString() ?? "none"} " +
                        $"matches={(snapshot.Matches is null ? "null" : snapshot.Matches.Count == 0 ? "empty" : "nonempty")} " +
                        $"beforeIndex=[{StatusFacts(before)}] query=[{StatusFacts(snapshot.QueryStatus)}] " +
                        $"afterIndex=[{StatusFacts(fixture.Owner.MemoryIndexStatus)}]";
                    totalFacts++;
                    if (facts.Count < 3) facts.Add(fact); else lastFact = fact;
                }
                Assert.True(enabled); Assert.NotSame(previous, action);
                if (snapshot.State != MemorySearchState.Waiting)
                {
                    if (expectThrow) { Assert.Equal(1, callDelta); Assert.Equal(1, hookDelta); }
                    return;
                }
                // Waiting is a legitimate unadmitted query, not evidence of the injected provider failure.
                // Do not repeat any query that entered the provider, even if its tail later became stale.
                Assert.Null(snapshot.Failure); Assert.Null(snapshot.Matches);
                Assert.NotNull(snapshot.QueryStatus); Assert.Null(snapshot.QueryStatus.Failure);
                Assert.Equal(0, callDelta); Assert.Equal(0, hookDelta);
                Assert.Equal(Question, Find<TextBox>(window, "AskMemoryInput").Text);
                stage = operation + "-catch-up";
                await fixture.CatchUp();
            }
        }
        static string StatusFacts(HostMemoryStatus? status) => status is null ? "not-reported" :
            $"state={status.State} failure={status.Failure?.ToString() ?? "none"} indexedThrough={status.IndexedThrough} " +
            $"observedThrough={status.ObservedThrough?.ToString() ?? "not-reported"} pendingSequence={status.PendingSequence?.ToString() ?? "none"}";
        void WriteFacts(bool assertionsPassed)
        {
            try
            {
                var retained = facts.Count + (lastFact is null ? 0 : 1);
                output.WriteLine($"Controlled memory query diagnostic assertionsPassed={assertionsPassed} stage={stage} " +
                    $"totalCount={totalFacts} retainedCount={retained} omittedCount={totalFacts - retained}");
                foreach (var fact in facts) output.WriteLine(fact);
                if (lastFact is not null) output.WriteLine(lastFact);
            }
            catch { /* Diagnostic output must not replace the original outcome. */ }
        }
        try
        {
            fixture.Owner.Controller.SetView(ReplayView.Memory); Settle();
            Find<TextBox>(window, "AskMemoryInput").Text = Question;
            await Ask("empty-ask");
            Assert.Equal(MemorySearchState.Completed, fixture.Owner.MemorySearch.State); Assert.Empty(fixture.Owner.MemorySearch.Matches!);
            Assert.StartsWith("No recorded turns matched", Find<TextBlock>(window, "MemorySearchStatus").Text);
            Save(window, "memory-search-CONTROLLED-HEADLESS-empty.png");
            fixture.Embeddings.BeforeReturn = _ => { Interlocked.Increment(ref throwHookEntries); throw new IOException("Controlled query failure"); };
            await Ask("failure-ask", expectThrow: true);
            Assert.Equal(MemorySearchState.Unavailable, fixture.Owner.MemorySearch.State); Assert.Null(fixture.Owner.MemorySearch.Matches);
            Assert.StartsWith("Search is unavailable", Find<TextBlock>(window, "MemorySearchStatus").Text);
            Assert.Equal(Question, Find<TextBox>(window, "AskMemoryInput").Text);
            Save(window, "memory-search-CONTROLLED-HEADLESS-unavailable.png");
            var calls = fixture.Embeddings.Calls; fixture.Embeddings.BeforeReturn = null;
            stage = "index-retry";
            Click(window, "RetryMemoryIndex"); await window.ActionCompletion; Settle();
            Assert.Null(fixture.Owner.MemorySearch.Matches); Assert.Equal(calls, fixture.Embeddings.Calls);
            await Ask("recovered-ask");
            Assert.Equal(MemorySearchState.Completed, fixture.Owner.MemorySearch.State);
        }
        catch
        {
            WriteFacts(assertionsPassed: false); throw;
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
        WriteFacts(assertionsPassed: true);
    }

    [AvaloniaFact]
    public async Task AskWhileCapturedTurnIsStillIndexingWaitsWithoutProviderEntryOrAutomaticQuestionReplay()
    {
        var phaseSync = new object(); var phases = new HashSet<string>(); Fixture? observedFixture = null;
        void Phase(string value)
        {
            lock (phaseSync)
            {
                if (!phases.Add(value)) return; // Fixed phase names are emitted once, even across admission loops.
                var current = observedFixture;
                var status = current?.Owner.MemoryIndexStatus;
                try { output.WriteLine($"Controlled memory waiting phase={value} " +
                    $"providerCalls={(current is null ? "not-reported" : Volatile.Read(ref current.Embeddings.Calls).ToString())} " +
                    $"hostState={status?.State.ToString() ?? "not-reported"} " +
                    $"hostFailure={(status is null ? "not-reported" : status.Failure?.ToString() ?? "none")} " +
                    $"indexedThrough={status?.IndexedThrough.ToString() ?? "not-reported"} " +
                    $"observedThrough={status?.ObservedThrough?.ToString() ?? "not-reported"} " +
                    $"pendingSequence={status?.PendingSequence?.ToString() ?? "none"}"); }
                catch { /* Diagnostic output must not replace the original outcome or skip cleanup. */ }
            }
        }
        var indexingEntered = Signal(); TaskCompletionSource? releaseIndexing = null;
        Phase("fixture-open-start");
        await using var fixture = await Fixture.Open(onBeforeCapture: async value =>
        {
            observedFixture = value;
            Phase("initial-index-readiness-start");
            var ready = await value.CatchUp();
            Phase("initial-index-readiness-returned");
            Assert.Equal(HostMemoryState.CaughtUp, ready.State); Assert.Null(ready.Failure);
            Assert.Equal(ready.IndexedThrough, ready.ObservedThrough);
            Assert.True(ready.IndexedThrough >= value.Owner.Controller.Document.LastSequence);
            var release = value.ReleaseSignal(); releaseIndexing = release;
            value.Embeddings.BeforeReturn = async _ => { Phase("index-provider-entered"); indexingEntered.TrySetResult(); await release.Task; };
            Phase("index-hold-installed");
        }, waitForCatchUp: false, onPhase: Phase);
        Phase("fixture-open-returned");
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Phase("index-entry-wait-start");
            await indexingEntered.Task.WaitAsync(Ct);
            Phase("index-entry-wait-returned");
            Assert.Equal(HostMemoryState.CatchingUp, fixture.Owner.MemoryIndexStatus!.State);
            var providerCalls = Volatile.Read(ref fixture.Embeddings.Calls);
            fixture.Owner.Controller.SetView(ReplayView.Memory); Settle();
            Find<TextBox>(window, "AskMemoryInput").Text = Question;
            Assert.True(Find<Button>(window, "AskMemory").IsEnabled);
            var previous = window.ActionCompletion;
            Phase("waiting-ask-start");
            Click(window, "AskMemory"); var waiting = window.ActionCompletion;
            Assert.NotSame(previous, waiting); await waiting; Settle();
            Phase("waiting-ask-returned");
            var snapshot = fixture.Owner.MemorySearch;
            Assert.Equal(MemorySearchState.Waiting, snapshot.State); Assert.Null(snapshot.Matches); Assert.Null(snapshot.Failure);
            Assert.NotNull(snapshot.QueryStatus); Assert.Equal(HostMemoryState.CatchingUp, snapshot.QueryStatus.State);
            Assert.Null(snapshot.QueryStatus.Failure); Assert.Equal(providerCalls, Volatile.Read(ref fixture.Embeddings.Calls));
            lock (fixture.Embeddings.Texts) Assert.DoesNotContain(Question, fixture.Embeddings.Texts);

            fixture.Embeddings.BeforeReturn = null; releaseIndexing!.TrySetResult();
            Phase("index-released"); Phase("catchup-start");
            await fixture.CatchUp(); Settle();
            Phase("catchup-returned");
            Assert.Equal(providerCalls, Volatile.Read(ref fixture.Embeddings.Calls));
            Assert.Null(fixture.Owner.MemorySearch.Matches); Assert.Equal(Question, Find<TextBox>(window, "AskMemoryInput").Text);
            lock (fixture.Embeddings.Texts) Assert.DoesNotContain(Question, fixture.Embeddings.Texts);
            // A periodic empty scan can refuse admission again; every new Ask remains an explicit UI action.
            Phase("explicit-query-loop-start");
            do
            {
                Ct.ThrowIfCancellationRequested();
                previous = window.ActionCompletion; Assert.True(Find<Button>(window, "AskMemory").IsEnabled);
                Click(window, "AskMemory"); var query = window.ActionCompletion;
                Assert.NotSame(previous, query); await query; Settle(); snapshot = fixture.Owner.MemorySearch;
                if (snapshot.State != MemorySearchState.Waiting) break;
                Assert.Null(snapshot.Failure); Assert.Null(snapshot.Matches); Assert.NotNull(snapshot.QueryStatus);
                Assert.Null(snapshot.QueryStatus.Failure); Assert.Equal(providerCalls, Volatile.Read(ref fixture.Embeddings.Calls));
                await fixture.CatchUp();
            } while (true);
            Phase("explicit-query-loop-returned");
            Assert.Equal(MemorySearchState.Completed, snapshot.State); Assert.Null(snapshot.Failure);
            Assert.Equal(ExactWords, Assert.Single(snapshot.Matches!).Source.Text);
            Assert.Equal(providerCalls + 1, Volatile.Read(ref fixture.Embeddings.Calls));
            lock (fixture.Embeddings.Texts) Assert.Single(fixture.Embeddings.Texts, text => text == Question);
        }
        finally
        {
            releaseIndexing?.TrySetResult();
            Phase("finally-index-released"); Phase("window-close-start");
            window.Close(); Settle(); await window.ConnectionShutdown;
            Phase("window-close-returned");
        }
    }

    [AvaloniaFact]
    public async Task CallerCancellationAfterUncooperativeFailureCannotPublishUnavailableOrCompleted()
    {
        await using var fixture = await Fixture.Open(capture: false);
        var entered = Signal(); var release = fixture.ReleaseSignal(); using var caller = new CancellationTokenSource();
        fixture.Embeddings.BeforeReturn = async _ => { entered.TrySetResult(); await release.Task; throw new IOException("Controlled late failure"); };
        var original = fixture.Owner.SearchMemoryAsync(Question, caller.Token); await entered.Task.WaitAsync(Ct);
        caller.Cancel(); Assert.False(original.IsCompleted); release.TrySetResult();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
        Assert.Equal(MemorySearchState.Cancelled, fixture.Owner.MemorySearch.State);
        Assert.Equal(Question, fixture.Owner.MemorySearch.Question); Assert.Null(fixture.Owner.MemorySearch.Matches);
    }

    [AvaloniaFact]
    public async Task HeldSearchKeepsUiResponsiveAndWindowAndOwnerCloseJoinOriginalBeforeGeneratorDisposal()
    {
        await using var fixture = await Fixture.Open(capture: false);
        var window = App.CreateLiveWindow(fixture.Owner); window.Show(); Settle();
        var entered = Signal(); var release = fixture.ReleaseSignal();
        fixture.Embeddings.BeforeReturn = async _ => { entered.TrySetResult(); await release.Task; };
        try
        {
            fixture.Owner.Controller.SetView(ReplayView.Memory); Settle();
            Find<TextBox>(window, "AskMemoryInput").Text = Question; Click(window, "AskMemory"); await entered.Task.WaitAsync(Ct);
            var original = window.ActionCompletion;
            var pulse = Signal(); Dispatcher.UIThread.Post(() => pulse.TrySetResult()); Settle(); Assert.True(pulse.Task.IsCompletedSuccessfully);
            Assert.False(Find<Button>(window, "AskMemory").IsEnabled);
            Save(window, "memory-search-CONTROLLED-HEADLESS-pending.png");
            window.Close(); Settle(); var shutdown = window.ConnectionShutdown;
            var ownerClose = fixture.Owner.DisposeAsync().AsTask();
            Assert.False(original.IsCompleted); Assert.False(shutdown.IsCompleted); Assert.False(ownerClose.IsCompleted);
            Assert.False(fixture.Embeddings.Disposed);
            release.TrySetResult(); await shutdown; await ownerClose;
            Assert.True(original.IsCompletedSuccessfully); Assert.True(fixture.Embeddings.Disposed);
            Assert.NotEqual(MemorySearchState.Completed, fixture.Owner.MemorySearch.State);
            Assert.Null(fixture.Owner.MemorySearch.Matches); Assert.Equal(4, fixture.Coding.CloseReceipts.Count);
        }
        finally { release.TrySetResult(); window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [Fact]
    public void SourcePresentationRejectsRawFutureOtherWorkspaceAndAlteredExactCapture()
    {
        var story = ReplayTests.Story();
        var records = story.Events.Select(e => new RecordedEvent(e,
            new("controlled-receipt-" + e.Seq, e.Workspace, e.SourceId, e.Seq),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))).ToArray();
        var document = ReplayDocument.FromRecordedEvents(records);
        var source = MemoryTurn.FromCanonical(records[14], story.Workspace)!;
        Assert.Equal(source, MemorySearchPresentation.Resolve(document, 15, source));
        Assert.Null(MemorySearchPresentation.Resolve(document, 14, source));
        Assert.Null(MemorySearchPresentation.Resolve(document, 21, source with { Text = "different words" }));
        Assert.Null(MemorySearchPresentation.Resolve(document, 21, source with { Workspace = "other" }));
        Assert.Null(MemorySearchPresentation.Resolve(document, 21, source with { EventAt = source.EventAt.ToOffset(TimeSpan.FromHours(1)) }));
        records[14] = records[14] with { Metadata = records[14].Metadata with { Projection = ProjectionDisposition.RawOnly } };
        Assert.Null(MemorySearchPresentation.Resolve(ReplayDocument.FromRecordedEvents(records), 21, source));
        Assert.Null(MemorySearchPresentation.Find(ReplayTests.Story(), 21, source.InteractionId));
    }

    private static string Canonical(LiveWorkspaceSession owner) => JsonSerializer.Serialize(owner.Controller.Document.Records, SceneEventJson.Options);
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static IEnumerable<T> Named<T>(Window window, string name) where T : Control => window.GetLogicalDescendants().OfType<T>().Where(c => c.Name == name);
    private static T Find<T>(Window window, string name) where T : Control => Assert.Single(Named<T>(window, name));
    private static void Click(Window window, string name) { Find<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    // Where a click selects the item as this kind (issue 11). Here the turn shares its id with a colliding pending proposal,
    // which the Timeline draws as an area in its rule lane; where that area reaches over the turn's mark, a click there selects
    // the proposal, by the same id. So the place is the first in the turn's own hit area, centre first, where the Timeline
    // resolves a click to this id and this kind, once two settled frames agree on it.
    private static Point ClickablePoint(TimelineCanvas timeline, string id, ReplaySelectionKind kind)
    {
        Point? last = null;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            Settle();
            Point? found = null;
            if (timeline.BoundsOf(id) is { } area)
                foreach (var y in new[] { 0.5, 0.3, 0.7, 0.15, 0.85 })
                    foreach (var x in new[] { 0.5, 0.3, 0.7, 0.15, 0.85, 0.05, 0.95 })
                    {
                        var point = new Point(area.X + area.Width * x, area.Y + area.Height * y);
                        if (timeline.SelectionAt(point) == (id, kind)) { found = point; goto Found; }
                    }
            Found:
            if (found is not null && found == last) return found.Value;
            last = found;
        }
        Assert.True(last.HasValue, "No place in " + id + "'s own area selects it: another mark covers all of it.");
        return last!.Value;
    }

    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static void Save(Window window, string name)
    {
        Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    // Actual App/Host/HTTP/Relate and composer receipts; controlled coding and embeddings, no model/account requests.
    internal sealed class Fixture : IAsyncDisposable
    {
        private readonly LiveWorkspaceTests.Paths paths = new(shortPath: true);
        private readonly List<TaskCompletionSource> releases = [];
        private Action<string>? phase;
        internal LiveWorkspaceSession Owner { get; private set; } = null!;
        internal LiveWorkspaceTests.ControlledCoding Coding { get; private set; } = null!;
        internal ControlledEmbeddings Embeddings { get; } = new();
        internal string CanonicalBefore { get; private set; } = "";
        internal TaskCompletionSource ReleaseSignal() { var signal = Signal(); releases.Add(signal); return signal; }
        internal static async Task<Fixture> Open(bool enabled = true, bool capture = true,
            Func<Fixture, Task>? onBeforeCapture = null, bool waitForCatchUp = true, Action<string>? onPhase = null)
        {
            var fixture = new Fixture { phase = onPhase };
            try
            {
                var options = fixture.paths.Options;
                if (capture)
                {
                    var repo = Path.Combine(fixture.paths.Root, "selected"); Directory.CreateDirectory(repo);
                    await SelectedWorkspaceTests.GitAsync(repo, "init", "--quiet", "--initial-branch=main");
                    await SelectedWorkspaceTests.WriteMindAsync(repo, "Controlled initial rule.");
                    await SelectedWorkspaceTests.GitAsync(repo, "add", ".mind");
                    await SelectedWorkspaceTests.GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Controlled memory source");
                    options = options with { WorkspacePath = repo };
                    // Establish a real imported rule, then hand-edit only our owned fixture while its owner is closed.
                    fixture.phase?.Invoke("initial-owner-open-start");
                    await using (var initial = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action),
                        inputs => new LiveWorkspaceTests.ControlledCoding(inputs), Ct,
                        accountAllowanceReader: (_, _, _) => throw new InvalidOperationException("No account reads in this fixture."))) { }
                    fixture.phase?.Invoke("initial-owner-closed");
                    var note = Path.Combine(repo, ".mind", "Revision", "revision.md");
                    var text = await File.ReadAllTextAsync(note, Ct);
                    await File.WriteAllTextAsync(note, text.Replace("Controlled initial rule.", "Controlled pending file rule.", StringComparison.Ordinal), Ct);
                }
                fixture.phase?.Invoke("final-owner-open-start");
                fixture.Owner = await LiveWorkspaceSession.OpenAsync(options with
                    { MemoryOllamaEndpoint = enabled ? new Uri("http://localhost:11434") : null },
                    action => Dispatcher.UIThread.Post(action), inputs => fixture.Coding = new(inputs), Ct,
                    accountAllowanceReader: (_, _, _) => throw new InvalidOperationException("No account reads in this fixture."),
                    memoryEmbeddingFactory: _ => fixture.Embeddings);
                fixture.phase?.Invoke("final-owner-open-returned");
                if (capture)
                {
                    if (onBeforeCapture is not null) await onBeforeCapture(fixture);
                    fixture.Owner.Controller.SelectFileCandidate(Assert.Single(fixture.Owner.Controller.Scene.FileCandidates.Values).Id);
                    fixture.phase?.Invoke("capture-send-start");
                    var saved = await fixture.Owner.Ledger.SendAsync(ExactWords, Ct); Settle(); Assert.True(saved.Saved, saved.Message);
                    fixture.phase?.Invoke("capture-send-returned");
                }
                if (enabled && waitForCatchUp) await fixture.CatchUp();
                fixture.CanonicalBefore = Canonical(fixture.Owner); return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        internal async Task<HostMemoryStatus> CatchUp()
        {
            var through = Owner.Controller.Document.LastSequence;
            while (true)
            {
                var result = await Owner.RetryMemoryIndexAsync(Ct); Settle();
                if (result.QueryStatus is { State: HostMemoryState.Failed } status)
                {
                    try
                    {
                        TestContext.Current.TestOutputHelper?.WriteLine($"Controlled memory setup failure appState={result.State} " +
                            $"appFailure={result.Failure?.ToString() ?? "none"} hostState={status.State} hostFailure={status.Failure?.ToString() ?? "none"} " +
                            $"indexedThrough={status.IndexedThrough} observedThrough={status.ObservedThrough?.ToString() ?? "not-reported"} " +
                            $"observedAtUtcTicks={status.ObservedAt?.UtcTicks.ToString() ?? "not-reported"} pendingSequence={status.PendingSequence?.ToString() ?? "none"} " +
                            $"loadedFence={through} providerCalls={Volatile.Read(ref Embeddings.Calls)} providerDisposed={Embeddings.Disposed} callerCancelled={Ct.IsCancellationRequested}");
                    }
                    catch { /* Diagnostic output must not replace the original assertion. */ }
                }
                Assert.NotEqual(HostMemoryState.Failed, result.QueryStatus!.State);
                if (result.QueryStatus.State == HostMemoryState.CaughtUp && result.QueryStatus.IndexedThrough >= through) return result.QueryStatus;
            }
        }
        public async ValueTask DisposeAsync()
        {
            phase?.Invoke("fixture-dispose-start");
            foreach (var release in releases) release.TrySetResult();
            try
            {
                if (Owner is not null)
                {
                    phase?.Invoke("owner-dispose-start");
                    var pid = Owner.ProcessId; await Owner.DisposeAsync(); Settle();
                    phase?.Invoke("owner-dispose-returned");
                    Assert.Throws<ArgumentException>(() => { using var absent = Process.GetProcessById(pid); });
                }
            }
            finally { paths.Dispose(); phase?.Invoke("fixture-dispose-returned"); }
        }
    }

    internal sealed class ControlledEmbeddings : IEmbeddingGenerator<string, Embedding<float>>
    {
        internal int Calls; internal bool Disposed;
        internal readonly List<string> Texts = [];
        internal Func<CancellationToken, Task>? BeforeReturn;
        public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values,
            EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
        {
            var input = values.ToArray(); Interlocked.Increment(ref Calls); lock (Texts) Texts.AddRange(input);
            if (BeforeReturn is { } before) await before(cancellationToken);
            Assert.False(Disposed);
            return new(input.Select(_ => new Embedding<float>(new float[] { 1f }.Concat(new float[1023]).ToArray()) { ModelId = EmbeddingProfile.LocalBgeM3.Model }));
        }
        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() => Disposed = true;
    }
}
