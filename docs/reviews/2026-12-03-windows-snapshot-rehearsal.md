# Windows snapshot round trip on the recorded replay

3 December 2026. This A9 follow-up used the 22-event public recorded replay
from the relocated Windows x64 kit built at `bbdfb8c`. It used the kit's
pinned Relate 1.0.1 executable, SHA-256
`08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A`.
The replay's Relate process had exited before its store was copied.

## Commands and results

From the repository root on Windows, the retained local command was
`pwsh -NoProfile -File .relate/snapshot-rehearsal-20261203/Invoke-SnapshotRehearsal.ps1`.
It copied the closed store into a fresh ignored directory. With the relocated
kit executable as `$relate` and run-specific paths as `$input`, `$bundle` and
`$restored`, the round-trip commands were:

```powershell
& $relate clone $input $bundle
& $relate clone $bundle $restored
& $relate query 'MATCH (e:SceneEvent {workspace:$workspace}) RETURN e.seq AS seq,e.json AS json,e.receipt AS receipt,e.projection AS projection,e.export AS export,e.late AS late ORDER BY seq' --database $bundle --read-only --jsonl --no-agent-mode --timeout 15s --param "workspace=$workspace"
```

Both clones and all 21 read-only queries exited `0`. The input directory,
bundle opened directly, and restored directory returned the same seven
result sets. Independent correctness and specification reviews confirmed
each set's stdout was byte-identical across the three sources and checked
the scope against the H4 dependency. The commands verified the following
results against the kit's replay report and the recovery story.

- Schema 2, canonical last sequence 132, and 22 event records. Each matched
  its event identity, replay receipt and projection, export and late flags.
  The event JSON matched across all three reads. The package's 22 original
  source observations and receipts remain in the original recording and
  report. The bundle preserves the replay store and its receipts.
- Two decision heads, two stale holders, and one artifact-producing
  recipient of the corrected revision. The importer check moved from 23
  rows with row 17 missing to 24 rows with none missing. Provenance linked
  the passing check and fixer's artifact through its packet and revision
  to the proposer, failed check and the exact words attributed to `you`.
  “The importer must save each row and its checkpoint together.”
- The original and copied source each retained all five files with the same
  relative paths, lengths and SHA-256 hashes. The 57,344-byte bundle also
  kept SHA-256 `D416D9998AC26303158B141215150B039B9B20E88AB8C7A448FD9A7927DFD3C3`
  after restore and inspection.

The passing run is `.relate/snapshot-rehearsal-20261203/run-7529f6b0`, which
contains `verification.json` and the original command output. The first
run, `run-b00b0a75`, is also retained. Both clones and the direct reads
completed, but the comparison helper wrongly lowercased `Observed` and
exited `1`. The passing run compares the stored capitalization as returned.

## Remaining release work

The bundle, restored store and logs stay in the ignored evidence directory.
The final H4 snapshot depends on freeze and the fresh frozen-build H10
recording. Review the intended public snapshot input and confirm the release
readback on the resulting final bundle before placing it in `demo/`. This
run exercised the native Relate CLI on Windows. The application reopen,
fresh-person acceptance, other platforms and final publication were outside
this rehearsal. No external model ran or incurred cost.
