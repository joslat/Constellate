# Constellate takeover

Updated 1 December 2026. **Use `D:\git\Constellate`, branch `main`.**
The reviewed delivery tree was adopted by fast-forward to `e7b6a9d`; current App code
includes keyboard repair `4eaae42`. Consolidation introduces no product changes.

## User instruction

**Development is paused on this PC until the user returns.** Only the separately requested
storage cleanup, consolidation and handover are authorized now. Do not start a build,
qualification, UI test, model run or replacement goal. Resume development when the user asks.

Read `AGENTS.md`, `docs/execution-rules.md`, `docs/build-authority.md` and
`docs/execution-plan.md`. Keep the lean process: the smallest useful fix, affected checks
once, independent correctness/design reviews, no speculative layers or repeated full suites.
Preserve human composer approval, exact words, permissions, recovery, newer-edit protection
and truthful observations.

## Delivery state

- **77/91 milestones; H15 accepted 8/8.** The real j11 workflow used four Claude Code / Bitdeer
  GLM-5.3 roles. The user's actual sentence was: "The importer must save each row and its
  checkpoint together." Recovery changed 23 rows with row 17 missing to 24 rows with none
  missing; the control was unchanged. Provenance and the persisted 140-event reopen passed.
- **D9 UI/UX remains unaccepted and unscored.** Story-first Essential view, Memory readability,
  file-review context and keyboard continuity are implemented and independently reviewed.
  The latest keyboard repair has genuine RED 0/3 and six distinct affected passes, plus native
  result/Inspector/Latest focus handoffs, Tab and Ctrl3 checks at actual 1440x900 / scale 1.
- Remaining D9 work: specification dispositions, independent category ratings and the actual
  five-task human repeat. Preserve the failed R1 baseline and disclose prior familiarity.
  Acceptance requires 85/100, each category at least 3/4 and all hard gates. Two fix rounds
  maximum; no third silent cosmetic loop. Nominal 1100x760 rendered actual 1100x791;
  exact minimum-size acceptance is not claimed.
- `C21HistoricalView` is a private read-only renderer for historical controlled-Copilot-donor /
  actual-Claude-recipient evidence. Source/build reviews pass. The window closed before its
  recorded note was inspected: original owner 28152 / exec 31710 exited 1,
  `native_read_only_ui_unconfirmed`, exact-note=false. Three projection fences passed;
  Start was disabled, read-only=true, original inputs/modules unchanged, no new model.
  This is **not** a passed S09 native view or a new handover. Preserve the failure; no retry now.
- Frozen clean qualification, native macOS, final recording, fresh-person acceptance and
  release/submission remain open. The latest full `f1de0db` command failed disk capacity at
  `artifact-failures`, despite 3,657 tests passing / 0 failed / 0 skipped. Additive completion
  was accepted compositionally, not as one green full command. Preserve both original earlier
  failed qualification runs as well.

Detailed records: `docs/reviews/2026-12-01-d9-file-review-context.md`,
`docs/acceptance/evidence/2026-12-01-d9-native.json`, and
`docs/reviews/2026-11-30-native-joint-acceptance.md`.

## One repository, private retained state

Keep the entire canonical folder on D:. Source, plans and the visual tracker are in Git.
Private stores, recordings, historical evidence, caches and preservation archives are inside
its ignored `.relate` directory. **GitHub alone does not contain that private state.** Never
commit `.relate`, a transcript, credential, token or `references.local.md`.

| State | Location relative to the checkout |
|---|---|
| Current reviewed working App payload | `.relate/app` |
| Single complete NuGet cache | `.relate/n` |
| Verified Copilot runtime acquisition cache | `.relate/sdk-cache` |
| Actual saved j11 workspace and evidence | `.relate/j11/w` and `.relate/j11/a` |
| Retained prior runs, original qualification failures, private helper | `.relate/history` |
| Git snapshots, stash audit, preservation receipts and old-to-new map | `.relate/consolidation-20261201` |
| Human-readable plan and visual tracker | `docs/execution-plan.md` and `docs/progress.html` |

Read `STATE.json` and `location-map.json` in the consolidation directory for the final
completed actions and archive locations. Historical reports keep their original observed
paths; follow the location map instead of rewriting their evidence.

The 20 stashes were automatic accepted-draft safety snapshots from 18â€“20 November, not
20 pending tasks. Their payload audit found 72 rows identical to current paths and 69 exact
historical versions, with zero stash-only payload. Complete Git objects/reflogs were preserved
before clearing the obsolete active stash lists. Historical branch tips are archived rather
than blindly merged back into evolved code. Use the private snapshots for recovery.

The private preservation archives may contain credentials, transcripts or local paths.
Keep them private. Extract only a needed historical item into a disposable location; they
are evidence archives, not active linked worktrees. `nested-git-metadata.zip` preserves all original C
Git metadata omitted from its retirement archive, including nested fixture histories. D scratch
was moved intact to `.relate/history/d-cq`; its metadata was retained with retired Git markers.

All obsolete root scratch folders and linked registrations are retired. The old D scratch and
orphan copies remain intact as private historical data; not every historical payload has been
deduplicated. Only the canonical checkout is for development. See
`docs/reviews/2026-12-01-travel-consolidation.md` for checks and space accounting.

## New Windows PC

Keep drive letter D and the canonical repository path where possible. This repository has
its own Git objects; it must not depend on the old C checkout or an external Git alternate.

1. Open `D:\git\Constellate` as the project. Read this guide and the consolidation status/map;
   verify `git status`, `git branch --show-current` and `git log -1`. Do not accidentally
   continue from the legacy C checkout used by the original chat.
2. Install/verify Git, PowerShell 7, .NET 10 per `global.json`, and 7-Zip if archive extraction
   is needed. Sign in to the desktop app/GitHub and configure Bitdeer separately. Windows
   credentials, browser sign-ins and installed development tools do not travel with source.
3. Set process-local TEMP/TMP and the package cache in each new shell, using the canonical
   `.relate/t`, `.relate/h` and `.relate/n` paths. Check the next run's peak space needs plus
   margin; the previous full-qualification planning estimate was about 12 GiB extra scratch.
   Verify disposable Git initialization and symlink creation/deletion before a large run.
4. After the user resumes: inspect the saved genuine workspace without Start/Send, finish
   the missing bounded D9 evidence and actual five-task review. Use
   `docs/acceptance/ui-ux-legend.md` first; disclose prior familiarity. Prior acceptance is
   not acceptance on the new PC. Stored observations retain old absolute paths and session
   connections; assess reopening/path relocation without rewriting history or bypassing
   root identity, approval or recovery protections. No migrated-app launch was tested during
   this paused consolidation.

Conversation transfer is separate from Git. The app supports handing a chat to a connected
host with a matching saved repository project. If this exact chat is unavailable, give the
next agent this guide and the retained state. Do not depend on copying an undocumented live
app database or the old authentication profile.

The handover is here under **docs**, not in a separate strategy directory. Fixed dates remain
4 December feature freeze and 10 December 2026 submission; no gate or date moved.
