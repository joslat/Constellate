using Constellate.Contracts;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace Constellate.Recorder.Ahp;

/// <summary>One consumer for this owned run. Durable transport intents, never session restoration.</summary>
internal sealed class CodingRecorder
{
    private readonly object state = new();
    private readonly SemaphoreSlim writing = new(1, 1);
    private readonly Dictionary<CodingRole, CodingRecordingBinding> bindings;
    private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
    private readonly List<Entry> ordered = [];
    private readonly CodingEventSink sink;
    private readonly TimeSpan timeout;
    private readonly Func<long> accepted;
    private readonly string directory;
    private readonly Action? unavailable;
    private TaskCompletionSource changed = NewPulse();
    private long processed, committed;
    private int starts;
    private bool terminal, retryable, startupClosed;
    internal Task Consumer { get; }
    internal CodingRecorder(string root, ChannelReader<CodingNativeObservation> reader, IEnumerable<CodingRecordingBinding> bindings,
        CodingEventSink sink, TimeSpan timeout, Func<long> accepted, Action? unavailable = null)
    {
        this.bindings = bindings.ToDictionary(binding => binding.Context.Role); this.sink = sink; this.timeout = timeout; this.accepted = accepted;
        this.unavailable = unavailable;
        MindBridgeProtocol.RequireRealDirectory(root); directory = Path.Combine(root, "coding-event-outbox");
        if (Directory.Exists(directory) || File.Exists(directory) || new DirectoryInfo(directory).LinkTarget is not null)
            throw new IOException("A new owned recording outbox is required.");
        Directory.CreateDirectory(directory); Consumer = ConsumeAsync(reader);
    }
    internal CodingRecordingStatus Status
    {
        get { lock (state) return new(true, starts, ordered.Count - committed, committed, terminal || retryable || startupClosed,
            processed == accepted(), processed == accepted() && committed == ordered.Count && !terminal); }
    }
    internal bool Healthy { get { lock (state) return starts == 4 && !terminal && !retryable && !startupClosed; } }
    internal void Fail() { lock (state) { terminal = true; Pulse(); } unavailable?.Invoke(); }
    internal void CloseStartup() { lock (state) { startupClosed = true; Pulse(); } }
    internal async Task WaitForStartsAsync(CancellationToken ct)
    {
        while (true)
        {
            Task wait; lock (state)
            {
                if (terminal || retryable || startupClosed) throw new IOException("Canonical recording startup is unconfirmed.");
                if (starts == 4) return; wait = changed.Task;
            }
            await wait.WaitAsync(ct);
        }
    }
    internal async Task FlushAsync(CancellationToken ct)
    {
        var target = accepted();
        while (true)
        {
            Task wait; lock (state) { if (processed >= target) break; wait = changed.Task; }
            await wait.WaitAsync(ct);
        }
        await writing.WaitAsync(ct);
        try { await PostPendingAsync(retry: true, ct); ct.ThrowIfCancellationRequested(); lock (state) if (retryable) throw new IOException("The recording transport remains unconfirmed."); }
        finally { writing.Release(); }
    }
    private async Task ConsumeAsync(ChannelReader<CodingNativeObservation> reader)
    {
        await foreach (var observed in reader.ReadAllAsync())
        {
            await writing.WaitAsync();
            try
            {
                bool failed; lock (state) failed = terminal;
                if (!failed)
                {
                    var value = CodingNativeCapture.Event(bindings[observed.Role], observed);
                    var canonical = SceneEventJson.CanonicalContent(value, Observed.Observed);
                    if (entries.TryGetValue(value.SourceId, out var existing))
                    {
                        if (existing.Canonical != canonical) throw new IOException("A native identity changed its immutable facts.");
                    }
                    else
                    {
                        if (value.Kind == SceneKind.SessionStarted && ordered.Any(entry => entry.Role == observed.Role && entry.Event.Kind == SceneKind.SessionStarted))
                            throw new IOException("A role cannot acquire a second native start identity.");
                        var path = Path.Combine(directory, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value.SourceId))));
                        await WriteNewAsync(path + ".pending.json", Encoding.UTF8.GetBytes(SceneEventJson.Serialize(value)));
                        var entry = new Entry(observed.Role, value, canonical, path);
                        entries.Add(value.SourceId, entry); lock (state) ordered.Add(entry);
                    }
                    using var deadline = new CancellationTokenSource(timeout);
                    await PostPendingAsync(retry: false, deadline.Token);
                }
            }
            catch (Exception error) when (error is not OutOfMemoryException) { Fail(); }
            finally { lock (state) { processed++; Pulse(); } writing.Release(); }
        }
    }
    private async Task PostPendingAsync(bool retry, CancellationToken ct)
    {
        lock (state)
        {
            if (terminal) throw new IOException("The recording is terminal and unconfirmed.");
            if (retryable && !retry) return;
        }
        foreach (var entry in ordered.Where(entry => !entry.Confirmed))
        {
            try
            {
                MindBridgeProtocol.RequireRealDirectory(directory);
                var pending = new FileInfo(entry.Path + ".pending.json");
                if (pending.LinkTarget is not null || pending.Length > 64 * 1024 ||
                    !(await File.ReadAllBytesAsync(pending.FullName, ct)).SequenceEqual(Encoding.UTF8.GetBytes(SceneEventJson.Serialize(entry.Event))))
                    throw new IOException("The immutable recording intent changed.");
            }
            catch (Exception error) when (error is not OutOfMemoryException) { Fail(); throw new IOException("The durable recording intent is unconfirmed."); }
            if (entry.Response?.IsFaulted == true || entry.Response?.IsCanceled == true)
            {
                if (!retry) return;
                entry.Response = null;
            }
            try { entry.Response ??= sink(entry.Role, entry.Event, CancellationToken.None); }
            catch (Exception error) when (error is not OutOfMemoryException)
            { entry.Response = Task.FromException<RecordedEvent>(error); }
            if (entry.Response is null) { Fail(); throw new IOException("The recording sink did not return an owning task."); }
            RecordedEvent receipt;
            try { receipt = await entry.Response.WaitAsync(ct); }
            catch (Exception error) when (error is not OutOfMemoryException)
            { lock (state) { retryable = true; Pulse(); } unavailable?.Invoke(); return; }
            try
            {
                var projection = entry.Event.Kind is SceneKind.SessionStarted or SceneKind.SessionEnded
                    ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly;
                CodingEventReceipt.Require(entry.Event, receipt, projection);
                MindBridgeProtocol.RequireRealDirectory(directory);
                await WriteNewAsync(entry.Path + ".receipt.json", JsonSerializer.SerializeToUtf8Bytes(receipt.Receipt));
                entry.Confirmed = true;
                lock (state) { committed++; if (entry.Event.Kind == SceneKind.SessionStarted) starts++; retryable = false; Pulse(); }
            }
            catch (Exception error) when (error is not OutOfMemoryException) { Fail(); throw new IOException("The recording receipt is unconfirmed."); }
        }
        lock (state) { retryable = false; Pulse(); }
    }
    private async Task WriteNewAsync(string path, byte[] bytes)
    {
        MindBridgeProtocol.RequireRealDirectory(directory);
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None, Options = FileOptions.Asynchronous };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        await using var file = new FileStream(path, options); await file.WriteAsync(bytes); await file.FlushAsync(); file.Flush(true);
    }
    private void Pulse() { var previous = changed; changed = NewPulse(); previous.TrySetResult(); }
    private static TaskCompletionSource NewPulse() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private sealed class Entry(CodingRole role, SceneEvent observed, string canonical, string path)
    {
        internal CodingRole Role { get; } = role;
        internal SceneEvent Event { get; } = observed;
        internal string Canonical { get; } = canonical;
        internal string Path { get; } = path;
        internal Task<RecordedEvent>? Response;
        internal bool Confirmed;
    }
}
