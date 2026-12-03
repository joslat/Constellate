# Owned task brief receipt

The D19 mind host captures an exact user brief with an opaque task ID. Relate
commits the `TaskCreated` receipt and `HAS_TASK` in one transaction. Retrying
the captured action returns the same receipt. The existing `SessionStarted`
event then attaches a `WORKS_ON` link to that task. The brief stays in the
private ledger. An explicit applied recording can restore it inside an
isolated replay. [Ledger contract](../../src/Constellate.Contracts/Ledger.md#user-created-workspace-tasks)

The Windows integration test used the real host and pinned Relate. It verified
the exact Unicode and line endings, refused a workspace mismatch and an HTTP
attempt to forge task creation, and checked the task and session graph live,
after reopening the store, and in recorded replay. The test used a controlled
session event. The CLI launch, observed model, desktop form and full D19
acceptance remain open. No model ran.

```powershell
$proof = '.relate/d19-owned-brief-20261203'
$env:CONSTELLATE_RELATE_BINARY = (Resolve-Path 'tools/relate/bin/relate-windows-amd64.exe').Path
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj --no-restore -m:1 --results-directory $proof --logger 'trx;LogFileName=task-created-contracts-verified.trx'
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj --no-restore -p:CopilotSkipCliDownload=true -m:1 --filter 'FullyQualifiedName~OwnedTaskBriefPersistsAndLinksTheObservedSessionAcrossReopenAndReplay|FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~HostFlowTests' --results-directory $proof --logger 'trx;LogFileName=task-created-host-and-replay.trx'
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj --no-restore -m:1 --filter 'FullyQualifiedName~ReviewRegressionTests|FullyQualifiedName~CheckpointStoryTests|FullyQualifiedName~RuleRetentionTests' --results-directory $proof --logger 'trx;LogFileName=task-created-store.trx'
```

All 428 Contracts cases, 53 affected Host cases and 14 affected Store
cases passed with zero failures or skips. The initial Contracts invocation
found one stale capability-mask assertion. The updated assertion passed and
the original TRX is retained. The Windows Release App build finished with
zero warnings or errors. From that build, the `--verify-replay --events`
authored route returned 21 events and the `--verify-replay --recording` public
recorded route returned 22. Both returned the passing 24-row result and left
the UI uninitialized. Both independent reviews accepted the backend scope.

## Owned Claude Code launch on Windows

**Start session…** is available in Workspace and Timeline for a connected
Claude Code workspace on the latest clock. The form shows the checkout and
the model route. It offers Sonnet and Haiku on the Claude account route and
the configured model on the Bitdeer route. Confirmation saves the brief
before the host enables the session's rule-reader grant. The CLI launch waits
for the observed start receipt before sending the exact UTF-8 brief once. Its
model and end are independent observations. The process and streams, including
the owned bridge, must close before the end receipt can be written.

A native Windows run drove the actual form against a disposable checkout
using Claude Code 2.1.334, the checksum-pinned Relate binary, and Bitdeer
GLM‑5.3. The brief requested one plain-text file. Claude created it with the
expected contents and exited 0. The client estimated **US$0.018161** under
the configured US$0.25 client cap. The probe observed task creation at event 1,
session start at 2, the reported model at 3 and the process end at 5. The
original store contains one Claude session and no approvals. The run did not
retain raw stdout. The file hash was
`67D6970AC1C3AEB8AF49C69DBF50CD5BD21D119B899023BA3743C4D8D9734874`.

The 1440×832 run measured the actual window clamped by the current desktop.
The 1100×760 native probe verified form focus, preserved draft text and
cancel with zero task receipts and Claude starts. The first two default-size
probes expected an exact 900-pixel height and stopped before sending. The
paid probe confirmed its model and cleanup before an Inspector control lookup
failed. A separate credential-free native reopen inspected the same saved
session and brief, verified the four original task, start, model and end
receipts, and rewound to event 1, where the brief was visible before start.
There was no second model run. The final App readback used
`77E616B9801B9E291F5735CCE22226B1CBF1CD66A8383B26BC7054BE70C2DC89` and
returned 0. The screenshots and original receipts are retained in
`.relate/d19-owned-brief-20261203`, including the paid run `brief-native-f4pfr_qe`
and the final readback `brief-native-2whv0sqg`.
[Native Timeline capture](../images/walkthrough/owned-session-timeline.png)

The host tests verified that the temporary credential could list its own
task's rules, and that cross-task lists, proposals and public lifecycle writes
were refused. After release the credential was unauthorized. The Recorder
test delivered an exact Unicode brief to a controlled original process. It
confirmed zero exit alone cannot publish `SessionEnded` without matching
bridge closure. The affected groups passed 53 Host, 41 App and 38 Recorder
cases with zero failures or skips. Both keyless replays passed with 21 and 22 events and the
passing 24-row result. Independent source reviews accepted the receipt and
presentation paths. The Windows paid proof exercised Bitdeer GLM‑5.3. First-
party Sonnet and Haiku, general file provenance and follow-up or interruption
remain separate acceptance work.

```powershell
$proof = '.relate/d19-owned-brief-20261203'
$env:CONSTELLATE_RELATE_BINARY = (Resolve-Path 'tools/relate/bin/relate-windows-amd64.exe').Path
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj --no-restore -p:CopilotSkipCliDownload=true -m:1 --filter 'FullyQualifiedName~OwnedTaskBriefPersists|FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~HostFlowTests' --results-directory $proof --logger 'trx;LogFileName=owned-brief-host-final.trx'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj --no-restore -p:CopilotSkipCliDownload=true -m:1 --filter 'FullyQualifiedName~ReplayTests|FullyQualifiedName~SessionSettingsPresentationTests|FullyQualifiedName~DesktopWorkspacesTests|FullyQualifiedName~PresencePresentationTests' --results-directory $proof --logger 'trx;LogFileName=owned-brief-app-verified.trx'
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --no-restore -m:1 --filter 'FullyQualifiedName~ClaudeBriefRunTests|FullyQualifiedName~StandardCliRunTests|FullyQualifiedName~ClaudeBitdeerRouteTests' --results-directory $proof --logger 'trx;LogFileName=owned-brief-recorder-final.trx'
dotnet build "$proof/probe/Probe.csproj" -c Release --no-restore -p:CopilotSkipCliDownload=true -m:1
python "$proof/run-native-brief.py" --reopen
```
