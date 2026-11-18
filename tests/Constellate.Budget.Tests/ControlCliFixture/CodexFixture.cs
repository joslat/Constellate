using System.Text.Json;

internal static class CodexFixture
{
    private static readonly string[] Names = ["simple", "a.b", "quote\"slash\\", "astral🌟", "control\nname"];
    private static readonly string[] Features = ["apps", "plugins", "hooks", "multi_agent", "memories", "shell_tool", "view_image", "goals"];
    internal static async Task<int> Run(string[] args)
    {
        var scenario = args[0]; var metadata = args[1] == "mcp"; var cwd = Directory.GetCurrentDirectory();
        var expectedPolicy = Features.Select(feature => "features." + feature + "=false")
            .Concat(["web_search=\"disabled\"", "analytics.enabled=false", "skills.bundled.enabled=false", "project_doc_max_bytes=0"]).ToArray();
        var policyApplied = expectedPolicy.All(args.Contains);
        var disableMapPresent = args.Any(argument => argument.StartsWith("mcp_servers=", StringComparison.Ordinal));
        var methods = new List<string>();
        void Save()
        {
            var facts = Path.Combine(cwd, metadata ? "inventory-facts.json" : "usage-facts.json");
            File.WriteAllText(facts + ".tmp", JsonSerializer.Serialize(new { pid = Environment.ProcessId, methods, cwd, policyApplied, disableMapPresent }));
            File.Move(facts + ".tmp", facts, overwrite: true);
        }
        Save();
        if (metadata)
        {
            if (!args[1..4].SequenceEqual(new[] { "mcp", "list", "--json" }) || disableMapPresent) return 81;
            if (args.Length > 4 && (!policyApplied || args[4..].Chunk(2).Any(pair => pair.Length != 2 || pair[0] != "-c" || !expectedPolicy.Contains(pair[1])))) return 81;
            if (scenario == "codex-inventory-hang") { await Task.Delay(Timeout.Infinite); return 82; }
            if (scenario == "codex-inventory-duplicate") { await Console.Out.WriteLineAsync("[{\"name\":\"a\",\"enabled\":true},{\"name\":\"a\",\"enabled\":false}]"); return 0; }
            var names = scenario == "codex-generated-apps" && !policyApplied ? Names.Append("generated-app-fixture") : Names;
            await Console.Out.WriteLineAsync(JsonSerializer.Serialize(names.Select(name => new { name, enabled = true,
                transport = new { env = new { SECRET = "private-inventory-secret" }, http_headers = new { Authorization = "private-header-secret" } } })));
            return scenario == "codex-inventory-nonzero" ? 6 : 0;
        }
        if (!args[1..4].SequenceEqual(new[] { "app-server", "--listen", "stdio://" })) return 83;
        var expected = "mcp_servers={\"simple\"={enabled=false},\"a.b\"={enabled=false},\"quote\\\"slash\\\\\"={enabled=false},\"astral\\U0001F31F\"={enabled=false},\"control\\u000Aname\"={enabled=false}}";
        if (!args.Contains(expected)) return 84;
        foreach (var feature in Features) if (!args.Contains("features." + feature + "=false")) return 85;
        foreach (var policy in new[] { "web_search=\"disabled\"", "analytics.enabled=false", "skills.bundled.enabled=false", "project_doc_max_bytes=0" })
            if (!args.Contains(policy)) return 86;
        async Task<JsonElement> Request(string method)
        {
            using var doc = JsonDocument.Parse(await Console.In.ReadLineAsync() ?? "null");
            if (doc.RootElement.GetProperty("method").GetString() != method) throw new InvalidDataException("Wrong control method.");
            methods.Add(method); Save(); return doc.RootElement.Clone();
        }
        async Task Reply(int id, object result) => await Console.Out.WriteLineAsync(JsonSerializer.Serialize(new { id, result }));
        async Task Passive()
        {
            await Console.Out.WriteLineAsync("{\"method\":\"account/updated\",\"params\":{\"authMode\":\"chatgpt\",\"planType\":\"pro\"}}");
            await Console.Out.WriteLineAsync("{\"method\":\"account/rateLimits/updated\",\"params\":{\"rateLimits\":{\"primary\":{\"usedPercent\":1}}}}");
        }
        _ = await Request("initialize");
        if (scenario == "codex-passive") await Passive();
        if (scenario == "codex-passive-bad-params") await Console.Out.WriteLineAsync("{\"method\":\"account/updated\",\"params\":[]}");
        if (scenario == "codex-passive-request") await Console.Out.WriteLineAsync("{\"id\":99,\"method\":\"account/updated\",\"params\":{}}");
        if (scenario == "codex-reverse") { await Console.Out.WriteLineAsync("{\"id\":99,\"method\":\"item/commandExecution/requestApproval\",\"params\":{}}"); return 0; }
        if (scenario == "codex-malformed") { await Console.Out.WriteLineAsync("{private-inventory-secret"); return 0; }
        await Reply(scenario == "codex-wrong-id" ? 9 : 1, new { userAgent = "controlled fixture", codexHome = cwd, platformFamily = "fixture", platformOs = "fixture" });
        if (scenario == "codex-wrong-id") return 0;
        _ = await Request("initialized");
        var config = await Request("config/read");
        if (scenario == "codex-passive") await Passive();
        if (config.GetProperty("params").GetProperty("cwd").GetString() != cwd || config.GetProperty("params").GetProperty("includeLayers").GetBoolean()) return 87;
        var servers = Names.ToDictionary(name => name, name => new { enabled = scenario == "codex-enabled-server" && name == "simple" });
        if (scenario == "codex-new-server") servers["new-entry"] = new { enabled = false };
        var flags = Features.ToDictionary(name => name, name => scenario == "codex-policy-change" && name == "hooks");
        await Reply(2, new { config = new { mcp_servers = servers, features = flags, web_search = "disabled", analytics = new { enabled = false },
            skills = new { bundled = new { enabled = false } }, project_doc_max_bytes = 0 } });
        if (scenario is "codex-enabled-server" or "codex-new-server" or "codex-policy-change")
        { if (await Console.In.ReadLineAsync() is not null) return 88; return 0; }
        var usage = await Request("account/rateLimits/read");
        if (usage.GetProperty("params").GetProperty("supportsLunaReserve").GetBoolean()) return 89;
        if (scenario == "codex-passive-only") { await Passive(); return 0; }
        await Reply(3, new { accountId = "private-account-secret", ordinaryUsageAllowed = false,
            rateLimits = new { limitId = "codex", primary = new { usedPercent = 80, windowDurationMins = 300, resetsAt = 1_800_000_000 } } });
        if (scenario == "codex-passive") await Passive();
        if (scenario == "codex-late-model") await Console.Out.WriteLineAsync("{\"method\":\"item/agentMessage/delta\",\"params\":{\"delta\":\"private-inventory-secret\"}}");
        if (scenario == "codex-duplicate") await Reply(3, new { });
        if (scenario == "codex-hang-after") { await Task.Delay(Timeout.Infinite); return 90; }
        if (await Console.In.ReadLineAsync() is not null) return 91;
        return scenario == "codex-nonzero" ? 7 : 0;
    }
}
