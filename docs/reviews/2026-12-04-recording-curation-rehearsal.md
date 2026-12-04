# Live recording curation rehearsal

4 December 2026. This rehearsal used the genuine j11 recording from
the accepted 30 November native Windows run. It prepared the route from
an accepted live store to a recorded replay and inspectable snapshot.
The `c434a89` Windows engineering kit supplied the verifier. Fresh H10
and the final H4 snapshot keep their existing gates.
[Original j11 acceptance](2026-11-30-native-joint-acceptance.md)

## Export from the closed source

The pinned Relate CLI queried a byte-matched scratch copy of the
migrated store with `--read-only`. The export returned all 140 canonical
events, each matching the earlier Windows export in order and content.
All 22 physical files in both the original and its scratch copy kept
their hashes. The canonical JSONL export has SHA-256
`10243343EE3CCD1159B663594B202AA9D3631DA690A66AF3419B5243046FA7A5`.

```cypher
MATCH (e:SceneEvent)
RETURN e.json AS eventJson, e.export AS exportState, e.late AS late,
       e.projection AS projection, e.receipt AS receipt, e.seq AS seq
ORDER BY seq
```

The private replay includes all 22 applied records and omits 118 raw-only
records. It keeps the original event JSON, sequence gaps, source and
receipt identities, late flags and export states. The committed receipt
state comes from the existing event receipt contract. The human-action
sidecar binds the original composer capture at 106 and the approved
revision at 107. The staged package carries the selected canonical
capture and approval, with the original acceptance result referenced by
hash. All three inert `.cs.txt` files match the sealed source observations
by digest. A redacted credential scan of the five staged files reported
zero findings.

## Replay and inspect

The packaged App verified the private manifest with `--verify-replay`
and `--moment Passing`. It exited 0 with 22 events and the expected
Importer and Proposer as earlier-rule recipients. The command returned
the original receipt summaries separately from the new replay receipts.
A direct read of the closed replay store matched every selected event
and applied disposition to the source. The approval’s successful export
remains a source fact. Its replay export is pending in the presentation
store, which carries no publication authority. The original Relate child
exited. The App left the UI unopened and made zero model calls.

`relate clone` turned the closed replay store into a single `.rl` file.
The pinned `checkpoint-proof.cypher` returned the same JSON row from the
scratch copy of the original store and the new snapshot. The row covers
23 recovered rows with row 17 missing, then all 24, the earlier
recipients, the Fixer’s receipt, separate Control, and exact approval.
Offline native Linux x64 read the Windows-created snapshot and returned
the same row. The source and copy hashes stayed stable. The new snapshot
SHA-256 is `9DEBF73A1C9A73AF949511353C96F85DACBE2D751649B1618BDB0D5ED18D18FB`.

```powershell
python .relate/h10-recording-rehearsal-20261203/stage_j11_recording.py
python .relate/h10-recording-rehearsal-20261203/verify_rehearsal.py
```

The local evidence folder keeps the fixed export query, raw readback,
original tool exits, redacted scan and selected manifest. The staging
script binds this specific historical j11 run. The
[operator guide](../acceptance/freeze-rehearsal.md#3-qualify-and-package-the-release)
gives the equivalent steps for the fresh H10 inputs. The rehearsal
assets stayed private and the original tracked judge replay stays in
place.

## Reusable staging for an accepted checkpoint run

`tools/acceptance/stage_checkpoint_recording.py` takes the closed-store
export, a separate direct proof row, the accepted run's receipts and
three sealed sources. It uses their actual event sequence and run commit.
The independently reviewed input receipt pins every consumed acceptance
sidecar, the canonical export and the direct proof. The stager checks the
receipt's own SHA-256 before reading those bytes.
It checks the original composer turn and exact words against the separate
human observation, ties the fresh Fixer's tool receipt to the approved
revision, and binds each recovery result to its artifact. The output stays
under `.relate` in a new directory. A manifest appears after the selected
events and three inert sources are written. Independent acceptance remains
the input to staging.

| Check | Observed result |
| --- | --- |
| `python tools/acceptance/test_stage_checkpoint_recording.py` | Eight canonical admission and pinned-input checks passed. |
| `python .relate/h10-pinned-staging-preflight-20261204/Verify-StagingIntegration.py` | Exit 0. The stager used the genuine accepted j11 run with the `historical-rehearsal` scope. It kept the same 22 applied events and original receipts from 140 records. The three source byte digests matched. |
| Packaged `ac7fa6c` App keyless replay, then pinned Relate clone and read-only query | Replayed the 22 selected events, returned 24 rows, and left no owned Relate child. The `.rl` snapshot yielded the same proof row as the closed source copy, byte for byte. Original inputs retained their hashes. |
| Nine disposable mismatch checks | Refused altered exporter bytes, changed proof or human-observation pins, a wrong proof result, a wrong Fixer revision or tool, changed exact approval words, and an occupied or outside output path. |

The replay manifest has SHA-256
`1AF04B5AF46B4D87D37E613118CADE79A0ACB76D4EC1E25E443FF09FB54C6CB9`.
The checked staging inputs receipt has SHA-256
`CB593A8356700ED2EE72584F73D9D875F7D003E96B391957E4EEF2466F5DF8AC`.
The rehearsed `.rl` has SHA-256
`BEA2E77E372BC277863C2F2B5B4995304597694FB893232A66B26A233FFE60EF`.
The two independent reviewers verified the final receipt binding and
Fixer's exact `read_decision` check after those checks were tightened.
The receipts are under `.relate/h10-pinned-staging-preflight-20261204`. No model
or desktop session ran. A fresh accepted H10 run still supplies the
inputs for the final H4 snapshot.

## Replay with the current Windows full kit

The independently reviewed historical j11 staging package also ran on
the pinned `ddd4231` full Windows apphost. All 22 original receipts and
their metadata matched, both earlier-rule recipients remained visible in
the replay report, and the passing check returned 24 rows. The owned
Relate child exited. The fresh replay store used a disposable D:
directory. The original staged files remained byte-identical on C:.

The direct read-only Relate query on the newly cloned `.rl` returned
the same proof row as the earlier closed-store rehearsal. Its SHA-256 is
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The snapshot kept SHA-256
`E60498296651B8F12B405005FD3BE47DE331A9EA4C3A4337877DD64E6C32C73F`
across that query. The App initialized no UI and made zero model calls.
The command and receipts are in `.relate/h10-launch-inventory-20261204`.
The accepted fresh H10 recording remains the source for the final H4
snapshot.
