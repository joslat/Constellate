using GitHub.Copilot;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed class CopilotEmptyObservationDiagnosticsTests
{
    private const string Session = "native-private-session-do-not-echo";
    private static readonly string Workspace = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(Path.GetTempPath(), "constellate-private-diagnostic-workspace")));
    private static EmptyCopilotFacts Valid => new(Session, Workspace, Workspace, false, Session, Workspace, Workspace,
        "copilot-agent", null, false, 1, 1);

    [Theory]
    [InlineData("metadata-id", false)] [InlineData("metadata-id", true)]
    [InlineData("metadata-workspace", false)] [InlineData("metadata-workspace", true)]
    [InlineData("metadata-git-root", false)] [InlineData("metadata-git-root", true)]
    [InlineData("local", false)] [InlineData("local", true)]
    [InlineData("start-id", false)] [InlineData("start-id", true)]
    [InlineData("start-workspace", false)] [InlineData("start-workspace", true)]
    [InlineData("start-git-root", false)] [InlineData("start-git-root", true)]
    [InlineData("producer", false)] [InlineData("producer", true)]
    public void EveryRequiredMissingOrMismatchedPredicateHasAFixedCheckAndKeepsStrictRejection(string field, bool reported)
    {
        var value = reported ? "private-observed-mismatch" : null;
        var facts = field switch
        {
            "metadata-id" => Valid with { MetadataSessionId = value },
            "metadata-workspace" => Valid with { MetadataWorkspace = value },
            "metadata-git-root" => Valid with { MetadataGitRoot = value },
            "local" => Valid with { Remote = reported ? true : null },
            "start-id" => Valid with { StartSessionId = value },
            "start-workspace" => Valid with { StartWorkspace = value },
            "start-git-root" => Valid with { StartGitRoot = value },
            _ => Valid with { Producer = value }
        };
        var result = CopilotEmptyObservationDiagnostics.Evaluate(facts, Session, Workspace);
        var check = field switch
        {
            "metadata-id" => result.MetadataSessionId, "metadata-workspace" => result.MetadataWorkspace,
            "metadata-git-root" => result.MetadataGitRoot, "local" => result.SdkMappedLocal,
            "start-id" => result.StartSessionId, "start-workspace" => result.StartWorkspace,
            "start-git-root" => result.StartGitRoot, _ => result.Producer
        };
        Assert.Equal(reported ? CopilotObservationCheck.Mismatch : CopilotObservationCheck.NotReported, check);
        Assert.False(result.StrictBindingAccepted);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)] [InlineData(null)]
    public void PriorUseRemainsAnOptionalNegativeCheckAndModelProviderIsOnlyPresence(bool? used)
    {
        var result = CopilotEmptyObservationDiagnostics.Evaluate(Valid with
        { AlreadyInUse = used, ModelProvider = "private-model-provider-value" }, Session, Workspace);
        Assert.Equal(used, result.AlreadyInUse);
        Assert.Equal(used != true, result.StrictBindingAccepted);
        Assert.True(result.ModelProviderReported);
    }

    [Theory]
    [InlineData(0, 0)] [InlineData(1, 0)] [InlineData(2, 1)] [InlineData(2, 2)]
    public void MissingDuplicateAndExtraEventsRemainStrictlyRejectedWithExactCounts(int total, int starts)
    {
        var result = CopilotEmptyObservationDiagnostics.Evaluate(Valid with { TotalEvents = total, StartEvents = starts }, Session, Workspace);
        Assert.Equal(total, result.TotalEvents);
        Assert.Equal(starts, result.StartEvents);
        Assert.Equal(total - starts, result.OtherEvents);
        Assert.False(result.ExactStartOnly);
        Assert.False(result.StrictBindingAccepted);
    }

    [Fact]
    public void UniqueStartFactsSurviveAnExtraStartupEventButDoNotBecomeAnAcceptedBinding()
    {
        var start = SessionEvent.FromJson("""{"type":"session.start","id":"00000000-0000-0000-0000-000000000001","timestamp":"2026-11-16T10:00:00Z","data":{"sessionId":"native-private-session-do-not-echo","producer":"copilot-agent","copilotVersion":"1.0.109","startTime":"2026-11-16T10:00:00Z","version":1,"context":{"cwd":"private-start-workspace","gitRoot":"private-start-git-root"}}}""")!;
        var extra = SessionEvent.FromJson("""{"type":"private.unknown-startup-kind","id":"00000000-0000-0000-0000-000000000002","timestamp":"2026-11-16T10:00:00Z","data":{"content":"private-startup-payload"}}""")!;
        var facts = SdkEmptyCopilotRuntime.FromReported(new() { SessionId = Session, Context = new() { WorkingDirectory = Workspace, GitRoot = Workspace } }, [start, extra]);
        Assert.Equal(Session, facts.StartSessionId);
        Assert.Equal("private-start-workspace", facts.StartWorkspace);
        Assert.Equal("private-start-git-root", facts.StartGitRoot);
        Assert.Equal("copilot-agent", facts.Producer);
        Assert.Null(facts.AlreadyInUse); // Omission stays unreported rather than becoming explicit false.
        var result = CopilotEmptyObservationDiagnostics.Evaluate(facts, Session, Workspace);
        Assert.Equal((2, 1, 1), (result.TotalEvents, result.StartEvents, result.OtherEvents));
        Assert.False(result.StrictBindingAccepted);
        Assert.False(result.ExactStartOnly);
    }

    [Fact]
    public void SerializedDiagnosticsContainOnlyFixedEnumsBooleansAndCountsEvenForMaliciousObservations()
    {
        var secret = "private-secret-prompt-token-native-id-path";
        var facts = Valid with { MetadataSessionId = secret, MetadataWorkspace = secret, MetadataGitRoot = secret,
            StartSessionId = secret, StartWorkspace = secret, StartGitRoot = secret, Producer = secret, ModelProvider = secret };
        var result = CopilotEmptyObservationDiagnostics.Evaluate(facts, Session, Workspace);
        var json = JsonSerializer.Serialize(result);
        Assert.DoesNotContain("private", json, StringComparison.OrdinalIgnoreCase);
        var root = JsonNode.Parse(json)!.AsObject();
        foreach (var pair in root)
        {
            var element = JsonSerializer.SerializeToElement(pair.Value);
            if (element.ValueKind == JsonValueKind.String)
                Assert.Contains(element.GetString(), new[] { "NotReported", "Matches", "Mismatch" });
            else Assert.Contains(element.ValueKind, new[] { JsonValueKind.True, JsonValueKind.False, JsonValueKind.Null, JsonValueKind.Number });
        }
        Assert.DoesNotContain(secret, result.ToString(), StringComparison.Ordinal);
    }
}
