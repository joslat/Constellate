# What works and what does not, in detail

As of 9 December 2026; the macOS parts as of 10 and 11 December. The README has the short table; this page keeps the full
account.

## The loop, live

The loop has run live on Windows three times, each time with four Claude Code sessions: 23 of 24 rows before the
approved rule, 24 of 24 after, an unchanged control, and a path from the passing check to the exact sentence.

| Date | Harness and model | Where | Who approved | Record |
|---|---|---|---|---|
| 18 November | Claude Sonnet | Without the app's window | An agent proposed the sentence; the owner approved it as written, from the command line | The public recording, the shipped store and the keyless replay ([recording and provenance](../demo/recordings/first-live-claude/README.md)) |
| 30 November | GLM-5.3 through Bitdeer | In the app | The owner typed the sentence | Not public |
| 6 December | Signed-in Claude Code | In the app, 119 seconds from start to the lit path | The owner was away; on the owner's instruction a script pressed the app's buttons through UI Automation and entered the sentence the owner approved on 18 November | [log](reviews/2026-12-06-live-take.md) |

A person at the keyboard has not rerun the signed-in route. The store marks approved words "said by you" because you
approved them; who proposed them is in the proposal, kept in its event log.

## Platforms

| | The app's window | Headless replay check | Store queries | Full test suite |
|---|---|---|---|---|
| Windows | Verified, live and replay | Verified | Verified, on Relate 1.0.1 and 1.5.0 | Passed on this PC, 9 December; on GitHub, 9 December: 4,098 passed, 0 failed, then the step's 45-minute limit stopped it before the store's 375 tests |
| macOS | A rented Mac mini (Apple M6, macOS 27.2.1), 10 and 11 December: the v0.1.1 download opened on the recorded run. Live mode opened a workspace, but its sessions said "Not logged in". With a fix (it ships in v0.1.2), one session listed the rules and wrote a file. On 11 December the v0.1.2 download passed its check and ran live there with real Claude Code sessions: a new workspace, the Overseer keeping a session going, a rule approved and followed by the next session, a chat resumed after a restart, and a session whose file recording was stopped on purpose marked on the Timeline ([what ran](reviews/2026-12-11-mac-live-findings.md), [the live check](reviews/2026-12-11-timeline-mark-and-mac-tests.md#the-live-check-on-the-mac)). On GitHub's runner, 9 December: the recorded run, from source, and the bundle for both chips through `open -n` ([picture](images/app/window-macos-2026-12-09.png)) | Passed on GitHub, 5 and 7 December; on the rented Mac, 10 December | Passed on GitHub, 5 December; the README's bash lines, 7 December | On the rented Mac, 11 December: every project passed, with 0 failures (the app's 1,058, 14 skipped), once 10 app tests written for Windows' keyboard and window were fixed ([#4](https://github.com/joslat/Constellate/issues/4), [review](reviews/2026-12-11-timeline-mark-and-mac-tests.md#tests)). On GitHub, 9 December: the app's live-workspace tests failed (26 failed before the step's 45-minute limit); the cause was `DOTNET_ROOT`, and the 8 named in that run pass on the Mac with the fix |
| Linux | Opened on GitHub's runner, 9 December: the recorded run, from source ([picture](images/app/window-linux-2026-12-09.png)); not live | Passed on GitHub, 5 and 7 December | Passed on GitHub, 5 December; the README's bash lines printed their rows, then stopped on "Broken pipe" (7 December) | On GitHub, 9 December: 4,512 passed, 1 failed (a test that used /usr/bin/true, a link on Ubuntu 26.04; fixed since) |

The replay checks and store queries on GitHub are the
[Keyless checks](https://github.com/joslat/Constellate/actions/workflows/keyless-checks.yml) workflow, which checks what this
page promises on all three systems; its run of 5 December came before the outside stores and the browser replay were
added. The full suite is the `CI` workflow, under [Tests](#tests). There is no Mac here. On 10 and 11 December a
rented Mac mini ran the macOS download: the recorded run, `./constellate --verify`, and live mode. Live mode's sessions
said "Not logged in". Claude Code on a Mac keeps its sign-in in the login Keychain and finds it by the user's name,
which the app did not pass on. With that fixed (it ships in v0.1.2), one live session listed the rules through
Constellate and wrote a file; on 11 December the v0.1.2 download ran live there end to end
([what ran](reviews/2026-12-11-mac-live-findings.md)). The tester's report on the recorded run is
[issue 1](https://github.com/joslat/Constellate/issues/1); what was found and fixed is in
[the review of 11 December](reviews/2026-12-11-first-mac-run.md).

The explorer is checked in headless Chrome. On 6 December its first-visit checks also passed in WebKit 27.2, the engine
of Safari, and in Firefox 159, both on Windows ([the check](explore/test/check-other-browsers.mjs)). At 390 px wide in
headless Chrome the pages fit without sideways scrolling. On 11 December both views also worked in Safari on the rented Mac. A phone
was not tried.

## Tests

| Date | What ran | Result | Record |
|---|---|---|---|
| 9 December | The whole solution on this Windows PC, each project run alone | 4,384 passed, 0 failed, 28 skipped | [each project's summary line](reviews/2026-12-09-full-test-run.md) |
| 8 December | The same | 4,372 passed | |
| 6 December | The app's tests, 781 | All passed in that day's last full run; one earlier run that night had one failure, a temporary-folder cleanup race that passed when rerun | |
| 5 December | The whole solution, 3,918 tests; a full run takes about 50 minutes on Windows | 135 failures without the pinned binary set; with it, the hooks project went to 19, all in the group that exercises symbolic links. The full solution was not run again | [baseline](reviews/2026-12-05-baseline.md) |

On 9 December, by project: the app 1,049, hooks 1,048, the session recorder 591, the mind host 491, contracts 486, the
store 375, budget 248, memory 59, checks 31, mind 6. The 19 skipped hooks tests create symbolic links, which this
Windows account may not do; the app's 9 are marked skipped in the code. The app's tests also passed on Linux in Docker
(`tools/ci/Test-Linux.ps1`).

Point the tests at the pinned binary first, then run them:

```powershell
$env:CONSTELLATE_RELATE_BINARY = pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1
dotnet test Constellate.slnx -c Release
```

The full-suite workflow (`CI`) runs only when started by hand since 7 December, to save Actions minutes. Its Linux job
last ran, and passed, on 5 December, before the repository went private
([run](https://github.com/joslat/Constellate/actions/runs/47468992018)). On GitHub's Windows and macOS machines part
of the suite failed then; fixes for the known failures were merged on 8 December (ad97efb). They ran again on 9 December,
with the results in the table above. The symbolic-link tests on Windows are next.

## The Overseer

<a href="images/app/overseer-follow-up-9dec.png"><img align="right" width="260" src="images/app/overseer-follow-up-9dec.png" alt="The Overseer's message in the Conversation on 9 December, sent on your behalf under your workspace permission, message 1 for this session: You stopped with step 10 open, its questions, the next step and the practices and rules the session received; then the session's tool calls and its answer"></a>

It uses no model, and it has two jobs.

Plan follow-ups. When a session stops with plan steps open, it sends the next step with your practices, under the
permission you give once in Settings. It did so live on 7, 8 and 9 December, the permission given by the operating
script on the owner's instruction ([query 07](../demo/README.md#the-walkthroughs-memory)). On 9 December, on the build
that ships, a session stopped with step 10 of its plan open; the Overseer's message (right) took it to the end, and
the session reported 19 tests passed, 0 failed.

The stale-rule check. In the Inspector it reads the ledger and says when the selected session was delivered a revision
that an approved one has since replaced ([seen on the public recording](images/app/overseer-guidance.png) on
6 December; two headless tests cover it). Live, it can send one fixed lookup of that revision to a rule-review
session, once, with your permission. Four tests against a real Relate process cover what the store admits, and it ran
once on 3 December with consent given by a test fixture, not by a person. Nine headless tests cover its dialog, the
one-time send, Revoke and what is shown afterwards, with a controlled stand-in for Claude Code and no model; one shows
that a session cannot give itself the permission (the host answers 403). No person has yet given it in a live run.

The model-backed Overseer of the design is not built.

<br clear="right">

## Git history in the app

The Memory view's *Git history* scope reads the four Git-derived stores with fixed, read-only Cypher and never writes
them. Two independent agents checked it, and it was opened in the real app on 6 December. Dense stores are small in
the graph area: 64 of 78 file counts for Relate's Toolchain rule do not fit at once, and the screen says so.

## Relate versions

The app and its tests pin 1.0.1. Every shipped store was also opened and queried on 1.5.0.

## Outside repositories

Three, read from Git at one pinned commit each. Two of them hold only commits since 1 September 2025, because the whole
history would pass this app's size limit; those two do not run in the page's Cypher box, because an exact copy cannot
be filled from their data, while Relate's repository does. Only five well-known instruction paths are read, not nested
instruction files.

## Other harnesses

The live loop was proven on Claude Code only. Support for Copilot and Codex is incomplete and was used for no result
on this page.

## Size

Built for a task or a week of work. The app limits its own stores to about 20,000 entries; that is this app's choice,
not a limit of Relate. The build store has 14,740, and the importers refuse to go above the limit.
