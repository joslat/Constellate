using System.Net.WebSockets;
using System.Text.Json;

namespace Constellate.Recorder.Ahp;

/// <summary>One explicit, empty Copilot test-session creation; never addresses an existing session.</summary>
public sealed class AgentHostTestSessionLauncher : IAsyncDisposable
{
    private readonly AgentHostRpcConnection connection;
    private readonly AgentHostEndpoint endpoint;
    private readonly SemaphoreSlim operations = new(1, 1);
    private readonly object disposalLock = new();
    private Task? disposal;
    private string? provider;
    private OwnedAgentHostTestSession? owned;
    private int attempted;
    private int stopping;
    private bool disposed;

    public AgentHostTestSessionLauncher(WebSocket socket, AgentHostEndpoint endpoint, IDisposable? transportOwner = null)
        : this(new AgentHostRpcConnection(socket, transportOwner), endpoint) { }

    private AgentHostTestSessionLauncher(AgentHostRpcConnection connection, AgentHostEndpoint endpoint)
    { this.connection = connection; this.endpoint = endpoint; }

    public bool CreationAttempted => Volatile.Read(ref attempted) != 0;

    public static async Task<AgentHostTestSessionLauncher> ConnectAsync(AgentHostEndpoint endpoint, CancellationToken ct = default) =>
        new(await AgentHostRpcConnection.ConnectAsync(endpoint, ct), endpoint);

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await operations.WaitAsync(ct);
        try
        {
            ThrowIfStopping();
            if (provider is not null) throw new InvalidOperationException("The test launcher is already initialized.");
            var initialized = await connection.InitializeAsync("Constellate owned empty-session preflight", ["ahp-root://"], true, ct);
            if (!initialized.TryGetProperty("_meta", out var meta) ||
                !meta.TryGetProperty("vscode.ahpSessionUris", out var supported) || supported.ValueKind != JsonValueKind.True)
                throw new InvalidDataException("This test launcher requires advertised modern session addressing.");
            var root = initialized.GetProperty("snapshots").EnumerateArray()
                .Single(item => Text(item, "resource") == "ahp-root://").GetProperty("state");
            var providers = root.GetProperty("agents").EnumerateArray().Select(item => Text(item, "provider")).ToArray();
            provider = providers.Contains("copilot", StringComparer.Ordinal) ? "copilot"
                : providers.Contains("copilotcli", StringComparer.Ordinal) ? "copilotcli"
                : throw new InvalidDataException("The authenticated host advertises no Copilot provider.");
        }
        finally { operations.Release(); }
    }

    public async Task<OwnedAgentHostTestSession> CreateAsync(string workingDirectory, CancellationToken ct = default)
    {
        await operations.WaitAsync(ct);
        try
        {
            ThrowIfStopping();
            if (provider is null) throw new InvalidOperationException("Initialize the test launcher before creation.");
            if (!Path.IsPathFullyQualified(workingDirectory) || !Directory.Exists(Path.Combine(workingDirectory, ".git")))
                throw new ArgumentException("An absolute isolated Git workspace is required.", nameof(workingDirectory));
            if (Interlocked.CompareExchange(ref attempted, 1, 0) != 0)
                throw new InvalidOperationException("This launcher permits exactly one creation attempt; uncertain outcomes are not retried.");
            var id = Guid.NewGuid().ToString("D");
            var resource = "ahp-session:/" + id;
            var workspace = Path.TrimEndingDirectorySeparator(Path.GetFullPath(workingDirectory));
            var result = await connection.RequestAsync("createSession", new
            { channel = resource, provider, workingDirectories = new[] { new Uri(workspace + Path.DirectorySeparatorChar).AbsoluteUri.TrimEnd('/') } }, ct);
            // A correlated success response establishes ownership even if its result shape is malformed.
            owned = new(this, resource, workspace, provider, "copilot-ahp:" + id);
            if (result.ValueKind != JsonValueKind.Null) throw new InvalidDataException("Session creation returned an unexpected acknowledgement.");
            return owned;
        }
        finally { operations.Release(); }
    }

    internal async Task<AgentHostSessionBinding> ObserveAsync(OwnedAgentHostTestSession handle, CancellationToken ct)
    {
        await operations.WaitAsync(ct);
        try
        {
            RequireOwned(handle);
            ThrowIfStopping();
            if (handle.Closed) throw new InvalidOperationException("The owned test session is closed.");
            var state = await SnapshotAsync(handle.Resource, ct);
            if (Text(state, "provider") != handle.Provider || Text(state, "lifecycle") != "ready" ||
                state.TryGetProperty("creationError", out var error) && error.ValueKind != JsonValueKind.Null)
                throw new InvalidDataException("The created session did not advertise the expected ready Copilot provider.");
            RequireWorkspace(state, handle.WorkingDirectory, required: true);
            RequireEmptyConversation(state, requireTurns: false);
            var chat = Text(state, "defaultChat");
            if (chat is null || !Uri.TryCreate(chat, UriKind.Absolute, out var chatUri) || chatUri.Scheme != "ahp-chat" ||
                !state.TryGetProperty("chats", out var chats) || chats.ValueKind != JsonValueKind.Array || chats.GetArrayLength() != 1 ||
                Text(chats[0], "resource") != chat)
                throw new InvalidDataException("The created session must advertise exactly its one default chat.");
            RequireProvider(chats[0], handle.Provider);
            RequireWorkspace(chats[0], handle.WorkingDirectory, required: false);
            var chatState = await SnapshotAsync(chat, ct);
            RequireProvider(chatState, handle.Provider);
            RequireWorkspace(chatState, handle.WorkingDirectory, required: false);
            RequireEmptyConversation(chatState, requireTurns: true);
            return new(handle.Session, endpoint.Type, endpoint.ProcessId, endpoint.InstanceId,
                handle.Resource, chat, handle.Provider, handle.WorkingDirectory);
        }
        finally { operations.Release(); }
    }

    internal async Task CloseAsync(OwnedAgentHostTestSession handle, CancellationToken ct)
    {
        await operations.WaitAsync(ct);
        try
        {
            RequireOwned(handle);
            if (handle.Closed) return;
            ObjectDisposedException.ThrowIf(disposed, this);
            await CloseOwnedCoreAsync(handle, ct);
        }
        finally { operations.Release(); }
    }

    private async Task CloseOwnedCoreAsync(OwnedAgentHostTestSession handle, CancellationToken ct)
    {
        var result = await connection.RequestAsync("disposeSession", new { channel = handle.Resource }, ct);
        if (result.ValueKind != JsonValueKind.Null) throw new InvalidDataException("Owned-session cleanup returned an unexpected acknowledgement.");
        handle.Closed = true;
    }

    private async Task<JsonElement> SnapshotAsync(string resource, CancellationToken ct)
    {
        var result = await connection.RequestAsync("subscribe", new
        { channel = resource, view = new { turns = 1 }, delivery = new { maxLatencyMs = 0 } }, ct);
        if (!result.TryGetProperty("snapshot", out var snapshot) || Text(snapshot, "resource") != resource ||
            !snapshot.TryGetProperty("state", out var state) || state.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("The host did not return the exact requested owned snapshot.");
        return state;
    }

    private static void RequireProvider(JsonElement state, string expected)
    {
        if (state.TryGetProperty("provider", out var provider) &&
            (provider.ValueKind != JsonValueKind.String || provider.GetString() != expected))
            throw new InvalidDataException("The advertised chat provider does not match its bound session.");
    }

    private static void RequireWorkspace(JsonElement state, string expected, bool required)
    {
        if (!state.TryGetProperty("workingDirectories", out var directories))
        { if (required) throw new InvalidDataException("The created session did not report its workspace."); return; }
        if (directories.ValueKind != JsonValueKind.Array || directories.GetArrayLength() != 1 ||
            directories[0].ValueKind != JsonValueKind.String || !Uri.TryCreate(directories[0].GetString(), UriKind.Absolute, out var uri) ||
            !uri.IsFile || !string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) ||
            !string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(uri.LocalPath)), expected,
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new InvalidDataException("The created session or chat did not advertise the exact isolated workspace.");
    }

    private static void RequireEmptyConversation(JsonElement state, bool requireTurns)
    {
        var hasTurns = state.TryGetProperty("turns", out var turns);
        if (requireTurns && !hasTurns || hasTurns && (turns.ValueKind != JsonValueKind.Array || turns.GetArrayLength() != 0) ||
            state.TryGetProperty("activeTurn", out var active) && active.ValueKind != JsonValueKind.Null ||
            state.TryGetProperty("turnsNextCursor", out _) ||
            state.TryGetProperty("steeringMessage", out var steering) && steering.ValueKind != JsonValueKind.Null ||
            state.TryGetProperty("queuedMessages", out var queued) && (queued.ValueKind != JsonValueKind.Array || queued.GetArrayLength() != 0))
            throw new InvalidDataException("An empty test chat must report no completed or active turn.");
    }

    private void RequireOwned(OwnedAgentHostTestSession handle)
    {
        if (!ReferenceEquals(owned, handle)) throw new InvalidOperationException("This handle does not belong to this test launcher.");
    }

    private static string? Text(JsonElement value, string name) => value.ValueKind == JsonValueKind.Object &&
        value.TryGetProperty(name, out var member) && member.ValueKind == JsonValueKind.String ? member.GetString() : null;

    private void ThrowIfStopping() => ObjectDisposedException.ThrowIf(Volatile.Read(ref stopping) != 0, this);

    public ValueTask DisposeAsync()
    {
        lock (disposalLock)
        {
            Interlocked.Exchange(ref stopping, 1);
            return new(disposal ??= DisposeCoreAsync());
        }
    }

    private async Task DisposeCoreAsync()
    {
        await operations.WaitAsync();
        try
        {
            if (owned is { Closed: false })
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                await CloseOwnedCoreAsync(owned, timeout.Token);
            }
        }
        finally
        {
            disposed = true;
            try { await connection.DisposeAsync(); }
            finally { operations.Release(); }
            // Leave the managed semaphore undisposed so already-queued idempotent Close callers
            // can observe Closed after disposal, without releasing a disposed gate.
        }
    }
}

/// <summary>Only the launcher can mint this handle; its cleanup can address no other session.</summary>
public sealed class OwnedAgentHostTestSession : IAsyncDisposable
{
    private readonly AgentHostTestSessionLauncher launcher;
    internal string Resource { get; }
    internal string WorkingDirectory { get; }
    internal string Provider { get; }
    internal string Session { get; }
    internal bool Closed { get; set; }
    public bool IsClosed => Closed;

    internal OwnedAgentHostTestSession(AgentHostTestSessionLauncher launcher, string resource,
        string workingDirectory, string provider, string session)
    { this.launcher = launcher; Resource = resource; WorkingDirectory = workingDirectory; Provider = provider; Session = session; }

    public Task<AgentHostSessionBinding> ObserveBindingAsync(CancellationToken ct = default) => launcher.ObserveAsync(this, ct);
    public Task CloseAsync(CancellationToken ct = default) => launcher.CloseAsync(this, ct);
    public async ValueTask DisposeAsync()
    {
        if (Closed) return;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        await CloseAsync(timeout.Token);
    }
    public override string ToString() => "Constellate-owned empty AHP test session";
}

/// <summary>Observed private connector input, not a metadata-derived credential or a public registration API.</summary>
public sealed class AgentHostSessionBinding
{
    public string Session { get; }
    public string HostType { get; }
    public int HostProcessId { get; }
    public string HostInstanceId { get; }
    public string NativeSession { get; }
    public string NativeChat { get; }
    public string Provider { get; }
    public string WorkingDirectory { get; }
    internal AgentHostSessionBinding(string session, string hostType, int hostProcessId, string hostInstanceId,
        string nativeSession, string nativeChat, string provider, string workingDirectory)
    { Session = session; HostType = hostType; HostProcessId = hostProcessId; HostInstanceId = hostInstanceId;
        NativeSession = nativeSession; NativeChat = nativeChat; Provider = provider; WorkingDirectory = workingDirectory; }
    public override string ToString() => "Validated empty Copilot chat binding (private connector input)";
}
