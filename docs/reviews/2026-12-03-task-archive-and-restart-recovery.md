# Task archive and restart recovery

3 December 2026 · Windows x64 · Track D24

## Restart recovery

Windows restarted at 19:41 CET during the Archive verification run. The read-only Git integrity check, `git fsck --full --no-dangling`, exited 0. The existing commits through `22a20d3`, the tracked screenshots, and the private D22 and D23 close-and-reopen receipts survived.

Three uncommitted source files came back filled with zeros: `MainWindow.TaskArchive.cs`, `WorkspaceCanvas.cs`, and `MemoryGraphTests.cs`. The damaged originals were retained under `.relate/d24-task-archive-20261203/interrupted-194107`. The tracked files were restored from Git and the current edits were reconstructed from the patch history. The replacement source passed a second byte scan and `git diff --check`.

The first D24 App test report became unreadable. Its results were replaced by fresh runs on the recovered source. The broader D23 App run had reported Windows fixture cleanup and store startup failures before the restart. It produced no terminal report. Its focused repeat aborted before all cases completed.

## Archive verification

The recovered Windows source passed 61 affected App tests, four owned-task Host tests, and 431 Contracts tests. The Host test covers the requested archive and restore transitions, idempotent receipts, stale state rejection, refusal to archive while a linked session has no recorded exit, and refusal to attach a new session until restore. It opens the original Relate store and separately replays the applied receipts. The App tests inspect the same archive state from Workspace, Timeline and Memory, including historical read-only behavior, navigation from an archived task through its session and rule packet, and the absence of stale Inspector content when changing lists. Both keyless checkpoint replays passed with the expected 21 authored and 22 recorded events.

Three native Windows processes opened one disposable copy of the completed D23 workspace. Archive moved the task out of the active Workspace list and retained its three evidence links. The next process restored it. The third reopened all 11 receipts, including both state changes, and rewound to the earlier read-only Archive. The archived session's packet and rule opened at the same clock. All processes closed cleanly with zero new Claude starts.

The exact native App SHA-256 was `84AF36E69CE86C3F818646D13147329541C18196C336702C76C5B2118CA193D2`. The ordered receipt ID digest after restoring and reopening was `31F763BF0405EE39F69443BFE9C1CEBF4B879DE5ABAB6B3BDD73A97BAA9D8EFA`. The independent correctness and specification reviews accepted the scoped implementation and link corrections.

[Archived task in Workspace](../images/walkthrough/owned-task-archived.png) · [Restored task in Workspace](../images/walkthrough/owned-task-restored.png)

```powershell
dotnet test tests/Constellate.App.Tests -c Release --filter "FullyQualifiedName~MemoryGraphTests|FullyQualifiedName~ReplayTests|FullyQualifiedName~WorkspaceStoryTests|FullyQualifiedName~SurfaceMotion"
dotnet test tests/Constellate.Mind.Host.Tests -c Release --filter "FullyQualifiedName~OwnedTask"
dotnet test tests/Constellate.Contracts.Tests -c Release
```

The recovery and verification cover Constellate in `C:\git\Constellate`.
