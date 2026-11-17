using System.Text.Json;
using System.Text;
using Constellate.Contracts;
using Constellate.Mind.Host;
using ModelContextProtocol.Client;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Ordinary test discovery uses synthetic modes without a model. A separately authorized explicit opt-in mode can qualify an actual CLI.</summary>
internal static class SyntheticCliProgram
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length == 3 && args[0] is "bridge" or "bridge-owned" && args[1] == "--connection-env" && args[2] == StandardCliLaunch.ConnectionVariable)
            return await StandardCliQualification.BridgeAsync();
        if (args.Length == 4 && args[0] == "--qualify-standard-cli" && args[1] == "--allow-actual-model" && args[2] is "claude" or "codex")
            return await StandardCliQualification.RunAsync(args[2], args[3]);
        if (args.Length < 3 || args[0] != "--synthetic-cli") return 2;
        try
        {
            var mode = args[1];
            if (mode == "wait") { await Task.Delay(Timeout.InfiniteTimeSpan); return 0; }
            var prompt = await Console.In.ReadToEndAsync();
            if (mode == "frames")
            {
                var bytes = Encoding.UTF8.GetBytes("{\"type\":\"system\",\"value\":\"café🌟\"}\r\n{\"type\":\"result\",\"value\":\"fin\"}");
                var output = Console.OpenStandardOutput();
                foreach (var value in bytes) { await output.WriteAsync(new[] { value }); await output.FlushAsync(); }
                return 0;
            }
            if (mode == "flood") { for (var i = 0; i < 1000; i++) await Console.Error.WriteAsync(new string('x', 1024)); return 0; }
            if (mode == "invalid") { Console.WriteLine("{invalid"); await Task.Delay(Timeout.InfiniteTimeSpan); return 0; }
            if (mode == "fail") { Console.Error.WriteLine("synthetic-private-error"); return 3; }
            if (mode == "coding") return await CodingAsync(prompt, args);
            if (mode != "read") return 2;
            var claude = args[2] == "claude";
            var promptKey = "qualification.rule";
            if (!claude)
            {
                // Exercise the actual controller stdin rather than silently substituting a fixed request key.
                using var hint = JsonDocument.Parse(prompt.Split('\n').Single(line => line.StartsWith('{')));
                var arguments = hint.RootElement;
                if (arguments.ValueKind != JsonValueKind.Object || arguments.EnumerateObject().Count() != 1 ||
                    !arguments.TryGetProperty("key", out var key)) return 6;
                promptKey = key.GetString()!; SceneEventValidation.Identifier(promptKey);
            }
            var environment = StdioClientTransportOptions.GetDefaultEnvironmentVariables();
            environment[StandardCliLaunch.ConnectionVariable] = Environment.GetEnvironmentVariable(StandardCliLaunch.ConnectionVariable);
            environment[StandardCliLaunch.TokenVariable] = Environment.GetEnvironmentVariable(StandardCliLaunch.TokenVariable);
            var transport = new StdioClientTransport(new StdioClientTransportOptions
            {
                Command = Environment.ProcessPath!, Arguments = [typeof(SyntheticCliProgram).Assembly.Location, "bridge", "--connection-env", StandardCliLaunch.ConnectionVariable],
                InheritEnvironmentVariables = false, EnvironmentVariables = environment, StandardErrorLines = _ => { }, ShutdownTimeout = TimeSpan.FromSeconds(5)
            });
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            await using var client = await McpClient.CreateAsync(transport, cancellationToken: timeout.Token);
            if (claude)
            {
                Emit(new { type = "system", subtype = "init", session_id = "synthetic-native-claude", model = "synthetic-model",
                    tools = new[] { "mcp__constellate__read_decision", "EndConversation" }, plugins = Array.Empty<string>(),
                    mcp_servers = new[] { new { name = "constellate", status = "connected" } } });
                Emit(new { type = "assistant", session_id = "synthetic-native-claude", message = new { content = new[] {
                    new { type = "tool_use", id = "synthetic-native-call", name = "mcp__constellate__read_decision", input = new { key = promptKey } } } } });
            }
            else
            {
                Emit(new { type = "thread.started", thread_id = "synthetic-native-codex" });
                Emit(new { type = "item.started", item = new { type = "mcp_tool_call", id = "synthetic-native-call", server = "constellate", tool = "read_decision", arguments = new { key = promptKey } } });
            }
            var result = await client.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = promptKey }, cancellationToken: timeout.Token);
            if (claude)
            {
                Emit(new { type = "user", session_id = "synthetic-native-claude", message = new { content = new[] {
                    new { type = "tool_result", tool_use_id = "synthetic-native-call", content = result.Content, is_error = result.IsError == true } } } });
                Emit(new { type = "result", subtype = "success", session_id = "synthetic-native-claude", is_error = false });
            }
            else
            {
                Emit(new { type = "item.completed", item = new { type = "mcp_tool_call", id = "synthetic-native-call", server = "constellate", tool = "read_decision",
                    arguments = new { key = promptKey }, status = "completed", result, error = (string?)null } });
                Emit(new { type = "turn.completed" });
            }
            return result.IsError == true ? 4 : 0;
        }
        catch { return 5; } // No exception may disclose connection, bearer or native return text.
    }

    private static void Emit(object value) => Console.WriteLine(JsonSerializer.Serialize(value));

    private static async Task<int> CodingAsync(string prompt, string[] args)
    {
        using var taskJson = JsonDocument.Parse(prompt.Split('\n')[0]["Task id: ".Length..]);
        var task = taskJson.RootElement.GetString() ?? throw new InvalidDataException();
        if (!prompt.Contains("Write exactly once for ImportBatch.cs", StringComparison.Ordinal)) return 7;
        var environment = StdioClientTransportOptions.GetDefaultEnvironmentVariables();
        environment[StandardCliLaunch.ConnectionVariable] = Environment.GetEnvironmentVariable(StandardCliLaunch.ConnectionVariable);
        environment[StandardCliLaunch.TokenVariable] = Environment.GetEnvironmentVariable(StandardCliLaunch.TokenVariable);
        var configIndex = Array.IndexOf(args, "--mcp-config");
        using var config = JsonDocument.Parse(await File.ReadAllBytesAsync(args[configIndex + 1]));
        var bridge = config.RootElement.GetProperty("mcpServers").GetProperty("constellate");
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = bridge.GetProperty("command").GetString()!, Arguments = bridge.GetProperty("args").EnumerateArray().Select(value => value.GetString()!).ToArray(),
            InheritEnvironmentVariables = false, EnvironmentVariables = environment, StandardErrorLines = _ => { }, ShutdownTimeout = TimeSpan.FromSeconds(5)
        });
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        await using var client = await McpClient.CreateAsync(transport, cancellationToken: timeout.Token);
        Emit(new { type = "system", subtype = "init", session_id = "synthetic-coding-native", tools = new[] { "Read", "Write", "mcp__constellate__list_decisions", "mcp__constellate__read_decision", "mcp__constellate__propose_revision" },
            plugins = Array.Empty<string>(), mcp_servers = new[] { new { name = "constellate", status = "connected" } } });
        void Start(string id, string name, object input) => Emit(new { type = "assistant", session_id = "synthetic-coding-native", message = new { content = new[] { new { type = "tool_use", id, name, input } } } });
        void Returned(string id, object content, bool error = false) => Emit(new { type = "user", session_id = "synthetic-coding-native", message = new { content = new[] { new { type = "tool_result", tool_use_id = id, content, is_error = error } } } });
        Start("api", "Read", new { file_path = Path.GetFullPath("FixtureApi.md") });
        Returned("api", await File.ReadAllTextAsync("FixtureApi.md"));
        Start("list", "mcp__constellate__list_decisions", new { task });
        var listed = await client.CallToolAsync("list_decisions", new Dictionary<string, object?> { ["task"] = task }, cancellationToken: timeout.Token);
        Returned("list", listed.Content, listed.IsError == true);
        Start("rule", "mcp__constellate__read_decision", new { key = "import.checkpoint" });
        var rule = await client.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = "import.checkpoint" }, cancellationToken: timeout.Token);
        Returned("rule", rule.Content, rule.IsError == true);
        const string source = "// Synthetic emitted source: café 🌟\r\nnamespace Synthetic; public sealed class ImportBatch { }\r\n";
        Start("write", "Write", new { file_path = Path.GetFullPath("ImportBatch.cs"), content = source });
        await File.WriteAllBytesAsync("ImportBatch.cs", Encoding.UTF8.GetBytes(source));
        Returned("write", "Synthetic native Write completed.");
        Emit(new { type = "result", subtype = "success", session_id = "synthetic-coding-native", is_error = false });
        return rule.IsError == true ? 8 : 0;
    }
}
