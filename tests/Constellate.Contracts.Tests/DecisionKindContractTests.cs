using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

/// <summary>W4: a kind on each item, recorded only by the proposal that creates its key, and a rule when none was recorded.</summary>
public sealed class DecisionKindContractTests
{
    private const string Proposal = """{"Decision":{"key":"testing.style","kind":"practice"},"Revision":{"id":"r1","text":"I like DRY, KISS and SRP.","basis":"agent-inferred","state":"proposed","at":"2026-12-06T10:47:00Z"},"PROPOSED_BY":"chat-1","SUPPORTED_BY":[]}""";

    [Theory]
    [InlineData("rule")]
    [InlineData("preference")]
    [InlineData("practice")]
    public void AProposalMayNameOneOfTheThreeKinds(string kind)
    {
        Assert.True(SceneEventValidation.ValidatePayload(Event(SceneKind.InputNeeded, Proposal.Replace("\"practice\"", "\"" + kind + "\""))));
        Assert.True(DecisionKind.IsKnown(kind));
    }

    [Theory]
    [InlineData("\"lesson\"")]
    [InlineData("\"Practice\"")]
    [InlineData("\"\"")]
    [InlineData("1")]
    [InlineData("null")]
    public void AnyOtherKindIsInvalid(string kind)
    {
        Invalid(() => SceneEventValidation.ValidatePayload(Event(SceneKind.InputNeeded, Proposal.Replace("\"practice\"", kind))));
        Assert.False(DecisionKind.IsKnown(kind.Trim('"')));
    }

    [Fact]
    public void OnlyAProposalNamesAKindNeitherAnApprovalNorABootstrap()
    {
        Invalid(() => SceneEventValidation.ValidatePayload(Event(SceneKind.InputAnswered,
            """{"Decision":{"key":"testing.style","kind":"practice"},"Revision":{"id":"r1","text":"Keep it.","basis":"user-stated","state":"approved","at":"2026-12-06T10:47:00Z"},"Interaction":{"id":"words-1","author":"you","text":"Keep it.","at":"2026-12-06T10:46:00Z"}}""")));
        Invalid(() => SceneEventValidation.ValidatePayload(Event(SceneKind.SettingsChanged,
            """{"Decision":{"key":"testing.style","kind":"practice"},"Revision":{"id":"r1","text":"Keep it.","basis":"agent-inferred","at":"2026-12-06T10:47:00Z"}}""") with { Session = null }));
    }

    [Fact]
    public void AnItemWithoutARecordedKindIsARule()
    {
        Assert.Equal(DecisionKind.Rule, DecisionKind.Read(null));
        Assert.Equal(DecisionKind.Practice, DecisionKind.Read(DecisionKind.Practice));
    }

    [Fact]
    public void TheKindIsPartOfARevisionResultOnlyWhereItIsReported()
    {
        // A result that reports no kind keeps the original wire shape, and an earlier result still reads.
        const string old = """{"Id":"r1","Text":"exact words","Basis":"user-stated","State":"approved","At":"2026-12-06T10:00:00+00:00","IsHead":true}""";
        var revision = JsonSerializer.Deserialize<Revision>(old, SceneEventJson.Options)!;
        Assert.Null(revision.Kind);
        Assert.Equal(old, JsonSerializer.Serialize(revision, SceneEventJson.Options));

        var practice = revision with { Kind = DecisionKind.Practice };
        using var serialized = JsonDocument.Parse(JsonSerializer.Serialize(new Packet("packet-1", [practice]), SceneEventJson.Options));
        Assert.Equal("practice", serialized.RootElement.GetProperty("Includes")[0].GetProperty("Kind").GetString());
        Assert.Equal(practice, JsonSerializer.Deserialize<Packet>(serialized.RootElement.GetRawText(), SceneEventJson.Options)!.Includes[0]);
    }

    [Fact]
    public async Task AStoreThatKeepsNoKindsRefusesOneAndRunsUnchangedWithoutOne()
    {
        IMindStore store = new NoKinds();
        var by = new SessionRef("workspace", "chat-1");
        Assert.Equal("unchanged", (await store.ProposeRevisionAsync(by, "rule", "words", [], null, default)).Id);
        var refused = await Assert.ThrowsAsync<MindStoreException>(() => store.ProposeRevisionAsync(by, "rule", "words", [], DecisionKind.Practice, default));
        Assert.Equal(MindStoreError.InvalidInput, refused.Error);
    }

    private static SceneEvent Event(SceneKind kind, string payload) => new(
        0, "test:kind-1", DateTimeOffset.Parse("2026-12-06T10:47:00Z"), "checkpoint-lab", "chat-1",
        HarnessId.ClaudeCode, kind, Observed.Observed, Element(payload));

    private static JsonElement Element(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static void Invalid(Action action)
    {
        var error = Assert.Throws<MindStoreException>(action);
        Assert.Equal(MindStoreError.InvalidInput, error.Error);
    }

    /// <summary>A store port written before kinds existed: it implements only the original proposal operation.</summary>
    private sealed class NoKinds : IMindStore
    {
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) =>
            Task.FromResult(new Revision("unchanged", text, "agent-inferred", "proposed", DateTimeOffset.UnixEpoch, true));
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct) => throw new NotSupportedException();
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct) => throw new NotSupportedException();
    }
}
