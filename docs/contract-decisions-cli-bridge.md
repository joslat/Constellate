# CO3: owned CLI bridge lifetime handoff

The effective private creation-identity wire is amended by
[CO3.1](contract-decisions-cli-bridge-native.md),19 November2026. The original decision and
historical evidence below are retained; CreationTicks is not an accepted fallback.

17 November 2026. Root-owned C15 integration under standing build authority. CO1/CO2 is accepted
at3ddaf84. CO3 scope, primitive-wire and Host-producer source reviews close independently;
Host236/0/0 verifies the producer including an actual child/MCP/EOF handoff. Recorder-consumer
and actual model/source verification remain pending. Metadata alone grants no ownership.

## Problem and narrow composition

C14's positive bridge identity/creation/original-exit proof lives in a test helper. Production
StdioBridge provides the four authenticated Mind tools, but no lifetime handoff. C15 must not
depend on Tests, import Host into Hooks, infer cleanup from a process name or call stdout/stop
requests proof of exit. Add only a production wrapper and a shared primitive wire record.

New argv: `dotnet <Host.dll> bridge-owned --connection-env NAME`. Existing bridge/init commands,
descriptor v1, tool catalogue and authorization remain unchanged. The coding launcher opts in;
C14's default qualification launch keeps its existing bridge mode.

## Wire and trust

The descriptor must be the exact connection.json leaf in the original app-created private
`standard-cli-<32N GUID>` run directory. Validate absolute/real paths, run spelling and private
permissions before writing metadata. Reject redirected paths and any pre-existing lifetime
signal. Atomically publish BOTH signals: exclusive CreateNew private temporary file, complete
write/flush/close, then non-overwriting rename to the final signal. Consumers never poll a
partially written final JSON or retry malformed final signals indefinitely. Use bounded JSON.
No path supplied by a model or native
message selects the lifetime directory. This is the trusted launcher's retained private run,
not a discovery/adoption protocol. A directory/JSON record alone grants no ownership.

Shared Contracts records, containing no filesystem/process implementation:

```text
CliBridgeIdentity(Run: string, Pid: int, CreationTicks: long)
CliBridgeCompletion(Identity: CliBridgeIdentity, Disposed: bool)
```

The wrapper records its OWN exact run name, current PID and UTC process creation ticks in
bridge-start.json before serving MCP. bridge-complete.json uses the same identity. Disposed=true
is a positive acknowledgement only when StdioBridge.RunAsync returns after its normal async
disposal. False/absence is not positive graceful-disposal proof and does not establish physical
exit. Neither record contains endpoint, bearer, user text, raw tool results or stdout logging.
Protocol stdout remains exclusively MCP; failures preserve the existing fixed error category.

The trusted recorder starts/retains one observer before CLI launch and binds it to the original
in-process launch object/run and original CLI-settlement task. It admits only bounded, complete
same-run metadata from the trusted producer, rejects duplicate/unknown/invalid fields, validates
positive PID/creation values, obtains the matching process handle and compares actual creation
time before retaining the ORIGINAL exit task. It never adopts by name, payload-native PID or
current directory. If identity cannot be positively acquired before disappearance, ownership
and cleanup remain unconfirmed; absence alone is insufficient.

The recorder joins the same retained observer/exit operation through shutdown. An observation
timeout is not terminal and does not authorize relaunch. Only the retained exact process may
be stopped after its owning CLI has settled, if needed; the original wait is still joined.
IdentityMatched, ExitObserved, literal ExitCode, nullable DisposalAcknowledged and StopRequested
remain distinct. A positive exact exit may have nonzero code or unreported graceful ACK.
No cleanup authority comes from model-supplied data or a guessed PID.

## Scope and verification

Root owns the primitive DTOs, Host wrapper/entrypoint and Host/contract tests. Track C consumes
the DTOs from Contracts through its narrow bridge-proof seam; it has no Host/Tests dependency.
Validate positive producer/consumer handoff with the actual owned bridge process and real
Host/MCP, wrong run/creation, malformed/partial/oversized/duplicate records, stale signals,
redirected paths, early disappearance, missing ACK/nonzero exit, retained-original waits,
optional exact owned stop and no peer-process action. Existing four tools, old bridge commands,
secret privacy and canonical receipt scope need regression coverage.

No new MCP tool/server, endpoint, database schema, global account configuration, native UI,
generic process framework or session-restoration capability is added. BCL path/private-run
checks are not an OS sandbox or proof against an adversarial concurrent filesystem. Actual
source qualification and C15/live acceptance remain separate after code/review/test evidence.
