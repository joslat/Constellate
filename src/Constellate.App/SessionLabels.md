# D14: wrapped session roles and clocks

18 November2026. Same second-harness phase. Isolated App-only correction from accepted D13
`00ed5567274b9348365b8bf46a7232fd0c6e1509`, in `track/worktree-bands-app`.
The current C20 runtime pins/Main and private qualification runner are not modified by this change.

The synthetic C20 headless preview exposed the existing fixed clock row overlapping a two-line
reported role. WorkspaceCanvas now measures the same FormattedText instance that it draws and
places the clock below the visible role. It preserves the original role text, width, font and
existing maximum height/trimming; full role text remains available in Inspector.

Short-role geometry stays unchanged. A three-line live role in a worktree band uses the available
gap below its halo so the role, clock and snapshot caption fit above the existing file ring.
File/check centers, root anchors, band/tray rectangles and content-height calculation do not move.
Extended label hit bounds participate in existing tray occupancy; the thin ROOT association and
file stem stay outside clock ink. No new layout framework, model or operational behavior is added.

## Evidence

All build/tests run in the App worktree, not Root/C20 output directories. Ignored logs/TRX/exits and
pre-fix images remain in `.relate/c20-session-labels/`.

`role-clock-red-v1`, original36741, terminated0passed/2failed, exit1. Its exact-color test fixture
did not account for antialiased text and failed the line-count setup assertion; it is not the valid
product RED. After correcting only the pixel classifier, `role-clock-red-v2` terminated0/2/0,
exit1. Both cases retained their two/three wrapped role lines and actual clocks, then failed
specifically at the role/clock overlap assertion on unchanged accepted production.

The measured correction's focused `role-clock-green-v1` passed4/0/0, exit0,589ms: two/three lines,
each live and ended. The added banded composite compares actual label glyph pixels before/after
adding a child tray and exercises pointer selection for root, child, file and passing check.
It retains the six-node path to exact recorded words and unchanged anchor/content height.

The design review then found that the shifted three-line live snapshot's visible lower/right
glyphs overlapped the file's old hit padding. Pointer resolution selected the later file target.
`caption-pointer-red-v2` reproduced that on the frozen first correction:0/1/0, exit1, expected
session but selected file. The earlier `caption-pointer-red-v1` had a missing required Check.at
fixture field, so its setup failure is retained and excluded from product RED evidence.

The bounded correction starts file hit padding below the measured snapshot bottom and ends the
snapshot's existing padding just before it. Drawing, target priority, file/check centers and
short-role pixels do not change. The new regression locates an actual lower/right caption glyph,
clicks it through the headless pointer API, then clicks the original file/check centers and
checks the unchanged root anchor. Focused `caption-pointer-green-v1` passed1/0/0, exit0,499ms.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~SessionLabelPresentationTests|FullyQualifiedName~WorktreePresentationTests|FullyQualifiedName~ObservedRunPresentationTests|FullyQualifiedName~ReplayTests|FullyQualifiedName~WindowTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~ClaudeAuthoredPreviewKeepsFrameAndUsesActualHarnessIdentityInBothViews|FullyQualifiedName~LateReportedStartTimeCannotReassignTheFirstObservedIdentityHue' --logger 'trx;LogFileName=caption-pointer-affected-v1.trx' --results-directory .relate/c20-session-labels --logger 'console;verbosity=minimal'
```

Original91944 terminated exit0: **64 passed,0 failed,0 skipped**,8seconds. Six new cases plus the
prior58 pure/headless presentation checks. Canvas/test hashes match before/after. Completed TRX has zero errors, timeouts or unexecuted
cases. Existing stale/provenance, old trail, worktree snapshot/folding/selection and child/core
occupancy checks remain green. No full App/native suite claim is made.

The earlier role/clock candidate had63/0/0 in `role-clock-affected-v1`, original5375. Its isolated
App component build, `dotnet build src/Constellate.App/Constellate.App.csproj -c Release
--no-restore -m:1`, terminated0 with0warnings/errors,2.66seconds (`role-clock-app-build-v1`). The
current caption correction rebuilt successfully as part of the64-case run. The legacy
no-worktree PNG remains byte-identical to its recorded D13 render, SHA256
`DDBE05DCE15B329798FC092287ABF30E1A5D4E89FDC2DA14CA4BE6FE4AAE4E3F`.

Inspected before images `role-2-lines-before.png` and `role-3-lines-before.png` and all four live/
ended after images `Rendered/session-role-{2|3}-lines-{live|ended}-controlled-preview.png`.
Inspected `session-role-3-lines-banded-core-controlled-preview.png`: role, clock and snapshot stay
in their band; tray, root, file/check and selected path remain available. These are controlled
headless implementation previews, not native GUI screenshots. Existing unrelated cross-band
packet labels retain their original placement; this correction is bounded to session labels.
The new `session-snapshot-caption-pointer-controlled-preview.png` was inspected and is byte-identical
before/after the hit-only correction. Generic `session-role-{2|3}-lines-controlled-preview.png`
files match the retained RED images: they are historical BEFORE evidence, not final after renders.

No Host/Relate/model/provider, GUI/CUA, protected original input, reference project, contract or
Root documentation was touched. The earlier private synthetic checker remains independently frozen
on the old accepted runtime until the coordinator supplies accepted fixed App binaries. Its native
input validation amendment and post-run imported-state recovery are separate same-phase work.
Both independent source/evidence audits closed with no findings on the frozen caption correction.
The coordinator authorized this commit; Root integration and actual-input headless renders remain
pending. This status-only note substitution changes no code/test hash or retained64-case evidence.

## 6 December 2026: Coding sessions are numbered

Every session started from "Start session…" records the role `Coding`, so in the walkthrough three of them looked the same.
The screen now names each by the order its start was recorded in the workspace: "Coding 1", "Coding 2", "Coding 3"
(`SessionNode.Number` and `SessionNode.Name`, set where the scene applies a `SessionStarted`). The recorded role stays
`Coding`; the number is only that order, taken from the recorded starts, so it is the same in every window, after the
workspace is reopened and at every replay position. A single session is "Coding 1". Other roles, among them the
checkpoint demo's Importer, Control, Proposer and Fixer, keep their own names. The name is used wherever a session is
named: the Timeline's lanes, the Workspace canvas, the Inspector, Conversation, Memory, deliveries and the Relate write
line ("session Coding 2"). The Memory graph's "Role" fact still shows the recorded role. Tests:
`CodingSessionNumberTests` and `ChatMemoryTests.SessionsStartedFromTheFormAreNumberedInStartOrderAndKeepTheirNumbersWhenTheWorkspaceIsReopened`.
