using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class TaskCreationTests
{
    [Fact]
    public void TaskBriefRoundTripsExactlyAndProjectsOnlyWithItsOwnHostAuthority()
    {
        const string brief = "  Preserve the résumé 🔎\r\nWrite the requested file.  ";
        var observed = Creation(brief);
        var roundTrip = SceneEventJson.Deserialize(SceneEventJson.Serialize(observed));
        Assert.Equal(brief, roundTrip.Payload.GetProperty("Task").GetProperty("goal").GetString());

        var authority = new EventContext(observed.Workspace, null, HarnessId.None, TaskCreationEvent.Owner,
            Observed.Observed, EventCapabilities.TaskCreation | EventCapabilities.HostIdentity);
        Assert.True(authority.CanProject(roundTrip));
        Assert.False((authority with { SourceOwner = "recorder", Capabilities = EventCapabilities.All }).CanProject(roundTrip));
        Assert.False((authority with { Capabilities = EventCapabilities.HostIdentity }).CanProject(roundTrip));
        Assert.False((authority with { NormalizedHow = Observed.Reported }).CanProject(roundTrip));
    }

    [Fact]
    public void TaskCreationRequiresANonblankBoundedBriefAndAReservedSessionlessObservation()
    {
        var observed = Creation(new string('x', ContractLimits.MaxTaskBriefLength));
        Assert.True(SceneEventValidation.ValidatePayload(observed));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Creation(" \r\n ")));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Creation(new string('x', ContractLimits.MaxTaskBriefLength + 1))));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Harness = HarnessId.ClaudeCode }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Session = "reported-session" }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { SourceId = "recorder:untrusted" }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { How = Observed.Reported }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with
        {
            Payload = JsonSerializer.SerializeToElement(new { Task = new { id = "task-id", goal = "An explicit brief", completed = true } })
        }));
    }

    private static SceneEvent Creation(string brief) => new(0, TaskCreationEvent.SourcePrefix + "test", DateTimeOffset.UtcNow,
        "workspace", null, HarnessId.None, SceneKind.TaskCreated, Observed.Observed,
        JsonSerializer.SerializeToElement(new { Task = new { id = "task-id", goal = brief } }));
}
