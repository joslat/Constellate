# Walk along with me

This guide takes you from a Windows PC with nothing installed to a small web page built by Claude Code sessions in
Constellate. You tell the first session how you like to work. You approve what it proposes, in your own words. You
watch the next sessions receive it, and you let the Overseer keep them going. Relate holds everything the app keeps.

The task is "What can I cook?": one web page where you tick the ingredients you have and it lists the recipes you
can make. Allow about an hour, most of it installing and waiting for Claude Code. In the run shown here, the three
sessions took about eleven minutes, from 20:12 to 20:23 UTC.

Every picture on this page but three is a still or a frame of one live run of the app, with real Claude Code, recorded from
start to finish on 7 December 2026. The app was built from commit `3f78f18` of this repository (version 1.0.0); the
first session ran `claude-sonnet-5-5`, as Claude Code reported at startup. In the pictures the workspace is called
`take-8dec-b`. The numbers in a picture are named in the band under it, and the band says which moment of
the run it shows; [`shots.md`](shots.md) lists every picture's source. In that run an operating script pressed the
buttons and typed into the boxes, on the owner's standing instruction; every sentence it approved is the owner's.
In normal use you type and press yourself. The run's ledger ships with this repository as
[`demo/walkthrough.rl`](../../demo/walkthrough.rl), a Relate store you can query (part 11).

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

![The app at the end of the run: the Timeline with one lane for each of three Claude Code sessions, the items you approved above them and the files they wrote below](images/01-overview.png)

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
tools. It has no shell, so it writes tests but cannot run them. The sessions in the pictures said so in their reports.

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

*No picture of this step in the 7 December take: the recording shows the app's window only. The run log of that run
records the same binary: Relate 1.0.1, win-x64, this SHA-256, matching the pin.*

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

The workspace in the pictures was made the same way: one commit, "A note on Relate in a web page", holding this
same `RELATE-WASM.md`.

Then start the app on it:

```powershell
pwsh demo/live.ps1 -Workspace C:\src\what-can-i-cook
```

The launcher checks the tools, fetches and checks Relate, builds the app and starts it. Without `-Workspace` it makes
a new, empty Git workspace under `%LOCALAPPDATA%\Constellate\workspaces\` and prints the line that reopens it later.

*No picture of this step in the 7 December take: the recording shows the app's window only, not the launcher's.*

The window opens on the workspace. On the left are the four views, Presence, Workspace, Timeline and Memory, and
Settings. On the right is the side panel with three tabs: Inspector, Conversation and Memory. In the header,
**Mind host → Relate** shows the path every write takes: the mind host writes, Relate stores. The app has started
`relate serve` on the workspace's store, and it stops it when you close the window.

![The new workspace on the Timeline, before the first session](images/04-empty-workspace.png)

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

![The form Start a session, as it opened for the first session](images/05-start-a-session.png)

The picture is the form as it opened; the recording holds no frame of it filled in. In the run, **Keep this chat**
was ticked for the first session, and when that session's Claude Code exited, the Timeline said *Claude Code process
exited. The chat is kept.* (the picture of the header with **Take back**).

## 4. The first implementation, and what to tell Claude

Type this brief, word for word, and press **Start Claude Code**:

> What can I cook? One web page where I tick the ingredients I have and it lists the recipes I can make. Four things
> to keep as shared memory, each proposed with its kind and scope. A rule for this project: "This project is built
> with Relate: the recipes and ingredients live in a Relate graph, queried with Cypher." A preference of mine: "I like
> code that follows DRY, KISS and SRP." A practice of mine: "Every part gets a unit test, and the whole page gets an
> integration test." And for this task only: "For this task: one HTML page and plain JavaScript modules, with no
> build step." Then write a short plan for it in PLAN.md. Use "- [ ] step" lines, four or five steps. Read
> RELATE-WASM.md first. Only write the plan in this turn.

![The brief, word for word, in the Inspector of the first session](images/06-the-brief.png)

The Inspector shows the brief exactly as the session received it. The brief carries four things to keep. Each is one
kind of memory, at one scope:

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
hollow while it is open. Each write is confirmed by Relate in the header: in the picture, *Relate · workspace ledger ·
session Coding 1 · an observation kept without rule facts*.

![Session Coding 1 at work: its lane on the Timeline, a tool call, and the Relate line in the header](images/07-session-at-work.png)

On the Workspace view's **Activity** tab the same session is a hexagon with **CC**, for Claude Code. While a tool call
is open, three arcs turn around it and the tool's name stands beside it.

*No picture of this step in the 7 December take: when the run opened the Workspace view, it showed its **Tasks**
tab, which lists the open task.*

When the session stops, `PLAN.md` is written and its proposals wait for you. A banner at the foot of the centre says
**Waiting on your explicit answer**, with the key the session chose.

![The session has stopped: PLAN.md written, two proposals waiting](images/09-proposals-waiting.png)

**Two proposals, not four.** In the run, Coding 1 proposed only the project rule and the item for this task. The
preference and the practice were already in the owner's personal memory, kept in an earlier workspace on 7 December,
and this new workspace gave them to the session when it read them. It said so while it worked: *"The preference and
practice are already saved and approved with your exact words, so I'll only propose the other two."* Part 7 shows
its chat (the picture of session 1's chat). With an empty personal memory, the brief asks for all four to be proposed; approve each one
as below.

## 5. Approve: your sentence becomes the memory

Nothing the session proposed is kept yet. Only you can keep it.

1. Press **Inspect pending input**. The Inspector shows the proposal: *not approved*, *Basis: agent-inferred*. On
   the lane it is drawn dashed, in amber: it waits on you.
2. At the foot of the Inspector the composer's title names what you are approving, for example **COMPOSER · RULE
   APPROVAL FOR THIS TASK**. Type your sentence in the box *Your sentence becomes the rule, word for word*.
3. Press the button. It names what you approve: **Approve rule**, **Approve rule for this task**, **Approve
   preference** or **Approve practice**.

![The item for this task, proposed by Coding 1, in the Inspector: not approved](images/10-proposal-dashed.png)

![The owner's sentence in the composer, and the button Approve rule for this task](images/11-your-words.png)

In the run, the operating script typed the owner's sentence and pressed the button, on the owner's standing
instruction. In normal use you type the sentence and press **Approve** yourself.

Your sentence, word for word, becomes the item. Not the session's words: yours. No agent and no model can approve;
the session has no tool that does.

Relate confirms the write. A short pulse runs from **Mind host** into the Relate mark in the header, and a line names
the store and the write for about three seconds: here *Relate · workspace ledger · revision 1 of
task-html-plain-js-no-build approved*. Point at **Mind host → Relate** to see the last writes Relate reported, newest
first.

![The header a moment after the approval: the Relate line naming the store and the write, and your sentence on the You lane](images/12-relate-confirms.png)

Do the same for the other proposal, the project rule. Its composer says **COMPOSER · RULE APPROVAL**, its button
**Approve rule**, and Relate's line reads *Relate · workspace ledger · revision 1 of rule-built-with-relate approved*.
A proposal you do not want can stay pending: nothing is kept until you approve it.

## 6. The memory, in the list, mixed and graph views

Open **Memory** in the left rail. At the top are two choices:

- **Memory scope**: Workspace, Task, Session or Personal. Task and Session add a second list to choose which one.
- **Layout**: List, Graph or Mixed. In List, **Records** switches from the items to the graph's records as a list,
  and **Rules** switches back.

### Workspace, as a list

Each item is a card with its kind, its scope and your words. The project rule says *Workspace · shared through
.mind/*; the item for this task says it is kept for that task only. Under **FROM YOUR PERSONAL MEMORY** are the items
this workspace was given from your personal memory: read-only copies, never written to `.mind/`, each with how many
sessions here were given it. In the run these were the preference and the practice. Where the workspace has its own
item with the same key, the personal card says it is overridden here: the workspace's item is given instead.

![Memory at the Workspace scope, as a list: the project rule and the item for this task, approved here, and the practice and the preference from personal memory](images/13-memory-workspace-list.png)

**Keep an item as personal.** Choose the Workspace scope, select an item you approved in your own words, and press
**Keep as a personal rule…** (top right in the picture). The dialog **Keep as a personal rule** shows the exact words
and where your home store is, and says that keeping them changes nothing in the workspace. **Keep these words** keeps
them in your home store; from then on every workspace you open live gives its sessions a read-only copy. That is how
the preference and the practice in the pictures came to be personal, in an earlier workspace.

*No picture of this step in the 7 December take: the items were already personal, so Keep as a personal rule… was
not pressed in it.*

### Personal, task and session

- **Personal** lists what your personal memory holds, in its own Relate store outside the workspace, the home store
  at `~\.constellate\home`: in the run, two personal rules (the preference and the practice, each with the revision
  that was promoted) and the workspaces that home store has seen.
- **Task** shows the task and what was recorded for it. With **Records** on, as in the run, it lists the task, its
  session, the harness it ran on, the packets the session was given and the file it wrote. **Rules** switches back
  to the items.
- **Session** shows what one session received, packet by packet, and what it made.

![Memory at the Personal scope: the home store, its two personal rules, and the workspaces it has seen](images/15-memory-personal.png)

![Memory at the Task scope, with Records on](images/16-memory-task.png)

![Memory at the Session scope: what Coding 1 was given and what it made](images/17-memory-session.png)

### Graph and mixed

**Graph** draws the same memory as the graph Relate holds: the workspace, its tasks, the items and their revisions,
the sessions and their harness, the packets they received, your words, files and checks. Larger nodes have more
relationships. **Node legend** and **Relationship legend** at the foot open to name each kind of node and each
relationship (`RECEIVED`, `INCLUDES`, `HEAD`, `SUPERSEDES`, `PRODUCED`…). Use **Fit graph**, **+** and **−** to move
around; click a node for its card. The picture shows the graph after the first session; by the end of the run it held
three sessions and everything they made.

**Mixed** puts the graph and its records side by side: the graph on the left, and on the right the list of nodes or
relationships and the selected one's details.

![Memory as a graph: the graph Relate holds for this workspace, after the first session](images/18-memory-graph.png)

![Memory in the mixed layout: the graph beside its records, with the project rule's revision selected](images/19-memory-mixed.png)

## 7. Using it: the next session, and a new workspace

### The next session, on the same task

Press **Start session…** again. The form now offers **Continue** with the open task, and it is chosen. The box is
called **Instruction for this session**: the task's brief stays as written, and this session is told your instruction
and given what was kept for the task. Type:

> Build "What can I cook?" step by step, following PLAN.md. Look up the shared rules, preferences and practices
> first. After each step, tick it in PLAN.md ("- [x]"). Stop after step 2 and report what you did.

The brief asks it to stop after step 2, so that you can watch the Overseer take over in the next part.

![The form for the second session: Continue with the open task](images/20-continue-the-open-task.png)

Session **Coding 2** lists what is kept, then reads each item it needs with `read_decision`. Each read is recorded as
a delivery, a small triangle on its lane; several at once are counted on one, *Delivery +3* for four. In the run it
was given four: the project rule, the item for this task, the preference and the practice. The ledger lists them
(query 05 in part 11). Nobody repeated them.

![Coding 2 at work: four deliveries in one burst, its first files, and its instruction in the Inspector](images/21-four-deliveries.png)

A delivery says that the session was given those words before it wrote. It is not proof that the model followed
them. The Inspector says so under each file: *Issued before the write is not proof that the model read the rule or
used it.*

### Your personal items, in a new workspace

The workspace in the pictures was itself new. Its first session, Coding 1, read the preference and the practice from
the owner's personal memory, read-only copies of items kept in an earlier workspace, and proposed only the other two.

![Coding 1's chat: the brief, its two read_decision calls, and its words: the preference and practice are already saved](images/22-personal-items-received.png)

To see it in a workspace of your own once you have kept an item as personal (part 6): close the app, and start it on
a new, empty workspace:

```powershell
pwsh demo/live.ps1
```

Start a session there. It receives your personal items, read from your home store and marked as personal. In Memory,
the Workspace scope lists them under **FROM YOUR PERSONAL MEMORY** (the picture of the Workspace scope's list), as read-only copies that are never
written to `.mind/`. Select one: the Inspector says where it came from and to whom it was given.

*No picture of this step in the 7 December take: no personal copy was selected in it.*

## 8. The Overseer takes over

Without the Overseer, when a session stops with steps open, you read its plan and type "go on with step 3, and
remember the tests". The Overseer drafts that message for you, from a fixed template and with no model: the open
steps, the next one, the questions you would ask, and the practices, preferences and task items the session received, quoted. It sends it only with
your permission.

### Give it permission once, for the workspace

Open **Settings** (⚙ in the left rail, under the views, or Ctrl+,). Under **The Overseer**, in **In this
workspace**, press **Let the Overseer keep sessions going in this workspace**. The permission is recorded in the
workspace's ledger, in Relate. In the run the operating script pressed it, on the owner's standing instruction.

![Settings, The Overseer: the button that gives the permission for this workspace](images/24-settings.png)

![Settings after the press: In force, given here, up to 5 messages per session](images/25-permission-given.png)

While it is in force, a line under the view's title says **Overseer · keeps sessions going in this workspace · given
here** with **Take back** beside it.

![The line with Take back, and above it: Claude Code process exited, the chat is kept](images/26-header-take-back.png)

Two more ways to give it:

- **For every workspace: let the Overseer keep sessions going**, a switch in Settings. A workspace that opens with no
  permission of its own then gets one, recorded there as *from your general settings*. You can take it back in that
  workspace alone.
- **For one session.** In the Inspector, the card **OVERSEER · PLAN** shows the draft with **Send** (this message,
  once) and **Keep going until every step is ticked**.

**The cap.** The Overseer sends at most 5 messages to one session under a permission. Change it in Settings,
**Messages per session**, from 1 to 10. A permission in force keeps the cap it was given with.

### When the session stops

Coding 2 builds steps 1 and 2, ticks them in `PLAN.md` and stops, as its instruction said.

![Coding 2 stopped after step 2: its report, and PLAN.md with step 1 ticked](images/27-stopped-with-steps-open.png)

The Overseer drafts its follow-up from the plan. In the run, this is what it sent, word for word:

> You stopped with steps 3, 4 and 5 open. Are you done with the plan? Is the code simple, without repetition, one
> job per part (KISS, DRY, SRP)? Where are the unit and integration tests? Next: step 3: UI module and `index.html`:
> ingredient checkboxes, a recipe list that updates on each tick; plain JS modules, no build step.<br>
> Practices and rules you received:<br>
> \- Personal practice: Every part gets a unit test, and the whole page gets an integration test.<br>
> \- Personal preference: I like code that follows DRY, KISS and SRP.<br>
> \- For this task, rule: For this task: one HTML page and plain JavaScript modules, with no build step.

Under your workspace permission it sends this by itself. Nobody presses anything. The Inspector records it under
**SESSION COMMANDS**: *Overseer plan follow-up authorized · under your workspace permission, message 1 of 5 for this
session*, then *Claude acknowledged the follow-up*.

![Sent by itself, under your workspace permission: the follow-up in the Inspector, and its amber diamond on Coding 2's lane](images/28-sent-by-itself.png)

In the Conversation tab, the message stands on your side of the chat, in the Overseer's violet, headed **Overseer ·
sent on your behalf · under your workspace permission · 1 of 5 for this session**. On the Timeline it is an amber
diamond on the session's lane. In the run, Claude Code answered: *"Not done. I stopped after step 2 because you told
me to, so steps 3, 4 and 5 are still open. The unit tests and the integration test don't exist yet."* Then it went on
with step 3.

![The Overseer's message in the chat, on your side, in violet, and Claude Code's answer](images/29-overseer-in-the-chat.png)

After each stop it sends the next draft, until one of these:

- every step in `PLAN.md` is ticked,
- a turn fails or is interrupted,
- the cap is reached,
- you press **Take back** (for the workspace) or **Stop for this session** (for one session).

In the run it sent three follow-ups to Coding 2, each turn succeeded, and it stopped by itself when every step of
`PLAN.md` was ticked.

![Every step of PLAN.md ticked: three follow-ups on the lane, the files Coding 2 wrote, tests among them](images/30-every-step-ticked.png)

The sessions wrote unit tests and an integration test, but could not run them: they have no shell. They said so.
Coding 2 reported: *"I can't run anything in this session because Bash is disabled."*

**What it never does.** It never approves a rule. It never answers a permission prompt. It never writes to a session
Constellate did not start. It does not grade the code or tick a step: it asks.

### Open what they built

Select the newest `index.html` under the session's files, and press **Open** in the Inspector. The app serves the
workspace folder on this computer only, at `127.0.0.1`, read-only, and opens your browser at the page. It first checks
that the file still matches the version it recorded. The app runs nothing an agent wrote; the browser does.

![index.html selected, after Open: served from this computer only, and matching its recorded version](images/31-open.png)

The page keeps its recipes and ingredients in its own Relate graph, on Relate's WebAssembly build, loaded as
`RELATE-WASM.md` says, and finds the recipes with a Cypher query that takes the ticked ingredients as a parameter.

![The page in a browser: 13 ingredients; eggs, flour, milk and butter ticked: Pancakes](images/32-the-page.png)

The browser pictures were taken outside the app's window, after the run's Open; the recording holds the app only.

### A new feature, told nothing

Start a third session on the open task, with this instruction. It says nothing about rules or practices:

> A new feature for "What can I cook?": also list the recipes I am missing just one ingredient for, and name that
> ingredient. Add its steps to PLAN.md first as "- [ ] step" lines, then build them one at a time and tick each. Stop
> after the first new step and report.

Coding 3 receives the rule, the item for this task, the preference and the practice from the shared memory: four
deliveries, as the ledger records. When it stopped, the Overseer quoted the practice, the preference and the task's item again and kept it going: four follow-ups
in the run, until all ten steps of `PLAN.md` were ticked. Open the page again to see the new list. With eggs, flour
and milk ticked it says *Just one ingredient away: Pancakes (missing: butter)*; with butter too, *I can cook:
Pancakes* and *Just one ingredient away: Omelette (missing: salt)*.

![Coding 3 at work: four deliveries, nobody repeating them, and its instruction](images/33-session-3-receives.png)

![The page with the new feature: the recipes you are one ingredient short of](images/34-the-feature.png)

> **When an agent gets it wrong** (from an earlier take the same evening, 7 December). In that run, session 2 guessed
> how to load Relate: its `db.js` imported it from an address that does not exist, and the page came up empty.
> Session 3 was told to load it as `RELATE-WASM.md` says and to propose a rule, so that no session guesses again. It
> fixed the page and proposed, under the key `rule-load-relate-per-relate-wasm-md`: *"Load Relate exactly as
> RELATE-WASM.md says; never guess the loader (CDN address, package name or API calls)."* The proposal waited, dashed,
> for the owner; the operating script did not approve it. A session may propose a rule from a mistake it finds; only
> you make it one.
>
> ![From the earlier take: the proposed rule waits for the owner](images/42-earlier-take-pending-rule.png)

## 9. Clicking the picture, and replay

Everything drawn can be clicked. A click shows the item in the side panel tab you are on:

- On **Inspector**, it shows the item: a turn's exact words, a file's recorded source, an item's words and basis.
  **Open in Conversation** opens that session's chat.
- On **Conversation**, the chat scrolls to where the item begins, or to what led to it, and the row glows for a
  moment. (With **Less motion** on, it jumps there.)

*No picture of this step in the 7 December take: no still shows a click with the Inspector tab open. The pictures of a selected proposal and of the opened
file show what the Inspector shows for each.*

![A click on the Overseer's mark with the Conversation tab open: the chat goes to its message](images/36-click-conversation.png)

**Replay.** The ledger records every moment, so you can play the run back. **Go to start** takes the workspace to its
first recorded moment, read-only. **Play recording** plays it: sessions arrive, items are proposed and approved, files
are written, and Relate's line in the header names each write as it is replayed. **Live** returns to the present. In
replay, the keys do the same: Space plays or pauses, Home goes to the start, End returns to Live. While you follow
live work the keys do nothing, so a stray key does not leave it.

![The first recorded moment, read-only](images/37-go-to-start.png)

![The run playing back from the ledger: Coding 2 arrives](images/38-replaying.png)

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
| An amber diamond on a session's lane; a violet chat bubble on your side | A message the Overseer sent for you |
| Amber diamonds just under that lane, beside it | What was recorded of that message: acknowledged, a successful turn |
| Left to right | Time. Above a session is what it was given; below it, what it made |

Colour has few meanings. Amber means it needs your eye: a proposal, or work done under a rule that has since been
replaced. Red means failure. What cannot be observed is drawn dashed or said as "not reported"; no number is made up.
No test result was recorded in this run (no □ on any lane): the sessions could not run their tests. The *Behaviour check*
the Inspector shows for a file, as in the picture of the opened page, is different: Constellate works it out from the
ledger, for example *Rule issued before this file was written: passed*.

![The Timeline at the end of the run, with each kind of mark named](images/39-starchart-timeline.png)

*No picture of this step in the 7 December take: the Workspace view's Activity tab, with its hexagons, was not
opened in it.*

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

**Ask Relate yourself, about this very run.** The ledger of the run in the pictures ships with the repository as
[`demo/walkthrough.rl`](../../demo/walkthrough.rl): the workspace's own Relate store, cloned after the run and checked
for personal data. Point `relate` at the pinned binary, then ask it what is kept at each level:

```powershell
Set-Alias relate (pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1)
Get-Content -Raw demo/queries/06-shared-memory-by-level.cypher | relate query -d demo/walkthrough.rl --read-only --markdown
```

```text
| level       | kind         | item                                  | words                                                                                                         | proposedBy | approvedByYou |
|-------------|--------------|---------------------------------------|---------------------------------------------------------------------------------------------------------------|------------|---------------|
| "task"      | "rule"       | "task-html-plain-js-no-build"         | "For this task: one HTML page and plain JavaScript modules, with no build step."                              | "Coding"   | true          |
| "workspace" | "rule"       | "rule-built-with-relate"              | "This project is built with Relate: the recipes and ingredients live in a Relate graph, queried with Cypher." | "Coding"   | true          |
| "personal"  | "preference" | "pref-dry-kiss-srp"                   | "I like code that follows DRY, KISS and SRP."                                                                 | <null>     | <null>        |
| "personal"  | "practice"   | "practice-unit-and-integration-tests" | "Every part gets a unit test, and the whole page gets an integration test."                                   | <null>     | <null>        |
```

And the Overseer's follow-ups, each sent by itself under the permission given once in Settings:

```powershell
Get-Content -Raw demo/queries/07-the-overseers-follow-ups.cypher | relate query -d demo/walkthrough.rl --read-only --markdown
```

```text
| session    | followUp | sent                                         | result           |
|------------|----------|----------------------------------------------|------------------|
| "Coding 2" | 71       | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 2" | 92       | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 2" | 112      | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 3" | 163      | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 3" | 188      | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 3" | 213      | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 3" | 229      | "by itself, under your workspace permission" | "turn-succeeded" |
```

[`demo/queries/05-what-each-session-received-by-rung.cypher`](../../demo/queries/05-what-each-session-received-by-rung.cypher)
asks what each session received, and from which level. On this store it returns ten rows: Coding 1 the preference
and the practice, from personal memory; Coding 2 and Coding 3 those two, the item for this task and the project rule.

```powershell
Get-Content -Raw demo/queries/05-what-each-session-received-by-rung.cypher | relate query -d demo/walkthrough.rl --read-only --markdown
```

On your own workspace, close the app first, so that nothing writes to the store while you read it, then:

```powershell
Get-Content -Raw demo/queries/05-what-each-session-received-by-rung.cypher | relate query -d C:\src\what-can-i-cook\.relate\store --read-only --markdown
```

Keep `--read-only`: it opens the store without changing it.

*No picture of this step in the 7 December take: the recording shows the app's window only. The outputs above are
the text Relate returns on `demo/walkthrough.rl`.*

**In the app.** Where the Inspector draws a path back to your words, its **FROM RELATE** section has **Show the
Cypher** and **Run on the store** (the picture of a selected proposal): the statement Relate runs, its parameters, and on a click its rows and
how long it took.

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
[Diagnostics](../cross-platform/diagnostics.md). The run in the pictures logged one line for each of the Overseer's
seven messages and, for Coding 2 and Coding 3, one line when it stopped sending: *every step ticked*.

To remove Constellate, delete the clone and the folders above. It installs nothing system-wide.
