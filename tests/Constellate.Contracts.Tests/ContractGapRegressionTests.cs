using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class ContractGapRegressionTests
{
    private const string CheckPayload = """{"Check":{"id":"check-1","passed":false,"at":"2026-11-16T10:47:00Z"},"Artifact":{"id":"file-1"}}""";
    private const string BootstrapPayload = """{"Decision":{"key":"import.checkpoint"},"Revision":{"id":"r1","text":"Keep each row.","basis":"agent-inferred","at":"2026-11-16T10:47:00Z"}}""";
    private const string ApprovalPayload = """{"Decision":{"key":"import.checkpoint"},"Revision":{"id":"r2","text":"Keep each row.","basis":"user-stated","state":"approved","at":"2026-11-16T10:47:00Z"},"Interaction":{"id":"words-1","author":"you","text":"Keep each row.","at":"2026-11-16T10:46:00Z"}}""";

    public static TheoryData<SceneKind, string> PrimaryTimestamps => new()
    {
        { SceneKind.CheckRecorded, CheckPayload },
        { SceneKind.SettingsChanged, BootstrapPayload },
        { SceneKind.InputNeeded, """{"Decision":{"key":"import.checkpoint"},"Revision":{"id":"r2","state":"proposed","at":"2026-11-16T10:47:00Z"},"PROPOSED_BY":"chat-3"}""" },
        { SceneKind.InputAnswered, ApprovalPayload },
        { SceneKind.TurnEnded, """{"Interaction":{"id":"words-1","author":"you","text":"Keep each row.","at":"2026-11-16T10:47:00Z"}}""" }
    };

    [Theory]
    [MemberData(nameof(PrimaryTimestamps))]
    public void PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(SceneKind kind, string payload)
    {
        var item = Event(kind, payload);
        Assert.True(SceneEventValidation.ValidatePayload(item));
        Assert.True(SceneEventValidation.ValidatePayload(item with { At = item.At.ToOffset(TimeSpan.FromHours(1)) }));
        Invalid(() => SceneEventValidation.ValidatePayload(item with { At = item.At.AddSeconds(1) }));
    }

    [Fact]
    public void ApprovalMayUseEarlierCapturedWordsButNeverFutureWords()
    {
        var item = Event(SceneKind.InputAnswered, ApprovalPayload);
        Assert.True(SceneEventValidation.ValidatePayload(item));
        var payload = JsonNode.Parse(item.Payload.GetRawText())!;
        payload["Interaction"]!["at"] = "2026-11-16T10:47:01Z";
        Invalid(() => SceneEventValidation.ValidatePayload(item with { Payload = Element(payload.ToJsonString()) }));
    }

    [Theory]
    [InlineData("hook returned")]
    [InlineData("sent by you")]
    public void ReadDecisionDeliveryCannotClaimAnotherDeliveryBasis(string basis)
    {
        var payload = JsonSerializer.Serialize(new
        {
            tool = "read_decision", key = "import.checkpoint", Packet = new { id = "packet-1" },
            Revision = new { id = "r1" }, basis
        });
        Invalid(() => SceneEventValidation.ValidatePayload(Event(SceneKind.ToolReturned, payload)));
    }

    [Fact]
    public void RecallHasItsOwnBoundedHookDeliveryPayload()
    {
        var item = Event(SceneKind.ToolReturned, RecallPayload(1));
        Assert.True(SceneEventValidation.ValidatePayload(item));
        Assert.True(SceneEventValidation.ValidatePayload(item with { Payload = Element(RecallPayload(64)) }));
        Invalid(() => SceneEventValidation.ValidatePayload(item with { Payload = Element(RecallPayload(0)) }));
        Invalid(() => SceneEventValidation.ValidatePayload(item with { Payload = Element(RecallPayload(65)) }));
        Invalid(() => SceneEventValidation.ValidatePayload(item with { Session = null }));
        Invalid(() => SceneEventValidation.ValidatePayload(item with
        {
            Payload = Element(RecallPayload(1).Replace("hook returned", "tool returned", StringComparison.Ordinal))
        }));
    }

    [Theory]
    [InlineData("faultRow")]
    [InlineData("missing")]
    public void RowIdentifiersCannotExceedTheInt32Domain(string member)
    {
        var payload = JsonNode.Parse(CheckPayload)!;
        payload["Check"]![member] = member == "missing" ? new JsonArray(JsonValue.Create(2147483648L)) : JsonValue.Create(2147483648L);
        Invalid(() => SceneEventValidation.ValidatePayload(Event(SceneKind.CheckRecorded, payload.ToJsonString())));
        payload["Check"]![member] = member == "missing" ? new JsonArray(JsonValue.Create(int.MaxValue)) : JsonValue.Create(int.MaxValue);
        payload["Check"]!["rowCount"] = long.MaxValue;
        Assert.True(SceneEventValidation.ValidatePayload(Event(SceneKind.CheckRecorded, payload.ToJsonString())));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"role\":null}")]
    public void SessionRoleCanRemainUnreported(string payload)
    {
        Assert.True(SceneEventValidation.ValidatePayload(Event(SceneKind.SessionStarted, payload)));
        var role = typeof(StaleHolder).GetProperty(nameof(StaleHolder.Role))!;
        Assert.Equal(NullabilityState.Nullable, new NullabilityInfoContext().Create(role).ReadState);
    }

    [Theory]
    [InlineData("envelope")]
    [InlineData("payload")]
    [InlineData("serialize")]
    [InlineData("canonical")]
    public void DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(string entryPoint)
    {
        var item = Event(SceneKind.UsageRead, """{"nested":[{"n":1,"n":2}]}""");
        Invalid(() =>
        {
            switch (entryPoint)
            {
                case "envelope": SceneEventValidation.ValidateEnvelope(item); break;
                case "payload": SceneEventValidation.ValidatePayload(item); break;
                case "serialize": SceneEventJson.Serialize(item); break;
                case "canonical": SceneEventJson.CanonicalContent(item, Observed.Reported); break;
            }
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("proposed")]
    [InlineData("superseded")]
    public void UserStatedBootstrapMustExplicitlyBeApproved(string? state)
    {
        var payload = JsonNode.Parse(BootstrapPayload)!;
        payload["Revision"]!["basis"] = "user-stated";
        if (state is not null) payload["Revision"]!["state"] = state;
        Invalid(() => SceneEventValidation.ValidatePayload(Event(SceneKind.SettingsChanged, payload.ToJsonString())));
        payload["Revision"]!["state"] = "approved";
        Assert.True(SceneEventValidation.ValidatePayload(Event(SceneKind.SettingsChanged, payload.ToJsonString())));
    }

    [Fact]
    public void OnlyAgentInferredBootstrapMayOmitItsProposedDefaultState()
    {
        var payload = JsonNode.Parse(BootstrapPayload)!;
        Assert.True(SceneEventValidation.ValidatePayload(Event(SceneKind.SettingsChanged, payload.ToJsonString())));
        payload["Revision"]!["basis"] = "tool-observed";
        Invalid(() => SceneEventValidation.ValidatePayload(Event(SceneKind.SettingsChanged, payload.ToJsonString())));
    }

    private static string RecallPayload(int count) => JsonSerializer.Serialize(new
    {
        tool = "recall", Packet = new { id = "packet-1" },
        Revision = Enumerable.Range(1, count).Select(value => new { id = $"revision-{value}" }).ToArray(),
        basis = "hook returned"
    });

    private static SceneEvent Event(SceneKind kind, string payload) => new(
        0, "test:regression-1", DateTimeOffset.Parse("2026-11-16T10:47:00Z"), "checkpoint-lab", "chat-3",
        HarnessId.Copilot, kind, Observed.Reported, Element(payload));

    private static JsonElement Element(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static void Invalid(Action action)
    {
        var error = Assert.Throws<MindStoreException>(action);
        Assert.Equal(MindStoreError.InvalidInput, error.Error);
        Assert.Equal("invalid_input", error.Code);
    }
}
