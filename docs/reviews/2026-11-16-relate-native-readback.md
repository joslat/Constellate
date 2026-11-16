# Windows native Markdown readback incident

CI43829509124 at090f26e initially failed one Windows Store test: MarkdownNamesDoNotCollideForCaseOrSanitizationAliases.
The separate pinned Relate1.0.1 query child exited-1073741819 (0xC0000005, access violation) rather
than0. Other Windows cases and macOS/Linux jobs passed. The helper asserted before reporting the
captured native streams, so their contents and the native crash location are unreported.

Read-only investigation by contract_design_review found no source-supported concurrent read/export
or interpolated-query defect: five approvals await export completion, staged children exit before
publication, the readback uses a GUID-isolated .mind and the server owns the sibling store. The
query is fixed and filenames use full identity hashes. These facts do not establish the crash cause.

The same failed Windows job was rerun once without changing source. Final jobs133174291527
(Windows),133174292955 (Linux) and133174294115 (macOS) all succeed: parsed logs each contain11
suites,473 passed,0 failed,0 skipped. The initial crash remains an unresolved incident; successful
retry is not a native defect fix. Root's subsequent525- and541-test local runs also pass.

Diagnostic improvement950dac0 is independently reviewed and integrated in10e8196. The one-file
test change awaits both captures before retaining the strict zero-exit assertion and reports
decimal/hex exit, exact query, database/binary paths and bounded first/last4096 characters per
stream. It adds no retry, skipped check, new store query/write or production change; success JSON
decoding is unchanged. Correctness reviewer contract_tool_review and design reviewer
lifecycle_design_review found no material issues. Author and root focused command each exit0:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~MarkdownNamesDoNotCollideForCaseOrSanitizationAliases
```

1 passed,0 failed,0 skipped,3seconds. The failure formatter was source reviewed, not force-executed
with a new artificial native crash. If the incident recurs, retain its synthetic .mind/cache and
bounded streams for exact standalone investigation; no unsupported cause or resolution is claimed.

## Bounded local repetition

The owner subsequently ran the same compiled focused case10 times sequentially with --no-build
--no-restore, stopping on any failure. All10 exit0 with1 passed,0 failed,0 skipped each. Total
wall time44.953seconds. Attempt logs, fixture paths and all10 synthetic .mind/.cypherlite snapshots
remain under the owned store worktree's ignored .relate/native-readback-investigation directory.
No source/build/restore/download or setting changed, and no process remains. The original native
access violation did not reproduce; this does not establish a fix or its cause.
## Recurrence during 879-test CI

Run43869560195 at e3e517f completes879 tests with0 failures/skips on macOS133306803635 and
Linux133306804131, but Windows133306803983 reports878 passed/1 failed. Dashboard freshness passes
all three. StoreBehaviorTests.MarkdownNamesDoNotCollideForCaseOrSanitizationAliases fails at
ReadMind254/264, caller220, with the same native Relate exit -1073741819 (0xC0000005).
The pinned Windows1.0.1 CLI emits all five expected-looking JSON rows, then exits abnormally;
stderr is empty. The query reads Decision HEAD/DERIVED_FROM identities from the generated .mind
store. Complete-looking stdout is not a successful process and the test correctly fails.

This establishes recurrence of the earlier unexplained incident, not a new C permission or MCP
protocol regression. No automatic rerun/retry or successful-output substitution is applied. A
bounded A investigation is assigned in its existing store worktree, using new owned fixtures,
official/pinned semantics and no native UI/model. Source/pin changes require evidence and reviews;
the earlier green rerun and ten local passes remain historical, not a native fix.

The owner completes the focused command above on fresh state:1 passed/0 failed/0 skipped, exit0,
4.15seconds. A separate fresh five-key readback with inherited/default telemetry exits0 with5rows
in65.82milliseconds; another fresh fixture with documented RELATE_TELEMETRY=off exits0 with5rows
in68.72milliseconds. Both child PIDs are absent afterward. These individual passes establish no
telemetry cause or resolution. The native SHA-256 matches the pinned Windows manifest:
08f3e1ba00737c4600b73605ad8fa576b5eee7706bb03dd33e05d9276836ae4a.

The private probe's actual historical command used
`powershell -NoProfile -ExecutionPolicy Bypass -File ./.relate/native-readback-recurrence/probe.ps1`.
This is preserved as what ran, not a recommended invocation. Root instructed the owner to use the
approved execution mechanism without policy bypass in future. Probe files remain ignored; no
source, pin or test assertion changed.

Read-only primary-source review finds no evidence that the caller kills the process or races export:
it waits for the exit and both streams. Relate1.0.1 stdin and -c use the same execution/exit path;
readonly operation skips checkpoint/database timers, while telemetry can start detached HTTP work.
Result cleanup, telemetry or other exit behavior remain hypotheses without a crash stack.
See [the pinned CLI session source](https://github.com/relatedb/relate/blob/v1.0.1/surfaces/relate-cli/src/session.rs).
Relate1.0.2 is newly available, but its Windows static-CRT/installer change is not evidence for an
access-violation fix; no repin is made. See [release1.0.2](https://github.com/relatedb/relate/releases/tag/v1.0.2)
and [the Windows change](https://github.com/relatedb/relate/pull/260).

Next useful evidence is bounded Windows CI exception/module/stack information for the failing
synthetic readback child. Preserve the nonzero result and avoid publishing raw memory, dump files,
credentials or source. Instrumentation is still a source-only proposal; none has run.

## Proposed no-dump CI capture

The separate source-only investigation proposes x64 CDB attached only to the exact owned alias
readback PID before its stdin query is supplied. The current Windows runner image installs the
desktop debuggers, but availability must be checked in the actual job. Keep the original child,
streams, deadline and nonzero-exit assertion; the debugger's exit never becomes the test result.
See [the runner installation](https://github.com/actions/runner-images/blob/main/images/windows/scripts/build/Install-VisualStudio.ps1)
and [CDB controls](https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/cdb-command-line-options).

Bound a future implementation to a five-second attach/readiness barrier,32 clean stack frames,
64KiB private capture and8KiB parsed publication. Disable shell/network symbols and inherited
symbol paths. A fixed second-chance AV command captures exception code and clean stack, then gn
continues with the exception unhandled. Publish only validated code/module/symbol-offset facts;
exclude addresses, parameters, registers, paths, debug strings and arbitrary output. Create/upload
no dump or raw log, change no WER registry setting, monitor no other process, and never relaunch.
Missing symbols, pre-attach crash or collection failure stay explicitly not reported.
See [second-chance commands](https://learn.microsoft.com/en-us/windows-hardware/drivers/debuggercmds/sx--sxd--sxe--sxi--sxn--sxr--sx---set-exceptions-),
[clean stack controls](https://learn.microsoft.com/en-us/windows-hardware/drivers/debuggercmds/k--kb--kc--kd--kp--kp--kv--display-stack-backtrace-)
and [unhandled continuation](https://learn.microsoft.com/en-us/windows-hardware/drivers/debuggercmds/gn--gn--go-with-exception-not-handled-).

No instrumentation, debugger launch, environment setting, native rerun or pin change ran in this
source-only assignment. Implementation/reviews and actual availability remain open. Attaching
changes timing and may suppress recurrence; even a green instrumented run would establish no fix.

Root now assigns optional test-only implementation to the Store owner. An explicit trusted
debugger path enables capture only for the owned alias readback child; absent configuration keeps
existing behavior. Attachment/collection failures report fixed unavailable facts while preserving
the original child/test result. Parser/lifecycle controlled tests, both independent reviews and
Root CI wiring/actual compatibility remain ahead. No actual debugger launch has run.

Owner freezes six Store-test files in c49cb96c16b15c8c3a6349b8a40d36caea920bfb. Controlled
parser/lifecycle tests pass25/0/0 after the readiness-report amendment; earlier full Store passes
56/0/0 in22seconds. Default-disabled and explicitly missing-path alias cases each pass1/0/0
while retaining actual query/assertions. Initial empty-parser requirements run gives5 failures/5 passes.

Both independent reviewers close with no material findings in the candidate and optional Windows
CI setup. Correctness independently passes25/0/0 in473milliseconds; design inspects source,
whitespace and primary CDB semantics without tests/native actions. Exact PID, readiness barrier,
original child/20-second budget/exit/assertions, bounded dual-pipe draining and debugger-only cleanup
remain intact. Configuration never proves attachment; no production/pin/retry policy changes.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-build --no-restore --filter FullyQualifiedName~ReadbackCdb --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --verbosity quiet
```

Root merges7152727; the second command passes56/0/0, exit0,20seconds, original39553 terminal.
This targeted run follows the separate full986 run at4835036. Local CDB is absent, so actual
debugger/AV compatibility remains unrun. Reviewed CI configures CONSTELLATE_TEST_CDB_PATH only
if the fixed installed x64 binary exists; the test claims attached only after its readiness marker.
No native fix is claimed. Actual Windows CI attachment and crash capture remain open.
