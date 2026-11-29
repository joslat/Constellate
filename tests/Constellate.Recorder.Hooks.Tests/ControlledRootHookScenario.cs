using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Constellate.Recorder.Hooks.Tests;

// Authored input driving actual configured helper processes. Never installed-native/model evidence.
internal static class ControlledRootHookScenario
{
    internal const string First = "11111111-1111-4111-8111-111111111111", Second = "22222222-2222-4222-8222-222222222222";
    internal const string Unknown = "33333333-3333-4333-8333-333333333333";
    internal static byte[] Input(string name, string native, string checkout, string? prompt, bool active = false, string? fault = null)
    {
        var value = new Dictionary<string, object?>
        {
            ["hook_event_name"] = name, ["session_id"] = fault == "foreign-session" ? "native:foreign" : native,
            ["cwd"] = fault == "foreign-cwd" ? Path.GetDirectoryName(checkout) : checkout,
            ["transcript_path"] = "never-open-this-transcript.jsonl", ["permission_mode"] = "default"
        };
        if (prompt is not null) value["prompt_id"] = prompt;
        if (name == "UserPromptSubmit") value["prompt"] = fault == "oversize" ? new string('x', 262144) : "ROOT_PRIVATE_PROMPT";
        else { value["stop_hook_active"] = active; value["last_assistant_message"] = "ROOT_PRIVATE_REPLY"; }
        if (fault == "child") value["parent_tool_use_id"] = "child-parent";
        var json = JsonSerializer.Serialize(value);
        if (fault == "duplicate-key") json = json[..^1] + ",\"session_id\":" + JsonSerializer.Serialize(native) + "}";
        return Encoding.UTF8.GetBytes(" \n" + json + "\r\n"); // Byte identity must survive; reserialization is observably different.
    }
    internal static IReadOnlyList<byte[]> Inputs(string scenario, string native, string checkout) => scenario == "unpaired"
        ? [Input("Stop", native, checkout, null), Input("Stop", native, checkout, Unknown, true),
            Input("UserPromptSubmit", native, checkout, First), Input("Stop", native, checkout, null)]
        : [Input("UserPromptSubmit", native, checkout, First), Input("Stop", native, checkout, First),
            Input("UserPromptSubmit", native, checkout, Second), Input("Stop", native, checkout, Second, true)];
    internal static async Task<object> InvokeAsync(JsonElement settings, string checkout, byte[] input, CancellationToken ct)
    {
        using var parsed = JsonDocument.Parse(input); var name = parsed.RootElement.GetProperty("hook_event_name").GetString()!;
        var handler = settings.GetProperty("hooks").GetProperty(name)[0].GetProperty("hooks")[0];
        var start = new ProcessStartInfo(handler.GetProperty("command").GetString()!)
        { WorkingDirectory = checkout, UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in handler.GetProperty("args").EnumerateArray()) start.ArgumentList.Add(arg.GetString()!);
        start.Environment["CONTROLLED_PRIVATE_SENTINEL"] = "invented-root-hook-clearing-canary";
        using var child = Process.Start(start) ?? throw new IOException("root_helper_start_unconfirmed");
        var birth = child.StartTime.ToUniversalTime(); var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync(); var exit = child.WaitForExitAsync();
        string output = "", error = "";
        try { await child.StandardInput.BaseStream.WriteAsync(input, ct); child.StandardInput.Close(); await exit.WaitAsync(ct); }
        finally
        {
            child.StandardInput.Close();
            try { await exit; } finally { try { output = await stdout; } finally { error = await stderr; } }
        }
        if (child.ExitCode != 0 || output.Length != 0 || error.Length != 0) throw new InvalidDataException("root_helper_output_or_exit_unconfirmed");
        return new { Event = name, Pid = child.Id, BirthUtc = birth, ExitCode = child.ExitCode, StdoutCharacters = output.Length, StderrCharacters = error.Length };
    }
}
