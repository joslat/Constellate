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
