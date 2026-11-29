using System.Diagnostics;
using System.Text.Json;

namespace Constellate.Recorder.Hooks.Tests;

internal static partial class ControlledHandoffFileChild
{
    internal static async Task<object> InvokeProductionHookAsync(JsonElement settings, string checkout, string native,
        string call, string tool, object arguments, string hookEvent, string phase, CancellationToken ct, string? parent = null, string? agent = null)
    {
        var handler = settings.GetProperty("hooks").GetProperty(hookEvent)[0].GetProperty("hooks")[0];
        var start = new ProcessStartInfo(handler.GetProperty("command").GetString()!)
        {
            WorkingDirectory = checkout, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var arg in handler.GetProperty("args").EnumerateArray()) start.ArgumentList.Add(arg.GetString()!);
        start.Environment["CONTROLLED_PRIVATE_SENTINEL"] = Guid.NewGuid().ToString("N");
        using var child = Process.Start(start) ?? throw new IOException("fixture:production-hook-start-unavailable");
        var birth = child.StartTime.ToUniversalTime();
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync(); var exit = child.WaitForExitAsync();
        string output = ""; string error = "";
        try
        {
            object value = parent is null && agent is null ? new
            {
                hook_event_name = hookEvent, session_id = native, tool_use_id = call, tool_name = tool,
                cwd = checkout, tool_input = arguments, tool_response = new { controlled = true }
            } : parent is null ? new
            {
                hook_event_name = hookEvent, session_id = native, tool_use_id = call, tool_name = tool,
                cwd = checkout, tool_input = arguments, tool_response = new { controlled = true }, agent_id = agent
            } : new
            {
                hook_event_name = hookEvent, session_id = native, tool_use_id = call, tool_name = tool,
                cwd = checkout, tool_input = arguments, tool_response = new { controlled = true }, parent_tool_use_id = parent
            };
            await child.StandardInput.BaseStream.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(value), ct);
            await child.StandardInput.BaseStream.FlushAsync(ct); child.StandardInput.Close();
            await exit.WaitAsync(ct);
        }
        finally
        {
            child.StandardInput.Close();
            try { await exit; }
            finally { try { output = await stdout; } finally { error = await stderr; } }
        }
        if (child.ExitCode != 0 || output.Length != 0 || error.Length != 0) throw new InvalidDataException("fixture:production-hook-process-unconfirmed");
        return new { ProductionEntry = true, Phase = phase, Call = call, Pid = child.Id, BirthUtc = birth, ExitCode = child.ExitCode,
            StdoutCharacters = output.Length, StderrCharacters = error.Length };
    }

    private static async Task CaptureScenarioAsync(string scenario, JsonElement settings,
        string native, string checkout, string evidence, List<object> exits, CancellationToken ct)
    {
        const string call = "scenario-write";
        const string first = "src/Scenario.txt";
        const string second = "docs/Other.txt";
        const string userText = "Newer independent user bytes.\r\n";
        var tool = "Write";
        object arguments = new { file_path = first, content = ControlledHandoffFileFixture.TextA1 };
        var hookNative = scenario == "foreign-session" ? native + "-other" : native;
        var hookCall = scenario == "foreign-call" ? call + "-other" : call;
        var hookPath = scenario == "foreign-path" ? second : first;
        object hookArguments = new { file_path = hookPath, content = ControlledHandoffFileFixture.TextA1 };
        string? helperParent = scenario == "helper-child" ? "unrelated-child" : null;
        string? helperAgent = scenario == "helper-agent" ? "unrelated-agent" : null;
        var actualText = ControlledHandoffFileFixture.TextA1;
        if (scenario == "newline-mismatch")
            arguments = hookArguments = new { file_path = first, content = actualText.Replace("\r\n", "\n", StringComparison.Ordinal) };
        if (scenario is "unsupported-edit" or "ambiguous-edit")
        {
            tool = "Edit";
            var before = scenario == "ambiguous-edit" ? "repeat repeat\r\n" : ControlledHandoffFileFixture.TextA1;
            await WorkingAsync(first, before);
            arguments = hookArguments = scenario == "ambiguous-edit"
                ? new { file_path = first, old_string = "repeat", new_string = "done", replace_all = false }
                : new { file_path = first, old_string = "first version", new_string = "second version", replace_all = false, unsupported = true };
            actualText = scenario == "ambiguous-edit" ? "done done\r\n" : ControlledHandoffFileFixture.TextA2;
        }
        if (scenario == "duplicate-input-field")
        {
            using var duplicate = JsonDocument.Parse("{\"file_path\":\"src/Scenario.txt\",\"content\":\"first\",\"content\":\"second\"}");
            arguments = hookArguments = duplicate.RootElement.Clone();
        }
        if (scenario == "malformed-input") arguments = hookArguments = new { file_path = 17, content = actualText };
        if (scenario is "same-path-overlap" or "distinct-path-interleaving")
        {
            var other = scenario == "same-path-overlap" ? first : second;
            object otherArguments = new { file_path = other, content = ControlledHandoffFileFixture.TextB };
            await Hook("pre", call, arguments);
            await Hook("pre", "scenario-other", otherArguments);
            await WorkingAsync(first, ControlledHandoffFileFixture.TextA1);
            await Hook("post", call, arguments);
            await WorkingAsync(other, ControlledHandoffFileFixture.TextB);
            await Hook("post", "scenario-other", otherArguments);
            await WitnessAsync();
            EmitUse(native, call, "Write", arguments); EmitUse(native, "scenario-other", "Write", otherArguments);
            EmitReturn(native, call, "Controlled success."); EmitReturn(native, "scenario-other", "Controlled success.");
            return;
        }
        if (scenario == "newer-user-edit-between-versions")
        {
            await Hook("pre", call, arguments);
            await WorkingAsync(first, ControlledHandoffFileFixture.TextA1);
            await Hook("post", call, arguments);
            EmitUse(native, call, "Write", arguments); EmitReturn(native, call, "Controlled first successful result.");
            // An independent user replacement lies between two ordered native calls. The next preimage
            // must not be treated as the prior captured postimage merely because the path is the same.
            await WorkingAsync(first, userText);
            object afterUser = new { file_path = first, content = ControlledHandoffFileFixture.TextA2 };
            await Hook("pre", "scenario-after-user", afterUser);
            await WorkingAsync(first, ControlledHandoffFileFixture.TextA2);
            await Hook("post", "scenario-after-user", afterUser);
            await WitnessAsync();
            EmitUse(native, "scenario-after-user", "Write", afterUser);
            EmitReturn(native, "scenario-after-user", "Controlled second successful result.");
            return;
        }
        await Hook("pre", hookCall, hookArguments);
        await WorkingAsync(hookPath, actualText);
        await Hook("post", hookCall, hookArguments);
        if (scenario is "exact-candidate-duplicate" or "newer-user-edit")
        {
            if (scenario == "newer-user-edit") await WorkingAsync(first, userText);
            await Hook("pre", hookCall, hookArguments);
            await Hook("post", hookCall, hookArguments);
        }
        if (scenario == "changed-candidate-duplicate")
            await Hook("post", hookCall, new { file_path = hookPath, content = "Changed duplicate input." });
        if (scenario == "foreign-run")
        {
            var configuration = CaptureConfiguration();
            var config = await ClaudeFileCaptureFiles.ConfigurationAsync(configuration, ct);
            var rows = await ClaudeFileCaptureFiles.ReadRowsAsync(config, ct);
            string? previous = null;
            foreach (var row in rows)
            {
                var changed = row.Value with { Run = "standard-cli-11111111111111111111111111111111", Previous = previous };
                var bytes = JsonSerializer.SerializeToUtf8Bytes(changed, ClaudeFileCaptureFiles.Json);
                await File.WriteAllBytesAsync(Path.Combine(config.Directory, "boundaries", row.Name), bytes, ct);
                previous = ClaudeFileCaptureFiles.Digest(bytes);
            }
        }
        // Persist helper-original and disk witnesses before a deliberately invalid native frame can stop this process.
        await WitnessAsync();
        if (scenario == "candidate-only") return;
        if (scenario != "missing-call")
        {
            if (scenario == "native-child") Emit(new { type = "assistant", session_id = native, parent_tool_use_id = "unrelated-child",
                message = new { content = new[] { new { type = "tool_use", id = call, name = tool, input = arguments } } } });
            else EmitUse(native, call, tool, arguments);
        }
        if (scenario is "exact-native-duplicate" or "changed-native-duplicate")
            EmitUse(native, call, tool, scenario == "exact-native-duplicate" ? arguments : new { file_path = first, content = "Changed native duplicate." });
        if (scenario == "missing-result") return;
        if (scenario == "failed-result") Emit(new { type = "user", session_id = native,
            message = new { content = new[] { new { type = "tool_result", tool_use_id = call, content = "Controlled failed original result.", is_error = true } } } });
        else EmitReturn(native, call, "Controlled successful original result.");

        async Task WorkingAsync(string relative, string text)
        {
            var path = Path.Combine(checkout, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!); await File.WriteAllBytesAsync(path, Utf8.GetBytes(text), ct);
        }
        async Task Hook(string phase, string id, object input)
        {
            exits.Add(await InvokeProductionHookAsync(settings, checkout, hookNative, id, tool, input,
                phase == "pre" ? "PreToolUse" : "PostToolUse", phase, ct, helperParent, helperAgent));
        }
        string CaptureConfiguration()
        {
            var args = settings.GetProperty("hooks").GetProperty("PreToolUse")[0].GetProperty("hooks")[0].GetProperty("args");
            var values = args.EnumerateArray().Select(value => value.GetString()!).ToArray();
            return values[Array.IndexOf(values, "--config") + 1];
        }
        async Task WitnessAsync()
        {
            var configuration = CaptureConfiguration();
            var directory = Path.GetDirectoryName(configuration)!;
            var boundaries = Directory.GetFiles(Path.Combine(directory, "boundaries"), "*.json");
            var snapshots = Directory.GetFiles(Path.Combine(directory, "boundaries"), "*.bytes");
            var physical = new List<object>();
            foreach (var relative in new[] { first, second })
            {
                var path = Path.Combine(checkout, relative.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(path)) physical.Add(new { Path = relative, Digest = ClaudeFileCaptureFiles.Digest(await File.ReadAllBytesAsync(path, ct)) });
            }
            await WriteNewAsync(Path.Combine(evidence, "scenario-prerequisites.json"), JsonSerializer.SerializeToUtf8Bytes(new
            {
                Scenario = scenario, ActualHelpers = exits, BoundaryRecords = boundaries.Length, PhysicalSnapshots = snapshots.Length,
                WorkingFiles = physical, FailureMarker = File.Exists(Path.Combine(directory, "capture.failed")),
                Scope = "controlled child and actual production helpers; authored scenario, not installed-native evidence"
            }), ct);
        }
    }
}
