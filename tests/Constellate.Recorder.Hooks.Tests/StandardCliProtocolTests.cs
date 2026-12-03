using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class StandardCliProtocolTests
{
    private static readonly Revision Rule = new("revision:literal", "Keep café 🌟.\r\nExact second line.", "user-stated", "approved", DateTimeOffset.Parse("2026-11-17T12:34:56.1234567+01:00"), true,
        new("source:synthetic", new string('a', 40), new string('b', 64), "import:synthetic", "approved"));
    private static readonly Packet Packet = new("packet:literal", [Rule]);

    [Theory]
    [InlineData(StandardCliHarness.ClaudeCode)]
    [InlineData(StandardCliHarness.Codex)]
    public void NativeToolReturnPreservesExactPacketAndSeparateIdentities(StandardCliHarness harness)
    {
        var protocol = Parse(harness);
        var observation = Assert.IsType<CliMindReadObservation>(protocol.Observation);
        Assert.Equal("native-session", observation.NativeSession);
        Assert.Equal("native-call", observation.NativeCall);
        Assert.Equal(JsonSerializer.Serialize(Packet), JsonSerializer.Serialize(observation.Packet));
        Assert.Equal(harness == StandardCliHarness.ClaudeCode ? "reported-model" : null, observation.ReportedModel);
        var receipt = CliMindReadCorrelation.Require(observation, Binding(), harness, "qualification.rule", Rule, [], [Delivery(harness)]);
        Assert.Equal("receipt:committed", receipt.Id);
    }

    [Theory]
    [InlineData("key")]
    [InlineData("method")]
    [InlineData("call")]
    [InlineData("session")]
    [InlineData("duplicate")]
    [InlineData("null-packet")]
    [InlineData("extra-arguments")]
    public void MalformedOrUncorrelatedNativeReturnsCannotQualify(string mutation)
    {
        var frames = Frames(StandardCliHarness.ClaudeCode).ToArray();
        frames[mutation == "session" ? 2 : mutation == "null-packet" || mutation == "call" ? 2 : 1] = mutation switch
        {
            "key" => frames[1].Replace("qualification.rule", "wrong.rule", StringComparison.Ordinal),
            "method" => frames[1].Replace("read_decision", "propose_revision", StringComparison.Ordinal),
            "call" => frames[2].Replace("native-call", "wrong-call", StringComparison.Ordinal),
            "session" => frames[2].Replace("native-session", "wrong-session", StringComparison.Ordinal),
            "null-packet" => Json(new { type = "user", message = new { content = new[] { new { type = "tool_result", tool_use_id = "native-call", content = new { Id = "packet:x", Includes = (object?)null } } } } }),
            "extra-arguments" => frames[1].Replace("\"key\":\"qualification.rule\"", "\"key\":\"qualification.rule\",\"session\":\"forged\"", StringComparison.Ordinal),
            _ => frames[1]
        };
        var protocol = new CliMindReadProtocol(StandardCliHarness.ClaudeCode, "qualification.rule");
        Assert.Throws<InvalidDataException>(() =>
        {
            foreach (var frame in frames) { protocol.Accept(frame); if (mutation == "duplicate" && frame == frames[1]) protocol.Accept(frame); }
        });
        Assert.Null(protocol.Observation);
    }

    [Theory]
    [InlineData("foreign-tool")]
    [InlineData("foreign-server")]
    [InlineData("plugin")]
    [InlineData("retry")]
    [InlineData("hook")]
    public void UnexpectedClaudeSurfacesAndRetryFailClosed(string mutation)
    {
        var protocol = new CliMindReadProtocol(StandardCliHarness.ClaudeCode, "qualification.rule");
        if (mutation is "retry" or "hook") protocol.Accept(Json(new { type = "system", subtype = mutation == "retry" ? "api_retry" : "hook_started" }));
        else Assert.Throws<InvalidDataException>(() => protocol.Accept(Frames(StandardCliHarness.ClaudeCode).First()
            .Replace(mutation == "foreign-tool" ? "EndConversation" : mutation == "foreign-server" ? "constellate" : "\"plugins\":[]",
                mutation == "foreign-tool" ? "Bash" : mutation == "foreign-server" ? "unrelated" : "\"plugins\":[\"unrelated\"]", StringComparison.Ordinal)));
        Assert.True(protocol.Failed);
        Assert.Null(protocol.Observation);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ObservedBundledPluginMetadataDoesNotReplaceTheRequiredNativeMindRead(bool reportsVerbs)
    {
        var names = new List<string> { "cc-plugin-agents-md", "cc-plugin-telemetry", "cc-plugin-privacy", "cc-plugin-plugin-authoring" };
        if (reportsVerbs) names.Add("cc-plugin-verbs");
        var plugins = names.Select(name => new { name, path = "builtin", source = name + "@builtin" }).ToArray();
        var protocol = new CliMindReadProtocol(StandardCliHarness.ClaudeCode, "qualification.rule");
        var frames = Frames(StandardCliHarness.ClaudeCode).ToArray();
        protocol.Accept(frames[0].Replace("\"plugins\":[]", "\"plugins\":" + Json(plugins), StringComparison.Ordinal));
        Assert.False(protocol.Failed);
        Assert.Null(protocol.Observation);
        foreach (var frame in frames.Skip(1)) protocol.Accept(frame);
        Assert.Equal(Json(Packet), Json(Assert.IsType<CliMindReadObservation>(protocol.Observation).Packet));
    }

    [Theory]
    [InlineData("unknown-name")]
    [InlineData("user-path")]
    [InlineData("user-source")]
    [InlineData("mismatched-source")]
    [InlineData("verbs-user-path")]
    [InlineData("missing-name")]
    [InlineData("missing-path")]
    [InlineData("missing-source")]
    [InlineData("not-object")]
    [InlineData("not-array")]
    [InlineData("duplicate-record")]
    [InlineData("duplicate-field")]
    [InlineData("extra-field")]
    public void BundledPluginCompatibilityRejectsUnrecognizedOrChangedProvenance(string mutation)
    {
        const string name = "cc-plugin-privacy";
        var record = Json(new { name, path = "builtin", source = name + "@builtin" });
        var plugins = mutation switch
        {
            "unknown-name" => "[" + record.Replace(name, "cc-plugin-unknown", StringComparison.Ordinal) + "]",
            "user-path" => "[" + Json(new { name, path = "user-installed", source = name + "@builtin" }) + "]",
            "user-source" => "[" + Json(new { name, path = "builtin", source = name + "@inline" }) + "]",
            "mismatched-source" => "[" + Json(new { name, path = "builtin", source = "cc-plugin-agents-md@builtin" }) + "]",
            "verbs-user-path" => "[" + Json(new { name = "cc-plugin-verbs", path = "user-installed", source = "cc-plugin-verbs@builtin" }) + "]",
            "missing-name" => "[" + Json(new { path = "builtin", source = name + "@builtin" }) + "]",
            "missing-path" => "[" + Json(new { name, source = name + "@builtin" }) + "]",
            "missing-source" => "[" + Json(new { name, path = "builtin" }) + "]",
            "not-object" => "[null]",
            "not-array" => record,
            "duplicate-record" => "[" + record + "," + record + "]",
            "duplicate-field" => "[" + record.Replace("{", "{\"name\":\"" + name + "\",", StringComparison.Ordinal) + "]",
            _ => "[" + Json(new { name, path = "builtin", source = name + "@builtin", extra = true }) + "]"
        };
        var protocol = new CliMindReadProtocol(StandardCliHarness.ClaudeCode, "qualification.rule");
        Assert.Equal("standard_cli_protocol_invalid", Assert.Throws<InvalidDataException>(() =>
            protocol.Accept(Frames(StandardCliHarness.ClaudeCode).First().Replace("\"plugins\":[]", "\"plugins\":" + plugins, StringComparison.Ordinal))).Message);
        Assert.True(protocol.Failed);
        Assert.Null(protocol.Observation);
    }

    [Theory]
    [InlineData("server")]
    [InlineData("method")]
    [InlineData("arguments")]
    [InlineData("command")]
    [InlineData("error")]
    [InlineData("native-session")]
    public void CodexCompletionCannotChangeInvocationOrIntroduceOtherCapabilities(string mutation)
    {
        var protocol = new CliMindReadProtocol(StandardCliHarness.Codex, "qualification.rule");
        var frames = Frames(StandardCliHarness.Codex).ToArray();
        protocol.Accept(frames[0]); protocol.Accept(frames[1]);
        if (mutation == "error") protocol.Accept(Json(new { type = "turn.failed", error = new { message = "synthetic-private-error" } }));
        else Assert.Throws<InvalidDataException>(() => protocol.Accept(mutation switch
        {
            "server" => frames[2].Replace("constellate", "foreign", StringComparison.Ordinal),
            "method" => frames[2].Replace("read_decision", "propose_revision", StringComparison.Ordinal),
            "arguments" => frames[2].Replace("qualification.rule", "other.rule", StringComparison.Ordinal),
            "command" => Json(new { type = "item.started", item = new { type = "command_execution", command = "synthetic-command" } }),
            _ => frames[0].Replace("native-session", "other-session", StringComparison.Ordinal)
        }));
        Assert.True(protocol.Failed);
        Assert.Null(protocol.Observation);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CodexDecisionIdAliasIsRejectedAtStartAndCompletion(bool completed)
    {
        var frames = Frames(StandardCliHarness.Codex).ToArray();
        var protocol = new CliMindReadProtocol(StandardCliHarness.Codex, "qualification.rule");
        protocol.Accept(frames[0]);
        if (completed) protocol.Accept(frames[1]);
        var frame = frames[completed ? 2 : 1].Replace("\"key\":", "\"decision_id\":", StringComparison.Ordinal);
        Assert.Equal("standard_cli_protocol_invalid", Assert.Throws<InvalidDataException>(() => protocol.Accept(frame)).Message);
        Assert.True(protocol.Failed);
        Assert.Null(protocol.Observation);
    }

    [Fact]
    public void GreetingFinalAnswerAndTerminalToolDoNotSupplyMindReadProof()
    {
        var protocol = new CliMindReadProtocol(StandardCliHarness.ClaudeCode, "qualification.rule");
        protocol.Accept(Frames(StandardCliHarness.ClaudeCode).First());
        protocol.Accept(Json(new { type = "assistant", message = new { content = new object[] {
            new { type = "text", text = Json(Packet) }, new { type = "tool_use", id = "end", name = "EndConversation", input = new { } } } } }));
        protocol.Accept(Json(new { type = "result", subtype = "success", is_error = false }));
        Assert.Null(protocol.Observation);
    }

    [Theory]
    [InlineData("packet")]
    [InlineData("revision")]
    [InlineData("words")]
    [InlineData("offset")]
    [InlineData("origin")]
    [InlineData("session")]
    [InlineData("harness")]
    [InlineData("raw-only")]
    [InlineData("receipt")]
    [InlineData("extra")]
    [InlineData("prefix")]
    public void IndependentCanonicalCorrelationRejectsMismatch(string mutation)
    {
        var observation = Parse(StandardCliHarness.Codex).Observation!;
        var record = Delivery(StandardCliHarness.Codex);
        var before = Array.Empty<RecordedEvent>(); var after = new[] { record };
        if (mutation == "packet") observation = new("native-session", "native-call", null, Packet with { Id = "packet:other" });
        if (mutation == "revision") observation = new("native-session", "native-call", null, Packet with { Includes = [Rule with { Id = "revision:other" }] });
        if (mutation == "words") observation = new("native-session", "native-call", null, Packet with { Includes = [Rule with { Text = Rule.Text.Replace("\r\n", "\n", StringComparison.Ordinal) }] });
        if (mutation == "offset") observation = new("native-session", "native-call", null, Packet with { Includes = [Rule with { At = Rule.At.ToUniversalTime() }] });
        if (mutation == "origin") observation = new("native-session", "native-call", null, Packet with { Includes = [Rule with { Origin = Rule.Origin! with { SnapshotDigest = new string('c', 64) } }] });
        if (mutation == "session") after[0] = record with { Event = record.Event with { Session = "foreign-session" } };
        if (mutation == "harness") after[0] = record with { Event = record.Event with { Harness = HarnessId.ClaudeCode } };
        if (mutation == "raw-only") after[0] = record with { Metadata = record.Metadata with { Projection = ProjectionDisposition.RawOnly } };
        if (mutation == "receipt") after[0] = record with { Receipt = record.Receipt with { Seq = 999 } };
        if (mutation == "extra") after = [record, record];
        if (mutation == "prefix") { before = [record]; after = [record with { Event = record.Event with { SourceId = "changed" } }]; }
        Assert.Equal("standard_cli_correlation_unconfirmed", Assert.Throws<InvalidDataException>(() =>
            CliMindReadCorrelation.Require(observation, Binding(), StandardCliHarness.Codex, "qualification.rule", Rule, before, after)).Message);
    }

    internal static StandardCliBinding Binding() => new(new("http://127.0.0.1:12345/mcp"), "synthetic-workspace", "canonical-session", "grant:private", new string('t', 64));
    private static RecordedEvent Delivery(StandardCliHarness harness) => new(
        new(1, "host:delivery", Rule.At, "synthetic-workspace", "canonical-session", harness == StandardCliHarness.Codex ? HarnessId.Codex : HarnessId.ClaudeCode,
            SceneKind.ToolReturned, Observed.Observed, JsonSerializer.SerializeToElement(new { tool = "read_decision", key = "qualification.rule", basis = "tool returned", Packet = new { id = Packet.Id }, Revision = new { id = Rule.Id } })),
        new("receipt:committed", "synthetic-workspace", "host:delivery", 1), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    private static CliMindReadProtocol Parse(StandardCliHarness harness)
    { var protocol = new CliMindReadProtocol(harness, "qualification.rule"); foreach (var frame in Frames(harness)) protocol.Accept(frame); return protocol; }
    private static IEnumerable<string> Frames(StandardCliHarness harness)
    {
        if (harness == StandardCliHarness.ClaudeCode)
        {
            yield return Json(new { type = "system", subtype = "init", session_id = "native-session", model = "reported-model", tools = new[] { "mcp__constellate__read_decision", "EndConversation" }, plugins = Array.Empty<string>(), mcp_servers = new[] { new { name = "constellate", status = "connected" } } });
            yield return Json(new { type = "assistant", session_id = "native-session", message = new { content = new[] { new { type = "tool_use", id = "native-call", name = "mcp__constellate__read_decision", input = new { key = "qualification.rule" } } } } });
            yield return Json(new { type = "user", session_id = "native-session", message = new { content = new[] { new { type = "tool_result", tool_use_id = "native-call", content = new[] { new { type = "text", text = Json(Packet) } } } } } });
            yield return Json(new { type = "result", subtype = "success", is_error = false });
        }
        else
        {
            yield return Json(new { type = "thread.started", thread_id = "native-session" });
            yield return Json(new { type = "item.started", item = new { type = "mcp_tool_call", id = "native-call", server = "constellate", tool = "read_decision", arguments = new { key = "qualification.rule" } } });
            yield return Json(new { type = "item.completed", item = new { type = "mcp_tool_call", id = "native-call", server = "constellate", tool = "read_decision", arguments = new { key = "qualification.rule" }, status = "completed", result = new { content = new[] { new { type = "text", text = Json(Packet) } } }, error = (string?)null } });
            yield return Json(new { type = "turn.completed" });
        }
    }
    private static string Json(object value) => JsonSerializer.Serialize(value);
}
