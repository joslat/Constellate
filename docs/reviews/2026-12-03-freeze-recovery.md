# Freeze recovery and standalone source rehearsal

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
