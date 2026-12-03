# Delivery order and task dependencies

Tracks A-H name ownership boundaries, not eight consecutive phases. The original
[build plan](design/build-plan.md#what-can-run-side-by-side) explicitly allows A, B, D and E
to develop together against approved contracts. The [execution rules](execution-rules.md)
require each delivery phase to pass its exit gate before dependent work starts.

## Desktop frame, Memory Navigator and workspace lifecycle

The 3 December product order is D16 desktop frame, D17 native Memory Navigator,
then D18–D24. D18 opens or switches the workspace. D19 starts an owned session
from a brief, D22 follows it in Timeline, D23 finishes it and D24 archives it.
D20 verifies direct session controls before D21 can verify an opt-in Overseer reply.
[Task contracts and acceptance](tracks/D-workbench-and-lifecycle.md) ·
[Delivery phases](progress.html#delivery-flow)

The existing freeze and submission track keeps its own verified checkpoint scope.

## Accepted memory phase

### 20 November recovery scheduling correction

The Windows/Linux App4 qualifications and both reviews are complete at80d9d3b. Missing native
macOS evidence still blocks full portable B7/H6; the user confirms no Mac runner is available.
It does not invalidate the accepted source or require redoing completed feature phases.

Under the standing delegation and both independent recovery reviews, advance **only A9's reusable
snapshot capability** into the existing qualification phase. Replace its freeze gate with the
accepted Presence gate; retain A5 as its technical predecessor. The bounded
[Store brief](tracks/A-release-snapshot-capability.md) uses isolated authored inputs and the pinned
engine. It does not create H4's final snapshot, freeze a release recording, start H5 packaging or
waive native macOS. H4/H5/H6/H10 and formal freeze/release retain their existing gates.
This is the sole active implementation package; reviews and affected integration follow it.

After bounded A9 and A8 observation acceptance, the independently reviewed
[H11 tooling split](reviews/2026-11-20-replay-kit-plan.md) is selected inside the same qualification
phase. H11 builds a reusable native replay-kit tool and consumes A1/D2/H3/A9 plus accepted
Presence. H5 final frozen packages keep their freeze gate and additionally depend on H11.
H4/H6/H10/formal freeze/release and all native platform requirements remain unchanged. This
advances tooling capability, not final artifacts or a dependent phase; original Windows298/1
and unavailable native macOS remain required/open.

The bounded budgets/hand-over phase is accepted and pushed at95e3c08. Both final D7 audits,
current full App445, clean solution build/authored replay and423 stable pins pass. Earlier
unproved setup failures and Copilot/portable/native/manual/release obligations remain explicit.
Same-store memory is now accepted on bounded Windows/headless scope. [G1/G2 foundation](tracks/G-memory-foundation.md)
is accepted after47 tests/build/replay, both final audits and bounded actual local retrieval;
the reviewed foundation is pushed at5288ada. Same-store A7 verification is now accepted after
two current Store cases, clean build/replay,433 stable pins and both final independent audits.

```mermaid
flowchart LR
    Accepted[Budget phase accepted:95e3c08] --> Foundation[G1/G2:foundation accepted,47 and actual bge]
    Foundation --> A7[A7:same-store capability accepted]
    A7 --> G3[G3:Host indexing accepted,355/47]
    Foundation --> G3
    G3 --> Search[G4/D8:accepted,462 and actual App source]
    Search --> Exit[Memory phase accepted:two final audits]
    Exit --> Presence[D11 Presence:accepted,481]
```

Remove the artificial G1→G2 serial edge: published-package compatibility and provider admission
are independent parts of the same first foundation package. Both now pass together before dependent
work starts. A7 also passes the all-three-query/removal/rebuild capability gate and is pushed at
2b05add. G3 Host indexing is accepted after focused11, current fullHost355/G47, clean integrated
build/authored replay,436 stable pins and both final audits, pushed at1ad292a. G4/D8 source-backed
App search is accepted after component71/currentfullApp462/build/replay/442pins, seven controlled
frames, one actual App/local-provider question and both final audits. See tracks/D-memory-search.md.
Existing local bge-m3 is verified for two bounded source-selection questions with exact
canonical provenance, unchanged ledger bytes and positive cleanup. This is not general recall
quality. Memory is pushed at6fbca56. D11 Presence is accepted under tracks/D-presence.md after
fullApp481/build/replay/446pins and both final audits. Its bounded supported-reader cards/one-loaded-
workspace scope is explicit; home registry remains a deferred Should. Presence is pushed at20c9b99.
The [readiness inventory](reviews/2026-11-19-release-readiness.md) selects
[H3-A](tracks/H-release-readiness.md), now accepted: safe first-live curation plus an explicit
recorded-origin public replay; currentApp508/build/bothpublicroutes/repeat/455pins/bothfinalaudits.
Split the former combined task into completed H3 first-live and planned H10 fresh frozen-build
recording. H4 and H7 depend on H10. Freeze/scope and release-candidate qualification follows;
B7, native/manual/portable/incident and release checks remain open. The fixed dates do not move.
The concrete [RC1 protocol](tracks/H-release-candidate.md) is reviewed for current Windows then
native Linux qualification without claiming full B7, formal freeze or an available macOS runner.

## Accepted worktree phase

The minimal sub-agent phase is accepted at `aa41780` / `e27271a`. The worktree phase was bounded by
[C11's brief](tracks/C-worktree-sessions.md) and [WT1](contract-decisions-worktrees.md).

```mermaid
flowchart LR
    Accepted[Sub-agent phase accepted] --> C17[C17: reviewed checkout contract]
    C17 --> A10[A10: real-store snapshot persistence]
    C17 --> D13[D13: bands and selection]
    A10 --> B11[B11: trusted roots and Stop notification]
    C17 --> B11
    B11 --> C18[C18: public native helper review]
    B11 --> C19[C19: bounded controller preparation]
    D13 --> C19
    C18 -. API ready for checks .-> C19
    C18 --> C11[C11: actual two-session Stop to read]
    C19 --> C11
    C11 --> Exit[Worktree phase integration and two reviews]
    Exit --> C20[C20: Claude-origin rule read by fresh Codex]
    C14[Accepted C14: owned CLI read] --> C20
    C20 --> Later[Budget and hand-over phase]
```

One home-store owner/Host/lease serves both checkouts. Stop only requests a real rule read;
notification alone cannot create a delivery or clear stale state. C17, A10 and D13 are accepted;
B11 is also accepted after current55-case integration and both reviews. C18 is accepted after
current fullHooks251 and both reviews. C19 V3 compilation/proxy/zero-model preparation is accepted.
C11 actual two-root R1→R2 delivery passes with stale2→1→0 and positive cleanup, followed by current
App120 checks/four labelled headless renders and both final phase reviews. See the
[final evidence](reviews/2026-11-18-worktree-native-qualification.md). The shared exit gate is
verified. The accepted second-harness and budget phases follow below as historical evidence.

## Accepted second-harness phase

[C20](tracks/C-second-harness.md) reuses the accepted ordinary-model Codex read adapter and
supported published-mind import. It proves a fresh native Codex read of the rule exported by
the accepted Claude story, plus truthful current App delivery. Original history stays separate;
no presentation replay gains operational authority. Both source/evidence reviews passed before
actual execution. The retained V1 command is unconfirmed at its extra bridge-sidecar gate; both
final audits accept the exact native read and observed physical closure under
[C20-N1](reviews/2026-11-18-codex-shared-mind.md). Unknown graceful acknowledgement/counters
stay unknown. A verified cold-store copy supplies actual App state at sequence3 without altering
original data or replay authority. D14's caption hit repair, current64 checks/build/replay and
85 actual-input App assertions/four inspected renders pass both final phase audits. This bounded
phase is verified; no further model run is needed. The subsequent budget phase is also accepted.

C12 retains broader attachment and Copilot capture requirements; C7's original quota failure
does not block this minimum second-harness outcome. This is the17November harness-order amendment
applied to the build plan's tools-level Codex scope, not a claim that C7/C9/C12 are complete.
These narrower acceptances preserve the remaining Copilot attachment/release work.

### Accepted budget phase sequence

Both allowance readers have since passed their final source/integration/native gates. Split
the original F5 so completed reader work does not hide the remaining UI and manual-entry work:

```mermaid
flowchart LR
    C20[Accepted second harness] --> F5[F5: qualified allowance readers — done]
    F5 --> D15[D15: allowance windows and reported resets]
    D15 --> F9[F9: manual Claude balances on Relate]
    F9 --> B9[B9: authorized hand-over plumbing]
    B9 --> C21[C21: task-only Claude recipient]
    B9 --> F6[F6: pure recommendation policy]
    C21 --> F6
    C21 --> D7[D7: sheet and owned Start action]
    F6 --> D7
    D7 --> Exit[Integration and both phase reviews]
    Exit --> Memory[Same-store memory phase]
```

F5, D15 and F9 are accepted; F9 is committed/pushed at c6924ad with integrated71 App
checks, build/authored replay and both final audits. Subsequent
[B9/F6/D7 hand-over](tracks/B-user-started-handover.md) is also accepted within its bounded scope.
HO1 is accepted after385 contract cases and both audits.
B9's Git/Host/Store foundation is now accepted with42 Store/Git and104 Host cases, both final
audits, clean solution build and authored no-UI replay. C21's separate task-only recipient is also
accepted with both final audits, current Recorder 167 / Host 140, build/replay and one actual
receipt qualification from a controlled donor. F6's pure recommendation policy is also accepted
with full Budget 246, both final audits and integrated build/replay. D7's sheet/action then passes
both final audits, current full App445/build/authored replay and423 stable pins at95e3c08.
The bounded budget phase exit is verified. This sequencing has an explicit C21→F6
edge. F6 supplies policy for D7 and never performs an
automatic transfer. F9 preserves the entered count's basis/date and the host-only
Relate writer; it is not an implicit reset action. Optional Codex reset spending
remains F7 with its original cut priority. C7/F8 and portable/native/manual/release obligations
remain open. Memory is now active; Presence waits for the memory phase exit.

## Why A can still have open work

A1-A5 supply the core store used by the recorded loop; A8 supplies bounded diagnostics.
A6 verifies persistence/recovery using actual sessions, approvals and captured checks from
B, C, D and E. A7 verifies later same-store memory integration with G. A9 supplies the
release snapshot capability for H. None of those later acceptances means the core store is
missing. Requiring all of A before starting B would make its cross-track verification impossible.

The same distinction applies to every track: verified components, current-phase acceptance,
and whole-track completion are separate claims. D3's ledger Memory view is also distinct from
G's later retrieval/indexing layer.

## Selection history and standing rules

The LIVE gate passed on18 November with the actual four-session Claude cohort and both final
reviews. The sole next phase is C10 capture plus **D12 observed sub-agent presentation**, governed
by [SG1/SG2](contract-decisions-subagents.md). D7 is budget/hand-over and stays later. C10's
technical capture precedes D12 consumption; their joint acceptance closes the sub-agents gate.
The accepted technical capture is now C10; add explicit **C16 native fixed-child qualification**
beside D12. Both depend on accepted C10 and both gate the sub-agents phase exit. D12 consumes
the already-reviewed applied-event grammar, so its headless implementation can proceed while
C16 qualifies the provider's actual hook shapes. Neither depends on the other's implementation.
This is parallel work within one phase; the worktree addition still waits for their joint gate.
Shared Store/Host work is part of that same phase, not another addition. A small Claude-only
C9 hook adapter does not close all of C9. Other additions remain behind this phase's exit gate.

The user's 17 November replan changes the first live harness to Claude Code, with a small
standard-model Codex qualification in the same phase. GitHub Actions is optional runner
infrastructure; required checks may run locally or on other available environments. See the
[reviewed bounded package](tracks/C-standard-cli-qualification.md). C14 is isolated Mind-read
qualification; C15 capture/controller implementation waits for C14, B10 and D5 acceptance. The
[explicit Windows-first refinement](reviews/2026-11-17-windows-first-checkpoint.md) keeps full
portable B7 open before release, instead of coupling every Windows live increment to it. Copilot
capture C7 and its independent gauge comparison F8 remain later requirements and preserve their
original failures, without blocking the first-Claude story. No dates or core loop steps move.

Finish one usable delivery phase before starting its successor. Within that phase, select the
smallest package that removes the next obstacle to demonstrating the complete loop. Its owner
implements it, two independent reviewers check correctness and design, and the coordinator
integrates and verifies it. A finished component does not close an unfinished live demonstration.

Think of a track as a team or component owner, and a phase as a usable product outcome. The
completion rule applies to the phase: we finish and review the recorded loop before accepting
the live loop, then finish each ordered addition before starting its successor. It does not
require every future responsibility of the Store owner to be complete before Host work begins.

Review labels apply to the named, frozen increment only. A closed review means that increment's
findings have dispositions; it does not mean the track has no unfinished or uncertain work.
No whole track is currently accepted. Blocked tasks must retain a reason, an unblock condition
and evidence; planned tasks instead explain their predecessors and delivery phase.

| Open work | Why it belongs later | What releases it |
|---|---|---|
| A6: live persistence/recovery | Needs actual captured sessions, file versions and checks | C15's actual Claude source evidence, then the joint live run |
| A7: same-store memory | Tests the memory integration, not the core ledger alone | The ordered memory phase and G1/G2 |
| B8 / C8 / D6 / E6 | Different checks on the same real checkpoint story | C14 and B10, then C15 capture and the four-session Claude run |
| B7: full portable startup/reopen | Current native platform proof and retained incident disposition | B10 functional Windows evidence, then portable release verification before H6 |
| C10-C12 | Add orchestration, worktrees and another harness | Each previous delivery phase passes first |
| A9 capability | Verify the reusable pinned-engine snapshot route inside qualification | A5 and accepted Presence; explicit20November recovery amendment |
| H4-H8 final artifacts | Turn the frozen product into a reproducible release | Feature freeze and the release prerequisites |

Keep one active implementation package. C14 advances the current phase using installed,
logged-in standard-model CLIs and existing accepted Host/Relate/stdio transport. Its isolated
test-store reads do not qualify B7 or close the live gate. The full C15 workflow remains behind
B10's evidence-based acceptance. Preserve full B7's Windows counterexample and missing platform proof;
do not treat replacement of Actions as a source repair. C7's original quota rejection also stays
visible; no unchanged rejected Copilot request is retried.

An accepted component is reopened when a real counterexample contradicts its acceptance.
A4's export-integrity repair is an example: it stayed inside the live phase and had to pass its
own reviews and integration before dependent B7 work advanced. Current acceptance evidence
belongs in the execution tracker; earlier failures remain historical. Milestone counts may
decrease when a required defect is found.

## Delivery graph

```mermaid
flowchart TD
    Contracts[Approved contracts] --> Recorded[Recorded loop: A/B/D/E/H core]
    Recorded --> Backend[H9: integrated backend acceptance]
    Backend --> UI[D10: public live workflow]
    Backend --> Gauge[F3/F4: observed Copilot gauge]
    Gauge --> Comparison[F8: later Copilot account-display comparison]
    Backend --> CLI[C14: small Claude and Codex Mind-read qualification]
    Backend --> Init[B10: Windows usable startup and stable reopen]
    Init --> Live
    CLI --> Actual[C15: reviewed capture/controller and one actual writer]
    Init --> Actual
    Init --> Portable[B7: full portable acceptance and incident disposition]
    UI --> Actual
    Actual --> Cohort[A6/B8/C8/D6/E6: actual four-session evidence]
    Cohort --> Live[Live gate: 27 November]
    Comparison --> Claim[Verified Copilot account-match claim]
    Live --> Runs[C10: sub-agents and runs]
    Runs --> Worktrees[C11: parallel worktrees]
    Worktrees --> Second[C20: Codex reads a Claude-origin rule]
    CLI --> Second
    Worktrees --> Copilot[C7: later Copilot source capture / quota blocked]
    Second --> Harness[C12: broader Codex and Copilot attachment / later]
    Copilot --> Harness
    Second --> Handover[F5/F6/B9: budgets and hand-over]
    Handover --> Memory[G/A7/D8: same-store memory]
    Memory --> Presence[D11: Presence]
    Presence --> Snapshot[A9: reusable snapshot capability in qualification]
    Snapshot --> Kit[H11: reusable self-contained replay-kit tooling]
    Presence --> Kit
    Presence --> Freeze[Freeze: 4 December]
    Snapshot --> Release[H: final snapshot, packages, clean-user replay, submission]
    Kit --> Release
    Freeze --> Release
    Portable --> Release
    Harness --> Release
```

These arrows express delivery policy. Within a phase, direct technical predecessors determine
which components can be worked on safely. Same-run acceptance tasks consume one actual evidence
set; they do not require one another's whole-task completion in a circular order. For example,
B6/C6, A6/B8/C8/D6/E6 and G4/D8 are joint verification cohorts.

C15 is the technical predecessor of the actual live cohort. It requires reviewed recorder/App
integration, controlled four-role coverage, integrated checks/authored replay and one actual
bounded writer with exact source receipt/closure proof and Root byte inspection, stopping before
generated-source execution. Synthetic qualification cannot prove story Chat1's initial-assumption
step. Then A6/B8/C8/D6/E6 run as one package in the same live phase: genuine human approval,
23-to-24 recovery, control isolation, stale query, exact-word provenance and saved actual recording
remain mandatory. H3 consumes first-live recording evidence and retains its later frozen-recording
obligation. C15 completion alone cannot close LIVE or unlock additions; only the accepted complete
cohort can. No whole-track, all-harness, portable B7 or native/manual claim follows from C15.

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

C7 remains blocked for the later Copilot attachment after bounded source-route qualification. Both the earlier default-route rejection
and the separately reviewed fixed-route attempt are retained. The latter prepares four contexts
but receives HTTP402/QuotaExceeded before model Mind calls or source capture. It is terminal
with original operations and owned closure settled. This does not prove every model unavailable;
catalogue metadata alone does not prove an alternative admitted. Resume only after a changed,
supported availability condition and a newly reviewed bounded run; no unchanged retry, automatic
model fallback or billing/account change follows. See
[availability](reviews/2026-11-16-copilot-model-availability.md) and
[the bounded audit](reviews/2026-11-16-copilot-route-qualification.md).
F8 is blocked because independent supported same-account/window display evidence is unavailable.
The implemented gauge and actual App acquisition are verified; comparison is still required.
C4 is deferred: the uncertain external Agent Host route was superseded by an owned SDK route.
Its uncertain ownership is retained honestly, but no active SDK task depends on it or retries it.

Readiness combines three independent checks: unfinished direct predecessors, an unpassed phase
gate, and an external blocker. Absence of a blocker never marks a task complete or starts it
automatically. The task map is planning/readiness information, not a scheduler or a runtime trace.

## B7 checkpoints and status ownership

The [execution tracker current checkpoint](execution-plan.md#current-checkpoint) records current
integration evidence. The [dashboard](progress.html), generated from progress-data.json, records
current task/review/blocker states. This dependency map defines order and scope; it does not
duplicate changing commit IDs, test totals or candidate statuses here. Detailed results belong
in the linked review reports. Neither isolated test totals nor prerequisite CI alone closes B7.

B7 startup spans A/B/D. Its Store publisher can proceed independently of App correction work
once its Core/Host prerequisites pass. Compatible runtime and callers must be integrated
together; schema changes alone do not establish a working application.

| Checkpoint | Required exit evidence |
|---|---|
| Source loading, reconciliation and migration | Review and verify Core/Host/App, then integrate the compatible schema/Core/Host/App and verify the integrated result |
| Source-bound publication | Implement/review dirty-vault protection and durable per-source retry/recovery; independent of App corrections after its Core prerequisites |
| File-edit composer approval | After runtime and publication prerequisites, prove real candidate identity, exact human words and approval/publication semantics |
| Stable reopen and fresh sessions | Prove all twelve R8 cases and usable Windows journeys, then accept B10 from current integrated Windows/review/replay evidence |
| Full portable startup/reopen | B7 remains open after B10; require current native OS proof and an explicit incident disposition before H6 release acceptance |

Only work with passed direct prerequisites is eligible. C14 can advance while B7, later Copilot
C7 or F8 inputs remain open. C15 waits for C14, B10 and D5. The first-Claude live story still requires
actual captured source and genuine human approval; no later addition starts merely because a
read qualification or B10 passes. F8 is required for a Copilot account-match claim, not a Claude
story. Keep unsupported usage facts labelled not reported rather than fabricating them.

The plan benefits from clearer checkpoints inside this package, rather than alphabetic whole-track
completion. Keep one implementation package active; review and integrate each working increment,
then accept the complete phase only when its end-to-end evidence exists. Required recovery and
provenance behavior stay in scope; optional additions stay behind the live gate.

### Earlier implementation chronology

The following entries retain evidence of earlier transitions, including failures subsequently
resolved. They are not current waiting conditions; the linked current checkpoint takes precedence.

The current work package is B7, not a move to the next delivery phase. Configuration/fixture
source has both reviews closed and CI43972294710 atbe3c6b1 verifies1,373/0/0 on each OS.
Actual owner-identity Root init is byte-idempotent and its generated contents pass both reviews,
but this exercise exposes a separate Windows inherited-permission regression. Source repairf308771
now closes both reviews with52 affected/136 Host green. A separately reviewed, fixed-file refresh
restores actual Root readability and current parent inheritance without changing any managed
bytes. Root integrates atcb91c73; original77427 passes1,380/0/0 across all11 suites, replay74357
passes with owned-child absence and corrected actual init preserves all hashes/access. Reviewed
checkpoint7c539ed CI ends macOS/Linux1,380/0/0 each but Windows1,368passed/12failed, all Host
displaced-ACL comparisons before later-save callbacks. A bounded runtime/source diagnosis is
active; all-platform acceptance stays before `.mind` restoration/stable App startup.
Both reviews close diagnostic-onlyfc4ec1c and the early Windows CI prerequisite. Root merge54f1735
preserves the exact two-path candidate; owner-context affected build0 warnings/errors and the
exact diagnostic command6/0/0 pass. Production is unchanged; changed-source runner evidence is next.
Reviewed1999878 is pushed; original diagnostic CI43984561184 attempt1 is live on all3 platforms
with dashboard freshness passed. Keep those original jobs; no new test/platform result is claimed.
Windows133709255160 subsequently ends diagnostic5/1/0, with the full suite skipped. The displaced
descriptor has matching3 entry types/identities/masks/other payload but inherited count3 to1;
ordered flags differ. Owner reproduces this bounded transition before changing production,
with correctness/design advice. Exact other flag bits and mechanism are unreported; no blanket
normalization or actual Root ACL reset is justified. Unix full jobs remain original and live.
Original macOS133709255117 then completes11suites1,386/0/0 plus build/freshness; Linux remains
live. Windows platform-specific diagnostic bodies do not execute on macOS.
Linux133709254644 subsequently completes11suites1,386/0/0 plus build/freshness. All original
diagnostic CI jobs are terminal. Controlled local legacy fixtures keep displaced metadata exact
and expose a distinct final-descriptor symptom; they do not yet reproduce server3-to1.
The final-setter-only correction8db0736 now closes both source reviews and Root merge1980233
passes1,411/0/0 across11 suites. Authored replay81814 exits0 with21events, expected stale/trace
facts, no UI and exactchild56912 absent. Strict prepublication/recheck/backup checks remain.
Reviewed changed-source CI is next for exact serverflag differences; full B7 stays open.
Reviewed2d4a530 is now pushed; original CI43987928758 attempt1 is live on all3 OS. Preserve
Windows133720794538, macOS133720794365 and Linux133720794153; no new platform result yet.
Windows then ends targeted30/1/0 with fullsuite skipped: default backup loses exactly2 inherited
markers, no gains/otherflag changes, all ordered entries and controls equal. Final-setter native
regression passes. Owner/advisors implement only a bounded displaced-loss policy, retaining
strict preflight and separate final verification; late inherited-only ambiguity stays documented.
Original Unix full jobs remain live; no corrected Windows/full B7 acceptance yet.
Both Unix jobs later complete: macOS133720794365/Linux133720794153 each11suites1,411/0/0,
Host167 and build/freshness. All original43987928758 jobs are terminal. Owner has one controlled
descriptor-policy RED for the measured loss; corrected runner/full B7 acceptance remains pending.
Candidate eeee852 then passes27 policy/109 affected/194 Host, closes both final source reviews,
and is integrated byte-identically at a351b28. Original full solution91920 is live; retain it.
Replay and actual changed-source Windows acceptance remain separate from source review.
Original91920 then completes11suites1,438/0/0, Host194. Authored replay32214 passes21committed/
Applied events/expected stale+trace facts/noUI, exactchild68468 absent. Reviewed push/new runner
acceptance is next; full B7 restoration/stable reopen still follows configuration acceptance.
Reviewed d5ea0c3 is now pushed; original CI43990552428 attempt1 is live on all3 platforms.
Preserve Windows133729699668/macOS133729699643/Linux133729699223. Actual corrected platform
acceptance remains pending; no later B7 restore/reopen stage starts before that acceptance.
Original CI43990552428 at d5ea0c3 now completes success: Root decodes all3 OS11suites1,438/0/0,
Host194/build/freshness, plus Windows prerequisite58/0/0. Configuration slice acceptance is closed.
The next B7 stage is now eligible: Root-reviewed trusted-local .mind import/reconciliation contract,
then A implementation and D/Root stable home store/workspace reopening. Full B7/live gate stay open.
Root's concrete [R1–R8 supplement](contract-decisions-mind-restore.md) is now in independent
correctness/design review before executable contract changes or A implementation. Its scope
includes the source-bound export baseline and sessionless file-candidate/composer gaps found
in the read-only source audit. Current phase remains live; no later addition is started.
That policy and the typed lifecycle/data contract now close both independent reviews, including
truthful nullable baseline absence. Root fdef978 passes1,446/0/0 and authored replay10131 with
all21committed/Applied/expectedtrace/ownedcleanup. Reviewed5f71a04 is pushed; original CI43997158656
is live on Windows133751924703/macOS133751924405/Linux133751924730. Typed contract platform
acceptance remains before downstream use. Schema2/reconciliation/composer/reopen are still required.
Typed contract acceptance now closes: original43997158656 at5f71a04 completes success with
eachOS11suites1,446/0/0/build/freshness and Windows58/0/0. A's Store implementation is eligible
within B7; protected schema2/contract and shared startup/composer changes stay Root-coordinated.
One active package remains B7, and full live-phase acceptance is still open.
The dashboard now explicitly gives full B7 its already-verified A1/A5 core-store predecessors
and names A's current lifecycle work in track A's summary/review scope. That does not mark A6
actual-live evidence done or add another active package. Source factory/runtime implementation
is still unreviewed in the Store worktree; main retains its accepted schema1 behavior.
The first sandbox Git ownership decline was a separate identity restriction. No global trust
change, broad grant, recursive reset or historical-ACL reconstruction is used. See the
[current permission review](reviews/2026-11-17-inherited-permissions.md) and
[earlier initialization evidence](reviews/2026-11-16-workspace-initialization.md). Later phases,
C7 quota and F8 reference blockers remain unchanged.

One implementation package is active at a time, with coordinator integration and independent
correctness/design reviews. Independent eligible work inside that phase can run in parallel;
builds sharing outputs are serialized. Public application UI work waits for backend acceptance.
User-requested documentation/dashboard work does not start that public UI work package.

The user's sequencing concern is valid: a track-first dashboard obscures this delivery order.
Use the phase chain to answer “where are we?”, the selected task's predecessor graph to answer
“what must happen first?”, and the open-work cards to answer “why is this waiting?”. A component's
closed reviews cover that increment only. They do not say that every future task in its track
has been reviewed, or that the whole track is accepted. Milestone counts are not a product-completion
percentage. The recorded phase is verified; the live phase is still the active delivery commitment.

The dashboard now separates previously mixed milestones without adding product scope:

| Existing milestone | Refined scope | Separate milestone |
|---|---|---|
| A7 | Same-store memory integration | A9: release snapshot capability |
| D5 | Verified backend ownership/workflow APIs | D10: accepted controlled public workflow UI |
| D8 | Ask-the-mind search | D11: Presence, last ordered addition |
| Backend exit inside D5 notes | Explicit integrated acceptance | H9: reviews, full tests, platforms and replay |

There are87 tracked milestones; their counts are not estimates of effort. The structured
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

## 25 November: finite native UI / UX gate

D9 now follows H15's real joint workflow and precedes H10's fresh frozen recording. It uses
the already-verified presence phase as eligibility, removing the stale pre-authorization UI
reason. No new milestone is added: current count76/91. The scored gate is≥85/100, every
category≥3/4, all hard gates and actual user review. R0 baseline plus at most two fix rounds;
92is a stretch target only. See acceptance/ui-ux-gate.md. No native UI score or acceptance is
claimed. Broader platform/human/rights/freeze/release requirements remain separate.
