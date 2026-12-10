# Submission draft: the Devpost text

The text for the Devpost form. Its numbers are read back from the stores by
`tools/submission/Test-Submission.ps1`, which fails if this page and the stores disagree.

## Devpost text

**Name.** Constellate

**Elevator pitch.** Stop repeating yourself to your coding agents. Tell it once how you work: every
session gets it, an Overseer keeps them going on your say-so, and Relate remembers who was told what.

**Inspiration.** I am a dreamer. This time I dreamed a bit big, and almost didn't make it. Every
day I told my coding agents the same things: continue. Apply the practices I like, again. Tell me
where you are. Work the way I asked. Show me why you decided that. They forget, and they work from
assumptions nobody approved. So I built a maker of makers: a harness that drives the coding
harnesses, remembers what I like and how I want things, and keeps the agents working to the end,
only with my permission. With Constellate, you tell it once.

**What it does.** A desktop app, three pillars, each with what works today and what comes next.
- **The One Harness.** It starts your coding agents and watches them work. Today it drives Claude
  Code: sessions with their roles and models, the rules they receive over MCP, every file they
  write and the checks on it. Each session's tool calls are drawn as it works, in Starchart, a
  visual notation for coding agents at work that I hadn't seen before. Click a mark and the chat
  scrolls to that moment; rewind, and the workspace replays from the ledger. Copilot and Codex
  are next.
- **Shared memory, at every level.** Say a rule, a preference or a practice in the chat. The
  session proposes it, and it becomes memory only when you approve it; your words are kept as
  typed. Every later session receives it: for one task, for the workspace, or for you. Personal
  items live in your own Relate store, which reaches sessions in every workspace. The Memory view shows what is kept
  at each level and who received it, as a list or as the graph. Measured on 8 December: with your
  four items in memory, 5 of 5 runs wrote unit tests and 4 of 5 also an integration test; without
  them, 1 of 5 and 0 of 5.
  All 10 runs loaded Relate: the difference is the tests. Five runs a side is small, and the
  measurement says so.
- **The Overseer, on a leash.** When a session stops with steps of its plan still open, the
  Overseer sends the next step, quotes your practices and asks where the tests are. You give it
  permission once, in Settings, for a workspace or a session, with no limit on messages, and you
  can take it back. Each message is recorded as sent on your behalf. Live on 7, 8 and 9 December: in the walkthrough of 7 December it
  sent seven follow-ups by itself, and on 9 December it kept a new session going on the build that ships (a script
  operated the app and gave the permission, in the owner's words, while the owner was away). When a lot are needed it asks you: it stops when three follow-ups in a row bring no new
  tick, and after every ten, with Continue or Take over (built and tested on 8 December; live run next).
- **The ledger underneath.** Change a rule, and one Cypher query shows every session that
  received only the old one, with the files it wrote and their checks. Select a passing check,
  and a path runs back to the sentence you approved, in five hops; the app shows that Cypher and
  runs it on Relate on a click.

In the walkthrough, Constellate's agents built a small Relate app live: "What can I cook?", its
recipes in a Relate graph, queried with Cypher in the browser.

**How we used Relate.** Relate is the only database.
- Each workspace's ledger is a directory store held open by `relate serve`, reached over Bolt
  from .NET with the Neo4j driver. The mind host is the only writer and writes fixed Cypher with
  parameters; no model sits in the write path.
- Your personal memory is a second Relate store in your home folder, read into every workspace.
- Approved rules exported as a Markdown store, so a rule travels with `git clone`.
- Six single-file `.rl` stores made with `relate clone` and committed to the repository: the
  recorded loop (49 nodes, 66 relationships), the live walkthrough's memory, the build of the
  repository itself, read from Git (2,953 nodes, 11,787 relationships), and the instruction
  history of three public repositories, Relate's own among them.
- Relate's own MCP server, so a judge's agent can query the store with no code of ours.
- Relate's WebAssembly build, so the explorer runs Cypher in the browser, and so do the pages
  Constellate's agents build.

**Constellate on Constellate.** Coding agents built this entry in three weeks under rules
that changed. We read our own Git history into the same shape and asked the product's
questions of it. On 17 November the first harness changed; 233 files were changed only before
that, and never since. 115 of them are code and tests. 584 of 1,102 commits changed only documentation, which made us change our plan. A
lean-delivery rule entered the brief on 29 November, and the share of documentation-only
commits went up after it, from 50% to 58%: the graph shows what was in the brief, not whether
it was followed.

**In other people's repositories.** Agent instructions now live in Git, and they change. But
code last changed under the old words stays in the tree. One script reads any repository like
this into a Relate store. Each heading of `AGENTS.md` or `CLAUDE.md` becomes a rule, each change
to its words a revision, and each commit is linked to the words in place when it was made. No person is stored.
An agent then compared the words with each repository's own files, a second agent tried to
refute every hit, and each survivor is shipped as a quote, a count from a committed query and
the git command that shows what the tree has. One query finds this without being told what to look for: two
rules of Relate's own `AGENTS.md` name `relate-core/src/preview.rs`, a file that is gone from the tree since
2 December 2026. 156 commits were made after that while the rules still named it. The same file lists `lab fs-to-graph`
among the CLI's commands; the CLI's command words have no `lab`, and its own spec says `lab` is
not a command word. 1,162 commits were made while those words stood. It says 8 light
crates where the CI file names 9. In block/goose, the Copilot instructions list
`cargo test --jobs 2` where CI runs `cargo test --locked`. In browser-use we found nothing.
Also in Relate's repository, the Toolchain rule went from Rust 1.88 to 1.99 on 24 November;
1,452 files were last changed while the old words stood, 537 of them among the 2,571 Rust
files in the tree. In block/goose, two instruction files describe the system keyring
differently; 370 commits were made while both texts stood. The counts say what the instruction
files held when files last changed, nothing more.

**Try it.** Open the explorer in a browser, on Relate's own repository:
https://getconstellate.dev/explore/?repo=relate . Watch the recorded run replay:
https://getconstellate.dev/explore/#loop . Query a shipped store with one `relate`
line. Point your own agent at it. Run the recorded replay in the desktop app with no key. On
Windows, `pwsh demo/live.ps1 -Workspace <your Git folder>` starts the app live on your own
project with your own Claude Code. The README gives each step, `docs/setup-windows.md` starts
from a clean PC, and Walk along with me (`docs/walkthrough/README.md`) goes from install to the
Overseer at work, with every picture taken from a live run. Or leave it to your agent: in a
clone, type `/constellate-setup` in Claude Code or Copilot, or `$constellate-setup` in Codex. It
checks what you have and asks before it installs, opens or runs anything
(`docs/setup-with-your-agent.md`).

**Challenges.** When the build began, on Relate 1.0.1, Relate had no .NET package. So the app
talks Bolt to a `relate serve` child process with the Neo4j driver. Relate's own .NET client
arrived later in November, and the app has not moved to it. Relate 1.0.1 rewrote a `.rl` file when it opened
it without `--read-only`; 1.5.0 no longer does. We learned that when a check caught it. Recording what a coding agent was given, without claiming what it did with it, set
the wording of every label on screen.

**What we are proud of.** Telling it once: a practice said in one chat, approved, and received
by every later session, in this workspace and the next. The Overseer keeping the work going, on a
leash. The path from a passing check to the exact sentence a person approved. A store a judge can
open with one command. An entry that says what it does not know.

**What is next.** Copilot and Codex driven live, beside Claude Code. Live mode on a Mac: the app opens there, on GitHub's runner. Lessons as a kind of memory, and memory across
harnesses. The Overseer making good use of your subscriptions, with finer permissions.
Question-shaped tools for agents on top of Relate's MCP server.

**Papers.** Six preprints on Zenodo go deeper: [the system](https://zenodo.org/records/25028883), [Starchart](https://zenodo.org/records/25055271), [the delivery ledger](https://zenodo.org/records/25055470), [an epistemic contract for observing agents](https://zenodo.org/records/25055381), [a study plan on how long agent instructions stay wrong](https://zenodo.org/records/25046072), and [an experience report on building this entry](https://zenodo.org/records/25055331).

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
- Live mode is verified on Windows only. The app's window opened on GitHub's macOS and Linux
  runners on 9 December, replaying the recorded run. The store queries and the keyless replay pass
  on Windows, Linux and macOS runners. The explorer passes its first-visit checks in Chrome,
  in WebKit (Safari's engine) and in Firefox, on Windows; a real Mac and a phone were not tried.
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
