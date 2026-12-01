# Windows travel consolidation — 1 December 2026

Development remains paused by the user. This change only consolidates the existing reviewed
source, private state and housekeeping records; it introduces no product behavior.

## Result

- Canonical checkout: `D:/git/Constellate`, local branch `main`, fast-forwarded 221 commits
  from its old checkout to reviewed `e7b6a9d`. Current App code includes `4eaae42`.
- Retired 9 old C linked worktrees with `git worktree remove --force` after clean-status checks
  and verified preservation. Moved `D:/cq` intact into canonical private history, then retired
  its 12 stale linked registrations with `git worktree prune --expire now`. Its 13 old root/
  linked Git markers are explicitly retired; nested fixture histories remain intact.
- Moved 10 unregistered historical copies out of the working source tree. No unique ignored
  source or private state was discarded. Removed 65 archived local branch entries from each
  of the canonical and legacy C repositories; each now has only local `main`. Remote history
  was not deleted. Historical snapshots were retained rather than blindly merged into code.
- The 20 distinct automatic accepted-draft stashes are fully preserved in pre-cleanup Git
  snapshots. All 141 payload rows exist exactly in current paths (72) or history (69), with
  zero stash-only payload. Both duplicate active lists now contain zero stashes.
- All 14 `C:/cq*` roots, `D:/cq`, the extra kept/qualification/travel root folders and the
  canonical working tree's `.worktrees` folder are absent. A small clean legacy C checkout
  remains for this chat's cwd; the canonical repository has no Git alternate/dependency on it.
- Current App, active NuGet/runtime caches, actual j11 workspace/evidence, private helper,
  original failed qualification runs and prior retention all reside inside canonical `.relate`.
  GitHub excludes these private stores/recordings/archives; carry the entire D folder.

## Preservation and verification

The ignored `.relate/consolidation-20261201/STATE.json` and `location-map.json` are the final
local inventory and old-to-new map. Pre-cleanup Git snapshots had every file SHA256 compared.
The C root copies also had every file SHA256 compared before retirement. The original C
checkout's non-Git data has 75,023 files / 5,851,549,641 logical bytes preserved in a 2,076,531,645
byte 7-Zip archive; archive creation and CRC integrity test both exited 0 and source metadata
was unchanged. All 736 original C Git metadata files were separately compared byte for byte
against the retained ZIP, including nested fixture histories. Git refs/reflogs before stash
clearance remain in the earlier full Git snapshots.

D scratch/retention and orphan copies used same-volume renames, preserving all files and links
without following link targets. Named anchor hashes were checked before/after. Retained D
history still includes historical payloads: this is not a claim that every old build archive is
fully deduplicated. A historical native-assets tar was already absent from its manifest's
location before these moves; the original discrepancy is preserved.

The first 14-root C retirement measured 3,494,047,744 bytes of additional free
space; the later private-directory removal measured 3,921,952,768
bytes. The separate worktree/artifact step observed a 9,932,161,024
byte C-volume delta, which may include concurrent other-owner/system cleanup and is not all
attributed to this agent. Final snapshot: C 73.44 GiB / D 65.91 GiB
free. D renames do not free disk space; preserved C state and archives consume D space.

Commands/checks: `git status --porcelain --untracked-files=all`, exact archived-ref comparisons,
`git worktree remove --force`, `git worktree prune --expire now`, archive creation + `7z t`,
SHA256/byte comparisons, stash/branch/worktree listings and explicit root-path absence checks.
`tools/progress/Update-Progress.ps1 -Stamp` and `-Check` validate the regenerated tracker.
No build, component/solution test, qualification, UI launch or model run was performed.
A migrated saved-workspace reopen on the new PC remains untested.

## Next agent

Start with [the single takeover guide](../TAKEOVER.md). H15 remains accepted 8/8; overall
77/91. D9 remains unaccepted/unscored, with the frozen R2 source, original failed baseline,
actual five-task human repeat and independent specification/category assessment still pending.
C21 read-only native inspection closed unconfirmed; preserve that failure and do not claim a
new handover pass. Release/native macOS/frozen qualification/final recording gates stay open.
Resume development only when requested. Install tools and sign in separately on the new PC;
keep private historical paths immutable and apply the location map for relocation.
