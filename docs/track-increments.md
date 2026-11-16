# Track increments and shared ownership

16 November 2026. Coordinator's execution detail for the existing [build plan](design/build-plan.md).
These slices do not approve the contracts, add product scope, move dates or replace whole-track
acceptance. Follow [execution-rules.md](execution-rules.md).

## Gate slices

| Track | Gate 1: recorded loop, 20 November | Gate 2: live Copilot loop, 27 November | Before freeze, 4 December / submission, 10 December |
|---|---|---|---|
| A | Real Relate lifecycle/schema; approved operations/queries; raw-event replay and seed parity; approved-rule Markdown export | Support real-session persistence and actual approval/recovery paths | Approved later topology only; snapshot/export and cross-platform runtime integration |
| B | Pure proposal/approval policy, test double, MCP/HTTP and scripted eight-step loop; then real A integration | Real session bindings, composer approval and tools through the live loop | AM-shaped calls only as verified; approved hand-over plumbing; no agent approval path |
| C | Half-day Agent Host spike; evidence and yes/no by 19 November; preserve hooks/tools as the floor | Capture one real Copilot chat, turns/calls/stops/files and save the first complete recording | Add sub-agents, worktrees and second harness only in the build plan's order |
| D | Frame and the three current Workspace now states on authored events; replay read only | Timeline, Memory, Inspector, attention lane and composer through the live loop | Approved runs/bands/harness additions, then Presence; current mockups and honest missing values |
| E | Selectable faulty/fixed importer behavior, recovery assertions, exporter control and both check receipts | AgentEval behavior assertions: rule received before editing and exporter unchanged | Preserve reproducible checks and observed artifact identities for final recording |
| F | No budget or hand-over feature required for Gate 1 | Copilot quota reader and observed gauge; measure against Copilot's own output | Later readers, hearts and user-started hand-over in the approved order and cut scope |
| G | No implementation required | No implementation required | Same-store turn index and recall after earlier Gate 2 additions; cut in the documented order if necessary |
| H | Authored replay input and recorded-loop run instructions/evidence | Save the first working live story; keep a no-key replay available | After freeze: self-contained builds, pinned/checksummed binaries, inspectable snapshot, clean-machine replay, video and submission assets |

Each implementation brief must break its active slice into steps with inputs, expected outputs,
failure cases and commands. Future features are not prerequisites for an earlier gate. Conversely,
passing an earlier slice does not mean the whole track is done. Record skipped/cut scope explicitly.

## Shared tasks assigned to existing owners

| Existing requirement | Source / ownership | Boundary and acceptance |
|---|---|---|
| constellate init and non-destructive configuration generation | B in Constellate.Mind.Host; C supplies harness adapter/config requirements; coordinator owns checked-in shared wiring | Generate the design's mind/tool/hook configuration, preserve unrelated existing entries and find the home checkout; never overwrite user configuration blindly |
| App with in-process mind host | D owns the App entry point/lifetime; B exposes host startup/shutdown; A owns Relate child lifetime; coordinator integrates references/configuration | One application lifetime starts the required services, waits for readiness and shuts them down without orphan processes |
| No-key replay composition | H owns demo inputs, packaging and commands; D owns replay-mode application behavior; A/B supply deterministic replay through approved boundaries | A fresh user runs one documented command; composer/acts are disabled in replay; data remains inspectable |
| Domain policy versus persistence invariants | B/Mind owns pure proposal/approval policy; B/Host owns caller authorization; A owns atomic persistence invariants | Do not duplicate the policy in the test double and real store; guard invariants transactionally; approve any contract consequence first |
| R1 failure demonstration with green ordinary CI | E owns fixture behavior and recovery tests; coordinator wires ordinary CI | Ordinary tests assert both the expected R1 loss and R2 recovery. A separate demonstration command exposes the expected nonzero R1 check result and the passing R2 result. Record both actual commands/results and exact artifact/check receipts when implemented |
| Daily integration, root build/CI wiring and final README session | Coordinator; track owners supply exact runnable commands and evidence | Integrate reviewed changes against a stable baseline; run the integrated replay once it exists; only the end-of-day session updates README |

This assigns implementation ownership to requirements already stated in application.md and the
build plan. It creates no new source project, contract, database or architectural layer.

## Before each track starts

The coordinator verifies: approved contract revision, owned source/test folders, active milestone
slice, explicit exclusions, upstream dependencies, runtime composition, expected failure behavior,
verification commands/environment, and reviewer assignments. Complete C/F/G/H briefs before their
respective tracks start. The embedding-provider decision is delegated to the coordinator; record
the selected source, availability and verification when G begins. Read build-authority.md for the
standing authority to amend contracts and replan without repeated user questions.
