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
