# Platform scheduling regressions

Status: bounded publication resilience is reviewed/integrated as3563ce8. Latest full Windows
verification passes1257/0/0 and authored replay passes. Backend gate remains open pending
current repaired-source platform acceptance; original denial actor/cause remains unknown.
See the final section for current evidence. No retry-to-pass or production acceptance weakening.

## Original regression evidence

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

The diagnostic candidate directly catches pending-open/serialize/flush/close/publish exceptions
instead of guessing from the last entered phase. Explicit finally-disposal retains the prior
using semantics, including a close failure replacing an earlier body failure. Best-effort fixed
Data tagging cannot replace the original error; the worker emits only the five allowlisted tags
as an optional suffix. Ordinary worker failures keep the prior fixed output. Four new requirements
fail before wiring, then10 focused cases pass,0 failures/skips. Full fixture verification and both
independent reviews remain pending; this is diagnostics, not an incident fix.

The owner freezes exactly five fixture paths in1c76c893ea2a0377e188cac8055a81a92c39fced on173eb96,
clean tree/whitespace guards passing. Full original22814 terminates58 passed/0 failed/0 skipped,
exit0,2minutes5seconds. Final design review closes at that hash with no required findings after
source/whitespace checks only. Correctness review and independent focused verification remain
pending. Serialize/flush/close runtime faults have not been injected; only source inspection
covers those direct catch points. Original incident directories remain unchanged.

Final correctness also closes1c76c89 with no material findings and independently runs the exact
ten-case filter from LiveSourceRecovery.md using --no-build --no-restore and console-minimal:
10 passed/0 failed/0 skipped, exit0,23seconds; original3188 terminal. It verifies direct-operation
provenance, original exception/disposal behavior, strict suffix and no measurement/privacy.
Root integrates the five-path diagnostic increment and starts one new full solution verification
with visible output on original30093. This new source permits precise operation reporting if the
access failure recurs; a passing run will not establish an incident fix.

Original30093 on cfd9db6 terminates exit1:11 suites,1123 passed/1 failed/0 skipped; fixture57/1/0.
Only ExplicitDotnetHostRunsBuildAndEveryWorkerWithoutReadingOrMutatingAmbientHostSelection fails,
before its requested interruption. Exact retained copied source bytes match its original host-check
templates. Interrupt stderr is exactly the fixed87-byte line
`source-recovery-fault phase=import category=access hresult=80070005 operation=publish`
at15:30:44.624UTC. The directly caught call is File.Move(temporary,path,overwrite:true). Durable
state has cursor12/12 correct rows; pending state has cursor13/13 correct rows. Initial control
receipt/probes pass; fault and resumed receipts are absent and resume never starts. The files are
currently neither read-only nor redirected; this later observation does not establish denial origin.

Next is a bounded read-only owned-handle and current rename/delete-permission audit. One isolated
owned-file sharing probe may test whether a deliberately held source/target lacking delete-sharing
reproduces that same category/HResult. It cannot identify the original actor or justify a speculative
retry/ACL/publication-strategy change. Original failure artifacts and all actual worker sources stay
untouched; no original-case rerun follows this full result.

## Windows CI at504e433

Run43895913810 completes1118/0/0 on macOS133399311672 and Linux133399312250, with freshness
passing. Windows133399311960 terminates1116/2/0; Store64, AHP564 and fixture52 pass. Two existing
App cases fail: BaselineGenerationTests.CloseCancelsAndDrainsTheOriginalGenerationWhileReceiptRoutesRemainLive
times out at line112 after21seconds; LiveWorkspaceTests.FreshStartupUsesFourFixedScopesAndOnlyObservedStartsReachTheReadModel
reports wrapped startup failure at Recording, line46, after56seconds. Neither establishes a
production cause from the available error. A separate source-only triage examines original
setup barriers, retained tasks and scheduling; no timing/guard weakening or retry is assumed.
The active Proposer increment may add required internal interface members in those test files;
any CI repair remains a distinct, reviewed change after its freeze.

The safe projection now reports actual `Native crash capture: attached; no second-chance access violation observed.`
and `Native debugger startup: exit-before-readiness=not-reported.` This establishes attachment
compatibility in that run after the canonical argv change. It does not establish the previous
attach-failed cause or resolve the original intermittent Relate access violation. No raw debugger
output is emitted or uploaded. Bounded native diagnostics are now validated on actual Windows CI.

The read-only publication audit finds no retained owned handle on pending/target: Commit closes
pending before Move; ReadAllText completes before the next commit; the lifetime-exclusive handle
belongs to the separate lock file; parent verification reads source/assembly or post-exit state.
Later applicable-ACE aggregation shows Delete/Write allows and no matching denies, without
establishing failure-time effective access. No file or ACL is modified.

One isolated .NET10 Windows probe uses one File.Move(overwrite:true) per fresh owned case. Normal
publication succeeds; holding pending without delete-sharing yields io/80070020; holding target
without delete-sharing yields access/80070005, matching the incident category/code. Held cases
retain pending and old target. All owned handles close and ignored artifacts remain. This is a
controlled possible condition, not identification of an original holder or cause. Initial compile
argument MSB1008 and sandbox/private-NuGet-config setup errors are corrected before its single
execution through normal authorized build escalation; neither is product-red evidence. No retry,
ACL/settings/publication strategy change or original worker repetition follows this probe.

Source-only CI triage finds a definite fixture lifetime gap: the ten-second close assertion may
throw while the retained whole-owner close continues, and that case lacks await-using/finally
before Paths.Dispose. Its four sequential end receipts each allow20seconds. This establishes
abandoned cleanup risk, not the initial delay's cause. Recording's wrapped original error is
unavailable, so the next separate two-test-file slice adds retained cleanup/barriers and only
fixed test diagnostic counters/category/nullable HTTP status. The Proposer source increment is
already accepted separately; no production timing/guard change or old-case retry is made.

Root additionally makes an explicit CI resource decision: add only -m:1 to the existing solution
test command. The [MSBuild node budget](https://learn.microsoft.com/en-us/visualstudio/msbuild/msbuild-command-line-reference)
limits project-level overlap; project coverage, TRX output, test assertions and in-framework
concurrency remain. This is a bounded resource policy after observed overlap, not attribution
of the CI failures. Both independent source reviews close with no findings and whitespace checks
passing; the new combined run remains pending. Neither reviewer runs tests for this flag-only
change. No test list, alternate launcher or timing increase is added.

The separate two-file App fixture repair reproduces one failed post-assertion cleanup-barrier
requirement and eight failed start/end sink diagnostic cases before wiring. Await-using/finally
now retains both the original generation and close tasks; cancellation-seen and a held final-end
receipt establish the intended cleanup ordering. Existing5/10second assertions and production
HTTP budgets remain unchanged. Fixed attempt/ack counters, closed fault category and nullable
HTTP status preserve independent facts; raw exceptions remain private. Startup failure rethrows
with only the fixed scalar diagnostic printed. The original focused verification is still live;
full App and both independent reviews remain pending. No collection/CI/production change is mixed in.

The exact two-file fixture candidate freezes as85449d73f2f7afa202d01c7457f26fd5875193cc on822483ac,
clean tree and scope/index/whitespace/hash guards passing. Focused original55102 terminates
43 passed/0 failed/0 skipped, exit0,14.83seconds; full original42273 terminates180/0/0,exit0,
42.77seconds. No further edits or owner tests run. Independent source reviews and the correctness
focused recheck are active. Passing local tests do not establish the original CI delay/recording
cause or resolve the separate publication/access-denied incident.

Both final fixture reviews close85449d73 with no material findings, matching the two frozen
hashes and scope/whitespace checks. Correctness independently runs:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --no-restore --filter "FullyQualifiedName~BaselineGenerationTests|FullyQualifiedName~LiveWorkspaceTests" --logger "console;verbosity=minimal"
```

43 passed/0 failed/0 skipped, exit0,13seconds; original85100 terminal. Design checks source and
hashes only. Root integratesd6798c4 and starts one combined full verification, original7993:

```powershell
dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"
```

Original7993 terminates exit0:11 suites,1174 passed/0 failed/0 skipped. Counts are Contracts123,
Store64, Mind6, Host84, AHP564, Hooks4, App180, Checks31, Fixture58, Budget59 and Memory1scaffold.
Captured output shows the next project test begins after the previous result under the node
budget. No command restart occurs. Worker Fixer builds/tests are now released. This later green
result establishes integrated execution, not the earlier incidents' cause or permanent resolution.

The authored replay command exits0 on the same build:21 Applied authored events, only chat1 stale,
one correct passing provenance row and UiInitialized=false. Original37866 is retained to terminal;
owned child5600 is absent afterward. The public --verify-live-startup command with the exact trusted
dotnet/pinned Relate paths also exits0: four original contexts prepared,42 accepted observations at
readiness/46 closed,0 pending/uncertainty/overflow/unavailability, confirmed receipts/drain/runtime
shutdown, UiInitialized=false and ModelExecuted=false. Scoped inspection finds0 remaining bridge
descriptors and0 run-scoped processes. No model task, human words or native UI is sent/launched.

The exact public backend command is:

```powershell
dotnet run --project src/Constellate.App -c Release --no-build -- --verify-live-startup --dotnet 'C:\Program Files\dotnet\dotnet.exe' --relate-binary 'C:\git\joslat\Constellate\tools\relate\bin\relate-windows-amd64.exe' --live-root 'C:\git\joslat\Constellate\.relate\public-live-startup'
```

Root commits/pushes the reviewed source/integration records as3fdb1aa. New cross-platform
CI43901635521 is created for that revision; its test command includes the reviewed -m:1 policy.
No new CI result is inferred while the jobs run. Worker Fixer implementation continues separately.

## Combined final-check verification and pending Windows job

Root's new full solution command on2114cd5 (original71471, --no-restore/-m:1/console-minimal)
reports two ExactObservedSourcesAreBuiltAndRunInDistinctRecoveryProcesses failures before the
requested interruption: non-atomic Before/23 and After/24. Original full execution is retained
until terminal; no final totals, failure operation/cause or relationship to the reviewed App
increment is inferred. Existing private operation diagnostics will be correlated read-only;
there is no unchanged-source retry or speculative persistence change.

Separately, Windows job133433257584 at0fe6cc6 remains authoritatively in Test, started16:18:32UTC.
An attempted log read returns BlobNotFound while the job is live; that is not process termination.
The job is not cancelled/restarted because observation is quiet. Root proposes a future CI Test
step bound30minutes plus standard VSTest per-test5minute hang diagnostics with dump type none.
The [official VSTest option](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest)
terminates a timed-out host without collecting a memory dump when none is selected. Existing
solution scope, project budget, TRX output, assertions and production timeouts remain unchanged.
Two independent source reviews precede adoption; this is bounded observability, not a cause/fix.

Original71471 now terminates exit1:11 suites,1252 passed/2 failed/0 skipped. All App260 and
the other nine non-fixture suites pass; fixture56/2/0 contains only the two reported interruption
failures. Read-only correlation finds both fixed87-byte import/access/80070005/publish diagnostics:
16:33:43.579UTC has durable cursor6/6 rows and pending cursor7/6 rows;16:33:47.612UTC has durable
cursor14/14 rows and pending cursor15/14 rows. Both initial controls pass, with no fault/resumed
receipt or resume start. JSON and payloads are valid and copied source matches originals. The
Before/After assignment follows xUnit order/timestamps, not an absent fault receipt. This repeats
the observed publication failure; it does not identify the denial origin. No retry follows.

Both independent source reviews accept the future30minute CI step/5minute per-test dump-free
hang policy with no findings. Root validates ordinary runtime option compatibility on the pinned
platform with the small existing domain suite:

```powershell
dotnet test tests/Constellate.Mind.Tests/Constellate.Mind.Tests.csproj -c Release --no-build --no-restore --blame-hang-timeout 5m --blame-hang-dump-type none --logger "console;verbosity=minimal"
```

6 passed/0 failed/0 skipped, exit0. Blame reports all tests finished and no sequence file generated.
This proves accepted options/ordinary execution, not hang termination behavior. Original Windows
job133433257584 is unchanged and still running. Failure-time attribution for only the owned
publication target is the current bounded investigation; global settings and publication behavior
remain unchanged. UI preparation is stopped by the backend exit gate.


## Current replay and remote-publication limitation

On ec8a87a, `./demo/replay.ps1 -Verify -Moment Passing` terminates exit0, original59472.
It applies21 authored events, reports only chat1 stale and one correct passing provenance row,
with UiInitialized=false. Exact scoped process50428 is absent afterward. The initial sandboxed
CIM read is denied; the authorized exact-PID read succeeds with0 remaining processes. This replay
executes neither a harness nor a recovery check. No failed fixture case is retried.

The reviewed current commits remain local. `git push origin main` is rejected by automatic
approval review. Read-only checks establish origin=https://github.com/joslat/Constellate.git,
authenticated owner joslat, private visibility and admin/push rights; outgoing paths are only
reviewed App source/tests, docs and CI, with no tracked .relate/ or references.local.md. A second
review still requires explicit user authorization for exporting to that remote/default branch.
The narrow approval question is pending. No alternate transport or indirect push is attempted.
Current-platform verification therefore awaits authorized publication; local incident work proceeds.


## Scoped resilience replan inside the backend phase

The local controlled target-handle probe reproduces the exact access80070005 publication
failure, and the owned-handle audit finds no retained target/pending handle. This establishes
a compatible Windows denial class, not the original actor or whether each original failure was
transient. The [.NET10 implementation](https://raw.githubusercontent.com/dotnet/runtime/v10.0.0/src/libraries/System.Private.CoreLib/src/System/IO/FileSystem.Windows.cs)
forwards the underlying MoveFile failure. A separate [runtime report](https://github.com/dotnet/runtime/issues/114230)
describes a similar held-target overwrite failure; its environment is not evidence of ours.

Under delegated replanning authority, Root adopts the design review's pragmatic recommendation:
a small Windows-only publication retry for the exact observed80070005 condition, preserving
one already-flushed pending file and the same atomic replacement operation. A fixed small bound
and delay must fit within the unchanged outer worker deadline; no whole worker/check/test retry,
copy/delete gap, serialization retry, global setting, public knob or framework is introduced.
Exhaustion retains old durable/pending state and the first publication exception/stack/HResult;
other failures remain immediate. Controlled release and permanent hold must prove both outcomes,
then both independent reviews, full integration and current platform verification are required.
This is a resilience increment in progress, not a fix/result claim or original-cause attribution.

A standalone ignored Restart Manager qualification candidate was prepared and independently
source-reviewed, but is retired UNRUN: no build, native call or fixture wiring. It could identify
current resource users, not which actor caused the denial. Avoiding that production infrastructure
keeps this repair focused. One future-use review note remains with the deferred candidate:
Needed must be nullable on unqueried/skipped paths before any revival. No native qualification
or cleanup result is claimed from source review.


The user then explicitly approves this destination and future reviewed build pushes to
joslat/Constellate main. The same `git push origin main` succeeds, exit0:0fe6cc6..ec8a87a.
No alternate transport is used. Current-source CI43912825769 is authoritatively in progress;
it includes final-check App260 and the reviewed bounded Test step. Old43905546063 remains
independently live. No new result or qualification is inferred from workflow creation.


The owner reproduces3 failed/0 passed new real-file requirements on old Commit (72ms).
A test-only current-thread FirstChanceException observer releases/switches the exact owned
handle only after an actual native80070005, captures the exact first error, and is unsubscribed
in finally. No timing guess or production seam is introduced. The private candidate uses at
most5 Move attempts,25ms waits and a250ms elapsed guard, with unchanged serialization/flush/
disposal and outer deadline. Focused original48330 is retained; no green result is inferred yet.


Focused original48330 then terminates exit0:13 passed/0 failed/0 skipped,24seconds.
The filter includes DurableStateFileTests, DurableCommitFaultReports, UnrecognizedDurableCommitTags,
OwnedWorkerFaultDiagnostics and FailureContextKeepsBounded. Full fixture original14817 is retained
live; two independent reviews begin source-only while it runs. No full-suite result is inferred.


Owner full fixture original14817 terminates exit0:61 passed/0 failed/0 skipped,2minutes2seconds
(58 baseline plus3 new cases). The exact3-path candidate is freezing for final independent
reviews; no integrated gate is inferred. Separately ec8a87a macOS job133458993934 terminates
success: all11 suites1254/0/0 and freshness. Windows/Linux jobs are still active. This CI source
predates the publication repair; it is not final resilience/platform acceptance.


## Accepted repair and integrated verification

Candidatea9bd448883f9aa309054476545ab5981150e7b5c closes both final reviews with no required
findings at the exact3-path clean/hash-verified freeze. Correctness independently repeats the
same focused filter with --no-build --no-restore:13/0/0,exit0,23seconds,original89050terminal.
Design is source/hash/scope-only. Root integrates3563ce8 and runs the full solution command
with --no-restore/-m:1/console-minimal; original35923 terminates exit0:11 suites1257/0/0,
including Fixture61 and App260. No unchanged-source retry occurs. The original actor stays unknown.

On3563ce8, `./demo/replay.ps1 -Verify -Moment Passing` also exits0:21 applied authored events,
only chat1 stale, one correct passing provenance row, UiInitialized=false. Exact owned process
10940 is absent afterward. The command runs neither a harness nor a recovery check. Repaired
source platform checks remain required before H9 acceptance; public UI remains deferred.


## Current platform verification and superseded-run settlement

On continuation, c40be8e CI43916757476 is authoritatively in Test on macOS133472863310,
Windows133472864054 and Linux133472864091. `git diff --quiet 3563ce8..c40be8e -- src tests
fixture demo tools/relate Directory.Build.props global.json Constellate.slnx .github/workflows/ci.yml`
exits0: runtime/test/build/workflow inputs match the local1257 and replay-verified source. The
intervening change is the reviewed tracking documentation/tooling. No additional C#test/replay
is repeated solely for metadata. Required current platform terminal results remain pending.

Old43905546063 is superseded by terminal ec8a87a all-platform success plus the current repaired
workflow. `gh run cancel 43905546063 --repo joslat/Constellate` exits0 and requests cancellation;
the same authoritative old job133433257584 subsequently becomes completed/cancelled. It is
never counted as a pass or restarted. Its now-available log contains one completed suite,
Fixture58/0/0, then App test-project start and cancellation acknowledgement. There is no full
solution/App result or original hang attribution. This is settlement of an obsolete owned run,
not cancellation merely because observation was quiet. New accepted-source checks remain the gate.


## c40be8e terminal platform results and new recorder-fixture failure

CI43916757476 terminates: macOS133472863310 and Linux133472864091 each pass all11 suites,
1257/0/0 and freshness. Windows133472864054 finishes all11 suites1256/1/0 with freshness.
Its fixture61 passes, establishing the controlled Windows publication-resilience branches.
No testhost abort/hang-timeout occurs; Blame reports all tests finished and no sequence file.

The sole failure is AgentHostTestSessionLauncherTests.
UnprovenOrNonemptyChatCannotBecomeABindingButOnlyItsOwnedSessionIsCleanedUp, parameter
invalid-chat-provider,2seconds. OperationCanceledException originates at PipeStream /
ManagedWebSocket.SendFrameFallbackAsync, through AgentHostRpcConnection.SendAsync137 /
RequestAsync128 / InitializeAsync108 / AgentHostTestSessionLauncher.InitializeAsync57 /
test112. This is initial handshake, before the mismatched-provider binding assertion. AHP has
563 pass/1 fail; other suites pass. The failure is not attributed to a real harness or the
publication change. The test queues its fake peer through Task.Run; the existing
InitializeClientAsync helper starts the receive first and retains/joins original tasks.
The C owner audits that concrete coordination/retention gap while preserving2s operation/
creation,500ms shutdown and10s fixture limits and strict binding assertions. No unchanged
rerun or product UI preparation occurs. H9 remains open until the reviewed repair and current
verification pass. Initial diagnosis is a hypothesis; original scheduling cause is not proven.
