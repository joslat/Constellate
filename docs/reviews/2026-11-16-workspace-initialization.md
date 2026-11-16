# B7 workspace initialization: implementation and evidence

The active first slice follows [the scoped brief](../tracks/B-workspace-initialization-increment.md).
It does not close full B7: .mind restoration, stable App reopening, imported provenance and
hand-edits-as-proposals still require coordinated integration. Production hooks remain C9 work.
C7 source remains quota-blocked; this package makes no model call or native UI launch.

## Owned baseline and behavioral RED

The clean mind-host worktree fast-forwards to main b69f7fd. Only Mind.Host source/tests and its
component documentation are owned by this implementation. Actual root configuration and other
tracks are left to the coordinator.

Owner's actual RED command:
`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --filter FullyQualifiedName~WorkspaceInitializationTests --logger "console;verbosity=normal"`.
Original71168 terminates exit1:2 failed,0 passed. The tests compile successfully; init currently
returns usage exit2 instead of the required setup result, and the env-handoff mode likewise
returns usage rather than the recognized fail-closed path. These are feature requirements,
not a claimed pre-existing successful init. Earlier missing-assets/restore-access failures are
not counted as behavioral RED. Approved ordinary restore succeeds before this run; subsequent
checks may use --no-restore. No Copilot/model runtime is launched.

## Early design advice

Read-only design review finds the first slice cohesive. Reuse the existing descriptor/bridge
validation rather than introduce another authority layer. Keep the private descriptor environment
on one trusted chat's child process, never a shared workspace/editor environment. Generated files
are not attachment or delivery. At freeze verify home-versus-worktree paths, original-byte checks,
no newer-edit overwrite during partial recovery, bounded env names, missing handoff and wrong-
session rejection. Full initialization requirements remain open; no code review closure is claimed.

Implementation is active. No green test result, final source review, integration or actual init
acceptance is claimed yet. Exact final commands and omissions will accompany the frozen candidate.

## Corrected focused checks and active full suite

Owner's first focused run99201 is terminal with23 passed/1 failed: the failure is owned synthetic
Git-fixture cleanup on read-only object files after the assertions. It is retained and not called
a product regression. The owner repairs cleanup and adds a direct regression for JSON insertion
when an unrelated object follows mcpServers. Final source/checks then include publication-token/
cancellation cases; no unrelated test broadening or native model request is used.

Corrected focused original75491 terminates exit0:34 passed,0 failed,0 skipped,8.8278seconds tests.
The full Host original49288 is running with
`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --logger "console;verbosity=normal"`.
Retain that original handle. Existing real Relate/HTTP integration is included; no Copilot SDK
runtime/model or native UI is invoked. Final exact source scope, review freeze and integrated
acceptance remain pending. The component report will record all exact focused commands/results.

## Initial six-file freeze and source findings

Owner full original49288 is terminal exit0:118 passed,0 failed,0 skipped,9.13seconds. Focused
original75491 is terminal34/0/0. All six source/test/component-document hashes are supplied and
Root independently verifies them at worktree baseb69f7fd. Candidate is uncommitted/index empty;
new files are reviewed in full, not omitted by relying only on tracked git diff.

Initial design review requires two repairs. Correctness independently corroborates the first:

- Medium, WorkspaceInitialization.cs26-31: containment alone accepts core.worktree redirected
  to an ancestor of the requested repository. Missing checkout/.git is accepted by the generic
  path check, permitting config writes outside the intended checkout. Positively bind a real
  ordinary/linked Git marker to the discovered GitDir/common home; add an ancestor case proving
  no outside writes. Existing sibling-redirection coverage is insufficient.
- Low but required behavior, WorkspaceConfiguration.cs54-75: fence tracking stores only its
  character. An outer four-backtick example containing an inner triple fence can expose a false
  standalone @AGENTS.md import. Track opener run length and valid close syntax, with comments
  handled outside fences; add preservation/idempotence coverage without a Markdown framework.

These are reasoned source findings, not executed reviewer regressions. No actual Root config is
changed. Initial design review otherwise finds the six-file plan/apply, displaced-byte recovery,
private storage, scoped env handoff and open full-B7 boundaries cohesive. Correctness is finishing
its remaining source check; owner repair and new frozen-source reviews are required before merge.

Initial correctness completes with four consolidated required findings (three Medium, one Low),
including the shared Git binding and design fence findings above. Two additional Mediums:

- Existing File.Replace consumes the only <id>.desired recovery snapshot. Retain immutable desired
  bytes and publish a separate exclusive flushed copy. Tests must retain original, desired and
  actually displaced versions through conflict/later edits, without automatic rollback.
- A Windows displaced backup is the renamed original and can retain its old broad DACL. A private
  parent directory alone does not restrict that existing child. Explicitly protect the backup,
  including error paths when it exists, or fail without claiming private retention. Keep bytes
  and leave the working target's permissions alone. Add a controlled broad-read original ACL
  regression. [Microsoft's file-security reference](https://learn.microsoft.com/en-us/windows/win32/fileio/file-security-and-access-rights)
  explains creation inheritance versus rename/move and child-object access.

All six original hashes/scope/whitespace checks pass; neither reviewer executes code. Root starts
the owner repair for all four findings.
Focused failing regressions, fixes, affected/full Host checks and both frozen-source rechecks are
required. No actual Root initialization is run before acceptance.

## Corrected immutable source candidate

Owner commit8b1f1702025e6e99a7c7c6abf9569ad6da5831e5 onb69f7fd changes exactly the same six
owned files. Worktree/index and cached/committed whitespace guards are clean. Repair regressions
compile and reproduce5 failed/3 passed,2.58seconds: ancestor scope, two fence/comment examples,
consumed desired recovery bytes and broad displaced Windows access. Target ACL preservation
already passes. No setup/compilation failure is counted as RED.

Corrected focused original81767 terminates exit0:39/0/0,9.74seconds. Full Host original27895
terminates exit0:123/0/0,10.19seconds. Exact commands and historical runs are in the component
document. The final documentation result update follows the final source test; no unchanged
suite is repeated for that update. No worker test handle remains live.

Design/lifecycle recheck independently closes all four findings at the immutable commit, with
no remaining required issues. Source/tests demonstrate Git binding, fence lengths, immutable
desired plus actual-displaced retention, private Windows backup error/success paths and untouched
target ACLs. Existing authority/lifetime and configured-unbound limits remain. Reviewer runs no
code. Final correctness closure and Root integration/replay/platform checks remain outstanding.

## Required Unix publication repair

Final correctness independently closes all four original findings at8b1f170, but identifies one
new **High** platform-integrity issue. The pinned .NET10 Unix implementation of File.Replace
links/copies the old destination to the backup, then separately renames the staged source over
the destination. A concurrent atomic-save between those operations can be lost while backup
comparison still sees the originally planned bytes. The publication file's mode also replaces
the target's mode, potentially widening a0600 credential-bearing file to0644. If an unsuccessful
replace leaves a hardlinked backup, chmod of that backup can affect the current target.
[Pinned runtime source](https://raw.githubusercontent.com/dotnet/runtime/v10.0.14/src/libraries/System.Private.CoreLib/src/System/IO/FileSystem.Unix.cs).

This is a source-reasoned finding; no Unix execution or new failing regression is claimed.
The Windows39/123 results remain valid within their scope and do not prove this branch safe.
The owner is activated to implement a small proven platform publication boundary with atomic
displacement and mode preservation, failing safely where the primitive is unsupported. Existing
Linux/macOS initialization support remains a requirement. Preserve immutable expected/desired
bytes and actual displaced data, with no automatic rollback over a later user edit. Both final
reviews and affected/platform checks are required before acceptance. No actual Root init,
merge, SDK/model request, native UI or reference-project action occurs for this finding.

## Atomic-exchange repair: Windows checks settled

The owner adds one private UnixFileExchange helper, expanding the total source slice to seven
owned paths. Linux uses renameat2 with RENAME_EXCHANGE; macOS uses renamex_np with RENAME_SWAP.
There is no ordinary-rename/copy/delete fallback. The planned Unix mode is captured, checked
for concurrent change, applied to the publication copy and verified before exchange. Successful
exchange leaves the actual displaced inode in the private publication slot; no Unix chmod of
that displaced/live file or automatic swap-back occurs. Immutable originals and desired bytes
remain separate. Two owned private probe slots check exchange support before managed publication.
This preserves Unix mode bits; arbitrary ownership, ACL or extended-attribute preservation is
not claimed. Primary references independently checked by Root:
[Linux semantics](https://man7.org/linux/man-pages/man2/rename.2.html),
[Apple flag and ABI](https://raw.githubusercontent.com/apple-oss-distributions/xnu/main/bsd/sys/stdio.h).

Owner command:
`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~WorkspaceInitializationTests|FullyQualifiedName~GeneratedPortableArguments" --logger "console;verbosity=normal"`.
Original71991 terminates exit0:44 passed/0 failed/0 skipped,11.12seconds. Full Host command
recorded above, original86947, terminates exit0:128/0/0,10.12seconds. An earlier CA1416 test
callback compile error is corrected; it is not behavioral RED. Both original handles are settled.

Five Linux/macOS-only test bodies return at their Windows guards: restrictive-mode/recovery,
atomic-save B/C race, mode-only conflict, failed exchange integrity and native two-slot exchange.
The runner counts those entries as passed; their Unix assertions did not execute. The other39
focused cases exercise Windows/managed/Git/HTTP behavior, including both Windows DACL paths.
Actual Linux/macOS execution remains required. The owner is freezing the candidate; both final
source rechecks, Root integration/replay/platform checks and full B7 acceptance remain open.

The owner freezes correction678c6c8232ff6b77397758a6baf9613ac12ef190 atop8b1f170.
Root independently confirms clean worktree/index, exactly seven total candidate paths versus
b69f7fd, whitespace exit0 and new helper SHA-256
243CCE9BD455476246ED50905B89BD78F75C63FA558B68CD026197177DEEA3FC.
Both independent reviewers are activated on that immutable source. No reviewer closure or
actual Unix execution is yet claimed.

Both source rechecks close at678c6c8 with no remaining required findings. Correctness confirms
the exact ABI/flags, mode participation, actual displaced-byte retention and no unsafe fallback;
design confirms the single private helper, unchanged Windows path and bounded responsibilities.
Both inspect the immutable seven-path candidate, clean scope/index and whitespace without
running builds/tests/native actions. The original four closures stand and the High Unix issue
is addressed in source. This permits integration and actual platform verification; it does not
establish Unix execution acceptance or full B7 completion.

## Integrated verification underway

Root saves the source-review evidence atbe7cd1a and merges the exact seven owned paths with
`git merge --no-ff 678c6c8232ff6b77397758a6baf9613ac12ef190` atf69f18e. No merge conflict
or unrelated source change occurs. The root worktree is clean immediately after merge.
`dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"`
starts as original51426 and remains live. Retain that original handle; no terminal result is
claimed yet. No concurrent Root build/replay or worker-handle polling occurs. Actual Root init
is still unrun; authored replay and current-platform CI acceptance follow the solution result.

Root independently matches all seven integrated file hashes to reviewed678c6c8. Original51426
terminates exit0:11 suites,1,372 passed,0 failed,0 skipped. Suite totals: Fixture61, App297,
Budget72, Checks31, Contracts123, Memory1 (scaffold), Host128, Mind6, AHP585, Hooks4, Store64.
Five Unix-only Host bodies still return on Windows; the passing runner total is not actual
Unix execution proof. `./demo/replay.ps1 -Verify -Moment Passing` starts original70419 in
terminal-only mode and remains live. Retain that original handle; no replay result or current
platform acceptance is claimed yet.

Authored replay original70419 terminates exit0. Root checks all21 receipts are committed and
projections applied, onlychat1 is stale, passing provenance identifies ImportBatch.cs@2 and
checkpoint-r2 with the expected literal words, Origin is Authored design preview and
UiInitialized=false. This command runs no recovery check or harness. A separate scoped CIM
read confirms exact reported child44164 remaining0. Integrated local verification is complete;
the previously approved reviewed push to private main will start current-platform CI. Linux/
macOS execution and full B7 remain open. No actual Root initialization has run.

Root saves local solution/replay evidence at22fe679e91b4ba2a14ed3376ac87dc57f5c308b2.
The exact configured origin is the previously approved private Constellate repository; a
read-only GitHub branch check confirms expected prior mainb3caf23. `git push origin main`
terminates exit0, publishing b3caf23..22fe679 with no force or account/settings change.
[Original CI43970364442](https://github.com/joslat/Constellate/actions/runs/43970364442), attempt1,
is observed in progress at exact pushed SHA: Windows133660613002, macOS133660612661,
Linux133660612998. Retain these original jobs. No current-platform outcome, native Unix
compatibility or full B7 acceptance is inferred from startup/progress status.

## macOS CI failure: fixture ancestry investigation

Original mac job133660612661 is terminal failure. Root reads its decoded log: all11 suites run,
1,351 passed/21 failed/0 skipped. Host has107 passed/21 failed; every other suite passes.
The failing initialization and generated-argv cases mostly throw initialization_conflict at
RealPath83, called by PlanAsync23, before publication. The fixture constructs its root directly
under Path.GetTempPath. Existing in-repository hook/recorder fixtures explicitly canonicalize
temporary-directory ancestors for macOS's /var -> /private/var alias. This is a source-backed
diagnostic lead, not yet a demonstrated corrected runner result.

The owner is activated to diagnose and repair owned fixture ancestry with a meaningful alias/
redirect regression, preserving production rejection of arbitrary redirected paths. Correctness
is separately auditing the boundary. Direct native two-slot exchange and failed-exchange-mode
tests are not among the failed names; full Unix initialization acceptance remains unproved.
Original Linux133660612998 and Windows133660613002 are still live. Retain those jobs and all
failure evidence; do not rerun the unchanged mac job. No actual Root initialization is run.

Original Linux133660612998 completes success. Root reads decoded logs and verifies11 suites,
1,372 passed/0 failed/0 skipped, Host128, plus build/freshness. The five Unix-specific bodies
do execute on Linux and cover actual native exchange, restrictive mode, B/C preservation,
mode-only conflict and failed-exchange integrity. This establishes Linux execution within those
tests, not macOS initialization or full B7. Original Windows133660613002 remains live. Owner's
repair design is test/component-document only: canonicalize every existing temp-base component,
retain the physical base for exact direct-child cleanup, and prove physical initialization
succeeds while the same repository through an owned ancestor alias is rejected without writes.
Production path validation and native ABI code stay byte-identical. The exact macOS alias path
remains unreported; do not turn the /var hypothesis into a claimed observation.

The owner reproduces the causal boundary with a controlled owned Windows junction regression:
terminal exit1,1 failed/0 passed,1.04seconds, RealPath83 -> Plan23 before the factory fix.
The fixture owns the link, physical target and nested child, removing the known link only
nonrecursively. This is behavioral RED, not setup failure or actual macOS execution. The owner
now implements the test-only physical-base/cleanup correction before affected/full Host checks.

## Reviewed fixture-only correction

The owner freezes e9c2388cacd7a4d36b3e5a731f9e5fbfa79bd519 versus678c6c8: exactly
WorkspaceInitializationTests.cs and its component document; production/native ABI diff is empty.
Root independently reads the full diff, verifies clean worktree/index, whitespace0 and test SHA
35F7B9BB8ED3F4C0634EA3141EFB37DF2D5F9C7ECAB21C267F60255C35F3C5AB.
The original affected78217 terminates0:45/0/0,10.05seconds; fullHost75616 terminates0:
129/0/0,11.45seconds, using the prior recorded focused/full commands. Five Unix-specific bodies
still return on Windows; no corrected macOS execution is claimed.

Both independent source reviews close with no required findings. The private fixture resolver
walks all components, restarts for links in a target's ancestry and stops after40 resolutions.
Cleanup retains the physical base, requires exact direct-child ownership and refuses a reparse
root. The owned nested-link regression initializes its canonical child, rejects the raw alias,
preserves MCP bytes, disposes the child before nonrecursive link removal and verifies the physical
base is empty. The exact actual macOS alias stays unreported. This permits Root integration and
corrected platform verification; it does not accept macOS or full B7.

Root commits current failure/review evidence atcd72ecf and merges only the two reviewed paths
at69bbe46. `git diff --exit-code 22fe679 HEAD --` the four production initialization/CLI/native
source files returns0. The affected integrated command
`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"`
is original11526 and terminates exit0:129 passed/0 failed/0 skipped,9seconds tests. No worker
test handle is polled by Root. Five Unix-only bodies still return on Windows.

For this test/component-doc-only correction, Root runs the affected Host suite and retains
prior full Windows1,372, Linux1,372 and authored-replay evidence with their exact source scope;
it does not claim a new local full-solution or replay run. A fresh changed-source CI push will
exercise the corrected fixture and full solution on all three platforms. The original mac
failure and still-live Windows133660613002 are retained, without cancellation or unchanged rerun.

Root records the affected integrated result atbe3c6b1b5946e57a27b81dd89ac2bd44fcc105c3;
`git push origin main` terminates0, publishing22fe679..be3c6b1 to the already-approved private
destination. [Original corrected CI43972294710](https://github.com/joslat/Constellate/actions/runs/43972294710)
attempt1 is observed live at that exact source: Windows133667286510, macOS133667287084,
Linux133667287094. The prior Windows133660613002 is separately re-observed live and retained.
This is a new reviewed source correction, not an unchanged retry. No corrected platform result
or full B7 acceptance is claimed. Root has no remaining local test/replay process handle;
source verification continues against the original CI jobs.

Prior Windows133660613002 finishes success without cancellation/restart. Root reads decoded
logs:11 suites,1,372/0/0, Host128, build/freshness pass. Prior run43970364442 is now fully
accounted for: Windows/Linux pass and macOS retains21 Host path-guard failures. Corrected
run43972294710 is separately re-observed live: macOS in Test, Linux in Build, Windows in Restore.
No corrected platform outcome or full B7 acceptance is inferred from those intermediate stages.

Corrected original macOS133667287084 completes success atbe3c6b1. Root reads decoded logs:
11 suites,1,373 passed/0 failed/0 skipped, Host129, build/freshness pass. The five Unix-specific
bodies and nested symbolic-link fixture regression execute on macOS; previously failing
initialization/bridge-argv cases now pass. This proves corrected macOS execution in the tested
scope, without inventing the exact earlier alias path. Original corrected Linux133667287094
and Windows133667286510 remain live; all-platform slice acceptance and full B7 remain open.

Corrected original Linux133667287094 completes success atbe3c6b1. Root independently reads
decoded logs:11 suites,1,373/0/0, Host129, build/freshness pass. Native Unix and owned-alias
fixture bodies execute on Linux as well as macOS. Only original Windows133667286510 remains
live. Retain it and inspect its terminal outcome/logs; no all-platform or full B7 acceptance yet.

Corrected Windows133667286510 completes success. Root verifies decoded11suites1,373/0/0,
Host129 and build/freshness. Original corrected run43972294710 is terminal success, attempt1,
at exactbe3c6b1b5946e57a27b81dd89ac2bd44fcc105c3. No original job was cancelled/restarted.
This closes the pending platform execution evidence for that source and preserves prior failures.

Root subsequently applies the reviewed initializer to the actual repository under its normal
owner identity and verifies a second byte-identical configured_unbound result. Both actual
generated-content reviews close. A separate inherited-permission regression is then observed on
the replaced AGENTS file and reopens permission-preservation acceptance before further B7 work.
The sandbox's earlier Git ownership decline is a different, measured identity restriction.
See the [current focused permission report](2026-11-17-inherited-permissions.md) for commands,
observations, scope limits and repair. No full B7/attachment/live-loop completion is claimed.
