# The Constellate application

12 November 2026 · Jose Luis Latorre

Constellate is one window with fixed places, one composer for everything you say, and three Relate stores. It is built around the common case, one harness and one session after another. Its first release attaches GitHub Copilot, Claude Code and Codex, in that order.

This tab decides the questions behind those two sentences and specifies the result. The two visual-language tabs define what is drawn inside the views. This tab defines everything around them: the window, how you move through it, how you talk to agents, where knowledge is kept, and what the interface looks like.

The source build has a session thread and inline Send for an owned Claude Code session. Inspector follows evidence selection. The pinned checkpoint walkthrough still uses its earlier interface. [Owned Conversation evidence](../tracks/D-workbench-and-lifecycle.md#verified-owned-claude-conversation)

## Decisions

Each row is one of the questions you asked, what was decided, and the reason. The sections below give the detail.

| Question | Decision | Why |
| --- | --- | --- |
| Which harnesses are in the first release? | GitHub Copilot, Claude Code and Codex, attached in that order. Copilot goes deepest | Copilot's command line, VS Code and desktop app share one harness and one hook format, and its SDK for .NET can start, steer and answer a session from C# |
| How is the window laid out? | One window with six fixed regions: scope bar, view rail, stage, side panel, time strip and attention lane | Fixed places are already a rule of the visual language. When nothing rearranges, position can carry meaning |
| How do I move between views? | Where you are has four parts: how wide, whose, when, and which view. Each has one control, and changing one keeps the other three | The decision you selected stays selected on the canvas, in the timeline and in the memory list, so you keep your place |
| How do I talk to a model? | Open a session in the Conversation view and type directly below its thread. A line under the input identifies the recipient and delivery timing | Three harnesses take input in different ways and at different moments. The composer keeps the recipient visible |
| Where do I read the replies? | In the Conversation view for the active session. The Inspector shows recorded turns associated with the evidence you select | You can examine a file or event while keeping your conversation in place |
| Can I speak to it? | Yes, as dictation: hold a key, speak, read the words, send. Voice never sends or approves by itself. It is a stretch for 11 December | A misheard approval costs more than a typed one |
| Does the layering make sense? | Yes, with one change. Session, task, workspace and you form a ladder. Harness is a filter across the ladder, and is not a rung on it | A harness does not contain workspaces. Knowledge is neutral unless it is marked for one harness |
| Can a workspace be several repositories? | Yes. A workspace is one or more repositories that ship together, and one of them is its home. One repository is built by 11 December, and the graph allows several from the start | Each repository keeps its own .mind/, so cloning one still brings its knowledge |
| Do we store all of it in Relate? | Yes: everything Constellate knows. Long transcripts stay in each harness's own files, and the graph points at them | One query surface, and no second database to keep in step |
| Does a .relate folder make sense? | Yes. .relate/ in the workspace's home checkout holds the local working store and ignores itself. The shared mind stays in .mind/ | Tracked and untracked data should not share a folder, and Relate reserves no folder name of its own |
| One database or several? | Three stores, split by owner and lifetime: the working store, the shared mind and your home store. Never one for each harness, session or task | Relate cannot query across stores, so everything one question touches must sit in one store |
| What should it look like? | Night chart: a flat navy instrument with paper-white linework. The interface has no colour of its own | Hue already means which agent, and four colours already mean state. A frame that used colour would say something false |
| How does a harness plug in? | One connector per harness behind one interface, with a state for each capability. The only wrapper is a launcher. | All three publish hooks and a programmatic surface. Reading a terminal's screen breaks with each release. |
| Which settings read the same on every harness? | Model, Context, Effort and Mode, with an Orchestration read-out. Everything else keeps the harness's own name. | All three have these four. Ultracode, Autopilot, fleet and goals have no true counterpart, and a shared name would hide the difference. |
| How are harnesses really used, and what does the first screen show? | One harness, one session after another. Then sub-agents and workflow runs, then sessions in worktrees, then a second harness. The scope bar shows only the harnesses attached to what is on screen. | Two harnesses in one repository at the same moment is the rare case, and the first screens drew it as the normal one. |
| Who can change a rule? | An agent proposes, with evidence. You explicitly approve the exact words in the rule approval control, and the rule points at your recorded sentence. | A rule that a model rewrote cannot be shown as yours. |
| Relate directly, or through AgentMemory? | Both, split by what is stored. The ledger is written directly, over Bolt, with the Neo4j driver for .NET. AgentMemory runs unchanged on the same store as the memory layer. | Both ran on Relate 1.0.1 on 15 November. The ledger is less code written directly, and recall is less code taken from AgentMemory. |
| Which recorder comes first? | The Agent Host Protocol, for sessions inside VS Code, if a half-day spike says yes by 19 November. Hooks and the mind's tools stay as the floor for every harness. | With Copilot first, the sessions to watch live in VS Code's Agent Host, and Microsoft ships a .NET client for it. |
| How is the budget shown? | A gauge on each attached harness: used before, used by this session, left, and when it comes back. Hearts for limit resets, on Claude Code and Codex. | Each harness reports enough to draw the gauge. Only Codex reports its resets, so Claude's are the count you enter. |
| What happens when a harness runs out? | The overseer proposes a move: wait, hand over to another attached harness, use a reset, or continue on paid usage. You choose. A hand-over carries the task, a packet of rules, the branch and a note. | A hand-over is the fresh-chat case with a note: the new session gets the task id and reads the mind. |

## The frame

The window has six fixed regions. Three of them are views in a small form: the scope bar carries presence, the time strip carries the timeline, and the side panel carries memory. So whichever view has the stage, the other three are still on screen.

The scope bar shows the architecture as a compact diagram. Coding harnesses connect through the Constellate mind host to shared memory in Relate. It uses the app artwork and the Relate product mark, with a short entrance as the window opens. Less motion shows it in place.

![frame · 6 regions, 3 small views](../figures/application-01-frame.png)

*frame · 6 regions, 3 small views*

| Region | Holds | Size | Small form of |
| --- | --- | --- | --- |
| Scope bar | Back and forward, the breadcrumb, one chip for each harness with its state, Live or Replay, and search | 40 px, across the top. It doubles as the title bar | Presence |
| View rail | The four views: Presence, Workspace now, Timeline, Memory. A dot marks a view that holds something waiting on you. The rail can show icons and names or icons with name and purpose available as a tooltip. | Left edge. Expanded width fits its longest name. |  |
| Stage | The current view at full size. Workspace now is the home view of a workspace | Everything that is left |  |
| Side panel | Three tabs. Inspector shows the selected item, its source, its recorded turns and its related evidence. Conversation holds the active chat and its input. Memory browses saved knowledge by scope. Drag the inner edge to resize. Minimize restores the stage and reopening uses the most recent width that fits. | Right edge. Default expanded width 360 px. | Memory |
| Time strip | A scrubber over a thin trace of each agent's activity, and the Live button | 48 px, under the stage. Collapses | Timeline |
| Attention lane | One card for each thing waiting on you. It is absent when nothing is | 40 px, under the time strip, and only when something waits |  |

### Rules of the frame

- **Fixed places.** Regions do not float, dock or reorder. The workspace language already fixes each agent's dock, and the frame applies the same rule to itself.
- **One view on the stage.** There is no split stage by 11 December. The three show-in jumps described below replace side-by-side views.
- **The frame is where the shared things are set.** One selection, one clock and one filter hold across every view. The breadcrumb, the time strip and the harness chips are their controls.
- **Only you change the view.** A waiting agent raises a card in the attention lane and a dot on the rail. The application never switches view or scope by itself.
- **Replay is read-only.** When the clock is not live, the composer and every act are disabled, and each says why.
- Saved replay has start, play or pause, and end controls below the time slider in Workspace and Timeline. A full play advances the observed sequence at 300 ms a step, and lasts at least 15 and at most 40 seconds whatever the run's length (7 December walkthrough: a run of 138 steps had gone by in under five seconds), using the existing clock-step motion. Direct navigation pauses playback. Less motion applies to playback too. In live work, Go to start and Play leave live following for the first recorded moment, as moving the clock does; Live returns.

### Other screens

| Screen | What changes |
| --- | --- |
| Desktop, 1440 px or wider | Nothing: all six regions show |
| Laptop, under 1280 px | The side panel opens over the stage, and can be pinned |
| Tablet | Targets are at least 44 px. The side panel becomes a sheet, the microphone button is always visible, and the rail moves to the bottom edge in portrait |
| Second screen or headset | Later. Each is a client of the event stream, as the Proposal's Stack section says |

## Moving between views

Where you are has four parts. Each part has one control, and changing one never resets the others. The first two are the two dials of the workspace language. The breadcrumb extends the first dial below a workspace, to a task and a session.

| Part | Control | Stops | Mouse and keys | Touch |
| --- | --- | --- | --- | --- |
| How wide | Breadcrumb | Everything, a workspace, a task, a session | Double-click or Enter goes in. Alt+Up, or a click on the breadcrumb, goes out | Double-tap goes in. Tap the breadcrumb to go out |
| Whose | Harness chips | All harnesses, or one | Click a chip, and click it again for all | Tap |
| When | Time strip | Live, or a moment in replay | Drag the scrubber. Space pauses, and L returns to live | Drag, and tap Live |
| Which view | View rail | Presence, Workspace now, Timeline, Memory | Ctrl+1 to Ctrl+4 | Tap |

### What each view shows at each width

| How wide | Presence | Workspace now | Timeline | Memory |
| --- | --- | --- | --- | --- |
| Everything | Workspaces by harness, and what needs you | Not used: go in to a workspace | One lane for each workspace | Your personal mind, what is known about each harness, and search across every workspace mind |
| One workspace | Not used | The whole canvas: sessions on a trail, the rules above them, their work below | One lane for each session, grouped by task | The workspace mind, by repository |
| One task | Not used | The canvas narrowed to what the task touches | The task's sessions and the hand-overs between them | The task's decisions, facts and open questions |
| One session | Not used | The session's neighbourhood: what it was given, read, changed and claimed | One expanded lane: turns, tool calls and gates | What it was given and what it cited |

Presence is the widest stop of the same zoom. That is why it has no narrower form: going in from Presence lands on a workspace's canvas.

### Eight moves

1. **Go in by touching the thing.** Double-click a workspace, a task or a session and the scope narrows to it. The breadcrumb grows by one step.
2. **Go out with the breadcrumb.** Every step of it is a link. Alt+Up goes out one step.
3. **Change the view and keep the rest.** Scope, selection, time and harness filter carry over. Select a decision on the canvas and press Ctrl+3: the timeline opens at the moment it was written, with every later read marked.
4. **Show in.** Every item offers the same three jumps, in its menu and in the Inspector: show on the canvas, show in the timeline, show in memory. The keys are G, then C, T or M.
5. **Follow a line.** Arcs, ties and the Given rows are links. Selecting one end offers the other.
6. **Go back.** Each place is an address made of scope, view, selection, time and filter. Alt+Left and Alt+Right walk your history. An address can be copied, and a tool result can carry one, so an agent can point you at a place.
7. **Jump.** Ctrl+K searches every workspace, task, session, decision, fact and file by name. A line that starts with ? asks the mind.
8. **Answer.** Click a session question to open that session's Conversation. Open a rule proposal or file edit from the attention lane to review it in Inspector.

Zooming the canvas never changes the scope. Pinch and scroll change how much detail is drawn. Only a deliberate move changes where you are.

## Talking to agents

There are two kinds of model to talk to. **Agents** are the models inside Copilot, Claude Code and Codex, and you reach each one through its session. **The overseer** is Constellate's own agent: it reads the mind, drafts answers and turns a question into a query. One composer reaches both. You can still type in a harness's own window whenever you like, and Constellate sees that through the same hooks.

### Conversation and Inspector

The Conversation view keeps the selected session and its draft. With Conversation open, select a session, file version, check or recorded reply in Workspace or Timeline to open the recorded owner’s thread and bring the matching row into view. Inspector shows selected evidence when its tab is open. File links in the thread open the recorded file details in Inspector, with source text when captured. Proposals and approvals open in Inspector.

In an owned live session, read prompts and replies in order, follow file and check links, and send a follow-up from the same view. Play, scrubbing and the start and end controls keep the thread at the same clock as the charts. The thread follows recorded rows at or before that clock. Less motion brings the row into view immediately. Reply input appears only for an active owned live session.

A suggestion to save a fact, preference or instruction can appear in the chat with the exact text and proposed scope. The user chooses whether to save it. Shared rules and saved memory are written only after explicit confirmation. A rule approval stores the exact approved instruction and retains its evidence link.

Overseer appears as a third participant under its own name. It can offer an editable reply and cite the observation that triggered it. A user can send the edited reply or explicitly let Overseer send one bounded reply to this session. Show the pending permission, provide **Revoke**, and label the resulting message **Overseer · sent on your behalf**. Bind the first implementation to the verified one-rule read, and record its acknowledgement and outcome. Rule approval remains a separate human action. The second (W3) keeps the work moving on the plan: when a session Constellate started stops while PLAN.md has open steps, Overseer drafts a fixed follow-up (the open steps, the next step, its questions and the practices the session received) and sends it once per **Send**, or after each stop under **Keep going until every step is ticked**, with no limit on messages, until every step is ticked, a turn fails or is interrupted, or you revoke it; when three follow-ups in a row bring no new tick it stops and asks you, in the Conversation and under the header, with **Continue** or **Take over** (8 December; before, at most five messages). The Inspector shows the plan, step by step, with the recorded version in which each tick first appeared and who wrote that version, and the files recorded between ticks. [W3](../contract-decisions-overseer-plan.md) [Build and acceptance order](../tracks/D-workbench-and-lifecycle.md#conversation-and-inspector-correction)

### The composer

- **It sits below the chat.** It grows from two lines to six. Enter sends, and Shift+Enter breaks the line.
- **The open thread determines the addressee.** Open another session with the thread chooser or select an observation recorded for that session while Conversation is open. Drafts stay with their session.
- **The delivery line says when.** Under the input, one line states where the message goes and when it will arrive, before you send it. Two examples: "To Copilot, session 3: answers its question now" and "To Claude Code, session 1: arrives at its next stop".
- **Everything sent is recorded.** A message becomes an intervention in the graph, with you as its author, the session as its target, the route it took and the time of each stage. The overseer's messages are recorded the same way. When the route is the Copilot SDK, an overseer message is also labelled as coming from an automation and not from a person.

The nine acts change the graph. The composer adds speech, which changes an agent. Speech has two forms: Answer, which is already one of the nine because it closes a gate, and Tell, which is a note or a prompt.

### Why it sits under the conversation

- **You read and write in one place.** The thread is directly above the input, as in every chat you already use. A reply appears where you typed.
- **The canvas keeps its width.** The foot of the stage holds only the attention lane. A card there opens the thread and puts the cursor in the composer.
- **The recipient stays visible.** The same input handles the open thread and shows the recipient before sending.

| You open | The Conversation view shows | The composer is addressed to |
| --- | --- | --- |
| The mind | Your questions to the mind, and its answers | The mind |
| A session | That session's turns, tool calls and gates | Its agent |
| A task thread | Notes left for the task | Every session on the task, when explicitly sending a task note |
| The overseer | Your standing instructions, and what it did with them | The overseer |

Sending brings the Conversation tab forward. The search field in the scope bar is a second door to the mind: press Ctrl+K, type a question, and the answer lands in the same thread.

### What sending does

| You address | Its state | Sending | Arrives |
| --- | --- | --- | --- |
| An agent | Waiting on your approval | Allows or denies the tool call. This is the Answer act | Now, if the session is held. Otherwise the card points you to the harness |
| An agent | Waiting on your reply to a question | Gives your reply as its next prompt | Now and in place while the stop is held. After that, as a new turn |
| An agent | Working | Leaves a note. You choose: at its next stop, or now where the route can steer | At the next stop on every harness. Now on Copilot sessions that Constellate started, and on VS Code sessions through the Agent Host |
| An agent | Resting, stalled or failed | Starts a new turn. For a stalled agent the overseer's suggested nudge is already in the input | Now |
| A task | Any | Leaves the note for every session on the task. Saving it as a decision or fact requires a separate explicit confirmation | Each session at its next stop |
| The mind |  | A question is answered with a path lit on the canvas, and the query behind it is shown and can be edited. A line that starts with MATCH runs as Cypher. A line that starts with Decision: or Fact: drafts a memory item for you to confirm | Now |
| The overseer |  | Sets a standing instruction, such as "keep going until the tests pass, and ask me before any migration". Or asks why something stopped | Now. A standing instruction is kept in the mind and listed in Memory |

### Held sessions

A harness asks its hooks before it stops, and before it runs a tool that needs approval. A **held** session is one where Constellate keeps that hook call open and waits for you. Your answer in the composer is then returned to the harness, and the agent continues in its own window with your words.

- **Who is held.** Sessions that Constellate starts are held by default. Sessions you start in a terminal or in VS Code are not, until you switch hold on for them.
- **A hold has a time limit**, because a hook has one. When it runs out, the harness shows its own prompt as usual and the card says so.
- **A late reply is a new turn.** A reply sent after the hold ended starts a turn outside the terminal you were watching. The delivery line says that before you send.

This is the hold already defined for acts. It keeps a question open, and it is never called a pause.

### Routes by harness

|  | GitHub Copilot | Claude Code | Codex |
| --- | --- | --- | --- |
| Answer an approval | The permission-request hook returns allow or deny. A session started through the SDK asks Constellate's handler directly | The pre-tool hook returns allow or deny | The permission-request hook |
| Reply at a stop, or leave a note for the next stop | The agent-stop hook returns a block decision, with your words as the reason | The stop hook returns a block decision with a reason | The stop hook returns a block decision, and the reason becomes the next prompt |
| Start a new turn | The SDK resumes the session by its id and sends. Without the SDK: copilot -p with --resume | claude -p with --resume and the session id | codex exec resume with the session id |
| Steer a running turn | The SDK sends with mode immediate, or queues with enqueue. Sessions in VS Code: the Agent Host Protocol | Not for a session you started. To be checked for sessions Constellate starts | Not for a session you started. To be checked for sessions Constellate starts |

All of these are read from each vendor's documentation and source. None is run yet, and each is on the first-day checks in the Proposal.

### Stages

A message shows the same four stages as any act: proposed when the overseer drafted it, sent, accepted by the harness, and seen to take effect. A message that is never accepted is shown as unknown. It is not sent again on a guess, and the composer offers the other route.

### Reading

| To read | Look at |
| --- | --- |
| A waiting agent's question | Its gate, in the attention lane and on its hexagon |
| The reply to what you just sent | The Conversation tab, which opens on the session you addressed |
| A whole session | The Conversation tab: prompts, replies, tool calls folded to one line each, and gates in place. It scrolls with the clock |
| The mind's answer | The lit path on the canvas, with the sentence and the query in the side panel |
| What an agent was told by others | The Given rows in the Inspector. Each is a link to its source |

Chat text is never copied into the shared mind. The working store keeps a pointer to the harness's own transcript and the first line of each turn.

### Speaking

- **Hold to talk.** Hold Ctrl+Space, or the microphone button, and speak. On release the words appear in the composer.
- **Voice writes, you send.** Dictation never sends, approves or denies by itself. You read the text and press Enter.
- **On the machine.** Transcription runs locally with Whisper.net 1.9.1. No audio leaves the computer.
- **Later: read aloud.** A new gate's question can be spoken once.

Voice is a stretch for 11 December. The composer keeps the microphone's place from the first build.

### The overseer's model

The overseer runs on Microsoft Agent Framework, the agent framework named in the Proposal's Stack section. Its default model provider is the Copilot SDK, so the first release needs no key beyond the Copilot sign-in you already have. A package for that pairing exists, Microsoft.Agents.AI.GitHub.Copilot 1.28.0, and I have not run it. Replay mode needs no model at all.

## Knowledge scopes

Your layering holds, with one change of shape. Session, task, workspace and you are places to stand, and each contains the one before it. A harness is a direction to look in, and it cuts across all four.

![scopes · 4 rungs by 3 harnesses](../figures/application-02-scopes.png)

*scopes · 4 rungs by 3 harnesses*

### The ladder

| Rung | What it is | Holds | Kept in | Seen in |
| --- | --- | --- | --- | --- |
| Session | One continuous run of one agent: one chat | What it was given, what it read and changed, its claims and its turns | The working store | Its lane, its neighbourhood on the canvas, and the Conversation tab |
| Task | A goal that one or more sessions work on, possibly in different harnesses | The goal, its open questions, the hand-overs, and decisions that matter only until it is done | The working store. What should outlive the task is promoted | The canvas narrowed to the task, and its lanes as one group |
| Workspace | One or more repositories that ship together | Decisions, facts and conventions about the product | .mind/ in each repository, loaded into the working store | The mind at the centre of the canvas, and Memory |
| You | Everything you work on | Habits, preferences and lessons that held in several workspaces, and what you know about each harness | The home store | Memory at the widest scope, and marked personal wherever it is overlaid |

A team rung is the same mechanism with a shared repository in place of your profile. It stays out of this release.

### Harness, the cross-cut

| A harness appears as | Meaning | Where you see it |
| --- | --- | --- |
| Author | The harness whose session wrote an item | The hue and monogram on the item's source |
| Recipient | The sessions an item was given to | The Given rows, and the arcs in the timeline |
| Subject | A fact about the harness itself, such as what its hooks can and cannot do | Memory at the widest scope, under the harness's name |
| Filter | Whose light you are looking at | The harness chips |

- **Knowledge is neutral unless marked.** A decision written in a Copilot session is given to Claude Code and Codex like any other. An item can be marked as applying to one harness, for instance an instruction about a tool only that harness has. Then only its sessions receive it.
- **All harnesses is not a layer.** It is the filter set to All, which is the default.
- **Moving between rungs is an act.** Promote lifts an item one rung. The overseer may propose a promotion for you to approve.
- **Retention and delivery are separate acts.** Pin rule keeps the selected revision in the workspace's working store. Give to session sends a selected revision to one eligible present session after you confirm the recipient and exact words in the Give to session dialog.

### Task and session

A session is one chat. A task is the goal that several chats serve. Your phrase "all the chats on it" describes a task, so the task is the rung to navigate by and its sessions are the detail under it. A session that starts with no stated task gets a task of its own, named from its first prompt, so the rung is never missing.

### Several repositories

- **A workspace is a named set of repositories.** One is its home. The home repository holds the working store and the workspace's definition, which is a Markdown file in its mind.
- **Each repository keeps its own .mind/.** Knowledge about a repository travels with it. A decision that spans repositories is kept in the home repository's mind.
- **The graph joins them.** A Workspace node includes Repository nodes, and every file belongs to one repository. One query can then walk from a failing test in one repository to a decision recorded in another.
- **By 11 December: one repository.** The Repository node is written from the first day, so adding a second repository later moves no data.

## Stores and folders

Everything Constellate knows is kept in Relate. It sits in three stores, because the data has three owners and three lifetimes.

| Store | Where | Kind | Holds | In Git | Open |
| --- | --- | --- | --- | --- | --- |
| Working store | .relate/ in the workspace's home checkout | Relate directory store | Sessions, turns, tool calls, changes, claims, stalls, messages and deliveries. Also a loaded copy of the minds, so one query spans all of it | No. The folder ignores itself | Held by the Constellate server while the workspace has a live session or is on screen |
| Shared mind | .mind/ in each repository | Relate Markdown store | Decisions, facts and tasks worth keeping, one file each | Yes, and reviewed in pull requests | Never held. It is opened, read or written, checkpointed and closed |
| Home store | .constellate/home in your profile folder | Relate directory store | Your personal mind, what is known about each harness, and the list of workspaces with their last known state | No, unless you put it in a private repository | Held by the server |

All three are Relate stores, and nothing is kept in a second database. Since 15 November the working store is opened by `relate serve`, which Constellate starts as a child process, and every read and write goes over Bolt with the Neo4j driver for .NET. The shared mind is written at approval by one short `relate query` run with the Markdown format, and its files are named after the rule's key, for example `Decision/import.checkpoint.md`. The Using Relate tab has the tests behind this and the reason AgentMemory runs on the same store.

### On disk

```
checkpoint-lab/                     home repository of the workspace "Checkpoint Lab"
  .mind/                            shared mind: Markdown, in Git
    Decision/import.checkpoint.md   a rule, named by its key
    Revision/checkpoint-r2.md       the words of one revision, with its basis
    Interaction/turn-10-47.md       your sentence, as you typed it
    Workspace/checkpoint-lab.md     names the workspace and its repositories
    .gitignore                      keeps the engine's folder and lock files out of Git
  .relate/                          working store: local, never in Git
    .gitignore                      one line, *, so the folder ignores itself
    store/                          the Relate directory store
  .mcp.json                         the mind's tools, for Copilot and Claude Code
  .github/hooks/constellate.json    Copilot hooks
  .claude/settings.json             Claude Code hooks
  .codex/config.toml                the mind's tools, for Codex
  .codex/hooks.json                 Codex hooks
  AGENTS.md                         one generated block: how to use the mind
  CLAUDE.md                         imports AGENTS.md

(your profile)/.constellate/
  home/                             home store
  server.json                       port and token of the running server
```

constellate init writes every file in the repository part of this list. Where a file already exists, it adds its own hooks and its own tool entry and leaves the rest of the file alone.

### Why three, and not one

- **No query crosses two stores.** Whatever one question touches must sit in one store. So the working store carries copies of the minds, each marked with its origin. This is the overlay already tested with two stores in one process.
- **Three owners.** The team owns the shared mind, this machine owns the working store, and you own the home store. One database would put private habits beside shared decisions, or put a write-ahead log into Git.
- **One writer for each store.** A store for each workspace keeps workspaces independent. Remove .relate/ and that workspace forgets its sessions and nothing else.

### Why three, and not more

- **Not one for each harness.** That would cut the one link the product exists for: a decision written in one harness and used in another.
- **Not one for each session or task.** "Who else is still working from this decision?" would stop being one query. Sessions and tasks are nodes with a scope, and they are not stores.
- **Old sessions are folded, not moved.** After 30 days a session keeps its summary, its decisions and its deliveries, and drops its tool calls. The number is a setting.

### Rules

- **.relate/ ignores itself.** It carries its own .gitignore, so your root .gitignore is not touched and the folder cannot be committed by accident.
- **The home checkout owns the working store.** In a linked worktree the server finds the home checkout through Git's common directory, so every worktree of a repository shares one working store. Each worktree still has its own .mind/, on its own branch. I checked the lookup with git rev-parse --git-common-dir on Git 2.43.
- **One server for each person.** It is the only writer of all three stores, and it serves the mind's tools over HTTP on this machine. Every harness connects to it.
- **The name is not taken.** Relate keeps its own engine files in .cypherlite/ inside each store, and its repository uses no .relate name anywhere at the 12 November commit. If a later release claims the name, the folder moves by changing one constant.
- **Keep .mind/ for the mind.** The engine ignores files there that are not Markdown. A Markdown file at the root of the folder is read as a node with the label Vault, so a note for people belongs in the repository's own README. I checked both on Relate 1.0.0.

## How harnesses are really used

The first screens drew three harnesses in one repository at the same moment. That happens, and it is the rare case. On 15 November the design was turned around the common one.

| Order | Shape of the work | How common | What the canvas adds | By 11 December |
| --- | --- | --- | --- | --- |
| 1 | One harness, one session after another on the same task | The normal day | A trail of sessions in time order. Ended ones are small and hollow, and the live one is full size | Must. This is the loop |
| 2 | Sub-agents and workflow runs inside a session | Often, with Claude Code workflows and Copilot fleets | A tray under the session that started them | Should |
| 3 | Sessions at the same time, each in its own worktree | Sometimes | A band for each worktree | Should |
| 4 | A second harness on the same repository | Rarely at the same time. More often one after the other | Another colour on the same trail | Should, as one read across harnesses and one hand-over |

### What this changes

- **The session is the unit, and time is the main axis.** A harness is a property of a session. It is no longer a place on the canvas.
- **The scope bar shows the harnesses attached to what is on screen.** With one harness that is one chip, with its state and its budget. A second chip appears when a second harness is attached to the workspace.
- **Above a session is what it was given. Below it is what it made.** Rules sit above the trail. Files and checks sit below it.
- **The mind is shared by sessions first, and by harnesses second.** A fresh chat in the same harness is the first reader of a rule. A session in another harness reads it through the same tool.

### Rules, and who states them

A rule is a decision with revisions. Each revision has a basis, and the basis is drawn.

| Basis | Drawn as | Who creates it | What it can do |
| --- | --- | --- | --- |
| Said by you | A solid diamond with a dot | You, in the composer | It becomes the rule, and it can replace anything |
| An assumption | A dashed diamond | An agent through `propose_revision`, or Constellate when a task starts | It stands until you say something on that key. It never replaces a rule you stated |
| Observed | A filled dot | A check or a hook | It records a fact, and it can be the evidence for a proposal |

An agent proposes with evidence, and the proposal waits on you. You answer in the composer, in your own words. Constellate keeps the sentence as typed, makes it the text of the new revision, and links the revision to that turn. No model retypes it.

A proposal on a key that has no rule yet stands as an assumption, so the agent is not held up, and it is listed for you to confirm or correct. A proposal on a key that already has a rule waits, and that rule stays as it is until you answer.

### Deliveries

Every time a session is given a revision, the ledger records it: which session, which packet, which revision, when, and how.

| How | Meaning |
| --- | --- |
| tool returned | The session called `read_decision`, and the mind's tool returned the packet |
| hook returned | A hook added the packet to a prompt, or to the start of a session |
| sent by you | You sent it through the composer or the Give to session confirmation |

Give to session uses a dedicated human confirmation dialog and records a packet and delivery when the original session echoes the exact revision text. A retention pin records a flag on the selected revision in the working store. Choosing the current head, publishing a shared revision and giving it to a session each use their own authority.

A delivery says what a session was given. It does not say that the model used it. Where a harness's own telemetry shows the packet inside a model request, the Inspector can add "seen in the request". That is later work.

When a rule is replaced, one query lists every session that received an older revision and nothing newer, with the files it wrote and their checks. A live session on that list gets the new revision at its next stop, or at once if you say so. An ended session stays on the list with what it made.

![Workspace now after you stated a rule: the new revision solid, the old one struck through, chat 1 with its file and its failed check in amber, and the list of affected sessions in the Inspector](../mockups/20-now-b-impact.png)

The Screens tab shows these cases one by one. The Using Relate tab has the schema and the query.

## Three harnesses, Copilot first

The first release attaches GitHub Copilot, Claude Code and Codex, and the work goes in that order. Attached has three levels, and the levels are the same for every harness.

Since 15 November the three are no longer built side by side. GitHub Copilot carries the whole loop first. Claude Code follows in week 3 as the second harness, at the tools and lifecycle levels. Codex follows at the tools level, with its budget reader. The Build plan tab has the dates.

| Level | Constellate can | GitHub Copilot | Claude Code | Codex |
| --- | --- | --- | --- | --- |
| 1. Tools | Give the agent the mind: read a rule, list the rules, read the evidence, propose a change | .mcp.json at the repository root, and a block in AGENTS.md | The same .mcp.json, and a CLAUDE.md that imports AGENTS.md | An entry in .codex/config.toml, and the same AGENTS.md |
| 2. Lifecycle | See sessions start, prompts arrive, tools run, and agents stop or wait | .github/hooks/constellate.json | Hooks in .claude/settings.json | .codex/hooks.json |
| 3. Levers | Answer a gate, refuse an edit, keep a turn going, start a turn | Hook answers at permission, pre-tool and agent-stop events. The Copilot SDK for .NET for sessions Constellate starts or resumes | Hook answers at pre-tool and stop events. claude -p with --resume for a new turn | Hook answers at permission and stop events. codex exec resume for a new turn |
| By 11 December |  | Tools and lifecycle, through the whole loop. Levers are a should | Tools and lifecycle. The stop lever is a should | Tools, with its budget reader. Lifecycle is a should |

### Why Copilot first is also the cheapest first

- **One harness, three surfaces.** VS Code, the GitHub Copilot app and the Copilot command line share the Copilot harness and its hook format. One hook file covers all three.
- **A supported way to drive it from C#.** GitHub.Copilot.SDK 1.0.31 creates or resumes a session, sends a message, steers the running turn or queues behind it, and answers permission requests in a handler.
- **Shared files.** Copilot and Claude Code both read a root .mcp.json with the same mcpServers format. Copilot and Codex both read AGENTS.md.

### Five ways into Copilot

| Route | Reaches | Gives | State |
| --- | --- | --- | --- |
| Hook files | Any Copilot session: command line, VS Code, app | Lifecycle events, allow or deny at a permission request, and another turn at a stop | Read in GitHub's hooks reference. Not run |
| Tool entry | The same | The mind's tools | Read in VS Code's reference. Your templates exist |
| Copilot SDK for .NET | Sessions Constellate starts or resumes | Start, steer, queue and approve, with every event in process | Read in the SDK's repository. Not run |
| Command line with its UI server | A session you are using in a terminal | A second client on the same runtime, which can see the session in front and send to it | Read in the SDK's reference. The SDK has no session locking, so this is checked before anything relies on it |
| Agent Host Protocol | Sessions inside VS Code | State, transcript, steering, and confirming a tool call | Microsoft's .NET client is at 1.1.0, and VS Code documents a local endpoint for it. Not run. First choice for the recorder, if a half-day spike says yes by 19 November |

### Order of work

1. GitHub Copilot through the whole loop: the mind's tools, the recorder, and a proposal that waits on you. This is the gate on 27 November.
2. Claude Code at the tools and lifecycle levels, in week 3. It is the second harness on the canvas, and the first place a task can be handed to.
3. Codex at the tools level, with its budget reader. Lifecycle follows if AgentMemory's hook helper works against the mind host.
4. Copilot's levers through its SDK, such as starting or steering a turn. Only if the freeze list has room.

A harness counts as attached when three things happen from a clean clone and one `constellate init`. A session appears on the canvas within a second of starting. It reads a rule through the mind's tools, and the delivery is recorded. And it can propose a change that waits on you.

### Cautions

- **Claude and Codex inside VS Code can be switched off.** VS Code disables those two harnesses where enterprise-managed Copilot settings apply. The plan does not depend on them: Claude Code and Codex attach through their own command lines.
- **A shared file location is not a shared format.** VS Code's own documentation warns that hooks do not carry over between harnesses. Each harness keeps its own adapter and its own recorded fixtures.
- **Two clients on one session.** Constellate sends into a session it did not start only at a stop or a gate. Steering mid-turn is offered only where Constellate owns the session or the Agent Host arbitrates.

Sources, all read on 12 November 2026: GitHub's [hooks reference](https://docs.github.com/en/copilot/reference/hooks-reference); the [Copilot SDK](https://github.com/github/copilot-sdk) at commit 540dc4e; the [Copilot CLI changelog](https://github.com/github/copilot-cli/blob/main/changelog.md) at 1.0.109; the VS Code documentation source for [hooks](https://github.com/microsoft/vscode-docs/blob/main/docs/agent-customization/hooks.md), [MCP configuration](https://github.com/microsoft/vscode-docs/blob/main/docs/agents/reference/mcp-configuration.md), [custom instructions](https://github.com/microsoft/vscode-docs/blob/main/docs/agent-customization/custom-instructions.md) and the [Agent Host](https://github.com/microsoft/vscode-docs/blob/main/docs/agents/concepts/agent-host.md), at commit 3dff05f; and the [Codex source](https://github.com/openai/codex) at commit d2f7632.

## Connectors and settings

Each harness keeps its own configuration, its own model list and its own way of running many agents at once. Constellate reads all of it, shows the part that is truly shared in one vocabulary, keeps the rest under the harness's own names, and changes a value only through a route the harness documents. It does not sit between you and the harness, and it does not read the terminal.

### What was decided

| Question | Decision |
| --- | --- |
| Connector or wrapper? | A connector: one .NET class per harness behind one interface. The only wrapper is a launcher, `constellate run`, that starts the harness's own interface with the right flags. No proxy and no terminal scraping. |
| Who owns a harness's configuration? | The harness. Constellate writes its own attach entries and the session settings you change in Constellate. Everything else is read and listed. |
| What reads the same everywhere? | Four rows on every session: Model, Context, Effort, Mode. And one read-out: Orchestration. |
| What stays native? | Anything without a true counterpart. Ultracode and workflow size in Claude Code, Autopilot and fleet in Copilot, goals and sub-agent limits in Codex keep their own names. |
| What if a value is not reported? | The row says not reported. Constellate does not guess and does not carry a default over from a file. |
| How are workflows drawn? | As a run: a group of sub-agents with phases, attached to the session that started it. One drawing for all three harnesses. |
| Which connector is built first? | The one for GitHub Copilot, and inside it the Agent Host route for sessions in VS Code, if the spike says yes by 19 November. The hook route is built either way, because it is the floor for every harness. |
| Where does usage come from? | From the same connector, as one more read: Budget. It reports windows, reset times and resets, and says not reported where the harness is silent. |

### The connector

A connector never promises what its harness cannot do. Each capability answers with one of five states, and the interface is drawn from the answers: a control is live, applies at the next turn, is read-only, is absent, or says not reported.

```csharp
public interface IHarnessConnector
{
    HarnessId Id { get; }                           // copilot, claude-code, codex
    Task<Probe> ProbeAsync(CancellationToken ct);   // installed, version, signed in, which surfaces answer
    Capabilities Capabilities { get; }              // each one: Live, NextTurn, ReadOnly, None, NotReported

    IAttach   Attach   { get; }   // plan, apply and remove Constellate's own entries
    IObserve  Observe  { get; }   // IAsyncEnumerable<SceneEvent>
    ILevers   Levers   { get; }   // answer, refuse, hold, continue, send, stop
    ISessions Sessions { get; }   // list, start, resume
    ISettings Settings { get; }   // read and change Model, Effort, Mode; read native settings
    IModels   Models   { get; }   // what this harness offers, with context size and efforts
    IRuns     Runs     { get; }   // sub-agents, workflow runs, plans and goals
    IBudget   Budget   { get; }   // usage windows, reset times, the resets you hold
}
```

A connector reaches a session in three ways. They are not a fourth attach level. They name how the connector gets to the levels described above.

| Way | What it is | What it gives | GitHub Copilot | Claude Code | Codex |
| --- | --- | --- | --- | --- | --- |
| Beside | Hook files and the tool entry in the harness's own configuration. You start the harness as you always do. | Observing, answering, holding. Settings are read. | `.github/hooks/`, `.mcp.json` | Hooks in its settings, `.mcp.json` | `hooks.json`, a tool entry in its config |
| Driving | Constellate starts or resumes the session through the harness's programmatic surface. | Everything, including model and effort. | The Copilot SDK for .NET | `claude -p` with streamed output, resumed turn by turn | `codex app-server` |
| Launching | `constellate run copilot` starts the harness's own interface with the flags that make the session reachable, then steps back. | A session you type into that Constellate can also change. | `--ui-server`, then the SDK joins | `--settings` with values for that session | A profile or overrides at start |

Launching is the only wrapper in the design. Wrapping the terminal itself and reading its screen was rejected: it breaks with each release of a harness, and all three now publish hooks and a programmatic surface.

### One sheet for every session

When a session is selected, the Inspector opens with a block called Running with. It holds four rows, in the same order on every harness.

![The session sheet on three sessions, Copilot, Claude Code and Codex, with the same rows for model, context, effort and mode, a block of settings only that harness has, and the model picker](../mockups/18-settings-1-sheet.png)

The drawing shows the sheet on three sessions, with the model picker open on the first. Names and numbers in it are examples.

| Row | GitHub Copilot | Claude Code | Codex |
| --- | --- | --- | --- |
| Model | Read with `session.model.getCurrent` and the `session.model_change` event. Changed with `session.model.switchTo`. | Read from the `model` field of the `SessionStart` hook and from the `PostModelSwitch` hook. Changed with `/model` in its interface, or per turn on a driven session. | Read from the thread's settings and `thread/settings/updated`. Changed with `thread/settings/update` or `turn/settings/update`. |
| Context | Window from the model list, `Capabilities.Limits.MaxContextWindowTokens`. Use from `session.metadata.contextInfo`. A window tier is chosen with `--context`. | Window in the per-model usage record, `contextWindow`. Use in the status line input, `context_window`. Neither is in a hook input. | `thread/tokenUsage/updated` carries `model_context_window` with the token totals. |
| Effort | low, medium, high, xhigh, max. Each model lists `SupportedReasoningEfforts`. Changed with `session.model.setReasoningEffort`. | low, medium, high, xhigh, max. Every hook input carries `effort.level`. Changed with `/effort`, `--effort` or the `effortLevel` setting. | none, minimal, low, medium, high, xhigh, max, ultra, persistent, or a value the model defines. Each model lists `supported_reasoning_efforts`. Changed with `turn/settings/update`. |
| Mode | `interactive`, `plan`, `autopilot`. Read and set with `session.mode.get` and `session.mode.set`. | `default`, `acceptEdits`, `plan`, `auto`, `dontAsk`, `bypassPermissions`. Every hook input carries `permission_mode`. | Collaboration mode `plan` or `default`, with an approval policy and a sandbox mode. |

- **Model.** The picker is grouped by harness, and a model keeps the id its harness gives it. The same model family offered by two harnesses is two entries, because window, price and limits differ. A family tag puts them side by side. A session cannot move to another harness's model; the picker offers a hand-over instead.
- **Context.** The picker shows each model's window. The session shows a gauge, used of window. Compaction is an event on the timeline. With no number reported, the gauge is hollow and says so.
- **Effort.** One ladder of names: none, minimal, low, medium, high, xhigh, max. Names map by name, never by position. The control offers only the steps the current model supports on that harness. A value outside the ladder is shown as the harness spells it. Constellate never rounds a level to a neighbour.
- **Mode.** Four stops, Plan, Ask, Edit and Auto, are read from the native setting, and the native word is printed beneath. Only Copilot has a single call that sets it, so elsewhere the stops are read-only in the first release.

| Stop | It may | GitHub Copilot | Claude Code | Codex |
| --- | --- | --- | --- | --- |
| Plan | Read and propose, change nothing | `plan` | `plan` | Collaboration mode `plan` |
| Ask | Act, asking before what needs approval | `interactive` | `default` | From its approval policy and sandbox mode, printed as Codex names them |
| Edit | Edit files without asking, ask before commands | No counterpart | `acceptEdits` | As above |
| Auto | Go on without asking | `autopilot` | `auto`. `dontAsk` and `bypassPermissions` are shown by name with a warning mark | As above |

### How a change applies

| Session | Model and effort | Mode | Native settings |
| --- | --- | --- | --- |
| Copilot reached by the SDK: started by Constellate, or a CLI started with `--ui-server` | Live. Effort takes hold at the next model request. | Live | Autopilot and fleet through session calls |
| Copilot inside VS Code | Read | Read | Read |
| Claude Code driven by Constellate | Next turn. Each turn is a resumed run with its own flags. | Next turn | Ultracode through `--settings` |
| Claude Code started in a terminal | Read. The sheet offers the command to type, such as `/effort high`. | Read | Read. Ultracode is not reported. |
| Codex on the app-server | Live for the thread, or for the next turn | By `thread/settings/update` | Goal by `thread/goal/set` |
| Codex started in a terminal | Read, where its hooks report it | Read | Read |

Every change Constellate sees becomes an event: effort high to xhigh at 14:12, by you, in the terminal. The timeline marks it on the session's lane, Replay shows what a session was running with at any moment, and a decision keeps the model and effort of the session that wrote it.

### Native settings

The second block of the sheet carries the harness's name and its own words.

| Harness | Shown as the harness names it |
| --- | --- |
| GitHub Copilot | Autopilot with its objective and continue limit. Fleet. Auto and Fusion model tiers. Context tier. Sub-agent settings from `/subagents`. The custom agent in use. |
| Claude Code | Ultracode. Dynamic workflows on or off. Workflow size. The `[1m]` context tag on a model. Permission rules. |
| Codex | Goal with objective, status and token budget. Multi-agent mode. Sub-agent limits under `agents`. Plan-mode effort. Service tier. Personality. |

### Configuration files

Constellate lists what it finds and where. It does not merge files or decide which one wins. When the harness reports the value in effect, that value is shown as in effect. Otherwise each file's value is listed with its scope.

| What | GitHub Copilot | Claude Code | Codex |
| --- | --- | --- | --- |
| Settings, yours | `~/.copilot/settings.json` | `~/.claude/settings.json` | `~/.codex/config.toml`, with `profiles` |
| Settings, repository | `.github/copilot/settings.json` | `.claude/settings.json`, `.claude/settings.local.json` | Not checked yet |
| Instructions | `.github/copilot-instructions.md`, `.github/instructions/`, `AGENTS.md` | `CLAUDE.md` | `AGENTS.md` |
| Tools | `.mcp.json`, `~/.copilot/mcp-config.json` | `.mcp.json` | `mcp_servers` in its config |
| Hooks | `.github/hooks/`, `~/.copilot/hooks` | Hooks in its settings | `hooks.json`, `hooks` in its config |
| Agents and skills | `.github/agents/`, `~/.copilot/agents`, `~/.copilot/skills/` | `.claude/agents/`, `.claude/skills/` | `agents` and `skills` in its config |
| Saved workflows | None found | `.claude/workflows/`, `~/.claude/workflows/` | None found |
| Set by an organisation | Managed settings | Managed settings | Requirements, read with `configRequirements/read` |

- A file in your home folder belongs to the rung You. A file in the repository belongs to the workspace. A value set for one session belongs to the session.
- Values set by an organisation carry a lock and are never offered for change.
- Attach is a plan first. Constellate shows the lines it will add, keeps them inside entries it marks as its own, and Detach removes exactly those.
- A setup is a named bundle of the four shared rows, applied when Constellate starts a session. Before it is saved, the sheet shows how it translates for each harness. Setups come after the first release.

### Orchestration and workflows

Claude Code's documentation sorts its own features by who holds the plan: the model, turn by turn; a lead agent; or a script. The same question sorts what the other two harnesses offer.

| Who holds the plan | GitHub Copilot | Claude Code | Codex |
| --- | --- | --- | --- |
| The model, turn by turn | Sub-agents and custom agents, set up with `/subagents` | Subagents, defined in `.claude/agents/` | Multi-agent mode, with tools to spawn, message, wait for and close an agent |
| An orchestrator, many at once | `/fleet`: an orchestrator dispatches sub-agents in parallel and validates their work. Experimental in the SDK as `session.fleet.start`. | Agent teams | Limits under `agents`: threads per session and depth |
| A script | Dynamic workflows, experimental: `copilot workflow run` and a `/workflows` view | Dynamic workflows: Claude writes a script, a runtime runs tens to hundreds of sub-agents, `/workflows` shows phases and agents | None found in the protocol or the config at the commit read |
| A standing switch | Autopilot: keeps going until the task is complete, with a continue limit | Ultracode: plans a workflow for every substantial task in the session | Goal: an objective the thread keeps working toward, with a token budget |
| What a program outside can see | Events `subagent.started`, `subagent.completed`, `subagent.failed`. Hooks `subagentStart` and `subagentStop`. The plan with `session.plan.read`. | Hooks `SubagentStart`, `SubagentStop`, `TaskCreated`, `TaskCompleted`. The `Workflow` tool call with its script. On a driven session, a task of type `local_workflow` with the workflow's name. | Items of kind `CollabAgentToolCall`. Sub-agent activity: started, interacted, interrupted, completed. Hooks `SubagentStart` and `SubagentStop`. `thread/goal/updated`. |

What Constellate does with this:

- **A run** is a new noun: a group of sub-agents that one session started for one purpose. It records who holds the plan, the phases if the harness reports them, counts by state, and the script if there is one.
- **A sub-agent** is a session with a parent. It is drawn as a small hexagon in the parent's hue, without a monogram.
- **Orchestration** is the fifth read-out on the sheet: none, sub-agents, fleet, workflow, or standing. Standing means ultracode, Autopilot or a goal is on.
- **On the canvas** the parent keeps its place and the run is a tray beside it, with one column per phase and one small hexagon per agent. Filled is finished, lit is working, faint is not started, a red cross is failed. Past forty agents a phase folds into a count bar.
- **On the timeline** the run is a bracket under the session's lane. Opened, it shows one thin bar per agent, grouped by phase. Each bar is a branch, as the workspace visual language defines it, so a run is many branches under one bracket.
- **In the Inspector** a run shows its name, who holds the plan, its phases with counts, where the script is, and what it found. A finding written to the mind keeps a line back to the agent that found it and the agent that confirmed it.
- **Stop** is offered only where a documented call exists: `session.abort` on Copilot, `stopTask` on a driven Claude Code session, `turn/interrupt` on Codex. Pause, restart of one agent and saving a run as a command stay in Claude Code's own `/workflows` view.

![Workspace now narrowed to a Claude Code session that runs a workflow: the session, a tray with three phases and one small hexagon for each agent, the agents working now, two findings, and the run in the Inspector](../mockups/16-now-6-workflow.png)

A Claude Code session with a workflow run on the canvas. The Screens tab shows the same run on the timeline.

Ultracode gets a switch only on sessions Constellate drives, where it is a session setting passed with `--settings`. On a session started in a terminal the row says not reported and shows the evidence instead, such as two workflows started in this session. Constellate never types the `ultracode` keyword into a prompt: Claude Code counts the keyword only when a person typed it.

A workflow launch passes through Claude Code's permission check, and a `PreToolUse` hook may allow it. So a launch can become a card in the attention lane, with its phases listed. That needs the answer lever on Claude Code, which comes after the first release.

### In the store

The working store gains three things: a Model node per harness and model id, holding the window; a Run node; and a parent link from a sub-agent's session to the session that started it. A session's settings are kept as dated spans, so what a session was running with at 14:20 is one query, and Replay can show it.

Sources, all read on 12 November 2026: Claude Code's [workflows page](https://code.claude.com/docs/id/workflows), in the Indonesian edition the search returned, and its [changelog](https://github.com/anthropics/claude-code/blob/main/CHANGELOG.md) at commit 927b664; the type files of the [Agent SDK package](https://www.npmjs.com/package/@anthropic-ai/claude-agent-sdk) 0.3.322; the [Copilot SDK](https://github.com/github/copilot-sdk) at commit 540dc4e and the [Copilot CLI changelog](https://github.com/github/copilot-cli/blob/main/changelog.md) at 16e7863; VS Code's [language models page](https://github.com/microsoft/vscode-docs/blob/main/docs/agent-customization/language-models.md) at commit 3dff05f; and the [Codex source](https://github.com/openai/codex) at commit d2f7632, in `codex-rs/app-server-protocol`, `codex-rs/protocol/src/openai_models.rs` and `codex-rs/core/config.schema.json`.

## Budget, resets and hand-over

Each attached harness shows how much of its allowance is used, how much of that this session used, when it comes back, and how many resets you hold. When a harness runs low, the overseer can propose moving the task to another one.

### What each harness reports

|  | GitHub Copilot | Claude Code | Codex |
| --- | --- | --- | --- |
| Windows | One: the month | Five hours, the week, and a week for some models, such as Fable | Five hours and the week |
| Read from | `account.getQuota` in the Copilot SDK, and the `session.quota_observation` event | The `get_usage` control request, the `rate_limit_event`, and the `rate_limits` fields given to a status line | `account/rateLimits/read` on the app-server, and its update notice |
| Gives | Requests used and allowed, percent left, the reset date | Percent used and the reset time of each window, and usage credits | Percent used, length and reset time of each window, and credits |
| Past the limit | Overage, if your plan allows it | Usage credits, if you turned them on | Credits |
| Resets you can hold | None | Three kinds: five-hour, weekly and Fable. Each has an expiry | One kind, with an expiry |
| The count of resets |  | Not reported by Claude Code. You enter it | Reported, with each reset's expiry |
| Spending a reset |  | In the Claude apps, under Settings and then Usage. Not in Claude Code | A call on the app-server |

### The gauge

- **Where.** In the scope bar, on each attached harness. With one harness the chip also carries the percent and the reset. Selecting it opens a sheet with every window.
- **Three parts.** What was used before this session is dim. What this session added is in the harness's colour. The rest is the track. This is the running cost of the session, drawn in place.
- **Which window.** The chip shows the tightest window. The sheet shows all of them.
- **Four states.** Plenty. Low, past a mark at 80%. Out, when a session stopped on a limit. Not reported, when the harness says nothing: the track is dashed, and no number is made up.
- **This session's share** is the difference between two readings, one at the session's start and one now. If other sessions use the same account at the same time, their use is in that share too, and the sheet says so.

### Hearts

- A heart is one limit reset you hold. Hearts are drawn only for a harness that has resets: Claude Code and Codex. Copilot shows none.
- The number comes first, then up to four hearts. A reset you hold is filled in the harness's colour. An empty place is hollow. At zero there is one struck heart.
- There is one row for each kind. Claude Code has a row for weekly resets and a row for Fable resets, and a five-hour row when you hold one.
- **Codex.** The count and each expiry are read from Codex. "Use a reset" is a button, behind a confirmation.
- **Claude Code.** The count is the one you entered, and the row says so, with the date. The button opens Claude's usage page, which is where a reset is used.
- A reset is spent only by your click. The overseer may propose one. It never spends one.

![The budget sheet for GitHub Copilot, Claude Code and Codex: usage windows with the share used by this session, the time each comes back, hearts for the resets you hold, and a legend of gauge and heart states](../mockups/27-budget-1-sheet.png)

### When a harness runs low

1. Past the mark, the chip turns to its low state. Nothing else happens.
2. When a session stops on a limit, or the tightest window passes 95% with the task unfinished, a card appears in the attention lane.
3. The overseer proposes one move, in this order of preference. Wait, when the window comes back within the hour. Hand over, when another attached harness has room. Use a reset, when you hold one. Continue on paid usage, only if you turned that on.
4. You choose. The overseer does nothing on its own.

### Hand-over

A hand-over moves a task from a session in one harness to a new session in another. It is the fresh-chat case with a note.

| Goes with it | Taken from |
| --- | --- |
| The task | The ledger |
| A packet with the rules in scope | The ledger. The delivery is recorded like any other |
| The branch and its last commit | Git. A hand-over is refused while files are uncommitted, unless you say otherwise |
| A note of a few lines | Written by the overseer from the recorded turns, or by the harness where it offers a summary for a hand-over. You can edit it |
| A pointer to the transcript | The transcript stays with the harness that made it |

The new session starts with the task id. It reads the rules through the mind's tool, like any fresh chat. The ledger links the two sessions, and the trail shows the hand-over as a mark between them. In the first release you start a hand-over from the sheet. Constellate does not start one on its own.

![The hand-over sheet over Workspace now: Copilot at 96%, Claude Code and Codex as places to go with their gauges and hearts, a list of what goes with the task, the note, and the overseer's proposal in the Conversation tab](../mockups/28-handover-1.png)

### Not run

- Reading Copilot's quota from C#.
- Reading Claude Code's usage for a session that Constellate did not start.
- Codex's call that spends a reset. I read its types and did not call it.
- Starting a Claude Code session from Constellate with a task id and a note.

Sources, read on 15 November 2026: Anthropic's help page [What is a limit reset?](https://support.claude.com/en/articles/17007452-what-is-a-limit-reset); the Claude Agent SDK types at 0.3.325 and the Claude Code changelog at 2.1.325; the Codex source at commit d2f7632, in `codex-rs/app-server-protocol`; and the Copilot SDK at commit 540dc4e.

## Visual style: Night chart

The interface should look like the thing it frames: a chart read at night. Dark ground, fine pale lines, and a few colours with fixed meanings. One rule stands above the others: **the interface has no colour of its own.**

![The Constellate window in Night chart colours: the scope bar with one harness and its budget, the view rail, a canvas with three chats on a trail and the rule above them, the time strip, the attention lane, and a side panel whose Conversation tab holds an agent's proposal and the composer](../mockups/19-now-a-waiting.png)

The mock-up shows one task while chat 3 waits on you. The only colours are the blue of GitHub Copilot and the amber of a waiting state. Everything that is yours is paper white: the focused composer, the Send button and the Live control. This is a drawing of the design in its real colours and typefaces, and it is not a screenshot of running code. The Screens tab has twenty-seven more.

### Three directions, one chosen

| Direction | What it looks like | Verdict |
| --- | --- | --- |
| Glass HUD | Glow, blur, gradients, a starfield behind the canvas | Rejected. In the visual language brightness means attention and motion means change. Decoration that glows would read as a signal |
| IDE look-alike | An editor's dark theme: blue accents, many borders, dense toolbars | Rejected. A blue accent is the first agent's hue, and a busy frame competes with the canvas |
| Night chart | Flat navy, paper-white linework, colour only on content | Chosen. The frame stays quiet and leaves every colour to the agents and their states |

### Eight rules

1. **No colour in the frame.** Hue belongs to agents. Green, amber, orange and red belong to state. Buttons, tabs, focus rings and selection use paper white and four steps of navy.
2. **Paper white is you.** The focus ring, the primary button, the selected tab's bar, the cursor and your own messages are paper white, the colour that already marks your acts on the canvas. The overseer's are dashed paper white, as they are there.
3. **Depth by step, not by shadow.** Surface steps and a hairline. No drop shadows, no blur, no gradients. A popover is the raised step with a hairline, and a dialog adds a dimmed ground behind it.
4. **The frame is square, and content has shapes.** Controls are rectangles with a 6 px radius. Circles, squares, diamonds, hexagons, stars and capsules appear in the frame only as icons, and only for the kind each stands for. The icon set is the legend.
5. **Text never wears a hue.** Labels and values are paper white or one of two greys, and a coloured mark beside them carries identity or state. State is never colour alone: it is a mark, a glyph and a word.
6. **Two typefaces.** Inter for the interface, and JetBrains Mono for anything literal: Cypher, paths, ids and keys. Counts and clocks use tabular figures.
7. **Quiet motion.** The frame moves in 120 ms with no bounce. Rail widths ease in and out. Views and panels fade in as they rise six logical pixels into place. Departing surfaces fade down and stop accepting input immediately. Anything longer belongs to the motion tables of the two visual languages. With reduced motion on, the frame cuts.
8. **Marks keep their ground.** Agent and state colours are checked against the two darkest surfaces. On a lighter step a mark sits on a disc of the ground colour.

### Colour tokens

| Token | Value | Used for | Contrast on ground |
| --- | --- | --- | --- |
| ground | #0f1626 | The stage and the canvas |  |
| panel | #141d33 | Scope bar, rail, side panel, time strip, foot | A step of 1.08 |
| raised | #1a2642 | Inputs, cards, popovers, hover | A step of 1.20 |
| pressed | #22304f | Pressed and selected rows | A step of 1.38 |
| line | #27324d | Hairlines between regions | 1.4, decorative |
| line-strong | #7380a2 | Outlines of inputs and controls | 4.6, and at least 3.3 on every surface |
| text | #f0efec | Primary text, focus, the primary button's fill | 15.7 |
| text-2 | #c3c2b7 | Secondary text | 10.1 |
| text-3 | #9299ab | Labels, placeholders, disabled text | 6.3, and at least 4.6 on every surface |
| Eight agent hues | As in the Graph visual language tab | Marks only | 3.7 to 5.9 |
| Four state colours | As in the Graph visual language tab | Marks only | 3.8 to 9.8 |

I computed the ratios with the WCAG formula. Text passes 4.5 to 1 on every surface. Every mark passes 3 to 1 on ground and panel, and rule eight covers the lighter steps.

### Type and measure

| Role | Face | Size and line | Weight |
| --- | --- | --- | --- |
| View title | Inter | 20 / 28 | 600 |
| Panel title | Inter | 15 / 22 | 600 |
| Body and controls | Inter | 13 / 20 | 400, and 500 on controls |
| Secondary | Inter | 12 / 18 | 400 |
| Label | Inter | 11 / 16, tracked 4% | 500 |
| Literal | JetBrains Mono | 12.5 / 20 | 400 |

- **Grid.** Everything sits on 4 px. Controls are 32 px high, and 44 px under touch.
- **Radius.** 6 px on controls and cards. Regions have square corners.
- **Lines.** Hairlines are 1 px. The focus ring is 2 px of paper white with a 2 px gap.
- **Icons.** 16 px, drawn with the canvas's own line weight.

### Parts

| Part | Look |
| --- | --- |
| Harness chip | The monogram on a ground disc ringed in the agent's hue, the name in text colour, and the state glyph. Selected: a paper-white underline |
| Attention card | State glyph, monogram, the question's first line, and up to two answers as buttons. It takes a paper-white outline only when focused |
| Composer | A raised input with a strong outline. The addressee chip above it, microphone and send inside it at the right, and the delivery line beneath in text-3 |
| Tabs | Text only. The selected tab has a 2 px paper-white bar |
| Buttons | Primary: paper-white fill with ground-colour text. Secondary: an outline. Retract and other acts that remove something: an outline with the critical glyph, and never a red fill |
| Memory rows | 32 px. Shape icon, title, source monogram, and the basis mark at the right edge |

### In Avalonia

- **Theme.** Avalonia's Fluent theme in its dark variant, with its palette replaced by the tokens above in one resource dictionary.
- **Fonts.** Inter ships as the Avalonia.Fonts.Inter package, at 12.1.6 like Avalonia itself. JetBrains Mono is embedded as an asset under its open font licence.
- **Title bar.** The client area extends into the title bar, so the scope bar is the top row of the window.
- **Day chart, later.** A light variant needs its own steps of the eight hues for a pale ground. It is not part of this release.

## What is built by 11 December

The frame and the composer add little new scope. Answering a gate, asking a question and the attention lane were already in the plan, and the frame gives each of them one place.

| Part | Must | Should | Later |
| --- | --- | --- | --- |
| Frame | Scope bar with breadcrumb and harness chips, rail, stage, side panel with Inspector, Conversation and Memory, time strip, attention lane | History with addresses, search | Split stage, tablet layout, Day chart |
| Moving | Workspace and session scope, view changes that keep selection and time, the three show-in jumps | Task scope, and the drawn grid at the widest scope |  |
| Talking | Ask the mind. Answer a gate on a held Copilot session. A note that arrives at the next stop | Start a turn through the Copilot SDK. Notes to Claude Code and Codex. Steering | Voice, read aloud, standing instructions |
| Stores | .relate/, .mind/ and constellate init | The home store with its list of workspaces | The personal mind's overlay, and several repositories |
| Harnesses | Copilot at the tools and lifecycle levels, through the whole loop, with the Agent Host as its recorder if the spike says yes | Claude Code at the tools and lifecycle levels. Codex at the tools level. Copilot's levers through its SDK | T3 Code |
| Style | Tokens, type and the parts listed above |  |  |
| Settings and runs | The connector interface with capability states. The Running with block, read from hooks, on all three. Sub-agents on the canvas and the timeline | Model and effort changed live on Copilot, with its context gauge. The model picker. A Claude Code workflow drawn as a run | Codex on the app-server, with goals. Setups. The configuration page. A workflow launch as a card in the attention lane |
| The loop and its shapes | One harness, successive sessions: rules with a basis, proposals that wait on you, deliveries, the query for what was made under an old rule, checks, and the path back to your words | The tray for sub-agents and runs, worktree bands, a second harness with one read across harnesses | "Seen in the request" from a harness's own telemetry |
| Budget and hand-over | The gauge for GitHub Copilot in the scope bar | Gauges for Claude Code and Codex, the sheet, hearts, and a hand-over that you start from the sheet | Spending a Codex reset from Constellate. A hand-over that the overseer starts |
| Memory layer |  | AgentMemory on the same store: turns indexed, and recall behind "ask the mind" | Preferences and facts learned from turns, with a model |

### Not yet run

Everything in this tab about Relate, Git and contrast was run on 12 November. The items below were read in documentation or source and are not yet run. Each is on the first-day checks in the Proposal.

- Copilot's agent-stop and permission hooks in VS Code, as opposed to the command line.
- The Copilot SDK from C#: start, steer, queue, and answer a permission request.
- A second client on a live Copilot command-line session.
- One root .mcp.json read by both Copilot and Claude Code.
- Dictation with Whisper.net on your machine, and how long one sentence takes.

- Whether Claude Code fires its sub-agent hooks for agents that a workflow script starts.
- Whether anything reports ultracode on a Claude Code session started in a terminal.
- Model and effort changed on a Copilot CLI session joined through `--ui-server`.
- Whether Codex hook inputs carry the model and the effort.
- Control requests sent to a headless Claude Code process from .NET, since its SDKs are TypeScript and Python.
- What a Copilot dynamic workflow, which is experimental, reports while it runs.

Added on 15 November. The first two are Monday's checks, and the Build plan tab lists all seven.

- The Neo4j driver for .NET and AgentMemory against Relate on Windows itself. Both passed on Linux.
- The Agent Host from C#: connect to VS Code's local endpoint and receive one chat's turns.
- AgentMemory's hook helper against a host that is not its own.
- A Copilot chat in VS Code calling `read_decision` on Constellate's host.
- `relate serve` started and stopped as a child process on Windows, with its password in the environment.


## Presentation detail and motion:30November refinement

The user's post-H15 direction adds two presentation levels: Essential by default and Full detail.
Essential leads with the selected rule/message, human or agent basis, relevant result and next
safe action. Full detail makes exact IDs, source/receipt metadata and audit context available.
This choice never changes recording, retained facts, authority or the words themselves. Approval,
read-only and permission/failure cautions stay visible at either level. Switching detail must
preserve drafts, focus and selection and must not re-create active editors during polling.

Selection and its provenance may ease briefly for legibility, with reduced motion available.
This is selection feedback, not an activity observation. Waiting is still, idle work does not
pulse, and replay/late events do not animate as new live arrivals. Keep the Night-chart shapes,
hues and source semantics from the visual language; no new animation framework is required.

Native keyboard focus uses the same paper-white rounded outline across controls. Timeline
uses the outline on its focused observation. Up and Down move focus; Enter opens that
observation in the Inspector. Selected and hovered marks remain legible in the Night palette.
When two marks sit at the same recorded time, visible captions can open their own observations.
If a caption runs out of room, its mark remains at its recorded time and the Inspector
and delivery list retain the evidence.

A deliberate one-event step or an on-time live arrival can ease a Timeline mark into view
with the 180 ms opacity transition. Rewinding removes its interaction immediately and can
fade the old glyph while its time and lane still align. Scrubbing, source and scope changes,
late live receipts and reconnect catch-up cut directly to the new frame. **Less motion**
cuts directly for all Timeline changes and disables Workspace selection easing.

### Essential after the actual usability check

The30November user attempt found the interface hard to understand, including rule meaning,
proposal versus history, the comparison session and the path to human words. Essential should
explain what happened, what changed, the measured result and the next safe action. The graph
supports that story; reading IDs or knowing the fixture vocabulary is not a prerequisite.

Use observed roles, file names and plain-language explanatory rule labels. Explanations stay
separate from exact rule words and never invent a role, goal or historical fact. A comparison
is explained by its recorded rule/packet/artifact evidence, without assuming absent context.
Put selected evidence and exact human words ahead of auxiliary budget and history context.
Keep technical IDs, hashes, repeated audit status and detailed timing on demand in Full detail.
One useful timestamp per item is primary: for a session, when it started. Preserve the selected
history clock, explicit history/latest state and essential source, approval and safety cautions.

Controls and nodes should have concise human type/name/use help and existing hover/focus
feedback. Core labels, meanings and next actions remain visible, accessible without hovering.
Use existing Night-chart marks and controls; no additional presentation mode or framework.

### Essential: understand the work first

The user's30November clarification makes the default reading order explicit: what happened,
what changed and what needs attention next. Essential Workspace leads with those three
answers in plain language, drawn from the selected task's actual observations. The exact
instruction and its basis remain readable. A saved run offers inspection, never resumption.
The relationship graph and audit are available through an obvious Show connections action
and Full detail; their selection, history clock and provenance semantics stay shared.
Navigation has visible text labels, and other views explain their purpose and selected scope.
Surface one relevant next action rather than a list of technical status lines. Keep actual
errors, pending human authority and source/history limitations when relevant; place repeated
optional telemetry and audit data on demand. Missing/ambiguous facts stay not reported.
