# Worktree foundation: Store and App

This is an intermediate acceptance inside the worktree phase, not full C11 completion.
The [WT1 contract](../contract-decisions-worktrees.md) and [bounded brief](../tracks/C-worktree-sessions.md)
remain the requirements. No other-harness phase has started.

## A10 Store: accepted

Owned candidate `00f49a1c635176a2e1f38558d5f8c8f7ece41bb4`, based on `6c16fbe`, changes
five Store-owned source/test/note files. Integrated as `e06b13afee88395cc31c345ea91d8976ed275bc5`.
Root's Git comparison confirms identical Store/test trees between candidate and integration.

The single writer transaction now projects fixed parameterized Worktree/IN_WORKTREE statements.
Current binding, owner, repository and immutable snapshot are checked before privileged receipt
access. New association needs a live non-child root; the original receipt can be retried after
closure. Snapshot history, detached null and exact timestamp offset survive native restart.
No Git discovery, packet, approval, import or additional store operation was introduced here.

Both independent reviewers, `contract_event_review` and `lifecycle_design_review`, closed
source and final evidence reviews without required findings. Each independently read terminal
exits/TRX and matching source manifests. Neither executed, polled, edited or changed permissions.

Owner verification: focused19/0/0, then full Store **250/0/0** (231 existing+19 new),250 unique
test identities,6.8057min. Build0 warnings/errors. Original92262 is terminal0; six source paths
match before/after/current/saved copies. Only the component evidence note changed afterward.
Exact commands and limits: [WorktreeSnapshots.md](../../src/Constellate.Store.Relate/WorktreeSnapshots.md).
Private evidence: `.worktrees/store/.relate/worktree-snapshots-full-v1-27976e8610694365bef03660a5165538/`.
TRX SHA256: `42A8359FDB19DBB805C26E3818AA3422C014B569FC669288E027741657CCD3D3`.

Root integrated verification on `e06b13a`:

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:1
dotnet src/Constellate.App/bin/Release/net10.0/Constellate.App.dll --verify-replay --events demo/checkpoint-story.events.jsonl --replay-root .relate/worktrees/a10-integrated-replay
```

Original50455 terminal0: solution build0 warnings/errors,20.04s. Replay exits0: authored
21 events,24-row passing check,one stale holder/one provenance result,UI not initialized.
The owner full Store result is reused through identical source; Root did not repeat250 tests.
These results accept A10 and make B11 eligible.

## D13 App: accepted for controlled presentation and legacy-recording compatibility

Owned candidate `00ed5567274b9348365b8bf46a7232fd0c6e1509`, based on `6c16fbe`, changes
eight App-owned paths; integrated as `870963a4c468230ca17069c90c7361161f6f7cf0`.
Both independent source/evidence reviews closed without remaining required findings.

The design review found that grouping by branch/folder duplicated a physical checkout band.
The owner reproduced it with a real failing headless assertion (expected2 bands,actual3), then
grouped by physical `(Id,Repository)` and kept labels per session. Varied headers now report
historical differences without choosing the latest branch as everyone's history. That required
finding is closed by both source inspection and controlled renders.

Final affected pure/headless suite: **58/0/0**,58 unique IDs,7s; App build0 warnings/errors,2.09s.
Eight source hashes and TRX/build hashes match. Reviewers inspected controlled checkout/core,
child/core, varied-snapshot, scrolled-unknown and legacy views (design inspected four; correctness
all five). The missing-band RED, physical-band RED and an unrelated fixture timestamp mismatch
are retained separately; the fixture failure was fixed only in its setup.
Commands/evidence: [WorktreeBands.md](../../src/Constellate.App/WorktreeBands.md), private
`.worktrees/app/.relate/worktree-bands-app/freeze-hashes.json`.

Root current-source checks on `870963a` also pass. Original97707 terminated0 with **58/0/0**,
7s; all eight App source hashes stayed equal before/after. It ran the exact affected filter in
WorktreeBands.md, with `--results-directory .relate/worktrees/app-integrated-v1` and
`--logger 'trx;LogFileName=app-integrated.trx'`. The component and integrated Store/App Git
trees match their reviewed candidates.

```powershell
pwsh -NoProfile -File .relate/worktrees/app-recording-verification-v1/run.ps1
```

Original19412 terminated0; cached offline restore and checker build0 warnings/errors,12.33s.
This fresh copy of the accepted headless checker changes the declared source label and adds
an explicit assertion that all three legacy recordings have zero worktree bands. No original
runner, recording, native marker or accepted evidence was overwritten.

Original132 retains exact approved words,23-row failure/missing17,24-row pass,two stale holders
and the six-node path. Native6 retains one group/member and observed response Stop/closure;
partial5 retains missing Stop as not reported. Prefix fences, actual headless pointer selection
and read-only replay pass. All three input hashes match the previously accepted originals.
Four current headless renders are saved in the new checker directory. Root inspected the
original132 and native Workspace renders plus the varied-snapshot controlled preview.

The original132 passing PNG is byte-identical to the accepted pre-worktree rendering. Native/
partial PNGs intentionally differ: their member Inspector now explicitly says that child working
directory is not reported. Their model/selection/unknown-state checks pass; no byte-identity claim
is made for those images. No native GUI, model, current full App or actual worktree observation
claim follows from this compatibility acceptance.

## Remaining phase work

B11 validates actual Git/common-home bindings and supplies authenticated root Stop notifications.
C11 needs the native adapter and real two-checkout Stop-to-read receipt/cleanup evidence.
One owner/Host/store/lease serves both roots. No notification may create a Packet or clear stale
state. Whole-solution tests1984 remain the historical complete baseline; this increment does not
claim a new aggregate, macOS/Linux run or full A–H release.
