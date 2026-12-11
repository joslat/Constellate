# The Timeline mark of a stopped recording, a build race and the Mac's tests

11 December 2026. Three issues, fixed on side branches, merged into `main` together as `integration/11dec`.

## What changed

- **[#2](https://github.com/joslat/Constellate/issues/2): where a session's file recording stopped is kept and marked.**
  The morning's fix said it at once in the window and stopped the Overseer. Now the ledger keeps it as an event,
  `FileCaptureStopped` (approved by the owner in chat; see [the decision record](../contract-decisions-capture-stop.md)).
  The Timeline marks it ⊘ in the session's lane, and the Inspector and the chat say when and why. A reopened workspace
  records the stop of an earlier run whose hook left its marker, so a previous timeline gets its mark too. Older ledgers
  read as before.
- **[#3](https://github.com/joslat/Constellate/issues/3): a solution build built Budget twice into the same folders.** The
  app's build of Budget, with `CopilotSkipCliDownload=true`, now keeps its own `obj` and `bin` folders (`without-cli`).
- **[#4](https://github.com/joslat/Constellate/issues/4): the 10 app tests that failed only on a Mac.** All were test
  assumptions, not app faults:
  - Six pressed Ctrl, named Windows' shortcuts or checked the window buttons Constellate draws itself, at the right. They
    now run with Windows' window rules on every system.
  - The label snapshot test took its first picture before the drawing had settled: on the Mac that picture differed from
    run to run. It now compares the settled picture, the same in two frames in a row.
  - The recorded-views test clicked a mark below the Timeline's visible part. The Mac's taller legend pushed it there, so
    the click landed on what was shown at that place. It now scrolls to the mark first.

## Review

An agent that did not write the Timeline change read its diff. It found five problems, all fixed before the merge:
- A resumed or ended chat could meet the reopen's reading of earlier stops on the same session. Both now wait for that
  reading.
- A stop recorded on reopen showed at the bottom of the chat. It is now placed by its time.
- Closing the workspace did not wait for the reading.
- The clock went back to an old stop's time.
- The two writers read a stop differently. There is now one reading, and Ledger.md says what each writer records.

The reopen test then found a sixth problem: opening the chat of a session with a stop threw, because the row set its name
after it was styled. The row is now marked with a class.

## Tests

| Where | Commit | Result |
|---|---|---|
| Windows, every project | `9672fec5` (the Timeline change with the review's fixes) | 0 failed. App 1,063 passed, 9 skipped; Hooks 1,054 passed, 19 skipped; the rest all passed |
| Windows, the test classes changed after that | `ec36512d` | 85 of 85 app tests; Budget 248 of 248 |
| Windows, the whole solution built 3 times from clean folders | `ec36512d` | No CS2012; Budget built into `net10.0` and `without-cli` |
| The rented Mac, every project, from clean folders | `ec36512d` | 0 failed. App 1,058 passed, 14 skipped; Hooks 1,073; Store 376; Host 491; Contracts 490; Ahp 591; Budget 248; Memory 59; Checks 31; Mind 6 |

In the owner's main checkout, 10 host tests failed in a first Windows run, nine of them access-control tests. That
checkout's `.relate` subfolders link to D: since the disk move of 11 December, and those tests rightly refuse a link in a
path. In a worktree without the links, the same tests passed, 71 of 71.

## The live check on the Mac

On the rented Mac, 11 December, with real Claude Code sessions in the walkthrough's workspace (`~/walk2`). It ran first
on a build of `ec36512d` (the same code as v0.1.2), then on the v0.1.2 download:

- **A previous timeline.** Opening the workspace recorded the stop that Coding 3's hook had marked on 10 December. The run
  log said `capture` / `failed-earlier`, at 00:34:39.949 UTC, stage `hook`; 1 found, 1 recorded. Coding 3's Inspector
  says when the recording stopped and that the process's later files are not in the ledger.
- **A stop in a live session.** Coding 5 wrote three files, all recorded. Then its run's `boundaries` folder was made
  read-only and the session was asked for a fourth file. The hook's record of why: `boundary-write`,
  `UnauthorizedAccessException`, `pre`, `Write`, call 7. The run log said `capture` / `failed` 65 ms later, and the window
  showed the line under the header. The Timeline drew ⊘ in Coding 5's lane. Clicking it took the chat to the stop's own
  line, between the `list_decisions` call and the `Write` whose hook failed. The write itself still happened.
- **A stop signal on a live window.** `kill -TERM` closed the window, ended the session's process, stopped the host and
  Relate ("stopped by its owner"), and ended the app with 130. No process was left.
- **The v0.1.2 download.** Its SHA-256 matched `SHA256SUMS.txt`, and `./constellate --verify` passed. In live mode on the
  same workspace, the launcher said "(signed in)". The earlier stops were found and none was recorded again (2 found,
  0 recorded).

Not checked live: the Overseer's stop, since that session had no PLAN.md. `OverseerPlanTests` covers it with the real
hook refusing a call mid-run, on Windows and on the Mac.
