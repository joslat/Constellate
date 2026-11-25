using Neo4j.Driver;

namespace Constellate.Memory;

internal static class MemorySchemaStartup
{
    internal static async Task RunAsync(Func<CancellationToken, Task> inspectCompatibility,
        Func<CancellationToken, Task> bootstrap, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await inspectCompatibility(ct).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        try { await bootstrap(ct).ConfigureAwait(false); }
        catch (TransientException error) when (error.Code == "Neo.TransientError.Transaction.Outdated")
        {
            // Only the audited AgentMemory 2.3.1 bootstrap is replayable here: additive schema,
            // guarded migrations and fresh missing-key backfills, with no extensions enabled.
            // Reaudit on package/options changes. Never wrap manifest, indexing, model or ledger work.
            ct.ThrowIfCancellationRequested();
            await inspectCompatibility(ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            await bootstrap(ct).ConfigureAwait(false); // One retry; a second rejection propagates.
        }
        ct.ThrowIfCancellationRequested();
        // A newer incompatible manifest/profile must stop publication even after successful recovery.
        await inspectCompatibility(ct).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
    }
}