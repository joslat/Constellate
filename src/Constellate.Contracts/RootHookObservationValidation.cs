using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    /// <summary>Literal root callback provenance; never completion, text projection or native emission time.</summary>
    private static void RootHookObservation(SceneEvent observed, JsonElement hook)
    {
        RequireSession(observed);
        if (observed.Harness != HarnessId.ClaudeCode || observed.Kind != SceneKind.HarnessObserved ||
            observed.How != Observed.Observed || observed.At == default)
            Invalid("Root hook metadata requires a literal scoped Claude harness observation.");
        Object(observed.Payload, ["Hook"]);
        Object(hook, ["protocol", "run", "ordinal", "receivedAt", "frameDigest", "frameBytes", "event", "nativeSessionId"],
            ["nativePromptId", "stopHookActive"]);
        OneOf(hook, "protocol", "claude-code-root-hook-v1");
        OneOf(hook, "event", "UserPromptSubmit", "Stop");
        Identifier(hook, "run"); Identifier(hook, "nativeSessionId");
        Integer(hook.GetProperty("ordinal"), 1);
        Integer(hook.GetProperty("frameBytes"), 1, 262144);
        PrimaryTimestamp(hook, "receivedAt", observed.At);
        Text(hook, "frameDigest", 71);
        var digest = hook.GetProperty("frameDigest").GetString()!;
        if (digest.Length != 71 || !digest.StartsWith("sha256:", StringComparison.Ordinal) ||
            digest.AsSpan(7).ContainsAnyExcept("0123456789abcdef"))
            Invalid("A hook frame requires a complete lowercase SHA-256 digest.");
        if (hook.TryGetProperty("nativePromptId", out var prompt) && prompt.ValueKind != JsonValueKind.Null)
            GuidReference(hook, "nativePromptId");
        if (hook.GetProperty("event").GetString() == "Stop") Boolean(hook, "stopHookActive");
        else if (hook.TryGetProperty("stopHookActive", out _))
            Invalid("Only a Stop notification carries stopHookActive.");
    }
}