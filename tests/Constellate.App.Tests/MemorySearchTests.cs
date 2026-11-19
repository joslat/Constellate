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

public sealed class MemorySearchTests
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
            var wordsLink = window.GetLogicalDescendants().OfType<Button>().Single(b => (b.Content as TextBlock)?.Text == "Your exact recorded sentence");
            wordsLink.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(ReplaySelectionKind.RecordedTurn, controller.SelectionKind);
            Assert.Equal(source, controller.SelectedRecordedTurn);
            Assert.Null(controller.ComposerCandidate); Assert.Null(controller.ComposerTarget); Assert.False(controller.CanCompose);
            controller.SetView(ReplayView.Timeline); Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            using (var frame = window.CaptureRenderedFrame()) Assert.NotNull(frame);
            var point = timeline.PositionOf(source.InteractionId)!.Value;
            var onWindow = timeline.TranslatePoint(point, window)!.Value;
            window.MouseMove(onWindow); window.MouseDown(onWindow, MouseButton.Left); window.MouseUp(onWindow, MouseButton.Left); Settle();
            Assert.Equal(ReplaySelectionKind.RecordedTurn, controller.SelectionKind);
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
        try
        {
            fixture.Owner.Controller.SetView(ReplayView.Memory); Settle();
            Find<TextBox>(window, "AskMemoryInput").Text = Question;
            Click(window, "AskMemory"); await window.ActionCompletion; Settle();
            Assert.Equal(MemorySearchState.Completed, fixture.Owner.MemorySearch.State); Assert.Empty(fixture.Owner.MemorySearch.Matches!);
            Assert.StartsWith("No recorded turns matched", Find<TextBlock>(window, "MemorySearchStatus").Text);
            Save(window, "memory-search-CONTROLLED-HEADLESS-empty.png");
            fixture.Embeddings.BeforeReturn = _ => throw new IOException("Controlled query failure");
            Click(window, "AskMemory"); await window.ActionCompletion; Settle();
            Assert.Equal(MemorySearchState.Unavailable, fixture.Owner.MemorySearch.State); Assert.Null(fixture.Owner.MemorySearch.Matches);
            Assert.StartsWith("Search is unavailable", Find<TextBlock>(window, "MemorySearchStatus").Text);
            Assert.Equal(Question, Find<TextBox>(window, "AskMemoryInput").Text);
            Save(window, "memory-search-CONTROLLED-HEADLESS-unavailable.png");
            var calls = fixture.Embeddings.Calls; fixture.Embeddings.BeforeReturn = null;
            Click(window, "RetryMemoryIndex"); await window.ActionCompletion; Settle();
            Assert.Null(fixture.Owner.MemorySearch.Matches); Assert.Equal(calls, fixture.Embeddings.Calls);
            Click(window, "AskMemory"); await window.ActionCompletion; Settle();
            Assert.Equal(MemorySearchState.Completed, fixture.Owner.MemorySearch.State);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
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
        internal LiveWorkspaceSession Owner { get; private set; } = null!;
        internal LiveWorkspaceTests.ControlledCoding Coding { get; private set; } = null!;
        internal ControlledEmbeddings Embeddings { get; } = new();
        internal string CanonicalBefore { get; private set; } = "";
        internal TaskCompletionSource ReleaseSignal() { var signal = Signal(); releases.Add(signal); return signal; }
        internal static async Task<Fixture> Open(bool enabled = true, bool capture = true)
        {
            var fixture = new Fixture();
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
                    await using (var initial = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action),
                        inputs => new LiveWorkspaceTests.ControlledCoding(inputs), Ct,
                        accountAllowanceReader: (_, _, _) => throw new InvalidOperationException("No account reads in this fixture."))) { }
                    var note = Path.Combine(repo, ".mind", "Revision", "revision.md");
                    var text = await File.ReadAllTextAsync(note, Ct);
                    await File.WriteAllTextAsync(note, text.Replace("Controlled initial rule.", "Controlled pending file rule.", StringComparison.Ordinal), Ct);
                }
                fixture.Owner = await LiveWorkspaceSession.OpenAsync(options with
                    { MemoryOllamaEndpoint = enabled ? new Uri("http://localhost:11434") : null },
                    action => Dispatcher.UIThread.Post(action), inputs => fixture.Coding = new(inputs), Ct,
                    accountAllowanceReader: (_, _, _) => throw new InvalidOperationException("No account reads in this fixture."),
                    memoryEmbeddingFactory: _ => fixture.Embeddings);
                if (capture)
                {
                    fixture.Owner.Controller.SelectFileCandidate(Assert.Single(fixture.Owner.Controller.Scene.FileCandidates.Values).Id);
                    var saved = await fixture.Owner.Ledger.SendAsync(ExactWords, Ct); Settle(); Assert.True(saved.Saved, saved.Message);
                }
                if (enabled) await fixture.CatchUp();
                fixture.CanonicalBefore = Canonical(fixture.Owner); return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        internal async Task CatchUp()
        {
            var through = Owner.Controller.Document.LastSequence;
            while (true)
            {
                var result = await Owner.RetryMemoryIndexAsync(Ct); Settle();
                Assert.NotEqual(HostMemoryState.Failed, result.QueryStatus!.State);
                if (result.QueryStatus.State == HostMemoryState.CaughtUp && result.QueryStatus.IndexedThrough >= through) return;
            }
        }
        public async ValueTask DisposeAsync()
        {
            foreach (var release in releases) release.TrySetResult();
            try
            {
                if (Owner is not null)
                {
                    var pid = Owner.ProcessId; await Owner.DisposeAsync(); Settle();
                    Assert.Throws<ArgumentException>(() => { using var absent = Process.GetProcessById(pid); });
                }
            }
            finally { paths.Dispose(); }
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
