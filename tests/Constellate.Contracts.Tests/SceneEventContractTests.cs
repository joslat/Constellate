using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class SceneEventContractTests
{
    [Fact]
    public void AuthoredFixtureUsesTheApprovedFormatAndAllDefinedLoopPayloads()
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Story", "checkpoint-story.events.jsonl"));
        Assert.Equal(21, lines.Length);
        var events = lines.Select(SceneEventJson.Deserialize).ToArray();
        Assert.Equal(Enumerable.Range(1, 21).Select(value => (long)value), events.Select(item => item.Seq));
        Assert.Equal(21, events.Select(item => item.SourceId).Distinct(StringComparer.Ordinal).Count());
        foreach (var item in events)
        {
            Assert.Equal($"checkpoint-story:{item.Seq:D4}", item.SourceId);
            Assert.Equal("checkpoint-lab", item.Workspace);
            Assert.Equal(Observed.Inferred, item.How);
            Assert.True(SceneEventValidation.ValidatePayload(item));
            var replayed = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
            Assert.Equal(SceneEventJson.CanonicalContent(item, item.How), SceneEventJson.CanonicalContent(replayed, replayed.How));
        }
    }

    [Theory]
    [InlineData("Seq")]
    [InlineData("SourceId")]
    [InlineData("Workspace")]
    [InlineData("Session")]
    [InlineData("At")]
    [InlineData("Harness")]
    [InlineData("Kind")]
    [InlineData("How")]
    [InlineData("Payload")]
    public void RequiredEnvelopeMembersCannotBeOmitted(string member)
    {
        var node = JsonNode.Parse(SceneEventJson.Serialize(Raw()))!.AsObject();
        node.Remove(member);
        Invalid(() => SceneEventJson.Deserialize(node.ToJsonString()));
    }

    [Theory]
    [InlineData("\"Harness\":\"Copilot\"", "\"Harness\":0")]
    [InlineData("\"Harness\":\"Copilot\"", "\"Harness\":\"copilot\"")]
    [InlineData("\"Kind\":\"UsageRead\"", "\"Kind\":\"NotAKind\"")]
    [InlineData("\"How\":\"Reported\"", "\"How\":1")]
    public void EnumWireNamesAreExactStrings(string before, string after)
    {
        var json = SceneEventJson.Serialize(Raw()).Replace(before, after, StringComparison.Ordinal);
        Invalid(() => SceneEventJson.Deserialize(json));
    }

    [Fact]
    public void EnvelopeCasingAndUnknownMembersAreRejected()
    {
        var node = JsonNode.Parse(SceneEventJson.Serialize(Raw()))!.AsObject();
        node["workspace"] = node["Workspace"]!.GetValue<string>();
        node.Remove("Workspace");
        Invalid(() => SceneEventJson.Deserialize(node.ToJsonString()));
        node.Remove("workspace");
        node["Workspace"] = "checkpoint-lab";
        node["Approve"] = true;
        Invalid(() => SceneEventJson.Deserialize(node.ToJsonString()));
    }

    [Fact]
    public void DuplicatePropertiesAreRejectedRatherThanChoosingAValue()
    {
        var json = SceneEventJson.Serialize(Raw("{\"n\":1}"));
        Invalid(() => SceneEventJson.Deserialize(json.Replace("\"n\":1", "\"n\":1,\"n\":2", StringComparison.Ordinal)));
    }

    [Fact]
    public void EnvelopeRejectsBlankIdentityAndNegativeSequence()
    {
        Invalid(() => SceneEventValidation.ValidateEnvelope(Raw() with { SourceId = " " }));
        Invalid(() => SceneEventValidation.ValidateEnvelope(Raw() with { Seq = -1 }));
    }

    [Fact]
    public void OversizedIngressHasAStableError()
    {
        var error = Assert.Throws<MindStoreException>(() => SceneEventJson.Deserialize(
            SceneEventJson.Serialize(Raw()) + new string(' ', ContractLimits.MaxIngressBytes)));
        Assert.Equal(MindStoreError.PayloadTooLarge, error.Error);
        Assert.Equal("payload_too_large", error.Code);
    }

    [Fact]
    public void CanonicalContentIgnoresObjectOrderingSequenceIdentityAndAssertedBasis()
    {
        var first = Raw("{\"b\":{\"y\":2,\"x\":1},\"a\":[1,2]}");
        var second = Raw("{\"a\":[1,2],\"b\":{\"x\":1,\"y\":2}}") with
        {
            Seq = 42,
            SourceId = "another-source",
            How = Observed.Observed,
            At = first.At.ToOffset(TimeSpan.FromHours(1))
        };
        Assert.Equal(
            SceneEventJson.CanonicalContent(first, Observed.Reported),
            SceneEventJson.CanonicalContent(second, Observed.Reported));
    }

    [Theory]
    [InlineData("{\"n\":1}", "{\"n\":1.0}")]
    [InlineData("{\"n\":[1,2]}", "{\"n\":[2,1]}")]
    [InlineData("{\"text\":\"word\"}", "{\"text\":\"word \"}")]
    public void CanonicalContentRetainsNumericSpellingArrayOrderAndExactText(string first, string second)
    {
        Assert.NotEqual(
            SceneEventJson.CanonicalContent(Raw(first), Observed.Reported),
            SceneEventJson.CanonicalContent(Raw(second), Observed.Reported));
    }

    [Fact]
    public void UnsupportedProjectionPreservesRawObjectData()
    {
        var item = Raw("{\"phases\":[{\"name\":\"future phase\",\"count\":3}]}") with { Kind = SceneKind.RunStarted };
        Assert.False(SceneEventValidation.ValidatePayload(item));
        var read = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
        Assert.Equal("future phase", read.Payload.GetProperty("phases")[0].GetProperty("name").GetString());
    }

    [Fact]
    public void UnrelatedToolPayloadIsRawOnly()
    {
        var item = Raw("{\"tool\":\"other_tool\",\"output\":\"untrusted\"}") with { Kind = SceneKind.ToolReturned };
        Assert.False(SceneEventValidation.ValidatePayload(item));
    }

    [Fact]
    public void ProposalPayloadRequiresItsDecisionAndRejectsExtraGraphInstructions()
    {
        var item = Raw("""
            {"Decision":{"key":"import.checkpoint"},"Revision":{"id":"r2","state":"proposed"},
             "PROPOSED_BY":"chat-3","SUPPORTED_BY":["check-1"]}
            """) with { Kind = SceneKind.InputNeeded, Session = "chat-3" };
        Assert.True(SceneEventValidation.ValidatePayload(item));
        var payload = JsonNode.Parse(item.Payload.GetRawText())!.AsObject();
        payload.Remove("Decision");
        Invalid(() => SceneEventValidation.ValidatePayload(item with { Payload = Element(payload.ToJsonString()) }));
        payload["Decision"] = new JsonObject { ["key"] = "import.checkpoint" };
        payload["Cypher"] = "arbitrary statement";
        Invalid(() => SceneEventValidation.ValidatePayload(item with { Payload = Element(payload.ToJsonString()) }));
    }

    [Fact]
    public void ExactUserWordsAreRetainedAndCannotBeSubstitutedByApprovalPayload()
    {
        const string words = "  each row\r\nand its checkpoint together.  ";
        var item = Approval(words);
        var read = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
        Assert.Equal(words, read.Payload.GetProperty("Interaction").GetProperty("text").GetString());
        var payload = JsonNode.Parse(item.Payload.GetRawText())!;
        payload["Revision"]!["text"] = words.Trim();
        Invalid(() => SceneEventValidation.ValidatePayload(item with { Payload = Element(payload.ToJsonString()) }));
    }

    [Fact]
    public void UserTurnCaptureHasNoApprovalFields()
    {
        var item = Raw("""
            {"Interaction":{"id":"words-1","author":"you","text":"Keep this sentence.",
             "at":"2026-11-16T10:47:00Z"}}
            """) with { Kind = SceneKind.TurnEnded };
        Assert.True(SceneEventValidation.ValidatePayload(item));
        var payload = JsonNode.Parse(item.Payload.GetRawText())!.AsObject();
        payload["Decision"] = new JsonObject { ["key"] = "import.checkpoint" };
        Invalid(() => SceneEventValidation.ValidatePayload(item with { Payload = Element(payload.ToJsonString()) }));
    }

    [Fact]
    public void MeasuredCheckRequiresOutcomeTimeAndExactArtifactIdentity()
    {
        var item = Raw("""
            {"Check":{"id":"check-1","passed":false,"at":"2026-11-16T10:47:00Z"},
             "Artifact":{"id":"ImportBatch.cs@1"}}
            """) with { Kind = SceneKind.CheckRecorded };
        Assert.True(SceneEventValidation.ValidatePayload(item));
        var payload = JsonNode.Parse(item.Payload.GetRawText())!;
        payload["Check"]!.AsObject().Remove("passed");
        Invalid(() => SceneEventValidation.ValidatePayload(item with { Payload = Element(payload.ToJsonString()) }));
    }

    [Fact]
    public void MetadataUsesApprovedWireNamesOutsideTheImmutableEventAndReceipt()
    {
        var item = Raw();
        var receipt = new EventReceipt("receipt-1", item.Workspace, item.SourceId, 1);
        var recorded = new RecordedEvent(item with { Seq = 1 }, receipt,
            new EventMetadata(ProjectionDisposition.RawOnly, ExportStatus.Pending, true));
        var json = JsonSerializer.Serialize(recorded, SceneEventJson.Options);
        using var document = JsonDocument.Parse(json);
        Assert.Equal("raw-only", document.RootElement.GetProperty("Metadata").GetProperty("Projection").GetString());
        Assert.Equal("pending", document.RootElement.GetProperty("Metadata").GetProperty("Export").GetString());
        Assert.Equal("committed", document.RootElement.GetProperty("Receipt").GetProperty("State").GetString());
        Assert.False(document.RootElement.GetProperty("Event").TryGetProperty("Metadata", out _));
        Assert.False(document.RootElement.GetProperty("Receipt").TryGetProperty("Export", out _));
    }

    [Fact]
    public void MissingEvidenceObservationsAreNullableInsteadOfInvented()
    {
        var check = new Check("legacy-check");
        Assert.Null(check.Passed);
        Assert.Null(check.RowCount);
        Assert.Null(check.Missing);
        Assert.Null(new Artifact("legacy-artifact").Digest);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(0, 0)]
    [InlineData(0, 1001)]
    public void EventTailReadsHaveBoundedCursorAndPageSize(long afterSeq, int pageSize)
    {
        Invalid(() => SceneEventValidation.ValidateEventPage(afterSeq, pageSize));
        SceneEventValidation.ValidateEventPage(0, ContractLimits.MaxEventPageSize);
    }

    private static SceneEvent Raw(string payload = "{}") =>
        new(0, "test:source-1", DateTimeOffset.Parse("2026-11-16T10:47:00Z"), "checkpoint-lab",
            null, HarnessId.Copilot, SceneKind.UsageRead, Observed.Reported, Element(payload));

    private static SceneEvent Approval(string words)
    {
        var payload = new
        {
            Decision = new { key = "import.checkpoint" },
            Revision = new { id = "r2", text = words, basis = "user-stated", state = "approved", at = "2026-11-16T10:47:00Z" },
            Interaction = new { id = "words-1", author = "you", text = words, at = "2026-11-16T10:47:00Z" }
        };
        return Raw() with { Kind = SceneKind.InputAnswered, Payload = JsonSerializer.SerializeToElement(payload) };
    }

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
