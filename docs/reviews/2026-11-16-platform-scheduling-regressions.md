# Platform scheduling regressions

Status: two owner repairs in progress; no retry-to-pass or production acceptance weakening.

CI43880816050 at09a864e passes all11 suites/1011 tests on macOS133345885755 with0 failures/skips.
Windows133345885758 and Linux133345885790 each finish1010 passed/1 failed/0 skipped.
Freshness passes all three. This supersedes any pending-run assumption; the last complete
three-platform green baseline remains e7cd682/939.

## Windows controlled capture cleanup

ReadbackCdbCaptureTests.AttachTimeoutSettlesOwnedDebuggerAndDoesNotWaitForQueryInput expects
attach-timeout but receives debugger-cleanup-unconfirmed. Preserve unknown-cleanup reporting.
The installed x64 CDB is configured, but passed alias-test output is hidden, so actual attachment
is not established from this log. No native Relate AV recurs in this run.

The Store owner investigates the fake exit/pipe-EOF continuation scheduling under xUnit context
with a controlled held-context regression. One isolated unchanged local case passes; no repeat
loop or resolution claim follows. Production budgets/assertions remain unchanged pending evidence.
The owner also proposes fixed actual-attachment proof visible in CI without raw debugger output.

## Linux headless window test dispatch

LiveLedgerTests.ConnectedEmptyLedgerShowsNoInventedWorkspaceTaskOrProposal fails cleanup with
Avalonia's cross-thread access exception. The stack goes through Window.Title/MainWindow.Refresh,
ReplayController.FeedUnavailable, LiveLedgerSession.Refresh/Publish and ConnectProbe's inline
dispatcher from the retained background reader.

The App owner reproduces the exact failure locally: hold the background read on a controlled
barrier until the headless window listens, release it and await an actual publication. Runtime
red is1 failure/0 passes. Production supplies UIThread.Post; this window test passes inline
dispatch. The proposed test-only fix supplies the UI dispatcher and waits for actual publication.
Production prefix validation, exception retention and cleanup remain intact. Focused/full checks
and both independent rechecks precede integration.

No actual CDB/native crash, model/SDK/auth, generated-source or native UI action is performed by
these owner repair assignments. Actual model inference remains stopped after QuotaExceeded/HTTP402.

## Accepted repairs and integration result

Linux repair ed4ca2 changes only LiveLedgerTests.cs. Owner focused13/full App111 pass; correctness
independently passes13/0/0 in5seconds. Both reviews close with matching freeze hash and preserved
cleanup/prefix policy. Root merges428d4df. Production code is unchanged.

Windows repair cdfb1b9 adds two failing-then-passing held-context regressions. The fake settles
EOF before exit acknowledgement in a neutral context; the helper pump avoids capturing its
initiating context. All timing budgets and cleanup-unconfirmed reporting remain unchanged.
Owner27 controlled/full Store58 pass; correctness independently passes27/0/0 in510milliseconds.
Both final reviews close, including Root's TRX logger and fixed-status projection. Root validates
the exact CI projection against9 controlled XML cases: safe states, private/unknown text,
duplicates, wrong test, missing data and forbidden DTD. No raw output is emitted/uploaded.
Root mergesfefee95 after coordinating the two App project references indd8718a.

Root's combined command `dotnet test Constellate.slnx -c Release --no-restore --verbosity quiet`
onfefee95 terminates41506 with1022 passed/1 failed/0 skipped. Store58, App111 and the other
eight suites pass. Fixture has47 passes/1 failure in
SourceRecoveryTests.RepeatedAllInputControlMustRemainCorrectAfterRecovery. Quiet output omits
the original error/stack, so its cause remains unknown. One compiled focused console-normal
diagnostic passes unchanged; this is not a resolution. E investigates retained artifacts and
bounded failure evidence without weakening exporter/measurement/cleanup semantics or retrying
to pass. Future integration output must retain visible failure details. The last full local
green remains986 at4835036. New three-platform verification is still unrun.

Read-only artifact investigation finds the original failed run, separate from the focused pass.
Build succeeds; initial full/empty/subset exporter controls and row17/Before receipt are present.
Resume stdout/stderr are empty and resumed.json is absent. Durable state is cursor23 with22 rows
through23; a parseable pending file is cursor24 with the same22 rows. This locates divergence in
resumed importer persistence before the exporter-control assertion. It does not establish an I/O,
sharing, timeout or host-selection cause. The worker currently discards its exception on exit2.

Root authorizes diagnostics only: fixed worker phase, closed exception category and numeric
HResult to private stderr, excluding messages/stacks/paths/source. A controlled IOException
regression must preserve no-measurement semantics and private diagnostics. Improve bounded test
failure correlation. No durability/exporter/time-budget/retry behavior changes are authorized
from this incomplete evidence; original cause remains unknown.

The four diagnostic requirements reproduce runtime red: three controlled worker faults have no
fixed stderr phase/category/HResult, and private bounded failure context is absent. Implementation
is in progress in three existing fixture paths; no original-case rerun or behavior change occurs.

The diagnostic candidate now passes4 focused and52 full fixture tests,0 failures/skips (9/95seconds),
original26918 terminal. Both independent reviews close with no material findings; correctness
independently passes4/0/0 in9seconds. Closed literals/HResult32 and best-effort opaque-run context
exclude raw messages/stacks/paths/source. Exact original exception/message/wrong23 requirements
remain intact. No durability/exporter/deadline/retry/measurement behavior changes; the original
intermittent persistence failure remains unresolved.

Owner commits the accepted three paths asdafeea8; Root integratescbfee24. No additional behavior
change or standalone original-case retry accompanies this merge. Final combined verification
will use visible failure logging after the App inspection/check review repair is ready.

## New Windows Agent Host initialization failure

CI43889976895 at3d25b82 completes1046/0/0 on Linux133378223682 and macOS133378224360.
Windows133378224154 finishes1045/1/0. The failing case is
AgentHostTestSessionLauncherTests.ShutdownWithAnUnconfirmedCloseReleasesOnlyTheOriginalTicketsCleanupClaim:
WebSocketException/inner broken pipe at InitializeAsync466 through ReplyAsync539/SendAsync537,
before the intended unconfirmed-close scenario. This does not establish a production cleanup bug.
Source-only investigation will examine fixture phase deadlines and deterministic synchronization;
no retry-to-pass, timeout bump or ownership-guard weakening is authorized without evidence.

Store58 passes and no native AV occurs. The always-run safe TRX projection prints the actual
fixed report `Native crash capture: not reported (attach-failed).` CDB availability/configuration
is confirmed; attachment is not. Source/primary-doc investigation of the exact flags, script,
pipe and readiness path precedes any diagnostic/helper amendment. No raw debugger output/dump,
manual CDB launch or binary repin is performed. Both new investigations are separate from C's
native evidence-correlation feature work.

Read-only AHP analysis finds the cleanup-only fixture gives initialization the same one-second
OperationTimeout. If the fake reply fails, InitializeClientAsync skips awaiting the original
client task. Broken pipe proves transport closure, not timeout causality. Proposed separate
test repair pre-arms the receive, awaits both original setup tasks, and makes successful
initialization/creation barriers before explicitly losing disposeSession's response. Existing
uncertainty/ticket cleanup assertions and the adjacent deadline-specific test remain intact.
C's owner will make this as a separate change after the active evidence-proof slice.

CDB attach-failed currently means stdout EOF before the readiness marker. It does not establish
OS attach rejection. Microsoft syntax specifies the single-token -netsyms:no while prose is
ambiguous. The Store owner now implements that canonical invocation plus nullable observed
debugger exit code captured before detach/kill when readiness fails. Controlled argv/early-exit/
unknown-after-cleanup tests precede review; neither source documentation nor those tests prove
the original CI cause. No raw stderr/message categories are introduced. Network-symbol policy
is not a verified guarantee that the entire debugger process has no network access.

The Store candidate's canonical argv and nullable pre-cleanup exit requirements reproduce
controlled failures, then33 controlled cases pass. Full Store and exact two-line TRX evidence
remain in progress before freeze. Root's matching CI projection independently filters one fixed
startup line alongside the primary report. Nine exact-body controlled XML cases pass: zero,
one/negative exit codes, unknown, private text, lowercase hex, duplicates, trailing text and absent
data; only two safe lines emerge. This proves projection behavior, not actual debugger compatibility
or the old attach-failed cause. Both code reviews precede another CI run.

Store owner now freezes29068cfd with four test/component paths;33 focused/64 full Store tests
pass,0 failures/skips, original70580 terminal. Missing-path alias passes and exact TRX selection
contains the expected pair of fixed primary/startup reports. Correctness independently passes33
cases in901milliseconds. Design closes with no required findings after checking the exact four
paths and Root's CI projection; its source/whitespace checks pass without execution. Root merges
b31e5b9 and runs `dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"`:
64 passed,0 failed,0 skipped, exit0,22seconds (original64325 terminal). No actual debugger/native
AV runs. Actual Windows CI compatibility and the original incident cause remain unverified.

The separate Agent Host fixture repair reproduces one retained-initialization failure, then
passes two focused cases and all52 launcher-class cases. It awaits both original setup tasks,
uses acknowledged setup barriers, validates the exact original disposeSession request and
explicitly aborts the synthetic peer before its response. Existing uncertainty/cleanup ownership
assertions remain. Full AHP verification and independent reviews precede acceptance; no production
timeout, retry or ownership policy change is made. The one-file candidate freezes as591e3f3:
full AHP553/0/0, exit0,57seconds, original59537 terminal. Both independent source reviews close
with no material findings, exact one-file scope and whitespace verified. They run no tests to
avoid racing the owner's subsequent proof build. Root cherry-picks only this accepted fixture
as9d47437, excluding the unaccepted proof feature, and runs:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~AgentHostTestSessionLauncherTests --logger "console;verbosity=minimal"
```

52 passed/0 failed/0 skipped, exit0,653milliseconds. This validates the integrated fixture,
not an explanation of the earlier CI transport closure. Combined solution and Windows CI follow.

## New combined-run fixture failures

Root's visible full solution command on9d47437 (original57873) has exposed two fixture failures:
ExactObservedSourcesAreBuiltAndRunInDistinctRecoveryProcesses(false,Before,23) reports that the
observed importer resume failed; CorrectControlProbesCannotHideAFalseRecoveredRowSummary instead
reports that the importer did not reach the requested interruption before its exporter assertion.
The original full process terminates exit1:11 suites,1066 passed/2 failed/0 skipped; fixture50/2/0.
No focused retry is used as a resolution. All ten other suites pass, including Store64, Host84,
AHP514 and App130. The accepted private worker diagnostics now permit a read-only investigation
of exact retained phase/category/HResult and file states. No cause, timeout increase, durability
change or test weakening is inferred from these failures.

Read-only investigation links both failures by exact normalized controlled-source bodies, copied
source byte equality and receipt/timestamp states. ExactObserved resume.stderr has only the fixed
69-byte diagnostic `source-recovery-fault phase=import category=access hresult=80070005` at
15:16:42.602UTC. Durable state is cursor24/22rows, missing17,24; pending state is cursor24/23rows,
missing17. Control and row17/before fault receipts exist; resumed receipt does not. The false
recovered-summary test records the same fixed diagnostic during interrupt at15:16:56.169UTC:
durable cursor11/11rows, pending cursor12/11rows, control receipt only. Both states parse with
no duplicate/bad payloads; other worker streams are empty. Windows maps80070005 to access denied.

This identifies import/access failure, not its persistence operation or external cause. A complete
pending file does not prove successful flush/close or failed File.Move. Authorize only fixed
allowlisted Commit operation diagnostics on the original caught exception, preserving rethrow,
durability and no-measurement semantics. Deterministic real-file faults and two reviews precede
acceptance. No retry/delay, ACL/security setting, timeout or speculative durability fix is added.
