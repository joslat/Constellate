using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using GitHub.Copilot;

[assembly: InternalsVisibleTo("Constellate.Budget.Tests")]

namespace Constellate.Budget;

/// <summary>Experimental strict quota ingestion from an SDK-owned runtime; no session or model API.</summary>
public static class StrictCopilotQuotaReader
{
    /// <summary>The application supplies an absolute private state directory. No configuration is overwritten.</summary>
    public static async Task<BudgetReading> ReadOwnedAsync(string stateDirectory, CancellationToken ct = default)
    {
        if (!Path.IsPathFullyQualified(stateDirectory)) throw new ArgumentException("An absolute private state directory is required.", nameof(stateDirectory));
        ct.ThrowIfCancellationRequested();
        try
        {
            return await ReadOwnedAsync(new SdkQuotaRuntime(stateDirectory), TimeProvider.System, ct);
        }
        catch (Exception error) when (ct.IsCancellationRequested && error is not OutOfMemoryException)
        { throw new OperationCanceledException(ct); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // State-directory access and SDK construction have the same private failure contract.
            return new(TimeProvider.System.GetUtcNow(), [], QuotaJson.Source, Available: false);
        }
    }

    internal static async Task<BudgetReading> ReadOwnedAsync(QuotaRuntimeOwner owner, TimeProvider clock,
        CancellationToken ct, TimeSpan? deadline = null)
    {
        try
        {
            await using (owner)
            {
                using var bounded = CancellationTokenSource.CreateLinkedTokenSource(ct);
                bounded.CancelAfter(deadline ?? TimeSpan.FromSeconds(10));
                await owner.StartAsync(bounded.Token);
                return await QuotaWire.ReadAsync(owner.Port, owner.Token, clock, bounded.Token);
            }
        }
        catch (Exception error) when (ct.IsCancellationRequested && error is not OutOfMemoryException)
        { throw new OperationCanceledException(ct); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // Neither native diagnostics nor JSON source/error content crosses this boundary.
            return new(clock.GetUtcNow(), [], QuotaJson.Source, Available: false);
        }
    }
}

internal abstract class QuotaRuntimeOwner : IAsyncDisposable
{
    public abstract int Port { get; }
    public abstract string Token { get; }
    public abstract Task StartAsync(CancellationToken ct);
    public abstract ValueTask DisposeAsync();
}

internal sealed class SdkQuotaRuntime : QuotaRuntimeOwner
{
    private readonly CopilotClient client;
    public override string Token { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public override int Port => client.RuntimePort ?? throw new InvalidOperationException("Owned quota runtime did not expose its port.");

    public SdkQuotaRuntime(string stateDirectory)
    {
        // In the app's process the run log never writes this token, whoever passes it (docs/cross-platform/diagnostics.md).
        Constellate.Shared.RunLog.Redact(Token);
        Directory.CreateDirectory(stateDirectory);
        client = new(new CopilotClientOptions
        {
            Connection = RuntimeConnection.ForTcp(port: 0, connectionToken: Token),
            BaseDirectory = stateDirectory, WorkingDirectory = stateDirectory,
            UseLoggedInUser = true, LogLevel = CopilotLogLevel.None
        });
    }
    public override Task StartAsync(CancellationToken ct) => client.StartAsync(ct);
    public override ValueTask DisposeAsync() => client.DisposeAsync();
}
