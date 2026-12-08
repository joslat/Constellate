# Constellate: where it is going, and where it stands today

6 December 2026; where it stands, the platforms and the timeline as of 8 December. This is the ambition behind
Constellate, the design it follows, and an honest account of what works today. The README and the film take their framing from this page: they state the ambition once, then show
only what works, each claim labelled as working today or as next.
To see what works today step by step, from installing it to the Overseer at work: [Walk along with me](walkthrough/README.md).

## The ambition

Coding agents are many: Claude Code, Copilot, Codex, and the ones still to come. Each has its own harness, its
own memory and its own way of being told the rules. Constellate is meant to be the place where they meet.

**The One Harness.** One harness to bring the harnesses together: one place that launches your coding agents,
gives each of them the rules that hold for the work, records what each one made, and watches over all of them,
whatever harness runs them. A harness that drives harnesses.

**Shared memory, at every level.** What you teach one agent, every agent receives: not only rules, but your
preferences, how you like to work (tests first, integration tests, evaluations) and the lessons that held, each
with where it came from. You say it in the chat, as you would to a colleague; the agent proposes it as a rule or a
preference, and it is kept once you approve it. Rules and their history are
kept in Relate graphs at each level: the session, the task, the workspace, you (a personal mind that travels with
you from one workspace to the next), and across harnesses. Every delivery is recorded, so for any result you can
ask which rule was behind it and where that rule came from.

**The Overseer, under your control.** An Overseer that watches every session, notices when an agent holds a rule
that has since changed, and makes good use of your subscriptions, for example by proposing to hand unfinished
work to another harness or account when one runs out. It is powerful, and it is on a leash: it acts only with
your permission.

It keeps the work moving on your plan. You see the plan, step by step, with which session took each step and
what it made. When an agent stops, the Overseer looks at the plan and asks, in your words: "You stopped with
steps 3 and 4 open. Are you done? Is it simple, without repetition, one job per part? Where are the unit and
integration tests?" Then it gives the next step, or tells it to go on in order. It asks; it does not grade the
code. You can let it keep going on its own until the plan is done, and take that back at any time.

### What does not change on the way there

- **Agents propose; only you permit.** No agent and no model approves a rule. A rule's words are the sentence you
  approved, kept as written.
- **One writer.** One process writes the ledger, with fixed Cypher and parameters.
- **Draw only what was observed.** What cannot be observed is shown as "not reported".
- **Relate is the only database**: the ledger, the memory and the shared mind are Relate stores.

## Where it stands today

| Pillar | Works today | Next |
|---|---|---|
| **The One Harness** | Drives Claude Code: starts sessions with their roles and models, gives each its rules over MCP (`read_decision`, `list_decisions`, `read_evidence`, `propose_revision`), records what each one made and the checks that ran on it, and ends a session. Each session's tool calls are drawn as it works, and its words while it works are shown in the Conversation (seen in the walkthrough's take of 7 December). A session's kept chat continues after a restart: on 8 December a real Claude Code session, its workspace closed and opened again, answered from its earlier turn ([review](reviews/2026-12-08-chat-resume-real.md)). On 6 December the whole loop ran live in the app with four Claude Code sessions ([log](reviews/2026-12-06-live-take.md)); on 7 December a live walkthrough built a small page over three sessions ([log](reviews/2026-12-07-live-walkthrough.md)); on 8 December it ran again from a fresh install ([log](reviews/2026-12-08-rehearsal-merged-build.md)). Any agent that speaks MCP can read the same records through Relate's own MCP server ([agent kit](../demo/agent/)). A Copilot recorder exists; its replay is authored and labelled so | Copilot and Codex live in the loop, after submission. Sub-agents and worktrees, which the canvas already draws, seen in a live run. The kept chat continued in the app's own window, on screen |
| **Shared memory** | Rules, preferences and practices said in the chat, each marked as what it is and kept in your words once you approve it. Items kept for the workspace or for one task in one Relate ledger, listed with their kind and scope in the app's Memory view; a later session receives the workspace's items. The session level is the session's own chat, kept by Claude Code and continued after a restart (with a real session, 8 December). A task's items reach the task's later sessions: in the walkthrough's take of 7 December, Coding 2 and Coding 3 received the item for their task (query 05 on `demo/walkthrough.rl`). Your personal mind: a preference or practice you keep as personal is held in your own Relate store outside the workspace, and a session in another workspace receives it, marked as coming from your personal memory. Approved rules travel with the repository as Markdown files (`.mind/`). Measured on 8 December: ten real Claude Code sessions on the same brief; with your four items in memory, 4 of 5 wrote unit tests and an integration test, without them 0 of 5 ([article](articles/tell-it-once-measured.md)). The same questions asked of plain Git history, for any repository that keeps agent instructions in files | The Inspector's query behind a drawn path, run on Relate on a click in a live workspace (on `main`, 156354a; built and tested). Stating or correcting a rule in your own words from the Memory view. Lessons, each with the check or session it was learned from. Memory shared across harnesses |
| **The Overseer** | Rule-based, no model: it says when a session was given a revision that an approved one has since replaced. It keeps a session on your plan: when the session stops with steps open, it drafts the next step with your practices and its questions, and with your permission for that session it sends the next step after each stop until every step is ticked (Keep going, seen live on 7 December). With a permission for the workspace, given once in Settings, it sent seven follow-ups by itself in the walkthrough's take of 7 December, and five in the rehearsal of 8 December, each "n of 5"; on 8 December the cap stopped Keep going at five, and the owner removed it that day: no limit on messages, and it asks you when a lot are needed (built and tested; live run next). Send, which sends it once, takes the same path and is covered by tests. Readers for Claude, Codex and Copilot usage, and a tested hand-over recommendation policy | Send once and Take back on the Overseer's card, and the permission for every workspace in Settings, seen in a live run (each covered by tests). The one-time send of the current rule, given by a person in a live run. The usage gauge live. Hand-over between harnesses live. A model-backed Overseer |

### Platforms

- **Windows:** the desktop app is built and verified on Windows today.
- **macOS:** the desktop app builds for macOS, for both Mac chips, cross-compiled on Windows (7 December, task M1).
  Its window's first run is next, on GitHub's Mac runner once the repository is public (task M2); there is no Mac
  here. The store queries and the app's own headless replay check (`--verify-replay`) passed on GitHub's macOS runner
  on 5 December and again on 7 December, and the README's `--read-only` lines passed there in bash on 7 December.
- **Linux:** the same queries and the app's headless replay check passed on GitHub's Linux runner on 5 and 7 December;
  the app's window there comes after the Mac.
- **The browser:** the explorer runs Relate's WebAssembly build in the page, with nothing to install. The page fills
  its store from data exported from the committed stores and checks its counts against theirs.

## The design, and how much of it is built

The finished design is in [`docs/design/`](design/): the application, the screens, Starchart (the visual language) and how
Relate is used. The architecture diagram for the README and the film draws the whole design in Starchart, the
product's visual notation for coding agents, in three states: **solid** for what works today, **dashed** for what is
built and tested, with its run where it matters next (on a Mac, with a live session, with a person's consent), and
**dashed and dim** for what is designed and comes next. That is the same rule the app uses for a rule's
revisions, where a dashed mark is an assumption or a proposal. For the film and the site the same picture is drawn in
Relate's colours, with Relate's smiling mark on each part Relate powers, as the whole design and as what works today,
lit. The pictures, the status table with the proof for each part, and where the data lives are in
[`architecture.md`](architecture.md).

## The timeline

| Date (2026) | What happened |
|---|---|
| 16 November | The build plan approved; the work delegated to coding agents |
| 17 November | Claude Code chosen as the first harness for the live loop |
| 18 November | The loop ran live with four Claude Code sessions, without the app's window. This is the public recording and the committed store |
| 30 November | The loop ran live in the desktop app, with the owner typing the sentence |
| 4 December | The plan reordered around what the jury sees |
| 5 December | The browser explorer; the build history of this repository as a graph; three public repositories read from Git |
| 6 December | The loop live in the app again, filmed; a second live session answering in its own words; the graph finds, with no phrase given, a file that a rule in Relate's own `AGENTS.md` still names; chat resume and the personal mind built; proposals, approvals and the event log joined to the graph; the query behind each drawn path shown in the app's Inspector and run on Relate on a click |
| 7 December | A live walkthrough in the app: a rule, a preference, a practice and a task item said once in the chat and kept in the owner's words; later sessions received the rule, the preference and the practice; each session's tool calls drawn as it worked; the personal preference and practice received in a second workspace; the Overseer kept a session on its plan with Keep going, pressed on the owner's standing instruction. Merged to `main` (06b4ee4 and the merges before it): the Overseer's standing permission in Settings, chat resume, continuing a task, the agent's words while it works, the run log, and the platform layer with the bundle for both Mac chips |
| 8 December | The walkthrough rehearsed as a fresh install: a new clone from GitHub, the app opened on a new project in about a minute, real Claude Code sessions. The four items approved in the owner's words, two kept as personal; the Overseer sent five follow-ups by itself and stopped when every step was ticked; the tests the agents wrote passed when run afterwards (16, then 20); a second project received the personal preference and practice, and there the cap stopped Keep going at five. A kept chat continued after the workspace was closed and opened again, with a real Claude Code session: it answered with a codeword it had been told only in its earlier turn ([review](reviews/2026-12-08-chat-resume-real.md)). Measured with and without: ten real Claude Code sessions on the same brief; with your four items in memory, 4 of 5 wrote unit tests and an integration test, without them 0 of 5 ([article](articles/tell-it-once-measured.md)). The fresh install recorded from an empty folder, in 3 minutes 6 seconds from the clone, the pinned Relate checked by its SHA-256 and a clean build to the app open on a new workspace, then the first session (4 minutes 41 seconds). Merged: the chat you can always talk to, and a session's Claude Code kept for 15 idle minutes. The architecture drawn again from its status rows, and in Relate's colours for the film and the site |
| This week | The film take on the build that ships; the tutorial and the install recording, cut; the bundles to download |
| After submission | Copilot and Codex live; a rule that changes twice, live; stating a rule in your own words; a browser version in which your own Claude plays the sessions; the app's first run on a Mac |

## The story we tell

When did you last tell your coding agent to **continue**? To apply **the practices you like**, again? To tell you
**where it is**? To work **the way you asked**? To show you **why** it decided that? Every day.

**With Constellate, you tell it once.** Every agent receives it, the Overseer keeps them on it, only with your
permission, and Relate shows who received what. In the film each of those questions is answered on screen by the
app at work, with a green check; a question we cannot answer on screen is not asked.
## How the README and the film use this page

1. The ambition, in one or two lines: the One Harness, shared memory at every level, the Overseer under your
   control.
2. What works today, shown working: the live loop, the ledger in Relate, the path back to the sentence, the
   questions asked of Git history.
3. Where it stands and what comes next: the table above, short, and the timeline.

Every claim in the README and the film is either shown working or labelled as next. Nothing is drawn that was not
observed.
