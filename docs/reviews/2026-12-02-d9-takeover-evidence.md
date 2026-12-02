# D9 evidence at the Windows takeover

2 December 2026. H15 stays accepted at 8/8 and the tracker stays at 77/91. D9 is open. Two
independent reviewers inspected the same retained R2 evidence without changing the UI or
substituting for the human repeat. They independently found that narrow-window legibility
remains below the 3/4 category floor. Several rubric checks still lack evidence, so there is no
aggregate score. The original R1 usability failure and the earlier f70d927 assessment are preserved.

## Read-only review of transferred j11

Normal Live startup of the disposable relocated j11 copy reproduced failure with local Windows
loopback. The sanitized App exception classified it as `Store / Reconcile / Other`. A read-only
query showed the ledger still declares the original shared-mind path. Current source derives
source identity from the physical Git paths. The underlying reconciliation condition was not
exposed by the sanitized result. No binding, authority, or raw evidence was rewritten.

A local helper under ignored `.relate/takeover-20261202/viewer` opens a fixed read-only export
of the copied ledger using the normal `ReplayDocument`, `ReplayController` and Avalonia window.
It requires the original receipt and projection metadata, validates the 140 ordered events,
and runs disconnected. The export used pinned `relate query ... --read-only --format json
--max-rows 141`; its SHA256 is `9b89de1c518851f90c712f21fc65a89a9c066490cbf5fd4e199f73d712099820`.
The App DLL was rebuilt from the reviewed checkout, and its copied viewer DLL matched it
by SHA256 `f61c070fede97be12bdc67efa57d9b5b97229f0237f9d057a4a98e43b2e277cf`.

The helper's `verify` command exited 0. At sequence 95 it found one pending proposal. At sequence
140 it found four sessions, two decision heads, and two checks. Replay was true, connected was
false, and compose was false. The native `show` command opened the read-only workspace. A
pointer action selected the 24-row passing result and the Inspector displayed the exact recorded
sentence. `M02-passing-result.jpg` is a 1935×1362 captured bitmap with SHA256
`350229deb6c395d3926ca6eee5fd2e1f64c5764572aed71cd6845cb855c4266c`. Logical client size and
scale were unmeasured. Physical interaction stopped when the user resumed using the desktop.
Normal viewer close and the rest of the navigation script were unobserved. All 69 original j11
workspace files still matched their I: copies by SHA256 after the probe.

For a daytime review, from the repository root launch the local read-only viewer with the
following command. Give the participant the [legend](../acceptance/ui-ux-legend.md) and the
five tasks from the [D9 rubric](../acceptance/ui-ux-gate.md). Record their own outcomes, friction,
help and elapsed time, alongside prior R1 familiarity and the read-only setup. Current live
composer and connected file-review behavior require their own applicable evidence.

```powershell
& ./.relate/takeover-20261202/viewer-3cbc228/bin/Release/net10.0/Constellate.SavedHistoryReview.exe show (Resolve-Path ./.relate/takeover-20261202/j11-canonical-private.json).Path
```

## Independent specification dispositions

F/G/W refer to current 4eaae42 native evidence at measured 1440×900 and scale 1. N refers to
earlier b64dc94 captures, typically 1100×791 and scale 1. H15 refers to the genuine a08e284/j11
run. Reviewers checked all 41 bitmaps in the two retained R2 indices against their recorded hashes.
The specification review independently checked all 20 earlier H15 captures too. The full original
hashes, contexts and limitations remain in the [R2 evidence index](../acceptance/evidence/2026-12-01-d9-native.json)
and the [H15 record](2026-11-30-native-joint-acceptance.md).

| Row | Evidence and disposition |
| --- | --- |
| S01 | F01/F02 and G01/W01 show the default frame and expanded views. Earlier N captures were 1100×791. F08 did not change the bounds. Exact 1100×760 and pointer resize remain open. |
| S02 | N08 and historical H15 S05 show the assumption, proposal, human gate and exact-Send promise. Current replay confirms a pending state; a populated active composer is unobserved on R2. |
| S03 | N07 and F06 show the old rule and stale holders. H15 separately records the unchanged exporter. The evidence supports the observed deliveries and comparison. |
| S04 | F02/F04 and current M02 show the 24-row result and exact words. H15 S10-full shows the entire path; current Essential moves that detail behind the Inspector. |
| S05 | F05 and G03 show the timeline, retained selection and observed child grouping. The child's phase and outcome are unreported; phased-run evidence remains open. |
| S06 | N03/N04 and H15 S11-lineage show basis, revisions and readable words. Search is visibly unavailable in the captured connection. Pin and retract require an applicability decision. |
| S07 | N14 shows one known workspace, supported harness rows, age and unknowns. The global home registry was already deferred. |
| S08 | N15/N16 distinguish unreported Bitdeer allowance from entered reset values. The same-account numerical gauge, age and time window are unobserved. |
| S09 | N16 shows the honest unavailable explanation. The previous positive C21 inspection exited 1 with the exact note unobserved. Its projected evidence alone leaves the native handover inspection open. |
| S10 | N18 shows unknown settings. Observed model, context, effort and mode or an approved applicability decision are still required for the full row. |
| S11 | F02/F04/F06 show current history, visible keyboard transfer and disabled composer. H15 S05/S06 preserve the active human approval. Current active draft/delivery and human outcomes remain unobserved. |
| S12 | F01/F02 and N02 show the typography, glyphs and visible focus. N02 clips the earlier-instruction caption. Minimum size and contrast coverage remain open. |
| S13 | F05/G03 and W02/W05 show linked selection, an observed child, and two physical worktrees. Worktree rule inputs are controlled. Full filter/clock co-ordination and owned workflow phase coverage remain open. |
| S14 | G02/N15/F01 show explicit unknowns and no generation claim. W01 and W06 can attribute controlled words to “you.” Use W02 with its expanded source disclosure for worktree evidence, and route the attribution finding for review. Native failed-refresh and last-known behavior remain open. |

| Category | Reviewer A | Reviewer B | Disposition |
| --- | --- | --- | --- |
| Specification and intended use | Unrated | Unrated | Some applicable rows still need evidence or a reviewed scope decision. |
| Task usability and navigation | Unrated | Unrated | Actual five-task repeat is pending. |
| Visual hierarchy and readability | 2/4 | 2/4 | The default story reads clearly. N02 clips the earlier-instruction action and N07 shows tiny role/result labels. The later App changes were focused on navigation. |
| Controls and interaction | 3/4 observed scope | 3/4 observed scope | Retained F02–F07 focus and navigation were exercised. Current active submission and pointer resize are open. |
| Accessibility and resilience | Unrated | Unrated | Full keyboard core tasks, minimum size, contrast and failure states remain open. |
| Story clarity and demo impact | 3/4 observed scope | 3/4 observed scope | Genuine result and words are readable. Timed rehearsal and current human understanding remain open. |

The three partial category results belong to the observed scope only. The minimum-size and
controlled-source attribution findings remain attached to their evidence. The user explicitly
resumed UI/UX development, so the current round now includes two bounded fixes for those findings.
No new cosmetic round is opened. No paid model, actual composer approval, fresh-person acceptance,
or platform qualification was run for this increment.

## Reviewed UI increment

Local `main` includes `3cbc228`. The earlier-instruction action has a short label, and the count
of recorded recipients wraps separately when the Inspector is open. It still selects the same
revision. Manifest-based recordings use recorded author and approval labels across Workspace,
Inspector, Timeline and Memory. The literal sentence and source author role remain inspectable.
Detached proposals are described as pending at the selected time. Genuine j11 review retains the
original user's recorded attribution. No approval, provenance, or ledger behavior changed.

- The two focused regression cases failed on the previous unchanged implementation and passed
  on the repaired source. The normal Release build of the App and App tests reported 0 warnings
  and 0 errors. The independent correctness and design reviews accepted the bounded changes.
- The direct xUnit runner executed 39 headless cases in `WorkspaceStoryTests`,
  `DetailLevelPresentationTests`, `KeyboardContinuityTests`, `ReplayTests` and `RecordedViewsTests`.
  It returned 36 passed and three failed. All three failed identically on baseline `828451b`:
  the Essential/Full technical-row visibility assertion and both timeline hit-target cases.
  The initial `dotnet test` attempt timed out connecting to the local test host under the
  sandbox. One preliminary direct filter matched zero; the reported 39 come from the corrected
  class-only filter. Original outputs remain in ignored `.relate/d9b` and `.relate/takeover-20261202`.
- The headless 1100×760 authored preview with Inspector open shows both the wrapped count and
  the complete action label. Private artifact `story-narrow-inspector-authored-preview.png`,
  SHA256 `c0a468b77e9ece436857ba022b01052efee95cedb3c54bdbc6a6c490580aa87c`. Native minimum-size
  acceptance, the human repeat, final category ratings and the full suite were not run on
  `3cbc228`. These remain open along with the release gates.
- The integrated `3cbc228` Release App passed `--verify-replay --recording
  demo/recordings/first-live-claude/manifest.json --moment Passing` against pinned Windows Relate
  with a fresh scratch root. Exit 0 confirmed 22 observations, two heads, two stale holders,
  one passing provenance path to the exact approval, and a recorded 24 rows with none missing.
  Console only, with local loopback. No model call or recorded source execution occurred.

## Current viewer and headless checks

The separate `viewer-3cbc228` build uses the current reviewed App assembly, SHA256
`380960968261246003d104159eb8f9c9365bd05006955399f2c96f66dfc99c5d`. Its `verify` command exited 0
against the unchanged saved export. It reported one pending proposal at sequence 95, four
sessions, two heads, and two checks at the final sequence 140, and no connection or compose
capability. The first viewer remains available as historical native evidence. The updated
viewer has not yet been exercised natively or by the user.

The Timeline tests were clicking at y=498.5 DIP with a scroll viewport ending at 494 DIP.
They now scroll the lane into view, assert its point is within the viewport, and exercise the
same real pointer click and session-selection assertions. The Inspector test was collecting
every logical TextBlock on the window, including an unrelated mode-specific combined Memory
row containing `check not reported`. Its warning assertions now inspect the selected Inspector
panel, while retaining the existing row identity, revision, composer and navigation checks.
Independent correctness and design review accepted both fixture corrections. The App code
stayed at `3cbc228`.

`dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore
--no-dependencies --artifacts-path .relate/d9b -m:1 /nodeReuse:false -v minimal` passed with
0 warnings and 0 errors using the existing reviewed dependency build. The direct xUnit run of the
same five suites then passed 39 of 39, zero failed, skipped or not run. Original 36/39 and diagnosis
outputs remain in `.relate/d9b`. The native minimum-size verification and the five-task human
repeat remain pending. No model call, Windows setting change, full-suite run or native release
qualification took place in this continuation.

## Native Windows client layout on 3cbc228

The private `native-layout-3cbc228` probe rendered the current App with the genuine 140-event
j11 history. Each run opened an inactive Win32 window, selected the passing result through the
controller, read actual client geometry and DPI from Windows, rendered the client to a PNG, and
closed normally. No desktop input, live connection, composer authority, or paid model was used.
The source export retained the same SHA256 recorded above.

| Native setup | Measured client | Render SHA256 |
| --- | --- | --- |
| Standard default request | 1440×900 DIP and pixels, 96 DPI, scale 1 | `9dadc155e9f08cf70be1a280ab123d52f94bf137fac9a8b2123407ddb6bd9012` |
| Standard minimum request | 1100×791 DIP and pixels, 96 DPI, scale 1 | `6475e841fda5d7c6ee64f04191e44da4599a1215d0a3e64b4ecc9c505c950650` |
| Set width and height to 1100×760 after opening the regular default window | 1100×791 DIP and pixels, 96 DPI, scale 1 | `6475e841fda5d7c6ee64f04191e44da4599a1215d0a3e64b4ecc9c505c950650` |
| Probe-only adjusted height request of 729 DIP | 1100×760 DIP and pixels, 96 DPI, scale 1 | `7321e7d5c6b27c229264f49f9b5297b5a424ba0bb9dc09eed575bb721d66253d` |

Both independent reviewers verified that the complete recipient count and earlier-instruction
action were visible with the Inspector open in the two narrow renders. The earlier 23-row
failure and missing row 17, the 24-row passing result and the exact recorded sentence were
readable there and in the default-size review. The PNGs and Win32 measurements remain under
ignored `.relate/takeover-20261202/native-layout-3cbc228`.

The exact client establishes the revised replay layout at the intended size. With the product's
usual 760 DIP minimum, both minimum-size startup and setting the dimensions after the default
window opened measured 31 DIP taller. Those two renders were byte-identical. The override was
isolated to the probe. Normal minimum sizing, pointer resizing, positive live composer behavior,
other DPI/view variants, overall D9 score and the actual user repeat remain open.
