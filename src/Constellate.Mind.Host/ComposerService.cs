using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind;

namespace Constellate.Mind.Host;

/// <summary>Application-only composer API. It is deliberately absent from HTTP routes and MCP tools.</summary>
public sealed partial class ComposerService(IMindStore store, string workspace, HarnessId harness = HarnessId.Copilot)
{
    public async Task<Revision> ApproveAsync(string candidateId, string interactionId, string exactWords,
        DateTimeOffset capturedAt, CancellationToken ct = default)
    {
        SceneEventValidation.Identifier(candidateId);
        SceneEventValidation.Identifier(interactionId);
        MindPolicy.ValidateText(exactWords);
        var observed = new SceneEvent(0, MindDispatcher.StableIdentity("composer-words", workspace, interactionId),
            capturedAt, workspace, null, harness, SceneKind.TurnEnded, Observed.Observed,
            JsonSerializer.SerializeToElement(new { Interaction = new { id = interactionId, author = "you", text = exactWords, at = capturedAt } }));
        var context = new EventContext(workspace, null, harness, "constellate-composer", Observed.Observed,
            EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity);
        context.ValidateScope(observed);
        SceneEventValidation.ValidatePayload(observed);
        await store.RecordAsync(observed, context, ct);
        return await store.ApproveRevisionAsync(candidateId, new InteractionRef(interactionId), ct);
    }
}
