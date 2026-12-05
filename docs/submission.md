# Submission drafts

Drafts for the owner, written on 5 December 2026. Nothing here is submitted. The owner approves
the script (task V1) and pastes the Devpost text (C3). Every number below comes from the
committed stores; the query file is named beside it.

## Video script

Fifth draft, 5 December 2026: the fourth cut. Two independent reviewers watched earlier cuts cold and scored them
from the video alone: 63 of 100 for the first cut, 67 for the third. This cut was made from the second report. It
runs 1:56, with captions burned in and no sound yet. Two minutes is the limit in the rules. The final wording is
fixed in task V1.

**The arc.** The video opens on two questions no tool answers today, shows the product answering each with a
query whose rows are on screen, and closes on the first picture with both answers drawn in.

| Time | Picture | Caption on screen |
| --- | --- | --- |
| 0:00 | Built opening, 15.65 s. One green check with `check passed · 24 of 24 rows`; two amber sessions light, one with a file; the white line draws from the check to the words; the name; "Built with Relate" | **Which instruction is behind this pass?** · **And what was made under the one you replaced?** · **Constellate** · Git blame for the instructions you give your coding agents. |
| 0:16 | The browser explorer, whole page: the recorded run begins to replay | One recorded Claude Code run, **replayed in a browser tab.** |
| 0:19 | The same take, cropped to the drawing: the assumed rule, its delivery, the first file | A session receives **an assumption nobody approved**, and writes ImportBatch.cs. |
| 0:23 | The failed check lands; the replay is paused on it | The crash-recovery check: **23 of 24 rows.** Row 17 is missing. |
| 0:28 | Step "1 Proposal waits": the amber dashed diamond | Another agent proposes a rule. **It can propose. It cannot decide.** |
| 0:33 | Step "2 Rule changed": the sentence is approved; two sessions turn amber | The owner approves one sentence, and it becomes the rule. **Two sessions received only the old one.** |
| 0:39 | The page's Cypher box, enlarged: `01-stale-work.cypher`, whole, read for five seconds | Who received only a replaced revision? **One MATCH over SUPERSEDES.** |
| 0:45 | Run; two rows come back under the query | **Two rows.** The Importer: check failed, row 17 missing. The Proposer: no file. |
| 0:52 | Back to the drawing: a fourth session receives revision 2 | A new session receives the approved rule. |
| 0:55 | Its check passes | **Its check passes: 24 of 24.** |
| 0:58 | The white path lights | The white line: **five hops** from the check to the approved sentence. |
| 1:02 | Desktop app, Memory Navigator, scope Session: the Fixer's graph, with the relationship names on the lines | The desktop app, on the same run: **one session, what it received and produced.** |
| 1:07 | Title, the largest type in the video | **Then we asked Git history the same question.** |
| 1:10 | The constellation of relatedb/relate; the Toolchain finding opens | **Relate's own repository:** 22 agent rules, 67 revisions. A small standing line: From Git alone: which words stood at each commit, not who received them. Then: 24 November: Toolchain rule, Rust 1.88 to 1.99. **Amber: last changed under the old words.** 537 of 2,571 Rust files. |
| 1:22 | The Cypher box, enlarged, on Relate's repository: the query, Run, the rows | **Relate's WebAssembly build** runs the same pattern in this tab: 8 revisions of one rule. Then: Most rewritten: **Merge bar and review-loop bounds.** 8 revisions, 6 to 30 November. |
| 1:32 | The constellation of this repository; the amber fan | Our own build: 17 November, Copilot to Claude Code. **233 files** were changed only before that. The same standing line. |
| 1:39 | Card: four tiles, names only | **One database. Four shapes.** Directory store over Bolt · Markdown store · single `.rl` file · WebAssembly. |
| 1:43 | Built close, 13.5 s. The first picture again; the line draws to "the sentence you approved"; two amber marks | **The sentence you approved.** · **Under the old rule: two sessions, one file.** · **Now you can ask.** · joslat.github.io/Constellate/explore, in a browser tab, nothing to install · the repository address · Built with Relate by Neo4j |

**What carries each score.**

- *Relate and connected context (30).* The headline query is whole, enlarged and still for five seconds at
  0:39, then runs with its two rows under it. Relate's WebAssembly build runs twice on screen, on the real clock
  (0:45 and 1:24). The explorer's address is held for five seconds in the last shot.
- *Functionality (25).* 0:16 to 1:07 is the real page and the real app, on a real recorded run.
- *Usefulness (20).* The two questions of the opening are the use; 0:33 to 1:02 answers both.
- *Creativity (10).* 1:07 to 1:39: the same question asked of Git history, Relate's own first.

**What the two reviews changed.** Both reports are in the video kit (`review/`). In short:

- The stale-work query and its rows were missing from the first cut; they are now the centre of the story, and
  after the second review the query is read before it runs.
- The opening lit six amber marks; the run has two sessions and one file, and the opening and the close now draw
  exactly that. "Made this pass" became "is behind this pass", and "Git cannot say" is gone.
- Captions asked up to 5.5 words a second. The replay is now paused on its beats, as a presenter would, and no
  caption asks more than about 3.
- "Your words" on the page became "Approved sentence"; "what they made with it" became "what they made"; the
  page's own summary of the run now says what was recorded.
- The drawing moved by one line when a step's longer sentence appeared. That was the page; its caption box now
  keeps one height.
- Relate's repository comes before this one, and both Git pictures carry the README's caveat.

**Open, the owner decides.** The second reviewer's first suggestion is to open on Relate's own repository (the
amber fan and "Relate's AGENTS.md changed its Toolchain rule on 24 November") and shorten the logo. It also asks
for a terminal shot of the one-line command, and for the goose finding in place of our own build.

**How it is made.**

- The opening and the close are built from the logo's vector marks (`docs/images/brand/intro/`).
- The desktop app clip is a recording of the app's own window on 5 December 2026, replaying the public recording.
- The explorer clips are the real page, filmed frame by frame in a headless browser. The replay was filmed with
  the page's own Play button pressed to pause and go on. In the two query clips the page ran on the real clock,
  so the times it prints are measured ones.
- Captions and the two cards are typeset. Every number in them is stated in the README, where
  `tools/submission/Test-Submission.ps1` reads it back from the stores.
- No sound yet. The rules ask for permission for music; the owner chooses a licensed track, a voice, or neither.
- The Relate mark appears whole and still, as Neo4j publishes it.
- Everything is in the video kit on the owner's machine: sources, plates without captions, the cut list, the
  caption files and the script that joins them.

**Lines to choose from, for the owner.**

- Opening, alternative: "You changed a rule for your coding agents. What was made under the old one?"
- Opening, alternative: "One rule in Relate's AGENTS.md has had 8 revisions since 6 November. Which code was written
  under which?"
- Close, alternative: "Every result has a way back. Open it in a tab."

**What is not in the cut.** No live take. Neo4j Browser, the `.mind` Markdown files, a terminal running the
one-line command and an agent on Relate's MCP server are not shown, because no recording of them exists; the
Markdown store is named on the card only. The goose finding, where two instruction files disagree, is in the
README and the explorer but not in the video.
## Devpost text

**Name.** Constellate

**Tagline.** Git blame for the instructions you give your coding agents.

**Inspiration.** Coding agents forget, and worse, they work from assumptions nobody approved.
When a check fails, nobody can say which rule the code was written under. When you change a
rule, nobody can say what was made under the old one. Those are questions about relationships:
who received which words, what they made, and what checked it.

**What it does.** Constellate keeps a ledger in a Relate store. Each time a session is given
a rule, the graph records which session, which revision of the rule, when and how. An agent
can propose a rule; it becomes a rule only when you approve it, and the sentence is kept word
for word. Change a rule, and one Cypher query shows every session that still holds the old
one, with the files it wrote and their checks. Select a passing check, and a path runs back to
the sentence you approved, in five hops. A desktop app draws this as it happens. A browser page
replays a recorded run step by step, with nothing to install and no key, and shows the Cypher
behind every picture.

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
questions of it. On 17 November the first harness changed; 233 files were changed only before
that and never since; 115 are code and tests. 584 of 1,102 commits changed only documentation, which made us change our plan. A
lean-delivery rule entered the brief on 29 November, and the share of documentation-only
commits went up after it, from 50% to 58%: the graph shows what was in the brief, not whether
it was followed.

**In other people's repositories.** Agent instructions now live in Git and change, while the
code written under the old words stays. One script reads any such repository into a Relate
store: each heading of `AGENTS.md` or `CLAUDE.md` is a rule, each change of its words a
revision, each commit linked to the words that stood when it was made. No person is stored.
In Relate's own repository, the Toolchain rule went from Rust 1.88 to 1.99 on 24 November;
1,452 files were last changed while the old words stood, 537 of them among the 2,571 Rust
files in the tree. In block/goose, two instruction files describe the system keyring
differently; 370 commits were made while both texts stood. The counts say what the instruction
files held when files last changed, nothing more.

**Try it.** Open the explorer in a browser, on Relate's own repository:
https://joslat.github.io/Constellate/explore/?repo=relate . Watch the recorded run replay:
https://joslat.github.io/Constellate/explore/#loop . Query a shipped store with one `relate`
line. Point your own agent at it. Run the recorded replay in the desktop app with no key. The
README gives each step.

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

**Built with.** Relate by Neo4j (1.0.1 for the app and the stores, 1.5.0 in the browser), Cypher, the Neo4j driver for .NET, .NET 10, C#,
Avalonia, the MCP SDK for C#, PowerShell, `@relate/relate-wasm`.

**Tools statement.** Relate capabilities: Cypher with path patterns, `relate serve` (Bolt and
MCP), directory, Markdown and single-file stores, `relate clone`, unique constraints, vector
search, the WebAssembly build. Third-party: AgentMemory 2.3.1 and AgentEval 1.0.0-rc.2 (the
author's earlier packages, used as published), Avalonia, Skia. AI tools: Claude, Codex and
GitHub Copilot designed and wrote the entry, and are also the harnesses it observes. Details:
`docs/reuse.md`.

**Links.** Repository: https://github.com/joslat/Constellate . Explorer:
https://joslat.github.io/Constellate/explore/?repo=relate . The recorded run, replayed:
https://joslat.github.io/Constellate/explore/#loop . Video: added by the owner.

## Open before submitting

- The rules page was re-read on 5 December (task R3): a video of at most two minutes or a link
  to a working demo, a public repository with the topic `relate` until 17 December, and the
  five criteria used above. The owner pastes this text and checks the form's fields.
- The explorer and repository links above work only once the repository is public (task S0).
- The desktop app is verified on Windows only. The store queries and the keyless replay pass
  on Windows, Linux and macOS runners.
