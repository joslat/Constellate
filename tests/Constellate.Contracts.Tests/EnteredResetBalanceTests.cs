using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class EnteredResetBalanceTests
{
    private static readonly DateTimeOffset At = DateTimeOffset.Parse("2026-11-18T19:00:00+01:00", CultureInfo.InvariantCulture);
    private const string Payload = """
        {"resetBalanceProtocol":"claude-user-reset-v1","ResetBalance":{"kind":"weekly","count":2,"expiry":"not-reported","expiresAt":null,"basis":"user-entered","enteredAt":"2026-11-18T19:00:00+01:00"}}
        """;
    private static SceneEvent Event(string payload = Payload) => new(0, "host:reset-balance:entry1", At,
        "workspace", null, HarnessId.ClaudeCode, SceneKind.SettingsChanged, Observed.Observed,
        JsonDocument.Parse(payload).RootElement.Clone());
    private static EventContext Context() => new("workspace", null, HarnessId.ClaudeCode,
        "constellate-reset-balances", Observed.Observed, EventCapabilities.EnteredResetBalances | EventCapabilities.HostIdentity);

    [Fact]
    public void EntryRequiresDedicatedInternalAuthorityAndReservedIdentity()
    {
        var entry = Event(); var context = Context();
        context.ValidateScope(entry);
        Assert.True(SceneEventValidation.ValidatePayload(entry));
        Assert.True(context.CanProject(entry));
        Assert.False((context with { Capabilities = EventCapabilities.HostIdentity }).CanProject(entry));
        Assert.False((context with { Capabilities = EventCapabilities.EnteredResetBalances }).CanProject(entry));
        Assert.False((context with { Capabilities = EventCapabilities.Bootstrap | EventCapabilities.HostIdentity }).CanProject(entry));
        Assert.False((context with { Capabilities = EventCapabilities.Words | EventCapabilities.Approval | EventCapabilities.HostIdentity }).CanProject(entry));
        Assert.False((context with { SourceOwner = "recorder", Capabilities = EventCapabilities.All }).CanProject(entry));
        Assert.False((context with { NormalizedHow = Observed.Reported }).CanProject(entry));
        Assert.False((context with { NormalizedHow = Observed.Inferred }).CanProject(entry));
        Assert.False(context.CanProject(entry with { SourceId = "recorder:entry1" }));
        Assert.Equal(entry, SceneEventJson.Deserialize(SceneEventJson.Serialize(entry)) with { Payload = entry.Payload });
    }

    [Theory]
    [InlineData("five-hour", "0", "not-reported", "null")]
    [InlineData("weekly", "9223372036854775807", "non-expiring", "null")]
    [InlineData("fable", "9007199254740993", "at", "\"2026-11-17T20:00:00+01:00\"")]
    [InlineData("weekly", "null", "not-reported", "null")]
    public void LiteralCountsClearAndPastOrUnknownExpiryRemainValid(string kind, string count, string expiry, string expiresAt)
    {
        var root = JsonNode.Parse(Payload)!;
        root["ResetBalance"]!["kind"] = kind;
        root["ResetBalance"]!["count"] = JsonNode.Parse(count);
        root["ResetBalance"]!["expiry"] = expiry;
        root["ResetBalance"]!["expiresAt"] = JsonNode.Parse(expiresAt);
        Assert.True(SceneEventValidation.ValidatePayload(Event(root.ToJsonString())));
    }

    [Theory]
    [InlineData("kind", "\"month\"")]
    [InlineData("count", "-1")]
    [InlineData("count", "1.5")]
    [InlineData("count", "9223372036854775808")]
    [InlineData("count", "\"2\"")]
    [InlineData("basis", "\"vendor-reported\"")]
    [InlineData("enteredAt", "\"2026-11-18T18:00:00+00:00\"")]
    [InlineData("enteredAt", "null")]
    [InlineData("enteredAt", "\"2026-11-18T19:00:00\"")]
    [InlineData("expiry", "\"tomorrow\"")]
    [InlineData("expiry", "\"at\"")]
    [InlineData("expiresAt", "\"2026-11-19T00:00:00Z\"")]
    [InlineData("unknown", "true")]
    public void InvalidEntryFieldsFailClosed(string field, string json)
    {
        var root = JsonNode.Parse(Payload)!;
        root["ResetBalance"]![field] = JsonNode.Parse(json);
        Assert.Equal(MindStoreError.InvalidInput,
            Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(root.ToJsonString()))).Error);
    }

    [Theory]
    [InlineData("kind")]
    [InlineData("count")]
    [InlineData("expiry")]
    [InlineData("expiresAt")]
    [InlineData("basis")]
    [InlineData("enteredAt")]
    public void EveryEntryFieldMustBeExplicit(string field)
    {
        var root = JsonNode.Parse(Payload)!;
        root["ResetBalance"]!.AsObject().Remove(field);
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(root.ToJsonString())));
    }

    [Fact]
    public void ClearingMustRemoveExpiryAndReservedGrammarCannotMixWithOtherPayloads()
    {
        var root = JsonNode.Parse(Payload)!;
        root["ResetBalance"]!["count"] = null;
        root["ResetBalance"]!["expiry"] = "non-expiring";
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(root.ToJsonString())));
        foreach (var field in new[] { "Workspace", "Interaction", "Cli", "Native" })
        {
            root = JsonNode.Parse(Payload)!; root[field] = new JsonObject();
            Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(root.ToJsonString())));
        }
        root = JsonNode.Parse(Payload)!; root["resetBalanceProtocol"] = "future";
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(root.ToJsonString())));
        root = JsonNode.Parse(Payload)!;
        root["ResetBalance"]!["expiry"] = "at";
        root["ResetBalance"]!["expiresAt"] = "2026-11-20T00:00:00";
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(root.ToJsonString())));
    }

    [Fact]
    public void EnvelopeIsRestrictedAndAbsentProtocolGrantsNoProjection()
    {
        var entry = Event();
        foreach (var invalid in new[] { entry with { Kind = SceneKind.UsageRead }, entry with { Session = "agent" },
            entry with { Harness = HarnessId.Codex }, entry with { How = Observed.Reported }, entry with { At = default } })
            Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(invalid));
        Assert.False((Context() with { Capabilities = EventCapabilities.All }).CanProject(Event("{\"ResetBalance\":{}}")));
        Assert.Equal(MindStoreError.Forbidden, Assert.Throws<MindStoreException>(() =>
            Context().ValidateScope(entry with { Workspace = "foreign" })).Error);
    }
}
