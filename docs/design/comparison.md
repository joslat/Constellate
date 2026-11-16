# Comparison: Constellate and AgentMind Workspace

12 November 2026

A combination wins, built on Constellate. AgentMind Workspace, the second proposal, is the more careful document and Constellate is the stronger entry, so this design keeps its own spine and takes nine things from the other.

The second proposal is `AgentMind_Workspace_Research_and_Design_Proposal.docx` in your Relate folder: 37 sections and two figures, written with Codex and revised on 12 November 2026. I read all of it.

## Verdict

Constellate is stronger on four of the six judging criteria, AgentMind Workspace on one, and one is even. The combination is stronger than either on all six.

| Criterion | Stronger | Why | What the combination adds |
| --- | --- | --- | --- |
| Creativity | Constellate | One mind shared by agents from different vendors, drawn as a living picture. The second proposal is a careful companion app in a neutral style | Nothing needed |
| Usefulness | Even | Theirs shows a VS Code user what every session is doing without changing the agents. Ours stops agents repeating and contradicting each other across harnesses | Their query for who still holds an old decision |
| Completeness | AgentMind Workspace | One host, a written acceptance test and explicit deferrals. Ours has more parts, protected by the 27 November gate | Their acceptance sentence, version manifest and coverage table |
| Clarity | Constellate | Seven video beats, each with a visible payoff. Theirs is exact but quiet on screen | Their labels: unknown, said done, checked |
| Connected context | Constellate | Agents read and write the graph, and multi-hop answers play on screen. Theirs stores what it observes and runs one strong query | That query, now in demo beat four |
| Agentic capability | Constellate | Memory tools the agents call, an overseer with a permission ladder, stop hooks that continue a turn. In theirs a person delivers context by hand in the first release | Their verify step for the overseer |

The calls in the second column are my judgement, not a forecast of the judging.

### Why not the second proposal as it stands

It names its own weak point: "A UI that merely stores telemetry in Relate would underuse the hackathon theme." Its first release still keeps the agents outside the graph. A person selects context and sends it as a message, and tool access for agents is left for later. On this rubric that gives away connected context and agentic capability, the two criteria closest to the hackathon's own title.

### Why not Constellate unchanged

Constellate claimed more than it could know in three places. It drew "read" where it only knew what recall had returned. It called three minutes of silence a stall, even while a long test run was working. It treated a Git merge of the mind as safe once the text merged. The second proposal is right on all three, and I reproduced the third.

## Side by side

Both proposals choose .NET, Avalonia, Relate, a Markdown mind in Git, AgentMemory and AgentEval. They differ in where they start.

| Point | Constellate | AgentMind Workspace |
| --- | --- | --- |
| Starting move | Share first: give the agents one mind, then show it | Observe first: watch one harness well, then share |
| First connection | Memory tools over MCP plus lifecycle hooks | One VS Code Agent Host over the Agent Host Protocol |
| Harnesses in the first release | GitHub Copilot, Claude Code and Codex live, Copilot first | One host with several sessions; others later |
| How agents meet the graph | They call memory and coordination tools themselves | They do not at first; a person sends a context package as a message |
| What it can observe | What hooks and tool calls report | Sessions, turns, tool calls, approvals and changesets, without the agent's help |
| Relate | Embedded in the .NET process through a new binding | A separate engine process over HTTP or Bolt |
| Knowledge in Git | `.mind/` as Markdown; agents propose, people merge | The same split, plus merge checks and a recipe for a fresh clone |
| Knowledge model | Decisions and facts with their source; a correction supersedes | Immutable revisions, context packages and delivery receipts |
| State | Eight attention states, one mark each | Five separate axes, with attention derived from them |
| Control | Nine acts; a stop hook can continue a turn | Message, cancel and approve through the host, each with a receipt |
| Overseer | Four steps and a four-level permission ladder | Six steps ending in verify; observe and suggest first |
| Views | Presence, Workspace now, Timeline, Memory | Home, Workspace, Session, Knowledge |
| Visual language | A drawn encoding: shapes, rings, strata, playback, gestures | Six glyphs, uniform nodes and named badges; no view is drawn |
| Proof | Scripted AgentEval scenarios for the overseer | Nine comprehension scenarios and a three-condition evaluation |
| Fallback | Relate Lens, a complete entry from 27 November | A standalone host, or a replay labelled as one |

The two view maps match almost one for one. Two designs reached the same four views from opposite ends, which is good evidence that the four are right.

## What the second proposal does better

Fourteen ideas this design had missed or held too loosely. Its discipline is one sentence long: never draw more than was observed.

| Idea | What it says | Why it matters here |
| --- | --- | --- |
| Delivered is not used | Prepared, sent, accepted, cited and checked are separate records | Constellate drew "read" for whatever recall returned |
| Who holds the old version | After a correction, a query finds every session that received the earlier revision | The best single use of connected context in either document |
| Unknown is not zero | A source that stopped reporting counts as unknown, with its last-seen time | Hooks fire only when something happens, so silence is ambiguous for us |
| An ended turn is not a met goal | Session state, goal state and check results stay apart | Our resting state leaned on the agent's own "done" |
| Overlap is not conflict | Two sessions on one path may sit in separate worktrees | Our collision band claimed more than it knew |
| A clean text merge can give a wrong graph | Two branches can each add an active decision, and Git merges both | Reproduced; five checks catch it |
| A fresh clone is incomplete | Indexes, schema and embeddings live in engine state that Git ignores | Reproduced; one schema file fixes it |
| The writer and Git must take turns | An outside edit during an open write session is refused | Reproduced; it changes how `.mind/` is opened |
| Commands have receipts | Proposed, sent, accepted, running, finished, or unknown after a disconnect | Our acts had a single moment |
| The overseer verifies | Observe, diagnose, prepare, act, verify, then resolve or escalate | Ours ended at "record" |
| A person's cancel stops supervision | The overseer leaves cancelled work alone until told otherwise | Ours had no such rule |
| Test the grammar before the screens | Nine scenes, each with the reading a person must reach | We had no test of the language itself |
| Measure against flat notes | Compare no shared context, a shared notes file and the graph | It isolates what the graph adds |
| Vector search is an exact scan | Relate's guide says HNSW; the accepted design is a flat scan | A fact our Relate research missed |

It also documents the Agent Host Protocol connection in detail: where VS Code publishes its endpoint, the token, and how a C# client could dial a named pipe. That recipe is now in the T3 Code and VS Code Agents tab.

## What Constellate does better

Seven points, each tied to how the entry is judged.

- **The agents use the graph.** They recall, claim and record through tools they call themselves. In the second proposal's first release a person assembles a context package and sends it as a chat message.
- **Three vendors from the first demo.** A shared mind is only convincing when Claude Code writes a decision and Copilot acts on it. One host with several sessions cannot show that.
- **Relate is embedded.** The hackathon is about an embedded graph database. A .NET binding that others can reuse is a contribution in itself. An engine process beside the app is not.
- **Less risk on day one.** MCP and hooks are documented and fail independently. The second proposal puts its first gate on a named-pipe transport that neither proposal has run from C#.
- **A language you can see.** This doc holds a drawn key, eight state marks, three strata, query playback and gestures for touch, pen and headset. The second proposal describes a vocabulary and draws none of its views.
- **A fallback that is an entry.** Relate Lens stands alone from 27 November. A replay or a standalone host is a weaker thing to submit.
- **Checks already run.** The binding, two stores in one process, deadlock detection and the overseer's source query ran on Relate 1.0.0. The second proposal says that none of its integration has run yet.

## What changes here

Nine adoptions. The five musts add about five days, and the simpler merge-back in number four returns one or two of them.

| # | Adoption | Rank | Cost | Where it landed |
| --- | --- | --- | --- | --- |
| 1 | **Given and cited.** Record what recall returned to each session. After a correction, find who still holds the old item and what they changed under it | Must | 1 day | Proposal: Graph model, demo beat four. Workspace language: Memory |
| 2 | **How each thing is known.** Observed, declared or derived on every relationship; "said done" apart from "checked" on every task | Should | 1 day | Proposal: Graph model. Graph language: Relationship |
| 3 | **Honest unknowns.** Last seen; unknown is not zero; a running tool is work; overlap apart from conflict | Must | 1 day | Workspace language: Attention states, Timeline, Honest states |
| 4 | **Git care for the mind.** Closed during Git operations; a schema file for fresh clones; five graph checks after every merge | Must | 1.5 days | Proposal: Sharing the mind through Git. Relate research |
| 5 | **Acts with stages.** Proposed, sent, accepted, seen; a lost reply is unknown; hold, not pause | Should | 0.5 day | Graph language: Acting on the graph |
| 6 | **The overseer verifies.** A fifth step, cheap causes first, and your stop is final | Must | 0.5 day | Proposal: The overseer |
| 7 | **Reading tests.** Ten scenes that every renderer must get right | Must | 1 day; the scenes double as replay fixtures | Workspace language: Reading tests |
| 8 | **Proof.** Three conditions, a version manifest and a coverage table in the README | Should | 2 days in the freeze week | Proposal: Proof |
| 9 | **Second routes.** The Agent Host Protocol as an adapter, raised from stretch to should once Copilot came first; a server fallback behind the graph-store seam | Should | Half-day spike; 0.5 day | Proposal: Stack. T3 Code and VS Code Agents tab |

The four shoulds add four more days and are the first to go. To pay for the musts, the tilt, the drawn presence grid and the five remaining acts move behind the hackathon.

None of the nine changes the spine: one process, one writer, memory tools the agents call, a Markdown mind in Git, four views.

## What I checked first

The second proposal runs nothing; it says so. I re-ran or re-read every claim before taking it. All runs are on Relate 1.0.0, Linux x64, on 12 November 2026.

| Claim | How I checked | Result |
| --- | --- | --- |
| Vector search is an exact scan, though the guide says HNSW | Read the vector guide, the executor and [decision record 0256](https://github.com/relatedb/relate/blob/main/docs/adr/0256-vector-search-flat-scan-rewrite.md) | Confirmed. The record reports 1 million vectors of 768 dimensions scanned in 61 ms on one thread |
| A fresh clone lacks engine state | Copied only the `.md` files, opened them, searched | Confirmed. Nodes and relationships came back; the full-text index did not. Opening without the Markdown flag failed. Replaying one schema file restored search |
| Outside edits and the writer | Edited a file while the store was closed, then while a server held it open | Confirmed. Closed: the edit was picked up. Open: the final checkpoint failed. With unsaved writes, the next open failed until I reverted the edit; then nothing was lost |
| A clean merge can give a wrong graph | Two branches, each adding an active decision for one question | Confirmed. Git merged both without a conflict. Five checks found four problems in 29 ms |
| `PROFILE` runs its statement | `PROFILE CREATE`, then a count | Confirmed. The node existed afterwards. `EXPLAIN CREATE` made none |
| Who holds the old version | Wrote the query for our model and ran it on a sample | Works in 0.74 ms. It also caught a session that was up to date but had changed a file while holding the old decision |
| Overlap is not conflict | `git merge-tree --write-tree` on two sample branch pairs | Exit 1 with the file name for the conflicting pair, exit 0 for the other; no working tree touched |
| The Agent Host Protocol has a .NET client | Read the [protocol repository](https://github.com/microsoft/agent-host-protocol) and the NuGet index | Confirmed: version 1.0.0, with a client, reducers, a WebSocket transport and a multi-host client |
| VS Code publishes a local endpoint | Read VS Code's [endpoint document](https://github.com/microsoft/vscode/blob/main/src/vs/platform/agentHost/LOCAL_ENDPOINT.md) | Confirmed: one file per instance with a token; a named pipe on Windows, a Unix socket elsewhere, TCP for the standalone host |
| A C# client can dial that named pipe | Not checked | Neither proposal has run it. It is a half-day spike in the first week |

Two findings are my own. Opening a hand-written Markdown store rewrites it: Relate reorders properties and writes a file for every unresolved link. And a read-only open refuses a fresh clone. So the checks run on a temporary copy.

The scripts are in the `lab/` folder saved beside this document.

## What stays out

| From the second proposal | Why not |
| --- | --- |
| The Agent Host Protocol as the only first connection | It covers one vendor's window and rests the first gate on an unproven transport. It is a second route and never the first |
| Relate as a separate server process by default | Embedded is the point of Relate and of this hackathon. The server is the fallback, behind one interface |
| Context delivered only by a person's message | Agents that recall for themselves earn two criteria. A person can still send context as an act |
| Uniform node size and neutral fills | Here size and brightness carry data, and the picture is the entry's signature. Reduced-motion mode and the Evidence lens give the quiet version on request |
| Five state axes on screen at once | Eight marks read faster. The axes move into the inspector, where each state explains itself |
| Unity for a headset | StereoKit keeps a spatial renderer in C#. Neither belongs to this month |
| A general knowledge workbench | A panel with three acts covers the demo. The workbench can grow from it later |

## The combination in one paragraph

Build Constellate as planned: one .NET process, Relate embedded, memory tools over MCP, hooks on Copilot, Claude Code and Codex, a Markdown mind in Git, four views. Add the second proposal's discipline: record what was given and what was checked, never draw more than was observed, let Git and the writer take turns, check the graph after every merge, make the overseer verify, test the language on ten scenes, and measure the graph against flat notes. Keep the Agent Host Protocol as a second eye for VS Code if a half-day spike passes.

Later on 12 November the first release was fixed at three harnesses, with GitHub Copilot first. That raises one of the second proposal's ideas in rank. The Agent Host Protocol adapter is now a should, because Copilot's sessions in VS Code live in the Agent Host. Application has the detail.

## Second review, 15 November: Codex's implementation brief

Codex wrote a second, more concrete proposal on 14 November: an implementation brief, an architecture page and a small kit. They are in the `codex` folder. Its main suggestion is right, and it changed this design: make the first demo one user correction that survives a fresh chat, with two roles in separate GitHub Copilot chats on one harness, and try other harnesses once that works.

You agreed to the points where I pushed back. This table is the result.

| From Codex's brief | Verdict | In Constellate |
| --- | --- | --- |
| The checkpoint story as the demo: an importer of 24 rows that loses a row when stopped at the wrong moment | Taken | It is the loop in the Build plan tab, and every new screen |
| Two Copilot chats first, other harnesses later | Taken | The order of usage: one harness, then sub-agents, worktrees, a second harness |
| A versioned schema that tells your decisions from an agent's suggestions | Taken | Revisions with a basis: said by you, an assumption, observed |
| Each revision linked to the session that received it, the code it changed and the check that verified it | Taken | Packets, deliveries, file versions and checks in schema v1 |
| Tools: `read_decision`, `read_evidence`, `propose_revision` | Taken | The mind host |
| `accept_revision` as a tool | Changed | An agent has no tool that approves. You approve in the composer, and the rule links to your recorded sentence |
| `find_impacted_runs` | Taken, as the lead query | "What was made under the old rule" is the graph moment of the demo |
| A delivery vocabulary of seven steps | Shortened | Three now: tool returned, hook returned, sent by you. "Seen in the request" is later |
| The Agent Host for observation and control | Changed | It is the first recorder, after a spike with a date. Observation only at first |
| A local telemetry collector from day one | Changed | Week 3 at the earliest. All three command lines export telemetry themselves |
| A signed-out VS Code with a local model | Left | The video is recorded on Copilot's normal models |
| Relate through a Node service | Changed | The Neo4j driver for .NET over Bolt, which passed on 15 November. Everything stays in .NET |
| File versions and relevant symbols in Relate | Changed | File versions only: path, commit and digest. No symbols in the first release |
| A fixture in Node with SQLite | Changed | The importer is ported to C#, so the app, the fixture and the checks are one solution |
| Checks that the result is right | Extended | AgentEval also checks behaviour: the session read the rule before it edited, and it left the exporter alone |
| Weekly gates and a walkthrough of about 100 seconds | Taken | Four dates, and a video of 1 minute 55 |
| "Let the judge change the question" | Taken, for later | The replay kit can take another rule and another fault |

One naming difference matters when reading both. Codex's kit calls an execution attempt a Run. Here that is a Session, and a Run is a group of sub-agents.

What this design has that the brief does not: the budget gauge with hearts and a hand-over, sessions in worktrees, the mind as Markdown in Git, and AgentMemory as a memory layer on the same store.

Not verified: the brief says its kit passes eight checks. I read the kit's code and could not run it in my workspace, so that number is its own. Running it is check 7 in the Build plan tab.
