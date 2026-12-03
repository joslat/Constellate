using System.Globalization;
using System.Security.Cryptography;
using System.Text;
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
                "toolCallId", "toolName", "blockIndex", "settings"]);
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
        if (cli.TryGetProperty("settings", out var settings)) CliSettingsObservation(observed, cli, settings);
    }

    private static void CliSettingsObservation(SceneEvent observed, JsonElement cli, JsonElement settings)
    {
        if (observed.Kind != SceneKind.HarnessObserved || observed.How != Observed.Observed ||
            !cli.TryGetProperty("nativeSessionId", out var session) || session.ValueKind != JsonValueKind.String ||
            HasAny(cli, "parentToolUseId", "toolCallId", "toolName", "blockIndex") ||
            observed.SourceId != CliFrameSourceId(cli.GetProperty("run").GetString()!, cli.GetProperty("ordinal").GetInt64(), observed.Kind))
            Invalid("CLI settings require a scoped native observation without tool fields.");

        if (IsString(cli, "type", "system") && IsString(cli, "subtype", "init"))
        {
            Object(settings, [], ["model", "permissionMode", "effort", "ruleReadOnly"]);
            if (!HasAny(settings, "model", "permissionMode", "effort", "ruleReadOnly")) Invalid("A setting observation requires a reported value.");
            foreach (var field in new[] { "model", "permissionMode", "effort" })
                if (settings.TryGetProperty(field, out var label) && ReadCliSettingLabel(label) is null)
                    Invalid("An observed settings label is invalid.");
            if (settings.TryGetProperty("ruleReadOnly", out var limited) && limited.ValueKind != JsonValueKind.True)
                Invalid("The optional rule-read capability requires a positive observation.");
            return;
        }

        if (!IsString(cli, "type", "result") || !IsString(cli, "subtype", "success"))
            Invalid("CLI settings require startup or successful result evidence.");
        Object(settings, ["model", "contextWindow"]);
        if (ReadCliSettingLabel(settings.GetProperty("model")) is null) Invalid("The reported context window requires its model.");
        Integer(settings.GetProperty("contextWindow"), 1);
    }

    /// <summary>Identity of a retained CLI frame observation, independent of optional report fields.</summary>
    public static string CliFrameSourceId(string run, long ordinal, SceneKind kind, int? blockIndex = null)
    {
        var key = run + "\0" + ordinal.ToString(CultureInfo.InvariantCulture) + "\0" + kind + "\0" +
            blockIndex?.ToString(CultureInfo.InvariantCulture);
        return "cli:frame:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    }

    /// <summary>Only bounded, printable native identifiers may leave the private settings frame.</summary>
    public static string? ReadCliSettingLabel(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String || value.GetString() is not { Length: > 0 and <= ContractLimits.MaxIdentifierLength } text)
            return null;
        return text.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_' or '.' or '/' or ':') ? text : null;
    }
}
