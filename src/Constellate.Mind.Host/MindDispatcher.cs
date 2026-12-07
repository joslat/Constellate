using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind;

namespace Constellate.Mind.Host;

/// <summary>One protocol-independent dispatcher shared by HTTP and the official MCP SDK.</summary>
public sealed class MindDispatcher(IMindStore store, string workspace, HandoffService? handoffs = null)
{
    public async Task<object> CallAsync(SourceRegistration caller, string name, JsonElement arguments, CancellationToken ct)
    {
        if (!caller.CanUseTools || caller.Session is null)
            throw new MindStoreException(MindStoreError.Forbidden, "This source cannot call agent tools.");
        ct.ThrowIfCancellationRequested();
        if (handoffs?.IsRecipient(caller) == true)
            return await handoffs.CallAsync(caller, name, arguments, ct);
        if (caller.RuleReadOnly && name != "read_decision")
            throw new MindStoreException(MindStoreError.Forbidden, "This session looks up a named workspace rule.");
        if (caller.OwnedTask is not null && !AgentTools.IsWorkspaceTaskRead(name) && !(caller.CanPropose && AgentTools.IsWorkspaceTaskProposal(name)))
            throw new MindStoreException(MindStoreError.Forbidden, "This session can only read workspace rules.");
        if (name == "read_handover") throw new MindStoreException(MindStoreError.Forbidden, "Hand-over is unavailable in this scope.");
        var session = new SessionRef(workspace, caller.Session);
        switch (name)
        {
            case "read_decision":
                WireInput.Object(arguments, "key");
                var decision = WireInput.Text(arguments, "key");
                if (caller.ToolDecisionKey is { } allowedDecision && decision != allowedDecision)
                    throw new MindStoreException(MindStoreError.Forbidden, "This task role reads one decision.");
                return await store.ReadDecisionAsync(session, decision, ct);
            case "list_decisions":
                WireInput.Object(arguments, "task");
                var task = WireInput.Text(arguments, "task");
                if (caller.OwnedTask is { } ownedTask && task != ownedTask)
                    throw new MindStoreException(MindStoreError.Forbidden, "The request belongs to a different task.");
                var decisions = await store.ListDecisionsAsync(task, ct);
                // No words (LN1): the internal summary and the head's text stay in the host. Words reach a session only
                // through read_decision, which records the delivery.
                return decisions.Where(d => caller.ToolDecisionKey is null || d.Key == caller.ToolDecisionKey)
                    .Select(PublicDecision.Of).ToArray();
            case "read_evidence":
                WireInput.Object(arguments, "check");
                return await store.ReadEvidenceAsync(WireInput.Text(arguments, "check"), ct);
            case "propose_revision":
                WireInput.Object(arguments, "key", "text", "evidence", "kind", "scope");
                var key = WireInput.Text(arguments, "key");
                var text = WireInput.Text(arguments, "text", ContractLimits.MaxRevisionTextLength);
                if (!arguments.TryGetProperty("evidence", out var evidence) || evidence.ValueKind != JsonValueKind.Array ||
                    evidence.GetArrayLength() > ContractLimits.MaxEvidenceReferences) WireInput.Invalid();
                var references = evidence.EnumerateArray().Select(item =>
                {
                    WireInput.Object(item, "Check");
                    return new EvidenceRef(WireInput.Text(item, "Check"));
                }).ToArray();
                string? kind = null;
                if (arguments.TryGetProperty("kind", out _))
                {
                    kind = WireInput.Text(arguments, "kind");
                    if (!DecisionKind.IsKnown(kind)) WireInput.Invalid();
                }
                // A session may keep a new item for its own task only (W5); personal items come only from the owner's own act.
                string? scope = null;
                if (arguments.TryGetProperty("scope", out _))
                {
                    scope = WireInput.Text(arguments, "scope");
                    if (!DecisionScope.IsProposable(scope)) WireInput.Invalid();
                    if (scope == DecisionScope.Workspace) scope = null;
                }
                // What a session started from the app's form proposes is the person's, so it always waits for the composer:
                // on a new key it is kept as a rule unless a kind is named, and it never stands as an assumption.
                if (caller.OwnedTask is not null) kind ??= DecisionKind.Rule;
                return scope is null ? await store.ProposeRevisionAsync(session, key, text, references, kind, ct)
                    : await store.ProposeRevisionAsync(session, key, text, references, kind, scope, ct);
            default:
                throw new MindStoreException(MindStoreError.NotFound, "Tool is unavailable.");
        }
    }

    public Task<RecordedEvent> RecordAsync(SourceRegistration caller, SceneEvent observed, CancellationToken ct)
    {
        var how = caller.Capabilities == EventCapabilities.None ? Observed.Reported : Observed.Observed;
        var context = new EventContext(workspace, caller.Session, caller.Harness, caller.Owner, how, caller.Capabilities);
        return RecordAsync(observed, context, ct);
    }

    public Task<RecordedEvent> CheckAsync(SourceRegistration caller, JsonElement payload, CancellationToken ct)
    {
        if (!caller.Capabilities.HasFlag(EventCapabilities.Checks))
            throw new MindStoreException(MindStoreError.Forbidden, "A registered check runner is required.");
        WireInput.Object(payload, "Check", "Artifact");
        if (!payload.TryGetProperty("Check", out var check) || check.ValueKind != JsonValueKind.Object) WireInput.Invalid();
        var id = WireInput.Text(check, "id");
        if (!check.TryGetProperty("at", out var time) || time.ValueKind != JsonValueKind.String || !time.TryGetDateTimeOffset(out _)) WireInput.Invalid();
        var observed = new SceneEvent(0, StableIdentity("check", workspace, id), time.GetDateTimeOffset(),
            workspace, null, caller.Harness, SceneKind.CheckRecorded, Observed.Observed, payload);
        var context = new EventContext(workspace, null, caller.Harness, caller.Owner, Observed.Observed,
            EventCapabilities.Checks | EventCapabilities.HostIdentity);
        return RecordAsync(observed, context, ct);
    }

    internal Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        SceneEventValidation.ValidatePayload(observed);
        context.ValidateScope(observed);
        if (observed.Seq != 0) throw new MindStoreException(MindStoreError.InvalidInput, "Live input requires Seq zero.");
        return store.RecordAsync(observed with { How = context.NormalizedHow }, context, ct);
    }

    internal static string StableIdentity(string kind, params string[] parts)
    {
        var input = string.Concat(parts.Select(p => $"{Encoding.UTF8.GetByteCount(p)}:{p}"));
        return $"host:{kind}:{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input)))}";
    }
}

/// <summary>
/// One row of list_decisions (LN1): what a decision is and where it stands, never its words. Key, kind, scope, the head's
/// state and basis, and the head revision's id, so a session can tell whether the head changed since it read it. A session
/// that wants the words calls read_decision, which records that it received them.
/// </summary>
public sealed record PublicDecision(string Key, string Kind, string Scope, string State, string Basis, string Revision)
{
    internal static PublicDecision Of(DecisionSummary decision) => new(decision.Key, DecisionKind.Read(decision.Head.Kind),
        DecisionScope.Read(decision.Head.Scope), decision.Head.State, decision.Head.Basis, decision.Head.Id);
}
