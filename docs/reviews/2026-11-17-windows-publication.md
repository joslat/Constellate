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

The owner's first corrected run20379 terminates21passed/0failed/0skipped. After adding real
source-policy races, original29261 terminates27/0/0. Those cases change root, concept-directory
or configuration policy at IntentCommitted and BeforeRename; strict source/displaced checks
still reject the change. The owner adds original-receipt retry and default ambient-policy
coverage, then starts affected operation63572 with durable windows-publication-affected.trx.
Original63572 now terminates exit0:55passed/0failed/0skipped,214.2967seconds by TRX timestamps.
It covers28 Windows access cases,22 publisher cases and five existing export/integrity cases.
Windows-only bodies return at platform guards on Unix; a Unix runner pass does not prove those
Windows bodies executed.

## Frozen correction and final reviews

The owner freezes `26894b7a2498e9d7009f710300f2fe83010cf0dd` on the isolated repair branch.
Exactly three files differ from its clean `e23f407` base:

| File | SHA256 |
|---|---|
| src/Constellate.Store.Relate/MindPublicationAccess.cs | 2B8C63541A626FC97778E18FAF4A98395502F9FE61CA7D4A5A8722E2CC2F0355 |
| tests/Constellate.Store.Relate.Tests/WindowsPublicationTests.cs | 2A9FEB60BD2E35B3D630C03D56C724A16955AF0662821EB34F6729EB0A254810 |
| src/Constellate.Store.Relate/MindPublisher.md | DF5C242429452BBF2860062B6AF68526097454B221EE053B84E63E0529636DA5 |

The owner reports clean tree/index, correct scope and whitespace. Other publisher/source/schema
code is byte-unchanged. Root separately verifies that Main's source/tests/CI still equal that
base, so its newer progress commits introduce no source divergence. Root independently checks
all three full hashes and the saved affected TRX:55executed/55passed/0failed/0error/0timeout/
0notExecuted, outcomeCompleted.

Both final read-only source reviews now close at26894b7 with no required findings. Correctness
verifies the narrow predicate, unchanged source/displaced guards and original-receipt/canonical
recovery with later-policy preservation. Design/privacy verifies cohesion, unchanged buffers,
stage-only calls, complete negative/race coverage and fixed internal diagnostic facts without
public API or Host coupling. Both verify exact scope/hashes/whitespace and perform no runtime
actions. The owner is authorized to run the complete Store suite once on frozen code/tests.
That result, coherent integration and changed-source platforms remain pending.

Keep source/branch checks, exact words, access protection, durable original receipts, newer
bytes and publication fences intact. Do not reset workspace/global permissions, copy unrelated
Host machinery, weaken conflict tests, change account/security settings or retry unchanged CI.

## Remaining acceptance

The bounded correction, affected checks and both final source reviews are closed. Complete
full Store verification, integrate the reviewed snapshot, then run integrated checks/replay and
a changed-source platform run. No repair is yet integrated or platform accepted. Actual Copilot,
file-candidate approval, full B7, whole-track acceptance and native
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
