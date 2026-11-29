using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class RootHookObservationContractTests
{
    private static readonly DateTimeOffset Received = DateTimeOffset.Parse("2026-11-29T16:00:00.1234567+01:00");

    [Theory]
    [InlineData("UserPromptSubmit")]
    [InlineData("Stop")]
    public void LiteralNotificationsStayRawWithoutTurnOrWordsAuthority(string name)
    {
        var item = Event(name);
        Assert.False(SceneEventValidation.ValidatePayload(item));
        Assert.False(new EventContext(item.Workspace, item.Session, item.Harness, "trusted-root-observer",
            Observed.Observed, EventCapabilities.All).CanProject(item));
        var copy = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
        Assert.Equal(SceneEventJson.CanonicalContent(item, item.How), SceneEventJson.CanonicalContent(copy, copy.How));
        Assert.False(item.Payload.GetProperty("Hook").TryGetProperty("nativePromptId", out _));
    }

    [Theory]
    [InlineData("protocol", "future-v2")]
    [InlineData("event", "SubagentStop")]
    [InlineData("nativeSessionId", "")]
    [InlineData("receivedAt", "2026-11-29T15:00:01Z")]
    [InlineData("frameDigest", "sha256:abcd")]
    [InlineData("prompt", "private text must not enter metadata")]
    [InlineData("nativePromptId", "not-a-uuid")]
    public void UnsupportedOrReconstructiveMetadataIsRejected(string field, string value)
    {
        var item = Event(); var payload = Node(item); payload["Hook"]![field] = value;
        Invalid(item with { Payload = JsonSerializer.SerializeToElement(payload) });
    }

    [Fact]
    public void StopsDoNotGainTurnLifecycleFileOrApprovalAuthority()
    {
        var item = Event("Stop");
        foreach (var kind in new[] { SceneKind.TurnStarted, SceneKind.TurnEnded, SceneKind.SessionEnded,
            SceneKind.FileWritten, SceneKind.ToolReturned, SceneKind.InputAnswered }) Invalid(item with { Kind = kind });
        var payload = Node(item); payload["Interaction"] = new JsonObject { ["author"] = "you", ["text"] = "approve" };
        Invalid(item with { Payload = JsonSerializer.SerializeToElement(payload) });
    }

    [Fact]
    public void RootScopeAndEventSpecificFlagsAreRequired()
    {
        var item = Event("Stop"); var payload = Node(item); payload["Hook"]!.AsObject().Remove("stopHookActive");
        Invalid(item with { Payload = JsonSerializer.SerializeToElement(payload) });
        payload = Node(Event()); payload["Hook"]!["stopHookActive"] = false;
        Invalid(Event() with { Payload = JsonSerializer.SerializeToElement(payload) });
        Invalid(item with { Session = null });
        Invalid(item with { Harness = HarnessId.Copilot });
        Invalid(item with { How = Observed.Inferred });
    }

    [Fact]
    public void NativePromptIdentityAndIntakeClockRemainLiteral()
    {
        var item = Event("Stop"); var payload = Node(item);
        payload["Hook"]!["nativePromptId"] = "2A26E32C-8EAD-42F5-8960-6F5032A9C1DA";
        item = item with { Payload = JsonSerializer.SerializeToElement(payload) };
        Assert.False(SceneEventValidation.ValidatePayload(item));
        var copy = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
        Assert.Equal("2A26E32C-8EAD-42F5-8960-6F5032A9C1DA", copy.Payload.GetProperty("Hook").GetProperty("nativePromptId").GetString());
        Assert.True(copy.At.EqualsExact(Received));
    }

    private static SceneEvent Event(string name = "UserPromptSubmit")
    {
        var hook = new JsonObject { ["protocol"] = "claude-code-root-hook-v1", ["run"] = "owned-run", ["ordinal"] = 1,
            ["receivedAt"] = Received, ["frameDigest"] = "sha256:" + new string('a', 64), ["frameBytes"] = 128,
            ["event"] = name, ["nativeSessionId"] = "native-root" };
        if (name == "Stop") hook["stopHookActive"] = false;
        return new(0, "hook:frame:fixture-1", Received, "workspace", "logical-session", HarnessId.ClaudeCode,
            SceneKind.HarnessObserved, Observed.Observed, JsonSerializer.SerializeToElement(new JsonObject { ["Hook"] = hook }));
    }
    private static JsonObject Node(SceneEvent item) => JsonNode.Parse(item.Payload.GetRawText())!.AsObject();
    private static void Invalid(SceneEvent item) => Assert.Equal(MindStoreError.InvalidInput,
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(item)).Error);
}