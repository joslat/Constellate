using AgentMemory.Neo4j.Infrastructure;
using Neo4j.Driver;

namespace Constellate.Memory;

// The component joins these original operations before closing; the caller retains driver ownership.
internal sealed class BorrowedDriverTransactions(IDriver driver) : INeo4jTransactionRunner
{
    public Task<T> ReadAsync<T>(Func<IAsyncQueryRunner, Task<T>> work, CancellationToken cancellationToken = default) =>
        ExecuteAsync(work, false, cancellationToken);
    public Task<T> WriteAsync<T>(Func<IAsyncQueryRunner, Task<T>> work, CancellationToken cancellationToken = default) =>
        ExecuteAsync(work, true, cancellationToken);
    public async Task ReadAsync(Func<IAsyncQueryRunner, Task> work, CancellationToken cancellationToken = default) =>
        await ReadAsync(async runner => { await work(runner).ConfigureAwait(false); return true; }, cancellationToken).ConfigureAwait(false);
    public async Task WriteAsync(Func<IAsyncQueryRunner, Task> work, CancellationToken cancellationToken = default) =>
        await WriteAsync(async runner => { await work(runner).ConfigureAwait(false); return true; }, cancellationToken).ConfigureAwait(false);

    private async Task<T> ExecuteAsync<T>(Func<IAsyncQueryRunner, Task<T>> work, bool write, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await using var session = driver.AsyncSession(o => o.WithDatabase("neo4j"));
        // An explicit transaction avoids the managed driver's implicit callback retries after uncertain writes.
        await using var transaction = await session.BeginTransactionAsync(o => o.WithTimeout(TimeSpan.FromSeconds(30))).ConfigureAwait(false);
        var result = await work(transaction).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        if (write) await transaction.CommitAsync().ConfigureAwait(false);
        else await transaction.RollbackAsync().ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        return result;
    }
}
