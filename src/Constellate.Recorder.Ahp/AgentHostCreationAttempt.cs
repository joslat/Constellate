using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Constellate.Recorder.Ahp;

public sealed record AgentHostCreationStatus(bool Attempted, bool Acknowledged, bool Rejected,
    bool WasUncertain, bool CleanupAuthorityClaimed, bool Closed);

/// <summary>An in-process capability for one original request; cannot be constructed or imported by callers.</summary>
public sealed class AgentHostCreationAttempt
{
    private readonly object sync = new();
    private readonly string endpointFingerprint;
    private Task<JsonElement>? response;
    private Task<JsonElement>? closeResponse;
    private object? closeOwner;
    private object? cleanupOwner;
    private bool attempted, acknowledged, rejected, uncertain, closed;
    public Guid TicketId { get; } = Guid.NewGuid();
    internal string Resource { get; } = "ahp-session:/" + Guid.NewGuid().ToString("D");
    internal string Session { get; } = "copilot-ahp:" + Guid.NewGuid().ToString("D");
    internal string WorkingDirectory { get; }
    internal string Provider { get; }

    internal AgentHostCreationAttempt(AgentHostEndpoint endpoint, string directory, string provider)
    { endpointFingerprint = Fingerprint(endpoint); WorkingDirectory = directory; Provider = provider; }

    public AgentHostCreationStatus Status
    {
        get
        {
            lock (sync)
            {
                RefreshResponse();
                return new(attempted, acknowledged, rejected, uncertain, cleanupOwner is not null, closed);
            }
        }
    }

    internal void SetResponse(Task<JsonElement> value) { lock (sync) response = value; }
    internal Task<JsonElement>? Response { get { lock (sync) return response; } }
    internal Task<JsonElement>? CloseResponse(object owner) { lock (sync) return ReferenceEquals(closeOwner, owner) ? closeResponse : null; }
    internal void SetCloseResponse(object owner, Task<JsonElement> value)
    { lock (sync) { closeOwner = owner; closeResponse = value; } }
    internal void MarkAttempted() { lock (sync) attempted = true; }
    internal void MarkUncertain() { lock (sync) uncertain = true; }
    internal bool Matches(AgentHostEndpoint endpoint) => endpointFingerprint == Fingerprint(endpoint);
    internal bool TryClaim(object owner, bool validatedRecovery)
    {
        lock (sync)
        {
            RefreshResponse();
            if (rejected || closed || cleanupOwner is not null || !attempted || !acknowledged && !validatedRecovery ||
                validatedRecovery && response?.IsCompleted != true) return false;
            cleanupOwner = owner;
            return true;
        }
    }
    internal void MarkClosed(object owner)
    {
        lock (sync)
        {
            RefreshResponse();
            if (closed) return;
            if (!ReferenceEquals(cleanupOwner, owner)) throw new InvalidOperationException("Cleanup belongs to another owned handle.");
            closed = true;
        }
    }
    internal void ReleaseUnclosedClaim(object owner)
    {
        lock (sync)
        {
            RefreshResponse();
            if (!closed && ReferenceEquals(cleanupOwner, owner)) { cleanupOwner = null; uncertain = true; }
        }
    }
    private void RefreshResponse()
    {
        if (closeResponse?.IsCompletedSuccessfully == true && closeResponse.Result.ValueKind == JsonValueKind.Null) closed = true;
        if (response?.IsCompletedSuccessfully == true)
        {
            if (response.Result.ValueKind == JsonValueKind.Null) acknowledged = true;
            else uncertain = true;
        }
        else if (response?.IsFaulted == true)
        {
            if (AgentHostRpcConnection.IsRemoteRejection(response.Exception?.InnerException)) rejected = true;
            else uncertain = true;
        }
    }
    private static string Fingerprint(AgentHostEndpoint endpoint) => Convert.ToHexStringLower(SHA256.HashData(
        Encoding.UTF8.GetBytes(endpoint.Identity + "\0" + endpoint.Path + "\0" + endpoint.ConnectionToken)));
    public override string ToString() => "Opaque original AHP creation attempt (private capability)";
}

public sealed record AgentHostTestSessionLimits
{
    public TimeSpan CreationTimeout { get; init; } = TimeSpan.FromSeconds(60);
    public TimeSpan OperationTimeout { get; init; } = TimeSpan.FromSeconds(8);
    public TimeSpan ShutdownTimeout { get; init; } = TimeSpan.FromSeconds(8);
    internal void Validate()
    {
        foreach (var value in new[] { CreationTimeout, OperationTimeout, ShutdownTimeout })
            if (value <= TimeSpan.Zero || value > TimeSpan.FromMinutes(2))
                throw new ArgumentOutOfRangeException(nameof(value), "Test-session deadlines must be positive and at most two minutes.");
    }
}
