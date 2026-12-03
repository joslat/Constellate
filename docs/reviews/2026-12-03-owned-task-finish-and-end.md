# Finish an owned task and end its session

3 December 2026 · Windows x64 · Track D23

**Finish Task** records the user's exact outcome and the selected session, file version, and check evidence. Relate checks that each attachment belongs to the task. Human outcomes with zero attachments remain visibly separate from measured results. The outcome and its links appear in the Inspector and Memory at the recorded time.

**End Session** records the explicit request against the exact owned Claude process. The app then sends the stop signal and joins the original run. Its Inspector shows the request and the separately observed process exit. If the request receipt is uncertain, the retry confirms the original request before signaling.

## Windows verification

The first controlled host run was stopped by the fixture's missing required source registration. Its next attempt exposed a fixture timestamp mismatch between a check and its envelope. After fixing both, the two owned task Host tests passed. They cover authorization, exact outcome, request retry, independent session exit, same-task evidence links, rejection of another task's evidence, and persistence after native Relate reopen and recorded replay. All 430 Contracts tests passed. The 43 affected App tests passed, including the historical Timeline and Memory projection. Both source reviews accepted the corrected paths.

The first native Finish pair used a disposable copy of the real D22 checkout. The form accepted the exact multiline outcome with a linked session, file version, and digest check. Rewind hid the outcome before its receipt. Two processes closed cleanly and retained the same identity and nine ordered receipts on reopen. No model ran.

One separately capped Windows run started real Claude Code 2.1.334 using Bitdeer GLM-5.3 in a second disposable copy. The desktop recorded the request, cancelled the original process, and recorded the observed exit. The original process, its streams, and the owned bridge settled. Nobody approved a rule. The client returned no cost estimate before cancellation. The run used an eight-turn and US$0.25 client limit.

The paid End process and its credential-free reopen both used App SHA-256 `3CC8D5B374445461A6A15D977CB55419D1EA5D8212A89C62DDCBD6DA39DED271`. Both closed normally and retained all 13 ordered receipts, including the separately recorded request and exit. On the same App build, a second zero-model Finish pair again reopened all nine receipts with the same outcome and attached evidence. The two credential-free checkpoint replays also passed with 21 authored and 22 recorded events.

[Finished task with evidence in Timeline](../images/walkthrough/owned-task-finished.png) · [Session end in Timeline](../images/walkthrough/owned-session-ended.png)

Run the affected automated cases from the repository root:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests --filter "FullyQualifiedName~OwnedTaskFinishAndEndRequestPersistWithBoundEvidenceAndIndependentExit|FullyQualifiedName~OwnedTaskBriefPersistsAndLinksTheObservedSessionAcrossReopenAndReplay"
dotnet test tests/Constellate.App.Tests --filter "FullyQualifiedName~MemoryGraphTests|FullyQualifiedName~ReplayTests|FullyQualifiedName~LiveWorkspaceSessionTests"
dotnet test tests/Constellate.Contracts.Tests
```

Private native stage receipts and test reports are under `.relate/d23-finish-and-end-20261203`. This slice covers one owned Claude Code workflow on Windows. Other harnesses, the human walkthrough, freeze, and platform gates remain separate.

The original unfiltered Windows App run reported a file lock while cleaning up the `unknown-call` checkpoint fixture. The restart interrupted that run and its targeted repeat. The later unfiltered Release run on the recovered D24 source passed 677 of 677. [Full Windows App result](2026-12-03-windows-app-source-suite.md#full-source-suite-after-restart-recovery)
