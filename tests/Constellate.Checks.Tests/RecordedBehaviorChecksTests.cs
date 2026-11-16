using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Checks.Tests;

public sealed class RecordedBehaviorChecksTests
{
    private static readonly DateTimeOffset At = DateTimeOffset.Parse("2026-11-16T12:00:00Z");
    private static readonly SessionRef Session = new("workspace", "fresh-chat");
    private static RecordedEvent Event(long seq, SceneKind kind, object payload, string session = "fresh-chat",
        Observed how = Observed.Observed, ProjectionDisposition projection = ProjectionDisposition.Applied, string workspace = "workspace")
    {
        var item = new SceneEvent(seq, "source-" + seq, At.AddSeconds(seq), workspace, session, HarnessId.Copilot,
            kind, how, JsonSerializer.SerializeToElement(payload));
        return new(item, new("receipt-" + seq, workspace, item.SourceId, seq), new(projection, ExportStatus.NotApplicable, false));
    }
    private static RecordedEvent Read(long seq = 1, string revision = "r2") => Event(seq, SceneKind.ToolReturned, new
        { tool = "read_decision", key = "import.checkpoint", Packet = new { id = "packet" }, Revision = new { id = revision }, basis = "tool returned" });
    private static RecordedEvent Write(long seq = 2) => Event(seq, SceneKind.FileWritten,
        new { Artifact = new { id = "importer@2", path = "src/ImportBatch.cs", digest = "sha256:observed" } });
    private static BehaviorResult Check(params RecordedEvent[] records) => RecordedBehaviorChecks.RuleIssuedBeforeWrite(
        records, Session, "import.checkpoint", "r2", "importer@2");

    [Fact]
    public void RequiredRevisionIssuanceBeforeExactArtifactWritePassesWithEvidenceAndLimitedClaim()
    {
        var result = Check(Read(), Write());
        Assert.Equal(BehaviorOutcome.Passed, result.Outcome);
        Assert.Equal(new[] { "source-1", "source-2" }, result.SourceIds);
        Assert.Contains("model use/transport acknowledgement not established", result.Notice);
    }

    [Fact]
    public void CanonicalSequenceOrdersLateSourceTimestampsRatherThanWallClocks()
    {
        var read = Read();
        read = read with { Event = read.Event with { At = At.AddHours(1) }, Metadata = read.Metadata with { Late = true } };
        Assert.Equal(BehaviorOutcome.Passed, Check(read, Write()).Outcome);
        Assert.Equal(BehaviorOutcome.Failed, Check(Write(1), Read(2)).Outcome);
    }

    [Theory]
    [InlineData("wrong-revision")]
    [InlineData("other-session")]
    [InlineData("other-workspace")]
    [InlineData("raw-only")]
    [InlineData("inferred")]
    [InlineData("reported")]
    public void UnrelatedOrUnobservedReadsCannotProveTheRequirement(string scenario)
    {
        var read = Read(revision: scenario == "wrong-revision" ? "r1" : "r2");
        read = scenario switch
        {
            "other-session" => read with { Event = read.Event with { Session = "other" } },
            "other-workspace" => read with { Event = read.Event with { Workspace = "elsewhere" }, Receipt = read.Receipt with { Workspace = "elsewhere" } },
            "raw-only" => read with { Metadata = read.Metadata with { Projection = ProjectionDisposition.RawOnly } },
            "inferred" => read with { Event = read.Event with { How = Observed.Inferred } },
            "reported" => read with { Event = read.Event with { How = Observed.Reported } },
            _ => read
        };
        Assert.Equal(BehaviorOutcome.NotReported, Check(read, Write()).Outcome);
    }

    [Fact]
    public void MissingWritesReceiptMismatchesDuplicatesAndReorderedInputAreNotProof()
    {
        Assert.Equal(BehaviorOutcome.NotReported, Check(Read()).Outcome);
        Assert.Equal(BehaviorOutcome.NotReported, Check(Read() with { Receipt = Read().Receipt with { Seq = 7 } }, Write()).Outcome);
        Assert.Equal(BehaviorOutcome.NotReported, Check(Read(), Read(), Write()).Outcome);
        Assert.Equal(BehaviorOutcome.NotReported, Check(Write(), Read()).Outcome);
    }

    [Fact]
    public void OtherServedToolNamesDoNotSatisfyAgentEvalReadDecisionAssertion()
    {
        var other = Event(1, SceneKind.ToolReturned, new { tool = "other_tool", key = "import.checkpoint",
            Packet = new { id = "packet" }, Revision = new { id = "r2" }, basis = "tool returned" });
        Assert.Equal(BehaviorOutcome.NotReported, Check(other, Write()).Outcome);
    }

    [Fact]
    public void MalformedAppliedPayloadIsUnusableEvidenceRatherThanAnEvaluatorCrash()
    {
        var read = Read();
        read = read with { Event = read.Event with { Payload = JsonSerializer.SerializeToElement(new
            { tool = "read_decision", key = "import.checkpoint", Revision = new { id = "r2" }, basis = "tool returned" }) } };
        Assert.Equal(BehaviorOutcome.NotReported, Check(read, Write()).Outcome);
    }

    [Fact]
    public async Task ControlCheckMeasuresExactBytesAndDoesNotClaimIntermediateHistory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "constellate-control-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "SummaryExport.cs");
        try
        {
            await File.WriteAllTextAsync(path, "Original exporter.\r\n");
            var baseline = await SourceArtifact.ObserveAsync(path, "control-baseline");
            var same = await RecordedBehaviorChecks.ControlBytesUnchangedAsync(baseline);
            Assert.Equal(BehaviorOutcome.Passed, same.Outcome);
            Assert.Contains("absence of intermediate edits is not established", same.Notice);
            await File.WriteAllTextAsync(path, "Changed exporter.\r\n");
            Assert.Equal(BehaviorOutcome.Failed, (await RecordedBehaviorChecks.ControlBytesUnchangedAsync(baseline)).Outcome);
            File.Delete(path);
            Assert.Equal(BehaviorOutcome.NotReported, (await RecordedBehaviorChecks.ControlBytesUnchangedAsync(baseline)).Outcome);
            Assert.Equal(BehaviorOutcome.NotReported, (await RecordedBehaviorChecks.ControlBytesUnchangedAsync(baseline with { Digest = "sha256:44b2" })).Outcome);
        }
        finally
        {
            var temporary = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var target = Path.GetFullPath(directory);
            if (!target.StartsWith(temporary + "constellate-control-", StringComparison.OrdinalIgnoreCase)) throw new IOException("Unexpected test cleanup path.");
            Directory.Delete(target, recursive: true);
        }
    }
}
