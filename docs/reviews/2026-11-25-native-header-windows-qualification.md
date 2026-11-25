# Native header repair: complete Windows qualification

25 November 2026. Clean native Windows source **2159c2b68f51473bb43a0f059807244552f18447**
passed the original full qualification once. Both independent final correctness and design
reviews accept the source, current outcomes, artifacts and preserved evidence with no required
findings. This accepts automated Windows qualification, not the unfinished native/human workflow
or release.

## Command and environment

```powershell
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
```

Fresh detached checkout `D:/cq/c13/v2`; original owner 8992 observed terminal exit 0. No retry.
Native Windows 10.0.19045, win-x64; PowerShell 7.6.9, SDK 10.0.404, non-elevated NoProfile.
Short TEMP/TMP `D:/cq/c13/u` were reapplied in this session. Before invocation, all 46 reviewed
pins and disposable Git-init, symlink create/read/delete and durable flush/rename/read checks
passed in both checkout and temp locations. Source HEAD, clean status and all pins remain
unchanged after the run. The original failed qualifications and local changes are preserved.

## Results: no failed stages

All twelve raw stage exits are **0**: SDK, Relate, restore, build, test, qualification checks,
helpers, kit build, kit verify, artifact failures, source HEAD and source status. The Release
build had **0 warnings and 0 errors**. All eleven suites completed with **2,980 passed,
0 failed and 0 unexecuted**. Raw outcomes, unique test IDs/executions, definitions and entries
were independently reconciled by Root and both reviewers.

| Suite | Passed |
|---|---:|
| CheckpointLab |61|
| App |563|
| Budget |247|
| Checks |31|
| Contracts |387|
| Memory |59|
| Mind Host |379|
| Mind |6|
| AHP recorder |585|
| Hooks recorder |337|
| Store |325|
| Total |2980|

13 qualification checks, 113 helper checks and 21 native failure-handling checks passed.
The deliberate native publisher failure returned 42 and its success control returned 0;
these are expected fixture outcomes, not failed qualification stages.

## Artifacts and bounded source comparison

Both original and relocated kits have the same complete 642-file inventories. Every declared
path, size and SHA256 was checked; 311 build inputs, seven public inputs and all 46 reviewed
pins match. The authored 21-event and store-recorded 22-event replays remain correctly labelled.
Both initialize no UI, pass with 24 rows, retain exact words/stale holders and establish original
child closure. No replay is presented as a new real Bitdeer/native-app/human run.

Relative to accepted 1b5c408: 614 payload files are byte-identical, 28 repository binaries and
symbols rebuilt, no added/removed payload paths, and no dependency/runtime/notice payload
change. Only MainWindow.cs and App.axaml changed within the published build-input set.
The eight new header tests and sixteen previously reviewed helper tests account for the
24-test increase; their final source is included in this clean solution execution.

The [bounded repair and component review](2026-11-25-native-window-input.md) retains the
prospective RED, intermediate counterexamples, exact source pins and EOF-only cleanup proof.
The clean qualification compiles the final test file after that cleanup. Its three source
files match accepted code commit 6e970b0 byte-for-byte.

- [Original qualification.json](D:/cq/c13/v2/.relate/native-qualification/e294cf5743ae442492398e3a9105ac82/qualification.json)
- Qualification JSON SHA256: `BBB5F58F40F96DDA68D522FDE272CC2D25CA35DF4B6C3AF7177753A9F38A76C6`
- Kit manifest SHA256: `FA1CFEEDEE77021CCD451CCEC336BC448748AF12EF78F84F321F0FA147929753`

## Preserved evidence and independent reviews

Root's full evidence verifier observed terminal exit 0, independently checking actual stage
receipts, all test identities, clean source and both complete kit inventories. Its accepted
prior implementation was adapted only for reviewed counts/pins plus the explicit NoProfile
field; no qualification rerun or weaker evidence assertion was introduced.

Private primary archive:
`D:/cq/c13/evidence/qualification-2159c2b-windows-preserved.zip`.
**818,447,355 bytes; 2,061 source files and 2,062 entries including the inventory**. SHA256:
`4D4E30120E759298E955FA438296C13DDEB706DD5136F6399126A44541CCA56D`.
All entries and retained originals were rehashed, with zero path/reparse/duplicate discrepancies.
The embedded inventory equals its sidecar. Every original remains.

Archive areas: Coordinator 23, Failure 681, PublishBuilds 9, Qualification 691, RelocatedKit
643 and ReplayRuntime 14 files. Unlike the preceding run's primary archive, this primary
inventory includes the entire actual publisher diagnostics tree: six stdout/stderr/exit
records, failed.txt, relate-acquisition.log and the 17-byte file-shaped diagnostics obstruction.
Its exact current nine-path set and original/archived bytes match; exits 0/42 are retained.
The preliminary seven-record total omitted the two other diagnostic records; inspection
corrected that verification assumption without changing or repeating qualification or archiving.

Correctness and design reviewers each independently inspected raw outcomes, source/pins,
artifacts and replay/failure witnesses, then streamed every archived file and retained original.
Both final engineering dispositions are **accepted, no required findings**. No new test,
qualification, GUI or model action was run by either reviewer. The new archive coverage closes
the prior publisher-log omission within this primary archive; older primary/companion evidence
is untouched.

The source/exit/archive receipt is
`D:/cq/c13/evidence/qualification-2159c2b-windows-final-receipt.json`; it binds original
qualification owner 8992, independent verifier 59727 and archive owner 26779, all terminal 0.
The coordinator's four earlier documentation edits were snapshotted and byte-preserved
through integration; no reset, stash or clean was used. Root README remains unchanged.

## Publication

Normal non-force publication advanced approved main from9f44358 to9965cae. All311 build
inputs and seven public inputs were compared with qualified2159c2b before push and match.
The remote receipt matched. The original C checkout was clean/onmain and fast-forwarded to
9965cae with clean status afterward; no reset, stash or clean, and ignored evidence remains.
The private publication receipt is D:/cq/c13/evidence/qualification-2159c2b-publication.json.
This report-only follow-up preserves the qualified runtime inputs and acceptance boundaries.

## Remaining acceptance

The actual reviewed Debug startup W01 shows the title overprint removed and all four caption
controls separate, retaining the accessible OS title. Physical Escape stopped Computer Use
during W02 observation before any repaired drag. W03-W08 are unrun; native validation remains
stopped pending the user's clarification. This qualification launches no GUI/model and cannot
substitute for those native interactions or the real joint workflow.

H15 remains open, with historical startup evidence only and no completed full functional
criteria. D9 is unassessed with its existing 85/100, category-floor, human-review and bounded
round requirements. Native GUI, new-person, current other-platform, rights/freeze and final
release gates remain open. The qualification truthfully retains **ReleaseReady=false,
NativeGuiAcceptance=false and NewPersonAcceptance=false**. Overall remains 76/91 milestones.
