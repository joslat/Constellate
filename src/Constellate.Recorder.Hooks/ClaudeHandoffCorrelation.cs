using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

internal static class ClaudeHandoffCorrelation
{
    internal static void RequireRequest(ClaudeHandoffOptions options, IReadOnlyList<RecordedEvent> records)
    {
        Validate(records, options.Binding.Workspace);
        if (records.Count(record => record.Event.Kind == SceneKind.HandoffRequested && record.Metadata.Projection == ProjectionDisposition.Applied &&
            record.Event.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal) && record.Event.Session == options.Handoff.GetProperty("from").GetString() &&
            record.Event.Harness is not (HarnessId.None or HarnessId.ClaudeCode) && record.Event.Payload.TryGetProperty("handoverProtocol", out _) &&
            JsonElement.DeepEquals(record.Event.Payload.GetProperty("Handoff"), options.Handoff)) != 1) throw Invalid();
        if (records.Any(record => record.Event.Session == options.Binding.Session && record.Metadata.Projection == ProjectionDisposition.Applied)) throw Invalid();
    }

    internal static async Task RequireAsync(ClaudeHandoffOptions options, ClaudeHandoffObservation observed,
        IReadOnlyList<RecordedEvent> before, IReadOnlyList<RecordedEvent> after,
        Func<string, CancellationToken, Task<Packet>> issuedPacket, CancellationToken ct)
    {
        Validate(after, options.Binding.Workspace);
        if (after.Count < before.Count) throw Invalid();
        for (var index = 0; index < before.Count; index++)
            if (before[index].Receipt != after[index].Receipt || before[index].Metadata.Projection != after[index].Metadata.Projection ||
                SceneEventJson.Serialize(before[index].Event) != SceneEventJson.Serialize(after[index].Event)) throw Invalid();
        var context = after.SingleOrDefault(record => record.Event.SourceId == observed.ContextSourceId) ?? throw Invalid();
        RequireRecipient(options, context);
        var payload = context.Event.Payload;
        if (context.Event.Kind != SceneKind.ToolReturned || !payload.TryGetProperty("handoverProtocol", out _) ||
            payload.GetProperty("tool").GetString() != "read_handover" || payload.GetProperty("Handoff").GetProperty("id").GetString() != options.Handoff.GetProperty("id").GetString() ||
            !payload.GetProperty("requiredKeys").EnumerateArray().Select(key => key.GetString()!).Order(StringComparer.Ordinal).SequenceEqual(observed.RequiredKeys.Order(StringComparer.Ordinal))) throw Invalid();
        foreach (var read in observed.Reads)
        {
            var matches = after.Where(record => record.Event.Kind == SceneKind.ToolReturned && record.Event.Payload.TryGetProperty("tool", out var tool) &&
                tool.GetString() == "read_decision" && record.Event.Payload.GetProperty("Packet").GetProperty("id").GetString() == read.Packet.Id).ToArray();
            if (matches.Length != 1) throw Invalid();
            var receipt = matches[0]; RequireRecipient(options, receipt);
            if (receipt.Event.Seq <= context.Event.Seq || receipt.Event.Payload.GetProperty("key").GetString() != read.Key ||
                receipt.Event.Payload.GetProperty("Revision").GetProperty("id").GetString() != read.Packet.Includes[0].Id ||
                receipt.Event.Payload.GetProperty("basis").GetString() != "tool returned") throw Invalid();
            var actual = await issuedPacket(read.Packet.Id, ct).ConfigureAwait(false); ct.ThrowIfCancellationRequested();
            if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(read.Packet, SceneEventJson.Options), JsonSerializer.SerializeToElement(actual, SceneEventJson.Options))) throw Invalid();
        }
        if (!observed.RequiredKeys.Order(StringComparer.Ordinal).SequenceEqual(observed.Reads.Select(read => read.Key).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))) throw Invalid();
        ct.ThrowIfCancellationRequested();
    }

    internal static void RequireLifecycle(ClaudeHandoffOptions options, RecordedEvent record, SceneKind kind, DateTimeOffset at)
    {
        RequireRecipient(options, record);
        if (record.Event.Kind != kind || !record.Event.At.EqualsExact(at) || kind == SceneKind.SessionStarted &&
            (!record.Event.Payload.TryGetProperty("Task", out var task) || task.GetProperty("id").GetString() != options.TaskId)) throw Invalid();
    }
    private static void RequireRecipient(ClaudeHandoffOptions options, RecordedEvent record)
    {
        SceneEventValidation.ValidateEnvelope(record.Event); SceneEventValidation.ValidatePayload(record.Event);
        if (record.Metadata.Projection != ProjectionDisposition.Applied || record.Event.Session != options.Binding.Session || record.Event.Harness != HarnessId.ClaudeCode ||
            record.Event.Workspace != options.Binding.Workspace || record.Event.How != Observed.Observed ||
            record.Event.Seq <= 0 || string.IsNullOrWhiteSpace(record.Receipt.Id) ||
            !record.Event.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal) || record.Receipt.Workspace != record.Event.Workspace ||
            record.Receipt.SourceId != record.Event.SourceId || record.Receipt.Seq != record.Event.Seq) throw Invalid();
    }
    private static void Validate(IReadOnlyList<RecordedEvent> records, string workspace)
    {
        long previous = 0; var sources = new HashSet<string>(StringComparer.Ordinal); var receipts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var record in records)
        {
            SceneEventValidation.ValidatePayload(record.Event);
            if (record.Event.Workspace != workspace || record.Event.Seq <= previous || !sources.Add(record.Event.SourceId) || !receipts.Add(record.Receipt.Id) ||
                string.IsNullOrWhiteSpace(record.Receipt.Id) || record.Receipt.Workspace != workspace || record.Receipt.SourceId != record.Event.SourceId || record.Receipt.Seq != record.Event.Seq) throw Invalid();
            previous = record.Event.Seq;
        }
    }
    private static InvalidDataException Invalid() => new("claude_handoff_correlation_unconfirmed");
}
