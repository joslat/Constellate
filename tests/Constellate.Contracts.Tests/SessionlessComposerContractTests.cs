using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class SessionlessComposerContractTests
{
    // Preserve existing harness ordinals; the new wire name must be explicit, never a default.
    private const HarnessId NoHarness = (HarnessId)3;
    private static readonly DateTimeOffset At = new(2026, 11, 17, 12, 30, 0, TimeSpan.FromHours(1));
    private const string ExactWords = "  Save café rows and checkpoints together.\r\nKeep these words.  ";

    [Fact]
    public void NoneHasAnExplicitWireNameWithoutRenumberingExistingHarnesses()
    {
        Assert.Equal(0, (int)HarnessId.Copilot);
        Assert.Equal(1, (int)HarnessId.ClaudeCode);
        Assert.Equal(2, (int)HarnessId.Codex);
        Assert.Equal("None", NoHarness.ToString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HumanWordsAndFileApprovalRoundtripExactTextWithoutASession(bool approval)
    {
        var observed = Event(approval);
        var encoded = SceneEventJson.Serialize(observed);
        var decoded = SceneEventJson.Deserialize(encoded);
        Assert.Contains("\"Harness\":\"None\"", encoded);
        Assert.Null(decoded.Session);
        Assert.Equal(NoHarness, decoded.Harness);
        Assert.True(decoded.At.EqualsExact(At));
        Assert.Equal(ExactWords, decoded.Payload.GetProperty("Interaction").GetProperty("text").GetString());
        Assert.True(SceneEventValidation.ValidatePayload(decoded));
        Assert.Equal(encoded, SceneEventJson.Serialize(decoded));
    }

    [Theory]
    [InlineData("\"none\"")]
    [InlineData("\"NONE\"")]
    [InlineData("3")]
    [InlineData("null")]
    public void NoneHasNoCaseNumericOrNullAlias(string token)
    {
        var wire = JsonNode.Parse(SceneEventJson.Serialize(Event(false)))!.AsObject();
        wire["Harness"] = JsonNode.Parse(token);
        Assert.Throws<MindStoreException>(() => SceneEventJson.Deserialize(wire.ToJsonString()));
    }

    public static TheoryData<SceneKind> OtherKinds => new(Enum.GetValues<SceneKind>()
        .Where(kind => kind is not (SceneKind.TurnEnded or SceneKind.InputAnswered)));

    [Theory]
    [MemberData(nameof(OtherKinds))]
    public void NoneCannotDescribeHarnessActivityOrRawWorkspaceEvents(SceneKind kind)
    {
        var observed = Event(false) with { Kind = kind, Payload = JsonSerializer.SerializeToElement(new { }) };
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoneCannotBeBoundToASession(bool approval) =>
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(approval) with { Session = "invented-session" }));

    [Fact]
    public void RuleRetentionRequiresItsClosedPayloadAndOwnedCapability()
    {
        var payload = new JsonObject { ["ruleRetentionProtocol"] = RuleRetentionEvent.Protocol,
            ["Revision"] = new JsonObject { ["id"] = "revision" }, ["pinned"] = true };
        var observed = Event(false) with { SourceId = RuleRetentionEvent.SourcePrefix + "test", Kind = SceneKind.RuleRetentionChanged,
            Payload = JsonSerializer.SerializeToElement(payload) };
        Assert.True(SceneEventValidation.ValidatePayload(observed));
        var authority = new EventContext(observed.Workspace, null, HarnessId.None, RuleRetentionEvent.Owner, Observed.Observed,
            EventCapabilities.RuleRetention | EventCapabilities.HostIdentity);
        Assert.True(authority.CanProject(observed));
        Assert.False((authority with { SourceOwner = "recorder", Capabilities = EventCapabilities.All }).CanProject(observed));
        Assert.False((authority with { Capabilities = EventCapabilities.HostIdentity }).CanProject(observed));
        payload["pinned"] = "true";
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Payload = JsonSerializer.SerializeToElement(payload) }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Harness = HarnessId.Copilot }));
    }

    [Theory]
    [InlineData("unrecognized")]
    [InlineData("agent")]
    [InlineData("native")]
    public void NoneWordsMustUseTheRecognizedHumanComposerGrammar(string invalid)
    {
        var payload = JsonNode.Parse(Event(false).Payload.GetRawText())!.AsObject();
        if (invalid == "unrecognized") payload = new JsonObject { ["message"] = "unattributed text" };
        else if (invalid == "agent") payload["Interaction"]!["author"] = "agent";
        else payload["Native"] = JsonSerializer.SerializeToNode(new
        {
            eventId = "8353b18d-234c-4873-a744-06124a735b47", nativeSessionId = "external", kind = "assistant.turn_end"
        });
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(false) with { Payload = JsonSerializer.SerializeToElement(payload) }));
    }

    [Theory]
    [InlineData("candidate")]
    [InlineData("proposer")]
    [InlineData("evidence")]
    [InlineData("author")]
    public void NoneApprovalNamesAnOperationalCandidateWithoutInventedSessionEvidence(string invalid)
    {
        var payload = JsonNode.Parse(Event(true).Payload.GetRawText())!.AsObject();
        switch (invalid)
        {
            case "candidate": payload.Remove("Candidate"); break;
            case "proposer": payload["PROPOSED_BY"] = "invented-session"; break;
            case "evidence": payload["SUPPORTED_BY"] = new JsonArray("invented-check"); break;
            case "author": payload["Interaction"]!["author"] = "agent"; break;
        }
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(true) with { Payload = JsonSerializer.SerializeToElement(payload) }));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoneIsNotHostAuthorityEvenWhenTheOwnerClaimsToBeTheHost(bool approval)
    {
        var observed = Event(approval);
        var context = Context(approval ? EventCapabilities.Approval : EventCapabilities.Words);
        var error = Assert.Throws<MindStoreException>(() => context.ValidateScope(observed));
        Assert.Equal(MindStoreError.Forbidden, error.Error);
        Assert.False(context.CanProject(observed));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HostIdentityAloneRetainsRecognizedNoneHistoryWithoutProjection(bool approval)
    {
        var observed = Event(approval);
        var context = Context(EventCapabilities.HostIdentity);
        context.ValidateScope(observed);
        Assert.False(context.CanProject(observed));
        Assert.False(context.Capabilities.HasFlag(EventCapabilities.ComposerWords));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReplayCanProjectNoneHistoryWithoutGainingComposerProvenance(bool approval)
    {
        var observed = Event(approval) with { How = Observed.Inferred };
        var context = Context(EventCapabilities.HostIdentity | (approval ? EventCapabilities.Approval : EventCapabilities.Words))
            with { NormalizedHow = Observed.Inferred };
        context.ValidateScope(observed);
        Assert.True(context.CanProject(observed));
        Assert.False(context.Capabilities.HasFlag(EventCapabilities.ComposerWords));
    }

    private static EventContext Context(EventCapabilities capabilities) =>
        new("workspace", null, NoHarness, "mind-host", Observed.Observed, capabilities);

    private static SceneEvent Event(bool approval) =>
        new(0, "composer-observation", At, "workspace", null, NoHarness,
            approval ? SceneKind.InputAnswered : SceneKind.TurnEnded, Observed.Observed,
            approval ? JsonSerializer.SerializeToElement(new
            {
                Decision = new { key = "import.checkpoint" }, Candidate = new { id = "file-candidate" },
                Revision = new { id = "fresh-revision", text = ExactWords, basis = "user-stated", state = "approved", at = At },
                Interaction = new { id = "human-words", author = "you", text = ExactWords, at = At }
            }) : JsonSerializer.SerializeToElement(new
            {
                Interaction = new { id = "human-words", author = "you", text = ExactWords, at = At }
            }));
}
