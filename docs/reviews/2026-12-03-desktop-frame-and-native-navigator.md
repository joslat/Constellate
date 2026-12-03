# Desktop frame and native Memory Navigator

3 December 2026 · [Main window design](../main-window-design.html) · [Interactive Memory Navigator](../memory-navigator.html) · [Native Windows capture](../images/walkthrough/memory-graph-recorded.png)

## Desktop frame

The chevrons stay at the top of each rail in both states. The left navigation
fits its longest label and collapses to icons with a name and purpose on hover.
The right context rail restores the width set by pointer drag or the keyboard.
Window resizing clamps the displayed width while retaining the preferred width
for the open window. Ordinary navigation respects the collapsed state. Explicit
inspection and review actions reopen the context pane. The rails ease in and out
over 120 ms and move immediately under Less motion. The active tab, selected
evidence, history clock and unsent draft remain on their existing controls.

The header artwork and app icon are original. The top-right artwork and chevron
placement take inspiration from the DemoBrain workbench capture and layout.
Constellate uses its own dark palette, geometric artwork and app mark. The
unchanged official Relate mark identifies the store in the integration diagram.
[Asset provenance](../reuse.md)

## Native Memory Navigator

The Workspace, Task, Session and Personal picker sits above Graph, List and
Mixed. Graph and Mixed share a selection with List's Records view, including
directed relationships. The existing Rules list is the default. It retains the
eligible workspace Search and Retention routes. Graph selection stays within
Memory and the composer keeps its existing target and approval requirements.
Scope, harness filter and the selected clock bound what the graph displays.

Circles encode ten record kinds through marks, names and color. Separate node
and relationship legends explain the marks and thirteen relation types. Graph
supports zoom, pan, keyboard selection and a docked detail card. Dragging a node
displaces it and its neighbors, then a damped spring returns them to their
anchors. Reduced motion returns them immediately. A disappearing record returns
keyboard focus to a visible control. Personal displays the missing home store.

## Verification

- The run of affected App classes passed 96 cases before the final tooltip,
  keyboard fallback and spring refinement. The exact final build passed 27
  focused App cases with zero failures or skips. The checks exercised pointer
  resize and restoration, narrow tab clearance, reduced motion, keyboard focus,
  graph selection and rewind, the public graph topology, and preserved draft text.
- Two App runs on isolated Windows desktops passed eight observations each at
  1440×900 and 1100×760. Both used the 22-event public recording through real
  Relate. The workspace graph at event 132 matched all 22 nodes and 33 directed
  relationships. Both Windows processes and Relate children exited successfully.
- The exact App `--verify-replay --events` and `--verify-replay --recording`
  routes exited successfully with 21 authored and 22 recorded events. The public
  replay returned the 24-row check and exact human-source provenance.
- Headless Chrome exercised both HTML previews, including drag-width restoration
  and the chevrons at 1440, 1100, 390 and 320 CSS pixels. The graph preview
  matched the read-only Relate query and passed interaction and reduced-motion
  checks. [Graph snapshot and interaction evidence](2026-12-03-memory-graph-preview.md)

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -p:CopilotSkipCliDownload=true -m:1 --filter 'FullyQualifiedName~MemoryGraphTests|FullyQualifiedName~SidebarLayoutTests|FullyQualifiedName~SurfaceMotionTests|FullyQualifiedName~KeyboardContinuityTests|FullyQualifiedName~WindowChromeTests'
python .relate/workbench-ui-20261203/run_native_workbench.py
python .relate/memory-graph-20261203/check_memory_graph.py
```

The final App SHA-256 was `7CE07ACF2AC038473CDB50266785C1E2DA9D5D4D3CB03183F5C99E581EF54D8D`.
The native capture SHA-256 is `7B02A1914C3DE0AC73A8097897C8A6B2B739BCF36EB81582524A6B52FA1C9C3E`.
Local receipts are in `.relate/workbench-ui-20261203`, including `native-mgv6myxx`,
`tests/workbench-ui-final.trx` and `tests/workbench-ui-exact.trx`. Two independent
reviews checked provenance, layout and input behavior. Their findings on startup,
tooltips, explicit reveal, selected-prefix task membership and disappearing row
focus were addressed and exercised in the final checks.

This verification started no model and incurred no model spend. D9 human testing,
new live lifecycle acceptance and portable qualification remain open.
[Lifecycle tasks and acceptance](../tracks/D-workbench-and-lifecycle.md)
