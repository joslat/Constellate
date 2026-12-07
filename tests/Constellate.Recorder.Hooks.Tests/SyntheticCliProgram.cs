using System.Text.Json;
using System.Text;
using Constellate.Contracts;
using Constellate.Mind.Host;
using ModelContextProtocol.Client;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Ordinary test discovery uses synthetic modes without a model. A separately authorized explicit opt-in mode can qualify an actual CLI.</summary>
internal static class SyntheticCliProgram
{
    internal const string EvidenceFirstProposal = "Controlled evidence-backed proposal; no human approval.";
    internal const string SchemaStdoutMarker = "constellate-synthetic-schema-stdout-sentinel-c9";
    internal const string SchemaStderrMarker = "constellate-synthetic-schema-stderr-sentinel-c9";

    public static async Task<int> Main(string[] args)
    {
        if (args.Length >= 3 && args[0] == "--synthetic-brief-interactive")
            return await ClaudeBriefInteractionTests.RunChildAsync(args[1], args[2], args[3..]);
        if (args.Length >= 3 && args[0] == "--synthetic-brief-words") return await ClaudeBriefWordsTests.RunChildAsync(args[2], args[3..]);
        if (args.Length >= 3 && args[0] == "--c15-file-version-fixture") return await ControlledHandoffFileChild.RunAsync(args[1..]);
        if (args.Length == 2 && args[0] == "--c9-outbox-helper") return await CliOutboxRecoveryProcessTests.RunHelperAsync(args[1]);
        if (args.Length > 0 && args[0] == "--inspect-bitdeer-route")
        { Console.WriteLine(JsonSerializer.Serialize(new { Matched = ClaudeBitdeerRouteTests.ChildRouteMatchesFixture() })); return 0; }
        if (args.Length > 0 && args[0] == "--probe-bitdeer-isolation")
        { Console.WriteLine(JsonSerializer.Serialize(await ClaudeBitdeerRouteTests.ProbeIsolationAsync())); return 0; }
        if (args.Length >= 3 && args[0] == "--synthetic-handoff")
        {
            using var input = new MemoryStream(); await Console.OpenStandardInput().CopyToAsync(input);
            if (!input.ToArray().AsSpan().SequenceEqual(Convert.FromBase64String(args[2]))) return 31;
            if (args[1] == "wait") { await Task.Delay(Timeout.InfiniteTimeSpan); return 0; }
            foreach (var line in await File.ReadAllLinesAsync(args[1])) Console.WriteLine(line);
            return 0;
        }
        if (args.Length > 0 && args[0] == "--qualify-claude-file-production")
            return await ClaudeFileProductionQualification.DispatchAsync(args);
        if (args.Length > 0 && args[0] is "--qualify-claude-file-schema" or "--qualify-claude-file-schema-streaming")
            return await ClaudeFileSchemaQualification.DispatchAsync(args);
        if (args.Length > 0 && args[0] == "--qualify-claude-source") return await ClaudeSourceQualification.DispatchAsync(args);
        if (args.Length == 3 && args[0] is "bridge" or "bridge-owned" && args[1] == "--connection-env" && args[2] == StandardCliLaunch.ConnectionVariable)
            return await StandardCliQualification.BridgeAsync();
        if (args.Length > 0 && args[0] == "--qualify-standard-cli")
            return await StandardCliQualification.DispatchAsync(args);
        if (args.Length < 3 || args[0] != "--synthetic-cli") return 2;
        try
        {
            var mode = args[1];
            if (mode == "wait") { await Task.Delay(Timeout.InfiniteTimeSpan); return 0; }
            if (mode == "stdin-capture")
            {
                using var captured = new MemoryStream(); await Console.OpenStandardInput().CopyToAsync(captured);
                Emit(new { type = "synthetic-stdin", bytes = Convert.ToBase64String(captured.ToArray()) }); return 0;
            }
            var prompt = await Console.In.ReadToEndAsync();
            if (mode == "frames")
            {
                var bytes = Encoding.UTF8.GetBytes("{\"type\":\"system\",\"value\":\"café🌟\"}\r\n{\"type\":\"result\",\"value\":\"fin\"}");
                var output = Console.OpenStandardOutput();
                foreach (var value in bytes) { await output.WriteAsync(new[] { value }); await output.FlushAsync(); }
                return 0;
            }
            if (mode == "schema-markers")
            {
                Emit(new { type = "synthetic-schema", value = SchemaStdoutMarker });
                Console.Error.WriteLine(SchemaStderrMarker); return 0;
            }
            if (mode is "schema-record-blank" or "schema-record-malformed")
            { Console.WriteLine(mode == "schema-record-blank" ? "" : "{"); return 0; }
            if (mode == "schema-stdout-flood") { Console.WriteLine(new string('x', 2048)); return 0; }
            if (mode == "schema-long-frame")
            {
                Console.Write(new string('x', 262145)); Console.Out.Flush();
                await Task.Delay(Timeout.InfiniteTimeSpan); return 0;
            }
            if (mode == "flood") { for (var i = 0; i < 1000; i++) await Console.Error.WriteAsync(new string('x', 1024)); return 0; }
            if (mode == "invalid") { Console.WriteLine("{invalid"); await Task.Delay(Timeout.InfiniteTimeSpan); return 0; }
            if (mode == "fail") { Console.Error.WriteLine("synthetic-private-error"); return 3; }
            if (mode == "proposer-evidence-first") return await ProposerAsync(prompt, args);
            if (mode is "coding" or "coding-settings" or "coding-initial" or "coding-control-initial") return await CodingAsync(prompt, args, mode);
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

    private static async Task<int> ProposerAsync(string prompt, string[] args)
    {
        using var taskJson = JsonDocument.Parse(prompt.Split('\n')[0]["Task id: ".Length..]);
        _ = taskJson.RootElement.GetString() ?? throw new InvalidDataException();
        const string rulePrefix = "Read the current rule using read_decision with ";
        var ruleLine = prompt.Split('\n').Single(value => value.StartsWith(rulePrefix, StringComparison.Ordinal));
        using var ruleJson = JsonDocument.Parse(ruleLine[rulePrefix.Length..^1]);
        var key = ruleJson.RootElement.GetProperty("key").GetString()!;
        const string prefix = "Read the exact failed check using read_evidence with ";
        var line = prompt.Split('\n').Single(value => value.StartsWith(prefix, StringComparison.Ordinal));
        using var checkJson = JsonDocument.Parse(line[prefix.Length..^1]);
        var check = checkJson.RootElement.GetProperty("check").GetString()!;
        var environment = StdioClientTransportOptions.GetDefaultEnvironmentVariables();
        environment[StandardCliLaunch.ConnectionVariable] = Environment.GetEnvironmentVariable(StandardCliLaunch.ConnectionVariable);
        environment[StandardCliLaunch.TokenVariable] = Environment.GetEnvironmentVariable(StandardCliLaunch.TokenVariable);
        using var config = JsonDocument.Parse(await File.ReadAllBytesAsync(args[Array.IndexOf(args, "--mcp-config") + 1]));
        var bridge = config.RootElement.GetProperty("mcpServers").GetProperty("constellate");
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = bridge.GetProperty("command").GetString()!, Arguments = bridge.GetProperty("args").EnumerateArray().Select(value => value.GetString()!).ToArray(),
            InheritEnvironmentVariables = false, EnvironmentVariables = environment, StandardErrorLines = _ => { }, ShutdownTimeout = TimeSpan.FromSeconds(5)
        });
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        await using var client = await McpClient.CreateAsync(transport, cancellationToken: timeout.Token);
        Emit(new { type = "system", subtype = "init", session_id = "synthetic-proposer-native",
            tools = new[] { "Read", "mcp__constellate__read_decision", "mcp__constellate__read_evidence", "mcp__constellate__propose_revision" },
            plugins = Array.Empty<string>(), mcp_servers = new[] { new { name = "constellate", status = "connected" } } });
        void Start(string id, string name, object input) => Emit(ClaudeCaptureTests.Use(id, name, input));
        void Returned(string id, object content, bool error = false) => Emit(ClaudeCaptureTests.Return(id, content, error));
        Start("api", "Read", new { file_path = "FixtureApi.md" }); Returned("api", await File.ReadAllTextAsync("FixtureApi.md"));
        Start("source", "Read", new { file_path = "ImportBatch.cs" }); Returned("source", await File.ReadAllTextAsync("ImportBatch.cs"));
        Start("evidence", "mcp__constellate__read_evidence", new { check });
        var evidence = await client.CallToolAsync("read_evidence", new Dictionary<string, object?> { ["check"] = check }, cancellationToken: timeout.Token);
        Returned("evidence", evidence.Content, evidence.IsError == true);
        if (evidence.IsError == true) return 8;
        Start("rule", "mcp__constellate__read_decision", new { key });
        var rule = await client.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = key }, cancellationToken: timeout.Token);
        Returned("rule", rule.Content, rule.IsError == true);
        if (rule.IsError == true) return 8;
        var support = JsonSerializer.SerializeToElement(new[] { new { Check = check } });
        Start("proposal", "mcp__constellate__propose_revision", new { key, text = EvidenceFirstProposal, evidence = support });
        var proposal = await client.CallToolAsync("propose_revision", new Dictionary<string, object?>
            { ["key"] = key, ["text"] = EvidenceFirstProposal, ["evidence"] = support }, cancellationToken: timeout.Token);
        Returned("proposal", proposal.Content, proposal.IsError == true);
        if (proposal.IsError == true) return 8;
        Emit(new { type = "result", subtype = "success", session_id = "synthetic-proposer-native", is_error = false });
        return 0;
    }

    private static async Task<int> CodingAsync(string prompt, string[] args, string mode)
    {
        using var taskJson = JsonDocument.Parse(prompt.Split('\n')[0]["Task id: ".Length..]);
        var task = taskJson.RootElement.GetString() ?? throw new InvalidDataException();
        var control = mode == "coding-control-initial";
        var target = control ? "SummaryExport.cs" : "ImportBatch.cs";
        var key = control ? "summary.format" : "import.checkpoint";
        if (!prompt.Contains("Write exactly once for " + target, StringComparison.Ordinal)) return 7;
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
        var startup = JsonSerializer.SerializeToNode(new { type = "system", subtype = "init", session_id = "synthetic-coding-native",
            tools = control ? new[] { "Read", "Write", "mcp__constellate__read_decision", "mcp__constellate__propose_revision" }
                : new[] { "Read", "Write", "mcp__constellate__list_decisions", "mcp__constellate__read_decision", "mcp__constellate__propose_revision" },
            plugins = Array.Empty<string>(), mcp_servers = new[] { new { name = "constellate", status = "connected" } } })!;
        if (mode == "coding-settings")
        {
            startup["model"] = "fixture/reported-model";
            startup["permissionMode"] = "default";
        }
        Emit(startup);
        void Start(string id, string name, object input) => Emit(new { type = "assistant", session_id = "synthetic-coding-native", message = new { content = new[] { new { type = "tool_use", id, name, input } } } });
        void Returned(string id, object content, bool error = false) => Emit(new { type = "user", session_id = "synthetic-coding-native", message = new { content = new[] { new { type = "tool_result", tool_use_id = id, content, is_error = error } } } });
        Start("api", "Read", new { file_path = Path.GetFullPath("FixtureApi.md") });
        Returned("api", await File.ReadAllTextAsync("FixtureApi.md"));
        if (!control)
        {
            Start("list", "mcp__constellate__list_decisions", new { task });
            var listed = await client.CallToolAsync("list_decisions", new Dictionary<string, object?> { ["task"] = task }, cancellationToken: timeout.Token);
            Returned("list", listed.Content, listed.IsError == true);
        }
        else
        {
            Start("absent", "mcp__constellate__read_decision", new { key });
            var absent = await client.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = key }, cancellationToken: timeout.Token);
            Returned("absent", absent.Content, absent.IsError == true);
        }
        if (mode is "coding-initial" or "coding-control-initial")
        {
            const string prefix = "Only after a definite not-found result, propose this initial assumption with empty evidence: ";
            var assumption = JsonSerializer.Deserialize<string>(prompt.Split('\n').Single(line => line.StartsWith(prefix, StringComparison.Ordinal))[prefix.Length..])!;
            Start("initial", "mcp__constellate__propose_revision", new { key, text = assumption, evidence = Array.Empty<object>() });
            var initial = await client.CallToolAsync("propose_revision", new Dictionary<string, object?> { ["key"] = key, ["text"] = assumption, ["evidence"] = Array.Empty<object>() }, cancellationToken: timeout.Token);
            Returned("initial", initial.Content, initial.IsError == true);
        }
        Start("rule", "mcp__constellate__read_decision", new { key });
        var rule = await client.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = key }, cancellationToken: timeout.Token);
        Returned("rule", rule.Content, rule.IsError == true);
        var source = "// Synthetic emitted source: café 🌟\r\nnamespace Synthetic; public sealed class " + Path.GetFileNameWithoutExtension(target) + " { }\r\n";
        Start("write", "Write", new { file_path = Path.GetFullPath(target), content = source });
        await File.WriteAllBytesAsync(target, Encoding.UTF8.GetBytes(source));
        Returned("write", "Synthetic native Write completed.");
        var result = JsonSerializer.SerializeToNode(new { type = "result", subtype = "success", session_id = "synthetic-coding-native", is_error = false })!;
        if (mode == "coding-settings")
            result["modelUsage"] = JsonSerializer.SerializeToNode(new Dictionary<string, object>
            {
                ["fixture/unrelated-model"] = new { contextWindow = 9000 },
                ["fixture/reported-model"] = new { contextWindow = 1_000_000 }
            });
        Emit(result);
        return rule.IsError == true ? 8 : 0;
    }
}
