# Cloud validation and architecture review

24 November 2026. User requested a full architecture/code assessment before further development,
including pragmatic DRY, SRP, KISS, Clean Architecture and SOLID guidance. Implementation is paused
at the preserved H11 draft. No production C# or contracts were changed in this review.

## Verdict and scope

Continue with the existing modular monolith. The inspected project graph is acyclic; there is no
evidence-backed reason to replace Relate, add microservices, introduce a mediator/generic repository,
or perform a framework-wide MVVM/DI rewrite. The strongest next investment is failure recovery and
release evidence, followed by small responsibility extractions when a real change needs them.

The coordinator inspected manifests, execution/design documents, representative implementation and
test paths, and all 28 mockups as an overview, with detailed inspection of the principal checkpoint,
timeline and budget designs. Independent read-only reviewers covered Store/Mind/Memory,
Host/recorders/Budget, App, overall dependency design, and draft H11 correctness. This is broad
source review with targeted deeper inspection, not an assertion that every line, interleaving or
native interaction has been exhaustively audited. Mockups remain design drawings.

## Current-instance validation

Production source: main `6eb52d0483f7579b7a8a92639a8214cce177e18a`, native Linux x64, Debian 13.
SDK 10.0.400, PowerShell 7.5.4, pinned SHA256-verified Relate 1.0.1. No API key or live harness
was required for the selected development workflow. The historical Windows/macOS evidence remains
bound to its original source; this Linux result does not replace it.

Commands from the checkout, after activating the cloud toolchain:

```sh
dotnet restore Constellate.slnx
dotnet build Constellate.slnx -c Release --no-restore -m:3
TMPDIR=/var/tmp/constellate-tests dotnet test Constellate.slnx -c Release --no-build --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFilePrefix=cloud-corrected'
pwsh -NoProfile -File demo/replay.ps1 -Verify -Moment Passing
pwsh -NoProfile -File demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
```

Build: zero warnings/errors. Corrected test command: original exit 0, eleven current TRX files,
2,846 executed/passed, zero failures, skipped or aborted according to the runners. Platform-specific
early-return guards can still pass without exercising Windows-only behavior on Linux.

| Suite | Passed |
|---|---:|
| Contracts | 387 |
| Store | 303 |
| Mind | 6 |
| Host | 376 |
| AHP recorder | 585 |
| Hook recorder | 295 |
| App | 509 |
| Checks | 31 |
| Fixture | 61 |
| Budget | 246 |
| Memory | 47 |

Both source replay routes exit 0: authored 21/recorded 22, expected stale holders 1/2, stored passing
24-row evidence and exact approved provenance, no UI, owned Relate processes absent after exit.
These routes replay stored observations; they do not newly run a model or recovery experiment.
The separate Fixture suite exercises actual recovery processes; Checks exercises AgentEval-backed
observed behavior assertions. This is not a comparative model-quality benchmark.

Manual native Linux self-contained publish also exits 0. Its copied executable runs both headless
routes outside the checkout with bundled Relate; all 595 relocated payload files retain their hashes
and both owned children stop. This is SDK-equipped-builder packaged-runtime evidence, not a clean
machine/new-person, GUI, notice-complete redistribution or completed H11 tooling claim.

Initial sandbox validation failed: App 354/155, Budget 226/20 and Hooks 291/4; the other eight suites
passed. Diagnosed setup corrections were private temporary storage outside protected `/tmp/.git`
and `/workspace/.git` mounts, installed TrueType/OpenType font selection instead of default WOFF2,
and a trailing slash on `NUGET_PACKAGES` for the existing helper-package metadata concatenation.
No assertion or guard was disabled. A focused temp check passes 8; the font regression passes 1;
the complete corrected eleven-suite run then passes. Original failures/logs remain retained.
The test runner needs sandbox escalation to write the private `/var/tmp` directory. Install and
startup configuration drafts capture writable caches, tool activation and these requirements.

## Required bounded improvements

No new critical/high production defect or demonstrated auth bypass/ledger corruption was found
in the inspected paths. The following medium-priority source-confirmed concerns warrant focused
regressions and small fixes; native failure combinations have not been reproduced by this review.

1. **Retained completed hand-over operations.** `HandoffService.cs:222-248` appends every admitted
   task to `operations` until host disposal. Repeated reads retain completed task results/errors for
   the lifetime of the workspace. Prune completed tasks under the existing lock, retaining every
   unfinished original. `HostInteractionMemory.cs:237` already demonstrates the local pattern.
   Test bounded retention and disposal joining a deliberately held operation.
2. **Replay startup loses its primary error if cleanup fails.** `ReplaySession.cs:60-68` can replace
   the import/open exception and its path/PID diagnostics with a disposal exception. Preserve the
   triggering error and attach independently attempted cleanup outcomes. Test combined import and
   cleanup failures.
3. **Transaction cleanup can mask an uncertain operation/commit failure.**
   `RelateMindStore.cs:207-208` awaits rollback and disposal while unwinding. Secondary failures can
   replace the original exception. Retain the primary and secondary outcomes without claiming
   rollback proves that an uncertain commit failed. Test operation/commit + rollback/dispose faults.
4. **Git child cleanup can mask the acquisition failure.** `GitWorkspaceDiscovery.cs:117-127`
   sequentially observes, stops and reaps the child. A stop/reap exception can obscure the original
   cancellation/acquisition error and leave shutdown unconfirmed. Independently attempt settlement
   and preserve the original failure. The initial `Task.WhenAll` normally already joins pipe tasks;
   ordinary cancellation is not evidence of pipe leakage or the cause of the historical timeout.

These concerns are not explanations of the retained Windows/native incidents.

## Draft H11 findings and limits

The user's earlier request to continue development restored the two own-repository scripts from
backup `bd1b15120ff4f34debe6bdd907e565eaf1b997cf` into the current isolated checkout. A new Common
helper was authored from the reviewed requirements, not recovered from unavailable antivirus-held
source. It is preserved as a draft. No antivirus setting was changed and no original quarantine
cause is established. Implementation stopped when the user requested this review.

The author reports parser success and 22 focused helper checks for confinement, inventory, arguments,
output, timeout settlement and runtime exclusions. Independent source review finds a **medium open
compatibility defect** at `ReplayKit.Common.ps1:92`: strict payload path validation also rejects
legitimate trusted executable symlinks, common for dotnet/Homebrew. Introduce deliberate trusted
tool canonical resolution while retaining strict kit-payload confinement. The coordinator reproduced
the refusal using an actual symlink to the installed Git executable; the process never starts.
Retain that real linked-tool case as a regression when fixing it.

A **medium diagnostic masking finding** at `Build-ReplayKit.ps1:193` received a small best-effort
failure-marker draft correction before the review pause. It still needs a regression where the
supplemental log cannot be written. Files remain uncommitted; the new helper and restored clients
have not run as an integrated builder/verifier. Actual tool-generated relocation, refusal, tamper,
nonpromotion and native Windows checks remain required. H11 is not accepted.

## Architecture principles applied pragmatically

| Principle | Assessment and next useful improvement |
|---|---|
| DRY | Shared dispatcher, rule policy, validation and process/framing helpers have real consumers. Repeated validation at separate trust boundaries is deliberate. Consolidate lifetime mechanics only after regressions prove identical semantics. |
| SRP | Project responsibilities are coherent. MainWindow and LiveWorkspaceSession feature partials share growing mutable state; file splitting alone does not isolate ownership. Extract one stable workflow behind its commands/status snapshot when touched. |
| KISS | Keep one writer, one Relate ledger and a rebuildable memory index. Prefer narrow repairs to new orchestration/DI/mediator frameworks. |
| Clean Architecture | Contracts has no external packages; Mind depends only on Contracts. Store/Memory carry infrastructure dependencies. App concrete references are appropriate composition wiring. Consider separating demo/cohort packaging from ordinary live distribution when its payload costs matter. |
| SOLID | Existing store/owner interfaces and protocol seams permit focused testing. Do not add an interface for every class. The long internal startup callback list could become grouped dependencies when that reduces real change coupling. |

Specific hotspots: `LiveWorkspaceSession.cs:128` construction and `:323` shutdown aggregate multiple
workflows; MainWindow feature partials similarly coordinate several concerns. The App references
Checks and CheckpointLab and hardcodes checkpoint bootstrap, which is acceptable bounded hackathon
scope but expands generic-use and distribution responsibilities. Host concrete startup references
are infrastructure composition, not automatically a dependency-inversion violation.

**Presence follow-up, not a reproduced usability defect:** `MainWindow.Presence.cs:27` recreates
controls on the one-second allowance tick (`MainWindow.Allowance.cs:30-36`). Test keyboard-focus
and control continuity on an unchanged tick before selecting an in-place rendering repair.

## Ordered continuation and model choice

1. Preserve this baseline and review record; keep historical failures and platform scope explicit.
2. Add controlled regressions for operation retention and primary-failure preservation; repair the
   narrow production paths and independently review the changes. Check Presence focus behavior.
3. Resume only H11: resolve trusted-tool symlinks, finish actual builder/verifier and negative tests,
   then independent correctness/design review. Keep native Windows tooling qualification visible.
4. Address demonstrated App responsibility coupling incrementally. Do not turn this into a rewrite
   or advance release packages beyond their dependency/freeze gates.
5. Obtain native macOS/B7 and required Windows evidence, clean-machine/manual/new-person checks,
   frozen recording, notices, final packages/snapshot/video/submission in their documented order.

Sol 6.1 at extra-high effort is a reasonable implementation/first-review choice. Astra is useful as
an independent second opinion for transaction recovery, process ownership/cancellation and trust
boundaries. No model switch was requested or performed. Model choice is not an acceptance gate;
concrete regressions, independent review and native evidence are. This session's tool-backed checks
do not establish which client model setting the user has selected.

Cloud provides isolated Linux resources and reusable setup, rather than a unique programming
capability unavailable locally. Use it for build/unit/integration/headless/replay/evaluation work;
retain native Windows/macOS and human usability evidence on matching hosts. Real model evaluation
needs installed harness CLIs, supported authentication/network destinations and budgets. Optional
real memory retrieval needs Ollama with the pinned bge-m3 profile. Neither is required for keyless
replay or the existing deterministic tests. The proposed repeated no-context/flat-notes/graph
comparison remains separate unrun work; no improved solve-rate claim follows from these tests.
