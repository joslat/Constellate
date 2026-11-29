# Current Git/App Windows verification: additive completion

29 November2026. Current clean source f1de0db83f8f638c76d7009a389b66488484ce39,
product c3208982ea90a3235c91068d7dc89a1bd474a4c4. Native Windows10.0.19045/win-x64,
normal non-elevated PowerShell7.6.9, SDK10.0.404, short D:/cq/q2/c and TEMP/TMP D:/cq/q2/t.
No model or GUI launched. Git initialization and symlink create/read/delete prerequisites passed
in the original shell and again in the completion shell. Original checkout, references and
earlier failed runs are unchanged.

## Original command: failed on disk capacity

Ran once from the frozen clean checkout:

~~~powershell
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
~~~

Original PID28996, birth20:12:20.0957319Z, ended exit1 at21:15:17.4697340Z. Original wait
and stdout/stderr drains completed. Its immutable report remains Passed=false,
FailureStage=artifact-failures. Test-ReplayKitFailures.ps1:155 Copy-Item failed with
"There is not enough space on the disk" while copying the tampered kit. No product assertion
failed. Source-head/status stages were not reached in that original invocation.

[Original qualification.json, Git LF export](../acceptance/evidence/2026-11-29-git-app-qualification-original.json),
Raw report SHA256:0901DFE90D44542C989C88254C96A36FFBC7889C9F82E83D35FD72907F58EB05.
Private original root:
D:/cq/q2/c/.relate/native-qualification/89d07dde0d064880877ab6bbf24b8734.

All eleven solution suites passed3657/0/0, linked identities/definitions/counters reconciled:

| Suite | Passed |
|---|---:|
| CheckpointLab |61|
| App |574|
| Budget |247|
| Checks |31|
| Contracts |413|
| Memory |59|
| Host |462|
| Mind |6|
| AHP |585|
| Hooks |865|
| Store |354|

Qualification regressions13/13 and helpers113/113 passed. Native kit build exited0,642payloads,
manifest SHA256B2110BDDFC6778D3F3327E36AA2C67D01CED21FE02FB82C593221B6AA536BD18.
Both relocated headless replays passed: authored21 and historical recording22events,
24rows/exact human words/expected stale holders/passing provenance/original Relate absent.
UiInitialized=false; these are replay evidence, not a current live/native-human story.

## Bounded recovery: unchanged failure suite and final guards

Both independent reviewers accepted the recovery scope before execution: preserve the failed
run and source/module bindings, reclaim only inactive generated outputs, fully rehash both
642-file kits, rerun the existing whole failure suite unchanged against the same relocated kit,
and execute the original-equivalent final source guards. No full-suite repeat or new framework.

~~~powershell
pwsh -NoProfile -File tools/release/Test-ReplayKitFailures.ps1 -KitDirectory D:\cq\q2\t\constellate-replay-kit-c3b2fcd3ca53447ea772209b57a6fd50\kit -ManifestSha256 B2110BDDFC6778D3F3327E36AA2C67D01CED21FE02FB82C593221B6AA536BD18
git -C D:\cq\q2\c rev-parse HEAD
git -C D:\cq\q2\c status --porcelain=v1 -z --untracked-files=all
~~~

Original completion exec60125 ended0. Existing failure suite passed21checks, including actual
native publish-failure fixture, exit42/nonpromotion/original diagnostics, diagnostic-write
obstruction, original manifest refusal, payload tamper and traversal refusal. Both final Git
commands exited0; HEAD exactly matched the prior captured output and status remained zero bytes.
Both original and relocated642-file payload inventories were fully rehashed before the attempt,
matching declared paths, order, sizes and every digest. The original failed report hash remained
unchanged after completion.

[Separate additive completion.json](../acceptance/evidence/2026-11-29-git-app-qualification-completion.json).
Raw completion stage logs and preflight: D:/cq/q2/e/completion.
Failure-suite evidence: D:/cq/q2/c/.relate/replay-kit-tests/2837b10750be4353af521165efe3a556.

This establishes complete required Windows engineering coverage compositionally, with
both final independent evidence reviews accepted. It is not a single full-command pass. Preserve
the original failed report and the separate successful completion; never rewrite one as the other.

## Preservation and cleanup

Before deletion, all original qualification logs/TRXs were copied outside the checkout, frozen
source was archived (1071entries; SHA256F75A9CD96A8454384E984B4D5AE910D7198A06F3BA2A631B730D245F9244929C),
and317own product/test modules and metadata were copied with exact hashes. This is not a
self-contained test runtime. The incomplete original failure subtree and both kits remain.

After original process closure,47literal tracked-project bin/obj directories were checked for
bounds/redirects and reclaimed:7,768,817,845logical bytes. One Hooks obj directory containing
seven remaining test symlinks is retained. Five disposable links were previously removed
nonrecursively with target hashes unchanged; an already-missing sixth target stopped that
attempt before recursive deletion. The remaining linked directory was excluded from cleanup.

The historical q1 archive was temporarily buffered on C to preserve frozen q2 while D was full.
It was returned to exact D:/cq/q1/qualification-bcb90cc.zip,818855282bytes,
SHA256B837580F656575A0C8E93DE87806D84D9C91531665D8BCDA558843794CBE0675.
Both size and hash were verified before deleting the temporary C file and empty buffer folder.
ReturnRequired=false. Evidence: D:/cq/q2/e/failed-run-preservation.json,
generated-output-cleanup.json and temporary-archive-buffer.json. D had about6.61GiB free after
the successful completion's fresh719MB tampered-kit copy; C had about41.9GiB.

## Final review and remaining gates

Correctness: native_window_correctness_review FINAL_ACCEPT, no required findings.
Design: native_ui_design_review FINAL_ACCEPT, no required findings or scope-wording errors.
Both independently verified actual solution rows, failure checks, source guards, kit bindings,
preserved modules/source, report copies and restored historical archive.

No current native GUI/mouse/title-bar/DPI, actual human composer/usability, complete current
joint harness case, native macOS/other-platform, new-person, freeze or release acceptance ran.
ReleaseReady, NativeGuiAcceptance and NewPersonAcceptance remainfalse. App574automated passes
do not establish that all designed controls are implemented or render properly. Dictation and
Codex handover remain unavailable; global home workspace registry is deferred. D9 is unscored:
85required, every category at least3/4, no critical/high defect, actual user review and both
independent visual reviews, maximum two fix rounds. Overall76/91 and H15six/eight remain.
## Raw evidence and Git export bytes

Git normalizes tracked JSON text to LF. The linked report exports preserve all JSON values,
while raw reports and their original hashes remain immutable in private evidence. Both committed
Git blobs were compared byte-for-byte with LF-normalized raw reports; parsed JSON is equal.
Working exported files were then made explicitly LF as well. No source, tests or stage results changed.

| Report | Raw SHA256 | Git LF export SHA256 |
|---|---|---|
| original | 0901DFE90D44542C989C88254C96A36FFBC7889C9F82E83D35FD72907F58EB05 | 42E23B088AEB86C8AA59C2462A1C7D5DB7C4088BBF0DF43EC7EC598CED17B408 |
| completion | A002E8B9913806E5628D772C6A96F3D733177341BE6516EFD5A5F46B96377706 | 7F886E40C6FC0A66CB0FBB5C2A874183C4A51FB9E786105F4A9D41ABA58436BE |
