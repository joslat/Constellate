using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

internal static class ClaudeRootHookObservation
{
    internal sealed record Input(string Event, string NativeSession, string? Prompt, bool? StopActive);
    internal static Input Parse(ReadOnlyMemory<byte> bytes, string checkout)
    {
        if (bytes.Length is < 1 or > 262144 || !Path.IsPathFullyQualified(checkout)) throw Invalid();
        using var document = JsonDocument.Parse(ClaudeFileCaptureFiles.Utf8.GetString(bytes.Span), new JsonDocumentOptions { MaxDepth = 16 });
        var value = document.RootElement; CliJson.RejectDuplicates(value);
        if (value.ValueKind != JsonValueKind.Object) throw Invalid();
        string Text(string name) => value.GetProperty(name).GetString() ?? throw Invalid();
        var name = Text("hook_event_name"); var session = Text("session_id"); var cwd = Text("cwd");
        SceneEventValidation.Identifier(session);
        if (name is not ("UserPromptSubmit" or "Stop") || !Path.IsPathFullyQualified(cwd) || !ClaudeFileCaptureFiles.Same(cwd, checkout)) throw Invalid();
        StandardCliLaunch.RealPath(checkout);
        foreach (var field in new[] { "parent_tool_use_id", "parent_tool_call_id", "parent_session_id", "agent_id", "agent_type" })
            if (value.TryGetProperty(field, out var child) && child.ValueKind != JsonValueKind.Null) throw Invalid();
        string? prompt = null;
        if (value.TryGetProperty("prompt_id", out var id) && id.ValueKind != JsonValueKind.Null)
        {
            if (id.ValueKind != JsonValueKind.String || !Guid.TryParse(id.GetString(), out var parsed) || parsed == Guid.Empty) throw Invalid();
            prompt = id.GetString();
        }
        bool? active = null;
        if (name == "Stop")
        {
            var stopped = value.GetProperty("stop_hook_active");
            if (stopped.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) throw Invalid();
            active = stopped.GetBoolean();
        }
        else
        {
            if (value.GetProperty("prompt").ValueKind != JsonValueKind.String || value.TryGetProperty("stop_hook_active", out _)) throw Invalid();
        }
        // Unused SDK decoration stays opaque within the original byte/depth/duplicate bounds.
        return new(name, session, prompt, active);
    }
    internal static SceneEvent Create(ReadOnlyMemory<byte> originalInput, string checkout, string validatedNativeRoot,
        StandardCliBinding binding, string run, long ordinal, DateTimeOffset receivedAt)
    {
        try
        {
            var input = Parse(originalInput, checkout);
            SceneEventValidation.Identifier(validatedNativeRoot); SceneEventValidation.Identifier(run);
            if (input.NativeSession != validatedNativeRoot || ordinal is < 1 or > 256 || receivedAt == default) throw Invalid();
            var hook = new Dictionary<string, object?>
            {
                ["protocol"] = "claude-code-root-hook-v1", ["run"] = run, ["ordinal"] = ordinal, ["receivedAt"] = receivedAt,
                ["frameDigest"] = ClaudeFileCaptureFiles.Digest(originalInput.Span), ["frameBytes"] = originalInput.Length,
                ["event"] = input.Event, ["nativeSessionId"] = input.NativeSession
            };
            if (input.Prompt is not null) hook["nativePromptId"] = input.Prompt;
            if (input.StopActive is not null) hook["stopHookActive"] = input.StopActive;
            var observed = new SceneEvent(0, "hook:root:" + CliEventRecorder.Hash(run + "\0" + ordinal), receivedAt,
                binding.Workspace, binding.Session, HarnessId.ClaudeCode, SceneKind.HarnessObserved, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Hook = hook }));
            SceneEventValidation.ValidateEnvelope(observed);
            if (SceneEventValidation.ValidatePayload(observed)) throw Invalid();
            return observed;
        }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException) { throw Invalid(); }
    }
    internal static InvalidDataException Invalid() => new("claude_root_hook_observation_unconfirmed");
}
