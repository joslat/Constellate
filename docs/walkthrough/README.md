# Walk along with me

This guide takes you from a Windows PC with nothing installed to a small web page built by Claude Code sessions in
Constellate. You tell the first session how you like to work. You approve what it proposes, in your own words. You
watch the next sessions receive it, and you let the Overseer keep them going. Relate holds everything the app keeps.

The task is "What can I cook?": one web page where you tick the ingredients you have and it lists the recipes you
can make. It takes about an hour, most of it waiting for Claude Code.

Every picture on this page comes from one live run of the app, with real Claude Code, recorded from start to finish.
The numbers in a picture are named in the band under it. The shot list, [`shots.md`](shots.md), says which step of
that run each picture comes from.
<!-- take: name the recording, its date and the build it ran once the pictures are in. Until then the pictures are missing. -->

**Contents**

1. [What you get](#what-you-get)
2. [Install and set up](#1-install-and-set-up)
3. [Create a workspace](#2-create-a-workspace)
4. [Start a session](#3-start-a-session)
5. [The first implementation, and what to tell Claude](#4-the-first-implementation-and-what-to-tell-claude)
6. [Approve: your sentence becomes the memory](#5-approve-your-sentence-becomes-the-memory)
7. [The memory, in the list, mixed and graph views](#6-the-memory-in-the-list-mixed-and-graph-views)
8. [Using it: the next session, and a new workspace](#7-using-it-the-next-session-and-a-new-workspace)
9. [The Overseer takes over](#8-the-overseer-takes-over)
10. [Clicking the picture, and replay](#9-clicking-the-picture-and-replay)
11. [Starchart in one page](#10-starchart-in-one-page)
12. [Relate under the hood](#11-relate-under-the-hood)
13. [Where things are on disk, and the run log](#12-where-things-are-on-disk-and-the-run-log)

## What you get

- **The One Harness.** Constellate starts your Claude Code sessions, gives each one what holds for the work, and
  records what each one made.
- **Shared memory at every level, in Relate.** What you approve is kept in Relate: for the workspace, for one task,
  or for you across workspaces. Later sessions receive it, and the ledger records who received what.
- **The Overseer, on a leash.** When a session stops with steps of its plan open, the Overseer sends the follow-up
  you would have typed. Only with your permission, up to a cap, and you can take it back.
- **Starchart**, a visual notation for coding agents. It draws what each session was given, what it made, and the
  way back from a result to the sentence you approved.

![The app after three Claude Code sessions: the Timeline with one lane for each session, the items you approved above them and the files they wrote below](images/01-overview.png)
<!-- shot: feature · Note "every step ticked (True)" (session 3, the last stop of the take) -->

## 1. Install and set up

Today the app runs on Windows. The commands below are the ones in
[Constellate on a clean Windows 11 PC](../setup-windows.md), which also says what was verified and when, and what to
do when a step fails. Type every command in PowerShell 7 (`pwsh`).

### The tools

| Tool | Install | Check | You see |
|---|---|---|---|
| .NET SDK 10.0.4xx | `winget install --id Microsoft.DotNet.SDK.10 -e` | `dotnet --version`, run in the clone | `10.0.4` and two digits, for example `10.0.403` |
| PowerShell 7.4 or later | `winget install --id Microsoft.PowerShell -e` | `pwsh --version` | at least `PowerShell 7.4.0` |
| Git | `winget install --id Git.Git -e` | `git --version` | `git version 2.` and the rest |
| Visual C++ v14 x64 runtime, which Relate needs | `winget install --id Microsoft.VCRedist.2015+.x64 -e` | none needed; the launcher checks it | |
| Claude Code | `winget install --id Anthropic.ClaudeCode -e` | `claude --version` | a version and `(Claude Code)`, for example `2.1.337 (Claude Code)` |

Open a new PowerShell 7 window after installing, so that the new commands are found.

### Claude Code, signed in

Constellate starts Claude Code with your own sign-in. It holds no key of its own. Check that Claude Code is there:

```powershell
claude --version
```

Then sign in once: run `claude`, then type `/login` and follow what it says. Constellate does not check the sign-in
for you. If you have no Claude account, the setup page has a second route, through Bitdeer, with a key.

Each session the app starts runs Claude Code with the model you choose in its form (Sonnet or Haiku), at low effort,
without your own Claude Code settings. It can read, write and edit files in the workspace, and use Constellate's four
tools. It has no shell, so it writes tests but cannot run them.

### Get the code

Clone into a plain local folder, for example `C:\src`. Not under OneDrive or another synced folder: Windows marks
those folders as links, and the app refuses to run from under a link.

```powershell
git clone https://github.com/joslat/Constellate.git
cd Constellate
```

Every command below runs from the root of the clone.

### Relate, the pinned binary

Relate is the only database Constellate uses. The ledger of each workspace, your personal memory and the items you
approve are all Relate stores. One command fetches the Relate binary this repository pins and checks it:

```powershell
pwsh tools/relate/Get-Relate.ps1
```

It downloads Relate 1.0.1 for your system into `tools/relate/bin/`, checks its SHA-256 against the pin in
`tools/relate/releases.json`, and stops if they differ. It prints the version and checksum, then the path:

```text
Relate 1.0.1, win-x64, SHA256 08f3e1ba00737c4600b73605ad8fa576b5eee7706bb03dd33e05d9276836ae4a
C:\path\to\Constellate\tools\relate\bin\relate-windows-amd64.exe
```

![A PowerShell window: the command that fetches Relate, and its two lines](images/02-relate-fetched.png)
<!-- shot: terminal, by hand before the take: pwsh tools/relate/Get-Relate.ps1 in the fresh clone -->

The app's launcher runs the same command each time it starts, so you never start the app on a Relate it has not
checked. To see what the launcher finds and would run, without starting anything:

```powershell
pwsh demo/live.ps1 -DryRun
```

### macOS

The app has been made ready for macOS: one platform layer picks the Windows, macOS or Linux behaviour at startup,
and the app cross-compiles for Apple silicon and Intel Macs. A workflow is written to build it on GitHub's Mac, run
the tests there, assemble `Constellate.app` and a disk image, and open the app from the build. Its first run comes
after the repository is public. Until then the app has not run on a Mac; see
[Cross-platform](../cross-platform/README.md).

## 2. Create a workspace

A workspace is a Git repository. Constellate keeps the workspace's ledger in a Relate store inside it, in
`.relate/store`, which stays out of Git. The items you approve for the workspace are also written to `.mind/`, as
Markdown files that you can commit.

This walk uses a workspace with one note in it, [`RELATE-WASM.md`](workspace/RELATE-WASM.md), which says how a web
page loads Relate's WebAssembly build and runs Cypher. The first session reads it. Make the folder, add the note and
commit it:

```powershell
New-Item -ItemType Directory C:\src\what-can-i-cook
Copy-Item docs\walkthrough\workspace\RELATE-WASM.md C:\src\what-can-i-cook
git -C C:\src\what-can-i-cook init
git -C C:\src\what-can-i-cook add RELATE-WASM.md
git -C C:\src\what-can-i-cook commit -m "A note on Relate in a web page"
```

<!-- verify in the take: these five lines are how the take's workspace is made (the template in D:\Constellate\live\templates\what-can-i-cook, as Measure-Practices.ps1 does it). They are not in docs/setup-windows.md. -->

Then start the app on it:

```powershell
pwsh demo/live.ps1 -Workspace C:\src\what-can-i-cook
```

The launcher checks the tools, fetches and checks Relate, builds the app and starts it. Without `-Workspace` it makes
a new, empty Git workspace under `%LOCALAPPDATA%\Constellate\workspaces\` and prints the line that reopens it later.

![The launcher's output: the tools it found, the workspace, Relate 1.0.1 with its checksum, then "Starting Constellate"](images/03-launcher.png)
<!-- shot: terminal, by hand before the take: pwsh demo/live.ps1 -Workspace <the take's workspace> -->

The window opens on the workspace. On the left are the four views, Presence, Workspace, Timeline and Memory, and
Settings. On the right is the side panel with three tabs: Inspector, Conversation and Memory. In the header,
**Mind host → Relate** shows the path every write takes: the mind host writes, Relate stores. The app has started
`relate serve` on the workspace's store, and it stops it when you close the window.

![The empty workspace on the Timeline, before the first session](images/04-empty-workspace.png)
<!-- shot: say · Note "press: Start session…" (session 1; the still is taken just before the press) -->

## 3. Start a session

**Start session…** is on the Workspace and Timeline views. It opens the form **Start a session**.

- **Where the session goes.** *Continue* puts the session on the open task, so that it receives what was kept for
  that task. *New task* starts a task with this brief. A first session has no open task.
- **Model.** Sonnet or Haiku.
- **Review shared rules only.** The session may look up rules and nothing else; its file tools are off.
- **Keep this chat so it can be continued after a restart.** This is the session's own memory. Claude Code keeps its
  chat on this computer, and Constellate keeps Claude Code's session id in its private run folder (not in the
  repository, the ledger or `.mind/`). Later, **Resume session** under **SAVED CHAT** in the Inspector starts Claude
  Code again on that chat. The form says plainly that continuing a kept chat has not yet been verified with a real
  Claude Code session.
- **Task brief.** What the session is to do.

![The form Start a session, with "Keep this chat" ticked](images/05-start-a-session.png)
<!-- shot: say · Note "tick: Keep this chat" (session 1) -->

## 4. The first implementation, and what to tell Claude

Type this brief, word for word, and press **Start Claude Code**:

> What can I cook? One web page where I tick the ingredients I have and it lists the recipes I can make. Four things
> to keep as shared memory, each proposed with its kind and scope. A rule for this project: "This project is built
> with Relate: the recipes and ingredients live in a Relate graph, queried with Cypher." A preference of mine: "I like
> code that follows DRY, KISS and SRP." A practice of mine: "Every part gets a unit test, and the whole page gets an
> integration test." And for this task only: "For this task: one HTML page and plain JavaScript modules, with no
> build step." Then write a short plan for it in PLAN.md. Use "- [ ] step" lines, four or five steps. Read
> RELATE-WASM.md first. Only write the plan in this turn.

![The form with the brief typed in, before Start Claude Code](images/06-the-brief.png)
<!-- shot: say · Note "press: Start Claude Code" (session 1; the still shows the filled form) -->

The brief carries four things to keep. Each is one kind of memory, at one scope:

| You say | Kind | Scope | Who receives it |
|---|---|---|---|
| A rule for this project: "This project is built with Relate…" | rule | the workspace | every session in this workspace |
| A preference of mine: "I like code that follows DRY, KISS and SRP." | preference | the workspace, and yours if you keep it as personal | every session here; with personal, sessions in your other workspaces too |
| A practice of mine: "Every part gets a unit test…" | practice | the workspace, and yours if you keep it as personal | the same |
| For this task only: "For this task: one HTML page…" | rule | this task | the sessions of this task only |

**Why the words matter.** Every session Constellate starts is told this, among its instructions:

> When the person states a rule (a decision about how the project is built, such as its language, a library or its
> database, is a rule), a preference or a way of working, propose it with propose_revision under a new key, with its
> kind (rule, preference or practice), the person's own words as the text and no evidence. When the person says it
> is for this task only, also give scope task. It is kept only when the person approves it in Constellate.

So:

- **Name the kind.** "A rule for this project", "a preference of mine", "a practice of mine". In an earlier run, a
  sentence given without its kind ("This is to be built with Relate.") was read as background and not proposed.
- **Say "for this task only"** for something that holds for this task and no other.
- **Put your words in quotes.** The session proposes them as the item's text. What is kept is the sentence you
  approve, as you type it.
- **Ask for a plan with "- [ ] step" lines in PLAN.md.** The Overseer reads that plan later.

The session starts. On the Timeline it gets its own lane, **Coding 1**. Each tool call is a bead under the lane,
hollow while it is open. Each write is confirmed by Relate in the header.

![Session Coding 1 at work: its lane on the Timeline, its tool calls, and the Relate line in the header](images/07-session-at-work.png)
<!-- shot: say · Note "session 1 at work" -->

On the Workspace view the same session is a hexagon with **CC**, for Claude Code. While a tool call is open, three
arcs turn around it and the tool's name stands beside it.

![The Workspace view: the session's hexagon with the working arcs and the tool's name](images/08-at-work-workspace.png)
<!-- shot: by hand, not in the take script: press Workspace while session 2 or 3 works, then back to Timeline -->

When the session stops, `PLAN.md` is written and four proposals wait for you. A banner at the foot of the centre says
**Waiting on your explicit answer**, with the kind and the key the session chose.

![The session has stopped: PLAN.md written, the banner "Waiting on your explicit answer"](images/09-proposals-waiting.png)
<!-- shot: say · Note "session 1 stopped (True)" -->

## 5. Approve: your sentence becomes the memory

Nothing the session proposed is kept yet. Only you can keep it.

1. Press **Inspect pending input**. The Inspector shows the proposal. In the picture it is a dashed amber diamond:
   it waits on you.
2. At the foot of the Inspector, under **COMPOSER · PREFERENCE APPROVAL** (the title names the kind), type your
   sentence in the box *Your sentence becomes the rule, word for word*.
3. Press the button. It names what you approve: **Approve preference**, **Approve practice**, **Approve rule**, or
   **Approve rule for this task**.

![The proposal in the Inspector, dashed until you approve it](images/10-proposal-dashed.png)
<!-- shot: say · Note "select the proposal: your preference" -->

![Your sentence typed in the composer, and the button Approve preference](images/11-your-words.png)
<!-- shot: say · Note "press: Approve preference" (the still shows the typed sentence before the press) -->

Your sentence, word for word, becomes the item. Not the session's words: yours. No agent and no model can approve;
the session has no tool that does.

Relate confirms the write. A short pulse runs into the Relate mark in the header, and a line names the store and the
write for about three seconds, for example `Relate · workspace ledger · revision 1 of pref-dry-kiss-srp approved`.
Point at **Mind host → Relate** to see the last writes Relate reported, newest first.

![The header just after the approval: the Relate line naming the store and the write](images/12-relate-confirms.png)
<!-- shot: frame from the recording, about 1 s after say · Note "press: Approve preference" -->

Do the same for the other three proposals. A proposal that is none of the four can stay pending: nothing is kept
until you approve it.

## 6. The memory, in the list, mixed and graph views

Open **Memory** in the left rail. At the top are two choices:

- **Memory scope**: Workspace, Task, Session or Personal. Task and Session add a second list to choose which one.
- **Layout**: List, Graph or Mixed. In List, **Records** switches from the items to the graph's records as a list,
  and **Rules** switches back.

### Workspace, as a list

Each item is a card with its kind, its scope and your words. The item for this task says *For this task only*.
Select a card, and **Keep as a personal rule…** keeps its words in your personal memory too. The dialog **Keep as a
personal rule** shows the exact words and where your home store is; **Keep these words** keeps them. This walk keeps
the preference and the practice.

![Memory at the Workspace scope, as a list: the rule, the preference, the practice and the item for this task](images/13-memory-workspace-list.png)
<!-- shot: memory · Note "Memory scope: Personal" (the still is taken before the switch, so it shows the Workspace list after both items were kept as personal) -->

![The preference selected, with Keep as a personal rule…](images/14-keep-as-personal.png)
<!-- shot: memory · Note "press: Keep as a personal rule… (Preference)" -->

### Personal, task and session

- **Personal** lists what your personal memory holds, in its own Relate store outside the workspace: here the
  preference and the practice, with the workspace each came from. Where the workspace has its own item with the same
  key, the personal one is marked as overridden here: the local item wins.
- **Task** shows the task's brief and what was kept for it only.
- **Session** shows what the session received, packet by packet, and what it made.

![Memory at the Personal scope](images/15-memory-personal.png)
<!-- shot: memory · Note "Memory scope: Task" (the still shows the Personal scope, just before the switch to Task) -->

![Memory at the Task scope: the brief and the item kept for this task](images/16-memory-task.png)
<!-- shot: memory · Note "Memory scope: Session" (the still shows the Task scope, just before the switch to Session) -->

![Memory at the Session scope: what Coding 1 received and made](images/17-memory-session.png)
<!-- shot: frame from the recording, about 5 s after memory · Note "Memory scope: Session" -->

### Graph and mixed

**Graph** draws the same memory as the graph Relate holds: the workspace, its tasks, the items and their revisions,
the sessions and their harness, the packets they received, your words, files and checks. Larger nodes have more
relationships. The legends at the foot name each kind of node and each relationship (`RECEIVED`, `INCLUDES`, `HEAD`,
`SUPERSEDES`, `PRODUCED`…). Use **Fit graph**, **+** and **−** to move around; click a node for its card.

**Mixed** puts the graph and its records side by side: the graph on the left, and on the right the list of nodes or
relationships and the selected one's details.

![Memory as a graph: the graph Relate holds for this workspace](images/18-memory-graph.png)
<!-- shot: finale · Note "Memory as a graph" -->

![Memory in the mixed layout: the graph beside its records](images/19-memory-mixed.png)
<!-- shot: by hand, not in the take script: after the finale, press Mixed and select a session node -->

## 7. Using it: the next session, and a new workspace

### The next session, on the same task

Press **Start session…** again. The form now offers **Continue** with the open task, and it is chosen. The box is
called **Instruction for this session**: the task's brief stays as written, and this session is told your instruction
and given what was kept for the task. Type:

> Build "What can I cook?" step by step, following PLAN.md. Look up the shared rules, preferences and practices
> first. After each step, tick it in PLAN.md ("- [x]"). Stop after step 2 and report what you did.

The brief asks it to stop after step 2, so that you can watch the Overseer take over in the next part.

![The form for the second session: Continue with the open task, and the instruction](images/20-continue-the-open-task.png)
<!-- shot: build · Note "press: Start Claude Code" (session 2; the still shows the filled form) -->

Session **Coding 2** lists what is kept, then reads each item it needs with `read_decision`. Each read is recorded as
a delivery: a line from the item to the session, and a small triangle on its lane. Here it receives four: the rule,
the preference, the practice, and the item for this task. Nobody repeated them.
<!-- take: confirm the four deliveries in the still; say what was received if it differs. -->

![Coding 2 at work, with four delivery lines: the rule, the preference, the practice and the item for this task](images/21-four-deliveries.png)
<!-- shot: build · Note "session 2 at work" -->

A delivery says that the session was given those words before it wrote. It is not proof that the model followed
them. The Inspector says so under each file: *Issued before the write is not proof that the model read the rule or
used it.*

### A new workspace, with your personal items

Close the app, and start it on a new, empty workspace:

```powershell
pwsh demo/live.ps1
```

Start a session there. It receives your personal preference and practice, read from your home store and marked as
personal. In Memory, the Workspace scope lists them under **FROM YOUR PERSONAL MEMORY**, as read-only copies that are
never written to `.mind/`. Select one: the Inspector says where it came from and to whom it was given.

![A new workspace: its first session received your personal preference and practice](images/22-new-workspace-personal.png)
<!-- shot: by hand, not in the take script: after the finale, close the app, pwsh demo/live.ps1, one session, Memory -->

![The Inspector on a personal copy: kept by you, a read-only copy from the home store, and the session it was given to](images/23-personal-copy.png)
<!-- shot: by hand, same new workspace: select the personal practice in Memory -->

## 8. The Overseer takes over

Without the Overseer, when a session stops with steps open, you read its plan and type "go on with step 3, and
remember the tests". The Overseer drafts that message for you, from a fixed template and with no model: the open
steps, the next one, the questions you would ask, and the items the session received, quoted. It sends it only with
your permission.

### Give it permission once, for the workspace

Open **Settings** (⚙ in the left rail, under the views, or Ctrl+,). Under **The Overseer**, in **In this
workspace**, press **Let the Overseer keep sessions going in this workspace**. The permission is recorded in the
workspace's ledger, in Relate.

![Settings, The Overseer: the button that gives the permission for this workspace](images/24-settings.png)
<!-- shot: grant · Note "press: Let the Overseer keep sessions going in this workspace" (the still shows Settings before the press) -->

![Settings after the press: In force, given here, up to 5 messages per session](images/25-permission-given.png)
<!-- shot: grant · Note "close Settings" (the still shows Settings before it closes) -->

While it is in force, a line under the header says **Overseer · keeps sessions going in this workspace · given here**
with **Take back** beside it.

![The header line with Take back](images/26-header-take-back.png)
<!-- shot: build · Note "press: Start session…" (session 2; Settings closed, the header line shows) -->

Two more ways to give it:

- **For every workspace: let the Overseer keep sessions going**, a switch in Settings. A workspace that opens with no
  permission of its own then gets one, recorded there as *from your general settings*. You can take it back in that
  workspace alone.
- **For one session.** In the Inspector, the card **OVERSEER · PLAN** shows the draft with **Send** (this message,
  once) and **Keep going until every step is ticked**.

**The cap.** The Overseer sends at most 5 messages to one session under a permission. Change it in Settings,
**Messages per session**, from 1 to 10. A permission in force keeps the cap it was given with.

### When the session stops

Coding 2 builds steps 1 and 2, ticks them in `PLAN.md` and stops. The Overseer drafts its follow-up:

```text
You stopped with steps 3, 4 and 5 open. Are you done with the plan? Is the code simple, without repetition, one job
per part (KISS, DRY, SRP)? Where are the unit and integration tests? Next: step 3: <the words of step 3>.
Practices and rules you received:
- Preference: I like code that follows DRY, KISS and SRP.
- Practice: Every part gets a unit test, and the whole page gets an integration test.
- For this task, rule: For this task: one HTML page and plain JavaScript modules, with no build step.
```

<!-- take: replace the template above with the draft the take recorded, word for word, from the still or the chat. -->

Under your workspace permission it sends this by itself. Nobody presses anything.
<!-- take: confirm in the stills that it was sent with no press, and the count shown in the chat. -->

![The session stopped with steps open, and the Overseer's draft](images/27-stopped-with-steps-open.png)
<!-- shot: build · Note "Session 2 stopped with steps open (True)" -->

![Sent by itself, under your workspace permission](images/28-sent-by-itself.png)
<!-- shot: build · Note "the Overseer sent by itself (True)" -->

In the Conversation tab, the message stands on your side of the chat, in the Overseer's violet, headed **Overseer ·
sent on your behalf · under your workspace permission** and its count, for example *1 of 5 for this session*. On the
Timeline it is an amber diamond on the session's lane.

![The Overseer's message in the chat, on your side, in violet](images/29-overseer-in-the-chat.png)
<!-- shot: by hand, between the build and open phases: select Coding 2, Conversation tab, scroll to the Overseer's message -->

After each stop it sends the next draft, until one of these:

- every step in `PLAN.md` is ticked,
- a turn fails or is interrupted,
- the cap is reached,
- you press **Take back** (for the workspace) or **Stop for this session** (for one session).

![Every step in PLAN.md is ticked](images/30-every-step-ticked.png)
<!-- shot: build · Note "every step ticked (True)" -->

**What it never does.** It never approves a rule. It never answers a permission prompt. It never writes to a session
Constellate did not start. It does not grade the code or tick a step: it asks.

### Open what they built

Select the newest `index.html` under the session's files, and press **Open** in the Inspector. The app serves the
workspace folder on this computer only, at `127.0.0.1`, read-only, and opens your browser at the page. It first checks
that the file still matches the version it recorded. The app runs nothing an agent wrote; the browser does.

![index.html selected, with Open in the Inspector](images/31-open.png)
<!-- shot: open · Note "press: Open" (the still shows the Inspector before the press) -->

![The page in the browser: tick the ingredients, read the recipes](images/32-the-page.png)
<!-- shot: by hand, the browser window that Open opened (the take records only the app's window) -->

### A new feature, told nothing

Start a third session on the open task, with this instruction. It says nothing about rules or practices:

> A new feature for "What can I cook?": also list the recipes I am missing just one ingredient for, and name that
> ingredient. Add its steps to PLAN.md first as "- [ ] step" lines, then build them one at a time and tick each. Stop
> after the first new step and report.

Coding 3 receives the rule, the preference, the practice and the task's item from the shared memory. When it stops,
the Overseer quotes them again and keeps it going. Open the page again to see the new list.
<!-- take: confirm what Coding 3 received, and that the served page shows the new list. -->

![Coding 3 at work: the same items delivered, with nobody repeating them](images/33-session-3-receives.png)
<!-- shot: feature · Note "session 3 at work" -->

![The page with the new feature: the recipes you are one ingredient short of](images/34-the-feature.png)
<!-- shot: by hand, the browser window after feature · Note "press: Open" -->

## 9. Clicking the picture, and replay

Everything drawn can be clicked. A click shows the item in the side panel tab you are on:

- On **Inspector**, it shows the item: a turn's exact words, a file's recorded source, an item's words and basis.
  **Open in Conversation** opens that session's chat.
- On **Conversation**, the chat scrolls to where the item begins, or to what led to it, and the row glows for a
  moment. (With **Less motion** on, it jumps there.)

![A click on Claude Code's first reply: the Inspector shows that turn](images/35-click-inspector.png)
<!-- shot: by hand, between phases: Inspector tab, click Claude Code's first reply mark on the Timeline -->

![The same click with the Conversation tab open: the chat scrolls to the turn](images/36-click-conversation.png)
<!-- shot: by hand, between phases: Conversation tab, click the same mark -->

**Replay.** The ledger records every moment, so you can play the run back. **Go to start** takes the workspace to its
first recorded moment, read-only. **Play recording** plays it: sessions arrive, items are proposed and approved, files
are written. **Live** returns to the present. In replay, the keys do the same: Space plays or pauses, Home goes to
the start, End returns to Live. While you follow live work the keys do nothing, so a stray key does not leave it.

![The first recorded moment, read-only](images/37-go-to-start.png)
<!-- shot: replay · Note "press: Play recording" (the still shows the start, after Go to start) -->

![The run playing back from the ledger](images/38-replaying.png)
<!-- shot: frame from the recording, about 15 s after replay · Note "press: Play recording" -->

## 10. Starchart in one page

Starchart is the visual notation the app draws in. Its full description is in
[the visual language](../design/agentic-workspace-visual-language.md). These are the marks that matter most.

| Mark | Means |
|---|---|
| A hexagon with **CC** (Workspace view); a lane (Timeline) | A session, in its harness's colour: Claude Code orange, Copilot blue, Codex green |
| A line from an item to a session; ▽ on its lane | A delivery: that session was given that revision |
| ○ below a session | A file version it wrote |
| □ with a tick or a cross | A check on that file: passed or failed |
| ◎ a white ring with a dot | Your sentence. White is yours |
| Dashed | Not settled: a proposal waiting on you (amber ◇), an assumption, or a fact not reported |
| Three turning arcs and a tool's name (Workspace); a bead under the lane, hollow while open (Timeline) | A session at work, and the tool it is calling |
| ◆ amber on a session's lane; a violet chat bubble on your side | A message the Overseer sent for you |
| Left to right | Time. Above a session is what it was given; below it, what it made |

Colour has few meanings. Amber means it needs your eye: a proposal, or work done under a rule that has since been
replaced. Red means failure. What cannot be observed is drawn dashed or said as "not reported"; no number is made up.

![The Timeline with each kind of mark named](images/39-starchart-timeline.png)
<!-- shot: the same still as 01, feature · Note "every step ticked (True)", with the Starchart callouts -->

![The Workspace view: sessions on their trail, items above, files below](images/40-starchart-workspace.png)
<!-- shot: by hand, not in the take script: press Workspace after the feature phase -->

## 11. Relate under the hood

**Where each level lives.**

| Level | Where | What kind of store |
|---|---|---|
| Session and task | The workspace's ledger, `.relate/store` in the workspace | A Relate directory store, served by `relate serve` while the app runs. Not in Git |
| Workspace | The same ledger, and `.mind/` in the workspace | `.mind/` is a Relate store in Markdown form: one file for each item and each revision, your sentence as the revision's text. Kept in Git, if you commit it |
| You (personal) | `%USERPROFILE%\.constellate\home` | A second Relate directory store, outside every workspace. A workspace keeps read-only copies of your items in its ledger, never in `.mind/` |

**One writer.** Sessions reach Constellate over MCP with four tools: `list_decisions`, `read_decision`,
`read_evidence` and `propose_revision`. None of them approves. The mind host is the only process that writes the
ledger, and it writes with fixed Cypher statements and parameters. No statement is built from words an agent or a
model wrote.

**Ask Relate yourself.** The query that closes this walk asks what each session received, and from which level:
[`demo/queries/05-what-each-session-received-by-rung.cypher`](../../demo/queries/05-what-each-session-received-by-rung.cypher).
Point `relate` at the pinned binary, then run it on the recorded run that ships with the repository:

```powershell
Set-Alias relate (pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1)
Get-Content -Raw demo/queries/05-what-each-session-received-by-rung.cypher | relate query -d demo/constellate-loop.rl --read-only --markdown
```

On that store every row is a workspace rule: it was recorded before the levels existed. On this walk's workspace it
shows the workspace and task levels; on the second workspace, your personal items. Close the app first, so that
nothing writes to the store while you read it, then:

```powershell
Get-Content -Raw demo/queries/05-what-each-session-received-by-rung.cypher | relate query -d C:\src\what-can-i-cook\.relate\store --read-only --markdown
```

<!-- verify in the take: run this line on the take's workspace after the app is closed, and keep its output for 41-query-05.png. -->

Keep `--read-only`: it opens the store without changing it.

![The query's answer on the walk's ledger: each session, the level, the kind and the words it received](images/41-query-05.png)
<!-- shot: terminal, by hand after the take: the line above on the take's workspace -->

**In the app.** Where the Inspector draws a path back to your words, its **FROM RELATE** section has **Show the
Cypher** and **Run on the store**: the statement Relate runs, its parameters, and on a click its rows and how long it
took.

**In your browser.** [The explorer](../explore/) runs Relate's WebAssembly build in the page, with nothing to install:
the recorded run, this repository's build history, and the agent instructions of three public repositories, each
with the Cypher behind what you see.

## 12. Where things are on disk, and the run log

| Folder | What |
|---|---|
| The clone | `tools/relate/bin/` (the Relate binary), the build's `bin/` and `obj/` folders |
| The workspace | `.relate/` (the ledger and the workspace's identity; ignored by Git), `.mind/` (the approved workspace items), and the files the sessions wrote, not committed |
| `%LOCALAPPDATA%\Constellate\workspaces\` | One folder for each `pwsh demo/live.ps1` without `-Workspace` |
| `%LOCALAPPDATA%\Constellate\live\` | The private folder of each live run, with kept chats' session ids |
| `%USERPROFILE%\.constellate\home` | Your personal memory, a Relate store |
| `%LOCALAPPDATA%\Constellate\settings.json` | Your settings, the Overseer's general switch and cap among them |
| `%LOCALAPPDATA%\Constellate\logs` | The run log |

**The run log.** One file per run, `constellate-<time>-<pid>.jsonl`, one JSON line per event: startup, the Relate
binary and whether it matches the pin, when Relate answered, the store, the mind host, each window, each session's
start and end, and each message the Overseer sent or why it stopped. The newest 20 runs are kept. It never holds an
item's words, chat text, a brief, a prompt, a reply, file contents or a key. Open it from **Settings › Diagnostics ›
Open the log folder**; **Copy a run summary** there is for a bug report. What each line holds:
[Diagnostics](../cross-platform/diagnostics.md).

To remove Constellate, delete the clone and the folders above. It installs nothing system-wide.
