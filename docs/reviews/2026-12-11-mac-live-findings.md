# What a day of live testing on the Mac found

11 December 2026, on the rented Mac mini (Apple M6, macOS 27.2.1), driven from the owner's Windows PC over VNC and SSH, with
the v0.1.2 download and real Claude Code sessions. Four problems were found, each filed, fixed on `fix/canvas-file-names`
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

## What it found

| Issue | What happened | Cause | Fix |
|---|---|---|---|
| [#5](https://github.com/joslat/Constellate/issues/5) | On the Workspace canvas, a session that wrote several files showed one unreadable word (`notes-tweetxtxt`) | Every file of a session is drawn at one point, each with its name | One name: the file selected, hovered or on the keyboard, else the latest; the session's other files (not versions) counted as `+N` |
| [#6](https://github.com/joslat/Constellate/issues/6) | `--workspace` with an empty folder stopped with "Live workspace startup was not verified at Store" | Git's refusal surfaced as an unexplained storage failure | For `--workspace` only, when Git refused a readable folder with no `.git`: "--workspace needs a folder of a local Git repository…" in the console and the window |
| [#7](https://github.com/joslat/Constellate/issues/7) | That message pushed the opening window's Close button out of view | A fixed 500 × 220 window, the message at heading size | A failure is set as body text and the window grows to hold it; the scrolling variant keeps its size |
| [#8](https://github.com/joslat/Constellate/issues/8) | Quitting the Terminal that started `./constellate --live` killed Relate before the app could stop it, so the app's own stop found its store gone | The hang-up reaches every process of the terminal's group, Relate's included | On a Mac and on Linux the app starts Relate through `/usr/bin/nohup`, so Relate ignores the hang-up and the app stops it in order; checked live: the run log says Relate was "stopped by its owner" |

## Review

An agent that had not written the fixes read them. It found:
- a failed *Create workspace* could get the `--workspace` message;
- an unreadable or sub-folder failure could be called "not a repository";
- `+N` counted versions;
- keyboard focus did not change the name;
- the window test did not prove growth, and the scrolling variant could grow off the screen.

All were fixed before the merge.
