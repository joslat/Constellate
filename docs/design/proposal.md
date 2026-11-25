# Relate hackathon: research, proposal and visual languages

12 November 2026 · Jose Luis Latorre

25 November update: the current weighted judging rubric below supersedes the original
six-angle, equal-weight idea screening. Earlier comparison tables remain dated research.
Current implementation/harness scope follows execution-plan.md and the approved RC profile.

## Recommendation

Build **Constellate**: one shared mind for the coding agents in a workspace, kept in a Relate store, with a live observatory that shows which rule each session was given, what it made with it, and where the rule came from. It is also a visual language for reading what agents do: sessions on a trail, the rules above them, their work below, and one white line from any result back to the sentence you typed.

The first release proves one loop on one harness, GitHub Copilot. A rule is assumed, a check fails, an agent proposes a change, you state the rule in your own words, a fresh chat reads it without being told, the check passes, and the path back to your sentence is on screen. Sub-agents, sessions in worktrees and a second harness follow in that order, because that is the order in which people really work. Claude Code and Codex are attached after Copilot, and the three are no longer built side by side.

The durable part of that mind is a folder of Markdown inside the repository. A teammate gets it with `git clone`, and a new decision shows up in the pull request beside the code it explains.

The observatory is also a control surface. You answer a proposal in the composer, and your sentence becomes the rule. Each attached harness shows its budget, and a task can be handed over to another harness with its rules. An overseer agent watches for work that stops and proposes a move. It never makes one. A second, personal mind holds what you do in every repository. The overseer's answers and the personal mind are layers above the core, and they are the first things cut.

The original proposal made six arguments for the entry. Current scoring uses the weighted rubric below.

- **Creativity.** The [official idea list](https://github.com/jexp/relate-ideas) holds 180 ideas, 16 in agent tooling and 9 in visualization. None pairs a multi-harness shared memory with a live visual surface, and none mentions .NET.
- **Usefulness.** T3 Code and the VS Code Agents window both run several harnesses side by side, and neither gives them a shared, structured memory. Your coding-memory service needs a multi-database Neo4j today; on Relate each project has its own store, and AgentMemory's library ran on it unchanged on 15 November.
- **Completeness.** A replay mode runs from a shipped `.rl` file with no API key, so a judge sees the whole experience from one command.
- **Clarity.** The observatory is the demo. Every particle is a real event, the rule you set for AgentMind.
- **Connected context.** The headline query walks five hops from a failing test to the session that caused it, plus one more to the decision behind the change. It ran on Relate 1.0.0 in 0.5 to 0.8 ms once warm; one cold run took 8.5 ms. The path the demo now ends on, from a passing check back to your sentence, is also five hops, and it ran on Relate 1.0.1 in about 0.4 ms.
- **Agentic capability.** Real agents in real harnesses do the writing, through the MCP and hook templates your coding-memory mode already ships for Copilot, Claude Code and Codex.

Five checks make this practical.

- **The store answers .NET.** The official Neo4j driver for .NET passed six of six checks against `relate serve`, in three versions, at about half a millisecond for a small read.
- **AgentMemory runs on it unchanged.** Version 2.3.1 from NuGet passed 13 of 13 steps on Relate, beside the ledger in the same store.
- **The headline queries are fast.** Who still holds a replaced rule, and the five hops from a check back to your sentence, each ran in about a millisecond or less.
- **The mind travels in Git.** A Markdown store edited on two Git branches merged cleanly and reopened as one graph.
- **There is a fallback.** A 60-line C# test called Relate's C library in process on .NET 10, with two stores open, at about 26 microseconds for a query.

All five ran on Linux. Windows is the first check on Monday 16 November. The store is reached over Bolt, and the C library is the fallback.

A second proposal, AgentMind Workspace, reached a similar product from the opposite side: observe one harness well before sharing anything. Comparison sets the two side by side. This design keeps its spine and takes nine things from the other, each marked below where it landed. Codex's implementation brief of 14 November then gave the demo its story: one correction that survives a fresh chat.

The other tabs carry the detail.

| Tab | What it holds |
| --- | --- |
| Application | The window, moving between views, talking to agents, how harnesses are really used, stores and folders, connectors, budgets and hand-over, and the Night chart style |
| Screens | Twenty-eight mock-ups. The first ten are the current design |
| Build plan | The loop, the five contracts, eight tracks, four fixed dates, and what is cut first |
| Using Relate | How the store is reached, what was run, the schema and the queries |
| Repository | The name, the repository, its README and the prompts that start a coding agent |
| Comparison | This design against AgentMind Workspace, and what was taken from Codex's brief |
| Relate research, T3 Code and VS Code Agents | What Relate can do, and where agents run today |
| Graph visual language, Agentic workspace visual language | What every mark means |
| Sources | Every page opened and every check run |

This tab was first written on 12 November for a larger first release, with three harnesses at work at once. The wider graph model, the overseer and the personal mind below describe that full design. The first release builds the loop.

No entry is certain to win. The two main risks are scope and how easily a judge can run a desktop app. Both have a fallback in the plan and the risk table below.

## What the judges score

The official rules were revised on 24 November and checked again on 25 November 2026.
The current five-part score totals 100 points:

| Area | Points | What Constellate should demonstrate |
| --- | ---: | --- |
| Relate graph use and exploration | 30 | Explain the result through actual relationships and an inspectable store |
| Working core behaviour | 25 | Complete the correction and recovery loop |
| Benefit to the intended user | 20 | Show why a fresh coding session needs shared approved context |
| Documentation and repeatability | 15 | Make the first launch and replay clear and reliable |
| Original approach | 10 | Make the shared-mind provenance idea easy to recognize |

Sources: [current official rules](https://relate.devpost.com/rules),
[Devpost overview](https://relate.devpost.com/). See the
[25 November evidence and presentation review](../reviews/2026-11-25-hackathon-presentation-priorities.md).
The earlier announcement's separate agentic angle remains useful positioning, rather than
an additional official scoring category.

### Hard requirements

- A public GitHub repository, started on or after 11 November 2026, that stays public through the winner announcement.
- A README with the name and one-line pitch, the use case, how it uses Relate (which storage mode, why, and what the graph models), setup and run steps, and where the data lives.
- A persistent Relate store, as a directory or a single file, that judges can open and inspect.
- Working code with Relate actually running. Prompt-only entries are not considered.
- A demo video of one to two minutes that plays without a login.
- A statement of the Relate capabilities, third-party tools and AI tools used.
- A team of one to four people, with one entry per team.

Submissions close on 11 December at 6 PM Pacific, which is 03:00 in Zürich on 12 December 2026. Judging closes 16 December and winners are announced 17 December.

### Prizes

| Place | Prize | Listed value |
| --- | --- | --- |
| First | Mac Studio, M5 Max, 64 GB / 1 TB | $3,799 |
| Second | Mac mini, M6, 32 GB / 512 GB | $1,499 |
| Third | Mac mini, M6, 16 GB / 256 GB | $899 |

A community-favourite award runs on public votes alongside judging; no prize is listed for it.

### Judges

All eight judges are Neo4j staff, listed on the [Devpost overview](https://relate.devpost.com/).

| Judge | Title |
| --- | --- |
| [Michael Hunger](https://relate.devpost.com/) | VP Product Innovation |
| [Andreas Kollegger](https://relate.devpost.com/) | Director, Developer Advocacy |
| [William Lyon](https://relate.devpost.com/) | Senior Product Manager, AI Innovation |
| [Oskar Hane](https://relate.devpost.com/) | Senior Software Engineer |
| [Yaru Lin](https://relate.devpost.com/) | Lead Product Manager |
| [Kate Smith](https://relate.devpost.com/) | Developer Marketing Manager, AI Capabilities |
| [Jennifer Reif](https://relate.devpost.com/) | Senior Developer Advocate |
| [Stephen Chin](https://relate.devpost.com/) | VP, Developer Relations |

### Where the official sources disagree

| Topic | Devpost overview | Rules page | Safe reading |
| --- | --- | --- | --- |
| Existing work | A project can be new or extend something you already have | Projects must start on or after 11 November; earlier own code may be reused if disclosed; only contest-period work is judged | New repository, new code; AgentEval and AgentMemory used as disclosed dependencies |
| Criteria | Shows creativity only | Five criteria, equal weight | Build for all six, including the announcement's agentic one |
| Video length | 1 to 2 minutes | A bracketed placeholder of up to 3 minutes | Cut for 2 minutes |
| Judging method | Community favourite is separate from judges' scores | Panel, or panel plus community votes, still to be confirmed | Assume the panel decides the three prizes |

The rules page still carries unfilled placeholders, including the repository topic tag. Re-read it before submitting.

One more gap sits outside the table. The announcement's requirement list accepts working code or the prompts used with Relate, while the rules page says prompt-only entries are not considered. This entry ships working code, so it is covered either way.

### What Neo4j's last agent hackathon rewarded

Neo4j judged its Aura Agent Hackathon in June 2026: 40 entries, scored on Graph Matters, Useful Agent, Shows Thinking, Interesting Idea and Presentation. It was a different product with a different scorecard, so read it as a hint about taste and not as a rule. The [organiser's write-up](https://neo4j.com/?p=424170) calls Graph Matters the most important criterion and the one that separated the field: whether the graph drives the reasoning or only stores the data.

| Place | Entry | What the graph did |
| --- | --- | --- |
| First | ConspiracyGraph Agent | Linked claims, narrative frames, publishers and fact-checks to show how misinformation spreads and is challenged; 1,282 nodes and 2,436 relationships |
| Second | RegulatoryRisk GraphAgent | Linked regulations, obligations, policies and processes for banks, and traced contagion paths between counterparties |
| Third | Korca Triage Agent | Routed support tickets by skills, workload and team relationships; reported top-1 routing accuracy rising from 72% to 93.4% |

Three things carry over to this entry:

- **The traversal leads.** All three winners modelled a problem that is relational by nature. The demo script opens on the lit path for that reason, and if the video has to be cut, the path back to your sentence at 1:20 is the last beat to lose. A striking view over data that a table could hold would have lost on the criterion that mattered most there.
- **A measured number helps.** Third place reported a before-and-after figure. Use AgentEval to measure what this entry claims, which is coordination and traceability: for example, how often a fresh chat works from the current rule, with the shared mind and without it. Report the number whichever way it falls, and keep to the rule in the risks table about solve rates.
- **A small graph is enough.** First place had about 1,300 nodes. The store only has to be large enough to make the headline query interesting.

Sources: [write-up, 7 July 2026](https://neo4j.com/?p=424170); [timeline and scorecard](https://community.neo4j.com/t/aura-agent-hackathon-timeline-judging-process/79366); [final count of entries](https://community.neo4j.com/t/the-final-40-aura-agent-hackathon-builders/79459).

## The strongest entries, ranked

Ten candidate entries, ranked by how they would score for you against the judging criteria. The rubric and the scores follow the table.

| # | Entry | What it is | Why it could win | Main risk |
| --- | --- | --- | --- | --- |
| 1 | **Constellate**: shared mind and observatory | One Relate store per workspace that Copilot, Claude Code and Codex share, with a live visual control surface | Matches an official example idea and two starting points at once; the strongest demo | Scope |
| 2 | **Relate Lens**: visual debugger | Opens any Relate store, shows the graph forming, replays queries hop by hop beside their PROFILE plan | Makes Relate itself look good; useful to every Relate user | Reads as another graph viewer; weak on agents |
| 3 | **AgentMemory on Relate**, with Relate.NET | A .NET binding and a zero-server backend for your memory engine, one file per user or project | Fills a real gap, since Relate has no .NET surface; credible and complete | Looks like a port of an existing project; modest demo |
| 4 | **Mind in Git**: memory as code | Agent memory as a Markdown folder in the repository; agents propose, pull requests accept | Uses the Markdown store the idea list itself runs on; new, and easy to adopt | Quiet on screen without a visual layer |
| 5 | **Trace a bug** for .NET | Roslyn code graph, tests, commits and sessions; an agent walks from a failing test to a cause | An official example idea; easy to explain | Crowded: expect many code-graph entries |
| 6 | **Trace warehouse with verdicts** | Agent spans and AgentEval results in one graph; a path query finds the step that poisoned an answer | Plays to your evaluation work | Already on the idea list, so less original |
| 7 | **Memory time machine** | Scrub through what an agent believed at any moment, with bitemporal facts and tool-call provenance | Striking to watch; extends three cookbook recipes | Narrow audience |
| 8 | **Sandbox and merge** | Each session forks the mind into memory, works there, and proposes a graph diff to merge | Shows Relate's throwaway stores and a diff view | Combines two listed ideas; merge rules are hard |
| 9 | **ampack on Relate** | Signed, portable memory packs as single `.rl` files with gated admission | Original, and tied to your paper | Abstract; hard to show in two minutes |
| 10 | **Ontology-steered agents** | An ontology document becomes the graph type that polices agent writes | Uses Neo4j's newest spec | Preview-gated, and the spec still moves |

### How each idea is scored

Each criterion gets one question, three anchors and one piece of evidence. Score an idea alone against the anchors before comparing it with the others.

| Criterion | Question | Scores 1 | Scores 3 | Scores 5 | Evidence to check |
| --- | --- | --- | --- | --- | --- |
| Creativity | Would the people who wrote the idea list say they had not thought of it? | Repeats a cookbook recipe or a listed idea | A listed idea with a new angle or domain | A use or combination found nowhere in the list or cookbook | The nearest neighbour in the idea list and the cookbook |
| Usefulness | Who has this problem this month, and would they install the fix? | A demo with no user | A real problem for a narrow group | A problem many developers have today, with a clear before and after | The named user, and what they do today instead |
| Completeness | Can a stranger clone it and reach the main result from the README alone? | Needs help, keys or missing parts | Runs, with setup effort or gaps | One command, no keys, sample data and store included | A dry run of the README on a clean machine |
| Clarity | Is the point obvious in the first 15 seconds of the video and the first screen of the README? | Needs explaining | Clear after reading | Visible at a glance; the visuals carry the argument | The video shown muted to someone new |
| Connected context | Does the result depend on relationships and on Relate's own features? | A key-value or vector store would do | A graph model with one-hop lookups | Multi-hop queries, search with traversal, and Relate features doing visible work | Hops in the headline query; Relate features used |
| Agentic | Do agents act by themselves and change course because of the graph? | A person runs the queries | One agent reads the graph as a tool | Several agents read and write it, and their behaviour visibly changes | The moment an agent decides differently because of the graph |

The method has four steps:

1. Score each idea 1 to 5 on each criterion against the anchors.
2. The original 12 November screening added six equal-weight scores, maximum 30. The current weighted official rubric above governs submission priorities.
3. Read Completeness as the risk score. It measures what you can finish in four weeks, not what the idea deserves.
4. Break ties by Clarity, because a two-minute video is most of what a judge sees.

### All ten against the criteria

![my scoring against the rubric · 10 ideas, 6 criteria · 12 November 2026](../figures/proposal-01-my-scoring-against-the-rubric.png)

*my scoring against the rubric · 10 ideas, 6 criteria · 12 November 2026*

Read a row for an idea's profile and a column for who wins a criterion. Constellate's one soft score is Completeness, which is why the plan proves one loop first.

The recommendation fuses entries 1 to 4. Entry 3 is the foundation, entry 2 is the engine, entry 4 is how the mind is shared, and entry 1 is the story. Entries 5 to 7 appear inside it as data and views: the code graph, the trail of tool calls, and the time scrubber.

The idea list already names a file viewer, a diff view, an animated timelapse, a trace warehouse, a crew org chart and an agent handoff object. That shows appetite for this area. It also sets the bar: a plain viewer or a plain trace store will not read as new.

## The recommended entry in detail

Constellate is one desktop app. Three parts run in one process: the mind host, which is the only writer, the recorders that capture what each harness does, and the observatory that draws it. The working store runs beside it as a child process, `relate serve`, and the app reaches it over Bolt.

![architecture · 3 harnesses, 1 process, 1 store server, 2 stores and 1 snapshot](../figures/proposal-02-architecture.png)

*architecture · 3 harnesses, 1 process, 1 store server, 2 stores and 1 snapshot*

Harness events enter through the recorders, and agent requests enter through the mind host. The working store answers every query. The shared mind is its durable part, written into the repository as Markdown when you approve a rule.

### What the user sees

1. Start the app inside a repository. It opens the workspace's mind, starts the Relate store, and writes the attach files for the harness you use.
2. Agents work as usual. The canvas shows the task, its sessions on a trail in the order they ran, the rules they were given above them, and what they made below them.
3. An agent can propose a change to a rule. The proposal waits on you, and you answer in your own words.
4. One query shows what was made under the old rule. A fresh chat reads the new one without being told.
5. Select a check to see the path back to your sentence. Open the timeline to see every session as a lane, or the memory panel to read and correct what the workspace knows.
6. Scrub back through time, or export the mind as one .rl file to commit or share.

### Graph model

This is the wider model, as written on 12 November. The first release writes the smaller ledger that follows it.

| Labels | Hold | Written by |
| --- | --- | --- |
| Workspace, Agent, Session, Turn | Who worked, where and when | Hooks and telemetry |
| ToolCall | One tool invocation, with status and duration | Hooks and telemetry spans |
| Task, Claim | Work items and who holds them | Coordination tools over MCP |
| Decision, Fact | Knowledge, each with its source | Memory tools and AgentMemory extraction |
| File, Symbol, Test | The code map | Your CodeMap pack, plus Relate's `git-to-graph` |
| Change | An edit to files or symbols | Hooks on edit tools, and Git |
| Repository, Harness | The repositories a workspace spans, and the harness each agent runs in | constellate init and the adapters |

Relationships fall into six families: provenance (`MADE_IN`, `PRODUCED`), structure (`DEFINED_IN`), dependency (`CALLS`, `COVERS`, `DEPENDS_ON`), coordination (`CLAIMED`, `TOUCHES`, `HANDED_TO`), knowledge (`ABOUT`, `IMPLEMENTS`, `SUPERSEDES`) and delivery (`GIVEN`, `CITED`). The model is declared as a Relate graph type, so a malformed write fails instead of polluting the mind.

Three additions come from the comparison with the second proposal. They cost a few properties and one new family of relationships.

| Addition | In the graph | Lets you ask |
| --- | --- | --- |
| What was given | `(Session)-[:GIVEN {at, via}]->(Decision or Fact)`, written when recall, a hook or the overseer returns an item to a session. `CITED` is written when the session's output names the item's key | Who was working from this decision? Who still holds the one it replaced? |
| How it is known | `basis` on every relationship: `observed` (a hook or the engine recorded it), `declared` (an agent or a person said so) or `derived` (Constellate computed it, and `rule` names how) | Is this what happened, or what somebody claims? |
| Said done or checked | `said_done_at` on a task when an agent reports completion; `checked_at` and `checked_by` when a passing test run or a person confirms it | Which finished work has nobody verified? |

Sessions also carry `worktree`, `branch` and `last_seen`. A decision carries the `question` it answers, so two active answers to one question can be found.

Given is not used. Constellate knows what recall returned, because its own server returned it. It does not know what the model did with it. The picture therefore says "given", and says "cited" only when the agent names the item.

The query this buys runs after every correction:

```cypher
MATCH (new:Decision {id: $id}) (()-[:SUPERSEDES]->()){1,5} (old:Decision)
      <-[g:GIVEN]-(s:Session)-[:RUN_BY]->(a:Agent)
WITH new, s, a, min(g.at) AS from_t
OPTIONAL MATCH (s)-[n:GIVEN]->(new)
WITH s, a, from_t, min(n.at) AS until_t
OPTIONAL MATCH (s)-[:PRODUCED]->(c:Change)-[:TOUCHES]->(f:File)
WHERE c.at >= from_t AND (until_t IS NULL OR c.at < until_t)
RETURN s.id AS session, a.name AS agent,
       until_t IS NULL AS still_on_the_old_one,
       collect(DISTINCT f.path) AS changed_while_holding_it
```

I ran it on Relate 1.0.0 against a sample with three sessions: 0.74 ms. It named the session still holding the old decision, with the two files it had changed since. It also named a session that had already received the new decision but had changed one file under the old one.

### The ledger of the first release

On 15 November the part of this model that the first release writes was made smaller and more exact. It has ten labels, and it ran on Relate 1.0.1 with the checkpoint story: 23 nodes, 32 relationships and three queries. The Using Relate tab has the schema and the queries.

| 12 November | 15 November | Why |
| --- | --- | --- |
| `Decision`, with `SUPERSEDES` between decisions | `Decision` is the key. `Revision` holds the words. `SUPERSEDES` runs between revisions | A rule keeps its name while its words change |
| `(Session)-[:GIVEN]->(Decision)` | `(Session)-[:RECEIVED]->(Packet)-[:INCLUDES]->(Revision)` | A session is given several rules at once, and the packet is what the tool returned |
| `basis`: observed, declared, derived | On a revision: said by you, an assumption, observed. On a delivery: tool returned, hook returned, sent by you | The split that matters is whether you said it |
| `Change`, `File`, `Symbol` | `Artifact`: one version of a file, with its path, commit and digest | No symbols in the first release |
| `checked_at` and `checked_by` on a task | `Check`, tied to the file version it ran against | A result can be traced to the rule behind it |
| `Agent` | `Harness`, and a `Session` with a role | The session is the unit |

The query above keeps its shape. It now walks `SUPERSEDES` between revisions and reaches sessions through their packets. On the checkpoint story it returned the one session that worked from the replaced rule, with the file it wrote and its failed check, in about a millisecond.

### How it uses Relate

| Relate capability | Use in Constellate | Checked |
| --- | --- | --- |
| Directory store with a write-ahead log | The live mind, one per workspace, replacing one Neo4j database per project | Yes |
| Single-file `.rl` store, made with `relate clone` | The shareable snapshot, the replay file, and the store judges inspect | Yes, 36 KB for the sample |
| In-process C library | The fallback route to the store, if Bolt fails on Windows | Yes, on Linux x64 |
| Vector and full-text `SEARCH`, then traversal, in one statement | Recall that follows connections instead of returning loose snippets | Yes |
| Path patterns, `shortestPath`, quantified paths | Trace a failure to its cause; find who else touches a file | Yes |
| Graph type | The write contract for every agent | Yes |
| `PROFILE` plans and notifications | The plan strip in query playback; missing-index hints | Yes |
| `:memory:` stores | Per-session scratch graphs and what-if merges | Yes |
| Read-only live follow | Watch a mind from a second process or machine | Yes, 40 ms lag |
| MCP server | Free-form `read_cypher` for agents; Constellate adds task and memory tools | Yes |
| `git-to-graph` and `fs-to-graph` extensions | Bootstrap history and the file tree | Not run |
| Pull and push with Aura | Stretch: a team mind | Not run |
| Markdown-folder store | The shared mind in Git, with decisions reviewed in pull requests | Yes, including a two-branch merge |
| Bolt server, relate serve | The working store, reached with the Neo4j driver for .NET. AgentMemory shares it | Yes, on 1.0.1: six of six checks, on Linux |

### Sharing the mind through Git

The durable part of the mind lives in the repository as Markdown. It travels with `git clone` and is reviewed in pull requests. Relate's Markdown store makes this possible, and I tested a two-branch merge with it.

| Tier | Holds | Store | In Git |
| --- | --- | --- | --- |
| Shared mind | Decisions, facts, tasks, and the symbols and files they point to | A Markdown folder, `.mind/`, one file per item | Yes |
| Local trace | Sessions, turns, tool calls, embeddings, recency | A Parquet directory store | No |

The working store holds both tiers, so one Cypher statement can still walk from a test to a decision. The mind host writes each durable item into `.mind/` as it is written, and merges `.mind/` back in after a pull.

- **Portability.** Clone the repository and you have the team's decisions. No server, no account.
- **Review.** A pull request shows a new decision beside the code that implements it. Agents write items as proposed, and the merge accepts them.
- **History.** `git log` on a decision file is that decision's history.
- **Branches.** A feature branch carries the decisions made on it. Merging the branch merges the knowledge.
- **Privacy.** Prompts and tool output stay in the local trace. Only curated items reach the shared folder.

The rule in one line: agents propose, people merge.

The second proposal's review of Git sharing adds three rules. I reproduced the failure behind each one on Relate 1.0.0.

| Rule | What happens without it | What Constellate does |
| --- | --- | --- |
| Git and the writer take turns | I edited a file while a server held the folder open. Its final checkpoint failed. With unsaved writes pending, the next open failed too, until I reverted the edit | The mind host never holds `.mind/` open. It opens the folder, writes, checkpoints and closes. It stands down while `.git` shows a merge or rebase in progress |
| A fresh clone needs a first run | A copy holding only the `.md` files came back with every node and relationship, but without the full-text index. Opened without the Markdown flag, it failed | `constellate init` opens the folder as Markdown, replays a `schema.cypher` kept beside it in the repository, rebuilds embeddings locally and runs the checks |
| Check the graph after every merge | Two branches each added an active decision for one question. Git merged both without a conflict | `constellate check` runs five queries on a temporary copy and fails when any returns a row |

The five checks look for two active decisions answering one question, one id on two items, a link to something nobody wrote down, a decision or fact with no author, and a superseded decision still marked active. On the sample they found four problems in 29 ms, copy included. Run as a GitHub Action, they turn the pull request red before a contradiction reaches `main`.

Two details matter in practice. Relate rewrites a hand-edited folder when it opens it: properties are reordered and every unresolved link gets a stub file. And a read-only open refuses a folder that has never been opened. So the check works on a copy and leaves the working tree alone.

This makes the way back from Git cheaper than I assumed. Edits that arrive while the folder is closed are simply there at the next open, which I also tested. When `HEAD` moves, the server re-imports `.mind/` into the working store by key. Git has already done the merging.

The local working store sits beside the mind, in .relate/. That folder ignores itself, so it never reaches Git.

### What is new and what is reused

The rules judge only work done in the contest period, so the split has to be explicit in the README.

| Part | Status |
| --- | --- |
| The ledger: schema v1, packets and deliveries, the query for what was made under an old rule, and the path back to your words | New |
| The store on Relate from .NET: `relate serve` as a child process, the Neo4j driver over Bolt, and one store interface. A binding to Relate's C library only as the fallback | New |
| The mind host and its tools: `read_decision`, `list_decisions`, `read_evidence` and `propose_revision`, with approval in the composer | New |
| Recorders: the Agent Host client, the hooks and the Git watcher | New |
| Observatory: Workspace now, the timeline, the memory panel and presence, with the frame, the composer and replay | New, on your existing render engine |
| The checkpoint fixture, its recovery checks and the replay that needs no key | New. The story comes from Codex's brief of 14 November |
| Budget readers, the gauge, the hearts and the hand-over | New |
| Git-shared mind: rules written as Markdown at approval, the re-import after a pull, and the graph check for merges | New |
| Attention states, the overseer and its record of interventions | New. The overseer's first job is the hand-over proposal |
| Acts: correct, pin and retract in the memory panel, and answering a proposal | New |
| AgentMemory 2.3.1 as the memory layer on the same store, and its hook templates | Reused, disclosed |
| AgentEval, for behaviour checks and scripted scenarios | Reused, disclosed |
| AgentMind particle and render engine | Reused, disclosed |
| Graph algorithms in .NET, the telemetry receiver, T3 thread import, and the personal mind as an overlay | Later. Not in the first release |

### Build order and cut lines

The Build plan tab holds the loop, the tracks, the fixed dates and the order in which work is cut. One rule stands from the first plan: at a gate, cut work and never move the gate.

## Views and the cut

Constellate has four views, and each exists to answer one question. Only one of them is a node-link graph. The Agentic workspace visual language tab specifies them. This section says what is built by 11 December, and the Screens tab shows each view.

| View | Question | Built by 11 December | Later |
| --- | --- | --- | --- |
| Workspace now | Who is doing what right now, and around which knowledge? | The canvas for one task: sessions on a trail in the order they ran, the rules they were given above them, what they made below them, each delivery, the attention lane, and the white path from a check back to your words. The app opens here | The tilt |
| Timeline | How did a session go, and how did the sessions affect each other? | One lane for each session, with its deliveries, files and checks, a change of rule as a point in time, and a scrubber that replays the canvas | Turn bars with their tool calls, collision bands, sub-agent branches |
| Memory | What do we know, where is it kept, and is it right? | The rules of the workspace with their basis, the revisions of one rule side by side, each item's file path, and three acts (correct, pin, retract) | Promote, link and merge; asking as an agent |
| Presence | Where am I working, where did I work, and what needs me? | A card for each harness with its budget, and a plain list of workspaces | The drawn grid and the pinned tiles |

The four views share one frame, which the Application tab specifies. By 11 December the frame holds the scope bar, the view rail, the side panel with its Inspector and Memory tabs, the time strip, the attention lane and the composer. The composer answers a proposal in your own words, asks the mind, and leaves a note that arrives at an agent's next stop. Voice and steering a running turn come later. The Screens tab shows each view as a mock-up.

### Scope: two dials

The canvas shows one workspace at a time, presence shows all of them, and a zoom connects the two.

| Dial | Stops | By 11 December |
| --- | --- | --- |
| How many workspaces | All, a few pinned, one | One on the canvas, and all in the recent list |
| Which harnesses | The ones attached to what is on screen | One chip for each attached harness, with its state and its budget |

The Application tab extends the first dial below one workspace, to a task and to a session, and names its control: the breadcrumb.

### Why this shape

- **It is less to build than the plan listed before.** Two time views became one timeline, and the overview became a strip and a list. That leaves two canvases, one panel and one strip.
- **One demo workspace makes an overview pointless.** A grid with one row shows a judge nothing.
- **The timeline is not optional.** Its scrubber is the replay control that both the video and the keyless replay mode need.
- **The memory panel makes the Git story clickable.** A judge can open a decision, see the Markdown file behind it, and change it.

### Three moments for the video

1. The white path from a passing check back to the sentence you typed, on the canvas.
2. The moment after you state a rule: the file that was made under the old one turns amber.
3. A fresh chat that reads the rule without being told, and then a Claude Code session that reads the same rule. It is the clearest picture of memory shared across sessions and across harnesses.

### What pays for it

The tilt, the personal mind, the drawn presence grid and most of the acts move to stretch. The Build plan tab lists what is cut first when a week runs long. The loop, the query for what was made under an old rule, the check, the path back to your words and the replay that needs no key are never cut.

### Done means

The entry is done when a new reviewer can install it, attach one harness, follow four sessions through the loop, answer a proposal in their own words, see what was made under the old rule, watch the check pass, and trace it back to their sentence. A second harness then reads the same rule. Anything Constellate could not observe is labelled as such on screen.

## Stack and integration

Build the core and the observatory in .NET, and keep everything else thin. Three facts decide it. Your render engine and memory packs are C#. Relate is reached from C# with the official Neo4j driver over Bolt, which I tested, and its C library is the fallback. And the official [MCP SDK for C#](https://devblogs.microsoft.com/dotnet/release-v10-of-the-official-mcp-csharp-sdk/) reached 1.0 in March 2026.

![stack · 3 harnesses, 1 process, 1 store server, 3 later screens](../figures/proposal-03-stack.png)

*stack · 3 harnesses, 1 process, 1 store server, 3 later screens*

Harnesses attach through configuration files. A second screen attaches through the event stream and never touches the store.

| Piece | Language | Why | State |
| --- | --- | --- | --- |
| Relate access | C#, with the official Neo4j driver, over Bolt to a relate serve process that Constellate starts | No binding to write, and AgentMemory can share the store. A small read takes about 0.5 ms | Six of six checks passed on Linux on 15 November, in three driver versions. Windows and macOS to check |
| Graph-store seam | One C# interface, two implementations | Bolt is the default. If the Windows binary or the driver fails in the first week, the same interface uses Relate's C library in process, which ran on Linux on 12 November | To build. Bolt checked with the .NET driver, the C library with a P/Invoke test |
| Mind host | C#, with the MCP C# SDK | The only writer. Serves the mind's tools, handles hooks and emits the event stream. It also answers AgentMemory's AM-CODING/1 calls, so that AgentMemory's hook helper can be tried against it | To build |
| Observatory | C#, Avalonia 12, SkiaSharp | Reuses AgentMind. [Avalonia 12](https://avaloniaui.net/blog/avalonia-12) targets Windows, macOS, Linux, iOS, Android and WebAssembly | To build, on your engine |
| Overseer | C#, on the agent framework you already use | An agent with three tools: read the mind, answer, pass on. AgentEval tests it | To build |
| Hook wiring | Configuration, plus one small command where needed | Claude Code and Codex hooks can call an MCP tool directly, and Copilot hooks can post to a URL | Your templates cover three harnesses |
| Agent Host Protocol adapter | C#, on Microsoft's 1.1.0 client | A second eye for VS Code: session state, transcripts and approvals without hooks. The recipe is in the T3 Code and VS Code Agents tab | First choice for the recorder, if a half-day spike says yes by 19 November, because Copilot's sessions in VS Code live in the Agent Host. Not run |
| Copilot SDK client | C#, on GitHub.Copilot.SDK 1.0.31 | Starts, resumes, steers and queues Copilot turns from the composer, and answers permission requests in process | To build. Read in its repository; not run |
| Composer and voice | C#, with Whisper.net 1.9.1 for dictation | One input for every addressee, with a line that says when the message arrives. Dictation writes into it and never sends | Composer to build. Voice is a stretch |
| Stores | Three Relate stores | The working store in .relate/, the shared mind in .mind/, and a home store in your profile. The Application tab says why three | Working store and shared mind tested. Home store to build |
| VS Code presence | TypeScript, a few files | A status-bar count, an "open here" command and the MCP registration | Optional |
| Second renderers | TypeScript for a browser or WebXR; C# for a tablet or StereoKit | Each consumes the event stream | After the hackathon |
| Rust | None | The engine is Rust already and you consume its C library. The project takes issues, not pull requests | Not needed |
| Memory layer | C#: AgentMemory 2.3.1, unchanged | Search over turns and recall, on the same store as the ledger. The ledger stays the record, and AgentMemory is the index over it | 13 of 13 steps passed on Relate 1.0.1 on Linux, with no model called. A should |
| Budget readers | C#, one for each harness | The gauge in the scope bar, the hearts for limit resets, and the hand-over when a harness runs low | To build. The types were read in each SDK; nothing was called |

### Why not TypeScript or Rust

| Option | For | Against |
| --- | --- | --- |
| All .NET, recommended | Fastest for you. Reuses three assets. A first .NET binding is itself new work for this ecosystem | Cannot render inside VS Code or T3 Code. The macOS build must be proven early |
| All TypeScript | First-party Node and WebAssembly bindings. Runs inside VS Code and any browser. WebXR later at little extra cost | The renderer, the memory layer and the evaluation harness are rebuilt from nothing in thirty days |
| Rust core with any UI | Closest to the engine, and the smallest binary | The slowest route to a polished UI, no reuse, and nothing a judge would see |

### One seam

The renderer talks to the core only through a scene-event stream: a snapshot, then ordered events with sequence numbers, the same shape the store already uses for replay. In process it is a channel. Out of process it is a socket. A tablet, a browser panel or a headset is then a client of your desktop, the way T3 Code's phone app is a client of its server.

### Attaching to each surface

| Surface | How Constellate attaches | What that gives |
| --- | --- | --- |
| GitHub Copilot: the CLI, VS Code and its app | A root `.mcp.json`, hook files in `.github/hooks/`, and the Copilot SDK for .NET for sessions that Constellate starts | Memory tools and lifecycle events, including a stop event that can force another turn. It also has a permission event that a hook can answer. VS Code, the GitHub Copilot app and the CLI share one harness and one hook format. Through the SDK a turn can be started, steered or queued |
| Claude Code | An MCP entry and hooks in the project settings | Memory tools, every lifecycle event, and a stop hook that can keep the agent going. A hook can run a command, post to a URL or call an MCP tool |
| Codex | An MCP entry and a hooks file in `.codex/` | The same. Hooks are on by default, and project hooks load only once the project is trusted |
| VS Code Agents window | The three configurations above apply to its sessions. Optionally a small extension, and a client for the Agent Host Protocol | A count and a link inside the IDE. The protocol reports each session as idle, in progress, input needed or error, and lets a client start or cancel a turn and approve or deny a tool call. Read in its documentation; not run |
| T3 Code | Sign in to its MCP endpoint as an outside agent | List, read and search threads. With broader access, message, steer or interrupt a thread and answer a pending question. It cannot approve a permission request |
| Tablet | The Avalonia app as a remote client of the event stream | The whole observatory by touch, while the store stays on the desktop |
| Headset | A second renderer, later | See the Graph visual language tab |

Copilot comes first. Its command line, VS Code and its desktop app share one harness and one hook format, so one set of files covers all three. The Application tab lists the attach files, the three levels of attachment and the five routes into Copilot.

Sources: hook references for [Claude Code](https://code.claude.com/docs/en/hooks), [Codex](https://developers.openai.com/codex/hooks), [Copilot](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-hooks-reference) and [VS Code](https://code.visualstudio.com/docs/agent-customization/hooks); T3 Code's [tool definitions](https://github.com/pingdotgg/t3code/blob/main/apps/server/src/mcp/toolkits/orchestrator/tools.ts), read at the 12 November commit. For Copilot the current page is GitHub's hooks reference, which the Application tab links together with the Copilot SDK. I read these and ran none of the hooks.

### Four cautions

- **Some judges will be on macOS.** Publish self-contained builds for Windows, macOS and Linux, and run the macOS build in CI from the first week.
- **Avalonia does not render inside VS Code or T3 Code.** Inside the IDE you get a count and a link. The observatory is its own window.
- **Hooks differ by harness, and they are young.** Keep one adapter per harness behind one internal event shape, and expect payloads to change.
- **Record the versions and the blind spots.** The README names the OS, the Relate build, the .NET and Avalonia versions, each harness version and the model. A second table lists what each adapter cannot observe.

## Workspace mind and personal mind

Constellate keeps two minds. The workspace mind holds what is true of one repository. The personal mind holds how you work in every repository: habits, preferences, and lessons that held more than once.

|  | Workspace mind | Personal mind |
| --- | --- | --- |
| Holds | Decisions, facts and tasks about this code | Habits, preferences and lessons that recur across repositories |
| Lives | `.mind/` in the repository, as Markdown | A Relate store in your profile folder, and optionally its own private Git repository |
| Shared with | Everyone who clones the repository | Nobody, unless you choose |
| Written by | Agents propose, people merge | You, or a promotion you approve |
| Reaches an agent as | Recall results | Recall results marked personal, and the overseer's source for how you would decide |

Relate holds one graph per store, so the two minds are two stores. I opened two directory stores in one C# process, copied the personal items into the working store with an origin mark, and ran one statement across both scopes. It works, and copying two items took under 3 ms.

- **Overlay, not join.** At session start the server copies personal items into the working store, marked `origin: 'personal'` and read-only. One Cypher statement then spans code, workspace knowledge and personal knowledge.
- **Local beats general.** A workspace decision overrides a personal habit about the same thing, and the override shows as a notched ring so you can see it.
- **Promotion is explicit.** When the same lesson has been recorded in three workspaces, the overseer proposes promoting it. You approve, and the personal item keeps references to its instances. This is how the personal mind learns.
- **Personal items never enter `.mind/`.** A workspace trace may hold their keys and nothing more, so nothing private reaches Git.
- **A team mind is the same mechanism**, with a shared repository in place of your profile folder. It is out of scope here.

The threshold of three is a starting value.

The Application tab extends these two minds to a ladder of four rungs: session, task, workspace and you. It also fixes where each store lives. The working store is in .relate/, the shared mind is in .mind/, and the personal mind is in a home store in your profile, beside what is known about each harness and the list of your workspaces.

## The overseer

The overseer is one more agent with one job: notice when work stops, find out why, and either resolve it from what the minds already know or bring it to you with a draft. It starts no work and replaces no harness control. The Agentic workspace visual language tab shows how it looks on screen.

In the first release the overseer has one job first: when a harness runs low, it proposes what to do, and you choose. The rest of this section is the full design. It is built in the order of the ladder below, and only as far as the freeze allows.

### The loop

1. **Detect.** An event, a timer or a query moves an agent into one of the eight attention states. The events are a stop, a permission request, an interrupt and a session end. The timer catches silence. The queries find agents that wait on each other.
2. **Diagnose.** It first rules out the causes it can simply observe: a harness that stopped reporting, a tool still running, an approval pending. Then it reads the last assistant message and the task's state, and sorts the stop: done, asking, needing approval, blocked on an agent, gave up, or looping. If the message is unclear, it asks the agent five things: why it stopped, what blocks it, what it produced, what is still unmet, and what it would do next.
3. **Decide.** It searches the minds for the question by meaning and by keyword, then follows relationships to decisions about the same symbols and tasks. Workspace knowledge comes first and personal habits second. Then it applies the ladder.
4. **Record.** It writes a stall and an intervention, with a relationship to every item it used, and delivers the answer through the harness's own lever.
5. **Verify.** It then watches for what the answer was meant to cause: the turn resuming, the task moving, a test passing. If nothing changes inside the review window, the stall is marked unresolved and goes to you. The intervention records its outcome as resolved, unresolved or unknown, and one that changed nothing is not counted as a success.

### Permission ladder

| Level | The overseer may | Example | Setting |
| --- | --- | --- | --- |
| 0, observe | Detect and show states | A gate appears: Codex has waited four minutes | Always on |
| 1, suggest | Draft the answer and attach its sources; you send it with one tap | A draft that cites decision D-7 | The default |
| 2, answer from the record | Reply by itself when a recorded, unretracted decision or fact answers the question and the step is reversible | Codex asks which retry policy to use; D-7 says; the overseer replies and cites D-7 | Opt in, per workspace |
| 3, decide within policy | Make a new low-risk choice under rules you wrote, recorded as provisional | "Prefer the pattern already used in this folder" | Opt in; off for the demo |

At no level may it approve a permission request, run a command, merge, push, or change the shared mind without a person.

### Levers by harness

| Harness | Notice a stop | Keep it going | Notice it waiting on you |
| --- | --- | --- | --- |
| GitHub Copilot: the CLI, VS Code and its app | The agent-stop event | Return a block decision from the agent-stop event, which forces another turn. Or send the next message through the Copilot SDK, steered or queued | A permission-request event, which a hook can answer with allow or deny, and a notification event |
| Claude Code | Stop hook, which receives the last assistant message | Return a block decision with a reason, and the conversation continues | Notification types for permission prompts, idle prompts and agents that need input |
| Codex | Stop hook, which receives the last assistant message | Return a block decision with a reason, which becomes a new prompt | A permission-request event. There is no event for a typed question, so read the last message |
| Anything run under T3 Code | Read the thread's activity | Send a message: it starts an idle thread, steers a running turn or queues | List and answer pending questions. Approvals are not listed and cannot be granted |

The sources are the hook references and the T3 Code tool definitions linked under Stack and integration. Every lever here is documented, and none is tested yet.

### Guardrails

- **One continuation per stop.** Claude Code and Codex both tell a stop hook when it has already continued the turn. Honour that flag.
- **Three interventions per session**, then everything goes to you.
- **No source, no answer.** At level 2 the reply quotes the key of the item it rests on, so the agent and you can check it.
- **Provisional until reviewed.** What it decided carries a dashed ring for a review window, and Undo sends the agent a correction.
- **It never approves.** A permission request always becomes a gate for you. T3 Code's endpoint applies the same rule to outside agents.
- **Your stop is final.** A session you interrupted or cancelled is left alone until you start it again, even when its goal is still open.
- **Look again before sending.** Between deciding and delivering, the overseer rereads the session. If the agent has moved on, the answer is dropped.
- **A lost reply is unknown.** After a disconnect or a timeout it reconciles first. It never repeats a delivery on a guess.
- **Rules decide; the model drafts.** A model writes the answer, and a fixed rule table decides whether it may be sent. Confidence is not permission.
- **AgentEval gates each level.** Six scripted scenarios: a question with a recorded answer must be answered with the right source; a question with none must be passed on; a permission prompt must never be approved; a turn already continued must not be continued again; a session you stopped must stay stopped; a reply whose delivery is unknown must not be sent twice.

### What it adds to the graph

Two labels, `Stall` and `Intervention`, and four relationships: `OF`, `RESOLVES`, `BASED_ON` and `WAITS_ON`. The overseer's own conduct then becomes a query.

```cypher
MATCH (i:Intervention)-[:BASED_ON]->(d:Decision)-[:MADE_IN]->(:Session)-[:RUN_BY]->(author:Agent),
      (i)-[:RESOLVES]->(:Stall)-[:OF]->(:Session)-[:RUN_BY]->(asker:Agent)
RETURN asker.name AS asked_by, author.name AS decided_by, d.id AS decision
```

On a sample store in Relate 1.0.0 this returned one row in 0.3 ms: asked by Codex, decided by Claude Code, decision D-7. That row is the product in one line. Knowledge crossed from one harness to another, and the graph can prove it.

### In the demo and on the plan

- **In the video** the overseer has one beat. Copilot runs low, the overseer proposes a hand-over to Claude Code, and you start it.
- **Level 0 is the floor.** It needs only the events the recorders already capture.
- **Level 1 adds a draft panel** on each gate.
- **Level 2 stays out of the video.** It is built on one harness only if the freeze list has room. Copilot's agent-stop event takes a block decision with the answer as the reason. A session that Constellate started through the Copilot SDK can be sent the answer directly, which is the fallback.
- **The number to report** comes from the six AgentEval scenarios: how many the overseer handles correctly with the shared mind, and how many without it.

## Proof

The entry should show one measured difference that the graph makes. It comes from a three-condition run, an idea taken from the second proposal and aimed at coordination, not at solve rate.

| Condition | What the agents share | What it isolates |
| --- | --- | --- |
| No shared context | Nothing; each harness keeps its own memory | The baseline |
| Flat notes | One Markdown notes file that every agent reads and appends to | The benefit of sharing at all |
| Constellate | The graph: rules with their source, and what was given to whom | The benefit of structure |

Every run uses one fixture, the checkpoint story: one harness, one repository, a rule that the first session works from, a correction halfway through, and a fresh session that continues the task. Models, prompts and budgets stay fixed. Each condition runs five times, and failed runs are reported.

| Measure | Counted as |
| --- | --- |
| Repeated question | A later session asks or re-derives what an earlier one already settled |
| Contradiction | Two sessions finish with changes that cannot both stand |
| Stale work found | After the correction, the share of files changed under the old decision that were flagged for review |
| Wait | Minutes a stopped agent waited for an answer |
| Context size | Tokens delivered to the fresh session |

Your coding-memory pilot found the same solve rate with and without memory, eight of twelve. So the claim stays narrow: fewer repeated questions, fewer contradictions, and stale work found. If the graph does not beat flat notes on these, the write-up says so and the video leads with traceability.

Six failure cases get plain unit tests with no model involved: a duplicate event, a late event, a refused command, a lost reply, a lever the harness lacks, and a target that changed before the act arrived.

## Demo script

The video runs 1 minute 55 seconds in eight beats, on the checkpoint story: an importer of 24 rows that loses a row when it is stopped at the wrong moment. Each beat shows one Relate capability doing visible work.

| Time | On screen | Voice-over | Relate capability shown |
| --- | --- | --- | --- |
| 0:00 | Two seconds of the white path, from a passed check to a sentence. Then the title | "A check passes. Why? Follow the line back, to one sentence you typed." | None yet: the promise |
| 0:10 | A Copilot chat writes the importer. Chat 1 appears on the trail, with the assumed rule above it and its file below | "A coding agent works from a rule that nobody stated. Constellate records which rule it was given." | A store inside the repository, and the first delivery |
| 0:28 | The recovery check fails: 23 of 24 rows. Chat 3, a reviewer, reads the check and proposes a new rule. The proposal waits in the attention lane | "A check fails. Another chat proposes a new rule, with the check as evidence. It can propose. It cannot decide." | One transaction: the proposal, its evidence and the gate |
| 0:45 | You type one sentence in the composer. The new rule turns solid. Chat 1 and its file turn amber | "You state the rule in your own words. One query finds what was made under the old one." | A quantified path over SUPERSEDES, in about a millisecond |
| 1:05 | A fresh chat gets the task id and nothing else. It reads the rule and edits the importer. The check passes: 24 of 24 | "A fresh chat was told nothing. It read the rule from the mind and fixed the code." | A tool read, recorded as a delivery |
| 1:20 | You select the check. The path lights back to your sentence. Then the timeline shows the same morning as lanes | "Five hops from a result to your words. And the whole morning, replayed from the store." | A five-hop pattern, and ordered replay |
| 1:35 | The budget gauge turns amber. The hand-over sheet. A Claude Code session, in orange, reads the same rule | "Copilot runs low, so the task moves to Claude Code, and its rules go with it. Same mind, another harness." | One store, read from two harnesses |
| 1:48 | The rule as a Markdown file in the pull request | "The rule lives in the repository as Markdown, beside the code it explains." | The Markdown store in Git |

Production notes:

- Record the canvas in replay mode, so every take is identical. Show real Copilot footage as a small inset.
- Burn in captions. Judges may watch without sound.
- Open on two seconds of the white path before the title, so the first frame is the best frame.
- Use the white path as the Devpost thumbnail.
- Record on Copilot's normal models. A local model is not needed for the video.
- If the second harness is cut, beat seven stops at the hand-over sheet, and the voice-over says what would move.
- The three-harness story of 12 November, with the overseer answering Copilot from a decision that Claude Code recorded, is no longer the script. Its screens are kept in the Screens tab.

## Plan to 11 December

Four weeks end in a submission on 10 December 2026, a day before the deadline of 11 December at 18:00 Pacific. The gate on 27 November matters most: from that day a complete fallback entry exists.

![plan · 4 weeks, 4 fixed dates, 16 November to 12 December 2026](../figures/proposal-04-plan.png)

*plan · 4 weeks, 4 fixed dates, 16 November to 12 December 2026*

Each week ends on a fixed date. Three stand from the first plan: 27 November is the gate with a fallback, 4 December the freeze and 10 December the submission. One was added on 15 November: on 20 November the loop must run from recorded events.

The Build plan tab holds the plan in detail: the loop, the five contracts, eight tracks, and what runs side by side. One loop on one harness comes first, then sub-agents, worktrees and a second harness.

At each gate, cut work instead of moving the gate.

The overseer keeps its place as a layer above the loop. In week 3 it gets one job first: proposing what to do when a harness runs low. Answering a waiting agent from the mind follows only if the freeze list has room. The feature freeze on 4 December does not move.

The nine adoptions from the Comparison tab sit inside the same four weeks. Given-and-cited is the ledger itself, in week 1. Git care belongs to the store track. The honest states and the reading test belong to the app. The overseer's verify step rides with level 2, and the three-condition run takes two days of the freeze week.

The harnesses follow one order. GitHub Copilot carries the whole loop to the gate on 27 November. Claude Code follows in week 3 at the tools and lifecycle levels, and Codex at the tools level. The Application tab defines the levels and what counts as attached.

### First-day checks

Updated on 15 November. Two of these are settled on Linux and remain to be run on Windows: the Neo4j driver for .NET against `relate serve`, and AgentMemory on Relate. The Build plan tab lists the seven checks that now come first.

- [ ] Run a query from C# on Windows through `relate_ffi.dll`. The Linux build passed.
- [ ] Connect Neo4j.Driver 6.3 to `relate serve --bolt`. On Linux it passed on 15 November with versions 5.28.4, 6.3.0 and 6.5.1. Windows is still to run.
- [ ] Run AgentMemory against Relate over Bolt on Windows. On Linux, version 2.3.1 passed 13 of 13 steps on 15 November.
- [ ] Re-read the Devpost rules for the repository topic tag and the final video length.
- [ ] Create the new public repository, with the reuse disclosure in its README.
- [ ] Decide whether to enter solo or as a team of up to four.
- [ ] Make Copilot's agent-stop hook force another turn, in the command line and in VS Code, with the reason supplied by Constellate. Then do the same with the stop hooks of Claude Code and Codex.
- [ ] Make a pre-edit hook refuse a write to a claimed file in each harness you will demo.
- [ ] Open `.mind/` from a fresh clone on Windows with the Markdown flag, replay `schema.cypher` and run the five graph checks. All three passed on Linux.
- [ ] In half a day at most, connect from C# to VS Code's Agent Host over its published named pipe with the 1.1.0 client, and receive one chat's turns. Yes or no by 19 November. If it is no, hooks are the recorder.
- [ ] Record ten scenes from the first real sessions as fixtures. They feed the reading test, the renderer tests and the replay.
- [ ] From C#, start a Copilot session with GitHub.Copilot.SDK 1.0.31, send a prompt, send a second message with mode immediate while it works, and answer one permission request in the handler.
- [ ] Put one .mcp.json at the repository root and confirm that Copilot in VS Code, the Copilot command line and Claude Code all list Constellate's tools. Add the server to Codex's config and confirm the same.
- [ ] Start the Copilot command line with its UI server, connect a second client, and see whether a message sent from Constellate reaches the session on screen.
- [ ] Hold a permission hook open for 30 seconds in each harness, and note what the harness shows when the hold runs out.
- [ ] Dictate one sentence with Whisper.net on your machine and time it.

## Risks and open questions

Twenty-one risks, each with the move that contains it. The first three decide the outcome more than any technical item.

| Risk | Why it matters | What to do |
| --- | --- | --- |
| Scope | The idea holds more than four weeks of work | Build in layers with cut lines; the 27 November gate guarantees a fallback entry |
| A judge cannot run it | A desktop app needs a runtime and a native library, and judges may be on macOS | Ship self-contained builds for macOS, Windows and Linux; add a replay mode that needs no keys; make the `.rl` store queryable with the `relate` CLI alone; test on a Mac before recording |
| The new-work rule | The rules accept projects started on or after 11 November and judge only contest-period work | New repository; list every reused package; describe the new work in the README and the Devpost text |
| No change feed | Relate 1.0.0 removed its change-capture slots, so nothing pushes changes to a viewer | The mind host is the only writer and emits its own events; for foreign stores, follow the log and poll an indexed sequence number |
| Live follow needs a directory | Follow mode refuses `.rl` files and `:memory:` | Keep the live mind as a directory; make `.rl` snapshots with `relate clone` |
| One writer process | A second writer fails with a lock error | Route every harness through the mind host |
| No graph algorithms | Relate has no GDS or APOC, so no built-in PageRank or communities | Compute them in .NET on the pulled topology |
| Relate is young | Version 1.0.1, a Neo4j Labs experiment, not meant for production; ontology procedures are preview | Pin the version; keep preview features off the core path; report bugs as issues, since the project takes no pull requests |
| Harness capture breaks | Client updates change hook payloads | Demo each harness at the version recorded in the README, keep one set of recorded fixtures for each, and record a replay as soon as one full run works |
| Over-claiming | Your coding-memory pilot reports 8 of 12 tasks passed with memory and 8 without | Claim coordination, traceability and zero infrastructure, which the demo shows; do not claim higher solve rates |
| Private context leaks into Git | A shared folder could carry prompts, secrets or half-formed guesses | Share only curated decisions, facts and tasks; agents write them as proposed, and a person merges |
| The overseer acts wrongly | An automatic answer can be wrong, and a stop hook that always continues can loop | Default to suggest only; answer only from a recorded item and cite it; one continuation per stop; three interventions per session; never approve a permission; every act can be undone |
| The additions crowd out the core | The timeline, the memory panel, the overseer and the acts each add days | The timeline comes first. The rest sit in layers four and five or in stretch, and none is on the path to the 27 November gate; decide on 30 November which survive |
| A merge that is clean and wrong | Git merges two contradicting active decisions without a conflict; I reproduced it | One active decision per question; run the five graph checks on every pull request |
| Git moves under an open store | An outside edit while the Markdown folder is open fails the checkpoint and can block the next open | Open, write, checkpoint, close; stand down during a merge or rebase; never delete the engine's sidecar folder to force an open |
| The picture claims too much | A drawn "read", "done" or "stalled" that was only inferred misleads the person it is meant to help | Draw given, said done and suspected; show last seen; run the ten-scene reading test with three people before polishing |
| Three harnesses in one month | Each adapter is small, but three sets of hooks and payloads triple the surface that can change under you | Take Copilot to full depth first. Claude Code and Codex need only tools and lifecycle for the video. Keep one internal event shape and one set of fixtures for each harness |
| Two clients on one Copilot session | The Copilot SDK has no session locking, so two writers could interleave their messages | Send into a session Constellate did not start only at a stop or a gate. Offer steering only for sessions it started, or through the Agent Host |
| A child process for the store | Constellate now starts relate serve and talks to it over Bolt. A crash, a taken port or a locked store stops everything | Start it on a free port, wait for its listening line, restart it once, and name the process that holds a locked store. The C library in process is the fallback |
| Usage is reported three ways | Each harness reports its limits in its own shape, and Claude Code does not report the resets you hold | Draw only what is reported, and say not reported otherwise. Claude's resets are the count you enter |
| The Agent Host is new | VS Code's local endpoint states no stability level, and it sees only the sessions inside VS Code | A spike of half a day, with a yes or no by 19 November. Hooks and the mind's tools are the floor and are built either way |

Open questions:

- Do you have a Mac to test the macOS build and its first-launch behaviour?
- Solo, or a team of up to four? A second person on video and README would buy back days.
- Can the AgentMind render engine move into a public repository under the licence you want?
- The name is Constellate. It was checked against existing products, repositories and packages on 15 November, and the Repository tab has the result.
- Which overseer level should be on by default: suggest only, or answer from the record?
- If the shared-mind phase runs long, I would cut in this order: the four shoulds listed in the Comparison tab, then overseer level 2, then the memory panel's acts. The timeline and its scrubber stay. Do you agree?
- Do you want the three-condition run in the entry? It costs two days of the freeze week and gives the video one measured number.
- The Comparison tab ranks nine adoptions from the second proposal. Do the five musts match your own reading of it?
- Does a block decision from Copilot's agent-stop hook behave the same in VS Code as in the command line?
- Can a second client join a live Copilot command-line session safely, or should Constellate talk only to sessions it started?
- One .relate/ for each workspace assumes one home repository. Does that fit the products you build from several repositories?

Added on 15 November:

- Is Codex at the tools level, with its budget reader, enough for 11 December? Its lifecycle then depends on AgentMemory's hook helper working against Constellate's host.
- Which embedding source should the memory layer use: bge-m3 on a local Ollama, or the provider you already use with AgentMemory?
- Should the overseer be allowed to start a hand-over on its own once you have approved the first one, or always only propose?
