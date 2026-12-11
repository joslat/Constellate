# Submission draft: the Devpost text

The text for the Devpost form. Its numbers are read back from the stores by
`tools/submission/Test-Submission.ps1`, which fails if this page and the stores disagree.

## Devpost text

**Name.** Constellate

**Elevator pitch.** Stop repeating yourself to your coding agents. Tell it once how you work: every
session gets it, an Overseer keeps them going on your say-so, and Relate remembers who was told what.

**About the project**, as it is live on Devpost (checked character for character on 11 December; only its headings are one level down here):

### Inspiration

I am a dreamer. This time I dreamed a bit big, and almost didn't make it. Every day I told my coding agents the same things: continue. Apply the practices I like, again. Tell me where you are. Work the way I asked. Show me why you decided that. They forget, and they work from assumptions nobody approved. So I built a maker of makers: a harness that drives the coding harnesses. It remembers what I like and how I want things, and keeps the agents working to the end, only with my permission. With Constellate, you tell it once.

### What it does

A desktop app, three pillars, each with what works today and what comes next.

- **The One Harness.** It starts your coding agents and watches them work. Today it drives Claude Code: sessions with their roles and models, the rules they receive over MCP, every file they write and the checks on it. Each session's tool calls are drawn as it works, in Starchart, a visual notation for coding agents at work that I hadn't seen before. Click a mark and the chat scrolls to that moment; rewind, and the workspace replays from the ledger. Copilot and Codex are next.
- **Shared memory, at every level.** Say a rule, a preference or a practice in the chat. The session proposes it, and it becomes memory only when you approve it; your words are kept as typed. Every later session receives it: for one task, for the workspace, or for you. Personal items live in your own Relate store, which reaches sessions in every workspace. The Memory view shows what is kept at each level and who received it, as a list or as the graph. Measured: with your four items in memory, 5 of 5 runs wrote unit tests, and 4 of 5 also wrote an integration test. Without them: 1 of 5 and 0 of 5. All 10 runs loaded Relate; only the tests differed. Five runs a side is small, and the measurement says so.
- **The Overseer, on a leash.** When a session stops with steps of its plan still open, the Overseer sends the next step, quotes your practices and asks where the tests are. You give it permission once, in Settings, for a workspace or a session, and you can take it back. Each message is recorded as sent on your behalf. In the recorded walkthrough it kept two sessions going by itself, with five follow-ups and then two, until every step of the plan was ticked. (A script operated the app and gave the permission, in my words, on my instruction.) It stops and asks you, with Continue or Take over, when three follow-ups in a row bring no new tick, and after every ten.
- **The ledger underneath.** Change a rule, and one Cypher query shows every session that received only the old one, with the files it wrote and their checks. Select a passing check, and a path runs back to the sentence you approved, in five hops; the app shows that Cypher and runs it on Relate on a click.

In the walkthrough, Constellate's agents built a small Relate app live: "What can I cook?", its recipes in a Relate graph, queried with Cypher in the browser. Then a second session added a feature, and a second project received my practices without being told.

### How we built it, and how we used Relate

Relate is the only database.

- Each workspace's ledger is a directory store held open by `relate serve`, reached over Bolt from .NET with the Neo4j driver. The mind host is the only writer and writes fixed Cypher with parameters; no model sits in the write path.
- Your personal memory is a second Relate store in your home folder, read into every workspace.
- Approved rules are exported as a Markdown store, so a rule travels with `git clone`.
- Six single-file `.rl` stores made with `relate clone` and committed to the repository: the recorded loop (49 nodes, 66 relationships), the live walkthrough's memory, the build of the repository itself, read from Git (2,953 nodes, 11,787 relationships), and the instruction history of three public repositories, Relate's own among them.
- Relate's own MCP server, so a judge's agent can query the store with no code of ours.
- Relate's WebAssembly build, so the explorer runs Cypher in the browser, and so do the pages Constellate's agents build.

**Constellate on Constellate.** Coding agents built this entry in three weeks under rules that changed, so we turned Constellate on its own Git history. When the coding harness changed, what did we leave behind? One query answers it: 233 files, 115 of them code and tests, last touched before the change and never again. In any repository they would just be files; here the graph knows which rule each one was made under, so you know where to look first. It also showed where the effort went: 584 of 1,102 commits changed only documentation, which made us change our plan. A lean-delivery rule entered the brief, and the share of documentation-only commits still went up after it, from 50% to 58%. The graph shows what was in the brief, not whether it was followed.

**In other people's repositories.** Agent instructions now live in Git, and they change. But code last changed under the old words stays in the tree. One script reads any repository like this into a Relate store. Each heading of `AGENTS.md` or `CLAUDE.md` becomes a rule, each change to its words a revision, and each commit is linked to the words in place when it was made. No person is stored. One query finds this without being told what to look for: two rules of Relate's own `AGENTS.md` name `relate-core/src/preview.rs`, a file that is gone from the tree. 156 commits were made after that while the rules still named it. The same file lists `lab fs-to-graph` among the CLI's commands; the CLI's command words have no `lab`. It says 8 light crates where the CI file names 9. In block/goose, the Copilot instructions list `cargo test --jobs 2` where CI runs `cargo test --locked`. In browser-use we found nothing. The counts show what the instruction files said when the code last changed, nothing more.

### Challenges we ran into

When the build began, on Relate 1.0.1, Relate had no .NET package. So the app talks Bolt to a `relate serve` child process with the Neo4j driver. Relate's own .NET client arrived later, and the app has not moved to it. Relate 1.0.1 rewrote a `.rl` file when it opened it without `--read-only`; 1.5.0 no longer does. We learned that when a check caught it. Recording what a coding agent was given, without claiming what it did with it, set the wording of every label on screen.

### Accomplishments that we're proud of

Telling it once: a practice said in one chat, approved, and received by every later session, in this workspace and the next. The Overseer keeping the work going, on a leash. The path from a passing check to the exact sentence a person approved. A store a judge can open with one command. An entry that says what it does not know.

### What we learned

A coding agent's memory is only as good as the record of who was given what. Drawing only what was observed, and saying "it was given" instead of "it obeyed", made the product honest and the graph useful.

### What's next for Constellate

Copilot and Codex driven live, beside Claude Code. Live mode on a Mac: it runs on a rented Mac mini with real Claude Code sessions, and I'm fixing what it finds. Lessons as a kind of memory, and memory across harnesses. The Overseer making good use of your subscriptions, with finer permissions. Question-shaped tools for agents on top of Relate's MCP server.

### Try it

- Watch: the two-minute film https://youtu.be/N8Gh-6vIb40; the 11-minute fast track https://youtu.be/VALbFQPISd4; the full walkthrough at your own pace https://youtu.be/WHOOaZE6PFk.
- Open the explorer in a browser, on Relate's own repository: https://getconstellate.dev/explore/?repo=relate
- Query a shipped store with one `relate` line, or point your own agent at it.
- Run the recorded replay in the desktop app with no key. On Windows, `pwsh demo/live.ps1 -Workspace <your Git folder>` starts the app live on your own project with your own Claude Code. On a Mac, `./constellate --live` in the download's folder does the same (`docs/beta-testing.md`). The README gives each step, `docs/setup-windows.md` starts from a clean PC, and Walk along with me (`docs/walkthrough/README.md`) goes from install to the Overseer at work.
- Or leave it to your agent: in a clone, type `/constellate-setup` in Claude Code or Copilot, or `$constellate-setup` in Codex. It checks what you have and asks before it installs, opens or runs anything (`docs/setup-with-your-agent.md`).
- Downloads for Windows, Linux and macOS: https://github.com/joslat/Constellate/releases/latest

### Papers

Six preprints on Zenodo go deeper: [the system](https://zenodo.org/records/25028883), [Starchart](https://zenodo.org/records/25055271), [the delivery ledger](https://zenodo.org/records/25055470), [an epistemic contract for observing agents](https://zenodo.org/records/25055381), [a study plan on how long agent instructions stay wrong](https://zenodo.org/records/25046072), and [an experience report on building this entry](https://zenodo.org/records/25055331).

**Built with.** Relate by Neo4j (1.0.1 for the app and the stores, 1.5.0 in the browser), Cypher, the Neo4j driver for .NET, .NET 10, C#,
Avalonia, the MCP SDK for C#, PowerShell, `@relate/relate-wasm`.

**Tools statement.** Relate capabilities: Cypher with path patterns, `relate serve` (Bolt and
MCP), directory, Markdown and single-file stores, `relate clone`, unique constraints, vector
search, the WebAssembly build. Third-party: AgentMemory 2.3.1 and AgentEval 1.0.0-rc.2 (the
author's earlier packages, used as published), Avalonia, Skia. AI tools: Claude, Codex and
GitHub Copilot designed and wrote the entry; Claude Code is also the harness the app drives live.
Details: `docs/reuse.md`.

**Try it out** (the form's links). https://github.com/joslat/Constellate and https://getconstellate.dev .

**Links.** Repository: https://github.com/joslat/Constellate . Explorer:
https://getconstellate.dev/explore/?repo=relate . The recorded run, replayed:
https://getconstellate.dev/explore/#loop . The downloads: https://github.com/joslat/Constellate/releases/latest . The film: https://youtu.be/N8Gh-6vIb40 . Walk along with me: https://youtu.be/VALbFQPISd4 (11 minutes) and https://youtu.be/WHOOaZE6PFk (20 minutes).

## Open before submitting

- The rules page was re-read on 5 December (task R3): a video of at most two minutes or a link
  to a working demo, a public repository with the topic `relate` until 17 December, and the
  five criteria used above. The owner pastes this text and checks the form's fields.
- The repository went public on 9 December (task S0); every link above answers logged out.
- Live mode is verified on Windows and, since 11 December, on a rented Mac mini (macOS 27); not on Linux. The app's window opened on GitHub's macOS and Linux
  runners on 9 December, replaying the recorded run. The store queries and the keyless replay pass
  on Windows, Linux and macOS runners. The explorer passes its first-visit checks in Chrome,
  in WebKit (Safari's engine) and in Firefox, on Windows, and in Safari on the rented Mac on 11 December; a phone was not tried.
- The workflow that opens the app on macOS and Linux runners and keeps a screenshot ran on
  9 December: docs/images/app/window-macos-2026-12-09.png and window-linux-2026-12-09.png.
- The live walkthrough was recorded on 7 December and rehearsed again as a fresh install on
  8 December. The film's take was made on 8 December on the wide screen (W10); its fixes reached
  `main` on 9 December after a full run alone (4,382 passed, 0 failed). The pickup take on that build,
  recorded at 01:51 on 9 December, adds Settings with no limit on messages, a new session the Overseer kept
  going by itself, Open and the page used, and the click to the chat (`tools/submission/Go-Public.ps1` and
  `Switch-Domain.ps1` run S0 and S0b on the owner's go).
- Downloads: the release workflow (`.github/workflows/release.yml`, started by hand) builds the
  Windows, Linux and both Mac downloads with the pinned Relate and the recorded run. Run it after
  S0; the release link is in "Links" above. Only downloads built by that workflow are published.
- Changed on Devpost after submitting, on 9 December: the elevator pitch (above), and "Try it out"
  holds two links, the repository and getconstellate.dev.
- After S0b, replace the `joslat.github.io/Constellate` addresses above with
  `https://getconstellate.dev`, and check the old address still reaches the site.
- The desktop app drives Claude Code live today; Copilot and Codex are next. Keep that wording in
  the form.
