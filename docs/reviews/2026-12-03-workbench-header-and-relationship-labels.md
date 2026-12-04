# Shared memory header and relationship labels

3 December 2026 · [Main window design](../main-window-design.html) · [Interactive Memory Navigator](../memory-navigator.html) · [Native Windows capture](../images/walkthrough/memory-labeled-relationships-recorded.png)

### Same-source Windows workbench rehearsal

The exact packaged `1b7c4e7` App replayed the public Relate recording on
two isolated native Windows desktops. Each run passed eight observations
at 1440×900 or 1100×760, and directly observed the moving header accent
stop on Less motion. The Memory graph retained 22 nodes and 33 directed
relationships, graph selection and details. Both processes exited 0 and
both original Relate children exited. The pinned product assemblies and
recording stayed unchanged. The default-size graph capture matched the
[tracked native image](../images/walkthrough/memory-header-and-selected-relationship.png)
byte for byte. The native receipt SHA-256 is
`A35815F25CC54DAD16BC50D1A589518A625F6652A14D450C129739691BC7329E`.
[Relocated Windows kit](../tracks/H-release-candidate.md#3-december-same-source-windows-rehearsal)

### Converging header and selected relationship labels

The native title bar now draws three harness paths converging on the Constellate
mind host, then pointing to the Relate mark and **Shared memory**. The route fits
within the 40-DIP title bar. After the 120 ms entrance, a dot crosses the final
arrow once in 550 ms and fades. Less motion stops the accent immediately and
leaves the diagram visible. The browser design uses the same timing and respects
the system's reduced-motion preference.

Centered arrow labels use the current zoom, arrow length, viewport and nearby
marks to choose a readable size. Selection gets first placement and a blue
outline. The native canvas also reserves the visible detail card's footprint.
When a label cannot fit, the arrow, relationship list and exact type in the
details still provide access to the relationship.

The latest development App passed eight native observations at each of 1440×900
and 1100×760 on the public Relate replay. Both windows also observed the moving
accent and its immediate disappearance on Less motion. Both Relate processes
exited. The native App SHA-256 was
`FF7E16B4D21408088AAA9C2E1C33A6009340ABA4E4CA488CE5AE4D19DEDEBFC7`.
The [new screenshot](../images/walkthrough/memory-header-and-selected-relationship.png)
shows the selected **received** relationship and its detail card. Its SHA-256 is
`6CED81825AFA40D37F9287BFE9FFD5FA883E3DD153211B94C547F9393C24BC58`.
Chrome passed the four-width header check, the one-shot accent and the
interactive graph checks on the 22-node, 33-relationship snapshot. Both code
reviews found no product blocker. The correctness reviewer requested a direct
occlusion regression, which now covers and uncovers a known midpoint label in
addition to exercising the real detail card. Larger graphs and non-Windows
native rendering were outside this check. No model ran.

The final affected Windows App test run passed **92 of 92**, with zero skips
and failures. The TRX SHA-256 is
`71DE9D410F8D41CA1328149AA104D72031E9A0CF20342B420317A12A9322C1BC`.
The unfiltered attempt on the preceding draft was stopped after two fixture
assumptions surfaced. The final regression samples opening movement without
assuming the first layout completes before the delay, and measures the real
card over a known caption. The latest complete App-package result remains
the 672-case `48220c1` run below.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -p:CopilotSkipCliDownload=true -m:1 --filter 'FullyQualifiedName~MemoryGraphTests|FullyQualifiedName~SidebarLayoutTests|FullyQualifiedName~SurfaceMotionTests|FullyQualifiedName~WindowChromeTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~WorkspaceStoryTests|FullyQualifiedName~KeyboardContinuityTests|FullyQualifiedName~ObservedRunPresentationTests|FullyQualifiedName~SessionLabelPresentationTests|FullyQualifiedName~WorktreePresentationTests' --logger 'trx;LogFileName=polish-final.trx' --results-directory .relate/header-navigator-polish-20261203
```

The native render and browser probes used the scratch recordings and scripts in
`.relate/workbench-header-20261203/native-1_bnuwow` and
`.relate/memory-graph-20261203/check_header_polish.py`. The first native
attempt stopped before opening a window because the older scratch base lacked
Avalonia. The successful repeat used the retained `48220c1` dependencies and
the development App assembly pinned above.

### Original header and midpoint implementation

The header shows coding harnesses connecting through the Constellate mind host
to shared memory in Relate. The browser diagram sits above the workbench. In
the Windows App the route fits inside the existing 40-DIP title bar. Its single
docking entrance follows Less motion. The unchanged Relate product mark is
stored once in the App assets and identifies the shared memory store in both
headers.

The Navigator labels arrow midpoints using readable names such as **works on**
and **received**. The font follows zoom and the available arrow length. Nearby
labels yield to selected relationships and to unobstructed node marks. Clicking
a painted label inspects that relationship. The inspector and relationship list
show the exact ledger type. At dense fit scales, use Zoom in or Graph to make
more labels readable. Both legends fit in Mixed at the minimum Windows size.

The chevrons still ease the rail widths. When a view automatically calls for
the Inspector, it reserves the final width before the canvas draws. Its contents
dock and fade in. This keeps the canvas hit targets steady while the newly
visible Inspector loads.

Both isolated native Windows runs passed eight assertions each at 1440×900
and 1100×760 on App SHA-256
`19AB182641C7C306DD2EBE5E3F93D87E8483F4020E8EA991533289CEF83F1688`.
They verified the header bounds, rail toggles, scoped replay navigation and the
public recording's 22 nodes and 33 relationships. Both Relate children exited.
The [native capture](../images/walkthrough/memory-labeled-relationships-recorded.png)
has SHA-256 `6248EFCE681493B24A9ADE32AEC63E92619EFA6716E9FE5F723EF308523102D2`.

Headless Chrome checked header order, the Relate asset, no horizontal overflow,
and rail drag restoration at 1440, 1100, 390 and 320 CSS pixels. Instrumented
canvas checks verified label midpoints, zoom-dependent fonts, no label overlap,
and that clicks on painted label bounds selected the right recorded link.
Graph, List, Mixed, the existing scope and harness filters, pointer and keyboard
routes, and reduced motion also passed. The independent reviewers checked the
layout, evidence boundaries and interaction. No model ran.

### Windows App checks

All **91 focused cases** passed with zero failures or skips on the App used for
the native captures. The cases include exact node and relationship selection,
clicking labels, both legend headings at 1100×760, title layout, rail motion,
Timeline and Workspace input, and canvas stability for worktrees and child runs.
The result SHA-256 is
`5A1EC0A9F27BE6BE1B0BDF05DC4CDF04F67D335EE8E09B1727A8AF897DBAD5F6`.
The initial 46-DIP extra header row constrained Timeline selections at small
sizes. Keeping the diagram in the existing title bar restored those checks.
The preceding unfiltered kit run revealed two canvas anchor failures and one
missed child pointer target. All three original tests passed with immediate
viewport reservation on automatic Inspector reveal.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -p:CopilotSkipCliDownload=true -m:1 --filter 'FullyQualifiedName~MemoryGraphTests|FullyQualifiedName~SidebarLayoutTests|FullyQualifiedName~SurfaceMotionTests|FullyQualifiedName~WindowChromeTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~WorkspaceStoryTests|FullyQualifiedName~KeyboardContinuityTests|FullyQualifiedName~ObservedRunPresentationTests|FullyQualifiedName~SessionLabelPresentationTests|FullyQualifiedName~WorktreePresentationTests'
python .relate/workbench-header-20261203/run_native_workbench.py
python .relate/memory-graph-20261203/check_header_and_routes.py
```

### Workbench freeze rehearsal on `fba62d8`

The preceding 669-file Windows qualification kit was rebuilt from clean
`fba62d8` and relocated outside Git. The manifest SHA-256 is
`C3758DE0D4BC0C3A7E24D4AD35715B20AB1590BD97B3882C1D9EB3483ADF0CC4`.
The packaged App SHA-256 is
`F1D016E11257EF12515A9B86B770450522A98A2A67C0362188A3638E3EEEE292`.
Both keyless routes passed, and the Relate and Copilot notice checks returned
23 passing checks. Console startup and reopen retained the workspace identity
with zero Claude starts. A fresh clone of the recorded replay returned one
matching proof row. Its five original file hashes and the snapshot hash held.

The copied viewer verified the exact 140-event j11 export as a disconnected,
read-only replay. At both 1440×900 and 1100×760, ten native observations
verified Workspace, Timeline, rewind through the pending request, Less motion
and the settled Memory view. Both isolated windows exited 0. The 121 viewer
files and original export kept their hashes. These checks prepare a safe
human walkthrough. They supply no participant or new composer observation.

The 1,131 archive files matched their pinned Git blob IDs. Both README console
routes passed from the extraction with the verified Relate binary on this SDK
host. The redacted exact-tree scan found the same three previously reviewed
locations. The delta from `ae4e8df` had zero alerts. The archive SHA-256 is
`5718CB7C07B25B9EE1C6978174E726F0C88194401693953A9C14669619A4AEAE`.
Private packaging, replay, scanner and history receipts are in
`.relate/freeze-workbench-20261203`.

The frame and Memory checks extend the evidence for D9 S01, S04, S06, S12,
S13 and S14 within the recorded replay scope. Give to session, Retract,
the five-task human repeat, the frozen live recording and portable release
qualification remain open. [D9 specification matrix](../acceptance/ui-ux-gate.md)

### Polished Windows rehearsal on `48220c1`

The clean, relocated Windows qualification kit has 669 payload files. Its
manifest SHA-256 is `DB920A854E489BFBB05467044E06E046C3E01A1D43700712E23A0CDE8E211631`
and the packaged App SHA-256 is
`145F092BE86F4C2F32F44043624046DE839C75817FD57B76DCB4ED1C89EBA76C`.
The repository's retained copy and the relocated copy share this manifest
and all 669 payload hashes. The walkthrough opens the retained copy.
Both keyless routes, all 23 notice checks and both no-model startup checks
passed. Workspace identity survived reopen. The fresh read-only snapshot
returned the exact known proof row and retained all five original file hashes.
The snapshot SHA-256 is
`7298F0FCDBB93A010F35308443D2B70EE8854B9A4DFA859F082CD462379693C6`.

All 21 artifact refusal checks passed against the clean candidate. The earlier
attempt while moving the Relate asset stopped because the dirty-source
inventory still referenced its old path. That attempt and the clean result
are retained separately.

The exact polished viewer verified the original 140-event j11 export, four
sessions, two heads and the pending request at event 95. The viewer remained
disconnected and read-only with composer unavailable. Ten native observations
at each client size passed and both owned processes exited 0. All 121 files
in the earlier viewer and all 121 in the polished viewer kept their hashes,
as did the original export. [Participant launcher](../acceptance/ui-ux-legend.md)

The workbench probe repeated its eight observations at each native size
against all ten exact packaged product assemblies and the packaged public
recording. It verified the title bar diagram, both rail toggles, the 22-node
and 33-relationship graph, shared selection, the graph detail card and the
unavailable Personal scope. Both Relate children exited and both processes
returned 0 with empty standard error. The default-size Mixed capture matched
the tracked image above byte for byte. The eight captures and the unchanged
input hashes are retained in
`.relate/freeze-polished-20261203/native-workbench-1yiw36dp/verification.json`,
SHA-256 `3615F5C14E0A618B70E27285C2CD699B32605940118FE7CBC8D6E0926F9ECE42`.

The 1,134 archive files matched the Git blob IDs for `48220c1`. The archive
SHA-256 is `B51B601C535E3A6D3D3B967FE4755C123F3730C098933D64E9DDD56CE8FA3C63`.
The exact-tree source scan matched the three reviewed alerts. The redacted
delta since `fba62d8` had zero alerts. The preceding source extraction supplies
the separate README execution results above.

Local receipts are in `.relate/freeze-polished-20261203`. The full polished App
suite started after the preceding unfiltered run ended. On the preceding
`fba62d8` package, 668 of 671 cases passed, three failed, and all 118 input
pins stayed stable. The three failures were the geometry cases described above.
That run's XML SHA-256 is
`CC31E6486703F517BFABEC65372F86D664243436B14608040D375555CAD79D75`.
The original assertions passed among the 91 focused cases on the corrected
development build. The polished exact package then passed **672 of 672**
unfiltered, including those three original cases. The invocation was the
staged `Constellate.App.Tests.exe -xml result.xml` against the kit's App,
product modules, native runtime and Relate. It exited 0 in 1023.059 seconds
with zero errors, failures, skips or unrun cases. All 118 pins stayed stable.
The result XML SHA-256 is
`2293DECDD7645A95FE3FFEA2ECAA6FBB4D23202323BE916F42BB90ABB30A50D4`.
The raw result, log and input checks are in
`.relate/freeze-polished-20261203/complete-app-suite`.

The pinned Linux qualification started from the same clean source after the
Windows process exited. Its first solution run exposed missing runner
capabilities and a Unix hand-over file-mode failure. The corrected focused
tests passed. The participant repeat, frozen live run and portable
qualification remain open. [Linux evidence](2026-12-03-linux-qualification-prerequisites.md)

The [visual status](../visual-status.html) now shows the actual Navigator
capture. The [official walkthrough](../walkthrough.html#local-kit) uses this
polished replay kit, including its header and relationship labels. Headless
Chrome checked the capture, motion sample, walkthrough link and page width
at 1440, 1100, 390 and 320 CSS pixels. The two smaller runs also exercised
the sample with reduced motion.

### 4 December native graph gestures on genuine history

The exact `0449c16` participant App rendered the original 140-event j11
export on separate inactive Windows desktops at 1440×900 and 1100×760,
both at scale 1. The probe used routed Avalonia pointer events on the
native graph control. It did not start a model or operate the active desktop.

| Gesture | Result at both sizes |
| --- | --- |
| Wheel zoom | Zoom in kept the node under the pointer fixed. Zoom out restored the original scale. |
| Pan and Fit graph | Dragging empty graph space shifted the camera at the same scale. Fit returned it to the original position. |
| Move a node | The workspace node moved 58 DIP right and 27 DIP up under the pointer. On release it began returning and settled at its original anchor. |
| Less motion | The same drag stayed available. Release restored the node immediately. |

The selected passing result and event 140 remained in place, with
composition unavailable. Both processes and the probe build exited 0.
All 121 staged viewer files and the private export held their hashes.

```powershell
$probe = '.relate/d9-native-memory-gestures-20261204'
dotnet build "$probe/probe/Constellate.NativeMemoryGestures.csproj" -c Release -m:1 -nr:false -p:UseSharedCompilation=false
python "$probe/run_probe.py"
```

The default-size trace SHA-256 is
`09519DE14071D15FD3DB7FDF286FD8241DD0BF0A36982E438F9AE9C183370B5C`.
The minimum-size trace SHA-256 is
`8EB8AEE2700C7AB42E965217E89651D257EDD7DBB4AB5E5CD5370A453D5B08C1`.
Both reviewers verified the traces and all six private capture hashes.
Physical input and the five-task user walkthrough retain their own
acceptance steps.
