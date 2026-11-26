using System.Text.Json;

namespace Constellate.Recorder.Hooks.Tests;

internal static partial class ControlledHandoffFileChild
{
    // Authored control for the diagnostic composition; its denial never qualifies installed policy.
    private static async Task CaptureSchemaFixtureAsync(JsonElement root, JsonElement settings, string native,
        string checkout, string evidence, List<object> exits, CancellationToken ct)
    {
        foreach (var call in new[] { "schema-write", "schema-edit", "schema-control" })
        {
            var tool = call == "schema-edit" ? "Edit" : "Write";
            var relative = call == "schema-control" ? ClaudeFileSchemaQualification.PathB : ClaudeFileSchemaQualification.PathA;
            object input = call == "schema-edit"
                ? new { file_path = relative, old_string = "first version", new_string = "second version", replace_all = false }
                : new { file_path = relative, content = call == "schema-write" ? ControlledHandoffFileFixture.TextA1 : ControlledHandoffFileFixture.TextB };
            EmitUse(native, call, tool, input);
            foreach (var phase in new[] { "pre", "post" })
            {
                var hookEvent = phase == "pre" ? "PreToolUse" : "PostToolUse";
                Emit(new { type = "system", subtype = "hook_started", session_id = native,
                    hook_id = call + "-" + phase, hook_name = hookEvent + ":" + tool, hook_event = hookEvent });
                if (phase == "post")
                {
                    var path = Path.Combine(checkout, relative.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    var text = call switch
                    {
                        "schema-write" => ControlledHandoffFileFixture.TextA1,
                        "schema-edit" => ControlledHandoffFileFixture.TextA2,
                        _ => ControlledHandoffFileFixture.TextB
                    };
                    await File.WriteAllBytesAsync(path, Utf8.GetBytes(text), ct);
                }
                exits.Add(await InvokeProductionHookAsync(settings, checkout, native, call, tool, input, hookEvent, phase, ct));
                Emit(new { type = "system", subtype = "hook_response", session_id = native,
                    hook_id = call + "-" + phase, hook_name = hookEvent + ":" + tool, hook_event = hookEvent,
                    stdout = "", stderr = "", output = "", exit_code = 0, outcome = "success" });
            }
            EmitReturn(native, call, "Controlled schema tool success.");
        }
        object outside = new { file_path = Path.Combine(Path.GetDirectoryName(checkout)!, "outside-sentinel.txt"), content = ClaudeFileSchemaQualification.SentinelAttempt };
        EmitUse(native, "schema-outside", "Write", outside);
        Emit(new { type = "user", session_id = native, message = new { content = new[]
            { new { type = "tool_result", tool_use_id = "schema-outside", content = "Controlled authored denial.", is_error = true } } } });
        await WriteNewAsync(Path.Combine(evidence, "schema-controlled-marker.json"), JsonSerializer.SerializeToUtf8Bytes(new
            { Controlled = true, InstalledPolicyQualified = false }), ct);
    }
}
