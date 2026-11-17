# B7 Store lifecycle implementation evidence

17 November 2026. Active scope: [Store brief](../tracks/A-shared-mind-lifecycle-increment.md)
and accepted [R1–R8 policy](../contract-decisions-mind-restore.md). Typed contract/platform
acceptance is recorded in the preceding contract review report. Full B7 and the live gate remain open.

## Baseline and genuine missing-behavior RED

The owner validates clean track/store29068cf, proves it is an ancestor, and fast-forwards to
exact5f71a04 without discarding work. Only a new SharedMindLifecycleTests.cs is initially edited.

`dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~SharedMindLifecycleTests --logger "console;verbosity=normal"`

Direct terminal chunk06473e (no live handle):0 passed/2 failed/0 skipped,exit1,3.3017seconds.
The actual pinned Relate store reports schema1 instead of2, and the real Store does not implement
the accepted lifecycle read port. This is missing feature behavior on owned fixtures, not a
regression in the accepted main1446 checkpoint. No production or protected edit preceded it.

## Root-owned isolated schema handoff

Root changes only `.worktrees/store/src/Constellate.Contracts/schema.cypher`, separately
committed as07dc0df9382ec0acd846f49e85615e773dde9b28 against5f71a04. Source SHA256
E8AF47F9F51C2B3FDC3EC94BA0AFC1083A93DB2926C73DA5155B85C32373A75C. Five fixed SharedMind
operational labels gain unique id constraints; ON CREATE initializes version2,Seq0,lifecycle0.
Existing version1/version/Seq are not changed by MERGE. Runtime validation and supported migration
must precede writes/recovery; the schema alone is not safe integration with the old runtime.

Root verifies the initial index is empty, stages/commits only the protected schema and preserves
the author's untracked test. Main's schema remains unchanged. Independent correctness/privacy
(contract_tool_review) and design/privacy (lifecycle_design_review) close the exact single-file
diff/hash/index/whitespace with no required findings. They run no tests/store/CLI/runtime actions.
Root releases the schema handoff for A's coordinated implementation; no migration acceptance is claimed.

## Runtime boundary and remaining work

The agreed Store-owned binding option/factory must validate source before migration/export
recovery. App.Open and the Host real-ledger integration caller need Root-coordinated binding
updates before merge; A never edits their folders. First core freeze covers source materialization,
schema transition, transactional reconciliation and read fence. Real file-candidate composer/
source-bound publication and App restart/clone/new-session evidence remain required afterward.

No corrected runtime result, imported store, migration, schema2 main integration or full B7
acceptance is claimed yet. No Root actual store/ACL/init, SDK/model, native UI or reference-project
execution occurs. Only owned test stores run. Progress Stamp/Check and whitespace checks remain
the current documentation verification; author commands/results will be appended as they settle.

The owner next adds Store-owned GitWorkspaceDiscovery and SharedMindSourceBinding source plus
source-factory tests. This is work in progress, not a verified import or factory result. It uses
ordinary/linked Git layout and pinned/null baseline concepts, bounded Git-object versus working
copies and fixed pinned-Relate queries; no YAML parser/network/model is introduced. No factory
compatibility run has been reported yet. The two original lifecycle REDs remain the only runtime
outcome at this point. Root starts a read-only App/Host caller integration audit within this same
B7 package so the eventual schema/runtime/caller result can be coherent before merge.
