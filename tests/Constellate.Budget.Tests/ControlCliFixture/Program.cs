using System.Text.Json;

if (args[0].StartsWith("codex-", StringComparison.Ordinal)) return await CodexFixture.Run(args);

// A controlled child, never Claude. It accepts exactly the reader's two control messages.
var scenario = args[0]; var options = args[1..];
bool Pair(string name, string value) => Array.IndexOf(options, name) is var i && i >= 0 && i + 1 < options.Length && options[i + 1] == value;
var cwd = Directory.GetCurrentDirectory();
var settings = Path.Combine(cwd, "settings.json");
if (!Pair("--settings", settings) || !Pair("--setting-sources", "") || !Pair("--tools", "") ||
    !Pair("--input-format", "stream-json") || !Pair("--output-format", "stream-json") ||
    !Pair("--mcp-config", "{\"mcpServers\":{}}") || !Pair("--permission-prompts", "none") ||
    !options.Contains("--safe-mode") || !options.Contains("--strict-mcp-config") || !options.Contains("--disable-slash-commands") ||
    !options.Contains("--no-session-persistence") || !options.Contains("--no-chrome") || !options.Contains("--print") ||
    !options.Contains("--verbose") || options.Contains("--bare")) return 91;
using (var config = JsonDocument.Parse(File.ReadAllText(settings)))
    if (!config.RootElement.GetProperty("disableAllHooks").GetBoolean()) return 92;
var subtypes = new List<string>();
async Task<JsonElement> Request(string expected)
{
    using var doc = JsonDocument.Parse(await Console.In.ReadLineAsync() ?? "null");
    var message = doc.RootElement;
    if (message.GetProperty("type").GetString() != "control_request" || message.GetProperty("request").GetProperty("subtype").GetString() != expected)
        throw new InvalidDataException("Unexpected fixture request.");
    subtypes.Add(expected);
    var facts = Path.Combine(cwd, "fixture-facts.json");
    File.WriteAllText(facts + ".tmp", JsonSerializer.Serialize(new { pid = Environment.ProcessId, argsVerified = true, subtypes }));
    File.Move(facts + ".tmp", facts, overwrite: true);
    return message.Clone();
}
async Task Reply(string id, object response) => await Console.Out.WriteLineAsync(JsonSerializer.Serialize(new { type = "control_response", response = new { subtype = "success", request_id = id, response } }));
var initialize = await Request("initialize");
if (scenario == "never-initialize-locked-facts")
{
    using var heldFacts = File.Open(Path.Combine(cwd, "fixture-facts.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    File.WriteAllText(Path.Combine(cwd, "fixture-facts.locked"), "exclusive facts handle acquired");
    await Task.Delay(Timeout.Infinite); return 93;
}
if (scenario == "never-initialize") { await Task.Delay(Timeout.Infinite); return 93; }
if (scenario == "reverse") { await Console.Out.WriteLineAsync("{\"type\":\"control_request\",\"request_id\":\"reverse\",\"request\":{\"subtype\":\"can_use_tool\"}}"); return 0; }
if (scenario == "overlong") { await Console.Out.WriteLineAsync(new string('x', 65_537)); return 0; }
if (scenario == "malformed") { await Console.Out.WriteLineAsync("{private-fixture-secret"); return 0; }
if (scenario == "truncated") { await Console.Out.WriteAsync("{\"type\":\"control_response\""); return 0; }
if (scenario == "control-error") { await Console.Out.WriteLineAsync("{\"type\":\"control_response\",\"response\":{\"subtype\":\"error\",\"request_id\":\"constellate-initialize\",\"error\":\"private-fixture-secret\"}}"); return 0; }
if (scenario == "stderr-flood") { await Console.Error.WriteAsync(new string('x', 65_537)); return 0; }
await Console.Out.WriteLineAsync("{\"type\":\"system\",\"subtype\":\"hook_started\"}"); // Does not claim hooks absent.
await Reply(scenario == "wrong-id" ? "wrong" : initialize.GetProperty("request_id").GetString()!,
    new { account = new { apiProvider = scenario == "third-party" ? "bedrock" : "firstParty", apiKeySource = scenario == "api-key" ? "ANTHROPIC_API_KEY" : "oauth" } });
if (scenario is "api-key" or "third-party" or "wrong-id") return 0;
var usage = await Request("get_usage");
if (!usage.GetProperty("request").GetProperty("skip_behaviors").GetBoolean()) return 94;
var unavailable = scenario == "missing-profile";
await Reply(usage.GetProperty("request_id").GetString()!, new { session = new { }, subscription_type = unavailable ? null : "max", rate_limits_available = !unavailable,
    rate_limits = unavailable ? null : new { five_hour = new { utilization = (double?)80, resets_at = "2026-12-01T00:00:00Z" } }, behaviors = (object?)null });
if (scenario == "late-model") await Console.Out.WriteLineAsync("{\"type\":\"assistant\",\"message\":{\"content\":\"private-fixture-secret\"}}");
if (scenario == "duplicate") await Reply(usage.GetProperty("request_id").GetString()!, new { });
if (scenario == "hang-after") { await Task.Delay(Timeout.Infinite); return 95; }
if (await Console.In.ReadLineAsync() is not null) return 96; // Only stdin EOF is allowed after the read.
return scenario == "nonzero" ? 7 : 0;
