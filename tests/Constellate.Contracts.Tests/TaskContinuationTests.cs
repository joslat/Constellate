using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

/// <summary>
/// A session started on a task that already exists records the person's own instruction for it, beside the task's brief
/// (docs/contract-decisions-continue-task.md): an observed, sessionless host action with the task-creation authority.
/// </summary>
public sealed class TaskContinuationTests
{
    private const string Task = "task:0123456789abcdef0123456789abcdef";
    private const string Session = "session:fedcba9876543210fedcba9876543210";

    [Fact]
    public void AnInstructionRoundTripsExactlyAndProjectsOnlyWithTheTaskHostsAuthority()
    {
        const string instruction = "  Take the steps in PLAN.md 🔎\r\nKeep the exact line.  ";
        var observed = Continuation(instruction);
        Assert.True(SceneEventValidation.ValidatePayload(observed));
        var roundTrip = SceneEventJson.Deserialize(SceneEventJson.Serialize(observed));
        Assert.Equal(SceneKind.TaskContinued, roundTrip.Kind);
        Assert.Equal(instruction, roundTrip.Payload.GetProperty("instruction").GetString());
        Assert.Equal((Task, Session), (roundTrip.Payload.GetProperty("Task").GetProperty("id").GetString(),
            roundTrip.Payload.GetProperty("Session").GetProperty("id").GetString()));

        var authority = new EventContext(observed.Workspace, null, HarnessId.None, TaskCreationEvent.Owner,
            Observed.Observed, EventCapabilities.TaskCreation | EventCapabilities.HostIdentity);
        Assert.True(authority.CanProject(roundTrip));
        Assert.False((authority with { SourceOwner = "recorder", Capabilities = EventCapabilities.All }).CanProject(roundTrip));
        Assert.False((authority with { Capabilities = EventCapabilities.TaskLifecycle | EventCapabilities.HostIdentity }).CanProject(roundTrip));
        Assert.False((authority with { Capabilities = EventCapabilities.TaskCreation }).CanProject(roundTrip));
        Assert.False((authority with { NormalizedHow = Observed.Reported }).CanProject(roundTrip));
    }

    [Fact]
    public void AContinuationNamesItsTaskAndSessionAndANonblankBoundedInstructionInAReservedSessionlessObservation()
    {
        var observed = Continuation(new string('x', ContractLimits.MaxTaskBriefLength));
        Assert.True(SceneEventValidation.ValidatePayload(observed));
        Assert.Equal(TaskContinuationEvent.SourcePrefix, TaskContinuationEvent.Identity("workspace", Session)[..TaskContinuationEvent.SourcePrefix.Length]);
        Assert.Equal(TaskContinuationEvent.Identity("workspace", Session), TaskContinuationEvent.Identity("workspace", Session));
        Assert.NotEqual(TaskContinuationEvent.Identity("workspace", Session), TaskContinuationEvent.Identity("workspace", Session + "0"));
        Assert.NotEqual(TaskContinuationEvent.Identity("workspace", Session), TaskContinuationEvent.Identity("other", Session));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Continuation(" \r\n ")));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Continuation(new string('x', ContractLimits.MaxTaskBriefLength + 1))));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Harness = HarnessId.ClaudeCode }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Session = Session }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { SourceId = TaskCreationEvent.SourcePrefix + "x" }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { How = Observed.Reported }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { At = default }));
        // Closed: no goal (the task's brief is not replaced), no missing session, nothing else.
        foreach (var payload in new object[]
        {
            new { Task = new { id = Task, goal = "A new brief" }, Session = new { id = Session }, instruction = "Go on." },
            new { Task = new { id = Task }, instruction = "Go on." },
            new { Task = new { id = Task }, Session = new { id = Session } },
            new { Task = new { id = Task }, Session = new { id = Session }, instruction = "Go on.", goal = "A new brief" }
        })
            Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Payload = JsonSerializer.SerializeToElement(payload) }));
    }

    private static SceneEvent Continuation(string instruction) => new(0, TaskContinuationEvent.Identity("workspace", Session), DateTimeOffset.UtcNow,
        "workspace", null, HarnessId.None, SceneKind.TaskContinued, Observed.Observed,
        JsonSerializer.SerializeToElement(new { Task = new { id = Task }, Session = new { id = Session }, instruction }));
}
