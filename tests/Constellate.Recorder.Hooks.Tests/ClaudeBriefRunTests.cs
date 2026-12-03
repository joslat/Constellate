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

}
