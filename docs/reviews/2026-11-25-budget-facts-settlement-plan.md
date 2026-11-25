# Budget fixture facts boundary: qualification repair plan

25 November 2026. Root-owned test-only F-boundary amendment inside the active H13
qualification phase. No F feature, production process change or delivery gate is completed.

Historical planning checkpoint, before the original run ended: the clean94e88f2 run was
still collecting results. Ten terminal suites reported
2,561 passed,1 failed,0 unexecuted; Store is pending. App513 and Host379 pass.
Budget245/1 fails in ClaudeUsageTests.CallerCancellationSettlesTheOriginalChildBeforePropagating:
Facts(root) opens fixture-facts.json before cancel.Cancel, and Windows reports sharing
IOException. The original error/test/execution IDs and TRX hash are retained.

Both independent read-only analyses accept this bounded plan. File existence does not prove
readability. ClaudeUsageReader propagates caller cancellation after OwnedUsageProcess has
joined the original exit and pipes. Its controlled never-initialize child publishes stable
PID facts during initialize, then waits indefinitely. Reading the PID after cancellation
settlement removes an unnecessary live-file observation while preserving the existing
original-PID-gone assertion. The actual historical lock owner is unconfirmed; no production
settlement failure or causal connection to the separate C: exhaustion is established.

## Required order and exact scope

1. Let the original full invocation reach its terminal outcome. Preserve its original
   qualification.json, all current TRX/streams/exits, source/preflight/bundle and frozen checkout.
   Verify a private archive before any test/source edit or retry. The original failed run
   stays failed. Later kit/helper stages that did not execute remain unrun.
2. Use an isolated F repair branch/checkout. Only two test files are allowed:
   tests/Constellate.Budget.Tests/ClaudeUsageTests.cs and
   tests/Constellate.Budget.Tests/ControlCliFixture/Program.cs.
   Root coordinates integration/records; H13 tooling and production C# stay unchanged.
3. Preserve the ordinary never-initialize case. Add a controlled fixture variant that opens
   the already published final facts file with FileShare.None, then publishes a ready marker
   only after acquiring that handle, holding it until child termination. The parent waits for
   that marker for the locked variant. Show the old pre-cancel Facts read fails specifically
   due to the held file, not a missing helper, unrelated timeout or omitted assertion.
4. Move only the Facts/PID read after cancel.Cancel plus awaiting the original cancellation
   result, then AssertGone on that exact PID. Retain facts-existence/start wait, cancellation,
   time bounds, original join/finally cleanup and all existing assertions. Add no IO retry,
   arbitrary delay, production hook or general polling abstraction.
5. Run focused ordinary/locked cases and complete Budget tests on native Windows and available
   native Linux with exact source/test identities. Isolated native filesystem/source capacity
   and private SDK/TEMP prerequisites are verified first. Keep RED and GREEN source snapshots.
6. Obtain both independent correctness/design source/evidence reviews. Integrate reviewed
   test-only repair into the H13 candidate, verify unchanged tooling/pins and source identity,
   then qualify a NEW clean reviewed commit with fresh normal-shell short-temp/Git/symlink
   prerequisites and the original full command once. Preserve the failed94e88f2 source/run.
7. Verify new notice/original/relocated/replay/failure/source artifacts and both final evidence
   reviews before publication. Dashboard records actual outcomes; source/version counts must
   distinguish the additional controlled theory case from older2,887-case qualification.

All original checkouts, failed qualification roots, reference projects, fixtures/previews and
historical evidence stay preserved. C: storage events and byte-preserving task-cache relief
are separately recorded; no global cleanup or service restart is authorized. Human approval
semantics, permission/recovery/newer-edit protections, current RC support profile and actual
macOS/B7/human/freeze/H4-H8/rights/release gates remain unchanged.

## Terminal/implementation follow-up

The original ends2,886/1/0 across11suites and is archived/rehashed before edits. Its
source/failedJSON/exits remain intact. The isolated two-file implementation reproduces
ordinary1pass/locked1expectedsharingfailure, then focused2/0 and full247/0 on native
Windows and Linux after the ordering change. Both ordinary and locked cases remain.
Final review/integration and new clean qualification follow; see [repair evidence](2026-11-25-budget-facts-settlement.md).
