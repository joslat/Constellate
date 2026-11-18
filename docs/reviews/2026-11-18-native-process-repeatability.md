# Native Git process repeatability: open incident

18 November 2026. Owner: Track A, coordinated with B7 and H6 release verification.
The incident is OPEN. The actual four-session cohort remains behind C15 technical acceptance.

## Observed failures and later evidence

| Original run | Source and scope | Result | Evidence retained locally |
|---|---|---|---|
| 91238 | Main6fefdae, complete solution | 1,902 passed / 55 failed. Store160/55:51 production Git cancellations,1 fixture Git-init cancellation,3 cleanup IO errors that can mask a body failure. | `.relate/claude-capture/integrated-claude-v1` |
| 24286 | Same frozen source, complete Store/default scheduling | 203 passed /12 failed, all production Git-discovery cancellations. Peak14 overlapping test intervals. | `.relate/gdt-6231f264/store-default-v2` |
| 68007 | Mainf5eba59, complete solution with reviewed Store four-worker policy | 1,957 passed /2 failed. Store213/2; all other1,744 pass, including App346. Replay did not run. | `.relate/claude-capture/integrated-held-close-v1/verified-failure.json` |
| 95895 | Main73326de with reviewed process observations, complete Store workload | 218 passed /0 failed /0 skipped. All327 source hashes/copies and3 loaded binary digests remain stable;215 legacy identities and3 new cases verified. | `.relate/git-discovery-timeout/actual-observations-v1/main-store-workload-v1/verified-store-results.json` |

The two68007 failures are:

- `FileCandidateApprovalTests.CanonicalOnlyReplayCannotInventTheMissingOperationalCandidateOrImportedBaseline`: Git failure during `SharedMindSourceBinding.BaselineFilesAsync`/capture in fixture creation.
- `MindPublisherTests.FinalCheckToRenameEditIsRetainedInItsActualDisplacedDirectory`: Git failure during source validation in approval/export recovery.

Both surfaced as `TaskCanceledException` at the actual process-wait boundary. Their adjacent
failure-log times do not establish a shared cause. The complete original TRX files retain the
case names and errors; this report does not reclassify any failed run as expected, passed or fixed.
Historical task states, actual native exit timing and positive OS cleanup facts remain not
reported where no observation was captured. A stack alone does not supply those facts.

## What changed and what did not establish a fix

The reviewed Store assembly-local runner policy bounds workers to four while preserving parallel
collections. It passed earlier qualification but68007 demonstrates that it is no reliability
guarantee. Product Git operations still use the same five-second budget before synchronous
process start, the same arguments/environment/bounds, cancellation and owned cleanup.

Candidate315100c, integrated as73326de, adds observations only. Fixed nullable timing/task/exit
facts attach best-effort to the original failure after cleanup. Two targeted test wrappers
render the known record; other cases and pre-Start failures can remain unreported. No retry,
new cap, deadline increase, global hook, raw command/path/output logging or model inference is
added. A nominal deadline is not observed timer-firing time, EOF or native exit time.

Five focused cases pass with exact reviewed hashes. Two controlled cancellations demonstrate
actual-helper deadline/caller-cancellation distinction and joined owned tasks. The full218-case
pass contains those two expected controlled records and no reproduced production incident.
Different source/instrumentation, workload and machine conditions prevent a causal claim.
These results establish current capability and diagnostic behavior, not historical resolution.

## Acceptance and remaining work

The bounded correctness audit closes with no required finding or new boundary test. Its basis:

- [Capture](../../src/Constellate.Store.Relate/SharedMindSourceBinding.cs#L68) yields a snapshot only after both materializations and revalidation. The failed baseline read precedes replacement-store opening/reconciliation. [Unavailable Git history tests](../../tests/Constellate.Store.Relate.Tests/StableSourceAcceptanceTests.cs#L71) check unchanged state, events, heads, bytes and pinned identity, then capture after restoration.
- [Approval](../../src/Constellate.Store.Relate/LedgerCommands.cs#L57) commits before export recovery. Validation cancellation propagates; the current publication transaction rolls back, the exporter semaphore releases, and prior durable words/intent remain. [Acknowledgement](../../src/Constellate.Store.Relate/MindExport.cs#L277) requires revalidation and the exact target digest. A target can have moved before a later failure without a succeeded acknowledgement.
- [Cancellation after durable intent](../../tests/Constellate.Store.Relate.Tests/MindPublisherTests.cs#L330) verifies propagated cancellation, Pending export, exact committed words and later recovery with unchanged receipt/count. [Actual-child restart tests](../../tests/Constellate.Store.Relate.Tests/MindPublisherTests.cs#L272) cover four durable publication boundaries. The retained concurrent-edit test checks the original receipt through recovery.
- [Current process cleanup](../../src/Constellate.Store.Relate/GitWorkspaceDiscovery.cs#L116) retains kill/reap/drain ownership; the two new actual-helper controls assert joined originals. Fixture failure uses nested disposal attempts. These are current code/controlled-case guarantees; historical OS cleanup is still unreported, and exceptional cleanup can itself fail.

This closes the failure-contract mapping, not the availability incident, historical cause or
repeatability claim. The design risk review also closes its scope: failed attempts/unknowns,
mandatory verification and release/cohort stop conditions remain explicit.
C15 stays OPEN until fresh frozen complete1,962-test verification, zero-model startup, authored
replay and the explicit failure-contract/risk dispositions pass their review. A green Store
component run alone does not satisfy that condition. Root-cause discovery is not an additional
technical-exit requirement, but no quiet pass may be called a mitigation or causal explanation.

The unresolved availability/repeatability risk remains assigned to Track A, full portable B7 and
H6 fresh-environment release evidence. Current required-OS/workload/core-loop results and an
explicit release risk decision remain required. No universal no-timeout or other-platform
acceptance is claimed. The earlier hosted Windows initializer-refusal incident stays separately
open; no relationship to these Git waits is established.

Any recurrence, unavailable store operation, unconfirmed capture/publication or missing cleanup
fact during the SAME-live actual cohort stops affected acceptance for inspection. Preserve the
original attempt and evidence; no automatic new model attempt or quiet retry turns it into a
successful story. Review and repair the cause or failure contract before dependent work proceeds.
All failed attempts and unknowns remain in the delivery record.
## Current scoped technical acceptance

C15 technical/current-Windows acceptance closes atb2a03168 after original10166 exits0 and the
reviewed verifier confirms all1,962 tests, startup and authored replay. Both final evidence
reviews close. Report: `.relate/claude-capture/integrated-observed-process-v1/verified-integrated-results.json`.
This satisfies the predeclared technical capability gate; this availability incident stays OPEN.
No historical failure, cleanup unknown, cause, repeatability or release obligation is erased.
The actual cohort remains in the SAME live phase with the recurrence stop conditions above.