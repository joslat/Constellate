using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    private static bool RuleRetraction(SceneEvent observed)
    {
        if (observed.Harness != HarnessId.None || observed.Session is not null || observed.At == default ||
            observed.How != Observed.Observed)
            Invalid("Rule retraction requires an observed sessionless host action.");

        var payload = observed.Payload;
        Object(payload, ["Retraction", "action"], ["Revision", "reason", "Review"]);
        var retraction = payload.GetProperty("Retraction");
        Object(retraction, ["id"]);
        var id = CanonicalActionId(retraction, "id");
        OneOf(payload, "action", RuleRetractionEvent.Propose, RuleRetractionEvent.Approve, RuleRetractionEvent.Activate);
        var action = payload.GetProperty("action").GetString()!;
        if (observed.SourceId != RuleRetractionEvent.Source(id, action))
            Invalid("The retraction source must identify its action.");
        switch (action)
        {
            case RuleRetractionEvent.Propose:
                Object(payload, ["Retraction", "action", "Revision", "reason"]);
                IdObject(payload.GetProperty("Revision"));
                Text(payload, "reason", ContractLimits.MaxRevisionTextLength);
                break;
            case RuleRetractionEvent.Approve:
                Object(payload, ["Retraction", "action"]);
                break;
            case RuleRetractionEvent.Activate:
                Object(payload, ["Retraction", "action", "Review"]);
                var review = payload.GetProperty("Review");
                Object(review, ["commit", "tree", "noteDigest"]);
                var commit = GitObject(review, "commit");
                var tree = GitObject(review, "tree");
                if (commit.Length != tree.Length)
                    Invalid("The review commit and tree must use the same Git object format.");
                Text(review, "noteDigest", 71);
                if (!IsFullSha256Digest(review.GetProperty("noteDigest").GetString()))
                    Invalid("The review must identify the full SHA-256 of its committed note.");
                break;
        }
        return true;
    }

    private static string GitObject(JsonElement value, string name)
    {
        Text(value, name, 64);
        var identity = value.GetProperty(name).GetString()!;
        if (identity.Length is not (40 or 64) || identity.AsSpan().ContainsAnyExcept("0123456789abcdef"))
            Invalid("A review requires full lowercase Git object identities.");
        return identity;
    }
}
