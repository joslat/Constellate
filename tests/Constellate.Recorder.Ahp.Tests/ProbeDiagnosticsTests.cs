using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed class ProbeDiagnosticsTests
{
    [Theory]
    [InlineData("\"secret-turn-text\"")]
    [InlineData("{\"token\":\"secret-turn-text\"}")]
    public void StatusDiagnosticsNeverPrintArbitraryServerMetadata(string status)
    {
        using var session = JsonDocument.Parse("{\"provider\":\"copilot\",\"status\":" + status + "}");
        using var initialized = JsonDocument.Parse("""{"protocolVersion":"1.1.0"}""");
        var endpoint = Endpoint("1.1.0");
        var output = Program.FormatCatalogueDiagnostics(endpoint, initialized.RootElement, [session.RootElement], false);
        Assert.DoesNotContain("secret-turn-text", output, StringComparison.Ordinal);
        using var rendered = JsonDocument.Parse(output);
        Assert.Equal("not reported", rendered.RootElement.GetProperty("CopilotStatuses")[0].GetString());
    }

    [Fact]
    public void ProtocolDiagnosticsNeverPrintSecretBearingRegistryMetadata()
    {
        using var initialized = JsonDocument.Parse("""{"protocolVersion":"1.1.0"}""");
        var endpoint = Endpoint("secret-registry-token");
        var output = Program.FormatCatalogueDiagnostics(endpoint, initialized.RootElement, [], false);
        Assert.DoesNotContain("secret-registry-token", output, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-registry-token", endpoint.ToString(), StringComparison.Ordinal);
        using var rendered = JsonDocument.Parse(output);
        Assert.Equal("not reported", rendered.RootElement.GetProperty("AdvertisedProtocol").GetString());
    }

    [Theory]
    [InlineData("97", "97")]
    [InlineData("null", "not reported")]
    [InlineData("true", "not reported")]
    [InlineData("1.5", "not reported")]
    [InlineData("2147483648", "not reported")]
    public void OnlyInt32StatusValuesReachCatalogueDiagnostics(string status, string expected)
    {
        using var session = JsonDocument.Parse("{\"provider\":\"copilot\",\"status\":" + status + "}");
        using var initialized = JsonDocument.Parse("""{"protocolVersion":"1.1.0"}""");
        using var rendered = JsonDocument.Parse(Program.FormatCatalogueDiagnostics(Endpoint("1.1.0"), initialized.RootElement, [session.RootElement], false));
        Assert.Equal(expected, rendered.RootElement.GetProperty("CopilotStatuses")[0].GetString());
    }

    [Theory]
    [InlineData("1.1.0", "1.1.0")]
    [InlineData("1.1.0\nsecret", "not reported")]
    [InlineData("1.1.0-private-token", "not reported")]
    [InlineData("1.1", "not reported")]
    public void ProtocolDiagnosticsAllowOnlyCanonicalThreePartNumericVersions(string advertised, string expected) =>
        Assert.Equal(expected, Endpoint(advertised).ProtocolVersion);

    private static AgentHostEndpoint Endpoint(string protocol) =>
        new("editor", 42, "test-instance", protocol, @"\\.\pipe\test", "private-connection-token");
}
