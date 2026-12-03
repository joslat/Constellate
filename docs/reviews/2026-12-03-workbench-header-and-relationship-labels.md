# Shared memory header and relationship labels

3 December 2026 · [Main window design](../main-window-design.html) · [Interactive Memory Navigator](../memory-navigator.html) · [Native Windows capture](../images/walkthrough/memory-labeled-relationships-recorded.png)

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
