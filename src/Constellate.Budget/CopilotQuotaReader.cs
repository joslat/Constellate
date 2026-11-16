using GitHub.Copilot;
using GitHub.Copilot.Rpc;

// account.getQuota is experimental in the pinned SDK1.0.31/runtime1.0.109 pair.
#pragma warning disable GHCP001

namespace Constellate.Budget;

/// <summary>Reads account allowance on a caller-owned, already started SDK client; creates no session.</summary>
public sealed class CopilotQuotaReader(CopilotClient client, TimeProvider? timeProvider = null)
{
    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;

    public async Task<BudgetReading> ReadAsync(CancellationToken ct = default)
    {
        try
        {
            var response = await client.Rpc.Account.GetQuotaAsync(cancellationToken: ct);
            return FromReported(response, clock.GetUtcNow());
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // Diagnostics from a native process may contain account data. Keep only availability.
            return new(clock.GetUtcNow(), [], Available: false);
        }
    }

    public static BudgetReading FromReported(AccountGetQuotaResult result, DateTimeOffset readAt)
    {
        var windows = result.QuotaSnapshots.Select(pair => new BudgetWindow(pair.Key,
            pair.Value.EntitlementRequests, pair.Value.UsedRequests, pair.Value.RemainingPercentage,
            pair.Value.ResetDate, pair.Value.IsUnlimitedEntitlement, pair.Value.Overage,
            pair.Value.OverageAllowedWithExhaustedQuota, pair.Value.UsageAllowedWithExhaustedQuota)).ToArray();
        // The SDK DTO supplies defaults for omitted wire fields. It cannot prove their presence
        // or current-account continuity, so these typed diagnostic values cannot drive a gauge.
        return new(readAt, Array.AsReadOnly(windows), FieldPresenceVerified: false, AccountScope: null);
    }
}
