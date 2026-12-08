using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>
/// The plan policy (8 December 2026, the final take): a session that may change files is told to tick each step of PLAN.md as it
/// finishes it, and, before each step, to look the shared items up again: list_decisions for its task, then read_decision for
/// each item that applies. An item the person approved after the session started then reaches it as a recorded delivery (tool
/// returned), and the Overseer's next follow-up, which quotes only what the session received, quotes it (problem 6: "Practices
/// you received: none current"). The words are the product's, copied here: a change to them must fail this test. A session that
/// only reviews shared rules is told neither. These tests read the launch; no Claude Code runs.
/// </summary>
public sealed class ClaudePlanPolicyTests
{
    private const string Tick = "When PLAN.md lists steps as \"- [ ] step\" lines, tick each step (\"- [x]\") in PLAN.md as soon as you " +
        "finish it, before you go on to the next.";
    private const string LookUpAgain = "Before you start each step, look the rules up again: list them with list_decisions for the same " +
        "task, then read with read_decision each item that applies, so that items approved since you started reach you.";

    [Fact]
    public async Task ASessionThatMayChangeFilesIsToldToLookTheRulesUpAgainBeforeEachStepAndAReviewSessionIsNot()
    {
        var root = Directory.CreateTempSubdirectory("constellate-plan-policy-");
        try
        {
            Assert.Equal(LookUpAgain, ClaudeBriefOptions.LookUpAgainPolicy);
            Assert.Equal(Tick + " " + LookUpAgain, ClaudeBriefOptions.PlanPolicy);
            // With its tests (its hooks and guard) and without them: the same plan words, once, after the first lookup's.
            foreach (var hooks in new[] { true, false })
            {
                var launch = await StandardCliLaunch.PrepareBriefAsync(
                    ClaudeTestCommandsTests.Options(root, "coding-" + hooks, ruleReadOnly: false, hooks), CancellationToken.None);
                var policy = ClaudeTestCommandsTests.After(launch.StartInfo().ArgumentList.ToArray(), "--append-system-prompt");
                Assert.StartsWith("Work only in the selected checkout, using the offered tools. Before changing files, list workspace rules " +
                    "for task \"task:controlled\" and read any applicable rules.", policy, StringComparison.Ordinal);
                Assert.Contains("read it with read_decision. " + Tick + " " + LookUpAgain + " Keep protected configuration and ledger files untouched.",
                    policy, StringComparison.Ordinal);
                Assert.Equal(2, policy.Split(LookUpAgain).Length);
            }

            var review = await StandardCliLaunch.PrepareBriefAsync(
                ClaudeTestCommandsTests.Options(root, "review", ruleReadOnly: true, hooks: false), CancellationToken.None);
            var reviewPolicy = ClaudeTestCommandsTests.After(review.StartInfo().ArgumentList.ToArray(), "--append-system-prompt");
            Assert.DoesNotContain("PLAN.md", reviewPolicy, StringComparison.Ordinal);
            Assert.DoesNotContain("list_decisions", reviewPolicy, StringComparison.Ordinal);
        }
        finally { root.Delete(recursive: true); }
    }
}
