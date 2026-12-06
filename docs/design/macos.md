# The desktop app on macOS: guidance, what to change, and the platform layer

6 December 2026. The desktop app is built and verified on Windows. This page collects what Avalonia and .NET say
about macOS, what in this codebase is Windows-only today, and the plan that comes before any macOS run on
GitHub's runners (plan tasks M1 and M2). Sources are at the end.

## What Avalonia and .NET say

**Building and shipping**
- Publish per runtime: `dotnet publish -r osx-arm64 -c Release --self-contained` (Apple silicon), and `osx-x64`
  for Intel Macs.
- A Mac app is a bundle: `Constellate.app/Contents/MacOS/` holds the published files, `Contents/Info.plist` the
  app's identity, version, icon and executable name, `Contents/Resources/` the icon. When the app runs from a
  bundle, the name in the menu bar comes from `Info.plist`, not from the app's own name.
- Avalonia's Parcel tool can make the bundle, sign it, notarise it and build a `.dmg`; it is in preview. For a
  judge's machine an unsigned bundle needs its quarantine flag removed before it opens; a signed and notarised
  one does not. Neither is needed to run from source with `dotnet run`.

**Detecting the system**
- Use `OperatingSystem.IsWindows()`, `OperatingSystem.IsMacOS()`, `OperatingSystem.IsLinux()`. Keep the checks
  in one place (below) so that every Windows-only path is easy to find.

**Folders and environment variables**
- `Environment.GetEnvironmentVariable` works the same on every system; `HOME` is the profile folder on macOS.
- Since .NET 8, `Environment.GetFolderPath(SpecialFolder.LocalApplicationData)` and `ApplicationData` are
  `~/Library/Application Support` on macOS (they were `~/.local/share` and `~/.config` before). Per-user app data
  goes there.
- **A Mac app opened from Finder or the Dock does not inherit the shell's `PATH` or its variables.** Its `PATH`
  comes from `launchd`, usually `/usr/bin:/bin:/usr/sbin:/sbin`. So `claude`, `relate`, `git` or `dotnet` from
  Homebrew (`/opt/homebrew/bin` on Apple silicon, `/usr/local/bin` on Intel) or from `~/.local/bin` are not found,
  and `BITDEER_API_KEY` set in a terminal is not there. Started from a terminal (`pwsh demo/live.ps1`), the app
  inherits both. Resolve tools to absolute paths, probing the known folders, and say on screen which path was used.

**Windows and input**
- With `ExtendClientAreaToDecorationsHint`, macOS draws its own window buttons (the "traffic lights") at the top
  left. An app that draws its own minimise, maximise and close buttons at the top right must not draw them on
  macOS, and must leave room at the top left. `ExtendClientAreaChromeHints.OSXThickTitleBar` gives a thicker title
  bar with the traffic lights set lower.
- Keyboard shortcuts: `KeyModifiers.Meta` is Cmd on macOS. Avalonia maps Ctrl+S to Cmd+S on macOS by itself for
  standard gestures; custom key handling should use Meta on macOS and Control elsewhere.
- The app menu on macOS is the native menu bar (`NativeMenu`); an in-window menu still works but looks foreign.
  A menu with the header "Edit" gets the standard macOS text features.

## What is Windows-only in this codebase today

Measured on 6 December with `git grep` over `src/`:

| Kind | Where |
|---|---|
| Native Windows calls (kernel32, user32, advapi32), job objects, handle inheritance | `src/Shared/WindowsInheritanceCarrier.cs` (11), `src/Constellate.App/LiveCohortControl.cs`, `WindowsClientMinimum.cs`, `WorkspaceDirectory.cs`, `src/Constellate.Mind.Host/OwnedStdioBridge.cs`, `WorkspaceInitialization.cs`, `src/Constellate.Recorder.Ahp/Program.cs`, `src/Constellate.Recorder.Hooks/ClaudeSubagentHookFiles.cs`, `StandardCliLaunch.cs`, `src/Constellate.Store.Relate/SharedMindSourceBinding.cs` |
| Branches on `OperatingSystem.IsWindows()` | 79 places; most in `WorkspaceInitialization.cs` (9), `MindPublicationAccess.cs` (8), `LiveCohortControl.cs` (5), `ClaudeSubagentHookFiles.cs` (5), `GitWorkspaceDiscovery.cs` (4) |
| Executable names | `dotnet.exe` against `dotnet` already chosen by system in `LiveWorkspaceOptions.cs` and `CopilotSdkMindBridge.cs` |
| Window chrome | `MainWindow.cs`: `ExtendClientAreaToDecorationsHint = true`, a 40-pixel title bar, and the app's own window buttons at the top right |
| Scripts | `demo/live.ps1`, `demo/replay.ps1`, `tools/relate/Get-Relate.ps1`: PowerShell 7, which runs on macOS (`brew install powershell`); Relate's macOS binaries are pinned for Intel and Apple silicon in `tools/relate/releases.json` |
| Tests | the 19 symbolic-link tests expect Windows' privilege; on macOS any user may create a link, so they take the other branch |

## The platform layer (before any macOS run)

One small place in `src/Shared/` that every other file asks, instead of testing the system itself:

- `Platform.Current`: Windows, macOS or Linux, from `OperatingSystem`.
- `Platform.Executable(name)`: `name.exe` on Windows, `name` elsewhere.
- `Platform.FindTool(name)`: the absolute path of a tool, from `PATH` first and then, on macOS, from
  `/opt/homebrew/bin`, `/usr/local/bin` and `~/.local/bin`; returns null when not found, and the caller says on
  screen which tools were not found and where it looked.
- `Platform.AppDataFolder`: `GetFolderPath(LocalApplicationData)`, which is `~/Library/Application Support` on
  macOS.
- `Platform.PrivateFolder(path)`: what each system needs for a folder only this user may open (an ACL on
  Windows, mode 700 elsewhere).
- `Platform.ProcessTree`: how a child process and its children are stopped together (a job object on Windows, a
  process group on macOS and Linux).

Then each Windows-only call above either goes through the layer, or is guarded so that on macOS the app says, in
words on screen, what is not available there. Nothing silently does less.

## The order of work

1. **M1, on Windows:** add the layer, route the files above through it, hide the app's own window buttons on
   macOS and leave room for the traffic lights, map shortcuts to Cmd, add `Info.plist` and a bundle step to the
   publish, cross-compile for `osx-arm64` and `osx-x64`, and keep every Windows test passing.
2. **M2, on GitHub's macOS runner, after the repository is public:** the job in
   `.github/workflows/macos-app.yml` builds, runs the app's tests, opens the window on the keyless replay and
   keeps a screenshot. Fix what it shows.
3. **A rented Mac** only if a problem cannot be explained from the runner's logs and screenshot.

## Sources

- [Avalonia: macOS deployment](https://docs.avaloniaui.net/docs/deployment/macOS)
- [Avalonia: the definitive guide to building and deploying for macOS](https://avaloniaui.net/blog/the-definitive-guide-to-building-and-deploying-avalonia-applications-for-macos)
- [Avalonia: macOS platform guide](https://docs.avaloniaui.net/docs/platform-specific-guides/macos)
- [Avalonia: ExtendClientAreaChromeHints](https://api-docs.avaloniaui.net/docs/T_Avalonia_Platform_ExtendClientAreaChromeHints)
- [Avalonia: keyboard and hotkeys](https://docs.avaloniaui.net/docs/input/hotkeys)
- [Avalonia: NativeMenu](https://docs.avaloniaui.net/controls/menus/nativemenu)
- [.NET 8 breaking change: GetFolderPath on Unix](https://learn.microsoft.com/dotnet/core/compatibility/core-libraries/8.0/getfolderpath-unix)
- [Finding command-line tools from a macOS app](https://flaviocopes.com/macos-app-command-line-tools-path)
