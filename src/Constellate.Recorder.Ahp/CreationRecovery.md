# Original-attempt recovery boundary

16 November 2026. Synthetic implementation/tests only. No live creation, recovery, disposal,
quota, model prompt or tool action ran in this increment. The earlier live request remains
uncertain; it had no retained ticket and is not retroactively adopted by this code.

## Ticket and authority

`AgentHostTestSessionLauncher.Attempt` publishes an `AgentHostCreationAttempt` before the create
write is attempted. The launcher mints its ticket id, fresh native resource and opaque ledger
Session, preserving the original provider, canonical workspace and endpoint fingerprint. That
fingerprint includes endpoint type/PID/instance, exact published path and connection-secret hash.
No secret, resource or workspace is exposed by the ticket's public properties or `ToString`.

The public ticket has no constructor, deserializer or import-by-id API. Possession of its original
object is an in-process capability; knowing its diagnostic TicketId is insufficient. It survives
caller cancellation and can be passed to a newly authenticated connection to the same endpoint.
It is not persisted across application-process restarts. A future durable ticket would need an
application-private authenticated persistence design; this increment adds no alternate database
or unsigned ticket import.

Status retains separate monotonic facts: attempted, acknowledged, rejected, ever uncertain,
cleanup authority claimed and closed. A caller deadline is not a create rejection. The original
RPC keeps its response correlation until response or transport shutdown, so a late acknowledgement
can still be observed. Every correlated explicit RPC error envelope, including SessionAlreadyExists
and an error with a missing, null, string or out-of-range numeric code, permanently rejects the
attempt. It cannot become cleanup authority. Malformed error envelopes retain a private immutable
rejection marker while read-only callers still receive a sanitized protocol-data failure. No server
payload enters that marker or exception message. Malformed success acknowledgements remain uncertain.

## Recovery and closure

`RecoverAsync(originalTicket)` sends no create request and accepts no caller-chosen resource,
provider or workspace. It requires the original ticket and the same initialized authenticated
endpoint. The bounded catalogue search must positively contain exactly that original resource,
provider, workspace and one advertised default chat. Session and chat snapshots must confirm the
same chat, ready provider, effective workspace and empty state. Wrong scope, duplicate resources,
invalid continuation cursors, history cursors, active/completed turns or pending messages fail
closed. An absent resource or incomplete bounded catalogue keeps uncertainty and returns no
handle; neither enables a create retry.

An original RPC that is still pending can later report a collision. Even positive snapshots do
not grant cleanup while that request remains unsettled. Once it has settled without rejection
or its transport has ended, exact positive recovery can claim one owned cleanup handle. The
ticket coordinates that exclusive claim across reconnects. No external-resource adoption or
arbitrary dispose API exists.

Create, observation, recovery and closure share the launcher's lifecycle gate. Dispose is one
shared awaitable operation: it cancels outstanding caller waits, briefly drains the original
response within its total shutdown budget, closes only an acknowledged owned session, and ends
the transport. A late success cannot strand an uncloseable handle. Close responses also retain
correlation; cancelled waits do not blindly resend the same close. If shutdown cannot confirm
closure, it retains uncertainty and releases that launcher's claim only after transport shutdown.
The original ticket can then support a fresh, positively validated recovery. It never reports
Closed without a correlated successful close acknowledgement.

Default bounds are 60 seconds for creation, 8 seconds for connect/other operations and 8 seconds
for total shutdown. Caller cancellation is also honored. Test limits must be positive and at
most two minutes. These are request/lifecycle bounds, not proof that a remote uncertain operation
rolled back. The public read client remains read-only.

## Safe reverse-request evidence

Both clients expose immutable count snapshots for reverse JSON-RPC requests: total, resource
read, resource write, permission, authentication and other. Categories come from a fixed
allowlist. Unknown or secret-bearing method names are counted only as Other. No method string,
payload, challenge, token or text enters these diagnostic records. Counts describe requests
refused with -32601; they do not imply permission or authentication was approved. Notifications
are not classified as reverse requests. No counts are invented for the earlier live attempt.

## Verification

The default-token shutdown, pending-RPC late-collision and unconfirmed-close regressions each
failed before its corresponding fix, exit 1. Their exact filtered commands were the command below
with `--filter FullyQualifiedName~ShutdownCancelsADefaultTokenCreationWait`,
`--filter FullyQualifiedName~AnUnsettledOriginalRpc`, and
`--filter FullyQualifiedName~ShutdownWithAnUnconfirmedClose`, respectively.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Initial result: **71 passed, 0 failed, 0 skipped, exit 0** (622 ms reported test duration).
Coverage includes ticket-before-write, no public import, positive recovery, absence, scope and
history rejection, different instance/path/secret, same-endpoint reconnect after shutdown, late
success, late collision, single cleanup claim, bounded default creation/disposal, recovery after
an unconfirmed close, and sanitized reverse counts. The existing read-only protocol tests also
pass. Every test uses synthetic local socket peers; no native endpoint is touched.

Independent review found that malformed explicit RPC errors previously lost their rejection
classification and could grant recovery after otherwise exact positive snapshots. The regression
command below failed for all eight variants before the fix (8 failed, 0 passed, exit 1): missing,
null, string and both out-of-Int32-range codes, plus null, string and array error envelopes.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~MalformedExplicitCreateErrors" --logger "console;verbosity=minimal"
```

After preserving the private rejection classification, the full command above passed:
**84 passed, 0 failed, 0 skipped, exit 0** (791 ms reported test duration). These regressions prove
that a late explicit malformed error refuses recovery even after exact positive catalogue/session/
chat snapshots, and that shutdown sends no `disposeSession`. Expanded read-client cases preserve
`InvalidDataException` and verify that exception text does not expose synthetic server secrets.

### Cross-platform CI synchronization repair

The coordinator supplied macOS/Linux CI failures in the malformed-error theory. The synthetic
peer's reverse-request barrier established reader ordering but did not settle the earlier
`RequestAsync` continuation. Recovery correctly returned no handle while that original task was
pending, whereas the theory expected the exception associated with an already-settled rejection.
This was a test-ordering assumption, not evidence of granted cleanup authority.

A controlled delayed-completion case reproduced the old assertion deterministically without
sleeps: the focused command below reported **1 failed, 8 passed, exit 1**. The fixture now releases
that explicit gate and awaits the original correlated error task before sending its final positive
chat snapshot. The original strict exception, Rejected status and no-claim/no-dispose assertions
are unchanged; all eight malformed envelope variants remain covered. No production behavior or
public API changed.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~MalformedExplicitCreateErrors" --logger "console;verbosity=minimal"
```

After the repair: **9 passed, 0 failed, 0 skipped, exit 0** (142 ms). The full C command above
passed **114 tests, 0 failed, 0 skipped, exit 0** (3 seconds), including the separate synthetic SDK
slice now present in this worktree. The new test uses the existing test assembly's internal access
to await correlation directly; no production test hook or native endpoint action was introduced.
macOS/Linux CI with this repair remains unrun by the author.

Not rerun: the unchanged packaged helper, solution-wide checks, macOS/Linux CI, or any live
creation/binding/recovery. Independent review and a new explicitly scoped controlled live attempt
remain next steps. B registration/proxy linkage and native hook/MCP identity attestation are not
claimed by this component. No shared contracts, host APIs, configuration or user sessions changed.

### Refusal-theory cleanup budget after CI44007974186

The coordinator supplied the terminal integration result for `68b6722`: Windows and macOS each
passed1498/0/0; Linux passed1497 with one failure in this component's
`UnprovenOrNonemptyChatCannotBecomeABindingButOnlyItsOwnedSessionIsCleanedUp`
`catalogue-provider` case. Its620ms case failed at `CloseOwnedCoreAsync`'s wait for the original
`disposeSession` response. The fixture selected500ms shutdown,2s creation/operation and a10s
outer bound. The production close path links that500ms deadline to the response wait; it retains
the original response and requires a successful acknowledgement before setting Closed. The
reported stack identifies the failed deadline-bound wait, not the underlying scheduler delay.
That delay has not been reproduced locally or assigned a cause.

This refusal/ownership theory now explicitly selects2s shutdown, matching its unchanged2s
creation/operation budgets. Its10s outer bound, exact rejection assertion, owned-resource
`disposeSession` check, Closed assertion, direct peer prearming and join of both original tasks
are unchanged. Shared fixture defaults, every explicit75ms timeout/uncertainty case and all
production limits/cleanup behavior remain unchanged. No sleep, retry, parallelism change or
weakened ownership assertion was added. This is bounded test-budget calibration, not a claim
that the original CI scheduling cause or platform acceptance has been established.

The clean recorder worktree was fast-forwarded from `e5bf6f6` to the coordinator's `1da37fa`
before editing. No source, generated configuration or other track changed in this increment.
Durable results are retained under ignored `.relate/ci-shutdown-44007974186`.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~AgentHostTestSessionLauncherTests --logger "trx;LogFileName=launcher.trx" --results-directory .relate/ci-shutdown-44007974186 --logger "console;verbosity=normal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-build --no-restore --logger "trx;LogFileName=recorder.trx" --results-directory .relate/ci-shutdown-44007974186 --logger "console;verbosity=minimal"
```

The affected class command settled exit0 with52passed/0failed/0skipped,1.4630s (direct terminal
`6f744e`). It includes the explicit short-deadline, unconfirmed-close, retained-initialization
and malformed-error cases. The full command ran once as original `56092` and settled exit0
with585passed/0failed/0skipped (63.5662s between the durable TRX run timestamps; console test
duration1m2s). Both TRX counter sets independently match their saved exit0 files. No source or
test changed after the affected-class build; only this verification paragraph was completed.
The shell also saves each command's console log and exit code beside its TRX. No original or corrected CI was restarted, and no
solution, packaged-helper, native endpoint, actual Copilot SDK/session/model/authentication,
reference project or UI action is run by this increment.
