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
    private readonly Dictionary<long, CliRetainedFrame> frames = [];
    private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim serial = new(1, 1);
    private bool integrityFailed;
    internal bool Unavailable { get; private set; }
    internal int FrameCount => frames.Count;
    internal bool ReceiptsConfirmed => !Unavailable && entries.Values.All(entry => entry.Confirmed);
    internal bool Contains(SceneEvent observed) => entries.TryGetValue(observed.SourceId, out var entry) &&
        entry.Confirmed && entry.Canonical == SceneEventJson.CanonicalContent(observed, Observed.Observed);

    internal CliEventRecorder(string directory, string run, StandardCliBinding binding, ClaudeEventSink sink, TimeSpan timeout)
    {
        this.directory = Path.Combine(directory, "cli-recording"); this.run = run; this.binding = binding; this.sink = sink; this.timeout = timeout;
        StandardCliLaunch.RealPath(this.directory);
        if (Path.Exists(this.directory)) throw Invalid();
        Directory.CreateDirectory(this.directory);
    }

    internal async Task<CliRetainedFrame> RetainFrameAsync(ReadOnlyMemory<byte> input, long ordinal, DateTimeOffset receivedAt)
    {
        if (integrityFailed) throw Invalid();
        if (ordinal <= 0 || receivedAt == default || input.Length is < 1 or > 262144) throw Invalid();
        if (frames.TryGetValue(ordinal, out var previous))
        {
            if (!previous.ReceivedAt.EqualsExact(receivedAt) || !previous.Bytes.Span.SequenceEqual(input.Span)) { integrityFailed = Unavailable = true; throw Invalid(); }
            await previous.Writing.WaitAsync(timeout); return previous;
        }
        if (ordinal != frames.Count + 1L || frames.Count >= 4096) { integrityFailed = Unavailable = true; throw Invalid(); }
        var frame = new CliRetainedFrame(ordinal, receivedAt, input.ToArray());
        frames.Add(ordinal, frame); // Run/ordinal immutability is established before parsing or deriving kind/block IDs.
        frame.Writing = WriteNewAsync(Path.Combine(directory, ordinal.ToString("D20") + ".frame"), frame.Bytes);
        try
        {
            await frame.Writing.WaitAsync(timeout);
            using var document = JsonDocument.Parse(frame.Bytes);
            CliJson.RejectDuplicates(document.RootElement);
            if (document.RootElement.ValueKind != JsonValueKind.Object) throw Invalid();
            frame.Json = document.RootElement.Clone(); return frame;
        }
        catch { integrityFailed = Unavailable = true; throw Invalid(); }
    }

    internal async Task<RecordedEvent> FrameEventAsync(CliRetainedFrame frame, SceneKind kind, int? blockIndex = null,
        string? toolCall = null, string? toolName = null)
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
            if (json.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.Object) Optional("messageId", message, "id");
            if (blockIndex is not null) cli["blockIndex"] = blockIndex;
            if (toolCall is not null) cli["toolCallId"] = toolCall;
            if (toolName is not null) cli["toolName"] = toolName;
            var source = "cli:frame:" + Hash(run + "\0" + frame.Ordinal + "\0" + kind + "\0" + blockIndex);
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
        return await RecordAsync(observed, ProjectionDisposition.RawOnly);
    }

    internal async Task<RecordedEvent> RecordAsync(SceneEvent observed, ProjectionDisposition projection)
    {
        SceneEventValidation.ValidatePayload(observed);
        await serial.WaitAsync();
        try
        {
            if (integrityFailed) throw Invalid();
            var canonical = SceneEventJson.CanonicalContent(observed, Observed.Observed);
            if (!entries.TryGetValue(observed.SourceId, out var entry))
            {
                var prefix = Path.Combine(directory, Hash(observed.SourceId));
                entry = new(observed, canonical, projection, prefix);
                entries.Add(observed.SourceId, entry);
                entry.Intent = WriteNewAsync(prefix + ".pending.json", Encoding.UTF8.GetBytes(SceneEventJson.Serialize(observed)));
            }
            else if (entry.Canonical != canonical || entry.Projection != projection) { integrityFailed = Unavailable = true; throw Invalid(); }
            return await ConfirmAsync(entry, false);
        }
        finally { serial.Release(); }
    }

    internal async Task FlushAsync()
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
        if (entry.Confirmed) return entry.Receipt!;
        try
        {
            await entry.Intent.WaitAsync(timeout);
            StandardCliLaunch.RealPath(entry.Path + ".pending.json");
            if (!(await File.ReadAllBytesAsync(entry.Path + ".pending.json")).AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(SceneEventJson.Serialize(entry.Event))))
            { integrityFailed = true; throw Invalid(); }
            if (retry && entry.Response is { IsCompleted: true } && !entry.Response.IsCompletedSuccessfully) entry.Response = null;
            entry.Response ??= Task.Run(() => sink(entry.Event, CancellationToken.None));
            var receipt = await entry.Response.WaitAsync(timeout);
            try { RequireReceipt(entry.Event, receipt, entry.Projection); }
            catch { integrityFailed = true; throw; }
            entry.Receipt = receipt;
            entry.SavedReceipt ??= WriteNewAsync(entry.Path + ".receipt.json", JsonSerializer.SerializeToUtf8Bytes(receipt.Receipt));
            await entry.SavedReceipt.WaitAsync(timeout); entry.Confirmed = true; return receipt;
        }
        catch { Unavailable = true; throw Invalid(); }
    }

    internal static void RequireReceipt(SceneEvent expected, RecordedEvent actual, ProjectionDisposition projection)
    {
        if (actual?.Event is null || actual.Receipt is null || actual.Metadata is null || actual.Receipt.Seq <= 0 ||
            actual.Event.Seq != actual.Receipt.Seq || actual.Receipt.SourceId != expected.SourceId || actual.Event.SourceId != expected.SourceId ||
            actual.Receipt.Workspace != expected.Workspace || string.IsNullOrWhiteSpace(actual.Receipt.Id) || actual.Metadata.Projection != projection ||
            actual.Event.How != Observed.Observed || SceneEventJson.CanonicalContent(expected, Observed.Observed) != SceneEventJson.CanonicalContent(actual.Event, Observed.Observed))
            throw Invalid();
    }

    public async ValueTask DisposeAsync()
    {
        await serial.WaitAsync();
        try
        {
            var originals = frames.Values.Select(frame => frame.Writing).Concat(entries.Values.SelectMany(entry =>
                new Task?[] { entry.Intent, entry.Response, entry.SavedReceipt }.OfType<Task>())).ToArray();
            try { await Task.WhenAll(originals); } catch { /* No pending original is abandoned; failures remain unavailable. */ }
        }
        finally { serial.Release(); }
    }

    private static async Task WriteNewAsync(string path, ReadOnlyMemory<byte> bytes)
    {
        StandardCliLaunch.RealPath(path);
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.WriteAsync(bytes); await file.FlushAsync(); file.Flush(true);
    }
    internal static string RequiredText(JsonElement value, string field)
    { var text = value.GetProperty(field).GetString(); SceneEventValidation.Identifier(text); return text!; }
    internal static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static InvalidDataException Invalid() => new("claude_recording_unconfirmed");
    private sealed class Entry(SceneEvent observed, string canonical, ProjectionDisposition projection, string path)
    {
        internal SceneEvent Event { get; } = observed;
        internal string Canonical { get; } = canonical;
        internal ProjectionDisposition Projection { get; } = projection;
        internal string Path { get; } = path;
        internal Task Intent { get; set; } = Task.CompletedTask;
        internal Task<RecordedEvent>? Response;
        internal Task? SavedReceipt;
        internal RecordedEvent? Receipt;
        internal bool Confirmed;
    }
}
