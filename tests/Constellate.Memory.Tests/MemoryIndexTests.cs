using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Memory.Tests;

public sealed class MemoryIndexTests
{
    [Theory]
    [InlineData("Session")]
    [InlineData("How")]
    [InlineData("Harness")]
    public async Task OmittedDurableSourceFieldsDoNotBecomeReportedNullOrEnumDefaults(string field)
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        await using (var memory = await fixture.OpenAsync(embeddings))
            await memory.IndexAsync(await fixture.CaptureAsync());
        await ChangeSourceMetadataAsync(fixture, source => source.AsObject().Remove(field));
        var error = await Assert.ThrowsAsync<MemoryIndexException>(async () =>
        {
            await using var reopened = await fixture.OpenAsync(embeddings);
            await reopened.SearchAsync("rule");
        });
        Assert.Equal(MemoryFailure.RebuildRequired, error.Failure);
    }

    [Theory]
    [InlineData("EventAt")]
    [InlineData("InteractionAt")]
    public async Task SameSequenceEquivalentInstantWithChangedOffsetConflictsAndRetainsOriginal(string field)
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        await using var memory = await fixture.OpenAsync(embeddings);
        var canonical = await fixture.CaptureAsync();
        await memory.IndexAsync(canonical);
        var payload = JsonNode.Parse(canonical.Event.Payload.GetRawText())!;
        if (field == "InteractionAt") payload["Interaction"]!["at"] = MemoryFixture.At.ToOffset(TimeSpan.Zero).ToString("O");
        var altered = canonical with { Event = canonical.Event with
        {
            At = field == "EventAt" ? canonical.Event.At.ToOffset(TimeSpan.Zero) : canonical.Event.At,
            Payload = JsonSerializer.SerializeToElement(payload)
        } };
        var error = await Assert.ThrowsAsync<MemoryIndexException>(() => memory.IndexAsync(altered));
        Assert.Equal(MemoryFailure.Conflict, error.Failure);
        var retained = Assert.Single(await memory.SearchAsync("rule")).Source;
        Assert.True(retained.EventAt.EqualsExact(canonical.Event.At));
        Assert.True(retained.InteractionAt.EqualsExact(MemoryFixture.At));
    }

    [Fact]
    public async Task StoredApprovalCannotPrecedeTheInteractionItReferences()
    {
        await using var fixture = await MemoryFixture.CreateAsync(replay: true);
        var records = await CaptureAuthoredAsync(fixture);
        using var embeddings = new TestEmbeddings();
        await using (var memory = await fixture.OpenAsync(embeddings))
        {
            await memory.RepairAsync(records);
            Assert.Equal(SceneKind.InputAnswered, Assert.Single(await memory.SearchAsync("rule")).Source.Kind);
        }
        await ChangeSourceMetadataAsync(fixture, source =>
            source["EventAt"] = source["InteractionAt"]!.GetValue<DateTimeOffset>().AddMinutes(-1));
        var error = await Assert.ThrowsAsync<MemoryIndexException>(async () =>
        {
            await using var reopened = await fixture.OpenAsync(embeddings);
            await reopened.SearchAsync("rule");
        });
        Assert.Equal(MemoryFailure.RebuildRequired, error.Failure);
    }

    [Fact]
    public async Task ExistingMessageWithoutItsVectorCannotClaimAlreadyIndexed()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        await using var memory = await fixture.OpenAsync(embeddings);
        var canonical = await fixture.CaptureAsync();
        await memory.IndexAsync(canonical);
        await fixture.QueryAsync("MATCH (m:Message {id:'interaction'}) REMOVE m.embedding");
        var failure = await Assert.ThrowsAsync<MemoryIndexException>(() => memory.IndexAsync(canonical));
        Assert.Equal(MemoryFailure.RebuildRequired, failure.Failure);
        Assert.Equal(1, embeddings.Calls);
        Assert.Single(await fixture.QueryAsync("MATCH (i:Interaction) RETURN i"));
    }

    [Fact]
    public async Task ExactCanonicalWordsMetadataAndFirstSourceSurviveReopenWithoutOwningDriver()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        var canonical = await fixture.CaptureAsync();
        await using (var memory = await fixture.OpenAsync(embeddings))
        {
            Assert.Equal(IndexDisposition.Indexed, (await memory.IndexAsync(canonical)).Disposition);
            var later = canonical with
            {
                Event = canonical.Event with
                {
                    Seq = canonical.Event.Seq + 1, SourceId = "later-reference", Session = "later-session", Harness = HarnessId.ClaudeCode,
                    Kind = SceneKind.InputAnswered, At = MemoryFixture.At.AddMinutes(1),
                    Payload = JsonSerializer.SerializeToElement(new
                    {
                        Decision = new { key = "import.checkpoint" },
                        Revision = new { id = "revision", text = canonical.Event.Payload.GetProperty("Interaction").GetProperty("text").GetString(),
                            basis = "user-stated", state = "approved", at = MemoryFixture.At.AddMinutes(1) },
                        Interaction = new { id = "interaction", author = "you",
                            text = canonical.Event.Payload.GetProperty("Interaction").GetProperty("text").GetString(),
                            at = MemoryFixture.At.ToOffset(TimeSpan.Zero) }
                    })
                },
                Receipt = canonical.Receipt with { Seq = canonical.Event.Seq + 1, SourceId = "later-reference", Id = "later-receipt" }
            };
            Assert.Equal(IndexDisposition.AlreadyIndexed, (await memory.IndexAsync(later)).Disposition);
            Assert.Equal(1, embeddings.Calls);
        }
        Assert.False(embeddings.Disposed);
        Assert.Single(await fixture.QueryAsync("MATCH (i:Interaction) RETURN i"));
        Assert.Single(await fixture.QueryAsync("MATCH (m:Message) RETURN m"));
        await using (var reopened = await fixture.OpenAsync(embeddings))
        {
            var hit = Assert.Single(await reopened.SearchAsync("checkpoint"));
            Assert.Equal(canonical.Event.Payload.GetProperty("Interaction").GetProperty("text").GetString(), hit.Source.Text);
            Assert.Equal("interaction", hit.Source.InteractionId);
            Assert.Equal(canonical.Event.SourceId, hit.Source.SourceId);
            Assert.Equal(canonical.Receipt.Id, hit.Source.ReceiptId);
            Assert.Equal(canonical.Event.Seq, hit.Source.Sequence);
            Assert.Null(hit.Source.Session);
            Assert.Equal(MemoryFixture.At, hit.Source.InteractionAt);
            Assert.Equal(Observed.Observed, hit.Source.How);
            Assert.Equal("you", hit.Source.Author);
        }
        await fixture.Driver.VerifyConnectivityAsync();
        Assert.False(embeddings.Disposed);
    }

    [Fact]
    public async Task RepairRestoresOnlyMissingMessagesAndLeavesLedgerQueriesUnchanged()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        var first = await fixture.CaptureAsync("first");
        var second = await fixture.CaptureAsync("second", "Summary format stays compact.");
        var before = await fixture.Ledger.ReadEventsAsync(0, 100, default);
        await using (var memory = await fixture.OpenAsync(embeddings))
        {
            Assert.Equal(2, (await memory.RepairAsync([first, second])).Count);
            await fixture.QueryAsync("MATCH (m:Message {id:'second'}) DETACH DELETE m");
            var repaired = await memory.RepairAsync([first, second]);
            Assert.Equal(IndexDisposition.AlreadyIndexed, repaired[0].Disposition);
            Assert.Equal(IndexDisposition.Indexed, repaired[1].Disposition);
            Assert.Equal(3, embeddings.Calls);
            Assert.Equal(2, (await memory.SearchAsync("rules")).Count);
        }
        await fixture.QueryAsync("MATCH (m:Message) DETACH DELETE m");
        await fixture.QueryAsync("MATCH (c:Conversation) DETACH DELETE c");
        Assert.Equal(before.Items.Select(e => e.Receipt), (await fixture.Ledger.ReadEventsAsync(0, 100, default)).Items.Select(e => e.Receipt));
        Assert.Equal(2, (await fixture.QueryAsync("MATCH (i:Interaction) RETURN i")).Count);
        Assert.Empty(await fixture.Ledger.ListDecisionsAsync(null, default));
    }

    [Fact]
    public async Task WorkspaceSearchCannotReturnAnotherWorkspaceOrRawCapture()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        await using var memory = await fixture.OpenAsync(embeddings);
        var canonical = await fixture.CaptureAsync();
        Assert.Equal(IndexDisposition.NotApplicable, (await memory.IndexAsync(canonical with
            { Metadata = canonical.Metadata with { Projection = ProjectionDisposition.RawOnly } })).Disposition);
        Assert.Empty(await memory.SearchAsync("anything"));
        await memory.IndexAsync(canonical);
        await using var other = await RelateMemoryIndex.OpenAsync(fixture.Driver, "other-workspace", MemoryFixture.Profile, embeddings);
        Assert.Empty(await other.SearchAsync("anything"));
        var failure = await Assert.ThrowsAsync<MemoryIndexException>(() => other.IndexAsync(canonical));
        Assert.Equal(MemoryFailure.InvalidSource, failure.Failure);
        Assert.Single(await memory.SearchAsync("anything"));
    }

    [Theory]
    [InlineData("text")]
    [InlineData("receipt")]
    [InlineData("source")]
    [InlineData("session")]
    [InlineData("how")]
    [InlineData("harness")]
    [InlineData("eventTime")]
    public async Task ExistingIdentityRejectsContentAndEqualSequenceSourceChanges(string changed)
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        await using var memory = await fixture.OpenAsync(embeddings);
        var canonical = await fixture.CaptureAsync();
        await memory.IndexAsync(canonical);
        var modified = changed switch
        {
            "text" => canonical with { Event = canonical.Event with { Payload = JsonSerializer.SerializeToElement(new
                { Interaction = new { id = "interaction", author = "you", text = "different", at = MemoryFixture.At } }) } },
            "receipt" => canonical with { Receipt = canonical.Receipt with { Id = "different-receipt" } },
            "source" => canonical with { Event = canonical.Event with { SourceId = "different-source" }, Receipt = canonical.Receipt with { SourceId = "different-source" } },
            "session" => canonical with { Event = canonical.Event with { Session = "other-session", Harness = HarnessId.ClaudeCode } },
            "how" => canonical with { Event = canonical.Event with { How = Observed.Reported } },
            "harness" => canonical with { Event = canonical.Event with { Harness = HarnessId.ClaudeCode } },
            _ => canonical with { Event = canonical.Event with { At = MemoryFixture.At.AddMinutes(1), Kind = SceneKind.InputAnswered,
                Payload = JsonSerializer.SerializeToElement(new { Interaction = new { id = "interaction", author = "you", text = "different", at = MemoryFixture.At } }) } }
        };
        await Assert.ThrowsAsync<MemoryIndexException>(() => memory.IndexAsync(modified));
        Assert.Equal(1, embeddings.Calls);
        Assert.Equal(canonical.Event.SourceId, Assert.Single(await memory.SearchAsync("rule")).Source.SourceId);
    }

    [Theory]
    [InlineData("SourceId")]
    [InlineData("ReceiptId")]
    [InlineData("EventAt")]
    [InlineData("Kind")]
    [InlineData("How")]
    [InlineData("Harness")]
    public async Task DurableIncompleteProvenanceCannotBecomeARecallResult(string field)
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        await using (var memory = await fixture.OpenAsync(embeddings)) { await memory.IndexAsync(await fixture.CaptureAsync()); }
        var row = Assert.Single(await fixture.QueryAsync("MATCH (m:Message) RETURN m.metadata AS metadata"));
        var outer = JsonNode.Parse(row["metadata"].As<string>())!;
        var inner = JsonNode.Parse(outer["constellate.memory.v1"]!.GetValue<string>())!;
        var source = inner["Source"]!;
        if (field is "SourceId" or "ReceiptId") source[field] = "";
        else if (field == "EventAt") source[field] = default(DateTimeOffset).ToString("O");
        else source[field] = 999;
        outer["constellate.memory.v1"] = inner.ToJsonString();
        await fixture.QueryAsync("MATCH (m:Message) SET m.metadata=$metadata", new { metadata = outer.ToJsonString() });
        var failure = await Assert.ThrowsAsync<MemoryIndexException>(async () =>
        {
            await using var reopened = await fixture.OpenAsync(embeddings);
            await reopened.SearchAsync("rule");
        });
        Assert.Equal(MemoryFailure.RebuildRequired, failure.Failure);
    }

    [Fact]
    public async Task IncompatibleManifestAndVectorDimensionsRefuseWithoutChangingExistingData()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        await using (var memory = await fixture.OpenAsync(embeddings)) { await memory.IndexAsync(await fixture.CaptureAsync()); }
        var before = Assert.Single(await fixture.QueryAsync("MATCH (c:Conversation) RETURN c.metadata AS metadata"))["metadata"].As<string>();
        var changedProfile = MemoryFixture.Profile with { ExpectedDigest = new('2', 64) };
        Assert.Equal(MemoryFailure.RebuildRequired, (await Assert.ThrowsAsync<MemoryIndexException>(() => fixture.OpenAsync(embeddings, changedProfile))).Failure);
        await fixture.QueryAsync("MATCH (c:Conversation) DETACH DELETE c");
        Assert.Equal(MemoryFailure.RebuildRequired, (await Assert.ThrowsAsync<MemoryIndexException>(() => fixture.OpenAsync(embeddings))).Failure);
        Assert.Single(await fixture.QueryAsync("MATCH (m:Message) RETURN m"));
        Assert.NotEmpty(before);
        Assert.Equal(MemoryFailure.RebuildRequired, (await Assert.ThrowsAsync<MemoryIndexException>(() =>
            fixture.OpenAsync(embeddings, MemoryFixture.Profile with { Dimensions = 32 }))).Failure);
        await fixture.Driver.VerifyConnectivityAsync();
    }

    [Fact]
    public async Task ProviderFailureLeavesCommittedLedgerAndNoInventedIndexThenExplicitRetrySucceeds()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings { BeforeReturn = _ => throw new IOException("controlled") };
        await using var memory = await fixture.OpenAsync(embeddings);
        var source = await fixture.CaptureAsync();
        Assert.Equal(MemoryFailure.Unavailable, (await Assert.ThrowsAsync<MemoryIndexException>(() => memory.IndexAsync(source))).Failure);
        Assert.Empty(await fixture.QueryAsync("MATCH (m:Message) RETURN m"));
        Assert.Single(await fixture.QueryAsync("MATCH (i:Interaction) RETURN i"));
        embeddings.BeforeReturn = null;
        Assert.Equal(IndexDisposition.Indexed, (await memory.IndexAsync(source)).Disposition);
    }

    [Fact]
    public async Task ThrowingReentrantCancellationStillJoinsOriginalProviderAndDoesNotOwnBorrowedResources()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancellationEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task? reentrant = null;
        var memory = await fixture.OpenAsync(embeddings);
        embeddings.BeforeReturn = async ct =>
        {
            using var registration = ct.Register(() => { reentrant = memory.DisposeAsync().AsTask(); cancellationEntered.SetResult(); throw new InvalidOperationException("controlled callback"); });
            entered.SetResult();
            await release.Task;
        };
        var original = memory.IndexAsync(await fixture.CaptureAsync());
        await entered.Task;
        var closing = memory.DisposeAsync().AsTask();
        await cancellationEntered.Task;
        Assert.False(closing.IsCompleted);
        release.SetResult();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
        var error = await Assert.ThrowsAsync<MemoryIndexException>(() => closing);
        Assert.Equal(MemoryFailure.Unavailable, error.Failure);
        Assert.Same(closing, reentrant);
        Assert.False(embeddings.Disposed);
        Assert.Empty(await fixture.QueryAsync("MATCH (m:Message) RETURN m"));
        await fixture.Driver.VerifyConnectivityAsync();
    }

    [Fact]
    public async Task MalformedAppliedPayloadFalseValidationAndReceiptMismatchDoNotIndex()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings();
        await using var memory = await fixture.OpenAsync(embeddings);
        var canonical = await fixture.CaptureAsync();
        var malformed = canonical with { Event = canonical.Event with { Harness = HarnessId.ClaudeCode, Payload = JsonSerializer.SerializeToElement(new { arbitrary = true }) } };
        Assert.Equal(MemoryFailure.InvalidSource, (await Assert.ThrowsAsync<MemoryIndexException>(() => memory.IndexAsync(malformed))).Failure);
        Assert.Equal(MemoryFailure.InvalidSource, (await Assert.ThrowsAsync<MemoryIndexException>(() => memory.IndexAsync(canonical with { Receipt = canonical.Receipt with { Seq = 99 } }))).Failure);
        Assert.Equal(0, embeddings.Calls);
        Assert.Empty(await fixture.QueryAsync("MATCH (m:Message) RETURN m"));
    }

    [Fact]
    public async Task InvalidInjectedVectorCannotPublishAnIndexedMessage()
    {
        await using var fixture = await MemoryFixture.CreateAsync();
        using var embeddings = new TestEmbeddings { Vector = [float.NaN, .. new float[15]] };
        await using var memory = await fixture.OpenAsync(embeddings);
        var source = await fixture.CaptureAsync();
        Assert.Equal(MemoryFailure.Unavailable, (await Assert.ThrowsAsync<MemoryIndexException>(() => memory.IndexAsync(source))).Failure);
        Assert.Empty(await fixture.QueryAsync("MATCH (m:Message) RETURN m"));
    }

    [Fact]
    public async Task AuthoredCheckpointLedgerHeadStaleAndTraceRemainExactBesideMemoryAndAfterRemoval()
    {
        await using var fixture = await MemoryFixture.CreateAsync(replay: true);
        var records = await CaptureAuthoredAsync(fixture);
        var staleBefore = await fixture.Ledger.FindStaleAsync("import.checkpoint", default);
        var traceBefore = await fixture.Ledger.TraceAsync("r2-17-before", default);
        using var embeddings = new TestEmbeddings();
        await using (var memory = await fixture.OpenAsync(embeddings))
        {
            var results = await memory.RepairAsync(records);
            Assert.Single(results, r => r.Disposition == IndexDisposition.Indexed);
            var source = Assert.Single(await memory.SearchAsync("checkpoint"));
            Assert.Equal("turn-10-47", source.Source.InteractionId);
            Assert.Equal(Observed.Inferred, source.Source.How); // authored provenance remains authored
            Assert.Equal("chat-3", source.Source.Session);
        }
        await fixture.QueryAsync("MATCH (m:Message) DETACH DELETE m");
        await fixture.QueryAsync("MATCH (c:Conversation) DETACH DELETE c");
        Assert.Equal(JsonSerializer.Serialize(staleBefore), JsonSerializer.Serialize(await fixture.Ledger.FindStaleAsync("import.checkpoint", default)));
        Assert.Equal(traceBefore, await fixture.Ledger.TraceAsync("r2-17-before", default));
        Assert.True(traceBefore.Single().Passed);
    }

    private static async Task<List<RecordedEvent>> CaptureAuthoredAsync(MemoryFixture fixture)
    {
        var records = new List<RecordedEvent>();
        foreach (var line in await File.ReadAllLinesAsync(Path.Combine(fixture.Checkout, "demo", "checkpoint-story.events.jsonl")))
        {
            var observed = SceneEventJson.Deserialize(line);
            records.Add(await fixture.Ledger.RecordAsync(observed, new(observed.Workspace, observed.Session,
                observed.Harness, "checkpoint-fixture", Observed.Inferred, EventCapabilities.All), default));
        }
        return records;
    }

    private static async Task ChangeSourceMetadataAsync(MemoryFixture fixture, Action<JsonNode> change)
    {
        var row = Assert.Single(await fixture.QueryAsync("MATCH (m:Message) RETURN m.metadata AS metadata"));
        var outer = JsonNode.Parse(row["metadata"].As<string>())!;
        var inner = JsonNode.Parse(outer["constellate.memory.v1"]!.GetValue<string>())!;
        change(inner["Source"]!);
        outer["constellate.memory.v1"] = inner.ToJsonString();
        await fixture.QueryAsync("MATCH (m:Message) SET m.metadata=$metadata", new { metadata = outer.ToJsonString() });
    }
}
