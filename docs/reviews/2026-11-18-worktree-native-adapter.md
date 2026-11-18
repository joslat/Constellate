# C18: opt-in native root Stop adapter

Accepted intermediate step of the worktree phase, not actual provider or C11 acceptance.
Scope: [WT2](../contract-decisions-worktree-stop.md), [native brief](../tracks/C-worktree-sessions.md)
and [component commands/API](../../src/Constellate.Recorder.Hooks/ClaudeRootStopHook.md).

Candidate `f7f1d33` plus repair `4b191547a220f530f0feb19d89ff425feb4c5f27` changes five
Recorder.Hooks-owned paths over `a22ec1b`. Integrated as `6544360` / final product source
`91a76938102f371678d39f4b0209987217d05377`; Root's recorder/test tree comparison matches.

The explicit opt-in helper normalizes bounded native Stop input, verifies configured native root
and working-directory scope, posts once to WT2, then emits only validated hook JSON. Private
exec-form configuration adds no shell interpolation, writer, approval, retry queue or Delivery.
Old checkpoint and sub-agent paths remain unchanged apart from isolated command dispatch.
Input/HTTP bound is10s, standalone Main15s, generated hook timeout20s. Qualification coordination
must wait before invoking the helper and uses its separately reviewed private proxy timeout.

## Independent reviews and repair

`contract_event_review` and `lifecycle_design_review` each closed final source/evidence review
without remaining required findings. Reviews were read-only; neither executed or polled.

Correctness found one required P2: a stream could return a valid final EOF while cancelling the
caller, and the helper/CLI would still acknowledge/publish success. Deterministic direct and CLI
regressions genuinely failed0P/2F before the fix (original34324 terminal1). The linked deadline
is now checked after response-body read, and caller cancellation immediately before stdout.
Original request/response ownership, one-send behavior, empty failure stdout and fixed stderr
remain intact. Both reviewers verified the fix and current exact-source evidence.

Initial mode-missing RED2, focused81 and full249 are preserved pre-repair. The original runtime
source manifests were stable; the owner subsequently normalized line endings at freeze. Final
repair checks instead pin exact LF source before/after/current: **83/0/0**,83 unique test ids,
2.1381s, build0 warnings/errors2.75s. Evidence SHA256:
`DF555927A2D9F4774686FBF47DD0C067BC2F53839355DC21E8B495AA1F294D62`.
Private case: `.worktrees/recorder/.relate/root-stop-eof-cancellation/`.

## Integrated current-source checks

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:1
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'console;verbosity=minimal' --logger 'trx;LogFileName=recorder-integrated.trx' --results-directory .relate/worktrees/recorder-integrated-v1
```

Root original69720 terminal0: solution build **0 warnings/errors**,24.83s; current full Hooks
**251/0/0**,251 unique test IDs,17s. All five selected source hashes remain equal. Controlled
Git/Host/Relate/process fixtures ran; no real provider/native harness/model/GUI ran.
TRX SHA256: `C24CAA686A3495EEED5005BFA6E3B980EC1F2F41438ABBB99BB4CA062CD851F0`.

```powershell
dotnet src/Constellate.App/bin/Release/net10.0/Constellate.App.dll --verify-replay --events demo/checkpoint-story.events.jsonl --replay-root .relate/worktrees/c18-integrated-replay
```

Exit0: authored21 events,24-row passing check,UI not initialized.

## Next / not run

C19 may compile and run the private controller's proxy/synthetic/zero-model checks using the
accepted API and one owned fixture lease. Two independent controller reviews precede any
coordinator-issued actual-run grant. C11 actual callbacks, two model replacement reads, App
state/cleanup/final phase audits, other OSs and full A–H delivery remain open. No current
whole-solution test aggregate is inferred from this full component pass.
