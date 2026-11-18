using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    private static bool WorktreeObservation(SceneEvent observed)
    {
        var payload = observed.Payload;
        if (!payload.TryGetProperty("worktreeProtocol", out _)) return false;
        OneOf(payload, "worktreeProtocol", "worktree-v1");
        RequireSession(observed);
        if (observed.At == default) Invalid("A checkout observation requires its actual timestamp.");
        Object(payload, ["worktreeProtocol", "Worktree"]);
        var worktree = payload.GetProperty("Worktree");
        Object(worktree, ["id", "repository", "folder", "branch"]);
        Identifier(worktree, "id"); Identifier(worktree, "repository");
        if (worktree.GetProperty("id").GetString() == worktree.GetProperty("repository").GetString())
            Invalid("Checkout and repository identities must differ.");
        CheckoutLabel(worktree, "folder", folder: true);
        if (worktree.GetProperty("branch").ValueKind != JsonValueKind.Null)
            CheckoutLabel(worktree, "branch", folder: false);
        return true;
    }

    private static void CheckoutLabel(JsonElement worktree, string name, bool folder)
    {
        Text(worktree, name, ContractLimits.MaxIdentifierLength);
        var label = worktree.GetProperty(name).GetString()!;
        if (label.Any(char.IsControl) || label.Contains('\\') || label.Contains(':') ||
            label.StartsWith('/') || folder && (label.Contains('/') || label is "." or ".."))
            Invalid("A checkout label must not contain a local path or control characters.");
    }
}
