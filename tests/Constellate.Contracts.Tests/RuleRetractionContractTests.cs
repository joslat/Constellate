using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class RuleRetractionContractTests
{
    private static readonly Guid Retraction = Guid.Parse("6b24a68f-84c7-4be5-9fa5-8eb0e584ea02");
    private const string Reason = "  Keep the original history.\r\nThis rule no longer applies. 🔎  ";

    [Fact]
    public void ProposalKeepsTheExactRevisionAndReasonUnderHostAuthority()
    {
        var proposal = Action(RuleRetractionEvent.Propose, new
        {
            Retraction = new { id = Retraction }, action = RuleRetractionEvent.Propose, Revision = new { id = "r1" }, reason = Reason
        });
        var roundTrip = SceneEventJson.Deserialize(SceneEventJson.Serialize(proposal));
        Assert.Equal(Reason, roundTrip.Payload.GetProperty("reason").GetString());
        Assert.Equal("r1", roundTrip.Payload.GetProperty("Revision").GetProperty("id").GetString());
        var owner = new EventContext(proposal.Workspace, null, HarnessId.None, RuleRetractionEvent.Owner,
            Observed.Observed, EventCapabilities.RuleRetraction | EventCapabilities.HostIdentity);
        Assert.True(owner.CanProject(roundTrip));
        Assert.False((owner with { SourceOwner = "recorder" }).CanProject(roundTrip));
        Assert.False((owner with { Workspace = "other" }).CanProject(roundTrip));
        Assert.False((owner with { Capabilities = EventCapabilities.HostIdentity }).CanProject(roundTrip));
        Assert.False((owner with { NormalizedHow = Observed.Reported }).CanProject(roundTrip));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(proposal with { Harness = HarnessId.ClaudeCode, Session = "model" }));
    }

    [Fact]
    public void ApprovalCannotReplaceProposalWordsAndActivationBindsSeparateGitEvidence()
    {
        Assert.True(SceneEventValidation.ValidatePayload(Action(RuleRetractionEvent.Approve,
            new { Retraction = new { id = Retraction }, action = RuleRetractionEvent.Approve })));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Action(RuleRetractionEvent.Approve,
            new { Retraction = new { id = Retraction }, action = RuleRetractionEvent.Approve, reason = "Different reason" })));
        var activation = Activation(new string('a', 40), new string('b', 40), "sha256:" + new string('c', 64));
        Assert.True(SceneEventValidation.ValidatePayload(activation));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(activation with
        {
            SourceId = RuleRetractionEvent.Source(Retraction, RuleRetractionEvent.Approve)
        }));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Activation("123ab", new string('b', 40), "sha256:" + new string('c', 64))));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Activation(new string('a', 64), new string('b', 40), "sha256:" + new string('c', 64))));
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(Activation(new string('a', 40), new string('b', 40), "unverified")));
    }

    private static SceneEvent Activation(string commit, string tree, string noteDigest) => Action(RuleRetractionEvent.Activate, new
    {
        Retraction = new { id = Retraction }, action = RuleRetractionEvent.Activate,
        Review = new
        {
            commit, tree, noteDigest,
            PullRequest = new { repository = "fixture/repo", repositoryId = 75L, branch = "main", number = 7, head = new string('a', 40), reviewId = 100L }
        }
    });

    private static SceneEvent Action(string action, object payload) => new(0, RuleRetractionEvent.Source(Retraction, action),
        DateTimeOffset.UnixEpoch, "workspace", null, HarnessId.None, SceneKind.RuleRetractionChanged, Observed.Observed,
        JsonSerializer.SerializeToElement(payload));
}
