# C9 owned-file package: clean Windows qualification accepted

29 November 2026. Both independent correctness and design reviews accept gate08. Together with
accepted06/07 this closes all8/8 owned-file package gates. Whole C9 and final delivery remain open.

## What ran

From the fresh clean short checkout D:/cq/q1/c at
bcb90ccab5f29fc0459a473fca825a9239314840, Root ran exactly once:

```powershell
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
```

Native Windows10.0.19045/win-x64, non-elevated PowerShell7.6.9, SDK10.0.404 (global.json latestPatch),
short TEMP/TMP D:/cq/q1/t, shared packages. Disposable Git initialization and symlink create/read/delete
passed in this shell and were cleaned. The pinned Relate binary was checksum-verified and reused.
No model or native GUI launch was requested by this qualification. Original source/local/reference
files and both original failed qualification runs remain preserved.

Original47028, birth2026-11-29T13:18:29.3399231Z, returned0 at14:11:21.9897766Z.
Original wait and both output drains closed. Source HEAD/status stayed unchanged and clean.

Result: **3,511 passed,0failed,0skipped across11required suites; all12stage exits0**.

| Suite | Passed |
|---|---:|
| CheckpointLab |61|
| App |563|
| Budget |247|
| Checks |31|
| Contracts |387|
| Memory |59|
| Host |427|
| Mind |6|
| AHP recorder |585|
| Hooks recorder |820|
| Store |325|

13qualification checks,113helper checks and21failure checks passed. The actual native publish-failure
fixture executed; its expected subordinate exit42 is part of the passing nonpromotion check.
No qualification stage failed.

Both original and relocated642-file payloads match manifest
9A8DDC61AD3E575F3324BB4DA8BEF7E4AF3B26317A642528BEA6236A1E891342.
Both headless replay routes passed24rows, exact approved words, expected stale holders and original-child
absence. Authored design preview21events and store recording22events remain labelled separately;
UiInitialized=false. ReleaseReady/NativeGuiAcceptance/NewPersonAcceptance remainfalse.

## Evidence, reviews and preservation

Original result: D:/cq/q1/c/.relate/native-qualification/d66713a225804f75aca22f22c6ee247a/qualification.json.
Standalone copy: D:/cq/q1/e/qualification.json. SHA256
311FF9644CC168AF958FBCAA8C022A53CBAA7221D1485663E814DE27B99C89F8.
Outer command/owner/terminal and raw audit remain in D:/cq/q1/e.

Main archive D:/cq/q1/qualification-bcb90cc.zip contains2039original files/2040entries,818855282bytes,
SHA256B837580F656575A0C8E93DE87806D84D9C91531665D8BCDA558843794CBE0675.
The existing guarded archiver checked all source/copy bytes and rejects aliases/reparse entries.
All original evidence remains.

Correctness P2 preservation finding: the old five-area archive omitted the separate actual
.relate/replay-kit-builds tree, including original publisher diagnostics and the17-byte obstruction.
Closed with a tiny additive supplement, leaving the main archive unchanged:
D:/cq/q1/qualification-bcb90cc-publish-builds.zip,
SHA256BB225DEF725CF101247B23AE4726764A81E9B534F58F7783C13B3F15BE4B937C.
Its manifest binds the qualification/main archive/source, includes all9files/3359bytes and directory
inventory; all10ZIP entries and source bytes were verified. No source/test/qualification rerun.

Mechanical source binding: the four production files in the clean checkout differ from GREEN09 raw
hashes only by checkout CRLF-to-LF conversion (Options/Protocol/Run one CR each, Launch four).
Strict UTF8 LF-normalized text is equal and none has raw/verbatim string literals. Qualifier1014FCB7
is byte-identical. The earlier ten-file physical equality referred to As1-to-coordinator integration,
not this fresh checkout. No runtime semantic change or extra test run was needed.

Independent correctness native_window_correctness_review accepts the actual3511case union/linkage,
all12stages, both payload copies, replay semantics, failure diagnostics and supplemented preservation;
P2closed, no remaining required findings. Independent design native_ui_design_review accepts the same
Windows package and precise scope, no required findings. Unchanged implementation/guard reviews reused.

## Cleanup, timing and remaining scope

After completion/bindings,21generatedobj directories were removed (0.78GiB); after archive verification
and acceptance,21remaining generatedbin/obj targets were removed (6.21GiB). About7GiB recovered;
D:7.32GiB free at that check. Source stayedclean. .relate evidence, kits, replay/failure runtime areas,
both archives/supplement and the current native07runtime/original failed runs remain. No reference
repository or original checkout changed. Cleanup records are private under D:/cq/q1.

The whole original command took52m53s; the App suite accounted for20m28s, the clean build4m24s.
The runner's xUnitv3 executable and fresh Relate children confirmed active work; no timeout/profile
change or restart occurred. Keep affected checks proportional and reserve full qualification for its gate.

This accepts the Windows owned-file package8/8, not wholeC9 or final release. General Unicode/CRLF
fidelity, commit coverage, broader lifecycle/Git/harness maturity, nativeGUI/human/new-person,
current other-platform/native macOS and release requirements remain open as applicable.
No historical failure cause is retroactively inferred from this pass. Native07used4.49/5 estimated
provider allowance in total; actualbilling remainsunknown. This full qualification used no paidmodel.
Next: audit remaining whole-C9 requirements against the current maturity matrix and approved design.
