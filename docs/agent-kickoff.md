# Kickoff: the prompts that start the build

This file holds the prompts for the coding agent. The design is in `docs/design`, and the standing rules are in
`AGENTS.md` at the root. Start with prompt 1, in a session opened at the root of this repository.

| Prompt | When | Sessions |
|---|---|---|
| 1. Day one | Monday 16 November | One |
| 2. Contracts approved | Tuesday 17 November | One, to set up the worktrees |
| 3. Tracks A, B, D and E, and the spike in C | From Tuesday 17 November | One for each track, side by side |
| 4. The end of each day | Every day | One, on the main branch |

Each prompt is written to be pasted whole.

The agent also reads some earlier projects that are outside this repository. `references.local.md` at the root
lists them. It is not committed. If the harness asks whether it may read those folders, allow reading and nothing
else.

## 1. Day one

```text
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

## 2. Contracts approved

```text
The contracts in src/Constellate.Contracts, and the recorded story and the seed in demo/, are approved as they
stand on main. From now on they are mine: propose a change, and never make one.

Set up the parallel work.
1. Create one branch and one worktree for each of the four tracks that start today:
   git worktree add -b track/store ../constellate-store
   git worktree add -b track/mind-host ../constellate-mind
   git worktree add -b track/app ../constellate-app
   git worktree add -b track/fixture ../constellate-lab
2. Create ../constellate-ahp on a new branch spike/agent-host for the Agent Host check.
3. Copy references.local.md from this folder into the root of each worktree. Git ignores that file, so a worktree
   does not get it by itself.
4. In each worktree, confirm that the solution builds and that its tests pass.
5. Print the list of worktrees with the brief each one follows.

Change no code in this session.
```

## 3. The tracks

Open one session in each worktree and paste its prompt. The four tracks share the contracts and nothing else, so they
run side by side. Keep one harness in reserve: three sessions at once use allowance fast.

### Track A, the store

```text
You work on track A in this worktree. Read AGENTS.md, then docs/tracks/A-store.md, then docs/design/using-relate.md.
You own src/Constellate.Store.Relate and its test project. Leave every other folder alone.
Before you write code, read what references.local.md lists for track A: how AgentMemory wraps the Neo4j driver,
sets up a schema and runs its migrations. Read only. That code is written for a Neo4j server: what Relate accepts
is in lab/09-agentmemory-on-relate and in docs/design/using-relate.md.

Build, in this order:
1. Start and stop `relate serve` as a child process: a free port, a fresh password in RELATE_AUTH, bound to this
   machine only. Wait for the line that says Bolt is listening. On exit, stop the child. If the store is locked,
   say which process holds it, and remove nothing.
2. Connect with the Neo4j driver for .NET, apply schema.cypher, and check the schema version.
3. Implement IMindStore. Every write is one managed transaction, and every value travels as a parameter.
4. FindStaleAsync and TraceAsync are the two headline queries. Take them from lab/09-agentmemory-on-relate.
5. Load demo/checkpoint-story.events.jsonl into an empty store.
6. At approval, write the approved revision, the one it replaces and the user's words into .mind/ with the
   Markdown format, through one short `relate query` run.

Done when the tests pass against a real Relate binary, the loaded story has 23 nodes and 32 relationships, and
FindStaleAsync("import.checkpoint") returns exactly chat-1 with ImportBatch.cs@1 and its failed check.
Report what ran, with its output, and what did not.
```

### Track B, the mind host

```text
You work on track B in this worktree. Read AGENTS.md, then docs/tracks/B-mind-host.md, then the section "The tools"
in docs/design/build-plan.md.
You own src/Constellate.Mind, src/Constellate.Mind.Host and their test projects. Leave every other folder alone.
Before you write code, read what references.local.md lists for track B: AgentMemory's tools over MCP, its coding
service and its coding contract. Read only.

Do not wait for track A. Code against IMindStore with a store in memory that you keep in your own test project.

Build, in this order:
1. Constellate.Mind: the rules, with no input or output. Packets, deliveries, propose, approve.
   An agent proposes with evidence. Only the user's recorded sentence approves.
   An assumption never replaces a rule that the user stated.
2. Constellate.Mind.Host: the tools over MCP and over HTTP on this machine, as Tools.md defines them.
   read_decision returns the head revision in a packet and records the delivery as "tool returned".
3. The three calls in the shape of AgentMemory's AM-CODING/1 contract: profile, recall, remember.
4. A scripted client, as a test, that walks steps 1 to 8 of the loop with no harness and no window.

Done when that scripted client passes on the store in memory. When track A is merged, run it on the real store.
Report what ran, with its output, and what did not.
```

### Track D, the app

```text
You work on track D in this worktree. Read AGENTS.md, then docs/tracks/D-app.md, then docs/design/application.md,
docs/design/screens.md and docs/design/agentic-workspace-visual-language.md. Look at the pictures in docs/mockups:
numbers 19, 20 and 21 are the three states of the first view.
You own src/Constellate.App and its test project. Leave every other folder alone.
Before you write code, read what references.local.md lists for track D: how DemoBrain keeps its renderer apart
from Avalonia, hosts it in one custom control, plays a recorded session again and tests the window with no person.
Read only, and copy no file.

Do not wait for any other track. Read demo/checkpoint-story.events.jsonl and draw from it.

Build, in this order:
1. The frame: the scope bar, the view rail, the stage, the side panel with its three tabs, the time strip,
   the attention lane and the composer. Use the Night chart tokens from the Application document.
2. Workspace now for one task: sessions on a trail in time order, the rules above them, files and checks below
   them, each delivery as a line with its packet id.
3. The three states, driven by the scrubber on the time strip: a proposal that waits, the impact of a new rule,
   and the white path from a check back to the user's words.
4. Replay: the story plays from the file with no key and no harness.

Marks, colours and sizes come from the documents. Where they do not say, ask. Do not invent a mark.
Done when each of the three states matches its mock-up, checked by eye, on the recorded story.
Report with one screenshot of each state, and say plainly that they come from the running app.
```

### Track E, the fixture and the checks

```text
You work on track E in this worktree. Read AGENTS.md, then docs/tracks/E-fixture-and-checks.md.
You own fixture/CheckpointLab, src/Constellate.Checks and their test projects. Leave every other folder alone.
Before you write code, read what references.local.md lists for track E: Codex's brief for the checkpoint story.
Read only. AgentEval's assertions are for week 2.

Build, in this order:
1. The importer: it reads 24 rows and writes them to a store, with a cursor that says how far it got.
   Revision 1 is its fault: it saves the cursor, then writes the row.
2. The exporter: it writes a summary of the imported rows. It is the control, and the fault does not touch it.
3. The recovery test: stop the importer at row 17, before its commit, and start it again.
   Under revision 1, 23 of 24 rows arrive and row 17 is missing. Under revision 2, all 24 arrive once.
4. The check recorder: post each result to the mind host with the path, the commit and the digest of the file
   version it ran against.

Done when the test fails on revision 1 and passes on revision 2, and both results are posted.
Behaviour checks with AgentEval come in week 2. Do not start them now.
Report what ran, with its output, and what did not.
```

### The spike in track C, half a day

```text
You work on the Agent Host check in this worktree. You have half a day. The answer is a yes or a no.
Read the section on the Agent Host Protocol in docs/design/t3-code-and-vs-code-agents.md first.
references.local.md says where the source of VS Code is on this machine, with the folder of the Agent Host. Read only.

Question: from a C# console program on this machine, can we connect to the Agent Host of the running VS Code
with the package Microsoft.VisualStudioCode.AgentHostProtocol 1.1.0, list its sessions, and receive the turns of
one GitHub Copilot chat as they happen?

Write the smallest program that tries. Report:
- Yes or no
- What you connected to, and how you found it
- The events you received for one chat, as they arrived
- What you could not see: for example the user's own text, tool calls, or the moment a chat stops
If the answer is no, or half a day has passed, stop. The recorder then uses hooks, which are built either way.
```

## 4. The end of each day

```text
Close the day on the main branch.
1. Merge each track branch that is green. Do not merge a red one.
2. Run every test, and run the replay of demo/checkpoint-story.events.jsonl.
3. The day closes only if the recorded story still replays on main. If it does not, say which merge broke it,
   and back that merge out.
4. Bring README.md up to date with main: "Setup and run", "Where the data lives" and "Status". A person who has
   never seen the project must reach a first result from the README alone. Change no other part of it.
5. Report in five lines for each track: done, ran, not run, blocked on, and tomorrow.
6. List anything that is at risk for the next fixed date, with what you would cut first. The order of cuts is in
   docs/design/build-plan.md. Propose a cut. Do not make it.
```

## The four fixed dates

| Date | What must be true | If it is not |
|---|---|---|
| Fri 20 November | With no harness attached, the recorded story fills the store, the app shows the three states of Workspace now, and both headline queries return the expected rows | Cut from the top of the list in the build plan |
| Fri 27 November | Four real Copilot chats walk steps 1 to 8 on this machine, and the run is saved as a recording | The entry becomes the fallback, Relate Lens: the same store, queries and views, driven by the recording |
| Fri 4 December | Nothing new starts after this day | |
| Thu 10 December | Submitted | |

## After each gate

Tracks C, F, G and H start in weeks 2 and 3. Their briefs are written when the gate before them is passed, so that
they rest on what was built and not on a guess. Paste this on the main branch.

```text
The gate of this week is passed. Read the week-by-week plan and the table of tracks in docs/design/build-plan.md.
For each track that starts next week, write its brief in docs/tracks/, in the form of the briefs that are there:
the goal, the folder it owns, the contracts it codes against, the tests that mean done, the folders it must leave
alone, and "Read before you start" from references.local.md. Then write the prompt that starts its session, in the form of the track prompts in docs/agent-kickoff.md,
and add it to that file under "The tracks".
Change no code. Stop when the briefs and the prompts are written, and list what you were unsure about.
```

## What the agent must not build yet

- The overseer beyond its hand-over proposal, the personal mind, a telemetry receiver, T3 import, a tablet or headset view.
- Sub-agents, worktree bands, a second harness, hearts and the hand-over before 27 November.
- The memory layer before the loop works.
- Anything that needs a second database.
