# Memory Navigator graph preview

3 December 2026 · [Open the interactive preview](../memory-navigator.html).

## Source

The desktop capture [`memory-task-recorded.png`](../images/walkthrough/memory-task-recorded.png)
shows Task scope in the Windows App. “Resume the checkpoint import safely” is
the recorded goal for task `resume-import`. The Task picker selects that task
inside the workspace. The Session picker selects one recorded run.

The HTML preview embeds a fixed projection of the
[public Claude Code recording](../../demo/recordings/first-live-claude/README.md)
after replay, at event 132. The read used pinned Relate 1.0.1 on Windows with
executable SHA-256 `08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A`.
`relate clone` copied the closed replay database to a private scratch directory.
The clone hash was `312FBF365B58F44DA6AF514AAD30063E36E31D82054C54E98337437EB8FF7C7C`.
The five recording file pins and original database hash matched before and after.

```cypher
MATCH (a)-[r]->(b)
WHERE type(r) IN ['HAS_TASK','HAS_DECISION','WORKS_ON','RUN_ON','HEAD','RECEIVED','INCLUDES','PROPOSED_BY','SUPPORTED_BY','SUPERSEDES','PRODUCED','CHECKED_AGAINST','DERIVED_FROM']
RETURN labels(a) AS fromTypes, properties(a) AS source, type(r) AS relation, properties(r) AS evidence, labels(b) AS toTypes, properties(b) AS target
```

`relate clone <recorded.rl> <copy.rl>` and
`relate query <query.cypher> --database <copy.rl> --read-only --no-agent-mode --jsonl --timeout 15s`
both returned exit code 0. The query returned 33 directed relationships with
13 relationship types and 22 unique nodes with ten ledger labels. The HTML
adds presentation labels and layout positions to those records. It contains
no source files or recording sidecars. Receipt details distinguish a recorded
host delivery from model acknowledgement and use, which are unreported.

## Interaction and scope

Select a node or relationship in Mixed to synchronize the list, graph and
inspector. Graph provides a selection card with access to adjacent records.
List provides keyboard-accessible entries for every visible node and relationship.
Circles have a short mark and color. The node key covers all ten kinds and
the relationship key describes all thirteen types and the dashed succession arrow.
Zoom, pan, and Fit change the camera. Dragging a node displaces it and gently
pulls its immediate neighbors. Releasing it returns both to set layout positions.
Reduced motion disables the easing and spring return animation.

The snapshot contains Workspace, Task and Session evidence. Personal displays
the need for a connected home Relate store. The browser uses a fixed snapshot
with purpose-placed anchors. This slice ran no model or human acceptance session.

The Chrome check matched the embedded type, direction and properties of all
33 relationships against the Relate output. At 1440 px it exercised Graph, List,
Mixed, pointer and keyboard selection, card navigation, spring return, pan,
zoom, the scope and harness filters, and both legends. Graph card placement and
document bounds passed at 590, 390 and 320 px. Both review findings on narrow
card placement and shared context under the filter were fixed and rechecked.

## 4 December guided passing-result trace

[Trace passing result](../memory-navigator.html#trace) uses the existing
public graph. The browser follows the five typed relationships from the
passing check to the exact human words. When it moves from a file to its
producing session it traverses `PRODUCED` against the displayed arrow.
The six step controls keep selection in sync across the three layouts.
On a narrow screen a selected step brings the detail heading into view.
The trace returns to Workspace when the active scope or harness filter
hides part of the path. Ambiguous paths leave the action unavailable.

The pinned Relate CLI read the snapshot again in read-only mode. Its 33
relationships matched the retained output and the snapshot SHA-256 stayed
the same. The browser's embedded objects and the original recording are
unchanged. Headless Chrome exercised the direct link, keyboard activation,
all modes, the Control and Personal scope boundaries, harness-filter
recovery, and the exact sentence at 1440, 1100, 390 and 320 CSS px. It
refused a disposable ambiguous edge. The overview loaded the native
archive image from the separately verified 14-receipt run. All 139 local
links and image references in the four updated guides resolved.

```powershell
python .relate/memory-proof-path-20261204/check_passing_trace.py
python .relate/memory-proof-path-20261204/check_memory_graph_geometry.py
```

Both commands exited 0. The older fixed-delay pixel-fingerprint check
failed on the previous and current pages. The geometry check measured all
22 rendered node centers and confirmed spring return and Fit after pan
within 0.1 CSS px in both versions. Both reviewers accepted the result
after the narrow Close control and documentary wording were corrected.
The headless receipts and captures are under
`.relate/memory-proof-path-20261204`. No model or native usability session
ran in this browser check.
