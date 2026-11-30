# Constellate execution rules

Adopted by the user on 16 November 2026 for the persistent delivery goal.
These rules implement the agreed working process. They preserve [AGENTS.md](../AGENTS.md),
the approved contracts, and [the build plan](design/build-plan.md). Approval of this execution
process was followed by explicit P1-P9 approval and standing autonomous build authority on
16 November 2026; see [the authority record](build-authority.md).

## Goal

> Complete Constellate's approved build plan across tracks A–H, following AGENTS.md and docs/design. Deliver a working checkpoint loop, the approved additional features, and a verified release and submission package. Continue through implementation, testing, review, fixes and integration without requiring routine “continue” prompts. Preserve the fixed gates, contract ownership, folder boundaries and scope-cut order. Declare completion only when the required behavior and deliverables have supporting evidence.

> Proceed autonomously without requiring the user for build decisions. The user approves P1-P9
> and delegates authority to make sensible decisions, amend contracts, change or remove tracks
> and tasks, and replan when needed to finish Constellate. Do not request repeated approvals for
> that delegated work. Record material decisions, reasons, scope changes and verification evidence.
> Preserve the intended product, core checkpoint loop, exact user words, truthful observations,
> engineering reviews and actual delivery constraints. Continue through implementation and fixes.

## 1. Maintain explicit contracts under delegated build authority

The user explicitly approved the [P1-P9 package](contract-decisions-v1.md), resolving the initial
27 OPEN items, and then delegated standing authority for sensible build decisions and contract
amendments. Apply those decisions and proceed with implementation. The grant covers
src/Constellate.Contracts/, demo/seed.cypher and demo/checkpoint-story.events.jsonl when changes
serve this delivery goal. Record each material amendment and its rationale, keep the contracts
consistent, and independently review them before downstream implementation relies on them.
Do not ask the user to reapprove work covered by that delegation. Later user instructions prevail.

## 2. Work in dependency order

Complete the recorded loop first, then the first live harness loop, then the additions in the build
plan. Use one worktree per track. Implementation agents may work independently only within
their assigned source and test folders. The coordinating agent owns shared wiring and
integration, and handles changes that cross track boundaries explicitly.

The user's 17 November direction selects ordinary Claude Code and Codex models instead of
waiting for Copilot quota or GLM setup. Follow the reviewed
[standard CLI qualification](tracks/C-standard-cli-qualification.md): two small Mind-read
qualifications, then the first complete story on Claude Code after C14 and B10 pass. B10 is the
explicit [Windows usable startup checkpoint](reviews/2026-11-17-windows-first-checkpoint.md);
full portable B7 and its incident disposition remain required for release. Keep full
other-harness attachment behind the ordered additions. This changes harness order, not the loop.

Tracks A-H name owners, not alphabetical execution phases. Use the explicit
[delivery/dependency map](dependencies.md) and dashboard predecessors/gates to choose eligible work.
Keep one active implementation package, with integration and two independent reviews; allow
independent work only within that package/phase.

Finish the active delivery phase before starting the next one. Within a phase, independent
tracks may work in parallel, but a dependent work package must not start implementation or
active preparation until its prerequisite gate passes. Future briefs may remain recorded as
planned; they are not active work. A green component suite or merged increment does not close
the phase while required integration tests, reviews, replay or platform checks are failing or
pending. The coordinator records evidence-based acceptance without asking for routine permission.

On16 November the user reinforced this sequencing rule. Public workflow UI preparation and
implementation require the recorded backend exit gate in execution-plan.md to pass first.
Keep current phase status in that tracker. Fix current failures before advancing a dependent
package; do not relabel partial work complete.

The user authorizes implementation agents and separate reviewer agents through this execution
process. Give each a bounded assignment. Reference repositories remain read only: no writes,
builds, executions, copied files or Git-state changes. Use packages rather than external project
paths and maintain docs/reuse.md as AGENTS.md requires.

## 3. Build small, working increments

Each increment implements observable behavior, includes appropriate tests and leaves the
solution buildable. Replace the scaffold smoke tests with meaningful behavioral coverage as
each track develops. Reproduce defects with failing regression tests before fixing them where
practical. Tests must establish requirements or failure behavior rather than mirror the code.

Keep .NET 10, nullable reference types and warnings as errors. Use the frameworks and versions
specified by the design and approved contracts. Keep secrets, transcripts, .relate/ and local
reference paths out of Git. Only the end-of-day integration session edits the root README.

## 4. Apply engineering principles to concrete decisions

| Principle | Working rule |
|---|---|
| KISS and pragmatic programming | Choose the simplest implementation meeting the approved requirement. Add abstractions for a demonstrated need. |
| DRY | Centralize duplicated business rules and stable knowledge. Avoid coupling unrelated code solely because it looks similar. |
| SRP | Keep components cohesive, with one clear responsibility and reason to change. |
| SOLID | Keep interfaces focused, implementations substitutable and dependencies replaceable at real boundaries. |
| Clean Architecture | Keep domain behavior independent of Avalonia, MCP, HTTP and the database driver. Place infrastructure behind approved contracts. |

Follow the repository's existing project boundaries. A design principle alone is insufficient
reason to introduce another layer, interface, service, dependency or framework. Explain material
architectural choices in terms of the behavior or change they support.

The mind host is the only writer of the store. Writes use fixed Cypher and parameters. No model
approves or rewrites the user's rule. Relate is the only database. An in-memory host test double
is test infrastructure, not a second production store.

## 5. Review every completed track in two independent rounds

Assign separate reviewer agents that did not author the implementation, with read-only
assignments and the final diff, approved contracts, acceptance criteria and verification evidence.

1. Correctness review: acceptance criteria, contract conformance, edge cases, failure recovery,
   security, data integrity, regressions and test quality.
2. Design review: responsibilities, duplication, complexity, dependency direction, maintainability
   and unnecessary abstractions, applying DRY, KISS, SRP, SOLID, Clean Architecture and pragmatic judgment.

For each actionable finding, record its severity, location, reproduction or reasoning, disposition
and evidence of the fix. The owner fixes the code; reviewers do not edit it. Have the changed code
reviewed again and rerun the affected checks. Fix critical/high findings and all findings that
violate required behavior, protected contracts or data integrity before track acceptance. Record
any deferred minor findings with their rationale and remaining risk. Cosmetic preferences alone
must not create an unbounded review loop.

A review is complete when findings have evidence-backed dispositions. A claim of “reviewed”
without findings or an explicit scope and no-findings result is insufficient. If an independent
review cannot run, record the missing review and continue other eligible work; do not claim it ran.

### Lean delivery

On 29 November the user explicitly directed leaner processes, tests, development and validation,
and continual reassessment for over-engineering. This strengthens the pragmatic architecture
rule and supersedes unnecessarily elaborate coordination practices.

- Choose the smallest change that delivers the required observable behavior. Before adding a
  layer, option, framework, artifact or process step, establish why existing code or evidence
  cannot do the job. Prefer removing complexity over generalizing a one-off need.
- Test outcomes and credible failure modes, not implementation structure. Use the smallest
  meaningful checks for the risk. Reversible, low-impact edits do not need new tests by default.
  Do not make model prose or exact formatting compliance stand in for protocol correctness;
  distinguish task-data fidelity from wiring and preserve counterexamples.
- Validate facts at their authoritative boundary. Treat unused children of a recognized SDK
  metadata container as bounded opaque decoration when they supply no authority. Preserve
  container/identity limits, private-data boundaries and strict semantic checks; do not turn
  optional metadata labels into repeated compatibility gates.
- Run affected checks once, reuse accepted unchanged evidence, and expand only for a concrete
  failure, changed dependency or required acceptance gate. A full component or solution run
  must answer an actual regression question. Keep full qualification at its recorded gate.
- Keep independent correctness and design reviews, running them concurrently on the same final
  diff and combined verification record. Re-review changed findings; do not create extra rounds
  for unchanged launchers, mechanical hash/path bindings or routine documentation.
- Reuse accepted launch and verification machinery. Prefer one concise binding/result record
  over re-authored packet families, duplicate inventories, repeated hashing and new infrastructure.
  Preserve actual permissions, private-data boundaries, original failures and truthful evidence.
- Batch documentation and dashboard updates at meaningful implementation/test/review/integration
  checkpoints. Routine reads, internal checks and intermediate decisions are not new checkpoints.
  Keep a compact handover; avoid repeatedly rewriting the same state in several places.
- Watch where time goes. After roughly 15 minutes without behavioral progress, reassess scope,
  assumptions and coordination overhead, simplify the next step and report the actual bottleneck.
  Keep work on the current gate; defer dependent work until its prerequisite passes.

Lean delivery does not waive human composer approval, exact input/ownership protections,
recovery/newer-edit safety, known failure preservation or genuine native/release acceptance.
Use the shortest process that still establishes those requirements.
## 6. Verify integration before marking a track complete

Run the track's acceptance tests, relevant solution tests and the checkpoint replay against the
integrated result. Exercise a real Relate binary for persistence behavior. Compare the app by eye
with the current screens above “Earlier set” in the Screens design and record those comparisons.
A successful compilation alone does not establish completion.

GitHub Actions is optional execution infrastructure. While its monthly allowance is exhausted,
run required checks locally or on another available runner, recording exact source, OS,
commands and outcomes. Native execution is required for an OS acceptance claim; cross-compilation
alone is insufficient. Keep required platform acceptance before claiming those platforms shipped.
Preserve and disposition known counterexamples; a local pass does not explain the earlier
hosted Windows initialization refusal. Do not wait for Actions to reset before eligible work.

Integrate daily as the build plan specifies. A day closes only when the recorded story still
replays on the integration branch once the replay exists. Before that, report the missing replay
acceptance explicitly. At each milestone, audit the whole loop across track boundaries, including
the control exporter, exact approval text, stale holders and passing-check provenance.

## 7. Keep durable progress and evidence

Maintain [execution-plan.md](execution-plan.md) with track status, dependencies, review findings,
decisions, exact verification commands/results, remaining work and blockers. Store review reports
under docs/reviews/. Preserve enough state to resume after a context change or interruption.

The user also requires a visual HTML progress record. Maintain [progress-data.json](progress-data.json)
and regenerate [progress.html](progress.html) after every material implementation, test, review,
integration, blocker or plan update, before reporting the new state. Update task outcomes and next
steps from evidence; never infer completion from a commit or a passing scaffold. Run
tools/progress/Update-Progress.ps1 -Stamp and then -Check. The source/review fingerprint and CI check
must reject a stale dashboard. Its browser auto-refresh reads the regenerated local snapshot;
semantic status changes remain the coordinator's responsibility.

Continue to the next eligible task after an increment or track passes its checks. Make routine
implementation and repair decisions autonomously. Fix ordinary failures within the approved
scope rather than stopping at a proposed solution. Every report states what ran, its output and
what was not run. Unknown observations say “not reported”; authored fixtures remain labelled
design data until a real recording replaces them.

### Storage hygiene (owner direction, 26 November)

Before a build package, check actual free capacity on its output, TEMP/TMP, CLI-home and package
cache drives. Prefer short D-side disposable paths and reuse the existing package cache; a new
CLI home must not silently create another full NuGet cache. Required fresh-build/fixture copies
remain valid test inputs, but do not keep duplicate bin/obj trees and unpacked replay kits after
verification and preservation have closed the increment.

Keep one canonical verified evidence set, source/input hashes, reports/TRX, necessary original
trace/state and findings, including failures. Preserve uncommitted source as verified patches and
files before retiring a worktree. Check every local branch tip, ownership, active processes and
reparse points; remove only owned inactive scratch/generated outputs. Delete links themselves,
never their targets. Record exact paths, failures and measured free space. Retire merged disposable
checkouts promptly after preservation. Keep the coordinator, user source, real stores, credentials,
reference repositories and other users' processes protected. Do not prune Docker volumes or change
pagefiles as a cleanup side effect. Capacity recovery does not resume a user-paused delivery goal.

30 November refinement: prioritize cleanup before another large build or qualification. Before
starting, compare actual free space on each affected drive with that run's estimated peak extra
outputs, temporary copies and an operating margin. Do not start a run that does not fit. Keep
only the current necessary working installation and required evidence; retire inactive,
rebuildable outputs promptly after each completed run. Retire obsolete worktrees through Git
only after checking tracked/untracked/ignored changes, references, ownership and activity.
Preserve unique recordings, source changes, models still needed and all required failure evidence.
Report measured free-space changes separately from logical file sizes and concurrent cleanup;
hard-linked environments may reclaim far less than their apparent size. Other project owners'
active installations, caches and outputs remain protected.

## 8. Respect the delivery gates

| Date (2026, Europe/Zurich) | Gate |
|---|---|
| 20 November | The loop from recorded events |
| 27 November | The first live harness loop (Claude Code), or the build plan's Relate Lens fallback |
| 4 December | Feature freeze and a fresh recording on the frozen build |
| 10 December | Submission |

Apply the build plan's documented cut order and report cuts explicitly. Never move a gate to
hide unfinished work. Never cut the loop, stale-work query, check, provenance to the user's words
or the replay without keys. Do not start work excluded by a reached gate.

## 9. Preserve human decisions and evidence-based completion

On 30 November the user asked for uninterrupted autonomous work from midnight to08:00
Europe/Madrid. Continue eligible implementation, checks and review when a human step is pending;
queue that step for daytime. Do not perform the product's actual human composer approval for them.
Later explicit app-launch/click/screenshot authority supersedes the earlier no-computer-use preference;
respect any live tool stop or physical Escape and continue unaffected repository work.

Make sensible engineering/product build decisions, amend contracts and change/remove/replan
tracks or tasks autonomously under the explicit [build-authority grant](build-authority.md).
Record decisions and evidence; continue unaffected work when a technical limitation blocks one
path. The user's newer delegation supplies the build approval formerly reserved by AGENTS.md
rules 1 and 12; it does not remove the product's human composer-approval semantics.

Prepare release/submission artifacts fully. Follow actual authorization and tool boundaries for
external publication, submission and communication; a general autonomy instruction does not
authorize sending messages to other people. Do not invent permission, observations or success.

The user clarified that no computer use was requested. Do not initiate desktop/browser computer-use
automation or native UI launches unless the user explicitly asks. Continue repository work and
automated tests; label native/manual checks as unrun when they have not happened.

Declare the delivery goal complete only when the delivered scope and required reviews, integration
checks and deliverables have supporting evidence. A budget/access limit, missing human approval,
unavailable platform or incomplete track is not completion. Record what would unlock progress.
The persistent goal remains subject to the available tools, permissions and usage limits.

### Reviewed development checkpoints (26 November refinement)

Commit and back up each bounded increment after source/component checks and both reviews pass; do not hold accepted code locally until an entire parent milestone closes. A development checkpoint must state its unrun native/human/platform/qualification gates. Preserve main's existing qualification gate and the original checkout. This changes checkpoint cadence, not acceptance criteria or milestone completion.
