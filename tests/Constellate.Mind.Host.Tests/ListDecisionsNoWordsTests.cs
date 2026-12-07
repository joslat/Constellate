using System.Text.Json;
using Constellate.Contracts;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace Constellate.Mind.Host.Tests;

/// <summary>
/// LN1, finding 8 of the 7 December walkthrough: list_decisions names what a task's sessions are given and returns none of
/// its words, so a session receives words only through read_decision, which records the delivery.
/// </summary>
public sealed class ListDecisionsNoWordsTests
{
    private const string FirstLine = "The importer must save each row and its checkpoint together.";
    private const string Words = FirstLine + "\r\nKeep these words.";
    private const string Assumed = "Save the checkpoint before each row.";
    private const string Short = "Write one line.";
    private static readonly string[] Row = ["Key", "Kind", "Scope", "State", "Basis", "Revision"];

    [Fact]
    public async Task AListRowNamesTheItemWithoutItsWordsAndRecordsNoDelivery()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await fixture.StartSessionAsync(1);
        await fixture.StartSessionAsync(2);

        // A one-line assumption, and a rule approved in the person's two-line words.
        var candidate = await fixture.ToolAsync<Revision>(1, "propose_revision", new { key = "import.checkpoint", text = Assumed, evidence = Array.Empty<object>() });
        var approved = await fixture.Host.Composer.ApproveAsync(candidate.Id, "turn-human", Words, DateTimeOffset.UtcNow, ct);
        var assumption = await fixture.ToolAsync<Revision>(1, "propose_revision", new { key = "summary.format", text = Short, evidence = Array.Empty<object>() });
        Assert.True(assumption.IsHead);
        var deliveries = fixture.Store.Deliveries.Count;

        // Over HTTP: each row is exactly its key, kind, scope, state, basis and head revision id.
        using var client = fixture.Client("agent-2");
        using var response = await client.PostAsync("tools/list_decisions",
            new StringContent("{\"task\":\"task-import\"}", System.Text.Encoding.UTF8, "application/json"), ct);
        response.EnsureSuccessStatusCode();
        var text = await response.Content.ReadAsStringAsync(ct);
        Listed(text, (approved, "import.checkpoint"), (assumption, "summary.format"));

        // Over MCP, the result a model reads is the same rows, with no word of either item.
        using var http = fixture.Client("agent-2");
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(fixture.Host.Address, "mcp") }, http);
        await using var mcp = await McpClient.CreateAsync(transport, cancellationToken: ct);
        var result = await mcp.CallToolAsync("list_decisions", new Dictionary<string, object?> { ["task"] = "task-import" }, cancellationToken: ct);
        Assert.False(result.IsError);
        Listed(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text, (approved, "import.checkpoint"), (assumption, "summary.format"));
        var description = Assert.Single(await mcp.ListToolsAsync(cancellationToken: ct), tool => tool.Name == "list_decisions").Description;
        Assert.Contains("It returns no words: call read_decision for each item whose words you need.", description, StringComparison.Ordinal);

        // Listing received nothing: no packet, no delivery.
        Assert.Equal(deliveries, fixture.Store.Deliveries.Count);
        Assert.DoesNotContain(fixture.Store.Deliveries, delivery => delivery.Session == "chat-2");

        // The words come from the read, exactly, and that read is the one recorded delivery.
        var packet = await fixture.ToolAsync<Packet>(2, "read_decision", new { key = "import.checkpoint" });
        Assert.Equal((approved.Id, Words), (Assert.Single(packet.Includes).Id, packet.Includes[0].Text));
        var delivered = Assert.Single(fixture.Store.Deliveries, delivery => delivery.Session == "chat-2");
        Assert.Equal((packet.Id, "tool returned"), (delivered.Packet.Id, delivered.Basis));
    }

    private static void Listed(string json, params (Revision Head, string Key)[] expected)
    {
        foreach (var words in new[] { Words, FirstLine, "Keep these words.", Assumed, Short, "importer must save", "one line" })
            Assert.DoesNotContain(words, json, StringComparison.Ordinal);
        using var document = JsonDocument.Parse(json);
        var rows = document.RootElement.EnumerateArray().ToArray();
        Assert.Equal(expected.Length, rows.Length);
        foreach (var (row, (head, key)) in rows.Zip(expected))
        {
            Assert.Equal(Row, row.EnumerateObject().Select(property => property.Name));
            Assert.Equal((key, "rule", "workspace", head.State, head.Basis, head.Id),
                (Text(row, "Key"), Text(row, "Kind"), Text(row, "Scope"), Text(row, "State"), Text(row, "Basis"), Text(row, "Revision")));
        }

        static string? Text(JsonElement row, string name) => row.GetProperty(name).GetString();
    }
}
