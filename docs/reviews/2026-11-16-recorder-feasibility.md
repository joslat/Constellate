# Agent Host feasibility spike

Bounded Track C implementation in .worktrees/recorder is ready for independent reviews; not yet
integrated or accepted as the complete recorder. Coordinator decision: proceed with AHP as feasible
for VS Code, preserve hooks/tools as the floor, and require the later live-delivery/latency check.

The fresh BCL-only C# client reads the schema2 local endpoint registry, connects by WebSocket over
a Windows named pipe with the advertised upgrade token, initializes, lists and passively subscribes.
It exposes no model prompt/action/session-creation API. The CLI reports counts and protocol stages,
not transcripts or tokens. The local VS Code source and official
[lifecycle](https://microsoft.github.io/agent-host-protocol/specification/lifecycle.html) and
[subscription](https://microsoft.github.io/agent-host-protocol/specification/subscriptions.html)
specifications were consulted read-only; no reference code was copied, built or run.

Implementation worker commands/results:

```
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore
Passed:17, Failed:0, exit0.
dotnet src/Constellate.Recorder.Ahp/bin/Release/net10.0/Constellate.Recorder.Ahp.dll (Join-Path $env:APPDATA 'Code - Insiders') 0
exit0; EndpointCount2; stale endpoint timed out; live VS Code Insiders negotiated AHP1.1.0;
34 sessions,3 Copilot, no further pages.
```

Earlier passive watch with final argument15: exit0, one chat channel, three retained real turns,
zero new live notifications during idle watch; TranscriptPrinted=false, PromptSent=false.
The retained-turn result establishes real transport/subscription feasibility, not a live arrival
latency result. No model was started or prompted and no user config, reference project or store
was changed by the spike. A stale live-PID endpoint was skipped after a bounded timeout.

Tests cover message fragmentation, reverse-request refusal, cancellation/disconnect, bounded size,
binary-frame rejection, RPC errors/negotiation, stale/malformed discovery and token redaction.
Only Ahp source/tests changed; Hooks is unchanged and no package/project was added.

Correctness reviewer plan_scope_review found raw status/protocol diagnostics could print sensitive
untrusted metadata. Three secret-bearing regressions failed before fixes. Status now requires Int32
and protocol is a canonical numeric version; other values say not reported. Full29 tests passed
afterward; no live probe was repeated. Correctness re-review closed the finding. Independent design
reviewer recorder_design_review inspected all new files, boundaries, cancellation/bounds/privacy and
read-only methods and reported no actionable findings. Both reviews were read-only, without reruns.
Reviewed commit2b12d8b is integrated. Whole-track acceptance remains pending the later live work.

Not run: new live notifications, action-to-SceneEvent normalization, host
ingestion, Git file watcher, hook/installed-helper compatibility, sub-agent/worktree capture,
second harness or macOS/Linux runtime. Those remain required in the later track slices.

## 3 December migrated Windows catalogue refresh

The exact relocated Windows `c5f97da` package ran its AHP recorder
against the already-running VS Code Insiders Agent Host on the current PC.
The catalogue-only argument `0` kept the run to discovery, initialization
and listing sessions. The probe exited 0 with empty stderr. It found
one endpoint, advertised protocol 1.2.0 and negotiated 1.1.0. The host
returned thirteen sessions, three reporting Copilot, and no further page.

```powershell
$kit = (Get-Content .relate/d9-docking-20261203/relocated-path.txt -Raw).Trim()
& (Join-Path $kit 'app/Constellate.Recorder.Ahp.exe') (Join-Path $env:APPDATA 'Code - Insiders') 0
```

The package pins for the recorder executable and assembly matched.
The assembly SHA-256 is
`BCB619E937B64456AE9DD0FD11E9EC041341C7D44FECC80EF151CCBFC63764B6`.
The private result receipt SHA-256 is
`F50596201D5CACAA2AFA526FBC924C75B96ACC05BBB91CA8230980C2B0BD1D36`.
The probe printed counts and protocol diagnostics. Subscription, prompt
submission and transcript reads were outside this invocation. Retained
turn reads belong to the earlier probe. Live event latency, desktop
attachment, steering and end-to-end capture stay open. The new receipts
are under `.relate/d9-docking-20261203/latest-ahp-catalogue`. The
invocation record binds the executable, package, arguments and stdout
digest. Both independent reviewers accepted the catalogue scope.

## 4 December packaged Windows passive subscription

The exact `cbcf591` Windows engineering kit connected to the already-running
VS Code Insiders Agent Host. Its read-only AHP probe found one endpoint,
negotiated 1.1.0, and listed 18 sessions including three reporting Copilot.
The catalogue reported no additional page.

The passive watch subscribed to one existing Copilot chat channel. Its
one-turn view returned one retained turn. The 20-second watch reported
three generic notifications and three generic actions. The recorder's
summary had no recognized new turn or tool-call notification, so this run
cannot measure arrival time for a new turn. It printed counts and protocol
fields, with no prompt sent or transcript printed. No model was started.

```powershell
. ./tools/release/ReplayKit.Common.ps1
$kit = Join-Path $PWD '.relate/freeze-engineering-cbcf591-20261204/Windows engineering kit'
$probe = Get-ReplayKitFile $kit 'app/Constellate.Recorder.Ahp.exe'
$receiptRoot = Join-Path $PWD '.relate/ahp-current-passive-20261204'
Invoke-ReplayKitProcess $probe @((Join-Path $env:APPDATA 'Code - Insiders'),'20') $receiptRoot ([TimeSpan]::FromSeconds(75))
```

The actual run exited 0 with empty stderr. The separate watch record
verified subscription, channel count and retained turns. The manifest,
recorder executable and assembly matched their pins. The stdout SHA-256
is `10AE61303DDCA6ED404BCA4409B1FEB69741C1A5E65BB3D63E947A05312626D1`.
Both independent reviewers accepted the passive subscription evidence.
Receipts are under `.relate/ahp-current-passive-20261204`. Live chat
arrival latency, desktop attachment, file-version capture and steering
remain open.

## 4 December passive probe exit status

The read-only command now returns success after at least one endpoint
completes the requested operation. With `0` seconds, a successful session
catalogue read is sufficient. With a positive duration, the endpoint
must subscribe and finish the watch interval. A quiet completed watch
still succeeds. Missing Copilot entries, malformed channel identifiers,
rejected subscriptions and early transport closure produce a per-endpoint
diagnostic and no completed watch row. The output uses fixed errors and
counts while keeping session content private.

The original exit logic returned 0 in three controlled failures after
a successful list. The first repair exposed a malformed channel URI that
escaped the per-endpoint handler. The final run passed all 40 focused
reader, diagnostic and registry cases. The paired failures remain in
`red-runtime` and `malformed-before` under `.relate/ahp-watch-exit-20261204`.
The final TRX SHA-256 is
`8EFB5093825CCB6162110EDF6294B8DC8FD5A11C61AC987101D634DD4AB95097`.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore -m:1 -p:CopilotSkipCliDownload=true --filter 'FullyQualifiedName~AgentHostReadClientTests|FullyQualifiedName~ProbeDiagnosticsTests|FullyQualifiedName~LocalAgentHostRegistryTests'
pwsh -NoProfile -File .relate/ahp-watch-exit-20261204/Check-VsCode.ps1
```

The source-built Windows probe returned exit 1 against an empty registry.
Against the existing VS Code Insiders endpoint, catalogue-only returned
exit 0 with 18 sessions, three reporting Copilot and no next page.
A separate five-second watch returned exit 0 with one chat channel and
one retained turn. No new notification, prompt or model start was
observed. The final build's probe assembly SHA-256 is
`72F25E57FC13DF19520D78862E963752EEE2E5B012D6A23E1718BCEB09399500`.
Both independent reviewers accepted the passive diagnostic scope. The
live latency, native desktop attachment and steering checks remain open.

## 4 December read-only Claude session in VS Code Insiders

The current Windows `1b8a500` package's AHP reader connected to the
running VS Code Insiders Agent Host. One endpoint advertised protocol
1.2.0 and negotiated 1.1.0. The diagnostic read the root agent catalogue,
listed sessions, and subscribed to one existing Claude session and one
chat channel. The chat snapshot returned one retained turn.

| Host adapter | Advertised model entries | Sessions in the returned catalogue |
| --- | ---: | ---: |
| Claude | 8 | 11 |
| Codex | 11 | 4 |
| Copilot | 34 | 3 |

The host returned all 18 sessions in one page. Claude advertised one
Opus entry with policy reported enabled. The selected Claude session
advertised 22 server tool definitions, with its customizations list
unreported in that snapshot. Model and tool advertisements describe the
host's catalogue. Actual use, account routing and billing remain
unverified. [AHP root catalogue and model policy](https://microsoft.github.io/agent-host-protocol/reference/root.html) · [AHP session tool definitions](https://microsoft.github.io/agent-host-protocol/reference/session.html)

```powershell
$probe = 'D:/Constellate/runs/Constellate-AHP-Provider-Catalogue-20261204'
dotnet build (Join-Path $probe 'Probe.csproj') -c Release --nologo -p:NuGetAudit=false
dotnet (Join-Path $probe 'bin/Release/net10.0/Probe.dll') (Join-Path $env:APPDATA 'Code - Insiders')
```

Both commands exited 0 with zero build warnings or errors and empty
runtime stderr. The reused AHP assembly matched the package SHA-256
`EEDCE6978636A142CA756523B93DC22DC593B16040EE82950128C18BA4DC7838`.
The sanitized `model-catalogue.json` receipt SHA-256 is
`9E4287ACA5522EB1FC8F79B17880B3C7727236F23DECE4CA6671123A8B1CD6B0`.
The initial diagnostic grouped the `copilotcli` provider as Other. The
corrected run classifies it as Copilot from the documented provider
metadata. Opus classification uses the advertised model ID and name.
Earlier outputs stay private with the final receipt.

The diagnostic saved counts and safe protocol labels. It sent zero
prompts, created no sessions, and wrote no transcript, account details,
tool arguments or workspace paths. Both independent reviews accepted the
receipt and the scope of the read-only Claude evidence on this installation.
The actual positive evidence is the subscribed session and retained turn in
the receipt. Desktop Conversation attachment, sending replies, live event
delivery, permissions and shell execution remain unverified.

## Native Linux command check

The exact `ad531ab` source passed all 40 affected cases on native Linux
x64 with .NET SDK 10.0.403. The source archive matched its SHA-256 and
embedded Git revision. The unprivileged build used tmpfs and a read-only
package cache, with container networking disabled. The SDK printed its
workload verification note and completed restore, build and tests.
The TRX SHA-256 is
`67F0E7BC4494F591E9C4F08ABD1B21A5F2EEECACE12E83025E4AFB987219077B`.

The source-built command then opened a controlled local Agent Host
registry and Unix socket. The fixture recorded its full method list.

| Invocation | Exit | Observed requests and result |
| --- | --- | --- |
| Catalogue, `0` seconds | 0 | Initialize and list sessions. One catalogue row and no watch row. |
| Quiet watch, `1` second | 0 | Initialize, list and subscribe. Completed watch with no notifications. |
| Catalogue with an invalid Copilot channel, `1` second | 1 | Initialize and list. Sanitized `subscribe-session` failure without a completed watch row. |

The fixture saw seven read-only requests across the three invocations.
Both independent reviews accepted the Linux regression and socket
evidence. The terminal container receipt, `qualify.sh`, TRX and CLI
outputs are under `.relate/ahp-watch-linux-ad531ab-20261204`. The real
VS Code Insiders evidence above is from Windows. The full portable and
release gates remain open.
