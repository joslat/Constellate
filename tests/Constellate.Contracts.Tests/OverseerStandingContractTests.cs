using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

/// <summary>
/// The Overseer's standing permission per workspace (7 December 2026): a grant with its origin and cap, a revocation and a
/// session stop are closed, sessionless acts of the host; a grant from the general settings is a workspace's first fact; and a
/// plan follow-up sent under a workspace grant names it and its cap, while every follow-up recorded before still reads and
/// validates as it was.
/// </summary>
public sealed class OverseerStandingContractTests
{
    private const string Grant = """{"overseerPermissionProtocol":"overseer-permission-v1","level":"workspace","granted":true,"origin":"here","cap":5,"previous":null}""";
    private const string Earlier = "host:overseer-permission:0123456789abcdef0123456789abcdef";

    [Fact]
    public void AGrantARevocationAndASessionStopAreClosedSessionlessHostActs()
    {
        Assert.True(SceneEventValidation.ValidatePayload(Permission(Grant)));
        Assert.True(SceneEventValidation.ValidatePayload(Permission(Grant.Replace("\"here\"", "\"general\""))));
        Assert.True(SceneEventValidation.ValidatePayload(Permission(Grant.Replace("\"previous\":null", "\"previous\":\"" + Earlier + "\""))));
        Assert.True(SceneEventValidation.ValidatePayload(Permission(Grant.Replace("\"cap\":5", "\"cap\":10"))));
        Assert.True(SceneEventValidation.ValidatePayload(Permission(
            """{"overseerPermissionProtocol":"overseer-permission-v1","level":"workspace","granted":false,"previous":"EARLIER"}""".Replace("EARLIER", Earlier))));
        Assert.True(SceneEventValidation.ValidatePayload(Permission(
            """{"overseerPermissionProtocol":"overseer-permission-v1","level":"session","granted":false,"Session":{"id":"session:1"},"previous":"EARLIER"}""".Replace("EARLIER", Earlier))));

        // The cap is 1 to 10; the origin is here or the general settings; nothing else is in the object.
        Invalid(Grant.Replace("\"cap\":5", "\"cap\":0"));
        Invalid(Grant.Replace("\"cap\":5", "\"cap\":11"));
        Invalid(Grant.Replace("\"here\"", "\"agent\""));
        Invalid(Grant.Replace(",\"cap\":5", ""));
        Invalid(Grant.Replace("\"previous\":null", "\"previous\":null,\"approve\":true"));
        // The general settings apply to a workspace with no permission fact of its own, never after one.
        Invalid(Grant.Replace("\"here\"", "\"general\"").Replace("\"previous\":null", "\"previous\":\"" + Earlier + "\""));
        // A revocation or a stop names the permission in force; a session is never granted on its own.
        Invalid("""{"overseerPermissionProtocol":"overseer-permission-v1","level":"workspace","granted":false,"previous":null}""");
        Invalid("""{"overseerPermissionProtocol":"overseer-permission-v1","level":"session","granted":true,"Session":{"id":"session:1"},"previous":"EARLIER"}""".Replace("EARLIER", Earlier));
        Invalid("""{"overseerPermissionProtocol":"overseer-permission-v1","level":"workspace","granted":false,"origin":"here","previous":"EARLIER"}""".Replace("EARLIER", Earlier));
        Invalid(Grant.Replace("\"previous\":null", "\"previous\":\"host:rule-retention:1\""));

        var grant = Permission(Grant);
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(grant with { Session = "session:1", Harness = HarnessId.ClaudeCode }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(grant with { SourceId = "host:rule-retention:1" }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(grant with { How = Observed.Reported }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(grant with { SourceId = Earlier, Payload =
            JsonDocument.Parse(Grant.Replace("\"previous\":null", "\"previous\":\"" + Earlier + "\"")).RootElement.Clone() }));

        // It projects only with the permission's own owner and capability: no session, agent or other host action records one.
        Assert.True(Context(OverseerPermissionEvent.Owner, EventCapabilities.OverseerPermission | EventCapabilities.HostIdentity).CanProject(grant));
        Assert.False(Context(OverseerPermissionEvent.Owner, EventCapabilities.TaskLifecycle | EventCapabilities.HostIdentity).CanProject(grant));
        Assert.False(Context(SessionCommandEvent.Owner, EventCapabilities.All).CanProject(grant));
    }

    [Fact]
    public void AMessageUnderAWorkspaceGrantNamesItAndItsCapAndOlderMessagesReadAsTheyWere()
    {
        var plan = new OverseerPlanFollowUp("plan-1", [2], "Write the exporter", [], Guid.Parse("5d1b6a2e-8c1f-4b9a-9a55-1f6e3c2b7d10"), true, 1);
        // A standing message with the cap of five keeps the shape recorded on 6 December.
        var original = JsonSerializer.SerializeToElement(plan.ToPayload());
        Assert.False(original.TryGetProperty("cap", out _));
        Assert.False(original.TryGetProperty("grant", out _));
        Assert.Equal((5, (string?)null), (OverseerPlanFollowUp.FromPayload(original).Cap, OverseerPlanFollowUp.FromPayload(original).Grant));
        Assert.True(SceneEventValidation.ValidatePayload(Request(plan)));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Request(plan with { Ordinal = 6 })));

        // Another cap travels with the message; the ordinal stays within it.
        var eight = plan with { Cap = 8, Ordinal = 8 };
        Assert.Equal(8, JsonSerializer.SerializeToElement(eight.ToPayload()).GetProperty("cap").GetInt32());
        Assert.True(SceneEventValidation.ValidatePayload(Request(eight)));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Request(plan with { Cap = 3, Ordinal = 4 })));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Request(plan with { Cap = 11 })));

        // Under a workspace grant: standing, the grant's source and its cap, read back exactly.
        var workspace = plan with { Grant = Earlier, Cap = 5, Ordinal = 2 };
        var payload = JsonSerializer.SerializeToElement(workspace.ToPayload());
        Assert.Equal((Earlier, 5), (payload.GetProperty("grant").GetString(), payload.GetProperty("cap").GetInt32()));
        Assert.Equal((Earlier, 5), (OverseerPlanFollowUp.FromPayload(payload).Grant, OverseerPlanFollowUp.FromPayload(payload).Cap));
        Assert.True(SceneEventValidation.ValidatePayload(Request(workspace)));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Request(workspace with { Standing = false, Ordinal = 1 })));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Request(workspace with { Grant = "host:rule-retention:1" })));
        // The text is still exactly the drafted words: the permission changes who sends, not what is sent.
        Assert.Equal(plan.Prompt, workspace.Prompt);
    }

    private static void Invalid(string payload) =>
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Permission(payload)));

    private static SceneEvent Permission(string payload) => new(0, "host:overseer-permission:fedcba9876543210fedcba9876543210",
        DateTimeOffset.Parse("2026-12-07T09:00:00Z"), "checkpoint-lab", null, HarnessId.None, SceneKind.OverseerPermissionChanged,
        Observed.Observed, JsonDocument.Parse(payload).RootElement.Clone());

    private static SceneEvent Request(OverseerPlanFollowUp plan)
    {
        var id = Guid.Parse("6d1b6a2e-8c1f-4b9a-9a55-1f6e3c2b7d10");
        return new(0, SessionCommandEvent.RequestSource(id), DateTimeOffset.Parse("2026-12-07T09:00:00Z"), "checkpoint-lab", null,
            HarnessId.None, SceneKind.SessionCommandRequested, Observed.Observed, JsonSerializer.SerializeToElement(new
            {
                Task = new { id = "task-1" }, Session = new { id = "chat-1" },
                Command = new { id = id.ToString("D"), action = "follow-up", text = plan.Prompt, OverseerPlan = plan.ToPayload() }
            }));
    }

    private static EventContext Context(string owner, EventCapabilities capabilities) =>
        new("checkpoint-lab", null, HarnessId.None, owner, Observed.Observed, capabilities);
}
