# Submission drafts

Drafts for the owner, written on 5 December 2026. Nothing here is submitted. The owner approves
the script (task V1), records the live take (V2), and pastes the Devpost text (C3). Every
number below comes from the committed stores; the query file is named beside it.

## Video script

Second draft, 5 December 2026, after the owner's direction: value first, in few strong words; then the product
live; Relate and graphs in every shot; creativity loud; a question at the start that the end answers. Two minutes
is the limit in the rules; this runs 1:58. The final wording is fixed in task V1, once the views stop changing.

**The arc.** The video opens on a question no tool answers today, shows the product answering it, and closes on
the same picture with the answer drawn in. The hook and the last shot are the same green check.

| Time | Picture | On screen | Voice-over |
| --- | --- | --- | --- |
| 0:00 | Black. One green check fades up, alone | `24 of 24 rows · passed` then, typed under it: **Which instruction made this pass?** | Your agent's check just passed. Which of your instructions made it pass? |
| 0:06 | Amber marks light around the check, one by one | **And what is still built on the one you replaced?** | And when you changed your mind last week: what is still built on the old one? |
| 0:11 | The marks hold. Nothing answers | Git cannot say. Your agent does not remember. | Git can't say. Your agent doesn't remember. |
| 0:14 | The opening animation, cut to five seconds: the white line draws from the check back to your words; the name; "Built with Relate" | **Constellate** · Git blame for the instructions you give your coding agents. | Constellate. Git blame for the instructions you give your coding agents. |
| 0:20 | Three short clips of the app's graphs drawing in (Workspace, Timeline, Memory Navigator), one statement each | **Every instruction, kept word for word.** / **Every session, tied to the words it received.** / **Change a rule. See what went stale.** | Every instruction, kept word for word. Every session, tied to the words it received. Change a rule, and see what just went stale. |
| 0:32 | Live take in the desktop app, the window tilted a few degrees and drifting slowly. Session 1 writes the importer; the rule above it is marked as an assumption; the check fails | 23 of 24 rows · row 17 lost | Watch. An agent builds on a rule nobody stated. The check fails. |
| 0:41 | A second session proposes a rule. The amber diamond waits | It can propose. It cannot decide. | Another agent proposes a fix to the rule. It can propose. It cannot decide. |
| 0:47 | The owner types one sentence in the composer and sends it. The rule changes | Your sentence becomes the rule, as typed. | You decide. One sentence, kept exactly as you typed it. |
| 0:54 | The amber marks light: two sessions received the replaced rule. The Cypher of query 01 slides in beside the graph | `MATCH … -[:RECEIVED]-> … -[:INCLUDES]-> (old)` · 2 rows | One Cypher query: who still holds the old rule, and what they made with it. |
| 1:02 | A fresh session starts with a task id only, receives the rule, fixes the importer | 24 of 24 rows | A fresh agent is told nothing. It receives the rule from the graph, and fixes the code. |
| 1:09 | Select the passing check. The white path lights hop by hop to the sentence | **Five hops.** Check → file → session → delivery → rule → your sentence | And the question we started with? Five hops, from the passing check back to your sentence. |
| 1:17 | Three panels, each a real capture: the working store over Bolt, the `.mind` Markdown files in a pull request, one `.rl` file under a terminal query | **One database. Three shapes.** Working store · Shared mind · Snapshot | Underneath, it is all Relate. A live store the app writes to. A shared mind in Markdown that travels with git clone. And one file anyone can open. |
| 1:29 | Cut to black, then the constellation sweeps in: rules as stars, commits below | **Then we pointed it at real history.** | Then we pointed it at real history. First, our own. |
| 1:32 | The constellation of this repository. Pick the first-harness rule; the amber fan opens | 1,102 commits · 47 rules. **233 files** made under a rule we replaced on day two | Three weeks of coding agents building this entry. One rule changed on day two. 233 files were made under it, and never touched since. |
| 1:39 | The repository chooser: click **relatedb/relate**. The sky redraws; the Toolchain finding opens | **Relate's own repository.** 537 of 2,571 Rust files last changed while `AGENTS.md` still said Rust 1.88 | Then Relate's own repository. Its agent instructions moved from Rust 1.88 to 1.99. 537 Rust files were last changed while the old words stood. One query. |
| 1:47 | Three quick cuts of that store: a terminal with one `relate` line, an agent answering over Relate's MCP server, the browser running Cypher | One Relate file. Open it anywhere. | One Relate file. A terminal, your own agent, or a browser tab. |
| 1:53 | Back to the first picture: the green check, alone. This time the white line draws from it to the sentence | **Which instruction made this pass? Now you can ask.** Then the repository address and "Built with Relate by Neo4j" | Which instruction made this pass? Now you can ask. |

**What carries each score.**

- *Relate and connected context (30).* Every shot from 0:20 on is a graph read from a Relate store. The Cypher is
  on screen at 0:54, the three storage modes at 1:17, and four Relate surfaces (Bolt, CLI, MCP, the app) at 1:47.
- *Functionality (25).* 0:32 to 1:17 is one unbroken live take of the real app.
- *Usefulness (20).* The two questions at 0:00 and 0:06 are the use; 0:54 and 1:09 answer them.
- *Creativity (10).* 1:29 to 1:47: the product run on real history, its own build and then Relate's own
  repository, with findings nobody planted. The title "Then we pointed it at real history" is the largest type
  in the video.

**How it is made.**

- The opening (0:14) is built: `docs/images/brand/intro/`, rendered to video. The cold open and the last shot are
  made the same way, from the same vector marks, so the first and the last picture match exactly.
- The live take (0:32 to 1:17) is the owner's screen recording (task V2). The tilt and the slow drift are added in
  the edit, not in the app.
- The graph clips at 0:20 and the four cuts at 1:47 are screen recordings of the real views (task V3).
- Music: one track, licensed, low under the voice, with a lift at 1:29. The rules ask for permission for music.
- The Relate mark appears whole and still, as Neo4j publishes it.

**Lines to choose from, for the owner.**

- Hook, alternative: "You gave your agent an instruction three weeks ago. Is it still following it, or the one
  before?"
- Statement, alternative: "Agents forget. The graph does not."
- Close, alternative: "Every result has a sentence behind it. Constellate keeps the path."

**What is real today and what waits.** Real captures exist of the constellation, the terminal query and the agent
transcript. The app's Build history view (1:47) is being built on 5 December. Neo4j Browser (1:47) needs the
owner's click on a browser permission. The live take needs the owner. Until the new take replaces the public
recording, "as you typed it" at 0:47 is true of the take, not of the 18 November recording, where the sentence was
proposed by an agent and approved by the owner.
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
