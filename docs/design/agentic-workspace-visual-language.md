# Starchart: a visual notation for coding agents

Starchart is the name of the agentic workspace visual language below (named 7 December 2026). It is how Constellate draws what each session was given, what it made with it, and where each rule came from. Designed by Jose Luis Latorre Millas for Constellate, with help from Claude and other AI models in polishing its visual metaphors.

## One grammar, four views

This language adds three things to the graph grammar: actors, time and attention. Its governing rule is short: **matter says what, light says who**. Nodes keep their neutral shapes. Everything in motion carries the hue of the agent that caused it.

A view exists to answer one question, and the question picks its form. There are four views, and only one of them is a node-link graph. The Proposal tab says which parts of each are built by 11 December.

| View | Question | Form | Scope |
| --- | --- | --- | --- |
| Presence | Where am I working, where did I work, and what needs me? | A grid of workspaces by harness, with tiles for a few pinned workspaces | Every workspace |
| Workspace now | Who is doing what right now, and around which knowledge? | A canvas for one task: sessions on a trail, the rules above them, their work below. The earlier form, agents docked around the mind, is kept for several agents at once | One workspace |
| Timeline | How did a session go, and how did the sessions affect each other? | Lanes that run left to right. A lane expands to show its turns and tool calls | One workspace: all its sessions, or one |
| Memory | What do we know, where is it kept, and is it right? | A list with an inspector, linked to the canvas | One workspace, with your personal items shown read-only |

The Application tab places the four views in one frame. It also extends the scope below one workspace, to a task and to a session.

### What every view shares

- **Kinds keep their shapes.** A decision is a diamond and an agent is a hexagon in every view.
- **An agent keeps its hue, its monogram and its place.** Its column in the grid, its dock on the canvas and its lane in the timeline follow one order.
- **State marks are the same everywhere.** The eight attention states look the same in a grid cell, on a hexagon and on a lane.
- **One selection.** Select an item anywhere and it lights in every open view: on the canvas, in the memory list, and on the timeline where it was written and each time it was read.
- **One clock.** Scrub the timeline, and the canvas and the memory list show that moment.
- **One filter.** Choosing a harness narrows every view at once.

### Two dials

| Dial | Stops | Effect |
| --- | --- | --- |
| How many workspaces | All, a few pinned, one | The grid, the tiles, the canvas. Moving between them is one zoom: a tile's disc grows into the canvas's mind |
| Which harnesses | All, or one | In the grid it picks a column. On the canvas it hides the other agents' light. On the timeline it collapses the other lanes |

The Application tab names the controls. The breadcrumb is the first dial, and it also goes below a workspace to a task and a session. The harness chips are the second dial.

Panels cannot be rearranged freely. Fixed places are part of the language: an agent always docks in the same spot.

### What merged and what split

| Before | Now | Why |
| --- | --- | --- |
| Sky tiles and the presence grid | Presence | One question at two densities |
| The orrery | Workspace now | Unchanged, and named for what it answers |
| The score and the flight path | Timeline | One time axis at two zoom levels. Expanding a lane replaces a change of screen |
| The mind at the centre of the orrery | Workspace now and Memory | The graph shows how knowledge connects. The list is for reading and correcting it |

The older names remain as names for the forms. The sky is the tiles, the orrery is the canvas, the score is the lanes, and a flight path is one expanded lane.

### Chats on demand

Chat text appears in three steps and never by default.

1. **Mark only.** A session is an arc or a lane, and a turn is a tick or a bar.
2. **Peek.** Hover, or touch and hold, to read the prompt's first line and the last reply in two or three lines.
3. **Pinned.** A click opens the transcript beside the view, scrolled to that turn.

The one exception is a waiting agent. Its question is printed on its gate, because that text is the thing you need. Prompts and replies come from the local trace and never enter the shared mind.

The Application tab adds the other direction. The pinned transcript is the Conversation tab of the side panel, and the composer under it is how you answer, leave a note or start a turn.

### Nouns

| Noun | Meaning | T3 Code calls it | VS Code calls it | Mark |
| --- | --- | --- | --- | --- |
| Workspace | One or more repositories that ship together, and their shared mind | Project | Workspace | The constellation |
| Repository | One Git repository inside a workspace, with its own .mind/ | Project | Folder | A sector of the mind, once a workspace has two |
| Harness | The runtime that drives a model, such as GitHub Copilot, Claude Code or Codex | Provider | Harness | A two-letter monogram |
| Agent | One harness at work in a workspace | Provider instance | Agent | Hexagon |
| Task | A goal that one or more sessions work on, possibly in different harnesses | None | None | Capsule |
| Session | One continuous run of an agent | Thread | Session | An arc around the hexagon; a lane in the timeline |
| Turn | One request and the work it triggers | Turn | Chat turn | A tick on the arc; a bar in the timeline |
| Step | One tool call inside a turn | Activity | Tool call | Square bead |
| Claim | A hold on a task or file | None | None | Tether |
| Memory item | A decision or fact with its source | None | Memory note | Diamond or star in the mind |
| Attention | A point where a person must act | Approval | Inbox item | Gate glyph |
| Stall | A stop that leaves a goal open | None | None | Hourglass glyph and wait ring |
| Overseer | The agent that triages attention for you | None | None | Double-outlined hexagon in paper white |

### Agent identity

- An agent takes the next identity hue at first appearance and keeps it for the life of the workspace.
- Each agent also has a two-letter monogram and a fixed dock position, because only three hues are safe alone.
- Harnesses are shown by monogram, never by vendor logo.

The first release has three monograms: CP for GitHub Copilot, CC for Claude Code and CX for Codex. Copilot attaches first, so it takes the first hue and the first dock.

## Attention states

Every agent, and every goal, is in exactly one of eight states. Each state has its own mark, and each is detected from events the harness already emits or from one query over the mind.

![attention states · 8 states, one mark each](../figures/workspace-01-attention-states.png)

*attention states · 8 states, one mark each*

Working and resting are the quiet pair. The other six each ask something of you, of another agent or of the overseer.

| State | Means | Detected from | Mark on the hexagon |
| --- | --- | --- | --- |
| Working | A turn is running and events are arriving | Tool and model events within the last minute | Lit in its hue; the session arc advances |
| Resting | The turn ended and nothing is open | A stop whose last message reports completion, with no open task | Dim, with a closed arc |
| Waiting on you | It asked a question or needs an approval | A notification or permission event; a stop whose last message is a question; a pending request in T3 Code | A gate glyph and a wait ring; a gate in the attention lane |
| Waiting on an agent | Its next step needs something another agent holds | A `WAITS_ON` relationship, derived from claims and task dependencies | A taut tether to the holder, ending in a stop bar |
| Deadlocked | Agents wait on each other in a loop | A cycle over `WAITS_ON` | The loop of tethers outlined in the critical colour; one gate for the whole loop |
| Stalled | The goal is open, nobody was asked, and nothing moves | A stop with the task still open and no question; the same call failing three times; or three minutes of silence while no tool is running | An hourglass glyph and a wait ring |
| Paused | A person or the overseer stopped it on purpose | An interrupt event; a snooze or interrupt in T3 Code; a pause act | Two bars, and no gate |
| Failed | The session ended with an error | A session end that carries an error | A cross in the critical colour; a gate that carries the error's first line |

The harnesses supply most of this. [Claude Code](https://code.claude.com/docs/en/hooks) has notification types for permission prompts, idle prompts and agents that need input, and its stop hook receives the last assistant message. [Codex](https://developers.openai.com/codex/hooks) has permission-request and interrupt events, and its stop hook receives the last message too. [Copilot](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-hooks-reference) has permission-request and notification events. The classifier that reads a last message as done, asking or giving up is new work.

A state is a summary of four separate observations: whether the harness is still reporting, what the turn is doing, whether the task is open, and whether the result was checked. The hexagon shows the summary. The inspector shows all four, each with its source and its age, so every state can explain itself. The second proposal keeps these as separate axes on screen; here they sit one click down.

Rules:

- **A state is a still mark.** Nothing pulses while an agent waits. The wait ring fills clockwise with elapsed time, which is data.
- **A change of state is an event.** The old glyph flips to the new one in 300 ms and the hexagon rings once.
- **Every state but working shows its age** beside the hexagon at Planet zoom, such as "4 min".
- **The wait ring has a budget.** It fills over five minutes for a gate and three for a stall, then turns to the warning colour. Both are settings.
- **A goal carries the worst state among the agents that hold it.** A task that nobody holds is drawn hollow.
- **Deadlock is found by a query.** The server keeps `WAITS_ON` current as claims and dependencies change, and a cycle over it is a deadlock.
- **A running tool is work.** A test run or a build can be silent for ten minutes. While a tool call is open the agent stays working, and the hexagon shows the tool's name and its elapsed time.
- **Stalled is a judgement.** It comes from a rule and a time window, and the inspector shows both. Silence alone never proves that an agent is stuck.
- **Last seen.** Hooks report only when something happens. When an adapter loses its connection, or a session has been silent for fifteen minutes, the hexagon's outline turns dotted and its age reads "last seen 22 min". The state shown is then the last one known, not a claim about now.
- **Resting is not checked.** Resting says the agent stopped and no task is open. A task shows a hollow tick when the agent says it is done, and a solid tick only after a passing test run or your own confirmation.
- **Hold, not pause.** No harness here can freeze a running turn and resume it. Constellate can interrupt a thread in T3 Code, cancel a turn through the Agent Host, or refuse the next tool call through a hook. The paused mark appears only after one of those was seen to take effect.

```cypher
MATCH (s:Session)
WHERE EXISTS { MATCH (s) (()-[:WAITS_ON]->()){1,6} (s) }
RETURN collect(s.id) AS deadlocked
```

I ran this on Relate 1.0.0 with two sessions waiting on each other and a third waiting on one of them. It returned the two in the loop in about 2 ms. Write `WAITS_ON` when a claim or dependency is written: a single pattern that walks claim, dependency and claim again cannot close the loop, because a relationship may not repeat within one match.

## Presence: every workspace

Presence shows every workspace you have, working or not, and what each one needs from you. It comes at two densities: a grid for everything, and tiles for the few workspaces you pin.

### The grid

The grid has one row per workspace and one column per harness. It shows where each harness is set up, where it is working and where it is stuck. A workspace with no running session stays in the grid, dimmed, with the time since its last activity.

![presence grid · 4 sample workspaces, 3 harnesses](../figures/workspace-02-presence-grid.png)

*presence grid · 4 sample workspaces, 3 harnesses*

Claude Code works in two workspaces, waits on you in web-shop and rests in docs-site. Codex is stalled in payments-api. Copilot is not set up in web-shop and is paused in docs-site.

| Element | Mark | Encodes |
| --- | --- | --- |
| Harness rail | One chip per harness along the top, with its monogram | Which harnesses are configured on this machine. A broken outline means a hook file or the MCP entry is missing |
| Row | A workspace name | One workspace. Rows sort by what needs you, then by recency |
| Cell | The attention-state mark of that harness in that workspace | Working, resting, waiting, stalled, paused or failed |
| Empty cell | A short dash | The harness is not set up in that workspace |
| Needs you | A count at the row's end | Gates in your part of the lane |
| Handled | A second count | Gates the overseer closed today |

Rules:

- Columns keep the dock order, so an agent sits in the same column here as on its docking ring.
- A tap on a cell opens that agent's lane in the timeline. A tap on a row opens its canvas.
- A tap on a chip with a broken outline shows the one line of configuration to add.
- The grid holds every workspace. Tiles are for the two or three you pin.

### Reading by harness

A column is a harness, so the grid already answers "where is Claude Code working?". Tapping a harness chip sorts the rows by that harness's state and dims the other columns. The same filter then holds on the canvas and the timeline.

### Pinned tiles

A tile is a workspace at the middle zoom stop: larger than a grid row and smaller than the canvas. Pin the two or three workspaces you are moving between. One glance at a tile answers five questions. This form was called the sky.

![sky · three sample workspaces with sample counts](../figures/workspace-03-sky.png)

*sky · three sample workspaces with sample counts*

The first tile needs two answers. The second needs one and has an open conflict. The third is quiet.

| Question | Where the answer sits |
| --- | --- |
| Who is working? | Lit hexagons on each tile |
| Who is waiting on me? | The count in the gate glyph, and the total in the top bar |
| Where are the conflicts? | A warning notch on the tile's disc |
| What changed in the mind? | The change badge and the pulse line |
| What is it costing? | Spend today, in the top bar |

### What a tile shows

| Element | Mark | Encodes |
| --- | --- | --- |
| Mind disc | A disc at the centre, sized by node count on a square-root scale | How much the workspace knows |
| Agents | Small hexagons around the disc, lit or dim, each in its hue | Who is present and who is active |
| Attention count | A number inside a gate glyph, top right | Items waiting on a person |
| Conflict notch | A warning notch on the disc's ring | Unresolved contention |
| Change badge | A signed count beside the disc | Memory items added since your last visit |
| Pulse line | A sparkline along the foot | Events per minute over the last hour |

### Rules for tiles

- Tiles sort by attention count, then by recency.
- Every tile shows the same things in the same places.
- State colour appears only for exceptions. A healthy sky is quiet.
- A tap always goes one level down: tile to canvas, agent to its lane.
- The move between levels is one continuous zoom. The tile's disc becomes the canvas's mind, and an agent's hexagon unrolls into its lane.

### Recent workspaces

Below the grid sits a plain list: workspace name, last activity, and what needs you. On a small screen it replaces the grid. For the hackathon this list, with a one-row strip of harness chips above the canvas, stands in for the drawn grid.

## Workspace now: the orrery

Workspace now shows one workspace at a time, because one canvas is one mind and one Relate store. The canvas, called the orrery, puts that mind at the centre and docks the agents around it. Every read and write becomes a visible stream between an agent and the thing it touched.

![orrery · three agents, one mind, one attention lane](../figures/workspace-04-orrery.png)

*orrery · three agents, one mind, one attention lane*

Claude Code holds a task and is writing a decision. Codex is reading that decision. Both have touched the same file, so it shows a split ring. Copilot waits for an approval, which also sits in the attention lane.

### Layout

- **Centre.** The mind in constellation layout, in three regions: code (files, symbols, tests), work (tasks and claims) and knowledge (decisions and facts).
- **Docking ring.** Agents as hexagons at fixed positions on an outer ring.
- **Foot.** The attention lane: gates that wait, in two parts. The overseer triages on the left, and what remains for you sits on the right.

### Elements

| Element | Mark | Encodes |
| --- | --- | --- |
| Agent | Hexagon with a monogram, in the agent's hue | One harness at work |
| Session arc | An arc around the hexagon, with ticks | Context used so far; each tick is a turn |
| Agent state | One of eight marks; see Attention states | Its attention state |
| Read stream | Particles from the touched nodes to the agent | A recall |
| Write stream | Particles from the agent to new or changed nodes | A write |
| Tether | A steady thin line from an agent to a task or file | A claim: the lock made visible |
| Contention | A split ring in both agents' hues with a warning notch; both tethers shake twice | Two agents on one target |
| Hand-over | A comet along the docking ring from one agent to another | Context handed over; it leaves a `HANDED_TO` line in the mind |
| Attention lane | Gates in a row at the foot, oldest first, in two parts: triage and yours | Approvals, questions and conflicts that wait |
| Overseer | A double-outlined hexagon in paper white at the head of the attention lane | The agent that triages gates for you |
| Wait-for tether | A taut line from a waiting agent to the agent that holds what it needs, ending in a stop bar | One agent waiting on another |
| Deadlock loop | Tethers that close a loop, outlined in the critical colour | Agents waiting on each other |

### Rules

- An agent keeps one hue in every view.
- Streams fade within two seconds. Tethers last as long as the claim.
- Warning colour appears in the mind for contention only.
- The mind does not rearrange itself when agents act. Only light moves.

### The overseer in the orrery

The overseer is drawn as an agent, because it is one, but it sits apart: a double-outlined hexagon at the head of the attention lane. It acts for you, so it carries your paper white, in dashes. The lane has two parts, triage on the left and yours on the right.

![triage · one question, two outcomes](../figures/workspace-05-triage.png)

*triage · one question, two outcomes*

Codex stops with a question and a gate opens in triage. The overseer reads the mind. With a recorded answer it replies and the gate closes. With none, the gate moves to your side with a draft.

1. **A gate opens in triage** when an agent stops with a question, stalls or fails.
2. **The overseer reads the mind.** A read stream runs from the items it found to its hexagon, and those items pulse, so the retrieval is visible.
3. **It answers, if a recorded answer exists and its level allows.** A dashed white stream runs from the overseer to the agent, the gate closes with a small dashed tick, and the agent lights up again.
4. **Otherwise it passes the gate on.** The gate slides right into your part of the lane, carrying the overseer's draft and the items it found.
5. **Either way it leaves a record.** An intervention blooms in the work stratum, tied to the gate, the agent and every item used.

Rules:

- Anything the overseer decided keeps a dashed ring until you confirm it or the review window passes.
- Tapping a closed gate opens the intervention: the question, the answer, its sources, and an Undo that sends the agent a correction.
- The overseer never draws a tether. It holds no tasks and claims no files.
- With the overseer switched off, the lane has one part and every gate is yours.

The Proposal tab describes what the overseer is allowed to do at each level.

## Timeline: sessions from left to right

The timeline is one view at two zoom levels. Zoomed out, every session in the workspace is a lane on one time axis, and the view draws the moments where sessions touched: a decision one wrote and another read, a file two edited, a hand-over. Zoomed in, one lane expands in place to show its turns, tool calls, reads and writes. Nothing changes screen.

### All sessions: the lanes

![score · four sessions, three ties, one collision, one hand-over](../figures/workspace-06-score.png)

*score · four sessions, three ties, one collision, one hand-over*

Session A wrote two items that B and C later read. A and B touched the same file in the same window. B handed its work to session D.

| Element | Mark | Encodes |
| --- | --- | --- |
| Lane | One row per session, grouped by workspace and then by agent | A session's life |
| Turn bar | A bar in the agent's hue; hatched while it waits on a person | One turn |
| Share tie | An arc between two lanes with a dot at its top | One session wrote a memory item and another was given it by recall. The dot is the item. The arc thickens once the second session cites the item |
| Collision band | A striped vertical band across the lanes involved | Two sessions touched the same file within the window. Stripes mean overlap, which is all that paths can show. A solid border means Git reports that the two branches cannot merge cleanly |
| Hand-over | A diagonal connector from the end of one bar to the start of another | Context handed over |
| Activity strip | A thin histogram across the top | Events per minute over all lanes |
| Now line | A vertical line at the right edge in live mode | The present |

### What the lanes answer

- Did the agents build on each other? Many ties say yes; none says they worked in silos.
- Where did they collide, and how often?
- Which session did the others depend on?

### One session: the expanded lane

Expanding a lane draws that session as a line through time, called its flight path. The agent's turns run along a spine, what it read arrives from above, and what it wrote leaves below. The other lanes shrink to thin bars and keep their ties.

![flight path · one session, three turns](../figures/workspace-07-flight-path.png)

*flight path · one session, three turns*

This session read a decision before it edited anything, waited once for approval, hit one failed tool call, and wrote back a decision, a change and a fact.

| Element | Mark | Encodes |
| --- | --- | --- |
| Spine | A horizontal line in the agent's hue | The session, left to right in time |
| Turn | A segment between two ticks, with the first words of the prompt above it | One request and the work it triggered |
| Step | A square bead on the spine | One tool call. Width is duration. Hollow while running; a cross-notch if it failed |
| Read | An arc that drops onto the spine from above, with one particle | A recall from the mind. The far end names what was read |
| Write | An arc that leaves the spine downward | A decision, fact or change written to the mind |
| Context gauge | A thin band under the spine that fills | Share of the context window in use. A notch marks a compaction |
| Gate | A diamond-shaped gap in the spine, in warning colour | Waiting for a person: an approval or a question |
| Branch | A thinner line that leaves the spine and rejoins it | A sub-agent |
| Files strip | Rows of ticks at the foot, one row per file | Which files were touched, and when |
| Bracket | A line under the spine with many branches stacked inside it as thin bars, grouped by phase | A run: a workflow, a fleet, or any group of sub-agents started for one purpose |
| Setting mark | A small dot on a stem above the spine, with the new value beside it | The model, effort or mode of the session changed |

### Reading an expanded lane

- Dense beads with no arcs above: the agent is working without consulting the mind.
- Many reads and no writes: it is learning and recording nothing.
- A long gate: it is waiting on you.
- A branch that never rejoins: a sub-agent that did not report back.

### Interaction and replay

- Click a bead to open that tool call's input and output.
- Click an arc to jump to the node it touched, on the canvas.
- Peek a turn to read its prompt and its last reply.
- Drag the scrubber to replay. The canvas and the memory list follow.
- While you look at the past, the present keeps arriving. A counter on the Live button counts new events, and nothing animates as if it were happening now.
- Acts belong to the present. Scrubbed back, the act buttons are disabled, and a gate is always answered in the live session.
- An event that arrives late, after a reconnect, is filed at its own time with a late mark. It is not replayed as new.
- A gap in the record is drawn as a gap: a hatched stretch of lane labelled "not observed", never a guessed bar.

### Linked views

- Brush a time range to filter the canvas to that range.
- Click a tie to select the shared item in the mind.
- Click a collision band to open the file with both changes.

## Memory: what the workspace knows

Memory answers three questions about the workspace's knowledge: what do we know, where is it kept, and is it right? Reading and correcting are list work, so this view is a list with an inspector. It opens as a panel beside the canvas, and the two stay linked.

![memory panel · 4 sample items, 1 selected](../figures/workspace-08-memory-panel.png)

*memory panel · 4 sample items, 1 selected*

The selected row is a decision that Claude Code recorded and Codex later read. The inspector shows where it came from, who used it and the file that holds it.

### What a row shows

| Part | Shows |
| --- | --- |
| Kind | The diamond of a decision or the star of a fact, as on the canvas |
| Text | The item, in one or two lines |
| Author | The agent's monogram in its hue, or paper white for you |
| Scope | Where the item lives: shared, in a Markdown file under `.mind/`; local, in this machine's trace; or personal, in your profile |
| State | Proposed, confirmed, superseded or retracted, with the ring styles used on the canvas |
| Use | How often it was read, and when last. An item nobody reads fades |

### The inspector

- **The full text and its history**: each version, and who wrote it.
- **Provenance**, as a short path: the session and turn that wrote the item, and the symbols, files or tasks it is about. Tapping one lights it on the canvas.
- **Readers**: every session that received the item, newest first. This is the list form of the timeline's ties.
- **Storage**: the file path of a shared item, with one control to open the Markdown and one to show its Git diff.
- **The statement** that fetched all of this, as in every view.

### What you can do

- **Correct, pin and retract**, as defined under Acting on the graph in the Graph visual language tab. Each is a write with you as its author. On a shared item the Markdown file changes, and the change waits in Git as a proposal.
- **See who holds the old one.** Correcting an item runs one query: every session that was given the earlier version, and the files it changed while holding it. Those sessions take a review mark on the canvas and in the timeline, and one tap sends each the new version. Their work is marked for review, never as wrong.
- **Change the scope.** The breadcrumb narrows the list to a task or a session. It also widens it to your personal mind and to what is known about each harness.
- **Filter and group** by kind, scope, author and state.
- **Search** by meaning or by keyword, with the same `SEARCH` the agents use.
- **Ask as an agent.** Type a question and the list shows what recall would return for it, in rank order with scores. It answers "why did the agent not know this?".

### Rules

- The list holds durable knowledge only: decisions and facts. Sessions, turns and tool calls belong to the timeline.
- The default order puts what needs review first: proposed items, then overrides of a personal habit, then the most recent.
- Nothing is deleted here. A retracted item stays as a ghost row that you can restore.
- Personal items appear with their scope mark and are read-only in a workspace.
- The panel and the canvas share one selection, so the graph around an item is always one glance away.
- A draft, a saved item and an item given to an agent are three different things, and the inspector says which. Saving does not reach a running session; only recall or an act does.
- The inspector lists who was given an item, when, by which route, and whether they cited it.

## Honest states

Never draw more than was observed. That rule is the second proposal's, and these eleven situations are where a calm screen could be read as good news.

| # | The situation | What is drawn | What must not be drawn |
| --- | --- | --- | --- |
| 1 | A harness is configured and reports no session | A dim chip that reads "no sessions" | A working mark; configuration is not activity |
| 2 | A harness stopped reporting | Its last values, dotted, with "last seen"; counts read "1 of 2 harnesses reporting" | Zeroes |
| 3 | A tool has run silently for minutes | Working, with the tool's name and elapsed time | Stalled, or waiting on you |
| 4 | A turn ended and its task is open | Stalled; or waiting on you when the last message asks something | Resting |
| 5 | An agent says it is done | A hollow tick on the task | A solid tick |
| 6 | Two sessions touched one file | A striped band: overlap | A conflict, unless Git reports one |
| 7 | Recall returned an item to a session | Given | Read, used or understood |
| 8 | A decision was corrected after it was given | The new item supersedes the old; earlier holders are marked for review | Their work marked wrong, or the old context shown as withdrawn |
| 9 | The reply to an act never came | Unknown, until the next event settles it | Failed, or a silent retry |
| 10 | An event arrived late | Filed at its own time, with a late mark | A fresh animation |
| 11 | A session's file recording stopped | ⊘ in its lane where it stopped; the Inspector and the chat say when and why | Its later files as never written, or its plan as unticked |

![honest marks · 6 pairs, observed on the left](../figures/workspace-09-honest-marks.png)

*honest marks · 6 pairs, observed on the left*

Read each pair from left to right. The left mark needs an observation. The right one is what Constellate draws when it has none.

A harness that Constellate cannot see counts as unknown in every total. A failed refresh keeps the last values with their age. Neither is ever replaced by zero.

## Reading tests

Before the screens are polished, test whether people read the language correctly. The method comes from the second proposal, and the ten scenes are the rows above.

- Each scene is a file: a snapshot and a short run of events, in the format the renderers consume.
- Show a scene to a person who has read the one-page key. Ask three questions: who has to act next, what supports that, and what would you do?
- Score each answer against the written one, and time it. Three people are enough to find a mark that misleads.
- Show each scene once still and once animated. Motion that does not raise the score comes out.
- The same ten files then serve as the renderer's regression tests and as the replay that ships with the entry.

A scene that two of three people misread is a fault in the language. Fix the mark, not the tooltip.

## Event to motion

Each event from a harness becomes one write in the Relate store and one motion on screen. Nothing appears that the store cannot explain.

| Event | Arrives by | Written to the mind | Motion |
| --- | --- | --- | --- |
| Session starts | Hook or telemetry | `(:Session)-[:RUN_BY]->(:Agent)` | The hexagon lights and a new arc begins |
| Prompt submitted | Hook | A `Turn` in the session | A tick on the arc; a new segment on the spine |
| Recall | MCP tool | `(:Turn)-[:READ]->(item)` | A read stream from the items to the agent; each item pings |
| Tool call starts and ends | Telemetry span or hook | A `ToolCall` with status and duration | A bead on the spine, hollow until it ends |
| File edited | Hook on edit tools | `(:Change)-[:TOUCHES]->(:File)` | A write stream to the file, which brightens |
| Decision or fact recorded | MCP tool | A `Decision` or `Fact` with `MADE_IN` and `ABOUT` | A node blooms beside what it concerns |
| Task claimed or released | MCP tool | `(:Session)-[:CLAIMED]->(:Task)` | A tether draws, or retracts |
| Contention found | A check on each claim | A `CONFLICT` between the two claims | Split ring, warning notch, both tethers shake |
| Hand-over | MCP tool | `(:Session)-[:HANDED_TO]->(:Session)` | A comet along the docking ring |
| Approval requested, then granted | Hook | A `Gate` with its status | A gate opens in the attention lane, then closes |
| Compaction | Telemetry | A property on the turn | A notch on the context gauge |
| Tool call failed | Telemetry or hook | Status on the `ToolCall` | A cross-notch on the bead |
| Sub-agent starts and returns | Telemetry | A child session | A branch leaves the spine and rejoins |
| Session ends | Hook | End time on the session | The hexagon dims and the arc closes |
| Agent stops with a question | Stop hook, with the last message | A Stall of kind question on the session | A gate opens in triage and the hexagon takes the gate glyph |
| Overseer answers or escalates | The overseer | An Intervention that resolves the stall and points at each item it used | A read stream from the mind to the overseer; then a dashed white stream to the agent, or the gate slides to your lane |
| Agent waits on another agent | A check on each claim and dependency | A WAITS_ON relationship between the two sessions | A taut tether with a stop bar |
| Deadlock found | A cycle query after each new wait | A Stall of kind deadlock on each session in the loop | The loop is outlined and one gate opens for all of it |
| No progress within the threshold | A timer in the mind host | A Stall of kind stalled | The hourglass appears and the wait ring starts to fill |
| You act on the graph | The observatory | An Act by you, plus the change itself | The change animation, in solid white |
| A workflow or a fleet starts | Telemetry | A run | A bracket opens under the spine and its branches stack inside |
| Model, effort or mode changes | Telemetry | A dated span of settings on the session | A setting mark above the spine |

Every written item carries a sequence number. Replay is therefore one ordered query over the store, and live mode is the same query polled from the last number seen.

## Runs, sub-agents and settings

Added on 12 November 2026 with the connector design. The rules are in the Application tab, under Connectors and settings. The drawings are in the Screens tab.

| Thing | Workspace now | Timeline |
| --- | --- | --- |
| Sub-agent | A small hexagon in its parent's hue, with no monogram. Filled is finished, lit with a dot is working, faint is not started, a red cross is failed. | A branch: a thinner line that leaves the spine and rejoins it. |
| Run | A tray beside the session that started it, with one column for each phase, holding its sub-agents. Past forty agents a phase folds into a count bar. | A bracket under the spine. Its branches are stacked inside as thin bars, grouped by phase. |
| A session that orchestrates | A second, thin outline around its hexagon. | Nothing extra. The bracket says it. |
| A setting that changed | Not drawn. The Inspector shows the current values. | A setting mark above the spine, with the new value. |
| Finding | A fact with the dot of the harness that found it, tied back to the run. | A star at the end of a dotted line from the bar of the agent that found it. |

## One harness: sessions, rules and budgets

Added on 15 November, when the views were redrawn around the common case: one harness, one session after another. The marks above stay. These are new, and the first ten screens in the Screens tab use them.

### Three rules of placement

- **Time runs left to right.** In Workspace now the trail gives the order of sessions and is not to scale. The Timeline is to scale.
- **Above a session is what it was given. Below it is what it made.** Rules sit above the trail. Files and checks sit below it.
- **A session carries the colour of its harness.** A harness is no longer a place on the canvas.

### Marks

| Mark | Drawn as | Means |
| --- | --- | --- |
| Session, live | A hexagon in the harness colour, full size, with its state ring | A session that works, waits or rests |
| Session, ended | A small hollow hexagon | It has ended. Its place on the trail is its order |
| Trail | A thin line through the sessions | The order in which they ran |
| Rule said by you | A solid diamond with a dot | A revision whose words are yours |
| Assumption | A dashed diamond | A revision that an agent inferred. It is not yet a rule of yours |
| Proposal | A dashed amber diamond | A revision that waits on you |
| Replaced | A dashed grey diamond with its label struck through | A revision that is no longer the rule |
| Delivery | A line from a revision to a session, with the packet's id. On the Timeline, a small diamond on the lane | That session received that revision |
| Old delivery | The same line in amber, dashed | The revision has been replaced, and the session has received nothing newer |
| File version | A ring below its session | Something the session wrote |
| Check | A small square with a tick or a cross. Dashed while it runs | A check on the file above it |
| Your words | A white ring with a dot | A turn of yours that a rule was made from |
| Path | A white line, two pixels wide | The way from a check back to your words |
| Band | A rounded panel with the worktree's folder and branch | One worktree. Sessions in different bands can run at the same time |
| Hand-over | A note glyph on the trail, between two sessions | The second session continues the first, in another harness |
| Gauge | A bar in three parts with a mark at 80% | Used before this session in a dim tone, used by this session in the harness colour, and what is left |
| Heart | Filled, hollow or struck | A limit reset you hold, an empty place, or none left |

### Colour

- **Amber still means one thing: it needs your eye.** A proposal that waits on you is amber, and so is work done under a rule that has since been replaced.
- **White is yours.** A rule you stated, your words, and the path back to them are paper white.
- **Hearts take the harness colour.** Red stays reserved for failure, so a heart is never red.
- **A dashed outline is something not yet settled:** an assumption, a proposal, a check that is still running, a usage window that is not reported.

### Basis, in new words

The basis of an item was drawn as observed, declared or derived. For rules it is now drawn in the words that matter to the person reading.

| Before | Now | Glyph in lists |
| --- | --- | --- |
| Declared, by a person | Said by you | A ring with a dot |
| Declared by an agent, or derived | An assumption | A dashed ring |
| Observed | Observed, by a check or a hook | A filled dot |
