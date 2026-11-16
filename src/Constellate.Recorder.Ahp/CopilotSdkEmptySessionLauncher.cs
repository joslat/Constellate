using GitHub.Copilot;
using GitHub.Copilot.Rpc;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Constellate.Recorder.Ahp.Tests")]

namespace Constellate.Recorder.Ahp;

public sealed record CopilotEmptySessionStatus(bool Attempted, bool Acknowledged, bool BindingVerified,
    bool LocalAttachmentDisposed, bool Deleted, bool WasUncertain);

public sealed record CopilotEmptySessionLimits
{
    public TimeSpan CreationTimeout { get; init; } = TimeSpan.FromMinutes(2);
    public TimeSpan OperationTimeout { get; init; } = TimeSpan.FromSeconds(8);
    public TimeSpan ShutdownTimeout { get; init; } = TimeSpan.FromSeconds(8);
    internal void Validate()
    {
        foreach (var limit in new[] { CreationTimeout, OperationTimeout, ShutdownTimeout })
            if (limit <= TimeSpan.Zero || limit > TimeSpan.FromMinutes(2))
                throw new ArgumentOutOfRangeException(nameof(limit), "Empty-session deadlines must be positive and at most two minutes.");
    }
}

/// <summary>One fresh SDK-owned empty session. No prompt, tool, authentication or resume API.</summary>
public sealed partial class CopilotSdkEmptySessionLauncher : IAsyncDisposable
{
    private readonly string privateParent;
    private readonly Func<CopilotClientOptions, IEmptyCopilotRuntime> factory;
    private readonly CopilotEmptySessionLimits limits;
    private readonly CopilotSdkSandbox? preparedOwnedFiles;
    private readonly string? bridgeStateDirectory;
    private readonly Action<DateTimeOffset>? onDeleted;
    private readonly bool ownsRuntime;
    private readonly string sessionId = Guid.NewGuid().ToString("D");
    private readonly SemaphoreSlim operations = new(1, 1);
    private readonly CancellationTokenSource stopWaits = new();
    private readonly object state = new();
    private IEmptyCopilotRuntime? runtime;
    private Task<string>? createResponse;
    private Task? closeResponse, disposal;
    private OwnedCopilotSdkEmptySession? owned;
    private string? workspace;
    private string? stateDirectory;
    private bool reserved, attempted, acknowledged, bindingVerified, localDisposed, deleted, uncertain;
    private int stopping;

    public CopilotSdkEmptySessionLauncher(string privateParent, CopilotEmptySessionLimits? limits = null)
        : this(privateParent, options => new SdkEmptyCopilotRuntime(options), limits) { }

    internal CopilotSdkEmptySessionLauncher(string privateParent, Func<CopilotClientOptions, IEmptyCopilotRuntime> factory,
        CopilotEmptySessionLimits? limits = null, CopilotSdkSandbox? preparedOwnedFiles = null, bool ownsRuntime = true,
        string? bridgeStateDirectory = null, Action<DateTimeOffset>? onDeleted = null)
    {
        if (!Path.IsPathFullyQualified(privateParent) || !Directory.Exists(privateParent))
            throw new ArgumentException("An existing absolute private parent directory is required.", nameof(privateParent));
        this.privateParent = Path.TrimEndingDirectorySeparator(Path.GetFullPath(privateParent));
        this.factory = factory;
        this.preparedOwnedFiles = preparedOwnedFiles;
        this.bridgeStateDirectory = bridgeStateDirectory;
        this.onDeleted = onDeleted;
        this.ownsRuntime = ownsRuntime;
        this.limits = limits ?? new(); this.limits.Validate();
    }

    public CopilotEmptySessionStatus Status
    {
        get
        {
            lock (state)
            {
                RefreshAcknowledgement();
                return new(attempted, acknowledged, bindingVerified, localDisposed, deleted, uncertain);
            }
        }
    }

    public async Task<OwnedCopilotSdkEmptySession> CreateAsync(CancellationToken ct = default)
    {
        ThrowIfStopping();
        using var deadline = Deadline(ct, limits.CreationTimeout);
        await operations.WaitAsync(deadline.Token);
        try
        {
            ThrowIfStopping();
            if (reserved) throw new InvalidOperationException("This launcher permits one fresh session attempt; no retry or adoption.");
            reserved = true;
            try
            {
                var files = preparedOwnedFiles ?? await CopilotSdkSandbox.CreateAsync(privateParent, deadline.Token);
                workspace = files.Workspace;
                stateDirectory = bridgeStateDirectory ?? files.State;
                runtime = factory(SdkEmptyCopilotRuntime.ClientOptions(files));
                await runtime.StartAsync(deadline.Token).WaitAsync(deadline.Token);
                var config = SdkEmptyCopilotRuntime.SessionOptions(sessionId, files);
                lock (state) attempted = true;
                // Keep the original completion independently of a caller's wait; no SDK resume/retry.
                createResponse = runtime.CreateAsync(config, CancellationToken.None);
                await createResponse.WaitAsync(deadline.Token);
                lock (state)
                {
                    RefreshAcknowledgement();
                    if (!acknowledged) throw new IOException("SDK returned an unowned session identity.");
                }
                return owned = new(this);
            }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested)
            { lock (state) uncertain |= attempted; throw; }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                lock (state) uncertain |= attempted;
                throw new IOException("The SDK empty-session attempt did not establish ownership.");
            }
        }
        finally { operations.Release(); }
    }

    internal Task<CopilotSdkEmptyBinding> ObserveAsync(OwnedCopilotSdkEmptySession handle, CancellationToken ct) =>
        ReadOwnedAsync(handle, facts =>
        {
            if (!CopilotEmptyObservationDiagnostics.Evaluate(facts, sessionId, workspace!).StrictBindingAccepted)
                throw new InvalidDataException("The SDK did not report the exact local, empty, newly owned session.");
            lock (state) bindingVerified = true;
            return new CopilotSdkEmptyBinding(sessionId, workspace!, string.IsNullOrWhiteSpace(facts.ModelProvider) ? null : facts.ModelProvider);
        }, ct);

    internal Task<CopilotEmptyObservationDiagnostics> DiagnoseAsync(OwnedCopilotSdkEmptySession handle, CancellationToken ct) =>
        ReadOwnedAsync(handle, facts => CopilotEmptyObservationDiagnostics.Evaluate(facts, sessionId, workspace!), ct);

    private async Task<T> ReadOwnedAsync<T>(OwnedCopilotSdkEmptySession handle, Func<EmptyCopilotFacts, T> project, CancellationToken ct)
    {
        ThrowIfStopping();
        using var deadline = Deadline(ct, limits.OperationTimeout);
        await operations.WaitAsync(deadline.Token);
        try
        {
            RequireOwned(handle);
            ThrowIfStopping();
            if (Status.Deleted) throw new InvalidOperationException("The owned session is deleted.");
            EmptyCopilotFacts facts;
            try { facts = await runtime!.ReadAsync(sessionId, deadline.Token).WaitAsync(deadline.Token); }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested) { throw; }
            catch (Exception error) when (error is not OutOfMemoryException)
            { throw new IOException("The owned SDK session observation was unavailable."); }
            lock (state)
            {
                deadline.Token.ThrowIfCancellationRequested(); ThrowIfStopping();
                return project(facts);
            }
        }
        finally { operations.Release(); }
    }

    internal async Task CloseAsync(OwnedCopilotSdkEmptySession handle, CancellationToken ct)
    {
        if (Status.Deleted) return;
        ThrowIfStopping();
        using var deadline = Deadline(ct, limits.ShutdownTimeout, includeStopping: false);
        await operations.WaitAsync(deadline.Token);
        try
        {
            RequireOwned(handle);
            if (Status.Deleted) return;
            ThrowIfStopping();
            await CloseCoreAsync(deadline.Token);
        }
        finally { operations.Release(); }
    }

    private async Task CloseCoreAsync(CancellationToken ct)
    {
        closeResponse ??= CloseOnceAsync();
        try { await closeResponse.WaitAsync(ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        { lock (state) uncertain = true; if (bridgeAttempted) MarkBridgeUncertain(); throw; }
    }

    private async Task CloseOnceAsync()
    {
        try
        {
            await StopMindBridgeCoreAsync();
            await runtime!.DetachAsync(CancellationToken.None);
            lock (state) localDisposed = true; // SDK Dispose is best-effort local release, not a remote acknowledgement.
            await runtime.DeleteAsync(sessionId, CancellationToken.None);
            lock (state) deleted = true; // Public DeleteSessionAsync requires a successful response.
            onDeleted?.Invoke(DateTimeOffset.UtcNow); // Nonblocking recorder notification of this original ACK, never a later status poll.
            DeleteMindBridgeDescriptor();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            lock (state) uncertain = true;
            throw new IOException("SDK-owned session cleanup was not confirmed.");
        }
    }

    private void RequireOwned(OwnedCopilotSdkEmptySession handle)
    {
        if (!ReferenceEquals(owned, handle) || !Status.Acknowledged)
            throw new InvalidOperationException("This handle does not belong to this launcher.");
    }

    private void RefreshAcknowledgement()
    {
        if (createResponse?.IsCompletedSuccessfully == true && createResponse.Result == sessionId) acknowledged = true;
        if (createResponse?.IsFaulted == true) _ = createResponse.Exception;
    }

    public ValueTask DisposeAsync()
    {
        lock (state)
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
            if (createResponse is not null)
            {
                try { await createResponse.WaitAsync(deadline.Token); }
                catch (Exception error) when (error is not OutOfMemoryException) { lock (state) uncertain = true; }
                if (Status.Acknowledged) await CloseCoreAsync(deadline.Token);
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException) { lock (state) uncertain = true; }
        finally
        {
            try
            {
                if (runtime is not null && ownsRuntime)
                    await runtime.StopAsync(deadline.Token);
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            { lock (state) uncertain = true; throw new IOException("The SDK-owned runtime shutdown was not confirmed."); }
            finally { if (entered) operations.Release(); }
        }
    }

    private void ThrowIfStopping() => ObjectDisposedException.ThrowIf(Volatile.Read(ref stopping) != 0, this);
    private CancellationTokenSource Deadline(CancellationToken caller, TimeSpan budget, bool includeStopping = true)
    {
        var result = includeStopping ? CancellationTokenSource.CreateLinkedTokenSource(caller, stopWaits.Token)
            : CancellationTokenSource.CreateLinkedTokenSource(caller);
        result.CancelAfter(budget);
        return result;
    }
    public override string ToString() => "One private empty Copilot SDK session launcher";
}

public sealed class OwnedCopilotSdkEmptySession
{
    private readonly CopilotSdkEmptySessionLauncher launcher;
    internal OwnedCopilotSdkEmptySession(CopilotSdkEmptySessionLauncher launcher) => this.launcher = launcher;
    public Task<CopilotSdkEmptyBinding> ObserveBindingAsync(CancellationToken ct = default) => launcher.ObserveAsync(this, ct);
    public Task<CopilotEmptyObservationDiagnostics> ObserveDiagnosticsAsync(CancellationToken ct = default) => launcher.DiagnoseAsync(this, ct);
    public Task<CopilotMindBridgeFacts> AttachMindBridgeAsync(CopilotMindBridgeLaunch launch, CancellationToken ct = default) => launcher.AttachMindBridgeAsync(this, launch, ct);
    public CopilotMindBridgeStatus BridgeStatus => launcher.BridgeStatus;
    public Task CloseAsync(CancellationToken ct = default) => launcher.CloseAsync(this, ct);
    public override string ToString() => "Owned empty Copilot SDK session (private identity)";
}

public sealed class CopilotSdkEmptyBinding
{
    public string SessionId { get; }
    public string WorkingDirectory { get; }
    public string? ModelProvider { get; }
    public string Harness => "GitHub Copilot";
    internal CopilotSdkEmptyBinding(string sessionId, string workspace, string? modelProvider)
    { SessionId = sessionId; WorkingDirectory = workspace; ModelProvider = modelProvider; }
    public override string ToString() => "Observed empty Copilot SDK binding (private identity)";
}

internal interface IEmptyCopilotRuntime
{
    Task StartAsync(CancellationToken ct);
    Task<string> CreateAsync(SessionConfig config, CancellationToken ct);
    Task<EmptyCopilotFacts> ReadAsync(string sessionId, CancellationToken ct);
    Task DetachAsync(CancellationToken ct);
    Task DeleteAsync(string sessionId, CancellationToken ct);
    Task StopAsync(CancellationToken ct);
    Task StartMindBridgeAsync(McpStdioServerConfig config, CancellationToken ct);
    Task<(bool Running, string[] Tools)> ReadMindBridgeAsync(CancellationToken ct);
    Task StopMindBridgeAsync(CancellationToken ct);
}

internal sealed record EmptyCopilotFacts(string? MetadataSessionId, string? MetadataWorkspace, string? MetadataGitRoot,
    bool? Remote, string? StartSessionId, string? StartWorkspace, string? StartGitRoot,
    string? Producer, string? ModelProvider, bool? AlreadyInUse, int TotalEvents, int StartEvents, bool MetadataReported)
{
    internal bool Empty => TotalEvents == 1 && StartEvents == 1;
}
