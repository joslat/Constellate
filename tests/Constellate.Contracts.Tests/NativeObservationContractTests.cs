using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class NativeObservationContractTests
{
    public static TheoryData<SceneKind, string> RawKinds => new()
    {
        { SceneKind.TurnStarted, "assistant.turn_start" },
        { SceneKind.TurnEnded, "assistant.turn_end" },
        { SceneKind.ToolCalled, "tool.execution_start" },
        { SceneKind.ToolReturned, "tool.execution_complete" },
        { SceneKind.HarnessObserved, "user.message" },
        { SceneKind.HarnessObserved, "assistant.message" },
        { SceneKind.HarnessObserved, "session.idle" },
        { SceneKind.HarnessObserved, "session.error" },
        { SceneKind.HarnessObserved, "abort" },
        { SceneKind.HarnessObserved, "session.shutdown" },
        { SceneKind.HarnessObserved, "unsupported" }
    };

    [Theory]
    [MemberData(nameof(RawKinds))]
    public void NativeRawFactsNeverProjectEvenWithEveryCapability(SceneKind kind, string nativeKind)
    {
        var item = Event(kind, nativeKind);
        Assert.False(SceneEventValidation.ValidatePayload(item));
        Assert.False(Context(item, EventCapabilities.All).CanProject(item));
        var copy = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
        Assert.Equal(SceneEventJson.CanonicalContent(item, item.How), SceneEventJson.CanonicalContent(copy, copy.How));
        Invalid(item with { Session = null });
        Invalid(item with { At = default });
    }

    [Fact]
    public void NativeStartKeepsLifecycleAuthorityAndDistinctLogicalIdentity()
    {
        var item = Event(SceneKind.SessionStarted, "session.start");
        Assert.NotEqual(item.Session, item.Payload.GetProperty("Native").GetProperty("nativeSessionId").GetString());
        Assert.True(SceneEventValidation.ValidatePayload(item));
        Assert.True(Context(item, EventCapabilities.Lifecycle).CanProject(item));
        Assert.False(Context(item, EventCapabilities.None).CanProject(item));
        var payload = JsonNode.Parse(item.Payload.GetRawText())!.AsObject();
        payload["role"] = "Configured importer";
        payload["Task"] = new JsonObject { ["id"] = "resume-import" };
        Assert.True(SceneEventValidation.ValidatePayload(item with { Payload = Element(payload) }));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CorrelationAbsenceAndNullRemainValidWithoutGuessedJoins(bool explicitNull)
    {
        var item = Event(SceneKind.ToolReturned, "tool.execution_complete");
        var payload = JsonNode.Parse(item.Payload.GetRawText())!.AsObject();
        foreach (var field in Correlations)
            if (explicitNull) payload["Native"]![field] = null;
        Assert.False(SceneEventValidation.ValidatePayload(item with { Payload = Element(payload) }));
        payload["Native"]!["previousEventId"] = "b5bcaaee-f356-488a-b7db-7bd839ad0548";
        foreach (var field in Correlations.Where(field => field != "previousEventId")) payload["Native"]![field] = new string('x', 256);
        Assert.False(SceneEventValidation.ValidatePayload(item with { Payload = Element(payload) }));
        payload["Native"]!["toolName"] = new string('x', 257);
        Invalid(item with { Payload = Element(payload) });
    }

    [Theory]
    [InlineData("missingNative")]
    [InlineData("nullNative")]
    [InlineData("missingId")]
    [InlineData("emptyId")]
    [InlineData("badId")]
    [InlineData("blankSession")]
    [InlineData("longSession")]
    [InlineData("badKind")]
    [InlineData("emptyPrevious")]
    [InlineData("wrongCorrelationType")]
    [InlineData("extraPayload")]
    [InlineData("content")]
    [InlineData("arguments")]
    [InlineData("results")]
    [InlineData("error")]
    [InlineData("stack")]
    [InlineData("usage")]
    [InlineData("success")]
    [InlineData("readOnly")]
    [InlineData("timestamp")]
    public void MissingMalformedAndContentBearingReferencesAreInvalid(string mutation)
    {
        var item = Event(SceneKind.HarnessObserved, "session.idle");
        var payload = JsonNode.Parse(item.Payload.GetRawText())!.AsObject();
        var native = payload["Native"]!.AsObject();
        switch (mutation)
        {
            case "missingNative": payload.Remove("Native"); break;
            case "nullNative": payload["Native"] = null; break;
            case "missingId": native.Remove("eventId"); break;
            case "emptyId": native["eventId"] = Guid.Empty.ToString(); break;
            case "badId": native["eventId"] = "not-an-event-id"; break;
            case "blankSession": native["nativeSessionId"] = " "; break;
            case "longSession": native["nativeSessionId"] = new string('x', 257); break;
            case "badKind": native["kind"] = "arbitrary.native.type"; break;
            case "emptyPrevious": native["previousEventId"] = Guid.Empty.ToString(); break;
            case "wrongCorrelationType": native["toolCallId"] = 1; break;
            case "extraPayload": payload["other"] = true; break;
            default: native[mutation] = "unapproved observed content"; break;
        }
        Invalid(item with { Payload = Element(payload) });
    }

    [Theory]
    [MemberData(nameof(RawKinds))]
    public void NativeKindsCannotClaimAnotherSceneVariant(SceneKind kind, string nativeKind)
    {
        var wrong = Event(kind, nativeKind == "assistant.turn_start" ? "session.idle" : "assistant.turn_start");
        Invalid(wrong);
    }

    [Theory]
    [InlineData(SceneKind.UsageRead)]
    [InlineData(SceneKind.RunStarted)]
    [InlineData(SceneKind.InputNeeded)]
    [InlineData(SceneKind.InputAnswered)]
    [InlineData(SceneKind.SessionEnded)]
    public void NativeMarkerOnOtherKindsCannotFallBackToGenericRawAcceptance(SceneKind kind) =>
        Invalid(Event(kind, "session.idle"));

    [Theory]
    [InlineData("tool")]
    [InlineData("Packet")]
    [InlineData("Revision")]
    [InlineData("Interaction")]
    public void NativeAndLegacyMarkersCannotSelectPrivilegedEffects(string marker)
    {
        var item = Event(marker == "Interaction" ? SceneKind.TurnEnded : SceneKind.ToolReturned,
            marker == "Interaction" ? "assistant.turn_end" : "tool.execution_complete");
        var payload = JsonNode.Parse(item.Payload.GetRawText())!.AsObject();
        payload[marker] = marker == "tool" ? JsonValue.Create("read_decision") : new JsonObject { ["id"] = "unrelated" };
        Invalid(item with { Payload = Element(payload) });
    }

    [Fact]
    public void OnlyExplicitOwnedDeleteAcknowledgementExtendsTheLegacyEndGrammar()
    {
        var item = Event(SceneKind.SessionEnded, "session.shutdown") with { Payload = JsonSerializer.SerializeToElement(new { origin = "owned-delete-ack" }) };
        Assert.True(SceneEventValidation.ValidatePayload(item));
        Assert.True(Context(item, EventCapabilities.Lifecycle).CanProject(item));
        Assert.True(SceneEventValidation.ValidatePayload(item with { Payload = JsonSerializer.SerializeToElement(new { }) }));
        Invalid(item with { At = default });
        Invalid(item with { Payload = JsonSerializer.SerializeToElement(new { origin = "session.idle" }) });
    }

    private static readonly string[] Correlations = ["previousEventId", "agentId", "messageId", "originatingMessageId",
        "clientTurnId", "nativeTurnId", "toolCallId", "parentToolCallId", "toolName", "mcpServerName", "mcpToolName"];
    private static SceneEvent Event(SceneKind kind, string nativeKind) => new(0, "native-test", DateTimeOffset.Parse("2026-11-16T12:00:00Z"),
        "workspace", "logical-session", HarnessId.Copilot, kind, Observed.Observed,
        JsonSerializer.SerializeToElement(new { Native = new { eventId = "5b304678-dd88-46c5-9ba4-50b40b044572", nativeSessionId = "native-session", kind = nativeKind } }));
    private static EventContext Context(SceneEvent item, EventCapabilities capabilities) =>
        new(item.Workspace, item.Session, item.Harness, "native-observer", Observed.Observed, capabilities);
    private static JsonElement Element(JsonNode value) => JsonSerializer.SerializeToElement(value);
    private static void Invalid(SceneEvent item)
    {
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(item)).Error);
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() => Context(item, EventCapabilities.All).CanProject(item)).Error);
    }
}
