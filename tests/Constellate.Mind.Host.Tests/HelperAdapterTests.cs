using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class HelperAdapterTests
{
    [Fact]
    public async Task EmptyProfileAndRecallDoNotInventSessionsOrDeliveries()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.Client("agent-1");
        var profile = await HostFixture.PostAsync<JsonElement>(client, "projects/checkpoint-lab/profile", new { });
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("profile").ValueKind);
        var recall = await HostFixture.PostAsync<JsonElement>(client, "projects/checkpoint-lab/recall", new { session = "chat-1", query = "rules", anchors = Array.Empty<object>() });
        Assert.Equal("", recall.GetProperty("context").GetProperty("workingMemory").GetString());
        Assert.Empty(fixture.Store.Sessions);
        Assert.Empty(fixture.Store.Deliveries);
        Assert.Empty(fixture.Store.Events);
    }

    [Fact]
    public async Task ApprovedLiteralRulesUseHookDeliveryWithoutAFabricatedToolCall()
    {
        await using var fixture = await HostFixture.StartAsync();
        await fixture.StartSessionAsync(1);
        var candidate = await fixture.ToolAsync<Revision>(1, "propose_revision", new { key = "rule", text = "An assumption.", evidence = Array.Empty<object>() });
        const string words = "  Keep every character.\r\nAnd this line.  ";
        var approved = await fixture.Host.Composer.ApproveAsync(candidate.Id, "human-rule", words, DateTimeOffset.UtcNow);
        using var client = fixture.Client("agent-1");
        var profile = await HostFixture.PostAsync<JsonElement>(client, "projects/checkpoint-lab/profile", new { });
        Assert.Contains(words, profile.GetProperty("profile").GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.Empty(fixture.Store.Deliveries);
        var recall = await HostFixture.PostAsync<JsonElement>(client, "projects/checkpoint-lab/recall", new
        { session = "chat-1", query = "rules", anchors = new[] { new { kind = "path", value = "src/ImportBatch.cs" } } });
        Assert.Contains(words, recall.GetProperty("context").GetProperty("workingMemory").GetString(), StringComparison.Ordinal);
        var delivery = Assert.Single(fixture.Store.Deliveries);
        Assert.Equal("hook returned", delivery.Basis);
        Assert.Equal(approved.Id, Assert.Single(delivery.Packet.Includes).Id);
        var observed = Assert.Single(fixture.Store.Events, e => e.Event.Kind == SceneKind.ToolReturned);
        Assert.Equal("recall", observed.Event.Payload.GetProperty("tool").GetString());
        Assert.Equal(Observed.Observed, observed.Event.How);
        Assert.Equal(ProjectionDisposition.Applied, observed.Metadata.Projection);
    }

    [Fact]
    public async Task RememberIsDurableAcrossHostRestartAndConflictsOnChangedWords()
    {
        await using var fixture = await HostFixture.StartAsync();
        var input = new { session = "chat-1", turnId = "turn-1", userText = "Original human words", assistantText = "Agent reply", source = "copilot-hook" };
        using var client = fixture.Client("agent-1");
        using var response = await client.PostAsJsonAsync("projects/checkpoint-lab/remember", input);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var first = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("jobId").GetString();
        Assert.True(Guid.TryParseExact(first, "N", out _));
        var stored = Assert.Single(fixture.Store.Events);
        Assert.Equal(ProjectionDisposition.RawOnly, stored.Metadata.Projection);
        Assert.Equal(Observed.Reported, stored.Event.How);
        Assert.Empty(await fixture.Store.ListDecisionsAsync(null, default));
        await using var restarted = await MindHost.StartAsync(fixture.Store, new("checkpoint-lab",
            [new SourceRegistration("test-only-secret-for-agent-1", "agent-1", "chat-1", HarnessId.Copilot, canUseTools: true)]));
        using var secondClient = new HttpClient { BaseAddress = restarted.Address };
        secondClient.DefaultRequestHeaders.Authorization = client.DefaultRequestHeaders.Authorization;
        var retried = await HostFixture.PostAsync<JsonElement>(secondClient, "projects/checkpoint-lab/remember", input);
        Assert.Equal(first, retried.GetProperty("jobId").GetString());
        Assert.Equal(stored.Event.At, Assert.Single(fixture.Store.Events).Event.At);
        using var changed = await secondClient.PostAsJsonAsync("projects/checkpoint-lab/remember", input with { userText = "Changed" });
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
        Assert.Single(fixture.Store.Events);
    }

    [Fact]
    public async Task RegisteredOwnersOfOneSessionShareTheDurableHelperReceiptAcrossRestart()
    {
        await using var fixture = await HostFixture.StartAsync();
        var input = new { session = "chat-1", turnId = "shared-turn", userText = "Exact reported words" };
        using var firstClient = fixture.Client("agent-1");
        var first = await HostFixture.PostAsync<JsonElement>(firstClient, "projects/checkpoint-lab/remember", input);
        var original = Assert.Single(fixture.Store.Events);
        await using var restarted = await MindHost.StartAsync(fixture.Store, new("checkpoint-lab",
            [new SourceRegistration("second-owner-test-secret", "second-owner", "chat-1", HarnessId.Copilot, canUseTools: true)]));
        using var secondClient = new HttpClient { BaseAddress = restarted.Address };
        secondClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "second-owner-test-secret");
        var repeated = await HostFixture.PostAsync<JsonElement>(secondClient, "projects/checkpoint-lab/remember", input);
        Assert.Equal(first.GetProperty("jobId").GetString(), repeated.GetProperty("jobId").GetString());
        Assert.Equal(original.Event.At, Assert.Single(fixture.Store.Events).Event.At);
        Assert.Equal(original.Receipt, fixture.Store.Events[0].Receipt);
        using var changed = await secondClient.PostAsJsonAsync("projects/checkpoint-lab/remember", input with { userText = "Changed" });
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
        Assert.Single(fixture.Store.Events);
    }

    [Theory]
    [InlineData("agent-2", "projects/checkpoint-lab/remember")]
    [InlineData("recorder-1", "projects/checkpoint-lab/remember")]
    [InlineData("agent-1", "projects/another-project/remember")]
    public async Task HelperAuthorityIsEstablishedBeforeAnyLedgerLookup(string caller, string route)
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.Client(caller);
        using var response = await client.PostAsJsonAsync(route, new { session = "chat-1", turnId = "turn", userText = "words" });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
    }

    [Fact]
    public async Task ApplicationOwnerSpellingCannotGrantExternalHostNamespaceAuthority()
    {
        await using var fixture = await HostFixture.StartAsync();
        await using var external = await MindHost.StartAsync(fixture.Store, new("checkpoint-lab",
            [new SourceRegistration("external-owner-test-secret", "constellate-helper", "chat-1", HarnessId.Copilot, canUseTools: true)]));
        using var client = new HttpClient { BaseAddress = external.Address };
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "external-owner-test-secret");
        using var response = await client.PostAsJsonAsync("events", HostFixture.Event("host:remember:forged", "chat-1", SceneKind.TurnEnded,
            new { userText = "forged" }), SceneEventJson.Options);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
    }

    [Fact]
    public async Task ConflictingHarnessBindingsForOneSessionFailBeforeStartup()
    {
        await using var fixture = await HostFixture.StartAsync();
        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await using var invalid = await MindHost.StartAsync(fixture.Store, new("checkpoint-lab",
            [
                new SourceRegistration("first-harness-test-secret", "first", "chat-1", HarnessId.Copilot, canUseTools: true),
                new SourceRegistration("second-harness-test-secret", "second", "chat-1", HarnessId.ClaudeCode, canUseTools: true)
            ]));
        });
        Assert.Equal(0, fixture.Store.Calls);
    }

    [Theory]
    [InlineData("projects/another/recall", "{\"session\":\"chat-1\",\"query\":\"rules\"}", 403)]
    [InlineData("projects/checkpoint-lab/recall", "{\"session\":\"chat-2\",\"query\":\"rules\"}", 403)]
    [InlineData("projects/checkpoint-lab/profile", "{\"session\":\"chat-1\"}", 400)]
    [InlineData("projects/checkpoint-lab/recall", "{\"session\":\"chat-1\",\"query\":\"rules\",\"anchors\":[{\"kind\":\"cypher\",\"value\":\"MATCH\"}]}", 400)]
    [InlineData("projects/checkpoint-lab/remember", "{\"session\":\"chat-1\",\"turnId\":\"t\",\"userText\":\"words\",\"commit\":\"main\"}", 400)]
    [InlineData("projects/checkpoint-lab/remember", "{\"session\":\"chat-1\",\"turnId\":\"t\",\"userText\":\"words\",\"source\":\"notes https://example.com\"}", 400)]
    public async Task HelperArgumentsRemainBoundedAndCannotChangeScope(string path, string input, int status)
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.Client("agent-1");
        using var response = await client.PostAsync(path, new StringContent(input, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
    }
}
