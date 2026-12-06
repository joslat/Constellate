# The rules

Each rule says what to do, why, and how it is checked. "Must" is not optional.

## Identifying the system

**1. The system is identified once, at startup, in one place.** `Platform.Current` is chosen with
`OperatingSystem.IsWindows()`, `OperatingSystem.IsMacOS()` and `OperatingSystem.IsLinux()`, in that order, and an
unknown system stops the app with a sentence that names it. *Why:* 79 scattered checks today make every
Windows-only path hard to find. *Check:* an architecture test fails if `OperatingSystem.Is` appears in `src/`
outside `src/Shared/Platform/`.

**2. Every behaviour that differs by system sits behind `IPlatform`.** A caller asks `Platform.Current` for what
it needs (a tool, a folder, a private folder, a process tree) and never branches on the system. *Check:* the same
architecture test; code review.

**3. Windows-only calls live only in `WindowsPlatform` and the files it owns,** marked
`[SupportedOSPlatform("windows")]`, and the platform analyzer (CA1416) is an error in every project. *Why:* the
compiler then finds a Windows call reached from shared code. *Check:* the build.

## Paths, tools and environment

**4. Never hard-code a system's shape:** no `.exe`, no `\` separator, no drive letter, no `cmd.exe` or `conhost`.
Use `Path.Combine`, `Platform.Current.ExecutableName(name)` and the process methods of the layer. *Check:* a test
that searches `src/` for these strings outside `WindowsPlatform`.

**5. Tools are found, not assumed.** `Platform.Current.FindTool(name)` returns an absolute path, from `PATH` first
and then from the system's known folders; on macOS `/opt/homebrew/bin`, `/usr/local/bin`, `~/.local/bin` and
`~/.dotnet/tools`. When a tool is not found, the screen says which tool and every folder it looked in. *Why:* a Mac
app opened from Finder or the Dock gets `PATH` from launchd (`/usr/bin:/bin:/usr/sbin:/sbin`), not from the shell.

**6. Environment variables are read with `Environment.GetEnvironmentVariable` and never assumed.** A variable set
in a terminal (`BITDEER_API_KEY`) is not there when a Mac app is opened from Finder; when a needed one is missing
the screen says so and says that starting from a terminal (`pwsh demo/live.ps1`) passes it.

**7. Per-user data goes in `Platform.Current.AppDataFolder`,** which is `GetFolderPath(LocalApplicationData)`:
`%LOCALAPPDATA%` on Windows, `~/Library/Application Support` on macOS since .NET 8, `~/.local/share` on Linux.
The profile folder is `GetFolderPath(UserProfile)` (`HOME` on Unix). Nothing is written inside the app bundle.

**8. A private folder is made private by `Platform.Current.MakePrivate(path)`:** an access list for the current
user on Windows, mode 700 on macOS and Linux. Each implementation verifies what it set.

**9. Paths are compared as the system compares them.** Do not assume a case-insensitive file system; a Mac
volume may be case-sensitive. Use the layer's path comparer.

## Processes

**10. Child processes are started and stopped through the layer's process tree:** a job object on Windows, a
process group on macOS and Linux, so stopping a session stops everything it started. Scripts are PowerShell 7
(`pwsh`), which runs on every system, or the tool's own binary.

## The window and the keyboard (the app's layer, `IWindowPlatform`)

**11. The window's own buttons follow the system.** On Windows and Linux the app draws its minimise, maximise and
close buttons at the top right. On macOS it draws none: macOS draws its traffic lights at the top left, and the
title bar leaves that corner free. *Check:* a headless test per implementation.

**12. Shortcuts use the system's command key:** Ctrl on Windows and Linux, Cmd (`KeyModifiers.Meta`) on macOS,
through the layer's `CommandModifier`. Standard gestures already map in Avalonia; custom key handling must not
test Control directly.

**13. On macOS the app's menu is the native menu bar** (`NativeMenu`), when the app has menus.

## Saying what is not there

**14. What a system cannot do is said on screen, in a sentence, where the feature would be.** Never silently
skip, never pretend. *Example:* "Recording Copilot sessions is not available on macOS in this version."

## Tests

**15. Callers are tested with a fake platform; each real implementation is tested on its own system.** Tests
that depend on a system's rules (symbolic links need a privilege on Windows, not on macOS) ask
`Platform.Current.CanCreateSymbolicLinks` and test the branch that system takes.

**16. Every change builds for every target:** `dotnet build -r win-x64`, `-r osx-arm64`, `-r osx-x64` and
`-r linux-x64` all compile on Windows. The app's tests run on Windows here and on GitHub's macOS runner
(`.github/workflows/macos-app.yml`).

## Shipping

**17. macOS is published per chip and bundled:** `dotnet publish -r osx-arm64 -c Release --self-contained` and
`-r osx-x64`, then a `Constellate.app` bundle with `Contents/MacOS`, `Contents/Info.plist` (name, identifier,
version, executable, icon) and `Contents/Resources`. Signing and notarising are needed only to hand the app out;
an unsigned bundle from the internet needs its quarantine flag removed (`xattr -dr com.apple.quarantine`), and the
README says so.

**18. A claim about a system rests on a run on that system.** The README says which system ran what, and when.
