# Constellate: where it is going, and where it stands today

6 December 2026. This is the ambition behind Constellate, the design it follows, and an honest account of what
works today. The README and the film take their framing from this page: they state the ambition once, then show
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
| **The One Harness** | Drives Claude Code: starts sessions with their roles and models, gives each its rules over MCP (`read_decision`, `list_decisions`, `read_evidence`, `propose_revision`), records what each one made and the checks that ran on it, ends a session, and can continue a kept chat after a restart (built, in review). On 6 December the whole loop ran live in the app with four Claude Code sessions ([log](reviews/2026-12-06-live-take.md)). Any agent that speaks MCP can read the same records through Relate's own MCP server ([agent kit](../demo/agent/)). A Copilot recorder exists; its replay is authored and labelled so | Each session's calls shown as it works. Copilot and Codex live in the loop, after submission |
| **Shared memory** | Session, task and workspace in one Relate ledger, with four scopes in the app's Memory view. Approved rules travel with the repository as Markdown files (`.mind/`). A personal mind, first version: a rule you approved can be kept in your own Relate store outside the workspace (built, in review). The same questions asked of plain Git history, for any repository that keeps agent instructions in files | A rule you keep in one workspace given to a session in another, marked as coming from your personal mind. Stating or correcting a rule in your own words from the Memory view. More than rules: each item marked as a rule, a preference, a practice or a lesson (with the check or session it was learned from), as the design's personal mind intends |
| **The Overseer** | Rule-based, no model: it says when a session was given a revision that an approved one has since replaced. It can send that session the current revision once, only with your permission (covered by tests; not yet given by a person in a live run). Readers for Claude, Codex and Copilot usage, and a tested hand-over recommendation policy | Your permission given in a live run. The usage gauge live. Hand-over between harnesses live. A model-backed Overseer |

### Platforms

- **Windows:** the desktop app is built and verified on Windows today.
- **macOS:** the desktop app builds for macOS, for both Mac chips, and has not yet run on a Mac: there is no Mac
  here. Its first run is on GitHub's Mac runner after the repository is public (task M2). The store queries and the
  replay check already pass on GitHub's macOS runner.
- **Linux:** the same queries and replay check pass on GitHub's Linux runner; the app's window has not been tried
  there.
- **The browser:** the explorer runs Relate's WebAssembly build in the page, with nothing to install.

## The design, and how much of it is built

The finished design is in [`docs/design/`](design/): the application, the screens, Starchart (the visual language) and how
Relate is used. The architecture diagram for the README and the film draws the whole design in Starchart, the
product's visual notation for coding agents, in three states: **solid** for what is built and verified, **dashed**
for what is built and not yet run where it matters (on a Mac, with a live session, with a person's consent), and
**dashed and dim** for what is designed and not yet built. That is the same rule the app uses for a rule's
revisions, where a dashed mark is an assumption or a proposal.
The picture, its status table with the proof for each part, and where the data lives are in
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
| 6 December | The loop live in the app again, filmed; a second live session answering in its own words; the graph finds, with no phrase given, a file that a rule in Relate's own `AGENTS.md` still names; chat resume and the personal mind built; proposals, approvals and the event log joined to the graph |
| This week | The query behind each path shown in the app; a rule that changes twice; each session's calls as it works; a rule shared across workspaces; the Overseer's permission given live |
| After submission | Copilot and Codex live; stating a rule in your own words; a browser version in which your own Claude plays the sessions; macOS |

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
