using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class CliObservationContractTests
{
    private static readonly DateTimeOffset Received = DateTimeOffset.Parse("2026-11-17T20:00:00.1234567+01:00");

    [Theory]
    [InlineData(SceneKind.HarnessObserved)]
    [InlineData(SceneKind.TurnStarted)]
    [InlineData(SceneKind.TurnEnded)]
    [InlineData(SceneKind.ToolCalled)]
    [InlineData(SceneKind.ToolReturned)]
    public void CliReceiptMetadataNeverProjectsEvenWithAllCapabilities(SceneKind kind)
    {
        var item = Event(kind);
        Assert.False(SceneEventValidation.ValidatePayload(item));
        var context = Context(item, EventCapabilities.All);
        context.ValidateScope(item);
        Assert.False(context.CanProject(item));
        var copy = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
        Assert.Equal(SceneEventJson.CanonicalContent(item, item.How), SceneEventJson.CanonicalContent(copy, copy.How));
        Invalid(item with { Session = null });
        Invalid(item with { At = default });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingNativeFieldsAreNotReplacedByReceiptTimeOrSyntheticIdentity(bool explicitNull)
    {
        var item = Event(); var payload = Node(item);
        if (explicitNull)
            foreach (var name in OptionalFields) payload["Cli"]![name] = null;
        item = item with { Payload = Element(payload) };
        Assert.False(SceneEventValidation.ValidatePayload(item));
        Assert.Equal(Received, item.At);
        foreach (var name in OptionalFields)
            Assert.True(!item.Payload.GetProperty("Cli").TryGetProperty(name, out var field) || field.ValueKind == JsonValueKind.Null);
    }

    [Fact]
    public void LiteralNativeFactsAndIndependentClockOffsetsSurviveRoundTrip()
    {
        var item = Event(SceneKind.ToolCalled); var payload = Node(item); var cli = payload["Cli"]!;
        cli["nativeEventId"] = "a79eb87c-e548-4085-b774-c77fd68bf125";
        cli["nativeSessionId"] = "native-session"; cli["messageId"] = "msg_native";
        cli["parentToolUseId"] = "tool_parent"; cli["toolCallId"] = "tool_call"; cli["toolName"] = "Write";
        cli["reportedAt"] = "2026-11-17T21:45:00.123+05:45"; cli["blockIndex"] = int.MaxValue;
        cli["ordinal"] = long.MaxValue; cli["frameBytes"] = 262144;
        item = item with { Payload = Element(payload) };
        Assert.False(SceneEventValidation.ValidatePayload(item));
        var copy = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
        Assert.Equal(Received, copy.At);
        Assert.Equal("2026-11-17T21:45:00.123+05:45", copy.Payload.GetProperty("Cli").GetProperty("reportedAt").GetString());
        Assert.NotEqual(copy.At, copy.Payload.GetProperty("Cli").GetProperty("reportedAt").GetDateTimeOffset());
        Assert.Equal(long.MaxValue, copy.Payload.GetProperty("Cli").GetProperty("ordinal").GetInt64());
    }

    [Theory]
    [InlineData(HarnessId.Copilot)]
    [InlineData(HarnessId.Codex)]
    [InlineData(HarnessId.None)]
    public void CliGrammarDoesNotExpandToAnUnreviewedHarness(HarnessId harness) => Invalid(Event() with { Harness = harness });

    [Theory]
    [InlineData(SceneKind.SessionStarted)]
    [InlineData(SceneKind.SessionEnded)]
    [InlineData(SceneKind.FileWritten)]
    [InlineData(SceneKind.CheckRecorded)]
    [InlineData(SceneKind.InputNeeded)]
    [InlineData(SceneKind.InputAnswered)]
    [InlineData(SceneKind.SettingsChanged)]
    public void CliCannotSelectPrivilegedOrLifecyclePayloads(SceneKind kind) => Invalid(Event(kind));

    [Theory]
    [InlineData("system", "init", """{"model":"fixture/model","permissionMode":"default","effort":"medium"}""")]
    [InlineData("result", "success", """{"model":"fixture/model","contextWindow":1000000}""")]
    public void ScopedReportedSettingsRemainRawOnly(string type, string subtype, string settings)
    {
        var item = Settings(type, subtype, settings);
        Assert.False(SceneEventValidation.ValidatePayload(item));
        Assert.False(Context(item, EventCapabilities.All).CanProject(item));
        var copy = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
        Assert.Equal(SceneEventJson.CanonicalContent(item, item.How), SceneEventJson.CanonicalContent(copy, copy.How));
        Invalid(item with { Kind = SceneKind.ToolReturned });
        Invalid(item with { How = Observed.Inferred });
        Invalid(item with { SourceId = "unbound-settings" });
        var payload = Node(item);
        payload["Cli"]!.AsObject().Remove("nativeSessionId");
        Invalid(item with { Payload = Element(payload) });
    }

    [Theory]
    [InlineData("system", "init", """{}""")]
    [InlineData("system", "init", """{"model":"injected label"}""")]
    [InlineData("system", "init", """{"contextWindow":1000}""")]
    [InlineData("assistant", "init", """{"model":"fixture-model"}""")]
    [InlineData("result", "error", """{"model":"fixture-model","contextWindow":1000}""")]
    [InlineData("result", "success", """{"model":"fixture-model","contextWindow":0}""")]
    [InlineData("result", "success", """{"model":"fixture-model","contextWindow":10.5}""")]
    [InlineData("result", "success", """{"contextWindow":1000}""")]
    public void UnsupportedOrMalformedSettingsCannotBeRenderedFromCliFacts(string type, string subtype, string settings) =>
        Invalid(Settings(type, subtype, settings));

    public static TheoryData<string> RequiredFields => new() { "protocol", "run", "ordinal", "receivedAt", "frameDigest", "frameBytes", "type" };
    [Theory]
    [MemberData(nameof(RequiredFields))]
    public void MissingRequiredReceiptFactIsInvalid(string name)
    {
        var item = Event(); var payload = Node(item); payload["Cli"]!.AsObject().Remove(name);
        Invalid(item with { Payload = Element(payload) });
    }

    [Theory]
    [InlineData("protocol", "\"future-v2\"")]
    [InlineData("run", "\" \"")]
    [InlineData("ordinal", "0")]
    [InlineData("ordinal", "1.5")]
    [InlineData("ordinal", "9223372036854775808")]
    [InlineData("receivedAt", "null")]
    [InlineData("receivedAt", "\"2026-11-17T00:00:00Z\"")]
    [InlineData("frameDigest", "\"sha256:abcd\"")]
    [InlineData("frameDigest", "\"SHA256:0000000000000000000000000000000000000000000000000000000000000000\"")]
    [InlineData("frameDigest", "\"sha256:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA\"")]
    [InlineData("frameBytes", "0")]
    [InlineData("frameBytes", "262145")]
    [InlineData("type", "\" \"")]
    [InlineData("nativeEventId", "\"not-a-guid\"")]
    [InlineData("nativeEventId", "\"00000000-0000-0000-0000-000000000000\"")]
    [InlineData("nativeSessionId", "17")]
    [InlineData("reportedAt", "\"not-a-time\"")]
    [InlineData("toolCallId", "\" \"")]
    [InlineData("blockIndex", "-1")]
    [InlineData("blockIndex", "2147483648")]
    [InlineData("blockIndex", "1.5")]
    [InlineData("arguments", "{}")]
    [InlineData("content", "\"not-ledger-metadata\"")]
    public void InvalidOrContentBearingCliFactsAreRejected(string field, string json)
    {
        var item = Event(); var payload = Node(item); payload["Cli"]![field] = JsonNode.Parse(json);
        Invalid(item with { Payload = Element(payload) });
    }

    [Theory]
    [InlineData("Native")]
    [InlineData("Interaction")]
    [InlineData("Packet")]
    [InlineData("Artifact")]
    [InlineData("tool")]
    public void CliUnionCannotBeMixedWithAnotherGrammar(string field)
    {
        var item = Event(); var payload = Node(item); payload[field] = new JsonObject();
        Invalid(item with { Payload = Element(payload) });
    }

    [Fact]
    public void MalformedCliObjectDuplicateFieldsAndOversizedIdentifiersAreRejected()
    {
        var item = Event(); var payload = Node(item); payload["Cli"] = null;
        Invalid(item with { Payload = Element(payload) });
        payload = Node(item); payload["Cli"]!["messageId"] = new string('x', 257);
        Invalid(item with { Payload = Element(payload) });
        var raw = item.Payload.GetRawText().Replace("\"ordinal\":1", "\"ordinal\":1,\"ordinal\":2", StringComparison.Ordinal);
        Invalid(item with { Payload = JsonDocument.Parse(raw).RootElement.Clone() });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void ExactOwnedCliExitRequiresLifecycleAuthorityWithoutImplyingGenerationSuccess(int exitCode)
    {
        var item = Event(SceneKind.SessionEnded) with { Payload = JsonSerializer.SerializeToElement(new { origin = "owned-cli-exit", exitCode }) };
        Assert.True(SceneEventValidation.ValidatePayload(item));
        Assert.False(Context(item, EventCapabilities.None).CanProject(item));
        Assert.False(Context(item, EventCapabilities.Files).CanProject(item));
        Assert.True(Context(item, EventCapabilities.Lifecycle).CanProject(item));
        Invalid(item with { At = default });
        Assert.Equal(exitCode, SceneEventJson.Deserialize(SceneEventJson.Serialize(item)).Payload.GetProperty("exitCode").GetInt32());
    }

    [Theory]
    [InlineData("{\"origin\":\"owned-cli-exit\"}")]
    [InlineData("{\"origin\":\"owned-cli-exit\",\"exitCode\":null}")]
    [InlineData("{\"origin\":\"owned-cli-exit\",\"exitCode\":1.5}")]
    [InlineData("{\"origin\":\"owned-cli-exit\",\"exitCode\":2147483648}")]
    [InlineData("{\"origin\":\"owned-delete-ack\",\"exitCode\":0}")]
    [InlineData("{\"exitCode\":0}")]
    [InlineData("{\"origin\":\"stdout-result\",\"exitCode\":0}")]
    public void MissingCodeUnprovenExitAndChangedLegacyFormsAreInvalid(string json) =>
        Invalid(Event(SceneKind.SessionEnded) with { Payload = JsonDocument.Parse(json).RootElement.Clone() });

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"origin\":\"owned-delete-ack\"}")]
    public void ExistingEndFormsRemainValid(string json) =>
        Assert.True(SceneEventValidation.ValidatePayload(Event(SceneKind.SessionEnded) with { Payload = JsonDocument.Parse(json).RootElement.Clone() }));

    private static readonly string[] OptionalFields = ["subtype", "nativeSessionId", "nativeEventId", "reportedAt", "messageId",
        "parentToolUseId", "toolCallId", "toolName", "blockIndex"];
    private static SceneEvent Event(SceneKind kind = SceneKind.HarnessObserved)
    {
        var bytes = Encoding.UTF8.GetBytes("{\"type\":\"system\"}\r");
        return new(0, "cli-run:frame-1", Received, "workspace", "logical-session", HarnessId.ClaudeCode, kind, Observed.Observed,
            JsonSerializer.SerializeToElement(new { Cli = new { protocol = "claude-code-stream-json-v1", run = "owned-run", ordinal = 1,
                receivedAt = Received, frameDigest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes)), frameBytes = bytes.Length, type = "system" } }));
    }
    private static JsonObject Node(SceneEvent item) => JsonNode.Parse(item.Payload.GetRawText())!.AsObject();
    private static SceneEvent Settings(string type, string subtype, string settings)
    {
        var item = Event();
        var payload = Node(item);
        var cli = payload["Cli"]!;
        cli["type"] = type;
        cli["subtype"] = subtype;
        cli["nativeSessionId"] = "fixture-native";
        cli["settings"] = JsonNode.Parse(settings);
        return item with { SourceId = SceneEventValidation.CliFrameSourceId("owned-run", 1, item.Kind), Payload = Element(payload) };
    }
    private static JsonElement Element(JsonObject payload) => JsonSerializer.SerializeToElement(payload);
    private static EventContext Context(SceneEvent item, EventCapabilities caps) =>
        new(item.Workspace, item.Session, item.Harness, "recorder", Observed.Observed, caps);
    private static void Invalid(SceneEvent item)
    {
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(item)).Error);
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() => Context(item, EventCapabilities.All).CanProject(item)).Error);
    }
}
