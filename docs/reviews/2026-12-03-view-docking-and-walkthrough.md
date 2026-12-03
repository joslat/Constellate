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
Latest native docking, full App and platform acceptance have their own
scope. The preceding full 659-case and packaged 41-case results retain
their original source bindings.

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
has controlled motion evidence. Its native user interaction, frozen live
workflow and full platform verification remain open.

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
