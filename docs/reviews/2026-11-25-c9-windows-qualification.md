# Clean C9 Windows qualification: accepted

26 November 2026. The bounded prospective CLI outbox recovery increment is accepted by
independent correctness and design reviewers. Clean source `33915cd00f7ef6589e42bd59cf1c9c4482fa060c`
contains reviewed code `3c092ea627fc765008fb54529d02f5fe19455c1a`.
**3,029 tests passed, zero failed or unexecuted; all 12 stages exited 0.**
No required review findings remain for this increment. Whole C9 and native, human, platform,
H15/D9, freeze and release acceptance remain open.

## Command and environment

From fresh detached short checkout `D:/cq/c13/v3`, the original command ran exactly once:

```powershell
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
```

Native Windows 10.0.19045, PowerShell 7.6.9, SDK 10.0.404, Git 2.56.1.windows.1.
The actual NoProfile shell was non-elevated. Short TEMP/TMP `D:/cq/c13/u` were reapplied
in that shell. Disposable Git initialization, symlink creation/read/deletion and durable
flush/rename/read checks passed in both the new checkout and short temporary directory.
Cleanup remained confined to owned GUID probes. All 54 reviewed source pins matched before
and after, and the qualification checkout remained clean at the same commit.

A create-new invocation claim records one run. Original owner 42533 reached terminal exit 0;
Root verifier 34328 also reached terminal exit 0. Build: zero warnings and errors, 4m 41.86s.
All stage exits were 0: sdk, relate, restore, build, test, qualification-checks, helpers,
kit-build, kit-verify, artifact-failures, source-head and source-status.

| Suite | Passed |
|---|---:|
| CheckpointLab | 61 |
| App | 563 |
| Budget | 247 |
| Checks | 31 |
| Contracts | 387 |
| Memory | 59 |
| Mind Host | 379 |
| Mind | 6 |
| AHP recorder | 585 |
| Hooks recorder | 386 |
| Store | 325 |
| **Total** | **3,029** |

Every result/definition/execution/entry identity was reconciled. Hooks matches the exact
386 accepted component cases. Qualification checks: 13 passed; helper checks: 113 passed;
native failure-handling checks: 21 passed. **No failed qualification stages.** Expected
publisher exit 42 and success control 0 are passed failure fixtures, with original evidence retained.

## Result and artifact verification

[Actual qualification.json](D:/cq/c13/v3/.relate/native-qualification/328c1e0ebcdb430ba2bb9f6a99acae93/qualification.json)
SHA256: `F79F03F77759FB6F35BBF929CF19043DC776494CDA0E1246BFC292B49DF7F850`.

Both original and relocated kits contain the exact 642 payload files, sizes and hashes.
Manifest SHA256: `2FCC72890B0719002221B5379F0DFFCD777D254D913C793C44A8906D5061036D`.
All 313 tracked build inputs and seven public inputs match the reviewed source.
Compared with prior qualified `2159c2b`, 614 payload files are identical and 28 repository
outputs were rebuilt; no payload path or public input changed. Build scope adds only
`ClaudeCliOutboxRecovery.cs` and `CliOutboxJournal.cs`; existing runtime changes are confined
to `CliEventRecorder.cs` and `ClaudeSubagentHookFiles.cs`. No dependency/runtime/notice path changed.

Both replays pass with UI initialization false: 21-event **Authored design preview** and
22-event **Store recording**. Each verifies 24 rows, exact approval words, expected stale
holders and absence of the original owned child. These are no-UI replay witnesses.

## Sealed preservation and independent review

[Complete qualification archive](D:/cq/c13/evidence/qualification-33915cd-windows-preserved.zip):
818,506,103 bytes, 2,062 original files and 2,063 unique entries including the embedded inventory.
SHA256: `B3A74DFE303592A9E788A528B5B3542732531421359D37735B42D291873A889E`.
Archive owner 94190 and Root's separate archive verifier 27587 both completed exit 0.
Every archived entry and original was streamed, sized and hashed; the embedded inventory
matches the sidecar exactly. Exact area sets: Coordinator 24, Failure 681, PublishBuilds 9,
Qualification 691, Relocated 643 and Replay 14. No duplicate, missing or reparse entry.
All nine native publisher records are included, including original exits 0/42, six core logs,
the acquisition log, failed.txt and the 17-byte obstruction.

Independent correctness and design reviewers each rechecked source pins, all test identity
links, stage exits, both inventories, build/public inputs, replay/failure witnesses and every
archive/original byte. Both final dispositions: **accepted, no required findings** within
this bounded increment. Their work was read-only, without new tests, models or UI actions.
Raw coordinator records are sealed at `D:/cq/c13/evidence/qualification-33915cd-windows`.
Original receipts retain their historical pending status; later final dispositions are recorded
separately, outside sealed evidence. The engineering archive and all failed runs remain intact.

## History and limits

The same original owner was followed throughout; partial suite observations of 1/6/9/10/11
suites were retained in raw coordinator receipts. Silence did not trigger a retry. Before
qualification, main was freshly fetched from the approved remote and handover `8013a32`
was verified as an ancestor. Original C remained clean at `caf3ac8` during the run. Reviewed
publication uses a later documentation-only commit with build/public-input equivalence checks;
it does not relabel that documentation commit as the source of this qualification.

The historical frozen-v1 Proposer test failure remains **cause unconfirmed**, with its actual
source, module and fixtures retained. Current nonrecurrence and added safe diagnostics do not
establish its cause or prove it fixed. Required ordering, whole-journal race and foreign-reader
findings have separate reproductions and accepted fixes in the implementation record.

`ReleaseReady`, `NativeGuiAcceptance` and `NewPersonAcceptance` remain false. No new actual
model/harness request or native GUI interaction ran. Whole C9 lifecycle/file attribution/latency,
H15/D9, macOS/current Linux, human acceptance, feature freeze and release remain separate gates.
The prior `2159c2b` kit stays immutable for the paused native acceptance session.

## Publication

Accepted code and records were published by normal non-force push as
`a69d4c89ba9dab99417b68837b7071db58568099`. The five-document acceptance follow-up changes
no qualified build/public input. Original C was clean on main at `caf3ac8`; the initial
fast-forward guard refused a commit object not yet fetched into that separate repository,
before any merge. A safe fetch from the approved remote, exact remote-head and clean-state
guards then permitted fast-forward to `a69d4c8`. It remains clean; ignored galleries and
startup screenshot hashes are unchanged. No reset, stash or clean command ran. Original
failed qualification runs and sealed archives remain retained. A create-new publication
receipt is outside both sealed evidence roots.
