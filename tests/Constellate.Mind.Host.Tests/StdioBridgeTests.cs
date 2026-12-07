using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Constellate.Shared;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class StdioBridgeTests
{
    [Fact]
    public async Task UnknownUpstreamCatalogueCannotBeAdvertisedOrCalledThroughTheBridge()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartProtocolAsync(ct, ["read_decision", "approve_revision"]);
        await Assert.ThrowsAnyAsync<Exception>(async () => { await using var client = await fixture.ConnectAsync(ct); });
        Assert.Empty(fixture.ProtocolRequests);
        Assert.Contains("bridge_start_failed", fixture.StandardError);
    }

    [Fact]
    public async Task OwnedTaskBridgeAdvertisesOnlyItsReadTools()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        string[] expected = ["list_decisions", "read_decision"];
        await using var fixture = await BridgeFixture.StartProtocolAsync(ct, expected, owned: true);
        await using var bridge = await fixture.ConnectAsync(ct);
        Assert.Equal(expected, (await bridge.ListToolsAsync(cancellationToken: ct)).Select(tool => tool.Name).Order(StringComparer.Ordinal));

        Error(await bridge.CallToolAsync("propose_revision", cancellationToken: ct), "not_found");
        Error(await bridge.CallToolAsync("approve_revision", cancellationToken: ct), "not_found");
        Assert.Empty(fixture.ProtocolRequests);
    }

    [Fact]
    public async Task GeneratedPortableArgumentsUseOnlyTheTrustedPrivateEnvironmentHandoff()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        await (await WorkspaceInitialization.PlanAsync(repo.Workspace, ct)).ApplyAsync(ct);
        using var generated = JsonDocument.Parse(await File.ReadAllBytesAsync(repo.PathFor(".mcp.json"), ct));
        var entry = generated.RootElement.GetProperty("mcpServers").GetProperty("constellate");
        Assert.Equal("dotnet", entry.GetProperty("command").GetString());
        var args = entry.GetProperty("args").EnumerateArray().Select(value => value.GetString()!).ToArray();
        Assert.Equal("${CONSTELLATE_MIND_HOST_DLL}", args[0]);
        // Native interpolation is the launcher's responsibility; this test exercises the resulting real argv.
        args[0] = typeof(MindHost).Assembly.Location;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        await using var bridge = await fixture.ConnectAsync(ct, arguments: args);
        Assert.Equal(entry.GetProperty("tools").EnumerateArray().Select(value => value.GetString()).Order(StringComparer.Ordinal),
            (await bridge.ListToolsAsync(cancellationToken: ct)).Select(tool => tool.Name).Order(StringComparer.Ordinal));
        Assert.False((await bridge.CallToolAsync("read_decision", new Dictionary<string, object?>
            { ["key"] = "import.checkpoint" }, cancellationToken: ct)).IsError);
        Error(await bridge.CallToolAsync("read_decision", new Dictionary<string, object?>
            { ["key"] = "import.checkpoint", ["session"] = "some-other-session" }, cancellationToken: ct), "invalid_input");
        Error(await bridge.CallToolAsync(new CallToolRequestParams
        {
            Name = "read_decision", Arguments = new Dictionary<string, JsonElement> { ["key"] = JsonSerializer.SerializeToElement("import.checkpoint") },
            Meta = new JsonObject { ["vscode.conversationId"] = "some-other-native-chat" }
        }, ct), "forbidden");
        Assert.Equal("bound-session", Assert.Single(fixture.Store.Sessions).Session);
        Assert.Empty(fixture.StandardError);
    }

    [Fact]
    public async Task ActualStdioChildForwardsOnlyFourToolsWithExactHostResultsAndErrors()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        // Full envelope equality requires the same negotiated protocol on these independent connections.
        await using var bridge = await fixture.ConnectAsync(ct, "2026-07-28");
        using var http = fixture.Http();
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(fixture.Address, "mcp") }, http);
        await using var direct = await McpClient.CreateAsync(transport, new McpClientOptions
            { ProtocolVersion = "2026-07-28", DiscoverProbeTimeout = Timeout.InfiniteTimeSpan }, cancellationToken: ct);
        Assert.Equal(new[] { "list_decisions", "propose_revision", "read_decision", "read_evidence" },
            (await bridge.ListToolsAsync(cancellationToken: ct)).Select(tool => tool.Name).Order(StringComparer.Ordinal));
        var cases = new Dictionary<string, Dictionary<string, object?>>
        {
            ["read_decision"] = new() { ["key"] = "import.checkpoint" },
            ["list_decisions"] = new() { ["task"] = "task" },
            ["read_evidence"] = new() { ["check"] = "measured-check" },
            ["propose_revision"] = new() { ["key"] = "new.rule", ["text"] = "  Exact café 🌟.\r\nSecond line.  ", ["evidence"] = Array.Empty<object>() }
        };
        foreach (var (tool, arguments) in cases)
        {
            var expected = await direct.CallToolAsync(tool, arguments, cancellationToken: ct);
            var actual = await bridge.CallToolAsync(tool, arguments, cancellationToken: ct);
            Assert.False(actual.IsError);
            Assert.Equal(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(actual));
        }
        var before = fixture.Store.Calls.Count;
        var missing = await bridge.CallToolAsync("approve_revision", new Dictionary<string, object?> { ["revision"] = "anything" }, cancellationToken: ct);
        Error(missing, "not_found");
        Error(await bridge.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = " " }, cancellationToken: ct), "invalid_input");
        Assert.Equal(before, fixture.Store.Calls.Count);
        var directError = await direct.CallToolAsync("read_evidence", new Dictionary<string, object?> { ["check"] = "missing" }, cancellationToken: ct);
        var bridgeError = await bridge.CallToolAsync("read_evidence", new Dictionary<string, object?> { ["check"] = "missing" }, cancellationToken: ct);
        Assert.Equal(JsonSerializer.Serialize(directError), JsonSerializer.Serialize(bridgeError));
        Assert.All(fixture.Store.Sessions, session => Assert.Equal(new SessionRef("checkpoint-lab", "bound-session"), session));
        Assert.Empty(fixture.StandardError);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ModernStdioEnvelopePreservesLegacyUpstreamBusinessResultAndAllApplicationMetadata(bool error)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartProtocolAsync(ct);
        await using var bridge = await fixture.ConnectAsync(ct, "2026-07-28");
        using var http = fixture.Http();
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions
            { Endpoint = new Uri(fixture.Address, "mcp") }, http);
        await using var direct = await McpClient.CreateAsync(transport,
            new McpClientOptions { ProtocolVersion = "2025-11-25" }, cancellationToken: ct);
        var request = new CallToolRequestParams
        {
            Name = "read_evidence", Arguments = new Dictionary<string, JsonElement> { ["check"] = JsonSerializer.SerializeToElement(error ? "missing" : "present") },
            Meta = new JsonObject { ["vscode.conversationId"] = "observed-native-chat", ["constellate.test/request"] = new JsonObject { ["literal"] = "  café 🌟.\r\n  " },
                ["io.modelcontextprotocol/controlled-extension"] = "retain-request" }
        };
        var expected = await direct.CallToolAsync(request, ct);
        var actual = await bridge.CallToolAsync(request, ct);

        Assert.Equal("2025-11-25", direct.NegotiatedProtocolVersion);
        Assert.Equal("2026-07-28", bridge.NegotiatedProtocolVersion);
        Assert.Equal(error, actual.IsError);
        Assert.Equal(JsonSerializer.Serialize(expected.Content), JsonSerializer.Serialize(actual.Content));
        Assert.Equal(JsonSerializer.Serialize(expected.StructuredContent), JsonSerializer.Serialize(actual.StructuredContent));
        Assert.Null(expected.ResultType);
        Assert.Equal("complete", actual.ResultType);
        Assert.NotNull(expected.Meta);
        Assert.False(expected.Meta.ContainsKey(MetaKeys.ServerInfo));
        Assert.NotNull(actual.Meta);
        Assert.Equal(JsonSerializer.Serialize(direct.ServerInfo), JsonSerializer.Serialize(actual.Meta[MetaKeys.ServerInfo]!.Deserialize<Implementation>()));
        var forwarded = (JsonObject)actual.Meta.DeepClone();
        Assert.True(forwarded.Remove(MetaKeys.ServerInfo)); // The modern SDK adds this one protocol field.
        Assert.Equal(expected.Meta.ToJsonString(), forwarded.ToJsonString());
        Assert.Equal(2, fixture.ProtocolRequests.Count);
        Assert.All(fixture.ProtocolRequests, received =>
        {
            Assert.Equal(request.Meta.ToJsonString(), received.Meta!.ToJsonString());
            Assert.Equal(JsonSerializer.Serialize(request.Arguments), JsonSerializer.Serialize(received.Arguments));
        });
        Assert.Empty(fixture.StandardError);
    }

    [Fact]
    public async Task MetadataOnlyRejectsInconsistencyAndCannotSelectOrMintASession()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        await using var bridge = await fixture.ConnectAsync(ct);
        var arguments = new Dictionary<string, JsonElement> { ["key"] = JsonSerializer.SerializeToElement("import.checkpoint") };
        foreach (var conversation in new JsonNode?[] { JsonValue.Create("another-chat"), JsonValue.Create(42), null })
        {
            Error(await bridge.CallToolAsync(new CallToolRequestParams
            {
                Name = "read_decision", Arguments = arguments,
                Meta = new JsonObject { ["vscode.conversationId"] = conversation }
            }, ct), "forbidden");
        }
        Assert.Empty(fixture.Store.Calls);
        Error(await bridge.CallToolAsync("read_decision", new Dictionary<string, object?>
            { ["key"] = "import.checkpoint", ["session"] = "another-chat" }, cancellationToken: ct), "invalid_input");
        Assert.Empty(fixture.Store.Calls);
        var matched = await bridge.CallToolAsync(new CallToolRequestParams
        {
            Name = "read_decision", Arguments = arguments,
            Meta = new JsonObject { ["vscode.conversationId"] = "observed-native-chat", ["session"] = "another-chat", ["workspace"] = "elsewhere" }
        }, ct);
        Assert.False(matched.IsError);
        Assert.Equal("bound-session", Assert.Single(fixture.Store.Sessions).Session);
        Assert.False((await bridge.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = "import.checkpoint" }, cancellationToken: ct)).IsError);
        Assert.All(fixture.Store.Sessions, session => Assert.Equal("bound-session", session.Session));
    }

    [Fact]
    public async Task McpCancellationReachesTheHttpStoreWithoutKillingTheBridge()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        await using var bridge = await fixture.ConnectAsync(ct);
        using var cancelCall = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var blocked = bridge.CallToolAsync("read_evidence", new Dictionary<string, object?> { ["check"] = "wait" }, cancellationToken: cancelCall.Token).AsTask();
        await fixture.Store.Started.Task.WaitAsync(ct);
        cancelCall.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await blocked);
        await fixture.Store.Cancelled.Task.WaitAsync(ct);
        Assert.False((await bridge.CallToolAsync("list_decisions", new Dictionary<string, object?> { ["task"] = "task" }, cancellationToken: ct)).IsError);
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("missing-session")]
    [InlineData("missing-grant")]
    [InlineData("missing-secret")]
    [InlineData("unregistered-secret")]
    [InlineData("remote")]
    [InlineData("dns")]
    [InlineData("userinfo")]
    [InlineData("unknown-token-field")]
    public async Task InvalidOrUnboundDescriptorsFailClosedWithoutPrintingSecrets(string change)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        var descriptor = fixture.Descriptor();
        switch (change)
        {
            case "missing-session": descriptor.Remove("session"); break;
            case "missing-grant": descriptor.Remove("grantId"); break;
            case "missing-secret": descriptor["tokenVariable"] = "CONSTELLATE_NONEXISTENT_BRIDGE_SECRET_87654321"; break;
            case "remote": descriptor["endpoint"] = "http://192.0.2.1/mcp"; break;
            case "dns": descriptor["endpoint"] = "http://localhost/mcp"; break;
            case "userinfo": descriptor["endpoint"] = "http://" + fixture.Token + "@127.0.0.1/mcp"; break;
            case "unknown-token-field": descriptor["token"] = fixture.Token; break;
        }
        await fixture.WriteAsync(change == "malformed" ? "{\"token\":\"" + fixture.Token + "\"" : descriptor.ToJsonString(), ct);
        var child = fixture.StartChild(change == "unregistered-secret" ? new string('z', 32) : null);
        Assert.DoesNotContain(child.StartInfo.ArgumentList, argument => argument.Contains(fixture.Token, StringComparison.Ordinal));
        var stdout = child.StandardOutput.ReadToEndAsync(ct);
        var stderr = child.StandardError.ReadToEndAsync(ct);
        child.StandardInput.Close();
        await child.WaitForExitAsync(ct);
        Assert.Equal(1, child.ExitCode);
        Assert.Equal("", await stdout);
        Assert.Equal("bridge_start_failed", (await stderr).Trim());
        Assert.Empty(fixture.Store.Calls);
    }

    [Fact]
    public async Task MissingNativeBindingCannotBeGrantedByMetadata()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        var descriptor = fixture.Descriptor();
        descriptor.Remove("conversationId");
        await fixture.WriteAsync(descriptor.ToJsonString(), ct);
        await using var bridge = await fixture.ConnectAsync(ct);
        Error(await bridge.CallToolAsync(new CallToolRequestParams
        {
            Name = "read_decision", Arguments = new Dictionary<string, JsonElement> { ["key"] = JsonSerializer.SerializeToElement("rule") },
            Meta = new JsonObject { ["vscode.conversationId"] = "observed-native-chat" }
        }, ct), "forbidden");
        Assert.Empty(fixture.Store.Calls);
    }

    [Fact]
    public async Task ClosingStdinAfterInitializationExitsCleanlyAndPrintsNoDiagnostics()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        var child = fixture.StartChild();
        var stderr = child.StandardError.ReadToEndAsync(ct);
        await child.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-11-25","capabilities":{},"clientInfo":{"name":"controlled-test","version":"1"}}}""".AsMemory(), ct);
        await child.StandardInput.FlushAsync(ct);
        using var initialized = JsonDocument.Parse((await child.StandardOutput.ReadLineAsync(ct))!);
        Assert.True(initialized.RootElement.TryGetProperty("result", out _));
        child.StandardInput.Close();
        var remaining = child.StandardOutput.ReadToEndAsync(ct);
        await child.WaitForExitAsync(ct);
        Assert.Equal(0, child.ExitCode);
        Assert.Equal("", await stderr);
        Assert.Equal("", await remaining);
        Assert.Empty(fixture.Store.Calls);
    }

    private static void Error(CallToolResult result, string code)
    {
        Assert.True(result.IsError);
        Assert.Equal("{\"error\":\"" + code + "\"}", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LegacyRawHttpAndOwnedStdioOmitStructuredArraysAndPreserveObjectResults(bool empty)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct, owned: true);
        fixture.Store.EmptyList = empty;
        using var http = fixture.Http();
        http.DefaultRequestHeaders.Accept.ParseAdd("application/json, text/event-stream");
        http.DefaultRequestHeaders.Add("MCP-Protocol-Version", "2025-11-25");
        var child = fixture.StartChild();
        var originalExit = child.WaitForExitAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        Task<string>? tail = null;
        string Request(int id, string method, object parameters) => JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters });
        async Task<JsonDocument> HttpAsync(string message)
        {
            using var body = new StringContent(message, Encoding.UTF8, "application/json");
            using var response = await http.PostAsync(new Uri(fixture.Address, "mcp"), body, ct);
            response.EnsureSuccessStatusCode();
            var text = await response.Content.ReadAsStringAsync(ct);
            if (response.Content.Headers.ContentType?.MediaType == "text/event-stream")
                text = Assert.Single(text.Split('\n'), line => line.StartsWith("data:", StringComparison.Ordinal))[5..].Trim();
            return JsonDocument.Parse(text);
        }
        async Task<JsonDocument> StdioAsync(string message)
        {
            await child.StandardInput.WriteLineAsync(message.AsMemory(), ct);
            await child.StandardInput.FlushAsync(ct);
            return JsonDocument.Parse((await child.StandardOutput.ReadLineAsync(ct))!);
        }
        static JsonElement Result(JsonDocument document, int id)
        {
            Assert.Equal(id, document.RootElement.GetProperty("id").GetInt32());
            Assert.False(document.RootElement.TryGetProperty("error", out _));
            return document.RootElement.GetProperty("result");
        }
        static void ToolResult(JsonElement result, string text, bool structured, bool error)
        {
            Assert.Equal(error, result.GetProperty("isError").GetBoolean());
            var content = Assert.Single(result.GetProperty("content").EnumerateArray());
            Assert.Equal("text", content.GetProperty("type").GetString());
            Assert.Equal(text, content.GetProperty("text").GetString());
            if (structured)
            {
                Assert.Equal(JsonValueKind.Object, result.GetProperty("structuredContent").ValueKind);
                using var expected = JsonDocument.Parse(text);
                Assert.True(JsonElement.DeepEquals(expected.RootElement, result.GetProperty("structuredContent")));
            }
            else Assert.False(result.TryGetProperty("structuredContent", out _));
        }
        try
        {
            var initialize = Request(1, "initialize", new { protocolVersion = "2025-11-25", capabilities = new { }, clientInfo = new { name = "controlled-object-only-peer", version = "1" } });
            using var httpInitialized = await HttpAsync(initialize);
            using var stdioInitialized = await StdioAsync(initialize);
            Assert.Equal("2025-11-25", Result(httpInitialized, 1).GetProperty("protocolVersion").GetString());
            Assert.Equal("2025-11-25", Result(stdioInitialized, 1).GetProperty("protocolVersion").GetString());
            const string notification = """{"jsonrpc":"2.0","method":"notifications/initialized"}""";
            using (var body = new StringContent(notification, Encoding.UTF8, "application/json"))
            using (var response = await http.PostAsync(new Uri(fixture.Address, "mcp"), body, ct)) response.EnsureSuccessStatusCode();
            await child.StandardInput.WriteLineAsync(notification.AsMemory(), ct);
            await child.StandardInput.FlushAsync(ct);
            var identity = JsonSerializer.Deserialize<CliBridgeIdentity>(await File.ReadAllBytesAsync(
                Path.Combine(fixture.Directory, CliBridgeProtocol.StartFile), ct), SceneEventJson.Options)!;
            Assert.Equal(Path.GetFileName(fixture.Directory), identity.Run);
            Assert.Equal(child.Id, identity.Pid); Assert.Equal(CliProcessCreation.Read(child), identity.CreationStamp);
            using var httpCatalogue = await HttpAsync(Request(2, "tools/list", new { }));
            using var stdioCatalogue = await StdioAsync(Request(2, "tools/list", new { }));
            var httpTools = Result(httpCatalogue, 2).GetProperty("tools");
            var stdioTools = Result(stdioCatalogue, 2).GetProperty("tools");
            Assert.True(JsonElement.DeepEquals(httpTools, stdioTools));
            Assert.Equal(new[] { "list_decisions", "propose_revision", "read_decision", "read_evidence" },
                httpTools.EnumerateArray().Select(tool => tool.GetProperty("name").GetString()).Order(StringComparer.Ordinal));
            Assert.All(httpTools.EnumerateArray(), tool => Assert.False(tool.TryGetProperty("outputSchema", out _)));
            Assert.All(stdioTools.EnumerateArray(), tool => Assert.False(tool.TryGetProperty("outputSchema", out _)));
            var list = empty ? Array.Empty<PublicDecision>() : new[] { new PublicDecision("import.checkpoint", "rule", "workspace", "approved", "user-stated", "fixed-head") };
            var calls = new (int Id, string Name, object Arguments, string Text, bool Structured, bool Error)[]
            {
                (3, "list_decisions", new { task = "task" }, JsonSerializer.Serialize(list, SceneEventJson.Options), false, false),
                (4, "read_decision", new { key = "import.checkpoint" }, JsonSerializer.Serialize(new Packet("fixed-packet", [BridgeStore.Head]), SceneEventJson.Options), true, false),
                (5, "read_evidence", new { check = "missing" }, "{\"error\":\"not_found\"}", true, true)
            };
            foreach (var call in calls)
            {
                var message = Request(call.Id, "tools/call", new { name = call.Name, arguments = call.Arguments });
                using var direct = await HttpAsync(message);
                using var bridged = await StdioAsync(message);
                ToolResult(Result(direct, call.Id), call.Text, call.Structured, call.Error);
                ToolResult(Result(bridged, call.Id), call.Text, call.Structured, call.Error);
            }
            child.StandardInput.Close(); tail = child.StandardOutput.ReadToEndAsync();
            await Task.WhenAll(originalExit, stderr, tail).WaitAsync(ct);
            Assert.Equal(0, child.ExitCode); Assert.Equal("", await stderr); Assert.Equal("", await tail);
            var complete = JsonSerializer.Deserialize<CliBridgeCompletion>(await File.ReadAllBytesAsync(
                Path.Combine(fixture.Directory, CliBridgeProtocol.CompletionFile), ct), SceneEventJson.Options)!;
            Assert.Equal(identity, complete.Identity); Assert.True(complete.Disposed);
            Assert.Empty(System.IO.Directory.GetFiles(fixture.Directory, "*.pending"));
            Assert.All(fixture.Store.Sessions, session => Assert.Equal(new SessionRef("checkpoint-lab", "bound-session"), session));
        }
        finally
        {
            if (!child.HasExited) child.Kill(entireProcessTree: true);
            tail ??= child.StandardOutput.ReadToEndAsync();
            await Task.WhenAll(originalExit, stderr, tail);
        }
    }

    [Fact]
    public async Task OwnedProductionChildKeepsFourToolsAndPublishesItsExactOriginalLifetime()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct, owned: true);
        var child = fixture.StartChild();
        var originalExit = child.WaitForExitAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        Task<string>? tail = null;
        try
        {
            await child.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-11-25","capabilities":{},"clientInfo":{"name":"owned-lifetime-test","version":"1"}}}""".AsMemory(), ct);
            await child.StandardInput.FlushAsync(ct);
            using var initialized = JsonDocument.Parse((await child.StandardOutput.ReadLineAsync(ct))!);
            Assert.True(initialized.RootElement.TryGetProperty("result", out _));
            var identity = JsonSerializer.Deserialize<CliBridgeIdentity>(await File.ReadAllBytesAsync(
                Path.Combine(fixture.Directory, CliBridgeProtocol.StartFile), ct), SceneEventJson.Options)!;
            Assert.Equal(Path.GetFileName(fixture.Directory), identity.Run);
            Assert.Equal(child.Id, identity.Pid);
            Assert.Equal(CliProcessCreation.Read(child), identity.CreationStamp);
            Assert.False(child.HasExited);
            await child.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""".AsMemory(), ct);
            await child.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}}""".AsMemory(), ct);
            await child.StandardInput.FlushAsync(ct);
            using var catalogue = JsonDocument.Parse((await child.StandardOutput.ReadLineAsync(ct))!);
            Assert.Equal(new[] { "list_decisions", "propose_revision", "read_decision", "read_evidence" }, catalogue.RootElement
                .GetProperty("result").GetProperty("tools").EnumerateArray().Select(tool => tool.GetProperty("name").GetString()).Order(StringComparer.Ordinal));
            await child.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"read_decision","arguments":{"key":"import.checkpoint"}}}""".AsMemory(), ct);
            await child.StandardInput.FlushAsync(ct);
            using var returned = JsonDocument.Parse((await child.StandardOutput.ReadLineAsync(ct))!);
            Assert.True(returned.RootElement.TryGetProperty("result", out _));
            Assert.Equal(new SessionRef("checkpoint-lab", "bound-session"), Assert.Single(fixture.Store.Sessions));
            child.StandardInput.Close();
            tail = child.StandardOutput.ReadToEndAsync();
            await Task.WhenAll(originalExit, stderr, tail).WaitAsync(ct);
            Assert.Equal(0, child.ExitCode);
            Assert.Equal("", await stderr); Assert.Equal("", await tail);
            var complete = JsonSerializer.Deserialize<CliBridgeCompletion>(await File.ReadAllBytesAsync(
                Path.Combine(fixture.Directory, CliBridgeProtocol.CompletionFile), ct), SceneEventJson.Options)!;
            Assert.Equal(identity, complete.Identity);
            Assert.True(complete.Disposed);
            Assert.False(File.Exists(Path.Combine(fixture.Directory, BridgeFailureState.FileName)));
            Assert.Empty(System.IO.Directory.GetFiles(fixture.Directory, "*.pending"));
        }
        finally
        {
            if (!child.HasExited) child.Kill(entireProcessTree: true);
            await originalExit; await stderr;
            if (tail is not null) await tail;
        }
    }

    [Theory]
    [InlineData("connection-load")]
    [InlineData("upstream-initialize")]
    [InlineData("catalogue")]
    public async Task OwnedProductionFailuresPublishOnlyClosedPrivateFactsAndDrainTheOriginalChild(string phase)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = phase == "catalogue"
            ? await BridgeFixture.StartProtocolAsync(ct, ["read_decision", "approve_revision"], owned: true)
            : await BridgeFixture.StartAsync(ct, owned: true);
        if (phase == "connection-load") await fixture.WriteAsync("{\"synthetic-private-descriptor\":true}", ct);
        var descriptor = await File.ReadAllBytesAsync(Path.Combine(fixture.Directory, "connection.json"), ct);
        var child = fixture.StartChild(phase == "upstream-initialize" ? "synthetic-unauthorized-test-secret" : null);
        var originalExit = child.WaitForExitAsync();
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        try
        {
            child.StandardInput.Close();
            await Task.WhenAll(originalExit, stdout, stderr).WaitAsync(ct);
            Assert.Equal(1, child.ExitCode);
            Assert.Equal("", await stdout);
            Assert.Equal("bridge_start_failed" + Environment.NewLine, await stderr);
            using var diagnostic = JsonDocument.Parse(await File.ReadAllBytesAsync(
                Path.Combine(fixture.Directory, BridgeFailureState.FileName), ct));
            Assert.Equal(new[] { "Phase", "Category" }, diagnostic.RootElement.EnumerateObject().Select(item => item.Name));
            Assert.Equal(phase, diagnostic.RootElement.GetProperty("Phase").GetString());
            Assert.Contains(diagnostic.RootElement.GetProperty("Category").GetString(),
                new[] { "cancelled", "timeout", "transport", "invalid-data", "io", "other" });
            Assert.Equal(descriptor, await File.ReadAllBytesAsync(Path.Combine(fixture.Directory, "connection.json"), ct));
            var complete = JsonSerializer.Deserialize<CliBridgeCompletion>(await File.ReadAllBytesAsync(
                Path.Combine(fixture.Directory, CliBridgeProtocol.CompletionFile), ct), SceneEventJson.Options)!;
            Assert.Equal(child.Id, complete.Identity.Pid);
            Assert.False(complete.Disposed);
            Assert.Empty(System.IO.Directory.GetFiles(fixture.Directory, "*.pending"));
            Assert.Empty(fixture.Store.Calls);
        }
        finally
        {
            if (!child.HasExited) child.Kill(entireProcessTree: true);
            await Task.WhenAll(originalExit, stdout, stderr);
        }
    }

    private sealed class BridgeFixture(IAsyncDisposable host, Uri address, BridgeStore store, string directory, string token,
        WorkspaceInitializationTests.Repository? repository = null) : IAsyncDisposable
    {
        private const string Variable = "CONSTELLATE_CONTROLLED_BRIDGE_SECRET";
        public Uri Address { get; } = address;
        public BridgeStore Store { get; } = store;
        public string Token { get; } = token;
        public string Directory => directory;
        public ConcurrentQueue<string> StandardError { get; } = new();
        public ConcurrentQueue<CallToolRequestParams> ProtocolRequests { get; private set; } = new();
        private readonly List<Process> children = [];
        private string DescriptorPath => Path.Combine(directory, "connection.json");

        public static async Task<BridgeFixture> StartAsync(CancellationToken ct, bool owned = false)
        {
            var token = "synthetic-bridge-secret-" + Guid.NewGuid().ToString("N");
            var store = new BridgeStore();
            var host = await MindHost.StartAsync(store, new("checkpoint-lab",
                [new SourceRegistration(token, "private-grant", "bound-session", HarnessId.Copilot, canUseTools: true)]), ct);
            WorkspaceInitializationTests.Repository? repository = null;
            try
            {
                var prepared = await PrepareDirectoryAsync(owned, ct);
                var directory = prepared.Directory; repository = prepared.Repository;
                var fixture = new BridgeFixture(host, host.Address, store, directory, token, repository);
                await fixture.WriteAsync(fixture.Descriptor().ToJsonString(), ct);
                return fixture;
            }
            catch
            {
                await host.DisposeAsync();
                if (repository is not null) await repository.DisposeAsync();
                throw;
            }
        }

        public static async Task<BridgeFixture> StartProtocolAsync(CancellationToken ct, IReadOnlyList<string>? toolNames = null, bool owned = false)
        {
            // A fixed legacy peer proves protocol-envelope adaptation independently of ledger business behavior.
            var token = "synthetic-bridge-secret-" + Guid.NewGuid().ToString("N");
            var requests = new ConcurrentQueue<CallToolRequestParams>();
            var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [] });
            builder.Logging.ClearProviders();
            builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0));
            builder.Services.AddMcpServer(options =>
            {
                options.ProtocolVersion = "2025-11-25";
                options.ServerInfo = new Implementation { Name = "controlled-legacy-peer", Version = "1" };
            }).WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
                .WithListToolsHandler((_, _) => ValueTask.FromResult(new ListToolsResult
                {
                    Tools = toolNames is null ? AgentTools.Definitions : toolNames.Select(name => new Tool
                    { Name = name, InputSchema = JsonSerializer.SerializeToElement(new { type = "object" }) }).ToArray()
                }))
                .WithCallToolHandler((request, _) =>
                {
                    var parameters = request.Params!;
                    requests.Enqueue(parameters);
                    var isError = parameters.Arguments!["check"].GetString() == "missing";
                    var content = JsonSerializer.SerializeToElement(new { literal = "  Exact café 🌟.\r\nKeep the literal words.  ", error = isError });
                    return ValueTask.FromResult(new CallToolResult
                    {
                        IsError = isError, Content = [new TextContentBlock { Text = content.GetRawText() }], StructuredContent = content,
                        Meta = new JsonObject { ["constellate.test/result"] = new JsonObject { ["words"] = "  literal\r\n  ", ["values"] = new JsonArray(1, true, null) },
                            ["session"] = "advisory-only", ["io.modelcontextprotocol/controlled-extension"] = "retain-result" }
                    });
                });
            var app = builder.Build();
            app.Use(async (context, next) =>
            {
                if (context.Request.Headers.Authorization != "Bearer " + token) { context.Response.StatusCode = 401; return; }
                await next(context);
            });
            app.MapMcp("/mcp");
            WorkspaceInitializationTests.Repository? repository = null;
            try
            {
                await app.StartAsync(ct);
                var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
                var prepared = await PrepareDirectoryAsync(owned, ct);
                var directory = prepared.Directory; repository = prepared.Repository;
                var fixture = new BridgeFixture(app, new Uri(addresses.Addresses.Single()), new BridgeStore(), directory, token, repository)
                    { ProtocolRequests = requests };
                await fixture.WriteAsync(fixture.Descriptor().ToJsonString(), ct);
                return fixture;
            }
            catch
            {
                await app.DisposeAsync();
                if (repository is not null) await repository.DisposeAsync();
                throw;
            }
        }

        private static async Task<(string Directory, WorkspaceInitializationTests.Repository? Repository)> PrepareDirectoryAsync(bool owned, CancellationToken ct)
        {
            WorkspaceInitializationTests.Repository? repository = null;
            try
            {
                string directory;
                if (owned)
                {
                    repository = await WorkspaceInitializationTests.Repository.CreateAsync();
                    directory = Path.Combine(repository.Root, CliBridgeProtocol.RunPrefix + Guid.NewGuid().ToString("N"));
                    if (OperatingSystem.IsWindows())
                    {
                        using var current = WindowsIdentity.GetCurrent();
                        var security = new DirectorySecurity(); security.SetAccessRuleProtection(true, false);
                        security.AddAccessRule(new FileSystemAccessRule(current.User!, FileSystemRights.FullControl,
                            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                        new DirectoryInfo(directory).Create(security);
                    }
                    else System.IO.Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                    await File.WriteAllTextAsync(Path.Combine(directory, ".gitignore"), "*\n", ct);
                }
                else
                {
                    directory = Path.Combine(Path.GetTempPath(), "constellate-bridge-" + Guid.NewGuid().ToString("N"));
                    System.IO.Directory.CreateDirectory(directory);
                }
                return (directory, repository);
            }
            catch
            {
                if (repository is not null) await repository.DisposeAsync();
                throw;
            }
        }

        public JsonObject Descriptor() => new()
        {
            ["version"] = 1, ["endpoint"] = new Uri(Address, "mcp").AbsoluteUri,
            ["grantId"] = "observed-private-grant", ["workspace"] = "checkpoint-lab", ["session"] = "bound-session",
            ["tokenVariable"] = Variable, ["conversationId"] = "observed-native-chat"
        };

        public Task WriteAsync(string value, CancellationToken ct) => File.WriteAllTextAsync(DescriptorPath, value, ct);

        public async Task<McpClient> ConnectAsync(CancellationToken ct, string? protocolVersion = null, string[]? arguments = null)
        {
            var transport = new StdioClientTransport(new StdioClientTransportOptions
            {
                Command = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
                Arguments = arguments ?? Arguments(), InheritEnvironmentVariables = false, EnvironmentVariables = EnvironmentValues(),
                StandardErrorLines = line => StandardError.Enqueue(line), ShutdownTimeout = TimeSpan.FromSeconds(5)
            });
            var options = new McpClientOptions { ProtocolVersion = protocolVersion };
            if (protocolVersion is not null) options.DiscoverProbeTimeout = Timeout.InfiniteTimeSpan;
            return await McpClient.CreateAsync(transport, options, cancellationToken: ct);
        }

        public Process StartChild(string? secret = null)
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (var argument in Arguments()) start.ArgumentList.Add(argument);
            start.Environment.Clear();
            foreach (var (key, value) in EnvironmentValues()) start.Environment[key] = value;
            if (secret is not null) start.Environment[Variable] = secret;
            var child = Process.Start(start)!;
            children.Add(child);
            return child;
        }

        private string[] Arguments() => repository is null
            ? [typeof(MindHost).Assembly.Location, "bridge", "--connection", DescriptorPath]
            : [typeof(MindHost).Assembly.Location, "bridge-owned", "--connection-env", "CONSTELLATE_MIND_CONNECTION"];
        private Dictionary<string, string?> EnvironmentValues()
        {
            var environment = StdioClientTransportOptions.GetDefaultEnvironmentVariables();
            environment[Variable] = Token;
            environment["CONSTELLATE_MIND_CONNECTION"] = DescriptorPath;
            if (Environment.GetEnvironmentVariable("DOTNET_ROOT") is { } dotnet) environment["DOTNET_ROOT"] = dotnet;
            return environment;
        }

        public HttpClient Http()
        {
            var client = new HttpClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
            return client;
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                foreach (var child in children)
                {
                    try
                    {
                        if (!child.HasExited) child.Kill(entireProcessTree: true);
                        await child.WaitForExitAsync();
                    }
                    finally { child.Dispose(); }
                }
            }
            finally
            {
                try { await host.DisposeAsync(); }
                finally
                {
                    if (repository is not null) await repository.DisposeAsync();
                    else
                    {
                        var root = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                        var target = Path.GetFullPath(directory);
                        if (target.StartsWith(root + "constellate-bridge-", StringComparison.OrdinalIgnoreCase)) System.IO.Directory.Delete(target, recursive: true);
                    }
                }
            }
        }
    }

    /// <summary>Transport probe only: fixed results, argument/scope capture and a cancellable read. No workflow/store emulation.</summary>
    private sealed class BridgeStore : IMindStore
    {
        internal static readonly Revision Head = new("fixed-head", "  Exact café 🌟.\r\nKeep the literal words.  ", "user-stated", "approved", DateTimeOffset.UnixEpoch, true);
        internal bool EmptyList { get; set; }
        public ConcurrentQueue<string> Calls { get; } = new();
        public ConcurrentQueue<SessionRef> Sessions { get; } = new();
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct)
        { Calls.Enqueue("read_decision:" + key); Sessions.Enqueue(session); return Task.FromResult(new Packet("fixed-packet", [Head])); }
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct)
        { Calls.Enqueue("list_decisions:" + taskId); return Task.FromResult<IReadOnlyList<DecisionSummary>>(EmptyList ? [] : [new("import.checkpoint", Head, "One exact summary", false)]); }
        public async Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct)
        {
            Calls.Enqueue("read_evidence:" + checkId);
            if (checkId == "wait")
            {
                Started.SetResult();
                try { await Task.Delay(Timeout.InfiniteTimeSpan, ct); }
                catch (OperationCanceledException) { Cancelled.SetResult(); throw; }
            }
            if (checkId == "missing") throw new MindStoreException(MindStoreError.NotFound, "Not reported.");
            return new(new Check(checkId, true, RowCount: 24), new Artifact("file@1", "ImportBatch.cs", "fixed-observed-digest"));
        }
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct)
        { Calls.Enqueue("propose_revision:" + key); Sessions.Enqueue(by); return Task.FromResult(new Revision("fixed-proposal", text, "agent-inferred", "proposed", DateTimeOffset.UnixEpoch)); }
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct) => throw new NotSupportedException();
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string decisionKey, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct) => throw new NotSupportedException();
    }
}
