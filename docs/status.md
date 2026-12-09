# What works and what does not, in detail

The README has the short table. This page keeps the full account, as it stood on 6 December 2026, with the test runs of 8 December.

- **Works.** The loop has run live on Windows three times, each time with four Claude Code sessions: 23 of 24 rows before the
  approved rule, 24 of 24 after, an unchanged control, and a path from the passing check to the exact sentence.
  - **18 November, Claude Sonnet, without the app's window.** An agent proposed the sentence and the owner approved
    it as written. This run is the public recording, the shipped store and the keyless replay
    ([recording and provenance](demo/recordings/first-live-claude/README.md)).
  - **30 November, GLM-5.3 through Bitdeer, in the app.** The owner typed the sentence in the app. Its evidence is
    not public.
  - **6 December, signed-in Claude Code, in the app.** The owner was away; on the owner's instruction a script
    pressed the app's buttons through UI Automation and entered the sentence the owner approved on 18 November
    ([log](reviews/2026-12-06-live-take.md)). A person at the keyboard has not rerun this route.
- **The Overseer, as far as it goes.** It uses no model. In the Inspector it reads the ledger and says when the
  selected session was delivered a revision that an approved one has since replaced
  ([seen on the public recording](docs/images/app/overseer-guidance.png) on 6 December; two headless tests cover it).
  Live, it can send one fixed lookup of that exact revision to a rule-review session, once, with your permission;
  four tests against a real Relate process cover what the store admits, and it ran once on 3 December with consent
  given by a test fixture, not by a person. Nine headless tests cover its dialog, the one-time send, Revoke and what
  is shown afterwards, with a controlled stand-in for Claude Code and no model; one shows that a session cannot give
  itself the permission (the host answers 403). No person has yet given it in a live run. The model-backed overseer
  of the design is not built.
- **Git history in the app.** The Memory view's *Git history* scope reads the four Git-derived stores with fixed,
  read-only Cypher and never writes them. Two independent agents checked it; it was opened in the real app on
  6 December. Dense stores are small in the graph area: 64 of 78 file counts for Relate's Toolchain rule do not fit
  at once, and the screen says so.
- **Platforms.** Windows x64 is the verified desktop platform; the app's window is not verified on macOS or Linux.
  The store queries and the keyless replay check passed on GitHub's Windows, Linux and macOS runners on
  5 December 2026, before the outside stores and the browser replay were added
  ([Judge path](https://github.com/joslat/Constellate/actions/workflows/judge-path.yml)). The
  explorer is checked in headless Chrome. On 6 December its first-visit checks also passed in WebKit 27.2, the engine
  of Safari, and in Firefox 159, both on Windows ([the check](docs/explore/test/check-other-browsers.mjs)). At 390 px wide in headless Chrome the pages fit without sideways scrolling. A real
  Mac and a phone were not tried.
- **Relate versions.** The app and its tests pin 1.0.1. Every shipped store was also opened and queried on 1.5.0.
- **Outside repositories.** Three, read from Git at one pinned commit each; two of them hold only commits since
  1 September 2025, because the whole history would pass this app's size limit. Those two do not run in the
  page's Cypher box, because an exact copy cannot be filled from their data; Relate's repository does. Only five
  well-known instruction paths are read, not nested instruction files.
- **Other harnesses.** The live loop was proven on Claude Code only. Support for Copilot and Codex is incomplete
  and was used for no result on this page.
- **Tests.** 3,918 tests on 5 December; a full run takes about 50 minutes on Windows. That day's full run, made
  without the pinned binary set, had 135 failures; with it set, the hooks project went to 19, all in the group that
  exercises symbolic links, and the full solution was not run again
  ([baseline](docs/reviews/2026-12-05-baseline.md)). On 9 December the whole solution passed, each project run alone: 4,384 passed, 0 failed, 28 skipped (19 symbolic-link tests in hooks, 9 in the app), the desktop app's 1,049 among them ([each project's summary line](reviews/2026-12-09-full-test-run.md)); on 8 December, 4,372 passed. The app's tests, 781 on 6 December, all passed in that day's last full run; one earlier run that night had
  one failure, a temporary-folder cleanup race that passed when rerun. Point them at the pinned binary
  first: `$env:CONSTELLATE_RELATE_BINARY = pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1`, then
  `dotnet test Constellate.slnx -c Release`. The full-suite workflow (`CI`) runs only when started by hand, since 7 December, to save Actions minutes; its Linux job last ran, and passed, on 5 December, before the repository went private. On GitHub's Windows and macOS machines part of the suite fails, for reasons not
  yet found, so those two run only when the workflow is started by hand. `Judge path` is the workflow that checks
  what this page promises, on all three systems.
- **Size.** Built for a task or a week of work. The app limits its own stores to about 20,000 entries; that is this
  app's choice, not a limit of Relate. The build store has 14,740 and the importers refuse to go above the limit.
