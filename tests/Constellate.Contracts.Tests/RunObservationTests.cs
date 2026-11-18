using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class RunObservationTests
{
    private static SceneEvent Event(SceneKind kind, string payload) =>
        new(0, "hook:1", DateTimeOffset.UtcNow, "workspace", "root", HarnessId.ClaudeCode,
            kind, Observed.Reported, JsonDocument.Parse(payload).RootElement.Clone());

    private static EventContext Context(EventCapabilities capabilities, string? member = null) =>
        new("workspace", "root", HarnessId.ClaudeCode, "hook-owner", Observed.Observed, capabilities)
        { Run = new("group", member) };

    [Theory]
    [InlineData(SceneKind.RunStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\",\"origin\":\"derived-session-group\"}}", null)]
    [InlineData(SceneKind.RunMemberStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"child\",\"role\":\"Explore\"}}", "child")]
    [InlineData(SceneKind.RunMemberStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"child\"}}", "child")]
    [InlineData(SceneKind.RunMemberEnded, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"child\"}}", "child")]
    [InlineData(SceneKind.RunEnded, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"}}", null)]
    public void OnlyBoundObservedAuthorityProjects(SceneKind kind, string payload, string? member)
    {
        var observed = Event(kind, payload);
        var bound = Context(EventCapabilities.Runs, member);
        Assert.True(SceneEventValidation.ValidatePayload(observed));
        bound.ValidateScope(observed);
        Assert.True(bound.CanProject(observed));
        Assert.False((bound with { Capabilities = EventCapabilities.None }).CanProject(observed));
        Assert.False((bound with { Capabilities = EventCapabilities.All, Run = null }).CanProject(observed));
        Assert.False((bound with { NormalizedHow = Observed.Reported }).CanProject(observed));
        Assert.False((bound with { NormalizedHow = Observed.Inferred }).CanProject(observed));
        Assert.Equal(observed.Payload.GetRawText(), SceneEventJson.Deserialize(SceneEventJson.Serialize(observed)).Payload.GetRawText());
    }

    [Theory]
    [InlineData(SceneKind.RunStarted)]
    [InlineData(SceneKind.RunMemberStarted)]
    [InlineData(SceneKind.RunMemberEnded)]
    [InlineData(SceneKind.RunEnded)]
    public void LegacyPayloadStaysRaw(SceneKind kind)
    {
        var observed = Event(kind, "{\"legacy\":\"retained\"}");
        Assert.False(SceneEventValidation.ValidatePayload(observed));
        Assert.False((Context(EventCapabilities.All) with { Run = null }).CanProject(observed));
    }

    [Theory]
    [InlineData(SceneKind.RunStarted, "{\"Run\":{\"id\":\"legacy-group\"}}")]
    [InlineData(SceneKind.RunStarted, "{\"Run\":{\"id\":\"group\",\"origin\":\"derived-session-group\"}}")]
    [InlineData(SceneKind.RunMemberStarted, "{\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"child\"}}")]
    [InlineData(SceneKind.RunMemberEnded, "{\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"child\",\"outcome\":\"unknown\"}}")]
    [InlineData(SceneKind.RunEnded, "{\"Run\":{\"id\":\"group\"},\"arbitraryLegacyField\":true}")]
    public void PreviouslyValidRunBearingPayloadsRoundTripWithoutGainingEffects(SceneKind kind, string payload)
    {
        var observed = Event(kind, payload);
        var restored = SceneEventJson.Deserialize(SceneEventJson.Serialize(observed));
        Assert.Equal(payload, restored.Payload.GetRawText());
        Assert.False(SceneEventValidation.ValidatePayload(restored));
        Assert.False((Context(EventCapabilities.All) with { Run = null }).CanProject(restored));
    }

    [Theory]
    [InlineData("{\"runProtocol\":\"unknown\",\"Run\":{\"id\":\"group\"}}")]
    [InlineData("{\"runProtocol\":null,\"Run\":{\"id\":\"group\"}}")]
    [InlineData("{\"runProtocol\":\"observed-subagents-v1\"}")]
    public void ExplicitDiscriminatorMustSelectACompleteKnownGrammar(string payload) =>
        Assert.Equal(MindStoreError.InvalidInput,
            Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(SceneKind.RunEnded, payload))).Error);

    [Theory]
    [InlineData(SceneKind.RunStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"}}")]
    [InlineData(SceneKind.RunStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\",\"origin\":\"native-workflow\"}}")]
    [InlineData(SceneKind.RunStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\",\"origin\":\"derived-session-group\",\"phase\":1}}")]
    [InlineData(SceneKind.RunEnded, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"success\":true}")]
    [InlineData(SceneKind.RunEnded, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"root\"}}")]
    [InlineData(SceneKind.RunMemberStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"}}")]
    [InlineData(SceneKind.RunMemberStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"root\"}}")]
    [InlineData(SceneKind.RunMemberStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"group\"}}")]
    [InlineData(SceneKind.RunMemberStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"child\",\"role\":null}}")]
    [InlineData(SceneKind.RunMemberStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":null,\"Member\":{\"id\":\"child\"}}")]
    [InlineData(SceneKind.RunMemberEnded, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"child\",\"role\":\"Explore\"}}")]
    [InlineData(SceneKind.RunMemberEnded, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"child\",\"outcome\":\"passed\"}}")]
    [InlineData(SceneKind.RunMemberStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"child\"},\"Packet\":{\"id\":\"inherited\"}}")]
    [InlineData(SceneKind.RunStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\",\"origin\":\"derived-session-group\"},\"Native\":{}}")]
    [InlineData(SceneKind.RunStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\",\"origin\":\"derived-session-group\"},\"Cli\":{}}")]
    public void InvalidOrInventedFactsFail(SceneKind kind, string payload) =>
        Assert.Equal(MindStoreError.InvalidInput,
            Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(kind, payload))).Error);

    [Fact]
    public void TimestampSessionAndIdentifierBoundsApply()
    {
        var observed = Event(SceneKind.RunEnded, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"}}");
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { At = default }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Session = null }));
        var tooLong = JsonSerializer.Serialize(new { runProtocol = "observed-subagents-v1", Run = new { id = new string('x', ContractLimits.MaxIdentifierLength + 1) } });
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(SceneKind.RunEnded, tooLong)));
    }

    [Theory]
    [InlineData("other-group", "child")]
    [InlineData("group", "other-child")]
    [InlineData("group", null)]
    [InlineData("root", "child")]
    [InlineData("group", "root")]
    public void MismatchedBindingFailsBeforeEffects(string group, string? child)
    {
        var observed = Event(SceneKind.RunMemberStarted, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"},\"Member\":{\"id\":\"child\"}}");
        var context = Context(EventCapabilities.All, "child") with { Run = new(group, child) };
        Assert.Equal(MindStoreError.Forbidden, Assert.Throws<MindStoreException>(() => context.ValidateScope(observed)).Error);
        Assert.False(context.CanProject(observed));
    }

    [Fact]
    public void MemberBindingCannotAuthorizeAGroupEvent()
    {
        var observed = Event(SceneKind.RunEnded, "{\"runProtocol\":\"observed-subagents-v1\",\"Run\":{\"id\":\"group\"}}");
        Assert.Throws<MindStoreException>(() => Context(EventCapabilities.All, "child").ValidateScope(observed));
        Assert.False(Context(EventCapabilities.All, "child").CanProject(observed));
    }
}
