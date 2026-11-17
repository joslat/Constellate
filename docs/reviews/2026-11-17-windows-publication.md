# Windows publication integration repair

## Failed gate

Original [CI44029394578](https://github.com/joslat/Constellate/actions/runs/44029394578), attempt1,
completed with failure at `a747bfcfad45155fb77fdc275b0083ae4e0ec49c`.

| Platform | Passed | Failed | Skipped | Job |
|---|---:|---:|---:|---|
| Windows | 1,536 | 32 | 0 | 133857384316 |
| Linux | 1,568 | 0 | 0 | 133857384006 |
| macOS | 1,568 | 0 | 0 | 133857384414 |

Each platform reports all11 suites. Linux/macOS additionally confirm build0warnings/errors
and dashboard freshness. Windows failures are Store28, Host2 and App2. Most exports return
Conflict where success is required; later boundary probes often are not reached. One native
pipe-closure case and missing-publication readback require separate attribution. Do not assume
all32 failures have one cause. Debugger attach failure is separately unconfirmed as a cause.

Exact test command from CI:

```powershell
dotnet test Constellate.slnx --configuration Release --no-build -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFilePrefix=ci"
```

The original failure stays recorded. Prior local coverage and Linux/macOS success do not
override it; B7's integration gate remains open and its next increment waits.

## Owned diagnosis

The Store owner works only in its source/tests and component note, in `.worktrees/store`,
branch `track/store-windows-publication`, based on clean `e23f407b230e62dabb36ef821ae06825583f4542`.
The prior publisher branch remains preserved. No other component or caller repair is assumed.

Current hypothesis: exact Windows access-policy roundtripping may reject inherited policies
before publication. This is not yet an established CI cause. Original owner operation58257
terminates exit1 with0passed/3failed in20seconds: existing inherited root, concept-directory
and configuration policies all turn expected successful export into Conflict under unchanged
production guards. An initial compile-only fixture error is excluded from RED evidence.
The owner retains the operation output/TRX. Original74192 then terminates exit1 with the same
three failures and locates the first rejected setter readback: expected control32772 becomes
33796 (only AUTO_INHERITED1024 added), while the full ordered raw ACL is byte-identical with
three entries. Root, concept directory and configuration file all exhibit this difference.
No intent or rename is reached. Diagnostics contain fixed scalars only, with no paths,
identities, descriptors, rule words or tokens. This confirms an actionable local defect;
it does not yet establish identical CI causation.

The proposed correction is limited to the stage-setter readback: permit the exact original
descriptor or this single measured metadata addition on an unprotected legacy policy, requiring
all other control flags and ordered raw ACL bytes to match. Source/preflight/displaced checks
remain strict. Both independent reviewers are assessing the proposal; negative-policy and
source-metadata-race regressions are required before acceptance.

Keep source/branch checks, exact words, access protection, durable original receipts, newer
bytes and publication fences intact. Do not reset workspace/global permissions, copy unrelated
Host machinery, weaken conflict tests, change account/security settings or retry unchanged CI.

## Remaining acceptance

Confirm the measured policy difference and its permitted preservation semantics, implement
the smallest correction, then run affected/full Store checks, independent correctness and
design reviews, integrated verification and a changed-source platform run. No repair is yet
accepted. Actual Copilot, file-candidate approval, full B7, whole-track acceptance and native
manual UI checks remain unrun or open as recorded in the main tracker.

## Progress visibility

The dashboard now shows this failed current platform run above the explicitly labelled last
accepted platform build. Local combined test coverage has its own label. The existing phase
chain, direct task predecessor/successor explorer and blocker reason/unblock/evidence fields
remain in place; A-H still identify owners, and no whole track is signed off.

Root ran `./tools/progress/Update-Progress.ps1 -Stamp`, then `-Check`: eight tracks,69 milestones,
current source/review fingerprint and1,568 recorded local passing tests. This count is historical
local coverage, not a new test run or the failed Windows CI verdict. `git diff --check` exits0.
The generated executable script parses with Node `vm.Script`; an initial shell-quoting error
was corrected by passing the check through stdin. No browser, native UI or product test ran
for this documentation/template update. Owner regression operations above are separate evidence.

Independent read-only reviewer `host_caller_correctness` reports no required findings in the
Root docs/dashboard delta: current failure versus prior accepted build/local coverage is clear,
B7 remains held, whole-track completion remains false, dependency/blocker records remain intact,
and the new CI display uses existing value escaping and restricted-link handling. No reviewer
edits, builds, tests, browser or UI execution occurred. This is a progress-display review,
not acceptance of the Store correction or current failed platform build.
