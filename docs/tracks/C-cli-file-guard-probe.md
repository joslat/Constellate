# C9: measure inside the existing file guard

26 November 2026. Selected under standing delivery authority after the reviewed phase probe.
This is one bounded diagnosis step before an operational repair, not an acceptance substitute.

## Evidence and question

The prior phase probe passed4/4 once, with both final source/artifact reviews. The actual writer
observed105whole validations/11,633.8073ms inclusive;5,999existing RequireFile calls measured
10,619.1981ms, nested inside catalog/read-hash. All completed/timed, no failed/unavailable.
Cleanup actually completed. These elapsed scopes include any scheduling/preemption and do not
isolate a particular API, storage or CPU cause or prove historical six/eight failure causes.
The350-file phase root and its68-file runtime are sealed in byte-verified private archive56C15C2D.

Separate the existing guard's path/reparse/existence work, Windows ACL acquisition, and
security-descriptor/current-identity/access-rule validation. Then choose a bounded repair.

## Scope and ownership

Keep C:\cq\c14\d as sole active Track C worktree, baseb8b8ace plus accepted phaseV2 source1D772092.
Root owns documentation, admission, integration and execution. Author prepares source/runners.
Fresh evidence root: C:\cq\c14\e\file-guard-probe-v1. No writes to any older sealed root,
original main, other worktrees or reference projects.

Only three existing files may change:
- src/Constellate.Recorder.Hooks/ClaudeSubagentHookFiles.cs
- src/Constellate.Recorder.Hooks/CliOutboxJournal.cs
- tests/Constellate.Recorder.Hooks.Tests/CliLocalValidationProbeTests.cs

Keep61source/48module inputs; no new files, dependencies, public API, contracts or ledger fields.

## Fixed optional measurements

Use one optional, per-journal, memory-only context reaching ONLY the existing RequireFile calls
inside whole validation. Preserve the reviewed explicit-context boundary: other ReadEntries,
static reader, RequireDirectory and publication callers stay default-disabled. No static/global
mutable observer or per-file external callback. No path/content/credential/identity payload.

Measure three fixed inclusive regions around EXISTING operations only:
1. Path: the existing fully-qualified check, RealPath ancestry/reparse checks and existence check.
2. Windows ACL acquisition: the existing GetAccessControl call, once, with the original arguments.
3. Windows ACL validation: the existing raw descriptor, fresh current identity/owner, protected
   directory rule and exact access-rule validation, including its original identity disposal.

Each reports entered/completed/failed/timed/unavailable plus nullable monotonic inclusive total/
max. Reuse the selected TimeProvider and a small existing counter primitive if that reduces
code; do not introduce a telemetry framework. Record immutable value copies only at the existing
whole-validation observer. These regions nest inside FileGuard, which nests in catalog/read-hash;
do not add nested totals or treat elapsed time as isolated CPU/storage/API server time.

On non-Windows, leave original Unix mode checks unchanged. Windows-only regions with no entry
remain explicitly unreported/nullable, never zero-duration evidence of a performed Windows check.
Missing/throwing clocks cannot change original operational outcomes or exceptions.

## Protected behavior and meaningful tests

Keep EVERY original guard/call/order, path/ancestor/reparse/existence check, ACL owner/allow/deny/
FullControl requirement, identity acquisition/disposal and file-mode check. Do not cache identity,
permissions, paths or hashes. No skipped validation, fewer reads/checks, extra IO/awaits/Task.Run,
FileStream flag/buffer/share changes, repair, retry or deadline change. Preserve original journal
serialization, recovery, immutable bytes, receipts/canonical identity and newer-user edits.
Keep the10s/10s/1s owner observations and writer65/80/EventTimeout10 budgets unchanged.

Extend the existing tamper/throwing-clock check with new phase unavailable/immutable coverage.
Its actual ReadEntries clock boundary must remain disabled. Held-original/late-join and
post-result observer-mutation Facts stay unchanged.

Add one meaningful permission-tamper Fact in the same test file: on native Windows, deliberately
weaken a disposable manifest ACL while retaining owner access, then exercise the ORIGINAL whole
validation with the optional probe and a throwing/unavailable clock/observer. It must reject the
permission change and report an actual failed ACL-validation region without rewriting file bytes
or repairing the changed permissions; preserve immutable earlier snapshots. Use the existing
private parent and fake binding, no user data/account/privilege changes. On Unix, exercise the
corresponding existing mode rejection and leave Windows phase timings unreported. Do not skip or
claim a Windows acceptance check on another platform. No performance thresholds or hardcoded
implementation counts. Expected selection becomes5rows: writer plus4protection Facts.

## Admission and exit

Freeze the3changed files/full61inventory/diff plus original-operation/deadline/ownership checks.
Both independent actual-source correctness/design reviews precede test admission. Root checks
fresh guarded runners' actual C14d child working-directory/Git-root/absolute-project fields BEFORE
Process.Start, exact pins, retained original process/drains and CreateNew evidence. Author does
not run build/tests. One build after final source acceptance, then one5row --no-build/restore run,
normal copied four-thread profileD22, short dt/dh paths, pinned Relate08F3, private descriptor ACL.
No model/harness/native GUI action. Preserve and review every result before a repair selection.

Measured dominant operations justify the next bounded fix and its protection-equivalence review.
Passing a probe does not repair historical six diagnostic/eight qualification failures. Affected
failure-context/component checks and clean reviewed qualification remain required after the fix.
No unchanged full retry or deadline relaxation; broader C9/H15/D9/platform/human/release gates
remain open. Overall76/91 and last accepted33915cd/3,029 are unchanged.
