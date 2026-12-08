# Starchart

Starchart is our visual language for coding agents at work: how Constellate draws what each session was given, what it
made with it, and where each rule came from. Designed by Jose Luis Latorre Millas for Constellate, with help from Claude
and other AI models in polishing its visual metaphors. Its full design is
[the visual language](../design/agentic-workspace-visual-language.md); this guide is what the app draws of it today,
mark by mark, and where each mark appears. The window around the marks has a guide of its own,
[the Constellate interface](interface.md); the walkthrough's [legend](README.md#2-the-legend-every-mark-first) has an
enlarged icon for most marks.

The rule this guide holds to is the app's: **draw only what was observed**. What was not observed is drawn dashed or
said as *not reported*; no number is made up.

**Pictures.** Every picture is a real still or frame of the app. Three kinds are used, and each picture says which: the
live run of 8 December 2026 (real Claude Code, workspace `what-can-i-cook`), the walkthrough's live run of 7 December
(workspace `take-8dec-b`), and the app on 5 December replaying the recorded live Claude Code run of 18 November (the
checkpoint story, [its provenance](../../demo/recordings/first-live-claude/README.md)); that last is an earlier build,
whose header and rail differ a little from today's. The icons in the tables are the walkthrough's, cut from stills of the
7 December run and enlarged pixel for pixel. [The list at the end](#where-the-pictures-come-from) gives every source.

## The map

Where Starchart is drawn, then every mark, as a tree. Each name opens its section.

- [The grammar](#the-grammar)
  - [Shape says what](#shape-says-what)
  - [Light says who](#light-says-who)
  - [A dashed line is not settled](#a-dashed-line-is-not-settled)
  - [Place says when and which way](#place-says-when-and-which-way)
- [Where it is drawn](#where-it-is-drawn)
  - [The header](#the-header)
  - [The Workspace canvas](#the-workspace-canvas)
  - [The Timeline](#the-timeline)
  - [The Memory graph](#the-memory-graph)
  - [The chat and the lists](#the-chat-and-the-lists)
- [The marks](#the-marks)
  - [Session](#session): the hexagon, its ring, its working arcs and tool name
  - [Item and revision](#item-and-revision): the diamond, and its basis (said by you, an assumption, observed)
  - [Proposal](#proposal): dashed, amber
  - [Replaced revision](#replaced-revision)
  - [Delivery](#delivery): tool returned, hook returned, sent by you
  - [Stale work](#stale-work)
  - [File](#file)
  - [Check](#check)
  - [Your sentence](#your-sentence)
  - [The path back to your words](#the-path-back-to-your-words)
  - [The Overseer's message](#the-overseers-message)
  - [Commands and what was recorded of them](#commands-and-what-was-recorded-of-them)
  - [Task](#task)
  - [Words a session said](#words-a-session-said)
  - [Tool calls](#tool-calls)
  - [Personal items](#personal-items)
  - [Task and session scope](#task-and-session-scope)
  - [Selection](#selection)
  - [Not reported](#not-reported)
- [Motion](#motion), and what Less motion changes
- [Why it is drawn this way](#why-it-is-drawn-this-way)
- [Read a picture](#read-a-picture)
- [In the design, not drawn yet](#in-the-design-not-drawn-yet)
- [Where the pictures come from](#where-the-pictures-come-from)

```mermaid
mindmap
  root((Starchart))
    Grammar
      Shape says what
      Light says who
      Dashed is not settled
      Place says when
    Where
      Header
      Workspace canvas
      Timeline
      Memory graph
      Chat and lists
    Marks
      Session
      Item and revision
      Proposal
      Delivery
      Stale work
      File
      Check
      Your sentence
      Path to your words
      Overseer
      Task
      Tool calls
      Personal items
    Motion
    Why
    Read a picture
```

## The grammar

Its rule is short: **matter says what, light says who**.

### Shape says what

A kind of thing keeps its shape in every view.

| Kind | Workspace canvas | Timeline | Memory graph |
|---|---|---|---|
| Session | Hexagon with its harness's monogram | A lane, and a bar on it | **S** |
| Item (a rule, a preference, a practice) | Diamond | A lane with a bar | **D**, and each revision **R** |
| Proposal | Dashed diamond | ◇, dashed | **R**, amber |
| Delivery | A line from the item to the session | ▽ | **P**, the packet |
| File version | Ring | ○ | **A** |
| Check | Square with ✓ or × | □ | ✓ or × |
| Your sentence | White ring with a dot | ◎ | **“**, recorded words |
| Task | | ▭ | **T** |
| Command sent to a session | | ◆ | |
| Harness | | | **CC** (CP, CX) |
| Workspace | | | **W** |

### Light says who

Colour says who caused a thing, and has few other meanings.

| Colour | Means |
|---|---|
| Orange | Claude Code (monogram **CC**) |
| Blue | GitHub Copilot (**CP**) |
| Green | Codex (**CX**); also a packet in the graph, and a check that passed |
| White | You: your words, what you approved, the path back to them |
| Violet | The Overseer, when it speaks for you (in the chat) |
| Amber | Needs your eye: a proposal that waits, work done under a rule that has since been replaced. On the Timeline, commands sent to a session, what was recorded of them, and an end you requested are amber too |
| Red | A failure, and nothing else |
| Grey | Neither you nor a session; a replaced revision on the Timeline |

A harness keeps its colour in every view, and also has its monogram, so colour is never the only sign. Claude Code is
the harness the app drives live today; GitHub Copilot and Codex are next, and their colours are kept for them.

### A dashed line is not settled

Dashed means not settled: a proposal, an agent's assumption, a session whose end is not reported, a tool call whose
return was not reported, a usage reading that is not reported, the SUPERSEDES arrow of a revision that replaced another.
Solid means recorded and settled.

### Place says when and which way

- **Time runs left to right.** On the Timeline to scale; on the Workspace canvas the trail gives the order of sessions,
  not to scale.
- **Above a session is what it was given; below it is what it made.** The canvas says so under it: *Above: what a session
  was given. Below: what it made.* On the Timeline the items and your words have lanes above the sessions.
- **Arrows point from source to target** in the graph.

## Where it is drawn

### The header

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="320"><img src="images/legend/hdr-harnesses.png" alt="CX in green, CC in orange, CP in blue, joined to an arrow"></td><td>The three harnesses in their colours, joined to the mind host. A key to the colours: they do not light up or dim</td></tr>
<tr><td width="320"><img src="images/legend/hdr-relate.png" alt="The arrow into the Relate mark"></td><td>Mind host → Relate: the path every write takes</td></tr>
<tr><td width="320"><img src="images/legend/hdr-write.png" width="320" alt="A dot on the arrow into Relate, and the write line"></td><td><strong>A write, confirmed.</strong> A dot runs along the arrow in the colour of who caused the write (the harness's colour, white for you, grey for neither), the Relate mark rings once, and a line names the store and the write for about three seconds</td></tr>
<tr><td width="320"><img src="images/legend/hdr-usage.png" alt="CC, not reported, with a dashed meter"></td><td>The usage meter, dashed when nothing was read</td></tr>
</table>

### The Workspace canvas

The sessions of the workspace on one line, the trail, in the order they started: what each was given above it, what it
made below. This picture is from the recorded checkpoint story, replayed: three Claude Code sessions, the rule
`import.checkpoint` above them, and a proposal that waits.

![The Workspace canvas at the moment a proposal waits: R1, an assumption, dashed; R2, a recorded proposal, dashed amber with a line to Proposer; Proposer large in an amber ring; Importer and Control small; ImportBatch.cs and SummaryExport.cs below; a failed check under ImportBatch.cs](images/starchart/workspace-proposal-waits.png)

*A proposal waits: R1 is the rule the sessions were given, an assumption, so its diamond is dashed. R2 is a proposal,
dashed and amber (selected, so it is boxed), with an amber dashed line, **proposes**, to the session that proposed it.
That session's end is not reported, so it is large and ringed, and the ring is amber because something of it waits on you.
The two sessions that ended are small. Below: the files they wrote, and the importer's check, × Failed · 23 rows. The app
on 5 December replaying the run of 18 November, at 08:16:14 UTC.*

In a workspace of your own, this version draws the sessions, their files and their checks on the canvas, and draws the
items and deliveries on the Timeline and in the Memory graph; the item diamond above the trail, with its delivery lines,
is drawn for the checkpoint demo's rule. The runs of 7 and 8 December opened the Workspace view on its task list, so no
still of their canvas is shown.

### The Timeline

Time left to right, in UTC. The lanes: **You**, the words of each author, one lane for each item, one lane for each
session. The Timeline's own key runs under it, in the app's words: ▭ task request, ▽ delivery, ○ file observation, □ check,
◎ your sentence, ● other captured words, ◇ proposal (dashed); the tool call, ◆ session command, ▣, ◈, A and R join it
once one is drawn.

![The Timeline after Coding 1 stopped: the task request on the You lane, Coding 1's dashed lane with four dashed amber diamonds, its tool calls under the lane, and the ring of PLAN.md](images/starchart/timeline-proposals.png)

*Coding 1 has stopped with four proposals: ▭ on the You lane is the brief; Coding 1's line is dashed up to the clock, its
end not reported; the four dashed amber diamonds are its proposals; the orange beads under the line are its tool calls;
the ring is `PLAN.md`. 8 December, 10:49:00 UTC.*

### The Memory graph

The memory as the graph Relate holds. Each kind of node is a circle with a letter; a larger node has more recorded
relationships. **Node legend** and **Relationship legend**, at its foot, name them in the app.

![The Memory graph after four approvals: W, the workspace; four D items; T, the task; four R revisions, one selected with a blue glow; recorded words; S, Coding 1, in orange; CC, the harness; A, PLAN.md; relationships has task, has decision, head, works on, proposed by, derived from, run on, produced](images/starchart/memory-graph.png)

*The memory after the four approvals of 8 December: **W** the workspace, its four items **D** and the task **T**; each
item's head revision **R1 · current**; the recorded words **“** they were made from; **S** Coding 1, in Claude Code's
orange, with its harness **CC** and the file **A** `PLAN.md` it produced. The selected revision has a white ring and a
blue glow, and its relationships are blue; its card is open on the right. Frame at 188 s of the 8 December recording.*

| Node | Means | Colour |
|---|---|---|
| **W** | The workspace | Grey |
| **T** | A task | Grey |
| **D** | A decision: an item, named by its key | White |
| **R** | A revision: an item's words at one moment | White; amber when replaced or waiting on you |
| **P** | A packet: what a tool returned to a session, one or more revisions | Green |
| **S** | A session | Its harness's colour |
| **CC**, **CP**, **CX** | The harness | Its colour |
| **A** | A file version | Grey |
| **✓**, **×** | A check | Green when passed, red when failed |
| **“** | Recorded words, for example the sentence a revision was made from | Grey |

| Relationship | Means, in the app's words |
|---|---|
| `HAS_TASK` | The task is recorded in this workspace |
| `HAS_DECISION` | The decision belongs to this workspace |
| `WORKS_ON` | The recorded session was assigned to this task |
| `RUN_ON` | The session ran in this harness |
| `HEAD` | The decision points to this revision at the selected clock |
| `RECEIVED` | The host recorded issuing this packet for the session |
| `INCLUDES` | The recorded packet contains this revision |
| `PROPOSED_BY` | The ledger names this session as the proposer |
| `SUPPORTED_BY` | The ledger links this check as evidence for the revision |
| `SUPERSEDES` | The newer version replaces the earlier version. Its arrow is dashed |
| `PRODUCED` | This session has a recorded file version |
| `CHECKED_AGAINST` | The check ran against this file version |
| `COMPLETION_EVIDENCE` | The user selected this evidence when finishing the task |
| `DERIVED_FROM` | The revision is linked to these exact recorded words |

On the graph the relationships are labelled in plain words (*has task*, *proposed by*, *derived from*). At the Personal
scope the graph is your home store: **Personal rule** (a sentence you chose to keep, stored word for word), **Promoted
revision** (the rule key, revision and words it came from), and **Workspace** (one this home has seen), joined by
`HAS_INSTANCE` and `FROM_WORKSPACE`.

### The chat and the lists

The Conversation tab and the Memory lists use the same colours and glyphs: your bubbles green on the right, the session's
blue on the left with a stripe in its harness's colour, the Overseer's violet on your side with a dashed violet line; a
◇ before each item's key in the Memory list. [The interface guide](interface.md#conversation) describes them.

## The marks

### Session

| Where | How it is drawn | States |
|---|---|---|
| Workspace canvas | A hexagon with its monogram, in its harness's colour; under it its role (*Coding 1*), its harness and *Started* a time | **Live** (its end not reported): large, inside a ring in its colour. **Waiting on you**: the ring turns amber. **Ended**: small and hollow. **At work**: three arcs turn around it and the open tool's name stands beside it (see below). A session that started observed sub-agents has a second, thin outline |
| Timeline | A lane: its role, its harness. A bar in its colour from its start to its recorded end, holding what it was given, wrote and was sent | A dashed line up to the clock while its end is not reported, and *end not reported* under its name |
| Memory graph | **S**, in its harness's colour | Larger with more relationships |
| Header | **CC** among the harness marks | Always drawn |

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-session-bar.png" width="420" alt="An orange bar holding a triangle, rings and diamonds"></td><td>A session's bar on the Timeline, here Coding 2</td></tr>
<tr><td width="420"><img src="images/legend/tl-session-open.png" width="420" alt="An orange dashed line ending at a vertical line"></td><td>A session whose end is not reported: dashed, up to the clock. A session whose chat is kept stays open in the ledger, so it reads <em>end not reported</em></td></tr>
<tr><td width="420"><img src="images/legend/g-session.png" alt="An orange circle with S"></td><td><strong>S</strong> in the graph</td></tr>
</table>

**Working arcs and the tool name.** While a tool call of a session this app runs is open (its return not yet recorded),
three short arcs turn slowly around the hexagon, once every eight seconds, and the tool's name stands
beside it in the harness's colour (with *+1* and so on when more calls are open). When the call's return is recorded, the
name fades. The arcs turn only while the window follows a live ledger. Moved back in time while that session's Claude
Code still runs, a call open at that moment is drawn with its arcs standing still and its name; in a recording no call
can be known to be open, so no arcs are drawn. A seek never shows a name fading. *No picture of the arcs from a live run is shown yet: both live recordings were on the Timeline while
the sessions worked.* At **Full detail**, a row of small ticks off the top of the session's stem counts its recorded calls:
in its colour when returned, white while open, grey when the return was not reported.

### Item and revision

An item is a rule, a preference or a practice, named by its key (for example `rule-built-with-relate`). A revision is its
words at one moment, with a basis.

| Basis | Said in the app | How it is drawn |
|---|---|---|
| Said by you | *Said by you*; *Approved by you · proposed by Coding 1* when a session proposed your words and you approved them; *Recorded approval* in a recording | A solid diamond with a dot at its centre (canvas); a solid white bar (Timeline) |
| An assumption | *An assumption*: a revision an agent inferred | A dashed diamond (canvas); a dashed bar (Timeline) |
| Observed | *Observed*: by a check or a hook | A dashed diamond without a dot (canvas: only your words are solid there); a solid bar (Timeline). No run pictured here holds one |

A preference or a practice says what it is first: *Preference · approved by you · proposed by Coding 1*.

| Where | How it is drawn |
|---|---|
| Workspace canvas | A diamond above the trail with its caption, *R1 an assumption* or *R2 said by you,* and a time, and its words under it. A pinned revision has two rings around its diamond (the checkpoint demo's rule, the only one the canvas draws) |
| Timeline | A lane named by the key; a bar from the approval to now, or to the revision that replaced it, labelled with the key, who approved it and who proposed it |
| Memory graph | **D** for the item, **R** for each revision, **HEAD** from D to the current R |
| Memory list | A card: its kind, its scope, ◇ and its key, who approved and proposed it, your words, how many sessions were given it |

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-rule-bar.png" width="420" alt="A white bar: rule-built-with-relate, Approved by you, proposed by Coding 1"></td><td>An item's bar on the Timeline: approved by you, proposed by Coding 1, in force up to the clock</td></tr>
<tr><td width="420"><img src="images/legend/g-decision.png" alt="A white circle with D"> <img src="images/legend/g-revision.png" alt="A white circle with R"></td><td><strong>D</strong> and <strong>R</strong> in the graph</td></tr>
</table>

### Proposal

A revision a session proposed that waits on you. Nothing is kept until you approve it, in your own words.

| Where | How it is drawn |
|---|---|
| Workspace canvas | A dashed amber diamond, *R2 proposed · waits on you* (*R2 recorded proposal* in a recording), with a dashed amber line, **proposes**, to the session; that session's ring turns amber |
| Timeline | ◇, dashed, amber, on the proposer's lane |
| Memory graph | **R**, amber |
| The foot of the view | The banner **◇ Waiting on your explicit answer ·** and the key |
| Memory list | *Not kept · awaiting your approval* |

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-proposal.png" alt="Two amber dashed diamonds on an orange dashed line"></td><td>Two proposals on a session's lane</td></tr>
<tr><td width="420"><img src="images/legend/tl-waiting.png" width="420" alt="Waiting on your explicit answer, task-html-plain-js-no-build"></td><td>The banner, with the key of what waits</td></tr>
</table>

### Replaced revision

When you approve a new revision of an item, the earlier one is replaced. It is not deleted.

| Where | How it is drawn |
|---|---|
| Workspace canvas | The old diamond grey and dashed, *R1 replaced*, with a stroke through *R1*; a line, **REPLACES**, from the new diamond to it |
| Timeline | The old bar grey, ending where the new one starts |
| Memory graph | **R** amber, and a dashed **SUPERSEDES** arrow from the new revision to the old |
| Memory list | Kept, under **Show replaced** |

![The Workspace canvas after the rule changed: R1 replaced, struck and grey; REPLACES; R2 recorded approval, solid; amber dashed delivery lines to Importer and Proposer, each with an amber received R1 badge; ImportBatch.cs amber; Failed, 23 rows](images/starchart/workspace-rule-replaced.png)

*After the rule changed: R1 is replaced, grey and struck; R2 is the rule, solid with its dot (selected). Two sessions had
received R1, so their delivery lines are amber and dashed and each carries **received R1**; the importer's file and the
line down to it are amber, and so is its check's stem. Control, which never received either revision, stays as it was.
The app on 5 December replaying the run of 18 November, at 09:31:43 UTC.*

### Delivery

A delivery is the record that a session was given a revision: what a tool returned to it, a packet of one or more
revisions. It says the words were given before the session went on; it does not prove the model read them or used them,
and the Inspector says so (*Each delivery records host-side issuance, not acknowledgement or model use.*).

| Kind, as the app names it | When |
|---|---|
| *tool returned* | The session asked with `read_decision` and the mind host returned the revision |
| *hook returned* | A hook returned it to the session as it worked |
| *sent by you* | You sent the item's words to the session (**Give to session…**), or a command carried them |

| Where | How it is drawn |
|---|---|
| Workspace canvas | A line from the item's diamond down and across to the session, captioned **Delivery** (at Full detail, the packet's id) |
| Timeline | ▽ on the session's lane. *Delivery +3* counts three more drawn beside it, four in all |
| Memory graph | **P**, the packet, green: `RECEIVED` joins it to the session, `INCLUDES` to each revision |
| Inspector | *Delivery ·* its kind, and the session it was given to; under a session, **GIVEN** |

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-delivery.png" alt="Delivery +3 above a white triangle"></td><td>Four deliveries at once on a session's lane</td></tr>
<tr><td width="420"><img src="images/legend/g-packet.png" alt="A green circle with P"></td><td><strong>P</strong> in the graph</td></tr>
</table>

### Stale work

Work done under a revision that has since been replaced is amber. It is not marked wrong: it is marked for your eye.

| Where | How it is drawn |
|---|---|
| Workspace canvas | The delivery line amber and dashed; a badge **received R1** above the session; its file rings and their lines amber |
| Timeline | ▽ amber; **Only replaced deliveries** keeps only these |
| Inspector | **RECEIVED AN EARLIER REVISION · N**: each session that holds an earlier revision and the files it wrote; **FROM RELATE** shows the Cypher query behind that list and runs it on the store |

The picture under [Replaced revision](#replaced-revision) shows it.

### File

A version of a file a session wrote.

| Where | How it is drawn |
|---|---|
| Workspace canvas | A ring below its session, joined to it by a line, with the file's name beside it |
| Timeline | ○ on the session's lane, the name under it; *+5* after a name counts five more file marks nearby that had no room for their own name |
| Memory graph | **A**, joined to its session by `PRODUCED` |

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-file.png" alt="A white ring on the lane, and PLAN.md under it"></td><td>A file version on the Timeline</td></tr>
<tr><td width="420"><img src="images/legend/g-artifact.png" alt="A grey circle with A"></td><td><strong>A</strong> in the graph</td></tr>
</table>

### Check

A recorded test result, tied to the file version it ran against.

| Where | How it is drawn |
|---|---|
| Workspace canvas | A square under the file, green with ✓ or red with ×, and its result beside it: *Passed · 24 rows*, *Failed · 23 rows*, with what was tested (*Stop injected at row 17 · row 17 lost*) |
| Timeline | □, green or red |
| Memory graph | ✓ green or × red, joined to the file by `CHECKED_AGAINST` |

No test result was recorded in the runs of 7 and 8 December, so their pictures show no check; the checkpoint story's
pictures show both. The Inspector's **Behaviour check** on a file (*Rule issued before this file was written: passed*) is
worked out from the ledger's order; it is not a test result and has no mark.

### Your sentence

The words you typed in the composer, kept as typed. The item's words are yours, not the session's.

| Where | How it is drawn |
|---|---|
| Timeline | ◎, a white ring with a dot, on the **You** lane |
| Workspace canvas | A white ring with a dot above the item, with a caption naming it as your sentence (*Recorded sentence* in a recording) and its time, shown when the path from a selected check reaches it |
| Memory graph | **“**, recorded words, joined to its revision by `DERIVED_FROM` |

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-sentence.png" alt="A white ring with a dot"></td><td>Your sentence on the You lane</td></tr>
<tr><td width="420"><img src="images/legend/g-words.png" alt="A grey circle with a quotation mark"></td><td>Recorded words in the graph</td></tr>
</table>

### The path back to your words

Select a check, and a white line, two pixels wide, runs from it up through the file, the session, the delivery and the
item to your sentence; every mark on the path turns white. The Inspector lists the same steps under **RECORDED PATH TO**
your sentence, with the Cypher behind it under **FROM RELATE**, and says *This path shows recorded associations and
issuance, not model causality.*

![The path: from the passed check under the Fixer's ImportBatch.cs, a white line up through the Fixer's hexagon and its Delivery to R2 and the recorded sentence, 09:31; on the left, R1 replaced and the amber lines of the sessions that received it](images/starchart/workspace-path.png)

*The check of the fixed importer is selected: ✓ Passed · 24 rows. The white line runs from it through the file, the
Fixer, its delivery and R2 to the recorded sentence at 09:31. On the left, what was made under R1 stays amber. The app on
5 December replaying the run of 18 November.*

### The Overseer's message

The Overseer sends the follow-up you would have typed when a session stops with steps of its plan open, only with your
permission, with no limit on messages; when a lot are needed it asks you. It never approves anything.

| Where | How it is drawn |
|---|---|
| Timeline | ◆, amber, on the session's lane; on a row under the lane, an amber diamond for each thing recorded of it |
| Conversation | On your side, violet, with a dashed violet line, headed **Overseer · sent on your behalf ·** the permission and its count |
| Inspector | Under **SESSION COMMANDS**: *Overseer plan follow-up authorized · under your workspace permission, message 1 for this session* (*message 1 of 5 for this session* before 8 December) |

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-command.png" alt="An amber diamond on the lane"></td><td>A follow-up sent to the session</td></tr>
<tr><td width="420"><img src="images/legend/chat-overseer.png" width="420" alt="A violet bubble with a dashed violet line"></td><td>The Overseer's message in the chat (here also selected)</td></tr>
</table>

### Commands and what was recorded of them

◆ amber marks any command sent to a session: the Overseer's follow-up, a follow-up of yours, an interrupt. ◈ marks an end
you requested. The row of amber diamonds under the lane is what was recorded of each, such as *Claude acknowledged the
follow-up* and *Claude reported a successful turn*.

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-facts.png" alt="Amber diamonds in a row"></td><td>What was recorded of each command</td></tr>
</table>

### Task

| Where | How it is drawn |
|---|---|
| Timeline, You lane | ▭ a task request (the brief that started the task); ▣ task finished; A task archived; R task restored. The key names the last three only once one has happened |
| Memory graph | **T**, joined to the workspace by `HAS_TASK` and to its sessions by `WORKS_ON` |

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-task.png" alt="A white capsule"></td><td>A task request</td></tr>
<tr><td width="420"><img src="images/legend/g-task.png" alt="A grey circle with T"></td><td><strong>T</strong> in the graph</td></tr>
</table>

### Words a session said

● grey dots on the author's lane (*Author: claude-code*): what a session said at the end of a turn. The label shows the
newest; *4 earlier* counts the rest. In the chat they are the session's bubbles; what it said while it worked is smaller
and quieter.

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-words.png" width="420" alt="4 earlier, Step 10 is done, above grey dots"></td><td>Captured words on the author's lane</td></tr>
</table>

### Tool calls

A tool call is recorded by its name and its call and return frames, never its arguments or its output.

| Where | How it is drawn |
|---|---|
| Timeline | A small bead under the session's bar, from the call to its return: filled in the harness's colour once returned, hollow while open, dashed when its return was not reported. Calls too close to draw one by one share a bracket with their count (*12 calls*) |
| Workspace canvas | While one is open, the working arcs and the tool's name (see [Session](#session)); at Full detail, a tick for each call |
| Conversation | One line: the tool's name, when it was called, when it returned |

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-calls.png" alt="Three small orange bars, and a hollow white one"></td><td>Three returned calls and one still open</td></tr>
<tr><td width="420"><img src="images/legend/tl-burst.png" alt="An orange bracket over 12 calls"></td><td>A burst of twelve calls</td></tr>
</table>

### Personal items

An item you kept as personal lives in your home store, outside every workspace, and every workspace you open live gets
a read-only copy for its sessions. In Memory, Workspace scope, the copies stand under **FROM YOUR PERSONAL MEMORY · N ·
READ-ONLY COPIES, NEVER WRITTEN TO .mind/**, each with how many sessions here were given it; one the workspace overrides
with its own item of the same key says so, in amber. The Personal scope shows the home store and its graph (see
[The Memory graph](#the-memory-graph)). A write to it reads *Relate · your personal store · …* in the header.

### Task and session scope

An item is kept for the workspace, for one task, or for you. One kept for a task says *Task · kept for "…" only* on its
card; it reaches the sessions of that task only; its composer says **… FOR THIS TASK** and its button **Approve rule for
this task**. Memory's **Task** scope shows the task's brief and **Kept for this task · N**; its **Session** scope shows
what one session received, packet by packet, and what it made. They are lists and graphs of the same marks, narrowed.

### Selection

| Where | How it is drawn |
|---|---|
| Workspace canvas, Timeline | A white rounded outline around the mark; pointing at a mark outlines it faintly |
| Memory graph | A white ring and a blue glow; its relationships turn blue; its card opens |
| Memory list | The card outlined |
| Conversation | The row outlined, with a short glow in its author's colour |

One selection holds across every view: select a mark anywhere and the right panel shows it.

<table>
<tr><th>Mark</th><th>Means</th></tr>
<tr><td width="420"><img src="images/legend/tl-selected.png" alt="An amber diamond inside a white rounded outline"></td><td>Selected on the Timeline</td></tr>
<tr><td width="420"><img src="images/legend/g-revision-sel.png" alt="R inside a white ring with a blue glow"></td><td>Selected in the graph</td></tr>
</table>

### Not reported

| What was not observed | How it is drawn |
|---|---|
| A session's end | A dashed line up to the clock, *end not reported* |
| A tool call's return | A dashed bead |
| A mark's time | Not placed on the axis: listed in a row at the foot of its lane, as ◇ and its label, in amber. An item whose time is not reported reads its key and *· time not reported* |
| A write that arrived after later ones | Filed at its own time; the write line in the header ends *· filed late* |
| Usage | A dashed meter, *not reported* |
| Anything else | The words *not reported* where the fact would be |

### Other marks the app draws

These are drawn by this version but were not in the live runs pictured here, so no picture is shown yet:

| Mark | Where | What it says |
|---|---|---|
| Worktree bands | Workspace canvas | One band for each Git worktree, with its caption, holding the sessions that work in it |
| The hand-over diamond | Workspace canvas, on the trail | A task handed from one harness to another at that moment |
| Observed sub-agents | Workspace canvas, a tray headed **OBSERVED SUB-AGENTS** with small hexagons (**OBSERVER · NO CHILD STARTS** when none were seen) | Sub-agents a session started, as observed; nothing is drawn that was not observed |
| The run bracket | Timeline, with its own line in the key | The observed span of a run: solid to the latest recorded stop, dashed where the stop was not reported |
| Reset hearts | Presence, beside **Reported resets** | One heart for each reset the harness reports you hold; nothing is drawn when it reports no count |

## Motion

Motion says something arrived; it never decorates. Every motion ends on the still frame: at its end, the picture is the
one a still view draws.

| What moves | How |
|---|---|
| A mark that arrives | Fades in with a halo in its own colour that widens and fades, about 0.65 s |
| A line that arrives (a delivery, a file's stem, a proposal's line) | Is drawn from its start to its end, about 0.6 s; its label appears as the tip reaches it |
| A session at work | Three arcs turn around its hexagon, once every eight seconds, only while the window follows a live ledger; the tool's name fades when its call returns |
| A write to Relate | A dot runs along the arrow into the Relate mark and the mark rings once |
| The Memory graph | Appears in a wave, by graph distance, each node settling to the same faint glow. While a node stays selected, two rings ripple out from it and a light runs along its relationships, every 2.5 s |
| The chat | Scrolls to a clicked mark's row with an eased start and stop, then the row glows for about a second |
| Panels | Slide or fade in and out |

What does not move: a waiting session. Its amber ring is still; nothing pulses while something waits on you.

**Less motion** (under each view's title, and in Settings) changes this: lines and marks appear without moving; the
pulses are left out and the working arcs stand still; the graph appears at once and its camera jumps; the chat jumps to a row
without scrolling or a glow; Settings appear and go at once. Nothing is drawn differently at rest.

## Why it is drawn this way

Each view answers one question, and Starchart is drawn so that the answer is a glance, not a reading.

| The question | Where the answer is |
|---|---|
| Who is at work now, and on what? | A hexagon with turning arcs and a tool's name |
| What was this session given before it wrote? | Above it on the canvas; on its lane, the ▽ before the ○ |
| Does anything wait on me? | Amber: a dashed diamond, an amber ring, the banner |
| Who worked from a rule that has since changed, and what did they make? | Amber lines, **received R1**, amber files; **Only replaced deliveries** |
| Where did this result come from? | Select it: the white path back to your sentence |
| Who did this? | Its colour: the harness's, white for you, violet for the Overseer |
| How sure is the record? | Solid is recorded; dashed is not settled; *not reported* where nothing was observed |

The choices behind it:

- **Matter says what, light says who.** A shape never changes with who made it, so a diamond is an item in every view;
  a colour never changes with what it is on, so Claude Code is orange on a hexagon, a lane, a node and a write.
- **Amber is kept for your eye, red for failure.** Neither is a harness colour, so neither can be mistaken for one.
- **Above is given, below is made.** The order of cause, read top to bottom.
- **Your words are white, and they are the end of every path.** What you approve is the source; the path from a result
  ends at the sentence you typed.
- **Draw only what was observed.** A calm screen must not be read as good news it does not hold: a delivery is drawn as
  given, not as read; an agent's assumption is dashed; a missing end is dashed, not closed.

## Read a picture

The Timeline at the end of the 7 December run, without callouts. Read it first; the answers follow.

![The Timeline at the end of the 7 December run: the You lane, the words of claude-code, two item lanes, and three session lanes, Coding 1, Coding 2 and Coding 3](images/starchart/read-a-picture.png)

*The walkthrough's live run of 7 December, at 20:23:21 UTC, its last moment: the Timeline's lanes.*

1. **How many sessions, on which harness?** Three lanes, Coding 1, Coding 2 and Coding 3, each orange and named *Claude
   Code*.
2. **Which one is still open?** Coding 1: its line is dashed up to the clock and it reads *end not reported*. Its chat was
   kept, so the ledger keeps it open. Coding 2 and Coding 3 have bars that end: their ends were recorded.
3. **What did you approve, and is it still in force?** The two white bars, `rule-built-with-relate` and
   `task-html-plain-js-no-build`, each *Approved by you · proposed by Coding 1*. They start at your two ◎ sentences on
   the You lane and run to the clock: nothing replaced them. They are solid: your words, not an assumption.
4. **What was each session given before it wrote?** The ▽ at the start of each bar, before its first ○. Coding 1:
   *Delivery +1*, two deliveries (in this run, the preference and the practice from personal memory). Coding 2 and
   Coding 3: *Delivery +3*, four each.
5. **Was anyone working from an old rule?** No: no ▽ is amber.
6. **Who kept the sessions going?** The amber diamonds: on the bars of Coding 2 and Coding 3, the follow-ups sent to them;
   on the row under each bar, what was recorded of each. The ledger lists three follow-ups to Coding 2 and four to
   Coding 3, each sent by the Overseer under the permission given in Settings (the walkthrough's query 07).
7. **What did they make?** The names under the lanes: `PLAN.md`, `relate.js`, `query.js`, `data.test.js`, `ui.test.js`
   and more; *+5* counts file marks with no room for a name.
8. **Did a check pass or fail?** Neither: there is no □. No test result was recorded in this run.
9. **What did the sessions say?** The grey dots on *Author: claude-code*, the newest labelled: *Step 10 is done, and every
   step in PLAN.md …*.

## In the design, not drawn yet

The [visual language](../design/agentic-workspace-visual-language.md) describes more than this version draws. Not drawn
yet: the attention marks for a session that rests, stalls, pauses, fails or waits on another agent (the hourglass, the
gate glyph, the tether, the deadlock loop); the orrery's mind at the centre of the canvas and its read and write streams;
the ties between lanes when one session read what another wrote, and the striped band when two touched one file; the
turn bars, context gauge and setting marks of an expanded lane; the Presence grid and pinned tiles; and the Overseer as its
own mark, a double-outlined paper-white hexagon at the head of an attention lane with dashed white streams. The app shows
the Overseer only as violet in the chat and as amber commands on the Timeline. The design's Timeline delivery is a small
diamond; the app draws it as ▽. What is drawn is what this guide lists.

## Where the pictures come from

| Picture | Source |
|---|---|
| `images/starchart/workspace-proposal-waits.png` | [`docs/images/app/replay-waiting.png`](../images/app/replay-waiting.png), the app on 5 December 2026 replaying the run of 18 November; the canvas cropped (1080 × 655 from 135, 235) |
| `images/starchart/workspace-rule-replaced.png` | [`docs/images/app/replay-impact.png`](../images/app/replay-impact.png), the same; the same crop |
| `images/starchart/workspace-path.png` | [`docs/images/app/replay-path.png`](../images/app/replay-path.png), the same; cropped below its title (1108 × 590 from 0, 230) |
| `images/starchart/timeline-proposals.png` | Frame at 64 s of `D:\Constellate\video\sources\live\i1\session.mp4`, the live run of 8 December 2026 (2560 × 1440); the lanes cropped (1888 × 232 from 176, 376), not scaled |
| `images/starchart/memory-graph.png` | Frame at 188 s of the same recording; the graph cropped (1872 × 924 from 184, 406) and scaled to 1600 wide |
| `images/starchart/read-a-picture.png` | Still `011919` of the 7 December take, `D:\Constellate\video\sources\live\take-8dec-b\shots\011919-finale-open-memory.png` (2546 × 1385); the lanes cropped (2040 × 630 from 125, 325) and scaled to 1600 wide |
| `images/legend/*.png` | The walkthrough's legend icons; [shots.md](shots.md#the-legend) gives each source |

Frames were taken with `ffmpeg -ss <seconds> -i session.mp4 -frames:v 1` and scaled with Lanczos. None shows a user
name, a path under a user folder, or a browser profile.
