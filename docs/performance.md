# Performance: how fast the app answers (U1, 7 December 2026)

The owner, 7 December: "Streamline the user experience. Make the UI super good and responsive." This page says what was
measured, on which data, what was slow, what was fixed, and what was not run. Constellate is meant for short to medium
tasks; it slows past about 20,000 ledger entries, and the walkthrough stays well inside that.

## How it was measured

A permanent headless benchmark, `tests/Constellate.App.Tests/PerformanceBenchmarks.cs`, skipped unless
`CONSTELLATE_BENCH=1`. It opens real windows on the headless platform with Skia rendering, real Relate stores and
controlled coding sessions (no model, no screen), and times each act to the end of the next rendered frame: queued work
on the window's thread, layout, and a render. Each figure is the median and the 95th percentile of several runs.

```text
set CONSTELLATE_BENCH=1
set CONSTELLATE_BENCH_LABEL=after
set CONSTELLATE_RELATE_BINARY=C:\fs1\tools\relate\bin\relate-windows-amd64.exe
dotnet test tests\Constellate.App.Tests -c Release --filter FullyQualifiedName~PerformanceBenchmarks
```

Raw results (JSON per run, with every sample, and the run logs) are written to `CONSTELLATE_BENCH_OUT`, by default
`D:\Constellate-scratch\fast-smooth\`.

**Data.**

| Data | What it is |
|---|---|
| checkpoint story | `demo/checkpoint-story.events.jsonl`, 21 events, in a replay window |
| walkthrough ledger | a copy of the store of `D:\Constellate\live\final-1` (the original is never opened), 223 events, 3 sessions, 30 files, 65 tool calls, opened as a borrowed live connection. A workspace's identity is its checkout's place on disk, so a copy of the checkout does not open as the same workspace; its ledger opens as a connected window does |
| 1,000-, 5,000- and 20,000-event ledgers | synthetic live workspaces written through the store's own write path (`RecordAsync`, `ProposeRevisionAsync`, `ReadDecisionAsync`): a task for every four Claude Code sessions, each starting, reading a rule, then working in turns (words while working, a tool call and its return, a file every third turn, a reply), then ending. Opened as the desktop app opens a workspace, with its full live window |
| chat ledger | one live workspace with three sessions whose Conversations hold 50, 300 and 1,000 rows |

**What the numbers mean.** The headless platform rasterizes in software on the window's own thread. On a desktop that
work runs on the render thread with the graphics card, so a person sees less than these figures, never more; the parts
in the app's own code (projection, the redraw, layout) are the same. Before and after were measured the same way on the
same ledgers, so the difference is the change; each run adds a few live events to the reused ledgers (before 1,042
events, after 1,060; the chat ledger 1,843 and 1,858), so the after runs read slightly more and the gains are, if
anything, understated. The replay step's before-figure on the 1,000-event ledger has only 2 samples, because slow steps
make playback skip ahead; the independent check reproduced it (83 and 89 ms) against 23 to 30 ms after. The runs kept here were taken with no other test host, ffmpeg or headless
Chromium running on this machine (checked before each run and every 5 seconds during it); two earlier runs that overlapped
other work were discarded and repeated. Before: commit e15f7c8 (the benchmark, no fix); after: 612a546 (the three fixes
and the frictions); both with the same benchmark file.

## The result, in short

What a person at the screen feels, before and after, median of the runs (all figures in milliseconds, to the end of the
next rendered frame; the full tables with the 95th percentiles follow).

| Act | Data | Before | After |
|---|---|---:|---:|
| A live event arrives while the Conversation is open | 50 rows | 108.8 | 33.9 |
| A live event arrives while the Conversation is open | 300 rows | 178.3 | 75.7 |
| A live event arrives while the Conversation is open | 1,000 rows | 351.7 | 179.8 |
| The Conversation opened at a row | 300 rows | 162.4 | 65.0 |
| A click on a mark, the Inspector follows (Workspace) | 1,000-event ledger | 57.9 | 24.8 |
| A click on a mark, the Inspector follows (Timeline) | 1,000-event ledger | 94.2 | 65.0 |
| A click on a mark with the Conversation open, the chat starts to move | 1,000-event ledger | 111.5 | 73.8 |
| One clock step while scrubbing (Workspace) | 1,000-event ledger | 77.2 | 45.3 |
| One replay step while playing (Workspace) | 1,000-event ledger | 80.4 (2 samples) | 22.8 |
| A live event arrives (Workspace) | 1,000-event ledger | 112.7 | 69.1 |
| The Memory view shown | 1,000-event ledger | 123.0 | 64.4 |
| The live window's first frame | 1,000-event ledger | 204.5 | 38.2 |
| An idle poll, once a second, on the window's thread (95th percentile) | 20,000-event ledger | 112.5 | 0.0 |
| A click on a mark (Workspace) | 20,000-event ledger | 1478.9 | 591.7 |

On the walkthrough's own ledger (223 events, opened as a borrowed connection) every act was already inside its budget
(a click 22 to 43 ms, a clock step about 20 ms, a replay step about 17 ms, a live event about 35 ms on the window's thread)
and stayed there: the fixed costs grow with the ledger and with the length of a chat, and the walkthrough is small.

**Where it slows.** Before the fixes a click passed 100 ms at about 1,000 events; after them it stays under 100 ms there
and passes it between 1,000 and 5,000. A clock step stays above one 33 ms frame from about 1,000 events, because each step
projects the ledger again from its start (not fixed: see below). Past 5,000 events the live reader's read of the whole
ledger takes about 3 seconds, and at 20,000 about 25 seconds (opening a workspace then takes about 30 seconds): that read,
in the store, is the far end the owner described, and the demo stays far inside it.

## Startup, from the run log

The run log (`src/Shared/Diagnostics`) times each step of opening a live workspace. Medians of three openings of the
1,000-event workspace, after the fixes (before them the same within 0.2 s):

| Step | ms |
|---|---:|
| Before Relate starts: the binary's check, Git discovery, the shared mind's source | about 600 |
| Relate starts and answers on its port | about 510 |
| The store opens | about 900 |
| The shared mind is read and reconciled, exports recovered, the mind host starts | about 1,500 |
| The ledger is read and the window's model made | about 150 to 250 (5,000 events: 1,700; 20,000: 25,000) |
| **Opening, in all** | **about 3,700 to 4,000** |

The replay window on the checkpoint story draws its first frame about 70 ms after it is created, once the code is
compiled; the first time in a process, with compilation, about 950 ms.

## Every figure, before and after

### The checkpoint story and the walkthrough ledger (a replay window and a borrowed live connection)

| What | Data | Median ms | p95 ms | Before median ms | Before p95 ms |
|---|---|---:|---:|---:|---:|
| Window opened to first frame (replay, in process; run 1 includes JIT) | checkpoint story | 70.9 | 948.4 | 65.6 | 975.8 |
| Idle poll (nothing new): UI thread to frame | walkthrough ledger | 0.0 | 15.1 | 6.9 | 17.1 |
| Frame with nothing new (Workspace) | walkthrough ledger | 0.0 | 0.0 | 0.0 | 0.1 |
| Click on a mark to Inspector updated (Workspace) | walkthrough ledger | 21.5 | 68.9 | 22.3 | 50.8 |
| Frames while the selection settles (Workspace) | walkthrough ledger | 0.0 | 16.1 | 0.0 | 15.8 |
| Click on a mark to Inspector updated (Timeline) | walkthrough ledger | 31.5 | 41.1 | 28.2 | 36.3 |
| Frames while the selection settles (Timeline) | walkthrough ledger | 0.0 | 0.0 | 0.0 | 0.1 |
| Click on a mark to chat scroll started (Timeline, Conversation tab) | walkthrough ledger | 38.8 | 73.4 | 43.4 | 67.6 |
| Frames while the chat scrolls (Timeline, Conversation tab) | walkthrough ledger | 5.2 | 7.8 | 5.2 | 6.8 |
| Clock step while scrubbing (Timeline) | walkthrough ledger | 24.5 | 30.7 | 22.7 | 27.4 |
| Clock step while scrubbing (Workspace) | walkthrough ledger | 22.3 | 32.3 | 19.5 | 24.2 |
| Replay playing: frame with a step (Workspace) | walkthrough ledger | 14.9 | 33.2 | 17.3 | 28.0 |
| Replay playing: frame between steps (Workspace) | walkthrough ledger | 5.6 | 11.5 | 5.4 | 11.8 |
| Live event arrives (Workspace): UI thread to frame | walkthrough ledger | 36.1 | 41.4 | 31.1 | 40.8 |
| Live event arrives (Workspace): store read and UI | walkthrough ledger | 55.1 | 62.6 | 58.1 | 60.9 |
| Live event arrives (Timeline): UI thread to frame | walkthrough ledger | 36.5 | 40.9 | 33.4 | 46.3 |
| Live event arrives (Timeline): store read and UI | walkthrough ledger | 57.2 | 64.1 | 48.8 | 59.3 |
| Live event arrives (Memory): UI thread to frame | walkthrough ledger | 32.8 | 40.2 | 29.2 | 41.9 |
| Live event arrives (Memory): store read and UI | walkthrough ledger | 54.7 | 58.3 | 53.1 | 60.2 |
| Memory view shown (list) | walkthrough ledger | 35.3 | 53.2 | 33.3 | 35.9 |
| Memory layout to Graph | walkthrough ledger | 11.6 | 78.8 | 10.9 | 63.0 |
| Memory layout to List | walkthrough ledger | 8.5 | 11.3 | 8.4 | 10.5 |
| Ledger opened (Relate, store, read, projection), off the UI thread | walkthrough ledger | 664.6 | 887.6 | 677.6 | 905.3 |
| Window created to first frame | walkthrough ledger | 42.5 | 83.3 | 47.5 | 92.3 |
- before: walkthrough ledger: 223 events, 3 sessions, 30 files, 2 revisions, 8 deliveries, 65 tool calls
- after: walkthrough ledger: 223 events, 3 sessions, 30 files, 2 revisions, 8 deliveries, 65 tool calls

### The curve: live workspaces of 1,000, 5,000 and 20,000 events (20,000: a light pass, fewer runs)

| What | Data | Median ms | p95 ms | Before median ms | Before p95 ms |
|---|---|---:|---:|---:|---:|
| Live workspace opened (Relate, store, shared mind, host, ledger), off the UI thread | 1,000-event ledger | 3733.1 | 4088.7 | 3924.6 | 5274.8 |
| Live window created to first frame | 1,000-event ledger | 38.2 | 47.1 | 204.5 | 919.8 |
| Idle poll (nothing new): UI thread to frame | 1,000-event ledger | 0.0 | 4.5 | 8.8 | 21.4 |
| Frame with nothing new (Workspace) | 1,000-event ledger | 0.0 | 0.0 | 0.0 | 0.0 |
| Click on a mark to Inspector updated (Workspace) | 1,000-event ledger | 24.8 | 44.3 | 57.9 | 113.7 |
| Frames while the selection settles (Workspace) | 1,000-event ledger | 17.0 | 41.8 | 19.3 | 41.8 |
| Click on a mark to Inspector updated (Timeline) | 1,000-event ledger | 65.0 | 85.0 | 94.2 | 107.6 |
| Frames while the selection settles (Timeline) | 1,000-event ledger | 0.0 | 0.0 | 0.0 | 0.0 |
| Click on a mark to chat scroll started (Timeline, Conversation tab) | 1,000-event ledger | 73.8 | 87.8 | 111.5 | 145.9 |
| Frames while the chat scrolls (Timeline, Conversation tab) | 1,000-event ledger | 5.1 | 8.0 | 6.3 | 9.7 |
| Clock step while scrubbing (Timeline) | 1,000-event ledger | 53.4 | 65.2 | 65.6 | 75.4 |
| Clock step while scrubbing (Workspace) | 1,000-event ledger | 45.3 | 53.2 | 77.2 | 95.9 |
| Replay playing: frame with a step (Workspace) | 1,000-event ledger | 22.8 | 37.7 | 80.4 | 104.5 |
| Replay playing: frame between steps (Workspace) | 1,000-event ledger | 4.8 | 11.2 | 5.0 | 10.3 |
| Live event arrives (Workspace): UI thread to frame | 1,000-event ledger | 69.1 | 81.2 | 112.7 | 120.4 |
| Live event arrives (Workspace): store read and UI | 1,000-event ledger | 188.5 | 234.5 | 220.5 | 251.8 |
| Live event arrives (Timeline): UI thread to frame | 1,000-event ledger | 82.9 | 101.0 | 122.6 | 127.7 |
| Live event arrives (Timeline): store read and UI | 1,000-event ledger | 204.5 | 235.5 | 237.3 | 271.9 |
| Live event arrives (Memory): UI thread to frame | 1,000-event ledger | 73.5 | 82.5 | 113.0 | 117.4 |
| Live event arrives (Memory): store read and UI | 1,000-event ledger | 197.5 | 265.4 | 230.3 | 261.1 |
| Memory view shown (list) | 1,000-event ledger | 64.4 | 83.8 | 123.0 | 129.4 |
| Memory layout to Graph | 1,000-event ledger | 8.9 | 14.8 | 9.8 | 76.2 |
| Memory layout to List | 1,000-event ledger | 7.8 | 12.7 | 12.6 | 26.2 |
| Live workspace opened (Relate, store, shared mind, host, ledger), off the UI thread | 5,000-event ledger | 5450.3 | 6784.0 | 6587.5 | 7222.8 |
| Live window created to first frame | 5,000-event ledger | 70.1 | 74.8 | 281.7 | 329.2 |
| Idle poll (nothing new): UI thread to frame | 5,000-event ledger | 0.0 | 0.0 | 0.0 | 30.7 |
| Frame with nothing new (Workspace) | 5,000-event ledger | 0.0 | 0.0 | 0.0 | 0.0 |
| Click on a mark to Inspector updated (Workspace) | 5,000-event ledger | 262.7 | 279.0 | 315.0 | 473.0 |
| Frames while the selection settles (Workspace) | 5,000-event ledger | 0.0 | 43.9 | 0.0 | 91.3 |
| Click on a mark to Inspector updated (Timeline) | 5,000-event ledger | 320.9 | 369.6 | 472.7 | 543.8 |
| Frames while the selection settles (Timeline) | 5,000-event ledger | 0.0 | 0.0 | 0.0 | 0.0 |
| Click on a mark to chat scroll started (Timeline, Conversation tab) | 5,000-event ledger | 329.2 | 382.2 | 484.9 | 537.3 |
| Frames while the chat scrolls (Timeline, Conversation tab) | 5,000-event ledger | 5.3 | 8.5 | 5.0 | 33.1 |
| Clock step while scrubbing (Timeline) | 5,000-event ledger | 220.5 | 264.9 | 302.8 | 361.1 |
| Clock step while scrubbing (Workspace) | 5,000-event ledger | 202.4 | 222.0 | 370.9 | 414.3 |
| Replay playing: frame with a step (Workspace) | 5,000-event ledger | 34.5 | 34.5 | 694.6 | 694.6 |
| Replay playing: frame between steps (Workspace) | 5,000-event ledger | 22.6 | 39.1 | 9.5 | 14.5 |
| Live event arrives (Workspace): UI thread to frame | 5,000-event ledger | 312.5 | 340.7 | 381.8 | 555.7 |
| Live event arrives (Workspace): store read and UI | 5,000-event ledger | 3060.8 | 3485.6 | 2826.3 | 2876.4 |
| Live event arrives (Timeline): UI thread to frame | 5,000-event ledger | 322.3 | 385.2 | 438.5 | 554.9 |
| Live event arrives (Timeline): store read and UI | 5,000-event ledger | 3025.0 | 3094.2 | 3109.4 | 4058.1 |
| Live event arrives (Memory): UI thread to frame | 5,000-event ledger | 247.3 | 303.3 | 513.7 | 590.6 |
| Live event arrives (Memory): store read and UI | 5,000-event ledger | 2913.5 | 3164.2 | 3172.4 | 4058.8 |
| Memory view shown (list) | 5,000-event ledger | 288.8 | 338.6 | 553.9 | 581.9 |
| Memory layout to Graph | 5,000-event ledger | 23.5 | 40.0 | 24.0 | 42.5 |
| Memory layout to List | 5,000-event ledger | 13.5 | 46.3 | 21.1 | 34.8 |
| Live workspace opened (Relate, store, shared mind, host, ledger), off the UI thread | 20,000-event ledger | 29492.5 | 29924.5 | 30771.5 | 30799.0 |
| Live window created to first frame | 20,000-event ledger | 394.9 | 408.3 | 1404.8 | 1410.8 |
| Idle poll (nothing new): UI thread to frame | 20,000-event ledger | 0.0 | 0.0 | 56.3 | 112.5 |
| Frame with nothing new (Workspace) | 20,000-event ledger | 0.0 | 0.0 | 0.0 | 0.0 |
| Click on a mark to Inspector updated (Workspace) | 20,000-event ledger | 591.7 | 621.5 | 1478.9 | 1563.7 |
| Frames while the selection settles (Workspace) | 20,000-event ledger | 0.0 | 0.0 | 0.0 | 0.0 |
| Click on a mark to Inspector updated (Timeline) | 20,000-event ledger | 1732.0 | 1923.7 | 2454.8 | 2531.1 |
| Frames while the selection settles (Timeline) | 20,000-event ledger | 0.0 | 0.0 | 0.0 | 0.0 |
| Click on a mark to chat scroll started (Timeline, Conversation tab) | 20,000-event ledger | 1733.7 | 1749.5 | 2406.4 | 2490.6 |
| Frames while the chat scrolls (Timeline, Conversation tab) | 20,000-event ledger | 5.9 | 6.3 | 5.0 | 5.6 |
| Clock step while scrubbing (Timeline) | 20,000-event ledger | 909.6 | 1162.5 | 1425.6 | 1726.1 |
| Clock step while scrubbing (Workspace) | 20,000-event ledger | 800.1 | 866.6 | 1723.8 | 1823.5 |
| Live event arrives (Workspace): UI thread to frame | 20,000-event ledger | 1437.2 | 1621.4 | 1311.8 | 1330.8 |
| Live event arrives (Workspace): store read and UI | 20,000-event ledger | 49168.8 | 51368.8 | 46809.0 | 51363.9 |
| Live event arrives (Timeline): UI thread to frame | 20,000-event ledger | 1798.9 | 1984.4 | 2210.7 | 2790.9 |
| Live event arrives (Timeline): store read and UI | 20,000-event ledger | 50409.7 | 51858.6 | 51247.9 | 52592.6 |
| Live event arrives (Memory): UI thread to frame | 20,000-event ledger | 1537.0 | 1768.3 | 2012.0 | 2858.7 |
| Live event arrives (Memory): store read and UI | 20,000-event ledger | 53212.8 | 56679.1 | 50535.8 | 50843.1 |
| Memory view shown (list) | 20,000-event ledger | 1503.1 | 1505.3 | 2476.9 | 2495.5 |
| Memory layout to Graph | 20,000-event ledger | 94.5 | 103.1 | 95.1 | 96.8 |
| Memory layout to List | 20,000-event ledger | 808.0 | 845.4 | 704.1 | 757.5 |
- before: 1,000-event ledger: 1,042 events when opened
- before: 1,000-event ledger: 1042 events, 23 sessions, 66 files, 3 revisions, 23 deliveries, 220 tool calls
- before: 1,000-event ledger: 2 replay step(s) timed; a step took longer than the playback pace, so the window's own playback clock moved past the harness (playback skips ahead; it does not stop)
- before: 5,000-event ledger: 5,046 events when opened
- before: 5,000-event ledger: 5046 events, 109 sessions, 326 files, 3 revisions, 109 deliveries, 1086 tool calls
- before: 5,000-event ledger: 1 replay step(s) timed; a step took longer than the playback pace, so the window's own playback clock moved past the harness (playback skips ahead; it does not stop)
- before: 20,000-event ledger: 20,024 events when opened
- before: 20,000-event ledger: 20024 events, 433 sessions, 1298 files, 3 revisions, 433 deliveries, 4326 tool calls
- after: 1,000-event ledger: 1,060 events when opened
- after: 1,000-event ledger: 1060 events, 23 sessions, 66 files, 3 revisions, 23 deliveries, 220 tool calls
- after: 5,000-event ledger: 5,064 events when opened
- after: 5,000-event ledger: 5064 events, 109 sessions, 326 files, 3 revisions, 109 deliveries, 1086 tool calls
- after: 5,000-event ledger: 1 replay step(s) timed; a step took longer than the playback pace, so the window's own playback clock moved past the harness (playback skips ahead; it does not stop)
- after: 20,000-event ledger: 20,030 events when opened
- after: 20,000-event ledger: 20030 events, 433 sessions, 1298 files, 3 revisions, 433 deliveries, 4326 tool calls

### The Conversation with 50, 300 and 1,000 rows (live workspace, chat ledger)

| What | Data | Median ms | p95 ms | Before median ms | Before p95 ms |
|---|---|---:|---:|---:|---:|
| Live workspace opened (Relate, store, shared mind, host, ledger), off the UI thread | chat ledger | 3973.4 | 5297.6 | 5083.2 | 5425.3 |
| Live window created to first frame | chat ledger | 34.1 | 61.2 | 134.1 | 142.6 |
| Conversation opened on the session, first frame | 50 rows | 36.2 | 61.5 | 86.7 | 95.7 |
| Live event in the open Conversation: UI thread to frame | 50 rows | 33.9 | 56.7 | 108.8 | 125.2 |
| Live event in the open Conversation: store read and UI | 50 rows | 498.3 | 587.6 | 406.4 | 563.4 |
| Conversation opened on the session, first frame | 300 rows | 65.0 | 94.8 | 162.4 | 203.4 |
| Live event in the open Conversation: UI thread to frame | 300 rows | 75.7 | 82.8 | 178.3 | 194.2 |
| Live event in the open Conversation: store read and UI | 300 rows | 466.3 | 543.7 | 450.3 | 550.5 |
| Conversation opened on the session, first frame | 1,000 rows | 163.6 | 254.8 | 330.8 | 378.6 |
| Live event in the open Conversation: UI thread to frame | 1,000 rows | 179.8 | 203.3 | 351.7 | 471.8 |
| Live event in the open Conversation: store read and UI | 1,000 rows | 459.8 | 492.4 | 699.7 | 801.1 |
- before: chat ledger: 1,843 events when opened
- before: 50 rows: 65 rows drawn at the last run
- before: 300 rows: 360 rows drawn at the last run
- before: 1,000 rows: 1015 rows drawn at the last run
- after: chat ledger: 1,858 events when opened
- after: 50 rows: 70 rows drawn at the last run
- after: 300 rows: 365 rows drawn at the last run
- after: 1,000 rows: 1020 rows drawn at the last run

## What was slow, and the three fixes

Found with the benchmark, then with a CPU profile (`dotnet-trace`, sampled thread time, on the window's thread) of a live
event arriving in an open Conversation on the chat ledger. Before the fixes, of the window's own time for that refresh:

| Share | Where |
|---|---|
| about 40 % | `LiveWorkspaceSession.CheckpointHistoryOnly`: a whole projection of the ledger (`LiveAtFence()`) on every read, and a live window reads it five or more times per redraw (the composer, the header, the story strip twice, the workflow lines) |
| about 12 % | `ReplayDocument.HasSameConnectedSnapshot`: once a second the live reader's poll handed the window a fresh snapshot, and the window serialized and compared every event of the ledger on its own thread to find nothing new |
| about 16 % | `RenderConversation`: every row of the open chat built again (bubbles, tool calls, file rows) on every redraw, then measured again |
| the rest | the other views' redraw, `LiveAtFence()` for the new snapshot itself, layout |

1. **The checkpoint facts are projected once per ledger snapshot** (`src/Constellate.App/LiveWorkflowPresentation.cs`).
   `CheckpointHistoryOnly` and `CheckpointDemoApplies` now share one projection of the loaded snapshot through its latest
   event, made once per snapshot; on the window's thread, following live, the scene on screen is that projection already
   and is used as it is. The answers are the same; a new snapshot gives a new answer (test:
   `FastSmoothTests.CheckpointHistoryIsProjectedOncePerSnapshotAndFollowsEachNewSnapshot`). Every redraw of a live window
   was paying for this: a click, a clock step, a replay frame and a live event.
2. **The live reader decides "nothing new" itself** (`src/Constellate.App/LiveLedgerSession.cs`). The reader already
   compared each read with the last one off the window's thread; it now also compares the metadata and the shared mind,
   and when nothing changed it does not hand the window a snapshot to compare again. A window whose feed was unavailable
   still receives it, so the feed comes back. Behaviour is unchanged (test:
   `LiveLedgerTests.AnUnchangedReadLeavesTheWindowAloneWhileAChangedMindOrALostFeedIsReceived`, with the existing
   metadata-only and unchanged-poll tests).
3. **The open Conversation keeps its unchanged rows** (`src/Constellate.App/MainWindow.Conversation.cs`). Each row carries
   a signature of what it shows (its author, words, caption, voice and harness; a tool call's state, line and tooltip; a
   link's words and tooltip); a row whose signature is unchanged is the same control as before, put back. New and changed
   rows are drawn; a row that carried the selection outline, the accent line or the glow is always drawn again, as before;
   in the task archive, link rows are always drawn again (test:
   `FastSmoothTests.AnOpenChatKeepsItsUnchangedRowsAndDrawsOnlyNewOrChangedRows`).

No rewrite: the three changes are about 120 lines in three files.

## Small frictions fixed on the way

The newest reviews (`docs/reviews/2026-12-07-live-walkthrough.md`, findings 1 to 8) have no small UI finding still open:
each is fixed and merged, or belongs to the take's script. These were found while measuring; each is a greyed control
that did not say why. Test: `FastSmoothTests.GreyedLatestMicrophoneAndFindSelectionSayWhy`.

| Control | Before | Now |
|---|---|---|
| Latest / Live, at the latest moment | greyed; its tooltip, which spoke of jumping to the latest moment, did not show while greyed | the tooltip shows while greyed and says why: "Following live work: this is already the latest moment." or "Already at the latest recorded moment.", with its key |
| The microphone beside Approve | a greyed "◉" with no name and no tooltip | named "Dictation" for screen readers; the tooltip and help text say "Not available in this version: type your sentence." |
| Find selection, in the Memory graph | greyed until something is selected, with no tooltip | its tooltip says what it does and that an item must be selected first, and shows while greyed |

## Responsiveness rules

| Rule | State |
|---|---|
| No store or file I/O on the window's thread during a click | Confirmed by reading the click paths: a click selects and redraws from the projected scene; a file's recorded source is read with `Task.Run` behind a loading line (`MainWindow.ArtifactSource.cs`); the Inspector's store queries run with `Task.Run` (`MainWindow.StoreQuery.cs`); the ledger is read by the background reader. Added by fix 2: the reader's "nothing new" comparison no longer runs on the window's thread |
| Long work shows progress within 200 ms | Confirmed: opening a workspace (about 4 s) shows "Opening workspace…" or "Opening <folder>…" with Cancel at once (`DesktopOpening.cs`); a live action shows its notice in the composer and the Inspector as it starts (`BeginLiveAction`); the chat says "Waiting for Claude" while a turn runs |
| Buttons that start work disable until it ends and say so | Confirmed: `BeginLiveAction` sets the pending state before any await, every action button reads it, and the composer line shows the action's notice; added for the three greyed controls above |

## Not run, and not fixed

- **Opening a workspace takes about 4 seconds** (run log: about 0.6 s before Relate starts, Relate answers in about 0.5 s,
  the store opens in about 1 s, then about 1.5 s to read the shared mind, capture the `.mind` source with Git, reconcile
  it and start the mind host).
  It shows progress at once. Faster would mean changing the store's and the shared mind's opening (track A's folder), not a
  small change; not attempted.
- **The live reader reads the whole ledger again for each poll, off the window's thread**, and that read grows faster
  than the ledger: about 0.2 s at 1,000 events, 0.4 s at 1,800, about 1.7 s at 5,000 and about 25 s at 20,000 (the
  "store read and UI" rows: a live event reaches the window about 0.2 s, 3 s and 50 s after it is recorded). The read is
  in the store's paging (track A's folder) and the reader re-checks the whole prefix and the metadata by design; an
  incremental read would change that contract. Not attempted: it is the far end the owner described.
- **A clock step re-projects the ledger from its start** (`ReplayDocument.At`), so scrubbing slows with the ledger's size:
  about 20 ms per step on the walkthrough's ledger, 45 to 53 ms at 1,000 events and about 0.2 s at 5,000 after the fixes.
  Playback keeps to its clock, so a slow step skips ahead rather than stalls. An incremental projection is a larger change
  than this task allows; not attempted.
- **The walkthrough's ledger in a full live window** was not measured: its checkout cannot be opened from a copy (its
  identity is its place on disk) and the original was not to be opened. Its ledger was measured in a borrowed live window,
  which does not pay fix 1's cost; the synthetic workspaces were measured in full live windows.
- **Replay steps on the 1,000- and 5,000-event ledgers:** where a step took longer than the playback pace, the window's own
  playback clock moved on past the harness, so only one or two steps were timed there (noted under the table).
- The live event's "store read and UI" rows on the chat ledger did not improve and vary by about 0.1 s run to run: they are
  dominated by the store read above.
- The headless platform is not a desktop: no figure here was taken on a real screen, a GPU, macOS or Linux.
- The whole App test suite was not run (it runs later, alone); the App tests touched by these changes were.
