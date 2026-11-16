# Repository

15 November 2026 · Jose Luis Latorre

The name is Constellate, and the repository is `constellate`. It starts private. It has to be public when the entry is submitted, and it has to stay public until the winners are announced on 17 December. This tab holds the name check, the description, the starter folder, the README, and the prompts that start a coding agent.

## The name

Keep **Constellate**. It means to form into a cluster, as stars form a constellation, and that is what sessions, rules and files do on the canvas. It works as a command, `constellate init`. And every document, screen and namespace already uses it.

| Checked on 15 November | Result |
| --- | --- |
| The best-known product of that name | ITHAKA's text-analysis platform Constellate. It was sunset on 1 July 2025 |
| Other products | A cloud product for managing legal entities is called Constellate. It is in another field |
| GitHub | 141 repositories have constellate in their name. None is a tool for agents. The largest is ITHAKA's archived notebooks, with 190 stars |
| NuGet | The ids Constellate, Constellate.Core and Constellate.App are free, and a search for constellate returns nothing |
| npm | The name constellate is taken, by a package last changed in 2022. That does not matter for a .NET app |
| A GitHub organisation | The account name constellate is taken, by a user with no repositories. The repository lives under your own account |

One caution. The picture of a constellation is common around agent tools. Constellagent is a desktop app that runs agents side by side in worktrees, with 217 stars. Several small orchestrators are called Constellation, and one is called Constella. None is called Constellate, and none records who was told what. So the description says what this one does in its first line.

| Alternative | For | Against |
| --- | --- | --- |
| Nightchart | Free everywhere I looked. It is already the name of the visual style | It names the look and not the product |
| Orrery | Free on NuGet. It was the name of an early view | Hard to spell, and it says nothing about memory |
| Asterism | A pattern of stars that people draw | The NuGet id is taken, and 265 repositories use the name |
| AgentMind | It fits AgentEval and AgentMemory | 60 repositories use it, several of them memory tools for agents |

Not checked: trademarks and domain names.

## The repository

|  |  |
| --- | --- |
| Name | `constellate` |
| Description | A shared mind for coding agents, and a visual language to read it. Every result traces back to your words. Built on Relate by Neo4j. |
| Topics | `relate`, which the hackathon requires, and `relate-neo4j-hackathon`, which it recommends. Then neo4j, graph-database, ai-agents, coding-agents, agent-memory, provenance, github-copilot, claude-code, codex, mcp, dotnet, avalonia |
| Visibility | Private now. Public by the submission on 10 December, and public until 17 December |
| Licence | Your choice. The hackathon requires none and suggests an open-source licence such as MIT or Apache-2.0. Every dependency is under one of those two. MIT is what AgentEval and the core of AgentMemory use. Apache-2.0 adds an express patent licence |
| One line for Devpost | Constellate records which rule each coding agent was given, and draws the path from any result back to the sentence you typed. |

The hackathon asks five things of the repository. It must be public, and it must carry the GitHub topic `relate`. The topic `relate-neo4j-hackathon` is recommended as well. It must be started on or after 11 November 2026, which it is. Its README follows the hackathon's template: the name and a one-line pitch, the use case, how it uses Relate, setup and run, and where the data lives. And it holds a persistent Relate store that judges can open, or the demo shows one.

## The starter folder

`C:\cowork\Relate\repo-starter` holds everything for the first commit. Copy its contents to the root of the new repository and commit them.

| Path | What it is |
| --- | --- |
| `README.md` | The front page. It is described below |
| `AGENTS.md`, `CLAUDE.md` | The standing rules for every coding agent. Copilot and Codex read `AGENTS.md`. Claude Code reads `CLAUDE.md`, which imports it |
| `docs/agent-kickoff.md` | The prompts that start the build |
| `docs/reuse.md` | What the build takes from earlier work, file by file. The hackathon asks for reused code to be disclosed |
| `docs/design/` | The twelve tabs of this document as Markdown, with short file names |
| `docs/mockups/`, `docs/figures/` | The 28 screens and the diagrams |
| `docs/images/` | The logo, the animated loop, the marks and the how-it-works figure |
| `lab/` | The checks that were run, with the commands for Windows |
| `.gitignore` | .NET, and the working store |
| `references.local.md` | Where your earlier projects are on this machine, and what the agent may read in each. Git ignores it |

Everything in the folder becomes public with the repository. `docs/design/comparison.md` reviews the second proposal, which is not in the repository. Keep that file or remove it before the repository goes public.

## The README

It is built to be read in a minute, mostly through pictures.

| Part | What it shows |
| --- | --- |
| The top | A small logo, the name, one line, and the animated loop |
| The use case | Three sentences, and the relationships that matter |
| What it does | Four lines in a table |
| A visual language | The three rules of placement, and the marks |
| One loop, on screen | Five steps and six screens, with two or three sentences each |
| How it uses Relate | What the graph models, the two queries, and each storage mode with its reason. The hackathon's template asks for this part |
| Where the data lives | The path of each store, and the one a judge opens |
| How it works | One figure and four lines |
| Setup and run | What runs today, and what the first runnable thing will be |
| How we build it | The tracks and the four fixed dates |
| Status | What is done, what was run, and what does not exist yet |
| Reuse and tools | Which Relate capabilities are used, what is reused, what is third-party, and which AI tools were used. The rules ask for this part too |

![The Constellate logo: a check, a file, a session, a rule and your words, joined by a white line on an arc that reads as a C](../images/logo.png)

The logo is the product's path in five marks: a check, a file, a session, a rule and your words. Set on an arc, they read as a C.

![The animated loop: Workspace now on the checkpoint story, from the first assumption to the white path from a passed check back to your sentence](../images/constellate-loop.gif)

The animated loop has 19 frames and runs for 25 seconds, without sound. It is drawn by the same code as the mock-ups, and every frame carries the words "design preview".

Its last frame, for copies of this page that cannot play it:

![The last frame of the animated loop: four chats on a trail, the rule you stated above them, a passed check below chat 4, and the white path from the check to the file, the chat, the packet, the rule and your sentence](../images/constellate-loop-last-frame.png)

![Fourteen marks of the visual language, each with its name and one line: sessions, rules, deliveries, files, checks, your words, the path, the gauge and the heart](../images/marks.png)

![How it works: three harnesses, one desktop process with recorders, a mind host and an observatory, relate serve beside it, the working store, the shared mind and a snapshot](../images/how-it-works.png)

Every picture in the README is a drawing of the design. The README says so under the animation and again in its last line. Replace the animation with a recording of the running app on 27 November, and remove the last line when no drawing is left.

## For the coding agent

The agent starts from two files.

- `AGENTS.md` is the standing brief. It names what to read and in what order, the loop, thirteen rules, the use of the reference projects, the layout of the solution and the words of the design.
- `docs/agent-kickoff.md` has the prompts, each written to be pasted whole.

| Prompt | When | What it does |
| --- | --- | --- |
| 1. Day one | Monday 16 November | Runs the two checks on Windows, creates the solution, drafts four contracts, writes the fifth, which is the story as events, writes four briefs, and stops for your approval |
| 2. Contracts approved | Tuesday 17 November | Creates one worktree for each track |
| 3. The tracks | From Tuesday 17 November | One prompt for each of A, B, D and E, and one for the half-day check of the Agent Host. They run side by side |
| 4. The end of each day | Every day | Merges what is green, replays the story on the main branch, brings the README up to date, and reports what is at risk |

### The reference projects

Prompt 1 also sends the agent to your earlier projects on this machine. AgentMemory shows the store layer, the tools over MCP and the hook templates for the three harnesses. DemoBrain shows the canvas: a renderer kept apart from Avalonia, one custom control, and recorded sessions that replay. AgentEval shows the behaviour checks. `references.local.md` in the starter folder holds their paths and the files to read for each job. Git ignores that file, because the paths belong to one machine.

The agent reads there and writes nothing. It copies no file. If it wants one as it is, it names the file and waits for you. That matters most for DemoBrain, which is not public. Whatever is taken goes into `docs/reuse.md`, the disclosure that the hackathon asks for.

Prompt 1 in full:

```
You are starting the build of Constellate. Read AGENTS.md first and follow it for the whole session.

Then read, in this order:
1. docs/design/build-plan.md         the loop, the five contracts, the eight tracks, the four fixed dates
2. docs/design/using-relate.md       how .NET reaches Relate, schema v1, the three queries, IMindStore
3. docs/design/application.md        the sections "How harnesses are really used" and "Stores and folders"
4. lab/09-agentmemory-on-relate/README.md    the checks that already ran on Linux, and the commands for Windows
5. references.local.md               my earlier projects on this machine: where they are, and what to read in each

THE REFERENCE PROJECTS ARE FOR READING ONLY.
AgentMemory, DemoBrain and AgentEval are on this machine, and each has solved a part of what Constellate needs.
Read them to see how it was done. Then write Constellate's code fresh, with the names of the design.
The rules are in AGENTS.md under "Reference projects". In short: write nothing in those folders, build and run
nothing there, refer to no path in them from a project file, and copy no file. If you think a file should be taken
as it is, name it under "Taken" in your report and wait for me. Where a reference project and the design differ,
the design wins. If references.local.md is missing, say so and go on without it.

Today has five jobs. Do them in this order, and stop after the fifth.

JOB 1. THE TWO CHECKS ON THIS MACHINE.
Run the commands under "On Windows" in lab/09-agentmemory-on-relate/README.md. They download Relate 1.0.1 for
Windows, load the story, run the Neo4j driver test with driver 6.3.0, and run the AgentMemory test.
Verify the download against SHA256SUMS from the same release before you run it.
Report the full output of each command. Expected: six numbered lines from the driver test, and
"13 step(s) passed, 0 failed" from the AgentMemory test.
If either fails, stop here and report. Do not work around it. The result decides whether the store is reached
over Bolt or through Relate's C library.

JOB 2. THE SOLUTION.
Create the solution with the layout in AGENTS.md: one project for each folder under src, one test project for each,
and the folders fixture/CheckpointLab, demo, tools/relate and docs/tracks.
Add Directory.Build.props with nullable on and warnings as errors.
Add a GitHub Actions workflow that builds and tests on Windows, macOS and Linux.
Every project builds, and every test project has one passing test. Nothing more.
Leave a LICENSE file at the root as it is. If there is none, list that under Open.
Read first: how AgentMemory sets up its solution, its build properties, its SDK pin and its workflow.

JOB 3. FOUR OF THE FIVE CONTRACTS, AS DRAFTS.
Write them in src/Constellate.Contracts. Take every name from the design, and invent none.
- SceneEvent.cs      the record and the SceneKind enum, as in the build plan
- Ledger.md          the labels, relationships, keys and constraints of schema v1, as in using-relate.md
- schema.cypher      the constraints, and a node that carries the schema version
- IMindStore.cs      the six operations, as in using-relate.md, with the small types they need
- Tools.md           read_decision, list_decisions, read_evidence, propose_revision, POST /checks, POST /events:
                     arguments, results, side effects and errors. Include the rule for proposals: on a key with no
                     rule yet a proposal stands as an assumption, and on a key with a rule it waits on the user
Copy lab/09-agentmemory-on-relate/seed.cypher to demo/seed.cypher. It belongs to the ledger.
Mark every point where the design leaves a choice open with "OPEN:" and one sentence. Do not settle these yourself.
Read first: AgentMemory's store layer for IMindStore and schema.cypher, its MCP tools and its coding contract for
Tools.md, and DemoBrain's events and trace format for SceneEvent. references.local.md names the files.

JOB 4. THE FIFTH CONTRACT: THE STORY AS EVENTS.
Write demo/checkpoint-story.events.jsonl: the checkpoint story as SceneEvent lines, one JSON object on each line,
with the ids and the times of the seed. Loading this file into an empty store must give the graph of seed.cypher:
23 nodes and 32 relationships. Write the test that will prove it, and leave it skipped until track A exists.
Read first: how DemoBrain saves a session as lines of JSON and plays it again.

JOB 5. THE FOUR BRIEFS.
Write docs/tracks/A-store.md, B-mind-host.md, D-app.md and E-fixture-and-checks.md. Each names the goal, the folder
the track owns, the contracts it codes against, the tests that mean done, and the folders it must leave alone.
Take "done" from the table of tracks in the build plan.
End each brief with "Read before you start": the files of the reference projects that the track should read, taken
from references.local.md, with one line on what to learn from each.

THEN STOP AND REPORT.
- Done: what you created
- Ran: each command, and what it printed
- Not run: anything you could not run, and why
- Taken: any file you propose to take from a reference project as it is. I expect none today
- Open: every "OPEN:" from the contracts, as a list of questions for me
Wait for my approval of the contracts. Start no track before it.
```

## Not done

- The repository is not created. You create it.
- No licence is chosen. Choose one before the repository goes public.
- Nothing in the starter folder has been run. It holds documents, pictures and the lab files.
- The animation is a drawing. No frame of it comes from running code.
- The README has no commands for the app under "Setup and run", because there is no app yet.
- The store that judges open does not exist yet. It comes with the replay.

Sources for the name check, read on 15 November 2026: ITHAKA Labs on [Constellate](https://labs.ithaka.org/project/text-mining/); the [Capterra listing](https://www.capterra.com/p/10034630/Constellate/alternatives/) of the entity-management product; [Constellagent](https://github.com/owengretzinger/constellagent) on GitHub; the GitHub search API, the NuGet package index and the npm registry. For the licence: sections 3 and 8 of the hackathon's rules, and the licence that each package declares on NuGet.
