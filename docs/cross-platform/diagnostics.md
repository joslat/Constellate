# Diagnostics: the run log, and how to read a CI run

When the app misbehaves on a machine we cannot see, a Mac on a CI runner or a judge's laptop, we need to know what
happened: did it start, which Relate did it find, did Relate answer, which window opened on which screen, what failed
and why. Two things answer that: the app's **run log**, one file per run on every system, and the **CI evidence**, one
artifact per job with a `summary.md` whose first line says GREEN or NOT GREEN and why.

## The run log

### Where it is

| System | Folder | How to open it |
|---|---|---|
| Windows | `%LOCALAPPDATA%\Constellate\logs` | Settings > Diagnostics > Open the log folder, or paste the path into Explorer |
| macOS | `~/Library/Logs/Constellate` | `open ~/Library/Logs/Constellate`; Console.app shows `~/Library/Logs` under Log Reports (not yet seen on a Mac with these files) |
| Linux | `$XDG_STATE_HOME/constellate/logs`, else `~/.local/state/constellate/logs` | Settings > Diagnostics > Open the log folder |

The folder comes from the platform layer (`IPlatform.LogFolder`), never from a hard-coded path. One file per run,
`constellate-<yyyyMMdd-HHmmss>-<pid>.jsonl`, named by its start in UTC. The newest 20 are kept; older ones are deleted
when a new run writes its first line. A file is created by its first line, so a run with the log off leaves nothing.

### What a line holds

One JSON object per line, UTF-8, `\n` line ends:

```json
{"t":"2026-12-07T13:26:18.869Z","lvl":"info","area":"relate","evt":"ready","msg":"Relate answered on its port.","data":{"pid":48276,"port":61805},"ms":595.6}
```

| Field | Meaning |
|---|---|
| `t` | When, in UTC, ISO 8601 with milliseconds |
| `lvl` | `debug`, `info`, `warn` or `error` |
| `area`, `evt` | What wrote it and what happened: `relate`/`ready`, `session`/`ended` |
| `msg` | One plain sentence |
| `data` | Optional, flat: names to strings, numbers, true or false. An exception adds `exception`, `message`, `stack`, `inner` |
| `ms` | Optional: how long it took, in milliseconds |

### What it records

| Area | Events | Facts |
|---|---|---|
| `app` | `start`, `start.platform`, `start.environment`, `start.screens` | app version and the Git commit the SDK stamped; run mode; OS description and version; OS and process architecture; .NET; the platform chosen, its PATH note and PATH length; git, claude, node and dotnet as found; the CONSTELLATE_* switches; each screen with its size and scaling |
| `app` | `cancel-requested`, `shutdown-requested`, `exit`, `unhandled`, `stop` | why it is ending; every unhandled exception (AppDomain, `TaskScheduler.UnobservedTaskException`, Avalonia's dispatcher) with type, message and stack; the stop line with the exit code, the reason and how long it ran |
| `relate` | `resolved`, `binary`, `start`, `ready`, `start-failed`, `exited`, `stopped` | where the binary came from and its path; its SHA-256, whether it matches the pin (`matchesPin`) and the manifest's version for that pin (`pinned`; the binary's own `--version` is in the CI's `env.txt`); the pid and port; how long until it answered; its exit code and the last 40 lines of its error output when it exits or fails |
| `store` | `opened`, `open-failed` | the ledger schema version found and written, how long it took |
| `host` | `started`, `start-failed`, `stopping` | the mind host's port and how many sources it serves (never a token) |
| `replay` | `opened`, `failed` | the recording's event count and moment |
| `workspace` | `opening`, `opened`, `open-failed` | the folder's name only, the harness, the stage that failed, how long it took |
| `window` | `opened`, `closed` | which window, its size, position, scaling and screen |
| `session` | `started`, `ended`, `failed` | session and task ids, harness, model, exit code, outcome, turns, how long it ran |
| `overseer` | `send`, `stop` | the session, the message's number, the stop's reason (no progress, many follow-ups, every step ticked, failed turn, you stopped it...) |
| `settings` | `changed`, `reset` | the setting's key and its new value |
| `smoke` | `start`, `result` | the smoke test's result |
| `log` | `cap-reached`, `stopped` | the file reached 10 MB (then only warnings and errors) or 20 MB (then nothing) |

### What it never holds

A rule's or memory item's words, chat text, a brief, a prompt, a reply, file contents, keys, tokens, passwords,
authorization headers, or any environment value other than the `CONSTELLATE_*` switches (`CONSTELLATE_LOG`,
`CONSTELLATE_RELATE_BINARY`, `CONSTELLATE_DETAIL` and the others in `AppRunLog.Switches`; a CONSTELLATE_ token or
connection is named as `set`) and PATH's length. Call sites pass none of these. Every string is also scrubbed on its way
in (`RunLogScrubber`): values of environment variables whose names say key, token, secret, password, credential, auth or
connection become `[redacted]`, and so does every password or token the process mints, registered as it is made: Relate's
password, the mind host's session tokens, the app's secrets for each coding scope, its observer, the check recorder and
the hand-over (`MintedSecret`), and the Copilot quota runtime's token. The home folder becomes `~`; the user's name, and
any other profile folder's name (`C:\Users\RUNNER~1`, `/home/x`), becomes `[user]`.

An exception's message and stack are written as the exception gives them, scrubbed as above. Constellate's own exception
messages are built from fixed words, flag and stage names, a line number, and Relate's startup output (its password
removed); none is built from a rule's words, chat text, a brief, a prompt or a file's contents. Exceptions thrown by .NET
or a library (a file, a process, a socket) carry their own text, which can hold a full path outside the home folder, for
example a workspace on `D:\work\shop`: only the home folder becomes `~`, so such a path is written as it is.

A test drives a headless live run that approves a rule with a known sentence, sends chat words and a brief with a
token-like value in the environment, and checks that the log holds what happened and none of those
(`RunLogProcessTests.ALiveRunsLogHoldsWhatHappenedAndNeverTheWordsTheTokenTheUserOrTheHome`).

### Levels and the switch

Info by default. `CONSTELLATE_LOG=debug|info|warn|off` overrides, and Settings says "set by CONSTELLATE_LOG". In
Settings > Diagnostics:

- **Write a run log**: on by default. Off writes one line saying so, then nothing; on again writes the start lines again.
- **Open the log folder**: opens the folder in Explorer, Finder or the file manager.
- **Copy a run summary**: puts on the clipboard, as text, the start lines and every warning and error among the last
  200 lines. This is what a bug report needs.

The file is buffered and flushed on every warning or error, once a second while lines wait, and at exit, so a hang or a
kill loses at most a second of info lines. A line the file cannot take (a full disk, a range another program locked, a
volume that went away) is lost and nothing else: writing, flushing and closing the file never throw into the app, and
the app's exit code is the one it would have had (`RunLogProcessTests.AFileAnotherHandleLockedLosesItsLinesAndNeitherWritingClosingNorTheExitCodeChanges`).
It is a no-op until the app installs it: tests and libraries stay silent unless a test turns it on, and the mind host
run on its own writes nothing. A test that starts the app as a process starts it through `AppChild`, with
`CONSTELLATE_LOG=off`, so no test writes into or rotates the real log folder (`RunLogTests.TheAppStartedAsATestsChildLeavesTheRealLogFolderAsItWas`).

### How it is built

`src/Shared/Diagnostics/` is linked as source into the app, the mind host and the store, as `src/Shared/Platform/` is.
`RunLog` is the facade every caller uses (`RunLog.cs` alone is linked into the Budget library, which only registers its
token; `RunLog.Install.cs` installs a file); `RunLogFile` writes the file; `AppRunLog` (in the app) starts it in `Main`,
writes the start lines, hooks the unhandled exceptions and the windows, and writes the stop line. Each assembly has its
own copy of `RunLog`; the copies meet through one `AppContext` slot that holds only framework types, so a line the store
writes lands in the file the app opened.

## The smoke test

`--smoke-test <folder>` keeps, beside `result.txt`, `diagnostics.txt` and `mainwindow.png`, the run's log as
`run-log.jsonl` (copied when the result is decided and again after the stop line), and `diagnostics.txt` names the log's
path. A failing result names the log's last warning or error, for example
`FAIL the first screen did not appear within 100 s; the run log's last warning or error: relate/start-failed: Relate did not become ready. (System.ComponentModel.Win32Exception)`.
When the log cannot be read, `result.txt` is written all the same and says `the run log could not be read (IOException)`.

## The CI evidence

### What each job keeps

`.github/workflows/macos-app.yml`, job **tests** (artifact `macos-tests-evidence`):

| File | What it is |
|---|---|
| `summary.md` | The verdict: first line GREEN or NOT GREEN and why, then every detail below. Also on the run's page |
| `env.txt` | The commit, `sw_vers`, `uname -a`, the CPU, memory, Rosetta, `dotnet --info`, the Relate binary's path, SHA-256 against the pin, its `--version`, PATH |
| `build.log` | `dotnet build` |
| `exit-codes.txt` | `<project> <exit code>` for each `dotnet test` |
| `test-results/<project>.trx` | Every test with its outcome, time, message and stack; skips with their reasons |
| `test-results/<project>.console.txt` | The console output of that project's run |
| `test-results/**/Sequence_*.xml`, `*.dmp` | Blame: the tests that ran, in order, and a mini dump when the test host hung (15 minutes silent) or crashed. `--blame-crash` also keeps a dump of any .NET child process that crashes; with no incident, no failed test and exit code 0 those are a child's, listed to read |
| `smoke-source/` | The smoke test from the build output: `result.txt`, `diagnostics.txt`, `mainwindow.png`, `run-log.jsonl` |
| `logs/constellate/` | Every run log in `~/Library/Logs/Constellate` after the smoke test: the smoke run's own |
| `logs/before-smoke/` | What was in `~/Library/Logs/Constellate` before the smoke test (`tools/ci/clear-macos-run-logs.sh` moves it here, so the folder then holds the smoke run's log alone). Tests start the app with `CONSTELLATE_LOG=off`, so this is normally empty |
| `logs/crash-reports/` | macOS crash reports (`~/Library/Logs/DiagnosticReports`) naming Constellate or relate |
| `logs/unified.log` | `log show --last 20m` for the app's and Relate's processes |

Job **bundle** (artifact `Constellate-osx-arm64` and `Constellate-osx-x64`): the DMG and `evidence-<rid>/` with
`summary.md`, `env.txt` (with the bundle's Relate and `codesign -dv`), `bundle.log`, `codesign-verify.txt`,
`smoke-<rid>/` and `logs/` as above. `ci.yml` keeps `tests/*/TestResults/**` and `summary.md` as `ci-evidence-<os>`.
Every artifact is kept 14 days and uploaded even when a step failed.

Every test project runs on the Mac, one at a time, and the step goes on after a failure; it fails at its end if any
project failed. A test that applies to one system only says so with `Assert.SkipUnless`/`SkipWhen` and a reason; the
summary lists every skip with its reason, so the Windows-only tests on a Mac (access lists, `System.IO.Path`'s Windows
rules) are named, never hidden.

### How to read a run

```sh
gh run list --workflow macos-app.yml --limit 5        # find the run
gh run view <run id>                                  # its jobs and which step failed
gh run view <run id> --log-failed                     # the log of each failed step
gh run download <run id> --dir run-<run id>           # every artifact of the run
head -1 run-<run id>/macos-tests-evidence/summary.md  # GREEN or NOT GREEN, and why
```

Then, by what the first line says:

- **failed tests**: `summary.md` has each one's message and the first lines of its stack; the whole result is in
  `test-results/<project>.trx` and the run's output in `<project>.console.txt`.
- **the test host hung or crashed**: `summary.md` names the tests that were running (from blame's `Sequence_*.xml`) and
  the dumps kept (`dotnet-dump analyze <file>`). Only the run's own words count: until 8 December a skipped test whose
  name held "hang" ("...ExitCodeChanges") was read as a hang, and CI run 48035230503 on Linux said the App tests' host
  hung while every test had finished.
- **left no TRX file**: the project did not build or was killed; see `build.log` and its `console.txt`.
- **smoke FAIL or no result.txt**: read the smoke folder's `result.txt`, then its `run-log.jsonl` (the last warning or
  error is named in the result), `diagnostics.txt` (system, PATH, the Relate binary), `mainwindow.png`, and for a crash
  `logs/crash-reports/` and `logs/unified.log`.
- **the app stopped with exit code N, or an unhandled exception**: the run log's `app/unhandled` and `app/stop` lines.
  Only a smoke folder's `run-log.jsonl`, and a run log whose start line names a desktop or smoke run (mode `desktop`,
  `live`, `replay` or `smoke-test`), can make a run NOT GREEN. Any other log (a headless verification, a test's child, a
  log with no start line) is listed under "To read, even when green" with its stop and its warning and error counts.
- **the environment**: `env.txt`.

Not yet run on GitHub (7 December): the repository is private and its Actions minutes are used up. The summary script
was checked on Windows on TRX files from local runs (passing projects, and a temporary project with a failed test, a
skip, a hang and a crash caught by blame), on smoke folders and run logs, and the per-project loop was run under
`bash -eo pipefail` on two projects, one of them missing. On a real run of the Budget tests with the workflow's blame
flags, two child processes' crash dumps with every test passed and exit code 0 read GREEN, the dumps listed to read.

### Linux without Actions minutes

`tools/ci/Test-Linux.ps1` runs one test project (the App tests unless `-Project` names another) the way `ci.yml` does on
ubuntu-latest, in Docker on this machine: the working tree as Git would commit it, in `mcr.microsoft.com/dotnet/sdk:10.0`
(Ubuntu 24.04) with fontconfig, DejaVu and Git from the git-core PPA (as the runner has it), the pinned Relate from `Get-Relate.ps1`, a user that is not root, an init that
reaps orphans, and CI's test flags. `-Filter` takes a `dotnet test` filter. It keeps the TRX files, the console log,
`env.txt` and `summary.md` (this script's) in `-OutputDirectory`; its header says each step.

```powershell
./tools/ci/Test-Linux.ps1 -Filter 'FullyQualifiedName~TimelineRoomTests' -OutputDirectory D:\scratch\linux-timeline
```

## What to attach to a bug report

1. Settings > Diagnostics > **Copy a run summary**, pasted into the report (start lines, warnings and errors; no words
   of yours).
2. If asked, the whole run log from the log folder above. Read it first: it holds paths with `~` for your home, session
   ids, ports and timings, and nothing you wrote.
3. On a Mac after a crash: the newest `Constellate*.ips` in `~/Library/Logs/DiagnosticReports`.
4. For a smoke test: its folder (`result.txt`, `diagnostics.txt`, `run-log.jsonl`, `mainwindow.png`). Note that
   `diagnostics.txt` holds full paths and PATH as they are.

## Limits

- On Windows the file is open for writing while the app runs. `Get-Content`, `type` and `copy` read it then (checked on
  7 December); .NET's `File.ReadAllText`, which does not share writing, fails until the app exits. Copy a run summary
  always works.
- The UI thread's unhandled exceptions are hooked through Avalonia's dispatcher on the desktop; on the headless test
  platform a posted job can also keep its exception in its task, so the task scheduler's hook may write it a second time
  (seen on Windows on 7 December: one line from each hook).
- A native crash (a signal, a stack overflow) can end the process before the stop line; the macOS crash report and the
  unified log are kept for that, and the summary says a log has no stop line.
- Clicks, keys and what is on screen are not logged.
