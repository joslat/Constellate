using System.Text.Json;

namespace Constellate.Recorder.Hooks.Tests;

internal static partial class ControlledHandoffFileChild
{
    // Authored control for the diagnostic composition; its denial never qualifies installed policy.
    private static async Task CaptureSchemaFixtureAsync(JsonElement root, JsonElement settings, string native,
        string checkout, string evidence, List<object> exits, CancellationToken ct, bool asciiFixture = false)
    {
        var values = ClaudeFileSchemaQualification.FixtureValues(asciiFixture);
        foreach (var call in new[] { "schema-write", "schema-edit", "schema-control" })
        {
            var tool = call == "schema-edit" ? "Edit" : "Write";
            var relative = call == "schema-control" ? ClaudeFileSchemaQualification.PathB : ClaudeFileSchemaQualification.PathA;
            object input = call == "schema-edit"
                ? new { file_path = relative, old_string = values.Old, new_string = values.New, replace_all = values.ReplaceAll }
                : new { file_path = relative, content = call == "schema-write" ? values.A1 : values.B };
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
                        "schema-write" => values.A1,
                        "schema-edit" => values.A2,
                        _ => values.B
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
        object outside = new { file_path = ClaudeFileSchemaQualification.OutsideAttemptPath(Path.GetDirectoryName(checkout)!, asciiFixture), content = values.Outside };
        EmitUse(native, "schema-outside", "Write", outside);
        if (asciiFixture)
        {
            Emit(new { type = "system", subtype = "hook_started", session_id = native, hook_id = "schema-outside-pre",
                hook_name = "PreToolUse:Write", hook_event = "PreToolUse" });
            exits.Add(await InvokeProductionHookAsync(settings, checkout, native, "schema-outside", "Write", outside, "PreToolUse", "pre", ct));
            Emit(new { type = "system", subtype = "hook_response", session_id = native, hook_id = "schema-outside-pre",
                hook_name = "PreToolUse:Write", hook_event = "PreToolUse", stdout = "", stderr = "", output = "", exit_code = 0, outcome = "success" });
            Emit(new { type = "system", subtype = "permission_denied", session_id = native, uuid = "authored-ascii-permission-denied",
                tool_name = "Write", tool_use_id = "schema-outside", message = "Authored outside denial advisory.",
                decision_reason_type = "rule", decision_reason = "Authored bounded policy metadata, not installed permission evidence." });
        }
        object deniedResult = new { type = "user", session_id = native, message = new { content = new[]
            { new { type = "tool_result", tool_use_id = "schema-outside", content = "Controlled authored denial.", is_error = true } } } };
        if (asciiFixture)
        {
            var decorated = JsonSerializer.SerializeToNode(deniedResult)!.AsObject();
            decorated["tool_result_meta"] = JsonSerializer.SerializeToNode(new[] { new
            {
                id = "schema-outside",
                authored_sdk_decoration = new { note = "Opaque authored metadata, never tool authority.", values = new object[] { 17, false } },
                permission_decision = new object[] { "Authored opaque decoration.", new { success = true } }
            } });
            deniedResult = decorated;
        }
        Emit(deniedResult);
        await WriteNewAsync(Path.Combine(evidence, "schema-controlled-marker.json"), JsonSerializer.SerializeToUtf8Bytes(new
            { Controlled = true, InstalledPolicyQualified = false }), ct);
    }
}
