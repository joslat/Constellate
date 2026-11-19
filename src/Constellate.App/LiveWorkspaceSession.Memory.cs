using Constellate.Memory;
using Constellate.Mind.Host;
using Microsoft.Extensions.AI;

namespace Constellate.App;

public enum MemorySearchState { Off, Idle, Pending, Completed, Waiting, Unavailable, Cancelled }
public sealed record MemorySearchSnapshot(MemorySearchState State, string? Question,
    HostMemoryStatus? QueryStatus, IReadOnlyList<MemoryMatch>? Matches, MemoryFailure? Failure);

public sealed partial class LiveWorkspaceSession
{
    private IEmbeddingGenerator<string, Embedding<float>>? memoryEmbeddings;
    private readonly List<Task> memoryTasks = [];
    private MemorySearchSnapshot memorySearch = new(MemorySearchState.Off, null, null, null, null);
    private long memoryGeneration;

    public MemorySearchSnapshot MemorySearch { get { lock (sync) return memorySearch; } }
    public HostMemoryStatus? MemoryIndexStatus => host?.Memory?.Snapshot();
    public bool MemoryEnabled => !Volatile.Read(ref closed) && memoryEmbeddings is not null;

    private HostMemoryOptions? ConfigureMemory(LiveWorkspaceOptions options,
        Func<Uri, IEmbeddingGenerator<string, Embedding<float>>>? factory)
    {
        if (options.MemoryOllamaEndpoint is not { } endpoint) return null;
        memoryEmbeddings = factory is null ? new OllamaMemoryEmbeddings(endpoint) : factory(endpoint);
        if (memoryEmbeddings is null) throw new InvalidOperationException("The owned memory generator was not created.");
        memorySearch = new(MemorySearchState.Idle, null, null, null, null);
        return new(process!.Driver, EmbeddingProfile.LocalBgeM3, memoryEmbeddings);
    }

    /// <summary>UI-serialized admission; retains the exact question before beginning off-dispatcher work.</summary>
    public Task<MemorySearchSnapshot> SearchMemoryAsync(string exactQuestion, CancellationToken ct = default) =>
        StartMemoryAsync(exactQuestion, false, ct);
    public Task<MemorySearchSnapshot> RetryMemoryIndexAsync(CancellationToken ct = default) =>
        StartMemoryAsync(null, true, ct);

    private Task<MemorySearchSnapshot> StartMemoryAsync(string? question, bool retry, CancellationToken caller)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (host?.Memory is not { } backend || !Controller.IsConnected || !Controller.FollowingLive || !Controller.FeedAvailable)
                throw new InvalidOperationException("Recorded-turn search requires the owned current live workspace.");
            if (memorySearch.State == MemorySearchState.Pending) throw new InvalidOperationException("The original memory operation is still pending.");
            caller.ThrowIfCancellationRequested();
            var generation = ++memoryGeneration;
            var navigation = Controller.NavigationVersion;
            memorySearch = new(MemorySearchState.Pending, question, null, null, null);
            var admitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var original = Task.Run(async () =>
            {
                await admitted.Task.ConfigureAwait(false);
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(caller, baselineLifetime.Token);
                try
                {
                    linked.Token.ThrowIfCancellationRequested();
                    MemorySearchSnapshot result;
                    if (retry)
                    {
                        var status = await backend.RetryAsync(linked.Token).ConfigureAwait(false);
                        result = new(status.State == HostMemoryState.Failed ? MemorySearchState.Unavailable : MemorySearchState.Idle,
                            null, status, null, status.Failure);
                    }
                    else
                    {
                        var response = await backend.SearchAsync(question!, ct: linked.Token).ConfigureAwait(false);
                        var failure = response.Failure ?? response.Status.Failure;
                        result = new(response.Matches is not null ? MemorySearchState.Completed : failure is not null
                                ? MemorySearchState.Unavailable : MemorySearchState.Waiting,
                            question, response.Status, response.Matches is null ? null : Array.AsReadOnly(response.Matches.ToArray()), failure);
                    }
                    lock (sync)
                    {
                        linked.Token.ThrowIfCancellationRequested();
                        if (closed || generation != memoryGeneration) throw new OperationCanceledException(linked.Token);
                        // Explicit navigation invalidates only this pending display. Automatic feed updates do not.
                        if (Controller.NavigationVersion != navigation)
                            result = new(MemorySearchState.Cancelled, question, result.QueryStatus, null, null);
                        memorySearch = result; return result;
                    }
                }
                catch
                {
                    lock (sync)
                        if (!closed && generation == memoryGeneration)
                            memorySearch = new(linked.IsCancellationRequested ? MemorySearchState.Cancelled : MemorySearchState.Unavailable,
                                question, null, null, linked.IsCancellationRequested ? null : MemoryFailure.Unavailable);
                    linked.Token.ThrowIfCancellationRequested(); throw;
                }
            });
            memoryTasks.RemoveAll(task => task.IsCompleted); memoryTasks.Add(original); admitted.SetResult();
            return original;
        }
    }

    private Task[] MemoryTasks() { lock (sync) return memoryTasks.ToArray(); }
}
