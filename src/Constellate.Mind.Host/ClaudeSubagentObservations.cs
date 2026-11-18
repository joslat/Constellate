using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>Original trusted observer attachment. Persist these metadata with the capture; do not recreate its timestamp on reopen.</summary>
public sealed class ClaudeSubagentObserverBinding
{
    public string NativeRootId { get; }
    public DateTimeOffset ObserverAttachedAt { get; }
    public ClaudeSubagentObserverBinding(string nativeRootId, DateTimeOffset observerAttachedAt)
    {
        SceneEventValidation.Identifier(nativeRootId);
        if (observerAttachedAt == default) throw new ArgumentException("An actual observer attachment timestamp is required.", nameof(observerAttachedAt));
        NativeRootId = nativeRootId; ObserverAttachedAt = observerAttachedAt;
    }
    public override string ToString() => "One trusted Claude subagent observer binding";
}

public sealed record ClaudeSubagentObservationReceipt(
    [property: JsonPropertyName("group")] RecordedEvent Group,
    [property: JsonPropertyName("observation")] RecordedEvent Observation);

/// <summary>One fixed hook wire and trusted scope, not a general event/RPC adapter.</summary>
internal sealed class ClaudeSubagentObservations(IMindStore store, MindDispatcher dispatcher, string workspace, IReadOnlyList<SourceRegistration> sources)
{
    private sealed class Scope(SourceRegistration registration)
    {
        internal SourceRegistration Registration { get; } = registration;
        internal SemaphoreSlim Serial { get; } = new(1, 1);
        internal RecordedEvent? Group { get; set; }
    }
    private readonly Dictionary<string, Scope> scopes = sources.Where(source => source.SubagentObserver is not null)
        .ToDictionary(source => source.Owner, source => new Scope(source), StringComparer.Ordinal);

    private Scope RequireScope(SourceRegistration caller) => scopes.TryGetValue(caller.Owner, out var scope) && ReferenceEquals(caller, scope.Registration)
        ? scope : throw new MindStoreException(MindStoreError.Forbidden, "A registered Claude subagent observer is required.");

    internal async Task<ClaudeSubagentObservationReceipt> ObserveAsync(SourceRegistration caller, JsonElement input, CancellationToken ct)
    {
        var scope = RequireScope(caller);
        WireInput.Object(input, "invocationId", "nativeRootId", "event", "nativeAgentId", "observedAt", "agentType");
        var invocation = Identifier(input, "invocationId");
        var nativeRoot = Identifier(input, "nativeRootId");
        var kind = WireInput.Text(input, "event");
        var agent = Identifier(input, "nativeAgentId");
        if (nativeRoot != caller.SubagentObserver!.NativeRootId)
            throw new MindStoreException(MindStoreError.Forbidden, "The hook does not match its registered native root.");
        if (kind is not ("SubagentStart" or "SubagentStop")) WireInput.Invalid();
        var at = Timestamp(input, "observedAt");
        string? role = null;
        if (input.TryGetProperty("agentType", out _))
        {
            if (kind != "SubagentStart") WireInput.Invalid();
            role = Identifier(input, "agentType");
        }
        var group = GroupIntent(caller);
        var run = group.Payload.GetProperty("Run").GetProperty("id").GetString()!;
        var member = MindDispatcher.StableIdentity("subagent-member", workspace, caller.Owner, caller.Session!, nativeRoot, agent);
        var payload = new Dictionary<string, object> { ["runProtocol"] = "observed-subagents-v1", ["Run"] = new { id = run } };
        var child = new Dictionary<string, object> { ["id"] = member };
        if (role is not null) child["role"] = role;
        payload["Member"] = child;
        var observed = new SceneEvent(0, MindDispatcher.StableIdentity("subagent-hook", workspace, caller.Owner, caller.Session!, invocation),
            at, workspace, caller.Session, HarnessId.ClaudeCode,
            kind == "SubagentStart" ? SceneKind.RunMemberStarted : SceneKind.RunMemberEnded, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        SceneEventValidation.ValidatePayload(observed);
        await scope.Serial.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            // Stable attachment time makes this identical across concurrent first starts and host restarts.
            scope.Group ??= kind == "SubagentStart" ? await AppendAsync(caller, group, null, ct).ConfigureAwait(false)
                : await ExistingGroupAsync(caller, group, ct).ConfigureAwait(false);
            if (scope.Group is null) throw new MindStoreException(MindStoreError.NotFound, "An observed group/member start is required.");
            var receipt = await AppendAsync(caller, observed, member, ct).ConfigureAwait(false);
            return new(scope.Group, receipt);
        }
        finally { scope.Serial.Release(); }
    }

    // Application-only positive original-root-close observation; no HTTP/body operation can end a group.
    internal async Task<RecordedEvent?> RootClosedAsync(SourceRegistration caller, DateTimeOffset observedAt, CancellationToken ct)
    {
        var scope = RequireScope(caller);
        if (observedAt == default) throw new ArgumentException("An actual original root-close observation time is required.", nameof(observedAt));
        await scope.Serial.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var group = GroupIntent(caller);
            // The derived observer scope can be empty. Persist its closure even before a first child,
            // so a queued or reopened start cannot outlive the positively closed original root.
            scope.Group ??= await AppendAsync(caller, group, null, ct).ConfigureAwait(false);
            var ended = new SceneEvent(0, MindDispatcher.StableIdentity("subagent-closed", workspace, caller.Owner, caller.Session!), observedAt,
                workspace, caller.Session, HarnessId.ClaudeCode, SceneKind.RunEnded, Observed.Observed,
                JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1",
                    Run = new { id = group.Payload.GetProperty("Run").GetProperty("id").GetString() } }));
            return await AppendAsync(caller, ended, null, ct).ConfigureAwait(false);
        }
        finally { scope.Serial.Release(); }
    }

    private SceneEvent GroupIntent(SourceRegistration caller) => new(0,
        MindDispatcher.StableIdentity("subagent-attached", workspace, caller.Owner, caller.Session!), caller.SubagentObserver!.ObserverAttachedAt,
        workspace, caller.Session, HarnessId.ClaudeCode, SceneKind.RunStarted, Observed.Observed,
        JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new
        { id = MindDispatcher.StableIdentity("subagent-group", workspace, caller.Owner, caller.Session!, caller.SubagentObserver.NativeRootId), origin = "derived-session-group" } }));

    private async Task<RecordedEvent?> ExistingGroupAsync(SourceRegistration caller, SceneEvent group, CancellationToken ct)
    {
        long after = 0;
        while (true)
        {
            var page = await store.ReadEventsAsync(after, 256, ct).ConfigureAwait(false);
            if (page.Items.Any(item => item.Event.SourceId == group.SourceId))
                return await AppendAsync(caller, group, null, ct).ConfigureAwait(false); // Revalidate ownership before returning an existing receipt.
            if (page.NextAfterSeq is not { } next) return null;
            if (next <= after) throw new MindStoreException(MindStoreError.DataIntegrityError, "The event page did not advance.");
            after = next;
        }
    }

    private async Task<RecordedEvent> AppendAsync(SourceRegistration caller, SceneEvent observed, string? member, CancellationToken ct)
    {
        var run = observed.Payload.GetProperty("Run").GetProperty("id").GetString()!;
        var context = new EventContext(workspace, caller.Session, caller.Harness, caller.Owner, Observed.Observed,
            EventCapabilities.Runs | EventCapabilities.HostIdentity) { Run = new(run, member) };
        var receipt = await dispatcher.RecordAsync(observed, context, ct).ConfigureAwait(false);
        if (receipt?.Receipt is null || receipt.Event is null || receipt.Metadata is null || receipt.Receipt.Seq <= 0 ||
            receipt.Event.Seq != receipt.Receipt.Seq || receipt.Receipt.SourceId != observed.SourceId || receipt.Receipt.Workspace != workspace ||
            string.IsNullOrWhiteSpace(receipt.Receipt.Id) || receipt.Metadata.Projection != ProjectionDisposition.Applied ||
            receipt.Event.How != Observed.Observed || !receipt.Event.At.EqualsExact(observed.At) ||
            SceneEventJson.CanonicalContent(receipt.Event, Observed.Observed) != SceneEventJson.CanonicalContent(observed, Observed.Observed))
            throw new MindStoreException(MindStoreError.DataIntegrityError, "The exact observed run receipt was not confirmed.");
        return receipt;
    }

    private static string Identifier(JsonElement value, string name)
    { var text = WireInput.Text(value, name); SceneEventValidation.Identifier(text); return text; }
    private static DateTimeOffset Timestamp(JsonElement value, string name)
    {
        var text = WireInput.Text(value, name);
        if (!(text.EndsWith('Z') || text.Length >= 6 && text[^6] is '+' or '-' && text[^3] == ':') ||
            !value.GetProperty(name).TryGetDateTimeOffset(out var at) || at == default) WireInput.Invalid();
        return value.GetProperty(name).GetDateTimeOffset();
    }
}
