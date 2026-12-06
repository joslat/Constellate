# Direction for the final week

Adopted by the owner on 4 December 2026. The ordered tasks are in
[submission-plan.json](submission-plan.json). This page says what changes and why.

## In one paragraph

Constellate becomes **git blame for the instructions you give your coding agents**. Change a
rule, and one Cypher query shows which work was done under the old one; the fix traces back to
the sentence you typed. The recorded loop proves the mechanism with exact words. A second store,
built from this repository's own Git history, proves it at scale. A judge can inspect both
with nothing but the `relate` binary, a browser or their own agent.

## What the assessment found

Run and measured on 4 December from `main` at `b260e39`:

| Finding | Evidence |
| --- | --- |
| The core loop is real | `demo/replay.ps1 -Recording … -Verify -Moment Passing` exits 0 in 26 s: 23 rows, the exact sentence, 24 rows |
| The store a judge would inspect is small | 49 nodes and 33 relationships on 4 December (66 from 6 December, when the event log was linked); 22 of the nodes are event-log entries |
| The hard requirements were last in a chain | Public repository, committed store, video and README waited behind D9, H10, H5 and B7 |
| The store takes a minute to ship | `relate clone` gives a 57 KB `.rl`; the proof query on it answers in 3 ms with only the `relate` binary |
| Most commits did not touch code | 576 of 1,089 commits changed only documentation; on 4 December, 124 of 194 |

Not run for the assessment: the build, the test suites, the desktop app, any model session.

The numbers in this document are the assessment's, taken on 4 December at commit `b260e39`, before the build store
existed. The store that shipped was built from `1795fbc` and holds 1,102 commits; its numbers are in the README and
in `tools/buildgraph/README.md`, and a check keeps those two in step with the store.

## The pitch

| | Words |
| --- | --- |
| Before | A shared mind for your coding agents, and a visual language to read it. |
| Now | Git blame for the instructions you give your coding agents. |

The new line names a problem a developer already has, and it is a graph problem: lineage
backward (why did this pass?) and impact forward (what is now stale?). "Shared mind" stays as
the mechanism. It is no longer the headline, because `AGENTS.md` already delivers a rule to a
fresh chat. What no other tool has is the ledger of who received which revision and what
they made with it.

## What a judge does

Four steps. Each needs less than the next, and each stands alone.

| Step | What the judge does | Needs |
| --- | --- | --- |
| Watch | The capture at the top of the README, then the two-minute video | Nothing |
| Click | The graph explorer on GitHub Pages | A browser |
| Query | One `relate` command on a committed `.rl` file, or Neo4j Browser, or their own agent | The `relate` binary |
| Run | The desktop replay, then a live loop with their own Claude Code | .NET 10 |

**The `.rl` file.** `.rl` is Relate's single-file store: the whole graph in one file a judge
can open. `relate` is Neo4j's command-line binary. One command runs Cypher on the file with no
server, no .NET and no app:

```powershell
relate -d demo/constellate-loop.rl --read-only --markdown "MATCH (c:Check {passed:true})-[:CHECKED_AGAINST]->(a)<-[:PRODUCED]-(s)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(r)-[:DERIVED_FROM]->(i) RETURN a.path, s.role, i.text"
Get-Content -Raw demo/queries/01-stale-work.cypher | relate query -d demo/constellate-loop.rl --read-only --markdown
```

**The explorer.** GitHub Pages serves the repository's `docs/` folder as a static website. The
explorer is one HTML page there. A script runs fixed queries on the committed stores and
writes small data files beside the page; the page draws them and shows the query behind what
is on screen. Nothing runs on a server. Relate also lists a browser WebAssembly build. Task X0
spends one hour finding out whether the page can open the `.rl` itself and run a judge's own
Cypher. If not, the exported files stay.

## Two stores

| Store | Holds | Size | Words |
| --- | --- | --- | --- |
| `demo/constellate-loop.rl` | The recorded loop: four Claude Code sessions, the failed and passing checks, the approval | 49 nodes, 33 relationships on 4 December (66 from 6 December) | The sentence the owner approved, kept word for word |
| `demo/constellate-build.rl` | The build of this repository, read from Git | About 2,900 nodes and 11,000 relationships (estimate; parts below are measured) | Rule text as committed |

## The build graph

**Sources.** Everything comes from the public repository, so a judge can rebuild the store
with one command.

| Label | One node for | Source | Count |
| --- | --- | --- | --- |
| `Commit` | Each commit on `main` | Git | 1,089 measured |
| `File` | Each path ever changed | Git | 1,295 measured |
| `Brief` | Each distinct state of the standing briefs: `AGENTS.md`, `docs/execution-rules.md` and `docs/build-authority.md` together | Git | About 33 |
| `Decision`, `Revision` | Each rule named in the manifest, and each change of its text | Text at a named anchor, per commit | To be measured |
| `Task`, `Track` | The tracker's tasks and tracks | `docs/progress-data.json` | 101 and 8 |
| `Record` | Each review, track or acceptance note that cites a commit | Text | 247 measured |

| Relationship | Meaning | Basis |
| --- | --- | --- |
| `(Commit)-[:PARENT]->(Commit)` | History | Git |
| `(Commit)-[:TOUCHED {status}]->(File)` | The commit changed the file | Git; 6,704 measured |
| `(Commit)-[:MADE_UNDER]->(Brief)` | That state of the briefs was in the commit's parent tree | Git; one per commit |
| `(Brief)-[:INCLUDES]->(Revision)` | The brief contained these words | Text |
| `(Revision)-[:SUPERSEDES]->(Revision)` | The text at one anchor changed | Derived from two versions |
| `(Revision)-[:INTRODUCED_BY]->(Commit)` | The commit that first carried the words | Git |
| `(Record)-[:CITES]->(Commit)` | The record names the commit's hash | Text; 850 measured |
| `(Task)-[:EVIDENCED_BY]->(Record)`, `(Task)-[:DEPENDS_ON]->(Task)` | As the tracker states | Declared in the tracker |

**Same shape as the ledger.** The build graph answers the product's two questions with the
same path shape, one level coarser.

| Ledger of a live workspace | Build graph from Git |
| --- | --- |
| `Session` | `Commit` |
| `Packet`, received from a tool | `Brief`, present in the parent tree |
| `Revision`, with the owner's `Interaction` | `Revision`, with the commit that introduced it |
| `Artifact` | `File`, through `TOUCHED` |
| `Check` | `Record` that cites the commit; later, a recorded test result |

**What it does not know.** Git records commits, not sessions: no harness, model or session is
attached to a commit. `MADE_UNDER` says a brief was in the tree, not that an agent read it.
Rule text is what an agent committed, not what the owner typed. The page and the README say
so wherever the build graph appears.

**Rules 4 and 5.** The workspace ledger keeps its rule: the mind host is its only writer. The
build graph is a separate demonstration store. A tool writes it with parameterized Cypher from
Git facts; no model supplies statement text. Task G1 asks the owner to confirm this reading.

### How the graph grows

| Level | Adds | Nodes after | Status |
| --- | --- | --- | --- |
| 0 | The recorded loop | 49 | Measured |
| 1 | Git history, briefs, rules, tasks, records | About 2,900 | Estimate from measured parts; task G2 |
| 2 | One recorded test run on the submitted commit, as one `Check` per test class | About 3,200 | Estimate; uses the baseline run of R4 |
| 3 | Real sessions from the final days, attached through the hook floor | Not known | Optional, after the core |

### The size limit

The owner stated on 5 December that Constellate performs well up to about 20,000 entries and
degrades beyond that; it is meant for short and medium tasks. We read "entries" as nodes plus
relationships in one store. Consequences:

- The build store is designed for about 14,000 entries: one `MADE_UNDER` per commit, the day
  as a property and not a node, and test results per class and not per test.
- The importer prints the store's size and fails above 20,000 entries.
- Query times are recorded at the real size (task Q1). The README states the measured size
  and says what Constellate is for: a task or a week of work, not years of history.
- The desktop app does not load the build store unless it stays well under the limit (A5).

### Findings, from the store

Counted on the store built from `1795fbc` (2,953 nodes, 11,787 relationships, 14,740 entries):

- **Stale work.** 233 files were changed only while the brief named GitHub Copilot as the first
  harness, and never after it named Claude Code. 115 are code and test files, most in the
  Copilot recorder. 306 commits were made under the old words.
- **Effort.** 584 of 1,102 commits (53%) changed only documentation; on 4 December, 125 of 195.
- **A rule in the brief is not a rule followed.** Of the 463 commits made under the
  lean-delivery rule of 29 November, 58% changed only documentation; of the 639 before, 50%.

Decision for task Q2, taken on 5 December under the owner's overnight delegation: the build
graph leads the video's opening and its "same query on our own build" beat, with the stale-work
finding. The other two are in the README and the explorer. The owner can overrule this.

## Bring your own agent

Two MCP servers work on one kind of store, and they have different jobs.

| Server | Who uses it | Tools | Writes |
| --- | --- | --- | --- |
| Relate's own, `relate serve --mcp` | A judge's agent, on a committed `.rl` | `get_schema`, `read_cypher` | Never; opened read-only |
| Constellate's mind host | Coding agents in a live workspace | `read_decision`, `list_decisions`, `read_evidence`, `propose_revision` | Yes; it is the only writer, and it has no tool that approves |

For judges we use Relate's server as it is. `demo/agent` carries the MCP entry, a short
briefing with the schema and the named queries, and a saved transcript. The agent writes its
own Cypher, which shows Relate's server doing real work on our file. Verified on 4 December:
`relate serve --database <file>.rl --mcp stdio --read-only` answers `tools/list` with those two
tools.

Question-shaped read tools on top (`what_is_stale`, `trace_to_words`) would spare the agent
the Cypher. They would also need .NET on the judge's machine and half a day of work. They are
a stretch, after the core.

## On-screen copy

The default Essential view says the story in three beats. Every caveat stays, one click away
in Full detail. Nothing false is added.

| Place | Today | Proposed |
| --- | --- | --- |
| Under the title | "Explanation: the importer writes rows and saves its position. If the position is saved before its row, a restart can skip that row. The exact rule is shown separately." | "You changed one rule. Here is what it touched." |
| Status lines | "Source: Observed · store recording", "The package declares its source and limits.", "Some exports remain unconfirmed; review Full detail." | "Recorded, not inferred. What could not be observed is listed in Full detail." |
| Main button | "Passed · 24 rows · see result and exact recorded sentence" | "Trace this result to my words" |
| Inspector | "One unique recorded path connects this result to the sentence. Associations and issuance do not prove model causality." | "Check → file → session → rule → your sentence. Five hops." with a link "What this does not prove" |
| Footer | "Above: what a session was given. Below: what it made. Issuance is not proof of model use." | "Above: what a session was given. Below: what it made." |

Task A3 makes the change and updates the affected App tests in the same commit.

## The video

Two minutes at most. Captions are burned in.

| Time | On screen | Line |
| --- | --- | --- |
| 0:00 | The constellation of the build | Every point is a commit a coding agent made for this entry. Which rule was it working from? |
| 0:12 | An agent writes the importer from an unstated rule | Agents work from rules nobody stated. Constellate records which rule each one was given. |
| 0:25 | The check fails with 23 of 24 rows; another session proposes a rule | An agent can propose. It cannot decide. |
| 0:42 | The owner types one sentence; affected work turns amber | You state the rule. One query finds what was made under the old one. |
| 1:00 | A fresh session reads the rule and fixes the importer; 24 of 24 | A fresh chat was told nothing. It read the rule and fixed the code. |
| 1:15 | The white path from the check to the sentence | Five hops from a result to your words. |
| 1:28 | The same query on the build graph, with one finding | The same query on our own build. |
| 1:45 | One `relate` command, an agent over MCP, the link | One file. Open it yourself. |

## Not now

Parked, not deleted. Their code and records stay in place, and nobody resumes them before
submission: the D9 rubric and participant study, H10 and H6 as gates, further kits and notice
review under H5, B7, C9, native macOS qualification of the app, D21, D25, C12, C7, F7, F8 and
C4. The plan file lists what covers each one this week.

## What needs the owner

Re-read the Devpost rules (R3). Confirm the build graph's labels (G1). Decide on the findings
(Q2). Check Neo4j Browser once (A2). Approve the script (V1), do the live take (V2), approve
and upload the cut (C1). Find one stranger (C2). Paste the Devpost text (C3) and submit (S2).
