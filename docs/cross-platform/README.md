# Cross-platform: one Avalonia app on Windows, macOS and Linux

The desktop app was built Windows-first. These pages are the rules for making it, and keeping it, a multi-target
Avalonia app: how the system is identified, what each system needs, and the one place in the code where those
differences live. They apply to every change from 6 December 2026, by people and by coding agents.

| Page | What it holds |
|---|---|
| [`rules.md`](rules.md) | The rules: what to do and what never to do, each with why and how it is checked |
| [`os-matrix.md`](os-matrix.md) | For each concern (tools, folders, processes, the window, keys...), what Windows, macOS and Linux need |
| [`platform-layer.md`](platform-layer.md) | The design: one interface, `IPlatform`, with one implementation per system, chosen once at startup (the strategy pattern) |
| [`inventory.md`](inventory.md) | The data: what in this codebase is Windows-only today, file by file, and the order to move it behind the layer |
| [`sources.md`](sources.md) | Where the guidance comes from: Avalonia's and Microsoft's documentation |

**The strategy in one paragraph.** The system is identified once, at startup, with `OperatingSystem.IsWindows()`,
`IsMacOS()` and `IsLinux()`, and that choice picks one implementation of `IPlatform`: `WindowsPlatform`,
`MacPlatform` or `LinuxPlatform` (the last two share a Unix base). Every other file asks `Platform.Current` and
never tests the system itself. Adding a system, or changing what one system does, is one class. What a system
cannot do is said on screen, never done silently less.

Plan tasks: M1 (the layer and the moves, on Windows, cross-compiled for macOS) and M2 (the app on GitHub's macOS
runner, once the repository is public), in [`../submission-plan.json`](../submission-plan.json).
