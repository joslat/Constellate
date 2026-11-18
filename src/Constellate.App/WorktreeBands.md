# D13: observed checkout snapshot bands

18 November 2026. App-only increment from accepted WT1 baseline
`6c16fbec917a218e4d804ca0bdca0ac94af31359`, branch `track/worktree-bands-app`.
The prior `track/observed-subagents-app` branch remains at `4628f990`.
Scope follows `docs/tracks/C-worktree-sessions.md`, `docs/contract-decisions-worktrees.md`
and the closed WT1 contract reviews. This is presentation, not worktree-phase acceptance.

`WorktreeProjection` reads only explicitly Applied recorded observations at the scene's canonical
sequence fence. It requires an earlier applied root start with the same harness, the explicit
worktree-v1 grammar and an Observed basis. Raw-only, unmarked, authored-only, orphan, child,
wrong-harness, conflicting repository and newly observed closed-root associations supply no binding.
The first valid snapshot remains immutable, including its observation time. Replay restores no
observer credentials or Git authority and performs no Git discovery or store write.

Each Workspace band is one physical checkout, grouped by its ID and repository. A varied-snapshot
header reports multiple folder/branch observations without selecting a latest label for all history.
Each root retains its own original folder/branch label beside it and in the Inspector.
The session Inspector shows the original opaque checkout/repository IDs and actual observation time.
An explicit null branch says observed detached HEAD. Mixed unobserved roots occupy a clearly
unreported band; without any applied observations the original single trail remains unchanged.

The existing rule/delivery/file/check drawing is reused with per-band root positions. A band wraps
after four roots and the existing frame scrolls only when bands are present. Child trays use their
root's row and its occupancy checks; no child checkout is inferred. Core provenance targets take
priority over opaque trays. Selection, stale delivery, exact rule words and trace semantics remain
the existing ledger presentation, with no new Tell, Stop notification, approval or model actions.

## Verification

All commands run in the owned App worktree, Release, using restored dependencies. Unique logs,
TRX files and explicit exit files remain ignored under `.relate/worktree-bands-app/`.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~WorktreePresentationTests|FullyQualifiedName~ObservedRunPresentationTests|FullyQualifiedName~ReplayTests|FullyQualifiedName~WindowTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~ClaudeAuthoredPreviewKeepsFrameAndUsesActualHarnessIdentityInBothViews|FullyQualifiedName~LateReportedStartTimeCannotReassignTheFirstObservedIdentityHue' --logger 'trx;LogFileName=physical-band-affected-v2.trx' --results-directory .relate/worktree-bands-app --logger 'console;verbosity=minimal'
```

Original `51639` terminated exit0: **58 passed, 0 failed, 0 skipped**, 8seconds, before the
physical-band design correction described below. Original `45773`, `physical-band-affected-v1`,
terminated exit0: **58 passed, 0 failed, 0 skipped**, 7seconds, after that source correction. Completed TRX
has no errors, timeouts or unexecuted cases. Seven new worktree cases plus the prior51 pure/headless
presentation cases cover sequence/raw isolation, physical/snapshot identity, detached and unknown
labels, mixed root selection, five-root wrapping, scrolling, child/core occupancy, rendered check
pixels, unchanged old canvas pixels/anchors and the authored21 passing-check six-node trace.

Evidence is retained honestly: `bands-red-v1` was a test enum compile error; `bands-red-v2`
was a genuine missing-band RED (0/1, equal root Y positions), before production changes.
`bands-green-v1` passed1; `bands-focused-v1` passed3/failed3 from fixture expectations/setup
(authored story has one stale holder, closed payload shape, differing origin header height).
Corrected `bands-focused-v2` passed6. Original `80715`, `bands-affected-v1`, terminated57/1;
its added composite fixture copied a check payload without its matching envelope time. Correcting
only that fixture produced the earlier58-pass result. No earlier failure is erased or a pass.

Independent design review found that the first implementation grouped by physical identity plus
snapshot labels, making multiple physical bands for one checkout. A genuine regression,
`physical-band-red-v1`, failed0/1 (expected2 physical bands, actual3), before the fix. Grouping now
uses only `(Id, Repository)`; varied labels stay per root and the header explicitly says varied
snapshots. The same-checkout regression covers old/new branches and a later folder snapshot,
with root pointer selection and a controlled varied-snapshot render. This finding awaits reviewer
closure on the corrected author freeze; the earlier58-pass result does not close it.

Final original `91498`, `physical-band-affected-v2`, terminated exit0: **58 passed, 0 failed,
0 skipped**, 7seconds. Production is unchanged from `45773`; the same snapshot regression now
also includes a positive later folder change on another root. All58 executed in the final TRX,
with no errors, timeouts, skips or unexecuted cases. These are the current author-freeze checks.

The explicit App component build uses:

```powershell
dotnet build src/Constellate.App/Constellate.App.csproj -c Release --no-restore -m:1
```

Final `physical-band-app-build-v1` terminated exit0: **0 warnings, 0 errors**, 2.09seconds.
The earlier `app-build-v1` was also green before the grouping correction; it is not substituted
for this final build.

## Visual comparison and limits

Inspected controlled headless renders in `tests/Constellate.App.Tests/bin/Release/net10.0/Rendered/`:
`worktree-bands-checkpoint-controlled-preview.png`, `worktree-bands-root-child-controlled-preview.png`,
`worktree-bands-scrolled-unknown-controlled-preview.png`, `worktree-bands-varied-snapshots-controlled-preview.png` and
`worktree-legacy-single-trail-controlled-preview.png`. Compared by eye with current design preview22
and the Night visual language: rounded folder/branch bands, harness hexes, amber replaced delivery,
file rings, square checks, white provenance and readable Inspector. The composite keeps both the
root file/check and its displaced child tray visible and individually pointer selectable. A normal
900px frame scrolls to unknown roots; the taller controlled composite exposes all bands for review.
These are implementation previews of controlled data, not native GUI screenshots or actual
worktree observations. Unsupported preview Tell/queue controls are not implemented here.

No full App suite, Host/Relate runtime, provider/model, native GUI, computer use or platform run
was performed for this increment. Prior385 full-App evidence is on the earlier pre-D12-layout-fix
source and is not a new D13 full-suite claim. Original actual132 and native sub-agent recordings
are untouched; their unchanged no-worktree layout has no applied WT1 observation to promote.
Actual shared-store/worktree discovery, Stop/read replacement and final integrated acceptance
belong to the phase's other owners. Both independent D13 reviews remain pending at author freeze.
`references.local.md` is absent; no reference code was needed, copied or closely adapted.
