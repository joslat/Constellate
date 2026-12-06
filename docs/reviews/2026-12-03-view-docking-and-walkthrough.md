# View docking and Windows walkthrough

3 December 2026. The user observed that the shared fade did not give
views the requested upward settling motion. The new test reproduced
the missing movement on the preceding App. The opening Workspace
view's vertical offset was zero.

The shared frame transition now combines opacity with six logical
pixels of vertical travel. It keeps the documented 120 ms ease-out
with no bounce. At entry the view rises into place. A departing
view fades down and loses keyboard and pointer interaction immediately.
The existing layout reservation, focus repair and motion boundaries
remain in use. Less motion settles both properties. The scope covers
registered main views, Inspector, hand-over, pending input and the
passing-result action. Controls rebuilt within a visible surface keep
their direct updates.

The independent reviews checked focus, layout, rapid re-entry,
specification scope and reduced motion. The duration finding kept the
documented 120 ms. The
targeted regression exercises opening, switching, the departing
translation target, rapid switching and Less motion. The first
intermediate test used the wrong Memory control name and remains in
the private logs with the original missing-motion failure.

## Windows verification

Source `012c28d` built in Release with zero warnings and errors. The
Windows App runner executed SurfaceMotion, Replay, RecordedViews,
KeyboardContinuity, Presence and Handover. **82 passed**, with zero
failures, skips, errors or unexecuted cases. The command and receipt use
this isolated build:

```powershell
$build = '.relate/d9-docking-20261203/build'
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --artifacts-path $build -m:1 -nr:false -p:UseSharedCompilation=false
& "$build/bin/Constellate.App.Tests/release/Constellate.App.Tests.exe" -class Constellate.App.Tests.SurfaceMotionTests -class Constellate.App.Tests.ReplayTests -class Constellate.App.Tests.RecordedViewsTests -class Constellate.App.Tests.KeyboardContinuityTests -class Constellate.App.Tests.PresenceTests -class Constellate.App.Tests.HandoverTests -xml .relate/d9-docking-20261203/final-affected.xml
```

The affected run used the pinned Windows Relate binary. Its result SHA-256
is `F67EDB346044EBCCC4A196BCC35A2828DF7A1A76BF0EA04078D7FA3EBE0EA7A8`.
The tested App DLL SHA-256 is
`DFFC6B3EC3A244EF3FC37EFEE3821EE88245768CF1291363C931709155164398`.
The preceding full 659-case and packaged 41-case results retain their
original source bindings. The native docking checks below cover the
isolated Windows layouts.

### Guided setup and direct proof

The first run of `demo/replay.ps1 -Recording ... -Verify -Moment Passing`
failed before replay with `CS2012` while writing the Contracts DLL in
the shared checkout outputs. The lock owner was unconfirmed. The
walkthrough now directs the build and run to a new private artifact
directory. Its clean App build passed with zero warnings and errors.
The documented console command replayed 22 events and stopped its owned
Relate process. Cloning the closed store and querying the snapshot
read-only returned one row. It reported 23 before, 24 after, the Fixer,
the Control, and the exact recorded approval words. The snapshot hash
held across the query. The live flags also passed two headless setup
runs with the staged Claude Code 2.1.334 and preserved the same workspace
identity. Neither startup made a model call.

That separate App build has SHA-256
`520C41D0C420C056467ECEC71D302686A52E4658C98709B41E7EF67A01220DD8`.
The proof row's SHA-256 is
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The full result is in `.relate/d9-docking-20261203/walkthrough-proof-receipt.json`.
The check did not open a native foreground window or run the paid workflow.

### Relocated Windows kit and saved history

Clean `c5f97da` produced 669 payload files on native Windows x64.
Its App source and tests match `012c28d`. The kit manifest SHA-256 is
`A9427E851AB6D955FAC18C0C4CE0D9318850CDB800D0F5B6D8EA5E676B2A091C`.
The packaged App DLL SHA-256 is
`C6D6FE85D18DB08D80AAC9C543E4A0C40C2DA6A7DA1657F4EB69C45E962F8B60`.
The test kit records `ReleaseReady=false`.

From a relocated copy, both keyless replays passed with 21 authored and
22 recorded events. All 23 notice checks passed. The packaged App opened
and reopened an owned workspace in console verification, with identical
workspace identity and zero Claude starts or role results. Direct
read-only query of the retained recorded snapshot matched its prior
one-row result and left the snapshot unchanged.

After copying the exact published product assemblies and native
dependencies into a separate runner, all **29** Motion, RecordedViews
and KeyboardContinuity cases passed. Their names match the corresponding
cases in the 82-case source run. All 118 input hashes held. The packaged
result SHA-256 is
`99116DF9EE464AEFEF78A3E468DD3C8132A3DC6ED77B26322165BDE854534F84`.

The copied saved-history viewer keeps the reviewed executable and runtime
and carries the exact kit product modules. Console verification read the
original 140-event j11 export, including the pending proposal at event 95,
and confirmed that replay is disconnected and composer authority is
absent. The original export SHA-256 remains
`9B89DE1C518851F90C712F21FC65A89A9C066490CBF5FD4E199F73D712099820`.
Use the [uncoached participant launcher](../acceptance/ui-ux-legend.md)
for that recording, or the [packaged public replay](../walkthrough.html#local-kit)
to explore the UI.

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -OutputDirectory .relate/d9-docking-20261203/kit
pwsh -NoProfile -File .relate/d9-docking-20261203/Verify-InteractiveStartupKit.ps1
pwsh -NoProfile -File .relate/d9-docking-20261203/Prepare-SavedHistoryViewer.ps1
pwsh -NoProfile -File .relate/d9-docking-20261203/Verify-PackagedMotion.ps1
```

Receipts remain in `.relate/d9-docking-20261203`. The latest package
has controlled motion evidence. Its human walkthrough, frozen live
workflow and full platform verification remain open.

### Native motion on isolated Windows desktops

The exact `c5f97da` App opened the genuine j11 export in two inactive
Win32 windows. Both probes launched on newly created desktops whose
names were checked against the native window threads. Navigation used
the App controller. The launcher never switched desktops or sent desktop
input. Read-only replay and disabled composer authority held throughout.
[Windows desktop launch documentation](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/ns-processthreadsapi-startupinfow)

Both runs passed ten observations at scale 1, one at 1440×900 and one at
1100×760. Opening and switching into Timeline started at opacity 0 with
a downward offset of 6 logical pixels. The probes sampled native
intermediate opacity and offsets for entry and exit. Departing controls
were disabled and ignored pointer input during the fade. Timeline
settled at opacity 1 and offset 0 while retaining the passing selection
and sequence 140. Stepping 94 → 95 brought the pending banner in.
Rewinding disabled it during departure. Less motion settled the banner
and switched immediately to Memory. At sequence 140 the probe waited
for the Memory list to lay out before capturing the window. Both
captures show the two rules and selected passing result. At 1100×760
the revision cards are below the fold.

The 120 ms duration is configured in the App. The native probes checked
endpoints and sampled motion between them. Physical keyboard navigation,
live feed motion, other scales and the five-task human review retain
their own evidence requirements.

Both probes closed with outer exit 0 and empty stderr. All 121 viewer
runtime files matched the verified copy. The original j11 hash and
exact App pin held, and both test processes exited.
Both independent reviewers accepted the native evidence within this scope.
The final native probe DLL SHA-256 is
`3C123D78A338DD798ACF66F73B6D6C9D5911E29C031E24ABEFA29BDF0F5ACDE2`.

| Client | Trace SHA-256 | Private settled Memory capture SHA-256 |
|---|---|---|
| 1440×900 | `8DA55D41AADAEBDDA233B640C24B2AB7D9C1FAE8DA2280A18AD022080CF547AE` | `FA8B9A6D7AC65DC5814FE91CA34E2685C1B35CA672FAD1F87A436B2B2F0A369E` |
| 1100×760 | `6A8FA7F029336DDBBA8D81408A9036AC993B1C4757CFFC80126912042E132DD8` | `B1300F2325931A164FAAFDEC391963C87DFA17B3B2799252458ACBDEE26D9BE9` |

```powershell
$proof = '.relate/d9-docking-20261203/native-offscreen'
dotnet build "$proof/probe/Constellate.NativeDockingReview.csproj" -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
python "$proof/run_private_desktop.py"
```

The retained evidence includes the placement probe that closed before
sampling, the desktop attachment failure with Windows error 170, and
the endpoint-only render before Memory finished layout. The final runs
started each process on its own desktop and retain their raw traces
and captures under `.relate/d9-docking-20261203/native-offscreen`.

### Pending banner on a connected Relate feed

The exact `c5f97da` App passed eight native observations at 1440×900 and
eight at 1100×760. The probe imported the unchanged recorded observations
into a presentation-only scratch Relate store in four batches. It explicitly
refreshed the App through its normal connected read path. Each imported row
retained its recorded event, receipt, projection disposition and late flag.
The original workspace and export were untouched.

At sequence 94 the banner was hidden. The proposal’s recorded request for
input at 95 brought it in from 6 logical pixels below with intermediate
opacity and position. The batch containing the late event at 105 left the
visible banner settled at 106. The already-recorded answer at 107 made the
banner fade down, with pointer and
keyboard input disabled from the first frame, before it disappeared. Both
runs exited 0, both Relate children exited, all 614 packaged files matched,
and composer availability remained false throughout. This was a controlled
feed using recorded events. A fresh pending-input and approval sequence with
an actual harness and human remains a separate verification.

```powershell
$proof = '.relate/d9-docking-20261203/native-ledger-motion'
dotnet build "$proof/probe/Probe.csproj" -c Release --nologo
python "$proof/run_ledger_motion.py"
```

The passing traces are under `run-yosb9pt6`. The first attempt,
`run-xq_zzq53`, stopped before UI creation because the isolated replay
store lacked the workspace bootstrap. The repeat supplied the original
fixture’s workspace, task and harness declarations. Both independent
reviews accepted the bounded connected-feed evidence.

## Visual docs and capture scope

The [visual status](../visual-status.html) reports controls, views,
VS Code AHP, memory and the current Overseer recommendation policy.
The [Windows walkthrough](../walkthrough.html) starts with the
tracked keyless replay, then describes the separately authorized live
Claude route, a human rule approval and direct Relate inspection. It is
separate from the [uncoached D9 checklist](../acceptance/ui-ux-legend.md).
The guided walkthrough reveals the story outcomes.

One native Workspace image comes from the reviewed public recorded
replay, at 2 seconds in the local 32-second rehearsal on `56e50d2`.
The Timeline and Memory images are actual App renders using the
authored fixture under `cb9845c`. Presence and hand-over come from the
controlled headless tests for this increment. The images use the
tracked demo recording or controlled fixtures. The private migrated
history and original native live capture stay outside these pages.

| Image | SHA-256 |
|---|---|
| `workspace-recorded.png` | `C6642AF691BE975BE174990DEB993805802F5565BC3477EFEFCA89DAAD9F09F7` |
| `timeline-authored.png` | `A6155473FCC4ACC68E0254C5D12E37E83579B763266E079F3ABB4218D78275B9` |
| `memory-authored.png` | `FA7534E7511FE595646CB265F87B098E34567D1A04F8642A37A36247FD99D15D` |
| `presence-controlled.png` | `1E4A8F0F1DF16580EEFA5BE80FC9CF419E56B5B97E6266A6139A4B5C12646190` |
| `handover-controlled.png` | `8088C0749B4238CF575D90CFFAC69D466E95802573F92C630FCD0078F6C1B7CD` |

Headless Chrome loaded both pages at 1440×900 and 390×844, including all
images and local links. Both viewports had no horizontal page overflow.
The status page's example docked in, returned to hidden on exit, kept
button focus and respected the browser's reduced-motion preference.
The acceptance case page displayed its template scope and the current
review link. The case and empty trace files retain their exact bytes.
All six existing acceptance renderer checks passed.

Current native human D9, the fresh frozen live run, complete VS Code
attachment and cross-workspace personal memory remain open.

## 4 December replay transport and live launch shortcut

The read-only Workspace and Timeline share a compact set of controls
below the slider. Play advances recorded events on a four-second clock
with the existing Timeline and pending-state motion. Playback can
coalesce observations in longer histories. Pause preserves the selected
clock, direct navigation stops playback, and the first and last controls
seek to the ends. A new play at the final event starts at the beginning.

The initial layout added height to the time strip and clipped markers in
two existing cases. The revised layout keeps the 64-DIP strip and leaves
focus on the selected view when the transport hides. The final test run
passed 52 cases, including the original marker clicks, pause and resume,
read-only behavior, and 1100 × 760 Full detail with a widened Inspector.
The [headless capture](../images/walkthrough/replay-transport.png) shows
the revised strip with the authored layout fixture.

```powershell
$env:CONSTELLATE_RELATE_BINARY = 'C:/git/Constellate/.relate/full-published-kit-20261204/Windows full kit/relate/relate-windows-amd64.exe'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore `
  --artifacts-path D:/Constellate/runs/Constellate-Opening-Failure-20261204/final-artifacts `
  -m:1 -nr:false -p:UseSharedCompilation=false -p:CopilotSkipCliDownload=true -p:CopilotCliBinaryPath= `
  --filter 'FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~SurfaceMotionTests|FullyQualifiedName~KeyboardContinuityTests|FullyQualifiedName~UsabilityRoundTwoTests|FullyQualifiedName~SidebarLayoutTests'
& 'D:/Constellate/runs/Constellate-Replay-Transport-20261204/Open-Constellate-Replay.cmd' -VerifyOnly
.\Start-Constellate-Live.cmd -VerifyOnly
```

The prepared public replay applied 22 events and passed at 24 rows.
The live shortcut verified the 689-file `cf194d7` kit. A headless copy
of its launcher created and reopened the same workspace with real
Relate, retaining the exact identity with zero model starts. The live
shortcut leaves the model start and any composer approval to the user.
The receipts are under `D:/Constellate/runs/Constellate-Replay-Transport-20261204`.
Native playback timing and the D9 participant walkthrough still need
their corresponding observations.

### Compact replay controls and motion

The native 1100 × 760 public replay exposed a clipped thumb above the
transport. The time strip keeps its 64-DIP height. The compact row uses
28-, 34- and 28-DIP-wide buttons, all 24 DIP high. The replay slider uses
compact Fluent track margins to give the full thumb its own row. The gap
above the buttons stays clear when the Inspector widens.

On `c6e32db` the buttons fade in over 120 ms with a brief neutral glow that settles
over 300 ms. They fade out in place and release keyboard and pointer input
as soon as they leave. The cue runs when the controls become available.
Less motion makes the change immediate. The controls use the shared
button focus style.

Windows headless verification passed all 53 affected App cases. The
minimum-size case proves the full thumb fits and mouse movement advances
the replay clock after pressing the thumb. The motion case covers entry,
exit, immediate focus transfer, rapid reentry and Less motion. Both
reviews checked focus and the shared Night styling. The final revision
uses a neutral halo and applies compact spacing only to the recorded
replay strip.

```powershell
$env:CONSTELLATE_RELATE_BINARY = 'C:/git/Constellate/.relate/full-published-kit-20261204/Windows full kit/relate/relate-windows-amd64.exe'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore `
  --artifacts-path D:/Constellate/runs/Constellate-Replay-Transport-20261204/compact-build `
  -m:1 -nr:false -p:UseSharedCompilation=false -p:CopilotSkipCliDownload=true -p:CopilotCliBinaryPath= `
  --filter 'FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~SurfaceMotionTests|FullyQualifiedName~KeyboardContinuityTests|FullyQualifiedName~UsabilityRoundTwoTests|FullyQualifiedName~SidebarLayoutTests'
& 'D:/Constellate/runs/Constellate-Replay-Transport-20261204/Open-Constellate-Replay.cmd' -VerifyOnly
```

The updated shortcut verified 22 recorded events and the passing 24-row
result through Relate with zero model calls. The test TRX is under
`D:/Constellate/runs/Constellate-Replay-Transport-20261204/scrubber-motion-tests`. The
shortcut's receipt is `01-compact-summary.json` in its own directory.
The walkthrough shows the updated headless capture. Native timing of
the revised controls and D9 participant acceptance remain open.

### Proportional Workspace and connected history playback

Workspace fits the graph into the pane using one scale, keeping shapes
and text proportional when the window or sidebar changes size. Pointer
selection uses the inverse of that same transform. Worktree bands still
scroll to the lower runs, with the scroll extent scaled to the pane.

The walkthrough now puts the current replay shortcut before the separate
five-task participant viewer. In a connected workspace, moving the clock
into History exposes the playback buttons. Reaching the final recorded
event keeps the composer read-only. A changed ledger snapshot pauses
playback at the current position, and the Live button resumes following.

Windows passed all 116 affected App cases. The resize case changes the
window aspect ratio and clicks the passing result at its rendered
position. Existing tests still select files, check marks and lower
worktree rows after layout changes. The connected case drives playback,
injects a new controlled snapshot and clicks Live. The first run exposed
one test's old stretch-based pointer coordinates. The shared-transform
update repaired the assertion and preserved its original pixel check.
The TRX and original failure are under `D:/Constellate/runs/Constellate-Replay-Transport-20261204`
in `uniform-final-tests` and `uniform-tests` respectively. Two independent
reviews verified the layout and the read-only transition.

### Timeline arrivals and contextual tabs

Replay and verified live arrivals give each newly observed Timeline mark
its own fade, with a short neutral glow on point marks. A subsequent clock
step keeps earlier in-flight fades. Rules, lanes and observed group rows
also fade when first drawn. Departing marks fade in their last positions
while the layout still matches, and their former hit targets are removed
immediately. Less motion makes the clock update immediate.

The replay buttons now sit eight logical pixels above the time strip's
bottom, near the lower edge of the History buttons. The thumb has a
separate row. The window-opening entrance waits 100 ms and runs again
when the user opens Timeline from Workspace.

In all four views, Inspector shows evidence and provenance, Conversation
shows the recorded words for the selection or harness, and Memory shows
linked rules and a route to the navigator. Presence keeps its harness
heading and account controls. The selected item, clock and live-only
conditions for composer approval persist across the tabs.

All 94 affected Windows App tests passed on `078f0ce`. They sampled the
entrance opacity, checked that a mark retains its fade across consecutive
clock steps, measured both scrubber clearance and bottom spacing, and
exercised the tabs across all four views. The source review checked the
same-clock rule and conversation scope. The earlier failing runs are
retained beside `context-motion-reviewed/context-motion.trx` under
`D:/Constellate/runs/Constellate-Replay-Transport-20261204`.

```powershell
& 'D:/Constellate/runs/Constellate-Replay-Transport-20261204/Open-Constellate-Replay.cmd' -VerifyOnly
.\Start-Constellate-Live.cmd -VerifyOnly
```

The first shortcut replayed 22 observations through Relate with a
passing 24-row result. The updated native window exposed the slider and
all three buttons to accessibility tools. The second shortcut verified
all 689 files of the `078f0ce` Windows engineering kit. That kit passed
published-package checks, both keyless replays, the unchanged Relate
proof, and model-free startup and reopen. The separate participant and
frozen-live acceptance gates remain open.

### Reuse the Windows Bitdeer environment variable

The 02 launcher uses `BITDEER_API_KEY` from its process first, then reads
the current user's saved Windows value. If both are blank it prompts
with masked input. The launcher clears the key for its direct Git
initialization, supplies it to the app process and restores its starting
environment. The optional source walkthrough uses the same order.

```powershell
.\Start-Constellate-Live.cmd -VerifyOnly
pwsh -NoProfile -File 'D:/Constellate/runs/Constellate-Bitdeer-Env-73969448f8294a839cb5d72e53c74fff/Verify-Live-KeyScopes.ps1'
```

The shortcut verified 689 files. The probe used the launcher's credential
selection and the packaged app's headless startup mode in disposable
workspaces. The saved-user and inherited-process cases both opened
without prompting, and saved-user reopen passed. The output contained
no key, the parent environment returned to its starting state, and
the app reported zero model starts and confirmed cleanup in all three
cases. The empty-both masked prompt was reviewed in code. The native
window and provider authentication were outside this check.

The launcher now names the credential source during startup and in the
`CredentialSource` field from `Start-Constellate-Live.cmd -VerifyOnly`.
The exact shortcut reported the inherited source in one run and the
Windows user source in a second run with a blank process variable.
Neither preflight included the key or started the app. The same headless
probe command above passed both startup routes and saved-key reopen on
the updated launcher, with zero model starts. Provider authentication
was outside this check.

### Open Part 01 from the repository

`Open-Constellate-Replay.cmd` opens the public recording. It verifies all
files of the prepared `31bbd1e` kit before using its bundled App, recording
and Relate. With no prepared kit it uses the existing source replay. An
existing kit with a changed manifest fails before launch. The new shortcut
and the live shortcut share the same manifest and inventory verification.

```powershell
.\Open-Constellate-Replay.cmd -VerifyOnly
.\Start-Constellate-Live.cmd -VerifyOnly
.\Start-Constellate-Live.cmd -FrozenSource 092a431 -VerifyOnly
```

The first command passed from the prepared Windows kit and from an isolated
source export in a path with spaces, with its checksum-pinned Relate binary
already available. Both runs were invoked from outside the checkout. Each
replayed 22 observations, returned the passing 24-row result and closed
its Relate child. The changed-manifest copy exited 1 without replay. The
two live preflights each checked 689 files and exited 0. Receipts are under
`D:/Constellate/runs/Constellate-Replay-Shortcut-20261204`. None of the checks opened a
desktop window or used a model.

### Native playback and transport motion on the participant viewer

Two native Windows windows loaded the genuine 140-event j11 export with
the `31bbd1e` participant viewer. An in-process test changed views,
raised the Avalonia button events and sampled the timer and control
properties. Each window ran inactive on its own desktop. The test left
the active desktop alone, used no keyboard or pointer input, and kept
the replay disconnected and the composer unavailable.

The current transport configures a 200 ms opacity transition and a
500 ms neutral entrance glow. Its opening cue waits 100 ms after window
open. Both native runs sampled an intermediate entrance with visible glow,
then a settled transport. Start went to event 0, Pause held event 2, and
End went to event 140. Playing from the end restarted and reached event
140 in about four seconds. On departure the controls lost hit testing
and were disabled immediately, then faded in place. Less motion showed
the controls immediately with the glow off.

| Client at scale 1 | Full playback | Trace SHA-256 |
| --- | ---: | --- |
| 1440×900 | 4.02 s | `9B8F379AF23DCBB71E7485A37CB0EEF534DE20C74C74060D95EABBBA22590DA6` |
| 1100×760 | 4.03 s | `A037022B2CC7A66628BD500215AE572F9EE5D55DAD1058BCE696FDB752A748C7` |

The first probe expected the opening glow to have ended after 550 ms
and stopped before observing playback. The repeat waited for the actual
settled condition. It built with zero warnings and errors. Both native
processes passed eight observations, closed normally, and left all 121
viewer files and both copies of j11 unchanged. Both independent reviewers
accepted the measured playback and sampled native control states.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Native-Replay-Motion-20261204'
dotnet build "$trial/probe/Constellate.NativeDockingReview.csproj" -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
python "$trial/run_motion_repeat.py"
```

The test DLL SHA-256 was
`09372504E6EED57B7929E28723E11953405AEA1D3F37598761B54AC3293C69BD`.
Both attempts are retained in that receipt directory. The five-task
participant review and physical shortcut check remain open.

### File mark motion during adjacent replay steps

The same packaged `31bbd1e` viewer loaded its copy of the genuine j11
history in two inactive native Windows windows. The test opened Timeline
at event 35. Stepping to 36 added the first file mark without changing
the timeline layout. Its arrival opacity was between 0.25 and 1 and
continued increasing across event 37. It reached 1 after settling.

After stepping back to 36 and observing the file mark painted, the test
rewound to 35. The canvas kept one departing glyph and removed its hit
target immediately. The target stayed absent at the later sample while
the glyph remained available for the fade. Less motion cleared the
departure, and the next forward step showed the mark at full opacity.
The test sampled arrival opacity and departure state. Departure alpha
and physical pointer input remain outside this observation.

| Native client at scale 1 | Arrival opacity at 36 → 37 | Trace SHA-256 |
| --- | --- | --- |
| 1440×900 | 0.255 → 0.279 | `275BDD3E8BF72B154AAE535F938226415D96A2A4B8B4DFF3E2C3BDD6D20F8727` |
| 1100×760 | 0.253 → 0.273 | `F3C6C7BEC46422FBA8DE57E88C925DAEA9BAEC03B6094D3D9AF5ED3F5EE4EEDE` |

```powershell
$trial = 'D:/Constellate/runs/Constellate-Native-Replay-Motion-20261204/timeline-mark-observations'
dotnet build "$trial/probe/Constellate.NativeDockingReview.csproj" -c Release -m:1 -nr:false -p:UseSharedCompilation=false
python "$trial/run_native_marks.py"
```

The probe built with zero warnings and errors. Both windows passed six
observations, stayed read-only and returned exit 0. The active desktop
was untouched, all 121 runtime files and both history copies matched
their pins, and no model call ran. Both independent reviewers accepted
the native observations within this scope. The test DLL SHA-256 is
`565187E509EAFCD62AD416B8B35392668C21305F04D6B260EE2B2F6A2EC903CC`.
