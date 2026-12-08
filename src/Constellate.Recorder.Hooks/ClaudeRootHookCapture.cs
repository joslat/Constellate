using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>One owned pump over sealed private candidates. Only validated root callbacks reach the trusted parent sink.</summary>
internal sealed class ClaudeRootHookCapture : IAsyncDisposable
{
    private readonly ClaudeRootHookPlan plan;
    private readonly StandardCliBinding binding;
    private readonly Func<string?> nativeRoot;
    private readonly ClaudeEventSink sink;
    private readonly CliEventRecorder recorder;
    private readonly List<ClaudeRootHookRow> admitted = [];
    private readonly List<RecordedEvent> confirmed = [];
    private readonly Dictionary<string, int> proofs = new(StringComparer.Ordinal);
    private readonly object sync = new();
    private readonly Task original;
    private Task? admission;
    private Task<bool>? completion;
    private int stopping, unavailable;
    internal ClaudeRootHookCapture(ClaudeRootHookPlan plan, StandardCliBinding binding, Func<string?> nativeRoot,
        ClaudeEventSink sink, string privateRun)
    {
        this.plan = plan; this.binding = binding; this.nativeRoot = nativeRoot; this.sink = sink;
        var root = Path.Combine(privateRun, "root-hook-observations"); ClaudeSubagentHookFiles.CreateDirectory(root);
        recorder = new(root, plan.Configuration.Run, binding, SendAsync, TimeSpan.FromSeconds(10));
        original = Task.Run(PumpAsync);
    }
    internal IReadOnlyList<RecordedEvent>? Snapshot()
    { if (nativeRoot() is null) return null; lock (sync) return Array.AsReadOnly(confirmed.ToArray()); }
    private async Task PumpAsync()
    {
        try
        {
            while (true)
            {
                var last = Volatile.Read(ref stopping) != 0;
                var rows = await plan.ReadAsync(); ClaudeRootHookFiles.RequirePrefix(admitted, rows);
                if (nativeRoot() is { } root)
                {
                    for (var index = admitted.Count; index < rows.Count; index++)
                    {
                        var row = rows[index];
                        var observation = ClaudeRootHookObservation.Create(row.Original, plan.Configuration.Checkout, root,
                            binding, plan.Configuration.Run, row.Value.Ordinal, row.Value.ReceivedAt);
                        admitted.Add(row); proofs.Add(observation.SourceId, admitted.Count);
                        _ = await recorder.RetainFrameAsync(row.Original, row.Value.Ordinal, row.Value.ReceivedAt);
                        var saved = await recorder.RecordAsync(observation, ProjectionDisposition.RawOnly);
                        await RequireProofAsync(admitted.Count);
                        lock (sync) confirmed.Add(saved);
                    }
                }
                else if (last && rows.Count != 0) throw ClaudeRootHookObservation.Invalid();
                if (last) return;
                await Task.Delay(100);
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException)
        { Interlocked.Exchange(ref unavailable, 1); }
    }
    private async Task RequireProofAsync(int count)
    {
        if (Volatile.Read(ref unavailable) != 0) throw ClaudeRootHookObservation.Invalid();
        var rows = await plan.ReadAsync();
        ClaudeRootHookFiles.RequirePrefix(admitted.Take(count).ToArray(), rows);
    }
    private async Task<RecordedEvent> SendAsync(SceneEvent value, CancellationToken _)
    {
        if (!proofs.TryGetValue(value.SourceId, out var count)) throw ClaudeRootHookObservation.Invalid();
        await RequireProofAsync(count);
        var saved = await sink(value, CancellationToken.None);
        await RequireProofAsync(count);
        return saved;
    }
    /// <summary>Closes helper admission once. A helper inside its two-file candidate commit holds the capture lock,
    /// so this returns only after that commit is whole; later helpers see the marker and write nothing.</summary>
    internal Task CloseAdmissionAsync()
    { lock (sync) return admission ??= Task.Run(plan.CloseAdmissionAsync); }
    internal Task<bool> CompleteAsync()
    { lock (sync) return completion ??= Task.Run(CompleteCoreAsync); }
    private async Task<bool> CompleteCoreAsync()
    {
        try { await CloseAdmissionAsync(); }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException)
        { Interlocked.Exchange(ref unavailable, 1); }
        finally { Interlocked.Exchange(ref stopping, 1); }
        try { await original; }
        finally { await recorder.DisposeAsync(); } // Includes exact admitted sink originals, even after a caller timeout.
        return Volatile.Read(ref unavailable) == 0;
    }
    public async ValueTask DisposeAsync() { _ = await CompleteAsync(); }
}
