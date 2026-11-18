using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>One explicit workspace entry; null count clears this kind, independently of vendor usage.</summary>
public sealed record ClaudeResetBalanceInput(string Kind, long? Count, string Expiry, DateTimeOffset? ExpiresAt);

/// <summary>An immutable captured action. Retain this object when the write acknowledgement is uncertain.</summary>
public sealed class ClaudeResetBalanceAttempt
{
    internal SceneEvent Event { get; }
    public ClaudeResetBalanceInput Input { get; }
    public DateTimeOffset EnteredAt => Event.At;
    public string SourceId => Event.SourceId;

    internal ClaudeResetBalanceAttempt(SceneEvent observed, ClaudeResetBalanceInput input)
    { Event = observed; Input = input; }
}

/// <summary>Application-only entry API. Deliberately absent from HTTP routes and MCP tools.</summary>
public sealed class EnteredResetBalanceService
{
    private readonly IMindStore store;
    private readonly string workspace;
    internal const string Owner = "constellate-reset-balances";

    public EnteredResetBalanceService(IMindStore store, string workspace)
    {
        ArgumentNullException.ThrowIfNull(store);
        SceneEventValidation.Identifier(workspace);
        this.store = store; this.workspace = workspace;
    }

    /// <summary>Capture and validate only. Calling this method does not write to the ledger.</summary>
    public ClaudeResetBalanceAttempt Capture(ClaudeResetBalanceInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var at = DateTimeOffset.UtcNow;
        var observed = new SceneEvent(0, MindDispatcher.StableIdentity("reset-balance", workspace, Guid.NewGuid().ToString("N")),
            at, workspace, null, HarnessId.ClaudeCode, SceneKind.SettingsChanged, Observed.Observed,
            JsonSerializer.SerializeToElement(new { resetBalanceProtocol = "claude-user-reset-v1", ResetBalance = new
                { kind = input.Kind, count = input.Count, expiry = input.Expiry, expiresAt = input.ExpiresAt, basis = "user-entered", enteredAt = at } }));
        SceneEventValidation.ValidatePayload(observed);
        return new(observed, input);
    }

    /// <summary>Retries use the original capture, including its identity, exact fields and timestamp.</summary>
    public Task<RecordedEvent> SaveAsync(ClaudeResetBalanceAttempt attempt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        ct.ThrowIfCancellationRequested();
        if (attempt.Event.Workspace != workspace)
            throw new MindStoreException(MindStoreError.Forbidden, "Entry belongs to another workspace.");
        return store.RecordAsync(attempt.Event, new(workspace, null, HarnessId.ClaudeCode, Owner, Observed.Observed,
            EventCapabilities.EnteredResetBalances | EventCapabilities.HostIdentity), ct);
    }
}
