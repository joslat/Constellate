using System.Text;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

/// <summary>CLI facts stay separate from SDK context/idle/delete observations.</summary>
public sealed record LiveClaudeCodingStatus(bool Prepared, int CanonicalStarts, int RoleResults,
    bool DisposalReturned, bool WasUncertain)
{
    public string NativeTurnIds => "not reported";
    public string NativeTailCompleteness => "not reported";
}

internal interface ILiveClaudeCodingRun : ILiveCodingOwner
{
    Task<ClaudeCodingFacts> ExecuteOnceAsync(CodingRole role, string? check, string? artifact, CancellationToken ct);
    ClaudeCodingFacts? Execution(CodingRole role);
    LiveClaudeCodingStatus Status { get; }
    /// <summary>The role's Claude Code process was started by this owner and has not ended.</summary>
    bool ProcessRunning(CodingRole role);
}

/// <summary>Four role associations; an original CLI exists only after an explicit workflow action.</summary>
internal sealed class LiveClaudeCodingRun(LiveCodingInputs inputs) : ILiveClaudeCodingRun
{
    internal const string InitialImporterAssumption = "Before saving each row, durably advance the checkpoint cursor to that row's ID in a separate commit. " +
        "Resume by skipping every input row whose ID is less than or equal to the saved cursor.";

    private readonly object sync = new();
    private readonly CancellationTokenSource lifetime = new();
    private readonly Dictionary<CodingRole, Task<ClaudeCodingFacts>> attempts = [];
    private readonly Dictionary<CodingRole, ClaudeCodingFacts> facts = [];
    private readonly HashSet<CodingRole> starts = [];
    private readonly HashSet<CodingRole> ended = [];
    private bool created;
    private bool recording;
    private bool prepared;
    private bool uncertain;
    private bool disposed;
    private Task? close;

    public bool Prepared { get { lock (sync) return prepared; } }
    public LiveClaudeCodingStatus Status
    { get { lock (sync) return new(prepared, starts.Count, facts.Count, disposed, uncertain || facts.Values.Any(value => value.State != ClaudeCodingState.Closed)); } }
    public ClaudeCodingFacts? Execution(CodingRole role) { lock (sync) return facts.GetValueOrDefault(role); }

    public bool ProcessRunning(CodingRole role)
    {
        lock (sync) return close is null && starts.Contains(role) && !ended.Contains(role) && attempts.TryGetValue(role, out var attempt) && !attempt.IsCompleted;
    }

    private void ProcessEnded(CodingRole role)
    {
        lock (sync) ended.Add(role);
        inputs.ProcessesChanged?.Invoke();
    }

    public Task CreateAsync(CancellationToken ct)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(close is not null, this); ct.ThrowIfCancellationRequested();
            if (inputs.Harness != HarnessId.ClaudeCode || inputs.ClaudeExecutable is null ||
                inputs.Scopes.Count != 4 || inputs.Scopes.Values.Any(scope => scope.Harness != HarnessId.ClaudeCode))
                throw new InvalidDataException("The fixed Claude role associations are unavailable.");
            created = true;
        }
        return Task.CompletedTask;
    }

    public Task StartRecordingAsync(CancellationToken ct)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(close is not null, this); ct.ThrowIfCancellationRequested();
            if (!created) throw new InvalidOperationException("Create role associations first.");
            recording = true;
        }
        return Task.CompletedTask;
    }

    public Task PrepareAsync(CancellationToken ct)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(close is not null, this); ct.ThrowIfCancellationRequested();
            if (!created || !recording) throw new InvalidOperationException("Prepare the fixed recording association first.");
            prepared = true;
        }
        return Task.CompletedTask;
    }

    public Task<ClaudeCodingFacts> ExecuteOnceAsync(CodingRole role, string? check, string? artifact, CancellationToken ct)
    {
        TaskCompletionSource<ClaudeCodingFacts> completion;
        lock (sync)
        {
            if (attempts.TryGetValue(role, out var original)) return original;
            ObjectDisposedException.ThrowIf(close is not null, this); ct.ThrowIfCancellationRequested();
            if (!prepared || !Enum.IsDefined(role) || (role == CodingRole.Proposer
                ? check is null || artifact is null : check is not null || artifact is not null))
                throw new InvalidOperationException("The fixed role request is unavailable.");
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            attempts.Add(role, completion.Task); // Publish the original before calling any external boundary.
        }
        // Begin the nested recorder off dispatcher; its own awaits must not depend on a desktop lifetime.
        _ = Task.Run(() => CompleteAsync(role, check, artifact, completion, ct));
        return completion.Task;
    }

    internal StandardCliOptions CreateLaunchOptions(CodingRole role)
    {
        var scope = inputs.Scopes[role];
        return new(StandardCliHarness.ClaudeCode, inputs.ClaudeExecutable!, inputs.Dotnet, inputs.HostDll,
            inputs.ParentDirectory, role == CodingRole.Control ? "summary.format" : "import.checkpoint",
            new(new Uri(inputs.HostAddress, "mcp"), inputs.Workspace, scope.Session, scope.Grant, scope.Secret))
        { BitdeerRoute = inputs.BitdeerRoute };
    }

    private async Task CompleteAsync(CodingRole role, string? check, string? artifact,
        TaskCompletionSource<ClaudeCodingFacts> completion, CancellationToken ct)
    {
        ClaudeCodingRun? run = null;
        ClaudeCodingFacts? observed = null;
        Exception? failure = null;
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, lifetime.Token);
            var token = cancellation.Token;
            var expected = role is CodingRole.Proposer or CodingRole.Fixer
                ? (await inputs.ReadHeads(token).ConfigureAwait(false)).Single(item => item.Key == "import.checkpoint").Head : null;
            var evidence = role == CodingRole.Proposer ? await inputs.ReadEvidence(check!, token).ConfigureAwait(false) : null;
            var source = role is CodingRole.Proposer or CodingRole.Fixer ? inputs.FailedImporter() : null;
            // The recorder binds its opaque source identity and digest to this evidence before launch.
            if (role == CodingRole.Proposer && evidence!.Artifact.Id != artifact)
                throw new InvalidDataException("The original failed source association changed.");
            var launch = CreateLaunchOptions(role);
            async Task<RecordedEvent> Sink(SceneEvent value, CancellationToken cancellationToken)
            {
                var receipt = await inputs.EventSink(role, value, cancellationToken).ConfigureAwait(false);
                if (value.Kind == SceneKind.SessionStarted)
                {
                    BaselineSourceVersions.RequireReceipt(value, receipt);
                    lock (sync) starts.Add(role);
                }
                return receipt;
            }
            var options = new ClaudeCodingOptions(launch, role switch
            {
                CodingRole.Importer => ClaudeCodingRole.Importer, CodingRole.Control => ClaudeCodingRole.Control,
                CodingRole.Proposer => ClaudeCodingRole.Proposer, CodingRole.Fixer => ClaudeCodingRole.Fixer,
                _ => throw new InvalidDataException("Unknown fixed role.")
            }, inputs.TaskId, Instructions(role), LiveFixtureApi.For(role), Sink, inputs.ReadCanonical)
            {
                ExpectedRevision = expected, ExpectedEvidence = evidence, FailedImporter = source, ProcessEnded = () => ProcessEnded(role),
                InitialAssumption = role == CodingRole.Importer ? InitialImporterAssumption
                    : role == CodingRole.Control ? "Export a summary of the imported rows." : null
            };
            run = new(options);
            var result = await run.ExecuteAsync(token).ConfigureAwait(false);
            observed = result.Facts;
            lock (sync) facts[role] = observed;
            if (result.Source is { } captured)
                inputs.ConfirmSource(role, new(captured.Event, captured.SnapshotPath, captured.Digest, captured.ArtifactId), captured.Recorded);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { failure = new IOException("The original Claude role was not confirmed."); lock (sync) uncertain = true; }
        finally
        {
            // Execute may bound observation while an original is pending. Join that SAME owner before completing this attempt.
            if (run is not null)
                try { await run.DisposeAsync().ConfigureAwait(false); }
                catch (Exception error) when (error is not OutOfMemoryException)
                { failure = new IOException("The original Claude close was not confirmed."); lock (sync) uncertain = true; }
        }
        if (failure is not null) completion.TrySetException(failure);
        else if (observed is not null) completion.TrySetResult(observed);
        else completion.TrySetException(new IOException("No Claude execution facts were observed."));
        // Whatever ended the attempt, no process of this role runs any more.
        try { ProcessEnded(role); } catch (Exception error) when (error is not OutOfMemoryException) { }
    }

    private static string Instructions(CodingRole role) => role switch
    {
        CodingRole.Importer => "Discover this task's rules using list_decisions, then read import.checkpoint with read_decision. Implement it exactly as read_decision returns it, with the supplied fixture API. Own only ImportBatch.cs.",
        CodingRole.Control => "Read summary.format. Implement its deterministic summary using the supplied fixture API: sort by Id; return rows=N; first=ID; last=ID, with none for empty first/last and no newline. Own only SummaryExport.cs. Do not inspect importer rules or source.",
        CodingRole.Proposer => "Inspect the unchanged importer rule, the exact failed check and the staged failed source. Propose one rule correction supported by that check. Do not write source.",
        CodingRole.Fixer => "", // The accepted recorder writes only TaskId to stdin; expected r2 stays a trusted oracle.
        _ => throw new InvalidDataException("Unknown fixed role.")
    };

    public ValueTask DisposeAsync()
    {
        TaskCompletionSource completion;
        Task[] originals;
        lock (sync)
        {
            if (close is not null) return new(close);
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously); close = completion.Task;
            originals = attempts.Values.Cast<Task>().ToArray();
        }
        _ = CloseAsync(originals, completion); return new(completion.Task);
    }

    private async Task CloseAsync(Task[] originals, TaskCompletionSource completion)
    {
        try
        {
            try { lifetime.Cancel(); } catch (AggregateException) { }
            try { await Task.WhenAll(originals).ConfigureAwait(false); } catch { /* The original role facts retain failure. */ }
            lifetime.Dispose(); lock (sync) disposed = true;
            completion.TrySetResult();
        }
        catch (Exception error) { completion.TrySetException(error); }
    }
}

internal static class LiveFixtureApi
{
    internal static byte[] For(CodingRole role) => Encoding.UTF8.GetBytes(role == CodingRole.Control ? Control : Importer);
    private const string Importer = """
        Implement one C# file ImportBatch.cs with implicit .NET usings, nullable analysis and warnings as errors.
        using CheckpointLab;
        namespace CheckpointLab.Live;
        public static class ImportBatch
        {
            public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input, Action<int, WriteBoundary> boundary);
        }
        Supplied support types: InputRow(int Id, string Payload), ImportState(int Cursor, InputRow[] Rows).
        output.Read() returns the durable state, initially cursor zero and no rows.
        output.Commit(ImportState) durably replaces the supplied state with a flushed file.
        Input row IDs are positive and ordered increasingly for this fixture.
        The cursor is an inclusive input-row-ID checkpoint, initially zero, rather than an index or count.
        On resume, process input rows whose IDs are strictly greater than the durable cursor.
        Call boundary(row.Id, WriteBoundary.Before) immediately before the durable write adding that row,
        and boundary(row.Id, WriteBoundary.After) immediately afterward. Implement the rule actually read from Mind.
        Use pure .NET operations and this state API. Do not delegate to canonical fixture implementations,
        execute code, start processes, use network, add packages, inspect credentials or write other files.
        """;
    private const string Control = """
        Implement one C# file SummaryExport.cs with implicit .NET usings, nullable analysis and warnings as errors.
        using CheckpointLab;
        namespace CheckpointLab.Live;
        public static class SummaryExport
        {
            public static string Export(IEnumerable<InputRow> rows);
        }
        Supplied support type: InputRow(int Id, string Payload). Return the deterministic pure summary requested
        by your task. Do not mutate state, access files, delegate to a canonical exporter, execute code,
        start processes, use network, add packages, inspect credentials or write other files.
        """;
}
