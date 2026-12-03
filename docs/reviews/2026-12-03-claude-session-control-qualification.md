# Owned Claude session control on Windows

3 December 2026. D20 transport qualification using Claude Code 2.1.334 and Bitdeer GLM-5.3 on this PC.

The pinned CLI accepted a follow-up on the original native session. A second probe interrupted an active turn and then received a successful response from the same process and session. The app still launches an owned brief with a single write to stdin, followed by EOF. D20 remains active.

## Observed behavior

| Probe | Observed result | Claude client estimate |
| --- | --- | --- |
| Signalling without a user turn | Initialization and an idle interrupt each returned a success response with the matching request ID. EOF closed both pipes and the process exited 0. | No user turn sent |
| Follow-up | Two input UUIDs matched the CLI's user echoes. Both results reported success in the same native session. The second answer used the token from the first turn. The process exited 0 after EOF. | US$0.008775 and US$0.011368 in the two result frames |
| Interrupt during activity | An interrupt sent after a thinking update received a matching success response. The turn returned `error_during_execution` on the same session. The process stayed alive until EOF, then exited 1 with both pipes closed. | US$0.000125 in the interrupted result |
| Continue after interrupt | The same interrupt acknowledgement and turn result preceded a new prompt on the original process and session. The new prompt was echoed with its UUID and answered successfully. The process exited 0 after EOF. | US$0.000125 and US$0.003783 in the two result frames |

Each probe used a fresh local config, disabled tools and session persistence, and retained only frame metadata and typed outcomes. The paid probes used a US$0.25 Claude client threshold per process. Provider billing and the cumulative meaning of multiple cost fields were unreported. The first live attempt stopped before sending a prompt because an interface update preceded the initialization reply. The next two sent one prompt each and stopped at an unhandled native lifecycle update before a cost or turn result was available. All three attempts are retained.

## Decision for D20

Use stream-JSON for the owned interactive route and keep the checkpoint launchers on their current bounded input path. The CLI can report initialization again at the start of a later turn. Accept it only for the bound native session and preserve the distinction between process start and turn start.

Record the request before dispatch. Correlate the input echo with its UUID and the turn result with the bound session. Present send, acknowledgement and result as different states. Admit only one outstanding turn per owned process, with interrupt issued against that active turn. Keep an uncertain send visible and prevent an automatic resend. Show an acknowledged interrupt separately from the resulting turn state. The observed interrupted result left the process available, and the final process exit depended on how the session ended.

Keep the route bounded by the configured client limits and a finite owner lifetime. Close stdin and settle the original process and pipes on End Session or workspace close. Restore old task evidence from Relate with session controls disabled for processes the app no longer owns. Use only a successfully observed reply after opt-in as evidence for a later Overseer action.

## Verification

```powershell
python .relate/d20-control-probe-20261203/Probe-ClaudeControl.py
python .relate/d20-control-probe-20261203/Probe-ClaudeFollowUp-v4.py
python .relate/d20-control-probe-20261203/Probe-ClaudeInterrupt.py
python .relate/d20-control-probe-20261203/Probe-ClaudeInterruptRecovery.py
```

The private probe directories are single-use. The executable SHA-256 was `2D475C75332DFEB351A5B3596AFDEF2D9C9A221364B8C975C52BF350A3F62886`. Follow-up exited 0 and its sanitized result SHA-256 is `1B3BD893DF380C160AAA0093655B1F074D921D41EDC938B8EA0730B71A8576FF`. Interrupt followed by EOF exited 1 and its result SHA-256 is `8F941F8C5DB62AD030D6B12DEDCDBEE97CF1DB490F55CFE23A06FA97B6AB21EF`. Interrupt and recovery exited 0 and its result SHA-256 is `BD3A8ABFF7801FB3C74F64F8C887867281276B33FDEE1E058FE640C68829EA8F`.

Constellate's follow-up UI, mind-host receipts, replay, duplicate suppression and close races were outside this qualification. No Overseer action or human approval ran.

## Reviewed command contract

The additive ledger grammar separates the exact private user request from the native echo, control reply and turn result. The follow-up owns its terminal result. An interrupt points to the original turn and never duplicates its result. The owner rechecks the active turn before dispatch and waits for the original interrupt reply before admitting a new prompt. These rules resolve the independent correctness review's finding about a delayed interrupt reaching the next turn. The independent design review accepted the bounded process and replay authority.

The Windows Contracts suite passed 447 of 447, exit 0. The TRX SHA-256 is `318C0769E9F0BF347EE4D9404A13969B8E98E55119FB9E04FAB2B91076F97FA5`. The tests cover exact words, canonical command IDs, the reserved source, scoped owner authority and conflicting stage identities. The command contract test used no external model.

```powershell
dotnet test tests/Constellate.Contracts.Tests -c Release --no-restore -m:1 --logger 'trx;LogFileName=d20-contracts.trx' --results-directory .relate/d20-session-command-20261203
```

[Ledger contract](../../src/Constellate.Contracts/Ledger.md#owned-session-commands)

## Relate receipt verification

The mind host now saves the exact user request and binds native command frames to the original observed initialization and a later frame ordinal. A follow-up owns its turn result. An interrupt keeps its own control reply. Relate blocks another command while that reply is missing. If the owner proves the target settled before any write, the stored skip frees the session for a new command. A skip and a native reply cannot both apply.

The final Windows run passed **44 Host cases and 448 Contracts cases**. The new Host case used the native Relate process. It checked 11 command receipts, checked the target result and later reply as separate graph facts, exercised blocked admission and a confirmed skip, and retained identical receipts through reopen and explicit recorded replay. The case refused command frames before confirmed initialization or with a conflicting native session or ordinal. Replay refused a missing or merely reported initialization. Both independent reviewers accepted the corrected scope. The initial fixture without a required independent source registration and the replay preflight compile error were corrected before the final run. The successful reports remain in `.relate/d20-session-command-20261203`.

```powershell
dotnet test tests/Constellate.Contracts.Tests -c Release --no-restore -m:1 --logger 'trx;LogFileName=d20-contracts-v2.trx' --results-directory .relate/d20-session-command-20261203
dotnet test tests/Constellate.Mind.Host.Tests -c Release --no-restore -m:1 --filter 'FullyQualifiedName~OwnedSessionCommands|FullyQualifiedName~OwnedTask|FullyQualifiedName~Replay' --logger 'trx;LogFileName=d20-host-v5.trx' --results-directory .relate/d20-session-command-20261203
```

Both commands exited 0. The Contracts report SHA-256 is `C98D96D9A65D37012B84A7A9463881B9668CDCB57AF5C3F390464722DDE53E54` and the Host report SHA-256 is `2A34072C29428CB81EBD981A366D5DBA45FE178C7D05F0185BC7EFFB60FDDD8C`.

The same Release App passed both keyless checkpoint replays with 21 authored or 22 recorded events. Each showed 24 passing rows and one path to the recorded approval. Both owned Relate processes exited. No new model call ran. D20 still needs the original-process state machine, desktop controls, Timeline rendering and a native end-to-end run. The frozen checkpoint recording and human walkthrough remain separate.
