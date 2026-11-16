# Plan readiness review

16 November 2026. Independent read-only reviewer: plan_scope_review.
Scope: AGENTS.md, the build plan, existing track briefs and the execution process.
Baseline: the initial scaffold/design files are untracked; no stable implementation revision
exists yet. This is a planning review, not acceptance of a completed implementation track.

## Outcome

Product intent, eight track owners, gates, cut order and headline acceptance conditions are clear.
The entire plan is not yet implementation-ready. Contract approval and bounded execution details
must be completed before the relevant track starts.

## Findings and disposition

| Severity | Finding | Required disposition | State |
|---|---|---|---|
| High | 27 contract choices remain unresolved; the replay proof is skipped and has no real-store fixture | Produce and review a concrete contract decision package; obtain the user's approval | In progress |
| High | C, F, G and H have no owned-folder briefs | Add briefs for the recorder spike/fallback, budgets/hand-over, memory and demo/submission before those tracks start | Addressed in planning; four briefs added and documentation-checked |
| High | Whole-track acceptance spans several gates without explicit milestone slices | Use the coordinator's track increments to bound what each gate requires; retain whole-track completion criteria | Addressed in planning by docs/track-increments.md; implementation unverified |
| Medium | constellate init/config generation and app/host/replay composition lack explicit owners | Assign existing requirements to existing projects and the integration coordinator | Addressed in planning by docs/track-increments.md; implementation unverified |
| Medium | A's persistence invariants and B's domain/authorization policy could be duplicated | Specify the policy boundary and contract consequences before implementation | Contract decision package must settle the boundary |
| Medium | E needs reproducible selection of faulty/fixed behavior without making ordinary CI permanently red | Define separate expected-failure demonstration and normal assertions over both modes, with artifact/receipt checks | Required before E starts |
| Medium | Reviews lack a stable Git baseline | Establish a reviewed baseline after contract approval and before worktrees; attach review evidence to exact revisions | Pending |

## Readiness required for the next increment

- Approved contract revision identified.
- Source/test ownership and shared-wiring owner recorded.
- Small in-scope slice, exclusions and upstream inputs stated.
- Runtime composition and failure behavior defined.
- Reproducible checks and required environment identified.
- Correctness/design reviewers receive a stable diff and acceptance evidence.
- Integration replay and remaining risks recorded before acceptance.

## Ran and not run

The reviewer inspected repository documents read only. No build, test, worktree creation,
reference-project execution or code change ran. The coordinator recorded the findings and
their dispositions; pending work remains visible in the execution tracker.
