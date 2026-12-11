---
name: constellate-setup
description: Install, set up and try Constellate (a shared mind for coding agents, kept in a Relate store) from this repository. Checks the prerequisites (PowerShell 7, Git, the .NET 10 SDK, the Visual C++ runtime, Claude Code) and installs what is missing with the user's OK, fetches the pinned Relate binary, verifies the recorded run without a window, opens the desktop app, starts it live on a new or existing project, and connects the user's own agent to the stores over MCP. Use when someone asks to install, set up, configure, run or try Constellate, or what it needs.
---

# Set up Constellate

You are helping a developer get Constellate running from a clone of this repository. Go one stage at a time. Before
each command, say in one line what it does. After it, say what came back.

## Ground rules

- **Checking is free, changing is asked.** Run the checks without asking. Ask before you install anything, open a
  window, write a file outside the clone, or start a live run (it uses the model Claude Code is signed in with).
- **Never handle a secret.** Do not type, read, store or ask for a password, sign-in code or API key. The user signs in
  to Claude Code themselves: `claude`, then `/login`, in their own terminal. On the Bitdeer route they set the key
  themselves, with `$env:BITDEER_API_KEY = Read-Host 'Bitdeer API key' -MaskInput`.
- **Use the repository's commands.** They are below and in `docs/setup-windows.md`, with every switch. Do not invent
  switches or write scripts of your own to replace them.
- **Change no tracked file.** The commands write only the Relate binary, build output and `.relate/` in the clone, and
  the user's workspaces. If `git status` shows a tracked file changed, stop and say so.
- **A check that could not run is "not checked", never "missing".** If your harness's sandbox or permissions refuse a
  check, do not look for another way round it. Report it as not checked, say what stopped it, and give the user the
  command to run or to allow. A sandbox can also hide a tool that is installed: before you suggest installing
  something a sandboxed check did not find, ask the user to run that check in their own terminal.
- **On a failure, read the message first.** Find it in the table *If something goes wrong* in
  `docs/setup-windows.md`, tell the user what it means, and only then try the fix it gives.
- **Be honest about systems.** Live mode is tested on Windows and, since 11 December 2026, on one Mac (a rented Mac
  mini, macOS 27, with real Claude Code sessions); on Linux, never. The app's window, replaying the recorded run, has
  opened on Windows, on that Mac and on GitHub's macOS and Linux runners. On Linux, offer ways 1 to 4. On a Mac, offer
  ways 1 to 4, and for live mode point to step 6 of `docs/beta-testing.md`: it has run on one Mac so far.
- The rest of `AGENTS.md` (and `CLAUDE.md`, which imports it) is the brief for agents that change Constellate's code.
  Its build rules are not about setting it up.

## 1. Find out where you are

- Inside a clone? The root holds `demo/live.ps1` and `tools/relate/releases.json`. If not, offer to clone in step 3.
- The system and chip: `$env:PROCESSOR_ARCHITECTURE` on Windows (`AMD64`), `uname -sm` on macOS and Linux. Relate is
  pinned for Windows x64, macOS (Apple silicon and Intel) and Linux (x64 and arm64). Windows on Arm has no pinned
  binary: offer way 1 there.
- Under OneDrive or another synced folder? The app refuses to run from one. On many Windows PCs `Documents` is in
  OneDrive. Suggest a plain folder such as `C:\src`.

## 2. Choose the way in

Ask what the user wants to see, and recommend the lightest way that gives it:

| # | Way | What it shows | Needs |
|---|---|---|---|
| 1 | The explorer in a browser: https://getconstellate.dev/explore/ | The stores, the findings and their Cypher, the recorded loop | A browser. Nothing to install |
| 2 | Queries with the `relate` command line | The committed stores, read-only | PowerShell 7 (it fetches Relate), or Relate already installed |
| 3 | The user's own agent, through Relate's MCP server | Ask questions of the stores in plain words | As way 2 |
| 4 | The desktop app on the recorded run | The app, no key and no model | .NET 10 SDK 10.0.4xx, PowerShell 7.4+, Git; on Windows the Visual C++ runtime |
| 5 | The app live, with Claude Code (Windows) | Sessions, memory at three levels, the Overseer | All of way 4, and Claude Code signed in |

Way 1 needs no setup: give the link and stop unless they want more.

## 3. Check the prerequisites

Run each check and compare. Report a table: tool, found, needed, OK or missing.

| Tool | Check | Good when | Windows install (ask first) |
|---|---|---|---|
| PowerShell 7 | `pwsh --version` | `PowerShell 7.4` or later | `winget install --id Microsoft.PowerShell -e` |
| Git | `git --version` | any `git version 2.` | `winget install --id Git.Git -e` |
| .NET SDK | `dotnet --version`, run in the clone | `10.0.4` and two digits | `winget install --id Microsoft.DotNet.SDK.10 -e` |
| Visual C++ v14 x64 runtime, Windows only | `(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64' -ErrorAction SilentlyContinue).Version` | a version starting `v14.` | `winget install --id Microsoft.VCRedist.2015+.x64 -e` |
| Claude Code, way 5 only | `claude --version` | a version and `(Claude Code)` | `winget install --id Anthropic.ClaudeCode -e` |

- Ways 2 and 3 need only PowerShell 7 (or Relate itself). Way 4 needs the first four. Way 5 needs all five, even if the
  user's own agent is Codex or Copilot: the app starts Claude Code sessions.
- On macOS: `brew install --cask powershell`, `brew install git`, and the .NET SDK 10.0.4xx from
  https://dotnet.microsoft.com/download/dotnet/10.0. On Linux: the same .NET page and Microsoft's PowerShell install
  page for the distribution; Linux x64 also needs glibc 2.39 or newer, ICU and `libfontconfig1`.
- After an install, a new terminal is needed before the command is on `PATH`. Say so, and check again there.
- In the clone, `global.json` asks for SDK 10.0.400 or a later 10.0.4xx patch. If `dotnet --version` prints an error
  naming the SDK, that SDK is the one to install.
- Whether Claude Code is signed in is not checked by any command here. Ask the user; if not, they run `claude`, then
  `/login`, themselves.

## 4. Get the code

Ask where to put it, then:

```powershell
git clone https://github.com/joslat/Constellate.git
cd Constellate
```

Every command below runs from the root of the clone.

## 5. Run the way they chose

**Way 2, queries.** Fetch the pinned Relate 1.0.1 (it checks the SHA-256), then query a store:

```powershell
Set-Alias relate (pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1)
Get-Content -Raw demo/queries/01-stale-work.cypher | relate query -d demo/constellate-loop.rl --read-only --markdown
```

Always keep `--read-only`: Relate 1.0.1 rewrites a `.rl` file it opens without it. `demo/README.md` lists every query
and its expected output.

**Way 3, the user's own agent.** `pwsh demo/agent/New-McpConfig.ps1` writes `.relate/agent/constellate-loop.mcp.json`
(ignored by Git) with one read-only server: command = the Relate binary, args = `serve --database <store> --mcp stdio
--read-only`. Then, with the user's OK, add that server to their harness: Claude Code `claude mcp add-json
constellate-loop '<the server JSON>'` (default scope, which keeps it out of the repository); VS Code, a stdio server in
`.vscode/mcp.json` or the user's MCP settings; Codex, `[mcp_servers.constellate-loop]` with `command` and `args` in
`~/.codex/config.toml`. Then hand them `demo/agent/briefing.md` and a question from `demo/agent/questions.md`.
`-Store build` does the same for the store of this repository's own history.

**Way 4, the recorded run.** With nothing to build: the download for their system from
https://github.com/joslat/Constellate/releases/latest (Windows x64, Linux x64, macOS on Apple silicon or Intel); the
`START-HERE.txt` inside says how to open it. From the clone instead, first the check without a window (no model, no key):

```powershell
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
```

It fetches Relate, builds the app (the first build downloads packages and takes a few minutes) and prints about 920
lines of JSON. Do not read it all: check that the exit code is 0 and that the report holds `"RowCount": 24`,
`"Passed": true` and the sentence `The importer must save each row and its checkpoint together.` Then, with the user's
OK, open the window: the same command without `-Verify`. Closing the window stops it.

**Way 5, live (Windows).** First the dry run, which starts nothing:

```powershell
pwsh demo/live.ps1 -DryRun
```

It lists the tools it found and the commands a real launch runs, or says what is missing. Then ask which workspace:

- A new, empty one: `pwsh demo/live.ps1`. The launcher makes it under `%LOCALAPPDATA%\Constellate\workspaces\` and
  prints the line that reopens it.
- One of the user's: `pwsh demo/live.ps1 -Workspace C:\path\to\project`. It must be the top folder of a Git
  repository with at least one commit, in a plain local folder.

Say before you run it that it builds the app in Release, opens the window, and that sessions use the model Claude Code
is signed in with (Sonnet). The Bitdeer route instead: `pwsh demo/live.ps1 -BitdeerModel zai-org/GLM-5.3`, with the
key set by the user as above.

## 6. Configure

In the app, **⚙ Settings** in the left rail (Ctrl+,) holds every saved choice: the Overseer's permission in this
workspace and for every workspace, how long a session may idle or run, the detail level and motion, and the run log.
`docs/walkthrough/README.md`, part 4, lists each with its default and its environment variable. The app holds no key:
it starts Claude Code with the user's own sign-in.

## 7. Hand over

End with a short report:

- what you checked, what you installed (with the user's OK) and the commands you ran, each with its key output line;
- what was not done, and why;
- where to go next: `docs/walkthrough/README.md` (*Walk along with me*, a first session, memory at three levels, the
  Overseer), `docs/walkthrough/starchart.md` (what every mark on screen means) and `docs/walkthrough/interface.md`.

To remove it all later: delete the clone and `%LOCALAPPDATA%\Constellate\`, and `winget uninstall` the tools with the
same ids. `docs/setup-windows.md`, *Removing it*, lists every folder it writes.
