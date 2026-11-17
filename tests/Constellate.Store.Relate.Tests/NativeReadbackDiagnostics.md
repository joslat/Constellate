# Optional Windows readback crash capture

## Current timeout observations (17 November 2026)

Root's original unified run10141 terminated exit1:11suites/1,660passed/1failed/0skipped. The
sole failure is the alias readback's `TaskCanceledException` at the original20second exit wait;
failed test stdout is empty. The1m16s test duration includes five sequential approvals/exports
and teardown, and does not measure query time alone. No CDB was configured. Root's bounded
Application Error event observation found no matching record; that does not rule out a native
issue. The earlier0xC0000005 incidents below remain separate unresolved observations. No cause,
fixture defect, timing fix or pin/settings change is inferred from this timeout.

The new test-only diagnostics retain the exact original query,20second acceptance token,
single process, zero-exit check, JSON decoding and business identity assertions. Before native
start, one best-effort event page observes actual approval receipt/projection/export counts.
It has its own two-second cancellation policy and settles the original read before the original
native20second token is created. Faults and cancellation produce fixed unavailable states with
nullable counts, never fabricated zeros, and still permit the original native query. The same
read is retained through terminal even if cancellation settlement exceeds that observation bound;
no `WaitAsync` abandonment is added here. Missing or incomplete facts remain explicit. Fixed Stopwatch marks identify receipt read, process start,
stdin write/close, exit wait, stream join, assertion, JSON decoding, cleanup and snapshot stages.
No receipt identities, paths, words or arbitrary errors are added to public diagnostics.

On failure, the pre-cleanup child-exited observation and exit code are nullable and never
backfilled with the kill/cleanup result. Both original stream-task states are observed before
cleanup. The exact original child is reaped, then both original reads are joined on every path.
A two-second cleanup-observation limit closes only their original pipes if needed, and still
retains/joins those same tasks rather than abandoning them. This is an observation bound, not a
hard wall on cleanup. Reap/close failures and unavailable/faulted/cancelled reads stay distinct;
a successful empty stream is not substituted for missing data. An original failure propagates
by bare rethrow with the same exception and throw site. Cleanup failures cannot replace it;
cleanup failure after an otherwise successful readback instead fails the test with a fixed message. Diagnostic
failures are separately classified and do not turn a failed readback into a pass.

The failure summary contains only fixed stage/category/state values, elapsed milliseconds,
nullable pre-cleanup exit, counts and one opaque snapshot ID when complete. Complete JSON-row
count is reported only for a fully available valid stream of at most64Ki characters. It is not
a native-success or query-completion assertion. The strict original exit and identity checks
remain required. Native nonzero-exit assertions now omit raw stream/path/query text from public
output; bounded excerpts belong only to the private failure snapshot.

Only after the original owned child is positively reaped may failure retention copy this test's
positively owned GUID repository's `.mind` protected files. Existing nonredirected source/path
classification is reused. A fresh private directory under ignored `.relate/readback-failures/`
holds at most128files/1MiB of protected source plus at most4,096characters per stream excerpt
and a fixed manifest explicitly labelled `post-failure-post-reap`. It is not a failure-time
atomic snapshot. Protected-file hashes are rechecked before marking the copy complete. Engine
cache/sidecars/derived views, `.git`, `.relate`, the live server database, auth stores and debugger
data are never copied or relocated. A missing, changed, redirected, oversized, unsafe or partial
copy says not reported; its manifest starts incomplete. Normal fixture deletion remains in force.
No global retention switch, source mutation, environment change or production change is added.

Seven controlled-task regressions exercise both original reads and reap ownership, held reads
past the cleanup observation bound, successful/faulted/cancelled states, original exception
identity/stack under cleanup failure, and forced pipe-close failure. They launch no process,
Relate, debugger, Git, store or source fixture. The initial controlled command terminated directly
in tool chunk426993 (no yielded session ID), exit0:7passed/0failed/0skipped,38ms test duration:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~ReadbackTimeoutDiagnosticsTests' --logger 'trx;LogFileName=readback-controlled.trx' --results-directory .relate/readback-timeout-diagnostics --logger 'console;verbosity=minimal'
```

The corresponding `.trx`, `.log` and `-exit.txt` remain ignored. This is diagnostic verification,
not a claimed product RED or resolution of original10141. Final source review, actual native
instrumentation, alias/full Store execution and changed-source integration/platform proof remain
pending. No native attempt is authorized before both independent source reviews and Root release.

Before freeze, early/no-child reap facts, incomplete manifests, exact excerpt bounds, alias-only
CDB opt-in and attempt-both-pipes disposal were tightened by source review. Controlled-only
rebuilds retained separate artifacts: `readback-controlled-final` (direct chunk e20aa4,7/0/0,
50ms), `readback-controlled-frozen` (chunk76ced8,7/0/0,41ms), and the final exact code/test source
`readback-controlled-release` (chunk713315,7/0/0,42ms). Each terminated directly exit0 with no
yielded session ID. Only the final command's TRX/log stem changes to
`readback-controlled-release`; its source/tests are frozen afterward and only this evidence note
is updated. No native child or snapshot path has been exercised by those controlled task cases.

The sections below preserve the earlier optional CDB design and evidence chronologically; their
historical totals do not replace current verification or establish a cause for the new timeout.

The initial frozen candidate `ca2e88e9` received one required design finding: receipt diagnostics
were authoritative and charged to the original native20second budget. The bounded correction
moves them before that token, catches unavailable/faulted observations and uses their own
cancellation policy. Three additional controlled cases cover synchronous/task faults and a
held original read whose cancellation is requested before release; no native budget exists
until that read settles. This is a diagnostic source correction, not an original-incident fix.
The corrected source compiled and ran only the same controlled class with TRX/log stem
`readback-receipt-isolation`: direct terminal chunk aeb187 (no yielded session ID), exit0,
10passed/0failed/0skipped,72ms. The saved TRX has10 individual Passed results and zero errors/
timeouts/notExecuted. The native code/query/20second token and every production source remain
unchanged; no native execution or snapshot path ran. Both independent source rechecks remain
required before a separately authorized instrumented attempt.

Both final rechecks subsequently close `1ac5ee4a7292b549dbc54cae262d4cb3b57c567a` without remaining
required findings. Root then authorizes exactly one instrumented native alias attempt, with CDB
verified absent, on that unchanged frozen source:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-build --no-restore --filter 'FullyQualifiedName~MarkdownNamesDoNotCollideForCaseOrSanitizationAliases' --logger 'trx;LogFileName=readback-instrumented-v1.trx' --results-directory .relate/readback-timeout-diagnostics --logger 'console;verbosity=minimal'
```

Original41866 terminates exit0:1passed/0failed/0skipped,26seconds console; individual TRX duration
26.2978812seconds. The saved TRX is Completed with one individual Passed result and zero errors/
timeouts/notExecuted. It exercises the original zero-native-exit, JSON and all five logical-key/
Revision/Interaction identity assertions; normal owned-child/fixture cleanup returns. No separate
OS process-inventory proof is inferred. The same original operation is retained through terminal
and no fallback, relaunch, second native attempt, full Store run or environment change occurs.

`readback-instrumented-v1.trx`, `.log`, `-exit.txt`, `-before.json` and `-after.json` remain ignored.
All three reviewed source/note/test hashes match before and after, the tree remains clean and
production diffs remain empty. Only this evidence paragraph changes afterward. The passing path
does not exercise the failure-only snapshot, pre-cleanup timeout facts or original incident's
failure mechanism. Original10141 remains a failed integrated run with unknown cause; this one
passing attempt establishes neither a timeout fix nor changed-source full/platform acceptance.

This is test-only instrumentation for the unresolved Relate 1.0.1 Windows access violation.
It does not establish a cause or a fix. Production Store code and the binary pin are unchanged.

Only `MarkdownNamesDoNotCollideForCaseOrSanitizationAliases` opts its final synthetic Markdown
readback into this helper. It never attaches to a server, exporter, process name, other test or
child-process tree. The original readback `Process`, streams, twenty-second deadline, zero-exit
assertion, JSON parsing and identity assertions remain authoritative. There is no retry.

## Enablement and trust

Absent `CONSTELLATE_TEST_CDB_PATH`, the helper creates no debugger, scratch directory or report.
An explicitly supplied value must identify an existing, fully qualified local `cdb.exe`; relative,
empty, missing and UNC paths do not execute. Unsupported platforms return a fixed not-reported
reason. The coordinator must supply a trusted debugger path from the Windows runner image and
verify availability there. The environment variable is an explicit executable trust boundary;
the filename check does not authenticate a binary. CI wiring is outside this component.

GitHub's current [Windows image builder](https://github.com/actions/runner-images/blob/main/images/windows/scripts/build/Install-VisualStudio.ps1)
installs Windows Desktop Debuggers on Windows Server 2025 x64. Actual job availability and
compatibility have not yet been exercised for this helper.

## Capture and filtering

The helper attaches to the exact owned readback PID before the caller writes or closes its query
stdin. It waits at most five seconds for the fixed readiness marker. A failed attempt reports a
fixed reason, settles its debugger and returns so the caller still executes the original query.
The original cancellation token is retained. Attachment and cleanup consume part of the original
deadline; they do not extend the readback's acceptance timeout.

CDB runs without a window or shell, with privately redirected stdin/stdout/stderr, `-pd`, `-G`,
`-noshell`, `-nosqm`, `-sins`, `-netsyms:no`, and an empty local symbol directory. Inherited symbol
and source paths are removed. Its working directory contains only its fixed command file and
empty symbol directory. No dump, registry setting, symbol download or debugger extension command
is requested.

The options request disabled loading of symbols from network paths. They do not establish process-wide
network containment: Microsoft documents [automatic extension-gallery loading in modern CDB](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-debugger-extensions).
No extension-gallery, runtime-policy or persistent configuration change is made here; automatic
startup behavior has not been verified by this helper. The command file is:

```text
sxd -c2 ".echo CONSTELLATE_AV_BEGIN; .lastevent; .exr -1; kcnL 20; .echo CONSTELLATE_AV_END; gn" av
.echo CONSTELLATE_DEBUG_READY
g
```

The second-chance command captures an unhandled access violation and resumes it with `gn`, which
does not mark it handled. The original child exit is checked; the debugger exit never substitutes
for it. `kcnL 20` requests at most 32 numbered, clean frames with source lines hidden. The live
capture does not use `.ecxr`, which is documented for minidump analysis.

Both debugger streams are drained with fixed 1 KiB read buffers. The parser accepts at most
64 KiB of combined input, holds at most one 512-character ASCII line and 32 parsed frames, and
publishes no more than 8 KiB. Exceeding the input budget invalidates capture and stops parsing;
the pumps continue draining/discarding both streams until cleanup so full pipes cannot block exit.

Successful readiness is explicit: `Native crash capture: attached; no second-chance access violation observed.`
A captured crash starts `Native crash capture: attached; exception 0xC0000005` and adds sanitized
frames. Configuring a path alone cannot produce the attached state. Failures start
`Native crash capture: not reported (REASON).` The absent opt-in emits no report.

Published text consists only of fixed status/reason strings, exception code `0xC0000005`, and
consecutive frame indices with validated module basenames, conservative ASCII symbol names and
optional hexadecimal offsets. Frame limits and field lengths bound the report. Unknown lines,
raw addresses, paths, source lines, registers, arguments, debug strings, startup chatter and
exception messages are excluded. Missing, truncated or unusable evidence says not reported.
No raw debugger stream or memory dump is written or uploaded. The test's existing bounded Relate
stdout/stderr failure message is unchanged apart from the added sanitized diagnostic.

## Ownership and cleanup

The debugger receives `qd` during cleanup, with a 250 ms settlement allowance. If necessary the
helper terminates that exact owned debugger only, never a process tree, and allows two seconds
for observed debugger exit. Microsoft documents `-pd` as detaching the target when the session
ends for any reason. The helper does not substitute that documented intent for observed exit:
unconfirmed debugger cleanup is reported explicitly. Pump draining/cancellation is bounded, and
only the known command file and empty owned directories are removed, without recursive deletion.
The original caller retains its own readback-process cleanup.

Debugger setup/read/disposal failures do not replace the original Store outcome. They yield fixed
not-reported reasons, including cleanup-unconfirmed when applicable. The sanitized report appears
in test output when explicitly enabled, including on a passing original readback; a passing test
still does not establish an incident fix.

## Evidence and limitations

Controlled tests exercise parsing, incomplete capture, arbitrary text rejection, limits, split
input, readiness ordering, path refusal, start/read/disposal failure, cancellation, timeout,
continued draining after overflow and exact owned debugger settlement. These use synthetic text
and fake process handles; they execute no debugger or native access violation.

Before the parser implementation, ten regressions reported five failed and five passed against
an empty capture stub. The implemented parser and lifecycle checks report 25 passed, zero failed
and zero skipped. The focused alias test with CDB absent reports one passed (4.65 seconds). With
an explicitly missing absolute debugger path it again reports one passed (3.86 seconds) and emits
only the fixed `not reported (invalid-debugger-path)` diagnostic, establishing that refusal still
executes the original query and identity assertions. The complete real-Relate Store project with
CDB absent reports 56 passed, zero failed and zero skipped (22 seconds):

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore
```

Real CDB attachment and crash capture remain unrun until independent reviews and coordinator-owned
Windows CI verification. No full-solution, model/auth, UI, new binary version or remote rerun ran.

Attaching changes timing and creates a debugger break-in thread. It can suppress a recurrence;
a green instrumented run proves no fix. A crash before attachment cannot supply this stack. The
pinned Relate release has no supplied private symbols here, so module offsets or incomplete
unwinding may be all that is reported. No actual native cleanup fact is inferred from the fakes.

Primary references: [CDB options](https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/cdb-command-line-options),
[second-chance commands](https://learn.microsoft.com/en-us/windows-hardware/drivers/debuggercmds/sx--sxd--sxe--sxi--sxn--sxr--sx---set-exceptions-),
[stack formatting](https://learn.microsoft.com/en-us/windows-hardware/drivers/debuggercmds/k--kb--kc--kd--kp--kp--kv--display-stack-backtrace-),
[unhandled continuation](https://learn.microsoft.com/en-us/windows-hardware/drivers/debuggercmds/gn--gn--go-with-exception-not-handled-),
[detach semantics](https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/ending-a-debugging-session-in-cdb).

## Controlled cleanup scheduling correction

CI43880816050 on 09a864e failed only the controlled attach-timeout test on Windows: expected
`attach-timeout`, observed `debugger-cleanup-unconfirmed`, approximately one second. It was not
a native Relate access violation. An isolated unchanged local case passed; this did not resolve
the failure. The exact Windows scheduling history is not reported.

Two new held-synchronization-context regressions expose source-supported dependencies: the old
fake acknowledged exit before its asynchronous channel EOF reads settled, and the pipe pump posted
its EOF continuation back to its initiating context. Each regression failed before its correction.
The fake now completes pending reads directly in a neutral synchronization context and acknowledges
exit after both EOF completions. The real test helper's pump uses `ConfigureAwait(false)` so drain
completion does not require the test context. The fixture lock supports one reader per pipe and
retains cancellation and queued-data draining. No sleep or retry is added.

This addresses the demonstrated scheduling dependencies. It is not a native crash fix or proof
of the unrecorded CI scheduler sequence. The five-second attachment, 250 ms detach, two-second
owned-debugger exit and one-second pump guards are unchanged; unconfirmed cleanup still overrides
the report with `debugger-cleanup-unconfirmed`. The
[.NET continuation implementation](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Private.CoreLib/src/System/Threading/Tasks/TaskContinuation.cs)
also documents that a non-default synchronization context prevents ordinary continuation inlining,
even without a captured target context, explaining why the fake completion must be neutral.

After correction: 27 controlled cases pass (490 ms); the full Store project with CDB absent passes
58 cases (20 seconds), zero failed/skipped. The original alias case with an explicitly missing
debugger path also passes while retaining its fixed unavailable report in TRX output. Real CDB
and actual native access violations remain unrun locally.

For coordinator-owned CI visibility, add the standard VSTest TRX logger to the existing test run,
then inspect only the Store TRX's exact alias `UnitTestResult` and its `Output/StdOut`. A local
missing-path check verified one exact alias result and one fixed unavailable line in this location.
Print only an exact allowlisted report status (attached/no-AV, attached/exception code, or a known
fixed not-reported reason); absent or ambiguous records remain not reported. Do not upload raw
TRX or print other tests' output. The existing test step's exit and original readback assertions
remain authoritative. No second test/native run is needed. Logger syntax is documented in the
[VSTest CLI reference](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest).

## Pre-readiness debugger exit observation

Windows CI43889976895 on 3d25b82 passes all 58 Store cases and projects `not reported (attach-failed)`.
That reason means debugger stdout ended before the exact readiness marker was accepted; it does
not prove that Windows rejected the attachment. Actual attachment and the Relate crash cause
remain unverified. No raw debugger output or exit code from that run was retained.

The invocation now uses the canonical single-token `-netsyms:no` from Microsoft's CDB syntax
synopsis. A controlled argument requirement failed against the prior two-token invocation before
this correction. The parameter prose is ambiguous, and this regression does not prove how the
installed CDB parsed the old invocation or establish the CI failure's cause.

When readiness fails, the helper attempts one nullable integer exit-code observation before any
detach, forced termination or disposal. Only an already-exited debugger with an available code
supplies a value. A live debugger, missing value or getter failure remains null. Cleanup never
backfills or replaces this snapshot. The primary crash report, readiness requirement, deadlines,
cleanup-unconfirmed guard and original Relate assertions are unchanged.

Every explicitly enabled attempt additionally emits exactly one fixed line:

```text
Native debugger startup: exit-before-readiness=0x00000001.
```

The numeric field is exactly eight uppercase hexadecimal digits, preserving the debugger's
observed 32-bit code. Otherwise the field is `not-reported`. This code belongs to CDB, not Relate;
it does not classify a startup error or imply a native access violation. A successful readiness
also leaves the pre-readiness exit unobserved. Absent opt-in emits neither report.

The coordinator can separately project one exact line matching
`^Native debugger startup: exit-before-readiness=(0x[0-9A-F]{8}|not-reported)\.$` from the same exact
alias TRX result, without altering the primary-line projection. No raw stderr, messages, paths,
registers, memory, command output or guessed error categories are added. Controlled cases cover
early zero/nonzero/negative/unavailable codes, getter failure, cancellation, successful readiness,
and exit only during forced cleanup. The early-exit regressions failed before snapshot capture
was implemented. Verification after this increment: 33 controlled cases pass (925 ms); the full
Store project with CDB absent passes 64 cases (21 seconds), zero failed/skipped. One missing-path
alias run passes and its exact TRX result contains the unchanged fixed primary line plus
`Native debugger startup: exit-before-readiness=not-reported.` Actual CDB startup, native crash
capture, full-solution checks, downloads, registry/runtime-policy changes, model/SDK and UI actions
remain unrun locally. Coordinator-owned CI projection changes are outside this increment.
