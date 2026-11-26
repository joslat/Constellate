# C9: bounded fresh-metadata ancestor guard repair

26 November 2026. Selected after the reviewed guard diagnostic and sealed evidenceEE032295.
Standing delivery authority covers this internal change; all protection and acceptance gates remain.

## Evidence and rationale

Source5581136E/one native Windows probe passed5/5 with both final source/artifact reviews.
The writer observed5,999file guards: path/reparse/existence8,191.5141ms, Windows ACL acquisition
1,163.1118ms and descriptor/fresh identity/rules132.4141ms, nested within9,495.5975ms of guard
elapsed. These are elapsed regions including scheduling/instrumentation, not an isolated API or
historical six/eight failure cause. Source shows RealPath calls Path.Exists then GetAttributes
for each ancestor, repeating fresh metadata retrieval on its common existing-path case.

Select one fresh attributes result per ancestor, preserving every logical ancestor/reparse check.
No identity/ACL/path/hash cache, skipped whole-journal validation or deadline increase. A speedup
or historical-cause claim requires actual evidence; do not infer either from source changes.

## Scope and baseline

Same sole active Track C worktree C:\cq\c14\d; accepted guard source5581136E,61inputs/48modules.
Every prior source/module/result and70linked fixture files are sealed in343-file archiveEE032295.
Fresh evidence root C:\cq\c14\e\path-guard-repair-v1. Do not write older sealed roots/worktrees,
original main or reference projects. Root owns docs, admission, integration and actual execution.

Only these two paths may change:
- src/Constellate.Recorder.Hooks/StandardCliLaunch.cs
- tests/Constellate.Recorder.Hooks.Tests/StandardCliRealPathTests.cs (new)

Expected source inputs become62, compiled modules48. No other production/test/config/profile/
contract/ledger/dependency/public-API changes. Existing diagnostics and four protection Facts stay
byte-identical. No transcript/key/user data or external code enters Git.

## Required behavior

Keep the same normalized full path and complete current-to-root ancestor walk. Each ancestor is
freshly observed on every invocation, with no cache. Use its one File.GetAttributes result for
the ReparsePoint check. Retain rejection of any existing leaf or ancestor reparse point, including
file/directory links, dangling links and a newly introduced link after an earlier accepted check.

Preserve acceptance of genuinely absent creation tails under normal ancestors. Catch only the
specific missing-file/missing-directory cases needed for that policy. Access denied, unexpected
I/O, invalid path and other unobservable states must fail closed; never general-catch them as
missing. Preserve normalization/root checks and avoid a fast path that skips ancestor traversal.
Microsoft docs explicitly distinguish missing and permission failures; Path.Exists recognizes
existing dangling links, so this equivalence must be demonstrated with actual native link tests:
https://learn.microsoft.com/en-us/dotnet/api/system.io.path.exists?view=net-10.0
https://learn.microsoft.com/en-us/dotnet/api/system.io.file.getattributes?view=net-10.0

No writes/repairs/deletes/moves in RealPath. Keep every caller, permission/ACL/owner/FullControl/
identity check, journal/hash/size/publication/receipt/recovery guard, original await/task, file
stream flag/share/buffer and10s/10s/1s owner /65s+80s writer /EventTimeout10 behavior unchanged.
Only the redundant existence query in this ancestor walk may be consolidated. Other leaf
existence requirements and every logical no-reparse check remain. Inspect all shared callers,
including creation, source capture, bridge, root/subagent metadata, handoff and journal recovery.

## Meaningful native filesystem coverage

Use disposable owned roots with real files/directories/links, no mocked filesystem or performance
thresholds. Keep artifacts and exact case identities. Add focused coverage of:
- Ordinary existing file/directory and missing multi-part creation tail under normal ancestors.
- File and directory symlinks with existing and absent targets: reject each leaf.
- Missing descendant below a directory-symlink ancestor, including a dangling target: reject.
- A first accepted missing tail followed by a newly created symlink at that same segment: a fresh
  second check rejects, preserving the link and target bytes/permissions. No cache or repair.
- Invalid/unobservable input fail-closed behavior where safely reproducible; any native fixture
  prerequisite is positively established, and source review must verify only missing exceptions
  are caught. Do not introduce a callback/mock abstraction just to mirror implementation.

Native symlink-creation failure is a prerequisite failure, not a skipped/passed protection test.
Use the existing non-elevated Developer Mode environment. Do not enable features, escalate UAC,
change accounts/privileges or alter real user data. No recursive cleanup; retain owned fixtures.
Windows evidence does not claim actual macOS/Linux behavior. Review platform exception semantics.

This is a performance/protection-equivalence repair: do not manufacture a RED by hardcoding
implementation counts or timing thresholds. The measured pre-change baseline is already sealed.

## Ordered verification and acceptance

Freeze final two-file diff/copies/full62inventory and unchanged operation/budget assertions. Both
independent actual-source correctness/design reviews precede test admission. Prepare fresh
Root-guarded build/test runners only; author must not execute. Actual ProcessStartInfo C14d working-
directory/Git-root/absolute-project checks precede Process.Start; original process/drains and
CreateNew evidence must be retained. Normal copied four-thread profileD22, short dt/dh, Relate08F3.

One build, then one focused --no-build/--no-restore invocation containing:
1. The exact five historical failed-method selectors from the accepted nine-row diagnostic:
   latency integration; synthetic writer; initial assumption importer/control; proposer; composition.
   This covers all eight prior failures plus the negative companion (nine rows).
2. All four CliLocalValidationProbeTests Facts.
3. All new StandardCliRealPathTests rows (N, declare exact names/count in final handoff).

The writer is already among the historical nine, so total expected13+N, no duplicate counting.
This restores the actual failure-method context instead of relying on the easier one-writer run.
Keep every old assertion/deadline and every failing original. Compare disclosed writer measurements
with the sealed baseline, without a causal/platform/capacity claim from unmatched executions.

After affected/protection checks pass and artifact findings close, run the full normal Hooks
component (expected413+N) once. Both final reviews then cover component/artifacts/protection
equivalence. Root integration and a fresh clean reviewed full qualification follow only after
that gate passes; preserve all pending docs/local changes/original failed runs. No unchanged
retries, selective omission, fallback source, widened deadline or unconfirmed source capture.
No actual model/harness/native GUI action. Whole C9/H15/D9/platform/human/release gates remain
open until their actual scope passes; overall76/91 and accepted33915cd/3,029 are not advanced
merely because this bounded repair passes. Root may refine N/runner details after the actual
source; material scope changes require a recorded disposition, not an implicit expansion.
