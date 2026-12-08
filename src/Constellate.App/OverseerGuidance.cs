using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

internal sealed record OverseerGuidance(string Title, string Detail, string? Revision = null,
    string? Packet = null, string? Draft = null)
{
    internal static OverseerGuidance? At(ReplayScene scene, SessionNode session)
    {
        if (scene.IsArchivedTask(session.Task) || scene.SessionEndRequests.ContainsKey(session.Id) ||
            session.Task is { } task && scene.TaskCompletions.ContainsKey(task))
            return null;

        var pending = scene.PendingProposals.LastOrDefault(rule => rule.Proposer == session.Id);
        if (pending is not null)
            return new("Human review pending", "Inspect the recorded proposal and its supporting evidence.", pending.Id);

        var command = scene.SessionCommands.Values.LastOrDefault(item => item.Session == session.Id);
        var facts = command is null ? [] : scene.SessionCommandFacts.Where(fact => fact.Id == command.Id).Select(fact => fact.Fact).ToArray();
        if (command?.Action == SessionCommandEvent.Interrupt)
            return !facts.Contains(SessionCommandEvent.ControlAccepted) && !facts.Contains(SessionCommandEvent.ControlRejected) &&
                !facts.Contains(SessionCommandEvent.DispatchSkipped) && !facts.Contains(SessionCommandEvent.ProcessEnded)
                ? new("Interrupt reply unconfirmed", "Review the original request and retained evidence in Session Commands.")
                : null;
        if (command is not null && !facts.Contains(SessionCommandEvent.TurnSucceeded) && !facts.Contains(SessionCommandEvent.TurnFailed) &&
            !facts.Contains(SessionCommandEvent.DispatchSkipped) && !facts.Contains(SessionCommandEvent.ProcessEnded))
            return !facts.Contains(SessionCommandEvent.InputEcho)
                ? new("Follow-up acknowledgement unconfirmed", "Review the original request and retained evidence in Session Commands.")
                : null;

        var replaced = scene.Heads.Select(pair => scene.Rules.GetValueOrDefault(pair.Value))
            .OfType<RuleNode>()
            .Where(rule => rule is { State: "approved", Basis: "user-stated", WordsId: { } words, Text: { } text } &&
                scene.RuleRetractionFor(rule.Id)?.Review is null &&
                scene.Words.TryGetValue(words, out var original) && original.Author == "you" && original.Text == text)
            .OrderByDescending(rule => rule.At).ThenBy(rule => rule.Key, StringComparer.Ordinal);
        foreach (var head in replaced)
        {
            if (!scene.StaleHolders(head.Key).Any(holder => holder.Id == session.Id)) continue;
            var ancestors = scene.Ancestors(head.Id);
            var delivery = scene.Deliveries.LastOrDefault(item => item.Session == session.Id && ancestors.Contains(item.Revision));
            if (delivery is null) continue;
            // Every kind and every scope (W5): a rule reads as it always has; a practice, a preference or an item kept for this
            // task says what it is.
            var kind = MemoryProjection.KindName(head.Kind).ToLowerInvariant();
            return new("An approved " + kind + " replaced a delivered revision",
                $"The ledger shows an earlier revision of {head.Key}{MemoryProjection.ForScope(head)} delivered to this session.",
                head.Id, delivery.Packet, FollowUp(session, head.Key, kind));
        }

        // A personal item the owner has since kept with newer words, when no local item overrides it for this session (W5).
        foreach (var (key, headId) in scene.PersonalHeads.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (scene.OverriddenBy(key, session.Task) is not null || !scene.PersonalRevisions.TryGetValue(headId, out var head) ||
                !scene.PersonalStaleHolders(key).Any(holder => holder.Id == session.Id)) continue;
            var ancestors = scene.Ancestors(headId);
            var delivery = scene.Deliveries.LastOrDefault(item => item.Session == session.Id && ancestors.Contains(item.Revision));
            if (delivery is null) continue;
            var kind = MemoryProjection.KindName(head.Kind).ToLowerInvariant();
            return new("Newer words of your personal " + kind + " replaced a delivered revision",
                $"The ledger shows earlier words of your personal {kind} {key} delivered to this session.", headId, delivery.Packet, FollowUp(session, key, kind));
        }

        if (session.Ended is not null && session.Task is { } owned && scene.TaskBriefs.ContainsKey(owned))
            return new("Session ended with the task still open", "Review the recorded evidence and decide how to finish the task.");
        return facts.Contains(SessionCommandEvent.TurnFailed)
            ? new("Review the failed turn", "Inspect the recorded result and related evidence.")
            : null;
    }

    private static string? FollowUp(SessionNode session, string key, string kind) => session.Ended is null
        ? $"Use the Constellate read_decision tool to retrieve the current {kind} for this exact key: {JsonSerializer.Serialize(key)}. " +
          "Read it and explain what it changes in your plan. Leave the checkout and shared rules untouched."
        : null;
}
