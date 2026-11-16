using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed class LocalAgentHostRegistryTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "constellate-discovery-" + Guid.NewGuid().ToString("N"));
    private string Registry => Path.Combine(root, "agent-host", "local-endpoint");
    private string Entries => Path.Combine(Registry, "entries");
    public LocalAgentHostRegistryTests() => Directory.CreateDirectory(Entries);
    public void Dispose() => Directory.Delete(root, recursive: true);

    [Fact]
    public async Task MissingRegistryIsEmptyAndIsNeverCreatedByTheReader()
    {
        var absent = Path.Combine(root, "absent");
        Assert.Empty(await LocalAgentHostRegistry.ReadAsync(absent));
        Assert.False(Directory.Exists(absent));
    }

    [Fact]
    public async Task CanonicalEntryOverridesLegacyWhileMalformedStaleAndMisnamedEntriesAreIgnored()
    {
        await File.WriteAllTextAsync(Path.Combine(Registry, "metadata.json"), "[" + Metadata("legacy") + "]");
        var name = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("editor\0" + 42 + "\0test-instance"))) + ".json";
        await File.WriteAllTextAsync(Path.Combine(Entries, name), Metadata("current"));
        await File.WriteAllTextAsync(Path.Combine(Entries, "misnamed.json"), Metadata("wrong-name"));
        await File.WriteAllTextAsync(Path.Combine(Entries, "bad.json"), "not json");
        var before = Directory.GetFiles(Registry, "*", SearchOption.AllDirectories).Length;
        var entries = await LocalAgentHostRegistry.ReadAsync(root, pid => pid == 42);
        var entry = Assert.Single(entries);
        Assert.EndsWith("current", entry.Path, StringComparison.Ordinal);
        Assert.Equal(before, Directory.GetFiles(Registry, "*", SearchOption.AllDirectories).Length);
        Assert.Empty(await LocalAgentHostRegistry.ReadAsync(root, _ => false));
    }

    [Theory]
    [InlineData("\"schemaVersion\":2", "\"schemaVersion\":1")]
    [InlineData("\"schemaVersion\":2", "\"schemaVersion\":\"2\"")]
    [InlineData("\"pid\":42", "\"pid\":\"42\"")]
    [InlineData("\"pid\":42", "\"pid\":0")]
    public async Task InvalidEntriesCannotHideAValidLegacySibling(string before, string after)
    {
        await File.WriteAllTextAsync(Path.Combine(Registry, "metadata.json"), "[" + Metadata("bad").Replace(before, after, StringComparison.Ordinal) + "," + Metadata("valid") + "]");
        Assert.EndsWith("valid", Assert.Single(await LocalAgentHostRegistry.ReadAsync(root, _ => true)).Path, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConnectionTokensDoNotAppearInPublicSerializationOrDiagnostics()
    {
        await File.WriteAllTextAsync(Path.Combine(Registry, "metadata.json"), "[" + Metadata("local") + "]");
        var endpoint = Assert.Single(await LocalAgentHostRegistry.ReadAsync(root, _ => true));
        Assert.DoesNotContain("private-registry-token", endpoint.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("private-registry-token", JsonSerializer.Serialize(endpoint), StringComparison.Ordinal);
    }

    private static string Metadata(string path) => JsonSerializer.Serialize(new
    {
        schemaVersion = 2, type = "editor", pid = 42, instanceId = "test-instance", protocolVersion = "1.1.0",
        connectionToken = "private-registry-token", endpoint = new { type = "socket", path = @"\\.\pipe\" + path }
    });
}
