using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class EventContextTests
{
    private static SceneEvent Event(SceneKind kind, object payload, string id = "source:1") =>
        new(0, id, DateTimeOffset.UtcNow, "workspace", "session", HarnessId.Copilot, kind,
            Observed.Reported, JsonSerializer.SerializeToElement(payload));

    private static EventContext Context(EventCapabilities capabilities) =>
        new("workspace", "session", HarnessId.Copilot, "registered-owner", Observed.Observed, capabilities);

    [Fact]
    public void WorkspaceOnlyRegistrationCannotClaimSession()
    {
        var context = Context(EventCapabilities.All) with { Session = null };
        var error = Assert.Throws<MindStoreException>(() => context.ValidateScope(Event(SceneKind.SessionStarted, new { })));
        Assert.Equal(MindStoreError.Forbidden, error.Error);
    }

    [Fact]
    public void ReportedApprovalShapeDoesNotGrantApproval()
    {
        var at = DateTimeOffset.UtcNow;
        var observed = Event(SceneKind.InputAnswered, new
        {
            Decision = new { key = "rule" },
            Revision = new { id = "r2", text = "Exact words", basis = "user-stated", state = "approved", at },
            Interaction = new { id = "words", author = "you", text = "Exact words", at }
        }) with { At = at };
        Assert.False(Context(EventCapabilities.Words).CanProject(observed));
        Assert.True(Context(EventCapabilities.Approval).CanProject(observed));
    }

    [Fact]
    public void RecorderWordsAreDistinctFromComposerWords()
    {
        var context = Context(EventCapabilities.Words);
        var at = DateTimeOffset.UtcNow;
        Assert.True(context.CanProject(Event(SceneKind.TurnEnded,
            new { Interaction = new { id = "words", author = "you", text = "Exact words", at } }) with { At = at }));
        Assert.False(context.Capabilities.HasFlag(EventCapabilities.ComposerWords));
    }

    [Fact]
    public void HostPrefixAloneGrantsNoAuthority()
    {
        var observed = Event(SceneKind.CheckRecorded, new { }, "host:check:1");
        var error = Assert.Throws<MindStoreException>(() => Context(EventCapabilities.Checks).ValidateScope(observed));
        Assert.Equal(MindStoreError.Forbidden, error.Error);
        Context(EventCapabilities.Checks | EventCapabilities.HostIdentity).ValidateScope(observed);
    }

    [Fact]
    public void ToolAndHookDeliveryAreSeparateCapabilities()
    {
        var context = Context(EventCapabilities.ToolDelivery);
        Assert.True(context.CanProject(Event(SceneKind.ToolReturned, new
        {
            tool = "read_decision", key = "rule", Packet = new { id = "p1" },
            Revision = new { id = "r1" }, basis = "tool returned"
        })));
        Assert.False(context.CanProject(Event(SceneKind.ToolReturned, new
        {
            tool = "recall", Packet = new { id = "p2" }, Revision = new[] { new { id = "r1" } }, basis = "hook returned"
        })));
    }

    [Fact]
    public void UnknownEffectsStayRawEvenForInternalCaller() =>
        Assert.False(Context(EventCapabilities.All).CanProject(Event(SceneKind.UsageRead, new { })));

    [Theory]
    [InlineData(SceneKind.InputNeeded)]
    [InlineData(SceneKind.TurnEnded)]
    public void UnrelatedGateAndTurnStayRawEvenWithCapabilities(SceneKind kind) =>
        Assert.False(Context(EventCapabilities.All).CanProject(Event(kind, new { message = "unrelated" })));

    [Fact]
    public void ComposerProvenanceRequiresWordsCapture()
    {
        var observed = Event(SceneKind.SessionStarted, new { });
        Assert.Throws<MindStoreException>(() => Context(EventCapabilities.ComposerWords).ValidateScope(observed));
        Context(EventCapabilities.Words | EventCapabilities.ComposerWords).ValidateScope(observed);
    }

    [Fact]
    public void HarnessMustMatchRegistration()
    {
        var context = Context(EventCapabilities.All) with { Harness = HarnessId.Codex };
        Assert.Throws<MindStoreException>(() => context.ValidateScope(Event(SceneKind.SessionStarted, new { })));
    }

    [Fact]
    public void UnknownCapabilityBitsAreRejected() =>
        Assert.Throws<MindStoreException>(() => Context((EventCapabilities)((int)EventCapabilities.All + 1))
            .ValidateScope(Event(SceneKind.SessionStarted, new { })));
}
