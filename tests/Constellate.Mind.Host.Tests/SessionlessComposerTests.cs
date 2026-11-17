using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class SessionlessComposerTests
{
    private const string ExactWords = "  Save café rows and checkpoints together.\r\nKeep these words.  ";

    [Theory]
    [InlineData(null, EventCapabilities.None, false)]
    [InlineData("session", EventCapabilities.None, false)]
    [InlineData("session", EventCapabilities.None, true)]
    [InlineData(null, EventCapabilities.Checks, false)]
    [InlineData("session", EventCapabilities.Lifecycle | EventCapabilities.Files | EventCapabilities.Words, false)]
    public void PublicSourcesCannotRegisterTheComposerOnlyHarnessValue(string? session, EventCapabilities capabilities, bool tools) =>
        Assert.Throws<ArgumentException>(() => new SourceRegistration("synthetic-source-token", "ordinary-source", session,
            HarnessId.None, capabilities, tools));

    [Fact]
    public async Task ExplicitSessionlessComposerCapturesExactHumanWordsBeforeApprovalAndKeepsRetryIdentity()
    {
        var port = new ComposerPort();
        var composer = new ComposerService(port, "workspace", HarnessId.None);
        var at = DateTimeOffset.UtcNow;
        Assert.Equal(port.Result, await composer.ApproveAsync("file-candidate", "human-words", ExactWords, at));
        Assert.Equal(port.Result, await composer.ApproveAsync("file-candidate", "human-words", ExactWords, at));
        Assert.Equal(new[] { "words", "approve", "words", "approve" }, port.Order);
        Assert.All(port.Words, captured =>
        {
            Assert.Null(captured.Event.Session);
            Assert.Equal(HarnessId.None, captured.Event.Harness);
            Assert.Equal(Observed.Observed, captured.Event.How);
            Assert.Equal(at, captured.Event.At);
            Assert.Equal(ExactWords, captured.Event.Payload.GetProperty("Interaction").GetProperty("text").GetString());
            Assert.Equal(EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity,
                captured.Context.Capabilities);
            captured.Context.ValidateScope(captured.Event);
            Assert.True(captured.Context.CanProject(captured.Event));
        });
        Assert.Equal(SceneEventJson.Serialize(port.Words[0].Event), SceneEventJson.Serialize(port.Words[1].Event));
        Assert.All(port.Approvals, approval => Assert.Equal(("file-candidate", new InteractionRef("human-words")), approval));
    }

    [Fact]
    public async Task LegacyComposerDefaultRetainsItsHarnessAndStableRetryBinding()
    {
        var port = new ComposerPort();
        var at = DateTimeOffset.UtcNow;
        await new ComposerService(port, "workspace").ApproveAsync("proposal", "words", ExactWords, at);
        await new ComposerService(port, "workspace", HarnessId.Copilot).ApproveAsync("proposal", "words", ExactWords, at);
        Assert.All(port.Words, captured => Assert.Equal(HarnessId.Copilot, captured.Event.Harness));
        Assert.Equal(SceneEventJson.Serialize(port.Words[0].Event), SceneEventJson.Serialize(port.Words[1].Event));
    }

    [Fact]
    public async Task ExistingPublicCredentialCannotSelectNoneEvenWithAMatchingWorkspaceAndNullSession()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.Client("checker");
        var at = DateTimeOffset.UtcNow;
        var observed = HostFixture.Event("external-words", null, SceneKind.TurnEnded, new
        {
            Interaction = new { id = "words", author = "you", text = ExactWords, at }
        }) with { At = at, Harness = HarnessId.None };
        using var response = await client.PostAsJsonAsync("events", observed, SceneEventJson.Options);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
    }

    [Fact]
    public async Task ChecksIngressCannotAcceptAHarnessSelectorInItsPayload()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.Client("checker");
        using var response = await client.PostAsJsonAsync("checks", new
        {
            Harness = "None", Check = new { id = "check", passed = true, at = DateTimeOffset.UtcNow },
            Artifact = new { id = "artifact" }
        }, SceneEventJson.Options);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
    }

    /// <summary>Records port calls only; it contains no graph or candidate-approval business logic.</summary>
    private sealed class ComposerPort : IMindStore
    {
        public Revision Result { get; } = new("fresh-result", ExactWords, "user-stated", "approved", DateTimeOffset.UnixEpoch, true);
        public List<string> Order { get; } = [];
        public List<(SceneEvent Event, EventContext Context)> Words { get; } = [];
        public List<(string Candidate, InteractionRef Words)> Approvals { get; } = [];
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Order.Add("words"); Words.Add((observed, context));
            var canonical = observed with { Seq = Words.Count };
            return Task.FromResult(new RecordedEvent(canonical,
                new EventReceipt("receipt-" + Words.Count, canonical.Workspace, canonical.SourceId, canonical.Seq),
                new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
        }
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef words, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Order.Add("approve"); Approvals.Add((revisionId, words)); return Task.FromResult(Result);
        }
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct) => throw new NotSupportedException();
    }
}
