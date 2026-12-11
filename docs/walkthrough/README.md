# Walk along with me

I'll take you from a Windows PC with nothing installed to a small web page built by Claude Code sessions in
Constellate. You tell the first session how you like to work and approve what it proposes, in your own words. Then you
watch the next sessions receive it while the Overseer keeps them going. Relate holds everything the app keeps.

The task is "What can I cook?": one web page where you tick the ingredients you have and it lists the recipes you can
make. Allow about an hour, most of it installing and waiting for Claude Code. When I ran it, live with real Claude
Code on 7 December 2026, the three sessions took eleven minutes, from 20:12 to 20:23 UTC. The pictures come from that
run unless they say otherwise ([shots.md](shots.md) gives each source), and its ledger ships as
[`demo/walkthrough.rl`](../../demo/walkthrough.rl), a Relate store you can query (part 13). A script pressed the
buttons and typed into the boxes for me, so every sentence it approved is mine. When you do it, you type and press.

Rather watch it first? The same run is on video: [the fast track](https://youtu.be/VALbFQPISd4), 11 minutes, or [every step at its real pace](https://youtu.be/WHOOaZE6PFk), 20 minutes.

![The Timeline at the end of my run: one lane for each of three Claude Code sessions, the items I approved above them and the files they wrote below](images/01-overview.png)

```mermaid
sequenceDiagram
    actor You
    participant C1 as Coding 1
    participant C2 as Coding 2
    participant C3 as Coding 3
    participant O as Overseer
    participant R as Relate
    You->>C1: a brief with four things to keep
    R-->>C1: preference and practice, from my personal memory
    C1->>You: two proposals, and a plan in PLAN.md
    You->>R: two sentences approved, word for word
    You->>C2: continue the task, stop after step 2
    R-->>C2: four items
    O->>C2: three follow-ups, until every step is ticked
    You->>C3: a new feature, no rules repeated
    R-->>C3: four items
    O->>C3: four follow-ups, until all ten steps are ticked
    Note over You,R: 20:12 to 20:23 UTC
```

1. [Install and set up](#1-install-and-set-up)
2. [The legend: every mark, first](#2-the-legend-every-mark-first)
3. [The views, briefly](#3-the-views-briefly)
4. [Settings and configuration](#4-settings-and-configuration)
5. [Create a workspace](#5-create-a-workspace)
6. [Start a session](#6-start-a-session)
7. [The first implementation, and what to tell Claude](#7-the-first-implementation-and-what-to-tell-claude)
8. [Approve: your sentence becomes the memory](#8-approve-your-sentence-becomes-the-memory)
9. [The memory, in the list, mixed and graph views](#9-the-memory-in-the-list-mixed-and-graph-views)
10. [Using it: the next session, and a new workspace](#10-using-it-the-next-session-and-a-new-workspace)
11. [The Overseer takes over](#11-the-overseer-takes-over)
12. [Clicking the picture, and replay](#12-clicking-the-picture-and-replay)
13. [Relate under the hood](#13-relate-under-the-hood)
14. [Where things are on disk, and the run log](#14-where-things-are-on-disk-and-the-run-log)

## 1. Install and set up

Live mode runs on Windows and, since 11 December, on a Mac. This walkthrough's commands are for Windows; on a Mac,
`./constellate --live` in the download's folder starts live mode ([the testing guide](../beta-testing.md#6-live-mode-optional),
[Cross-platform](../cross-platform/README.md)). You need the .NET SDK 10.0.4xx, PowerShell 7.4 or later, Git, the
Visual C++ runtime that Relate needs, and Claude Code. Type each command in PowerShell 7 (`pwsh`):

```powershell
winget install --id Microsoft.DotNet.SDK.10 -e
winget install --id Microsoft.PowerShell -e
winget install --id Git.Git -e
winget install --id Microsoft.VCRedist.2015+.x64 -e
winget install --id Anthropic.ClaudeCode -e
```

Rather not type them? Clone first, then ask Claude Code, Copilot or Codex to set up Constellate. The repository's setup
skill checks each tool, installs what is missing once you say yes, and runs the dry run below before anything live:
[Leave it to your agent](../setup-with-your-agent.md).

Open a new PowerShell 7 window so the new commands are found. Clone into a plain local folder such as `C:\src`, not
under OneDrive or another synced folder: Windows marks those as links, and the app refuses to run from under a link.
Every later command runs from the root of the clone.

```powershell
git clone https://github.com/joslat/Constellate.git
cd Constellate
pwsh tools/relate/Get-Relate.ps1
pwsh demo/live.ps1 -DryRun
```

Relate is the only database Constellate uses: each workspace's ledger, your personal memory and the items you approve
are all Relate stores. `Get-Relate.ps1` downloads the Relate this repository pins into `tools/relate/bin/`, checks its
SHA-256 against `tools/relate/releases.json`, stops if they differ, and prints:

```text
Relate 1.0.1, win-x64, SHA256 08f3e1ba00737c4600b73605ad8fa576b5eee7706bb03dd33e05d9276836ae4a
C:\path\to\Constellate\tools\relate\bin\relate-windows-amd64.exe
```

The launcher repeats that check at every start. With `-DryRun` it shows what it finds and would run, and starts
nothing. [Constellate on a clean Windows 11 PC](../setup-windows.md#what-you-need) has a check for each tool and what
to do when a step fails.

### Claude Code, signed in

Constellate starts Claude Code with your own sign-in and holds no key of its own. `claude --version` answers with a
version and `(Claude Code)`, for example `2.1.337 (Claude Code)`. Sign in once: run `claude`, type `/login` and follow
it. `Start-Live.cmd` and `./constellate --live` check the sign-in before they open the app. On a Mac, sign in from the
Mac's own Terminal: over SSH, Claude Code shows as signed out. With no Claude account, the [setup page](../setup-windows.md) has a
second route, through Bitdeer, with a key.

Each session runs Claude Code with the model you pick, Sonnet or Haiku, at low effort and without your own Claude Code
settings. It can read, write and edit files in the workspace and use Constellate's four tools. Since 8 December it may
also run the project's tests and nothing else: `npm test`, `node --test`, `dotnet test`, `pytest` or
`python -m pytest`, alone or followed by plain file or folder names inside the project. Tests run with your rights,
and there is no sandbox on Windows; step 4 of the [setup page](../setup-windows.md) says what the guard refuses and
what it does not protect. My sessions of 7 December came before this. They had no shell, wrote tests they could not
run, and said so. Tests need their own tools: a clean Mac has no Node.js, so install it first if your sessions write
JavaScript tests.

## 2. The legend: every mark, first

The app draws in Starchart, a visual notation for coding agents. Its rule is short: **matter says what, light says
who**. A mark's shape says what kind of thing it is. Its colour says who caused it: a session in its harness's colour
(Claude Code orange, GitHub Copilot blue, Codex green), you in white, the Overseer in violet when it speaks for you.
Amber asks for your eye and red is a failure. Dashed is not settled yet: a proposal, an agent's assumption, or
something not reported. No number is made up.

![Starchart on the Timeline at the end of my run, each kind of mark numbered and named](images/39-starchart-timeline.png)

The marks you will meet on this walk, cut from stills of my run and enlarged:

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-session-bar.png" width="420" alt="An orange bar holding a triangle, rings and diamonds"></td><td><strong>A session</strong>, here Coding 2, from its start to its recorded end, in its harness's colour</td></tr>
<tr><td><img src="images/legend/tl-delivery.png" alt="Delivery +3 above a white triangle, then rings and an amber diamond"></td><td><strong>▽ A delivery</strong>: the session was given a revision of an item. <em>Delivery +3</em> means four. Amber once that revision is replaced</td></tr>
<tr><td><img src="images/legend/tl-sentence.png" alt="A white ring with a dot"></td><td><strong>◎ Your sentence</strong>, on the You lane. White is yours</td></tr>
<tr><td><img src="images/legend/tl-rule-bar.png" width="420" alt="A white bar: rule-built-with-relate, Approved by you, proposed by Coding 1"></td><td><strong>An item and its revision</strong>: its key, who approved it, who proposed it. Dashed while it rests on an assumption, grey once replaced</td></tr>
<tr><td><img src="images/legend/tl-proposal.png" alt="Two amber dashed diamonds on an orange dashed line"></td><td><strong>◇ A proposal</strong>, dashed and amber: it waits on you</td></tr>
<tr><td><img src="images/legend/tl-file.png" alt="A white ring on the lane, and PLAN.md under it"></td><td><strong>○ A file version</strong> the session wrote. <em>+5</em> counts five more nearby</td></tr>
<tr><td><img src="images/legend/tl-calls.png" alt="Three small orange bars, and a hollow white one at a vertical line"></td><td><strong>A tool call</strong>: filled once it returned, hollow while open</td></tr>
<tr><td><img src="images/legend/tl-command.png" alt="An amber diamond on the lane"></td><td><strong>◆ A command sent to the session</strong>, amber: in my run, the Overseer's follow-ups</td></tr>
<tr><td><img src="images/legend/chat-overseer.png" width="420" alt="A violet bubble with a dashed violet line: Overseer, sent on your behalf"></td><td><strong>The Overseer's message</strong>: on your side of the chat, violet and dashed, headed with the permission it was sent under (the white outline is a selection)</td></tr>
<tr><td><img src="images/legend/chat-working.png" width="420" alt="A smaller bubble: Claude Code, while working"></td><td><strong>What a session said while it worked</strong>: a smaller, quieter bubble</td></tr>
<tr><td><img src="images/legend/panel-composer.png" width="420" alt="COMPOSER, RULE APPROVAL; Your sentence becomes the rule, word for word; Approve rule"></td><td><strong>The composer</strong>, at the foot of the Inspector: your sentence becomes the item, word for word. The greyed microphone is unused; this version takes typed sentences only</td></tr>
</table>

### The header

<table>
<tr><td width="300"><img src="images/legend/hdr-relate.png" alt="The arrow into the Relate mark, and Relate, Shared memory"></td><td><strong>Relate, shared memory</strong>: the store behind everything the app keeps. The arrow from <strong>Mind host</strong>, the only writer, is the path every write takes. Point at it for the last writes Relate reported</td></tr>
</table>

When Relate confirms a write, a dot runs along that arrow in the colour of whoever caused it (white for you, grey for
neither), the mark rings once, and a line names the store and the write for about three seconds:

![A dot on the arrow into Relate, and the line: Relate, workspace ledger, session Coding 2, tool call recorded](images/legend/hdr-write.png)

[Starchart](starchart.md) has every other mark, its states and why it is drawn that way;
[the Constellate interface](interface.md) has every view, panel and control.

## 3. The views, briefly

Four views share one window, and each answers one question. Select a mark anywhere and the side panel shows it.

![The window, numbered: the left rail, the header, the view's title, the Overseer's permission, the view, its key, the side panel, its foot, and the clock](images/v-window.png)

### Presence: which harnesses can I use, and what do their accounts report?

One card for each harness's account reader, and the workspace open in this window. It claims nothing it cannot
observe: its line says *current activity not reported*.

### Workspace: who is doing what now, on which task?

**Tasks** lists the open tasks with their briefs; once there is one, the view opens here. **Activity** draws each
session as a hexagon on its trail, with the items above it and the files it wrote below. **Archive** keeps the tasks
you archived.

![The Workspace view on its Tasks tab: Activity, Tasks, Archive, and the open task](images/v-workspace.png)

### Timeline: how did each session go, and what did it have before it wrote?

A lane for you, for the words of each author, for each item and for each session, as in the picture of part 2.
**Only replaced deliveries** keeps the sessions that worked from a rule that was later replaced.

### Memory: what is kept, at which level, and who received it?

Choose a scope, Workspace, Task, Session or Personal, and a layout, List, Graph or Mixed. Part 9 shows each.

<img src="images/v-memory.png" width="560" alt="The Memory view's two choices: Memory scope, and List, Graph or Mixed; and the graph's tools">

### The Inspector: what is this, and where did it come from?

<img align="right" width="260" src="images/v-inspector.png" alt="The Inspector on session Coding 1: its brief, its commands, Given and Produced, Running with, and the composer">

Select anything and the Inspector shows what was recorded about it. A session: its brief, word for word, the commands
you can send it, what it was given and made, and the model it reported. A file: its recorded source, **Open**, and a
**Behaviour check** worked out from the ledger, such as *Rule issued before this file was written: passed*, which is
not a test result. An item: its words, its basis and, where it draws a path back to your words, **FROM RELATE** with
the Cypher behind it. The composer sits at its foot.

### The Conversation: what was said, in order?

The chat of one session: your words on the right, the session's on the left, the Overseer's on your side in violet,
and each tool call as one line. **Switch session…** shows another. **Message this session**, at the foot, sends a
follow-up to a session Constellate started; *Ready* says it can take one. The panel's third tab, **Memory**, lists
the items linked to what you select.

<img width="300" src="images/v-conversation.png" alt="The foot of the Conversation tab: Claude Code's words, Message this session, Ready, Send">

<br clear="right">

### The clock and replay: what did the workspace look like then?

The clock and the scrubber sit under the views. Drag the scrubber, or press **Go to start** and **Play recording**:
the ledger plays back, read-only, until **Live** brings you back. Part 12 plays my run back;
[the interface guide](interface.md#keys) lists the keys.

![The clock, the scrubber, Go to start, Play recording, Go to end, and Live](images/v-replay.png)

## 4. Settings and configuration

Open Settings with ⚙ in the left rail, or Ctrl+, (⌘, on a Mac); **Close** or Escape closes it. **Find a setting**
narrows the list. Your choices are saved on this machine, on Windows in `%LOCALAPPDATA%\Constellate\settings.json`,
and **Defaults** forgets them all. An environment variable wins over a saved choice, and the setting then says *set
by* and its name.

| Section | Setting | Default | Applies | Environment variable |
|---|---|---|---|---|
| The Overseer | In this workspace: **Let the Overseer keep sessions going in this workspace** | not given | at once | none |
| The Overseer | **For every workspace: let the Overseer keep sessions going** | off | when a workspace opens | none: only you, here |
| Sessions | **Stop an idle session after (minutes)**, 1 to 240 | 15 | for the next session that starts | `CONSTELLATE_SESSION_IDLE_MINUTES` |
| Sessions | **Longest a session runs (minutes)**, 5 to 720 | 120 | for the next session that starts | `CONSTELLATE_SESSION_LONGEST_MINUTES` |
| Display | **Detail level**: Essential or Full detail | Essential | at once | `CONSTELLATE_DETAIL` |
| Display | **Less motion** | off | at once | `CONSTELLATE_LESS_MOTION` |
| Display | **Memory list shows**: Rules or Records (the Memory view's Rules and Records button saves it too) | Rules | at once | `CONSTELLATE_MEMORY_LIST` |
| Diagnostics | **Write a run log** | on | at once | `CONSTELLATE_LOG`: `debug`, `info`, `warn` or `off` |

<img align="right" width="300" src="images/v-settings.png" alt="Settings, Display and Diagnostics: Detail level, Less motion, Write a run log, Open the log folder, Copy a run summary">

The Overseer's permission lets it send its drafted follow-ups by itself (part 11). **In this workspace** shows *Not
given here*, *In force · given here · no limit on messages · since* a time, or *Taken back here at* a time. The switch
for every workspace gives a permission to each workspace that opens with none of its own, recorded there as *from your
general settings*; take it back in one workspace and the switch leaves that one alone from then on. Either way, the
permission is an event in the workspace's ledger, in Relate, not a saved choice.

A Claude Code process the app started is stopped once its last turn ended that many idle minutes ago, and at most the
longest time after it started; a turn under way is never cut by the idle limit. One such process runs at a time, so
starting another session ends the idle one, after a warning in the form. When a process ends, its chat says why
([States](interface.md#states)).

*Essential* keeps warnings, exact words and approval controls; *Full detail* adds identifiers, audit notes and the
limits of what the record proves. *Less motion* draws marks without moving them.

The run log is one JSON-lines file per run, `constellate-<yyyyMMdd-HHmmss>-<pid>.jsonl`, and the newest 20 are kept.
It records startup, the Relate binary and whether it matches the pin, each session's start and end, and the
Overseer's messages, its stops, its questions to you (`overseer/alert`) and your answers (`overseer/continue`,
`overseer/take-over`). It never holds an item's words, chat text, a brief, a reply, file contents, a key, a token or a
password, and your user name becomes `[user]`. **Open the log folder** opens it; **Copy a run summary** copies the
start lines and the warnings and errors of the last 200 lines, for a bug report
([Diagnostics](../cross-platform/diagnostics.md)).

| System | The log folder |
|---|---|
| Windows | `%LOCALAPPDATA%\Constellate\logs` |
| macOS | `~/Library/Logs/Constellate` |
| Linux | `$XDG_STATE_HOME/constellate/logs`, or `~/.local/state/constellate/logs` |

<br clear="right">

## 5. Create a workspace

A workspace is a Git repository. Constellate keeps its ledger in a Relate store inside it, in `.relate/store`, which
stays out of Git. The items you approve for the workspace are also written to `.mind/`, as Markdown files you can
commit.

This walk's workspace holds one note, [`RELATE-WASM.md`](workspace/RELATE-WASM.md), on how a web page loads Relate's
WebAssembly build and runs Cypher. The first session reads it. Make the folder, add the note, commit it, and start the
app on it:

```powershell
New-Item -ItemType Directory C:\src\what-can-i-cook
Copy-Item docs\walkthrough\workspace\RELATE-WASM.md C:\src\what-can-i-cook
git -C C:\src\what-can-i-cook init
git -C C:\src\what-can-i-cook add RELATE-WASM.md
git -C C:\src\what-can-i-cook commit -m "A note on Relate in a web page"
pwsh demo/live.ps1 -Workspace C:\src\what-can-i-cook
```

The launcher checks the tools, fetches and checks Relate, builds the app and starts it. Without `-Workspace` it makes
a new, empty Git workspace under `%LOCALAPPDATA%\Constellate\workspaces\` and prints the line that reopens it later.
The app runs `relate serve` on the workspace's store while its window is open. My workspace was made the same way,
under the name `take-8dec-b` that you see in my pictures.

![The new workspace on the Timeline, before the first session](images/04-empty-workspace.png)

## 6. Start a session

**Start session…**, on the Workspace and Timeline views, opens the form **Start a session**.

| In the form | What it does |
|---|---|
| Where the session goes | *Continue* puts the session on the open task, so that it receives what was kept for that task. *New task* starts a task with this brief. A first session has no open task |
| Model | Sonnet or Haiku. My first session ran `claude-sonnet-5-5`, as Claude Code reported at startup |
| Review shared rules only | The session may look up rules and nothing else; its file tools are off |
| Keep this chat so it can be continued after a restart | The session's own memory. Claude Code keeps the chat on this computer, and Constellate keeps its session id in a private run folder, not in the repository, the ledger or `.mind/`. **Resume session**, under **SAVED CHAT** in the Inspector, continues it later ([checked with a real session on 8 December](../reviews/2026-12-08-chat-resume-real.md)) |
| Task brief | What the session is to do |

<table><tr>
<td width="36%"><img src="images/05-start-a-session.png" width="100%" alt="The form Start a session, as it opened for my first session"></td>
<td width="64%"><img src="images/interface/start-a-session.png" width="100%" alt="The form Start a session, filled in: New task, Sonnet, Keep this chat ticked with its note, and the task brief"></td>
</tr><tr>
<td>As it opened, 7 December</td>
<td>Filled in, in a run on 8 December: the note under <em>Keep this chat</em> now says it was verified</td>
</tr></table>

## 7. The first implementation, and what to tell Claude

<img align="right" width="300" src="images/06-the-brief.png" alt="The brief, word for word, in the Inspector of my first session">

Type this brief, word for word, and press **Start Claude Code**:

> What can I cook? One web page where I tick the ingredients I have and it lists the recipes I can make. Four things
> to keep as shared memory, each proposed with its kind and scope. A rule for this project: "This project is built
> with Relate: the recipes and ingredients live in a Relate graph, queried with Cypher." A preference of mine: "I like
> code that follows DRY, KISS and SRP." A practice of mine: "Every part gets a unit test, and the whole page gets an
> integration test." And for this task only: "For this task: one HTML page and plain JavaScript modules, with no
> build step." Then write a short plan for it in PLAN.md. Use "- [ ] step" lines, four or five steps. Read
> RELATE-WASM.md first. Only write the plan in this turn.

The Inspector shows the brief as the session received it. It carries four things to keep, each one kind of memory at
one scope.

<br clear="right">

| You say | Kind | Scope | Who receives it |
|---|---|---|---|
| A rule for this project: "This project is built with Relate…" | rule | the workspace | every session in this workspace |
| A preference of mine: "I like code that follows DRY, KISS and SRP." | preference | the workspace, and yours if you keep it as personal | every session here; with personal, sessions in your other workspaces too |
| A practice of mine: "Every part gets a unit test…" | practice | the workspace, and yours if you keep it as personal | the same |
| For this task only: "For this task: one HTML page…" | rule | this task | the sessions of this task only |

The words matter because every session Constellate starts is told this, among its instructions:

> When the person states a rule (a decision about how the project is built, such as its language, a library or its
> database, is a rule), a preference or a way of working, propose it with propose_revision under a new key, with its
> kind (rule, preference or practice), the person's own words as the text and no evidence. When the person says it
> is for this task only, also give scope task. It is kept only when the person approves it in Constellate.

So when you write a brief:

1. Name the kind: "a rule for this project", "a preference of mine", "a practice of mine". In an earlier run, a
   sentence given without its kind ("This is to be built with Relate.") was read as background and not proposed.
2. Say "for this task only" for something that holds for this task and no other.
3. Put your words in quotes. The session proposes them as the item's text, and what is kept is the sentence you
   approve, as you type it.
4. Ask for a plan with "- [ ] step" lines in `PLAN.md`. The Overseer reads it later.

The session starts on its own lane, **Coding 1**. Each tool call is a bead under the lane, hollow while open, and
Relate confirms each write in the header, here *Relate · workspace ledger · session Coding 1 · an observation kept
without rule facts*. On the Workspace view's **Activity** tab the same session is a hexagon marked **CC**, with three
turning arcs and the tool's name while a call is open.

![Session Coding 1 at work: its lane on the Timeline, a tool call, and the Relate line in the header](images/07-session-at-work.png)

When the session stops, `PLAN.md` is written and its proposals wait for you. A banner at the foot of the view says
**Waiting on your explicit answer**, with the key the session chose.

![The session has stopped: PLAN.md written, two proposals waiting](images/09-proposals-waiting.png)

Why two proposals and not four? The preference and the practice were already in my personal memory, kept in an earlier
workspace that day, so this new workspace gave them to the session when it looked them up. It said so: *"The
preference and practice are already saved and approved with your exact words, so I'll only propose the other two."*
Part 10 shows its chat. With an empty personal memory, all four get proposed; approve each one as below.

## 8. Approve: your sentence becomes the memory

Nothing the session proposed is kept yet. Only you can keep it.

1. Press **Inspect pending input**. The Inspector shows the proposal: *not approved*, *Basis: agent-inferred*. On
   the lane it is dashed, in amber: it waits on you.
2. At the foot of the Inspector, the composer's title names what you are approving, for example **COMPOSER · RULE
   APPROVAL FOR THIS TASK**. Type your sentence in the box *Your sentence becomes the rule, word for word*.
3. Press the button. It names what you approve: **Approve rule**, **Approve rule for this task**, **Approve
   preference** or **Approve practice**.

<table><tr>
<td width="45%"><img src="images/10-proposal-dashed.png" width="100%" alt="The item for this task, proposed by Coding 1, in the Inspector: not approved"></td>
<td width="55%"><img src="images/11-your-words.png" width="100%" alt="My sentence in the composer, and the button Approve rule for this task"></td>
</tr><tr>
<td>The proposal, not approved</td>
<td>My sentence, and the button that names what it approves</td>
</tr></table>

Your sentence, word for word, becomes the item. Not the session's words: yours. No agent and no model can approve;
the session has no tool that does.

Relate confirms the write: a pulse runs from **Mind host** into the Relate mark, and a line names the store and the
write for about three seconds, here *Relate · workspace ledger · revision 1 of task-html-plain-js-no-build approved*.

![The header a moment after the approval: the Relate line naming the store and the write, and my sentence on the You lane](images/12-relate-confirms.png)

Do the same for the other proposal, the project rule. Its composer says **COMPOSER · RULE APPROVAL**, its button
**Approve rule**, and Relate's line reads *Relate · workspace ledger · revision 1 of rule-built-with-relate approved*.
A proposal you do not want can stay pending: nothing is kept until you approve it.

## 9. The memory, in the list, mixed and graph views

Open **Memory** in the left rail. At the top you choose a **Memory scope**, Workspace, Task, Session or Personal (Task
and Session add a list to pick which one), and a **Layout**, List, Graph or Mixed. In List, **Records** shows the
graph's records instead of the items, and **Rules** switches back.

### Workspace, as a list

Each item is a card with its kind, its scope and your words: the project rule says *Workspace · shared through
.mind/*, and the item for this task says it is kept for that task only. Under **FROM YOUR PERSONAL MEMORY** come
read-only copies of your personal items, never written to `.mind/`, each with how many sessions here were given it;
in my run, the preference and the practice. A personal card says so when the workspace's own item with the same key
overrides it.

![Memory at the Workspace scope, as a list: the project rule and the item for this task, approved here, and the practice and the preference from personal memory](images/13-memory-workspace-list.png)

To make an item personal, select one you approved in your own words and press **Keep as a personal rule…** (top right
in the picture). The dialog shows the exact words and where your home store is, and says that the workspace does not
change. **Keep these words** keeps them in your home store, and every workspace you open live then gives its sessions
a read-only copy. That is how my preference and practice became personal, in an earlier workspace.

### Personal, task and session

**Personal** lists what your home store holds. It is a Relate store outside the workspace, at `~\.constellate\home`;
in my run it held the preference and the practice, and listed the workspaces it had seen. **Task** shows the task and
what was recorded for it; with **Records** on, its session, the harness, the packets the session was given and the
file it wrote. **Session** shows what one session received, packet by packet, and what it made.

<table><tr>
<td width="34%"><img src="images/15-memory-personal.png" width="100%" alt="Memory at the Personal scope: the home store, its two personal rules, and the workspaces it has seen"></td>
<td width="33%"><img src="images/16-memory-task.png" width="100%" alt="Memory at the Task scope, with Records on"></td>
<td width="33%"><img src="images/17-memory-session.png" width="100%" alt="Memory at the Session scope: what Coding 1 was given and what it made"></td>
</tr><tr>
<td>Personal: two rules, and the workspaces seen</td>
<td>Task, with Records on</td>
<td>Session: what Coding 1 was given and made</td>
</tr></table>

### Graph and mixed

**Graph** draws the memory as the graph Relate holds: the workspace, its tasks, the items and their revisions, the
sessions and their harness, the packets they received, your words, files and checks. Larger nodes have more
relationships. **Node legend** and **Relationship legend** at the foot name each kind (`RECEIVED`, `INCLUDES`, `HEAD`,
`SUPERSEDES`, `PRODUCED`…), and [Starchart](starchart.md#the-memory-graph) draws them all. **Fit graph**, **+** and
**−** move around; a click on a node opens its card. **Mixed** puts the graph beside its records and the selected
one's details.

<table><tr>
<td width="50%"><img src="images/18-memory-graph.png" width="100%" alt="Memory as a graph: the graph Relate holds for this workspace, after the first session"></td>
<td width="50%"><img src="images/19-memory-mixed.png" width="100%" alt="Memory in the mixed layout: the graph beside its records, with the project rule's revision selected"></td>
</tr><tr>
<td>Graph, after the first session; by the end it held all three</td>
<td>Mixed, with the project rule's revision selected</td>
</tr></table>

## 10. Using it: the next session, and a new workspace

### The next session, on the same task

<img align="right" width="260" src="images/20-continue-the-open-task.png" alt="The form for the second session: Continue with the open task">

Press **Start session…** again. The form now offers **Continue** with the open task, already chosen. Its box is
called **Instruction for this session**: the task's brief stays as written, and this session is told your instruction
and given what was kept for the task. Type:

> Build "What can I cook?" step by step, following PLAN.md. Look up the shared rules, preferences and practices
> first. After each step, tick it in PLAN.md ("- [x]"). Stop after step 2 and report what you did.

It stops after step 2 so that you can watch the Overseer take over in part 11.

**Coding 2** lists what is kept, then reads each item it needs with `read_decision`. Each read is a delivery, a small
triangle on its lane, and *Delivery +3* counts four at once. In my run it got four: the project rule, the item for
this task, the preference and the practice. Nobody repeated them (query 05, part 13, lists them).

<br clear="right">

![Coding 2 at work: four deliveries in one burst, its first files, and its instruction in the Inspector](images/21-four-deliveries.png)

A delivery says that the session was given those words before it wrote. It does not prove that the model followed
them, and the Inspector says so under each file: *Issued before the write is not proof that the model read the rule
or used it.*

### Your personal items, in a new workspace

<img align="right" width="230" src="images/22-personal-items-received.png" alt="Coding 1's chat: the brief, its two read_decision calls, and its words: the preference and practice are already saved">

My workspace was itself new. Coding 1 read the preference and the practice from my personal memory, read-only copies
of items kept in an earlier workspace, and proposed only the other two. Its chat shows the brief, the two
`read_decision` calls and what it said.

To try it yourself, keep an item as personal (part 9), close the app, and start it on a new, empty workspace:

```powershell
pwsh demo/live.ps1
```

A session started there receives your personal items, read from your home store and marked as personal. In Memory,
the Workspace scope lists them under **FROM YOUR PERSONAL MEMORY**, read-only and never written to `.mind/`. Select
one, and the Inspector says where it came from and to whom it was given.

<br clear="right">

## 11. The Overseer takes over

Without the Overseer, when a session stops with steps open, you read its plan and type "go on with step 3, and
remember the tests". The Overseer drafts that message for you, from a fixed template and with no model: the open
steps, the next one, the questions you would ask, and the practices, preferences and task items the session
received, quoted. It sends it only with your permission.

### Give it permission once, for the workspace

Open **Settings** (⚙ in the left rail, or Ctrl+,). Under **The Overseer**, in **In this workspace**, press **Let the
Overseer keep sessions going in this workspace**. The permission is recorded in the workspace's ledger, in Relate.

<table><tr>
<td width="50%"><img src="images/24-settings.png" width="100%" alt="Settings, The Overseer: the button that gives the permission for this workspace"></td>
<td width="50%"><img src="images/25-permission-given.png" width="100%" alt="Settings after the press: In force, given here"></td>
</tr><tr>
<td>Before the press: not given here</td>
<td>After: in force, given here, and yours to take back</td>
</tr></table>

My pictures of 7 December still show that day's cap: **Messages per session** in Settings, *up to 5 messages per
session* once given, and *1 of 5* on each message. There has been no cap since 8 December.

While the permission is in force, a line under the view's title says **Overseer · keeps sessions going in this
workspace · given here**, with **Take back** beside it.

![The line with Take back, and above it: Claude Code process exited, the chat is kept](images/26-header-take-back.png)

There are two other ways to give it. The switch for every workspace (part 4) gives one to each workspace that opens
without its own. For a single session, the Inspector's card **OVERSEER · PLAN** shows the draft with **Send** (this
message, once) and **Keep going until every step is ticked**.

### When the session stops

Coding 2 builds steps 1 and 2, ticks them in `PLAN.md` and stops, as its instruction said.

![Coding 2 stopped after step 2: its report, and PLAN.md with step 1 ticked](images/27-stopped-with-steps-open.png)

The Overseer drafts its follow-up from the plan. In my run, this is what it sent, word for word:

> You stopped with steps 3, 4 and 5 open. Are you done with the plan? Is the code simple, without repetition, one
> job per part (KISS, DRY, SRP)? Where are the unit and integration tests? Next: step 3: UI module and `index.html`:
> ingredient checkboxes, a recipe list that updates on each tick; plain JS modules, no build step.<br>
> Practices and rules you received:<br>
> \- Personal practice: Every part gets a unit test, and the whole page gets an integration test.<br>
> \- Personal preference: I like code that follows DRY, KISS and SRP.<br>
> \- For this task, rule: For this task: one HTML page and plain JavaScript modules, with no build step.

Under the workspace permission it sends this by itself; nobody presses anything. The Inspector records it under
**SESSION COMMANDS**: *Overseer plan follow-up authorized · under your workspace permission, message 1 for this
session*, then *Claude acknowledged the follow-up*.

![Sent by itself, under the workspace permission: the follow-up in the Inspector, and its amber diamond on Coding 2's lane](images/28-sent-by-itself.png)

In the chat the message stands on your side, in violet, headed **Overseer · sent on your behalf · under your
workspace permission · message 1 for this session**. On the Timeline it is an amber diamond on the session's lane.
Claude Code answered: *"Not done. I stopped after step 2 because you told me to, so steps 3, 4 and 5 are still open.
The unit tests and the integration test don't exist yet."* Then it went on with step 3.

<table><tr>
<td width="50%"><img src="images/29-overseer-in-the-chat.png" width="260" alt="The Overseer's message in the chat, on your side, in violet, and Claude Code's answer"></td>
<td width="50%"><img src="../images/app/overseer-follow-up-9dec.png" width="260" alt="The Overseer's message 1 for this session, between the session's test reports: node --test 18 passed and 0 failed, then 19 passed"></td>
</tr><tr>
<td>My run, 7 December: the message, and Claude Code's answer</td>
<td>9 December, on the build that ships: <em>message 1 for this session</em>, between two test runs the session made itself (<code>node --test</code>: 18 passed and 0 failed, then 19 passed)</td>
</tr></table>

After each stop it sends the next draft, until one of these happens:

- every step in `PLAN.md` is ticked;
- a turn fails or is interrupted;
- three follow-ups in a row bring no new tick. It stops sending to that session and asks you, in its chat and under
  the header: *The Overseer sent 3 follow-ups and no step was ticked, so it stopped.* **Continue** is your click, a new
  permission for that session; **Take over** opens the chat at its message box. It asks the same way after every ten
  follow-ups;
- you press **Take back** for the workspace, or **Stop for this session** for one session.

So there is no limit on messages, but it tells you when a lot are needed. In my run it sent three follow-ups to
Coding 2, each turn succeeded, and it stopped by itself when every step of `PLAN.md` was ticked.

![Every step of PLAN.md ticked: three follow-ups on the lane, the files Coding 2 wrote, tests among them](images/30-every-step-ticked.png)

My sessions wrote unit tests and an integration test but could not run them: on 7 December they had no shell, and
they said so. Coding 2 reported: *"I can't run anything in this session because Bash is disabled."* Since 8 December
a session may run its tests (part 1) and report the counts, as in the picture of 9 December above.

The Overseer never approves a rule, never answers a permission prompt and never writes to a session Constellate did
not start. It does not grade the code or tick a step. It asks.

### Open what they built

Select the newest `index.html` under the session's files and press **Open** in the Inspector. The app checks that the
file still matches the version it recorded, serves the workspace folder read-only on this computer only, at
`127.0.0.1`, and opens your browser at the page. The app runs nothing an agent wrote; the browser does. The page keeps
its recipes and ingredients in its own Relate graph, on Relate's WebAssembly build loaded as `RELATE-WASM.md` says,
and finds the recipes with a Cypher query that takes the ticked ingredients as a parameter.

<table><tr>
<td width="55%"><img src="images/31-open.png" width="100%" alt="index.html selected, after Open: served from this computer only, and matching its recorded version"></td>
<td width="45%"><img src="images/32-the-page.png" width="100%" alt="The page in a browser: 13 ingredients; eggs, flour, milk and butter ticked: Pancakes"></td>
</tr><tr>
<td>Open, in the Inspector: served from this computer only</td>
<td>The page, in a browser outside the app's window</td>
</tr></table>

### A new feature, told nothing

Start a third session on the open task, with this instruction. It says nothing about rules or practices:

> A new feature for "What can I cook?": also list the recipes I am missing just one ingredient for, and name that
> ingredient. Add its steps to PLAN.md first as "- [ ] step" lines, then build them one at a time and tick each. Stop
> after the first new step and report.

Coding 3 receives the rule, the item for this task, the preference and the practice from the shared memory: four
deliveries, as the ledger records. When it stopped, the Overseer quoted the practice, the preference and the task's
item again and kept it going, with four follow-ups in my run, until all ten steps of `PLAN.md` were ticked. Open the
page again. With eggs, flour and milk ticked it says *Just one ingredient away: Pancakes (missing: butter)*; with
butter too, *I can cook: Pancakes* and *Just one ingredient away: Omelette (missing: salt)*.

<table><tr>
<td width="55%"><img src="images/33-session-3-receives.png" width="100%" alt="Coding 3 at work: four deliveries, nobody repeating them, and its instruction"></td>
<td width="45%"><img src="images/34-the-feature.png" width="100%" alt="The page with the new feature: the recipes you are one ingredient short of"></td>
</tr><tr>
<td>Coding 3 at work: four deliveries, nobody repeating them</td>
<td>The new list, in a browser</td>
</tr></table>

> In an earlier take the same evening, an agent got it wrong. Session 2 guessed how to load Relate: its `db.js`
> imported it from an address that does not exist, and the page came up empty. Session 3, told to load it as
> `RELATE-WASM.md` says and to propose a rule, fixed the page and proposed, under the key
> `rule-load-relate-per-relate-wasm-md`: *"Load Relate exactly as RELATE-WASM.md says; never guess the loader (CDN
> address, package name or API calls)."* The proposal waited, dashed, for me; the script did not approve it. A session
> may propose a rule from a mistake it finds. Only you make it one.
>
> ![From the earlier take: the proposed rule waits for me](images/42-earlier-take-pending-rule.png)

## 12. Clicking the picture, and replay

Everything drawn can be clicked. With the **Inspector** tab open, a click shows the item: a turn's exact words, a
file's recorded source, an item's words and basis, and **Open in Conversation** opens that session's chat. With the
**Conversation** tab open, the chat scrolls to where the item begins, or to what led to it, and the row glows for a
moment (with **Less motion** on, it jumps there).

![A click on the Overseer's mark with the Conversation tab open: the chat goes to its message](images/36-click-conversation.png)

The ledger records every moment, so you can play the run back. **Go to start** takes the workspace to its first
recorded moment, read-only. **Play recording** plays it: sessions arrive, items are proposed and approved, files are
written, and Relate's line in the header names each write as it is replayed. **Live** returns to the present. In
replay, Space plays or pauses, Home goes to the start and End returns to Live; while you follow live work these keys
do nothing, so a stray key cannot pull you out.

<table><tr>
<td width="50%"><img src="images/37-go-to-start.png" width="100%" alt="The first recorded moment, read-only"></td>
<td width="50%"><img src="images/38-replaying.png" width="100%" alt="The run playing back from the ledger: Coding 2 arrives"></td>
</tr><tr>
<td>Go to start: the first recorded moment, read-only</td>
<td>Play recording: Coding 2 arrives</td>
</tr></table>

## 13. Relate under the hood

Each level of memory lives in a Relate store:

| Level | Where | What kind of store |
|---|---|---|
| Session and task | The workspace's ledger, `.relate/store` in the workspace | A Relate directory store, served by `relate serve` while the app runs. Not in Git |
| Workspace | The same ledger, and `.mind/` in the workspace | `.mind/` is a Relate store in Markdown form: one file for each item and each revision, your sentence as the revision's text. In Git, if you commit it |
| You (personal) | `%USERPROFILE%\.constellate\home` | A second Relate directory store, outside every workspace. A workspace keeps read-only copies of your items in its ledger, never in `.mind/` |

```mermaid
flowchart LR
    S(["Your sentence, approved"]) --> L[("Workspace ledger<br>.relate/store, not in Git")]
    S -->|"workspace items"| M["Markdown files in .mind/<br>in Git if you commit them"]
    S -.->|"Keep as a personal rule"| H[("Your home store<br>outside every workspace")]
    H -->|"read-only copies, never in .mind/"| L
```

Sessions reach Constellate over MCP with four tools: `list_decisions`, `read_decision`, `read_evidence` and
`propose_revision`. None of them approves. The mind host is the only process that writes the ledger, and it writes
with fixed Cypher statements and parameters. No statement is built from words an agent or a model wrote.

You can ask Relate about my run yourself. [`demo/walkthrough.rl`](../../demo/walkthrough.rl) is the workspace's own
Relate store, cloned after the run and checked for personal data. Point `relate` at the pinned binary, then ask what
is kept at each level:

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

Query 07 returns the Overseer's seven follow-ups, three to Coding 2 and four to Coding 3, each sent by itself under
the permission given once in Settings, each with the result `turn-succeeded`
([its output](../../demo/README.md#the-walkthroughs-memory)):

```powershell
Get-Content -Raw demo/queries/07-the-overseers-follow-ups.cypher | relate query -d demo/walkthrough.rl --read-only --markdown
```

[Query 05](../../demo/queries/05-what-each-session-received-by-rung.cypher) asks what each session received, and from
which level. On this store it returns ten rows: Coding 1 the preference and the practice, from personal memory;
Coding 2 and Coding 3 those two, the item for this task and the project rule.

```powershell
Get-Content -Raw demo/queries/05-what-each-session-received-by-rung.cypher | relate query -d demo/walkthrough.rl --read-only --markdown
```

On your own workspace, close the app first so that nothing writes to the store while you read it, then:

```powershell
Get-Content -Raw demo/queries/05-what-each-session-received-by-rung.cypher | relate query -d C:\src\what-can-i-cook\.relate\store --read-only --markdown
```

Keep `--read-only`: it opens the store without changing it.

In the app, where the Inspector draws a path back to your words, **FROM RELATE** has **Show the Cypher** and **Run on
the store**: the statement Relate runs, its parameters, and on a click its rows and how long it took. In your browser,
[the explorer](../explore/) runs Relate's WebAssembly build with nothing to install: the recorded run, this
repository's build history, and the agent instructions of three public repositories, each with the Cypher behind what
you see.

## 14. Where things are on disk, and the run log

Constellate installs nothing system-wide. To remove it, delete the clone and these folders;
[Removing it](../setup-windows.md#removing-it) has the details, and
[the architecture](../architecture.md#where-the-data-lives-on-disk) the paths on macOS and Linux.

| Folder | What |
|---|---|
| The clone | `tools/relate/bin/` (the Relate binary), the build's `bin/` and `obj/` folders |
| The workspace | `.relate/` (the ledger and the workspace's identity; ignored by Git), `.mind/` (the approved workspace items), and the files the sessions wrote, not committed |
| `%LOCALAPPDATA%\Constellate\workspaces\` | One folder for each `pwsh demo/live.ps1` without `-Workspace` |
| `%LOCALAPPDATA%\Constellate\live\` | The private folder of each live run, with kept chats' session ids |
| `%USERPROFILE%\.constellate\home` | Your personal memory, a Relate store |
| `%LOCALAPPDATA%\Constellate\settings.json` | Your settings, the Overseer's general switch among them |
| `%LOCALAPPDATA%\Constellate\logs` | The run log |

The run log holds no item's words, chat text or key (part 4). My run logged one line for each of the Overseer's seven
messages and, for Coding 2 and Coding 3, one line when it stopped sending: *every step ticked*.
