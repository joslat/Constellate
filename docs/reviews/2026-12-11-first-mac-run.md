# The first run on a real Mac, 10 and 11 December 2026

A rented Mac mini, Apple M6, 24 GB, macOS 27.2.1 (26B131), for one day. On it: Claude Code 2.1.345, the .NET SDK
10.0.405 (installed with `dotnet-install.sh` into `~/.dotnet`) and Git 2.54.0 (Apple's Command Line Tools, installed
during the try). Times are Zurich time.

## What ran on v0.1.1

On 10 December, the tester's path, on the download as released (commit `4521d08`):

- Safari downloaded `Constellate-osx-arm64.zip` (88.6 MB), unzipped it by itself and deleted the zip, so its checksum
  could not be checked there. A second copy, checked over SSH: `Constellate-osx-arm64.zip: OK`.
- The first open: the Terminal way (`xattr -dr com.apple.quarantine .`, then `open Constellate.app`) worked. macOS
  asked once if Terminal could open files in Downloads. The way without Terminal showed three dialogs, then asked for
  an administrator's password; it was not finished, because the password could not be pasted over the remote screen.
- The recorded run: the window, the trace from the check to the sentence (five hops), and Memory's *Git history*.
  `./constellate --verify`: 22 events, the check passed with 24 rows, `"UiInitialized": false`.
- The report: [issue 1](https://github.com/joslat/Constellate/issues/1).

Just after midnight, live mode: the workspace opened (Git, the store, Relate ready in 41 ms, the mind host), but every
Claude Code session answered "Not logged in".

## What was found, and what changed

On the branch `fix/macos-live`.

| Found | Cause | Change |
|---|---|---|
| Every session said "Not logged in" | The launch clears the environment and kept `HOME` and `PATH`, not `USER`. Claude Code on a Mac finds its Keychain sign-in by the user's name: `env -i HOME=… PATH=… claude auth status` said `loggedIn: false`, and with `USER` added, `true` | The launch keeps `USER`, `LOGNAME` and `TMPDIR`. With the rebuilt library in the downloaded app, a session called `list_decisions`, wrote `hello.py` and reported back |
| On GitHub's Mac, live-workspace tests failed with "Live workspace cleanup was not fully confirmed" | Not the `/var` link. The tests' stand-in Claude Code is a .NET program. With .NET in `~/.dotnet` and `DOTNET_ROOT` cleared, it stops with "You must install .NET to run this application." (exit 131), never starts its tool bridge, and the app cannot confirm that the bridge closed | The launch keeps `DOTNET_ROOT` and `DOTNET_ROOT_X64`. A .NET program a real session runs needs them too |
| Closing the window with a session stuck on "Not logged in": "Owned workspace cleanup was not fully confirmed", exit 1 | The signed-out Claude Code never started its bridge. The app cannot tell "no bridge started" from "a bridge not seen yet", so it does not confirm the cleanup. This is on purpose (`ChatResumeTests`, the test of closing right after a resume) | None to the app. The launchers now stop before a signed-out session starts |
| A signed-out session waits | Nothing checked the sign-in | `./constellate --live` and `Start-Live.cmd` ask `claude auth status` with the session's environment, read only `loggedIn`, and stop with "run claude, then /login". Over SSH on a Mac they say the sign-in is in the Keychain |
| The start log said Git was found on a Mac without the Command Line Tools | `/usr/bin/git` there is Apple's stub, which only offers to install them | Git counts only when `git --version` answers within 10 s. The launcher, the live start log, the workspace chooser and the window say to run `xcode-select --install` |
| After SIGTERM, no stop line, and Relate kept running | .NET ends at once on SIGTERM; only Ctrl+C was handled | SIGTERM and SIGHUP take Ctrl+C's path: the windows close, the sessions, the mind host and Relate stop, and the stop line is written |

## Tests

- **The Mac, 11 December**, branch at `4740f41`, every test project: all passed except 11 of the app's 1,067 (14
  skipped). One was this change's own: three system checks outside the platform layer, fixed after. The other 10 fail
  on that Mac at `main` too, without this change: four keyboard-navigation tests, two window-chrome tests, a
  settings-motion test, a Presence test, a recorded-views navigation test and a rendered label snapshot. They are
  about the window and the keyboard on macOS, not looked into here. The 8 live-workspace tests that failed on GitHub's
  Mac on 9 December (run 48380893565) all pass.
- **SIGTERM on the Mac**: the app opened on the recorded run, then `kill -TERM`. The run log: the signal, "Relate was
  stopped by its owner", then the stop line (exit 130). Its Relate process was gone.
- **The launchers on the Mac**, with stand-ins: a Git that fails, one that hangs (stopped after 10 s), a signed-in and
  a signed-out Claude Code, over SSH, an unset `USER`, the Bitdeer route, under `sh` and `dash`. The Windows launcher in
  Windows PowerShell 5.1.
- **Windows**: see [the full run](#the-full-windows-run).

### The full Windows run

Every test project, one after another, on the owner's PC, on `3b11f50` (before the review's changes), 11 December
01:08 to 02:39. Another project's tests ran on the same PC at the time, and each project took 2 to 5 minutes longer
than on 9 December.

```text
Constellate.Budget.Tests:         Passed: 248, Failed: 0
Constellate.Checks.Tests:         Passed: 31, Failed: 0
Constellate.Contracts.Tests:      Passed: 486, Failed: 0
Constellate.Memory.Tests:         Passed: 59, Failed: 0
Constellate.Mind.Host.Tests:      Passed: 491, Failed: 0
Constellate.Mind.Tests:           Passed: 6, Failed: 0
Constellate.Recorder.Ahp.Tests:   Passed: 591, Failed: 0
Constellate.Recorder.Hooks.Tests: Passed: 1046, Failed: 4, Skipped: 19
Constellate.Store.Relate.Tests:   Passed: 374, Failed: 1
Constellate.App.Tests:            Passed: 1055, Failed: 3, Skipped: 9
```

Of the 8 that failed, one was this change's own (the platform-layer rule, fixed by the review's changes). The other
7 timed out or were not confirmed in time, and none failed on the Mac. On the final commit, each was run again with
the tests the review's changes touch and the tests that read these docs: the hooks tests (483 passed, 5 skipped),
the store's publisher tests (25 passed), the handover tests (23 passed) and 124 app tests (2 skipped). None failed.

## Review

An agent that did not write the change read the diff and the evidence. Its points, all taken:
the test of the launch's names must list them itself, not read the product's list; the Windows launcher must ask
with the session's environment, as the Mac one does; the Git check must never throw (a failed stop could escape),
must be asked once per run and must stop when the window closes; the Git message needed a test; the Mac launcher must
not stop a model route that needs no sign-in; and the docs had the wrong dates (the tester's path ran on 10 December),
said "v0.1.2" for what ran on v0.1.1 with one rebuilt library, and said "read the rules" where the session listed
them.

## Not done

- The v0.1.2 download itself on the Mac: it does not exist until the release.
- The way to open the app without Terminal, past the password.
- Linux live mode.
