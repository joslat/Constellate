# Inventory: what is Windows-only in this codebase today

Measured with `git grep` over `src/` on 6 December 2026, at commit `1a7a5e2`. Rerun the commands below to
refresh it. The order to move each file behind the layer is at the end.

## Native Windows calls and Windows-only APIs, by file

`git grep -c -E 'DllImport\("(kernel32|user32|advapi32|ntdll|shell32)|LibraryImport\("(kernel32|user32|advapi32)|Microsoft\.Win32|Registry\.|WindowsIdentity|CreateJobObject|AssignProcessToJobObject|icacls|cmd\.exe|conhost|powershell\.exe' -- 'src/*.cs'`

| Matches | File |
|---|---|
| 11 | `src/Shared/WindowsInheritanceCarrier.cs` |
| 3 | `src/Constellate.App/LiveCohortControl.cs` |
| 2 | `src/Constellate.App/WindowsClientMinimum.cs` |
| 2 | `src/Constellate.App/WorkspaceDirectory.cs` |
| 2 | `src/Constellate.Mind.Host/WorkspaceInitialization.cs` |
| 2 | `src/Constellate.Recorder.Hooks/ClaudeSubagentHookFiles.cs` |
| 1 | `src/Constellate.Mind.Host/OwnedStdioBridge.cs` |
| 1 | `src/Constellate.Recorder.Ahp/Program.cs` |
| 1 | `src/Constellate.Recorder.Hooks/StandardCliLaunch.cs` |
| 1 | `src/Constellate.Store.Relate/SharedMindSourceBinding.cs` |

## Branches on the system

`git grep -c -E 'OperatingSystem\.Is(Windows|MacOS|Linux)' -- 'src/*.cs'`: 96 places in 40 files.

| Places | File |
|---|---|
| 16 | `src/Constellate.Store.Relate/MindPublicationAccess.cs` |
| 10 | `src/Constellate.Mind.Host/WorkspaceInitialization.cs` |
| 6 | `src/Constellate.App/WorkspaceDirectory.cs` |
| 5 | `src/Constellate.App/LiveCohortControl.cs` |
| 5 | `src/Constellate.Recorder.Hooks/ClaudeSubagentHookFiles.cs` |
| 4 | `src/Constellate.Store.Relate/GitWorkspaceDiscovery.cs` |
| 3 | `src/Constellate.App/HomeStore.cs` |
| 3 | `src/Constellate.Recorder.Hooks/StandardCliLaunch.cs` |
| 2 | `src/Constellate.Recorder.Hooks/CliOutboxJournal.cs` |
| 2 | `src/Constellate.Recorder.Hooks/ClaudeFileCaptureFiles.cs` |
| 2 | `src/Constellate.Recorder.Ahp/CopilotSdkMindBridge.cs` |
| 2 | `src/Constellate.Recorder.Ahp/CopilotSdkEmptyRuntime.cs` |
| 2 | `src/Constellate.Store.Relate/SharedMindSourceBinding.cs` |
| 2 | `src/Constellate.Mind.Host/WorktreeObservations.cs` |
| 2 | `src/Shared/CliProcessCreation.cs` |
| 2 | `src/Constellate.Mind.Host/OwnedStdioBridge.cs` |
| 2 | `src/Constellate.Mind.Host/HandoffService.cs` |
| 2 | `src/Constellate.App/WorkspaceSelection.cs` |
| 2 | `src/Constellate.App/LiveWorkspaceStorage.cs` |
| 2 | `src/Constellate.Mind.Host/UnixFileExchange.cs` |
| 1 | `src/Constellate.Recorder.Ahp/AgentHostRpcConnection.cs` |
| 1 | `src/Constellate.Store.Relate/RelateProcess.cs` |
| 1 | `src/Constellate.App/LiveWorkspaceOptions.cs` |
| 1 | `src/Constellate.Store.Relate/HandoffGitStamp.cs` |
| 1 | `src/Constellate.App/LiveWorkspaceSession.Allowance.cs` |
| 1 | `src/Constellate.Store.Relate/GitArtifactCommitProof.cs` |
| 1 | `src/Constellate.App/LiveWorkspaceSession.cs` |
| 1 | `src/Constellate.Recorder.Hooks/OwnedStandardCliRun.cs` |
| 1 | `src/Constellate.App/ReplayOptions.cs` |
| 1 | `src/Constellate.Recorder.Hooks/ClaudeRootStopHook.cs` |
| 1 | `src/Constellate.Recorder.Hooks/ClaudeHandoffProtocol.cs` |
| 1 | `src/Constellate.Recorder.Hooks/ClaudeFileHook.cs` |
| 1 | `src/Constellate.App/WindowsClientMinimum.cs` |
| 1 | `src/Constellate.Recorder.Hooks/ClaudeFileCapture.cs` |
| 1 | `src/Constellate.Recorder.Hooks/ClaudeChatRetention.cs` |
| 1 | `src/Constellate.Recorder.Ahp/CodingSourceWorkspace.cs` |
| 1 | `src/Constellate.Recorder.Ahp/CodingRecorder.cs` |
| 1 | `src/Constellate.Recorder.Ahp/AgentHostTestSessionLauncher.cs` |
| 1 | `src/Constellate.Recorder.Hooks/ClaudeSourceCapture.cs` |
| 1 | `src/Constellate.Recorder.Ahp/CopilotEmptyObservationDiagnostics.cs` |

## Other things that differ

- **Executable names:** `LiveWorkspaceOptions.cs` and `CopilotSdkMindBridge.cs` choose `dotnet.exe` or `dotnet` themselves; both move to `FindTool`.
- **The window:** `MainWindow.cs` sets `ExtendClientAreaToDecorationsHint = true` with a 40-pixel title bar and draws the app's own window buttons at the top right; on macOS they must not be drawn and the top-left corner must stay free (rule 11).
- **Scripts:** `demo/live.ps1`, `demo/replay.ps1`, `tools/relate/Get-Relate.ps1` are PowerShell 7 and run on macOS; Relate's macOS binaries are pinned for both chips in `tools/relate/releases.json`.
- **Tests:** the 19 symbolic-link tests in `tests/Constellate.Recorder.Hooks.Tests` assume Windows' privilege rule; on macOS they take the other branch (rule 15).

## The order to move them

1. Add `src/Shared/Platform/` (`IPlatform`, `Platform.Detect`, the three implementations) and the architecture test, allowing today's files by name.
2. `src/Shared/WindowsInheritanceCarrier.cs` and the process-starting code: into `WindowsPlatform.Start` and `UnixPlatform.Start`.
3. Private folders (`WorkspaceInitialization.cs`, `MindPublicationAccess.cs`, `HomeStore.cs`, `WorkspaceDirectory.cs`): into `MakePrivate`.
4. Tool lookup (`LiveWorkspaceOptions.cs`, `CopilotSdkMindBridge.cs`, `StandardCliLaunch.cs`): into `FindTool`, with the screen naming the folders searched.
5. The window (`MainWindow.cs`): `IWindowPlatform` for the buttons, the safe corner and the command key.
6. The rest of the branches, file by file, removing each from the architecture test's allow-list as it moves.
7. Build for `osx-arm64`, `osx-x64` and `linux-x64` on Windows; then the macOS runner (M2).
