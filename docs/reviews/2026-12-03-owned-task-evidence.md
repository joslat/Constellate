# Owned task evidence in Timeline and Memory

3 December 2026 · Windows x64 · Track D22

## What changed

- Timeline shows the task receipt at its recorded time, including before a harness starts. **Explore task in Memory** and **Show in Timeline** select the same task and retain the selected clock position.
- The owned Claude recorder admits captured Write/Edit versions only after proving the tool boundary and its file bytes. The Inspector can measure the current checkout against an exact recorded version. Relate keeps the recorded and measured SHA-256 digests and whether they match. A lost response can be retried with the same measurement while the owning workspace window remains open.
- Memory links the task, session, and available rule deliveries, files, and checks from the selected ledger time. A digest comparison has its own result label and preserves the meaning of the checkpoint recovery check.

## Windows verification

The affected App project passed 45 tests, including the task's historical clock, the Timeline–Memory round trip, destination focus, keyboard activation from Memory and typed check display. The affected Relate Store project passed 14 tests, including persistence, retry conflicts and the existing checkpoint story. All 428 Contracts tests and both focused owned brief tests passed. The wider Recorder selection passed 406 of 411. Five Windows reparse tests failed on this non-elevated account, three explicitly reporting missing symlink privilege. The existing Windows confinement gate remains open. Both independent source reviews accepted the corrected paths. A native 1100×760 setup completed with zero Claude starts and showed the Timeline legend within the viewport.

The first actual run used pinned Claude Code 2.1.334 with Bitdeer GLM-5.3 in a disposable workspace. The client estimated US$0.022655. Claude exited 0 and cleanup completed. A credential-free reopen read five committed events: task creation, session start, harness init, harness result, and session end. The retry with an explicit tool name cost an estimated US$0.017367. It reported the Write tool as offered and the mind connection as unavailable. Both attempts ended without a rule delivery or file.

The private bridge receipts from both attempts reported an invalid catalogue. The authenticated owned-task grant offered `list_decisions` and `read_decision`, but the bridge recognized only the regular and hand-over catalogues. The fix recognizes that exact two-tool catalogue and keeps all other unrecognized catalogues rejected. Proposal and approval calls remain outside the owned task grant. All 25 affected Mind Host tests passed, including the owned bridge catalogue and refusal cases.

## Live rule, file, and check

On the corrected 1440×900 Windows run, Claude read the controlled imported `proof.output` rule through the authenticated bridge, then wrote `d22-proof.txt`. The recorder returned one file version. In Inspector, **Verify checkout file against this version** recorded the matching measured digest. Memory showed the same sequence with `WORKS_ON`, `RECEIVED`, `PRODUCED` and `CHECKED_AGAINST`. At sequence 1, the only task evidence was the exact user brief. At sequence 8, the rule delivery, file, and measured check were visible. The harness and bridge reported cleanup. The model estimate was US$0.019522, for US$0.059544 across all three attempts. The rule in this disposable checkout came from a controlled import. The run recorded zero composer approvals.

[Native Timeline capture](../images/walkthrough/owned-task-file-check.png) · [Native task-scoped Memory capture](../images/walkthrough/owned-task-memory.png)

The exact Windows run loaded App SHA-256 `025E2311A2CC6B44E7656A385BF1B8A5CA368486742F7AB7B5684635DE5BB669` and Mind Host SHA-256 `505DD91B0E86024F416C8A8E83ACA4F59B39773E4D2CD206644B251F44DA80CC`. On the same build, both credential-free checkpoint replays returned exit 0 with 21 authored events and 22 recorded events respectively.

The private desktop probe reached rewind and captured both views. Its outer process timed out waiting for normal desktop exit. A separate credential-free process then reopened the original checkout and exited 0 after reading events 1–8, including `ToolReturned` for `read_decision`, `FileWritten`, `SessionEnded`, and `CheckRecorded`. The clean desktop close and reopen sequence remains open.

Run the affected automated cases from the repository root:

```powershell
dotnet test tests/Constellate.App.Tests --filter "FullyQualifiedName~MemoryGraphTests|FullyQualifiedName~ReplayTests|FullyQualifiedName~SessionSettingsPresentationTests"
dotnet test tests/Constellate.Store.Relate.Tests --filter "FullyQualifiedName~FileDigestCheckTests|FullyQualifiedName~CheckpointStoryTests|FullyQualifiedName~ReviewRegressionTests"
dotnet test tests/Constellate.Mind.Host.Tests --filter "FullyQualifiedName~StdioBridgeTests"
dotnet test tests/Constellate.Recorder.Hooks.Tests --filter "FullyQualifiedName~ClaudeBriefRunTests"
dotnet test tests/Constellate.Contracts.Tests
```

Raw attempt receipts and test reports are retained locally under `.relate/d22-task-evidence-20261203`. The current-source full native Windows, Linux and macOS suites and the human acceptance route are outside this check.
