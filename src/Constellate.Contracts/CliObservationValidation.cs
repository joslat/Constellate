using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    /// <summary>Receipt metadata only; native time and domain authority are never inferred.</summary>
    private static void CliObservation(SceneEvent observed, JsonElement cli)
    {
        RequireSession(observed);
        if (observed.Harness != HarnessId.ClaudeCode || observed.Kind is not (SceneKind.HarnessObserved or
            SceneKind.TurnStarted or SceneKind.TurnEnded or SceneKind.ToolCalled or SceneKind.ToolReturned))
            Invalid("CLI observations require a supported raw Claude scene kind.");
        Object(observed.Payload, ["Cli"]);
        Object(cli, ["protocol", "run", "ordinal", "receivedAt", "frameDigest", "frameBytes", "type"],
            ["subtype", "nativeSessionId", "nativeEventId", "reportedAt", "messageId", "parentToolUseId",
                "toolCallId", "toolName", "blockIndex"]);
        OneOf(cli, "protocol", "claude-code-stream-json-v1");
        Identifier(cli, "run"); Identifier(cli, "type");
        Integer(cli.GetProperty("ordinal"), 1);
        Integer(cli.GetProperty("frameBytes"), 1, 262144);
        PrimaryTimestamp(cli, "receivedAt", observed.At);
        if (observed.At == default) Invalid("A CLI observation requires its actual receipt timestamp.");
        Text(cli, "frameDigest", 71);
        var digest = cli.GetProperty("frameDigest").GetString()!;
        if (digest.Length != 71 || !digest.StartsWith("sha256:", StringComparison.Ordinal) ||
            digest.AsSpan(7).ContainsAnyExcept("0123456789abcdef")) Invalid("A CLI frame requires a full lowercase SHA-256 digest.");

        foreach (var field in new[] { "subtype", "nativeSessionId", "messageId", "parentToolUseId", "toolCallId", "toolName" })
            if (cli.TryGetProperty(field, out var value) && value.ValueKind != JsonValueKind.Null) Identifier(cli, field);
        if (cli.TryGetProperty("nativeEventId", out var nativeId) && nativeId.ValueKind != JsonValueKind.Null)
            GuidReference(cli, "nativeEventId");
        if (cli.TryGetProperty("reportedAt", out var reported) && reported.ValueKind != JsonValueKind.Null)
            _ = Timestamp(cli, "reportedAt");
        if (cli.TryGetProperty("blockIndex", out var block) && block.ValueKind != JsonValueKind.Null)
            Integer(block, 0, int.MaxValue);
    }
}
