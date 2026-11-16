using GitHub.Copilot;
using GitHub.Copilot.Rpc;

#pragma warning disable GHCP001 // Pinned typed auth/options/metadata surface; no generic RPC is exposed.

namespace Constellate.Recorder.Ahp;

internal sealed class SdkCodingRunRuntime : ICodingRunRuntime
{
    private readonly CopilotClient client;
    private readonly OwnedSdkShutdown shutdown;
    private readonly CodingHttpInferenceGate inference;
    private readonly CodingModelRoute modelRoute;
    internal SdkCodingRunRuntime(CopilotClientOptions options, CodingModelRoute modelRoute = CodingModelRoute.Default)
    {
        _ = CodingRunLimits.ModelIdentifier(modelRoute); this.modelRoute = modelRoute;
        inference = options.RequestHandler as CodingHttpInferenceGate ?? throw new ArgumentException("A coding inference gate is required.");
        client = new(options); shutdown = new(client.ForceStopAsync, () => client.DisposeAsync().AsTask());
    }
    public Task StartAsync(CancellationToken ct) => client.StartAsync(ct);
    public async Task<bool> ClientAuthenticatedAsync(CancellationToken ct) => (await client.GetAuthStatusAsync(ct)).IsAuthenticated;
    public Task StopAsync(CancellationToken ct) => shutdown.WaitAsync(ct);
    internal static void ConfigureModel(SessionConfig config, CodingModelRoute route)
    {
        if (CodingRunLimits.ModelIdentifier(route) is { } model) config.Model = model;
    }
    public ICodingContextRuntime Context(CodingRole role, Action<SessionEvent> onEvent, Func<string, CodingSourceTools> sourceTools) =>
        new Session(client, inference, role, onEvent, sourceTools, modelRoute);

    private sealed class Session(CopilotClient client, CodingHttpInferenceGate inference, CodingRole role, Action<SessionEvent> onEvent,
        Func<string, CodingSourceTools> sourceTools, CodingModelRoute modelRoute) : ICodingContextRuntime
    {
        private CopilotSession? session;
        public Task StartAsync(CancellationToken ct) => Task.CompletedTask; // The run already owns/starts the one client.
        public async Task<string> CreateAsync(SessionConfig config, CancellationToken ct)
        {
            ConfigureModel(config, modelRoute);
            config.OnEvent = onEvent;
            config.OnPermissionRequest = (request, invocation) => Task.FromResult(inference.Permit(request, invocation) ? PermissionDecision.ApproveOnce() : PermissionDecision.UserNotAvailable());
            config.Tools = [.. sourceTools(config.SessionId!).Definitions];
            session = await client.CreateSessionAsync(config, ct); return session.SessionId;
        }
        public async Task<EmptyCopilotFacts> ReadAsync(string sessionId, CancellationToken ct) =>
            SdkEmptyCopilotRuntime.FromReported(await client.GetSessionMetadataAsync(sessionId, ct), await session!.GetEventsAsync(ct));
        public Task DetachAsync(CancellationToken ct) => session!.DisposeAsync().AsTask().WaitAsync(ct);
        public Task DeleteAsync(string sessionId, CancellationToken ct) => client.DeleteSessionAsync(sessionId, ct);
        public Task StopAsync(CancellationToken ct) => throw new InvalidOperationException("Only the coding run owns runtime shutdown.");
        public Task<string> SendControllerAsync(string instruction, string clientTurnId, CancellationToken ct) =>
            session!.SendAsync(CopilotCodingRun.ControllerInstruction(instruction, clientTurnId), ct);
        public Task AbortControllerAsync(CancellationToken ct) => session!.AbortAsync(ct);
        public async Task<IReadOnlyList<CodingNativeObservation>> ReadObservationSnapshotAsync(CancellationToken ct)
        {
            var events = await session!.GetEventsAsync(ct);
            if (events.Count > 4096) throw new IOException("The owned observation snapshot exceeded its bound.");
            return events.Select(value => CodingNativeCapture.Capture(role, value)).ToArray();
        }
        public Task StartMindBridgeAsync(McpStdioServerConfig config, CancellationToken ct) =>
            session!.Rpc.Mcp.StartServerAsync(MindBridgeProtocol.ServerName, MindBridgeProtocol.WireConfig(config), ct);
        public async Task<(bool Running, string[] Tools)> ReadMindBridgeAsync(CancellationToken ct)
        {
            var running = await session!.Rpc.Mcp.IsServerRunningAsync(MindBridgeProtocol.ServerName, ct);
            if (!running.Running) return (false, []);
            return (true, (await session.Rpc.Mcp.ListToolsAsync(MindBridgeProtocol.ServerName, ct)).Tools.Select(tool => tool.Name).ToArray());
        }
        public Task StopMindBridgeAsync(CancellationToken ct) => session!.Rpc.Mcp.StopServerAsync(MindBridgeProtocol.ServerName, ct);
        public async Task<bool> SessionAuthenticatedAsync(CancellationToken ct) => (await session!.Rpc.GitHubAuth.GetStatusAsync(ct)).IsAuthenticated;
        public async Task<string?> ReadModelAsync(CancellationToken ct) => (await session!.Rpc.Model.GetCurrentAsync(ct)).ModelId;
        public async Task<IReadOnlyList<CodingToolMetadata>?> ReadToolsAsync(CancellationToken ct)
        {
            await session!.Rpc.Tools.InitializeAndValidateAsync(ct);
            return (await session.Rpc.Tools.GetCurrentMetadataAsync(ct)).Tools?.Select(tool =>
                new CodingToolMetadata(tool.Name, tool.NamespacedName, tool.McpServerName, tool.McpToolName)).ToArray();
        }
        public async Task<bool> SetOfferAsync(IReadOnlyList<string> names, CancellationToken ct) =>
            (await session!.Rpc.Options.UpdateAsync(availableTools: names.ToList(), toolFilterPrecedence: OptionsUpdateToolFilterPrecedence.Excluded,
                askUserDisabled: true, enableHostGitOperations: false, enableSessionStore: false, enableSkills: false,
                skipCustomInstructions: true, cancellationToken: ct)).Success;
    }
}
