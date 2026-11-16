# Constellate execution tracker

Started 16 November 2026. Follow [execution-rules.md](execution-rules.md) and
[the build plan](design/build-plan.md). This tracker records evidence and current work; it does
not approve contracts or change product scope.

## Current checkpoint

- Delivery process: adopted; execution rules saved in docs/execution-rules.md; persistent delivery goal quotes that document.
- Authority: the user explicitly approved P1-P9 and granted [standing autonomous build authority](build-authority.md), including contract amendments and sensible track/task replanning without repeated questions.
- Goal: amended to include that full authority and verified active through native goal readback.
- Contracts: P1-P9 applied, independent correctness/design review accepted, and all six findings fixed with failing-before/passing-after regression evidence.
- Current work: establish the reviewed integration baseline and start recorded-loop track worktrees.
- Track implementation: not started yet; the former user-approval blocker is resolved. The coordinator is validating the applied contracts before downstream work.
- Readiness review: [independent findings](reviews/2026-11-16-plan-readiness.md); milestone slices and shared ownership recorded in [track-increments.md](track-increments.md).
- Git baseline: initial design and scaffold files remain untracked as observed on 16 November;
  establish a reviewed baseline before creating implementation worktrees, without committing local data.
- Baseline preparation: [read-only inventory](reviews/2026-11-16-baseline-readiness.md) confirmed
  commit 61127d0 has only LICENSE tracked; the candidate design/scaffold set had 180 files before
  that report was added. Local lab binaries/stores and reference paths are ignored. Recheck Git's
  global-ignore access in the normal context before the eventual baseline commit.

## Evidence already available

The [build-start report](build-start-report.md) and [full command output](build-start-command-output.md)
record the 15 November run. These are historical results, not checks rerun on 16 November.

| Check | Last recorded result |
|---|---|
| Relate 1.0.1 Windows download | SHA-256 verified before execution |
| Neo4j.Driver 6.3.0 against Relate | Six expected numbered results |
| AgentMemory 2.3.1 against Relate | 13 steps passed, 0 failed |
| Solution build | 0 warnings, 0 errors |
| Scaffold tests | 10 passed, 0 failed, 1 intentionally skipped replay proof |
| Authored fixture audit | 21 typed events; all 23 seed identities; seed timestamp anchors |

## Track state and dependencies

| Track | State | Prerequisite | Acceptance evidence required |
|---|---|---|---|
| A Store | Not started | Approved contracts | Real Relate tests; chat-1 through FindStaleAsync; seed/replay parity |
| B Mind host | Not started | Approved contracts; test double first, A for real integration | Scripted eight-step client without harness/window |
| C Recorder | Not started | Approved contracts for spike; Gate 1 for live work | Real Copilot events within a second, with calls/stops; Agent Host decision by 19 November |
| D App | Not started | Approved contracts; authored fixture first | Current mockup comparisons for each required view |
| E Fixture/checks | Not started | Approved contracts; B/A for receipt integration | Actual R1 failure and R2 pass, both reaching the store |
| F Budget/hand-over | Not started | Gate 1 for first reader; Gate 2 for later additions | Copilot gauge agrees with source; hand-over session reads the mind |
| G Memory | Not started | Gate 2 and earlier ordered additions | Search returns the user's rule-stating turn on the same Relate store |
| H Demo/submission | Not started | Recorded loop for replay; freeze for final packaging | New-user one-command replay, inspectable snapshot, platform builds and submission artifacts |

## Review and integration ledger

No implementation track has reached review. The [contract-package review](reviews/2026-11-16-contract-package.md)
records two independent analyses, combined-proposal findings, fixes and re-review. Its final identity
conditions are included in the package; the user subsequently approved it and delegated future build decisions.
For each track record the implementation revision,
correctness reviewer and report, design reviewer and report, fixes, re-review, commands/output,
integration revision, acceptance outcome and remaining risks. Use docs/reviews/ for detailed reports.

## Next actions

1. P1-P9 and standing autonomous build authority are explicitly approved and recorded.
2. Contract application is written; 54 focused tests pass, the solution builds without warnings/errors and real Relate validates the schema constraints.
3. Independent correctness/design reviews and re-review accepted the corrected contracts; [findings and full evidence](reviews/2026-11-16-contract-application-review.md) are recorded.
4. Establish the reviewed integration baseline, preserving local-only data exclusions.
5. Create owned track worktrees and execute the recorded loop under the two-review acceptance process.

All eight track briefs now exist, including [C](tracks/C-recorder.md),
[F](tracks/F-budget-and-handover.md), [G](tracks/G-memory.md) and
[H](tracks/H-demo-and-submission.md). They were added as documentation-only work and checked for
required sections, links, verification targets and whitespace. All implementation remains unstarted.
Use [track-increments.md](track-increments.md) to keep each gate's scope separate from whole-track completion.

The user answered "Approve P1-P9 and proceed" and then explicitly authorized sensible autonomous
decisions, contract amendments and track/task replanning. Do not reopen that approval gate.

## Historical contract-gate blocking audit — resolved

This audit describes the earlier missing approval. It was resolved on 16 November by the user's
explicit package approval and standing build delegation. It is historical evidence, not a current
blocker. The goal objective has been amended and native goal readback reports active.

The same missing approval has been confirmed across three consecutive goal turns:

1. Goal activation: the nine-rule process, eight briefs, reviewed P1-P9 package and milestone
   ownership were prepared; the concrete package was presented for approval.
2. First continuation: a read-only baseline inventory established the commit/worktree prerequisite;
   the same approval remained absent. This was useful preparation, not permission to implement.
3. Second continuation: the package still states proposed/not approved, the tracker still requires
   an explicit answer, and all three review/preparation agents are authoritatively completed.

The previous turn made progress through baseline evidence. This turn revalidated the same genuine
blocker. There is no active process to wait on and no remaining required preparation that can
authorize protected changes. Track implementation remains prohibited by AGENTS.md rules 1 and 12
and execution rule 1. The persistent goal is being marked blocked, not complete or paused, to end
repeated automatic status continuations. The next input needed is the user's approval of P1-P9 or
specified changes to that package; retain the full delivery objective when work resumes.

Revalidation ran a read-only PowerShell inspection of the proposal header, approval requirements,
execution tracker and Git status. It confirmed proposed/not approved and unstarted implementation.
The collaboration inventory confirmed all review agents completed. No build, test, protected-file
edit, Git mutation or implementation track ran in this audit.

## Verification for this update

Current applied-contract verification: dotnet test of Contracts reports 54 passed; the complete
solution build reports 0 warnings/errors; solution tests report 63 passed and one intentionally
skipped real-store replay proof. The schema was applied to an isolated Relate store; source and
sequence uniqueness reject duplicates and reapplying the schema preserves version99/lastSeq17.
The schema script does not itself enforce runtime version refusal; A must implement that guard.
The authored fixture has 21 deterministic SourceIds and a bound Decision.key on its proposal gate;
the domain seed remains byte-for-byte unchanged. Full command/review evidence is being recorded.
No completed implementation track or actual graph replay is claimed at this checkpoint.
