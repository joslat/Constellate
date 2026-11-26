# Owner-authorized storage cleanup, 26 November 2026

The user paused Constellate development, then authorized storage cleanup of C:\cq and safe
inactive Constellate generated outputs on C: and D:. This is storage work only. Development,
builds, tests, model calls and native UI work remain paused; milestone total remains 76/91.

## Preserve before retirement

C:\git\Constellate and D:\cq\c13\n are protected. The latter retains the common Git object
store and current local documents. All 69 local branch tips audited across the Cq clones and
linked worktrees are already ancestors of main ba6d225. There is no committed work to merge.
Unfinished C15 code must not be merged merely to delete a worktree.

D:\Constellate-kept-20261126\START-HERE.md records restoration and future storage hygiene.
SOURCE-AND-RUN-EVIDENCE.json verifies 3,374 retained files, seven qualification.json files,
C15 patches/source, pending drafts and older probe source. Full evidence roots have 7,617 files,
3,624,646,879 bytes. Their originals may be retired only after PRESERVED-FILES.json reports
EveryRegularFileVerified=true. Earlier failed runs are retained alongside passing evidence.
Historical C-path runners must be re-frozen before any later use.

## Cleanup evidence

Exact path plans, results, source/branch inventories and copy logs are private at
D:\cq\storage-audit-20261126-083226. Initial C: free space was zero. Cq contained about
55.48 GiB, dominated by repeated build outputs, SDK runtime copies and temporary replay kits.
Cleanup 01 removed six C15 bin/obj directories (1,721,206,203 logical bytes); its explicit
aggregate correction supersedes the original null aggregate. Cleanup 02 removed 363 bin/obj
directories with no errors (about 42.95 GiB logical). D-side cleanup and evidence verification are complete; final results follow below.

A later free-space increase exceeded our measured deletion delta. Its cause is not established;
do not attribute the whole observed C: recovery to these deletions. D: root scan timed out,
so it is incomplete and does not establish a complete drive-wide largest-folder ranking.

No reference repository, user source, credentials, Docker volume, real store or model is selected
for cleanup. No pagefile/reboot/Docker reset or prune is performed. Other processes are not
stopped. One exact-owned slow copy helper was replaced with native copying; its source and
partial destination were retained, and the strategy change is recorded separately.

## Durable storage hygiene

Use short D-side scratch and TEMP/TMP paths when development is explicitly resumed. Reuse the
existing package cache rather than copying it per CLI home. Check real free capacity before a
build package. Retain one verified canonical evidence set, source/input hashes, reports/TRX,
necessary trace/state and findings; remove duplicate bin/obj, unpacked kits and merged disposable
worktrees at each closed increment. Preserve uncommitted work first. Never clean unrelated
repositories, real stores, credentials, Docker volumes or models as a side effect.

Only storage and documentation checks run for this cleanup. No new behavioral test, qualification,
independent code review, UI score or release acceptance is claimed.

## Final verified result

- Cq: initial 59,576,342,123 measured bytes (55.48 GiB), now only the 169-byte recovery pointer.
  Five linked worktrees and six standalone clones retired; all 69 local tips were merged.
- D: 194 + 47 = 241 guarded bin/obj directories removed; 29,916,651,954 logical bytes (27.86 GiB).
  Both result files report zero errors. Seven protected outputs remain; all selected outputs are absent.
- Observed free capacity at final verification: C 79,728,013,312 bytes (74.25 GiB),
  D 32,196,698,112 bytes (29.99 GiB). Logical bytes and physical free-space deltas are distinct.
- Original C is clean at ba6d225; retained D checkout HEADs/source unchanged. D coordinator docs
  remain local and protected. No Cq worktree registration remains.
- Full evidence preservation: 7,617 files / 3,624,646,879 bytes, all checksums matched before
  retirement. Source/readable-run preservation: 3,374 files / 154,674,256 bytes, including all
  seven qualification JSONs, unfinished patches/source, pending drafts and failures. Eighteen
  critical source/qualification files were rehashed after retirement and still match.

Core preservation manifest SHA256:
158A896838730F8CBA2011F117BB0E7C2199D79E1CF1A03E52948AD3976D3601.
Source/readable-run manifest SHA256:
B9759DC61582D91B5ADA57E6717C95A3AC354787B1340D21F5A422396576D747.
Latest accepted archive remains SHA256:
60A4E7AEAFB36DBC593785E3A292FB965E7EA8B4B2BFE6F0A11B2CB7CC6802E5.
No original evidence manifest was rewritten. CSourceRemoved=false describes copy-completion time;
later retirement is recorded by the separate cleanup result.

The first C14/d removal unregistered the worktree before hitting Git's Windows long-path limit.
The failed result and disposition are preserved. A fresh no-follow traversal preceded native
removal of its remaining plain tree; the other linked removals used per-command core.longpaths.
No permanent Git setting changed. Forty-four fixture links were unlinked themselves; their
external targets were not traversed. Only our identity-verified copy helper and later our owned
read-only du scan were stopped; no other agent, test process or daemon was stopped. The partial
D scan is retained and does not establish a drive-wide total.

Exact reproducible storage commands and assertions are retained privately in:
Inventory-CqRetirement.ps1, Retire-Cq.ps1 (failed attempt), Retire-Cq-Remaining.ps1 (successful),
Cleanup-OlderDClone.ps1, per-step plan/results and FINAL-SUMMARY.json in the audit directory.
The D multi-worktree cleanup also retains its complete 194-path plan and successful result.
Core copy/parallel checksumming and critical Get-FileHash/ancestry/status/path-absence checks
returned success; both D cleanup processes exited 0. No source/component/solution tests,
qualification, independent implementation review, model or native UI acceptance ran in cleanup.
The delivery goal remains user-paused and 76/91; no delivery milestone is added for storage work.
