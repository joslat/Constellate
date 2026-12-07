# Build plan

15 November 2026 · Jose Luis Latorre

This tab is the plan for the build, from Monday 16 November to the submission on Thursday 10 December. It replaces the layer list that the Proposal tab carried until 15 November. The dates of the gates have not moved.

## The plan in short

**17 November execution amendment:** the user confirmed that GitHub Actions minutes are
exhausted for the month and directed using standard models in Claude Code and Codex. Follow
the [reviewed CLI package](../tracks/C-standard-cli-qualification.md) and current execution
tracker: qualify both with small Mind reads, complete the first live story on Claude Code,
and keep full other-harness attachment in the later ordered phase. Local/native checks can
replace hosted runner execution. The loop, platform requirements and fixed dates are unchanged.
The original Copilot-first schedule below is historical where that amendment supersedes it.

- **One loop first.** A rule is assumed, a check fails, an agent proposes a change, you approve it in your own words, a fresh chat reads the new rule, the check passes, and the path back to your words is on screen. Everything else waits until this works on one harness, GitHub Copilot.
- **Contracts first, then eight tracks, most of them side by side.** The tracks share five small contracts and nothing else, so each can be built in its own worktree by its own agent session.
- **Four fixed dates.** Friday 20 November: the loop runs from recorded events. Friday 27 November: the loop runs live on one harness, or the fallback entry is chosen. Friday 4 December: freeze. Thursday 10 December: submit, a day before the deadline.
- **At a gate, cut work. Never move the gate.**

![The build as eight tracks over four weeks: contracts on the first two days, then store, mind host, recorder, app, fixture and checks side by side, with gates on 20 November, 27 November, 4 December and 10 December](../figures/build-tracks.png)

## What "the loop" is

The loop is the demo, and it is also the test that the whole product works. It uses the checkpoint story: an importer of 24 rows that loses a row when it is stopped at the wrong moment.

| Step | What happens | What it proves |
| --- | --- | --- |
| 1 | Chat 1, the Implementer, reads `import.checkpoint` and receives revision 1, an assumption. It writes `ImportBatch.cs` | A delivery is recorded: who received what, and when |
| 2 | Chat 2, the Exporter, reads `summary.format` and writes `SummaryExport.cs` | The control: a session the change will not touch |
| 3 | The recovery check stops the importer at row 17. 23 of 24 rows arrive | A check is tied to the file it ran against |
| 4 | Chat 3, the Reviewer, reads the rule and the failed check, and proposes revision 2 | An agent can propose with evidence, and cannot decide |
| 5 | You answer in the composer: "The importer must save each row and its checkpoint together." | Your sentence is kept as typed and becomes the rule |
| 6 | Constellate shows that chat 1 worked from revision 1 and that its file fails | One query finds what was made under the old rule |
| 7 | Chat 4, a fresh Implementer, starts with the task id only. It reads revision 2 and fixes the importer | A fresh chat picks the rule up without being told |
| 8 | The check passes with 24 of 24. Clicking it lights the path back to your sentence | Provenance from a result to your words |

After the loop, four additions arrive in a fixed order, because that is the order in which people really work.

1. Successive sessions in one harness. This is the loop itself.
2. Sub-agents and workflow runs inside a session.
3. Parallel sessions in worktrees.
4. A second harness, as proof that the mind is not tied to one of them.

## Contracts: Monday and Tuesday

Nothing parallel starts before these five are written down and approved by you. After that an agent may read them and may not change them.

| Contract | What it fixes | Where it lives |
| --- | --- | --- |
| The event | One shape for everything a recorder observes | `Constellate.Contracts/SceneEvent.cs` |
| The ledger | Labels, relationships, keys and constraints of schema v1 | `Constellate.Contracts/Ledger.md` and `seed.cypher` |
| The store | The six operations the rest of the app may call | `Constellate.Contracts/IMindStore.cs` |
| The tools | What an agent can ask the mind, and the answers | `Constellate.Contracts/Tools.md` |
| The fixture | The checkpoint story as a file of recorded events | `demo/checkpoint-story.events.jsonl` |

### The event

```csharp
public sealed record SceneEvent(
    long Seq,                 // strictly increasing for a workspace: the replay order
    DateTimeOffset At,
    string Workspace,
    string? Session,          // null for events about the workspace itself
    HarnessId Harness,
    SceneKind Kind,
    Observed How,             // Observed by a hook or a host, Reported by the agent, Inferred by Constellate
    JsonElement Payload);

public enum SceneKind
{
    SessionStarted, SessionEnded, SessionContinued,      // Continued: a hand-over
    TurnStarted, TurnEnded,                              // carries your text and the agent's reply
    ToolCalled, ToolReturned,
    InputNeeded, InputAnswered,                          // a gate: a permission or a question
    FileWritten,                                         // path, commit, digest
    CheckRecorded,
    RunStarted, RunMemberStarted, RunMemberEnded, RunEnded,   // sub-agents and workflow runs
    SettingsChanged, UsageRead
}
```

Every recorder produces these and nothing else. The store, the app and the replay consume these and nothing else. A recorded session is a file of them, one JSON object on each line.

### The tools

| Tool | Called by | Returns | Side effect |
| --- | --- | --- | --- |
| `read_decision(key)` | An agent | The head revision, in a packet with an id | Records the delivery, with the basis "tool returned" |
| `list_decisions(task)` | An agent | The keys in scope for the task, each with its kind, scope, state, basis and head revision id, and no words: the words come only from `read_decision` | None |
| `read_evidence(check)` | An agent | The check, the file it ran against and its result | None |
| `propose_revision(key, text, evidence)` | An agent | The proposal's id, and the state "proposed" | Opens a gate for you. A rule that exists does not change. On a key with no rule yet, the proposal stands as an assumption |
| `POST /checks` | The test runner | A receipt | Records a check against a file version |
| `POST /events` | A recorder or a hook | A receipt | Appends one event |

An agent has no tool that approves. Approval happens in Constellate's composer, which is where your sentence is recorded.

The same host also answers `profile`, `recall` and `remember` in the shape of AgentMemory's AM-CODING/1 contract, so that AgentMemory's hook helper can be tried against it.

## Eight tracks

Each track owns one folder, codes against the contracts, and is done when its own tests pass. That is what makes them safe to run side by side.

| Track | Owns | Builds | Done when |
| --- | --- | --- | --- |
| A. Store | `Constellate.Store.Relate` | Starts and stops `relate serve`, applies the schema, implements the six store operations and the three queries, loads a recorded session, writes `.mind/` at approval | Its tests pass against a real Relate binary, and `stale.cypher` returns chat 1 through the interface |
| B. Mind host | `Constellate.Mind`, `Constellate.Mind.Host` | The tools over MCP and HTTP, packets, deliveries, the propose and approve flow, the three AgentMemory-shaped calls | A scripted client walks steps 1 to 8 against it with no harness and no window |
| C. Recorder | `Constellate.Recorder.Ahp`, `Constellate.Recorder.Hooks` | The Agent Host client for sessions in VS Code, the hook path as the floor, the Git watcher for files | A real Copilot chat appears as events within a second, and its tool calls and its stops are in the file |
| D. App | `Constellate.App` | The frame, then Workspace now, Timeline, Memory and Presence, each first on recorded events | Each view matches its mock-up on the recorded story, checked by eye against the Screens tab |
| E. Fixture and checks | `fixture/CheckpointLab`, `Constellate.Checks` | The importer with its fault, the exporter, the recovery tests, the behaviour checks with AgentEval, the check recorder | The tests fail on revision 1 and pass on revision 2, and both results reach the store |
| F. Budget and hand-over | `Constellate.Budget` | One reader for each harness, the gauge, the hearts, the hand-over sheet | The Copilot gauge matches what Copilot itself shows, and a hand-over starts a session that reads the mind |
| G. Memory layer | `Constellate.Memory` | AgentMemory on the same store: turns indexed, recall behind "ask the mind" | A question typed in the search box returns the turn where you stated the rule |
| H. Demo and submission | `demo/`, the README, the video | The replay that needs no keys, the snapshot store that judges open, the builds, the video, the Devpost text | A person who has never seen it runs the replay from one command |

### What can run side by side

| From | Side by side | Waits for |
| --- | --- | --- |
| Tuesday 17 November | A, B, D and E, plus the Agent Host spike in C | The contracts |
| Monday 23 November | C live, B on real sessions, D's second and third view, E's behaviour checks, F's first reader | Gate 1 |
| Monday 30 November | Sub-agents, worktrees, the second harness, the hearts and the hand-over, G | Gate 2 |
| Monday 7 December | Builds, the replay kit and the video | The freeze |

Three things make this work in practice.

- **B does not wait for A.** The host is written against the store interface with a store in memory. The real store replaces it on Thursday.
- **D does not wait for anyone.** The app reads the recorded story from day one, so every view is built and judged before a single harness is attached.
- **C's risk is taken first.** The Agent Host spike runs in the first two days, in a box of half a day, with a yes or no by Thursday 19 November.

### Running the tracks as agent sessions

The build is itself the kind of work Constellate is for: one repository, several sessions, some at the same time.

- **One worktree for each track.** `git worktree add -b track/store ../constellate-store`, and the same for the others.
- **One brief for each track**, in `docs/tracks/`. It names the goal, the folder the session owns, the contracts it codes against, the tests that mean done, and the folders it must leave alone.
- **The contracts folder is yours.** An agent that needs a contract changed proposes it. This is the product's own rule, applied to its own build.
- **One merge a day.** At the end of each day the tracks merge, and the day closes when the recorded story still replays on the main branch.
- **Keep one harness in reserve.** Three sessions at once use allowance fast. This is also the first real use of the budget gauge.
- **From week 2, Constellate watches its own repository.** Its `.mind/` holds the decisions of its own build.

## Week by week

### Week 1, 16 to 20 November: the loop from recorded events

| Day | You | Running beside you |
| --- | --- | --- |
| Mon 16 | The two checks on Windows, about 20 minutes. Create the public repository with the list of reused packages. Write the contracts | The Agent Host spike begins |
| Tue 17 | Approve the contracts. Write the four briefs. Check that a Copilot chat in VS Code calls `read_decision` on a stub | A, B, D and E start |
| Wed 18 | Review and merge. Record the checkpoint story as events by hand | A: schema and store. B: tools on the memory store. D: frame. E: importer and tests |
| Thu 19 | Decide on the Agent Host: yes or no. Try AgentMemory's hook helper against the stub | A: queries and replay loader. B: on the real store. D: Workspace now |
| Fri 20 | **Gate 1** |  |

**Gate 1, the loop from recorded events.** With no harness attached, the recorded story fills the store. The app shows the three states of Workspace now from the Screens tab. The two headline queries return the expected rows through the store interface. The recovery tests fail on revision 1 and pass on revision 2.

### Week 2, 23 to 27 November: the loop live on GitHub Copilot

| Track | This week |
| --- | --- |
| C | Live sessions from VS Code through the Agent Host, or through hooks if Thursday said no. Your turns, tool calls, stops and file writes arrive as events |
| B | Real chats call the tools. A proposal opens a gate. Your answer in the composer approves it |
| D | Timeline and Memory. The Inspector, the attention lane, and the composer answering a proposal |
| E | Behaviour checks with AgentEval: the session read the rule before it edited, and it left the exporter alone |
| F | The Copilot reader and the gauge in the scope bar |
| H | Record the first complete live run as events on the day it works |

**Gate 2, Friday 27 November: the loop live.** Four real Copilot chats walk steps 1 to 8 on your machine, and the run is saved as a recording. If this does not hold by Friday evening, the entry becomes the fallback, Relate Lens: the same store, the same three queries and the same views, driven by the recording, with the live recorder left out.

### Week 3, 30 November to 4 December: more than one worker

In this order, and each one only when the one before it works.

| Order | Addition | Smallest version that counts |
| --- | --- | --- |
| 1 | Sub-agents and workflow runs | A run appears as a tray under its session, from Claude Code's sub-agent hooks or from a Copilot fleet |
| 2 | Parallel sessions in worktrees | Two bands. A session that still works from a replaced rule is marked, and the new rule reaches it at its next stop |
| 3 | A second harness | Claude Code attached at the tools and lifecycle levels. One session reads a rule that was stated in a Copilot chat. Codex follows at the tools level, with its budget reader |
| 4 | Budget for every harness, and the hand-over | Gauges for Claude Code and Codex, hearts, and a hand-over that you start from the sheet |
| 5 | The memory layer | "Ask the mind" answered by AgentMemory on the same store |
| 6 | Presence | The harness cards and the list of workspaces |

**Freeze, Friday 4 December.** After this day nothing new is started. A fresh recording of the full story is made on the frozen build.

### Week 4, 7 to 10 December: make it runnable by someone else

| Day | Work |
| --- | --- |
| Mon 7 | Self-contained builds for Windows, macOS and Linux, each with its pinned Relate binary. The replay that needs no key and no harness. The snapshot store, one file in demo/, made with relate clone |
| Tue 8 | A run on a machine that has never seen the project. The video, recorded from the replay so that every take is the same |
| Wed 9 | The README by the hackathon's template, the GitHub topic relate on the repository, the Devpost text, the thumbnail. One more read of the rules |
| Thu 10 | **Submit.** The deadline is Friday 11 December at 18:00 Pacific, which is Saturday 03:00 in Zürich |

## What is cut first

Cut from the top. Each line is independent of the ones below it.

1. The "Use a reset" button for Codex. The hearts still show.
2. Starting the hand-over from Constellate. The sheet stays as a recorded beat.
3. The hearts.
4. Worktree bands.
5. The memory layer.
6. Timing detail from each harness's own telemetry.
7. The Presence cards.
8. Polish on the Timeline.

Never cut: the loop, the query that finds what was made under an old rule, the check, the path back to your words, and the replay that runs without keys.

## The store, concretely

The decision and its tests are in the Using Relate tab. For the build it means this.

- `Constellate.Store.Relate` starts `relate serve` on a free port, with a fresh password in `RELATE_AUTH`, and waits for the line that says Bolt is listening.
- It connects with Neo4j.Driver, applies `schema.cypher` (the constraints), and checks the schema version node.
- Every write is one managed transaction built from a `SceneEvent` or from a tool call. No statement is built from text an agent supplied: values travel as parameters.
- At approval it writes the approved revision, the one it replaces and your words into `.mind/`, through one short `relate query` run with the Markdown format.
- On exit it stops the child. On start it removes nothing: if a store is locked, it says which process holds it.

## Solution layout

```
constellate/
  src/
    Constellate.Contracts/        the five contracts. Yours to change
    Constellate.Store.Relate/     track A
    Constellate.Mind/             rules with no input or output: propose, approve, packets
    Constellate.Mind.Host/        track B: MCP and HTTP on this machine
    Constellate.Recorder.Ahp/     track C: sessions in VS Code
    Constellate.Recorder.Hooks/   track C: the floor, for every harness
    Constellate.Checks/           track E: behaviour checks and the check recorder
    Constellate.Budget/           track F
    Constellate.Memory/           track G: AgentMemory on the same store
    Constellate.App/              track D: Avalonia
  fixture/CheckpointLab/          track E: the importer, the exporter, their tests
  demo/                           the recorded story, the seed, the replay, the snapshot
  tests/                          one test project for each project in src
  tools/relate/                   the pinned Relate binary for each system, with its checksums
  docs/tracks/                    one brief for each track
  .mind/   AGENTS.md   .mcp.json   Constellate's own mind, from week 2
```

## Checks before the first line of code

| # | Check | Time | Decides |
| --- | --- | --- | --- |
| 1 | On Windows: the driver test and the AgentMemory test from lab 09 | 20 minutes | Bolt as the route. If it fails, the C library in process |
| 2 | From C#, connect to VS Code's Agent Host and receive one chat's turns | Half a day at most | The Agent Host as the first recorder, or hooks |
| 3 | A Copilot chat in VS Code calls `read_decision` on a stub registered in `.mcp.json` | 30 minutes | Whether a delivery can be recorded as "tool returned" |
| 4 | AgentMemory's hook helper against a stub that answers `profile`, `recall` and `remember` | An afternoon | Reuse of the helper, or three hook files written by hand |
| 5 | Read Copilot's quota from C# | An hour | Where the Copilot gauge gets its number |
| 6 | Write one approved rule into `.mind/` on Windows, edit it by hand, read it back | 20 minutes | The Markdown format on Windows |
| 7 | Run Codex's kit yourself | 10 minutes | Its claim of eight passing checks. I could not run it |

Already settled on 15 November, on Linux: the Neo4j driver for .NET against Relate in three versions, AgentMemory unchanged on Relate, both in one store, one writer for a store with a read-only follower, a password from the environment, and file names in the Markdown format.

## What could still break the plan

| Risk | Sign | Move |
| --- | --- | --- |
| The Agent Host is not usable from outside VS Code | The spike has no session list by Thursday 19 November | Hooks become the recorder. VS Code sessions are then seen through Copilot's hook files |
| Your sentence cannot be captured where you type it | A turn's text does not arrive from the host or the hook | Approval stays in Constellate's composer, where the text is ours to record. This is already the plan for the loop |
| Relate on Windows behaves differently | Check 1 fails | The C library in process. The memory layer is dropped, because AgentMemory needs Bolt |
| Three sessions at once run out of allowance | The gauge is past its mark before noon | Two sessions, and the reserve harness for the third |
| A week-3 addition eats the week | Any one of them is not working after two days | Stop it, record it from the fixture, move to the next |
