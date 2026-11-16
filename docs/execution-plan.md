# Constellate execution tracker

Started 16 November 2026. Follow [execution-rules.md](execution-rules.md) and
[the build plan](design/build-plan.md). This tracker records evidence and current work; it does
not approve contracts or change product scope.

## Current checkpoint

- Delivery process: adopted; execution rules saved in docs/execution-rules.md; persistent delivery goal quotes that document.
- Authority: the user explicitly approved P1-P9 and granted [standing autonomous build authority](build-authority.md), including contract amendments and sensible track/task replanning without repeated questions.
- Goal: amended to include that full authority and verified active through native goal readback.
- Contracts: P1-P9 applied, independent correctness/design review accepted, and all six findings fixed with failing-before/passing-after regression evidence.
- Current work: recorded-loop implementation in isolated track worktrees; A coordinator, D app worker, E fixture/checks worker and B host worker.
- Track implementation: E's reviewed first increment is integrated (5310082, wiring6120183).
  A's reviewed28-test store increment with shared MindPolicy is integrated50354a2. B's reviewed
  34-host/6-policy-test increment is integratede79bec6. Their reviewed real HTTP/MCP/Relate/fixture
  loop is integrated142812e and passes; Host now35 tests. C's reviewed29-test feasibility spike is integrated2b12d8b. D's six-test actual
  headless frame/screens are frozen for independent review; native preview process is cleaned up.
- Readiness review: [independent findings](reviews/2026-11-16-plan-readiness.md); milestone slices and shared ownership recorded in [track-increments.md](track-increments.md).
- Git baseline: f7fff53 established the reviewed contracts/design/scaffold (192 files); local
  binaries/stores/reference paths remain ignored. Owned worktrees exist under .worktrees/ for
  store, mind-host, app and fixture-and-checks, on corresponding track branches.
- Event authority: [reviewed amendment](reviews/2026-11-16-event-authority-amendment.md) adds an
  explicit trusted EventContext argument; network event shape and ten operations remain unchanged.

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
| A Store | Reviewed/integrated;28 real tests and real host loop pass | App composition, later runtime integration | Real Relate tests; chat-1 through FindStaleAsync; seed/replay parity |
| B Mind host | Reviewed/integrated;35+6 tests and real loop pass | Init/config later | Scripted eight-step client without harness/window |
| C Recorder | Reviewed feasibility YES;29 tests pass | Gate 1 for live work | Real Copilot events within a second, with calls/stops; Agent Host decision by 19 November |
| D App | Initial six-test increment; reviews running | A/B lifetime wiring | Current mockup comparisons for each required view |
| E Fixture/checks | Gate1 process checks/receipts integrated;10+13 tests pass | Gate2 AgentEval later | Actual R1 failure and R2 pass, both reaching the store |
| F Budget/hand-over | Not started | Gate 1 for first reader; Gate 2 for later additions | Copilot gauge agrees with source; hand-over session reads the mind |
| G Memory | Not started | Gate 2 and earlier ordered additions | Search returns the user's rule-stating turn on the same Relate store |
| H Demo/submission | Not started | Recorded loop for replay; freeze for final packaging | New-user one-command replay, inspectable snapshot, platform builds and submission artifacts |

## Review and integration ledger

Implementation reviews now include the [fixture increment](reviews/2026-11-16-fixture-increment.md)
and [store increment](reviews/2026-11-16-store-increment.md); acceptance remains bounded to verified
slices and integration dependencies. See also [host](reviews/2026-11-16-host-increment.md) and
[recorder feasibility](reviews/2026-11-16-recorder-feasibility.md). The [contract-package review](reviews/2026-11-16-contract-package.md)
records two independent analyses, combined-proposal findings, fixes and re-review. Its final identity
conditions are included in the package; the user subsequently approved it and delegated future build decisions.
For each track record the implementation revision,
correctness reviewer and report, design reviewer and report, fixes, re-review, commands/output,
integration revision, acceptance outcome and remaining risks. Use docs/reviews/ for detailed reports.

## Next actions

1. P1-P9 and standing autonomous build authority are explicitly approved and recorded.
2. Contract application is written; 54 focused tests pass, the solution builds without warnings/errors and real Relate validates the schema constraints.
3. Independent correctness/design reviews and re-review accepted the corrected contracts; [findings and full evidence](reviews/2026-11-16-contract-application-review.md) are recorded.
4. Reviewed baseline f7fff53 and four track worktrees are established.
5. Execute the recorded loop, independent reviews and integration; no track is accepted yet.

All eight track briefs now exist, including [C](tracks/C-recorder.md),
[F](tracks/F-budget-and-handover.md), [G](tracks/G-memory.md) and
[H](tracks/H-demo-and-submission.md). They were added as documentation-only work and checked for
required sections, links, verification targets and whitespace. Implementation has now begun.
Use [track-increments.md](track-increments.md) to keep each gate's scope separate from whole-track completion.

Under the user's delegated replanning authority, reviewed increments are being merged as their
dependencies become ready during the first delivery session, rather than waiting for one large
daily merge. This enables real host/store/fixture checks early. Owned worktrees remain isolated;
the end-of-session integration close still requires replay and the README update. External gates
and cut order have not moved.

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

## Historical contract-application verification

Current applied-contract verification: dotnet test of Contracts reports 54 passed; the complete
solution build reports 0 warnings/errors; solution tests report 63 passed and one intentionally
skipped real-store replay proof. The schema was applied to an isolated Relate store; source and
sequence uniqueness reject duplicates and reapplying the schema preserves version99/lastSeq17.
The schema script does not itself enforce runtime version refusal; A must implement that guard.
The authored fixture has 21 deterministic SourceIds and a bound Decision.key on its proposal gate;
the domain seed remains byte-for-byte unchanged. Full command/review evidence is being recorded.
No completed implementation track or actual graph replay is claimed at this checkpoint.

## Current integrated verification

On49917e9, dotnet test Constellate.slnx -c Release exited0:193 passed,0 failed,0 skipped.
This includes the actual scripted HTTP/MCP/Relate/fixture loop and the now-enabled exact seed
replay proof. Four passes remain scaffold tests for unimplemented/unintegrated features; see
[integration evidence](reviews/2026-11-16-recorded-loop-integration.md) for the full breakdown.
D's app increment is still being corrected/reviewed in its worktree. Gate1 is not yet declared
complete, and native app/store composition, live harness and cross-platform execution remain.
