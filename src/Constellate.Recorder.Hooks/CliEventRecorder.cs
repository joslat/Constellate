using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

public delegate Task<RecordedEvent> ClaudeEventSink(SceneEvent observation, CancellationToken ct);

/// <summary>One private immutable stdout frame, before any scene-kind/block identities are derived.</summary>
internal sealed class CliRetainedFrame(long ordinal, DateTimeOffset receivedAt, byte[] bytes)
{
    internal long Ordinal { get; } = ordinal;
    internal DateTimeOffset ReceivedAt { get; } = receivedAt;
    internal ReadOnlyMemory<byte> Bytes { get; } = bytes;
    internal string Digest { get; } = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
    internal JsonElement Json { get; set; }
    internal Task Writing { get; set; } = Task.CompletedTask;
}

/// <summary>Immutable local intents and their original host tasks; no store or inference authority.</summary>
internal sealed class CliEventRecorder : IAsyncDisposable
{
    private readonly string directory;
    private readonly string run;
    private readonly StandardCliBinding binding;
    private readonly ClaudeEventSink sink;
    private readonly TimeSpan timeout;
    private readonly TimeProvider deadlineClock;
    private readonly Dictionary<long, CliRetainedFrame> frames = [];
    private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim serial = new(1, 1);
    private readonly CliOutboxJournal journal;
    private readonly CliFrameReceiptLatency frameLatency;
    private readonly object lifecycle = new();
    private readonly List<Task> admitted = [];
    private Task? disposal;
    private bool integrityFailed;
    internal bool Unavailable { get; private set; }
    internal string? LastFailure { get; private set; }
    internal int FrameCount => frames.Count;
    internal ClaudeFrameReceiptLatencySnapshot? CaptureFrameLatencySnapshot() => frameLatency.Snapshot();
    internal CliFrameReceiptLatency.Callback? EnterFrameCallback(long ordinal) => frameLatency.Enter(ordinal);
    internal void CompleteFrameCallback(CliFrameReceiptLatency.Callback? callback, bool succeeded) => frameLatency.Returned(callback, succeeded);
    internal bool ReceiptsConfirmed => !Unavailable && entries.Values.All(entry => entry.Confirmed);
    internal bool Contains(SceneEvent observed) => entries.TryGetValue(observed.SourceId, out var entry) &&
        entry.Confirmed && entry.Canonical == SceneEventJson.CanonicalContent(observed, Observed.Observed);

    internal RecordedEvent? ConfirmedReceipt(SceneEvent observed) =>
        entries.TryGetValue(observed.SourceId, out var entry) && entry.Confirmed &&
        entry.Canonical == SceneEventJson.CanonicalContent(observed, Observed.Observed) ? entry.Receipt : null;

    internal CliEventRecorder(string directory, string run, StandardCliBinding binding, ClaudeEventSink sink, TimeSpan timeout, TimeProvider? frameClock = null,
        Action<CliJournalValidationObservation>? observeJournalValidation = null, TimeProvider? journalValidationClock = null,
        TimeProvider? deadlineClock = null)
    {
        this.run = run; this.binding = binding; this.sink = sink; this.timeout = timeout;
        this.deadlineClock = deadlineClock ?? TimeProvider.System;
        journal = CliOutboxJournal.Create(directory, run, binding, observeJournalValidation, journalValidationClock); this.directory = journal.Directory;
        frameLatency = new(run, frameClock ?? TimeProvider.System);
    }

    internal Task<CliRetainedFrame> RetainFrameAsync(ReadOnlyMemory<byte> input, long ordinal, DateTimeOffset receivedAt) =>
        Admit(() => RetainFrameCoreAsync(input, ordinal, receivedAt));

    private async Task<CliRetainedFrame> RetainFrameCoreAsync(ReadOnlyMemory<byte> input, long ordinal, DateTimeOffset receivedAt)
    {
        if (integrityFailed) throw Invalid();
        if (ordinal <= 0 || receivedAt == default || input.Length is < 1 or > 262144) throw Invalid();
        if (frames.TryGetValue(ordinal, out var previous))
        {
            if (!previous.ReceivedAt.EqualsExact(receivedAt) || !previous.Bytes.Span.SequenceEqual(input.Span)) { integrityFailed = Unavailable = true; throw Invalid(); }
            await previous.Writing.WaitAsync(timeout, deadlineClock); return previous;
        }
        if (ordinal != frames.Count + 1L || frames.Count >= 4096) { integrityFailed = Unavailable = true; throw Invalid(); }
        var frame = new CliRetainedFrame(ordinal, receivedAt, input.ToArray());
        frames.Add(ordinal, frame); // Run/ordinal immutability is established before parsing or deriving kind/block IDs.
        frame.Writing = journal.WriteFrameAsync(ordinal, frame.Bytes);
        var phase = "frame-publication";
        try
        {
            await frame.Writing.WaitAsync(timeout, deadlineClock);
            phase = "frame-json-validation";
            using var document = JsonDocument.Parse(frame.Bytes);
            CliJson.RejectDuplicates(document.RootElement);
            if (document.RootElement.ValueKind != JsonValueKind.Object) throw Invalid();
            frame.Json = document.RootElement.Clone(); return frame;
        }
        catch (Exception error) { LastFailure ??= phase + ":" + FailureKind(error); integrityFailed = Unavailable = true; throw Invalid(); }
    }

    internal Task<RecordedEvent> FrameEventAsync(CliRetainedFrame frame, SceneKind kind, int? blockIndex = null,
        string? toolCall = null, string? toolName = null, CliFrameReceiptLatency.Callback? callback = null,
        IReadOnlyDictionary<string, object>? settings = null) =>
        Admit(() => FrameEventCoreAsync(frame, kind, blockIndex, toolCall, toolName, callback, settings));

    // Same metadata/identity guards as an emitted frame, without a derived observation or intent.
    internal Task ValidateFrameMetadataAsync(CliRetainedFrame frame) => Admit(() =>
    { _ = CreateFrameEvent(frame, SceneKind.HarnessObserved, null, null, null); return Task.FromResult(true); });

    private async Task<RecordedEvent> FrameEventCoreAsync(CliRetainedFrame frame, SceneKind kind, int? blockIndex,
        string? toolCall, string? toolName, CliFrameReceiptLatency.Callback? callback, IReadOnlyDictionary<string, object>? settings)
    {
        var observed = CreateFrameEvent(frame, kind, blockIndex, toolCall, toolName, settings);
        frameLatency.Derived(callback, observed);
        return await RecordCoreAsync(observed, ProjectionDisposition.RawOnly);
    }

    private SceneEvent CreateFrameEvent(CliRetainedFrame frame, SceneKind kind, int? blockIndex, string? toolCall, string? toolName,
        IReadOnlyDictionary<string, object>? settings = null)
    {
        SceneEvent observed;
        try
        {
            if (!frames.TryGetValue(frame.Ordinal, out var original) || !ReferenceEquals(frame, original)) throw Invalid();
            var json = frame.Json;
            var cli = new Dictionary<string, object?>
            {
                ["protocol"] = "claude-code-stream-json-v1", ["run"] = run, ["ordinal"] = frame.Ordinal,
                ["receivedAt"] = frame.ReceivedAt, ["frameDigest"] = frame.Digest, ["frameBytes"] = frame.Bytes.Length,
                ["type"] = RequiredText(json, "type")
            };
            Optional("subtype", json, "subtype"); Optional("nativeSessionId", json, "session_id");
            Optional("parentToolUseId", json, "parent_tool_use_id");
            if (json.TryGetProperty("uuid", out var id) && id.ValueKind != JsonValueKind.Null)
            {
                var text = id.GetString(); if (!Guid.TryParse(text, out var guid) || guid == Guid.Empty) throw Invalid();
                cli["nativeEventId"] = text;
            }
            if (json.TryGetProperty("timestamp", out var timestamp) && timestamp.ValueKind != JsonValueKind.Null)
            {
                if (timestamp.ValueKind != JsonValueKind.String || !timestamp.TryGetDateTimeOffset(out _)) throw Invalid();
                var literal = timestamp.GetString()!;
                if (!literal.EndsWith('Z') && !(literal.Length >= 6 && literal[^6] is '+' or '-' && literal[^3] == ':')) throw Invalid();
                cli["reportedAt"] = timestamp.Clone(); // Keep the reported literal's precision and explicit offset.
            }
            if (json.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.Object)
                Optional("messageId", message, "id");
            if (blockIndex is not null) cli["blockIndex"] = blockIndex;
            if (toolCall is not null) cli["toolCallId"] = toolCall;
            if (toolName is not null) cli["toolName"] = toolName;
            if (settings is not null) cli["settings"] = settings;
            var source = SceneEventValidation.CliFrameSourceId(run, frame.Ordinal, kind, blockIndex);
            observed = new(0, source, frame.ReceivedAt, binding.Workspace, binding.Session, HarnessId.ClaudeCode,
                kind, Observed.Observed, JsonSerializer.SerializeToElement(new { Cli = cli }));
            SceneEventValidation.ValidatePayload(observed);
            void Optional(string target, JsonElement value, string field)
            {
                if (!value.TryGetProperty(field, out var item) || item.ValueKind == JsonValueKind.Null) return;
                var text = item.GetString(); SceneEventValidation.Identifier(text); cli[target] = text;
            }
        }
        catch { integrityFailed = Unavailable = true; throw Invalid(); }
        return observed;
    }

    internal Task<RecordedEvent> RecordAsync(SceneEvent observed, ProjectionDisposition projection) => Admit(() => RecordCoreAsync(observed, projection));

    private async Task<RecordedEvent> RecordCoreAsync(SceneEvent observed, ProjectionDisposition projection)
    {
        SceneEventValidation.ValidatePayload(observed);
        await serial.WaitAsync();
        try
        {
            if (integrityFailed) throw Invalid();
            var canonical = SceneEventJson.CanonicalContent(observed, Observed.Observed);
            if (!entries.TryGetValue(observed.SourceId, out var entry))
            {
                var ordinal = entries.Count + 1L;
                entry = new(observed, canonical, projection, journal.Prefix(ordinal), ordinal);
                entries.Add(observed.SourceId, entry);
                entry.Intent = journal.WriteIntentAsync(new(ordinal, projection, observed));
            }
            else if (entry.Canonical != canonical || entry.Projection != projection) { integrityFailed = Unavailable = true; throw Invalid(); }
            await entry.Intent.WaitAsync(timeout, deadlineClock);
            // Retaining a later literal fact is safe; transmitting it past an unresolved earlier intent is not.
            foreach (var earlier in entries.Values)
            {
                if (ReferenceEquals(earlier, entry)) break;
                if (!earlier.Confirmed) { Unavailable = true; throw Invalid(); }
            }
            return await ConfirmAsync(entry, false);
        }
        catch (Exception error) { LastFailure ??= "intent-publication:" + FailureKind(error); Unavailable = true; throw Invalid(); }
        finally { serial.Release(); }
    }

    internal Task FlushAsync() => Admit(async () => { await FlushCoreAsync(); return true; });

    private async Task FlushCoreAsync()
    {
        await serial.WaitAsync();
        try
        {
            if (integrityFailed) throw Invalid();
            foreach (var entry in entries.Values) await ConfirmAsync(entry, true);
            Unavailable = false;
        }
        finally { serial.Release(); }
    }

    private async Task<RecordedEvent> ConfirmAsync(Entry entry, bool retry)
    {
        var phase = "intent-publication";
        try
        {
            await entry.Intent.WaitAsync(timeout, deadlineClock);
            phase = "journal-before-send"; await RequireJournalAsync();
            if (entry.Confirmed) return entry.Receipt!;
            if (retry && entry.Response is { IsCompleted: true } && !entry.Response.IsCompletedSuccessfully) entry.Response = null;
            entry.Response ??= Task.Run(() => sink(entry.Event, CancellationToken.None));
            phase = "sink-response"; var receipt = await entry.Response.WaitAsync(timeout, deadlineClock);
            phase = "receipt-validation";
            try { RequireReceipt(entry.Event, receipt, entry.Projection); }
            catch { integrityFailed = true; entry.RejectedReceipt ??= journal.RejectReceiptAsync(entry.Ordinal); await entry.RejectedReceipt; throw; }
            phase = "receipt-publication";
            // A new publication validates the whole journal before and after the durable receipt.
            var reusedReceipt = entry.SavedReceipt is not null;
            entry.SavedReceipt ??= journal.WriteReceiptAsync(entry.Ordinal, receipt.Receipt);
            await entry.SavedReceipt.WaitAsync(timeout, deadlineClock);
            // A reused task's original guards are historical; retain a fresh post-await check.
            if (reusedReceipt) { phase = "journal-after-receipt"; await RequireJournalAsync(); }
            entry.Receipt = receipt; entry.Confirmed = true;
            frameLatency.Acknowledged(entry.Event.SourceId, receipt.Receipt);
            return receipt;
        }
        catch (Exception error) { LastFailure ??= phase + ":" + FailureKind(error); Unavailable = true; throw Invalid(); }
    }
    private async Task RequireJournalAsync()
    {
        try { await journal.RequireUnchangedAsync(); }
        catch { integrityFailed = Unavailable = true; throw; }
    }
    private static string FailureKind(Exception error) => error switch
    {
        TimeoutException => "timeout", InvalidDataException => "invalid-data", IOException => "io",
        UnauthorizedAccessException => "access", OperationCanceledException => "cancelled", MindStoreException => "contract", _ => "other"
    };
    internal static void RequireReceipt(SceneEvent expected, RecordedEvent actual, ProjectionDisposition projection)
    {
        if (actual?.Event is null || actual.Receipt is null || actual.Metadata is null || actual.Receipt.Seq <= 0 ||
            actual.Event.Seq != actual.Receipt.Seq || actual.Receipt.SourceId != expected.SourceId || actual.Event.SourceId != expected.SourceId ||
            actual.Receipt.Workspace != expected.Workspace || string.IsNullOrWhiteSpace(actual.Receipt.Id) || actual.Metadata.Projection != projection ||
            actual.Event.How != Observed.Observed || SceneEventJson.CanonicalContent(expected, Observed.Observed) != SceneEventJson.CanonicalContent(actual.Event, Observed.Observed))
            throw Invalid();
    }

    private Task<T> Admit<T>(Func<Task<T>> action)
    {
        TaskCompletionSource<T> completion;
        lock (lifecycle)
        {
            ObjectDisposedException.ThrowIf(disposal is not null, this);
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously); admitted.Add(completion.Task);
        }
        _ = CompleteOperationAsync(action, completion); return completion.Task;
    }
    private static async Task CompleteOperationAsync<T>(Func<Task<T>> action, TaskCompletionSource<T> completion)
    {
        try { completion.SetResult(await action()); } catch (Exception error) { completion.SetException(error); }
    }
    public ValueTask DisposeAsync()
    {
        TaskCompletionSource completion;
        lock (lifecycle)
        {
            if (disposal is not null) return new(disposal);
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously); disposal = completion.Task;
        }
        _ = CloseAsync(completion); return new(disposal);
    }
    private async Task CloseAsync(TaskCompletionSource completion)
    {
        try
        {
            Task[] operations; lock (lifecycle) operations = admitted.ToArray();
            try { await Task.WhenAll(operations); } catch { }
            var originals = frames.Values.Select(frame => frame.Writing).Concat(entries.Values.SelectMany(entry =>
                new Task?[] { entry.Intent, entry.Response, entry.SavedReceipt, entry.RejectedReceipt }.OfType<Task>())).ToArray();
            try { await Task.WhenAll(originals); } catch { /* Every admitted original settles before the owner lock releases. */ }
            journal.Dispose(); completion.SetResult();
        }
        catch { completion.SetException(Invalid()); }
    }

    internal static string RequiredText(JsonElement value, string field)
    { var text = value.GetProperty(field).GetString(); SceneEventValidation.Identifier(text); return text!; }
    internal static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static InvalidDataException Invalid() => new("claude_recording_unconfirmed");
    private sealed class Entry(SceneEvent observed, string canonical, ProjectionDisposition projection, string path, long ordinal)
    {
        internal long Ordinal { get; } = ordinal;
        internal SceneEvent Event { get; } = observed;
        internal string Canonical { get; } = canonical;
        internal ProjectionDisposition Projection { get; } = projection;
        internal string Path { get; } = path;
        internal Task Intent { get; set; } = Task.CompletedTask;
        internal Task<RecordedEvent>? Response;
        internal Task? SavedReceipt;
        internal Task? RejectedReceipt;
        internal RecordedEvent? Receipt;
        internal bool Confirmed;
    }
}
