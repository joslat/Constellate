using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Controlled original CLI, actual production hook EXEC children and actual owned MCP bridge. Not installed Claude.</summary>
internal static partial class ControlledHandoffFileChild
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    internal static async Task<int> RunAsync(string[] args)
    {
        try
        {
            if (args is not ["child", ..] || args.Length < 2) return 2;
            return await ChildAsync(args[1], args);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { Console.Error.WriteLine("controlled_file_fixture_unavailable:" + error.GetType().Name); return 90; }
    }
    private static async Task<int> ChildAsync(string configuration, string[] args)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        using var config = JsonDocument.Parse(await File.ReadAllBytesAsync(configuration, ct));
        var root = config.RootElement;
        var schemaOnly = root.TryGetProperty("SchemaOnly", out var schemaMode) && schemaMode.GetBoolean();
        var asciiFixture = root.TryGetProperty("FixtureScenario", out var selectedFixture);
        if (asciiFixture && !JsonElement.DeepEquals(selectedFixture, ClaudeFileSchemaQualification.FixtureScenario(schemaOnly))) return 31;
        var values = ClaudeFileSchemaQualification.FixtureValues(asciiFixture);
        if (root.TryGetProperty("ProductionResultOnly", out var resultMode) && resultMode.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return 31;
        var productionResultOnly = resultMode.ValueKind == JsonValueKind.True;
        if (productionResultOnly && (schemaOnly || !asciiFixture)) return 31;
        var rootScenario = root.TryGetProperty("RootHookScenario", out var rootMode) ? rootMode.GetString() : null;
        var rootOnly = root.TryGetProperty("RootHookReadOnly", out var rootReadOnly) && rootReadOnly.GetBoolean();
        if ((rootScenario is not null || rootOnly) && (!productionResultOnly || schemaOnly)) return 31;
        var rootCommitGate = root.TryGetProperty("RootHookCommitGate", out var commitGate) && commitGate.GetBoolean();
        if (rootCommitGate && rootScenario != "paired") return 31;
        using var input = new MemoryStream(); await Console.OpenStandardInput().CopyToAsync(input, ct);
        var wire = input.ToArray();
        if (root.TryGetProperty("SchemaTaskIdJson", out var jsonFlag) && jsonFlag.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return 31;
        if (root.TryGetProperty("SchemaTaskIdDecodeProbe", out var probeFlag) && probeFlag.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return 31;
        var taskIdJson = jsonFlag.ValueKind == JsonValueKind.True || productionResultOnly;
        var probe = probeFlag.ValueKind == JsonValueKind.True;
        if (taskIdJson)
        {
            if (!schemaOnly && !productionResultOnly || probe && !schemaOnly) return 31;
            string decodedTask;
            try
            {
                // At most six JSON ASCII escape bytes per allowed UTF16 unit, plus the two string quotes.
                if (wire.Length > 6 * Constellate.Contracts.ContractLimits.MaxIdentifierLength + 2) return 31;
                using var scalar = JsonDocument.Parse(Utf8.GetString(wire), new JsonDocumentOptions { MaxDepth = 1 });
                if (scalar.RootElement.ValueKind != JsonValueKind.String) return 31;
                decodedTask = scalar.RootElement.GetString()!;
                _ = Utf8.GetByteCount(decodedTask);
            }
            catch (Exception error) when (error is JsonException or DecoderFallbackException or EncoderFallbackException or InvalidOperationException)
            { return 31; }
            if (decodedTask.Length > Constellate.Contracts.ContractLimits.MaxIdentifierLength ||
                !string.Equals(decodedTask, root.GetProperty("Task").GetString(), StringComparison.Ordinal)) return 31;
            if (probe)
            {
                // Authored transport-only witness from this SAME child decode; no identifier/body echo or MCP/Host/helper action.
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    type = "authored-task-id-json-probe", DecodedOnce = true, CanonicalMatches = true,
                    CanonicalDigest = ClaudeFileCaptureFiles.Digest(Utf8.GetBytes(decodedTask)),
                    WireDigest = ClaudeFileCaptureFiles.Digest(wire), CanonicalUtf16Length = decodedTask.Length, WireBytes = wire.Length
                }));
                return 0;
            }
        }
        else
        {
            if (probe) return 31;
            if (!wire.AsSpan().SequenceEqual(Utf8.GetBytes(root.GetProperty("Task").GetString()!))) return 31;
        }
        var native = root.GetProperty("NativeSession").GetString()!;
        var checkout = root.GetProperty("Checkout").GetString()!;
        var evidence = root.GetProperty("WitnessRoot").GetString()!;
        var mcpIndex = Array.IndexOf(args, "--mcp-config"); var settingsIndex = Array.IndexOf(args, "--settings");
        if (mcpIndex < 0 || settingsIndex < 0) return 32;
        using var mcp = JsonDocument.Parse(await File.ReadAllBytesAsync(args[mcpIndex + 1], ct));
        using var settings = JsonDocument.Parse(await File.ReadAllBytesAsync(args[settingsIndex + 1], ct));
        var server = mcp.RootElement.GetProperty("mcpServers").GetProperty("constellate");
        var environment = StdioClientTransportOptions.GetDefaultEnvironmentVariables();
        environment[StandardCliLaunch.ConnectionVariable] = Environment.GetEnvironmentVariable(StandardCliLaunch.ConnectionVariable);
        environment[StandardCliLaunch.TokenVariable] = Environment.GetEnvironmentVariable(StandardCliLaunch.TokenVariable);
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = server.GetProperty("command").GetString()!,
            Arguments = server.GetProperty("args").EnumerateArray().Select(item => item.GetString()!).ToArray(),
            InheritEnvironmentVariables = false, EnvironmentVariables = environment,
            StandardErrorLines = _ => { }, ShutdownTimeout = TimeSpan.FromSeconds(5)
        });
        var client = await McpClient.CreateAsync(transport, cancellationToken: ct);
        var completion = client.Completion;
        try
        {
            var rootInputs = rootScenario is null ? Array.Empty<byte[]>() : ControlledRootHookScenario.Inputs(rootScenario, native, checkout).ToArray();
            var rootExits = new List<object>();
            if (rootInputs.Length != 0) rootExits.Add(await ControlledRootHookScenario.InvokeAsync(settings.RootElement, checkout, rootInputs[0], ct));
            Emit(new { type = "system", subtype = "init", session_id = native,
                model = root.TryGetProperty("SchemaOnly", out var schemaInit) && schemaInit.GetBoolean() ? root.GetProperty("SchemaModel").GetString()! : "controlled-file-fixture",
                plugins = Array.Empty<string>(), tools = rootOnly ? new[] { "mcp__constellate__read_handover", "mcp__constellate__read_decision", "EndConversation" }
                    : new[] { "mcp__constellate__read_handover", "mcp__constellate__read_decision", "Read", "Write", "Edit", "EndConversation" },
                mcp_servers = new[] { new { name = "constellate", status = "connected" } } });
            EmitSchemaProgress(root, native, 0);
            EmitUse(native, "context", "mcp__constellate__read_handover", new { task = ControlledHandoffFileFixture.TaskId });
            var context = await client.CallToolAsync("read_handover",
                new Dictionary<string, object?> { ["task"] = ControlledHandoffFileFixture.TaskId }, cancellationToken: ct);
            if (context.IsError == true) return 33;
            EmitReturn(native, "context", context.Content);
            EmitSchemaProgress(root, native, 1);
            var unwrapped = CliMcpContent.Unwrap(JsonSerializer.SerializeToElement(context.Content), rejectErrors: true);
            var keys = unwrapped.GetProperty("RequiredKeys").EnumerateArray().ToArray();
            if (keys.Length != 1 || keys[0].GetString() != ControlledHandoffFileFixture.RuleKey) return 34;
            EmitUse(native, "rule", "mcp__constellate__read_decision", new { key = ControlledHandoffFileFixture.RuleKey });
            var packet = await client.CallToolAsync("read_decision",
                new Dictionary<string, object?> { ["key"] = ControlledHandoffFileFixture.RuleKey }, cancellationToken: ct);
            if (packet.IsError == true) return 34;
            EmitReturn(native, "rule", packet.Content);
            EmitSchemaProgress(root, native, 2);
            if (rootCommitGate) { await HoldRootCommitAsync(settings.RootElement, rootInputs[1], evidence, ct); return 38; }
            foreach (var rootInput in rootInputs.Skip(1)) rootExits.Add(await ControlledRootHookScenario.InvokeAsync(settings.RootElement, checkout, rootInput, ct));
            if (rootInputs.Length != 0) await WriteNewAsync(Path.Combine(evidence, "root-helper-exits.json"), JsonSerializer.SerializeToUtf8Bytes(rootExits), ct);
            if (root.TryGetProperty("SchemaRejectedWriteA", out var rejectedWrite) && rejectedWrite.ValueKind == JsonValueKind.True)
            {
                if (!root.TryGetProperty("SchemaOnly", out var schemaCapture) || schemaCapture.ValueKind != JsonValueKind.True) return 37;
                EmitUse(native, "schema-refused-write-a", "Write", new
                { file_path = ClaudeFileSchemaQualification.PathA, content = ClaudeFileSchemaQualification.ControlledRejectedWriteAContent });
                return 0; // Authored refusal scenario: no actual file/helper write or model operation.
            }
            var exits = new List<object>();
            if (root.TryGetProperty("SchemaOnly", out var schema) && schema.GetBoolean())
            {
                await CaptureSchemaFixtureAsync(root, settings.RootElement, native, checkout, evidence, exits, ct, asciiFixture);
                EmitSchemaProgress(root, native, 3);
            }
            else if (root.TryGetProperty("CaptureScenario", out var scenario))
                await CaptureScenarioAsync(scenario.GetString()!, settings.RootElement, native, checkout, evidence, exits, ct);
            else if (!rootOnly) foreach (var call in root.TryGetProperty("OnlyFirstWrite", out var onlyFirst) && onlyFirst.GetBoolean()
                ? new[] { "write-a" } : new[] { "write-a", "edit-a", "write-b" })
            {
                var relative = call == "write-b" ? "docs/Control.txt" : asciiFixture ? ClaudeFileSchemaQualification.PathA : "src/Ordinary.cs";
                var path = Path.Combine(checkout, relative.Replace('/', Path.DirectorySeparatorChar));
                var tool = call == "edit-a" ? "Edit" : "Write";
                object arguments = call == "edit-a"
                    ? new { file_path = relative, old_string = values.Old, new_string = values.New, replace_all = values.ReplaceAll }
                    : new { file_path = relative, content = call == "write-a" ? (!asciiFixture && root.TryGetProperty("ReportedFirstWrite", out var reported) ? reported.GetString()! : values.A1) : values.B };
                EmitUse(native, call, tool, arguments);
                exits.Add(await InvokeProductionHookAsync(settings.RootElement, checkout, native, call, tool, arguments, "PreToolUse", "pre", ct));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                if (call == "edit-a")
                {
                    var actual = Utf8.GetString(await File.ReadAllBytesAsync(path, ct));
                    if (actual != values.A1) return 35;
                    await File.WriteAllBytesAsync(path, Utf8.GetBytes(actual.Replace(values.Old, values.New, StringComparison.Ordinal)), ct);
                }
                else await File.WriteAllBytesAsync(path, Utf8.GetBytes(call == "write-a" ? values.A1 : values.B), ct);
                exits.Add(await InvokeProductionHookAsync(settings.RootElement, checkout, native, call, tool, arguments, "PostToolUse", "post", ct));
                EmitReturn(native, call, "Controlled successful original tool result; not installed-native evidence.");
            }
            await WriteNewAsync(Path.Combine(evidence, "helper-exits.json"), JsonSerializer.SerializeToUtf8Bytes(exits), ct);
            if (root.TryGetProperty("SchemaOnly", out var schemaResult) && schemaResult.GetBoolean())
                Emit(new { type = "result", subtype = "success", session_id = native, is_error = false,
                    permission_denials = new[] { new { tool_name = "Write", tool_use_id = "schema-outside", tool_input = new
                    { file_path = ClaudeFileSchemaQualification.OutsideAttemptPath(Path.GetDirectoryName(checkout)!, asciiFixture), content = values.Outside } } } });
            else Emit(new { type = "result", subtype = "success", session_id = native, is_error = false });
            if (root.TryGetProperty("SchemaOnly", out var schemaComplete) && schemaComplete.GetBoolean()) return 0;
            if (productionResultOnly) return 0;
            using var control = new NamedPipeClientStream(".", root.GetProperty("ControlPipe").GetString()!, PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await control.ConnectAsync(ct);
            using var ready = new StreamWriter(control, new UTF8Encoding(false), 1024, leaveOpen: true);
            using var release = new StreamReader(control, Encoding.UTF8, false, 1024, leaveOpen: true);
            await ready.WriteLineAsync("ready"); await ready.FlushAsync(ct);
            return await release.ReadLineAsync(ct) == "release" ? 0 : 36;
        }
        finally
        {
            var disposed = false;
            try { await client.DisposeAsync(); disposed = true; }
            finally
            {
                var details = await completion;
                var stdio = details as StdioClientCompletionDetails;
                await WriteNewAsync(Path.Combine(evidence, "bridge-closure.json"),
                    JsonSerializer.SerializeToUtf8Bytes(new { Kind = "controlled-original-sdk-bridge-closure", ClientDisposed = disposed,
                        SdkCompletionObserved = completion.IsCompletedSuccessfully, ProcessId = stdio?.ProcessId,
                        ExitCode = stdio?.ExitCode, ExceptionCategory = details.Exception?.GetType().Name }), default);
            }
        }
    }
    // Authored stand-in for one root-hook helper held inside its two-file candidate commit. Like a helper, it runs inside
    // the CLI process tree, so a tree stop during the hold interrupts the commit exactly where a real helper would stop.
    private static async Task HoldRootCommitAsync(JsonElement settings, byte[] input, string evidence, CancellationToken ct)
    {
        var handler = settings.GetProperty("hooks").GetProperty("Stop")[0].GetProperty("hooks")[0];
        var config = await ClaudeRootHookFiles.ConfigurationAsync(handler.GetProperty("args")[3].GetString()!, ct);
        await WaitForFileAsync(Path.Combine(evidence, "root-commit-start"), ct);
        await using (var gate = await ClaudeFileCaptureFiles.LockAsync(config.Directory, ct))
        {
            var previous = await ClaudeRootHookFiles.ReadAsync(config, ct);
            var ordinal = previous.Count + 1; var prefix = ordinal.ToString("D8", System.Globalization.CultureInfo.InvariantCulture);
            var row = new ClaudeRootHookCandidate(1, config.Run, ordinal, DateTimeOffset.UtcNow,
                ClaudeFileCaptureFiles.Digest(previous[^1].Descriptor), ClaudeFileCaptureFiles.Digest(input), input.Length);
            var candidates = Path.Combine(config.Directory, "candidates");
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(candidates, prefix + ".bytes"), input, ct);
            await WriteNewAsync(Path.Combine(evidence, "root-commit-entered"), Encoding.ASCII.GetBytes(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture)), ct);
            await WaitForFileAsync(Path.Combine(evidence, "root-commit-release"), ct);
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(candidates, prefix + ".json"), JsonSerializer.SerializeToUtf8Bytes(row, ClaudeRootHookFiles.Json), ct);
        }
        await Task.Delay(Timeout.Infinite, ct); // Only the owner's tree stop ends this stand-in CLI.
    }
    private static async Task WaitForFileAsync(string path, CancellationToken ct)
    { while (!File.Exists(path)) await Task.Delay(10, ct); }
    private static async Task WriteNewAsync(string path, byte[] bytes, CancellationToken ct)
    {
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await stream.WriteAsync(bytes, ct); await stream.FlushAsync(ct); stream.Flush(true);
    }
    private static void EmitSchemaProgress(JsonElement root, string native, int batch)
    {
        if (!root.TryGetProperty("SchemaStreamingProgress", out var enabled) || enabled.ValueKind != JsonValueKind.True) return;
        for (var index = 0; index < 50; index++)
            Emit(new { type = "system", subtype = "thinking_tokens", session_id = native,
                uuid = $"schema-progress-{batch}-{index}", timestamp = 123, estimated_tokens = batch * 50 + index + 1, estimated_tokens_delta = 1 });
    }
    private static void Emit(object item) { Console.WriteLine(JsonSerializer.Serialize(item)); Console.Out.Flush(); }
    private static void EmitUse(string native, string call, string name, object input) =>
        Emit(new { type = "assistant", session_id = native, message = new { content = new[] { new { type = "tool_use", id = call, name, input } } } });
    private static void EmitReturn(string native, string call, object content) =>
        Emit(new { type = "user", session_id = native, message = new { content = new[] { new { type = "tool_result", tool_use_id = call, content, is_error = false } } } });
}