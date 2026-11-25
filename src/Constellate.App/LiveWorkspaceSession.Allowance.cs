using Constellate.Budget;
using Constellate.Contracts;

namespace Constellate.App;

internal sealed record AllowanceReport(BudgetReading Reading, ClaudeUsageResult? Claude = null, CodexUsageResult? Codex = null,
    bool ConfigurationNeeded = false);
internal sealed record AllowanceSnapshot(BudgetReading? Reading, bool Pending, bool Cancelled, AllowanceReport? Report = null);

public sealed partial class LiveWorkspaceSession
{
    private sealed class SourceAllowance
    {
        internal Task<BudgetReading>? Task;
        internal AllowanceReport? Report;
        internal bool Cancelled;
    }
    private readonly Dictionary<HarnessId, SourceAllowance> sourceAllowances = new()
    { [HarnessId.Copilot] = new(), [HarnessId.ClaudeCode] = new(), [HarnessId.Codex] = new() };
    private Func<HarnessId, string, CancellationToken, Task<AllowanceReport>> accountAllowanceReader = null!;
    private string allowanceStateRoot = null!;
    internal AllowanceSnapshot Allowance => AllowanceFor(HarnessId.Copilot);
    internal AllowanceSnapshot AllowanceFor(HarnessId source)
    {
        lock (sync)
        { var state = sourceAllowances[source]; return new(state.Report?.Reading, state.Task is { IsCompleted: false }, state.Cancelled, state.Report); }
    }

    private void InitializeAllowance(LiveWorkspaceOptions options, Func<string, CancellationToken, Task<BudgetReading>>? legacy,
        Func<HarnessId, string, CancellationToken, Task<AllowanceReport>>? controlled)
    {
        allowanceStateRoot = options.AllowanceStateRoot ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Constellate", "allowance");
        var claude = options.ClaudeAllowanceExecutablePath ?? options.ClaudeExecutablePath;
        var codex = options.CodexAllowanceExecutablePath;
        var reader = controlled ?? Read;
        accountAllowanceReader = options.BitdeerRoute is null ? reader : (source, directory, ct) =>
            source == HarnessId.ClaudeCode
                ? Task.FromResult(new AllowanceReport(new(DateTimeOffset.UtcNow, [], "Configured Bitdeer route · allowance not reported", Available: false)))
                : reader(source, directory, ct);
        async Task<AllowanceReport> Read(HarnessId source, string directory, CancellationToken ct)
        {
            if (source == HarnessId.Copilot) return new(await (legacy ?? StrictCopilotQuotaReader.ReadOwnedAsync)(directory, ct).ConfigureAwait(false));
            var executable = source == HarnessId.ClaudeCode ? claude : codex;
            if (!NativeExecutable(executable)) return new(new(DateTimeOffset.UtcNow, [], HarnessPresentation.Name(source), Available: false), ConfigurationNeeded: true);
            if (source == HarnessId.ClaudeCode)
            { var report = await ClaudeUsageReader.ReadOwnedAsync(executable!, directory, ct: ct).ConfigureAwait(false); return new(report.Reading, Claude: report); }
            var result = await CodexUsageReader.ReadOwnedAsync(executable!, directory, ct).ConfigureAwait(false);
            return new(result.Reading, Codex: result);
        }
    }

    private static bool NativeExecutable(string? path) => path is not null && Path.IsPathFullyQualified(path) && File.Exists(path) &&
        Path.GetExtension(path).ToLowerInvariant() is not (".cmd" or ".bat" or ".ps1") &&
        (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == 0;

    internal Task<BudgetReading> RefreshAllowanceAsync(CancellationToken ct = default) => RefreshAllowanceAsync(HarnessId.Copilot, ct);
    internal Task<BudgetReading> RefreshAllowanceAsync(HarnessId source, CancellationToken ct = default)
    {
        TaskCompletionSource<BudgetReading> start; SourceAllowance state;
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (!sourceAllowances.TryGetValue(source, out state!)) throw new ArgumentException("Unknown account allowance source.", nameof(source));
            if (state.Task is { IsCompleted: false }) return state.Task;
            ct.ThrowIfCancellationRequested();
            start = new(TaskCreationOptions.RunContinuationsAsynchronously);
            state.Report = null; state.Cancelled = false; state.Task = start.Task;
        }
        _ = Task.Run(() => CompleteAllowanceAsync(source, state, start, ct));
        return start.Task;
    }

    private Task<BudgetReading>[] AllowanceTasks()
    { lock (sync) return sourceAllowances.Values.Select(state => state.Task).OfType<Task<BudgetReading>>().ToArray(); }

    private async Task CompleteAllowanceAsync(HarnessId source, SourceAllowance state, TaskCompletionSource<BudgetReading> completion, CancellationToken ct)
    {
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            var root = source == HarnessId.Codex ? allowanceStateRoot : RunDirectory;
            if (!Path.IsPathFullyQualified(root)) throw new IOException("A private absolute allowance root is required.");
            LiveWorkspaceOptions.RequireRealDirectory(root, allowMissing: true);
            if (source == HarnessId.Codex)
                for (var ancestor = new DirectoryInfo(root); ancestor is not null; ancestor = ancestor.Parent)
                    if (File.Exists(Path.Combine(ancestor.FullName, ".git")) || Directory.Exists(Path.Combine(ancestor.FullName, ".git")))
                        throw new IOException("Codex allowance state requires a private root outside Git.");
            var directory = Path.Combine(root, "allowance-" + Guid.NewGuid().ToString("N"));
            if (Path.Exists(directory)) throw new IOException("The fresh allowance path already exists.");
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(directory);
            else Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            LiveWorkspaceOptions.RequireRealDirectory(directory); cancellation.Token.ThrowIfCancellationRequested();
            var report = await accountAllowanceReader(source, directory, cancellation.Token).ConfigureAwait(false);
            cancellation.Token.ThrowIfCancellationRequested();
            report = Freeze(report);
            lock (sync)
            {
                if (closed) throw new OperationCanceledException(baselineLifetime.Token);
                cancellation.Token.ThrowIfCancellationRequested(); state.Report = report;
            }
            completion.TrySetResult(report.Reading);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested || baselineLifetime.IsCancellationRequested || Volatile.Read(ref closed))
        { lock (sync) state.Cancelled = true; completion.TrySetCanceled(ct.IsCancellationRequested ? ct : baselineLifetime.Token); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            var unavailable = new BudgetReading(DateTimeOffset.UtcNow, [], HarnessPresentation.Name(source), Available: false);
            lock (sync)
            {
                if (closed || ct.IsCancellationRequested || baselineLifetime.IsCancellationRequested)
                {
                    state.Cancelled = true;
                    completion.TrySetCanceled(ct.IsCancellationRequested ? ct : baselineLifetime.Token);
                    return;
                }
                state.Report = new(unavailable);
                completion.TrySetResult(unavailable);
            }
        }
        catch (Exception error) { completion.TrySetException(error); }
    }

    private static AllowanceReport Freeze(AllowanceReport report)
    {
        var reading = report.Reading with { Windows = Array.AsReadOnly(report.Reading.Windows.ToArray()) };
        var codex = report.Codex;
        if (codex is not null)
            codex = codex with { Reading = reading,
                Buckets = codex.Buckets is null ? null : new System.Collections.ObjectModel.ReadOnlyDictionary<string, CodexAllowanceBucket>(
                    codex.Buckets.ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal)),
                ResetCredits = codex.ResetCredits is null ? null : codex.ResetCredits with
                { Credits = codex.ResetCredits.Credits is null ? null : Array.AsReadOnly(codex.ResetCredits.Credits.ToArray()) } };
        return report with { Reading = reading, Claude = report.Claude is null ? null : report.Claude with { Reading = reading }, Codex = codex };
    }
}
