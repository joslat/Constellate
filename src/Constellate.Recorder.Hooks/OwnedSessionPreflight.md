# Owned empty-session preflight

16 November 2026. Two separately authorized Copilot AHP creation attempts, after the recorded loop
passed, each in a distinct fresh ignored workspace. No prompts or tool actions were sent. No
existing session was resumed, altered or disposed. Neither attempt established a live binding.

## Reviewed-ticket attempt: 120-second wait, uncertainty retained

The later controlled attempt used the reviewed ticket/counter implementation through `3206e7f`.
The runner selected and initialized one authenticated endpoint advertising modern session addressing
and Copilot before its sole create call. Of two published endpoint records, one timed out before
creation; the other initialized successfully. It then made a new Git workspace below the main
checkout's ignored `.relate/live-binding/<guid>`. It reused neither the earlier workspace nor resource.

The one `CreateAsync` call used a two-minute creation timeout, allowing for the primary source's
documented lazy provider-SDK download, with eight-second operation and total-shutdown bounds.
It reached its caller deadline with `TaskCanceledException`; no correlated acknowledgement or RPC
rejection was observed. The runner retained the original opaque ticket throughout the original
connection's bounded drain/shutdown. It then reauthenticated only to that exact selected endpoint
and passed the same original in-process ticket to `RecoverAsync`, without another create call.
Recovery returned null: the bounded exact-resource catalogue search supplied no positive proof.
This is not proof that no provisional session exists. No cleanup authority or dispose request was
minted. Both connections completed shutdown before the runner exited 1.

```text
CreateCalls=1
Attempted=true; Acknowledged=false; Rejected=false; WasUncertain=true
CleanupAuthorityClaimed=false; Closed=false; BindingVerified=false
Original reverse requests: Total=8; ResourceRead=0; ResourceWrite=0;
                          Permission=0; Authentication=0; Other=8
Recovery reverse requests: Total=0; ResourceRead=0; ResourceWrite=0;
                          Permission=0; Authentication=0; Other=0
```

All eight reverse requests were refused with the fixed `-32601` response. Their method names and
payloads were neither printed nor retained, so their exact purpose is **not reported**. The zero
Permission/Authentication counters refer only to the client's fixed recognized method allowlist;
they do not identify the unknown requests. No authentication/permission was approved. Counts do
not establish why the host did not acknowledge creation, or whether provider/model startup occurred.
There were zero prompts or tool actions sent, no existing user-session actions, no B registration
or proxy start, and no global/user configuration changes. Native ids, paths, tokens and text did
not enter diagnostic output. Actual chat, provider/workspace validation, turns and binding remain
unverified. The ignored workspace remains; its state is not adopted by another request.

From the recorder worktree, the ignored runner was compiled and then executed once:

```powershell
dotnet build src/Constellate.Recorder.Ahp/obj/owned-session-preflight/OwnedSessionPreflight.csproj -c Release --no-restore --verbosity quiet
dotnet src/Constellate.Recorder.Ahp/obj/owned-session-preflight/bin/Release/net10.0/OwnedSessionPreflight.dll "$env:APPDATA/Code - Insiders" "C:/git/joslat/Constellate"
```

Build exited 0 with zero warnings/errors. The live command exited 1 with the status/counts above.
No new tests, helper, solution checks, CI, quota checks or reference-project executions ran for
this measurement; tracked production/test source was unchanged. The earlier full synthetic AHP
suite's 84/84 result is separate evidence, recorded in
[CreationRecovery.md](../Constellate.Recorder.Ahp/CreationRecovery.md).

The ticket was retained until final shutdown/status capture, then ceased to exist when this
runner process ended. Recovery is deliberately in-process only; this unresolved resource must
not be adopted later by guessing an id or matching a workspace. There is no retry of this attempt.
Further native actions and any broadened reverse-request diagnostic categories require a new
bounded scope. The manual hook/tool floor remains available; actual-session B grant/proxy linkage
and the live loop are still unverified.

## Earlier 60-second attempt: uncertain creation, no live binding established

The temporary runner created one fresh Git repository below the main checkout's ignored
`.relate/live-binding/<guid>`. It connected through the published authenticated local endpoint.
The first stale endpoint timed out before creation; the second advertised the required modern
session addressing and Copilot provider. Exactly one `createSession` request was attempted.
It reached its 60-second deadline without a correlated result or RPC error code.

```text
single live attempt did not establish binding
ErrorType=TaskCanceledException; RpcCode=null
OwnedSessionCreated=false; ResultUncertainDoNotRetry=true
```

`OwnedSessionCreated=false` here means no successful acknowledgement produced an owned handle.
It does **not** prove the host never created anything. The runner did not retry creation and
had no owned handle it could safely dispose. The isolated workspace remains ignored.

One subsequent passive `initialize`/`listSessions` check matched the exact isolated workspace:
the responding host still listed 34 sessions, three Copilot, no further page, and **zero exact
workspace matches**. Provisional sessions can be hidden, so absence does not resolve the
uncertain operation. The scratch runner did not persist its exact requested session nonce or
reverse-request diagnostics: an exact-resource match and reverse request type/count are **not
reported**. They must not be described as zero. No private VS Code logs or transcripts were
opened to reconstruct them.

The client exposes no send-prompt, dispatch-action, authenticate or permission-approval method.
Every reverse JSON-RPC request is refused with `-32601`. Internal provider/model startup was
not separately instrumented; the preflight sent no model request, and a real empty-chat binding
could not be validated. B registration and the one-grant stdio proxy were not started.

## Component and safety boundary

`AgentHostTestSessionLauncher` is separate from the public read-only `AgentHostReadClient`.
Their token/WebSocket/RPC/privacy handling shares the internal `AgentHostRpcConnection`.
The read client's public surface remains handshake, catalogue, passive subscriptions and disposal.

The launcher permits one creation attempt after reading an advertised Copilot provider. It uses
a fresh client-generated `ahp-session:/<uuid>`, an explicit isolated Git working directory and no
active-client capabilities or model configuration. A correlated success mints an
`OwnedAgentHostTestSession`. Cleanup accepts only that unforgeable-in-process handle; it exposes
no arbitrary-resource dispose method. Create, observation, Close and shared awaitable Dispose
are serialized, so concurrent disposal waits for creation and closes an acknowledged owned
session exactly once. Uncertain or rejected creation produces no cleanup authority.

`ObserveBindingAsync` reads only the owned session and its actually advertised one default
chat. It verifies exact snapshot resources, ready Copilot provider, exact local workspace,
catalogue membership, supplied catalogue/chat overrides and empty conversation state. The
bounded one-turn view rejects completed/active turns, history cursors, steering messages and
nonempty or malformed queues. No message text is inspected or logged. Absence of an optional
chat provider/workspace inherits the observed session; an invalid or conflicting value fails.

Only after these checks does `AgentHostSessionBinding` contain the opaque Constellate Session
and the actual host, provider, native session, native chat and workspace. These are private
connector inputs, not credentials or a public registration API. B's separate one-grant bridge
must authenticate its fixed registration. No `conversationId` is inferred from an AHP URI.

## Primary source and exact commands

Read-only VS Code source supplied the exact schema: `common/state/protocol/channels-session/
commands.ts:14-112` defines `createSession` returning null and `disposeSession`; the native
`node/protocolServerHandler.ts:2360-2424` implements them. `common/state/protocol/common/
commands.ts:680-691` defines the advisory turn window/history cursor. Source paths are relative
to `src/vs/platform/agentHost/` in the reference index. No reference checkout was built or run.
The attempted public specification URLs were unavailable; generated primary source was used.

From the recorder worktree, the ignored diagnostic runner ran once:

```powershell
dotnet run --project src/Constellate.Recorder.Ahp/obj/owned-session-preflight/OwnedSessionPreflight.csproj -c Release -- "$env:APPDATA/Code - Insiders" "C:/git/joslat/Constellate"
```

Exit 1, with the uncertainty above. This scratch project is not a checked-in launch command.
The subsequent ignored catalogue-only runner exited 0; its sanitized counts are recorded above.

An independent review found lifecycle and empty-history defects in the initial implementation.
Before fixes, the focused filter below failed all four selected regressions, exit 1:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~DisposalWaitsForTheInflightCreation|DisplayName~history-cursor|DisplayName~steering-message|DisplayName~invalid-queue" --logger "console;verbosity=minimal"
```

After fixes:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

53 passed, zero failed/skipped, exit 0. These are synthetic socket/validation tests; no additional
live creation was attempted after the fixes.

## Separate macOS CI repair

The coordinator supplied a red macOS CI run: named-pipe tests exceeded macOS's socket-path limit,
and only the helper's paired capture failed. Both C socket test pairs now use ten-character
random pipe basenames. AgentMemory's unchanged `CodingHookState.RejectLinks` walks every state
ancestor; macOS `/var` redirects to `/private/var`, explaining the paired-state-only failure.
The helper fixture now resolves the physical temporary root before private configuration/state
creation and uses that same root for verified cleanup. No package behavior or test is skipped.

The actual unchanged package rerun on Windows used:

```powershell
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-restore --logger "console;verbosity=detailed"
```

4 passed, zero failed, exit 0, 12.3979 seconds. Structural paired-capture diagnostics:
`genericFailure=False; pendingStateFiles=1; privateStateHasRedirectedAncestor=False`.
No helper text, credentials or private paths were printed. macOS/Linux reruns remain pending CI.

## Remaining prerequisite and proposed follow-up

Freeze this slice for independent reviews. Do not retry live creation from its uncertain result.
Before another controlled live attempt, retain an opaque original-attempt ticket containing its
fresh requested resource and authenticated host/workspace/provider binding, plus sanitized
reverse-request counters. A reviewed recovery operation could mint ownership only from that
original ticket and positive authenticated catalogue/snapshot proof, including exact resource,
workspace/provider/chat membership and empty state. Do not add an arbitrary-resource adoption or
disposal API. Recovery design and implementation remain proposed, not implemented here.

The subsequent synthetic-only implementation is recorded in
[CreationRecovery.md](../Constellate.Recorder.Ahp/CreationRecovery.md). It retains a new original
ticket and safe counters, but does not recover this earlier unrecorded attempt or establish an
actual live binding.

Real acknowledgement, actual-session binding, private B grant issuance, proxy/harness linkage,
native hook/AHP identity pairing and live MCP metadata remain unverified. Copilot Stop still
does not automatically remember in the tested helper. No B/contracts/shared configuration,
reference repository or existing user session changed. No commits were made by this work.
