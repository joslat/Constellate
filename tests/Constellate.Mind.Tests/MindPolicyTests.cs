using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Tests;

public sealed class MindPolicyTests
{
    [Fact]
    public void ExistingRuleRequiresEvidenceButEmptyKeyCanBeAnAssumption()
    {
        MindPolicy.ValidateProposal(false, 0);
        MindPolicy.ValidateProposal(true, 1);
        var error = Assert.Throws<MindStoreException>(() => MindPolicy.ValidateProposal(true, 0));
        Assert.Equal(MindStoreError.InvalidInput, error.Error);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void ApprovalPreservesPreviouslyPublishedRevision(bool head, bool issued, bool fresh) =>
        Assert.Equal(fresh, MindPolicy.ShouldCreateApprovalRevision(head, issued));

    [Fact]
    public void LiteralSummaryDoesNotRewriteTheHead()
    {
        const string words = "  Keep this sentence.\r\nAnd this second line.  ";
        var revision = new Revision("r1", words, "user-stated", "approved", DateTimeOffset.UnixEpoch, true);
        var result = MindPolicy.Summarize("rule", revision);
        Assert.Equal("  Keep this sentence.", result.Summary);
        Assert.True(result.Truncated);
        Assert.Same(revision, result.Head);
        Assert.Equal(words, result.Head.Text);
    }

    [Fact]
    public void LongSummaryIsBoundedWithoutSplittingASurrogatePair()
    {
        var head = new Revision("r", new string('a', 159) + "🌟tail", "agent-inferred", "proposed", DateTimeOffset.UnixEpoch);
        var result = MindPolicy.Summarize("rule", head);
        Assert.Equal(new string('a', 159), result.Summary);
        Assert.True(result.Truncated);
    }
}
