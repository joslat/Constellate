# Submission drafts

Drafts for the owner, written on 5 December 2026. Nothing here is submitted. The owner approves
the script (task V1) and pastes the Devpost text (C3). Every number below comes from the
committed stores; the query file is named beside it.

## Video script

Third draft, 5 December 2026. The owner decided to skip the live take, so the story is told by the recorded run
of 18 November, replayed in the browser explorer, and the desktop app appears in its own recordings. A first cut
exists: 1:48, captions burned in, no sound yet. Two minutes is the limit in the rules. The final wording is fixed
in task V1.

**The arc.** The video opens on a question no tool answers today, shows the product answering it, and closes on
the same picture with the answer drawn in. The hook and the last shot are the same green check.

| Time | Picture | Caption on screen |
| --- | --- | --- |
| 0:00 | Built opening. One green check, alone; amber marks light around it; nothing answers; then the white line draws from the check to the words, and the name appears with "Built with Relate" | `24 of 24 rows · passed` · **Which instruction made this pass?** · **And what is still built on the one you replaced?** · Git cannot say. Your agent does not remember. · **Constellate** · Git blame for the instructions you give your coding agents. |
| 0:21 | Desktop app: Memory Navigator draws the ledger as a graph | **Every instruction, kept word for word.** |
| 0:24 | Desktop app: the Timeline | **Every session, tied to the words it received.** |
| 0:27 | Desktop app: the Workspace replay, the amber marks arrive | **Change a rule. See what went stale.** |
| 0:31 | The browser explorer replays the recorded run, whole page, the Cypher beside the drawing | One real run, replayed in a browser tab. **An agent builds on a rule nobody stated.** |
| 0:37 | The first check appears, failed | Its check fails: **23 of 24 rows.** |
| 0:39 | Step "1 Proposal waits": the amber dashed diamond | Another agent proposes a rule. **It can propose. It cannot decide.** |
| 0:42 | Step "2 Rule changed": two sessions turn amber | The owner approves one sentence. **Two sessions still hold the old rule.** |
| 0:45 | The fourth session starts and receives revision 2 | A fresh agent receives the new rule and fixes the file. |
| 0:47 | Step "3 Fix passes": the white path lights | **24 of 24.** The white line runs from the passing check back to the approved sentence. |
| 0:52 | Desktop app: the passing check is selected and the path lights | The desktop app writes this ledger while your agents work. **Five hops, check to sentence.** |
| 0:58 | Card, four tiles: directory store, Markdown store, single file, WebAssembly | **One database. Four shapes.** Relate is the only database in Constellate. |
| 1:05 | Title, the largest type in the video | **Then we pointed it at real history.** |
| 1:07 | The constellation of this repository; the amber fan opens under the replaced rule | Three weeks of coding agents building this entry: **1,102 commits, 47 rules.** Then: One rule changed on 17 November. **233 files** were changed only under the old one, and never since. |
| 1:17 | The constellation of relatedb/relate; the Toolchain finding opens | Then **Relate's own repository**: 1,163 commits, 22 agent rules, 67 revisions of their words. Then: Its Toolchain rule moved from Rust 1.88 to 1.99. **537 of 2,571 Rust files** were last changed while the old words stood. |
| 1:31 | The page's Cypher box on Relate's repository: Run, then ten rows | Every picture is a Cypher query. **Run it in the tab.** Then: Relate's WebAssembly build, on all 14,855 entries: its most rewritten rule has **8 revisions in 24 days.** |
| 1:40 | Built close. The first picture again; this time the white line draws from the check to the sentence | **Which instruction made this pass? Now you can ask.** Then the repository address and "Built with Relate by Neo4j" |

**What carries each score.**

- *Relate and connected context (30).* From 0:21 on, every picture is a graph read from a Relate store. Cypher is
  on screen from 0:31 to 0:52 and again at 1:31, where Relate itself runs in the page. The four storage modes are
  at 0:58.
- *Functionality (25).* 0:21 to 0:58 is the real app and the real page, on a real recorded run.
- *Usefulness (20).* The two questions of the opening are the use; 0:42 and 0:47 answer them.
- *Creativity (10).* 1:05 to 1:40: the product's question asked of real history, this repository's and then
  Relate's own, with findings nobody planted.

**How it is made.**

- The opening and the close are built from the logo's vector marks (`docs/images/brand/intro/`), so the first and
  the last picture match exactly.
- The desktop app clips are recordings of the app's own window on 5 December 2026, replaying the public recording.
- The explorer clips are the real page, filmed frame by frame in a headless browser. In the clip at 1:31 the page
  ran on the real clock, so the times it prints are measured ones.
- Captions and the two cards are typeset. Every number in them is stated in the README, where
  `tools/submission/Test-Submission.ps1` reads it back from the stores.
- No sound yet. The rules ask for permission for music; the owner chooses a licensed track, a voice, or neither.
- The Relate mark appears whole and still, as Neo4j publishes it.

**Lines to choose from, for the owner.**

- Hook, alternative: "You gave your agent an instruction three weeks ago. Is it still following it, or the one
  before?"
- Statement, alternative: "Agents forget. The graph does not."
- Close, alternative: "Every result has a sentence behind it. Constellate keeps the path."

**What is not in the cut.** No live take: the sentence in the recorded run was proposed by an agent and approved
by the owner, and the video says "approves", never "types". Neo4j Browser and the `.mind` Markdown files are not
shown, because no real capture of them exists; the Markdown store is named on the card only.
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
- Five single-file `.rl` stores made with `relate clone` and committed to the repository: the
  recorded loop (49 nodes, 33 relationships), the build of the repository itself, read from
  Git (2,953 nodes, 11,787 relationships), and the instruction history of three public
  repositories, Relate's own among them.
- Relate's own MCP server, so a judge's agent can query the store with no code of ours.
- Relate's WebAssembly build, so the explorer runs Cypher in the browser.

**Constellate on Constellate.** Coding agents built this entry in three weeks under rules
that changed. We read our own Git history into the same shape and asked the product's
questions of it. 233 files were made under a rule we replaced on day two and never touched
since; 115 are code and tests. 584 of 1,102 commits changed only documentation, which made us change our plan. A
lean-delivery rule entered the brief on 29 November, and the share of documentation-only
commits went up after it, from 50% to 58%: the graph shows what was in the brief, not whether
it was followed.

**In other people's repositories.** Agent instructions now live in Git and change, while the
code written under the old words stays. One script reads any such repository into a Relate
store: each heading of `AGENTS.md` or `CLAUDE.md` is a rule, each change of its words a
revision, each commit linked to the words that stood when it was made. No person is stored.
In Relate's own repository, the Toolchain rule went from Rust 1.88 to 1.99 on 24 November;
537 of the 2,571 Rust files in the tree were last changed while the old words stood. The
count says when files last changed, nothing more.

**Try it.** Open the explorer in a browser, on Relate's own repository:
https://joslat.github.io/Constellate/explore/?repo=relate . Query a shipped store with one
`relate` line. Point your own agent at it. Run the recorded replay with no key. The README
gives each step.

**Challenges.** When the build began, on Relate 1.0.1, Relate had no .NET package, so the app
talks Bolt to a `relate serve` child process with the Neo4j driver; Relate's own .NET client
arrived later in November and the app has not moved to it. Relate 1.0.1 rewrote a `.rl` file when it opened
it without `--read-only`, which we learned when a check caught it; 1.5.0 no longer does. Recording what a coding agent was given, without claiming what it did with it, set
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
