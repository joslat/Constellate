# What a day of live testing on the Mac found

11 December 2026, on the rented Mac mini (Apple M6, macOS 27.2.1), driven from the owner's Windows PC over VNC and SSH, with
the v0.1.2 download and real Claude Code sessions. Seven problems were found, each filed, fixed on `fix/canvas-file-names`
and merged into `main` together.

## What was tested live

All with the v0.1.2 download unless said otherwise:

- **First run.** `./constellate --live` showed the chooser. *Create workspace…* with a name and the native folder panel
  made `~/cook-demo`, with its Git repository and `.relate`, and opened it in 1.4 s.
- **The Overseer.** A session wrote a four-step `PLAN.md`. The Overseer drafted the next step, with the practices the
  session had received, among them the owner's personal ones from the evening before, in another workspace. *Keep going*
  sent the follow-ups. Step 1 was recorded and ticked. Then the session's `boundaries` folder was made read-only, so the
  next write's hook failed (`boundary-write`). Three seconds later the Overseer stopped: "The Overseer stopped: file
  recording stopped for this session, so it can't see the plan", with *Take over* and no *Continue*. No follow-up was sent
  from the old plan.
- **Take over, a proposal, an approval.** After *Take over*, the session was asked for a rule. It proposed `tip.rounding`,
  and the composer approved it in the owner's own words. *Run on the store* answered from Relate in 5.9 ms.
- **The next session followed the rule.** A new session on the same task wrote `tip.js`, rounding to whole cents.
- **A kept chat.** A session with *Keep this chat* was told a code word. The app was stopped (SIGTERM) and opened again,
  and *Resume and send* asked for the word: "maple".
- **A stop signal.** `kill -TERM` and a hang-up (quitting Terminal) both closed the app cleanly, Relate included.
- **Views.** Presence, Settings, the Workspace canvas, the Timeline, Memory (list and graph) and the recorded run all
  displayed correctly. So did the zero-install explorer in Safari, both views.

In the afternoon the v0.1.3 download got the same pass. The recorded run, view by view: Workspace, Timeline, Memory (list
and fitted graph), Presence, Settings and a session's chat. `--workspace` on an empty folder (#6 and #7). A new workspace
from the chooser. A session that wrote four files and a four-step plan. The Overseer, given the workspace's permission in
Settings, sent three follow-ups by itself and stopped with "no progress", asking to continue or take over; its
follow-ups quoted the owner's personal practices from another workspace. A rule proposed after *Take over*, approved in
the owner's words, and read and quoted by the next session, which also kept to the owner's DRY preference. A hang-up
stopped the app and Relate in order (#8). That pass found #9 and #10.

## What it found

| Issue | What happened | Cause | Fix |
|---|---|---|---|
| [#5](https://github.com/joslat/Constellate/issues/5) | On the Workspace canvas, a session that wrote several files showed one unreadable word (`notes-tweetxtxt`) | Every file of a session is drawn at one point, each with its name | One name: the file selected, hovered or on the keyboard, else the latest; the session's other files (not versions) counted as `+N` |
| [#6](https://github.com/joslat/Constellate/issues/6) | `--workspace` with an empty folder stopped with "Live workspace startup was not verified at Store" | Git's refusal surfaced as an unexplained storage failure | For `--workspace` only, when Git refused a readable folder with no `.git`: "--workspace needs a folder of a local Git repository…" in the console and the window |
| [#7](https://github.com/joslat/Constellate/issues/7) | That message pushed the opening window's Close button out of view | A fixed 500 × 220 window, the message at heading size | A failure is set as body text and the window grows to hold it; the scrolling variant keeps its size |
| [#8](https://github.com/joslat/Constellate/issues/8) | Quitting the Terminal that started `./constellate --live` killed Relate before the app could stop it, so the app's own stop found its store gone | The hang-up reaches every process of the terminal's group, Relate's included | On a Mac and on Linux the app starts Relate through `/usr/bin/nohup`, so Relate ignores the hang-up and the app stops it in order; checked live: the run log says Relate was "stopped by its owner" |
| [#9](https://github.com/joslat/Constellate/issues/9) | A Python session could not run its tests, so its plan's last step stayed open and the Overseer stopped with no progress | A session may run only listed test commands, and the list named `python` and `pytest`; a Mac with Apple's Command Line Tools has `python3` and no pytest | The list adds `python3 -m pytest`, `python -m unittest` and `python3 -m unittest`, with the same limits; checked live with a build of the fix: the session ran `python3 -m unittest` as the approved rule says, 9 passed, and ticked the step |
| [#10](https://github.com/joslat/Constellate/issues/10) | In a live workspace the Workspace view drew the sessions and their files but no rule and no delivery line, though the Timeline, Memory and the Inspector showed the approved rule and both sessions that read it | The canvas drew one rule, and its key was the recorded run's, `import.checkpoint` | It draws the recorded run's rule whenever the ledger holds it (the recorded run is unchanged), otherwise the rule selected, else the one changed most recently, with a caption from its record; checked live: `tests.python`, "R1 said by you", with lines to the two sessions that read it. Their two captions first fell one over the other; a caption now never covers one already placed |
| [#12](https://github.com/joslat/Constellate/issues/12) | Under a live workspace's name the header said "Task goal not reported" beside the task's brief, and after a rule changed it said "0 sessions received an earlier revision" without counting that rule | The header's line was written for the recorded run: it read only the run's declared goal and counted only the run's rule | It counts the sessions holding an earlier revision of the rule that changed, and names the open task's brief (or the latest session's) when no goal is declared; found on a fresh user's first workspace with v0.1.5 |

## Review

An agent that had not written the fixes read them. It found:
- a failed *Create workspace* could get the `--workspace` message;
- an unreadable or sub-folder failure could be called "not a repository";
- `+N` counted versions;
- keyboard focus did not change the name;
- the window test did not prove growth, and the scrolling variant could grow off the screen.

All were fixed before the merge.

## Tests

Every test project, on both systems, with 0 failures:

| | Windows (this PC) | The rented Mac |
|---|---|---|
| Budget, Checks, Contracts, Memory, Mind, Mind.Host, Recorder.Ahp | passed (248, 31, 490, 59, 6, 491, 591) | passed (the same counts) |
| Recorder.Hooks | 1,054 passed, 19 skipped | 1,073 passed |
| Store.Relate | 375 passed in the full run; the one that timed out (Git took over its minute while the PC was busy) passed alone, with its class: 25 of 25 | 376 passed |
| App | 1,067 passed, 9 skipped | 1,062 passed, 14 skipped, at the last commit |

The full runs were at `d3bf8a3`. After that only the page-serving test changed: in a full run the operating system can give
a stopped server's port number to another test's server at once, which made "nothing answers on the port" fail twice on
the Mac. It now checks that the port no longer serves the workspace's page. That class passed 4 of 4 on both systems at
the last commit, and so did the whole app project on the Mac. One more Mac failure, in the Memory search tests, came from a
stale build in the Mac's main checkout: the same commit passes in a clean folder.

Later the same day, two Timeline click tests failed now and then in full Mac runs, never alone ([#11](https://github.com/joslat/Constellate/issues/11)). They clicked at a mark's place taken before the marks had settled. They now click where two frames agree, and the whole app project then passed twice in a row on the Mac (1,065 passed, 0 failed).

The repository was frozen that evening with release v0.1.7, the same app as v0.1.6. That last day GitHub's macOS runner, slower than the rented Mac, ran the whole suite three times on the #11 fixes. The four timing tests fixed for #11 passed there. Two other timing tests did not, and are kept for after the freeze ([#13](https://github.com/joslat/Constellate/issues/13)).
