using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

/// <summary>
/// That a Claude Code process's file recording stopped (issue 2; docs/contract-decisions-capture-stop.md): said by its session,
/// observed, under the identity of its run, with why in fixed words, and projected only with the file capture authority. A closed
/// object: it can hold no path, file content or message.
/// </summary>
public sealed class FileCaptureStopTests
{
    private const string Session = "session:0123456789abcdef0123456789abcdef";
    private const string Run = "standard-cli-0123456789abcdef0123456789abcdef";

    private static SceneEvent Stop(object capture, string? session = Session, HarnessId harness = HarnessId.ClaudeCode,
        string? source = null, Observed how = Observed.Observed, DateTimeOffset? at = null) =>
        new(0, source ?? FileCaptureStopEvent.Identity(Run), at ?? DateTimeOffset.Parse("2026-12-10T23:34:39Z"), "checkpoint-lab", session,
            harness, SceneKind.FileCaptureStopped, how, JsonSerializer.SerializeToElement(new { Capture = capture }));

    private static readonly object Full = new { stage = "validate", timedOut = false, exception = "InvalidDataException", phase = "pre", tool = "Write", ordinal = 17 };

    [Fact]
    public void AStopRoundTripsAndProjectsOnlyWithTheFileCaptureAuthority()
    {
        var observed = Stop(Full);
        Assert.True(SceneEventValidation.ValidatePayload(observed));
        var roundTrip = SceneEventJson.Deserialize(SceneEventJson.Serialize(observed));
        Assert.Equal(SceneKind.FileCaptureStopped, roundTrip.Kind);
        Assert.Equal("validate", roundTrip.Payload.GetProperty("Capture").GetProperty("stage").GetString());

        var recorder = new EventContext(observed.Workspace, Session, HarnessId.ClaudeCode, "workspace-task:owned", Observed.Observed,
            EventCapabilities.Lifecycle | EventCapabilities.Files);
        Assert.True(recorder.CanProject(roundTrip));
        Assert.False((recorder with { Capabilities = EventCapabilities.Lifecycle | EventCapabilities.Words }).CanProject(roundTrip));
        // The least a stop says: where, and whether the hook ran out of time. A stop recorded before 11 December says "hook".
        Assert.True(SceneEventValidation.ValidatePayload(Stop(new { stage = "hook", timedOut = false })));
        Assert.True(SceneEventValidation.ValidatePayload(Stop(new { stage = "limit-versions", timedOut = false, phase = "pre", tool = "Edit" })));
    }

    [Fact]
    public void AStopIsAClaudeCodeSessionsObservationUnderItsRunsIdentity()
    {
        Assert.StartsWith(FileCaptureStopEvent.SourcePrefix, FileCaptureStopEvent.Identity(Run));
        Assert.Equal(FileCaptureStopEvent.Identity(Run), FileCaptureStopEvent.Identity(Run));
        Assert.NotEqual(FileCaptureStopEvent.Identity(Run), FileCaptureStopEvent.Identity(Run + "x"));
        Assert.True(FileCaptureStopEvent.IsIdentity(FileCaptureStopEvent.Identity(Run)));
        Assert.False(FileCaptureStopEvent.IsIdentity(FileCaptureStopEvent.SourcePrefix + Run));
        Assert.False(FileCaptureStopEvent.IsIdentity(FileCaptureStopEvent.Identity(Run).ToUpperInvariant()));
        Assert.Throws<ArgumentException>(() => FileCaptureStopEvent.Identity(" "));

        foreach (var invalid in new[]
        {
            Stop(Full, session: null),
            Stop(Full, harness: HarnessId.Copilot),
            Stop(Full, harness: HarnessId.None, session: null),
            Stop(Full, source: "claude-words:" + new string('a', 64)),
            Stop(Full, source: FileCaptureStopEvent.SourcePrefix + Run),
            Stop(Full, how: Observed.Inferred),
            Stop(Full, at: default(DateTimeOffset)),
        })
            Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(invalid));
    }

    [Fact]
    public void WhyIsInFixedWordsAndNoPathFileContentOrMessageCanBeKept()
    {
        foreach (var capture in new object[]
        {
            new { stage = "the hook said C:\\Users\\someone\\secret.txt", timedOut = false },
            new { stage = "validate" },
            new { stage = "validate", timedOut = "no" },
            new { stage = "validate", timedOut = false, exception = "Could not find file 'C:\\Users\\someone\\secret.txt'." },
            new { stage = "validate", timedOut = false, exception = "/home/someone/secret" },
            new { stage = "validate", timedOut = false, exception = new string('A', FileCaptureStopEvent.MaxExceptionLength + 1) },
            new { stage = "validate", timedOut = false, phase = "during" },
            new { stage = "validate", timedOut = false, tool = "Bash" },
            new { stage = "validate", timedOut = false, ordinal = 0 },
            new { stage = "validate", timedOut = false, ordinal = "17" },
            new { stage = "validate", timedOut = false, path = "src/page.integration.test.js" },
            new { stage = "validate", timedOut = false, message = "Access to the path is denied." },
        })
            Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Stop(capture)));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Stop(Full) with
        {
            Payload = JsonSerializer.SerializeToElement(new { Capture = Full, Artifact = new { path = "PLAN.md" } })
        }));
        Assert.True(FileCaptureStopEvent.IsExceptionName("System.IO.InvalidDataException"));
        Assert.True(FileCaptureStopEvent.IsExceptionName("TimeoutException"));
        Assert.False(FileCaptureStopEvent.IsExceptionName("1Exception"));
        Assert.False(FileCaptureStopEvent.IsExceptionName("Invalid data"));
    }
}
