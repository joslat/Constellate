# Walk along with me: the shot list

One entry for each picture in [the guide](README.md), in the guide's order: where the picture comes from, what to
draw on it, and its file name in `images/`. Every picture is a real capture of the live take; nothing is drawn that
the take did not record. The callouts are drawn with [`tools/docs/annotate.mjs`](../../tools/docs/annotate.mjs).

## Where the pictures come from

The take is driven by `D:\Constellate\video\tools\Walkthrough-Take.ps1`, one phase at a time, while
`Take-Recorder.ps1` records the app's window from start to finish. The phases, in order: **say**, **memory**,
**grant**, **build**, **open**, **replay**, **feature**, **finale**.

There are four sources:

- **Still.** Each `Note` the script writes adds a line to the step log (`-Log`, with the time from the start of the
  recording) and captures the app's window to `shots\` beside the log, named
  `<tenths of a second>-<phase>-<slug>.png`. The slug is the Note's text in lower case, with every run of other
  characters made one `-`, cut at 48 characters: `press: Start Claude Code` becomes `press-start-claude-code`.
  **A Note is written just before the press it names**, so a still named after a press shows the screen before that
  press: the form filled in, the words typed, the button not yet pressed. Where a phase has the same Note more than
  once (Start session in say, build and feature), the phase in the file name tells them apart.
- **Frame.** For a moment with no still (a line that shows for three seconds, a scope with no Note after it), a frame
  of the recording at the step log's time plus a few seconds:
  `ffmpeg -ss <seconds> -i <recording>.mp4 -frames:v 1 <frame>.png`.
- **By hand.** A step the script does not drive, done between phases with the recording running, as the clicks were
  on 7 December. Each such entry says what to press. A still of the app window is taken with
  `Capture-Window.ps1 -ProcessName Constellate.App -Out <file>`.
- **Terminal.** A PowerShell window, before or after the take, captured with `Terminal-Shot.ps1` or by hand. Its
  command and output are real.

## Drawing the callouts

For each picture, write a spec beside the raw still (keep the specs and raw stills under
`D:\Constellate-scratch\walk-guide\`, not in the repository), measure the points on the still, and run:

```powershell
node tools/docs/annotate.mjs D:\Constellate-scratch\walk-guide\specs\07-session-at-work.json --out docs/walkthrough/images/07-session-at-work.png
```

Numbers go on the parts the guide's text names; the band under the picture names each number (`"key"`), gives the
caption, and says where the picture came from (`"source"`, for example `Live take, 8 December 2026 · build · 931.9 s`).
Crop to the part that matters when the whole window is not needed (`"crop"`); keep the header when Relate's line is
the point. The captions below are drafts: keep only what the picture shows, and change the words where the take differs.
Look at every result before it goes into `images/`.

## The shots

### 01-overview.png · What you get

- **From:** still, feature · `every step ticked (True)` (the last stop of session 3).
- **Shows:** the Timeline at the end of the take: three Claude Code lanes, the items you approved above, the files
  below, the Overseer's diamonds.
- **Callouts:** 1 a session's lane (Coding 3); 2 an item you approved; 3 a file it wrote; 4 an Overseer message
  (amber diamond); 5 the Relate mark in the header.
- **Caption:** Three Claude Code sessions, the memory they shared, and what they made.

### 02-relate-fetched.png · Install

- **From:** terminal, before the take, in the fresh clone: `pwsh tools/relate/Get-Relate.ps1`.
- **Callouts:** 1 the command; 2 the version and the SHA-256 it checked; 3 where the binary is.
- **Caption:** Relate 1.0.1, fetched and checked against the pinned SHA-256.

### 03-launcher.png · Create a workspace

- **From:** terminal, before the take: `pwsh demo/live.ps1 -Workspace <the take's workspace>`, up to
  `Starting Constellate`.
- **Callouts:** 1 the tools it found; 2 the workspace; 3 the Relate line with its checksum.
- **Caption:** The launcher checks the tools and Relate, builds the app and starts it on your workspace.

### 04-empty-workspace.png · Create a workspace

- **From:** still, say · `press: Start session…` (`*-say-press-start-session.png`).
- **Callouts:** box the left rail (1 the four views); box the side panel's tabs (2 Inspector, Conversation, Memory);
  arrow to **Mind host → Relate** (3); arrow to **Start session…** (4).
- **Caption:** A new workspace, before its first session.

### 05-start-a-session.png · Start a session

- **From:** still, say · `tick: Keep this chat` (the form, with the box ticked, before the brief is typed).
- **Callouts:** 1 Where the session goes; 2 Model; 3 Keep this chat, with its note; 4 the Task brief box.
- **Caption:** Start a session. "Keep this chat" keeps the session's own chat so it can be continued.

### 06-the-brief.png · The first implementation

- **From:** still, say · `press: Start Claude Code` (`*-say-press-start-claude-code.png`; the form filled in).
- **Callouts:** box the brief, with four numbers on its four items if they are visible: 1 the rule, 2 the
  preference, 3 the practice, 4 the item for this task; arrow to **Start Claude Code**.
- **Caption:** One brief, and four things to keep, each named by its kind and scope.

### 07-session-at-work.png · The first implementation

- **From:** still, say · `session 1 at work`.
- **Callouts:** 1 the lane Coding 1; 2 a tool-call bead (hollow while open); 3 the Relate line in the header, if a
  write shows at that moment (otherwise leave it out).
- **Caption:** Coding 1 at work. Each tool call is drawn as it happens.

### 08-at-work-workspace.png · The first implementation

- **From:** by hand: during session 2 or 3, press **Workspace** in the left rail while a call is open, capture, and
  press **Timeline** again. Not in the take script.
- **Callouts:** 1 the session's hexagon with **CC**; 2 the three working arcs; 3 the tool's name.
- **Caption:** The same session on the Workspace view: the arcs turn while a tool call is open.

### 09-proposals-waiting.png · The first implementation

- **From:** still, say · `session 1 stopped (True)`.
- **Callouts:** 1 the banner *Waiting on your explicit answer*; 2 **Inspect pending input**; 3 PLAN.md under the
  session.
- **Caption:** The plan is written. Four proposals wait for you.

### 10-proposal-dashed.png · Approve

- **From:** still, say · `select the proposal: your preference`.
- **Callouts:** 1 the proposal in the Inspector, dashed; 2 its kind and key; 3 the dashed amber mark in the picture.
- **Caption:** A proposal is dashed: nothing is kept until you approve it.

### 11-your-words.png · Approve

- **From:** still, say · `press: Approve preference` (`*-say-press-approve-preference.png`; the sentence typed, the
  button not yet pressed).
- **Callouts:** 1 COMPOSER · PREFERENCE APPROVAL; 2 your sentence; 3 **Approve preference**.
- **Caption:** Your sentence, word for word, becomes the preference.

### 12-relate-confirms.png · Approve

- **From:** frame, about 1 s after say · `press: Approve preference` in the step log. Crop to the header.
- **Callouts:** arrow to the Relate line: *Relate confirms the write*.
- **Caption:** Relate confirms the write: the store, and what was written.

### 13-memory-workspace-list.png · The memory views

- **From:** still, memory · `Memory scope: Personal` (taken before the switch: the Workspace list after both items
  were kept as personal).
- **Callouts:** 1 Memory scope; 2 Layout: List, Graph, Mixed; 3 a card's kind and scope; 4 the item *For this task
  only*.
- **Caption:** The workspace's memory as a list: each item with its kind, its scope and your words.

### 14-keep-as-personal.png · The memory views

- **From:** still, memory · `press: Keep as a personal rule… (Preference)`.
- **Callouts:** 1 the selected preference; 2 **Keep as a personal rule…**.
- **Caption:** Keep a preference as yours, for every workspace.

### 15-memory-personal.png · The memory views

- **From:** still, memory · `Memory scope: Task` (taken before the switch: the Personal scope).
- **Callouts:** 1 the preference and the practice; 2 the workspace each came from; 3 *overridden here* if shown.
- **Caption:** Your personal memory, in its own Relate store outside the workspace.

### 16-memory-task.png · The memory views

- **From:** still, memory · `Memory scope: Session` (taken before the switch: the Task scope).
- **Callouts:** 1 the task's brief; 2 the item kept for this task.
- **Caption:** The task: its brief, and what was kept for it only.

### 17-memory-session.png · The memory views

- **From:** frame, about 5 s after memory · `Memory scope: Session`.
- **Callouts:** 1 the session chosen; 2 what it received.
- **Caption:** The session: what it received, and what it made.

### 18-memory-graph.png · The memory views

- **From:** still, finale · `Memory as a graph` (taken after the press). If the graph is not fitted, use a frame after
  **Fit graph**.
- **Callouts:** 1 a session; 2 a packet it received; 3 a revision with your words; 4 the legends.
- **Caption:** The same memory as the graph Relate holds.

### 19-memory-mixed.png · The memory views

- **From:** by hand, after the finale: press **Mixed**, select a session node. Not in the take script.
- **Callouts:** 1 the graph; 2 Nodes and Relationships; 3 the selection's details.
- **Caption:** Mixed: the graph beside its records.

### 20-continue-the-open-task.png · Using it

- **From:** still, build · `press: Start Claude Code` (`*-build-press-start-claude-code.png`; the form filled in).
  The Note `the form: Continue the open task` just before it shows the same form before the instruction is typed.
- **Callouts:** 1 Continue, with the open task's name; 2 *Instruction for this session*; 3 the note that the session
  is given what was kept for the task.
- **Caption:** The next session continues the open task.

### 21-four-deliveries.png · Using it

- **From:** still, build · `session 2 at work`.
- **Callouts:** one number on each delivery, named in the band by what it delivered (the rule, the preference, the
  practice, the item for this task). Draw only the deliveries the still shows.
- **Caption:** Coding 2 receives what you said once. Nobody repeated it.

### 22-new-workspace-personal.png · Using it

- **From:** by hand, after the finale: close the app, `pwsh demo/live.ps1` (a new, empty workspace), one session with
  a short brief, then Memory at the Workspace scope. Not in the take script.
- **Callouts:** 1 FROM YOUR PERSONAL MEMORY; 2 the preference; 3 the practice; 4 *sessions given it here*.
- **Caption:** A new workspace. Its first session received your personal items.

### 23-personal-copy.png · Using it

- **From:** by hand, in the same new workspace: select the personal practice.
- **Callouts:** 1 *From your personal memory · kept by you*; 2 GIVEN TO.
- **Caption:** Where the item came from, and to whom it was given.

### 24-settings.png · The Overseer

- **From:** still, grant · `press: Let the Overseer keep sessions going in this workspace` (the slug is cut:
  `*-grant-press-let-the-overseer-keep-sessions-going-in-th.png`; Settings open, before the press).
- **Callouts:** 1 The Overseer; 2 the button; 3 *For every workspace*; 4 Messages per session.
- **Caption:** Give the Overseer permission once, for this workspace.

### 25-permission-given.png · The Overseer

- **From:** still, grant · `close Settings` (taken before Settings closes).
- **Callouts:** 1 *In force · given here · up to 5 messages per session*; 2 **Take back**; 3 the sentence on what it
  never does.
- **Caption:** In force, recorded in the workspace's ledger, and yours to take back.

### 26-header-take-back.png · The Overseer

- **From:** still, build · `press: Start session…` (`*-build-press-start-session.png`). Crop to the header.
- **Callouts:** arrow to the line *Overseer · keeps sessions going in this workspace*; arrow to **Take back**.
- **Caption:** While the permission holds, the header says so.

### 27-stopped-with-steps-open.png · The Overseer

- **From:** still, build · `Session 2 stopped with steps open (True)`.
- **Callouts:** 1 PLAN.md with steps open; 2 the Overseer's draft (the open steps, the questions, the items quoted).
- **Caption:** The session stopped with steps open. The Overseer drafts what you would have typed.
- **Also:** copy the draft's text, word for word, into the guide in place of the template.

### 28-sent-by-itself.png · The Overseer

- **From:** still, build · `the Overseer sent by itself (True)`.
- **Callouts:** 1 *under your workspace permission*; 2 the count; 3 the amber diamond on the lane.
- **Caption:** Sent by itself, under your permission. Nobody pressed anything.

### 29-overseer-in-the-chat.png · The Overseer

- **From:** by hand, between the build and open phases: select Coding 2, the Conversation tab, scroll to the
  Overseer's message. Not in the take script.
- **Callouts:** 1 *Overseer · sent on your behalf · under your workspace permission*; 2 the practices quoted; 3 Claude
  Code's reply on the left.
- **Caption:** In the chat, the Overseer speaks on your side, in violet.

### 30-every-step-ticked.png · The Overseer

- **From:** still, build · `every step ticked (True)`.
- **Callouts:** 1 PLAN.md with every step ticked; 2 the Overseer's diamonds on the lane; 3 the files written.
- **Caption:** Every step ticked. The Overseer kept it going; you did not have to.

### 31-open.png · The Overseer

- **From:** still, open · `press: Open` (index.html selected, before the press).
- **Callouts:** 1 the newest `index.html`; 2 **Open**.
- **Caption:** Open serves the page from this computer only, after checking it matches its recorded version.

### 32-the-page.png · The Overseer

- **From:** by hand: the browser window that Open opened (the take records only the app's window). Leave the address
  bar in: it shows `127.0.0.1`.
- **Callouts:** 1 the ingredients you tick; 2 the recipes you can make.
- **Caption:** What the sessions built, running in your browser on Relate's WebAssembly build.

### 33-session-3-receives.png · The Overseer

- **From:** still, feature · `session 3 at work`.
- **Callouts:** one number on each delivery to Coding 3, as in 21.
- **Caption:** A new feature, told nothing about the practices. Coding 3 receives them.

### 34-the-feature.png · The Overseer

- **From:** by hand: the browser window after feature · `press: Open`.
- **Callouts:** 1 the new list of recipes one ingredient short.
- **Caption:** The new feature, in the page.

### 35-click-inspector.png · Clicking the picture

- **From:** by hand, between phases: the Inspector tab open, click Claude Code's first reply mark on the Timeline.
- **Callouts:** arrow from the clicked mark; box the turn's words in the Inspector; 3 **Open in Conversation**.
- **Caption:** A click shows the item in the Inspector.

### 36-click-conversation.png · Clicking the picture

- **From:** by hand: the Conversation tab open, click the same mark. Take a frame from the recording just after the
  scroll ends, while the row glows.
- **Callouts:** arrow from the clicked mark; box the reached row.
- **Caption:** With the Conversation tab open, the chat scrolls to it.

### 37-go-to-start.png · Replay

- **From:** still, replay · `press: Play recording` (taken after Go to start, before Play).
- **Callouts:** 1 *History · read-only*; 2 the clock at the first moment; 3 **Play recording**.
- **Caption:** The workspace at its first recorded moment.

### 38-replaying.png · Replay

- **From:** frame, about 15 s after replay · `press: Play recording`.
- **Callouts:** 1 the clock moving; 2 a session arriving.
- **Caption:** The run plays back from the ledger.

### 39-starchart-timeline.png · Starchart

- **From:** the same still as 01, with other callouts.
- **Callouts:** one number per mark the still shows, named in the band: session lane, delivery (▽), file (○), check
  (□) if one shows, your sentence (◎), proposal (◇ dashed) if one shows, tool-call bead, Overseer message (◆).
- **Caption:** Starchart on the Timeline: above a session, what it was given; below it, what it made.

### 40-starchart-workspace.png · Starchart

- **From:** by hand, after the feature phase: press **Workspace**. Not in the take script.
- **Callouts:** 1 a session hexagon with CC; 2 the trail; 3 an item above; 4 a delivery line; 5 a file below.
- **Caption:** The Workspace view: sessions on their trail, items above, files below.

### 41-query-05.png · Relate under the hood

- **From:** terminal, after the take, with the app closed:
  `Get-Content -Raw demo/queries/05-what-each-session-received-by-rung.cypher | relate query -d <workspace>\.relate\store --read-only --markdown`.
- **Callouts:** 1 a session; 2 the level (`rung`); 3 the words it received.
- **Caption:** Relate answers: what each session received, and from which level.

## What the take script does not drive

These pictures need a step by hand, or a Note added to the script before the take: 08 and 40 (the Workspace view),
19 (Mixed), 22 and 23 (a second workspace), 29 (the Overseer in the chat), 32 and 34 (the browser), 35 and 36 (the
clicks). Four moments have no still and come from frames: 12, 17, 36 and 38. The terminals (02, 03, 41) are taken
outside the recording.
