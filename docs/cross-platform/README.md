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
| [`diagnostics.md`](diagnostics.md) | The run log on each system (where, what it holds and never holds), what each CI job keeps, how to read a run with `gh`, and what to attach to a bug report |
| [`sources.md`](sources.md) | Where the guidance comes from: Avalonia's and Microsoft's documentation |

**The strategy in one paragraph.** The system is identified once, at startup, with `OperatingSystem.IsWindows()`,
`IsMacOS()` and `IsLinux()`, and that choice picks one implementation of `IPlatform`: `WindowsPlatform`,
`MacPlatform` or `LinuxPlatform` (the last two share a Unix base). Every other file asks `Platform.Current` and
never tests the system itself. Adding a system, or changing what one system does, is one class. What a system
cannot do is said on screen, never done silently less.

Plan tasks: M1 (the layer and the moves, on Windows, cross-compiled for macOS) and M2 (the app on GitHub's macOS
runner, once the repository is public), in `../submission-plan.json` (`strategy/submission-plan.json`, in the private strategy folder).

## What the macOS workflow proves, and what it cannot

`.github/workflows/macos-app.yml` is started by hand (the repository is private and its Actions minutes are spent;
nothing runs on push). Its first run is task M2. When it passes, it proves, on one of GitHub's Apple-silicon Macs:

- The solution builds there, and every test project passes there, each run on its own with blame for hangs and
  crashes, including the platform tests that only run on macOS (mode 700, `mkdir` and `renamex_np`, the process tree)
  and `MacPlatform`'s rules on the real system. Each job keeps its evidence (TRX files, the app's run logs, crash reports,
  the unified log, `env.txt`) and a `summary.md` that says GREEN or NOT GREEN and why: [`diagnostics.md`](diagnostics.md).
- The app runs from the build output, launched from a shell: `--smoke-test` opens the keyless replay of the recorded
  Claude Code run, renders the first screen and keeps the picture (`mainwindow.png`).
- `Constellate.app` is assembled for both chips with `tools/macos/New-MacBundle.ps1`, with the pinned macOS Relate
  binary fetched and checksum-checked by `tools/relate/Get-Relate.ps1` into `Contents/Resources/relate`, and it is
  signed ad hoc and verified with `codesign --verify --strict`.
- The Apple-silicon bundle starts through `open -n`, as Finder starts it: launchd's minimal `PATH`, no variable from a
  terminal, so the Relate binary must come from inside the bundle and tools from the login shell's `PATH`. Its
  `diagnostics.txt` says which of `git`, `claude`, `node` and `dotnet` it found and where it looked. The Intel bundle
  is opened only where the runner has Rosetta; otherwise its result says `NOT RUN`.
- A DMG is built for each chip, with a READ ME FIRST for Gatekeeper.

What it cannot prove:

- **A judge's own Mac.** The runner is one clean, recent macOS with Homebrew and developer tools. A judge's Mac has
  its own macOS version, shell start-up files, `PATH`, Gatekeeper settings and perhaps a case-sensitive volume. The
  diagnostics file is there so a report from such a Mac can be read.
- **Gatekeeper without notarisation.** The DMG is signed ad hoc. A download from the internet is quarantined, so the
  first launch is blocked until the person removes the quarantine flag (`xattr -dr com.apple.quarantine`) or chooses
  "Open Anyway". The runner never downloads the DMG, so neither way is exercised there; whether "Open Anyway" also
  lets the app start the Relate binary inside it was not tried.
- **Notarisation.** Not set up (no Developer ID secrets). It is also an open decision: Apple requires every Mach-O in
  the bundle, Relate included, to carry the Developer ID signature, but signing Relate changes the bytes the app checks
  against the pinned upstream SHA-256. Pinning the signed binary's checksum, or checking Relate's code signature
  instead, is the owner's choice.
- **The window by eye, and a live session.** The picture is rendered by the app itself, not taken from the screen;
  the traffic lights, the Cmd shortcuts and the menu bar are tested headless on Windows only. A live run with Claude
  Code on a Mac needs a key and a model, which the workflow has neither of.

Until M2 runs, the app's window has not opened on a Mac. What has run there: the store queries and the keyless
replay check, on GitHub's macOS runners on 5 and 7 December. Every statement above about the window rests on
cross-compilation (`dotnet build -r osx-arm64` and `-r osx-x64`) and on tests of the macOS rules run on Windows.
