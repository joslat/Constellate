using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    /// <summary>
    /// The personal overlay (W5): copy one of the owner's personal items into this workspace's working store, read-only, with
    /// the home store's revision id and words exactly, or withdraw the copy of a key the personal mind no longer holds.
    /// </summary>
    private static bool PersonalOverlay(SceneEvent observed)
    {
        if (observed.Kind != SceneKind.PersonalItemOverlaid || observed.Session is not null || observed.Harness != HarnessId.None ||
            observed.At == default || observed.How != Observed.Observed ||
            !observed.SourceId.StartsWith(PersonalOverlayEvent.SourcePrefix, StringComparison.Ordinal))
            Invalid("A personal overlay requires an observed sessionless host action.");
        var payload = observed.Payload;
        var copy = IsString(payload, "action", PersonalOverlayEvent.Copy);
        Object(payload, copy ? ["personalOverlayProtocol", "action", "Personal", "Revision"] : ["personalOverlayProtocol", "action", "Personal"]);
        OneOf(payload, "personalOverlayProtocol", PersonalOverlayEvent.Protocol);
        OneOf(payload, "action", PersonalOverlayEvent.Copy, PersonalOverlayEvent.Withdraw);
        var personal = payload.GetProperty("Personal");
        Object(personal, copy ? ["key", "kind", "item"] : ["key"]);
        Identifier(personal, "key");
        if (!copy) return true;
        OneOf(personal, "kind", DecisionKind.Rule, DecisionKind.Preference, DecisionKind.Practice);
        Identifier(personal, "item");
        var revision = payload.GetProperty("Revision");
        Object(revision, ["id", "text", "basis", "state", "at"]);
        Identifier(revision, "id");
        Text(revision, "text", ContractLimits.MaxRevisionTextLength);
        OneOf(revision, "basis", "user-stated");
        OneOf(revision, "state", "approved");
        if (Timestamp(revision, "at") > observed.At) Invalid("A personal item cannot be copied before it was kept.");
        return true;
    }
}
