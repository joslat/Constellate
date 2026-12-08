# Walk along with me

This guide takes you from a Windows PC with nothing installed to a small web page built by Claude Code sessions in
Constellate. You tell the first session how you like to work. You approve what it proposes, in your own words. You
watch the next sessions receive it, and you let the Overseer keep them going. Relate holds everything the app keeps.

The task is "What can I cook?": one web page where you tick the ingredients you have and it lists the recipes you
can make. Allow about an hour, most of it installing and waiting for Claude Code. In the run shown here, the three
sessions took about eleven minutes, from 20:12 to 20:23 UTC.

Every picture on this page but three is a still or a frame of one live run of the app, with real Claude Code, recorded
from start to finish on 7 December 2026. The app was built from commit `3f78f18` of this repository (version 1.0.0);
the first session ran `claude-sonnet-5-5`, as Claude Code reported at startup. In the pictures the workspace is called
`take-8dec-b`. The numbers in a picture are named in the band under it, and the band says which moment of the run it
shows; [`shots.md`](shots.md) lists every picture's source. The icons of the legend (part 2) are cut from stills of
that run and enlarged, pixel for pixel; nothing in them is redrawn or recoloured. In that run an operating script
pressed the buttons and typed into the boxes, on the owner's standing instruction; every sentence it approved is the
owner's. In normal use you type and press yourself. The run's ledger ships with this repository as
[`demo/walkthrough.rl`](../../demo/walkthrough.rl), a Relate store you can query (part 13).

**Contents**

1. [What you get](#what-you-get)
2. [Install and set up](#1-install-and-set-up)
3. [The legend: every mark, first](#2-the-legend-every-mark-first)
4. [The views, briefly](#3-the-views-briefly)
5. [Settings and configuration](#4-settings-and-configuration)
6. [Create a workspace](#5-create-a-workspace)
7. [Start a session](#6-start-a-session)
8. [The first implementation, and what to tell Claude](#7-the-first-implementation-and-what-to-tell-claude)
9. [Approve: your sentence becomes the memory](#8-approve-your-sentence-becomes-the-memory)
10. [The memory, in the list, mixed and graph views](#9-the-memory-in-the-list-mixed-and-graph-views)
11. [Using it: the next session, and a new workspace](#10-using-it-the-next-session-and-a-new-workspace)
12. [The Overseer takes over](#11-the-overseer-takes-over)
13. [Clicking the picture, and replay](#12-clicking-the-picture-and-replay)
14. [Relate under the hood](#13-relate-under-the-hood)
15. [Where things are on disk, and the run log](#14-where-things-are-on-disk-and-the-run-log)

## What you get

- **The One Harness.** Constellate starts your Claude Code sessions, gives each one what holds for the work, and
  records what each one made.
- **Shared memory at every level, in Relate.** What you approve is kept in Relate: for the workspace, for one task,
  or for you across workspaces. Later sessions receive it, and the ledger records who received what.
- **The Overseer, on a leash.** When a session stops with steps of its plan open, the Overseer sends the follow-up
  you would have typed. Only with your permission, with no limit on messages (it asks you when a lot are needed), and
  you can take it back.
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
tools. Since 8 December it can also run the project's tests, and only its tests: exactly `npm test`, `node --test`,
`dotnet test`, `pytest` or `python -m pytest`, alone or followed by plain file or folder names inside the project,
with no options, quotes or other commands joined to them. A guard the app gives each session refuses everything else
without asking; if it stops answering during a session, Claude Code's own rules still refuse much of it, not all
([Set up on Windows](../setup-windows.md) says which). If the app cannot start the guard, the session gets no shell
and its chat says so. It reports the counts in its reply.
Tests run with your rights: test code, which the session may have written, can do whatever you can, and there is no
sandbox on Windows. The session's credentials are kept out of the tests' environment, though a test that goes looking
can still find them ([Set up on Windows](../setup-windows.md) says what that means). The sessions in the pictures ran
on 7 December, before that: they had no shell, wrote tests they could not run, and said so in their reports.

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

## 2. The legend: every mark, first

Before the walk, the marks. Each one below is cut from a still of the run and enlarged two to five times, pixel for
pixel; nothing is redrawn or recoloured. [`shots.md`](shots.md#the-legend) names the still each comes from. A mark
the run never drew has its row too, and says so. Within each table the marks that matter most come first.

Two guides take this part and the next further. [Starchart](starchart.md) goes through every mark, its states and where
it appears, says why it is drawn that way, and has a picture to read on your own. [The Constellate interface](interface.md)
goes through every view, panel, control and state, starting from a map of the window.

### Starchart

Starchart is the visual notation the app draws in. It was designed by Jose Luis Latorre Millas for Constellate, with
help from Claude and other AI models in polishing its visual metaphors; its full description is
[the visual language](../design/agentic-workspace-visual-language.md). Its rule is short: **matter says what, light
says who**. A mark's shape says what kind of thing it is. Its colour says who caused it: a session in its harness's
colour (Claude Code orange, GitHub Copilot blue, Codex green), you in white, the Overseer in violet when it speaks
for you. Colour has few other meanings. Amber needs your eye: a proposal that waits, the Overseer's messages, work
done under a rule that has since been replaced. Red is a failure. Dashed is not settled: a proposal, an agent's
assumption, or something not reported. What cannot be observed is drawn dashed or said as "not reported"; no number
is made up.

### The left rail

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="220"><img src="images/legend/rail-timeline.png" alt="Timeline in the left rail, shaded as the view you are on"></td><td><strong>Timeline</strong> (Ctrl+3). The sessions in time order: what each was given, and what it made. The shaded button is the view you are on</td></tr>
<tr><td width="220"><img src="images/legend/rail-memory.png" alt="Memory in the left rail"></td><td><strong>Memory</strong> (Ctrl+4). What is kept, for the workspace, a task, a session or you</td></tr>
<tr><td width="220"><img src="images/legend/rail-workspace.png" alt="Workspace in the left rail"></td><td><strong>Workspace</strong> (Ctrl+2). The current task, its sessions and what they recorded</td></tr>
<tr><td width="220"><img src="images/legend/rail-presence.png" alt="Presence in the left rail"></td><td><strong>Presence</strong> (Ctrl+1). The harnesses and what their accounts report, and the workspace open in this window</td></tr>
<tr><td width="220"><img src="images/legend/rail-settings.png" alt="Settings in the left rail"></td><td><strong>Settings</strong> (Ctrl+,). The Overseer's permission, the display and the run log (part 4)</td></tr>
<tr><td width="220"><img src="images/legend/rail-collapse.png" alt="The chevron at the top of the left rail"></td><td>Folds the rail to its icons; the chevron the other way brings the names back</td></tr>
</table>

### The header

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/hdr-relate.png" alt="The arrow into the Relate mark, and Relate, Shared memory"></td><td><strong>Relate, shared memory.</strong> The store behind everything the app keeps. The arrow from <strong>Mind host</strong> is the path every write takes. Point at it to see the last writes Relate reported, newest first</td></tr>
<tr><td width="420"><img src="images/legend/hdr-mindhost.png" alt="Mind host, with the app's mark"></td><td><strong>Mind host.</strong> The part of Constellate that serves the sessions their four tools and is the only writer of the ledger</td></tr>
<tr><td width="420"><img src="images/legend/hdr-harnesses.png" alt="CX in green, CC in orange, CP in blue, joined to an arrow"></td><td><strong>CX, CC, CP</strong>: Codex, Claude Code and GitHub Copilot, each in its colour, joined to the mind host. A key to the harness colours: they are drawn the same whether a harness is at work or not, and do not light up or dim. Only Claude Code ran in this take</td></tr>
<tr><td width="420"><img src="images/legend/hdr-live.png" alt="A white dot and Live"></td><td><strong>● Live.</strong> The window follows live work</td></tr>
<tr><td width="420"><img src="images/legend/hdr-replay.png" alt="Replay, connected, with a clock sign"></td><td><strong>◷ Replay · connected.</strong> You are looking at a recorded moment, read-only, while the workspace stays connected. <strong>◷ Replay</strong> alone means no live connection</td></tr>
<tr><td width="420"><img src="images/legend/hdr-usage.png" alt="CC, not reported, with a dashed meter"></td><td><strong>Usage.</strong> What the harness's account reports of its usage. <em>Not reported</em> and a dashed meter when nothing was read, as here. Select it for the details and a refresh. In replay the header names the harnesses that ran instead</td></tr>
<tr><td width="420"><img src="images/legend/hdr-crumb.png" width="420" alt="The app's mark, then Constellate, take-8dec-b, Coding session"></td><td><strong>Where you are.</strong> The app's mark, then Constellate, the workspace, and what the view is on</td></tr>
<tr><td width="420"><img src="images/legend/hdr-panel-collapse.png" alt="The chevron at the right of the side panel's tabs"></td><td>Folds the side panel away; the chevron the other way opens it again</td></tr>
<tr><td width="420"><em>Not in the 7 December stills</em></td><td><strong>Harness: All</strong>, and a button for each harness: a filter that appears once more than one harness has worked in the workspace. Only Claude Code worked in this take</td></tr>
</table>

**A write, confirmed.** A dot runs along the arrow into the Relate mark in the colour of whoever caused the write
(here Claude Code's orange; white for you, grey for neither), the mark rings once, and a line names the store and the
write for about three seconds:

![A dot on the arrow into Relate, and the line: Relate, workspace ledger, session Coding 2, tool call recorded](images/legend/hdr-write.png)

### Under each view's title

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/bar-overseer.png" width="420" alt="Overseer, keeps sessions going in this workspace, given here, and Take back"></td><td>The Overseer's permission is in force in this workspace, given here. <strong>Take back</strong> ends it (part 4)</td></tr>
<tr><td width="420"><img src="images/legend/bar-history.png" width="420" alt="History, earlier recorded moment, read-only"></td><td>You are at an earlier recorded moment. Nothing can be changed from here; <strong>Live</strong> returns</td></tr>
<tr><td width="420"><img src="images/legend/bar-detail.png" width="420" alt="Essential, Full detail, and Less motion"></td><td><strong>Essential</strong> or <strong>Full detail</strong>, and <strong>Less motion</strong>: the display settings of part 4. A choice made here is saved too. Beside them, <strong>Review hand-over</strong> opens a preview of a hand-over note for continuing the task in a new session, which you can edit before anything starts; this walkthrough does not use it</td></tr>
</table>

### The Timeline: Starchart's marks

Time runs left to right. Your words and the items have lanes at the top; each session has a lane below them. On a
session's bar are what it was given and what it wrote; under the bar, the names of its files, its tool calls and what
was recorded of the commands it was sent.

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-session-bar.png" width="420" alt="An orange bar holding a triangle, rings and diamonds"></td><td><strong>A session</strong>, here Coding 2: its bar runs from its start to its recorded end, in its harness's colour. What it received, what it wrote and what it was sent are marks on the bar</td></tr>
<tr><td width="420"><img src="images/legend/tl-session-open.png" width="420" alt="An orange dashed line ending at a vertical line"></td><td><strong>A session whose end is not reported</strong>: a dashed line, up to the clock, and <em>end not reported</em> under its name</td></tr>
<tr><td width="420"><img src="images/legend/tl-delivery.png" alt="Delivery +3 above a white triangle, then rings and an amber diamond"></td><td><strong>▽ A delivery</strong>: the session was given a revision of an item. <em>Delivery +3</em> counts three more drawn beside it: four in all. Amber when that revision has since been replaced</td></tr>
<tr><td width="420"><img src="images/legend/tl-sentence.png" alt="A white ring with a dot"></td><td><strong>◎ Your sentence</strong>, on the You lane: here, each of the two sentences you approved. White is yours</td></tr>
<tr><td width="420"><img src="images/legend/tl-rule-bar.png" width="420" alt="A white bar: rule-built-with-relate, Approved by you, proposed by Coding 1"></td><td><strong>An item and its revision</strong>: its key, who approved it and who proposed it. The bar runs from the approval to now, or to the revision that replaced it. Dashed while its basis is an agent's assumption, grey once replaced</td></tr>
<tr><td width="420"><img src="images/legend/tl-proposal.png" alt="Two amber dashed diamonds on an orange dashed line"></td><td><strong>◇ A proposal</strong>, dashed, amber: it waits on you. Two here, side by side</td></tr>
<tr><td width="420"><img src="images/legend/tl-file.png" alt="A white ring on the lane, and PLAN.md under it"></td><td><strong>○ A file version</strong> the session wrote, named under the lane. <em>+5</em> after a name counts five more file marks nearby that had no room for their own name (other files too); point at it to list each one with its time</td></tr>
<tr><td width="420"><em>Not in the 7 December stills</em></td><td><strong>□ A check</strong> on a file: a tick in green when it passed, a cross in red when it failed. No test result was recorded in this run: the sessions had no shell to run their tests. A session that runs its tests now (since 8 December) reports the counts in its reply; its Bash call is drawn as a tool call, and no check is drawn from it</td></tr>
<tr><td width="420"><img src="images/legend/tl-command.png" alt="An amber diamond on the lane"></td><td><strong>◆ A command sent to the session</strong>, amber, on its lane. In this run each one was the Overseer's follow-up; a follow-up of yours or an interrupt is drawn the same</td></tr>
<tr><td width="420"><img src="images/legend/tl-facts.png" alt="Amber diamonds in a row, some overlapping"></td><td><strong>The same amber diamond, on a row under the lane</strong>: what was recorded of each command, such as <em>Claude acknowledged the follow-up</em> and <em>Claude reported a successful turn</em></td></tr>
<tr><td width="420"><img src="images/legend/tl-task.png" alt="A white capsule"></td><td><strong>▭ A task request</strong>: the brief that started the task, on the You lane</td></tr>
<tr><td width="420"><img src="images/legend/tl-words.png" width="420" alt="4 earlier, Step 10 is done, and every step in PLAN.md, above five grey dots"></td><td><strong>● Other captured words</strong>: what a session said, on its author's lane (<em>Author: claude-code</em>). The label shows the newest; <em>4 earlier</em> counts the rest</td></tr>
<tr><td width="420"><img src="images/legend/tl-calls.png" alt="Three small orange bars, and a hollow white one at a vertical line"></td><td><strong>A tool call</strong>: a small bead under the bar, from the call to its return. Filled in the harness's colour once it returned; hollow while open, as the last one here, at the clock</td></tr>
<tr><td width="420"><em>Not in the 7 December stills</em></td><td><strong>A dashed bead</strong>: a tool call whose return was not reported</td></tr>
<tr><td width="420"><img src="images/legend/tl-burst.png" alt="An orange bracket over 12 calls"></td><td><strong>A burst</strong>: calls too close together to draw one by one, under one bracket with their count</td></tr>
<tr><td width="420"><img src="images/legend/tl-clock.png" alt="A vertical line where two white bars and an orange dashed line end"></td><td><strong>The clock line</strong>: the moment the clock shows. At the latest moment, the bars of items still in force and the lines of sessions without a reported end reach it</td></tr>
<tr><td width="420"><img src="images/legend/tl-selected.png" alt="An amber diamond inside a white rounded outline"></td><td><strong>Selected</strong>: a white outline; the side panel shows what it is. Here the Overseer's first follow-up</td></tr>
<tr><td width="420"><img src="images/legend/tl-waiting.png" width="420" alt="Waiting on your explicit answer, task-html-plain-js-no-build"></td><td><strong>Waiting on your explicit answer</strong>, at the foot of the view, with the key of what waits. <strong>Inspect pending input</strong>, at the right, opens it</td></tr>
<tr><td width="420"><em>Not in the 7 December stills</em></td><td><strong>▣ task finished, ◈ end requested, A task archived, R task restored</strong>: the Timeline's own key names these only once one has happened</td></tr>
</table>

The Timeline's own key runs under every Timeline, in the app's words: ▭ task request, ◆ session command, ▽ delivery,
○ file observation, □ check, ◎ your sentence, ● other captured words, ◇ proposal (dashed), and the tool call, to its
return: hollow while open, dashed when its return was not reported, a bracket for a burst, with its count.

### The Workspace view

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/ws-modes.png" width="420" alt="Activity, Tasks and Archive"></td><td><strong>Activity</strong>: the sessions on a canvas. <strong>Tasks</strong>: the open tasks; once there is one, the view opens here. <strong>Archive</strong>: the tasks you archived</td></tr>
<tr><td width="420"><em>Not in the 7 December stills</em></td><td><strong>A hexagon with CC</strong>: a session, in its harness's colour. Larger, inside a ring, while its end is not reported; the ring turns amber when the session waits on you. While a tool call is open, three arcs turn around it and the tool's name stands beside it</td></tr>
<tr><td width="420"><em>Not in the 7 December stills</em></td><td><strong>The trail</strong>: a line down from the session to each file it wrote (○) and that file's check (□)</td></tr>
</table>

### The Memory graph

Each kind of node is a circle with a letter. A larger node has more relationships. **Node legend** and **Relationship
legend**, at the foot of the graph, name them in the app.

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/g-session.png" alt="An orange circle with S"></td><td><strong>S, a session</strong>, in its harness's colour</td></tr>
<tr><td width="420"><img src="images/legend/g-revision.png" alt="A white circle with R"></td><td><strong>R, a revision</strong>: the words of an item at one moment. Amber when it was replaced or waits on you</td></tr>
<tr><td width="420"><img src="images/legend/g-decision.png" alt="A white circle with D"></td><td><strong>D, a decision</strong>: an item, named by its key</td></tr>
<tr><td width="420"><img src="images/legend/g-packet.png" alt="A green circle with P"></td><td><strong>P, a packet</strong>: what a tool returned to a session, one or more revisions</td></tr>
<tr><td width="420"><img src="images/legend/g-words.png" alt="A grey circle with a quotation mark"></td><td><strong>“, recorded words</strong>: for example the sentence a revision was made from</td></tr>
<tr><td width="420"><img src="images/legend/g-task.png" alt="A grey circle with T"></td><td><strong>T, a task</strong></td></tr>
<tr><td width="420"><img src="images/legend/g-artifact.png" alt="A grey circle with A"></td><td><strong>A, a file version</strong> a session wrote</td></tr>
<tr><td width="420"><img src="images/legend/g-harness.png" alt="An orange circle with CC"></td><td><strong>CC, the harness</strong> the sessions ran on</td></tr>
<tr><td width="420"><img src="images/legend/g-workspace.png" alt="A grey circle with W"></td><td><strong>W, the workspace</strong></td></tr>
<tr><td width="420"><em>Not in the 7 December stills</em></td><td><strong>✓ or ×, a check</strong>: green when it passed, red when it failed</td></tr>
<tr><td width="420"><img src="images/legend/g-revision-sel.png" alt="R inside a white ring with a blue glow, and R1 · current"></td><td><strong>Selected</strong>: a white ring and a blue glow; its relationships turn blue, and its card opens</td></tr>
<tr><td width="420"><img src="images/legend/g-edge.png" alt="A blue line labelled proposed by, ending in an arrow"></td><td><strong>A relationship</strong>: an arrow from source to target, with its name. Dashed for SUPERSEDES: a revision that replaced another</td></tr>
</table>

### The side panel

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/panel-tabs.png" width="420" alt="Inspector, Conversation and Memory tabs"></td><td><strong>Inspector</strong>: what the selection is, with its recorded facts. <strong>Conversation</strong>: the session's chat. <strong>Memory</strong>: the items linked to the selection, at the clock's moment</td></tr>
<tr><td width="420"><img src="images/legend/panel-composer.png" width="420" alt="COMPOSER, RULE APPROVAL; Your sentence becomes the rule, word for word; Approve rule"></td><td><strong>The composer</strong>, at the Inspector's foot: your sentence becomes the item, word for word, and the button names what you approve. The round mark beside it is a microphone, greyed: this version takes typed sentences only</td></tr>
<tr><td width="420"><img src="images/legend/chat-you.png" width="420" alt="A green bubble: Task brief, What can I cook?"></td><td><strong>Yours</strong>, on the right, green: here the task brief</td></tr>
<tr><td width="420"><img src="images/legend/chat-agent.png" width="420" alt="A blue bubble with an orange stripe: Claude Code, I wrote the plan"></td><td><strong>The session's</strong>, on the left, with a stripe in its harness's colour</td></tr>
<tr><td width="420"><img src="images/legend/chat-working.png" width="420" alt="A smaller bubble: Claude Code, while working"></td><td><strong>What it said while it worked</strong>: smaller and quieter</td></tr>
<tr><td width="420"><img src="images/legend/chat-overseer.png" width="420" alt="A violet bubble with a dashed violet line: Overseer, sent on your behalf"></td><td><strong>The Overseer's</strong>, on your side, violet, with a dashed violet line, headed with the permission it sent under and its count. In this crop it is also selected: the white outline is the selection</td></tr>
<tr><td width="420"><img src="images/legend/chat-call.png" width="420" alt="list_decisions, 20:12:15, returned 20:12:15"></td><td><strong>A tool call</strong>: its name, when it was called and when it returned</td></tr>
</table>

### The clock and replay

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="240"><img src="images/legend/rp-transport.png" alt="Go to start, Play recording, and Go to end greyed"></td><td><strong>Go to start</strong>, <strong>Play recording</strong>, <strong>Go to end</strong>. While you follow live work, Go to end is greyed: you are at the latest moment already</td></tr>
<tr><td width="240"><img src="images/legend/rp-transport-replay.png" alt="Go to start greyed, Play outlined, Go to end"></td><td>At the first recorded moment, Go to start is greyed</td></tr>
<tr><td width="240"><img src="images/legend/rp-live.png" alt="Live"></td><td><strong>Live</strong>: back to live work. Key: End</td></tr>
<tr><td width="240"><img src="images/legend/rp-latest.png" alt="Latest, greyed"></td><td><strong>Latest</strong>, greyed: already the latest moment</td></tr>
<tr><td width="240"><img src="images/legend/rp-clock.png" alt="20:23:21 UTC"></td><td><strong>The clock</strong>: the moment every view shows, in UTC</td></tr>
<tr><td width="240"><img src="images/legend/rp-scrubber.png" alt="The scrubber's knob at the left end of its line"></td><td><strong>The scrubber</strong>: drag it to any recorded moment; here at the first</td></tr>
</table>

## 3. The views, briefly

Four views share one window. Each answers one question. One selection holds across them: select a mark anywhere, and
the side panel shows it. [The Constellate interface](interface.md) covers each view, and every control in it, in full.

![The window: the left rail, the header, the view in the middle, the side panel on the right, and the clock](images/v-window.png)

### Presence: which harnesses can I use, and what do their accounts report?

One card for each of the three harnesses' account readers, and the workspace open in this window. It claims nothing it
cannot observe: its line says *current activity not reported*.

*No picture of this step in the 7 December take: Presence was not opened in it.*

### Workspace: who is doing what now, on which task?

**Tasks** lists the open tasks, with their briefs; once there is one, the view opens here. **Activity** draws the
sessions on a canvas: each one a hexagon on its trail, with the items above it and the files it wrote below (the
legend's Workspace rows). **Archive** keeps the tasks you archived. **Start session…** is here and on the Timeline.

![The Workspace view on its Tasks tab: Activity, Tasks, Archive, and the open task](images/v-workspace.png)

### Timeline: how did each session go, and what did it have before it wrote?

The lanes: you, the words of each author, each item, and each session. **Only replaced deliveries** keeps the
deliveries of a revision that was later replaced: the sessions that worked from an older rule.

![Starchart on the Timeline, with each kind of mark named](images/39-starchart-timeline.png)

### Memory: what is kept, at which level, and who received it?

Choose a scope, Workspace, Task, Session or Personal, and a layout, List, Graph or Mixed. Part 9 shows each.

![The Memory view's two choices: Memory scope, and List, Graph or Mixed; and the graph's tools](images/v-memory.png)

### The Inspector: what exactly is this, and where did it come from?

Select anything and the Inspector shows its recorded facts. For a session: its brief, word for word, the commands you
can send it, what it was given and what it made, and the model it reported. For a file: its recorded source, **Open**,
and its **Behaviour check**, which Constellate works out from the ledger, for example *Rule issued before this file
was written: passed*; it is not a test result. For an item: its words and its basis, and, where it draws a path back
to your words, **FROM RELATE** with the Cypher behind it. What was not recorded says *not reported*. At its foot is
the composer.

![The Inspector on session Coding 1: its brief, its commands, Given and Produced, Running with, and the composer](images/v-inspector.png)

### The Conversation: what was said, in order?

The chat of one session: your words on the right, the session's on the left, the Overseer's on your side, in violet,
and each tool call as one line. **Switch session…** shows another. At the foot of a session Constellate started,
**Message this session** sends it a follow-up; it says *Ready* when the session can take one. The panel's third tab,
**Memory**, lists the items linked to what you select; **Open Memory Navigator** opens the Memory view.

![The foot of the Conversation tab: Claude Code's words, Message this session, Ready, Send](images/v-conversation.png)

### The clock and replay: what did the workspace look like then?

The clock and the scrubber sit under the views; **Go to start**, **Play recording** and **Go to end** under the
Workspace and Timeline views. Drag the scrubber, or press Go to start and Play: the ledger plays back, read-only, and
**Live** returns. In replay, Space plays or pauses, Home goes to the start and End returns to Live. Part 12 plays the
run back.

![The clock, the scrubber, Go to start, Play recording, Go to end, and Live](images/v-replay.png)

## 4. Settings and configuration

### Claude Code, installed and signed in

Constellate starts Claude Code with your own sign-in and holds no key of its own. Part 1 checks it: `claude --version`
answers with a version and `(Claude Code)`, and `claude`, then `/login`, signs you in once. The app does not check the
sign-in for you.

### The Settings panel

Open it with ⚙ in the left rail, or Ctrl+, (⌘, on a Mac); Close or Escape closes it. **Find a setting** narrows the
list. Your choices are saved on this machine, on Windows in `%LOCALAPPDATA%\Constellate\settings.json`; **Defaults**
forgets them all. An environment variable wins over a saved choice, and the setting then says *set by* and its name. A
permission in a workspace is not a saved choice: it is recorded in that workspace's ledger.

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

**The Overseer's permission.** It lets the Overseer send its drafted follow-ups by itself (part 11).

- **In this workspace** says where it stands: *Not given here. The Overseer sends only when you press Send or Keep
  going*; or *In force · given here · no limit on messages · since* a time; or *Taken back here at* a time.
  One press of **Let the Overseer keep sessions going in this workspace** gives it, and **Take back**, here or on the
  line under the view's title, ends it.
- **For every workspace** gives a permission to each workspace that opens with none of its own, recorded there as
  *from your general settings*. You can take it back in that workspace alone; once taken back there, the general
  setting is not applied there again.
- **No limit on messages** (8 December; before, **Messages per session**, 1 to 10, default 5). The Overseer stops
  sending to a session and asks you when a lot are needed: when three follow-ups in a row bring no new tick in PLAN.md,
  and after every 10 follow-ups. **Continue** gives that session a new permission,
  **Take over** leaves the next message to you.
- **Where it is recorded.** Each permission and each take-back is an event in the workspace's ledger, in Relate, not a
  saved choice; part 13 asks that ledger for the Overseer's follow-ups. The run log has a line for each message the
  Overseer sent and for why it stopped, and one when it asks you (`overseer/alert`) and when you answer
  (`overseer/continue`, `overseer/take-over`). Part 11 gives the permission, with the pictures of the panel before and after.

**Sessions.** A Claude Code process the app started is stopped once its last turn ended that many idle minutes ago with
no new message, and at most the longest time after it started, however busy it is; a turn under way is never stopped by
the idle limit. One such process runs at a time. While it waits for a message, **Start session…** can still be pressed: the
form says *Starting this ends Coding 1's idle Claude Code*, and starting first ends it as the idle limit would. A kept chat
can be resumed later; a chat that was not kept ends with its process, and its task can be continued. While a turn runs,
**Start session…** waits, and the line beside it says why: a turn, a message or an end request waiting to be confirmed, an
end under way, or a chat resuming. Under the Overseer's *Keep going* a new turn follows each one at once, so the line says
that revoking it frees **Start session…**. The form opens empty once the last session has started; a brief whose session did
not start stays in it. When a process has ended, its chat says why (the idle limit,
the longest time, stopped for another session, stopped, or exited) and what its message box does next.

**Display.** *Essential* keeps warnings, exact words and approval controls; *Full detail* adds identifiers, audit
notes and the limits of what the record proves. Every event is kept either way. *Less motion* draws lines and marks
without moving them, leaves out the pulses and the turning ring, and makes the chat jump to a row instead of scrolling.

**Diagnostics.** The run log is one file per run, `constellate-<yyyyMMdd-HHmmss>-<pid>.jsonl`, one JSON line per
event: startup, the Relate binary and whether it matches the pin, the store, the mind host, each window, each
session's start and end, and each message the Overseer sent or why it stopped. The newest 20 runs are kept. It never
holds an item's words, chat text, a brief, a prompt, a reply, file contents, a key, a token or a password; your user
name is written as `[user]`. **Open the log folder** opens it; **Copy a run summary** puts the start lines and every
warning and error of the last 200 lines on the clipboard, for a bug report. What each line holds:
[Diagnostics](../cross-platform/diagnostics.md).

| System | The log folder |
|---|---|
| Windows | `%LOCALAPPDATA%\Constellate\logs` |
| macOS | `~/Library/Logs/Constellate` |
| Linux | `$XDG_STATE_HOME/constellate/logs`, or `~/.local/state/constellate/logs` |

![Settings, Display and Diagnostics: Detail level, Less motion, Write a run log, Open the log folder, Copy a run summary](images/v-settings.png)

## 5. Create a workspace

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

The window opens on the workspace, with the views and the side panel of part 3. In the header, **Mind host →
Relate** shows the path every write takes: the mind host writes, Relate stores. The app has started `relate serve` on
the workspace's store, and it stops it when you close the window.

![The new workspace on the Timeline, before the first session](images/04-empty-workspace.png)

## 6. Start a session

**Start session…** is on the Workspace and Timeline views. It opens the form **Start a session**.

- **Where the session goes.** *Continue* puts the session on the open task, so that it receives what was kept for
  that task. *New task* starts a task with this brief. A first session has no open task.
- **Model.** Sonnet or Haiku.
- **Review shared rules only.** The session may look up rules and nothing else; its file tools are off.
- **Keep this chat so it can be continued after a restart.** This is the session's own memory. Claude Code keeps its
  chat on this computer, and Constellate keeps Claude Code's session id in its private run folder (not in the
  repository, the ledger or `.mind/`). Later, **Resume session** under **SAVED CHAT** in the Inspector starts Claude
  Code again on that chat. Verified on 8 December 2026 with a real Claude Code session (Haiku): after the workspace was
  closed and opened again, **Resume session** continued the same chat, and it answered with a codeword it had been told only
  in its earlier turn ([the check](../reviews/2026-12-08-chat-resume-real.md)). The form's note says so; the picture
  below, taken on 7 December, shows the note's earlier last sentence, which said this was not yet verified.
- **Task brief.** What the session is to do.

![The form Start a session, as it opened for the first session](images/05-start-a-session.png)

The picture is the form as it opened; the recording holds no frame of it filled in. In the run, **Keep this chat**
was ticked for the first session, and when that session's Claude Code exited, the Timeline said *Claude Code process
exited. The chat is kept.* (the picture of the header with **Take back**).

## 7. The first implementation, and what to tell Claude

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
practice are already saved and approved with your exact words, so I'll only propose the other two."* Part 10 shows
its chat (the picture of session 1's chat). With an empty personal memory, the brief asks for all four to be proposed; approve each one
as below.

## 8. Approve: your sentence becomes the memory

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

## 9. The memory, in the list, mixed and graph views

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

## 10. Using it: the next session, and a new workspace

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
(query 05 in part 13). Nobody repeated them.

![Coding 2 at work: four deliveries in one burst, its first files, and its instruction in the Inspector](images/21-four-deliveries.png)

A delivery says that the session was given those words before it wrote. It is not proof that the model followed
them. The Inspector says so under each file: *Issued before the write is not proof that the model read the rule or
used it.*

### Your personal items, in a new workspace

The workspace in the pictures was itself new. Its first session, Coding 1, read the preference and the practice from
the owner's personal memory, read-only copies of items kept in an earlier workspace, and proposed only the other two.

![Coding 1's chat: the brief, its two read_decision calls, and its words: the preference and practice are already saved](images/22-personal-items-received.png)

To see it in a workspace of your own once you have kept an item as personal (part 9): close the app, and start it on
a new, empty workspace:

```powershell
pwsh demo/live.ps1
```

Start a session there. It receives your personal items, read from your home store and marked as personal. In Memory,
the Workspace scope lists them under **FROM YOUR PERSONAL MEMORY** (the picture of the Workspace scope's list), as read-only copies that are never
written to `.mind/`. Select one: the Inspector says where it came from and to whom it was given.

*No picture of this step in the 7 December take: no personal copy was selected in it.*

## 11. The Overseer takes over

Without the Overseer, when a session stops with steps open, you read its plan and type "go on with step 3, and
remember the tests". The Overseer drafts that message for you, from a fixed template and with no model: the open
steps, the next one, the questions you would ask, and the practices, preferences and task items the session received, quoted. It sends it only with
your permission.

### Give it permission once, for the workspace

Open **Settings** (⚙ in the left rail, under the views, or Ctrl+,; part 4 lists every setting). Under **The Overseer**, in **In this
workspace**, press **Let the Overseer keep sessions going in this workspace**. The permission is recorded in the
workspace's ledger, in Relate. In the run the operating script pressed it, on the owner's standing instruction.

![Settings, The Overseer: the button that gives the permission for this workspace](images/24-settings.png)

![Settings after the press, in the take of 7 December: In force, given here, up to 5 messages per session (no limit since 8 December)](images/25-permission-given.png)

While it is in force, a line under the view's title says **Overseer · keeps sessions going in this workspace · given
here** with **Take back** beside it.

![The line with Take back, and above it: Claude Code process exited, the chat is kept](images/26-header-take-back.png)

Two more ways to give it:

- **For every workspace: let the Overseer keep sessions going**, a switch in Settings. A workspace that opens with no
  permission of its own then gets one, recorded there as *from your general settings*. You can take it back in that
  workspace alone.
- **For one session.** In the Inspector, the card **OVERSEER · PLAN** shows the draft with **Send** (this message,
  once) and **Keep going until every step is ticked**.

**No limit on messages.** The Overseer keeps a session going while it ticks steps in PLAN.md (8 December; before,
at most 5 messages a session). When three follow-ups in a row bring no new tick, it stops sending to that session and
says so in its Conversation and under the header: *The Overseer sent 3 follow-ups and no step was ticked, so it
stopped.*, with **Continue** (your click: a new permission for that session) and **Take over** (the chat opens at its
message box). It asks the same way after every 10 follow-ups, so you know when a lot are needed.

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
session* (in the take of 7 December; since 8 December, *message 1 for this session*), then *Claude acknowledged the
follow-up*.

![Sent by itself, under your workspace permission: the follow-up in the Inspector, and its amber diamond on Coding 2's lane](images/28-sent-by-itself.png)

In the Conversation tab, the message stands on your side of the chat, in the Overseer's violet, headed **Overseer ·
sent on your behalf · under your workspace permission · 1 of 5 for this session** (in the take of 7 December; *message 1
for this session* since 8 December). On the Timeline it is an amber
diamond on the session's lane. In the run, Claude Code answered: *"Not done. I stopped after step 2 because you told
me to, so steps 3, 4 and 5 are still open. The unit tests and the integration test don't exist yet."* Then it went on
with step 3.

![The Overseer's message in the chat, on your side, in violet, and Claude Code's answer](images/29-overseer-in-the-chat.png)

After each stop it sends the next draft, until one of these:

- every step in `PLAN.md` is ticked,
- a turn fails or is interrupted,
- three follow-ups in a row bring no new tick, or ten follow-ups were sent: then it stops and asks you, with
  **Continue** or **Take over**,
- you press **Take back** (for the workspace) or **Stop for this session** (for one session).

In the run it sent three follow-ups to Coding 2, each turn succeeded, and it stopped by itself when every step of
`PLAN.md` was ticked.

![Every step of PLAN.md ticked: three follow-ups on the lane, the files Coding 2 wrote, tests among them](images/30-every-step-ticked.png)

The sessions wrote unit tests and an integration test, but could not run them: on 7 December they had no shell. They
said so. Coding 2 reported: *"I can't run anything in this session because Bash is disabled."* Since 8 December a
session may run its tests, and only its tests (a test command alone or with plain file or folder names, nothing joined
to it, no options), and reports the counts in its reply.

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

## 12. Clicking the picture, and replay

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

## 13. Relate under the hood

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

## 14. Where things are on disk, and the run log

| Folder | What |
|---|---|
| The clone | `tools/relate/bin/` (the Relate binary), the build's `bin/` and `obj/` folders |
| The workspace | `.relate/` (the ledger and the workspace's identity; ignored by Git), `.mind/` (the approved workspace items), and the files the sessions wrote, not committed |
| `%LOCALAPPDATA%\Constellate\workspaces\` | One folder for each `pwsh demo/live.ps1` without `-Workspace` |
| `%LOCALAPPDATA%\Constellate\live\` | The private folder of each live run, with kept chats' session ids |
| `%USERPROFILE%\.constellate\home` | Your personal memory, a Relate store |
| `%LOCALAPPDATA%\Constellate\settings.json` | Your settings, the Overseer's general switch and cap among them |
| `%LOCALAPPDATA%\Constellate\logs` | The run log |

**The run log.** One file per run, in the log folder, never with an item's words, chat text or a key: part 4 says
what it holds and where it is on each system. The run in the pictures logged one line for each of the Overseer's
seven messages and, for Coding 2 and Coding 3, one line when it stopped sending: *every step ticked*.

To remove Constellate, delete the clone and the folders above. It installs nothing system-wide.
