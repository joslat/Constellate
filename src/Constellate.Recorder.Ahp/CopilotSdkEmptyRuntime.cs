using GitHub.Copilot;
using GitHub.Copilot.Rpc;
using System.Diagnostics;

// The pinned SDK's public inference-interception API is experimental.
#pragma warning disable GHCP001

namespace Constellate.Recorder.Ahp;

internal sealed class SdkEmptyCopilotRuntime : IEmptyCopilotRuntime
{
    private readonly CopilotClient client;
    private readonly OwnedSdkShutdown shutdown;
    private CopilotSession? session;
    internal SdkEmptyCopilotRuntime(CopilotClientOptions options)
    {
        client = new(options);
        shutdown = new(client.ForceStopAsync, () => client.DisposeAsync().AsTask());
    }
    public Task StartAsync(CancellationToken ct) => client.StartAsync(ct);
    public async Task<string> CreateAsync(SessionConfig config, CancellationToken ct)
    {
        session = await client.CreateSessionAsync(config, ct);
        return session.SessionId;
    }
    public async Task<EmptyCopilotFacts> ReadAsync(string sessionId, CancellationToken ct)
    {
        var metadata = await client.GetSessionMetadataAsync(sessionId, ct);
        var events = await session!.GetEventsAsync(ct);
        return FromReported(metadata, events);
    }
    internal static EmptyCopilotFacts FromReported(SessionMetadata? metadata, IReadOnlyList<SessionEvent> events)
    {
        // Retain unique start facts for diagnostics before strict event-cardinality rejection.
        // Extra/unknown payloads and type strings are never inspected or exported.
        var starts = events.OfType<SessionStartEvent>().ToArray();
        var start = starts.Length == 1 ? starts[0].Data : null;
        return new(metadata?.SessionId, metadata?.Context?.WorkingDirectory, metadata?.Context?.GitRoot,
            metadata?.IsRemote, start?.SessionId, start?.Context?.Cwd, start?.Context?.GitRoot,
            start?.Producer, start?.ProviderId, start?.AlreadyInUse, events.Count, starts.Length, metadata is not null);
    }
    public async Task DetachAsync(CancellationToken ct) => await session!.DisposeAsync().AsTask().WaitAsync(ct);
    public Task DeleteAsync(string sessionId, CancellationToken ct) => client.DeleteSessionAsync(sessionId, ct);
    public Task StopAsync(CancellationToken ct) => shutdown.WaitAsync(ct);
    public Task StartMindBridgeAsync(McpStdioServerConfig config, CancellationToken ct) =>
        session!.Rpc.Mcp.StartServerAsync(MindBridgeProtocol.ServerName, MindBridgeProtocol.WireConfig(config), ct);
    public async Task<(bool Running, string[] Tools)> ReadMindBridgeAsync(CancellationToken ct)
    {
        var running = await session!.Rpc.Mcp.IsServerRunningAsync(MindBridgeProtocol.ServerName, ct);
        if (!running.Running) return (false, []);
        var catalogue = await session.Rpc.Mcp.ListToolsAsync(MindBridgeProtocol.ServerName, ct);
        return (true, catalogue.Tools.Select(tool => tool.Name).ToArray());
    }
    public Task StopMindBridgeAsync(CancellationToken ct) => session!.Rpc.Mcp.StopServerAsync(MindBridgeProtocol.ServerName, ct);

    internal static CopilotClientOptions ClientOptions(CopilotSdkSandbox files)
    {
        var environment = OwnedRecorderProcessEnvironment.Create();
        environment["COPILOT_TELEMETRY_DISABLED"] = "true";
        return new()
        {
            Mode = CopilotClientMode.Empty, Connection = RuntimeConnection.ForStdio(),
            BaseDirectory = files.State, WorkingDirectory = files.Workspace, Environment = environment,
            UseLoggedInUser = false, LogLevel = CopilotLogLevel.None, RequestHandler = new DenyCopilotInference(),
            BuiltinPluginDirectories = []
        };
    }

    internal static SessionConfig SessionOptions(string sessionId, CopilotSdkSandbox files) => new()
    {
        SessionId = sessionId, ClientName = "constellate-empty-preflight", WorkingDirectory = files.Workspace,
        Capi = new GitHub.Copilot.CapiSessionOptions { EnableWebSocketResponses = false },
        ConfigDirectory = files.State, AvailableTools = [], Tools = [], McpServers = new Dictionary<string, McpServerConfig>(),
        PluginDirectories = [], CustomAgents = [], AdditionalDirectories = [], IncludedBuiltinSkills = [],
        SkillDirectories = [], AgentDirectories = [], HookDirectories = [], InstructionDirectories = [],
        EnableConfigDiscovery = false, SkipCustomInstructions = true, EnableSkills = false, EnableFileHooks = false,
        EnableHostGitOperations = false, EnableSessionStore = false, EnableSessionTelemetry = false,
        EnableExperimentalMode = false, EnableOnDemandInstructionDiscovery = false, EnableMcpApps = false,
        EnableFileChangeTracking = false, Memory = new() { Enabled = false }, InfiniteSessions = new() { Enabled = false },
        OnPermissionRequest = (_, _) => Task.FromResult(PermissionDecision.UserNotAvailable())
    };
}

internal sealed class OwnedSdkShutdown(Func<Task> forceStop, Func<Task> dispose)
{
    private readonly object sync = new();
    private Task? cleanup;
    internal Task WaitAsync(CancellationToken ct)
    {
        lock (sync) return (cleanup ??= RunAsync()).WaitAsync(ct);
    }
    private async Task RunAsync()
    {
        // ForceStop takes ownership first. No graceful cleanup competes for the SDK connection.
        // Caller deadlines stop waiting, not this retained owning cleanup task.
        try { await forceStop().ConfigureAwait(false); }
        finally { await dispose().ConfigureAwait(false); }
    }
}

internal static class OwnedRecorderProcessEnvironment
{
    internal static Dictionary<string, string> Create()
    {
        var environment = new Dictionary<string, string>();
        foreach (var key in new[] { "SystemRoot", "WINDIR", "PATH", "PATHEXT", "TEMP", "TMP", "TMPDIR", "HOME", "USERPROFILE", "APPDATA", "LOCALAPPDATA" })
            if (Environment.GetEnvironmentVariable(key) is { } value) environment[key] = value;
        return environment;
    }
}

internal class DenyCopilotInference : CopilotRequestHandler
{
    protected override Task<HttpResponseMessage> SendRequestAsync(HttpRequestMessage request, CopilotRequestContext context) =>
        Task.FromException<HttpResponseMessage>(new IOException("Model inference is disabled for the empty-session preflight."));
    protected override Task<CopilotWebSocketHandler> OpenWebSocketAsync(CopilotRequestContext context) =>
        Task.FromException<CopilotWebSocketHandler>(new IOException("Model inference is disabled for the empty-session preflight."));
}

internal sealed record CopilotSdkSandbox(string Workspace, string State)
{
    internal static async Task<CopilotSdkSandbox> CreateAsync(string parent, CancellationToken ct)
    {
        for (var ancestor = new DirectoryInfo(parent); ancestor is not null; ancestor = ancestor.Parent)
            if ((ancestor.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("The private parent must have no redirected ancestors.");
        var directory = Path.GetFullPath(Path.Combine(parent, "constellate-sdk-empty-" + Guid.NewGuid().ToString("N")));
        if (!directory.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.Ordinal) || Directory.Exists(directory))
            throw new IOException("A fresh private SDK directory is required.");
        Directory.CreateDirectory(directory);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var result = new CopilotSdkSandbox(Path.Combine(directory, "workspace"), Path.Combine(directory, "state"));
        Directory.CreateDirectory(result.Workspace); Directory.CreateDirectory(result.State);
        var template = Path.Combine(directory, "empty-template");
        Directory.CreateDirectory(template);
        var emptyConfig = Path.Combine(directory, "empty.gitconfig");
        await File.WriteAllTextAsync(emptyConfig, "", ct);
        var environment = OwnedRecorderProcessEnvironment.Create();
        environment["GIT_CONFIG_NOSYSTEM"] = "1";
        environment["GIT_CONFIG_SYSTEM"] = emptyConfig;
        environment["GIT_CONFIG_GLOBAL"] = emptyConfig;
        _ = await RunGitAsync(result.Workspace, environment,
            ["init", "--quiet", "--initial-branch=main", "--template=" + template], ct);

        var gitDirectory = Path.GetFullPath(Path.Combine(result.Workspace, ".git"));
        if (!Directory.Exists(gitDirectory) || (File.GetAttributes(gitDirectory) & FileAttributes.ReparsePoint) != 0 ||
            !File.Exists(Path.Combine(gitDirectory, "HEAD")) || !File.Exists(Path.Combine(gitDirectory, "config")))
            throw new IOException("The owned Git directory was not initialized inside its workspace.");
        var reported = (await RunGitAsync(result.Workspace, environment, ["rev-parse", "--absolute-git-dir"], ct)).Trim();
        if (!Path.IsPathFullyQualified(reported) || !string.Equals(Path.GetFullPath(reported), gitDirectory,
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new IOException("Git did not report the exact owned workspace repository.");
        return result;
    }

    private static async Task<string> RunGitAsync(string workspace, Dictionary<string, string> environment,
        string[] arguments, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var git = new ProcessStartInfo("git")
        { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = workspace, RedirectStandardOutput = true, RedirectStandardError = true };
        git.Environment.Clear();
        foreach (var pair in environment) git.Environment[pair.Key] = pair.Value;
        foreach (var argument in arguments) git.ArgumentList.Add(argument);
        using var child = Process.Start(git) ?? throw new IOException("The fresh SDK Git workspace could not be initialized.");
        var stdout = child.StandardOutput.ReadToEndAsync(ct); var stderr = child.StandardError.ReadToEndAsync(ct);
        try
        {
            await child.WaitForExitAsync(ct); var output = await stdout; _ = await stderr;
            if (child.ExitCode != 0) throw new IOException("The fresh SDK Git workspace could not be initialized.");
            return output;
        }
        finally { if (!child.HasExited) child.Kill(entireProcessTree: true); }
    }
}
