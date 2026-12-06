# Sources

- [Avalonia: macOS deployment](https://docs.avaloniaui.net/docs/deployment/macOS): publishing per runtime, the `.app` bundle, `Info.plist`.
- [Avalonia: the definitive guide to building and deploying Avalonia applications for macOS](https://avaloniaui.net/blog/the-definitive-guide-to-building-and-deploying-avalonia-applications-for-macos)
- [Avalonia: macOS platform guide](https://docs.avaloniaui.net/docs/platform-specific-guides/macos)
- [Avalonia: `ExtendClientAreaChromeHints`](https://api-docs.avaloniaui.net/docs/T_Avalonia_Platform_ExtendClientAreaChromeHints): the macOS title bar and traffic lights.
- [Avalonia: keyboard and hotkeys](https://docs.avaloniaui.net/docs/input/hotkeys): `Meta` is Cmd on macOS.
- [Avalonia: `NativeMenu`](https://docs.avaloniaui.net/controls/menus/nativemenu): the macOS menu bar.
- [.NET 8 breaking change: `GetFolderPath` on Unix](https://learn.microsoft.com/dotnet/core/compatibility/core-libraries/8.0/getfolderpath-unix): `LocalApplicationData` is `~/Library/Application Support` on macOS.
- [Finding command-line tools from a macOS app](https://flaviocopes.com/macos-app-command-line-tools-path): apps opened from Finder get launchd's `PATH`.

Read on 6 December 2026. Where a page covers several Avalonia versions, follow the one for the version in
`Directory.Packages.props` or the projects' package references.