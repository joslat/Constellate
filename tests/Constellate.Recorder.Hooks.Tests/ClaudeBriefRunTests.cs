using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeBriefRunTests
{
    [Theory]
    [InlineData("[\"mcp__constellate__read_decision\"]", "connected", true)]
    [InlineData("[\"mcp__constellate__read_decision\",\"EndConversation\"]", "connected", true)]
    [InlineData("[\"mcp__constellate__read_decision\",\"Write\"]", "connected", false)]
    [InlineData("[\"mcp__constellate__read_decision\",\"mcp__constellate__read_decision\"]", "connected", false)]
    [InlineData("[\"EndConversation\"]", "connected", false)]
    [InlineData("[\"mcp__constellate__read_decision\"]", "failed", false)]
    public void RuleReviewNeedsTheKnownNativeToolAndConnectedServer(string tools, string status, bool permitted)
    {
        using var nativeTools = JsonDocument.Parse(tools);
        var servers = JsonSerializer.SerializeToElement(new[] { new { name = "constellate", status } });
        Assert.Equal(permitted, ClaudeBriefRun.IsRuleReadOnlyCatalog(nativeTools.RootElement, servers));
    }

    [Fact]
    public async Task TheFileDigestMeasurementIncludesNonUtf8BytesWithoutAcceptingParentPaths()
    {
        var root = Directory.CreateTempSubdirectory("constellate-digest-");
        try
        {
            byte[] actual = [0xff, 0x00, 0xfe, 0x82];
            await File.WriteAllBytesAsync(Path.Combine(root.FullName, "changed.txt"), actual);
            var digest = await ClaudeBriefRun.MeasureFileDigestAsync(root.FullName, "changed.txt", default);
            Assert.Equal("sha256:" + Convert.ToHexStringLower(SHA256.HashData(actual)), digest);
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeBriefRun.MeasureFileDigestAsync(root.FullName, "../elsewhere", default));
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task ExactBriefReachesTheOriginalChildWithoutPublishingEndWhenItsBridgeIsUnconfirmed()
    {
        var root = Directory.CreateTempSubdirectory("constellate-brief-");
        try
        {
            const string brief = "  Keep the résumé 🌟\r\nUse this exact line.  ";
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var token = deadline.Token;
            var workspace = root.CreateSubdirectory("checkout").FullName;
            var frames = Path.Combine(root.FullName, "controlled-frames.jsonl");
            await File.WriteAllLinesAsync(frames,
            [
                """{"type":"system","subtype":"init","session_id":"controlled-brief","model":"controlled-model"}""",
                """{"type":"result","subtype":"success","session_id":"controlled-brief","is_error":false,"total_cost_usd":0}"""
            ], token);
            var dotnet = StandardCliRunTests.Dotnet();
            var options = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:fixture", StandardCliProtocolTests.Binding())
            {
                ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-handoff", frames,
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(brief))]
            };
            var events = new List<SceneEvent>();
            var result = await ClaudeBriefRun.ExecuteAsync(new(options, workspace, brief, ClaudeBriefModel.Haiku), (observed, _) =>
            {
                var projected = SceneEventValidation.ValidatePayload(observed);
                events.Add(observed);
                var sequence = events.Count;
                return Task.FromResult(new RecordedEvent(observed with { Seq = sequence },
                    new("receipt-" + sequence, observed.Workspace, observed.SourceId, sequence),
                    new(projected ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
            }, token);
            Assert.Equal(StandardCliOutcome.Completed, result.ProcessOutcome);
            Assert.Equal(0, result.ExitCode);
            Assert.True(result.StartRecorded);
            Assert.True(result.ResultSucceeded);
            Assert.False(result.CleanupConfirmed);
            Assert.False(result.EndRecorded);
            Assert.Equal("controlled-model", result.ReportedModel);
            Assert.Equal(new[] { SceneKind.SessionStarted, SceneKind.HarnessObserved, SceneKind.HarnessObserved }, events.Select(item => item.Kind));
            Assert.DoesNotContain(brief, JsonSerializer.Serialize(events));
            Assert.Empty(root.EnumerateFiles("stdout.jsonl", SearchOption.AllDirectories));
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task EachTopLevelToolCallAndItsReturnAreRecordedWithTheToolsNameTheFrameDigestAndTheTimeOnly()
    {
        var root = Directory.CreateTempSubdirectory("constellate-brief-tools-");
        try
        {
            const string brief = "Read the importer.";
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var token = deadline.Token;
            var workspace = root.CreateSubdirectory("checkout").FullName;
            var frames = Path.Combine(root.FullName, "controlled-frames.jsonl");
            await File.WriteAllLinesAsync(frames,
            [
                """{"type":"system","subtype":"init","session_id":"controlled-brief","model":"controlled-model"}""",
                // One frame, two calls: each is its own observation of the same frame.
                """{"type":"assistant","session_id":"controlled-brief","parent_tool_use_id":null,"message":{"id":"msg_1","role":"assistant","content":[{"type":"text","text":"words-marker"},{"type":"tool_use","id":"toolu_read","name":"Read","input":{"file_path":"input-marker.cs"}},{"type":"tool_use","id":"toolu_bash","name":"Bash","input":{"command":"input-marker"}}]}}""",
                """{"type":"user","session_id":"controlled-brief","parent_tool_use_id":null,"message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_read","content":[{"type":"text","text":"output-marker"}]}]}}""",
                // A sub-agent's call is not a top-level call of this session.
                """{"type":"assistant","session_id":"controlled-brief","parent_tool_use_id":"toolu_task","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_child","name":"Grep","input":{"pattern":"input-marker"}}]}}""",
                // A return for a call that was never reported is not a return of anything recorded.
                """{"type":"user","session_id":"controlled-brief","parent_tool_use_id":null,"message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_unknown","content":"output-marker"}]}}""",
                """{"type":"result","subtype":"success","session_id":"controlled-brief","is_error":false,"total_cost_usd":0}"""
            ], token);
            var dotnet = StandardCliRunTests.Dotnet();
            var options = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:fixture", StandardCliProtocolTests.Binding())
            {
                ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-handoff", frames,
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(brief))]
            };
            var events = new List<SceneEvent>();
            var projected = new List<bool>();
            var result = await ClaudeBriefRun.ExecuteAsync(new(options, workspace, brief, ClaudeBriefModel.Haiku), (observed, _) =>
            {
                var applied = SceneEventValidation.ValidatePayload(observed);
                projected.Add(applied);
                events.Add(observed);
                var sequence = events.Count;
                return Task.FromResult(new RecordedEvent(observed with { Seq = sequence },
                    new("receipt-" + sequence, observed.Workspace, observed.SourceId, sequence),
                    new(applied ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
            }, token);
            Assert.True(result.ResultSucceeded);
            Assert.Equal(new[] { SceneKind.SessionStarted, SceneKind.HarnessObserved, SceneKind.ToolCalled, SceneKind.ToolCalled,
                SceneKind.ToolReturned, SceneKind.HarnessObserved }, events.Select(item => item.Kind));

            var tools = events.Where(item => item.Kind is SceneKind.ToolCalled or SceneKind.ToolReturned).ToArray();
            string[] fields = ["blockIndex", "frameBytes", "frameDigest", "ordinal", "protocol", "receivedAt", "run", "toolCallId", "toolName", "type"];
            foreach (var tool in tools)
            {
                // Raw native observations only: they never project, never deliver, and hold nothing but the call's identity.
                Assert.False(projected[events.IndexOf(tool)]);
                Assert.Equal(new[] { "Cli" }, tool.Payload.EnumerateObject().Select(property => property.Name));
                var cli = tool.Payload.GetProperty("Cli");
                Assert.Equal(fields, cli.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
                Assert.Equal(tool.At, cli.GetProperty("receivedAt").GetDateTimeOffset());
                Assert.True(SceneEventValidation.IsFullSha256Digest(cli.GetProperty("frameDigest").GetString()));
                Assert.Equal(SceneEventValidation.CliFrameSourceId(cli.GetProperty("run").GetString()!, cli.GetProperty("ordinal").GetInt64(),
                    tool.Kind, cli.GetProperty("blockIndex").GetInt32()), tool.SourceId);
                Assert.Equal(HarnessId.ClaudeCode, tool.Harness);
                Assert.Equal(Observed.Observed, tool.How);
            }
            Assert.Equal(new[] { "Read toolu_read 1 assistant", "Bash toolu_bash 2 assistant", "Read toolu_read 0 user" },
                tools.Select(tool => tool.Payload.GetProperty("Cli")).Select(cli => cli.GetProperty("toolName").GetString() + " " +
                    cli.GetProperty("toolCallId").GetString() + " " + cli.GetProperty("blockIndex").GetInt32() + " " + cli.GetProperty("type").GetString()));
            // Both calls came in one frame; the return came in another.
            Assert.Equal(tools[0].Payload.GetProperty("Cli").GetProperty("frameDigest").GetString(), tools[1].Payload.GetProperty("Cli").GetProperty("frameDigest").GetString());
            Assert.NotEqual(tools[0].Payload.GetProperty("Cli").GetProperty("frameDigest").GetString(), tools[2].Payload.GetProperty("Cli").GetProperty("frameDigest").GetString());
            var recorded = JsonSerializer.Serialize(events);
            foreach (var absent in new[] { "input-marker", "output-marker", "words-marker", "toolu_child", "Grep", "toolu_unknown", brief })
                Assert.DoesNotContain(absent, recorded);
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public void TheFileObservationOfACallIsFoundFromItsRunNativeSessionAndCallIdentity()
    {
        // The owned route and the fixed workflow name a call's file observation from the call's own identity.
        var owned = ClaudeToolCalls.OwnedFileIdentity("standard-cli-run", "native", "toolu_1");
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("standard-cli-run\0native\0toolu_1"))), owned);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("standard-cli-run\0toolu_1"))),
            ClaudeToolCalls.FixedFileIdentity("standard-cli-run", "toolu_1"));
        Assert.Equal("cli:file:" + owned, ClaudeToolCalls.FileObservationSource(owned));
    }
}
