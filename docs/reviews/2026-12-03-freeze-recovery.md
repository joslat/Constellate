# Freeze recovery and standalone source rehearsal

## 4 December recovery of the e662b83 Windows walkthrough

The current Windows walkthrough and its source checkpoint restored into a
standalone checkout on D:. The Git bundle restored `c8e75f9`, which
includes the current shortcut pins and first-party startup evidence.
Strict Git integrity, the commit and tree, and all 1,279 tracked file
bytes passed. The restored source contains the packaged `e662b83`
revision and has a clean working tree.

The private ZIP restored and reverified 822 files. It holds the original
140-event j11 recording, the 121-file viewer and its binding, the
696-file Windows engineering kit and its manifest, pinned Claude Code
2.1.334, and the expected Relate proof. The original input hashes matched
after restoration, and all 822 restored files still matched after use.

| Private local artifact | SHA-256 |
| --- | --- |
| `main-c8e75f9.bundle` | `B38FC2E0DC996AA058FCCDE3A717B42375521937D8D838B24C78525D541158CF` |
| `private-windows-inputs-c8e75f9.zip` | `6A9F6F22DB265106A18225616B1A352F4E7C80FEE7738300F1F5AC809C36B73A` |
| `restore-runtime/verification.json` | `3738D767113432831171F439A36AD431FD9CB6B4A87035958B46AB800380DB90` |

From the recovered checkout, the participant launcher verified the
disconnected, read-only viewer and generated a blank observation sheet.
The progress check and named H10 kit preflight passed. The packaged
direct Claude launch path opened and reopened a disposable workspace with
the same identity and zero Claude starts. The recorded replay applied
22 events, recovered 24 rows, and closed its Relate child. A direct
read-only query on a cloned `.rl` matched the expected proof byte for
byte and preserved the snapshot.

These were the commands used on the clean `c8e75f9` source checkpoint.
The backup, verification outputs and SHA-256 list remain private on D:.

```powershell
$recovery = 'D:/Constellate/runs/Constellate-E662-Release-Recovery-20261204'
python (Join-Path $recovery 'Build-Recovery.py')
pwsh -NoProfile -File (Join-Path $recovery 'Verify-RestoredWindows.ps1')
```

Both commands and all seven recorded child checks exited 0. The check
was headless and executed zero model turns. The five-task human
walkthrough, formal freeze and H10 recording remain open.

## 4 December recovery of the current Windows viewer and live kit

The `21ef8c0` main checkpoint and the then-current `1b8a500` Windows
participant viewer and live kit restored into a fresh checkout on D:.
Git verified the standalone bundle, strict object integrity, the commit
and tree, and all 1,278 tracked file bytes. The private ZIP restored 816
expected files. It carries the original j11 recording, the 121-file
Conversation viewer and binding, the 690-file engineering kit and its
manifest, the pinned Claude executable, and the expected Relate proof.
Original and restored input hashes matched.

| Private recovery artifact | SHA-256 |
| --- | --- |
| `main-21ef8c0.bundle` | `C6AD1CAFFFA089A95FEFC0F0DBCB42B76AFF02DCA0AEBBEF3EC9B3D0F4E6230C` |
| `private-windows-inputs-21ef8c0.zip` | `E04627226BF2EEEE96D25A9FFF89C800F1073D33369E65506F3F2B474049222B` |

The restored launcher verified all 140 saved events in disconnected,
read-only mode and generated a blank observation sheet. The restored
progress check and `-FrozenSource 1b8a500 -VerifyOnly` passed. Separate
headless startup and reopen checks kept the same disposable workspace
identity and started zero Claude sessions. The restored public replay
applied 22 events, recovered 24 rows and closed its Relate child. A
read-only query on a newly cloned `.rl` matched the expected proof and
preserved the snapshot hash. All 816 restored file pins matched again.

```powershell
$recovery = 'D:/Constellate/runs/Constellate-Current-D9-Recovery-20261204'
python (Join-Path $recovery 'Build-Recovery.py')
pwsh -NoProfile -File (Join-Path $recovery 'Verify-RestoredWindows.ps1') -EvidenceDirectory restore-runtime-retry
```

Both final commands exited 0. The first runtime verifier wrongly tried
to parse the shortcut's formatted PowerShell output as JSON. The retry
read the typed object directly. Both attempt directories are retained.
Use `SHA256SUMS.txt` in the recovery folder before cloning the bundle and
extracting the ZIP into a fresh checkout. The refreshed backup stays
private on the same PC. No UI window or model ran. Human D9, formal
freeze selection and the fresh H10 recording remain open.

3 December 2026. The source checkpoint is
`4e7d9dd6c6a4fa2138fab02e109ea4f2e4f68bea`, with tree
`0e80150cfeae36a8dbdd43fd42829a6d508f9e7b`. Product, test, fixture, demo
and release-tool inputs match the qualified `c434a89` revision. The later
changes are documentation and evidence updates.

## Private Windows recovery rehearsal

`main-4e7d9dd.bundle` restores the original `main` history in a fresh
bare repository. The restored commit and tree match the source, the
bundle supplies its own objects, and strict Git integrity checks passed.
Its SHA-256 is
`4452B2FB282F8720EC7112D7C5D094AA1546BF899650E99EF2C9A6DD020FB23D`.

The separate `private-windows-freeze-inputs.zip` restored 795 files with
matching hashes. It contains the Windows kit and its manifest, all 121
saved-history viewer files, the genuine j11 export, the pinned managed
Claude executable, the recorded Relate snapshot and the demo rehearsal
video. Its SHA-256 is
`CBB1725EC1E1D03B1A9E76F8BB9F86F3404BE6807523C9AD57E363C4E41EE088`.
The archive keeps the workspace-relative paths in its recovery index.

The restored viewer verified all 140 j11 events with one pending request
at event 95 and a disconnected composer at event 140. The restored App
passed `--verify-live-startup` twice, reopening the same test workspace
identity. Both runs reported zero Claude starts and role results, no UI,
and completed disposal. The restored Relate CLI returned the identical
read-only proof row from the restored `.rl`. Every restored artifact
matched its original digest after the checks.

```powershell
python .relate/takeover-backup-20261203/freeze-preflight-4e7d9dd/verify_recovery_backup.py
python .relate/takeover-backup-20261203/freeze-preflight-4e7d9dd/check_restored_inputs.py
```

The commands above produced the recorded receipts in a fresh destination.
Keep the private archive and the source-only publication rehearsal in
their respective directories. The Windows recovery files stay on C:.
Installed prerequisites, account credentials and the working stores need
their own recovery procedures. D9 and H10 still require the actual
human review and live composer action.

## 4 December participant kit recovery

The current participant rehearsal was restored on C: from two private
files in `.relate/takeover-backup-20261203/d9-participant-13ccd3a`.

| Artifact | Contents | SHA-256 |
| --- | --- | --- |
| `main-13ccd3a.bundle` | Original `main` history through `13ccd3a`, including the current D9 operator and progress files | `BD522A8E049E9E105D13CE7CFB35BBF4975936717696CF75998A18E79BACD31E` |
| `private-d9-participant-inputs.zip` | Exactly 123 files at their checkout-relative paths. The 121-file `850b624` viewer, the reviewed binding, and the original j11 export | `14A17F6DA51D425C49FCC0B79F7F7F477C0030816317D4E36D6C262BC4D76452` |

The fresh restored checkout matched tree
`2e0c4a405db443092ecb257f529566c573c60bbe`. Git bundle verification and
strict integrity checks exited 0. All 1,244 tracked checkout files matched
the exact Git blobs, and the restore has its own Git objects. All 123
private input hashes matched before and after running both launcher modes.

From the restored checkout, `Open-SavedHistoryReview.ps1 -VerifyOnly`
verified the original 140-event recording and the disconnected read-only
viewer. `-PrepareObservation` generated a new blank sheet with the exact
viewer, history and task-sheet pins. It left all five participant results
and both physical Ctrl+3 rows blank. The restored progress check passed.
No native window opened and no model or live workspace ran.

The backup folder contains `SHA256SUMS.txt`, `verification.json`, the
restored checkout and the launcher receipts. If restoring again, verify
the two hashes, clone the bundle into a new C: checkout and extract the
ZIP into its root. Run `-VerifyOnly` there before opening the viewer.
This pair covers the participant kit. The earlier broader backup holds
the H10 engineering inputs. Both backups stay private and local. The
participant walkthrough and physical shortcut remain open.

## 4 December Windows freeze recovery at f1bb777

One fresh C: checkout restored the current private `main` history and
the exact private inputs for both the participant review and Windows
`ddd4231` freeze-candidate option. Git verified the bundle, strict
integrity, the `f1bb777` commit and tree, and all 1,244 tracked file
bytes. The restored checkout used its own Git objects. Its origin was
the local bundle.

| Private artifact | Verified contents | SHA-256 |
| --- | --- | --- |
| `main-f1bb777.bundle` | History reachable from the `f1bb777` main checkpoint | `DDABC896E14F972585578F548E7F4A9FEA39DA51DFEA95ED204B2A54A016CC7C` |
| `private-windows-freeze-inputs-f1bb777.zip` | 815 pinned files and a recovery index. The full `ddd4231` kit, the `850b624` participant viewer and binding, the original j11 recording, the pinned Claude executable and the expected Relate proof row | `8FF70273B9FD2698DFCAB955B140067AC1F6BA42674F9F1CA01CB63B0666AAF9` |

Both saved-history launcher modes ran from the restored checkout. The
viewer verified 121 files and 140 original events with disconnected,
read-only authority. All five participant rows and both physical
shortcut rows stayed blank. The restored H10 guide, pointed at the
restored checkout with `ddd4231` and `VerifyOnly`, checked all 689 kit
files. It created no live run. The restored progress tracker passed.

Two separate headless startup checks opened and reopened a disposable
workspace with the same identity. They used a placeholder credential,
recorded zero Claude starts and closed normally. The recovered kit then
ran the shipped keyless recording through its App host. It retained 22
recorded events, recovered 24 rows and closed the Relate child. The
read-only query on a new `.rl` returned the exact earlier proof row and
preserved the snapshot hash. All 815 restored input pins still matched.

```powershell
python .relate/freeze-recovery-f1bb777-20261204/Build-Recovery.py
pwsh -NoProfile -File .relate/freeze-recovery-f1bb777-20261204/Verify-RestoredWindows.ps1 -EvidenceDirectory restore-runtime-retry
```

Both final commands exited 0. The first runtime attempt passed the
participant and kit preflights, then stopped when the helper received
more than one Git executable path from PATH. The retry selected one
path explicitly. The original failure and both runs remain in the
private evidence directory. Both independent reviewers confirmed the
bounded recovery and runtime evidence. No desktop window or model ran.

The two recovery archives, `SHA256SUMS.txt`, unpacked checkout and
verification receipts are under `.relate/freeze-recovery-f1bb777-20261204`.
This rehearses local recovery using the installed Windows prerequisites.
D9 participant acceptance, freeze selection and the authenticated H10
recording remain open.

## 4 December matched kit recovery and platform prerequisites

The new private recovery pair restored `d319365` and all 1,244 tracked
files into a disposable D: checkout. Git verified the bundle and its
reachable objects, and the checkout matched tree
`9cab747e7e02c41faf9271838493864bf1e9a4c7`. The ZIP restored 826 explicit
inputs and reverified their original bytes. It includes the full
`cf194d7` Windows and Linux kits, the `03475e3` published-package
Windows judge ZIP, the original 140-event D9 recording and its pinned viewer, the
managed Claude binary, and the Mac handoff and proof receipts.

| Private artifact | SHA-256 |
| --- | --- |
| `main-d319365.bundle` | `7B5552E460168E26E79DCE7EF4B4D29106C859DA70FD06C6027D672514798812` |
| `private-matching-freeze-inputs-d319365.zip` | `4B8A54B523D7F53C4679DDC444C7E28FE100BA5F80B62C31C15B58D5ECF5DAF5` |

The pair, checksum file, recovery index inside the ZIP and verification
receipts are in `D:/Constellate/runs/Constellate-Matched-Recovery-20261204`. The working
repository remains on C:. Use the bundle in a fresh checkout and restore
the indexed `.relate` paths before running the launcher preflights.

The restored Windows checkout passed both saved-history launcher modes.
The viewer verified 121 files and the original 140 events with read-only
authority. The generated observation sheet left the five tasks and
physical Ctrl+3 fields blank. The guide verified all 689 restored H10
files. Two headless startup checks kept the same workspace identity,
and the recorded replay returned 24 passing rows from 22 events.
The Relate child exited and the direct query left its snapshot unchanged.
All 826 private input hashes still matched.

A separate offline SDK-free Ubuntu container ran both commands from the
restored Linux archive. The recorded and authored replays applied 22
and 21 events, respectively. Both returned 24 passing rows and closed
their Relate children. All 669 extracted files and the new snapshot kept
their hashes. Its direct Relate query returned the same proof as the
restored Windows kit. No model ran in either rehearsal.

```powershell
python .relate/matched-freeze-recovery-20261204/Prepare-Recovery.py
python D:/Constellate/runs/Constellate-Matched-Recovery-20261204/Build-Recovery.py
pwsh -NoProfile -File D:/Constellate/runs/Constellate-Matched-Recovery-20261204/Verify-RestoredWindows.ps1
pwsh -NoProfile -File .relate/matched-freeze-recovery-20261204/Verify-RestoredLinux.ps1
```

The four final commands exited 0. The first preparation attempt
stopped on a template substitution before it created a recovery
directory. The retry bound the exact arguments and completed.

At 09:47 Zürich time, the original Windows qualification probe tried
both file and directory symbolic links in disposable roots on C: and D:.
All four checks returned `0x80070522`, the missing privilege error.
The repository had zero registered self-hosted runners. The latest
Windows, macOS and Ubuntu CI jobs all ended without a runner assignment
or a reported step. The native Mac handoff is ready for an available
runner.
[CI run](https://github.com/joslat/Constellate/actions/runs/46313521736) ·
[Mac source handoff](2026-12-03-relate-binary-host-requirements.md#native-source-handoff-rehearsal)

`Verify-PlatformPrerequisites.ps1` exited 0 after collecting those
results. The local receipt is
`.relate/matched-freeze-recovery-20261204/platform-prerequisites.json`.
Current GitHub-hosted entitlement was outside that probe. Full
Windows qualification, native macOS, human D9, freeze selection and
the live H10 recording remain open.

## Standalone source rehearsal

The source-only rehearsal verified all 1,215 tracked file bytes and all
1,290 reachable Git objects in a fresh clone. The bundle advertises one
branch whose parentless commit is
`0263d63155759448565acf7e9cc1bf28eab7e4d5`. Its tree exactly matches the
source checkpoint. The clone resolves all objects from its own pack,
which contains only the snapshot commit and its reachable tree and file
objects. Git passed strict integrity checks. The bundle SHA-256 is
`6245869D21D5FC40A22698A2126DB0C8B44F30B07480584BE80A2DB2862CCB67`.

The source tree and standalone Git history each produced the same three
redacted, previously reviewed alerts on identical blobs. Both scans
reported zero new alerts. The clone excludes private stores, local
references, snapshots and video. [Earlier source review](2026-12-03-public-source-preflight.md#rehearsed-a-standalone-public-source-history)

```powershell
python .relate/publication-boundary-20261203-4e7d9dd/rehearse_public_source.py
```

This is an unpublished rehearsal. The source selection, required public
repository, release notices, final snapshot and fresh-person check have
their existing acceptance requirements.

Independent reviews checked the private restore scope, runtime receipts,
standalone Git boundary and redacted scan results.

## 4 December standalone judge rehearsal

The `d6a60ae5b9fe5f572a39f51d834c172d628a7256` source tree was copied
into a local bundle with one parentless rehearsal commit,
`f2797d28a09394aba542d3a6f12276d8fd345845`. A new clone verified all 1,218
tracked files and all 1,293 reachable Git objects. It had no object-store
dependency on the developer checkout and could not resolve the private
source commit. Its copy includes the corrected keyless replay launcher.
The redacted tree and history scans matched the three earlier reviewed
alerts on identical blobs, with zero new alerts.

The README's recorded and authored commands both ran from that Windows
clone. The launcher downloaded and checksum-verified Relate 1.0.1 from
an empty local binary cache. The recorded route applied 22 events and
the authored route applied 21. Both reported 24 passing rows and the exact
sentence from their input. The original Relate children exited.
The source worktree stayed clean.

```powershell
python .relate/judge-readiness-d6a60ae-20261204/rehearse_public_source.py
# From the restored standalone clone
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
pwsh -File ./demo/replay.ps1 -Verify -Moment Passing
```

The bundle SHA-256 is
`A08EC41C12243BC126F0973626FA9299A769F864A81FD6C2985F2CF406E70A16`.
Receipts are under `.relate/judge-readiness-d6a60ae-20261204`. The Git
bundle exists only locally. Publication, the final artifacts, and the
fresh-person check remain separate acceptance steps.
