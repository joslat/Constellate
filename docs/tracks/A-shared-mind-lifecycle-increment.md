# A within B7: shared-mind lifecycle implementation

17 November 2026. Eligible after accepted policy/typed contracts and original
CI43997158656 at5f71a04: all3 OS11suites1446/0/0, Windows58/0/0. This is the single active
B7 package within the live phase; it starts no later addition and does not close A or B7.
Follow [the accepted R1–R8 supplement](../contract-decisions-mind-restore.md), its twelve
acceptance cases, SharedMindContracts.cs and execution-rules.md.

## Ownership and protected handoff

A owns only Store.Relate source/tests/component notes in `.worktrees/store`, branch track/store.
The author inspected a clean29068cf ancestor and fast-forwarded to exact5f71a04 without discarding
work. Root owns protected Contracts/schema and shared App/Host wiring. References stay read-only.

Root's isolated protected schema commit07dc0df adds the five agreed operational unique IDs:
SharedMindSource, SharedMindImport, SharedMindNote, SharedMindFileCandidate and SharedMindResolution.
ON CREATE initializes version2,lastSeq0,lifecycleVersion0; existing metadata is not upgraded or
reset by the script. Both independent schema reviews close. Root main retains schema1 until
coordinated runtime/caller integration; do not merge a schema-only change into the old runtime.
A must not edit protected files or other tracks. Request a concrete Root change when needed.

## Cohesive dependency increments

First implementation freeze covers schema/source/snapshot materialization and transactional
lifecycle reconciliation/read fence. A supplies the explicit source-before-migration/recovery
ordering, supported1→2 transition, new2/future-version behavior and actual data/receipt preservation.
The source factory/materializer and source/note records must implement the accepted trust,
absence, bounds, immutable-request, per-note-generation and reported-origin rules. It is not
enough to declare the interface or create empty directories.

The second coordinated portion extends sessionless file-candidate approval through the real
composer and source-bound publication/recovery. Preserve ordinary session policy, use a fresh
actual user-stated Revision and actual composer words, and never invent Session/Harness/Check
history. Root supplies the required None-harness/authority contract guards before that path is
used. Published versus observed digests, unresolved-edit blocking and durable note resolution
must preserve another note's unapproved bytes across approval/restart. Do not claim full R1–R8
or B7 from the first freeze; all portions remain required.

## Binding and source materialization

Append Store-owned `SharedMindSourceBinding? SharedMind = null` to RelateStoreOptions. Its narrow
trusted-local factory validates real checkout/common-dir/worktree layout, selected `.mind`, Git
baseline objects/verified absence and owned bounded private copies before any recovery can write.
It carries the accepted logical identity and private infrastructure paths; it is not a DTO flag
or MCP authority selector. Use fixed commands/queries and parameters. No model-selected Cypher,
database, paths, grants, approval or source truth. No external fetch or repository hook execution.

Plain fresh no-export stores remain supported. Export-enabled MindDirectory without positive
binding fails closed; do not silently retain unsourced legacy recovery or publish into the
newly selected branch. Unknown legacy source remains untouched/conflicted. Main App.Open and
Host.RealLedgerFlow currently pass MindDirectory without a binding; Root must adapt these
cross-track callers before integration. A updates its own fixtures using controlled Git repos.

Expose one small reusable read-only discovery seam in Store infrastructure so Root can reuse
it from configuration/startup rather than duplicate the existing Host Git validation. No new
framework/project or Store→Host dependency is needed; a composition Host→Store reference is
acyclic. Keep discovery separate from Relate/process/materialization side effects. Canonical
physical temporary paths are required in tests, including macOS aliases.

## Verification and acceptance

Use meaningful real pinned Relate tests, not only DTO construction or an in-memory store.
Cover all accepted policy cases in the relevant increment: migration/old-writer refusal and
unknown-source no-write behavior; exact source claims versus live supersession; empty and
unborn/no-vault graphs; graph validation/bounds; observation retries versus A→B→A; per-note
B recurrence and stable unrelated-note identity; atomic cancellation/conflicts; coherent read
fence; unchanged loads; hand-edit candidate state without false human authority; dirty export
preservation and source-bound recovery. Actual child restart, clean clone/new MCP read and App
stable reopening remain mandatory coordinated B7 evidence, not inferred from these unit checks.

Keep canonical Seq/events/receipts and immutable words unchanged. Exclude operational labels
from story counts. Old source claims and newly observed state transitions are separate facts.
Use original process handles through completion; owner records exact commands/counts/omissions.

Freeze owned code/tests/docs plus the separately identified Root contract commits. Obtain both
independent correctness and design reviews; owner fixes findings and reviewers recheck. Root
integrates only a coherent caller/schema/runtime result, verifies relevant full solution/replay
and platforms, then advances the next dependency increment. No actual SDK/model probe, native
UI launch, Root `.relate` mutation or reference-project build/run is needed for these fixtures.
