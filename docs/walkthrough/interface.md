# The Constellate interface

The desktop app, part by part: what each view, panel and control shows, and what you do with it.
[Walk along with me](README.md) takes you through a real run; this guide is its reference. The marks drawn inside the
views have their own guide, [Starchart](starchart.md).

The labels are the app's own, quoted from its code on `main` (8 December 2026). Where the app cannot observe something
it says *not reported*, and so does this guide. Claude Code is the harness the app drives live today; GitHub Copilot and
Codex are next, and their places in the window (CP and CX) are drawn already. No agent approves anything: the only
control that keeps an item is the composer's button, and only you press it.

## The window

One window holds everything. The header runs across the top, the left rail picks the view, the view fills the middle
with the clock at its foot, and the side panel on the right shows what you select. One selection and one clock hold
across all of them: select a mark anywhere and the side panel shows it; move the clock and every view shows that moment.

![The whole window during the 7 December run, with nine numbered callouts: the left rail, the header, the view's title and controls, the Overseer's permission, the Timeline, its key, the side panel, the message box and the clock](images/v-window.png)

| # | Part | Where it is explained |
|---|---|---|
| 1 | The left rail: the four views, and Settings | [The left rail](#the-left-rail) |
| 2 | The header: the harnesses, Mind host → Relate, usage, Live | [The header](#the-header) |
| 3 | The view's title, what it shows, and its controls | [Under each view's title](#under-each-views-title) |
| 4 | The Overseer's permission in this workspace, with **Take back** | [Under each view's title](#under-each-views-title), [Settings](#settings) |
| 5 | The view, here the Timeline | [Presence](#presence), [Workspace](#workspace), [Timeline](#timeline), [Memory](#memory) |
| 6 | The Timeline's own key | [Timeline](#timeline) |
| 7 | The side panel: Inspector, Conversation, Memory | [The side panel](#the-side-panel) |
| 8 | The panel's foot: the composer, or here the message box | [The composer](#the-composer), [Conversation](#conversation) |
| 9 | The clock and replay | [The foot of the window](#the-foot-of-the-window) |

Beyond the window: [Forms and dialogs](#forms-and-dialogs), [Open](#open-the-page-the-agents-built),
[States](#states) and [Keys](#keys).

The window opens at 1440 × 900 and can be made no smaller than 1100 × 760. It remembers its place and size. Its title
names the workspace and whether you follow live work or a replay, for example *Constellate — what-can-i-cook · connected
ledger live*.

## The header

The header tells you where you are, whether your work reached Relate, and whether you are looking at now or at a
recorded moment.

### Where you are

<img src="images/legend/hdr-crumb.png" alt="The app's mark, then Constellate, take-8dec-b, Coding session">

The app's mark, then **Constellate › workspace › …**: the workspace, then *Coding session* in a live workspace, a task,
or *Tasks* / *Archive* in the Workspace view. On Presence it reads **Constellate › Known in this window**, with no
workspace.

### Mind host and Relate

| Part | What it is | What you do |
|---|---|---|
| **CX**, **CC**, **CP** | Codex, Claude Code and GitHub Copilot, each a two-letter mark in its colour (green, orange, blue), joined by a line to the mind host. A key to the harness colours: drawn the same whether a harness works or not | Point at one for its name |
| The app's mark and **Mind host** | The part of Constellate that serves the sessions their four tools and is the only writer of the ledger | Nothing: every write goes through it |
| The arrow into the Relate mark, **Relate**, *Shared memory* | The store behind everything the app keeps | Point at the strip, click it or press Enter on it (anywhere on the strip) to open **WRITES RELATE REPORTED · LAST 20 · NEWEST REPORT FIRST** |
| The write line, beside the mark | Which store was written (*workspace ledger*, *your personal store* or *shared mind*) and what, for example *Relate · workspace ledger · session Coding 1 · an observation kept without rule facts*. *· replayed* when the write is replayed, *· filed late* when it arrived after later ones | Read it; it goes after about three seconds |

Each row of the list is one write: a dot in the colour of who caused it, its time in UTC and its words. Selecting a row
selects that write's node on this view (*Selecting starts nothing and approves nothing.*); on the Memory view only a
rule's write selects, and elsewhere the list says *Not on this view:*. With no write yet it says *No write has been
reported since this window opened.* A ledger write shows when its event was observed; a write to the shared mind or the
personal store, when this window saw its store report it.

Each write also pulses along the arrow into Relate, unless **Less motion** is on; [Starchart](starchart.md#the-header)
shows the pulse.

### The harness filter

**Harness**, **All** and a button for each harness narrow every view to one harness's activity; choose it again for
all. An item you selected outside the filter is noted (*Selected evidence is outside the Claude Code filter.*). The
filter appears only once more than one harness has worked in the workspace, so it does not show in the Claude Code runs
pictured here.

### The usage chip

<img src="images/legend/hdr-usage.png" alt="CC, not reported, with a dashed meter">

**CC · not reported** and a dashed meter: what the harness's account reports of its usage. Select it and the side panel
shows **ACCOUNT ALLOWANCE**: a harness picker, **Refresh account allowance**, the usage windows Claude Code reports
(*5 hours*, *7 days*…) each with its meter and reset, **RESETS YOU HOLD**, and **Source details**.

The chip says its state in words: *not reported*, *reading…*, *read interrupted*, *configuration needed*, *account
figures unavailable*, *read expired*, or *account 42% used · reset reported*. A reading older than five minutes is not
shown as current. It reads your default signed-in account, and the app says that its match to the coding account is
unverified. In replay the chip gives way to the names of the harnesses that ran, for example *CC  Claude Code*, and at
Full detail *· usage not reported*.

### Live and replay

| | Label | Means |
|---|---|---|
| <img src="images/legend/hdr-live.png" alt="A white dot and Live"> | **● Live** | The window follows live work |
| <img src="images/legend/hdr-replay.png" alt="Replay, connected, with a clock sign"> | **◷ Replay · connected** | A recorded moment, read-only, while the workspace stays connected |
| | **◷ Replay** | A recording with no live connection |
| | **○ Connection unavailable** | The live ledger cannot be read; actions are off and drafts are kept |

At the right end are the window's own buttons: minimise, maximise, close. Closing the window stops the `relate serve`
the app started for the workspace.

## The left rail

Pick a view by the question you want answered.

| Button | Key | The question it answers |
|---|---|---|
| <img src="images/legend/rail-presence.png" alt="▦ Presence"> | Ctrl+1 | **▦ Presence**: which harnesses can I use, and what do their accounts report? |
| <img src="images/legend/rail-workspace.png" alt="⬡ Workspace"> | Ctrl+2 | **⬡ Workspace**: who is doing what, on which task? |
| <img src="images/legend/rail-timeline.png" alt="☰ Timeline, shaded as the view you are on"> | Ctrl+3 | **☰ Timeline**: how did each session go, and what did it have before it wrote? |
| <img src="images/legend/rail-memory.png" alt="◇ Memory"> | Ctrl+4 | **◇ Memory**: what is kept, at which level, and who received it? |
| <img src="images/legend/rail-settings.png" alt="⚙ Settings"> | Ctrl+, | **⚙ Settings**, over the side panel: how should the Overseer, sessions, display and log behave? |
| <img src="images/legend/rail-collapse.png" alt="The chevron at the top of the rail"> | | The chevron folds the rail to its icons, or brings the names back (*Collapse navigation*, *Expand navigation*) |

The shaded button is the view you are on. On a Mac the keys use ⌘ instead of Ctrl. Pointing at a button shows its
name, its key and one line on what it is for.

## Under each view's title

Each view has a small label (for example **TIMELINE · CONNECTED LEDGER**), a title, a line under it, and a source line
(for example *Source: Observed · connected ledger*, and *Some captured events do not establish rule facts.*). Under
them sit the view's controls.

| Control | What it does |
|---|---|
| **Latest observed ledger** / *History · earlier recorded moment · read-only* / *History · latest recorded moment · read-only*<br><img src="images/legend/bar-history.png" width="360" alt="History, earlier recorded moment, read-only"> | Says where the clock stands: at the live moment or at a recorded one |
| **Essential** / **Full detail**, **Less motion**<br><img src="images/legend/bar-detail.png" width="360" alt="Essential, Full detail, and Less motion"> | The detail level. Essential keeps warnings, exact words and approval controls; Full detail adds identifiers, audit notes and the limits of what the record proves. Every event is kept either way. **Less motion** makes marks appear without moving ([Starchart, motion](starchart.md#motion)). Both are saved, as in Settings |
| **Start session…** | Opens [Start a session](#start-a-session), on the Workspace and Timeline views. Greyed while a turn runs, with the reason beside it, for example *Coding 1 is working; you can start another session when its turn ends.* |
| **Review hand-over** | Opens [Hand over](#hand-over). Nothing starts from it without a further press |
| **Overseer · keeps sessions going in this workspace · given here ·** **Take back**<br><img src="images/legend/bar-overseer.png" width="414" alt="Overseer, keeps sessions going in this workspace, given here, and Take back"> | Shows the Overseer's permission while it is in force here, *given here* or *from your general settings*. **Take back** ends it. Pointing at it says what it sends, when it stops to ask you, and when the permission was recorded |
| *Claude Code process exited. The chat is kept.* and similar | The last session start's outcome; see [States](#states) |

![The Timeline while Coding 1 works: Start session… greyed with the reason beside it, Coding 1's lane with tool calls, the Relate line in the header, and the Inspector on the session with Interrupt turn](images/interface/session-working.png)

*Coding 1 at work, 8 December, 10:48:52 UTC: **Start session…** is greyed with the reason beside it, and the Inspector
offers **Interrupt turn**. The banner at the foot names a proposal that already waits.*

## Presence

Presence shows which harnesses you can use, what their accounts report, and which workspace this window is on. Its title
is **Known in this window**; the line under it, *3 supported harness readers · 1 loaded workspace · current activity not
reported*. It claims nothing it cannot observe.

| Part | What it shows | What you do |
|---|---|---|
| **HARNESSES · SUPPORTED READERS** | One card each for GitHub Copilot, Claude Code and Codex: its name, how it is configured (*Coding configured* or *Coding attachment not reported*), its sessions (*3 observed starts · 2 ended · 1 end not reported*), its account state and meter, its usage windows and resets where read (Copilot has *No reset balance for Copilot.*) | **Open harness details** shows that harness's account in the side panel |
| **WORKSPACE · THIS WINDOW** | One row: the workspace and its task, its harnesses, its sessions, *N proposals · N file edits to review*, and *Used here today: not reported* | **Open workspace** goes to its Workspace view at the same clock and selection; **Workspaces…** (Ctrl+Shift+O) switches to another open workspace or opens another Git folder |
| The foot | *Last projected event:* a time, the source and *through event N*; *Account allowance belongs to its harness; workspace usage and current activity are not reported.* | Read it |

The side panel says **PRESENCE · READ-ONLY**, and the composer *Presence is read-only. Open the workspace to answer.*

## Workspace

The Workspace view shows who is doing what, on which task. **Activity**, **Tasks** and **Archive** under its title
choose its mode; once a task exists the view opens on **Tasks**.

<img src="images/legend/ws-modes.png" alt="Activity, Tasks and Archive">

### Tasks and Archive

| Label | What it shows | What you do |
|---|---|---|
| **Active tasks** (Tasks) | One row for each open task: its brief and its state, *Open task* or *Finished* and a time | Select a row: the side panel shows the task and its work |
| **Archived tasks** (Archive) | The tasks you archived, each with *Archived* and a time | Select one to read its saved outcome and evidence, read-only (the composer says *Archived task evidence is read-only.*) |
| *No active tasks at this time.* / *No archived tasks at this time.* | The empty states | |

![The top of the Workspace view: Activity, Tasks and Archive, and the one open task](images/v-workspace.png)

*Tasks, with the one open task of the 7 December run.*

### Activity: the canvas

<img align="right" width="360" src="images/starchart/workspace-proposal-waits.png" alt="The canvas of the recorded checkpoint story: R1 and the proposal R2 above, three session hexagons on the trail, their files and a failed check below">

The sessions on one line, the trail, in the order they started: each a hexagon in its harness's colour, with its role,
its harness and *Started* a time under it, and below it the files it wrote and their checks. The line under the canvas
reads *Above: what a session was given. Below: what it made.* Click any mark to select it. With nothing at the clock,
the canvas says *No rule or session observations at this clock position.*

In a workspace of your own this version draws the sessions, their files and their checks here; the rule above the
trail, with its delivery lines, is drawn only for the checkpoint demo's rule. The picture is that demo's recorded story,
replayed. [Starchart](starchart.md#the-workspace-canvas) names each mark on it.

<br clear="right">

### Show summary

**Show summary** replaces the canvas with three cards, **1 What happened**, **2 What changed** and **3 What next**: the
latest check, the current rule and who received an earlier one, and the next step with a button for it. **Show the
graph** brings the canvas back. The cards are written for the checkpoint demo's rule; in a workspace of your own they
have little to say.

### A new workspace and the Checkpoint demo

![A new workspace, as the window first opens on it: the left rail, the header, the Workspace view with its Checkpoint demo card, the empty side panel, and the clock reading not reported](images/interface/fresh-workspace.png)

*A new workspace on 8 December: nothing is recorded yet, so the clock reads* not reported *and the Inspector says*
Select a rule, session, file or check.

A workspace with nothing recorded yet, apart from the copies of your personal items, opens on one card, **Checkpoint
demo**: *Try the importer recovery example to see a shared rule, coding sessions and their recorded checks.* **Start
checkpoint task** starts the fixed example: Claude Code writes an importer and a control file and stops for your review,
and the Inspector's **CHECKPOINT TASK** section offers each next step in turn, from **Review immutable files** to
**Inspect recorded result**. Once it has run here, three buttons beside the clock jump to its moments: **1 Proposal
waits**, **2 Rule changed**, **3 Fix passes**. [Get started, step 3](../setup-windows.md#step-3-live-with-one-line)
clicks through it.

You do not need the demo: **Start session…** starts your own work, and the card goes once anything is recorded. Until
then the line under the title says *No sessions yet · Start a session to begin.*

## Timeline

The Timeline shows how each session went and what it had before it wrote. Time runs left to right, with the axis on top
in UTC. The lanes: **You** (your briefs and sentences), the words of each author (*Author: claude-code*), one lane for
each item (its key, with a bar from its approval), and one lane for each session (its role, its harness, and *end not
reported* while its end is not recorded). [Starchart](starchart.md#the-timeline) names every mark on them.

| Label | What it is | What you do |
|---|---|---|
| *1 session · 0 recorded deliveries · UTC* | The count line: how many sessions and deliveries are drawn | Read it |
| **Only replaced deliveries** | A filter: keeps only deliveries of a revision that was later replaced, to show who worked from an older rule | Tick it |
| **All deliveries** (**Harness deliveries** under a filter) | Clears the selection; the side panel lists **RECORDED DELIVERIES**, each with its time, session and kind | Press it |
| The key, at the foot | The Timeline's own legend to its marks, in the app's words | Read it |
| *Marks use recorded observation times. Missing ends stay open; recording gaps are not filled.* | The timing note: nothing is drawn where nothing was recorded | Read it |

With nothing recorded the Timeline says *No applied observations at this clock position.* With the focus on the lanes,
Up and Down choose a mark and Enter opens it.

![The Timeline after Coding 1 stopped: its dashed lane, four dashed proposals, PLAN.md, and the Inspector on the session with its plan](images/interface/session-stopped.png)

*Coding 1 has stopped, 8 December, 10:49:00 UTC: the four dashed amber diamonds are its proposals and the ring is
`PLAN.md`. **Interrupt turn** is gone from the Inspector, and **PLAN · PLAN.md** shows the plan.*

## Memory

Memory shows what is kept, at which level, who received it, and where it came from. The title is **Shared rules and
revision history** (**Your personal rules** at the Personal scope); the line under it, *Rules and their recorded
history.* Two choices sit on top: the scope and the layout.

![The Memory view's controls: Memory scope, then List, Graph or Mixed, and the graph's tools](images/v-memory.png)

![Memory at the Workspace scope as a list: four items, each with its kind, scope and words; Show replaced, Pin rule and Keep as a personal rule…; the dialog Keep as a personal rule over it](images/interface/memory-list-keep-personal.png)

*The Workspace scope after four approvals, 8 December, 10:51:26 UTC: a preference, a project rule, an item kept for
this task, and a practice, each approved by you and proposed by Coding 1. The dialog **Keep as a personal rule** is open
on the practice.*

### Memory scope

| Choice | What it shows |
|---|---|
| **Workspace** | Every item of the workspace: its kind (*Rule*, *Preference*, *Practice*), its scope (*Workspace · shared through .mind/*, or *Task · kept for "…" only*), its key, who approved and proposed it, your words, and *N sessions · check not reported · since* a time. Under **FROM YOUR PERSONAL MEMORY · N · READ-ONLY COPIES, NEVER WRITTEN TO .mind/** are the items this workspace was given from your personal memory, with how many sessions here received each; one the workspace overrides says *Overridden by the workspace's* key *· not given here* |
| **Task** | A second list chooses the task. Shows **Task brief**, **Show in Timeline**, **Kept for this task · N** (or *No item is kept for this task.*), and the rule revisions in recorded packets |
| **Session** | A second list chooses the session. Shows what it received, packet by packet, and what it made |
| **Personal** | Your home store, outside every workspace: *Personal mind · 2 personal rules with 2 instances, and N workspaces seen, in the home store at ~\.constellate\home*, each personal rule with where it came from, where it was given, and **Remove…**; **Read again** reads the home store again |

An empty scope says *No graph observations in this scope at the selected clock and harness filter.* or *Choose a
recorded task to see its rule delivery records.*

### List, Graph and Mixed

| Layout | What it shows | What you do |
|---|---|---|
| **List** | The items as cards, as above | Select a card: the side panel shows it |
| **Graph** | The memory as the graph Relate holds: the workspace, its tasks, items and revisions, sessions and their harness, packets, your words, files and checks | **−**, **+** and **Fit graph** move around; **Find selection** brings the selected node into view; click a node for its card (**Close** closes it); **Node legend** and **Relationship legend** at the foot name each kind |
| **Mixed** | The graph on the left, its records on the right: **Nodes** or **Relationships**, and the selected one's details under **Selection** | Choose a record or a node |

[Starchart](starchart.md#the-memory-graph) names every node and relationship. A larger node has more recorded
relationships.

### Rules and Records

In the List layout, **Records** switches from the items to the graph's records as a list; **Rules** switches back. The
choice is saved (Settings, **Memory list shows**). **Show replaced** keeps replaced revisions in the list.

### Acting on an item

| Label | Where | What it does |
|---|---|---|
| **Keep as a personal rule…** | Workspace scope, with an item you approved in your own words selected | Opens [Keep as a personal rule](#keep-as-a-personal-rule) |
| **Pin rule** / **Remove pin** | Workspace scope, with a revision selected | Keeps that revision in the working store. On the Workspace canvas a pinned rule carries two rings; the checkpoint demo's rule is the only one the canvas draws |
| **Give to session…** | The Inspector on an approved item | Opens [Give to session](#give-to-session) |
| **Propose retraction…** | The Inspector on an approved item | Opens a form for your reason; a retraction goes to `.mind/` for review, and its later steps (**Review retraction…**, **Verify merged pull request…**) appear as it goes |
| **Remove…** | Personal scope | Removes a personal rule from your home store, after you confirm |

### Ask the mind

At the foot of the Memory view: a box, *Ask the mind · recorded workspace turns*, with **Ask** and **Retry indexing**. It
searches the recorded turns of this workspace and lists what matched. The line under it says its state: *Search is off
for this workspace.*, *Search is off or unavailable in this connection.*, *Searching recorded turns…*, *No recorded
turns matched this question.* In the runs pictured, search was off.

## Settings

<img align="right" width="300" src="images/v-settings.png" alt="Settings, Display and Diagnostics: Detail level, Less motion, Write a run log, Open the log folder, Copy a run summary">

Open it with **⚙ Settings** in the left rail or Ctrl+, (⌘, on a Mac); **Close** or Escape closes it. It opens over the
side panel. **Find a setting** narrows the list; **Defaults** forgets every saved choice.

Your choices are saved on this machine, and the panel says where (*Saved in* and the file). An environment variable
still wins, and the setting then says *set by* and its name. Each setting says when it applies (*Applies: at once.*,
*for the next session that starts.*).

[Walk along with me, part 4](README.md#4-settings-and-configuration) lists every setting with its default, range and
variable.

<br clear="right">

| Section | Controls | What it is for |
|---|---|---|
| **The Overseer** | **In this workspace**: the permission's state, **Let the Overseer keep sessions going in this workspace** and **Take back**. **For every workspace: let the Overseer keep sessions going**, a switch | Whether the Overseer may send your follow-ups by itself, and where. How it behaves: [part 11](README.md#give-it-permission-once-for-the-workspace) |
| **Sessions** | **Stop an idle session after (minutes)**, **Longest a session runs (minutes)** | How long a Claude Code process the app started may stay up ([States](#states)) |
| **Display** | **Detail level**, **Less motion**, **Memory list shows** | How much you see, and how much moves |
| **Diagnostics** | **Write a run log**, *This run's log:* and its folder, **Open the log folder**, **Copy a run summary** | What happened in this run, for a bug report |

A permission in a workspace is not a saved choice: it is an event in that workspace's ledger, in Relate. The Overseer
never approves an item, never answers a permission prompt and never writes to a session Constellate did not start.

Settings has no sign-in check: the app starts Claude Code with your own sign-in
([part 1](README.md#claude-code-signed-in)). If Claude Code cannot start, the session's start says so
([States](#states)).

## The side panel

<img src="images/legend/panel-tabs.png" alt="Inspector, Conversation and Memory tabs">

Three tabs, **Inspector**, **Conversation** and **Memory**, over what you select. The chevron at its top right folds it
away (*Collapse contextual panel*) and opens it again; the grip on its left edge widens or narrows it (with the focus on
it, Left and Right). The panel opens by itself when you select something.

### Inspector

The Inspector says what the selection is and where it came from. At the top, in a framed box, is the
selection's lead: what it is and its state at the clock (for example *Rule at the selected time · also latest in the
loaded record.*). Below are its recorded facts. Every fact that was not recorded says *not reported*. Linked items are
buttons: press one to select it. At **Full detail** each section adds identifiers and caveats.

#### With nothing selected

On the Workspace view: *Select a rule, session, file or check.* On the Timeline: **RECORDED DELIVERIES**, *Each delivery
records host-side issuance, not acknowledgement or model use.*, and one line for each delivery, or *Delivery not
reported at this clock position.*

#### On a session

<img align="right" width="280" src="images/v-inspector.png" alt="The Inspector on session Coding 1, with numbered callouts: its name, Open in Conversation, its task brief, its commands, Given and Produced, Running with, Recorded turns and the composer">

- The title: its role, for example **Coding 1**, its harness and *Started* a time. **Open in Conversation** opens its
  chat.
- **TASK BRIEF**: the brief, word for word.
- **INSTRUCTION FOR THIS SESSION**, for a session that continued a task: your instruction, and *Continues this task.
  Recorded* a time.
- The process line: *Process exit not reported*, or how it ended.
- **SESSION COMMANDS**: each command sent to it, yours or the Overseer's, with what was recorded of it (*Claude
  acknowledged the follow-up*, *Claude reported a successful turn*). **Interrupt turn** while a turn runs, **End
  Session**, **Finish Task…**, **Explore task in Memory**.
- **SAVED CHAT**, for a session started with *Keep this chat*: *This chat was started so that Claude Code keeps its own
  context for it on this machine. Its Claude Code is not running now.* **Resume session** starts Claude Code again on
  that chat.
- **PLAN · PLAN.md**: the latest recorded `PLAN.md`, who wrote it and when, **Open the recorded PLAN.md**, and each step
  as `[x]` or `[ ]` with the version its tick first appeared in. *A tick is what a session wrote in PLAN.md. Constellate
  shows the recorded version it first appeared in; it does not check the work.*
- **OVERSEER · PLAN**, when the session stopped with steps open: *The session stopped with plan steps open*, and the
  Overseer's drafted follow-up, word for word (its controls are below).
- **OVERSEER**, when something waits on you: *Human review pending*, *Inspect the recorded proposal and its supporting
  evidence.*, and **Inspect recorded proposal**.
- *Worktree, folder and branch: not reported.*, or where it ran, when observed.
- **GIVEN**, each delivery it received with its kind (*Delivery · tool returned*), and **PRODUCED**, each file version
  it wrote. Select one.
- **RUNNING WITH**: *Model ·* the model *· reported at startup*, then *Context*, *Effort* and *Mode*, each *not
  reported* when nothing was reported. *Session settings are read-only here.*
- *Transcript: not reported.*, and **RECORDED TURNS**.

<br clear="right">

Under **OVERSEER · PLAN**:

- **Send** sends the draft once.
- **Keep going until every step is ticked** sends the next draft after each stop, with no limit on messages.
- It stops and asks you, with **Continue** or **Take over**, when three follow-ups in a row bring no new tick, and after
  every ten.
- **Revoke permission** ends a session's **Keep going**. Under a workspace permission the card offers **Stop for this
  session** instead; with no permission, **Let the Overseer keep sessions going in this workspace**.
- The section ends: *Overseer asks. It does not grade the code, approve a rule or tick a step.*

#### On a proposal

<img align="right" width="380" src="images/10-proposal-dashed.png" alt="The Inspector on the proposal task-html-plain-js-no-build: not approved, basis agent-inferred, nothing kept until you approve it, and From Relate">

The heading, **◇ RULE ·** and the key (or **PREFERENCE**, **PRACTICE**); the proposed words; *Agent proposal · not the
current rule* (or *Preference proposal · kept only when you approve it*); its scope; *Proposed by Session · Coding 1.
Nothing is kept for this key until you approve it.* (or *The existing rule remains in place.*); *Proposal time:* a time
*. Duration: not reported.*; its evidence, if any; and *Only your explicit approval in an eligible live workspace can
save the exact sentence as a rule.* Then **RECEIVED AN EARLIER REVISION · N** and **FROM RELATE** (below). At the foot,
the [composer](#the-composer) is ready for your sentence.

<br clear="right">

#### On an approved item

The words; *Rule at the selected time*; its basis, for example *Approved by you · proposed by Coding 1 · 10:50 UTC*; its
scope; **The approved sentence** (selects your words); **Give to session…**; **Propose retraction…**; **Proposed by
Session · Coding 1**. Then:

| Section | What it shows |
|---|---|
| **RECEIVED AN EARLIER REVISION · N** | Each session that received an earlier revision of this key, and the files it wrote while holding it |
| **FROM RELATE** | **Show the Cypher** shows the statement Relate runs and its **PARAMETERS**; **Run on the store** runs it and shows its rows, how long it took, and whether they agree with the drawing. It runs at the record's last position only |
| **GIVEN THE CURRENT REVISION** | Each session given this revision, with its kind |
| **OBSERVATION** | Where the record comes from, for example *Connected ledger · Observed* |

#### On a file

**RECORDED SOURCE**, the file's recorded text; **Open** (see [Open](#open-the-page-the-agents-built), which has its
picture); **Produced by Session · Coding 3**; **BEHAVIOUR CHECK ·** the file, for example *Rule issued before this file
was written: passed · rule-built-with-relate*, with *Issued before the write is not proof that the model read the rule
or used it.*; **Verify checkout file against this version**, which compares the file on disk with its recorded digest
and records the result; and *Observed in commit: not reported* or the commits it was observed in. The behaviour check is
worked out from the ledger's order; it is not a test result.

#### On a check

**✓ Passed** or **× Failed**, with its row count or *row count not reported*; **RECORDED PATH TO** your sentence, each
step from the check back to the words, as buttons; your sentence in a box; *This path shows recorded associations and
issuance, not model causality.*; **FROM RELATE**; and the behaviour check of the checked file. A file digest check, the
one **Verify checkout file against this version** records, shows when it was measured and both digests.

#### On a delivery

**Delivery**, its kind and time (*tool returned ·* a time), **Given to Coding 2**, each revision it carried, and either
*Claude acknowledged these exact words. Model use is unreported.* or *The host recorded issuing this packet.
Acknowledgement and model use are unreported.*

#### On your words

Titled **Your sentence** (or **The approved sentence** when you approved a session's words as written), then *Author:
you*, the words, and their time. Words a session said are titled **Recorded words** and show their author, for example
*Author: claude-code*.

#### On a task request

**Task request**, *Recorded* a time, the brief, the sessions of the task, and **Explore task in Memory**.

### The composer

<img align="right" width="333" src="images/11-your-words.png" alt="The composer: its title, a sentence typed in the box, and the button Approve rule for this task">

The composer is how you keep something, in your own words. It sits at the foot of the Inspector and Memory tabs. Its
title names what you approve: **COMPOSER · RULE APPROVAL**, **… PREFERENCE APPROVAL**, **… PRACTICE APPROVAL**, and **…
FOR THIS TASK** for an item kept for one task. The box says *Your sentence becomes the rule, word for word*. The button
names the act: **Approve rule**, **Approve preference**, **Approve practice**, **Approve rule for this task**.

The line under the box says what is possible now: *Select a pending proposal to answer.*, *Saving your exact
sentence…*, *Your exact sentence was saved.* The round mark beside the button is a microphone, greyed: *Not available in
this version: type your sentence.*

Your sentence becomes the item as you typed it, not the session's words. No agent and no model can approve; the
sessions have no tool that does.

<br clear="right">

Where you cannot approve, the title says why:

| Title | When |
|---|---|
| **COMPOSER · REPLAY** | At a recorded moment: *Replay is read-only* |
| **COMPOSER · PRESENCE · READ-ONLY** | On Presence |
| **COMPOSER · ARCHIVE** | On an archived task |
| **CHECKPOINT HISTORY · REVIEW ONLY** | On a checkpoint demo run that cannot continue in this app instance |
| **FILE EDIT · REVIEW ONLY** | On an edited shared file you may not answer |
| **COMPOSER · ACKNOWLEDGEMENT RETRY**, with **Retry** | When an approval's acknowledgement was not confirmed: keep the sentence unchanged to retry it |

### Conversation

<img align="right" width="280" src="../images/app/overseer-follow-up-9dec.png" alt="The chat: Claude Code's report with node --test 18 passed, then the Overseer's violet message under the workspace permission, message 1 for this session, then the session's tool calls one per line, then Claude Code's answer">

The chat of one session, in order. Its label names it: *Claude Code · Coding 1 ·* its start. **Switch session…** chooses
another; with none yet it says **Choose a session** and *Sessions appear here when they start or when you load a
recording.* The rows:

- **Task brief** and **You · instruction for this session**: yours, on the right, green.
- **Claude Code**: what the session said at the end of a turn, on the left, blue, with a stripe in the harness's
  colour. **Claude Code · while working** is what it said while it worked, smaller and quieter.
- **Overseer · sent on your behalf ·** the permission and its count, for example *under your workspace permission ·
  message 1 for this session*: a follow-up the Overseer sent, on the right in violet with a dashed violet line, and what
  was recorded of it (*Delivered · reply pending*, *Requested · delivery unconfirmed*).
- **Overseer · suggested reply · not sent yet**, in violet: a draft only. **Use suggestion** (or **Replace draft with
  suggestion**) puts it in the box; **Review Overseer permissions in Inspector**.
- A tool call, one line: its name (for example *list_decisions*), when it was called and when it returned. Never its
  arguments or output.
- A check, one line.

A right click on a bubble offers **Copy text**: its recorded words, unchanged. In replay the chat says *Read-only at this
point in history.* A click on a mark in any view moves the chat to where it begins, with an eased scroll and a short
glow (with Less motion, a jump). If the mark has no row here: *No row in this chat for* the item *; it is in the
Inspector*.

The picture is from 9 December, on the build that ships: the session had stopped with step 10 of its plan open, and
after the Overseer's message it finished the plan and reported 19 tests passed, 0 failed.

<br clear="right">

<img align="right" width="280" src="images/v-conversation.png" alt="The foot of the Conversation tab: Claude Code's words, the box Message this session, Ready, and Send">

**The message box**, at the foot: *Message this session*, with **Send**. The line beside it says *Ready* when the
session can take a message, *Waiting for Claude* while a turn runs.

For a session whose Claude Code has stopped, the button becomes **Resume and send** (a kept chat: Claude Code starts
again on it and takes your message) or **Start session and send** (a new session on the same task, with your message as
its instruction). A message that could not be sent stays in the box, and the line says why, for example *Another Claude
Code session is open here. Your message stays in the box until it ends.*

**Keep going** is the Overseer's: it is on the session's Inspector, in [**OVERSEER · PLAN**](#on-a-session).

<br clear="right">

### The Memory tab

The items linked to what you select, at the clock: **LINKED RULES** (or **WORKSPACE RULES** with nothing selected), each
with its state, *Current at this clock*, *Pending proposal*, *Earlier revision* or *Retracted for future delivery*; and
**RECORDED TURNS**. **Open Memory Navigator** opens the Memory view.

## The foot of the window

![The strip under the view during replay: the clock, the scrubber, Go to start, Play recording, Go to end, and Live](images/v-replay.png)

### The clock and the scrubber

The clock (*20:23:21 UTC*) is the moment every view shows, in UTC; *not reported* before anything is recorded. The
scrubber is the record from its first event to its last: drag it to any recorded moment. Moving it leaves live work;
every view, and the composer, become read-only.

### Go to start, Play recording, Go to end

These sit under the scrubber on the Workspace and Timeline views. **Go to start** takes the workspace to its first
recorded moment. **Play recording** plays the ledger back (**Pause recording** while it plays): sessions arriving,
items proposed and approved, files written, and Relate's line naming each write as it is replayed. **Go to end** goes
to the last.

Greyed, each says why on hover: *Following live work: this is already the latest moment.*, *Already at the start of the
recording.*, *Nothing to replay: no events are recorded yet.*, *Replay works in the Workspace and Timeline views.* Play
from the Workspace view switches it to Activity. In replay, Space plays or pauses, Home goes to the start, End returns
to Live; while you follow live work those keys do nothing.

In replay you can select, read, play and seek. The composer (*COMPOSER · REPLAY*), the message box and every act (start,
end, finish, give, keep, retract, permission) are read-only. The header says **◷ Replay · connected**, and the line under
the title *History · earlier recorded moment · read-only*.

![After Go to start: History, earlier recorded moment, read-only; the clock at not reported; Play recording; Live; Replay, connected in the header](images/37-go-to-start.png)

*After **Go to start** in the 7 December run: the first recorded moment, read-only.*

### Live and Latest

| | Label | When |
|---|---|---|
| <img src="images/legend/rp-latest.png" alt="Latest, greyed"> | **Latest**, greyed | You follow live work: already the latest moment |
| <img src="images/legend/rp-live.png" alt="Live"> | **Live** | Connected and moved back in time: returns to live work (End) |
| | **Latest** | A recording with no live connection: goes to its last moment |
| | **Return to latest**, **Latest recorded** | A checkpoint demo run kept as history: at an earlier moment, or at its last |

The three moment buttons of the checkpoint demo (**1 Proposal waits**, **2 Rule changed**, **3 Fix passes**) stand
beside it only where that demo ran.

### The banner

A strip at the foot of the view, there only while something waits. **Inspect pending input**, at its right, selects what
waits and opens the Inspector on it.

<img src="images/legend/tl-waiting.png" alt="Waiting on your explicit answer, task-html-plain-js-no-build">

| Banner | When |
|---|---|
| **◇ Waiting on your explicit answer ·** kind and key | A proposal you can answer now |
| **◇ Proposal recorded · select to review ·** key | A proposal whose checks have not finished |
| **◇ Recorded proposal · read-only ·** key | In replay |
| **○ File edit · inspect source and permission checks ·** key | An edited shared file |

## Forms and dialogs

### Start a session

**Start session…** opens it, to say what the next Claude Code session should do. Its title names the harness and the
workspace (*Claude Code · what-can-i-cook*) and the checkout folder.

![The form Start a session, filled in: New task, Sonnet, Keep this chat ticked with its note, and the task brief](images/interface/start-a-session.png)

*The form for the first session on 8 December: no open task yet, so **New task**; Sonnet; **Keep this chat** ticked;
the brief typed.*

| Control | What it is | What you do |
|---|---|---|
| **Where the session goes**: **Continue:** the open task's brief | Puts the session on the open task: the task's brief stays as written, and *This session is told your instruction and is given what was kept for this task.* | Choose it to continue. *Continue: no open task* is greyed when there is none |
| **New task** | *A new task, with this brief. What was kept for another task does not reach it.* | Choose it to start a task |
| **Model** | **Sonnet** or **Haiku** (*Configured Bitdeer model* on that route) | Choose |
| **Review shared rules only** | *Claude can look up shared rules by key. File tools are disabled.* | Tick it for a session that only reads |
| **Keep this chat so it can be continued after a restart** | Claude Code keeps the chat on this computer; Constellate keeps its session id in its private run folder, *not in the repository, the ledger or .mind* | Tick it to resume the chat later (**Resume session**) |
| **Task brief** / **Instruction for this session** | What the session is to do (*Describe the work for this checkout*) | Type it |
| **Start Claude Code** | Saves the brief and starts Claude Code | Press it. Greyed until the box holds text |
| **Cancel** | Closes the form; a brief whose session did not start is kept | |

An amber line above the buttons says what starting does, *Starting this ends Coding 1's idle Claude Code*, or why it
cannot start now. One session Constellate started runs at a time.

### Keep as a personal rule

From Memory, Workspace scope, **Keep as a personal rule…** on an item you approved. The dialog shows the key and your
exact words, and says *It will be kept in the home store at ~\.constellate\home. The home store is outside this
workspace's repository. Keeping these words changes nothing in the workspace.* Every workspace you open live then gets a
read-only copy, never written to `.mind/`. **Keep these words** keeps them; **Cancel** does not. The picture under
[Memory](#memory) shows the dialog.

### Give to session

From the Inspector on an approved item, **Give to session…**. The dialog shows the exact words and the session that
will receive them (*… · Claude Code · …*), and says *This sends these exact words as a new turn.* **Give these words**
sends them, recorded as a delivery *sent by you*; **Cancel** does not.

### Finish Task

From a session's Inspector, **Finish Task…**. The form **Finish Task** has an **Outcome** box (*Describe the outcome*)
and **Attach evidence from this task**: the task's sessions, files and checks, to tick. **Finish Task** records the
outcome; the task then shows **TASK OUTCOME**, *Finished* and a time, and **Archive Task** (*Archive becomes available
after the linked sessions have a recorded exit.*). An archived task offers **Restore Task**.

### Hand over

**Review hand-over** opens a sheet, **Hand over ·** the task: **FROM ·** the harness and its sessions, **TO · Claude
Code**, the accounts of both, a suggestion, **GOES WITH IT** (the rules in scope, the repository, its Git state), and a
note you can edit. **Hand over to Claude Code** starts the receiving session; **Refresh preview** and **Close**. Nothing
starts without that press. In this version a hand-over goes from a GitHub Copilot workspace to Claude Code; in a Claude
Code workspace the sheet says *No supported different-harness destination for this source.*, and *Codex · task
destination unavailable*.

### Choose a workspace

**Workspaces…** on Presence, or Ctrl+Shift+O: switch to an open workspace, or open another Git folder in a second
window. Each window keeps its own view, clock and drafts; opening a workspace starts no session. A window that opens
without a workspace shows **Choose a workspace**.

## Open: the page the agents built

<img align="right" width="340" src="images/32-the-page.png" alt="The page the sessions built, in a browser: the ingredients, four ticked, and the recipe it lists">

Select a file version, for example the newest `index.html`, and press **Open** in the Inspector. For a page, the app
serves the workspace folder on this computer only, at `127.0.0.1`, read-only, and opens your browser at it: *Served from
this workspace on this computer only (…) and opened in your browser. index.html matches its recorded version; the files
it loads are served as they are on disk now.*

It first compares the file with the version it recorded: if they differ it says so, and **Open anyway** serves the file
as it is now. Other documents (images, PDFs, text) open with the system's default program. A file type that can run as a
program is not opened (*This file type can run as a program, so Constellate does not open it.*), nor is a link, nor a
path outside the checkout. The app runs nothing an agent wrote; the browser does.

<br clear="right">

![The Inspector on index.html: Open, the line saying it was served from this computer only and matches its recorded version, the recorded source, and the behaviour check](images/31-open.png)

*Open on `index.html` in the 7 December run. The page it served is the picture above, on the right.*

## States

| State | What you see |
|---|---|
| **Empty** | The clock reads *not reported*. Workspace: the Checkpoint demo card and *No sessions yet · Start a session to begin.* Timeline: *No applied observations at this clock position.* Inspector: *Select a rule, session, file or check.* Conversation: **Choose a session**. Memory: *No decision observations at this clock position.* |
| **Starting** | *Saving the brief and starting Claude Code…*; in the chat, *Starting Claude Code… N s* |
| **Working** | On the canvas, three turning arcs and the tool's name (moved back in time while the session still runs, an open call's arcs stand still; a recording draws none); on the Timeline, a hollow bead at the clock; **Start session…** greyed with *Coding 1 is working; you can start another session when its turn ends.*; **Interrupt turn** on the session; the message box says *Waiting for Claude* |
| **Waiting on you** | An amber dashed diamond for each proposal; the session's ring amber on the canvas; the banner **Waiting on your explicit answer**; *Claude Code is ready for a follow-up.* |
| **Stopped** | *Claude Code process exited. The chat is kept.*, *Claude Code process exited with code N.*, or why it stopped: *Its Claude Code stopped after* the idle limit *with no new message.*, *Its Claude Code stopped at its* longest-run *limit.*, *Its Claude Code was stopped so that another session could start.*, *Constellate stopped its Claude Code.* |
| **Read-only** | Replay, an archived task, Presence, a checkpoint run that cannot continue here: the composer's title says which, and every act is off |
| **Error and unconfirmed** | *Claude Code was not started: … Your brief is kept.*, *Session start or exit is unconfirmed. Check Timeline for recorded evidence.*, *The ledger connection is unavailable. Session actions are disabled.*, *The checkout file could not be measured.* An act whose receipt was not confirmed offers **Confirm original request** and is never repeated by itself |
| **Not reported** | Any fact not observed: *end not reported*, *Transcript: not reported.*, *usage not reported*, *Worktree, folder and branch: not reported.*, *Used here today: not reported*; a mark with no recorded time is listed as *time not reported*. No number is made up |

How long a session's Claude Code runs (Settings, **Sessions**):

- It is stopped once its last turn ended that many idle minutes ago with no new message, and at most the longest time
  after it started, however busy it is. The idle limit never stops a turn under way.
- One such process runs at a time. While it waits for a message, **Start session…** can still be pressed: the form says
  *Starting this ends Coding 1's idle Claude Code*, and starting ends it as the idle limit would.
- While a turn runs, **Start session…** waits, and the line beside it says why: a turn, a message or an end request
  waiting to be confirmed, an end under way, or a chat resuming. Under the Overseer's **Keep going** a new turn follows
  each one at once, so the line says that revoking it frees **Start session…**.
- A kept chat can be resumed later; a chat that was not kept ends with its process, and its task can be continued. Once
  a process has ended, its chat says why and what its message box does next.
- The form opens empty once the last session has started; a brief whose session did not start stays in it.

## Keys

| Key | Does |
|---|---|
| Ctrl+1, 2, 3, 4 | Presence, Workspace, Timeline, Memory |
| Ctrl+, | Opens or closes Settings; Escape closes it |
| Ctrl+Shift+O | Workspaces… |
| Space, Home, End | In replay: play or pause, go to the start, return to Live (or to the latest moment of a recording) |
| Left, Right | Move the clock one recorded event back or forward, while the focus is not in a box |
| Up, Down, Enter | On the Timeline's lanes: choose a mark, open it |
| Left, Right on the panel's grip | Widen or narrow the side panel |
| Escape | Leaves full screen, closes a card or a list |

On a Mac, ⌘ instead of Ctrl.

## Where the pictures come from

Every picture is a real still or frame of the app, or of the page it opened; none is a design drawing.

<details>
<summary>Each picture's source</summary>

| Picture | Source |
|---|---|
| `images/interface/fresh-workspace.png` | Frame at 8 s of `D:\Constellate\video\sources\live\i1\session.mp4`, the live run recorded on 8 December 2026 from 11:48 local time, with real Claude Code, in a new workspace `what-can-i-cook` (2560 × 1440); cropped of its capture border and scaled to 1600 wide |
| `images/interface/start-a-session.png` | Frame at 40 s of the same recording; 256 colours |
| `images/interface/session-working.png` | Frame at 56 s; 256 colours |
| `images/interface/session-stopped.png` | Frame at 64 s; 256 colours |
| `images/interface/memory-list-keep-personal.png` | Frame at 222 s; 256 colours |
| `../images/app/overseer-follow-up-9dec.png` | The app on 9 December 2026, on the build that ships: a session's chat after the Overseer's message |
| `images/starchart/workspace-proposal-waits.png` | The app on 5 December 2026 replaying the recorded run of 18 November; [Starchart](starchart.md#where-the-pictures-come-from) gives its crop |
| The other `images/` pictures and `images/legend/` icons | The walkthrough's own, from the live run of 7 December; [shots.md](shots.md) gives each source |

Each frame of 8 December was taken with `ffmpeg -ss <seconds> -i session.mp4 -frames:v 1`, cropped with
`crop=2544:1424:8:8` and scaled with Lanczos; the four over 390 KB were saved with 256 colours. None shows a user name or
a browser profile: the checkout in the form is `C:\code\what-can-i-cook`, and the home store is written
`~\.constellate\home`.

</details>
