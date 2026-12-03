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
