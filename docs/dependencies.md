# Delivery order and task dependencies

Tracks A-H name ownership boundaries, not eight consecutive phases. The original
[build plan](design/build-plan.md#what-can-run-side-by-side) explicitly allows A, B, D and E
to develop together against approved contracts. The [execution rules](execution-rules.md)
require each delivery phase to pass its exit gate before dependent work starts.

## Why A can still have open work

A1-A5 supply the core store used by the recorded loop; A8 supplies bounded diagnostics.
A6 verifies persistence/recovery using actual sessions, approvals and captured checks from
B, C, D and E. A7 verifies later same-store memory integration with G. A9 supplies the
release snapshot capability for H. None of those later acceptances means the core store is
missing. Requiring all of A before starting B would make its cross-track verification impossible.

The same distinction applies to every track: verified components, current-phase acceptance,
and whole-track completion are separate claims. D3's ledger Memory view is also distinct from
G's later retrieval/indexing layer.

## How work is selected

Finish one usable delivery phase before starting its successor. Within that phase, select the
smallest package that removes the next obstacle to demonstrating the complete loop. Its owner
implements it, two independent reviewers check correctness and design, and the coordinator
integrates and verifies it. A finished component does not close an unfinished live demonstration.

| Open work | Why it belongs later | What releases it |
|---|---|---|
| A6: live persistence/recovery | Needs actual captured sessions, file versions and checks | C7's live source evidence, then the joint live run |
| A7: same-store memory | Tests the memory integration, not the core ledger alone | The ordered memory phase and G1/G2 |
| B8 / C8 / D6 / E6 | Different checks on the same real checkpoint story | Actual source generation, followed by the four-chat run |
| C10-C12 | Add orchestration, worktrees and another harness | Each previous delivery phase passes first |
| A9 / H4-H8 | Turn the frozen product into a reproducible release | Feature freeze and the release prerequisites |

Parallelization is a permitted implementation technique inside the active package; it is not
the reason for starting later features. Do not keep unrelated features active to make every
track appear busy. The complete live story remains the phase priority. Its bounded source
experiment has ended in provider quota rejection; B7 initialization is now the single active
eligible package within this same phase. Preserve failed evidence and do not repeat an unchanged
rejected request. The required independent gauge comparison remains separately open.

C7 is task-blocked by the observed quota rejection. Its blocker clears only with actual source/
capture evidence under changed supported availability, not a catalogue entry or a green test.
B7 has verified B5/C2/C13 predecessors and the passed backend gate; it does not depend on C7.
Working on B7 therefore advances this phase without starting a later addition or hiding C7.

## Delivery graph

```mermaid
flowchart TD
    Contracts[Approved contracts] --> Recorded[Recorded loop: A/B/D/E/H core]
    Recorded --> Backend[H9: integrated backend acceptance]
    Backend --> UI[D10: public live workflow]
    Backend --> Gauge[F3/F4: observed Copilot gauge]
    Gauge --> Comparison[F8: independent account-display comparison]
    Backend --> Actual[Actual Copilot source and four-chat run]
    Backend --> Init[B7: safe initialization and stable reopen]
    Init --> Live
    Quota[C7: source-route qualification] --> Actual
    UI --> Actual
    Actual --> Cohort[A6/B8/C7/C8/D6/E6: joint live evidence]
    Cohort --> Live[Live gate: 27 November]
    Comparison --> Live
    Live --> Runs[C10: sub-agents and runs]
    Runs --> Worktrees[C11: parallel worktrees]
    Worktrees --> Harness[C12: second harness]
    Harness --> Handover[F5/F6/B9: budgets and hand-over]
    Handover --> Memory[G/A7/D8: same-store memory]
    Memory --> Presence[D11: Presence]
    Presence --> Freeze[Freeze: 4 December]
    Freeze --> Release[A9/H: snapshot, packages, clean-user replay, submission]
```

These arrows express delivery policy. Within a phase, direct technical predecessors determine
which components can be worked on safely. Same-run acceptance tasks consume one actual evidence
set; they do not require one another's whole-task completion in a circular order. For example,
B6/C6, A6/B8/C8/D6/E6 and G4/D8 are joint verification cohorts.

Fixed gates do not move. Optional additions can advance only when verified or explicitly cut
under the documented cut order. A cut is recorded as such; it is never counted as shipped work.
H3 retains both first-live and frozen-recording obligations; saving the first run does not finish
all release curation. The optional reset action does not block the memory stage.

## Reading the dashboard

The [offline dashboard](progress.html) shows the phase chain and lets you select any task to
see its direct predecessors and successors. Each task also shows its required phase gate.

- **Verified:** evidence supports that milestone's scope. Whole-track acceptance is separate.
- **In progress / review:** active work or a concrete candidate being reviewed.
- **Planned:** future phase or prerequisites, or ready but not yet scheduled.
- **Blocked:** a concrete missing input, with a reason, unblock condition and evidence.
- **Deferred:** an explicit policy/scope choice or superseded route, not an active critical-path blocker.

C7 is blocked after bounded source-route qualification. Its original default-routed request returned
HTTP402 / QuotaExceeded before MCP/source; that route's rejection remains recorded. The selected
model and billing regime were unreported, and quota/catalogue metadata proves neither all-model
rejection nor an admitted alternative. A concrete materially configured standard-route experiment
must be reviewed before release; no inference is authorized merely by a catalogue list. The
single candidate metadata read finds Enabled policy and unreported optional tool capability.
The fixed opt-in/readback code passes all platform checks. One separately reviewed actual attempt
then prepares four contexts but receives HTTP402/QuotaExceeded before model Mind calls or source.
It is terminal with original operations/owned closure settled; no retry or new candidate follows. See
[availability](reviews/2026-11-16-copilot-model-availability.md) and
[the bounded audit](reviews/2026-11-16-copilot-route-qualification.md).
F8 is blocked because independent supported same-account/window display evidence is unavailable.
The implemented gauge and actual App acquisition are verified; comparison is still required.
C4 is deferred: the uncertain external Agent Host route was superseded by an owned SDK route.
Its uncertain ownership is retained honestly, but no active SDK task depends on it or retries it.

Readiness combines three independent checks: unfinished direct predecessors, an unpassed phase
gate, and an external blocker. Absence of a blocker never marks a task complete or starts it
automatically. The task map is planning/readiness information, not a scheduler or a runtime trace.

## Current work and small plan refinements

The current work package is B7, not a move to the next delivery phase. Candidate8b1f170 has
39 focused and123 full Host checks passing on Windows. Both reviews close the four original
findings; correctness identifies one new required High Unix publication/permission issue.
Repair678c6c8 closes both source rechecks with Windows44 focused/128 full checks
passing (including five Unix-only bodies which return on Windows). Actual Linux/macOS execution
and full integrated/replay acceptance remain required. Root merges the seven reviewed paths
atf69f18e; original51426 finishes1,372/0/0 across all11 Windows suites. Authored replay70419
passes with exact child absence confirmed. Reviewed checkpoint22fe679 is pushed, and original
CI43970364442 verifies Linux1,372/0/0, including actual native exchange/mode cases, but fails21
macOS Host path-guard cases; its original Windows job also finishes1,372/0/0. A bounded fixture-only path repair
closes both reviews ate9c2388 with Windows45 focused/129 full Host green after genuine RED1.
Production/ABI stays identical; Root merges at69bbe46 and affected Host original11526 passes
129/0/0. Corrected checkpointbe3c6b1 is pushed; original CI43972294710 verifies macOS/Linux1,373/0/0
each, including actual native/fixture cases. Only original Windows remains live; prior failures are
retained and all-platform acceptance remains pending. See the
[initialization review](reviews/2026-11-16-workspace-initialization.md). The dashboard shows this
current review state rather than the older accepted bridge increment's review badge.

One implementation package is active at a time, with coordinator integration and independent
correctness/design reviews. Independent eligible work inside that phase can run in parallel;
builds sharing outputs are serialized. Public application UI work waits for backend acceptance.
User-requested documentation/dashboard work does not start that public UI work package.

The dashboard now separates previously mixed milestones without adding product scope:

| Existing milestone | Refined scope | Separate milestone |
|---|---|---|
| A7 | Same-store memory integration | A9: release snapshot capability |
| D5 | Verified backend ownership/workflow APIs | D10: accepted controlled public workflow UI |
| D8 | Ask-the-mind search | D11: Presence, last ordered addition |
| Backend exit inside D5 notes | Explicit integrated acceptance | H9: reviews, full tests, platforms and replay |

There are69 tracked milestones; their counts are not estimates of effort. The structured
predecessors and blocker fields live in progress-data.json. The generator rejects invalid IDs,
unknown/self/duplicate predecessors, dependency cycles, unknown phase gates and blocked tasks
without a reason, unblock condition and evidence. Keep this map current with each material
implementation or replanning decision.


F4 implementation and actual public-App acquisition are verified. F8 retains the original required
independent same-account/window comparison, blocked by unavailable supported reference output.
This changes no product requirement or live gate. C7's default and explicitly configured route
rejections do not prove all-model exhaustion. Its single reviewed fixed-route experiment has
ended, with all observations retained. B7 initialization/configuration audit is now active under
its existing verified dependencies. Account/billing/provider enforcement and every later gate
remain unchanged.
