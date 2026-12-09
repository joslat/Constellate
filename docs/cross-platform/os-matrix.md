# What each system needs

What `WindowsPlatform`, `MacPlatform` and `LinuxPlatform` do for each concern. The macOS and Linux columns
share a Unix base where they agree.

| Concern | Windows | macOS | Linux |
|---|---|---|---|
| Identify | `OperatingSystem.IsWindows()` | `OperatingSystem.IsMacOS()` | `OperatingSystem.IsLinux()` |
| Executable name | `name.exe` | `name` | `name` |
| Find a tool | `PATH` (with `PATHEXT`) | `PATH`, then `/opt/homebrew/bin` (Apple silicon), `/usr/local/bin` (Intel), `~/.local/bin`, `~/.dotnet/tools` | `PATH`, then `~/.local/bin`, `~/.dotnet/tools`, `/usr/local/bin` |
| `PATH` and variables when the app is opened from the desktop | Inherited from the user's environment | **Not** the shell's: launchd's `/usr/bin:/bin:/usr/sbin:/sbin`; terminal-set variables are absent | Depends on the desktop session; treat as macOS |
| Per-user app data | `%LOCALAPPDATA%` | `~/Library/Application Support` (.NET 8 and later) | `$XDG_DATA_HOME` or `~/.local/share` |
| Profile folder | `%USERPROFILE%` | `$HOME` | `$HOME` |
| Private folder | Access list for the current user only | `chmod 700` | `chmod 700` |
| Path separator and case | `\` (accepts `/`); case-insensitive | `/`; usually case-insensitive, may be case-sensitive | `/`; case-sensitive |
| Stop a process and its children | Job object with kill-on-close | Process group (`setpgid`), signal the group | Process group, signal the group |
| Handle inheritance to a child | The existing inheritance carrier | Not needed: pass descriptors or use pipes | Same as macOS |
| Symbolic links | Need a privilege or Developer Mode | Any user | Any user |
| Window buttons | The app's own, top right | None of the app's: traffic lights, top left; leave that corner free | The app's own, top right |
| Command key | Ctrl | Cmd (`KeyModifiers.Meta`) | Ctrl |
| Menu | In the window | Native menu bar (`NativeMenu`) | In the window |
| Relate binary | `relate-windows-amd64.exe` | `relate-darwin-arm64` or `relate-darwin-amd64` | `relate-linux-amd64` |
| Scripts | `pwsh` | `pwsh` (`brew install powershell`) | `pwsh` |
| Publish | `-r win-x64` | `-r osx-arm64` and `-r osx-x64`, then a `.app` bundle | `-r linux-x64` |
| Verified | Yes, every release | GitHub's macOS runner, 9 December: the bundle for both chips opened, and the window from source | Store queries and replay check on GitHub's Linux runner; the window from source, 9 December |
