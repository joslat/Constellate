using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>Who worded the approved sentence. Where a session proposed exactly the words the owner approved, the
/// labels say so; where the owner's sentence differs from every proposal, they stay as they were. Labels only:
/// the stored basis is never changed.</summary>
public sealed class SentenceWordingLabelTests
{
    private const string Sentence = "The importer must save each row and its checkpoint together.";

    /// <summary>The authored story, with the words of the session's proposal reported. The fixture itself reports none.</summary>
    private static ReplayDocument StoryWithProposalWords(string proposed)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Story", "checkpoint-story.events.jsonl");
        return ReplayDocument.FromAuthoredLines(File.ReadLines(path).Select(line =>
        {
            if (!line.Contains("\"Kind\":\"InputNeeded\"", StringComparison.Ordinal)) return line;
            var item = JsonNode.Parse(line)!;
            item["Payload"]!["Revision"]!["text"] = proposed;
            return item.ToJsonString();
        }));
    }

    [Fact]
    public void WordsIdenticalToASessionsProposalAreLabelledAsApprovedByYouAndProposedByThatSession()
    {
        var document = StoryWithProposalWords(Sentence);
        var scene = document.At(document.LastSequence);
        var rule = scene.Rules["checkpoint-r2"];
        Assert.Equal("user-stated", rule.Basis);
        Assert.Equal("Reviewer", rule.ProposedAsWrittenBy);
        Assert.Equal("Approved by you · proposed by Reviewer", MemoryProjection.Basis(rule));
        Assert.Equal("Recorded approval · proposed by Reviewer", MemoryProjection.Basis(rule, packagedRecording: true));
        var words = scene.Words[rule.WordsId!];
        Assert.Equal("The approved sentence", ReplayLabels.OwnerSentenceTitle(words));
        Assert.Equal("the approved sentence", ReplayLabels.OwnerSentence(words));
        Assert.Equal("The approved sentence", ReplayLabels.Item(scene, words.Id));
        Assert.Equal("Recorded sentence", ReplayLabels.Item(scene, words.Id, packagedRecording: true));
        Assert.Equal("Select the passing check to light the recorded path back to the approved sentence.", ReplayNarrative.For(scene).PassingPathGuidance);
        // Before the approval the proposal waits, and nothing is said about who worded a rule.
        var waiting = document.At(14);
        Assert.Null(waiting.Rules["checkpoint-r2"].ProposedAsWrittenBy);
        Assert.Equal("An assumption", MemoryProjection.Basis(waiting.Rules["checkpoint-r1"]));
    }

    [Theory]
    [InlineData("Save the row and the checkpoint in one commit.")]
    [InlineData("The importer must save each row and its checkpoint together")] // one character differs
    public void AnOwnersSentenceThatDiffersFromEveryProposalKeepsItsLabels(string proposed)
    {
        var document = StoryWithProposalWords(proposed);
        var scene = document.At(document.LastSequence);
        var rule = scene.Rules["checkpoint-r2"];
        Assert.Equal("user-stated", rule.Basis);
        Assert.Null(rule.ProposedAsWrittenBy);
        Assert.Equal("Said by you", MemoryProjection.Basis(rule));
        Assert.Equal("Recorded approval", MemoryProjection.Basis(rule, packagedRecording: true));
        var words = scene.Words[rule.WordsId!];
        Assert.Null(words.ProposedBy);
        Assert.Equal("Your sentence", ReplayLabels.Item(scene, words.Id));
        Assert.Equal("Select the passing check to light the recorded path back to your sentence.", ReplayNarrative.For(scene).PassingPathGuidance);
    }

    [Fact]
    public void TheAuthoredFixtureReportsNoProposalWordsAndKeepsItsLabels()
    {
        var scene = ReplayTests.Story().At(ReplayTests.Story().LastSequence);
        Assert.Null(scene.Rules["checkpoint-r2"].ProposedAsWrittenBy);
        Assert.Equal("Said by you", MemoryProjection.Basis(scene.Rules["checkpoint-r2"]));
    }

    [Fact]
    public async Task ThePublicRecordingsProposalHeldOtherWordsSoItsLabelsNameNoProposer()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Story", "recordings", "first-live-claude", "manifest.json");
        var package = await RecordedReplayPackage.LoadAsync(path, TestContext.Current.CancellationToken);
        var document = ReplayDocument.FromPackage(package.Records.ToArray(), package.Context, package.Records);
        var approved = Assert.Single(document.At(132).Rules.Values, rule => rule.Basis == "user-stated");
        Assert.Equal(Sentence, approved.Text);
        // Entry 94 is the session's proposal of this revision: its words are not the approved sentence.
        var proposal = document.At(94).Rules[approved.Id];
        Assert.NotNull(proposal.Proposer);
        Assert.NotNull(proposal.Text);
        Assert.NotEqual(Sentence, proposal.Text);
        Assert.Null(approved.ProposedAsWrittenBy);
        Assert.Equal("Recorded approval", MemoryProjection.Basis(approved, packagedRecording: true));
        Assert.Null(document.At(132).Words[approved.WordsId!].ProposedBy);
    }

    [AvaloniaFact]
    public void InspectorAndCanvasShowWhoWordedTheApprovedSentence()
    {
        var controller = new ReplayController(StoryWithProposalWords(Sentence)); controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            controller.Select("checkpoint-r2"); Settle();
            Assert.StartsWith("Approved by you · proposed by Reviewer · ", window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == "RuleBasisCaption").Text!);
            using (var frame = window.CaptureRenderedFrame()) Assert.NotNull(frame);
            var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
            Assert.Contains(canvas.VisibleRuleCaptions, caption => caption.StartsWith("R2  approved by you · proposed by Reviewer, ", StringComparison.Ordinal));
            Assert.Equal("Select the passing check to light the recorded path back to the approved sentence.", canvas.PathGuidance);
        }
        finally { window.Close(); }

        var differs = new ReplayController(StoryWithProposalWords("Save the row and the checkpoint in one commit.")); differs.ShowMoment(StoryMoment.Passing);
        var other = App.CreateWindow(differs); other.Show(); Settle();
        try
        {
            differs.Select("checkpoint-r2"); Settle();
            Assert.StartsWith("Said by you · ", other.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == "RuleBasisCaption").Text!);
            using (var frame = other.CaptureRenderedFrame()) Assert.NotNull(frame);
            Assert.Contains(other.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single().VisibleRuleCaptions, caption => caption.StartsWith("R2  said by you, ", StringComparison.Ordinal));
        }
        finally { other.Close(); }
    }

    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
}
