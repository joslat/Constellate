using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.App.Tests;

public sealed class ReplayTests
{
    internal static ReplayDocument Story() => ReplayDocument.LoadAuthoredFixture(Path.Combine(AppContext.BaseDirectory, "Story", "checkpoint-story.events.jsonl"));

    [Fact]
    public async Task IsolatedRetractionReplayRequiresApprovalAndKeepsTheOriginalRuleAndDeliveries()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths();
        var story = Story();
        await using var process = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), Path.Combine(paths.Root, "replay-store")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(story.Workspace, Replay: true), ct);
        await RecordingReplay.LoadAuthoredAsync(store, story.Workspace, story.Events, ct);
        var id = Guid.NewGuid();
        const string reason = "  Exact draft words.\r\nKeep the evidence.  ";
        var proposed = Action(story.LastSequence + 1, RuleRetractionEvent.Propose, new
        {
            Retraction = new { id }, action = RuleRetractionEvent.Propose, Revision = new { id = "checkpoint-r2" }, reason
        });
        var approved = Action(proposed.Seq + 1, RuleRetractionEvent.Approve, new { Retraction = new { id }, action = RuleRetractionEvent.Approve });
        var activated = Action(approved.Seq + 1, RuleRetractionEvent.Activate, new
        {
            Retraction = new { id }, action = RuleRetractionEvent.Activate,
            Review = new
            {
                commit = new string('a', 40), tree = new string('b', 40), noteDigest = "sha256:" + new string('c', 64),
                PullRequest = new { repository = "fixture/repo", repositoryId = 75L, branch = "main", number = 7, head = new string('d', 40), reviewId = 100L }
            }
        });
        var invalid = await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(store, story.Workspace,
            [Record(activated with { Seq = proposed.Seq })], ct));
        Assert.Equal(MindStoreError.Conflict, invalid.Error);
        var restored = await RecordingReplay.LoadRecordedAsync(store, story.Workspace, [Record(proposed), Record(approved), Record(activated)], ct);
        Assert.All(restored, row => Assert.Equal(ExportStatus.NotApplicable, row.Metadata.Export));
        var replay = ReplayDocument.FromRecordedEvents(await ReplaySession.ReadCanonicalAsync(store, ct));
        Assert.Empty(replay.At(proposed.Seq - 1).RuleRetractions);
        var draft = replay.At(proposed.Seq).RuleRetractionFor("checkpoint-r2");
        Assert.NotNull(draft);
        Assert.Equal(reason, draft.Reason);
        Assert.Null(draft.ApprovalSource);
        var pending = replay.At(approved.Seq).RuleRetractionFor("checkpoint-r2");
        Assert.Equal(approved.SourceId, pending?.ApprovalSource);
        Assert.Null(pending?.Review);
        var final = replay.At(activated.Seq);
        Assert.Equal("fixture/repo", final.RuleRetractionFor("checkpoint-r2")?.Review?.Repository);
        Assert.Equal("checkpoint-r2", final.Heads["import.checkpoint"]);
        Assert.Contains(final.Deliveries, item => item.Revision == "checkpoint-r2");
        Assert.Empty(ReplayDocument.FromAuthoredEvents([.. story.Events, proposed, approved, activated]).At(activated.Seq).RuleRetractions);

        SceneEvent Action(long seq, string action, object data) => new(seq, RuleRetractionEvent.Source(id, action),
            story.Events[^1].At.AddSeconds(seq), story.Workspace, null, HarnessId.None, SceneKind.RuleRetractionChanged,
            Observed.Observed, JsonSerializer.SerializeToElement(data));
        static RecordedEvent Record(SceneEvent item) => new(item, new("retraction-test-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }

    [Fact]
    public async Task IsolatedRetentionReplayRequiresRecordedAuthorityAndExistingRevision()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths();
        var story = Story();
        await using var process = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), Path.Combine(paths.Root, "replay-store")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(story.Workspace, Replay: true), ct);
        var authored = Pin(story.LastSequence + 1, "checkpoint-r2");
        var saved = await RecordingReplay.LoadAuthoredAsync(store, story.Workspace, [.. story.Events, authored], ct);
        Assert.Equal(ProjectionDisposition.RawOnly, saved[^1].Metadata.Projection);
        var retention = Pin(authored.Seq + 1, "checkpoint-r2");
        Assert.Equal(ProjectionDisposition.Applied,
            Assert.Single(await RecordingReplay.LoadRecordedAsync(store, story.Workspace, [Recorded(retention)], ct)).Metadata.Projection);
        var missing = Pin(retention.Seq + 1, "imported-only-revision");
        var error = await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(store, story.Workspace, [Recorded(missing)], ct));
        Assert.Equal(MindStoreError.NotFound, error.Error);
        var replay = ReplayDocument.FromRecordedEvents(await ReplaySession.ReadCanonicalAsync(store, ct));
        Assert.Equal(retention.Seq, replay.LastSequence);
        Assert.False(replay.At(authored.Seq).IsRulePinned("checkpoint-r2"));
        Assert.True(replay.At(retention.Seq).IsRulePinned("checkpoint-r2"));

        SceneEvent Pin(long seq, string revision) => new(seq, RuleRetentionEvent.SourcePrefix + seq,
            story.Events[^1].At.AddSeconds(seq), story.Workspace, null, HarnessId.None, SceneKind.RuleRetentionChanged,
            Observed.Observed, JsonSerializer.SerializeToElement(new { ruleRetentionProtocol = RuleRetentionEvent.Protocol, Revision = new { id = revision }, pinned = true }));
        static RecordedEvent Recorded(SceneEvent change) => new(change, new("retention-test-" + change.Seq, change.Workspace, change.SourceId, change.Seq),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }

    [Fact]
    public void ThreeMomentsUseOnlyFactsAvailableAtTheClock()
    {
        var controller = new ReplayController(Story());
        Assert.Equal(14, controller.Scene.Seq);
        var candidate = controller.Scene.Rules["checkpoint-r2"];
        Assert.Null(candidate.Text);
        Assert.Null(candidate.At);
        Assert.Equal("checkpoint-r1", controller.Scene.Heads["import.checkpoint"]);
        Assert.Empty(controller.Scene.Words);
        Assert.Equal(3, controller.Scene.Sessions.Count);
        Assert.Equal([Observed.Inferred], controller.Scene.Bases);

        controller.ShowMoment(StoryMoment.Impact);
        Assert.Equal(16, controller.Scene.Seq);
        Assert.Equal("checkpoint-r2", controller.Scene.Heads["import.checkpoint"]);
        Assert.Equal("chat-1", Assert.Single(controller.Scene.StaleHolders("import.checkpoint")).Id);
        Assert.DoesNotContain(controller.Scene.StaleHolders("import.checkpoint"), session => session.Id is "chat-2" or "chat-3");

        controller.ShowMoment(StoryMoment.Passing);
        Assert.Equal(21, controller.Scene.Seq);
        Assert.Equal(24, controller.Scene.Checks["r2-17-before"].Rows);
        Assert.Null(controller.Scene.Sessions["chat-4"].Ended);
        Assert.Equal(["r2-17-before", "ImportBatch.cs@2", "chat-4", "ctx-import-02", "checkpoint-r2", "turn-10-47"], controller.Scene.Trace("r2-17-before"));
        Assert.Equal("The importer must save each row and its checkpoint together.", controller.Scene.Words["turn-10-47"].Text);
    }

    [Fact]
    public void ScrubbingAndTabChangesPreserveSelectionWithoutMutatingTheRecording()
    {
        var controller = new ReplayController(Story());
        controller.Select("ImportBatch.cs@1");
        controller.Seek(21);
        controller.SetTab(InspectorTab.Memory);
        Assert.Equal("ImportBatch.cs@1", controller.Selection);
        Assert.Equal(21, controller.Scene.Seq);
        Assert.Equal(InspectorTab.Memory, controller.Tab);
        controller.Seek(4);
        Assert.Equal("ImportBatch.cs@1", controller.Selection);
        Assert.Empty(controller.Scene.Artifacts);
        Assert.Equal(21, controller.Document.Events.Count);
        Assert.True(controller.IsReplay);
        Assert.False(controller.CanCompose);
    }

    [Fact]
    public void MalformedOrReorderedRecordingsStopRatherThanDroppingObservations()
    {
        var events = Story().Events;
        Assert.Throws<InvalidDataException>(() => ReplayDocument.FromAuthoredEvents(events.Reverse()));
        Assert.Throws<InvalidDataException>(() => ReplayDocument.FromAuthoredEvents([events[0], events[0] with { Seq = 2 }]));
        Assert.Throws<InvalidDataException>(() => ReplayDocument.FromAuthoredEvents([events[0], events[1] with { Workspace = "other" }]));
        var error = Assert.Throws<InvalidDataException>(() => ReplayDocument.FromAuthoredLines([SceneEventJson.Serialize(events[0]), "{bad"]));
        Assert.Contains("line 2", error.Message);
        Assert.Throws<InvalidDataException>(() => ReplayDocument.FromAuthoredLines([""]));
    }

    [Fact]
    public void StoreRawOnlyRecordsCannotManufactureDomainProvenance()
    {
        var story = Story();
        var records = story.Events.Select(item => new RecordedEvent(item,
            new EventReceipt("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(item.Kind == SceneKind.ToolReturned ? ProjectionDisposition.RawOnly : ProjectionDisposition.Applied,
                ExportStatus.NotApplicable, false)));
        var scene = ReplayDocument.FromRecordedEvents(records).At(21);
        Assert.Equal("ctx-review-02", Assert.Single(scene.Deliveries).Packet);
        Assert.Empty(scene.Trace("r2-17-before"));
        Assert.Equal(21, scene.Seq);
    }

    [Fact]
    public void ApprovalRetainsCandidateEvidenceAndActualHeadWithoutOptionalHints()
    {
        var events = Story().Events;
        var payload = JsonNode.Parse(events[14].Payload.GetRawText())!;
        payload["Candidate"] = new JsonObject { ["id"] = "checkpoint-r2" };
        payload["Revision"]!["id"] = "checkpoint-confirmed";
        payload.AsObject().Remove("SUPERSEDES");
        payload.AsObject().Remove("PROPOSED_BY");
        payload.AsObject().Remove("SUPPORTED_BY");
        var approval = events[14] with { Payload = JsonSerializer.SerializeToElement(payload) };
        var scene = ReplayDocument.FromAuthoredEvents(events.Take(14).Append(approval)).At(15);
        var approved = scene.Rules["checkpoint-confirmed"];
        Assert.Equal("checkpoint-r1", approved.Supersedes);
        Assert.Equal("chat-3", approved.Proposer);
        Assert.Equal("r1-17-before", approved.Evidence);
        Assert.Equal(["chat-1", "chat-3"], scene.StaleHolders("import.checkpoint").Select(session => session.Id).Order(StringComparer.Ordinal));
        Assert.Empty(scene.PendingProposals);
    }

    [Fact]
    public void MomentPresetsIgnoreRawOnlyAndUnrelatedVariants()
    {
        var story = Story().Events;
        var unrelated = story[0] with { SourceId = "test:unrelated-gate", Kind = SceneKind.InputNeeded,
            Payload = JsonSerializer.SerializeToElement(new { question = "Continue?" }) };
        var all = new[] { unrelated }.Concat(story.Select(item => item with { Seq = item.Seq + 1 })).ToList();
        all.Add(story[14] with { Seq = 23, SourceId = "test:raw-answer" });
        all.Add(story[20] with { Seq = 24, SourceId = "test:raw-check" });
        var records = all.Select(item => new RecordedEvent(item,
            new EventReceipt("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(item.SourceId.StartsWith("test:", StringComparison.Ordinal) ? ProjectionDisposition.RawOnly : ProjectionDisposition.Applied,
                ExportStatus.NotApplicable, false)));
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records));
        Assert.Equal(15, controller.Scene.Seq);
        controller.ShowMoment(StoryMoment.Impact);
        Assert.Equal(17, controller.Scene.Seq);
        controller.ShowMoment(StoryMoment.Passing);
        Assert.Equal(22, controller.Scene.Seq);
    }

    [Fact]
    public void StoreCompositionRetainsTheCanonicalReceiptAndCurrentRecoveryMetadata()
    {
        var item = Story().Events[0];
        var record = new RecordedEvent(item, new EventReceipt("receipt-1", item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(ProjectionDisposition.RawOnly, ExportStatus.Pending, true));
        var document = ReplayDocument.FromRecordedEvents([record]);
        Assert.Equal(ReplayOrigin.StoreRecording, document.Origin);
        var retained = Assert.Single(document.Records);
        Assert.Equal(record, retained);
        Assert.Equal(ExportStatus.Pending, retained.Metadata.Export);
        Assert.True(retained.Metadata.Late);
        Assert.Equal("receipt-1", retained.Receipt.Id);
        Assert.Empty(document.At(item.Seq).Rules);
        Assert.Equal(ReplayOrigin.AuthoredFixture, Story().Origin);
        Assert.Empty(Story().Records);
    }

    [Fact]
    public void AppliedInitialAssumptionBecomesHeadBeforeDeliveryAndKeepsHistoryOnConfirmation()
    {
        var at = DateTimeOffset.Parse("2026-11-16T10:00:00Z");
        const string ruleKey = "import.checkpoint";
        const string originalText = "Save the cursor, then write the row.";
        const string userText = "The importer must save each row and its checkpoint together.";
        SceneEvent Event(long seq, SceneKind kind, string? session, object payload) => new(seq, "live:" + seq, at,
            "checkpoint-lab", session, HarnessId.Copilot, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        SceneEvent[] events =
        [
            Event(1, SceneKind.SettingsChanged, null, new
            {
                Workspace = new { id = "checkpoint-lab", name = "Checkpoint Lab" },
                Task = new { id = "resume-import", goal = "Recover every input row" },
                Harness = new { id = "copilot", name = "GitHub Copilot" }
            }),
            Event(2, SceneKind.SessionStarted, "chat-1", new { role = "Implementer", Task = new { id = "resume-import" } }),
            Event(3, SceneKind.InputNeeded, "chat-1", new
            {
                Decision = new { key = ruleKey },
                Revision = new { id = "initial-r1", text = originalText, basis = "agent-inferred", state = "proposed", at },
                PROPOSED_BY = "chat-1", SUPPORTED_BY = Array.Empty<string>()
            }),
            Event(4, SceneKind.ToolReturned, "chat-1", new
            {
                tool = "read_decision", key = ruleKey, Packet = new { id = "initial-packet" },
                Revision = new { id = "initial-r1" }, basis = "tool returned"
            }),
            Event(5, SceneKind.InputAnswered, "chat-1", new
            {
                Decision = new { key = ruleKey }, Candidate = new { id = "initial-r1" },
                Revision = new { id = "confirmed-r2", text = userText, basis = "user-stated", state = "approved", at },
                Interaction = new { id = "initial-confirmation", author = "you", text = userText, at }
            })
        ];
        var document = ReplayDocument.FromRecordedEvents(events.Select(item => new RecordedEvent(item,
            new EventReceipt("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))));
        Assert.Empty(document.At(2).Heads);
        Assert.Equal("initial-r1", document.At(3).Heads.GetValueOrDefault(ruleKey));
        Assert.Equal("initial-r1", document.At(4).Heads.GetValueOrDefault(ruleKey));
        var confirmed = document.At(5);
        Assert.Equal("confirmed-r2", confirmed.Heads[ruleKey]);
        Assert.Equal("initial-r1", confirmed.Rules["confirmed-r2"].Supersedes);
        Assert.Equal("chat-1", confirmed.Rules["confirmed-r2"].Proposer);
        Assert.Equal(originalText, confirmed.Rules["initial-r1"].Text);
        Assert.Equal("agent-inferred", confirmed.Rules["initial-r1"].Basis);
        Assert.Equal("chat-1", Assert.Single(confirmed.StaleHolders(ruleKey)).Id);
        Assert.Empty(confirmed.PendingProposals);
        var replacementPending = Story().At(14);
        Assert.Equal("checkpoint-r1", replacementPending.Heads[ruleKey]);
        Assert.Equal("checkpoint-r2", Assert.Single(replacementPending.PendingProposals).Id);
    }

    [Fact]
    public void InstalledAssumptionDoesNotOpenAWaitingGate()
    {
        var document = AssumptionAndPendingReplacement();
        var initial = document.At(3);
        Assert.Equal("checkpoint-r1", initial.Heads["import.checkpoint"]);
        Assert.Empty(initial.PendingProposals);
        var replacement = document.At(8);
        Assert.Equal("checkpoint-r1", replacement.Heads["import.checkpoint"]);
        Assert.Equal("checkpoint-r2", Assert.Single(replacement.PendingProposals).Id);
    }

    [Fact]
    public void WaitingPresetSkipsInstalledAssumptionAndAnchorsItsReplacement()
    {
        var controller = new ReplayController(AssumptionAndPendingReplacement());
        Assert.Equal(8, controller.Scene.Seq);
        Assert.Equal("checkpoint-r2", controller.Selection);
        Assert.Equal("checkpoint-r2", Assert.Single(controller.Scene.PendingProposals).Id);
        Assert.Equal(14, new ReplayController(Story()).Scene.Seq);
    }

    internal static ReplayDocument AssumptionAndPendingReplacement()
    {
        var story = Story().Events;
        var bootstrap = JsonNode.Parse(story[0].Payload.GetRawText())!.AsObject();
        bootstrap.Remove("Decision");
        bootstrap.Remove("Revision");
        var at = story[2].At;
        var assumption = new SceneEvent(3, "live:first-assumption", at, "checkpoint-lab", "chat-1", HarnessId.Copilot,
            SceneKind.InputNeeded, Observed.Observed, JsonSerializer.SerializeToElement(new
            {
                Decision = new { key = "import.checkpoint" },
                Revision = new { id = "checkpoint-r1", text = "Save the cursor, then write the row.", basis = "agent-inferred", state = "proposed", at },
                PROPOSED_BY = "chat-1", SUPPORTED_BY = Array.Empty<string>()
            }));
        SceneEvent[] events =
        [
            story[0] with { Payload = JsonSerializer.SerializeToElement(bootstrap) },
            story[2] with { Seq = 2 }, assumption, story[3] with { Seq = 4 },
            story[4] with { Seq = 5 }, story[10] with { Seq = 6 },
            story[11] with { Seq = 7 }, story[13] with { Seq = 8 }
        ];
        return ReplayDocument.FromRecordedEvents(events.Select(item => new RecordedEvent(item,
            new EventReceipt("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))));
    }
}
