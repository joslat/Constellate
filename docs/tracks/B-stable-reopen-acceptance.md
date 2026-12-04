# B7: stable reopening, clean clone and fresh-session acceptance

17 November 2026. This checkpoint follows accepted file-edit approval at
`1244c36511bf5761e39060f34e67a67f3892810c`: one complete local run and original
CI44080447123 attempt1 each verify all11suites/1671passed/0failed/0skipped; all three
platforms also verify clean build and progress freshness. Acceptance metadata is local
`bd91b32030e8a6a303ad1bab0e8053407a9b7825`, with identical executable source/tests.
This is the sole active B7/live-phase checkpoint. No later addition or whole-track acceptance.

**Current scheduling refinement (17 November):** the reviewed
[Windows-first checkpoint](../reviews/2026-11-17-windows-first-checkpoint.md) names the usable
Windows R8 exit **B10**. Full portable **B7 remains open** for release and gates H6; it depends
on B10. C9/C15 depend on B10 after its current integrated Windows build/full tests/replay,
both reviews and twelve-case workflow audit pass. The acceptance requirements below still
define full B7; the named subset changes scheduling explicitly, not an unreported platform claim.

Follow [R8 and its twelve cases](../contract-decisions-mind-restore.md#r8-stable-startup-and-acceptance),
AGENTS.md and execution-rules.md. These are existing requirements, not a new database, service,
watcher, parser, harness or approval route. Current audits justify acceptance coverage first;
change production only after a concrete failing requirement identifies a defect.

## Native macOS deferral

On 4 December the user confirmed that no Mac is available and parked
native macOS verification. The verified source handoff is ready to use
when a native runner becomes available. The Windows demo proceeds through
D9 and H10. The Windows confinement checks and the full portable B7 and
H6 release gates remain open.
[Verified source handoff](../reviews/2026-12-03-relate-binary-host-requirements.md#native-source-handoff-rehearsal)

The Windows walkthrough copy test retained every event and receipt from
three earlier populated histories. The current and earlier kits agreed
on which copy could open live. The two copies with working `.mind` graphs
beyond their new source baselines opened in private read-only viewers.
This evidence applies to relocation, with original-path reopening and
the R8 acceptance cases tracked separately.
[Populated workspace copy evidence](../reviews/2026-12-04-playback-and-selected-source.md#reopen-and-read-only-review-for-populated-workspace-copies)

An independent Windows recovery check pinned the exact pre-existing `.mind`
decision history as a local Git baseline on each of the two refused
copies. Both reopened twice in the verified `d85814c` kit with every
canonical record, approval and workspace identity retained. The new
source checkpoints coexist with their originals. This covers the specific
relocated histories with no pending exports. Full portable B7 remains open.
[Baseline recovery verification](../reviews/2026-12-04-playback-and-selected-source.md#restore-a-committed-baseline-on-a-private-copy)

## Ownership and safe working baseline

- Root owns this brief/evidence, shared integration and the Host real-transport clean-clone test.
- D owns App source/tests/component evidence in the existing App worktree, on a new branch from
  the accepted Main baseline after preserving its clean previous branch.
- A owns Store source/tests/component evidence in the existing Store worktree, similarly based
  on accepted Main. Do not touch other tracks or protected contracts from those worktrees.
- Any demonstrated executable-contract need is a separate recorded/reviewed Root amendment.
  Current source audits identify no such need; existing APIs and fixtures should suffice.
- Reference projects remain read only and unused. Only owned synthetic repositories/stores,
  pinned Relate, real loopback Host/MCP and existing controlled coding/headless UI are in scope.
  No actual SDK/model/quota experiment, native UI/CUA, real Root store/init, global Git/ACL change
  or network repository clone belongs in this checkpoint.

Source editing may proceed independently inside this checkpoint. Root serializes all local
build/test/native operations through one explicit runtime slot. Owners retain original handles
through terminal and save unique logs/TRX/exit/source hashes. Never relaunch for quiet output.

## Existing evidence and precise gaps

| R8 case | Existing coverage | Remaining acceptance work |
|---|---|---|
|1: durable reopen and fresh authority | SelectedWorkspaceTests655 retains workspace/store/imported text/receipt prefix/Seq and fresh session IDs; Store lifecycle293 performs real child restart | Reopen after actual file approval; compare full event bytes/receipts including close receipts, words/times/origins, grants/secrets/coding roots; reject old bearer against the new host |
|2: clean clone to fresh MCP | Export/import and real MCP paths exist separately | One real export→commit→offline Git clone without sidecars→empty-store import→fresh authenticated MCP read |
|3: exact history and honest origins | Real materialization/import and App source labels preserve original values | Assert Unicode/CRLF/IDs/times/history/Origin across the actual clone and post-approval reopen; no recreated historical actors or composer authority |
|4: idempotence and atomic failure | Lifecycle retry/cancel/version/source tests and file-publication restart cases | Reuse proven cases; add only explicit source-error/absence journeys missing below |
|5: pending edit/approval/publication | Store file-approval21 and actual App-owner Send/publication | Observe a pending edit across unchanged owner reopen; published approval stays resolved on subsequent reopens |
|6: linked home/recovery/contention | App same-path contention and sequential linked reuse; Store linked/publisher recovery | Actual home-vs-linked contention and divergent linked-source startup rejection/cleanup/corrected reopen |
|7: recurrence and obsolete references | Real generation/revert/old-observation retry cases | Attempt actual approval with obsolete candidate IDs after B→A→B and B→C→B recurrence; keep current head/source/events unchanged |
|8: dirty A+B resolution | FileCandidateApprovalTests201 and321 restart/reconcile/publish with original receipts | Preserve this evidence; no duplicate merge framework or new scope |
|9: coherent lifecycle/canonical prefix | Real session-approval fence race plus controlled App feed-fence cases | Race lifecycle reads with an actual FILE approval/resolution and verify no resurrected pending candidate |
|10: version/source safety | Real1→2 migration preserves facts/Seq/receipts; guards exist | Real-source unsupported scope/Git-error/missing pinned-object negatives; actual legacy-v1 writer refusal remains a required dedicated probe, not a source-comment claim |
|11: imported claim vs live transition | Store supersession, App compatible linked import, actual file approval | Actual owner reopen after publication retains H's original approved claim, live superseded H and exact approved R/words; no false conflict/candidate |
|12: verified absence | Unborn/known-commit capture and pinned-unborn real reconciliation | Full known-commit/no-vault reconciliation and later-HEAD non-promotion; Git errors never become verified absence |

Existing assertions, not test names alone, determine coverage. The linked
[scope report](../reviews/2026-11-17-stable-reopen-acceptance.md) records source references and
limits. Full B7 cannot be accepted while a required runtime case is merely implied.

## D: extend usable App journeys

1. Extend the accepted actual headless file-owner journey through pending-edit reopen and
   post-publication reopen, reusing its real owner/window/explicit Send and UIThread.Post seam.
   Record actual close acknowledgements before comparing immutable prefixes. Preserve workspace,
   store, source pin/checkpoint, exact text/IDs/times and imported original claims; live H may
   legitimately be superseded. Unchanged reopen must not churn generations or resurrect candidates.
2. Verify Memory/Inspector/live labels, resolved-target composer gating and historical canonical
   view isolation; Return to Live restores the truthful imported overlay. Approval and publication
   remain distinct facts. Compare changed rendered controls with current Night mockups only if
   rendering changes; label headless artifacts as controlled implementation previews.
3. Extend fresh-authority coverage: disjoint sessions/grants/secrets/run/coding directories, no
   automatic execution/send, old bearer rejected by a genuinely protected route on the NEW host,
   and the fresh registration works. Old-port closure or anonymous health alone is insufficient.
4. Parameterize existing contention through the linked checkout and exercise divergent linked
   source startup, original child closure/lease release, unchanged facts/source and corrected
   home reopen. Prefer focused existing-fixture extensions over one oversized scenario.

Do not rebuild a new UI test framework or duplicate approval business rules in a probe.

## Root: clean-clone real Host/MCP journey

1. Use an owned repository, real pinned Store/Host and actual composer approval to produce the
   shared Markdown history. Verify export succeeded, then commit only the intended `.mind` files.
2. Perform an actual local offline Git clone into another positively owned location, with
   sanitized Git environment/empty hooks/template and structured arguments. Do not copy source
   objects manually or fetch a network remote. Assert no working `.relate`, engine/lock/writer
   sidecars, credentials, run descriptors or session maps travelled in the clone.
3. Open a genuinely empty new working Store bound to the clone's actual HEAD/baseline. Verify
   exact exported IDs/text/offset timestamps/HEAD/SUPERSEDES/DERIVED_FROM and Origin pointing to
   the CLONE binding/digest/import. Do not expect original producerSourceId/workspace infrastructure
   or canonical receipts to travel in Markdown; original state in a new import is a source claim.
4. Before fresh live observations, no old canonical events/receipts, sessions, checks/artifacts,
   packets/deliveries, trusted composerWords or LedgerApproval records have been recreated.
   Import of `author=you` never creates fresh human approval authority.
5. Start a fresh controlled registration/session and real authenticated MCP client; read the head
   through read_decision and assert the exact value and imported Origin. Verify only actual new
   session/tool receipts and no approval capability. Label this controlled transport evidence,
   not actual Copilot or the task-only four-chat story.

Reuse existing real integration helpers; add narrow fixture support only where the current
helpers cannot express clone/fresh credentials. Keep .NET project references inside this repo.

## A: close the remaining domain/runtime boundaries

Add real-store acceptance cases for actual file-approval/fence races, obsolete candidate approval
after recurrence, known-commit/no-vault import/non-promotion, unsupported scope and real Git read
failure/missing pinned objects. Mutate only positively owned synthetic files/objects and compare
the actual source, graph, Seq and immutable receipts before/after rejection. Existing atomicity,
dirty-vault/recovery/migration cases stay part of acceptance; do not merely re-test DTO construction.

R8.10 explicitly requires legacy-v1 refusal after migration. Root/A first select and document
the smallest actual first-party historical writer probe that can run offline/shallow CI without
external reference projects or new production APIs. Record exact historical commit/source hashes
and runtime scope; a handwritten expected-version proxy or comment is not an executed old writer.
This probe remains open until that source-backed plan, review and runtime evidence exist; it
cannot be silently cut or counted complete. No fixture archive/build is authorized by this brief
before its concrete source/ownership strategy is reviewed.

### Concrete legacy-writer fixture proposal (review before creation)

Read-only history audit identifies the real v1 Store at
`5f71a04ea415439351cad322caf0199ceabd524e`. Its OpenAsync calls Initialize, whose version!=1
guard precedes binding checks, DDL/schema publication, bootstrap and export recovery. No existing
compiled fixture is tracked. The complete writer closure is seven unchanged first-party C# files
(about70KiB), its actual v1 schema and pinned-release resource.

A may add one test-only library beneath Store.Tests/Fixtures with those EXACT historical files,
an explicit compile whitelist/unique assembly name and the original resource logical names.
Reference it using an extern alias; exclude its subtree from the outer test project's compile
glob. Reuse compatible current Contracts/Mind and the existing Neo4j.Driver6.3.0 dependency.
This is a historical implementation fixture, not a new production component. Record commit,
paths, blob/content hashes and first-party licence/provenance. Do not edit the historical C#,
stub its other partials or replace the guard with a handwritten version check. Root owns any
shared solution/reuse-document wiring if required.

One real-store test must first open/write v1 through that actual aliased writer (positive
control), close it, migrate through the current trusted-source implementation, snapshot actual
schema/domain/Seq/receipts/source, then invoke the SAME legacy OpenAsync against v2. Assert its
real DataIntegrityError and unchanged original facts/files/receipts/version after rejection.
No runtime source fetch, network clone, Git-history dependency in shallow CI, dynamic compiler
framework, custom AssemblyLoadContext or external reference project is needed. Normal project
build compiles the fixed fixture. Compatibility/build/refusal remain UNVERIFIED until exercised;
this is the historical writer source on current compatible dependencies, not a byte-identical
historical release binary or dependency time capsule. Both scope reviewers must accept this
concrete exception before the fixture is created, and final implementation reviews still apply.

## Exit gate and omissions

Freeze each owned final diff with hashes and commands/results. Obtain independent correctness
and design reviews, fix required findings and re-review. Integrate compatible source only,
verify meaningful affected/full components and the complete solution on the integrated result,
retain authored replay proof for matching product source, and require current-source platform
execution evidence. GitHub Actions is optional infrastructure under the user's 17 November
direction; available local/native environments or another runner can execute the same required
checks. Do not infer native OS execution from cross-compilation. Preserve and disposition the
known hosted Windows counterexample; a runner-provider change is not a repair.
Audit all twelve R8 cases and the usable open→edit→approve→publish→reopen/fresh-read workflow.
Do not accept from isolated greens or from the two principal happy paths alone.

No native/manual usability, actual Copilot execution, C7 availability, F8 comparison, production
hook floor or later ordered additions is inferred. Existing unknown native incident stays
documented; a recurrence uses retained diagnostics, never an unchanged success retry as a fix.
