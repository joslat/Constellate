using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class HandoverContractTests
{
    private const string Request = """
        {"handoverProtocol":"handover-v1","Handoff":{"id":"handoff:1","task":"task","goal":"Resume the import safely.","from":"source","to":"recipient","targetHarness":"ClaudeCode","Git":{"repository":"repo:1","folder":"checkout","branch":"main","commit":"0123456789012345678901234567890123456789","dirty":false,"dirtyOverride":false},"note":"  Exact note.\r\n","transcript":null}}
        """;
    private const string Context = """
        {"handoverProtocol":"handover-v1","tool":"read_handover","Handoff":{"id":"handoff:1"},"requiredKeys":["rule"],"basis":"tool returned"}
        """;
    private const string Continued = """
        {"handoverProtocol":"handover-v1","Handoff":{"id":"handoff:1"},"Context":{"sourceId":"host:handoff-context:1"},"Packets":[{"key":"rule","id":"packet:1"}],"basis":"tool returned"}
        """;

    private static SceneEvent Event(SceneKind kind, string payload) => new(0, "host:handoff:1", DateTimeOffset.UnixEpoch,
        "workspace", kind == SceneKind.HandoffRequested ? "source" : "recipient",
        kind == SceneKind.HandoffRequested ? HarnessId.Copilot : HarnessId.ClaudeCode, kind, Observed.Observed,
        JsonDocument.Parse(payload).RootElement.Clone());
    private static EventContext Authority(SceneEvent e) => new(e.Workspace, e.Session, e.Harness, "constellate-handover",
        Observed.Observed, EventCapabilities.Handovers | EventCapabilities.HostIdentity);

    [Theory]
    [InlineData(SceneKind.HandoffRequested, Request)]
    [InlineData(SceneKind.ToolReturned, Context)]
    [InlineData(SceneKind.SessionContinued, Continued)]
    public void EachStageRequiresDedicatedInternalAuthority(SceneKind kind, string payload)
    {
        var e = Event(kind, payload); var authority = Authority(e);
        Assert.True(SceneEventValidation.ValidatePayload(e)); authority.ValidateScope(e);
        Assert.True(authority.CanProject(e));
        Assert.False((authority with { Capabilities = EventCapabilities.HostIdentity }).CanProject(e));
        Assert.False((authority with { Capabilities = EventCapabilities.Handovers }).CanProject(e));
        Assert.False((authority with { Capabilities = EventCapabilities.Approval | EventCapabilities.ComposerWords | EventCapabilities.Words | EventCapabilities.HostIdentity }).CanProject(e));
        Assert.False((authority with { SourceOwner = "agent", Capabilities = EventCapabilities.All }).CanProject(e));
        Assert.False((authority with { NormalizedHow = Observed.Reported }).CanProject(e));
        Assert.False(authority.CanProject(e with { SourceId = "external:claim" }));
        Assert.Equal(payload, SceneEventJson.Deserialize(SceneEventJson.Serialize(e)).Payload.GetRawText());
    }

    [Theory]
    [InlineData("from", "\"other\"")]
    [InlineData("to", "\"source\"")]
    [InlineData("targetHarness", "\"Copilot\"")]
    [InlineData("targetHarness", "\"None\"")]
    [InlineData("targetHarness", "2")]
    [InlineData("note", "null")]
    [InlineData("note", "\"bad\\u0000note\"")]
    [InlineData("task", "\"\"")]
    [InlineData("goal", "null")]
    [InlineData("goal", "\"\"")]
    [InlineData("unknown", "true")]
    public void InvalidRequestFieldsAreRejected(string field, string json)
    {
        var root = JsonNode.Parse(Request)!; root["Handoff"]![field] = JsonNode.Parse(json);
        Reject(SceneKind.HandoffRequested, root);
    }

    [Theory]
    [InlineData("commit", "\"short\"")]
    [InlineData("commit", "\"xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx\"")]
    [InlineData("branch", "null")]
    [InlineData("folder", "\"C:/checkout\"")]
    [InlineData("dirty", "true")]
    [InlineData("dirtyOverride", "null")]
    [InlineData("unknown", "false")]
    public void InvalidOrUnapprovedGitFactsAreRejected(string field, string json)
    {
        var root = JsonNode.Parse(Request)!; root["Handoff"]!["Git"]![field] = JsonNode.Parse(json);
        Reject(SceneKind.HandoffRequested, root);
    }

    [Fact]
    public void ExactNoteDirtyOverrideAndReportedTranscriptArePreserved()
    {
        var root = JsonNode.Parse(Request)!; var handoff = root["Handoff"]!;
        handoff["Git"]!["dirty"] = true; handoff["Git"]!["dirtyOverride"] = true;
        handoff["transcript"] = new JsonObject { ["source"] = "Copilot", ["reference"] = "reported:opaque" };
        var e = Event(SceneKind.HandoffRequested, root.ToJsonString());
        var roundtrip = SceneEventJson.Deserialize(SceneEventJson.Serialize(e));
        Assert.Equal("  Exact note.\r\n", roundtrip.Payload.GetProperty("Handoff").GetProperty("note").GetString());
        handoff["note"] = ""; Assert.True(SceneEventValidation.ValidatePayload(Event(SceneKind.HandoffRequested, root.ToJsonString())));
        handoff["transcript"]!["source"] = "ClaudeCode"; Reject(SceneKind.HandoffRequested, root);
        handoff["transcript"] = null; handoff["note"] = new string('x', 4097); Reject(SceneKind.HandoffRequested, root);
    }

    [Theory]
    [InlineData("id")]
    [InlineData("task")]
    [InlineData("goal")]
    [InlineData("from")]
    [InlineData("to")]
    [InlineData("targetHarness")]
    [InlineData("Git")]
    [InlineData("note")]
    [InlineData("transcript")]
    public void EveryRequestFieldIsExplicit(string field)
    {
        var root = JsonNode.Parse(Request)!; root["Handoff"]!.AsObject().Remove(field);
        Reject(SceneKind.HandoffRequested, root);
    }

    [Fact]
    public void OpaqueTaskWithEmptyNoteStillCarriesItsSeparateTrustedGoal()
    {
        var root = JsonNode.Parse(Request)!;
        root["Handoff"]!["task"] = "task:opaque:8912"; root["Handoff"]!["note"] = "";
        var e = SceneEventJson.Deserialize(SceneEventJson.Serialize(Event(SceneKind.HandoffRequested, root.ToJsonString())));
        Assert.Equal("task:opaque:8912", e.Payload.GetProperty("Handoff").GetProperty("task").GetString());
        Assert.Equal("", e.Payload.GetProperty("Handoff").GetProperty("note").GetString());
        Assert.Equal("Resume the import safely.", e.Payload.GetProperty("Handoff").GetProperty("goal").GetString());
        root["Handoff"]!["goal"] = new string('x', ContractLimits.MaxRevisionTextLength + 1);
        Reject(SceneKind.HandoffRequested, root);
    }

    [Theory]
    [InlineData("[]", "[]")]
    [InlineData("[\"one\",\"two\"]", "[{\"key\":\"one\",\"id\":\"p1\"},{\"key\":\"two\",\"id\":\"p2\"}]")]
    public void EmptyAndMultipleScopeReferencesAreValid(string keys, string packets)
    {
        var context = JsonNode.Parse(Context)!; context["requiredKeys"] = JsonNode.Parse(keys);
        Assert.True(SceneEventValidation.ValidatePayload(Event(SceneKind.ToolReturned, context.ToJsonString())));
        var continued = JsonNode.Parse(Continued)!; continued["Packets"] = JsonNode.Parse(packets);
        Assert.True(SceneEventValidation.ValidatePayload(Event(SceneKind.SessionContinued, continued.ToJsonString())));
    }

    [Theory]
    [InlineData("[\"same\",\"same\"]")]
    [InlineData("[null]")]
    [InlineData("[2]")]
    [InlineData("{}")]
    public void InvalidKeySetsAreRejected(string keys)
    {
        var root = JsonNode.Parse(Context)!; root["requiredKeys"] = JsonNode.Parse(keys);
        Reject(SceneKind.ToolReturned, root);
    }

    [Theory]
    [InlineData("[{\"key\":\"same\",\"id\":\"p1\"},{\"key\":\"same\",\"id\":\"p2\"}]")]
    [InlineData("[{\"key\":\"one\",\"id\":\"same\"},{\"key\":\"two\",\"id\":\"same\"}]")]
    [InlineData("[{\"key\":\"one\"}]")]
    [InlineData("null")]
    public void InvalidPacketSetsAreRejected(string packets)
    {
        var root = JsonNode.Parse(Continued)!; root["Packets"] = JsonNode.Parse(packets);
        Reject(SceneKind.SessionContinued, root);
    }

    [Fact]
    public void LimitsMixedGrammarAndUnsupportedStagesFailClosed()
    {
        var root = JsonNode.Parse(Context)!;
        root["requiredKeys"] = JsonSerializer.SerializeToNode(Enumerable.Range(0, 65).Select(i => "key-" + i));
        Reject(SceneKind.ToolReturned, root);
        root = JsonNode.Parse(Continued)!;
        root["Packets"] = JsonSerializer.SerializeToNode(Enumerable.Range(0, 65).Select(i => new { key = "key-" + i, id = "packet-" + i }));
        Reject(SceneKind.SessionContinued, root);
        root = JsonNode.Parse(Continued)!; root["Context"]!["sourceId"] = "external:claim";
        Reject(SceneKind.SessionContinued, root);
        root = JsonNode.Parse(Context)!; root["basis"] = "model used"; Reject(SceneKind.ToolReturned, root);
        root = JsonNode.Parse(Request)!; root["handoverProtocol"] = "future"; Reject(SceneKind.HandoffRequested, root);
        foreach (var extra in new[] { "Cli", "Native", "resetBalanceProtocol", "Interaction" })
        { root = JsonNode.Parse(Request)!; root[extra] = new JsonObject(); Reject(SceneKind.HandoffRequested, root); }
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(SceneKind.UsageRead, Request)));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(SceneKind.HandoffRequested, Request) with { Session = null }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(SceneKind.HandoffRequested, Request) with { How = Observed.Reported }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(SceneKind.HandoffRequested, Request) with { At = default }));
        var old = Event(SceneKind.SessionContinued, "{}");
        Assert.False(SceneEventValidation.ValidatePayload(old)); Assert.False(Authority(old).CanProject(old));
    }

    private static void Reject(SceneKind kind, JsonNode root) => Assert.Equal(MindStoreError.InvalidInput,
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(kind, root.ToJsonString()))).Error);
}
