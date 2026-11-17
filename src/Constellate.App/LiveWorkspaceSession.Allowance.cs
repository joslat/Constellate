using Constellate.Budget;

namespace Constellate.App;

internal sealed record AllowanceSnapshot(BudgetReading? Reading, bool Pending, bool Cancelled);

public sealed partial class LiveWorkspaceSession
{
    private readonly Func<string, CancellationToken, Task<BudgetReading>> allowanceReader;
    private Task<BudgetReading>? allowanceTask;
    private BudgetReading? allowanceReading;
    private bool allowanceCancelled;
    internal AllowanceSnapshot Allowance
    { get { lock (sync) return new(allowanceReading, allowanceTask is { IsCompleted: false }, allowanceCancelled); } }

    // Trusted local action only. Neither state directories nor SDK/control objects cross this boundary.
    internal Task<BudgetReading> RefreshAllowanceAsync(CancellationToken ct = default)
    {
        TaskCompletionSource<BudgetReading> start;
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (Harness != Constellate.Contracts.HarnessId.Copilot) throw new InvalidOperationException("This account allowance reader belongs to GitHub Copilot.");
            if (allowanceTask is { IsCompleted: false }) return allowanceTask;
            ct.ThrowIfCancellationRequested();
            start = new(TaskCreationOptions.RunContinuationsAsynchronously);
            allowanceReading = null; allowanceCancelled = false; allowanceTask = start.Task;
        }
        // The adapter's own awaits must begin off dispatcher; caller ConfigureAwait cannot prevent its context capture.
        // Do not schedule with ct: even a newly cancelled request must run and settle the published original task.
        _ = Task.Run(() => CompleteAllowanceAsync(start, ct));
        return start.Task;
    }

    private async Task CompleteAllowanceAsync(TaskCompletionSource<BudgetReading> completion, CancellationToken ct)
    {
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            LiveWorkspaceOptions.RequireRealDirectory(RunDirectory);
            var directory = Path.Combine(RunDirectory, "allowance-" + Guid.NewGuid().ToString("N"));
            if (Path.Exists(directory)) throw new IOException("The fresh allowance path already exists.");
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(directory);
            else Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            LiveWorkspaceOptions.RequireRealDirectory(directory);
            cancellation.Token.ThrowIfCancellationRequested();
            var reading = await allowanceReader(directory, cancellation.Token).ConfigureAwait(false);
            // Keep a private immutable copy of the source observation, independently of display time.
            reading = reading with { Windows = Array.AsReadOnly(reading.Windows.ToArray()) };
            lock (sync) allowanceReading = reading;
            completion.TrySetResult(reading);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested || baselineLifetime.IsCancellationRequested)
        {
            lock (sync) allowanceCancelled = true;
            completion.TrySetCanceled(ct.IsCancellationRequested ? ct : baselineLifetime.Token);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            var unavailable = new BudgetReading(DateTimeOffset.UtcNow, [], Available: false);
            lock (sync) allowanceReading = unavailable;
            completion.TrySetResult(unavailable);
        }
        catch (Exception error) { completion.TrySetException(error); }
    }
}
