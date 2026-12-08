# The Constellate interface

Every screen, view, panel, tab, control and state of the desktop app, one by one: what it is, what you do with it,
what it tells you, and the question it answers. [Walk along with me](README.md) takes you through a run from install to
the Overseer at work; this guide is its reference. The marks drawn inside the views have a guide of their own,
[Starchart](starchart.md).

The labels below are the app's own, quoted from its code on `main` (8 December 2026). Where the app cannot observe
something, it says *not reported*; so does this guide. Claude Code is the harness the app drives live today; GitHub
Copilot and Codex are next, and their places in the window (CP and CX) are drawn already. No agent approves anything:
the only control that keeps an item is the composer's button, and only you press it.

**Pictures.** Every picture is a real still or frame of the app, never a design drawing. Most are frames of a live
run recorded on this machine on 8 December 2026, with real Claude Code, in a new workspace called `what-can-i-cook`;
the walkthrough's pictures come from the run of 7 December. Each picture says where it comes from, and
[the list at the end](#where-the-pictures-come-from) gives every source. A state that has no real picture yet is
described in words, and says so.

## The map

The window, as a tree. Each name opens its section.

- [The window](#the-window)
  - [The header](#the-header)
    - [Where you are](#where-you-are)
    - [Mind host and Relate](#mind-host-and-relate), with the write line and the list of writes
    - [The harness filter](#the-harness-filter)
    - [The usage chip](#the-usage-chip)
    - [Live and replay](#live-and-replay)
  - [The left rail](#the-left-rail)
    - [Presence](#presence)
    - [Workspace](#workspace)
      - [Tasks and Archive](#tasks-and-archive)
      - [Activity: the canvas](#activity-the-canvas)
      - [Show summary](#show-summary)
      - [A new workspace and the Checkpoint demo](#a-new-workspace-and-the-checkpoint-demo)
    - [Timeline](#timeline)
    - [Memory](#memory)
      - [Memory scope](#memory-scope): Workspace, Task, Session, Personal
      - [List, Graph and Mixed](#list-graph-and-mixed)
      - [Rules and Records](#rules-and-records)
      - [Acting on an item](#acting-on-an-item)
      - [Ask the mind](#ask-the-mind)
    - [Settings](#settings)
  - [Under each view's title](#under-each-views-title): Essential, Full detail, Less motion, Start session…, Review hand-over, the Overseer's line
  - [The right panel](#the-right-panel)
    - [Inspector](#inspector)
      - [With nothing selected](#with-nothing-selected)
      - [On a session](#on-a-session), with its commands, its plan and the Overseer's card
      - [On a proposal](#on-a-proposal)
      - [On an approved item](#on-an-approved-item)
      - [On a file](#on-a-file), with Open
      - [On a check](#on-a-check)
      - [On a delivery](#on-a-delivery)
      - [On your words](#on-your-words)
      - [On a task request](#on-a-task-request)
    - [The composer](#the-composer) and its Approve button
    - [Conversation](#conversation): the chat and its message box (Keep going is in the Inspector, on a session)
    - [The Memory tab](#the-memory-tab)
  - [The foot of the window](#the-foot-of-the-window)
    - [The clock and the scrubber](#the-clock-and-the-scrubber)
    - [Go to start, Play recording, Go to end](#go-to-start-play-recording-go-to-end)
    - [Live and Latest](#live-and-latest)
    - [The banner](#the-banner)
- [Forms and dialogs](#forms-and-dialogs)
  - [Start a session](#start-a-session)
  - [Keep as a personal rule](#keep-as-a-personal-rule)
  - [Give to session](#give-to-session)
  - [Finish Task](#finish-task)
  - [Hand over](#hand-over)
  - [Choose a workspace](#choose-a-workspace)
- [Open: the page the agents built](#open-the-page-the-agents-built)
- [States](#states): empty, waiting, working, read-only, error, not reported
- [Keys](#keys)
- [Where the pictures come from](#where-the-pictures-come-from)

The same tree as a mind map:

```mermaid
mindmap
  root((Constellate))
    Header
      Where you are
      Mind host and Relate
      Harness filter
      Usage chip
      Live and replay
    Left rail
      Presence
      Workspace
        Tasks
        Activity
        Archive
      Timeline
      Memory
        Scope
        List Graph Mixed
      Settings
    Right panel
      Inspector
      Composer
      Conversation
      Memory tab
    Foot
      Clock and scrubber
      Replay buttons
      Live and Latest
      Banner
    Forms
      Start a session
      Keep as a personal rule
      Give to session
      Finish Task
      Hand over
```

## The window

One window holds everything. Across the top runs **the header**. On the left, **the left rail** chooses the view. In
the middle is the view, with its title, its tools and, at its foot, the clock. On the right, **the right panel** shows
what you select, the chat of a session, and the items linked to it. One selection holds across all of them: select a
mark anywhere and the right panel shows it. One clock holds too: move it, and every view shows that moment.

![A new workspace, as the window first opens on it: the left rail, the header, the Workspace view with its Checkpoint demo card, the empty right panel, and the clock reading not reported](images/interface/fresh-workspace.png)

*A new workspace, as the window opens on it: nothing is recorded yet, so the clock reads* not reported *and the
Inspector says* Select a rule, session, file or check. *Frame at 8 s of the 8 December recording.*

The window opens at 1440 × 900 and can be made no smaller than 1100 × 760. It remembers its place and size. Its title
names the workspace and whether you follow live work or a replay, for example *Constellate — what-can-i-cook · connected
ledger live*.

## The header

**The question it answers:** where am I, is my work reaching Relate, and am I looking at now or at a recorded moment?

### Where you are

| Label | What it is | What you do | What it tells you |
|---|---|---|---|
| The app's mark, then **Constellate › workspace › …** | The breadcrumb | Read it | The workspace, then *Coding session* in a live workspace, a task, or *Tasks* / *Archive* in the Workspace view; on Presence, **Constellate › Known in this window**, with no workspace |

### Mind host and Relate

| Label | What it is | What you do | What it tells you |
|---|---|---|---|
| **CX**, **CC**, **CP** | Codex, Claude Code and GitHub Copilot, each a two-letter mark in its colour (green, orange, blue), joined by a line to the mind host | Point at one for its name | A key to the harness colours. They are drawn the same whether a harness works or not; they do not light up |
| The app's mark and **Mind host** | The part of Constellate that serves the sessions their four tools and is the only writer of the ledger | Nothing | Every write goes through it |
| The arrow into the Relate mark, **Relate**, *Shared memory* | The store behind everything the app keeps | Point at the header strip, click it or press Enter on it (anywhere on the strip, not only the Relate part) | Opens **WRITES RELATE REPORTED · LAST 20 · NEWEST REPORT FIRST**: one row for each write, with a dot in the colour of who caused it, its time in UTC and its words |
| The write line, beside the mark | A line such as *Relate · workspace ledger · session Coding 1 · an observation kept without rule facts* | Read it; it goes after about three seconds | Which store was written (*workspace ledger*, *your personal store* or *shared mind*) and what. *· replayed* when the write is replayed, *· filed late* when it arrived after later ones |

In the list of writes, a row can be selected: it selects that write's node on this view (*Select its node on this view.
Selecting starts nothing and approves nothing.*). On the Memory view only a rule's write selects; elsewhere the list says
*Not on this view:* and the write. With no write yet it says *No write has been reported since this window opened.* A
note at its foot says what the times mean: a ledger write shows when its event was observed, as recorded; a write to the
shared mind or the personal store shows when this window saw its store report it.

**The pulse.** When Relate reports a write, a dot runs along the arrow into the Relate mark in the colour of whoever
caused it (the harness's colour for a session, white for you, grey for neither) and the mark rings once. With **Less
motion** on, the line appears without the pulse. [Starchart](starchart.md#the-header) shows it.

*The question it answers: did what I just did reach the store, and which store?*

### The harness filter

| Label | What it is | What you do | What it tells you |
|---|---|---|---|
| **Harness**, **All**, and a button for each harness | A filter over every view | Choose a harness; choose it again for all | Each view shows only that harness's activity; an item you selected outside it is noted (*Selected evidence is outside the Claude Code filter.*) |

It appears only once more than one harness has worked in the workspace. With Claude Code alone, as in every run
pictured here, it does not show. *No picture of it is shown yet.*

*The question it answers: what did this one harness do?*

### The usage chip

| Label | What it is | What you do | What it tells you |
|---|---|---|---|
| **CC · not reported** and a dashed meter | What the harness's account reports of its usage | Select it | The right panel shows **ACCOUNT ALLOWANCE**: a harness picker, **Refresh account allowance**, the usage windows Claude Code reports (*5 hours*, *7 days*…) each with its meter and reset, **RESETS YOU HOLD**, and **Source details** |

The chip shows a state in words: *not reported*, *reading…*, *read interrupted*, *configuration needed*, *account figures
unavailable*, *read expired*, or *account 42% used · reset reported*. A reading older than five minutes is not shown as
current. The account the chip reads is your default signed-in account; the app says that its match to the coding account
is unverified. In every picture here nothing was read, so it says *not reported*. In replay the chip is replaced by the
names of the harnesses that ran, for example *CC  Claude Code*, and at Full detail *· usage not reported*.

*The question it answers: how much of my allowance is left, as far as the account reports it?*

### Live and replay

| Label | What it tells you |
|---|---|
| **● Live** | The window follows live work |
| **◷ Replay · connected** | You are looking at a recorded moment, read-only, while the workspace stays connected |
| **◷ Replay** | A recording with no live connection |
| **○ Connection unavailable** | The live ledger cannot be read; actions are off and drafts are kept |

At the right end are the window's own buttons: minimise, maximise, close. Closing the window stops the `relate serve`
the app started for the workspace.

*The question it answers: is this now, or a moment of the record?*

## The left rail

**The question it answers:** which question do I want answered?

| Label | Key | What it opens | The question it answers |
|---|---|---|---|
| **▦ Presence** | Ctrl+1 | The harnesses and this workspace | Which harnesses can I use, and what do their accounts report? |
| **⬡ Workspace** | Ctrl+2 | The tasks, and the sessions on a canvas | Who is doing what, on which task? |
| **☰ Timeline** | Ctrl+3 | Every session in time order | How did each session go, and what did it have before it wrote? |
| **◇ Memory** | Ctrl+4 | What is kept, and the graph Relate holds | What is kept, at which level, and who received it? |
| **⚙ Settings** | Ctrl+, | The Settings panel, over the right panel | How do I want the Overseer, sessions, display and log to behave? |
| The chevron at the top | | Folds the rail to its icons, or brings the names back (*Collapse navigation*, *Expand navigation*) | |

The shaded button is the view you are on. On a Mac the keys use ⌘ instead of Ctrl. Pointing at a button shows its name,
its key and one line on what it is for.

## Under each view's title

Each view has a small label (for example **TIMELINE · CONNECTED LEDGER**), a title, a line under it, and a source line
(for example *Source: Observed · connected ledger*, and *Some captured events do not establish rule facts.*). Under them:

| Label | What it is | What you do | What it tells you |
|---|---|---|---|
| **Latest observed ledger** / *History · earlier recorded moment · read-only* / *History · latest recorded moment · read-only* | Where the clock stands | Read it | Whether you are at the live moment or at a recorded one |
| **Essential** / **Full detail** | The detail level | Choose one | Essential keeps warnings, exact words and approval controls. Full detail adds identifiers, audit notes and the limits of what the record proves. Every event is kept either way. Saved, as in Settings |
| **Less motion** | A switch | Tick it | Marks appear without moving; see [Starchart, motion](starchart.md#motion). Saved, as in Settings |
| **Start session…** | Opens [Start a session](#start-a-session) | Press it | On the Workspace and Timeline views. Greyed while a turn runs; the line beside it says why, for example *Coding 1 is working; you can start another session when its turn ends.* |
| **Review hand-over** | Opens [Hand over](#hand-over) | Press it | Nothing starts from it without a further press |
| **Overseer · keeps sessions going in this workspace · given here ·** **Take back** | The Overseer's permission, while it is in force here | Press **Take back** to end it | Where it came from: *given here*, or *from your general settings*. Pointing at it says the cap |
| *Claude Code process exited. The chat is kept.* and similar | The last session start's outcome | Read it | See [States](#states) |

![The Timeline while Coding 1 works: Start session… greyed with the reason beside it, Coding 1's lane with tool calls, the Relate line in the header, and the Inspector on the session with Interrupt turn](images/interface/session-working.png)

*Coding 1 at work, 10:48:52 UTC: **Start session…** is greyed and the line under the tools says why; the Inspector on
the session offers **Interrupt turn**, **End Session**, **Finish Task…** and **Explore task in Memory**; the banner at the
foot names a proposal that already waits. Frame at 56 s of the 8 December recording.*

## Presence

**The question it answers:** which harnesses can I use, what do their accounts report, and which workspace is this window
on?

The title is **Known in this window**; the line under it, *3 supported harness readers · 1 loaded workspace · current
activity not reported*. Presence claims nothing it cannot observe.

| Part | What it shows | What you do |
|---|---|---|
| **HARNESSES · SUPPORTED READERS** | One card each for GitHub Copilot, Claude Code and Codex: its name, how it is configured (*Coding configured* or *Coding attachment not reported*), its sessions (*3 observed starts · 2 ended · 1 end not reported*), its account state and meter, its usage windows and resets where read (Copilot has *No reset balance for Copilot.*) | **Open harness details** shows that harness's account in the right panel |
| **WORKSPACE · THIS WINDOW** | One row: the workspace and its task, its harnesses, its sessions, *N proposals · N file edits to review*, and *Used here today: not reported* | **Open workspace** goes to its Workspace view at the same clock and selection; **Workspaces…** (Ctrl+Shift+O) switches to another open workspace or opens another Git folder |
| The foot | *Last projected event:* a time, the source and *through event N*; *Account allowance belongs to its harness; workspace usage and current activity are not reported.* | Read it |

The right panel says **PRESENCE · READ-ONLY**, and the composer *Presence is read-only. Open the workspace to answer.*

*No picture of Presence from the live runs is shown yet: neither recording opened it.*

## Workspace

**The question it answers:** who is doing what, on which task?

The Workspace view has three modes, chosen with **Activity**, **Tasks** and **Archive** under its title. Once a task
exists the view opens on **Tasks**.

### Tasks and Archive

| Label | What it shows | What you do |
|---|---|---|
| **Active tasks** (Tasks) | One row for each open task: its brief and its state, *Open task* or *Finished* and a time | Select a row: the right panel shows the task and its work |
| **Archived tasks** (Archive) | The tasks you archived, each with *Archived* and a time | Select one to read its saved outcome and evidence, read-only (the composer says *Archived task evidence is read-only.*) |
| *No active tasks at this time.* / *No archived tasks at this time.* | The empty states | |

The walkthrough's picture [v-workspace.png](images/v-workspace.png) shows the Tasks mode with one open task.

### Activity: the canvas

The sessions on a canvas, left to right in the order they started, on one line, the trail. Each session is a hexagon
with its harness's monogram, in its harness's colour: large and inside a ring while its end is not reported, small once it
ended. Under it are its role (for example *Coding 1*), its harness and *Started* with a time. Below it, a line runs down
to each file it wrote, and from the file to its checks. While a tool call is open, three arcs turn around the hexagon and
the tool's name stands beside it. Click any mark to select it.

In a workspace of your own this version draws the sessions, their files and their checks on the canvas. Your items, and
what each session was given, are drawn on the Timeline and in Memory; the rule above the trail, with its delivery lines,
is drawn on this canvas for the checkpoint demo's rule. [Starchart](starchart.md#the-workspace-canvas) shows the canvas
with all its marks, from a recorded run, and names each one.

The line under the canvas reads *Above: what a session was given. Below: what it made.* With nothing at the clock, the
canvas says *No rule or session observations at this clock position.*

*No picture of the canvas from the 7 or 8 December runs is shown yet: both opened the Workspace view on its Tasks mode.*

### Show summary

**Show summary** replaces the canvas with three cards, **1 What happened**, **2 What changed** and **3 What next**: the
latest check, the current rule and who received an earlier one, and the next step with a button for it. **Show the
graph** brings the canvas back. The cards are written for the checkpoint demo's rule; in a workspace of your own they
have little to say.

### A new workspace and the Checkpoint demo

A workspace with nothing recorded yet, but the copies of your personal items, opens on one card, **Checkpoint demo**:
*Try the importer recovery example to see a shared rule, coding sessions and their recorded checks.* Its button, **Start
checkpoint task**, starts the fixed example: Claude Code writes an importer and a control file and stops for your
review, and the Inspector's **CHECKPOINT TASK** section offers each next step in turn (**Review immutable files**, **Ask
for a rule proposal**, **Continue with the approved rule**, **Review corrected files**, **Inspect recorded result**). Once it has run here, three buttons beside the clock jump to its moments: **1 Proposal waits**, **2 Rule
changed**, **3 Fix passes**. You do not need the demo: **Start session…** starts your own work, and the card goes once
anything is recorded. The line under the title says *No sessions yet · Start a session to begin.* (see the first picture).

*The question it answers: what is there to try in a workspace with nothing in it?*

## Timeline

**The question it answers:** how did each session go, and what did it have before it wrote?

Time runs left to right, with the axis on top in UTC. The lanes: **You** (your briefs and sentences), the words of each
author (*Author: claude-code*), one lane for each item (its key, with a bar from its approval), and one lane for each
session (its role, its harness, and *end not reported* while its end is not recorded). [Starchart](starchart.md#the-timeline)
names every mark on them.

| Label | What it is | What you do | What it tells you |
|---|---|---|---|
| *1 session · 0 recorded deliveries · UTC* | The count line | Read it | How many sessions and deliveries are drawn |
| **Only replaced deliveries** | A filter | Tick it | Keeps only deliveries of a revision that was later replaced: who worked from an older rule |
| **All deliveries** (**Harness deliveries** under a filter) | Clears the selection | Press it | The right panel lists **RECORDED DELIVERIES**, each with its time, session and kind |
| The key, at the foot | The Timeline's own legend | Read it | ▭ task request, ▽ delivery, ○ file observation, □ check, ◎ your sentence, ● other captured words, ◇ proposal (dashed); the tool call with its states once one is drawn; ◆ session command, ▣ task finished, ◈ end requested, A task archived and R task restored once one happened |
| *Marks use recorded observation times. Missing ends stay open; recording gaps are not filled.* | The timing note | Read it | Nothing is drawn where nothing was recorded |

With nothing recorded the Timeline says *No applied observations at this clock position.* With the focus on the lanes,
Up and Down choose a mark and Enter opens it.

![The Timeline after Coding 1 stopped: its dashed lane, four dashed proposals, PLAN.md, and the Inspector on the session with its plan](images/interface/session-stopped.png)

*Coding 1 has stopped, 10:49:00 UTC: four dashed amber diamonds are its proposals, the ring is `PLAN.md`; **Interrupt
turn** is gone from the Inspector, and **PLAN · PLAN.md** now shows the plan. Frame at 64 s of the 8 December
recording.*

## Memory

**The question it answers:** what is kept, at which level, who received it, and where did it come from?

The title is **Shared rules and revision history** (**Your personal rules** at the Personal scope); the line under it,
*Rules and their recorded history.* Two choices sit on top: the scope and the layout.

![Memory at the Workspace scope as a list: four items, each with its kind, scope and words; Show replaced, Pin rule and Keep as a personal rule…; the dialog Keep as a personal rule over it](images/interface/memory-list-keep-personal.png)

*Memory at the Workspace scope, 10:51:26 UTC: the preference, the project rule, the item kept for this task, and the
practice, each approved by you and proposed by Coding 1; the dialog **Keep as a personal rule** is open on the practice.
Frame at 222 s of the 8 December recording.*

### Memory scope

| Choice | What it shows |
|---|---|
| **Workspace** | Every item of the workspace: its kind (*Rule*, *Preference*, *Practice*), its scope (*Workspace · shared through .mind/*, or *Task · kept for "…" only*), its key, who approved and proposed it, your words, and *N sessions · check not reported · since* a time. Under **FROM YOUR PERSONAL MEMORY · N · READ-ONLY COPIES, NEVER WRITTEN TO .mind/** are the items this workspace was given from your personal memory, with how many sessions here received each; one the workspace overrides says *Overridden by the workspace's* key *· not given here* |
| **Task** | A second list chooses the task. Shows **Task brief**, **Show in Timeline**, **Kept for this task · N** (or *No item is kept for this task.*), and the rule revisions in recorded packets |
| **Session** | A second list chooses the session. Shows what it received, packet by packet, and what it made |
| **Personal** | Your home store, outside every workspace: *Personal mind · 2 personal rules with 2 instances, and N workspaces seen, in the home store at ~\.constellate\home*, each personal rule with where it came from, where it was given, and **Remove…**; **Read again** reads the home store again |

*With nothing in a scope:* *No graph observations in this scope at the selected clock and harness filter.* or *Choose a
recorded task to see its rule delivery records.*

### List, Graph and Mixed

| Layout | What it shows | What you do |
|---|---|---|
| **List** | The items as cards, as above | Select a card: the right panel shows it |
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
| **Pin rule** / **Remove pin** | Workspace scope, with a revision selected | Keeps that revision in the working store (on the Workspace canvas, the checkpoint demo's rule, the only rule the canvas draws, carries two rings when pinned) |
| **Give to session…** | The Inspector on an approved item | Opens [Give to session](#give-to-session) |
| **Propose retraction…** | The Inspector on an approved item | Opens a form for your reason; a retraction goes to `.mind/` for review, and its later steps (**Review retraction…**, **Verify merged pull request…**) appear as it goes |
| **Remove…** | Personal scope | Removes a personal rule from your home store, after you confirm |

### Ask the mind

At the foot of the Memory view: a box, *Ask the mind · recorded workspace turns*, with **Ask** and **Retry indexing**. It
searches the recorded turns of this workspace and lists what matched. The line under it says its state: *Search is off for
this workspace.*, *Search is off or unavailable in this connection.*, *Searching recorded turns…*, *No recorded turns
matched this question.* In the runs pictured, search was off.

## Settings

Open it with **⚙ Settings** in the left rail or Ctrl+, (⌘, on a Mac); **Close** or Escape closes it. It opens over the
right panel. **Find a setting** narrows the list; **Defaults** forgets every saved choice. Your choices are saved on this
machine, and the panel says where (*Saved in* and the file); an environment variable still wins, and the setting then
says *set by* and its name. Each setting says when it applies (*Applies: at once.*, *for the next session that starts.*).
The walkthrough's [part 4](README.md#4-settings-and-configuration) lists every setting with its default, range and
variable; here is what each section is for.

| Section | Controls | The question it answers |
|---|---|---|
| **The Overseer** | **In this workspace**: its state (*Not given here. The Overseer sends only when you press Send or Keep going*; *In force · given here · no limit on messages · since* a time; *Taken back here at* a time), **Let the Overseer keep sessions going in this workspace**, **Take back**. **For every workspace: let the Overseer keep sessions going**, a switch. There is no limit on messages (8 December; before, **Messages per session**, 1 to 10): the Overseer stops and asks you when three follow-ups in a row bring no new tick | May the Overseer send my follow-ups by itself, and where? |
| **Sessions** | **Stop an idle session after (minutes)**, **Longest a session runs (minutes)** | How long may a Claude Code process the app started stay up? |
| **Display** | **Detail level**, **Less motion**, **Memory list shows** | How much do I want to see, and how much should move? |
| **Diagnostics** | **Write a run log**, *This run's log:* and its folder, **Open the log folder**, **Copy a run summary** | What happened in this run, for a bug report? |

A permission in a workspace is not a saved choice: it is an event in that workspace's ledger, in Relate. The Overseer
never approves an item, never answers a permission prompt and never writes to a session Constellate did not start.

**Claude Code's sign-in.** Settings has no sign-in check in this version: the app starts Claude Code with your own
sign-in and does not check it. You sign in once in a terminal (`claude`, then `/login`), as
[part 1](README.md#claude-code-signed-in) says. If Claude Code cannot start, the session's start says so (see
[States](#states)).

The walkthrough's pictures of Settings: [24-settings.png](images/24-settings.png) (before the permission),
[25-permission-given.png](images/25-permission-given.png) (after), [v-settings.png](images/v-settings.png) (Display and
Diagnostics).

## The right panel

Three tabs, **Inspector**, **Conversation** and **Memory**, over what you select. The chevron at its top right folds it
away (*Collapse contextual panel*) and opens it again; the grip on its left edge widens or narrows it (with the focus on
it, Left and Right). The panel opens by itself when you select something.

### Inspector

**The question it answers:** what exactly is this, and where did it come from?

At the top, in a framed box, the selection's lead: what it is and its state at the clock (for example *Rule at the
selected time · also latest in the loaded record.*). Below, its recorded facts. Every fact that was not recorded says
*not reported*. Linked items are buttons: press one to select it. At **Full detail** each section adds identifiers and
caveats.

#### With nothing selected

On the Workspace view: *Select a rule, session, file or check.* On the Timeline: **RECORDED DELIVERIES**, *Each delivery
records host-side issuance, not acknowledgement or model use.*, and one line for each delivery, or *Delivery not reported
at this clock position.*

#### On a session

| Section | What it shows | What you do |
|---|---|---|
| The title | Its role, for example **Coding 1**; its harness; *Started* a time | **Open in Conversation** opens its chat |
| **TASK BRIEF** | The brief, word for word | Read it |
| **INSTRUCTION FOR THIS SESSION** | For a session that continued a task: your instruction, and *Continues this task. Recorded* a time | Read it |
| The process line | *Process exit not reported*, or how it ended | |
| **SESSION COMMANDS** | Each command sent to it (yours or the Overseer's), with what was recorded of it (*Claude acknowledged the follow-up*, *Claude reported a successful turn*) | **Interrupt turn** while a turn runs; **End Session**; **Finish Task…**; **Explore task in Memory** |
| **SAVED CHAT** | For a session started with *Keep this chat*: *This chat was started so that Claude Code keeps its own context for it on this machine. Its Claude Code is not running now.* | **Resume session** starts Claude Code again on that chat |
| **PLAN · PLAN.md** | The latest recorded `PLAN.md`: who wrote it and when, **Open the recorded PLAN.md**, each step as `[x]` or `[ ]` with the version its tick first appeared in | Read it. *A tick is what a session wrote in PLAN.md. Constellate shows the recorded version it first appeared in; it does not check the work.* |
| **OVERSEER · PLAN** | When the session stopped with steps open: *The session stopped with plan steps open*, and the Overseer's drafted follow-up, word for word | **Send** sends it once; **Keep going until every step is ticked** sends the next draft after each stop, with no limit on messages (it stops and asks you, with **Continue** or **Take over**, when three follow-ups in a row bring no new tick, and after every ten); **Revoke permission**; under a workspace permission, **Stop for this session**; with none, **Let the Overseer keep sessions going in this workspace**. *Overseer asks. It does not grade the code, approve a rule or tick a step.* |
| **OVERSEER** | When something waits on you: *Human review pending*, *Inspect the recorded proposal and its supporting evidence.* | **Inspect recorded proposal** |
| *Worktree, folder and branch: not reported.* | Where it ran, when observed | |
| **GIVEN** | Each delivery it received, with its kind (*Delivery · tool returned*) | Select one |
| **PRODUCED** | Each file version it wrote | Select one |
| *Transcript: not reported.* | | |

The walkthrough's [28-sent-by-itself.png](images/28-sent-by-itself.png) shows **SESSION COMMANDS** after the Overseer's
first follow-up; [v-inspector.png](images/v-inspector.png) shows the whole Inspector on a session.

#### On a proposal

The heading, **◇ RULE ·** and the key (or **PREFERENCE**, **PRACTICE**); the proposed words; *Agent proposal · not the
current rule* (or *Preference proposal · kept only when you approve it*); its scope; *Proposed by Session · Coding 1.
Nothing is kept for this key until you approve it.* (or *The existing rule remains in place.*); *Proposal time:* a time
*. Duration: not reported.*; its evidence, if any; and *Only your explicit approval in an eligible live workspace can save
the exact sentence as a rule.* Then **RECEIVED AN EARLIER REVISION · N** and **FROM RELATE** (below). At the foot, the
[composer](#the-composer) is ready for your sentence. The walkthrough's [10-proposal-dashed.png](images/10-proposal-dashed.png)
shows one.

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

**RECORDED SOURCE**, the file's recorded text; **Open** (see [Open](#open-the-page-the-agents-built)); **Produced by
Session · Coding 3**; **BEHAVIOUR CHECK ·** the file, for example *Rule issued before this file was written: passed ·
rule-built-with-relate*, with *Issued before the write is not proof that the model read the rule or used it.*; **Verify
checkout file against this version**, which compares the file on disk with its recorded digest and records the result;
and *Observed in commit: not reported* or the commits it was observed in. The behaviour check is worked out from the
ledger's order; it is not a test result. The walkthrough's [31-open.png](images/31-open.png) shows one.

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

Titled **Your sentence** (or **The approved sentence** when you approved a session's words as written), then *Author: you*, the words, and their time. Words a session said are titled **Recorded words** and show their author, for example *Author: claude-code*.

#### On a task request

**Task request**, *Recorded* a time, the brief, the sessions of the task, and **Explore task in Memory**.

### The composer

**The question it answers:** how do I keep this, in my own words?

At the foot of the Inspector and Memory tabs. Its title names what you approve: **COMPOSER · RULE APPROVAL**, **…
PREFERENCE APPROVAL**, **… PRACTICE APPROVAL**, and **… FOR THIS TASK** for an item kept for one task. The box says *Your
sentence becomes the rule, word for word*. The button names the act: **Approve rule**, **Approve preference**, **Approve
practice**, **Approve rule for this task**. The line under the box says what is possible now: *Select a pending proposal
to answer.*, *Saving your exact sentence…*, *Your exact sentence was saved.* The round mark beside the button is a
microphone, greyed: *Not available in this version: type your sentence.*

Your sentence becomes the item exactly as you typed it, not the session's words. No agent and no model can approve; the
sessions have no tool that does.

| Title | When |
|---|---|
| **COMPOSER · REPLAY** | At a recorded moment: *Replay is read-only* |
| **COMPOSER · PRESENCE · READ-ONLY** | On Presence |
| **COMPOSER · ARCHIVE** | On an archived task |
| **CHECKPOINT HISTORY · REVIEW ONLY** | On a checkpoint demo run that cannot continue in this app instance |
| **FILE EDIT · REVIEW ONLY** | On an edited shared file you may not answer |
| **COMPOSER · ACKNOWLEDGEMENT RETRY**, with **Retry** | When an approval's acknowledgement was not confirmed: keep the sentence unchanged to retry it |

The walkthrough's [11-your-words.png](images/11-your-words.png) shows the composer with a sentence, and
[legend/panel-composer.png](images/legend/panel-composer.png) its parts.

### Conversation

**The question it answers:** what was said, in order?

The chat of one session. Its label names it: *Claude Code · Coding 1 ·* its start. **Switch session…** chooses another;
with none yet it says **Choose a session** and *Sessions appear here when they start or when you load a recording.*

| Row | Where and how | What it is |
|---|---|---|
| **Task brief**, **You · instruction for this session** | Right, green | Yours |
| **Claude Code** | Left, blue, with a stripe in the harness's colour | What the session said at the end of a turn |
| **Claude Code · while working** | Left, smaller and quieter | What it said while it worked |
| **Overseer · sent on your behalf ·** the permission and its count, for example *under your workspace permission · message 1 for this session* (*1 of 5 for this session* before 8 December) | Right, violet, with a dashed violet line | A follow-up the Overseer sent, with what was recorded of it (*Delivered · reply pending*, *Requested · delivery unconfirmed*) |
| **Overseer · suggested reply · not sent yet** | Violet | A draft only. **Use suggestion** (or **Replace draft with suggestion**) puts it in the box; **Review Overseer permissions in Inspector** |
| A tool call: its name (for example *list_decisions*), when it was called and when it returned | One line | A call and its return; never its arguments or output |
| A check | One line | A recorded check |

A right click on a bubble offers **Copy text**: its recorded words, exactly. In replay the chat says *Read-only at this
point in history.* A click on a mark in any view moves the chat to where it begins, with an eased scroll and a short glow
(with Less motion, a jump). If the mark has no row here: *No row in this chat for* the item *; it is in the Inspector*.

**The message box**, at the foot: *Message this session*, with **Send**. The line beside it says *Ready* when the session
can take a message, *Waiting for Claude* while a turn runs. For a session whose Claude Code has stopped, the button
becomes **Resume and send** (a kept chat: Claude Code starts again on it and takes your message) or **Start session and
send** (a new session on the same task, with your message as its instruction). A message that could not be sent stays in
the box, and the line says why, for example *Another Claude Code session is open here. Your message stays in the box
until it ends.*

**Keep going** is the Overseer's: on the session's Inspector, in **OVERSEER · PLAN** (above). The walkthrough's
[29-overseer-in-the-chat.png](images/29-overseer-in-the-chat.png) and [v-conversation.png](images/v-conversation.png)
show the chat and its box.

### The Memory tab

The items linked to what you select, at the clock: **LINKED RULES** (or **WORKSPACE RULES** with nothing selected), each
with its state, *Current at this clock*, *Pending proposal*, *Earlier revision* or *Retracted for future delivery*; and
**RECORDED TURNS**. **Open Memory Navigator** opens the Memory view.

*The question it answers: which items touch this?*

## The foot of the window

### The clock and the scrubber

The clock (*20:23:21 UTC*) is the moment every view shows, in UTC; *not reported* before anything is recorded. The
scrubber is the record from its first event to its last: drag it to any recorded moment. Moving it leaves live work;
every view, and the composer, become read-only.

### Go to start, Play recording, Go to end

Under the scrubber on the Workspace and Timeline views. **Go to start** takes the workspace to its first recorded moment;
**Play recording** plays the ledger back (**Pause recording** while it plays), sessions arriving, items proposed and
approved, files written, and Relate's line naming each write as it is replayed; **Go to end** goes to the last. Greyed,
each says why on hover: *Following live work: this is already the latest moment.*, *Already at the start of the
recording.*, *Nothing to replay: no events are recorded yet.*, *Replay works in the Workspace and Timeline views.* Play
from the Workspace view switches it to Activity. In replay, Space plays or pauses, Home goes to the start, End returns to
Live; while you follow live work those keys do nothing.

**What is read-only in replay:** the composer (*COMPOSER · REPLAY*), the message box, every act (start, end, finish,
give, keep, retract, permission). You can select, read, play and seek. The header says **◷ Replay · connected**, and the
line under the title *History · earlier recorded moment · read-only*. The walkthrough's
[37-go-to-start.png](images/37-go-to-start.png) and [38-replaying.png](images/38-replaying.png) show it.

### Live and Latest

| Label | When |
|---|---|
| **Latest**, greyed | You follow live work: already the latest moment |
| **Live** | Connected and moved back in time: returns to live work (End) |
| **Latest** | A recording with no live connection: goes to its last moment |
| **Return to latest**, **Latest recorded** | A checkpoint demo run kept as history: at an earlier moment, or at its last |

The three moment buttons of the checkpoint demo (**1 Proposal waits**, **2 Rule changed**, **3 Fix passes**) stand
beside it only where that demo ran.

### The banner

A strip at the foot of the view, only while something waits:

| Banner | When |
|---|---|
| **◇ Waiting on your explicit answer ·** kind and key | A proposal you can answer now |
| **◇ Proposal recorded · select to review ·** key | A proposal whose checks have not finished |
| **◇ Recorded proposal · read-only ·** key | In replay |
| **○ File edit · inspect source and permission checks ·** key | An edited shared file |

**Inspect pending input**, at its right, selects what waits and opens the Inspector on it.

*The question it answers: does anything wait on me?*

## Forms and dialogs

### Start a session

**The question it answers:** what should the next Claude Code session do, and with what?

**Start session…** opens it. Its title names the harness and the workspace (*Claude Code · what-can-i-cook*) and the
checkout folder.

![The form Start a session, filled in: New task, Sonnet, Keep this chat ticked with its note, and the task brief](images/interface/start-a-session.png)

*The form for the first session, filled in: no open task yet, so **New task**; Sonnet; **Keep this chat** ticked; the
brief typed. Behind it, the Timeline before anything was recorded. Frame at 40 s of the 8 December recording.*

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

An amber line above the buttons says what starting does: *Starting this ends Coding 1's idle Claude Code*, or why it
cannot start now. One session Constellate started runs at a time.

### Keep as a personal rule

From Memory, Workspace scope, **Keep as a personal rule…** on an item you approved. The dialog shows the key and your
exact words, and says *It will be kept in the home store at ~\.constellate\home. The home store is outside this
workspace's repository. Keeping these words changes nothing in the workspace.* and that every workspace you open live gets
a read-only copy, never written to `.mind/`. **Keep these words** keeps them; **Cancel** does not. The picture under
[Memory](#memory) shows it.

*The question it answers: should this hold for me in every workspace?*

### Give to session

From the Inspector on an approved item, **Give to session…**. The dialog shows the exact words and the session that
will receive them (*… · Claude Code · …*), and says *This sends these exact words as a new turn.* **Give these words**
sends them, recorded as a delivery *sent by you*; **Cancel** does not. *No picture of it is shown yet.*

### Finish Task

From a session's Inspector, **Finish Task…**. The form **Finish Task** has an **Outcome** box (*Describe the outcome*)
and **Attach evidence from this task**: the task's sessions, files and checks, to tick. **Finish Task** records the
outcome; the task then shows **TASK OUTCOME**, *Finished* and a time, and **Archive Task** (*Archive becomes available
after the linked sessions have a recorded exit.*); an archived task offers **Restore Task**. *No picture of it is shown
yet.*

### Hand over

**Review hand-over** opens a sheet, **Hand over ·** the task: **FROM ·** the harness and its sessions, **TO · Claude
Code**, the accounts of both, a suggestion, **GOES WITH IT** (the rules in scope, the repository, its Git state), and a
note you can edit. **Hand over to Claude Code** starts the receiving session; **Refresh preview** and **Close**. Nothing
starts without that press. In this version a hand-over goes from a GitHub Copilot workspace to Claude Code; in a Claude
Code workspace the sheet says *No supported different-harness destination for this source.*, and *Codex · task
destination unavailable*. *No picture of it from the live runs is shown yet.*

### Choose a workspace

**Workspaces…** on Presence, or Ctrl+Shift+O: switch to an open workspace, or open another Git folder in a second window.
Each window keeps its own view, clock and drafts; opening a workspace starts no session. A window that opens without a
workspace shows **Choose a workspace**. *No picture of it is shown yet.*

## Open: the page the agents built

Select a file version (for example the newest `index.html`) and press **Open** in the Inspector. For a page, the app
serves the workspace folder on this computer only, at `127.0.0.1`, read-only, and opens your browser at it: *Served from
this workspace on this computer only (…) and opened in your browser. index.html matches its recorded version; the files
it loads are served as they are on disk now.* It first compares the file with the version it recorded: if they differ it
says so, and **Open anyway** serves the file as it is now. Other documents (images, PDFs, text) open with the system's
default program. A file type that can run as a program is not opened (*This file type can run as a program, so
Constellate does not open it.*), nor is a link, nor a path outside the checkout. The app runs nothing an agent wrote; the
browser does. The walkthrough's [31-open.png](images/31-open.png) and [32-the-page.png](images/32-the-page.png) show it.

*The question it answers: what did they build, and is it the version that was recorded?*

## States

| State | What you see |
|---|---|
| **Empty** | The clock reads *not reported*. Workspace: the Checkpoint demo card and *No sessions yet · Start a session to begin.* Timeline: *No applied observations at this clock position.* Inspector: *Select a rule, session, file or check.* Conversation: **Choose a session**. Memory: *No decision observations at this clock position.* |
| **Starting** | *Saving the brief and starting Claude Code…*; in the chat, *Starting Claude Code… N s* |
| **Working** | On the canvas, three turning arcs and the tool's name; on the Timeline, a hollow bead at the clock; **Start session…** greyed with *Coding 1 is working; you can start another session when its turn ends.*; **Interrupt turn** on the session; the message box says *Waiting for Claude* |
| **Waiting on you** | An amber dashed diamond for each proposal; the session's ring amber on the canvas; the banner **Waiting on your explicit answer**; *Claude Code is ready for a follow-up.* |
| **Stopped** | *Claude Code process exited. The chat is kept.*, *Claude Code process exited with code N.*, or why it stopped: *Its Claude Code stopped after* the idle limit *with no new message.*, *Its Claude Code stopped at its* longest-run *limit.*, *Its Claude Code was stopped so that another session could start.*, *Constellate stopped its Claude Code.* |
| **Read-only** | Replay, an archived task, Presence, a checkpoint run that cannot continue here: the composer's title says which, and every act is off |
| **Error and unconfirmed** | *Claude Code was not started: … Your brief is kept.*, *Session start or exit is unconfirmed. Check Timeline for recorded evidence.*, *The ledger connection is unavailable. Session actions are disabled.*, *The checkout file could not be measured.* An act whose receipt was not confirmed offers **Confirm original request** and is never repeated by itself |
| **Not reported** | Any fact not observed: *end not reported*, *Transcript: not reported.*, *usage not reported*, *Worktree, folder and branch: not reported.*, *Used here today: not reported*; a mark with no recorded time is listed as *time not reported*. No number is made up |

## Keys

| Key | Does |
|---|---|
| Ctrl+1, 2, 3, 4 | Presence, Workspace, Timeline, Memory |
| Ctrl+, | Opens or closes Settings; Escape closes it |
| Ctrl+Shift+O | Workspaces… |
| Space, Home, End | In replay: play or pause, go to the start, return to Live (or to the latest moment of a recording) |
| Left, Right | Move the clock one recorded event back or forward, while the focus is not in a box |
| Up, Down, Enter | On the Timeline's lanes: choose a mark, open it |
| Left, Right on the panel's grip | Widen or narrow the right panel |
| Escape | Leaves full screen, closes a card or a list |

On a Mac, ⌘ instead of Ctrl.

## Where the pictures come from

| Picture | Source |
|---|---|
| `images/interface/fresh-workspace.png` | Frame at 8 s of `D:\Constellate\video\sources\live\i1\session.mp4`, the live run recorded on 8 December 2026 from 11:48 local time (2560 × 1440), cropped of its capture border and scaled to 1600 wide |
| `images/interface/start-a-session.png` | Frame at 40 s of the same recording; 256 colours |
| `images/interface/session-working.png` | Frame at 56 s; 256 colours |
| `images/interface/session-stopped.png` | Frame at 64 s; 256 colours |
| `images/interface/memory-list-keep-personal.png` | Frame at 222 s; 256 colours |
| The `images/` pictures linked by name | The walkthrough's own, from the run of 7 December; [shots.md](shots.md) gives each source |

Each frame was taken with `ffmpeg -ss <seconds> -i session.mp4 -frames:v 1`, cropped with `crop=2544:1424:8:8` and scaled
with Lanczos; the four over 390 KB were saved with 256 colours. None shows a user name or a browser profile: the
checkout in the form is `C:\code\what-can-i-cook`, and the home store is written `~\.constellate\home`.
