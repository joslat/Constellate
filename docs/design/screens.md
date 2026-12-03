# Screens

12 November 2026 · Jose Luis Latorre

Twenty-eight mock-ups show the application view by view, in the Night chart style. Each is a drawing of the design in its real colours and typefaces. None is a screenshot of running code. The first ten, drawn on 15 November, are the current design: one harness, one session after another.

All of them sit on a design canvas, where they can be compared side by side and commented on: [Constellate: application screens](https://claude.ai/artifact/QXK4Wh87c12geLodKkGVKp).

## Two stories

The current screens follow one task, `resume-import`, in the workspace Checkpoint Lab, between 10:00 and 11:30 on one morning. An importer of 24 rows loses a row when it is stopped at the wrong moment. Chat 1 writes it under an assumed rule, a check fails, chat 3 proposes a new rule, you state it at 10:47, and chat 4 fixes the importer. Every chat runs on GitHub Copilot.

The earlier screens show the workspace shop at about 14:11, with Claude Code, Codex and Copilot at work at once. Claude Code recorded decision D-12 at 14:02. Codex was given it at 14:05 and has since said it is done. Copilot asked which retry policy to use at 14:10, and it waits on you.

## Where each part of the interface is specified

| To know | Read |
| --- | --- |
| What the window is made of, and how you move through it | Application: The frame, and Moving between views |
| How you talk, and when a message arrives | Application: Talking to agents |
| What is drawn inside each view, and what each mark means | The two visual-language tabs |
| What each screen looks like, state by state | This tab |
| Colours, type and parts | Application: Visual style, and the kit at the end of this tab |
| What a session runs with, what each harness reports, and how a run of many agents is shown | Application: Connectors and settings |
| How one harness, its sessions, its budget and a hand-over are meant to work | Application: How harnesses are really used, and Budget, resets and hand-over |
| Why the store is reached the way it is, and what the story looks like in the graph | Using Relate |
| In what order the screens are built | Build plan |

## The main path: one harness

Most work is one harness on one repository, one session after another. These six screens follow that case through the checkpoint story. The harness is GitHub Copilot, and the scope bar shows it alone, with its budget.

### An agent proposes, and it waits on you

![Workspace now for the task resume-import: three chats on a trail in time order, the assumed rule R1 above them, the files and a failed check below them, chat 3 proposing R2, and the composer holding your answer](../mockups/19-now-a-waiting.png)

- **Shows.** Three chats on a trail, in the order they ran. Ended chats are small and hollow, and the live one is full size. Above them is the rule they were given: R1, an assumption, drawn dashed. Below each chat is what it made. Chat 3 proposes R2 and cites the failed check. Nothing has changed yet.
- **You can.** Answer in your own words. The delivery line says your sentence becomes the rule, word for word.

### What the change touches

![Workspace now after you stated the rule: R2 solid and selected, R1 struck through, chat 1 with its file and failed check in amber, chat 3 told, chat 2 dimmed as not affected, and the list in the Inspector](../mockups/20-now-b-impact.png)

- **Shows.** R2 is the rule, drawn solid because you said it. Amber marks what was done under R1: chat 1, its file and the failed check. Chat 3 was told when you answered. Chat 2 is dimmed, because it never received either revision.
- **You can.** Start a fresh session on the task, or open the same moment on the timeline.

### A fresh chat, and the path back to your words

![Workspace now with chat 4: a white path from the passed check to the file, the chat, the packet, rule R2 and your sentence at 10:47, and the same chain as six steps in the Inspector](../mockups/21-now-c-fresh.png)

- **Shows.** Chat 4 started with the task id and nothing else. It read R2 through the tool, changed the importer, and the check passes with 24 of 24. The white line runs from the check to the file, the chat, the packet, the rule and your sentence. A second check, from AgentEval, says the chat read the rule before it edited.
- **You can.** Open the check, or see the query behind the path.

### Timeline: sessions in order

![Timeline of the task: lanes for you, the two rules and four chats between 10:00 and 11:00, with deliveries, files and checks on each lane and the five deliveries listed in the Inspector](../mockups/24-timeline-a-sessions.png)

- **Shows.** One lane for each chat, in the order they started. Above the line are you and the two rules, so the change of rule at 10:47 is a point in time like any other. A small diamond is a delivery, a ring is a file, and a square is a check on that file. The Inspector lists the five deliveries.
- **You can.** Select a delivery to see its packet and how it arrived. Filter to rules that were replaced.

### Memory: one rule and its revisions

![Memory for the workspace: four items with their basis, who holds each and whether a check passed, and below them the two revisions of import.checkpoint side by side](../mockups/25-memory-a-decision.png)

- **Shows.** The rules of the workspace with their basis: said by you, assumed by an agent, or observed by a check. Under the list are the two revisions of the selected rule, side by side: who received each one, what was made with it, and how the check went.
- **You can.** Correct the rule, use **Pin rule** to retain the selected revision in the working store, or propose retraction with a reason. An assumption can be confirmed or corrected.

### Presence: harnesses, budgets and workspaces

![Presence: a card for each of three harnesses with usage windows, reset times and hearts, above a list of four workspaces with their harness, sessions, what waits on you and the budget used today](../mockups/26-presence-a-budget.png)

- **Shows.** A card for each harness you have set up, with its usage windows, when each comes back, and the resets you hold. Below, each workspace with the one harness it uses, its sessions, what waits on you, and how much of the budget it used today.
- **You can.** Open a workspace. Open a harness to see its budget in full.

## More than one worker

Three more cases, in the order they are built. Each adds one thing to the same canvas. Sub-agents and workflow runs stay inside their session. The two screens that show them were drawn on 12 November with Claude Code, and they stand as they are.

### A workflow run, on the canvas

![Workspace now narrowed to a Claude Code session that runs a workflow: the session, a tray with three phases and one small hexagon for each agent, the agents working now, two findings, and the run in the Inspector](../mockups/16-now-6-workflow.png)

- The run is a tray beside the session that started it. Each small hexagon is one agent: filled is finished, lit is working, a red cross is failed. The thin second outline on the session says it is orchestrating.
- The Inspector says who holds the plan and how Constellate sees the run. Stop is off, because Constellate did not start this session.

### A workflow run, on the timeline

![Timeline of one Claude Code session with a workflow run: two turns, marks for the settings it ran with, a bracket for the run, and one bar for each agent grouped by phase](../mockups/17-timeline-4-workflow.png)

- The run hangs under the session as a bracket. One bar is one agent. Sixteen run at once, so the later bars start as the first ones end.
- The marks above the turns are settings: the model and effort at the start, and the change to xhigh before the second turn.

### Parallel sessions in worktrees

![Workspace now with two bands, one for the home checkout and one for a linked worktree: chat 5 in the worktree still holds the replaced rule R1, drawn with an amber line, and the attention lane offers to tell it](../mockups/22-now-d-worktrees.png)

- **Shows.** A band for each worktree. Chat 5 works in a linked worktree at the same time as chat 3, and it still holds R1. The amber line is that delivery. Both bands read one working store, which lives in the home checkout.
- **You can.** Tell chat 5 now, or let the new rule reach it when its turn ends.

### A second harness

![Workspace now after a hand-over: chat 4 on GitHub Copilot ended, a hand-over mark on the trail, a Claude Code session in orange that read rule R2, and two harness chips in the scope bar with gauges and hearts](../mockups/23-now-e-second-harness.png)

- **Shows.** The task after a hand-over from GitHub Copilot to Claude Code. The Claude Code session carries its own colour, and it read R2 through the same tool. The scope bar now shows two harnesses, each with its gauge, and Claude Code with its hearts.
- **You can.** Open the hand-over note, or follow the task on the timeline.

## Budget and hand-over

### One gauge for every harness

![The budget sheet for GitHub Copilot, Claude Code and Codex: usage windows with the share used by this session, the time each comes back, hearts for the resets you hold, and a legend of gauge and heart states](../mockups/27-budget-1-sheet.png)

The gauge shows what was used before this session in a dim tone and what this session added in the harness's colour, with a mark at 80%. Each window has the time it comes back. A heart is a limit reset you hold: the number first, then up to four hearts, hollow for an empty place, and one struck heart at zero. Copilot has no resets, so it shows none. Claude Code does not report its resets, so the count is the one you entered. Codex reports its count. The numbers in the drawing are examples.

### Running low

![The hand-over sheet over Workspace now: Copilot at 96%, Claude Code and Codex as places to go with their gauges and hearts, a list of what goes with the task, the note, and the overseer's proposal in the Conversation tab](../mockups/28-handover-1.png)

- **Shows.** Copilot at 96% of the month with the task unfinished. The overseer proposes a hand-over. The sheet lists where the task can go, with each harness's room and resets, and what goes with it: the task, a packet of two rules, the branch, a pointer to the transcript, and a note you can edit.
- **You can.** Hand over, choose another harness, or wait. Nothing moves without your click.

## Settings

![The session sheet on three sessions, Copilot, Claude Code and Codex, with the same rows for model, context, effort and mode, a block of settings only that harness has, and the model picker](../mockups/18-settings-1-sheet.png)

The same four rows on three sessions. Copilot is reached through its SDK, so every row is live. Claude Code was started in a terminal, so the sheet only reads, and it says what is not reported. Codex runs on its app-server. The picker lists each model under the harness that offers it, with the window that harness reports. Names and numbers in the drawing are examples.

## Talking

![Five composer cards: the mind, an agent that waits, an agent that works, a task and the overseer](../mockups/14-talk-composer-states.png)

The selection sets the addressee. Each card shows the delivery line you see before sending, and the route behind it.

## The kit

![The Night chart kit: surfaces, text, agent hues, state colours, type, buttons, tabs, chips, cards, kinds and attention states](../mockups/15-style-night-chart-kit.png)

Every colour, face and part the frame uses, on one sheet. The numbers beside the colours are their contrast on the ground colour.

## Earlier set: three harnesses at once

The thirteen screens below were drawn on 12 November for three harnesses working in one repository at the same moment: the workspace shop at about 14:11. That is the rare case. They are kept because the frame, the composer, the acts and the marks in them have not changed. Where they differ from the screens above, the screens above are current.

## Earlier: Workspace now

### Copilot waits on you

![Workspace now: three agents around the mind, Copilot waiting, and the Conversation tab with its question, the overseer's draft and the composer](../mockups/03-now-1-waiting.png)

- **Shows.** Three agents docked around the mind. Copilot carries the amber wait ring and the gate glyph. The blue line is D-12 on its way to Copilot. The Conversation tab holds its question, the overseer's draft in dashed paper white, and the composer.
- **You can.** Send the draft, edit it, or type your own reply. The delivery line says the reply arrives now and in place, because the session is held.

### A question to the mind

![Workspace now: a five-hop path lit from a failing test to a decision, with the question, the answer and the query in the Conversation tab](../mockups/04-now-2-ask-the-mind.png)

- **Shows.** The answer as a path of five hops, from the failing test to the decision behind the change. Everything off the path dims. The thread holds the sentence, the query and its cost.
- **You can.** Edit the query and run it again, or jump to the same path in the timeline.

### One task

![Workspace now narrowed to the task checkout retry: two sessions, a decision, an open question, three files, a claim and a hand-off](../mockups/05-now-3-task.png)

- **Shows.** The canvas narrowed to the task checkout retry: its two sessions, its decision, one open question, three files, Claude Code's claim on a file, and a hand-off. The split ring marks a file that two agents touched four minutes apart.
- **You can.** Leave one note for both sessions. Hand the task off, lock it, or promote what should outlive it.

### One session

![Workspace now narrowed to one Claude Code session: what it was given, what it read, what it changed and what it claims](../mockups/06-now-4-session.png)

- **Shows.** One Claude Code session and its neighbourhood in three columns: what it was given, what it read and what it changed. The Inspector gives its worktree, its branch and when it was last seen.
- **You can.** Hold it, use **Give to session** to preview and confirm a revision delivery, hand it off, or leave a note for its next stop.

### Replay

![Workspace now in replay at 14:02:30, with acts and the composer off](../mockups/07-now-5-replay.png)

- **Shows.** The same canvas at 14:02:30, while Claude Code is recording D-12. The scope bar, the time strip and a banner all say replay.
- **You can.** Scrub and read. Acts and the composer are off until you return to live.

## Earlier: Timeline

### One workspace

![Timeline: one lane for each session grouped by task, two deliveries of a decision, one overlap and a gate](../mockups/08-timeline-1-lanes.png)

- **Shows.** One lane for each session, grouped by task. A bar is a turn. The two curves are D-12 being given to Codex and to Copilot, each in the receiver's hue. The striped band marks two agents on one file. Copilot's lane ends in a gate.
- **You can.** Select a curve to inspect the delivery: from whom, to whom, by which route, and whether it was cited.

### One session

![Timeline: one Copilot session as turns and tool calls, with what it was given and the gate where it waits](../mockups/09-timeline-2-session.png)

- **Shows.** Copilot's session opened into turns and tool calls, with the fact and the decision it was given above the lane. The gate prints the question. The thread on the right follows the selected turn.
- **You can.** Select a turn to scroll the thread to it, and answer the gate from the composer.

### Everything

![Timeline: one lane for each workspace across the day](../mockups/10-timeline-3-everything.png)

- **Shows.** One lane for each workspace across the day, with one trace for each agent.
- **You can.** Go in to a workspace to see its sessions.

## Earlier: Memory

### The workspace mind

![Memory: the list of decisions, facts and tasks with source, basis, deliveries and status, and one decision in the Inspector](../mockups/11-memory-1-list.png)

- **Shows.** Every decision, fact and task in .mind/, with its source, its basis, how many sessions were given it, and its status. The Inspector shows the file path and the deliveries.
- **You can.** Filter by kind, show superseded items, and correct, pin for retention or propose retracting the selected one.

### Correcting a decision

![Memory: a correction with its stages, the session still on the old decision, and the Markdown change for the pull request](../mockups/12-memory-2-correct.png)

- **Shows.** The old text and the new, the four stages of the act, the session still working from the old decision with the two files it changed, and the change as the pull request will show it.
- **You can.** Tell Codex. It is resting, so the message starts a new turn, and the delivery line says so.

### Your mind and your harnesses

![Memory at the widest scope: personal items, and what is known about each of the three harnesses](../mockups/13-memory-3-you.png)

- **Shows.** At the widest scope, your personal items and what is known about each harness, with the levels at which each is attached.
- **You can.** Correct or retract a personal item, and give the overseer a standing instruction.

## Earlier: Presence

### The list

![Presence: four workspaces with the state of each harness, what needs you and the last activity](../mockups/01-presence-1-list.png)

- **Shows.** Each workspace with the state of each harness in it, what needs you, and the last activity. This is the form built by 11 December.
- **You can.** Open a workspace, or ask a question across all of them.

### Tiles and grid

![Presence: two pinned workspaces as tiles above the grid of workspaces by harness](../mockups/02-presence-2-grid.png)

- **Shows.** Two pinned workspaces as small constellations, above the grid of workspaces by harness. This is the later form.
- **You can.** Pin a workspace, and go in by opening a tile or a row.

## Not drawn yet

- The first run: constellate init and an empty workspace.
- Search results from Ctrl+K.
- A failed agent and a deadlock on the canvas.
- The laptop and tablet layouts.
- Dictation in progress.
- Settings: holds, the overseer's level, and pruning.

- The configuration page that lists each harness's files and who wrote each entry.
- A workflow launch as a card in the attention lane.
