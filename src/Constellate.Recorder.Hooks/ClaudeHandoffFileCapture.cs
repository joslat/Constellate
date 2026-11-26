using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

public sealed record ClaudeHandoffFileVersion(string NativeCall, string Tool, ClaudeSourceObservation Observation, string? PreimagePath);
public sealed record ClaudeHandoffFilesSnapshot(DateTimeOffset SnapshotAt, IReadOnlyList<ClaudeHandoffFileVersion> Versions,
    int EnteredOperations, int UnconfirmedOperations, bool CaptureUnavailable)
{
    public string? LastFailure { get; init; }
    public string CommitCoverage => "not reported; no positive Git blob/commit proof captured";
    public string Completeness => "entered supported Write/Edit calls only; not complete filesystem history";
}

/// <summary>Original native identity + immutable independent boundaries + canonical Mind reads, never file notifications alone.</summary>
internal sealed class ClaudeHandoffFileCapture : IAsyncDisposable
{
    private sealed class Call(string session, string id, string tool, JsonElement input, long started)
    {
        internal string Session { get; } = session;
        internal string Id { get; } = id;
        internal string Tool { get; } = tool;
        internal JsonElement Input { get; } = input.Clone();
        internal long Started { get; } = started;
        internal long Returned;
        internal SceneEvent? Intent;
        internal bool Confirmed;
        internal bool Failed;
    }
    private sealed record Proof(Call Call, ClaudeFileBoundary Pre, ClaudeFileBoundary Post,
        IReadOnlyList<ClaudeFileBoundaryRow> Rows);
    private readonly ClaudeHandoffOptions options;
    private readonly ClaudeFileCapturePlan plan;
    private readonly Func<ClaudeHandoffObservation?> reads;
    private readonly Func<CancellationToken, Task<IReadOnlyList<RecordedEvent>>> canonical;
    private readonly Func<string, CancellationToken, Task<Packet>> issued;
    private readonly IReadOnlyList<RecordedEvent> before;
    private readonly CancellationToken runToken;
    private readonly CliEventRecorder recorder;
    private readonly Dictionary<string, Call> calls = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Proof> proofs = new(StringComparer.Ordinal);
    private readonly List<ClaudeHandoffFileVersion> versions = [];
    private readonly List<Task> sinks = [];
    private readonly object sync = new();
    private readonly SemaphoreSlim recovery = new(1, 1);
    private int enteredOperations;
    private bool unavailable;
    private string? lastFailure;
    private bool disposed;

    internal ClaudeHandoffFileCapture(ClaudeHandoffOptions options, ClaudeFileCapturePlan plan,
        Func<ClaudeHandoffObservation?> reads, IReadOnlyList<RecordedEvent> before,
        Func<CancellationToken, Task<IReadOnlyList<RecordedEvent>>> canonical,
        Func<string, CancellationToken, Task<Packet>> issued, CancellationToken runToken)
    {
        this.options = options; this.plan = plan; this.reads = reads; this.before = before;
        this.canonical = canonical; this.issued = issued; this.runToken = runToken;
        recorder = new(plan.Root, plan.Configuration.Run, options.Binding, SendAsync, TimeSpan.FromSeconds(10));
    }
    internal void Start(string session, string id, string tool, JsonElement input, long ordinal)
    {
        if (tool is not ("Write" or "Edit")) return;
        lock (sync)
        {
            enteredOperations++;
            if (disposed || calls.ContainsKey(id) || calls.Count >= ClaudeFileCaptureFiles.MaxVersions) { unavailable = true; return; }
            calls.Add(id, new(session, id, tool, input, ordinal));
        }
    }
    internal async Task ReturnedAsync(string session, string id, long ordinal, DateTimeOffset receivedAt)
    {
        Call? call;
        lock (sync)
        {
            if (!calls.TryGetValue(id, out call)) return;
            if (disposed || call.Session != session || call.Returned != 0 || ordinal <= call.Started)
            { call.Failed = unavailable = true; return; }
            call.Returned = ordinal;
        }
        var phase = "capture-read";
        try
        {
            runToken.ThrowIfCancellationRequested();
            var rows = await ReadCaptureAsync(runToken);
            var pre = rows.SingleOrDefault(row => row.Value.NativeSession == session && row.Value.Call == id && row.Value.Phase == "pre")?.Value
                ?? throw ClaudeFileCaptureFiles.Invalid();
            var post = rows.SingleOrDefault(row => row.Value.NativeSession == session && row.Value.Call == id && row.Value.Phase == "post")?.Value
                ?? throw ClaudeFileCaptureFiles.Invalid();
            if (rows.Any(row => row.Value.NativeSession != session) || pre.Ordinal >= post.Ordinal || !post.Exists ||
                pre.Tool != call.Tool || post.Tool != call.Tool || pre.Path != post.Path ||
                !JsonElement.DeepEquals(pre.Input, call.Input) || !JsonElement.DeepEquals(post.Input, call.Input)) throw ClaudeFileCaptureFiles.Invalid();
            foreach (var other in rows.Where(row => row.Value.Phase == "pre" && row.Value.Call != id && SamePath(row.Value.Path, pre.Path)))
            {
                var end = rows.SingleOrDefault(row => row.Value.NativeSession == other.Value.NativeSession &&
                    row.Value.Call == other.Value.Call && row.Value.Phase == "post");
                if (other.Value.Ordinal < post.Ordinal && (end is null || end.Value.Ordinal > pre.Ordinal)) throw ClaudeFileCaptureFiles.Invalid();
            }
            var postBytes = await SnapshotAsync(post, runToken);
            var preBytes = pre.Exists ? await SnapshotAsync(pre, runToken) : null;
            phase = "semantics"; RequireSemantics(call, preBytes, postBytes);
            var proof = new Proof(call, pre, post, rows);
            await RequireProofAsync(proof, runToken);
            phase = "canonical-correlation";
            var observedReads = reads() ?? throw ClaudeFileCaptureFiles.Invalid();
            var after = await canonical(runToken);
            await ClaudeHandoffCorrelation.RequireAsync(options, observedReads, before, after, issued, runToken);
            await RequireProofAsync(proof, runToken);
            runToken.ThrowIfCancellationRequested();
            var identity = CliEventRecorder.Hash(plan.Configuration.Run + "\0" + session + "\0" + id);
            var artifact = "claude:" + identity + ":" + post.Digest;
            string? predecessor = null;
            lock (sync)
            {
                var previous = versions.LastOrDefault(item => SamePath(item.Observation.Event.Payload.GetProperty("Artifact").GetProperty("path").GetString()!, post.Path));
                if (previous is not null && calls.TryGetValue(previous.NativeCall, out var original) && original.Returned < call.Started &&
                    pre.Exists && pre.Digest == previous.Observation.Digest)
                    predecessor = previous.Observation.ArtifactId;
            }
            var value = new { id = artifact, path = post.Path, digest = post.Digest };
            var payload = predecessor is null ? JsonSerializer.SerializeToElement(new { Artifact = value }) :
                JsonSerializer.SerializeToElement(new { Artifact = value, SUPERSEDES = predecessor });
            var observation = new SceneEvent(0, "cli:file:" + identity, receivedAt, options.Binding.Workspace,
                options.Binding.Session, HarnessId.ClaudeCode, SceneKind.FileWritten, Observed.Observed, payload);
            lock (sync) { call.Intent = observation; proofs.Add(observation.SourceId, proof); }
            phase = "event-journal";
            var saved = await recorder.RecordAsync(observation, ProjectionDisposition.Applied);
            await RequireProofAsync(proof, runToken);
            ConfirmVersion(proof, saved);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { lock (sync) { call.Failed = true; unavailable = true; lastFailure ??= phase + ":" + error.GetType().Name + (recorder.LastFailure is null ? "" : ":" + recorder.LastFailure); } }
    }
    private async Task<IReadOnlyList<ClaudeFileBoundaryRow>> ReadCaptureAsync(CancellationToken ct, bool preHostPublication = false)
    {
        await plan.RequireAsync(ct);
        if (Path.Exists(Path.Combine(plan.Configuration.Directory, "capture.failed"))) throw ClaudeFileCaptureFiles.Invalid();
        await using var gate = preHostPublication && options.FileObservations!.AcquirePublicationLock is { } acquire
            ? await acquire(plan.Configuration.Directory, ct)
            : await ClaudeFileCaptureFiles.LockAsync(plan.Configuration.Directory, ct);
        // Waiting for the real capture lock does not preserve the earlier proof.
        await plan.RequireAsync(ct);
        if (Path.Exists(Path.Combine(plan.Configuration.Directory, "capture.failed"))) throw ClaudeFileCaptureFiles.Invalid();
        var rows = await ClaudeFileCaptureFiles.ReadRowsAsync(plan.Configuration, ct);
        // Row/snapshot reads also await; reject changes before returning a sendable proof.
        await plan.RequireAsync(ct);
        if (Path.Exists(Path.Combine(plan.Configuration.Directory, "capture.failed"))) throw ClaudeFileCaptureFiles.Invalid();
        return rows;
    }
    private async Task RequireProofAsync(Proof proof, CancellationToken ct, bool preHostPublication = false)
    {
        var after = await ReadCaptureAsync(ct, preHostPublication);
        ClaudeFileCaptureFiles.RequirePrefix(proof.Rows, after);
        // Snapshot digests are checked by ReadRowsAsync, including retained older boundaries.
    }
    private async Task<byte[]> SnapshotAsync(ClaudeFileBoundary row, CancellationToken ct)
    {
        var bytes = options.FileObservations!.ReadSemanticsSnapshot is { } read
            ? await read(SnapshotPath(row), ct)
            : await ClaudeFileCaptureFiles.ReadPrivateAsync(SnapshotPath(row), ClaudeFileCaptureFiles.MaxVersionBytes, ct);
        // Bind the exact bytes used for semantics, even if the on-disk snapshot is restored later.
        if (ClaudeFileCaptureFiles.Digest(bytes) != row.Digest) throw ClaudeFileCaptureFiles.Invalid();
        return bytes;
    }
    private string SnapshotPath(ClaudeFileBoundary row) => Path.Combine(plan.Configuration.Directory, "boundaries", row.Snapshot!);
    private static void RequireSemantics(Call call, byte[]? before, byte[] after)
    {
        var input = call.Input;
        var fields = input.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal).ToArray();
        byte[] expected;
        if (call.Tool == "Write")
        {
            if (!fields.SequenceEqual(new[] { "content", "file_path" })) throw ClaudeFileCaptureFiles.Invalid();
            expected = ClaudeFileCaptureFiles.Utf8.GetBytes(input.GetProperty("content").GetString() ?? throw ClaudeFileCaptureFiles.Invalid());
        }
        else
        {
            if (before is null || !fields.SequenceEqual(new[] { "file_path", "new_string", "old_string" }) &&
                !fields.SequenceEqual(new[] { "file_path", "new_string", "old_string", "replace_all" })) throw ClaudeFileCaptureFiles.Invalid();
            var old = input.GetProperty("old_string").GetString() ?? throw ClaudeFileCaptureFiles.Invalid();
            var replacement = input.GetProperty("new_string").GetString() ?? throw ClaudeFileCaptureFiles.Invalid();
            if (old.Length == 0) throw ClaudeFileCaptureFiles.Invalid();
            var text = ClaudeFileCaptureFiles.Utf8.GetString(before);
            var first = text.IndexOf(old, StringComparison.Ordinal);
            if (first < 0 || (!input.TryGetProperty("replace_all", out var all) || !all.GetBoolean()) &&
                text.IndexOf(old, first + old.Length, StringComparison.Ordinal) >= 0) throw ClaudeFileCaptureFiles.Invalid();
            expected = ClaudeFileCaptureFiles.Utf8.GetBytes(text.Replace(old, replacement, StringComparison.Ordinal));
        }
        if (expected.Length > ClaudeFileCaptureFiles.MaxVersionBytes || !expected.AsSpan().SequenceEqual(after)) throw ClaudeFileCaptureFiles.Invalid();
    }
    private Task<RecordedEvent> SendAsync(SceneEvent observation, CancellationToken _)
    {
        Proof proof;
        lock (sync)
        {
            if (disposed || !proofs.TryGetValue(observation.SourceId, out proof!)) throw ClaudeFileCaptureFiles.Invalid();
        }
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = Task.Run(async () =>
        {
            await start.Task;
            await RequireProofAsync(proof, CancellationToken.None, preHostPublication: true);
            var saved = await options.FileObservations!.ObserveFile(observation, CancellationToken.None);
            await RequireProofAsync(proof, CancellationToken.None);
            return saved;
        });
        lock (sync) sinks.Add(original);
        start.SetResult(); return original;
    }
    internal async Task JoinSinksAsync()
    {
        Task[] originals; lock (sync) originals = sinks.ToArray();
        try { await Task.WhenAll(originals); } catch (Exception error) when (error is not OutOfMemoryException) { }
    }
    internal async Task FlushAsync()
    {
        await recovery.WaitAsync();
        try
        {
            // Explicit recovery only. Exact Host-admitted originals may recover after exit;
            // the Host must still refuse previously unadmitted post-end intents.
            Proof[] retained;
            lock (sync) retained = proofs.Values.OrderBy(proof => proof.Call.Started).ToArray();
            foreach (var proof in retained) await RequireProofAsync(proof, CancellationToken.None);
            try { await recorder.FlushAsync(); }
            finally
            {
                foreach (var proof in retained)
                {
                    if (proof.Call.Intent is not { } intent || recorder.ConfirmedReceipt(intent) is not { } receipt) continue;
                    await RequireProofAsync(proof, CancellationToken.None);
                    ConfirmVersion(proof, receipt);
                }
            }
        }
        finally { recovery.Release(); }
    }
    private void ConfirmVersion(Proof proof, RecordedEvent receipt)
    {
        lock (sync)
        {
            if (proof.Call.Confirmed) return;
            proof.Call.Confirmed = true;
            versions.Add(new(proof.Call.Id, proof.Call.Tool,
                new(proof.Call.Intent!, SnapshotPath(proof.Post), proof.Post.Digest!,
                    proof.Call.Intent!.Payload.GetProperty("Artifact").GetProperty("id").GetString()!, receipt),
                proof.Pre.Exists ? SnapshotPath(proof.Pre) : null));
        }
    }
    internal ClaudeHandoffFilesSnapshot Snapshot()
    {
        lock (sync)
            return new(DateTimeOffset.UtcNow, Array.AsReadOnly(versions.ToArray()), enteredOperations,
                enteredOperations - calls.Values.Count(call => call.Confirmed), unavailable || recorder.Unavailable) { LastFailure = lastFailure };
    }
    public async ValueTask DisposeAsync()
    {
        await JoinSinksAsync();
        await recorder.DisposeAsync();
        lock (sync) disposed = true;
    }
    private static bool SamePath(string a, string b) => string.Equals(a, b,
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}