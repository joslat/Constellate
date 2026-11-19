using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class CliBridgeContractTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SharedWireKeepsIdentityAndAcknowledgementDistinctWithoutClaimingExit(bool disposed)
    {
        var identity = new CliBridgeIdentity(CliBridgeProtocol.RunPrefix + "f9cbf2a4a92445fcb13f41a1ea6bce21", 123, "v2:windows:638991000000000000");
        var completion = new CliBridgeCompletion(identity, disposed);
        var serialized = JsonSerializer.Serialize(completion, SceneEventJson.Options);
        Assert.Equal(completion, JsonSerializer.Deserialize<CliBridgeCompletion>(serialized, SceneEventJson.Options));
        Assert.DoesNotContain(identity.Run, identity.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(identity.Run, completion.ToString(), StringComparison.Ordinal);
        using var document = JsonDocument.Parse(serialized);
        Assert.Equal(new[] { "Identity", "Disposed" }, document.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.Equal(new[] { "Run", "Pid", "CreationStamp" }, document.RootElement.GetProperty("Identity").EnumerateObject().Select(property => property.Name));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"Run\":\"owned\",\"Pid\":123}")]
    [InlineData("{\"Run\":\"owned\",\"CreationStamp\":\"v2:windows:123\"}")]
    [InlineData("{\"Pid\":123,\"CreationStamp\":\"v2:windows:123\"}")]
    [InlineData("{\"Run\":\"owned\",\"Pid\":\"123\",\"CreationStamp\":\"v2:windows:123\"}")]
    [InlineData("{\"Run\":\"owned\",\"Pid\":123,\"CreationStamp\":123}")]
    [InlineData("{\"Run\":\"owned\",\"Pid\":123,\"CreationTicks\":123}")]
    [InlineData("{\"Run\":\"owned\",\"Pid\":123,\"CreationStamp\":\"v2:windows:123\",\"Token\":\"unapproved\"}")]
    public void MissingMalformedAndCredentialBearingIdentityShapesAreRejected(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CliBridgeIdentity>(json, SceneEventJson.Options));

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"Disposed\":true}")]
    [InlineData("{\"Identity\":{\"Run\":\"owned\",\"Pid\":123,\"CreationStamp\":\"v2:windows:123\"}}")]
    [InlineData("{\"Identity\":{\"Run\":\"owned\",\"Pid\":123,\"CreationStamp\":\"v2:windows:123\"},\"Disposed\":\"true\"}")]
    public void MissingOrNonBooleanAcknowledgementCannotBecomePositiveProof(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CliBridgeCompletion>(json, SceneEventJson.Options));
}
