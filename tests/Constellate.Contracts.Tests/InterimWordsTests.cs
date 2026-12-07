using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

/// <summary>
/// The words an agent wrote during a turn, between its tool calls (docs/contract-decisions-interim-words.md): one text block, exactly
/// as written, by the session's own harness, under the identity of its turn, frame and block, with the words capture authority.
/// </summary>
public sealed class InterimWordsTests
{
    private const string Session = "session:0123456789abcdef0123456789abcdef";
    private static readonly Guid Turn = Guid.Parse("0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0");

    [Fact]
    public void TheWordsRoundTripExactlyAndProjectOnlyWithTheWordsCaptureAuthority()
    {
        const string text = "  I'll read the rule first 🔎\r\nthen write the importer.  ";
        var observed = Words(text);
        Assert.True(SceneEventValidation.ValidatePayload(observed));
        var roundTrip = SceneEventJson.Deserialize(SceneEventJson.Serialize(observed));
        Assert.Equal(SceneKind.InterimWordsObserved, roundTrip.Kind);
        Assert.Equal(text, roundTrip.Payload.GetProperty("Interaction").GetProperty("text").GetString());

        var recorder = new EventContext(observed.Workspace, Session, HarnessId.ClaudeCode, "workspace-task:owned", Observed.Observed,
            EventCapabilities.Lifecycle | EventCapabilities.Files | EventCapabilities.Words);
        Assert.True(recorder.CanProject(roundTrip));
        Assert.False((recorder with { Capabilities = EventCapabilities.Lifecycle | EventCapabilities.Files }).CanProject(roundTrip));
        Assert.False((recorder with { Capabilities = EventCapabilities.All & ~EventCapabilities.Words }).CanProject(roundTrip));
    }

    [Fact]
    public void TheWordsAreTheAgentsInTheirSessionUnderTheirOwnIdentityNonblankAndBounded()
    {
        var observed = Words(new string('x', ContractLimits.MaxRevisionTextLength));
        Assert.True(SceneEventValidation.ValidatePayload(observed));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Words(" \r\n ")));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Words(new string('x', ContractLimits.MaxRevisionTextLength + 1))));
        // In a session, by a harness, at a time: never a sessionless or no-harness observation.
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Session = null }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Harness = HarnessId.None }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { At = default }));
        // The person's words come from the composer, never from here.
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Words("Mine.", author: "you")));
        // The interaction is recorded under the event's own identity, at the event's time.
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { SourceId = InterimWordsEvent.Identity(Turn, 3, 1) }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Words("Late.", at: observed.At.AddSeconds(1))));
        // Closed: the Interaction alone, with its four fields.
        var id = observed.SourceId;
        foreach (var payload in new object[]
        {
            new { Interaction = new { id, author = "claude-code", text = "Go.", at = observed.At }, Native = new { kind = "assistant.message" } },
            new { Interaction = new { id, author = "claude-code", text = "Go.", at = observed.At, turn = "claude-reply:x" } },
            new { Interaction = new { id, author = "claude-code", text = "Go." } },
            new { Words = new { id, author = "claude-code", text = "Go.", at = observed.At } }
        })
            Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed with { Payload = JsonSerializer.SerializeToElement(payload) }));
    }

    [Fact]
    public void AnIdentityNamesTheTurnTheFrameAndTheBlockAndIsReadBackOnlyInItsOwnForm()
    {
        var id = InterimWordsEvent.Identity(Turn, 12, 0);
        Assert.Equal("claude-words:0f1e2d3c4b5a69788796a5b4c3d2e1f0:12:0", id);
        Assert.True(InterimWordsEvent.IsIdentity(id));
        Assert.NotEqual(id, InterimWordsEvent.Identity(Turn, 12, 1));
        Assert.NotEqual(id, InterimWordsEvent.Identity(Turn, 13, 0));
        Assert.NotEqual(id, InterimWordsEvent.Identity(Guid.NewGuid(), 12, 0));
        foreach (var other in new[]
        {
            null, "", "claude-reply:0f1e2d3c4b5a69788796a5b4c3d2e1f0", "claude-words:0f1e2d3c4b5a69788796a5b4c3d2e1f0:12",
            "claude-words:0F1E2D3C4B5A69788796A5B4C3D2E1F0:12:0", "claude-words:0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0:12:0",
            "claude-words:00000000000000000000000000000000:12:0", "claude-words:0f1e2d3c4b5a69788796a5b4c3d2e1f0:0:0",
            "claude-words:0f1e2d3c4b5a69788796a5b4c3d2e1f0:012:0", "claude-words:0f1e2d3c4b5a69788796a5b4c3d2e1f0:12:-1",
            "claude-words:0f1e2d3c4b5a69788796a5b4c3d2e1f0:12:0:1", "claude-words:0f1e2d3c4b5a69788796a5b4c3d2e1f0:+12:0"
        })
            Assert.False(InterimWordsEvent.IsIdentity(other));
        Assert.Throws<ArgumentOutOfRangeException>(() => InterimWordsEvent.Identity(Guid.Empty, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => InterimWordsEvent.Identity(Turn, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => InterimWordsEvent.Identity(Turn, 1, -1));
    }

    private static SceneEvent Words(string text, string author = "claude-code", DateTimeOffset? at = null)
    {
        var when = new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
        var id = InterimWordsEvent.Identity(Turn, 3, 0);
        return new(0, id, when, "workspace", Session, HarnessId.ClaudeCode, SceneKind.InterimWordsObserved, Observed.Observed,
            JsonSerializer.SerializeToElement(new { Interaction = new { id, author, text, at = at ?? when } }));
    }
}
