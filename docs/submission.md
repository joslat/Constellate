# Submission drafts

Drafts for the owner, written on 5 December 2026. Nothing here is submitted. The owner approves
the script (task V1), records the live take (V2), and pastes the Devpost text (C3). Every
number below comes from the committed stores; the query file is named beside it.

## Video script

Two minutes at most. Captions burned in. Voice-over lines are final wording candidates; the
shots name where the footage comes from.

| Time | Shot | Voice-over |
| --- | --- | --- |
| 0:00 | The constellation page, opening on the amber field ([explore](https://joslat.github.io/Constellate/explore/)) | Every point is a commit a coding agent made for this entry. The stars above are the rules they worked under. One rule changed on day two. The amber is what was built before it did. |
| 0:14 | Title card: Constellate. Git blame for the instructions you give your coding agents. | Constellate. Git blame for the instructions you give your coding agents. |
| 0:20 | Desktop app, live take: session 1 writes the importer; the rule above it is marked as an assumption | An agent works from a rule nobody stated. Constellate records which rule each session was given. |
| 0:32 | The check fails: 23 of 24 rows, row 17 missing. A second session proposes a rule; it waits | A check fails. Another session proposes a rule, with the check as evidence. It can propose. It cannot decide. |
| 0:46 | The owner types the sentence in the composer and sends it | You state the rule in your own words. They are kept as typed. |
| 0:56 | The first screen: "You changed one rule. Here is who still holds the old one, and what they made." Then the query in a terminal ([01](../demo/queries/01-stale-work.cypher)) | One Cypher query finds who still holds the old rule, and what they made with it. |
| 1:08 | A fresh session starts with the task id only, reads the rule, fixes the importer; 24 of 24 | A fresh session was told nothing. It received the rule from the store and fixed the code. |
| 1:20 | Select the passing check; the path lights to the sentence. "Five hops." | From a passing result back to your sentence, in five hops. |
| 1:30 | Back to the constellation: pick the first-harness rule; the fan and the count | The same query on our own build. 233 files were made under a rule we replaced and never touched since. 115 are code, and the largest group is the Copilot recorder. |
| 1:44 | Terminal: one `relate` command on the `.rl` file; then an agent answering through Relate's MCP server ([transcript](../demo/agent/transcript.md)) | It is one Relate file. Query it with the command line, or point your own agent at it. |
| 1:54 | End card: the repository address and the explorer address | Open it yourself. |

Shots that already exist as real material: the constellation (live page), the terminal query,
the agent transcript. Shots that need the owner: the live take in the desktop app, 0:20 to 1:20.
A capture of the app's new first screen (task A4) comes from the same session.

## Devpost text

**Name.** Constellate

**Tagline.** Git blame for the instructions you give your coding agents.

**Inspiration.** Coding agents forget, and worse, they work from rules nobody stated. When a
check fails, nobody can say which rule the code was written under. When you change a rule,
nobody can say which work is now wrong. Those are questions about relationships: who received
which words, what they made with them, and what checked it.

**What it does.** Constellate keeps a ledger in a Relate store. Each time a session is given
a rule, the graph records which session, which revision of the rule, when and how. An agent
can propose a rule; it becomes a rule only when you approve it, and the sentence is kept word
for word. Change a rule, and one Cypher query shows every session that still holds the old
one, with the files it wrote and their checks. Select a passing check, and a path runs back to
your sentence in five hops. A desktop app draws this as it happens and replays a recorded run
with no API key.

**How we used Relate.** Relate is the only database.
- A directory store held open by `relate serve`, reached over Bolt from .NET with the Neo4j
  driver. The host is the only writer and writes fixed Cypher with parameters.
- Approved rules exported as a Markdown store, so a rule travels with `git clone`.
- Two single-file `.rl` stores made with `relate clone` and committed to the repository: the
  recorded loop (49 nodes, 33 relationships) and the build of the repository itself, read from
  Git (2,953 nodes, 11,787 relationships).
- Relate's own MCP server, so a judge's agent can query the store with no code of ours.
- Relate's WebAssembly build, so the explorer runs Cypher in the browser.

**Constellate on Constellate.** Coding agents built this entry in three weeks under rules
that changed. We read our own Git history into the same shape and asked the product's
questions of it. 233 files were made under a rule we replaced on day two and never touched
since. 584 of 1,102 commits changed only documentation, which made us change our plan. A
lean-delivery rule entered the brief on 29 November, and the share of documentation-only
commits went up after it, from 50% to 58%: the graph shows what was in the brief, not whether
it was followed.

**Try it.** Watch the video. Click the explorer:
https://joslat.github.io/Constellate/explore/ . Query the store with one `relate` command.
Run the recorded replay with no key. The README gives each step.

**Challenges.** Relate has no .NET surface, so the app talks Bolt to a child process. Relate
rewrites a `.rl` file when it opens it without `--read-only`, which we learned when a check
caught it. Recording what a coding agent was given, without claiming what it did with it, set
the wording of every label on screen.

**What we are proud of.** The path from a passing check to the exact sentence a person approved.
A store a judge can open with one command. Checks on Windows, Linux and macOS. An entry that
says what it does not know.

**What is next.** Attach the build's own sessions, so the graph records deliveries and not
only what was in the tree. Question-shaped tools for agents on top of Relate's MCP server.

**Built with.** Relate by Neo4j 1.0.1, Cypher, the Neo4j driver for .NET, .NET 10, C#,
Avalonia, the MCP SDK for C#, PowerShell, `@relate/relate-wasm`.

**Tools statement.** Relate capabilities: Cypher with path patterns, `relate serve` (Bolt and
MCP), directory, Markdown and single-file stores, `relate clone`, unique constraints, vector
search, the WebAssembly build. Third-party: AgentMemory 2.3.1 and AgentEval 1.0.0-rc.2 (the
author's earlier packages, used as published), Avalonia, Skia. AI tools: Claude, Codex and
GitHub Copilot designed and wrote the entry, and are also the harnesses it observes. Details:
`docs/reuse.md`.

**Links.** Repository: https://github.com/joslat/Constellate . Explorer:
https://joslat.github.io/Constellate/explore/ . Video: added by the owner.

## Open before submitting

- The owner re-reads the Devpost rules (task R3): deadline, video length limit, required
  fields. The text above assumes a two-minute limit and the five criteria recorded on
  25 November.
- The desktop app is verified on Windows only. The store queries and the keyless replay pass
  on Windows, Linux and macOS runners.
