using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class WorktreeObservationTests
{
    private static readonly DateTimeOffset At = DateTimeOffset.Parse("2026-11-18T12:00:00+00:00", System.Globalization.CultureInfo.InvariantCulture);
    private const string Payload = """
        {"worktreeProtocol":"worktree-v1","Worktree":{"id":"checkout-a","repository":"repo-a","folder":"feature-a","branch":"feature/a"}}
        """;

    private static SceneEvent Event(string payload = Payload) => new(0, "checkout-observer:1", At,
        "workspace", "root", HarnessId.ClaudeCode, SceneKind.WorktreeObserved, Observed.Reported,
        JsonDocument.Parse(payload).RootElement.Clone());

    private static EventContext Context() => new("workspace", "root", HarnessId.ClaudeCode,
        "checkout-observer", Observed.Observed, EventCapabilities.Worktrees)
        { Worktree = new("checkout-a", "repo-a", "feature-a", "feature/a", At) };

    [Fact]
    public void OnlyMatchingBoundObservedAuthorityProjects()
    {
        var observation = Event(); var bound = Context();
        Assert.True(SceneEventValidation.ValidatePayload(observation));
        bound.ValidateScope(observation);
        Assert.True(bound.CanProject(observation));
        Assert.False((bound with { Worktree = null, Capabilities = EventCapabilities.All }).CanProject(observation));
        Assert.False((bound with { Capabilities = EventCapabilities.None }).CanProject(observation));
        Assert.False((bound with { NormalizedHow = Observed.Reported }).CanProject(observation));
        Assert.False((bound with { NormalizedHow = Observed.Inferred }).CanProject(observation));
        Assert.Equal(observation.Payload.GetRawText(), SceneEventJson.Deserialize(SceneEventJson.Serialize(observation)).Payload.GetRawText());
    }

    [Theory]
    [InlineData("id", "other")]
    [InlineData("repository", "other")]
    [InlineData("folder", "other")]
    [InlineData("branch", "other")]
    public void ChangedBindingIsForbidden(string field, string value)
    {
        var payload = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Payload)!;
        var checkout = JsonSerializer.Deserialize<Dictionary<string, string>>(payload["Worktree"].GetRawText())!;
        checkout[field] = value;
        payload["Worktree"] = JsonSerializer.SerializeToElement(checkout);
        var observation = Event(JsonSerializer.Serialize(payload));
        Assert.False(Context().CanProject(observation));
        Assert.Equal(MindStoreError.Forbidden, Assert.Throws<MindStoreException>(() => Context().ValidateScope(observation)).Error);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"Worktree\":{\"id\":\"old\"}}")]
    public void UnselectedGrammarStaysRaw(string payload)
    {
        var observation = Event(payload);
        Assert.False(SceneEventValidation.ValidatePayload(observation));
        Assert.False((Context() with { Worktree = null, Capabilities = EventCapabilities.All }).CanProject(observation));
    }

    [Theory]
    [InlineData("folder", "/private/checkout")]
    [InlineData("folder", "C:\\private\\checkout")]
    [InlineData("folder", "../checkout")]
    [InlineData("folder", "..")]
    [InlineData("folder", ".")]
    [InlineData("folder", "bad\nlabel")]
    [InlineData("branch", "/private/branch")]
    [InlineData("branch", "C:\\private")]
    [InlineData("branch", "bad\nbranch")]
    [InlineData("id", "")]
    [InlineData("repository", "checkout-a")]
    public void LocalPathsAndInvalidIdentityAreRejected(string field, string value)
    {
        var checkout = new Dictionary<string, string> { ["id"] = "checkout-a", ["repository"] = "repo-a", ["folder"] = "feature-a", ["branch"] = "feature/a" };
        checkout[field] = value;
        var payload = JsonSerializer.Serialize(new { worktreeProtocol = "worktree-v1", Worktree = checkout });
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(payload))).Error);
    }

    [Theory]
    [InlineData("{\"worktreeProtocol\":\"unknown\",\"Worktree\":{}}")]
    [InlineData("{\"worktreeProtocol\":null,\"Worktree\":{}}")]
    [InlineData("{\"worktreeProtocol\":\"worktree-v1\"}")]
    [InlineData("{\"worktreeProtocol\":\"worktree-v1\",\"Worktree\":{\"id\":\"a\",\"repository\":\"b\",\"folder\":\"a\",\"branch\":\"main\",\"path\":\"/private\"}}")]
    [InlineData("{\"worktreeProtocol\":\"worktree-v1\",\"Worktree\":{\"id\":\"a\",\"repository\":\"b\",\"folder\":\"a\",\"branch\":\"main\"},\"approved\":true}")]
    public void ExplicitGrammarIsClosed(string payload) => Assert.Equal(MindStoreError.InvalidInput,
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event(payload))).Error);

    [Fact]
    public void ObservationNeedsRootAndActualTime()
    {
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event() with { Session = null }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Event() with { At = default }));
    }

    [Fact]
    public void ChangedObservationTimeOrOffsetCannotAccessBinding()
    {
        Assert.Throws<MindStoreException>(() => Context().ValidateScope(Event() with { At = At.AddSeconds(1) }));
        Assert.Throws<MindStoreException>(() => Context().ValidateScope(Event() with { At = At.ToOffset(TimeSpan.FromHours(1)) }));
    }

    [Fact]
    public void NullBranchReportsPositivelyDetachedCheckout()
    {
        var observation = Event(Payload.Replace("\"feature/a\"", "null", StringComparison.Ordinal));
        var bound = Context() with { Worktree = Context().Worktree! with { Branch = null } };
        Assert.True(SceneEventValidation.ValidatePayload(observation));
        bound.ValidateScope(observation);
        Assert.True(bound.CanProject(observation));
        Assert.False(Context().CanProject(observation));
    }
}
