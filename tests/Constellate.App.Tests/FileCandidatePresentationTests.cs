using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit;

namespace Constellate.App.Tests;

public sealed class FileCandidatePresentationTests
{
    private const string FileCandidateId = "file-candidate-a";
    private const string SourceId = "source-a";
    private const string ProposedWords = "  Edited café rule.\r\n雪 e\u0301  ";

    [AvaloniaFact]
    public void CurrentFileEditHasASelectableOperationalCardWithoutInventedRevisionOrSession()
    {
        var controller = new ReplayController(ReplayDocument.Connected("workspace", [], Snapshot()));
        controller.Connect("Controlled lifecycle snapshot · no harness attached");
        controller.SetView(ReplayView.Memory);
        var view = new MemoryView(controller);
        view.Refresh();

        Assert.Single(controller.Scene.Rules);
        Assert.DoesNotContain(FileCandidateId, controller.Scene.Rules.Keys);
        Assert.Empty(controller.Scene.PendingProposals);
        Assert.Empty(controller.Scene.Sessions);
        Assert.Empty(controller.Scene.Words);
        var presence = PresenceProjection.Create(controller.Document, controller.Scene, null, null, DateTimeOffset.UtcNow);
        Assert.Equal(1, presence.Workspace.PendingFiles); Assert.Equal(0, presence.Workspace.PendingProposals);
        Assert.Equal(0, presence.Workspace.Sessions);
        var card = Assert.Single(view.GetLogicalDescendants().OfType<Button>(), button => button.Name == "MemoryFileCandidate0");
        Assert.Equal(FileCandidateId, card.Tag);
        Assert.Contains(card.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == ProposedWords);
        card.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(FileCandidateId, controller.Selection);
        Assert.Null(controller.ComposerCandidate);
        Assert.Equal(ReplaySelectionKind.FileCandidate, controller.SelectionKind);
        Assert.False(controller.CanCompose);
    }

    [Fact]
    public void AConnectedDocumentCopiesItsOperationalSnapshotAndNeverOverlaysHistory()
    {
        var snapshot = Snapshot();
        var candidates = snapshot.FileCandidates.ToArray();
        var sources = snapshot.Sources.ToArray();
        var original = snapshot with { FileCandidates = candidates, Sources = sources };
        var document = ReplayDocument.Connected("workspace", [], original);
        candidates[0] = candidates[0] with { ProposedText = "Changed after the read", State = MindFileCandidateState.Retired };
        sources[0] = sources[0] with { ObservedDigest = "changed-after-read" };
        var first = Assert.Single(document.LiveAtFence().FileCandidates.Values);
        Assert.Equal(ProposedWords, first.Candidate.ProposedText);
        Assert.Equal(Digest('d'), first.ObservedSourceDigest);
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, FileCandidateNode>)document.LiveAtFence().FileCandidates).Clear());
        Assert.Empty(document.At(0).FileCandidates);
        Assert.Empty(document.At(0).Rules);
        Assert.Single(document.LiveAtFence().Rules);
        Assert.Equal(ProposedWords, Assert.Single(document.LiveAtFence().FileCandidates.Values).Candidate.ProposedText);
    }

    [Fact]
    public async Task OnlyTheSelectedSourceOnAnOwnedConnectionCanUseTheFileComposer()
    {
        var probe = new ComposerCallsProbe(Snapshot());
        await using var borrowed = await LiveLedgerSession.ConnectAsync(probe, new(probe, "workspace", HarnessId.None), "workspace", action => action(), ct: TestContext.Current.CancellationToken);
        borrowed.Controller.SelectFileCandidate(FileCandidateId);
        Assert.False(borrowed.Controller.CanCompose);
        Assert.Contains("borrowed connection", borrowed.Controller.ComposerReason);
        Assert.False((await borrowed.SendAsync("Do not approve through a borrowed route", TestContext.Current.CancellationToken)).Saved);
        Assert.Empty(probe.Captures);

        var selected = Snapshot().Sources[0];
        var foreignCandidate = Snapshot().FileCandidates[0] with { SourceId = "source-b" };
        var foreign = selected with { Identity = selected.Identity with { SourceId = "source-b", WorktreeIdentity = "worktree-b" } };
        probe.State = Snapshot() with { Sources = [selected, foreign], FileCandidates = [foreignCandidate] };
        await using var owner = await LiveLedgerSession.ConnectOwnedAsync(probe, new(probe, "workspace"), "workspace", SourceId, action => action(), ct: TestContext.Current.CancellationToken);
        owner.Controller.SelectFileCandidate(FileCandidateId);
        Assert.False(owner.Controller.CanCompose);
        Assert.Contains("source is read-only", owner.Controller.ComposerReason);
        Assert.False((await owner.SendAsync("Wrong-source words", TestContext.Current.CancellationToken)).Saved);
        Assert.Empty(probe.Captures);
    }

    [Fact]
    public async Task AFileTargetKindDoesNotFallBackToACollidingLedgerIdOrLeakIntoHistory()
    {
        var probe = new ComposerCallsProbe(Snapshot() with { FileCandidates = [Snapshot().FileCandidates[0] with { Id = "head-a" }],
            Sources = [Snapshot().Sources[0] with { Notes = [Snapshot().Sources[0].Notes[0] with { ActiveCandidateId = "head-a" }] }] });
        await using var live = await LiveLedgerSession.ConnectOwnedAsync(probe, new(probe, "workspace"), "workspace", SourceId, action => action(), ct: TestContext.Current.CancellationToken);
        live.Controller.Select("head-a");
        Assert.Null(live.Controller.SelectedFileCandidate);
        Assert.False(live.Controller.CanCompose);
        live.Controller.SelectFileCandidate("head-a");
        Assert.True(live.Controller.CanCompose);
        Assert.Null(live.Controller.ComposerCandidate);
        Assert.Null(live.Controller.LedgerSelection);
        Assert.Equal(ReplaySelectionKind.FileCandidate, live.Controller.ComposerTarget!.Value.Kind);
        live.Controller.Seek(0);
        Assert.Empty(live.Controller.Scene.FileCandidates);
        Assert.False(live.Controller.CanCompose);
        Assert.Null(live.Controller.ComposerCandidate);
        live.Controller.ReturnToLive();
        Assert.True(live.Controller.CanCompose);
        Assert.Empty(probe.Captures);
    }

    [Fact]
    public async Task AnUncertainFileSendRetainsItsNoneRouteInteractionAndExactWords()
    {
        var probe = new ComposerCallsProbe(Snapshot()) { FailApprovalOnce = true };
        await using var live = await LiveLedgerSession.ConnectOwnedAsync(probe, new(probe, "workspace"), "workspace", SourceId, action => action(), ct: TestContext.Current.CancellationToken);
        live.Controller.SelectFileCandidate(FileCandidateId);
        const string exactWords = "  My actual café sentence.\r\n雪 🛰️ e\u0301  ";
        Assert.Empty(probe.Captures);
        var failed = await live.SendAsync(exactWords, TestContext.Current.CancellationToken);
        Assert.False(failed.Saved);
        Assert.Contains("draft is kept", failed.Message);
        Assert.DoesNotContain("private-provider-detail", failed.Message);
        Assert.True(live.Controller.CanCompose);
        Assert.True((await live.SendAsync(exactWords, TestContext.Current.CancellationToken)).Saved);
        Assert.Equal(2, probe.Captures.Count);
        Assert.All(probe.Captures, call =>
        {
            Assert.Equal(HarnessId.None, call.Event.Harness);
            Assert.Null(call.Event.Session);
            Assert.Equal(exactWords, call.Event.Payload.GetProperty("Interaction").GetProperty("text").GetString());
            Assert.True(call.Context.Capabilities.HasFlag(EventCapabilities.ComposerWords | EventCapabilities.HostIdentity));
        });
        Assert.Equal(SceneEventJson.Serialize(probe.Captures[0].Event), SceneEventJson.Serialize(probe.Captures[1].Event));
        Assert.Equal(probe.Approvals[0], probe.Approvals[1]);
        Assert.All(probe.Approvals, call => Assert.Equal(FileCandidateId, call.Candidate));
    }

    [Fact]
    public async Task SwitchingTargetKindWithTheSameIdAndWordsStartsANewLegacyRouteAttempt()
    {
        var at = DateTimeOffset.UnixEpoch.AddMinutes(1);
        var observed = new SceneEvent(1, "controlled-proposal-event", at, "workspace", "session-a", HarnessId.Copilot,
            SceneKind.InputNeeded, Observed.Observed, JsonSerializer.SerializeToElement(new
            {
                Decision = new { key = "import.checkpoint", scope = "workspace" },
                Revision = new { id = FileCandidateId, text = "Agent wording remains a proposal.", basis = "agent-inferred", state = "proposed", at },
                PROPOSED_BY = "session-a"
            }));
        var record = new RecordedEvent(observed, new("controlled-proposal-receipt", "workspace", observed.SourceId, 1),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
        var probe = new ComposerCallsProbe(Snapshot() with { CanonicalSeq = 1 }) { FailApprovalOnce = true, Records = [record] };
        await using var live = await LiveLedgerSession.ConnectOwnedAsync(probe, new(probe, "workspace"), "workspace", SourceId, action => action(), ct: TestContext.Current.CancellationToken);
        live.Controller.SelectFileCandidate(FileCandidateId);
        Assert.True(live.Controller.CanCompose);
        Assert.False((await live.SendAsync("Same human words", TestContext.Current.CancellationToken)).Saved);
        live.Controller.Select(FileCandidateId);
        Assert.True(live.Controller.CanCompose);
        Assert.NotNull(live.Controller.ComposerCandidate);
        Assert.True((await live.SendAsync("Same human words", TestContext.Current.CancellationToken)).Saved);
        Assert.Equal(HarnessId.None, probe.Captures[0].Event.Harness);
        Assert.Equal(HarnessId.Copilot, probe.Captures[1].Event.Harness);
        Assert.NotEqual(probe.Captures[0].Event.SourceId, probe.Captures[1].Event.SourceId);
        Assert.NotEqual(probe.Approvals[0].Words, probe.Approvals[1].Words);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CommittedFileApprovalWithLostAcknowledgementCanExplicitlyRetryOnlyItsOriginalCapture(bool removeCandidate)
    {
        var probe = new ComposerCallsProbe(Snapshot()) { CommitThenLoseAcknowledgement = true, RemoveCommittedCandidate = removeCandidate };
        await using var live = await LiveLedgerSession.ConnectOwnedAsync(probe, new(probe, "workspace"), "workspace", SourceId, action => action(), ct: TestContext.Current.CancellationToken);
        live.Controller.SelectFileCandidate(FileCandidateId);
        var window = App.CreateConnectedWindow(live);
        window.Show(); Dispatcher.UIThread.RunJobs();
        var input = window.GetLogicalDescendants().OfType<TextBox>().Single(box => box.Name == "ComposerInput");
        var send = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "SendButton");
        const string exactWords = "  Confirm my café words.\r\n雪 🛰️ e\u0301  ";
        void SetDraft(string text) { input.Text = text; Dispatcher.UIThread.RunJobs(); }
        SetDraft(exactWords);
        try
        {
            Assert.True(send.IsEnabled);
            Assert.False((await live.SendAsync(exactWords, TestContext.Current.CancellationToken)).Saved);
            // The boundary committed and published its coherent lifecycle/ledger before losing the ACK.
            Assert.True(live.Controller.FeedAvailable);
            Assert.Equal("committed-file-result", live.Controller.Scene.Heads["import.checkpoint"]);
            Assert.Equal(exactWords, live.Controller.Scene.Rules["committed-file-result"].Text);
            Assert.Equal(exactWords, Assert.Single(live.Controller.Scene.Words.Values).Text);
            Assert.False(live.Controller.CanCompose); // No fresh approval authority is resurrected.
            if (removeCandidate) Assert.Empty(live.Controller.Scene.FileCandidates);
            else Assert.Equal(MindFileCandidateState.Resolved, live.Controller.SelectedFileCandidate!.Candidate.State);
            Assert.Single(probe.Approvals);
            Assert.Equal(exactWords, input.Text);
            Assert.True(send.IsEnabled); // Regression: the retained explicit ACK retry must remain reachable.
            Assert.True(input.IsVisible); Assert.True(send.IsVisible);
            live.Controller.FeedUnavailable("Controlled retry feed loss"); Dispatcher.UIThread.RunJobs();
            Assert.False(send.IsEnabled); Assert.True(input.IsEffectivelyVisible); Assert.Equal(exactWords, input.Text);
            live.Controller.Receive(live.Controller.Document); Dispatcher.UIThread.RunJobs();
            Assert.True(send.IsEnabled); Assert.True(send.IsVisible); Assert.Single(probe.Approvals);

            live.Controller.SetView(ReplayView.Presence);
            Assert.False(live.CanRetryFileAcknowledgement); Assert.False(send.IsEnabled);
            Assert.Null(live.Controller.ComposerTarget);
            Assert.False((await live.SendAsync(exactWords, TestContext.Current.CancellationToken)).Saved);
            Assert.Single(probe.Approvals); // Presence cannot acknowledge a preserved approval behind its budget details.
            live.Controller.SetView(ReplayView.Workspace);
            Assert.True(live.CanRetryFileAcknowledgement); Assert.True(send.IsEnabled);

            SetDraft(exactWords + "edited");
            Assert.False(send.IsEnabled);
            Assert.False((await live.SendAsync(exactWords + "edited", TestContext.Current.CancellationToken)).Saved);
            Assert.Single(probe.Approvals);
            SetDraft(exactWords);
            Assert.True(send.IsEnabled);
            live.Controller.Select(FileCandidateId); // Same raw ID, wrong closed target kind.
            Assert.False(send.IsEnabled);
            Assert.False((await live.SendAsync(exactWords, TestContext.Current.CancellationToken)).Saved);
            live.Controller.SelectFileCandidate("another-file-candidate");
            Assert.False(send.IsEnabled);
            live.Controller.SelectFileCandidate(FileCandidateId);
            live.Controller.Seek(0);
            Assert.False(send.IsEnabled);
            Assert.False((await live.SendAsync(exactWords, TestContext.Current.CancellationToken)).Saved);
            live.Controller.ReturnToLive();
            Assert.True(send.IsEnabled);
            Assert.True(await live.RefreshAsync(TestContext.Current.CancellationToken));
            Assert.Single(probe.Approvals); // Refresh/selection never retries on the user's behalf.
            Assert.True((await live.SendAsync(exactWords, TestContext.Current.CancellationToken)).Saved);
            Assert.False(send.IsEnabled);
            Assert.Equal(2, probe.Captures.Count);
            Assert.Equal(2, probe.Approvals.Count);
            Assert.Equal(SceneEventJson.Serialize(probe.Captures[0].Event), SceneEventJson.Serialize(probe.Captures[1].Event));
            Assert.Equal(probe.Approvals[0], probe.Approvals[1]);
            Assert.All(probe.Captures, capture => Assert.Equal(HarnessId.None, capture.Event.Harness));
            Assert.Equal(2, live.Controller.Document.Records.Count);
            Assert.Single(live.Controller.Scene.Words);
            Assert.Empty(live.Controller.Scene.Sessions);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [Theory]
    [InlineData(MindFileCandidateState.Retired)]
    [InlineData(MindFileCandidateState.Superseded)]
    [InlineData(MindFileCandidateState.Resolved)]
    public async Task NonPendingOperationalStatesNeverEnableApproval(MindFileCandidateState state)
    {
        var snapshot = Snapshot();
        var probe = new ComposerCallsProbe(snapshot with { FileCandidates = [snapshot.FileCandidates[0] with { State = state }] });
        await using var live = await LiveLedgerSession.ConnectOwnedAsync(probe, new(probe, "workspace"), "workspace", SourceId, action => action(), ct: TestContext.Current.CancellationToken);
        live.Controller.SelectFileCandidate(FileCandidateId);
        Assert.False(live.Controller.CanCompose);
        Assert.False((await live.SendAsync("No obsolete approval", TestContext.Current.CancellationToken)).Saved);
        Assert.Empty(probe.Captures);
    }

    [Fact]
    public async Task ChangedExpectedHeadAndMissingActiveNoteRemainReadOnly()
    {
        var snapshot = Snapshot();
        var imported = snapshot.ImportedClaims[0];
        var graph = imported.Claims with
        {
            Decisions = [new("import.checkpoint", "workspace", "new-head")],
            Revisions = [imported.Claims.Revisions[0] with { State = "superseded" }, new("new-head", "Actual newer rule.", "user-stated", "approved", DateTimeOffset.UnixEpoch.AddMinutes(1))],
            Supersedes = [new("new-head", "head-a")]
        };
        var probe = new ComposerCallsProbe(snapshot with { ImportedClaims = [imported with { Claims = graph }] });
        await using var live = await LiveLedgerSession.ConnectOwnedAsync(probe, new(probe, "workspace"), "workspace", SourceId, action => action(), ct: TestContext.Current.CancellationToken);
        live.Controller.SelectFileCandidate(FileCandidateId);
        Assert.False(live.Controller.CanCompose);
        Assert.Contains("rule changed", live.Controller.ComposerReason);
        probe.State = snapshot with { LifecycleVersion = 2, Sources = [snapshot.Sources[0] with { Notes = [] }] };
        Assert.True(await live.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.False(live.Controller.CanCompose);
        Assert.Contains("no longer a current", live.Controller.ComposerReason);
        Assert.Empty(probe.Captures);
    }

    [Fact]
    public async Task AResolvedOrReplacedSnapshotRetiresSelectionWithoutAutomaticApproval()
    {
        var probe = new ComposerCallsProbe(Snapshot());
        await using var live = await LiveLedgerSession.ConnectOwnedAsync(probe, new(probe, "workspace"), "workspace", SourceId, action => action(), ct: TestContext.Current.CancellationToken);
        live.Controller.SelectFileCandidate(FileCandidateId);
        Assert.True(live.Controller.CanCompose);
        var resolved = Snapshot().FileCandidates[0] with { State = MindFileCandidateState.Resolved, ResultRevision = "actual-result", Interaction = "actual-words" };
        probe.State = Snapshot() with { LifecycleVersion = 2, FileCandidates = [resolved] };
        Assert.True(await live.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.False(live.Controller.CanCompose);
        Assert.Contains("was approved", live.Controller.ComposerReason);
        probe.State = Snapshot() with { LifecycleVersion = 3, FileCandidates = [] };
        Assert.True(await live.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.False(live.Controller.CanCompose);
        Assert.Empty(live.Controller.Scene.FileCandidates);
        probe.State = Snapshot();
        Assert.False(await live.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.False(live.Controller.FeedAvailable);
        Assert.Empty(live.Controller.Scene.FileCandidates);
        Assert.Empty(probe.Captures);
        Assert.Empty(probe.Approvals);
    }

    [AvaloniaFact]
    public void FileInspectorShowsObservedFactsAndNoInventedProposerBasisOrTime()
    {
        var controller = new ReplayController(ReplayDocument.Connected("workspace", [], Snapshot()));
        controller.Connect("Controlled lifecycle snapshot · no harness attached");
        controller.SelectFileCandidate(FileCandidateId, InspectorTab.Inspector);
        var window = new MainWindow(controller);
        var text = window.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text).ToArray();
        Assert.Contains("Operational file edit · not a revision or an agent proposal", text);
        Assert.Contains("Proposer, evidence, basis and observation time: not reported.", text);
        Assert.Contains("Proposed-text digest: " + Digest('b'), text);
        Assert.Contains("Observed-source digest: " + Digest('d'), text);
        Assert.Contains("Published-source digest: " + Digest('c'), text);
        Assert.Contains("File edits are discovered when this workspace opens; ledger refresh does not reread disk.", text);
        Assert.Contains("Harness · not reported", text); // "usage not reported" is kept at Full detail.
        Assert.Empty(controller.Scene.Sessions);
        Assert.Empty(controller.Scene.Words);
        controller.SetView(ReplayView.Memory);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
            var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
            frame.Save(Path.Combine(directory, "file-edit-controlled-preview.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        }
        finally { window.Close(); }
    }

    private static SharedMindState Snapshot()
    {
        var identity = new MindSourceIdentity("workspace", SourceId, "repository-a", "worktree-a", ".mind",
            new string('1', 40), new string('2', 40));
        var graph = new MindGraph([new("import.checkpoint", "workspace", "head-a")],
            [new("head-a", "Original historical words.", "user-stated", "approved", DateTimeOffset.UnixEpoch)],
            [], [], [], [new("Revision", "head-a", "Revision/head-a.md", Digest('a'))]);
        var candidate = new MindFileCandidate(FileCandidateId, SourceId, "Revision:head-a", 1, "head-a",
            ProposedWords, Digest('b'), MindFileCandidateState.Pending, null, null);
        var source = new MindSourceCheckpoint(identity, 1, Digest('c'), Digest('d'),
            [new("Revision:head-a", 1, Digest('e'), Digest('a'), FileCandidateId, null)], true);
        return new(1, 0, [source], [new(SourceId, "import-a", Digest('c'), graph)], [candidate]);
    }

    private static string Digest(char value) => "sha256:" + new string(value, 64);

    /// <summary>Captures calls at the port only; implements no approval, head or candidate business logic.</summary>
    private sealed class ComposerCallsProbe(SharedMindState state) : IMindStore, ISharedMindLifecycle
    {
        public SharedMindState State { get; set; } = state;
        public bool FailApprovalOnce { get; set; }
        public bool CommitThenLoseAcknowledgement { get; set; }
        public bool RemoveCommittedCandidate { get; init; }
        public RecordedEvent[] Records { get; set; } = [];
        public List<(SceneEvent Event, EventContext Context)> Captures { get; } = [];
        public List<(string Candidate, InteractionRef Words)> Approvals { get; } = [];
        public Task<SharedMindState> ReadSharedMindStateAsync(CancellationToken ct) { ct.ThrowIfCancellationRequested(); return Task.FromResult(State); }
        public Task<MindLoadResult> ReconcileMindAsync(MindSnapshot snapshot, MindSourceContext source, CancellationToken ct) => throw new NotSupportedException();
        public Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct)
        { ct.ThrowIfCancellationRequested(); return Task.FromResult(new EventPage(Records.Where(record => record.Event.Seq > afterSeq).ToArray(), null)); }
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested(); Captures.Add((observed, context));
            if (CommitThenLoseAcknowledgement || Records.Any(record => record.Event.SourceId == observed.SourceId))
            {
                var existing = Records.SingleOrDefault(record => record.Event.SourceId == observed.SourceId);
                if (existing is not null) return Task.FromResult(existing);
                var captured = new RecordedEvent(observed with { Seq = 1 }, new("committed-words-receipt", "workspace", observed.SourceId, 1),
                    new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
                Records = [captured];
                return Task.FromResult(captured);
            }
            var canonical = observed with { Seq = Captures.Count };
            return Task.FromResult(new RecordedEvent(canonical, new("controlled-receipt-" + Captures.Count, canonical.Workspace, canonical.SourceId, canonical.Seq),
                new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
        }
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested(); Approvals.Add((revisionId, yourWords));
            if (CommitThenLoseAcknowledgement)
            {
                CommitThenLoseAcknowledgement = false;
                var captured = Records[0].Event;
                var interaction = captured.Payload.GetProperty("Interaction");
                var text = interaction.GetProperty("text").GetString()!;
                var approved = new SceneEvent(2, "committed-approval", captured.At, "workspace", null, HarnessId.None,
                    SceneKind.InputAnswered, Observed.Observed, JsonSerializer.SerializeToElement(new
                    {
                        Decision = new { key = "import.checkpoint", scope = "workspace" }, Candidate = new { id = FileCandidateId },
                        Revision = new { id = "committed-file-result", text, basis = "user-stated", state = "approved", at = captured.At },
                        Interaction = interaction, SUPERSEDES = "head-a"
                    }));
                Assert.True(SceneEventValidation.ValidatePayload(approved));
                Records = [Records[0], new(approved, new("committed-approval-receipt", "workspace", approved.SourceId, 2),
                    new(ProjectionDisposition.Applied, ExportStatus.Succeeded, false))];
                var candidate = State.FileCandidates[0] with { State = MindFileCandidateState.Resolved, ResultRevision = "committed-file-result", Interaction = yourWords.Id };
                State = State with { LifecycleVersion = 2, CanonicalSeq = 2, FileCandidates = RemoveCommittedCandidate ? [] : [candidate],
                    Sources = [State.Sources[0] with { Notes = [] }] };
                throw new MindStoreException(MindStoreError.StoreUnavailable, "committed-response-lost");
            }
            if (FailApprovalOnce) { FailApprovalOnce = false; throw new MindStoreException(MindStoreError.StoreUnavailable, "private-provider-detail"); }
            return Task.FromResult(new Revision("controlled-port-result", "Port response only", "user-stated", "approved", DateTimeOffset.UnixEpoch, true));
        }
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
    }
}
