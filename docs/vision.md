# Constellate: where it is going, and where it stands today

When did you last tell your coding agent to **continue**? To apply **the practices you like**, again? To tell you
**where it is**? To work **the way you asked**? To show you **why** it decided that?

Every day.

**With Constellate, you tell it once.** Every agent receives it, the Overseer keeps them on it, only with your
permission, and Relate shows who received what. To see what works today, step by step, from installing it to the
Overseer at work: [Walk along with me](walkthrough/README.md).

## The ambition

Coding agents are many: Claude Code, Copilot, Codex, and the ones still to come. Each has its own harness, its
own memory and its own way of being told the rules. Constellate is meant to be the place where they meet.

<a href="images/architecture/architecture-constellate-3d-vision.png"><img src="images/architecture/architecture-constellate-3d-vision.png" alt="Where Constellate is going: You on top; The One Harness with Claude Code, Codex and Copilot; Starchart; The Overseer with budgets and hand-over; and below them Relate, with the shared mind across harnesses and your private mind"></a>

*Where Constellate is going: the whole design.*

### The One Harness

One harness to bring the harnesses together: one place that launches your coding agents, gives each of them the rules
that hold for the work, records what each one made, and watches over all of them, whatever harness runs them. A
harness that drives harnesses.

### Shared memory, at every level

What you teach one agent, every agent receives: not only rules, but your preferences, how you like to work (tests
first, integration tests, evaluations) and the lessons that held, each with where it came from. You say it in the
chat, as you would to a colleague; the agent proposes it as a rule or a preference, and it is kept once you approve
it. Rules and their history are kept in Relate graphs at each level: the session, the task, the workspace, you (a
personal mind that travels with you from one workspace to the next), and across harnesses. Every delivery is
recorded, so for any result you can ask which rule was behind it and where that rule came from.

### The Overseer, under your control

An Overseer that watches every session, notices when an agent holds a rule that has since changed, and makes good use
of your subscriptions, for example by proposing to hand unfinished work to another harness or account when one runs
out. It is powerful, and it is on a leash: it acts only with your permission.

<a href="images/app/overseer-follow-up-9dec.png"><img align="right" width="280" src="images/app/overseer-follow-up-9dec.png" alt="The Overseer's message in the Conversation, sent on your behalf under your workspace permission: You stopped with step 10 open. Are you done with the plan? Is the code simple, without repetition, one job per part (KISS, DRY, SRP)? Where are the unit and integration tests? Next: step 10. Then the practices and rules the session received, and Claude Code's answer"></a>

It keeps the work moving on your plan. You see the plan, step by step, with which session took each step and what it
made. When an agent stops, the Overseer looks at the plan and asks, in your words: "You stopped with steps 3 and 4
open. Are you done? Is it simple, without repetition, one job per part? Where are the unit and integration tests?"
Then it gives the next step, or tells it to go on in order. It asks; it does not grade the code. You can let it keep
going on its own until the plan is done, and take that back at any time.

*Right: the Overseer asking, on 9 December, on the build that ships.*

On the way there, some things do not change. Agents propose and you permit: no agent and no model approves a rule,
and a rule's words are the sentence you approved. One process writes the ledger, with fixed Cypher and parameters.
Only what was observed is drawn; the rest says "not reported". Relate is the only database. The full list is
[What never happens](architecture.md#what-never-happens).

<br clear="right">

## Where it stands today

<a href="images/architecture/architecture-constellate-3d-today.png"><img src="images/architecture/architecture-constellate-3d-today.png" alt="What works today: You, The One Harness with Claude Code ticked and 'Codex, Copilot next', Starchart, The Overseer with 'Budgets and hand-over next', and Relate's shared mind with 'Across harnesses next' and private mind"></a>

*What works today. Dashed tags are next.*

| Pillar | Today | Next |
|---|---|---|
| The One Harness | Drives Claude Code: starts sessions, gives each its rules over MCP, records what each made and the checks on it. A kept chat continues after a restart | Copilot and Codex live in the loop, after submission. Sub-agents and worktrees, already drawn, seen in a live run |
| Shared memory | Rules, preferences and practices said in the chat, kept in your words once you approve them, for a task, the workspace or you, in Relate | Stating or correcting a rule in your own words from the Memory view. Lessons. Memory across harnesses |
| The Overseer | Rule-based, no model. Notices a replaced rule, and keeps a session on its plan with your permission, given once in Settings | The usage gauge and hand-over between harnesses, live. Finer permissions. A model-backed Overseer |

Measured on 8 December: ten real Claude Code sessions on the same brief. With your four items in memory, 5 of 5 wrote
unit tests and 4 of 5 also an integration test; without them, 1 of 5 and 0 of 5 ([the article](articles/tell-it-once-measured.md)).

Live mode runs on Windows and, since 11 December, on a Mac. The app's window opened on GitHub's macOS and Linux runners
on 9 December, replaying the recorded run, and the downloads for both Mac chips and Linux are published; live mode on
Linux is next.
Each platform, check by check: [status.md](status.md#platforms). Every part above, with what proves it:
[architecture.md](architecture.md#what-is-built-today-and-what-comes-next).

## The timeline

| Date (2026) | What happened |
|---|---|
| 16 November | The build plan approved; the work delegated to coding agents |
| 17 November | Claude Code chosen as the first harness for the live loop |
| 18 November | The loop ran live with four Claude Code sessions, without the app's window: the public recording and the committed store |
| 30 November | The loop ran live in the desktop app, with the owner typing the sentence |
| 4 December | The plan reordered around what a first-time visitor sees and can run |
| 5 December | The browser explorer; this repository's build history as a graph; three public repositories read from Git |
| 6 December | The loop live in the app again, filmed; the graph finds a file that a rule in Relate's own `AGENTS.md` still names; chat resume and the personal mind built; the query behind each drawn path shown in the Inspector |
| 7 December | A live walkthrough in the app: four items said once in the chat and kept in the owner's words; later sessions received them, and a second workspace the personal ones; the Overseer kept a session on its plan with Keep going, pressed on the owner's standing instruction |
| 8 December | A fresh install from GitHub to live sessions; a kept chat continued after a restart ([review](reviews/2026-12-08-chat-resume-real.md)); the with-and-without measurement ([article](articles/tell-it-once-measured.md)); the Overseer's cap of five messages removed |
| This week | The film take on the build that ships; the tutorial and the install recording, cut; the bundles to download |
| After submission | Copilot and Codex live; a rule that changes twice, live; stating a rule in your own words; a browser version in which your own Claude plays the sessions; live mode on a Mac |
