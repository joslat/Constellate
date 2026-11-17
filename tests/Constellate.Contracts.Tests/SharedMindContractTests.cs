using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class SharedMindContractTests
{
    [Fact]
    public void ExistingRevisionWireShapeAndOldApprovalSnapshotRemainCompatible()
    {
        const string old = """{"Id":"r1","Text":"exact\r\nwords","Basis":"user-stated","State":"approved","At":"2026-11-16T10:00:00+00:00","IsHead":true}""";
        var revision = JsonSerializer.Deserialize<Revision>(old, SceneEventJson.Options)!;
        Assert.Null(revision.Origin);
        using var serialized = JsonDocument.Parse(JsonSerializer.Serialize(revision, SceneEventJson.Options));
        Assert.False(serialized.RootElement.TryGetProperty("Origin", out _));
        Assert.Equal("exact\r\nwords", revision.Text);
        Assert.Equal(6, serialized.RootElement.EnumerateObject().Count());
    }

    [Fact]
    public void ImportedClaimStateIsNotConfusedWithLaterLiveSupersession()
    {
        const string words = "  règle\r\n🙂\n";
        var revision = new Revision("r1", words, "user-stated", "superseded", DateTimeOffset.Parse("2026-11-16T12:00:00+02:00"),
            Origin: new("source:one", "baseline", "digest", "import:one", "approved"));
        var packet = new Packet("packet:one", [revision]);
        var restored = JsonSerializer.Deserialize<Packet>(JsonSerializer.Serialize(packet, SceneEventJson.Options), SceneEventJson.Options)!;
        Assert.Equal(words, restored.Includes[0].Text);
        Assert.Equal("superseded", restored.Includes[0].State);
        Assert.Equal("approved", restored.Includes[0].Origin!.OriginalState);
        Assert.Equal(TimeSpan.FromHours(2), restored.Includes[0].At.Offset);
        Assert.Equal(revision.Origin, restored.Includes[0].Origin);
    }

    [Theory]
    [InlineData("composerWords", "true")]
    [InlineData("Capabilities", "4095")]
    [InlineData("ApprovedBy", "\"you\"")]
    public void ImportedOriginDoesNotSilentlyAcceptAuthorityProperties(string property, string value)
    {
        var origin = JsonSerializer.SerializeToElement(new SharedMindOrigin("s", "b", "d", "i", "approved"), SceneEventJson.Options);
        var json = origin.GetRawText().TrimEnd('}') + ",\"" + property + "\":" + value + "}";
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SharedMindOrigin>(json, SceneEventJson.Options));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("\"approved\"")]
    [InlineData("\"unknown\"")]
    public void FileCandidateDispositionCannotBeDeserializedAsAnApprovalOrUnknownOrdinal(string json)
        => Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MindFileCandidateState>(json, SceneEventJson.Options));
}
