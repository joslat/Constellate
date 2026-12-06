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

From the repository root, launch the local read-only viewer with the following command. Give
the participant only the [legend and five tasks](../acceptance/ui-ux-legend.md). Record their
own outcomes, friction, help and elapsed time, alongside prior R1 familiarity and the
read-only setup. Current live composer and connected file-review behavior require their
own applicable evidence.

```powershell
& ./.relate/takeover-20261202/viewer-harness/bin/Release/net10.0/Constellate.SavedHistoryReview.exe show (Resolve-Path ./.relate/takeover-20261202/j11-canonical-private.json).Path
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
| S01 | `2063751` reaches the standard 1100×760 Windows client minimum, with the Inspector open and selection retained. Native track limits passed at 96 and 168 DPI, including a display round trip, maximize and restore. Desktop input on `9754608` dragged the top-left corner diagonally to the exact client minimum at 96 DPI. The prior caption, top-edge and unsuccessful bottom-right observations are retained. |
| S02 | N08 and historical H15 S05 show the assumption, proposal, human gate and exact-Send promise. The current native outage and reconnect probes show a populated draft during an eligible, borrowed connection. Human editing and submission in the current owned workspace remain unobserved. |
| S03 | N07 and F06 show the old rule and stale holders. H15 separately records the unchanged exporter. The evidence supports the observed deliveries and comparison. |
| S04 | F02/F04 and current M02 show the 24-row result and exact words. H15 S10-full shows the entire path. The current 1100×760 replay retains the six linked identities and renders the exact sentence in each view. |
| S05 | F05/G03 and the native group/member renders show Timeline, the linked Inspector and one child grouped under its recorded root. The reviewed `observed-subagents-v1` boundary applies to those observations. [The December disposition](2026-12-03-d9-specification-disposition.md#observed-workflow-grouping-in-s05-and-s13) records why named workflow fields are out of scope for this protocol. Positive named-workflow evidence remains open. On `21863c2`, controlled coincident captions open their own evidence and Timeline has an in-view keyboard route. |
| S06 | N03/N04 and H15 S11-lineage show basis, revisions and readable words. The narrow read-only Memory shows the approved wording and retains the passing-result Inspector and clock. Search is visibly unavailable. The [reviewed Memory decision](2026-12-03-d9-specification-disposition.md#memory-actions-in-s06) separates retention Pin, Give to session and Retract. Live implementation and native evidence for the acts remain open. |
| S07 | N14 shows one known workspace, supported harness rows, age and unknowns. The global home registry was already deferred. |
| S08 | N15/N16 distinguish unreported Bitdeer allowance from entered reset values. The same-account numerical gauge, age and time window are unobserved. |
| S09 | N16 shows the unavailable destination explanation. Current C21 read-only Windows captures show the exact historical note at request, context and native receipt confirmation. A current live eligible destination and the actual human Start action remain unverified. |
| S10 | `c4a59d6` displays Model, Context, Effort and Mode in a read-only block. The current [owned Windows Claude follow-up](2026-12-03-claude-owned-settings.md) captured Model, startup Mode and context capacity from one real Importer, and three native Inspector renders show the relevant fences. Effort and context use stayed unreported. The older j11 canonical receipts lack these fields. Broader harness coverage and human review remain open. |
| S11 | F02/F04/F06 show history and keyboard transfer. H15 S05/S06 preserve actual human approval. The controlled native composer kept a draft read-only through an outage and restored editing after the feed recovered. Current human editing and submission remain unobserved. |
| S12 | F01/F02 and N02 show the typography, glyphs and visible focus. The clipped earlier-instruction caption in N02 was fixed. The native 1100×760 Essential render has a 360-DIP Inspector and the visible earlier-instruction action fits. Desktop Tab moved Inspector focus and Enter opened the exact recorded sentence at the minimum. The [settled Full-detail Timeline contrast sample](#settled-full-detail-contrast) passed. Other surfaces and states, the number-row shortcuts and full keyboard reach remain open. |
| S13 | F05/G03 and W02/W05 show linked selection, an observed child, and two physical worktrees with immutable checkout identity. The narrow j11 sequence keeps the selection and clock across Workspace, Timeline and Memory. Timeline's local filter reduces deliveries from four to two. Neighboring marks use their nearest centers. The shared harness filter passed across all four native views with controlled mixed input. `21863c2` resolves the reproduced caption collision in the controlled native comparison. Owned workflow phase coverage remains open. |
| S14 | G02/N15/F01 show unknowns. Native ledger-loss probes show retained passing evidence, disabled Send, a visible draft and automatic recovery. The native Essential view shows a controlled check's unconfirmed outcome and opens its measured facts without a second post. On `6ef73ff`, the native comparison confirms a previous Send from its original approval receipt after an initially unavailable read and retains later draft text. This is controlled fault evidence. |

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

### Native minimum tracking diagnosis

The `native-track-minimum-3cbc228` probe measured Win32 outer, client and minimum tracking
dimensions for the standard decorated window and a probe-only unextended-frame control. Both
reviewers found the same physical explanation. The standard frame computes a 39-pixel vertical
allowance. Constellate extends its client into the top part of that frame, so the measured
nonclient height is 8 pixels. The 31-pixel difference remains in Avalonia's minimum tracking
calculation. The large Windows work area and taskbar visibility did not constrain the result.
See the pinned [Avalonia 12.1.6 message handling](https://github.com/AvaloniaUI/Avalonia/blob/12.1.6/src/Windows/Avalonia.Win32/WindowImpl.AppWndProc.cs#L739-L780).

| Native variant at 96 DPI | Client | Outer and minimum track |
| --- | --- | --- |
| Standard minimum startup with taskbar entry | 1100×791 | 1116×799 |
| Standard post-open size request with taskbar entry | 1100×791 | 1116×799 |
| Standard minimum startup with taskbar entry hidden | 1100×791 | 1116×799 |
| Probe-only unextended frame | 1100×760 | 1116×799 |

The three standard captures match the earlier minimum render hash `6475e841…0650`. The
unextended client matches the earlier exact-size content render hash `7321e7d5…253d`. The
unextended frame was a diagnostic control. The integrated scope and caption are part of S01.

The private `native-track-candidate-3cbc228` prototype forwarded the native message first
and used a DPI-derived correction for the extended framed window's minimum tracking size.
It preserved the original App and history hashes. Minimum startup, an Avalonia size request and
a Win32 size request below both limits each produced a 1100×760 client with a 1116×768 outer
minimum. Default 1440×900 and the unextended control's 1116×799 track were preserved. The
default and exact-size renders were byte-identical to the earlier native default and
diagnostic client renders. Every run exited 0 using an inactive read-only window.

Both reviewers accepted the prototype evidence at 96 DPI. It reads the requested extension
hint and assumes the restored frame geometry. Integration would need guards for the actual
applied extension and window state, callback removal on early failure, and a safe fallback if
native APIs are unavailable. Native drag and caption behavior, maximize/restore and monitor DPI
transitions remain unverified. S01 stays partial and the 1100×760 design target remains in force.
No system setting or App code changed. No desktop input, new human result or paid model was used.

## Historical C21 hand-over on the current App

The private `native-c21-3cbc228` probe opened the product's Review hand-over action in a
disconnected native window. Both reviewers observed the exact retained note and read-only
sheet. The banner identifies the controlled Copilot donor, task and note, and the actual
historical Claude receipts. The program checked the displayed text against the retained
request payload, verified no enabled Start or composer authority, and checked the source and
App hashes before and after the run. All captures measured 1440×900 at scale 1.

| Recorded prefix | What the native sheet showed | Render SHA256 |
| --- | --- | --- |
| Sequence 4, request | Recorded request and note. Recipient start, context and confirmation not yet reported. Zero packets. | `c43ee5b79fe73f3b8b4cac49bf542b0801e2b1c224bb02a00a3647bb89722e35` |
| Sequence 6, context | Recipient started. Context issued for two scoped keys, with zero packets and no confirmation. | `35de0b39d0af298058a2c64be260c4f01396f0ed47008b67a55b2a39e1994783` |
| Sequence 10, confirmed | Two historical packets, native receipt confirmation and recipient end. Task success remains unreported. | `90be0e142fdc1796877494c0635ad160dca2f53fb5ed2c21eecab996dee8467b` |

The new probe closed normally with exit 0 and three checked captures. The original unconfirmed
run remains intact at result SHA256 `6c8d1881ddf4b89186d5d586e9f4dddd805918187af44c3499fe310ca6763a70`.
This verifies S09's positive historical display at the three clock positions. The current
live eligible-destination and human Start states still require evidence or an independently
reviewed applicability decision. No desktop input, actual approval, new hand-over or model
execution occurred.

## Grouped-run and worktree recordings on the current App

`native-variants-3cbc228` loaded the original retained packages through the normal replay
admission path and the pinned Windows Relate executable. All three launches used new scratch
stores and inactive native windows. Each run closed with exit 0, original Relate
child confirmed exited, and both manifest and event SHA256 pins unchanged. The App module matched
`3cbc228`. The following captures are 1440×900 client renders at scale 1.

| Slice | Evidence | Render SHA256 |
| --- | --- | --- |
| Group, 6 applied events | The bracket and Inspector identify the derived root group with one observed member. A workflow name, phase and purpose are unreported. | `6402ee8332d0d7fc5993bee7163da04e06ac11a634e91d9b0f0b82f140049cc9` |
| Member, same prefix | The observed member is selected in the Timeline, with the same root scope. The Inspector tree reports neither a child task outcome nor inherited Mind delivery. | `4ab2e8d37c494812616784f1132c00cfdaf964e7b809c29319f5a4cdbfa34a62` |
| Worktrees, 13 applied events | The app projects two physical worktree bands. This client capture shows the first band, controlled-rule source disclosure and recorded approval attribution. | `877fa6abc9369fa4348a3a69de980a59612f787dfb7ededc03ea8f01d1d10f29` |
| Worktrees, linked Timeline | Both root lanes appear and the Inspector retains the selected checkout observation. Overlapping packet labels remain visible where time positions are close. | `cc9b9a17fc56f33095b559c4f5d127d9415173ed3fa30cd2a008d995518a92cd` |
| Worktrees, second checkout | Scrolling the Workspace shows the second worktree band and the selected root's immutable checkout snapshot. The declared context identifies the controlled rules and actual sessions. | `f3f41fe47b2111d691edf326287712063d93f8f33da2b373365dd56c3d9c39f7` |

The observed child and the two physical roots are historical. Rule and composer content in
the two-root case are controlled fixtures, and the client labels the approval as recorded.
Related limitation text below the Inspector fold was checked in the native control tree.
These are programmatically navigated recording views. They contribute to S05 and S13 without
establishing interactive clock/filter behavior, newly executed workflows, task outcomes, or an
aggregate D9 score. No model calls occurred.

## Loss of a connected ledger on the current App

The private `native-refresh-3cbc228` probe loaded the accepted, sanitized 22-observation
recording into a new Relate scratch store. The product's borrowed ledger window followed the
latest local observation and selected the passing check. A successful refresh established the
before state. The probe stopped only its owned Relate process, waited for its exit, and called
the same product refresh again. It observed the real local connection failure. The preserved
scene and document objects, selected check, event clock and sequence 132 were unchanged. No
Send was invoked and no user's workspace store or source files were opened.

| 1440×900 native client at scale 1 | Visible status | Render SHA256 |
| --- | --- | --- |
| Before stopping Relate | Live connection to the explicitly labelled controlled store. The earlier failure, passing result and exact shared instruction are visible. | `fac6134f1eccf004c8b041212658c3409a251c96d64d2ea64544bcec1536a58d` |
| After failed refresh | Connection unavailable. The source says it is showing the last verified observations. What next offers inspection of the retained instruction and explains that actions are disabled. | `812f4eda338e3c73313246f48ebb9f2385b18d235928ae89ca345ede64e66969` |

Both reviewers checked both images against their hashes. The same event clock is the historical
observation time, not refresh time. The passing check is selected in both states, although the
Inspector panel is closed. Send was disabled during loss, but this state had no actionable
proposal or draft before loss. An active draft, an unconfirmed action, subsequent reconnection
and human usability remain unverified. The original sandbox startup timed out before the local
store was available. The loopback-permitted run closed normally, exited 0 and left the original
recording pins unchanged. No desktop input or paid run occurred.

## Settings scope

S10 requires the read-only Model, Context, Effort and Mode display from the application design.
Before `c4a59d6` the Inspector rendered one generic unknown message. The j11 canonical CLI frame receipts
retain receipt identity, frame digest, type and timing fields. An offline check of the retained
Windows files joined 118 raw-only canonical receipts to 76 distinct private frames by workspace,
session, run, ordinal, digest and byte count. Native session identity was consistent for each
role. Both reviewers confirmed the evidence scope. The correctness reviewer independently
matched all 118 events to the immutable outbox intents and receipts, including receipt sequence,
event source identity and recorded time. The other retained frames were outside the settings audit.

| j11 role | First reported model and startup mode | Reported context-window capacity |
| --- | --- | --- |
| Importer | Sequence 2 | Sequence 35 |
| Control | Sequence 39 | Sequence 70 |
| Proposer | Sequence 75 | Sequence 104 |
| Fixer | Sequence 109 | Sequence 137 |

All four roles report `zai-org/GLM-5.3` in their CLI startup records, 47 bound assistant frames
and the four per-model result records. Each startup record reports Claude permission mode
`default` at that moment. Each result reports a window of 1,000,000 tokens. These are historical
Claude client reports. Current permission, context use, effort, and provider serving limits
remain unreported in this evidence. Each value becomes available at its own recorded sequence.

The report SHA256 is `f38187953e075d619c8818f680227c5827ed9497aa13cdedd0c10b320f2428bd`.
The pinned 140-event export is unchanged. The private audit reports counts and selected setting
values. Original frame bodies and private run metadata stay local.

### Forward capture and display

`c4a59d6` adds optional settings to the one raw frame receipt already written for an admitted
Claude startup or result. The recorder retains rejected frames with their original raw metadata.
It preserves the existing identity formula and emits one mandatory receipt per frame. Older
outbox recovery reuses stored intent bytes. The new fields are descriptive, with no rule,
composer or settings authority.

The Inspector shows Model, Context, Effort and Mode for the selected session at the displayed
ledger position. A result must match the observed startup's run, native session and model with
a later frame ordinal. A new observed startup clears older settings. Reported or unbound startup
records cannot replace verified values. Unknown fields stay explicit. Context capacity is
labelled as the window reported in the CLI result, and context use remains unreported.

Windows Release builds for the three affected test projects passed with zero warnings and
errors. Direct xUnit ran 40 affected App checks and 27 existing recording checks. The .NET test
host ran 78 contract cases, 41 recorder cases, and four immutable outbox recovery cases.
Together they passed 190 distinct cases. The positive recorder case used an owned synthetic
CLI with the real Mind host and pinned local Relate. It verified the original frame digest, a
single raw receipt per frame, successful owned closure, and selection of the matching model's
window. A rejected init retained one raw receipt without settings. Earlier NuGet source and
test-host failures remain in `.relate/d9settings`. The required cached package matched the
installed copy by SHA256, and the loopback-permitted run completed the affected tests.

Both reviewers inspected the final source and evidence. The controlled, explicitly labelled
native authored preview rendered the actual App at 1440×900 and scale 1, with display values
from the sanitized Fixer audit. It used local preview records to verify clock-dependent display.
No original event or receipt was altered. The App module SHA256 is
`049a17b1a3fb69e6297d4bd25d1b758eb674888a6baf74fc06be51db0e9f68fc`.

| Preview fence | Visible settings | Render SHA256 |
| --- | --- | --- |
| 108, before startup | Four explicit unknowns. | `8841cafe13447725bdcbf69c6119cc2e55354105073ce8d726e74adbeb18e97d` |
| 109, startup | Model and permission mode reported at startup. Context and Effort unreported. | `ed04ea60120609fcca48f9e473d702c48ab0bce6be1699d45683822fb59f249c` |
| 137, CLI result | Context window added. Context use and Effort unreported. | `650555ccfd05ba9cc63a4eaa5f762511bb80ab1add53566fad2d80f1c8834d76` |

The special preview is separate from the migrated j11 review. The updated read-only viewer
passed its console verification of the original 140 observations. The old canonical receipts do not
contain these setting fields. Actual owned native verification with new receipts, additional
harnesses, and a separately reviewed historical import or equivalent disposition remain open.
No picker, settings mutation or new model call took place.

## Product Windows minimum and mixed-DPI verification

`2063751` corrects the Windows tracking limits for the restored, fully framed MainWindow
when the client extends into the title bar. It lets Avalonia and Windows process the native
message first, then uses the current scale and restored frame to set the client minimum.
It leaves the non-extended, maximized and minimized cases to the original handler. Both
independent reviewers accepted the two-file change. The maximized/minimized guard resolves
the issue found in the initial correctness review.
See [Avalonia 12.1.6's window procedure](https://github.com/AvaloniaUI/Avalonia/blob/12.1.6/src/Windows/Avalonia.Win32/WindowImpl.AppWndProc.cs)
and [Microsoft's tracking message reference](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-getminmaxinfo).

The paired probe uses the actual product `MainWindow` and the same read-only j11 export.
Its Windows messages target only its owned window. The baseline exited 1 at the geometry
assertion. The candidate scenario, exact minimum startup, and Inspector-open probe each
exited 0 and confirmed their windows closed. Width and height are client dimensions.

| Case | Observed result |
| --- | --- |
| Default, 96 DPI | Both builds 1440×900 DIP and pixels. The default image hashes match. |
| Restored window, undersized Win32 request | Baseline 1100×791 DIP. Candidate 1100×760 DIP with 1116×768 outer and tracking size. |
| Maximized and restored | Both use the same 5120×1392 maximized client. The candidate restores to 1100×760. |
| Actual display move from 96 to 168 DPI and back | 1100×760 DIP on both displays. The second display measures 1925×1330 client pixels and 1949×1342 physical tracking size. The original dimensions return on the first display. |
| Standard minimum startup with the Inspector open | 1100×760 DIP at 96 DPI, 360-DIP Inspector open, passing result selected, exact earlier-instruction action visible and within its card. Render SHA256 `7321E7D5C6B27C229264F49F9B5297B5A424BA0BB9DC09EED575BB721D66253D`. |
| Plain frame | Both builds 1100×760 client with 1116×799 outer and tracking size at 96 DPI. |

The first geometry probe's `InspectorVisible` field checked a child rather than the rendered
pane. Its default and minimum-startup images show the Essential story with the Inspector
closed. The separate Inspector probe checks the visible sidebar width and retains the
original default and startup reports. The Inspector-open candidate image matches the
previous private exact-size layout reference byte for byte.

The normal App executable was also opened in the packaged read-only replay. Desktop pointer
input moved its title bar by 250×70 pixels. The caption Maximize and Restore controls worked.
Dragging the visible top edge reduced the captured window height from 901 to 761 pixels.
Two bottom-right corner drags and one left-edge attempt did not resize it. Native hit-test
messages returned caption and corner targets, and the geometry probe separately confirmed
both minimum axes. This earlier run did not observe a successful diagonal movement. The app exited 0
via normal close. This interaction was an engineering check and carries no user-task score.

```powershell
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 -p:UseArtifactsOutput=true -p:ArtifactsPath=$artifacts
& $appTests -class 'Constellate.App.Tests.WindowChromeTests' -class 'Constellate.App.Tests.WindowTests'
& $appTests -method 'Constellate.App.Tests.WindowChromeTests.AllowanceChipReceivesClientInputAndTogglesWithoutChangingLedgerOrCoding'
```

The Release build passed with 0 warnings and errors after restoring the retained Copilot
runtime cache. The first build's download failure is preserved. Nineteen focused cases
passed in the initial 21-case run. The two allowance cases stopped at Relate startup and both
passed on the loopback-permitted rerun. This proves 21 distinct scoped passes. No model call,
human approval, whole platform suite, or fresh-person review occurred. Private evidence is
under `.relate/d9-minimum`. The candidate App module SHA256 is
`8B7857779A9E61A76B3E94E3A59F5A2A7A08A9937594384D4A149640163E1CB4`.
The updated viewer console check verified all 140 observations on the same private export
with this exact module, read-only and disconnected.

## Narrow history navigation and Timeline marker selection

`938d07b` resolves overlapping Timeline hit areas using the distance to each marker's drawn
center. Hover and selection use the same lookup. Exact ties and the precedence of session
rows, revision spans, and group rows retain paint order.

The 1100×760 replay reproduced a delivery and file 2.836 DIP apart on the same lane. In
`2063751`, passing a routed pointer event at the delivery center selected the file. The
fixed App selected each mark separately at the same locations and held sequence 140.
The new headless regression also reproduced the wrong file tooltip and verifies the corrected
tooltip and selection for both marks. The original native exit 1 and test failure are retained.

A separate inactive native replay drove the product history actions and routed view shortcuts.
Both independent reviewers checked the original six render hashes. The final App produced
all six hashes again with the same untouched 140-event private export. Both fixed probes
exited 0, confirmed window closure and retained disconnected, read-only state.

| View | Fence | Observation |
| --- | --- | --- |
| History Waiting | 95 | One pending proposal and a separate assumption. Approval unavailable. |
| History Impact | 107 | Two stale importer recipients. One separate summary recipient and the same summary rule at both fences. |
| Passing in Workspace | 140 | 24 rows with none missing. Six linked identities from the check to the original human sentence, which is visible in the Inspector. |
| Timeline, Full detail | 140 | The same selected check, Inspector and exact sentence. The view-local filter changes four deliveries to two with the same clock and checks. |
| Memory, Full detail | 140 | The same selected check and sentence. The ledger displays the current importer rule and three recorded revisions. Some table fields require scrolling. |
| Workspace return | 140 | Selection, Inspector tab, scrubber and exact sentence still match. |

The retained narrow captures use in-process routed input. They leave the human five-task
assessment open. The Timeline filter applies only to replaced deliveries in that view.
The design's shared harness filter, label crowding and true coincident point centers remain
separate limitations.

Release and 33 focused App checks passed, with zero failures, skips or build warnings. The
original broad run and the exact old App both reproduced four stale chart tests. Those tests
now open the Workspace connections view before measuring geometry. In the dense pixel
comparison, the control omits only the two group observations. Their earlier raw-only status
added a source warning and shifted the canvas. Both arms now show the same core observations
without the warning, and the original per-trail pixel and pointer assertions pass. Both
independent reviews accepted the source and affected test changes. No model or actual composer
approval ran.

```powershell
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 -p:UseArtifactsOutput=true -p:ArtifactsPath=$artifacts
& $appTests -class 'Constellate.App.Tests.RecordedViewsTests' -class 'Constellate.App.Tests.DetailLevelPresentationTests' -class 'Constellate.App.Tests.ObservedRunPresentationTests'
& $nativeProbe minimum-markers $privateJ11Export $newOutput
& $nativeProbe minimum-navigation $privateJ11Export $newOutput
```

Private evidence is under `.relate/d9-minimum`. The fixed markers and six captures are indexed
by `fixed-minimum-markers.jsonl` and `fixed-minimum-navigation.jsonl`. The current App module
SHA256 is `4E0DEB4C4589F3B562F8E3E7B2B8B4EE54FB1EF62422C174D513820A99374DB6`.
The refreshed private viewer's console verification passed on the same original 140 events.

## Keep the unsent composer draft visible during ledger loss

The earlier disconnected passing-result case had no active draft. The new controlled case uses
the accepted recording through sequence 101, before any human answer. A borrowed connection to
an isolated replay store opens the pending proposal in Conversation, matching the App's
automatic selection when a proposal is ready. Only the probe populated the text field.
The native window was inactive, hit testing was disabled, and no Send was invoked.

After only the probe's Relate process exited, the original App retained the draft text but
collapsed its automatically opened pane. The fix in `e84c4d1` keeps the pane open while a
connected view has a retained draft and the ledger is unavailable. The draft is read-only,
Send is disabled, and history keeps its existing read-only behavior. Both reviewers accepted
the code and verified the 1440×900 native before/after renders at scale 1.

| Native client | Draft and Send | Render SHA256 |
| --- | --- | --- |
| Connected on both App builds | Same unsent draft visible and editable, Send enabled in the controlled UI. | `804e0b7f7c82b73727a8c029f0c7ab4a8ee35162c73cd8e85f6e7f9cfb194203` |
| Outage on original App | Draft text retained, pane hidden, and Send disabled. | `55b8ed7e8ef6e9c2aa1efaf9bb42755a48689f920ff128a46576e39ce4ea4075` |
| Outage on repaired App | Same draft visible and read-only, Send disabled, outage and retained evidence explained. | `e029ade55947d515aea08c1aba0a860c83662f75c36d5144c6cfc05d7e68451e` |

The baseline probe exited 1 at the visibility assertion. The fixed probe exited 0 and the
owned Relate process exited. The pending selection, scene and document stayed the same.
Read-only queries after shutdown found 15 records at fence 101 and zero composer-word records
in each scratch store. Both accepted package hashes remained pinned. This first paired
run ends after the outage. The later reconnect case below extends it without invoking Send.

The new headless regression failed on the original App at draft visibility and passed on
the repair. It also verifies that an empty automatically opened pane can close, the exact
multiline draft is preserved, editing returns on controlled recovery, and zero writes are made.
The Windows Release build of the App and App tests completed with 0 warnings and 0 errors.
The five affected headless
suites passed 39/39. An initial broad filter included the store-backed recording suite in a
Git-contained temporary directory and failed fixture setup. On the correct Git-external
temporary directory the suite found a stale source-header assertion, reproduced on the original
App. The corrected test verifies Essential and Full detail, plus the visible source limitation
in the expanded disclosure. The full recording suite passed 27/27. The three passing runs cover
67 distinct cases. Original failures and XML results remain under ignored `.relate/d9b` and
`.relate/d9draft`.

The updated private viewer passed its `verify` command on the same 140-event export. Its App
module matches the repaired native probe at SHA256
`af28cf0e75af39c33c626b24c849fcac0527e53fefe906985459ebfcfebf370c`.
The actual five-task result and whole release qualification remain pending. No model call or
new human approval occurred.

### Automatic recovery in the same Windows window

The private `native-draft-reconnect` probe stopped the first owned Relate process and waited
for an actual failed refresh. A distinct process then served the same scratch database at
the same local endpoint. The app window, ledger session and driver stayed open. The standard
periodic reader restored the feed and editability. The probe made no explicit refresh after
the second process started.

At 1440×900 and scale 1, the ready and restored frames matched byte for byte at SHA256
`804e0b7f7c82b73727a8c029f0c7ab4a8ee35162c73cd8e85f6e7f9cfb194203`.
The outage matched the fixed held frame at
`e029ade55947d515aea08c1aba0a860c83662f75c36d5144c6cfc05d7e68451e`.
The draft, pending selection, Conversation tab and historical event clock stayed the same.
The outage explicitly shows the failure and disables Send. Send eligibility returns only
after the same pending proposal is verified again.

The 15 canonical records at fence 101 had the same before/after SHA256
`ccd1eef8302828e5430e1d84275e610ea02dc2691713c75194469747e07942ed`.
An offline read-only query after shutdown also found 15 records and zero composer-word
records. Both reviewers verified the scope, source and image pins. The probe exited 0,
the window closed, both child processes exited, and stderr stayed empty. The native
borrowed-ledger case exercises recovery from a local process outage. The owned operational
host, an unconfirmed acknowledgement and actual human interaction remain outside this case.

### Current Inspector draft through a ledger outage

The `1b8a500` participant build repeated the approved local fault
scenario at 1440×900 and 1100×760 at 96 DPI. The proposal and rule
approval draft now appear in **Inspector**. The test used the 15-record
prefix of the repository's checkpoint recording through event 101, before
the recorded approval. It entered its own unsent draft on a borrowed
connection to a disposable Relate store.

| State | What the current Windows App showed |
| --- | --- |
| Connected | The pending proposal stayed selected. The exact draft was editable and **Approve rule** was enabled. |
| Relate process unavailable | The same draft remained visible and read-only. **Approve rule** was disabled. The header identified the outage, and Workspace explained that it was showing the last verified observations. |
| Connection restored | A new Relate process served the same scratch store at the same local endpoint. The existing window's periodic reader recovered without a manual refresh. It restored editability and the approval control at the same proposal and clock. |

```powershell
python D:/Constellate/runs/Constellate-D9-Inspector-Reconnect-20261204/Run-VerifiedInspectorReconnect.py
pwsh -NoProfile -File D:/Constellate/runs/Constellate-D9-Inspector-Reconnect-20261204/Verify-ClosedReconnectStores.ps1
```

Both final commands exited 0. The two native windows and their four
owned Relate processes closed. The ready and restored captures differ
only in a 5×5 area in the animated header at each size. The first probe
used an outdated approval caption and stopped before the outage. Its
trace is retained. The corrected probe rendered six frames with the
current caption. At minimum size, the prior 23-row failure, pending
proposal, outage warning, exact draft and approval control are legible.

The original recording and all 121 viewer files kept their hashes.
The canonical prefix kept the same preflight and recovered digest
`CCD1EEF8302828E5430E1D84275E610EA02DC2691713C75194469747E07942ED`.
Read-only queries after closure found 15 events at clock 101, zero
composer-word records and zero ledger approvals in each scratch store.
Those queries kept the closed stores unchanged. File and process pins
are in `D:/Constellate/runs/Constellate-D9-Inspector-Reconnect-20261204/verification.json`,
SHA-256 `E31FED066BA0B17DA295D99150DF5E26A0880DD731F1C37B6AF00FE2939EC531`.
The probe blocked hit testing and invoked no human action or model call.
Both independent reviewers verified the captures and accepted this
controlled fault evidence. Actual human submission and D9 acceptance
keep their own evidence requirements.

### Lost check receipt on the current App

Two existing affected tests passed on the Windows Release `c4a59d6` runner. Both use an
isolated real Relate and Mind host and deliberately lose the response after one check
commit. The App retains the measurement and the unconfirmed receipt state. A later readback
finds the original committed check, while the UI continues to report the returned receipt as
unreported. The check-run and advance controls are unavailable, the original operation is
retained, and the post count stays one.

```powershell
& $appTests -method 'Constellate.App.Tests.BaselineRecoveryTests.LostActualHostReceiptPreservesMeasurementAndNeverReposts'
& $appTests -method 'Constellate.App.Tests.LiveWorkflowTests.UnconfirmedRecordedCheckRetainsActualMeasurementWithoutARepostOrAdoptedReceipt'
```

Each exited 0 with 1 passed, 0 failures and 0 skips. The reports and XML are in `.relate/s10`.
The first uses a controlled measurement. The second drives the Avalonia headless workflow.
Neither tests receipt loss after human approval or exposes native interaction evidence. No
model or actual composer approval was run.

### Native Essential check details

Windows App candidate `d1e560d` ran the existing reviewed importer and control fixture.
Its real local Mind host committed the 23-row recovery check once, with row 17 missing.
The controlled transport withheld the returned receipt. The baseline native Inspector
showed the missing receipt and retained result, while the Essential next-action card only
offered the recorded importer result. The App now shows the unconfirmed status on that
card and **Review check details** opens the existing Inspector disclosure.

In the 1100×760 native candidate, the notice and action are visible at scale 1. The routed
action opens the detail that reports the measured 23 rows, missing row 17 and the unreported
receipt. The actual local ledger returned the same committed check. One post and zero composer
words were observed, and both the window connection and owned Relate process closed cleanly.
The details link is presentation only. Pending proposal and file-review actions keep their
existing priority. The copy also applies if inspection stops before producing a measurement.

The new regression reproduced the absence of the Essential notice on the original App.
Five scoped checks passed after the change. They cover the new action, no measurement after
a changed inspection, replay and borrowed authority, pending proposal evidence, and the corrected
check's lost-receipt behavior. Both reviews used the final source and native evidence. No model,
actual composer approval, physical pointer input or corrected-check native desktop session ran.

```powershell
& $appTests -method 'Constellate.App.Tests.LiveWorkflowTests.UnconfirmedRecordedCheckRetainsActualMeasurementWithoutARepostOrAdoptedReceipt'
& $nativeProbe $newOutput $dotnet $relate --require-essential
```

The baseline probe's first launch failed to initialize its dispatcher on the original thread.
Its next launch captured the baseline views, then stalled in the probe's teardown. The exact
owned diagnostic and child were stopped after the capture. The corrected harness drains off the
desktop dispatcher and the candidate exited 0. Original evidence and errors remain in
`.relate/d9-unconfirmed`. Final App module SHA256
`5F810CB2E44EA47741EEEFAB76759902CF8548129D03C25C6E1BA35AA7C41722` matches the
native probe, both keyless console routes and the refreshed 140-event read-only viewer.

| Native candidate state | Render SHA256 |
| --- | --- |
| Essential with unconfirmed check and details action | `A632B75938349B7E5B64B7619C749BB83B952B45040F511A248CB786F6442B14` |
| Inspector after the Essential action | `B772D7553A3C5C12766C1D42E86B4BDCDE759CB299014A1857C5A6098F52E58D` |

### Shared harness filter across the four views

The fixed scope bar shows a single filter after the window observes more than one harness.
The filter starts at All. Choosing a harness narrows session activity and choosing the
same chip again restores All. Once discovered, the controls stay reachable while the
clock moves into earlier history. The Inspector retains the full selected evidence,
including exact human words, and labels evidence outside the active filter. Changing the
scope or switching views preserves the selected target and existing composer permissions.

Workspace narrows the Essential check cards, session actors, files and check trails without
changing the canonical result or checkout identities. Timeline narrows session lanes and
deliveries, including its delivery browser, and keeps the time axis and independently
controlled replaced-delivery filter. Memory keeps all shared rules and scopes recipient
and check associations. Session-attributed recorded turns share the same filter across
Timeline and Memory. Human and unattributed words remain readable. Presence keeps account
controls and emphasizes the chosen harness while narrowing the workspace session counts.

The original two regression cases failed at the missing controls. Four new checks pass
on the integrated source, including keyboard reset after scrubbing, shared words, and an
eligible live draft. The controlled connected test delivered a new observed session after
the filter changed. The exact draft and approval target stayed in place. Seeking history
disabled Send, returning to live restored the same target, and the test observed zero
writes. The focused tests used headless keyboard, actual control events and a read-only
ledger probe.

The paired native Windows comparison used the checked-in authored story with the exporter
and Fixer labelled Claude Code for the diagnostic. At 1100×760 and 96 DPI, the previous App
had no shared scope control. The candidate assigned the chip a native client hit, rendered
both harness scopes, and confirmed the complete route through all four views. Copilot
showed its 23-row check while the Inspector kept the selected 24-row result, the six-link
path and the exact sentence. The native window closed normally. A separate rerun on
unchanged, genuine 140-event j11 history matched all six prior view images byte for byte.
Both keyless console routes on the same App matched the earlier 11-field witnesses.

No model, actual composer approval, paid account read, physical mouse input, mixed live
harness execution or human usability repeat ran. Packet-label overlap at minimum width
and live workflow phase coverage remain open. Private native reports and baseline failures
are retained under `.relate/d9-harness-scope`. The original fixture SHA256 is
`ABD1E15ECA324F3DC92FB5C3149B0294B28B9548C0E15BE3DE952B53239F2220`. The App
SHA256 for the final native and keyless routes is
`356D1709C1CCCD1E4A304450E78E0B3F260C243BE32FEF904F079656B5FC73C5`.

| Windows render | SHA256 |
| --- | --- |
| Baseline Workspace without shared filter | `42043C68E8C9D18F937527EE1D67FC9FBE9DB0CE8D0DA4551A468325437CAA3D` |
| All harnesses in Workspace | `20C5D7B6920DE613A1FAA81657F44894F960E453D61349DE312621938A9923C9` |
| Copilot Workspace with retained Inspector | `734483BD638B7D71A66917876D6B010A21E2F0A051EF9795C033A847A9374823` |
| Copilot Timeline | `899B74D4DDD815D1E3684B5CDBF4CF4459E08F8C7B0A4359EE3D7BE6C15254BE` |
| Copilot Memory | `3003691AFD0ED2DC267F0B36A046139ECFF5879362B879BDCC67DB6877891396` |
| Copilot Presence | `D091A52B344056544E5A540791297FF4DAC41F5E93307828C9EAE784BC208752` |
| Claude Code Connections | `D20A2AF38FE8DC1324BB7CFCBDB3B13EEFFF1BF34FCB415E1B59BD5902CD60E5` |

The App change is integrated as `9754608`. Both independent reviewers accepted its source
and bounded native evidence. The affected eight-class run returned 74 passed and 6 failed.
The separately selected live draft test passed. The exact previous App reproduced all six
broader failures with the same names, exception types and messages. Five worktree tests open
the default Essential view and then expect rendered canvas positions. One older caption
assertion still expects “your sentence”. Both originals stay in the record. The initial run
also exposed a new Inspector-order regression and 14 test setups that pointed private
account scratch into Git. The product restores the result to first position and passes
that assertion. The final run used the standard private test temp and cleared all 14 setup
errors. The application build passed with zero warnings and errors.

```powershell
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 -p:UseArtifactsOutput=true -p:ArtifactsPath=$artifacts
& $appTests -class 'Constellate.App.Tests.HarnessFilterTests'
& $appTests -method 'Constellate.App.Tests.LiveLedgerTests.HarnessFilterLeavesTheLiveDraftAndTargetIntactAcrossARefreshAndHistory'
& $nativeFilterProbe candidate $authoredStory $nativeOutput
$classes = @('HarnessFilterTests', 'RecordedViewsTests', 'UsabilityRoundTwoTests',
    'DetailLevelPresentationTests', 'KeyboardContinuityTests', 'WorktreePresentationTests',
    'PresenceTests', 'MemorySearchTests')
$classArguments = @($classes | ForEach-Object { '-class'; "Constellate.App.Tests.$_" })
& $appTests @classArguments -xml $affectedEvidence
```

### Worktree and provenance test repairs

Test-only commit `4a1829f` addresses the six paired baseline failures. The five worktree
rendering tests now open the visible Recorded Connections control before checking actual
canvas positions and pointer targets. The raw worktree comparison pairs the raw observation
with an unrelated raw settings event at the same fence and time. This keeps the legitimate
source warning and canvas bounds equal. The test confirms that the changed document loaded,
all anchors exist, no bands appear, and the canvas pixels and anchor positions match exactly.
The provenance tests check the exact result caption with and without a verified human
sentence. The literal words and separate import warning assertions are retained.

The original 14-pass, six-failure baseline remains under `.relate/d9-harness-scope`.
Opening the canvas first exposed a comparison between different canvas sizes when the source
warning appeared. A staging attempt then hit validation on a copied revision timestamp. Both
outputs are retained under `.relate/d9-legacy-tests`. After the fixture correction, both
independent reviewers accepted the diff. The Release test build passed with zero warnings and
errors. The final two-class run exited 0 with 20 passed, zero failed and zero skipped. It used
the same production App SHA256 as the prior native and keyless evidence. No native user
session or model ran for these repairs.

```powershell
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 -p:BuildProjectReferences=false -p:UseArtifactsOutput=true -p:ArtifactsPath=$artifacts
& $appTests -class 'Constellate.App.Tests.WorktreePresentationTests' -class 'Constellate.App.Tests.UsabilityRoundTwoTests' -xml $repairedEvidence
```

### Broader Windows App fixture repairs

The whole App run on the staged test assembly exposed additional checks that had assumed
the previous UI setup. Test-only commit `ad51211` verifies the harness area by its scope-bar
column and keeps the caption, fit, input role and allowance assertions. The standalone
imported graph fixture shows Full detail before checking exact predecessor identities.
The imported source-claim and long-role worktree tests open visible Recorded Connections.
The observed-run test compares the dense file and check trails with Less motion selected,
the pointer outside the graph and the canvas bounds equal. Its exact pixel, pointer and
dense fallback checks remain. The 1,024-membership test opens Full detail and checks the
visible producing-session and check links by their actual navigation targets and order.

Both independent reviewers accepted the test changes. The affected Windows run passed
11 chrome, 29 presentation and two controlled imported-workspace tests. Both Relate-backed
fixtures used disposable local workspaces. The build had zero warnings and errors. The
production module hash matches the native and keyless App evidence at `9754608`. No native
user action or model call ran in this test increment. Scoped results and the original whole
App output are retained under `.relate/d9-legacy-tests`.

```powershell
& $appTests -class 'Constellate.App.Tests.WindowChromeTests' -xml $chromeEvidence
& $appTests -class 'Constellate.App.Tests.SessionLabelPresentationTests' -class 'Constellate.App.Tests.ObservedRunPresentationTests' -class 'Constellate.App.Tests.ArtifactCommitProjectionTests' -xml $presentationEvidence
& $appTests -method 'Constellate.App.Tests.SelectedWorkspaceTests.ImportedDagRetainsBothStaleBranchesAndAnActualApprovalOverlay' -method 'Constellate.App.Tests.SelectedWorkspaceTests.HeadlessOnlyImportedCheckpointRendersSourceClaimInsteadOfAssumption' -xml $importedEvidence
```

### Windows full App run and exact-case reruns

The staged whole App command on Windows ran 623 cases in 706.8 seconds and exited 1.
It recorded 611 passed, 12 failed, zero errors, zero skipped, and zero unrun.
The six chrome failures and five presentation failures are recorded above. The remaining
hand-over fixture used the hidden Essential graph after closing the sheet. Commit
`2843a3a` opens the visible Recorded Connections view and verifies that the review and
graph are visible. The exact note, explicit Start, receipt fences, pointer paths and
replay rejection assertions still pass. Both independent reviewers accepted the adjustment.

The five targeted runs total 63 distinct passes. The reconciliation matched each of the
12 original failure names, including theory parameters, to a passing targeted result.
The same production module SHA256 was present in the original and targeted runs. The
verification is recorded across the original full run and targeted reruns. D9 human,
native platform and frozen release acceptance remain open. The Windows build and tests
used the local pinned Relate binary where required and incurred no model cost.

```powershell
& $stagedAppTests -xml $wholeAppEvidence
& $appTests -method 'Constellate.App.Tests.HandoverTests.HeadlessSheetUsesExplicitStartAndHistoryRemainsReadOnlyWithAppliedSequenceFences' -xml $handoverEvidence
```

The original whole-App XML/status, targeted XML, exact App and Relate digests and the
case-name reconciliation are retained under `.relate/d9-legacy-tests`.

### Desktop diagonal resize and focused keyboard input

The current App `9754608` ran in an isolated native Windows replay window with the unchanged
genuine 140-event j11 export. One desktop pointer drag took the top-left corner inward in both
axes. The App's client measurement changed from 1440×900 to exactly 1100×760 DIP while
restored at scale 1, equivalent to 96 DPI. The top-left position moved from (1832, 242) to
(2172, 382) physical pixels and the opposite edges stayed fixed. The desktop capture frames
were 1442×901 and 1102×761, respectively. The passing check was selected before the drag.
The resized window stayed at event 140 with the selected 24-row result and exact human
sentence visible. Desktop rail clicks through Timeline, Memory and Workspace kept that
selection and clock. Both independent reviewers accepted the bounded resize evidence.
The earlier bottom-right attempts remain in the record. This run covers top-left input
at scale 1. The previous mixed-DPI tracking measurements stand on their own.

The separate native keyboard probes used the same App and history at the minimum size.
Tab moved visible focus from the exact-sentence link to the file link. Enter on the focused
sentence link opened the exact recorded words on the same read-only clock fence. The desktop
tool's requested Ctrl+3 arrived at the focused App as Ctrl+V. The keypad probe delivered
NumPad3 with Ctrl and stayed on Workspace. The App
currently binds the number-row keys. The prior routed checks cover that code path. Desktop
number-row shortcuts and the full keyboard usability task remain open.

All three owned windows closed normally and exited 0. The logs report replay, disconnected
state and disabled composition. The App SHA256 is
`356D1709C1CCCD1E4A304450E78E0B3F260C243BE32FEF904F079656B5FC73C5` and the
unaltered j11 SHA256 is
`9B89DE1C518851F90C712F21FC65A89A9C066490CBF5FD4E199F73D712099820`.
The private observers record client geometry and focused key metadata. The desktop captures
show the particular inputs and visible state. No live workspace, model turn, human approval
or human walkthrough ran in these probes.

| Private log under `.relate/d9-diagonal` | SHA256 |
| --- | --- |
| `interactive-1.jsonl` | `86E711CEC9F4B52E8D4B83F3A83948B102A700A75228F30D7384B5090D0998FF` |
| `keys/observed.jsonl` | `55D673658EBBF27D067C73643738E8CE748530B86756C1C838A812185AEA490E` |
| `keys/enum-events.jsonl` | `3E17C56F3C496D2E1A85F3DF1706F4E5390D2B9D77FB6EC9964B6B8B594F4892` |

```powershell
& $resizeProbe $j11Export
$env:CONSTELLATE_UI_DIAGNOSTICS = 'minimum'
& $keyboardProbe $j11Export $keyboardLog
```

## Shared focus and Timeline motion

The user's 2 December direction added a consistent focus treatment and quiet appearance
and departure during time navigation and live updates to the existing R2 work. `21863c2`
matches the reviewed worktree source in App, tests, fixture and demo. Standard controls
use a visible, inset paper-white keyboard outline. Workspace session, rule, file and check
marks share the Night outline treatment for selection and hover. Timeline supports keyboard
focus, Up and Down, and Enter or Space to inspect. Focus moves into sight after a rewind and
hands off to Deliveries at an empty fence. A retained packet without a drawable lane does
not create a dead Tab stop.

Caption placement preserves time and nearby hits. It fits text around measured caption
bounds and reserves fixed help and hit regions. Two exactly coincident controlled packet
marks retained their position and each visible caption inspected its own packet. Caption
omission under tight geometry keeps the mark and delivery inspection route. The existing
nearest-marker selection still applies at the glyph itself.

Timeline observations get a 180 ms opacity transition when deliberately stepping replay
or receiving an on-time live batch. A departing glyph can fade on a stable axis and lane
while its hit target is removed immediately. Scrubbing, scope changes, reconnect catch-up,
late live receipts and **Less motion** cut directly. The live behavior was checked using
controlled feed updates without a fresh harness or model turn.

Both independent reviewers checked the source and findings. The final fixes inset the
adorner, reserve existing hit regions and bring fallback focus into view before activation.
The first focused regression reproduced the original collision as a click that retained
the previous check instead of opening the packet. The final Windows Release App and test
builds reported zero warnings and errors. The affected run reported 44 passed, 0 failed
and 0 skipped across Recorded Views, Detail Level, Observed Run, Harness Filter and
Keyboard Continuity. The native probe produced seven controlled authored and three
genuine j11 frames at 1100×760 and 96 DPI. Both windows closed and both runs exited 0.
The native probe exercised the product window with routed input.

| Evidence in ignored `.relate/d9-timeline-captions` | Result |
| --- | --- |
| `red-2.log` and `affected-delivery.log` | Prior caption selection 0/1 and final focused suite 44/44. |
| `native-controlled-delivery.log` | Coincident packets, native focus, forward and reverse effects, settled state, and Less motion. |
| `native-j11-delivery.log` | Rounded focus on Full detail, checkbox and chart at fence 140 with the passing result selected. |
| `review-viewer-delivery.log` | 140 events, one pending proposal at 95, four sessions, two heads and two checks at 140, disconnected replay with composition disabled. |
| `keyless` | 21 authored and 22 recorded observations. Both corrected commands exit 0 with 24 rows, no missing rows, exact provenance and no UI. The initial authored attempt used unsupported `--fixture` and failed argument parsing before replay. |

App SHA256 `C14024D86D4A5262E722A04DA4A753925C28F29F1EEE66B106E5C518E31A272B`.
Genuine j11 export SHA256 `9B89DE1C518851F90C712F21FC65A89A9C066490CBF5FD4E199F73D712099820`.
The [five-task participant legend](../acceptance/ui-ux-legend.md) launches the verified
viewer copy. Remaining evidence includes the actual human repeat, full D9 scoring, clean
frozen qualification, native macOS and the final recording. This work used zero external
model calls. No full solution or release qualification ran in this comparison.

```powershell
dotnet build src/Constellate.App/Constellate.App.csproj -c Release --no-restore -m:1 -p:BuildProjectReferences=false -p:UseArtifactsOutput=true "-p:ArtifactsPath=$artifacts"
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 -p:BuildProjectReferences=false -p:UseArtifactsOutput=true "-p:ArtifactsPath=$artifacts"
& $appTests -class Constellate.App.Tests.RecordedViewsTests -class Constellate.App.Tests.DetailLevelPresentationTests -class Constellate.App.Tests.ObservedRunPresentationTests -class Constellate.App.Tests.HarnessFilterTests -class Constellate.App.Tests.KeyboardContinuityTests
& $timelineProbe controlled $authoredFixture $controlledOutput
& $timelineProbe j11 $j11Export $j11Output
& $savedHistoryViewer verify $j11Export
dotnet $app --verify-replay --events $authoredFixture --relate-binary $relate --moment Passing --replay-root $authoredRoot
dotnet $app --verify-replay --recording $recordedManifest --relate-binary $relate --moment Passing --replay-root $recordedRoot
```

## Rule approval readback after a lost reply

On 3 December, a controlled composer test committed one ordinary rule approval in local
Relate and dropped the return. The previous App still reported uncertainty after a verified
ledger read contained the exact approval. Its Send control was correctly disabled. A
second experiment let the first read fail and showed the uncertainty persisting after a
later successful read. Both failures were reproduced before the final fix.

`6ef73ff` matches only an applied, observed approval with the same candidate, composer
interaction ID, author, exact text and capture time. An immediate readback clears only
the unchanged sent text through the normal action completion. A later readback confirms
the previous Send in its original live selection and keeps the current draft. The
acknowledgement describes publication as observed. A missing receipt remains unconfirmed.
The comparison produced one capture and one approval per attempt with no retry or model.
Both independent reviews covered the receipt match, authority, delayed result and copy.

The final Release App and test builds reported zero warnings and errors. All 32 cases
in LiveLedgerTests and FileCandidatePresentationTests passed. Both keyless routes ran
the same binary, exited 0 and returned 24 rows with exact provenance. The updated viewer
verified all 140 transferred j11 events as disconnected replay with composition disabled.

The native probe used the product window and a disposable local store. On both sides it
captured the ready composer, the unavailable first read and the verified later read at
1100×760 and 96 DPI. Both windows and Relate processes closed normally. The baseline kept
the stale unconfirmed message after the read. The candidate confirmed the prior Send,
qualified the pending shared-file export and kept the changed draft visible. This probe
used controlled input. The actual human repeat, final ratings and frozen human recording
remain open.

| Evidence in ignored `.relate/d9-approval-ack` | Result |
| --- | --- |
| `red.xml`, `delayed-red.xml`, `reviewed.xml` | Original and intermediate failures, then all 32 affected cases passing. |
| `native-before.log`, `native-after.log` | Three native frames per build, one committed approval and matching capture on each side, with cleanup. |
| `before/verified-ledger-read.png` | `96E05CC446987B47C20C71ADC2FB19E795F79FB491B075712CB6F66A6140FB69` |
| `after/verified-ledger-read.png` | `EB27A078BDA83C079DB684BA67598C47491A275D64123A4EBB1C2ECD9282CE97` |
| `keyless-authored.json`, `keyless-recorded.json`, `viewer-verify.log` | 21 authored events, 22 recorded events and 140 genuine migrated events respectively. |

App SHA256 `5302C9C1BFBD1E2937FC64497E0C9CCCAC31C3B8D0CE7C3E2B07AD5DC3B2A045`.

Independent specification review cites the
[approved observed-run protocol](../contract-decisions-subagents.md) for S05's unreported
phase and outcome boundaries. It also verified the earlier one-child group and member
captures at event 6 and the genuine narrow Memory capture at event 140. Those artifacts
retain their original App hashes. In S06 the read-only evidence covers browsing. The
[December specification decision](2026-12-03-d9-specification-disposition.md#memory-actions-in-s06)
separates working-store retention from session delivery. Retraction remains an
explicit human act with a reason that retains the original record.

```powershell
& $appTests -class Constellate.App.Tests.LiveLedgerTests -class Constellate.App.Tests.FileCandidatePresentationTests -xml $evidence
& $beforeApprovalProbe before $relate $beforeOutput
& $afterApprovalProbe after $relate $afterOutput
& $savedHistoryViewer verify $j11Export
```

### Windows App suite retry

The original staged run used temporary workspaces inside Git. It completed 628 cases,
with 455 passed and all 173 failures reporting `controlled_fixture_private_root_inside_git`.
That result is retained under `.relate/app-rc-20261203`. The corrected run used a
dedicated directory under the Windows temporary root and separate staged binaries.
It exited 0 with 630 passed, zero failed, zero errors, zero skipped and zero unrun in
768.241 seconds. The App, test assembly, test launcher and Relate digests matched
before and after. The corrected output is under `.relate/app-rc-20261203-retry`.

The complete run pins App SHA256
`4285D0388B5DC5FA0952D2B8EA1F3C42A3EB93693B7863280EAED8521D515950` and
`result.xml` SHA256
`E9DD4EDD14A447BBEA6EBE65DABA938BF50126DB46EFECA11EB02B7F704C2D62`.
The final `6ef73ff` difference is the acknowledgement wording and distinguishing the
previous Send in delayed status. The earlier and final patches under
`.relate/d9-approval-ack` establish that comparison. The 32 focused tests and paired
native proof used the final binary. This supplies App-component evidence alongside
the pending clean replay-kit qualification and platform gates.

The separate desktop replay used the final App at the genuine j11 fence 140. The requested
Ctrl+3 again arrived as Ctrl+V. The on-screen keyboard did not produce a usable target.
The product therefore received no number-row verification from this attempt.
The read-only window retained the passing selection and exited 0. The private
`.relate/d9-approval-ack/keyboard/desktop.jsonl` has SHA256
`5218944A10B688816EB1E9B5310750E17DEF218727038134AA5E3F02D7F41ACC`.

```powershell
& $stagedAppTests -xml $appSuiteEvidence
```

## Settled Full detail contrast

On 3 December the three retained j11 Windows captures at 1100×760 and sequence 140
were re-read with `python .relate/d9-contrast-20261203/Measure-FullDetail.py`.
The script matched each PNG hash to `native-j11-verified.log`. The retained
App was the reviewed focus and motion build. The only App source file changed
between `21863c2` and `6ef73ff` was `LiveLedgerSession.cs`. The focus palette,
styles and Timeline renderer are identical across those source revisions.

Across the **Full detail** toggle, **Only replaced deliveries** checkbox and
focused Timeline rule, a straight edge of each outline contains two solid
pixels of `#f0efec` between `#0f1626` pixels. The ratio is 15.70:1 at all three
sampled edges. All six sampled text roles use declared foregrounds and solid
background colors from those rendered surfaces. The ratios compare the
declared colors without using anti-aliased glyph edge pixels.

| Sample | Ratio |
|---|---:|
| Timeline axis labels and a muted packet caption on the ground | 6.33:1 |
| Timeline row count and rule key labels on the ground | 10.08:1 |
| Selected **Full detail** label on paper | 15.70:1 |
| Unselected **Essential** label and selected-result Inspector copy on the raised surface | 13.05:1 |
| Read-only composer status on the panel | 5.88:1 |
| Timeline clock stroke and a failed check's red outline against the ground | 4.59:1 and 4.79:1 |

These sampled pairs exceed the 4.5:1 reference for normal text and 3:1
for essential non-text cues. See [W3C text contrast](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html)
and [W3C non-text contrast](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html).
The first measurement stopped at a point on the Essential button border.
The corrected run used an interior point and exited 0. Independent
correctness and specification reviews reproduced the ratios and hash checks.
The final private proof is `.relate/d9-contrast-20261203/run3.json`.

This checks the sampled, settled, disconnected Full-detail Timeline and
Inspector. Fonts at other scales, other views and controls, motion in
progress, native number-row shortcuts, complete keyboard navigation and the
human D9 walkthrough and rating retain their own evidence requirements.
The existing images and App were unchanged. No model ran.
