using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Constellate.Mind.Host;

/// <summary>A stdio tool proxy for one existing, application-authorized session registration.</summary>
public static class StdioBridge
{
    /// <summary>
    /// The trusted launcher must supply an absolute, private/ignored descriptor and the named secret
    /// environment variable, and restrict this process to its positively observed chat. Descriptor
    /// fields and caller metadata do not prove that ownership. The host's fixed bearer registration
    /// supplies all authority; this bridge never creates, discovers or switches a session.
    /// </summary>
    public static Task RunAsync(string connectionPath, CancellationToken ct = default) =>
        RunCoreAsync(connectionPath, new BridgeFailureState(), ct);

    internal static async Task RunCoreAsync(string connectionPath, BridgeFailureState failure, CancellationToken ct)
    {
        BridgeConnection connection;
        try { connection = await BridgeConnection.LoadAsync(connectionPath, ct); }
        catch (Exception error) { failure.Observe(BridgeFailurePhase.ConnectionLoad, error); throw; }
        using var handler = new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false };
        using var http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", connection.Token);
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions
        { Endpoint = connection.Endpoint, TransportMode = HttpTransportMode.StreamableHttp }, http);
        using var startup = CancellationTokenSource.CreateLinkedTokenSource(ct);
        startup.CancelAfter(TimeSpan.FromSeconds(10));
        McpClient initialized;
        try { initialized = await McpClient.CreateAsync(transport, cancellationToken: startup.Token); }
        catch (Exception error) { failure.Observe(BridgeFailurePhase.UpstreamInitialize, error); throw; }
        await using var upstream = initialized;
        Tool[] tools;
        try
        {
            var names = (await upstream.ListToolsAsync(cancellationToken: startup.Token))
                .Select(tool => tool.Name).Order(StringComparer.Ordinal).ToArray();
            tools = new[] { AgentTools.Definitions, AgentTools.HandoffDefinitions, AgentTools.WorkspaceTaskDefinitions, AgentTools.RuleReadDefinitions }
                .SingleOrDefault(catalogue => names.SequenceEqual(catalogue.Select(tool => tool.Name).Order(StringComparer.Ordinal), StringComparer.Ordinal))
                ?? throw new InvalidDataException("bridge_catalogue_unrecognized");
            startup.Token.ThrowIfCancellationRequested();
            startup.CancelAfter(Timeout.InfiniteTimeSpan);
        }
        catch (Exception error) { failure.Observe(BridgeFailurePhase.Catalogue, error); throw; }
        var options = new McpServerOptions
        {
            // The SDK stamps serverInfo into result metadata. Preserve the tool origin as well as content.
            ServerInfo = upstream.ServerInfo,
            ScopeRequests = false,
            Handlers = new McpServerHandlers
            {
                ListToolsHandler = (_, _) => ValueTask.FromResult(new ListToolsResult { Tools = tools }),
                CallToolHandler = async (request, cancellation) =>
                {
                    var parameters = request.Params;
                    if (parameters is null) return Error("invalid_input");
                    if (!tools.Any(tool => tool.Name == parameters.Name)) return Error("not_found");
                    // Metadata can be caller-authored. A matching value never grants additional scope.
                    if (parameters.Meta?.TryGetPropertyValue("vscode.conversationId", out var conversation) == true &&
                        (connection.ConversationId is null || conversation is not JsonValue value ||
                            !value.TryGetValue<string>(out var supplied) || supplied != connection.ConversationId))
                        return Error("forbidden");
                    var serialized = JsonSerializer.SerializeToUtf8Bytes(parameters);
                    if (serialized.Length > ContractLimits.MaxIngressBytes)
                        return Error("payload_too_large");
                    // Each connection negotiates independently. Never carry the downstream client's
                    // protocol version/capabilities into the upstream client's transport envelope.
                    var forwarded = JsonSerializer.Deserialize<CallToolRequestParams>(serialized)!;
                    foreach (var key in new[] { MetaKeys.ProtocolVersion, MetaKeys.ClientInfo, MetaKeys.ClientCapabilities, MetaKeys.LogLevel })
                        forwarded.Meta?.Remove(key);
                    return await upstream.CallToolAsync(forwarded, cancellation);
                }
            }
        };
        // No logger providers: protocol stdout and stderr never contain credentials or native text.
        await using var server = McpServer.Create(new StdioServerTransport("Constellate bridge"), options);
        await server.RunAsync(ct);
    }

    private static CallToolResult Error(string code)
    {
        var result = JsonSerializer.SerializeToElement(new { error = code });
        return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = result.GetRawText() }], StructuredContent = result };
    }
}
