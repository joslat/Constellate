using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;
using Xunit;

namespace Constellate.App.Tests;

public sealed class LiveLedgerTests
{
    [Fact]
    public async Task LifecycleFenceDefersLaterTailAndRejectsMissingPrefixOrRegressedVersionWithoutWrites()
    {
        var records = SampleRecords(); var probe = new LifecycleProbe(records) { State = new(1, 1, [], [], []) };
        await using var live = await ConnectProbe(probe);
        Assert.Single(live.Controller.Document.Records); Assert.Equal(1, live.Controller.Scene.Seq);
        probe.State = new(2, 3, [], [], []);
        Assert.True(await live.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.Equal(3, live.Controller.Document.Records.Count);
        probe.State = new(1, 3, [], [], []);
        Assert.False(await live.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.Equal(3, live.Controller.Document.Records.Count); Assert.False(live.Controller.FeedAvailable);
        var incomplete = new LifecycleProbe(records) { State = new(3, 4, [], [], []) };
        await Assert.ThrowsAsync<InvalidDataException>(() => ConnectProbe(incomplete));
        Assert.Equal(0, probe.Writes); Assert.Equal(0, incomplete.Writes);
    }

    [AvaloniaFact]
    public async Task TypedSendPreservesExactWordsThroughActualHostAndStoreAndReplayCannotApprove()
    {
        await using var fixture = await ConnectedFixture.OpenAsync();
        await using var live = await fixture.ConnectAsync(action => Dispatcher.UIThread.Post(action));
        var controller = live.Controller;
        controller.Select(fixture.Pending.Id, InspectorTab.Inspector);
        var window = App.CreateConnectedWindow(live);
        window.Show(); Settle();
        var input = Find<TextBox>(window, "ComposerInput");
        var send = Find<Button>(window, "SendButton");
        try
        {
            Assert.True(input.IsEnabled);
            const string words = "  Save each row + checkpoint together.\r\n雪 🛰️ e\u0301  ";
            input.Focus(); window.KeyTextInput(words); Settle();
            Assert.Equal(words, input.Text);
            Assert.Empty(controller.Scene.Words);
            controller.SetTab(InspectorTab.Conversation); Settle();
            Assert.False(input.IsEffectivelyVisible || send.IsEnabled);
            send.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(window.ActionCompletion.IsCompleted);
            Assert.Empty(controller.Scene.Words);
            controller.SetTab(InspectorTab.Inspector); Settle();
            Assert.Equal(words, input.Text);
            Assert.True(send.IsEnabled);
            Assert.Equal(fixture.Initial.Id, Assert.Single(await fixture.Store.ListDecisionsAsync(null, CancellationToken.None)).Head.Id);
            SaveRender(window, "live-pending-controlled.png");
            Assert.Contains(window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text?.Contains("Controlled test · no harness attached", StringComparison.Ordinal) == true);
            var before = DateTimeOffset.UtcNow;
            send.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await UntilAsync(() => controller.ComposerStatus == "Your exact sentence was saved.");
            var after = DateTimeOffset.UtcNow;
            Assert.Equal("", input.Text);
            var head = Assert.Single(await fixture.Store.ListDecisionsAsync(null, CancellationToken.None)).Head;
            Assert.Equal(words, head.Text);
            Assert.Equal(head.Id, controller.Scene.Heads["import.checkpoint"]);
            var captured = Assert.Single(controller.Scene.Words.Values);
            Assert.Equal(words, captured.Text);
            Assert.Equal("you", captured.Author);
            Assert.StartsWith("interaction:", captured.Id);
            Assert.InRange(captured.At, before, after);
            var count = controller.Document.Records.Count;
            controller.Seek(2); Settle();
            Assert.False(input.IsEnabled);
            Assert.False(send.IsEnabled);
            Assert.False((await live.SendAsync("No replay approval", TestContext.Current.CancellationToken)).Saved);
            Assert.Equal(count, (await ReplaySession.ReadCanonicalAsync(fixture.Store)).Count);
            controller.ReturnToLive();
            SaveRender(window, "live-approved-controlled.png");
        }
        finally { window.Close(); await window.ConnectionShutdown; }
        // The connection borrowed these lifetimes. Closing the window did not dispose them.
        Assert.Single(await fixture.Store.ListDecisionsAsync(null, CancellationToken.None));
        using var client = new HttpClient();
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await client.GetAsync(fixture.Host.Address)).StatusCode);
    }

    [AvaloniaFact]
    public async Task UnsentDraftKeepsAutomaticallyOpenedComposerVisibleWhileFeedIsUnavailable()
    {
        var ct = TestContext.Current.CancellationToken;
        var manifest = Path.Combine(AppContext.BaseDirectory, "Story", "recordings", "first-live-claude", "manifest.json");
        var package = await RecordedReplayPackage.LoadAsync(manifest, ct);
        var records = package.Records.TakeWhile(record => record.Event.Kind is not (SceneKind.TurnEnded or SceneKind.InputAnswered)).ToArray();
        await using var probe = new ReadProbe(records);
        await using var live = await LiveLedgerSession.ConnectAsync(probe, new ComposerService(probe, package.Workspace),
            package.Workspace, action => Dispatcher.UIThread.Post(action), ct: ct);
        var controller = live.Controller;
        var proposal = Assert.Single(controller.Scene.PendingProposals);
        controller.Select(proposal.Id, InspectorTab.Inspector);
        var window = App.CreateConnectedWindow(live);
        window.Show();
        Settle();
        try
        {
            // The Workspace opens on the graph, which keeps the Inspector open. This test is about the summary view,
            // where the composer opens only when it can act or holds a draft.
            Find<Button>(window, "ShowConnections").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle();
            var input = Find<TextBox>(window, "ComposerInput");
            var send = Find<Button>(window, "SendButton");
            var status = Find<TextBlock>(window, "ComposerState");
            Assert.True(input.IsEffectivelyVisible);
            Assert.True(input.IsEnabled);
            Assert.False(send.IsEnabled);

            probe.Items = [];
            Assert.False(await live.RefreshAsync(ct));
            Settle();
            Assert.False(input.IsEffectivelyVisible);

            probe.Items = records;
            Assert.True(await live.RefreshAsync(ct));
            Settle();
            var scene = controller.Scene;
            const string draft = "  Preserve each row with its checkpoint.\nKeep these exact words.  ";
            input.Text = draft;
            Settle();
            Assert.True(send.IsEnabled);

            probe.Items = [];
            Assert.False(await live.RefreshAsync(ct));
            Settle();
            Assert.Same(scene, controller.Scene);
            Assert.Equal(proposal.Id, controller.Selection);
            Assert.True(input.IsEffectivelyVisible);
            Assert.True(input.IsReadOnly);
            Assert.False(input.IsEnabled);
            Assert.False(send.IsEnabled);
            Assert.Equal(draft, input.Text);
            Assert.Equal("Ledger connection unavailable. Your draft is kept.", status.Text);

            probe.Items = records;
            Assert.True(await live.RefreshAsync(ct));
            Settle();
            Assert.True(input.IsEnabled);
            Assert.True(send.IsEnabled);
            Assert.Equal(draft, input.Text);
            Assert.Equal(0, probe.Writes);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task CompetingApprovalKeepsDraftAndShowsOnlyCanonicalWinner()
    {
        await using var fixture = await ConnectedFixture.OpenAsync();
        await using var live = await fixture.ConnectAsync(action => Dispatcher.UIThread.Post(action));
        live.Controller.Select(fixture.Pending.Id, InspectorTab.Inspector);
        var window = App.CreateConnectedWindow(live); window.Show(); Settle();
        try
        {
            var input = Find<TextBox>(window, "ComposerInput");
            input.Focus(); window.KeyTextInput("My unchanged draft"); Settle();
            var competing = await fixture.Store.ProposeRevisionAsync(new(ConnectedFixture.Workspace, "chat-1"), "import.checkpoint", "Competing proposal", [new("controlled-check")], CancellationToken.None);
            var winner = await fixture.Host.Composer.ApproveAsync(competing.Id, "other-human-interaction", "Actual winning sentence", DateTimeOffset.UtcNow);
            Find<Button>(window, "SendButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await UntilAsync(() => live.Controller.ComposerStatus?.StartsWith("The rule changed", StringComparison.Ordinal) == true);
            Assert.Equal("My unchanged draft", input.Text);
            Assert.Equal(winner.Id, live.Controller.Scene.Heads["import.checkpoint"]);
            Assert.Equal("Actual winning sentence", Assert.Single(await fixture.Store.ListDecisionsAsync(null, CancellationToken.None)).Head.Text);
            Assert.DoesNotContain(live.Controller.Scene.Rules.Values, rule => rule.Basis == "user-stated" && rule.Text == "My unchanged draft");
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [Fact]
    public async Task LiveTailRetainsPausedClockSelectionAndViewAndRawEventsWithoutProjectingThem()
    {
        await using var fixture = await ConnectedFixture.OpenAsync();
        await using var live = await fixture.ConnectAsync(action => action());
        var controller = live.Controller;
        controller.SetView(ReplayView.Memory); controller.Select(fixture.Pending.Id); controller.Seek(2);
        var at = controller.Scene.At;
        var session = controller.Scene.Sessions["chat-1"];
        var raw = await fixture.RecordRawAsync();
        Assert.True(await live.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.Equal(2, controller.Scene.Seq);
        Assert.Equal(at, controller.Scene.At);
        Assert.Equal(fixture.Pending.Id, controller.Selection);
        Assert.Equal(ReplayView.Memory, controller.View);
        Assert.Equal(session, controller.Scene.Sessions["chat-1"]);
        Assert.False(controller.CanCompose);
        Assert.Equal(raw.Receipt, controller.Document.Records[^1].Receipt);
        controller.ReturnToLive();
        Assert.Equal(raw.Event.Seq, controller.Scene.Seq);
        Assert.Equal(raw.Event.At, controller.Scene.At);
        Assert.Equal(ProjectionDisposition.RawOnly, controller.Document.Records[^1].Metadata.Projection);
        Assert.Empty(controller.Scene.Words);
        Assert.Equal(fixture.Pending.Id, controller.Selection);
        Assert.True(controller.CanCompose);
    }

    /// <summary>
    /// U1: the reader tells a read with nothing new from a changed one itself, so a poll that finds nothing costs the window nothing.
    /// Nothing new: the same document, no change raised. The shared mind alone changed: received. A lost feed: the same read restores it.
    /// </summary>
    [Fact]
    public async Task AnUnchangedReadLeavesTheWindowAloneWhileAChangedMindOrALostFeedIsReceived()
    {
        var ct = TestContext.Current.CancellationToken;
        var probe = new LifecycleProbe(SampleRecords()) { State = new(1, 3, [], [], []) };
        await using var live = await ConnectProbe(probe);
        var document = live.Controller.Document;
        var changes = 0; live.Controller.Changed += (_, _) => changes++;
        Assert.True(await live.RefreshAsync(ct));
        Assert.True(await live.RefreshAsync(ct));
        Assert.Same(document, live.Controller.Document);
        Assert.Equal(0, changes);

        probe.State = new(2, 3, [], [], []);
        Assert.True(await live.RefreshAsync(ct));
        Assert.NotSame(document, live.Controller.Document);
        Assert.Equal(1, changes);

        live.Controller.FeedUnavailable("Controlled interruption");
        Assert.False(live.Controller.FeedAvailable);
        Assert.True(await live.RefreshAsync(ct));
        Assert.True(live.Controller.FeedAvailable);
        Assert.Null(live.Controller.FeedError);
        Assert.Equal(3, changes);
        Assert.Equal(0, probe.Writes);
    }

    [Fact]
    public async Task MetadataOnlyRefreshUpdatesExportWithoutChangingClockOrSelection()
    {
        var item = SampleRecords()[0];
        var probe = new ReadProbe([item with { Metadata = item.Metadata with { Export = ExportStatus.Pending } }]);
        await using var live = await ConnectProbe(probe);
        live.Controller.Select("selected");
        var clock = live.Controller.Scene.At;
        probe.Items = [item with { Metadata = item.Metadata with { Export = ExportStatus.Succeeded } }];
        Assert.True(await live.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.Equal(ExportStatus.Succeeded, live.Controller.Document.Records[0].Metadata.Export);
        Assert.Equal(clock, live.Controller.Scene.At);
        Assert.Equal("selected", live.Controller.Selection);
        Assert.Equal(0, probe.Writes);
    }

    [Fact]
    public async Task UncertainApprovalRetryUsesTheSameActualComposerCaptureAndDoesNotDuplicateWords()
    {
        await using var fixture = await ConnectedFixture.OpenAsync();
        var boundary = new ComposerFault(fixture.Store);
        await using var live = await LiveLedgerSession.ConnectAsync(fixture.Store, new ComposerService(boundary, ConnectedFixture.Workspace),
            ConnectedFixture.Workspace, action => action(), ct: TestContext.Current.CancellationToken);
        live.Controller.Select(fixture.Pending.Id);
        const string words = "  Literal retry\r\n雪 🛰️  ";
        var first = await live.SendAsync(words, TestContext.Current.CancellationToken);
        Assert.False(first.Saved);
        Assert.DoesNotContain("provider-secret", first.Message, StringComparison.Ordinal);
        Assert.True(live.Controller.CanCompose);
        Assert.Equal(fixture.Initial.Id, live.Controller.Scene.Heads["import.checkpoint"]);
        var captured = Assert.Single(live.Controller.Scene.Words.Values);
        Assert.Equal(words, captured.Text); // Capture is durable even when approval could not be confirmed.
        Assert.True((await live.SendAsync(words, TestContext.Current.CancellationToken)).Saved);
        var final = Assert.Single(live.Controller.Scene.Words.Values);
        Assert.Equal(captured, final);
        Assert.Equal(2, boundary.Captures.Count);
        Assert.Equal(SceneEventJson.Serialize(boundary.Captures[0]), SceneEventJson.Serialize(boundary.Captures[1]));
        Assert.Equal(words, Assert.Single(await fixture.Store.ListDecisionsAsync(null, TestContext.Current.CancellationToken)).Head.Text);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CommittedRuleApprovalWithLostReplyRecognizesTheExactLedgerReceipt(bool loseFirstReadback)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fixture = await ConnectedFixture.OpenAsync();
        var boundary = new ComposerFault(fixture.Store, loseReplyAfterApproval: true, loseFirstReadback);
        await using var live = await LiveLedgerSession.ConnectAsync(loseFirstReadback ? boundary : fixture.Store, new ComposerService(boundary, ConnectedFixture.Workspace),
            ConnectedFixture.Workspace, action => Dispatcher.UIThread.Post(action), ct: ct);
        live.Start(TimeSpan.FromHours(1)); // Exercise the exact failed and succeeding reads under test control.
        live.Controller.SetView(ReplayView.Timeline);
        live.Controller.Select(fixture.Pending.Id, InspectorTab.Inspector);
        var window = App.CreateConnectedWindow(live); window.Show(); Settle();
        try
        {
            const string words = "  Keep the accepted text\r\n雪 🛰️  ";
            const string editedDraft = "Text edited while checking the recorded outcome.";
            var input = Find<TextBox>(window, "ComposerInput");
            var send = Find<Button>(window, "SendButton");
            input.Text = words; Settle();
            Assert.True(input.IsEffectivelyVisible && send.IsEffectivelyVisible && send.IsEnabled);
            send.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await window.ActionCompletion.WaitAsync(ct);
            Settle();
            if (loseFirstReadback)
            {
                Assert.StartsWith("Approval was not confirmed", live.Controller.ComposerStatus, StringComparison.Ordinal);
                Assert.False(live.Controller.FeedAvailable);
                Assert.Equal(words, input.Text);
                input.Text = editedDraft;
                live.Controller.Seek(live.Controller.Scene.Seq);
                Assert.True(await live.RefreshAsync(ct));
                Settle();
                Assert.StartsWith("Approval was not confirmed", live.Controller.ComposerStatus, StringComparison.Ordinal);
                live.Controller.ReturnToLive();
                Assert.True(await live.RefreshAsync(ct));
                Settle();
            }

            var approved = Assert.Single(live.CanonicalSnapshot, record => record.Event.Kind == SceneKind.InputAnswered &&
                record.Event.Payload.TryGetProperty("Candidate", out var candidate) && candidate.GetProperty("id").GetString() == fixture.Pending.Id);
            var capture = Assert.Single(boundary.Captures);
            Assert.Equal(capture.Payload.GetProperty("Interaction").GetProperty("id").GetString(),
                approved.Event.Payload.GetProperty("Interaction").GetProperty("id").GetString());
            Assert.Equal(words, Assert.Single(await fixture.Store.ListDecisionsAsync(null, ct)).Head.Text);
            Assert.Equal(1, boundary.ApprovalCalls);
            var expected = loseFirstReadback
                ? "Your previous approval was confirmed in the ledger. Your current draft was kept."
                : "Your exact sentence was saved in the ledger.";
            Assert.StartsWith(expected, live.Controller.ComposerStatus, StringComparison.Ordinal);
            Assert.Equal(loseFirstReadback ? editedDraft : "", input.Text);
            Assert.False(send.IsEnabled);
            Assert.False(live.Controller.CanCompose);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [Fact]
    public async Task PagedCanonicalReadsKeepEveryReceiptInSequenceAndHonorPreCancellation()
    {
        var records = SampleRecords();
        var probe = new ReadProbe(records) { PageLength = 1 };
        await using var live = await ConnectProbe(probe);
        Assert.Equal(records.Select(item => item.Receipt), live.Controller.Document.Records.Select(item => item.Receipt));
        Assert.Equal(new long[] { 0, 1, 2 }, probe.Cursors);
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => LiveLedgerSession.ConnectAsync(probe,
            new ComposerService(probe, "checkpoint-lab"), "checkpoint-lab", action => action(), ct: cancelled.Token));
        Assert.Equal(3, probe.Cursors.Count);
    }

    [Theory]
    [InlineData("reordered")]
    [InlineData("receipt")]
    [InlineData("rewritten")]
    [InlineData("projection")]
    [InlineData("removed")]
    public async Task CorruptedOrRewrittenPrefixKeepsLastVerifiedFrameAndDisablesComposer(string damage)
    {
        var original = SampleRecords();
        var probe = new ReadProbe(original);
        await using var live = await ConnectProbe(probe);
        var document = live.Controller.Document;
        probe.Items = damage switch
        {
            "reordered" => original.Reverse().ToArray(),
            "receipt" => [original[0] with { Receipt = original[0].Receipt with { SourceId = "wrong-source" } }, .. original.Skip(1)],
            "rewritten" => [original[0] with { Event = original[0].Event with { How = Observed.Reported } }, .. original.Skip(1)],
            "projection" => [original[0] with { Metadata = original[0].Metadata with { Projection = ProjectionDisposition.RawOnly } }, .. original.Skip(1)],
            _ => original.Take(1).ToArray()
        };
        Assert.False(await live.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.Same(document, live.Controller.Document);
        Assert.False(live.Controller.FeedAvailable);
        Assert.False(live.Controller.CanCompose);
        probe.Items = original;
        Assert.True(await live.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.True(live.Controller.FeedAvailable);
        Assert.Equal(0, probe.Writes);
    }

    [Fact]
    public async Task ClosingCancelsOwnedReadAndSuppressesQueuedUiUpdatesWithoutDisposingBorrowedStore()
    {
        var probe = new ReadProbe(SampleRecords());
        var queued = new List<Action>();
        await using var live = await LiveLedgerSession.ConnectAsync(probe, new ComposerService(probe, "checkpoint-lab"), "checkpoint-lab", queued.Add, ct: TestContext.Current.CancellationToken);
        Assert.True(await live.RefreshAsync(TestContext.Current.CancellationToken));
        var document = live.Controller.Document;
        probe.Block = true;
        live.Start(TimeSpan.FromMilliseconds(10));
        await probe.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
        await live.DisposeAsync();
        foreach (var action in queued) action();
        Assert.Same(document, live.Controller.Document);
        Assert.True(probe.Cancelled);
        Assert.False(live.Controller.FeedAvailable);
        Assert.False(probe.Disposed);
        Assert.Equal(0, probe.Writes);
        Assert.Throws<ObjectDisposedException>(() => live.Start());
    }

    [AvaloniaFact]
    public async Task ConnectedEmptyLedgerShowsNoInventedWorkspaceTaskOrProposal()
    {
        var probe = new ReadProbe([]);
        await using var live = await LiveLedgerSession.ConnectAsync(probe, new ComposerService(probe, "checkpoint-lab"),
            "checkpoint-lab", action => Dispatcher.UIThread.Post(action), ct: TestContext.Current.CancellationToken);
        // Hold the retained background reader until the window is listening, then verify its publication.
        var releaseRead = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        probe.ReadRelease = releaseRead;
        live.Start(TimeSpan.FromMilliseconds(10));
        var window = App.CreateConnectedWindow(live); window.Show(); Settle();
        try
        {
            Assert.Equal(0, live.Controller.Scene.Seq);
            Assert.Null(live.Controller.Scene.At);
            Assert.Empty(live.Controller.Scene.Rules);
            Assert.Null(live.Controller.Scene.Task);
            Assert.Equal("checkpoint-lab", live.Controller.Scene.WorkspaceName);
            Assert.False(Find<Button>(window, "SendButton").IsEnabled);
            live.Controller.SetView(ReplayView.Timeline); Settle();
            live.Controller.SetView(ReplayView.Memory); Settle();
            var publishedOnUi = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            live.Controller.Changed += (_, _) => publishedOnUi.TrySetResult(Dispatcher.UIThread.CheckAccess());
            await probe.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
            // Unchanged reads are silent; a genuine tail still publishes on the UI dispatcher.
            var expected = SampleRecords(); probe.Items = expected;
            releaseRead.SetResult();
            Assert.True(await publishedOnUi.Task.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken));
            Assert.True(live.Controller.FeedAvailable);
            Assert.Equal(expected.Select(record => record.Receipt), live.Controller.Document.Records.Select(record => record.Receipt));
            Assert.Equal(expected.Select(record => SceneEventJson.Serialize(record.Event)), live.Controller.Document.Records.Select(record => SceneEventJson.Serialize(record.Event)));
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task HarnessFilterLeavesTheLiveDraftAndTargetIntactAcrossARefreshAndHistory()
    {
        var story = ReplayTests.Story();
        var records = story.Events.Take(14).Select(item => Record(item.Session == "chat-2" ? item with { Harness = HarnessId.ClaudeCode } : item)).ToArray();
        await using var probe = new ReadProbe(records);
        await using var live = await LiveLedgerSession.ConnectAsync(probe, new ComposerService(probe, story.Workspace),
            story.Workspace, action => Dispatcher.UIThread.Post(action), ct: TestContext.Current.CancellationToken);
        var controller = live.Controller;
        var waiting = Assert.Single(controller.Scene.PendingProposals);
        controller.Select(waiting.Id, InspectorTab.Inspector);
        var target = controller.ComposerTarget;
        var window = App.CreateConnectedWindow(live);
        window.Show(); Settle();
        try
        {
            var draft = Find<TextBox>(window, "ComposerInput");
            draft.Text = "Controlled draft   with exact spaces.";
            var send = Find<Button>(window, "SendButton");
            var claude = Find<Button>(window, "HarnessFilterClaudeCode");
            Assert.True(claude.IsEffectivelyVisible);
            claude.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.Equal(HarnessId.ClaudeCode, controller.HarnessFilter);
            Assert.True(controller.FollowingLive && controller.CanCompose && send.IsEnabled);
            Assert.Equal(target, controller.ComposerTarget);

            var tail = story.Events[6] with { Seq = 15, SourceId = "scope-late-observed-start", Session = "fresh-codex", Harness = HarnessId.Codex };
            probe.Items = [.. records, Record(tail)];
            Assert.True(await live.RefreshAsync(TestContext.Current.CancellationToken));
            await UntilAsync(() => controller.Scene.Seq == 15);
            Assert.Equal(HarnessId.ClaudeCode, controller.HarnessFilter);
            Assert.Equal(target, controller.ComposerTarget);
            Assert.True(controller.FollowingLive && controller.CanCompose && send.IsEnabled);
            Assert.Equal("Controlled draft   with exact spaces.", draft.Text);

            controller.Seek(14);
            Settle();
            Assert.False(controller.CanCompose || send.IsEnabled);
            Assert.Equal(waiting.Id, controller.Selection);
            Assert.Equal("Controlled draft   with exact spaces.", draft.Text);
            controller.ReturnToLive();
            Settle();
            Assert.True(controller.CanCompose && send.IsEnabled);
            Assert.Equal(target, controller.ComposerTarget);
            Assert.Equal(0, probe.Writes);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
        static RecordedEvent Record(SceneEvent item) => new(item,
            new("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }

    private static Task<LiveLedgerSession> ConnectProbe(ReadProbe probe) => LiveLedgerSession.ConnectAsync(probe,
        new ComposerService(probe, "checkpoint-lab"), "checkpoint-lab", action => action(), ct: TestContext.Current.CancellationToken);
    private static RecordedEvent[] SampleRecords() => ReplayTests.Story().Events.Take(3).Select(item => new RecordedEvent(item,
        new("event:" + item.SourceId, item.Workspace, item.SourceId, item.Seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))).ToArray();
    private static T Find<T>(Window window, string name) where T : Control => window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static async Task UntilAsync(Func<bool> predicate)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        while (!predicate()) { Settle(); await Task.Delay(15, deadline.Token); }
        Settle();
    }
    private static void SaveRender(Window window, string name)
    {
        Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var folder = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    // Narrow read-page fault probe, not a second ledger: every domain operation fails.
    private class ReadProbe(RecordedEvent[] items) : IMindStore, IAsyncDisposable
    {
        public RecordedEvent[] Items { get; set; } = items;
        public bool Block { get; set; }
        public TaskCompletionSource? ReadRelease { get; set; }
        public bool Cancelled { get; private set; }
        public bool Disposed { get; private set; }
        public int Writes { get; private set; }
        public int PageLength { get; init; }
        public List<long> Cursors { get; } = [];
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct)
        {
            Cursors.Add(afterSeq);
            if (ReadRelease is { } release)
            {
                Entered.TrySetResult();
                await release.Task.WaitAsync(ct);
            }
            if (Block)
            {
                Entered.TrySetResult();
                try { await Task.Delay(Timeout.InfiniteTimeSpan, ct); }
                catch (OperationCanceledException) { Cancelled = true; throw; }
            }
            // Intentionally do not repair order/identity: the reader must reject corrupt pages.
            if (PageLength > 0)
            {
                var remaining = Items.Where(item => item.Event.Seq > afterSeq).ToArray();
                var page = remaining.Take(PageLength).ToArray();
                return new(page, remaining.Length > page.Length ? page[^1].Event.Seq : null);
            }
            return new(Items, null);
        }
        private Task<T> NoWrite<T>() { Writes++; throw new InvalidOperationException("This probe cannot write."); }
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => NoWrite<Packet>();
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => NoWrite<Revision>();
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct) => NoWrite<Revision>();
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct) => NoWrite<RecordedEvent>();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
        public ValueTask DisposeAsync() { Disposed = true; return ValueTask.CompletedTask; }
    }

    private sealed class LifecycleProbe(RecordedEvent[] items) : ReadProbe(items), ISharedMindLifecycle
    {
        public SharedMindState State { get; set; } = new(0, 0, [], [], []);
        public Task<SharedMindState> ReadSharedMindStateAsync(CancellationToken ct) { ct.ThrowIfCancellationRequested(); return Task.FromResult(State); }
        public Task<MindLoadResult> ReconcileMindAsync(MindSnapshot snapshot, MindSourceContext source, CancellationToken ct) => throw new NotSupportedException();
    }

    // Drops either the first approval request or the reply from the real store.
    private sealed class ComposerFault(IMindStore store, bool loseReplyAfterApproval = false, bool loseFirstReadback = false) : IMindStore
    {
        public List<SceneEvent> Captures { get; } = [];
        public int ApprovalCalls { get; private set; }
        private int loseRead;
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct)
        { Captures.Add(observed); return store.RecordAsync(observed, context, ct); }
        public async Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct)
        {
            var drops = ++ApprovalCalls == 1;
            if (drops && !loseReplyAfterApproval) throw new MindStoreException(MindStoreError.StoreUnavailable, "provider-secret");
            var result = await store.ApproveRevisionAsync(revisionId, yourWords, ct);
            if (drops)
            {
                if (loseFirstReadback) Interlocked.Exchange(ref loseRead, 1);
                throw new MindStoreException(MindStoreError.StoreUnavailable, "provider-secret");
            }
            return result;
        }
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct)
        {
            if (Interlocked.Exchange(ref loseRead, 0) != 0)
                throw new MindStoreException(MindStoreError.StoreUnavailable, "provider-secret");
            return store.ReadEventsAsync(afterSeq, pageSize, ct);
        }
    }

    private sealed class ConnectedFixture(RelateProcess process, RelateMindStore store, MindHost host, Revision initial, Revision pending) : IAsyncDisposable
    {
        public const string Workspace = "checkpoint-lab";
        public RelateMindStore Store { get; } = store;
        public MindHost Host { get; } = host;
        public Revision Initial { get; } = initial;
        public Revision Pending { get; } = pending;
        public Task<LiveLedgerSession> ConnectAsync(Action<Action> dispatch) => LiveLedgerSession.ConnectAsync(Store, Host.Composer, Workspace,
            dispatch, "Controlled test · no harness attached", TestContext.Current.CancellationToken);
        public static async Task<ConnectedFixture> OpenAsync()
        {
            var ct = TestContext.Current.CancellationToken;
            var directory = Path.Combine(AppContext.BaseDirectory, "ReplayRuns", "live-" + Guid.NewGuid().ToString("N"));
            var child = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), directory), ct);
            RelateMindStore? store = null; MindHost? host = null;
            try
            {
                store = await RelateMindStore.OpenAsync(child.Driver, new(Workspace, Bootstrap: new("Controlled live test",
                    [new("resume-import", "Recover all rows")], [new(HarnessId.Copilot, "GitHub Copilot")])), ct);
                var sample = ReplayTests.Story().Events[2] with { Seq = 0, SourceId = "controlled-session", At = DateTimeOffset.UtcNow, How = Observed.Inferred };
                await store.RecordAsync(sample, new(Workspace, "chat-1", HarnessId.Copilot, "controlled-test", Observed.Inferred, EventCapabilities.Lifecycle), ct);
                var initial = await store.ProposeRevisionAsync(new(Workspace, "chat-1"), "import.checkpoint", "Save the cursor, then write the row.", [], ct);
                await store.ReadDecisionAsync(new(Workspace, "chat-1"), "import.checkpoint", ct);
                // Controlled input observations exercise the app boundary; no real recovery run is claimed here.
                var file = new SceneEvent(0, "controlled-file", DateTimeOffset.UtcNow, Workspace, "chat-1", HarnessId.Copilot,
                    SceneKind.FileWritten, Observed.Inferred, JsonSerializer.SerializeToElement(new
                    { Artifact = new { id = "controlled-import", path = "src/ImportBatch.cs", digest = "controlled-test-version" } }));
                await store.RecordAsync(file, new(Workspace, "chat-1", HarnessId.Copilot, "controlled-test", Observed.Inferred, EventCapabilities.Files), ct);
                var at = DateTimeOffset.UtcNow;
                var check = new SceneEvent(0, "controlled-check-event", at, Workspace, null, HarnessId.Copilot,
                    SceneKind.CheckRecorded, Observed.Inferred, JsonSerializer.SerializeToElement(new
                    { Check = new { id = "controlled-check", passed = false, at }, Artifact = new { id = "controlled-import" } }));
                await store.RecordAsync(check, new(Workspace, null, HarnessId.Copilot, "controlled-check-recorder", Observed.Inferred, EventCapabilities.Checks), ct);
                var pending = await store.ProposeRevisionAsync(new(Workspace, "chat-1"), "import.checkpoint", "Save each row with its checkpoint.", [new("controlled-check")], ct);
                host = await MindHost.StartAsync(store, new(Workspace, [new(Guid.NewGuid().ToString("N"), "controlled-agent", "chat-1", HarnessId.Copilot, canUseTools: true)]), ct);
                return new(child, store, host, initial, pending);
            }
            catch
            {
                if (host is not null) await host.DisposeAsync();
                if (store is not null) await store.DisposeAsync();
                await child.DisposeAsync(); throw;
            }
        }
        public Task<RecordedEvent> RecordRawAsync()
        {
            var item = new SceneEvent(0, "controlled-raw", DateTimeOffset.UtcNow, Workspace, "chat-1", HarnessId.Copilot,
                SceneKind.UsageRead, Observed.Reported, JsonSerializer.SerializeToElement(new { note = "usage not available" }));
            return Store.RecordAsync(item, new(Workspace, "chat-1", HarnessId.Copilot, "controlled-test", Observed.Reported, EventCapabilities.None), CancellationToken.None);
        }
        public async ValueTask DisposeAsync()
        {
            try { await Host.DisposeAsync(); }
            finally { try { await Store.DisposeAsync(); } finally { await process.DisposeAsync(); } }
        }
    }
}
