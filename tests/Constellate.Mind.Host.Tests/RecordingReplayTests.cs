using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class RecordingReplayTests
{
    [Fact]
    public async Task RetractionReplayPreservesRawHistoryAndRestoresOnlyRecordedActivationAuthority()
    {
        var id = Guid.Parse("6b24a68f-84c7-4be5-9fa5-8eb0e584ea02");
        var activation = Event(1, SceneKind.RuleRetractionChanged, new
        {
            Retraction = new { id }, action = RuleRetractionEvent.Activate,
            Review = new
            {
                commit = new string('a', 40), tree = new string('b', 40), noteDigest = "sha256:" + new string('c', 64),
                PullRequest = new { repository = "fixture/repo", repositoryId = 75L, branch = "main", number = 7, head = new string('d', 40), reviewId = 100L }
            }
        }) with
        {
            SourceId = RuleRetractionEvent.Source(id, RuleRetractionEvent.Activate),
            Session = null, Harness = HarnessId.None, How = Observed.Observed
        };

        var applied = new ReplayPort();
        Assert.Equal(ProjectionDisposition.Applied,
            Assert.Single(await RecordingReplay.LoadRecordedAsync(applied, "workspace", [Record(activation, ProjectionDisposition.Applied)])).Metadata.Projection);
        var owner = Assert.Single(applied.Calls).Context;
        Assert.Equal(RuleRetractionEvent.Owner, owner.SourceOwner);
        Assert.True(owner.Capabilities.HasFlag(EventCapabilities.RuleRetraction));
        var authored = new ReplayPort();
        Assert.Equal(ProjectionDisposition.RawOnly,
            Assert.Single(await RecordingReplay.LoadAuthoredAsync(authored, "workspace", [activation])).Metadata.Projection);
        var recorded = new ReplayPort();
        Assert.Equal(ProjectionDisposition.RawOnly,
            Assert.Single(await RecordingReplay.LoadRecordedAsync(recorded, "workspace", [Record(activation, ProjectionDisposition.RawOnly)])).Metadata.Projection);
        Assert.False(Assert.Single(authored.Calls).Context.Capabilities.HasFlag(EventCapabilities.RuleRetraction));
        Assert.False(Assert.Single(recorded.Calls).Context.Capabilities.HasFlag(EventCapabilities.RuleRetraction));
        var legacy = activation with { Payload = JsonSerializer.SerializeToElement(new
        {
            Retraction = new { id }, action = RuleRetractionEvent.Activate,
            Review = new { commit = new string('a', 40), tree = new string('b', 40), noteDigest = "sha256:" + new string('c', 64) }
        }) };
        var legacyReplay = new ReplayPort();
        var rawLegacy = Assert.Single(await RecordingReplay.LoadRecordedAsync(legacyReplay, "workspace",
            [Record(legacy, ProjectionDisposition.RawOnly)]));
        Assert.Equal(ProjectionDisposition.RawOnly, rawLegacy.Metadata.Projection);
        Assert.Equal(legacy.Payload.GetRawText(), rawLegacy.Event.Payload.GetRawText());
        var assertedLegacy = new ReplayPort();
        await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(assertedLegacy, "workspace",
            [Record(legacy, ProjectionDisposition.Applied)]));
        Assert.Empty(assertedLegacy.Calls);
    }

    [Fact]
    public async Task TaskCreationReplayDoesNotUpgradeAnAuthoredOrRawReceipt()
    {
        var task = Event(1, SceneKind.TaskCreated, new { Task = new { id = "task-user", goal = "Private controlled brief" } }) with
        { SourceId = TaskCreationEvent.SourcePrefix + "one", Session = null, Harness = HarnessId.None, How = Observed.Observed };
        var authored = new ReplayPort();
        var fromAuthored = Assert.Single(await RecordingReplay.LoadAuthoredAsync(authored, "workspace", [task]));
        Assert.Equal(ProjectionDisposition.RawOnly, fromAuthored.Metadata.Projection);
        Assert.False(Assert.Single(authored.Calls).Context.Capabilities.HasFlag(EventCapabilities.TaskCreation));

        var recorded = new ReplayPort();
        var fromRaw = Assert.Single(await RecordingReplay.LoadRecordedAsync(recorded, "workspace", [Record(task, ProjectionDisposition.RawOnly)]));
        Assert.Equal(ProjectionDisposition.RawOnly, fromRaw.Metadata.Projection);
        Assert.False(Assert.Single(recorded.Calls).Context.Capabilities.HasFlag(EventCapabilities.TaskCreation));
    }

    [Fact]
    public async Task AppliedHandoverHistoryRestoresOnlyItsRecordedRoleWhileRawAndAuthoredStayRaw()
    {
        var request = Event(1, SceneKind.HandoffRequested, new
        {
            handoverProtocol = "handover-v1", Handoff = new
            {
                id = "handoff:1", task = "task", goal = "Resume the selected task.", from = "source", to = "recipient", targetHarness = "ClaudeCode",
                Git = new { repository = "repo:1", folder = "checkout", branch = "main", commit = new string('a', 40), dirty = false, dirtyOverride = false },
                note = "", transcript = (object?)null
            }
        }) with { SourceId = "host:handoff-request:1", Session = "source", How = Observed.Observed };
        var context = Event(2, SceneKind.ToolReturned, new { handoverProtocol = "handover-v1", tool = "read_handover", Handoff = new { id = "handoff:1" },
            requiredKeys = Array.Empty<string>(), basis = "tool returned" }) with { SourceId = "host:handoff-context:1", Session = "recipient", Harness = HarnessId.ClaudeCode, How = Observed.Observed };
        var continued = Event(3, SceneKind.SessionContinued, new { handoverProtocol = "handover-v1", Handoff = new { id = "handoff:1" },
            Context = new { sourceId = context.SourceId }, Packets = Array.Empty<object>(), basis = "tool returned" })
            with { SourceId = "host:handoff-continued:1", Session = "recipient", Harness = HarnessId.ClaudeCode, How = Observed.Observed };
        foreach (var observed in new[] { request, context, continued })
        {
            var port = new ReplayPort();
            Assert.Equal(ProjectionDisposition.Applied, Assert.Single(await RecordingReplay.LoadRecordedAsync(port, "workspace", [Record(observed, ProjectionDisposition.Applied)])).Metadata.Projection);
            Assert.Equal("constellate-handover", Assert.Single(port.Calls).Context.SourceOwner);
            Assert.True(port.Calls[0].Context.Capabilities.HasFlag(EventCapabilities.Bootstrap));
            Assert.False(port.Calls[0].Context.Capabilities.HasFlag(EventCapabilities.ComposerWords));
            foreach (var recorded in new[] { false, true })
            {
                var restricted = new ReplayPort();
                var result = recorded ? await RecordingReplay.LoadRecordedAsync(restricted, "workspace", [Record(observed, ProjectionDisposition.RawOnly)]) :
                    await RecordingReplay.LoadAuthoredAsync(restricted, "workspace", [observed]);
                Assert.Equal(ProjectionDisposition.RawOnly, Assert.Single(result).Metadata.Projection);
            }
            var invalid = new ReplayPort();
            await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(invalid, "workspace",
                [Record(observed with { SourceId = "external:impossible" }, ProjectionDisposition.Applied)]));
            Assert.Empty(invalid.Calls);
        }
    }

    [Fact]
    public async Task AppliedRecordedResetBalanceRestoresWithoutUpgradingRawOrAuthoredInput()
    {
        var at = DateTimeOffset.UnixEpoch;
        var entry = Event(1, SceneKind.SettingsChanged, new
        {
            resetBalanceProtocol = "claude-user-reset-v1", ResetBalance = new
            { kind = "weekly", count = 2, expiry = "not-reported", expiresAt = (DateTimeOffset?)null, basis = "user-entered", enteredAt = at }
        }) with { SourceId = "host:reset-balance:recorded", Session = null, Harness = HarnessId.ClaudeCode, How = Observed.Observed };
        var port = new ReplayPort();
        var restored = Assert.Single(await RecordingReplay.LoadRecordedAsync(port, "workspace", [Record(entry, ProjectionDisposition.Applied)]));
        Assert.Equal(ProjectionDisposition.Applied, restored.Metadata.Projection);
        var context = Assert.Single(port.Calls).Context;
        Assert.True(context.Capabilities.HasFlag(EventCapabilities.Bootstrap)); // Factory replay-only authority, refused by a live store.
        Assert.False(context.Capabilities.HasFlag(EventCapabilities.ComposerWords));
        var invalid = new ReplayPort();
        await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(invalid, "workspace",
            [Record(entry with { SourceId = "external:impossible-applied" }, ProjectionDisposition.Applied)]));
        Assert.Empty(invalid.Calls);
        foreach (var recorded in new[] { false, true })
        {
            var restricted = new ReplayPort();
            var result = recorded
                ? await RecordingReplay.LoadRecordedAsync(restricted, "workspace", [Record(entry, ProjectionDisposition.RawOnly)])
                : await RecordingReplay.LoadAuthoredAsync(restricted, "workspace", [entry]);
            Assert.Equal(ProjectionDisposition.RawOnly, Assert.Single(result).Metadata.Projection);
            Assert.Equal("constellate-recording-replay", Assert.Single(restricted.Calls).Context.SourceOwner);
        }
    }

    [Fact]
    public async Task AppliedObservedWorktreeReplayRestoresOnlyItsExactTrustedSnapshot()
    {
        var at = DateTimeOffset.UnixEpoch.ToOffset(TimeSpan.FromHours(5.5));
        var observed = Event(1, SceneKind.WorktreeObserved, new
        {
            worktreeProtocol = "worktree-v1", Worktree = new { id = "checkout", repository = "repository", folder = "feature", branch = (string?)null }
        }) with { At = at, How = Observed.Observed };
        var port = new ReplayPort();
        var result = Assert.Single(await RecordingReplay.LoadRecordedAsync(port, "workspace", [Record(observed, ProjectionDisposition.Applied)]));
        Assert.Equal(ProjectionDisposition.Applied, result.Metadata.Projection);
        Assert.Equal(new WorktreeEventBinding("checkout", "repository", "feature", null, at), Assert.Single(port.Calls).Context.Worktree);
        foreach (var raw in new[] { true, false })
        {
            var restricted = new ReplayPort();
            var replay = raw ? await RecordingReplay.LoadRecordedAsync(restricted, "workspace", [Record(observed, ProjectionDisposition.RawOnly)])
                : await RecordingReplay.LoadAuthoredAsync(restricted, "workspace", [observed]);
            Assert.Equal(ProjectionDisposition.RawOnly, Assert.Single(replay).Metadata.Projection);
            Assert.Null(Assert.Single(restricted.Calls).Context.Worktree);
        }
    }

    [Theory]
    [InlineData(Observed.Reported)]
    [InlineData(Observed.Inferred)]
    public async Task NonObservedAppliedWorktreeFailsBeforeAnyAppend(Observed how)
    {
        var first = Event(1, SceneKind.SessionStarted, new { });
        var observed = Event(2, SceneKind.WorktreeObserved, new { worktreeProtocol = "worktree-v1",
            Worktree = new { id = "checkout", repository = "repository", folder = "feature", branch = "feature" } }) with { How = how };
        var port = new ReplayPort();
        await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(port, "workspace",
            [Record(first, ProjectionDisposition.Applied), Record(observed, ProjectionDisposition.Applied)]));
        Assert.Empty(port.Calls);
    }

    [Theory]
    [InlineData(SceneKind.RunStarted)]
    [InlineData(SceneKind.RunMemberStarted)]
    [InlineData(SceneKind.RunMemberEnded)]
    [InlineData(SceneKind.RunEnded)]
    public async Task AppliedRecordedRunRestoresOnlyItsExplicitTrustedBinding(SceneKind kind)
    {
        var member = kind is SceneKind.RunMemberStarted or SceneKind.RunMemberEnded;
        var payload = new Dictionary<string, object>
        {
            ["runProtocol"] = "observed-subagents-v1",
            ["Run"] = kind == SceneKind.RunStarted ? new { id = "group", origin = "derived-session-group" } : new { id = "group" }
        };
        if (member) payload["Member"] = new { id = "child" };
        var observed = Event(1, kind, payload) with { How = Observed.Observed, Harness = HarnessId.ClaudeCode };
        var port = new ReplayPort();
        var restored = Assert.Single(await RecordingReplay.LoadRecordedAsync(port, "workspace", [Record(observed, ProjectionDisposition.Applied)]));
        Assert.Equal(ProjectionDisposition.Applied, restored.Metadata.Projection);
        Assert.Equal(new RunEventBinding("group", member ? "child" : null), Assert.Single(port.Calls).Context.Run);
    }

    [Theory]
    [InlineData(SceneKind.RunStarted)]
    [InlineData(SceneKind.RunMemberStarted)]
    [InlineData(SceneKind.RunMemberEnded)]
    [InlineData(SceneKind.RunEnded)]
    public async Task RawOnlyRecordedRunNeverAcquiresRunAuthority(SceneKind kind)
    {
        var payload = new Dictionary<string, object> { ["runProtocol"] = "observed-subagents-v1",
            ["Run"] = kind == SceneKind.RunStarted ? new { id = "group", origin = "derived-session-group" } : new { id = "group" } };
        if (kind is SceneKind.RunMemberStarted or SceneKind.RunMemberEnded) payload["Member"] = new { id = "child" };
        var observed = Event(1, kind, payload) with { How = Observed.Observed, Harness = HarnessId.ClaudeCode };
        var port = new ReplayPort();
        var restored = Assert.Single(await RecordingReplay.LoadRecordedAsync(port, "workspace", [Record(observed, ProjectionDisposition.RawOnly)]));
        Assert.Equal(ProjectionDisposition.RawOnly, restored.Metadata.Projection); Assert.Null(Assert.Single(port.Calls).Context.Run);
        Assert.Equal(EventCapabilities.HostIdentity, port.Calls[0].Context.Capabilities);
    }

    [Fact]
    public async Task HistoricalAuthoredRunMarkerRemainsRawAndCannotRestoreAnAppliedRun()
    {
        var observed = Event(1, SceneKind.RunStarted, new { Run = new { id = "historical-group" }, extra = "historical payload" });
        var port = new ReplayPort();
        Assert.Equal(ProjectionDisposition.RawOnly, Assert.Single(await RecordingReplay.LoadAuthoredAsync(port, "workspace", [observed])).Metadata.Projection);
        Assert.Null(Assert.Single(port.Calls).Context.Run);
        var invalid = new ReplayPort();
        await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(invalid, "workspace", [Record(observed, ProjectionDisposition.Applied)]));
        Assert.Empty(invalid.Calls);
    }

    [Fact]
    public async Task ReportedAppliedRunFailsWholeInputValidationBeforeAppend()
    {
        var first = Event(1, SceneKind.SessionStarted, new { });
        var invalid = Event(2, SceneKind.RunStarted, new { runProtocol = "observed-subagents-v1", Run = new { id = "group", origin = "derived-session-group" } });
        var port = new ReplayPort();
        await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(port, "workspace",
            [Record(first, ProjectionDisposition.Applied), Record(invalid, ProjectionDisposition.Applied)]));
        Assert.Empty(port.Calls);
    }

    [Fact]
    public async Task AuthoredReplayUsesPrivateAuthorityAndPreservesHowOffsetAndSequenceWithoutComposerProvenance()
    {
        var store = new ReplayPort();
        var at = new DateTimeOffset(2026, 11, 16, 11, 47, 0, TimeSpan.FromHours(1));
        var words = Event(1, SceneKind.TurnEnded, new { Interaction = new { id = "words", author = "you", text = "Exact words", at } }) with { At = at };
        var raw = Event(3, SceneKind.UsageRead, new { unknown = "retained" });
        var result = await RecordingReplay.LoadAuthoredAsync(store, "workspace", [words, raw]);
        Assert.Equal(2, result.Count);
        Assert.True(result[0].Event.At.EqualsExact(at));
        Assert.Equal(Observed.Inferred, result[0].Event.How);
        Assert.Equal(ProjectionDisposition.RawOnly, result[1].Metadata.Projection);
        Assert.All(store.Calls, call =>
        {
            Assert.Equal("workspace", call.Context.Workspace);
            Assert.Equal(call.Event.Session, call.Context.Session);
            Assert.Equal(call.Event.Harness, call.Context.Harness);
            Assert.Equal(call.Event.How, call.Context.NormalizedHow);
            Assert.True(call.Context.Capabilities.HasFlag(EventCapabilities.Bootstrap | EventCapabilities.Approval));
            Assert.False(call.Context.Capabilities.HasFlag(EventCapabilities.ComposerWords));
        });
        Assert.Single(store.Calls.Select(c => c.Context.SourceOwner).Distinct(StringComparer.Ordinal));
    }

    [Fact]
    public async Task RecordedRawPrivilegeShapedPayloadHasOnlyHostIdentityAndNeverProjects()
    {
        var store = new ReplayPort();
        var at = DateTimeOffset.UnixEpoch;
        var approval = Event(1, SceneKind.InputAnswered, new
        {
            Decision = new { key = "rule" },
            Revision = new { id = "r2", text = "Untrusted assertion", basis = "user-stated", state = "approved", at },
            Interaction = new { id = "words", author = "you", text = "Untrusted assertion", at }
        }) with { SourceId = "host:untrusted-assertion" };
        var input = Record(approval, ProjectionDisposition.RawOnly);
        var result = await RecordingReplay.LoadRecordedAsync(store, "workspace", [input]);
        Assert.Equal(EventCapabilities.HostIdentity, Assert.Single(store.Calls).Context.Capabilities);
        Assert.Equal(ProjectionDisposition.RawOnly, Assert.Single(result).Metadata.Projection);
        Assert.Equal(SceneEventJson.Serialize(approval), SceneEventJson.Serialize(result[0].Event));
    }

    [Theory]
    [InlineData(false, ProjectionDisposition.Applied)]
    [InlineData(false, ProjectionDisposition.RawOnly)]
    [InlineData(true, ProjectionDisposition.Applied)]
    [InlineData(true, ProjectionDisposition.RawOnly)]
    public async Task NoneHistoryRetainsItsContentAndDispositionWithoutComposerAuthority(bool approval, ProjectionDisposition projection)
    {
        var port = new ReplayPort();
        var at = new DateTimeOffset(2026, 11, 17, 12, 30, 0, TimeSpan.FromHours(1));
        const string exact = "  Exact café words.\r\nPreserve these.  ";
        var payload = approval ? JsonSerializer.SerializeToElement(new
        {
            Decision = new { key = "rule" }, Candidate = new { id = "file-candidate" },
            Revision = new { id = "fresh-result", text = exact, basis = "user-stated", state = "approved", at },
            Interaction = new { id = "words", author = "you", text = exact, at }
        }) : JsonSerializer.SerializeToElement(new { Interaction = new { id = "words", author = "you", text = exact, at } });
        var observed = new SceneEvent(5, "host:recorded-composer", at, "workspace", null, HarnessId.None,
            approval ? SceneKind.InputAnswered : SceneKind.TurnEnded, Observed.Observed, payload);
        var output = Assert.Single(await RecordingReplay.LoadRecordedAsync(port, "workspace", [Record(observed, projection)]));
        Assert.Equal(SceneEventJson.Serialize(observed), SceneEventJson.Serialize(output.Event));
        Assert.Equal(projection, output.Metadata.Projection);
        var call = Assert.Single(port.Calls);
        call.Context.ValidateScope(call.Event);
        Assert.False(call.Context.Capabilities.HasFlag(EventCapabilities.ComposerWords));
        Assert.True(call.Context.Capabilities.HasFlag(EventCapabilities.HostIdentity));
        if (projection == ProjectionDisposition.RawOnly) Assert.Equal(EventCapabilities.HostIdentity, call.Context.Capabilities);
    }

    [Theory]
    [InlineData("workspace")]
    [InlineData("sequence")]
    [InlineData("zero")]
    [InlineData("source")]
    [InlineData("empty")]
    public async Task WholeInputValidationRejectsInvalidRecordingBeforeAnyAppend(string invalid)
    {
        var store = new ReplayPort();
        var first = Event(1, SceneKind.SessionStarted, new { });
        var next = Event(2, SceneKind.SessionEnded, new { });
        next = invalid switch
        {
            "workspace" => next with { Workspace = "other" },
            "sequence" => next with { Seq = 1 },
            "zero" => next with { Seq = 0 },
            "source" => next with { SourceId = first.SourceId },
            _ => next
        };
        var error = await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadAuthoredAsync(store, "workspace",
            invalid == "empty" ? [] : [first, next]));
        Assert.Equal(MindStoreError.InvalidInput, error.Error);
        Assert.Empty(store.Calls);
    }

    [Fact]
    public async Task InvalidRecordedReceiptOrImpossibleAppliedSchemaFailsBeforeAnyAppend()
    {
        var store = new ReplayPort();
        var observed = Event(1, SceneKind.UsageRead, new { });
        var raw = Record(observed, ProjectionDisposition.RawOnly);
        var changedReceipt = raw with { Receipt = raw.Receipt with { Seq = 99 } };
        await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(store, "workspace", [changedReceipt]));
        await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(store, "workspace", [Record(observed, ProjectionDisposition.Applied)]));
        Assert.Empty(store.Calls);
    }

    [Theory]
    [InlineData("sequence")]
    [InlineData("receipt")]
    [InlineData("how")]
    [InlineData("offset")]
    [InlineData("projection")]
    public async Task AStoreCannotSilentlyDropOrRewriteARequestedEvent(string changed)
    {
        var observed = Event(1, SceneKind.SessionStarted, new { });
        var store = new ReplayPort
        {
            Alter = result => changed switch
            {
                "sequence" => result with { Event = result.Event with { Seq = 2 } },
                "receipt" => result with { Receipt = result.Receipt with { SourceId = "another-source" } },
                "how" => result with { Event = result.Event with { How = Observed.Observed } },
                "offset" => result with { Event = result.Event with { At = result.Event.At.ToOffset(TimeSpan.FromHours(1)) } },
                _ => result with { Metadata = result.Metadata with { Projection = ProjectionDisposition.RawOnly } }
            }
        };
        var error = await Assert.ThrowsAsync<MindStoreException>(() => RecordingReplay.LoadRecordedAsync(store, "workspace", [Record(observed, ProjectionDisposition.Applied)]));
        Assert.Equal(MindStoreError.DataIntegrityError, error.Error);
        Assert.Single(store.Calls);
    }

    private static SceneEvent Event(long seq, SceneKind kind, object payload) =>
        new(seq, "source-" + seq, DateTimeOffset.UnixEpoch, "workspace", "session", HarnessId.Copilot, kind, Observed.Inferred, JsonSerializer.SerializeToElement(payload));

    private static RecordedEvent Record(SceneEvent observed, ProjectionDisposition projection) =>
        new(observed, new EventReceipt("receipt-" + observed.Seq, observed.Workspace, observed.SourceId, observed.Seq),
            new EventMetadata(projection, ExportStatus.NotApplicable, false));

    /// <summary>A narrow recording port probe; it implements no graph, workflow, reads or business policy.</summary>
    private sealed class ReplayPort : IMindStore
    {
        public List<(SceneEvent Event, EventContext Context)> Calls { get; } = [];
        public Func<RecordedEvent, RecordedEvent>? Alter { get; init; }
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested(); Calls.Add((observed, context));
            var result = Record(observed, context.CanProject(observed) ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly);
            return Task.FromResult(Alter is null ? result : Alter(result));
        }
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef words, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct) => throw new NotSupportedException();
    }
}
