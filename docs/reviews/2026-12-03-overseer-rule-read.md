# One permitted Overseer rule check

3 December 2026. **Review shared rules only** opens an owned Claude Code
session with the private Constellate `read_decision` tool. Claude's native
startup and the original bridge identity must confirm this limited tool
surface. The session Inspector offers **Allow one Overseer rule check**
when that session has an earlier packet and the ledger has an authorized
replacement. The review dialog names the packet and revision and shows
the proposed lookup. The permission waits for the original process to
become ready and can be revoked while waiting.
[Claude Code CLI reference](https://code.claude.com/docs/en/cli-reference)

Relate records the original request before dispatch. A matching native
input echo enables the exact key and current revision for one read. MCP
and native stdout can arrive in either order. The writer releases its
transaction while waiting for the echo, then rechecks the original
command, revision and task state. The resulting tool receipt links to the
request. The model's turn result remains a separate observation. The
original provider and limits stay in effect. If navigation changes during
saving, the owner can record a confirmed skip and proceed with a later
manual follow-up.

## Actual Claude Code and Relate run

The Windows probe used Claude Code 2.1.334, real Bitdeer GLM‑5.3 calls,
the product Mind host and the pinned Relate process. It prepared a
disposable Git workspace and controlled fixture rules. Both turns ran in
the original owned Claude process. The controlled replacement approval and
opt-in were application calls within the fixture.

| Receipt | Event |
| --- | ---: |
| Earlier rule packet | 8 |
| One authorized request | 13 |
| Exact native input acknowledgement | 15 |
| Linked issuance of the approved revision | 16 |
| Native successful turn result | 17 |

Claude reported the Mind connection and no offered Write tool. The probe
then stopped its original process deliberately. The launcher reported
`Cancelled` with confirmed cleanup and an observed session end. The
Claude client reported **US$0.017839** under its US$0.25 client threshold.
The provider invoice was unreported.

```powershell
dotnet build .relate/d21-overseer-20261203/live-probe/Probe.csproj -c Release -m:1 -p:CopilotSkipCliDownload=true --nologo
```

The probe runs with a new Git checkout, pinned Windows Relate and Claude
paths, the fixed .NET installation and a process-scoped Bitdeer key. Local
results are in `.relate/d21-overseer-20261203/real-f430508d1d984fad8252565cf1121d35`.
The real run exercised the acknowledgement, exact issuance and native
result. Subsequent local checks cover cancellation, a finished task, a
replacement changing during dispatch, early tool arrival and manual
follow-up recovery. The full seven-step rehearsal and actual human consent
and approval remain open.

## Native Windows permission preview

A separate disposable workspace started a scoped Claude session against
the real Mind host. The controlled replacement approval triggered the
Inspector's permission action. The Windows accessibility tree exposed the
original packet, exact revision, one-key prompt and existing allowance.
Cancel held initial keyboard focus. Escape dismissed the dialog and
returned focus to **Allow one Overseer rule check**. The fixture closed
and its workspace owner settled. The Relate CLI queried a read-only clone
after close and found one rule packet and zero command requests. The
original store hashes matched. The preview used the same US$0.25 client
threshold for its initial Claude turn. Its cost estimate was unreported.
The actual two-turn probe above supplies the positive dispatch and
rule-issuance evidence.

## Local verification

The Release build finished with zero warnings and zero errors. All 163
focused cases across Host, Recorder, Contracts, App and Store passed. Both
keyless replay routes returned 24 passing rows across 21 authored and 22
recorded events. A companion viewer loaded the current Release assemblies
and verified all 140 original j11 observations, including the pending
request at event 95. The source history hashes matched and the composer
was unavailable in replay. It did not open a new live Claude session.

The independent reviews identified races between the tool call and native
echo, changes to task state and the live selection, and calls arriving
after the original turn settled. The tests cover the bounded wait outside
the writer, exact current revision, finished-task refusal, confirmed skip,
and a later manual turn that has been acknowledged. The first controlled
run stopped because its fixture check had no harness attribution. The
corrected fixture uses the scoped Claude-compatible check recorder and
retains the original failure.

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:2 -p:CopilotSkipCliDownload=true --nologo
dotnet test tests/Constellate.Mind.Host.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~OverseerRuleReadIsBoundToOneOriginalConsentAndAcknowledgedTurn|FullyQualifiedName~OwnedSessionCommandsRetainOneTargetResultAndIndependentLateControl|FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~ControlledHandoverUsesRealGitRelateMcpAndExactTaskGoalThenReadOnlyReplay'
dotnet test tests/Constellate.Recorder.Hooks.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~ClaudeBriefRunTests|FullyQualifiedName~ClaudeBriefInteractionTests'
dotnet test tests/Constellate.Contracts.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~CliObservationContractTests|FullyQualifiedName~SessionCommandContractTests'
dotnet test tests/Constellate.Store.Relate.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~ReviewedRetraction'
& tests/Constellate.App.Tests/bin/Release/net10.0/Constellate.App.Tests.exe -class Constellate.App.Tests.OverseerGuidanceTests -class Constellate.App.Tests.ReplayTests -class Constellate.App.Tests.OwnedSessionCommandTests
```
