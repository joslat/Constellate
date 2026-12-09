# Inventory: what is Windows-only in this codebase

## After M1 (7 December 2026, branch `lane/macos-platform`)

The layer exists (`src/Shared/Platform/`, linked as source into the app, the store, the mind host and both
recorders, and `src/Constellate.App/Platform/` for the window), and the moves below were made. The architecture test
`tests/Constellate.App.Tests/PlatformArchitectureTests.cs` now holds the list of what remains, with a count and a
reason for each file; a count may only fall.

| Measure (outside the layer) | Before, at `add25c7` | After M1 |
|---|---|---|
| Lines with a system check (the `git grep -c` under "Branches on the system") | 97 in 41 files | 37 in 7 files |
| Matches of the test's system-check pattern | 114 | 48 |
| Matches of the test's Windows-call pattern | 28 | 16 (11 of them in `WindowsInheritanceCarrier.cs`) |
| `".exe"` literals | 2 | 0 |

**Moved, by step.**

1. The layer: `IPlatform`, `Platform.Detect` (the only `OperatingSystem.Is*`), `WindowsPlatform`, `UnixPlatform`,
   `MacPlatform`, `LinuxPlatform`, each marked `[SupportedOSPlatform]`; the seams in `PlatformHost`; the test.
2. Processes: `IPlatform.Start` returns a stoppable tree (a job object with kill-on-close on Windows; the walked tree
   on Unix, since .NET's `Process.Start` sets no process group). Used by the macOS login-shell question. The
   existing starters (`RelateProcess`, the CLI launchers) still use `Kill(entireProcessTree: true)` and were not
   changed. `WindowsInheritanceCarrier.cs` did not move: it belongs to the security-reviewed files below.
3. Private folders: `CreatePrivateDirectory`, `CreateOwnerDirectory`, `IsPrivate`, `MakePrivate`,
   `RestrictNewFile`, `CreateFreshDirectory`, `MoveDirectoryWithoutReplacing`. Moved callers: `HomeStore`,
   `LiveCohortControl`, `LiveWorkspaceStorage`, `LiveWorkspaceSession` (and `.Allowance`), `WorkspaceDirectory`
   (deleted; its native calls are in the platforms now), `StandardCliLaunch`, `SharedMindSourceBinding`,
   `CopilotSdkEmptyRuntime`, and every `UnixCreateMode` line in the recorders.
4. Tools: `ExecutableName` in `LiveWorkspaceOptions` and `CopilotSdkMindBridge`; `FindTool` and `SearchFolders`
   for the smoke test's diagnostics and the `ToolNotFoundException` sentence; `PrepareEnvironment` merges the tool
   folders (and on macOS the login shell's PATH) into the process's PATH at startup, so every child started by name
   (`git`, Claude Code's own children) finds its tools after a Finder launch. The live launch still takes
   `--dotnet` and `--claude-executable` as absolute paths, as before. The Relate binary: `RuntimeKey` in
   `ReplayBinary` and `RelateProcess`, and `ApplicationFolders` (in a bundle, `Contents/Resources`).
5. The window: `IWindowPlatform` (`MainWindow`: the title bar's free corner, the command key for Ctrl/Cmd+1..4 and
   Ctrl/Cmd+Shift+O and its tooltip; `WindowsClientMinimum` moved under `src/Constellate.App/Platform/`); the macOS
   menu bar names Constellate (`App.CreateApplicationMenu`).
6. Path rules: `PathComparison`, `PathComparer`, `VolumePathComparison`, `PathIdentity`, `NullDevice`,
   `IsReservedName`, `TrimsTrailingDotsAndSpaces`, in `GitWorkspaceDiscovery`, `GitArtifactCommitProof`,
   `HandoffGitStamp`, `SharedMindSourceBinding`, `WorktreeObservations`, `HandoffService`, `WorkspaceSelection`,
   `RecordedFileOpening`, `HomeStore` and the Claude and Copilot recorders. Each keeps its old behaviour: identity
   checks are exact off Windows (fail closed on a case-sensitive Mac volume); only `HomeStore` folds case on macOS,
   as it did.
7. `dotnet build -r osx-arm64`, `-r osx-x64` and `-r linux-x64` of the app: 0 warnings, 0 errors on Windows.

**What remains, and why** (the same list as the test's exceptions):

| File | Checks | Windows calls | Why it stays for now |
|---|---|---|---|
| `src/Constellate.Store.Relate/MindPublicationAccess.cs` | 24 | 0 | Publishing the shared mind keeps each file's own access, read back byte for byte; security-reviewed, moves with its own review |
| `src/Constellate.Mind.Host/WorkspaceInitialization.cs` | 11 | 2 | Restores a replaced file's exact access list or mode through an atomic exchange; security-reviewed |
| `src/Constellate.Recorder.Hooks/ClaudeSubagentHookFiles.cs` | 4 | 2 | Measures its Windows access-list phases separately |
| `src/Constellate.Mind.Host/OwnedStdioBridge.cs` | 3 | 1 | Its own, stricter check: exactly one access rule, or exactly mode 700 |
| `src/Constellate.Mind.Host/UnixFileExchange.cs` | 2 | 0 | Atomic exchange, `renameat2` or `renamex_np`; Unix-only by name |
| `src/Constellate.Recorder.Ahp/AgentHostRpcConnection.cs` | 1 | 0 | Named pipe on Windows, Unix socket elsewhere; Copilot recording |
| `src/Shared/CliProcessCreation.cs` | 3 | 0 | The CLI hand-off's process identity is a wire format, `v2:<system>:...` |
| `src/Shared/WindowsInheritanceCarrier.cs` | 0 | 11 | Windows-only by construction, used by the two security-reviewed files |

Not on the macOS path at all: the Copilot recorder (`Constellate.Recorder.Ahp`) records VS Code sessions on Windows;
the bundle leaves the Copilot CLI out. The 19 symbolic-link tests in `tests/Constellate.Recorder.Hooks.Tests` were not
changed and have not run on a Mac.

**First run on a Mac, 9 December.** The macOS workflow (`.github/workflows/macos-app.yml`) built, signed ad hoc and
opened the bundle for both chips on GitHub's runner (`open -n`, as Finder launches it; the Intel one under Rosetta):
`OK 1100x760` for each, once every file in `Contents/MacOS` was signed (the first run failed there). The app-window
workflow opened the app from source on macOS and Linux and kept a picture of each
([macOS](../images/app/window-macos-2026-12-09.png), [Linux](../images/app/window-linux-2026-12-09.png)). Live mode
has not run on a Mac, and no person has opened it on their own Mac yet.

## Before M1 (6 December 2026)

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
