using System.Net.WebSockets;
using System.Text.Json;

namespace Constellate.Recorder.Ahp;

/// <summary>One explicit, empty Copilot test-session creation; never addresses an existing session.</summary>
public sealed class AgentHostTestSessionLauncher : IAsyncDisposable
{
    private readonly AgentHostRpcConnection connection;
    private readonly AgentHostEndpoint endpoint;
    private readonly AgentHostTestSessionLimits limits;
    private readonly CancellationTokenSource stopWaits = new();
    private readonly SemaphoreSlim operations = new(1, 1);
    private readonly object disposalLock = new();
    private Task? disposal;
    private string? provider;
    private HashSet<string> providers = new(StringComparer.Ordinal);
    private AgentHostCreationAttempt? attempt;
    private OwnedAgentHostTestSession? owned;
    private int attempted;
    private int stopping;
    private bool disposed;

    public AgentHostTestSessionLauncher(WebSocket socket, AgentHostEndpoint endpoint, IDisposable? transportOwner = null,
        AgentHostTestSessionLimits? limits = null)
    {
        this.limits = limits ?? new(); this.limits.Validate();
        connection = new AgentHostRpcConnection(socket, transportOwner); this.endpoint = endpoint;
    }

    private AgentHostTestSessionLauncher(AgentHostRpcConnection connection, AgentHostEndpoint endpoint, AgentHostTestSessionLimits? limits)
    { this.connection = connection; this.endpoint = endpoint; this.limits = limits ?? new(); this.limits.Validate(); }

    public bool CreationAttempted => Volatile.Read(ref attempted) != 0;
    public AgentHostCreationAttempt? Attempt => Volatile.Read(ref attempt);
    public AgentHostReverseRequestCounts ReverseRequests => connection.ReverseRequests;

    public static async Task<AgentHostTestSessionLauncher> ConnectAsync(AgentHostEndpoint endpoint, CancellationToken ct = default,
        AgentHostTestSessionLimits? limits = null)
    {
        var bounded = limits ?? new(); bounded.Validate();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(bounded.OperationTimeout);
        return new(await AgentHostRpcConnection.ConnectAsync(endpoint, deadline.Token), endpoint, bounded);
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        ThrowIfStopping();
        using var deadline = Deadline(ct, limits.OperationTimeout);
        ct = deadline.Token;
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
            providers = root.GetProperty("agents").EnumerateArray().Select(item => Text(item, "provider"))
                .OfType<string>().ToHashSet(StringComparer.Ordinal);
            provider = providers.Contains("copilot", StringComparer.Ordinal) ? "copilot"
                : providers.Contains("copilotcli", StringComparer.Ordinal) ? "copilotcli"
                : throw new InvalidDataException("The authenticated host advertises no Copilot provider.");
        }
        finally { operations.Release(); }
    }

    public async Task<OwnedAgentHostTestSession> CreateAsync(string workingDirectory, CancellationToken ct = default)
    {
        ThrowIfStopping();
        using var deadline = Deadline(ct, limits.CreationTimeout);
        ct = deadline.Token;
        await operations.WaitAsync(ct);
        try
        {
            ThrowIfStopping();
            if (provider is null) throw new InvalidOperationException("Initialize the test launcher before creation.");
            if (!Path.IsPathFullyQualified(workingDirectory) || !Directory.Exists(Path.Combine(workingDirectory, ".git")))
                throw new ArgumentException("An absolute isolated Git workspace is required.", nameof(workingDirectory));
            var workspace = Path.TrimEndingDirectorySeparator(Path.GetFullPath(workingDirectory));
            ct.ThrowIfCancellationRequested();
            if (Interlocked.CompareExchange(ref attempted, 1, 0) != 0)
                throw new InvalidOperationException("This launcher permits exactly one creation attempt; uncertain outcomes are not retried.");
            var original = new AgentHostCreationAttempt(endpoint, workspace, provider);
            Volatile.Write(ref attempt, original); // Publish every original identity before the write attempt.
            original.MarkAttempted();
            // Retain correlation independently of the caller's wait. Only transport shutdown cancels this request.
            var response = connection.RequestAsync("createSession", new
            { channel = original.Resource, provider, workingDirectories = new[] { new Uri(workspace + Path.DirectorySeparatorChar).AbsoluteUri.TrimEnd('/') } }, CancellationToken.None);
            original.SetResponse(response);
            try
            {
                await response.WaitAsync(ct);
                if (!original.Status.Acknowledged) throw new InvalidDataException("Session creation returned an unexpected acknowledgement.");
                if (!original.TryClaim(this, validatedRecovery: false)) throw new InvalidOperationException("Cleanup authority is already claimed.");
                return owned = new(this, original);
            }
            catch (Exception error) when (AgentHostRpcConnection.IsRemoteRejection(error)) { _ = original.Status; throw; }
            catch { original.MarkUncertain(); throw; }
        }
        finally { operations.Release(); }
    }

    public async Task<OwnedAgentHostTestSession?> RecoverAsync(AgentHostCreationAttempt original, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(original);
        ThrowIfStopping();
        using var deadline = Deadline(ct, limits.OperationTimeout);
        ct = deadline.Token;
        await operations.WaitAsync(ct);
        try
        {
            ThrowIfStopping();
            if (provider is null || !original.Matches(endpoint) || !providers.Contains(original.Provider) ||
                attempt is not null && !ReferenceEquals(attempt, original))
                throw new InvalidOperationException("Recovery requires the original ticket and its initialized authenticated host.");
            var status = original.Status;
            if (!status.Attempted || !status.WasUncertain || status.Rejected || status.Closed || status.CleanupAuthorityClaimed)
                throw new InvalidOperationException("This original attempt is not eligible for recovery.");
            attempt = original;
            Interlocked.Exchange(ref attempted, 1); // Recovery never enables another creation attempt.
            var advertisedChat = await FindOriginalAsync(original, ct);
            if (advertisedChat is null) return null;
            var binding = await ValidateBindingAsync(original, ct);
            if (binding.NativeChat != advertisedChat)
                throw new InvalidDataException("The catalogue and session disagree on the original default chat.");
            // An unsettled original request can still return SessionAlreadyExists. Retain
            // correlation and wait for its result or transport shutdown before granting cleanup.
            if (original.Response?.IsCompleted != true) return null;
            if (!original.TryClaim(this, validatedRecovery: true))
                throw new InvalidOperationException("Cleanup authority is unavailable or already claimed.");
            return owned = new(this, original);
        }
        finally { operations.Release(); }
    }

    private async Task<string?> FindOriginalAsync(AgentHostCreationAttempt original, CancellationToken ct)
    {
        string? cursor = null;
        var found = false;
        string? chat = null;
        for (var page = 0; page < 10; page++)
        {
            var parameters = new Dictionary<string, object> { ["channel"] = "ahp-root://", ["limit"] = 1000 };
            if (cursor is not null) parameters["cursor"] = cursor;
            var catalogue = await connection.RequestAsync("listSessions", parameters, ct);
            foreach (var item in catalogue.GetProperty("items").EnumerateArray())
            {
                if (Text(item, "resource") != original.Resource) continue;
                if (found || Text(item, "provider") != original.Provider)
                    throw new InvalidDataException("The original catalogue identity is ambiguous or has another provider.");
                RequireWorkspace(item, original.WorkingDirectory, required: true);
                chat = RequireDefaultChat(item);
                var summary = item.GetProperty("chats")[0];
                RequireProvider(summary, original.Provider);
                RequireWorkspace(summary, original.WorkingDirectory, required: false);
                found = true;
            }
            if (catalogue.TryGetProperty("nextCursor", out var next) &&
                (next.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(next.GetString())))
                throw new InvalidDataException("The original catalogue has an invalid continuation cursor.");
            cursor = Text(catalogue, "nextCursor");
            if (cursor is null) return found ? chat : null;
        }
        return null; // A bounded incomplete catalogue is not evidence of ownership.
    }

    internal async Task<AgentHostSessionBinding> ObserveAsync(OwnedAgentHostTestSession handle, CancellationToken ct)
    {
        ThrowIfStopping();
        using var deadline = Deadline(ct, limits.OperationTimeout);
        ct = deadline.Token;
        await operations.WaitAsync(ct);
        try
        {
            RequireOwned(handle);
            ThrowIfStopping();
            if (handle.Closed) throw new InvalidOperationException("The owned test session is closed.");
            return await ValidateBindingAsync(handle.Original, ct);
        }
        finally { operations.Release(); }
    }

    private async Task<AgentHostSessionBinding> ValidateBindingAsync(AgentHostCreationAttempt original, CancellationToken ct)
    {
        var state = await SnapshotAsync(original.Resource, ct);
        if (Text(state, "provider") != original.Provider || Text(state, "lifecycle") != "ready" ||
            state.TryGetProperty("creationError", out var error) && error.ValueKind != JsonValueKind.Null)
            throw new InvalidDataException("The created session did not advertise the expected ready Copilot provider.");
        RequireWorkspace(state, original.WorkingDirectory, required: true);
        RequireEmptyConversation(state, requireTurns: false);
        var chat = RequireDefaultChat(state);
        var chats = state.GetProperty("chats");
        RequireProvider(chats[0], original.Provider);
        RequireWorkspace(chats[0], original.WorkingDirectory, required: false);
        var chatState = await SnapshotAsync(chat, ct);
        RequireProvider(chatState, original.Provider);
        RequireWorkspace(chatState, original.WorkingDirectory, required: false);
        RequireEmptyConversation(chatState, requireTurns: true);
        return new(original.Session, endpoint.Type, endpoint.ProcessId, endpoint.InstanceId,
            original.Resource, chat, original.Provider, original.WorkingDirectory);
    }

    private static string RequireDefaultChat(JsonElement state)
    {
        var chat = Text(state, "defaultChat");
        if (chat is null || !Uri.TryCreate(chat, UriKind.Absolute, out var uri) || uri.Scheme != "ahp-chat" ||
            !state.TryGetProperty("chats", out var chats) || chats.ValueKind != JsonValueKind.Array || chats.GetArrayLength() != 1 ||
            Text(chats[0], "resource") != chat)
            throw new InvalidDataException("The original session must advertise exactly its one default chat.");
        return chat;
    }

    internal async Task CloseAsync(OwnedAgentHostTestSession handle, CancellationToken ct)
    {
        if (handle.Closed) return;
        ObjectDisposedException.ThrowIf(disposed, this);
        using var deadline = Deadline(ct, limits.ShutdownTimeout, includeStopping: false);
        ct = deadline.Token;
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
        var response = handle.Original.CloseResponse(this);
        if (response is null)
        {
            ct.ThrowIfCancellationRequested();
            response = connection.RequestAsync("disposeSession", new { channel = handle.Resource }, CancellationToken.None);
            handle.Original.SetCloseResponse(this, response);
        }
        var result = await response.WaitAsync(ct);
        if (result.ValueKind != JsonValueKind.Null) throw new InvalidDataException("Owned-session cleanup returned an unexpected acknowledgement.");
        handle.Original.MarkClosed(this);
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
            if (disposal is not null) return new(disposal);
            Interlocked.Exchange(ref stopping, 1);
            stopWaits.Cancel();
            return new(disposal = DisposeCoreAsync());
        }
    }

    private async Task DisposeCoreAsync()
    {
        using var deadline = new CancellationTokenSource(limits.ShutdownTimeout);
        var entered = false;
        try
        {
            await operations.WaitAsync(deadline.Token);
            entered = true;
            if (owned is null && attempt is { } original && !original.Status.CleanupAuthorityClaimed && original.Response is { } response)
            {
                try { await response.WaitAsync(deadline.Token); }
                catch (Exception error) when (error is OperationCanceledException or IOException || AgentHostRpcConnection.IsRemoteRejection(error))
                { _ = original.Status; }
                if (original.Status.Acknowledged && original.TryClaim(this, validatedRecovery: false))
                    owned = new(this, original);
            }
            if (owned is { Closed: false })
                await CloseOwnedCoreAsync(owned, deadline.Token);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested) { attempt?.MarkUncertain(); }
        finally
        {
            disposed = true;
            try { await connection.DisposeAsync(); }
            finally
            {
                owned?.Original.ReleaseUnclosedClaim(this);
                if (entered) operations.Release();
                stopWaits.Dispose();
            }
            // Leave the managed semaphore undisposed so already-queued idempotent Close callers
            // can observe Closed after disposal, without releasing a disposed gate.
        }
    }

    private CancellationTokenSource Deadline(CancellationToken caller, TimeSpan budget, bool includeStopping = true)
    {
        var result = includeStopping ? CancellationTokenSource.CreateLinkedTokenSource(caller, stopWaits.Token)
            : CancellationTokenSource.CreateLinkedTokenSource(caller);
        result.CancelAfter(budget);
        return result;
    }
}

/// <summary>Only the launcher can mint this handle; its cleanup can address no other session.</summary>
public sealed class OwnedAgentHostTestSession : IAsyncDisposable
{
    private readonly AgentHostTestSessionLauncher launcher;
    internal AgentHostCreationAttempt Original { get; }
    internal string Resource => Original.Resource;
    internal bool Closed => Original.Status.Closed;
    public bool IsClosed => Closed;

    internal OwnedAgentHostTestSession(AgentHostTestSessionLauncher launcher, AgentHostCreationAttempt original)
    { this.launcher = launcher; Original = original; }

    public Task<AgentHostSessionBinding> ObserveBindingAsync(CancellationToken ct = default) => launcher.ObserveAsync(this, ct);
    public Task CloseAsync(CancellationToken ct = default) => launcher.CloseAsync(this, ct);
    public ValueTask DisposeAsync() => Closed ? ValueTask.CompletedTask : new(CloseAsync());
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
