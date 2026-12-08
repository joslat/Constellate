using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class SessionCommandContractTests
{
    private static readonly Guid Command = Guid.Parse("1ddccd71-a48b-45b2-afbd-8e9dd68d0a34");

    [Fact]
    public void FollowUpRetainsExactWordsAndRequiresItsHostAuthority()
    {
        const string text = "  Continue the résumé 🔎\r\nKeep the tests.  ";
        var request = FollowUp(text);
        var roundTrip = SceneEventJson.Deserialize(SceneEventJson.Serialize(request));
        Assert.Equal(text, roundTrip.Payload.GetProperty("Command").GetProperty("text").GetString());
        Assert.True(Authority(roundTrip).CanProject(roundTrip));
        Assert.False((Authority(roundTrip) with { SourceOwner = TaskCreationEvent.Owner }).CanProject(roundTrip));
        Assert.False((Authority(roundTrip) with { Capabilities = EventCapabilities.TaskLifecycle }).CanProject(roundTrip));
        Assert.False((Authority(roundTrip) with { Capabilities = EventCapabilities.HostIdentity }).CanProject(roundTrip));
        Assert.False((Authority(roundTrip) with { NormalizedHow = Observed.Inferred }).CanProject(roundTrip));
    }

    [Fact]
    public void OnlyAFollowUpCanReferenceTheExactRevision()
    {
        var delivery = Request(new { id = Command, action = SessionCommandEvent.FollowUp, text = "  Exact rule.  ", revision = "revision:two" });
        Assert.True(SceneEventValidation.ValidatePayload(delivery));
        Assert.False((Authority(delivery) with { SourceOwner = "external-agent" }).CanProject(delivery));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Request(
            new { id = Command, action = SessionCommandEvent.FollowUp, text = "Exact rule.", revision = "" })));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Request(
            new { id = Command, action = SessionCommandEvent.Interrupt, target = (string?)null, revision = "revision:two" })));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("aabc2a8b-6657-41ce-b999-d9750bc69bf4")]
    public void InterruptCanTargetTheInitialTurnOrAnIdentifiedFollowUp(string? target)
    {
        Assert.True(SceneEventValidation.ValidatePayload(Interrupt(target)));
    }

    [Theory]
    [InlineData("1ddccd71-a48b-45b2-afbd-8e9dd68d0a34")]
    [InlineData("AABC2A8B-6657-41CE-B999-D9750BC69BF4")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("some-turn")]
    public void InterruptRequiresAnIndependentCanonicalTarget(string target)
    {
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Interrupt(target)));
    }

    [Fact]
    public void RejectsInvalidCommandsAndReservedIdentitySpoofing()
    {
        var request = FollowUp("Continue");
        var owner = Authority(request);
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(FollowUp("   ")));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(FollowUp(new string('x', 8_001))));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(request with { Session = "session" }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(request with { At = default }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(request with { SourceId = "host:session-command:other" }));
        Assert.Throws<MindStoreException>(() => (owner with { Capabilities = EventCapabilities.None }).ValidateScope(request));
        var extra = Request(new { id = Command, action = "follow-up", text = "Continue", actor = "overseer" });
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(extra));
    }

    [Theory]
    [InlineData(SessionCommandEvent.InputEcho)]
    [InlineData(SessionCommandEvent.ControlAccepted)]
    [InlineData(SessionCommandEvent.ControlRejected)]
    [InlineData(SessionCommandEvent.TurnSucceeded)]
    [InlineData(SessionCommandEvent.TurnFailed)]
    public void NativeFactsRequireTheirExactObservedSessionAndOwner(string fact)
    {
        var observation = Observation(fact);
        var authority = Authority(observation);
        Assert.True(SceneEventValidation.ValidatePayload(observation));
        Assert.True(authority.CanProject(observation));
        Assert.False((authority with { Session = "other-session" }).CanProject(observation));
        Assert.False((authority with { Workspace = "other-workspace" }).CanProject(observation));
        Assert.False((authority with { SourceOwner = "recorder", Capabilities = EventCapabilities.All }).CanProject(observation));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observation with { Harness = HarnessId.Codex }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observation with { How = Observed.Reported }));
    }

    [Fact]
    public void ConflictingEvidenceSharesOneStageIdentityAndRequiresARealFrameReference()
    {
        Assert.Equal(Observation(SessionCommandEvent.ControlAccepted).SourceId, Observation(SessionCommandEvent.ControlRejected).SourceId);
        Assert.Equal(Observation(SessionCommandEvent.TurnSucceeded).SourceId, Observation(SessionCommandEvent.TurnFailed).SourceId);
        var observation = Observation(SessionCommandEvent.InputEcho);
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observation with { SourceId = Observation(SessionCommandEvent.TurnSucceeded).SourceId }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Observation(SessionCommandEvent.InputEcho, ordinal: 0)));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Observation(SessionCommandEvent.InputEcho, digest: "sha256:abcdef")));
    }

    [Fact]
    public void ALocalDispatchSkipHasItsOwnSourceAndCannotCarryNativeEvidence()
    {
        var skip = Observation(SessionCommandEvent.DispatchSkipped);
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(skip));
        skip = skip with
        {
            Payload = JsonSerializer.SerializeToElement(new { Command = new { id = Command, fact = SessionCommandEvent.DispatchSkipped } })
        };
        Assert.True(Authority(skip).CanProject(skip));
        Assert.NotEqual(Observation(SessionCommandEvent.ControlAccepted).SourceId, skip.SourceId);
    }

    /// <summary>
    /// The owner saw the command's process end with no result recorded (8 December): a stage of its own, no native frame, and at
    /// most one closed word for why. Only the session-command owner may record it.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData(SessionCommandEvent.EndedAtTimeLimit)]
    [InlineData(SessionCommandEvent.EndedStopped)]
    [InlineData(SessionCommandEvent.EndedExited)]
    public void AProcessEndIsTheOwnersObservationWithItsOwnStageAndNoNativeFrame(string? reason)
    {
        var ended = ProcessEnded(reason);
        Assert.True(SceneEventValidation.ValidatePayload(ended));
        Assert.True(Authority(ended).CanProject(ended));
        Assert.False((Authority(ended) with { SourceOwner = "recorder", Capabilities = EventCapabilities.All }).CanProject(ended));
        Assert.Equal("host:session-command-observed:" + Command.ToString("D") + ":end", ended.SourceId);
        Assert.DoesNotContain(ended.SourceId, new[] { SessionCommandEvent.DispatchSkipped, SessionCommandEvent.TurnSucceeded,
            SessionCommandEvent.InputEcho, SessionCommandEvent.ControlAccepted }.Select(fact => SessionCommandEvent.ObservationSource(Command, fact)));
        var roundTrip = SceneEventJson.Deserialize(SceneEventJson.Serialize(ended));
        Assert.Equal(reason, roundTrip.Payload.TryGetProperty("Ended", out var why) ? why.GetProperty("reason").GetString() : null);
    }

    [Fact]
    public void AProcessEndCarriesNoNativeFrameNoOtherWordAndNoMadeUpReason()
    {
        // A native frame is not evidence of an end: the end is the owner's own observation.
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Observation(SessionCommandEvent.ProcessEnded)));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(ProcessEnded("the model gave up")));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(ProcessEnded(null) with
        {
            Payload = JsonSerializer.SerializeToElement(new
            {
                Command = new { id = Command, fact = SessionCommandEvent.ProcessEnded }, Ended = new { reason = SessionCommandEvent.EndedExited, code = 1 }
            })
        }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(ProcessEnded(null) with
        {
            Payload = JsonSerializer.SerializeToElement(new { Command = new { id = Command, fact = SessionCommandEvent.ProcessEnded }, Outcome = "failed" })
        }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(ProcessEnded(null) with
        {
            SourceId = SessionCommandEvent.ObservationSource(Command, SessionCommandEvent.TurnFailed)
        }));
    }

    private static SceneEvent ProcessEnded(string? reason) =>
        new(0, SessionCommandEvent.ObservationSource(Command, SessionCommandEvent.ProcessEnded), DateTimeOffset.UtcNow, "workspace", "session",
            HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, Observed.Observed, reason is null
                ? JsonSerializer.SerializeToElement(new { Command = new { id = Command, fact = SessionCommandEvent.ProcessEnded } })
                : JsonSerializer.SerializeToElement(new { Command = new { id = Command, fact = SessionCommandEvent.ProcessEnded }, Ended = new { reason } }));

    [Fact]
    public void AnOverseerPlanFollowUpCarriesOnlyItsDraftedWordsAndAPermissionWithinItsCap()
    {
        OverseerReceivedItem[] received = [new("testing.style", "revision:practice", "practice", "Tests first."),
            new("style.short", "revision:preference", "preference", "Short methods.")];
        var drafted = new OverseerPlanFollowUp("claude:plan", [3, 4], "Write the exporter", received, Guid.NewGuid(), true, 2);
        Assert.Equal("You stopped with steps 3 and 4 open. Are you done with the plan? Is the code simple, without repetition, one job per " +
            "part (KISS, DRY, SRP)? Where are the unit and integration tests? Next: step 3: Write the exporter.\nPractices you received:\n" +
            "- Practice: Tests first.\n- Preference: Short methods.", drafted.Prompt);
        Assert.StartsWith("You stopped with step 2 open.", OverseerPlanFollowUp.Compose([2], "Done?", []));
        Assert.EndsWith("Next: step 2: Done?\nPractices you received: none current.", OverseerPlanFollowUp.Compose([2], "Done?", []));
        Assert.StartsWith("You stopped with steps 1, 2 and 5 open.", OverseerPlanFollowUp.Compose([1, 2, 5], "One", []));

        SceneEvent Sent(OverseerPlanFollowUp plan, string? text = null, string? revision = null) => Request(revision is null
            ? new { id = Command, action = SessionCommandEvent.FollowUp, text = text ?? plan.Prompt, OverseerPlan = plan.ToPayload() }
            : new { id = Command, action = SessionCommandEvent.FollowUp, text = text ?? plan.Prompt, OverseerPlan = plan.ToPayload(), revision } as object);
        var request = Sent(drafted);
        Assert.True(SceneEventValidation.ValidatePayload(request));
        Assert.True(Authority(request).CanProject(request));
        var read = OverseerPlanFollowUp.FromPayload(request.Payload.GetProperty("Command").GetProperty("OverseerPlan"));
        Assert.Equal((drafted.Plan, drafted.Step, drafted.Permission, drafted.Standing, drafted.Ordinal), (read.Plan, read.Step, read.Permission, read.Standing, read.Ordinal));
        Assert.Equal(drafted.Open, read.Open);
        Assert.Equal(drafted.Received, read.Received);

        // Only the drafted words; nothing beside them; a cap of five; one message for a permission given once.
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Sent(drafted, drafted.Prompt + " Also delete the tests.")));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Sent(drafted, revision: "revision:two")));
        Assert.True(SceneEventValidation.ValidatePayload(Sent(drafted with { Ordinal = OverseerPlanFollowUp.StandingCap })));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Sent(drafted with { Ordinal = OverseerPlanFollowUp.StandingCap + 1 })));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Sent(drafted with { Standing = false })));
        Assert.True(SceneEventValidation.ValidatePayload(Sent(drafted with { Standing = false, Ordinal = 1 })));
        // Open steps ascend; quoted items are practices or preferences.
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Sent(drafted with { Open = [4, 3] })));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Sent(drafted with
            { Received = [new("rule", "revision:rule", "rule", "A rule.")] })));
    }

    private static SceneEvent FollowUp(string text) => Request(new { id = Command, action = "follow-up", text });
    private static SceneEvent Interrupt(string? target) => Request(new { id = Command, action = "interrupt", target });

    private static SceneEvent Request(object command) =>
        new(0, SessionCommandEvent.RequestSource(Command), DateTimeOffset.UtcNow, "workspace", null,
            HarnessId.None, SceneKind.SessionCommandRequested, Observed.Observed,
            JsonSerializer.SerializeToElement(new { Task = new { id = "task" }, Session = new { id = "session" }, Command = command }));

    private static SceneEvent Observation(string fact, long ordinal = 1, string? digest = null) =>
        new(0, SessionCommandEvent.ObservationSource(Command, fact), DateTimeOffset.UtcNow, "workspace", "session",
            HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, Observed.Observed,
            JsonSerializer.SerializeToElement(new
            {
                Command = new { id = Command, fact },
                Native = new { session = "native-session", ordinal, digest = digest ?? "sha256:" + new string('a', 64) }
            }));

    private static EventContext Authority(SceneEvent observation) =>
        new(observation.Workspace, observation.Session, observation.Harness, SessionCommandEvent.Owner, Observed.Observed,
            EventCapabilities.TaskLifecycle | EventCapabilities.HostIdentity);
}
