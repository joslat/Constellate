# Constellate on a clean Windows 11 PC

This page takes you from a Windows 11 PC with nothing installed to the Constellate desktop app: first on a recorded
run, then live, with Claude Code writing the code. Every command is typed in PowerShell. Installing the tools takes a
few minutes, depending on your connection; the live run needs a model and a few minutes of your attention.

You need none of this for paths 1 to 3 of [Setup and run](../README.md#setup-and-run): the browser, the `relate`
command line and your own agent. On a Mac or Linux: [what runs there today](#on-a-mac-or-linux).

Rather have your agent do it? In the clone, ask Claude Code, GitHub Copilot or Codex to set up Constellate. The
repository's [setup skill](../.agents/skills/constellate-setup/SKILL.md) follows this page, and asks before it installs,
opens or runs anything: [Leave it to your agent](setup-with-your-agent.md).

```mermaid
flowchart LR
  subgraph download["From the download"]
    direction LR
    zip["Constellate-win-x64.zip"] --> exe["Constellate.exe<br/>the recorded run"] --> startlive["Start-Live.cmd<br/>live"]
  end
  subgraph source["From source"]
    direction LR
    clone["git clone"] --> s1["Step 1<br/>verify, no window"] --> s2["Step 2<br/>the recorded run"] --> s3["Step 3<br/>the live demo"] --> s4["Step 4<br/>your own project"]
  end
```

## Download and run

The download comes from the [release page](https://github.com/joslat/Constellate/releases/latest): v0.1.3, published on
11 December. To build from source instead, start at [What you need](#what-you-need). For Windows it is
`Constellate-win-x64.zip`: the app, self-contained, with the pinned Relate 1.0.1 binary and the recorded run. There is
nothing to build. The recorded run needs only the Microsoft Visual C++ runtime, if Windows lacks it
(`winget install --id Microsoft.VCRedist.2015+.x64 -e`).

1. Extract the whole zip into a plain local folder, for example `C:\Constellate`, not into OneDrive or another
   synced folder.
2. Double-click `Constellate.exe`. The build is not signed, so the first time Windows SmartScreen says *Windows
   protected your PC*: click **More info**, then **Run anyway**. The window opens on the recorded run at the moment
   the fix passes, the same window as [step 2](#step-2-open-the-app-on-the-recorded-run). No account, key or
   model. If it says that the store did not start, install the Visual C++ runtime.
3. To go live, install Claude Code, Git and the .NET 10 SDK from the table below (PowerShell 7 is not needed). Sign
   in to Claude Code (`claude`, then `/login`), and double-click `Start-Live.cmd`. It finds the three tools, says
   what is missing, and opens the app. The app asks for the workspace: a Git folder of yours, or a new, empty one.
   `Start-Live.cmd -DryRun` checks and prints the command without starting anything.

`START-HERE.txt` in the zip says the same, with a check that runs without a window and a query on the stores it
carries. The macOS and Linux downloads have their own.

## What you need

| Tool | Install | Check | Expected output |
|---|---|---|---|
| .NET SDK 10.0.4xx | `winget install --id Microsoft.DotNet.SDK.10 -e` | `dotnet --version`, run in the clone | `10.0.4` and two digits, for example `10.0.403` |
| PowerShell 7.4 or later | `winget install --id Microsoft.PowerShell -e` | `pwsh --version` | `PowerShell 7.` and the rest, at least `7.4.0`, for example `PowerShell 7.7.0` |
| Git | `winget install --id Git.Git -e` | `git --version` | `git version 2.` and the rest |
| Visual C++ v14 x64 runtime, which the Relate binary needs | `winget install --id Microsoft.VCRedist.2015+.x64 -e` | none needed; `demo/live.ps1` checks it | |
| Claude Code, for step 3 only | `winget install --id Anthropic.ClaudeCode -e` | `claude --version` | a version and `(Claude Code)`, for example `2.1.337 (Claude Code)` |

Open a new PowerShell 7 window (`pwsh`) after installing, so that the new commands are on `PATH`. The repository's
[`global.json`](../global.json) asks for SDK 10.0.400 or a later 10.0.4xx patch; `dotnet --version`, run inside the
clone, prints the SDK it chose or an error that names the missing one.

Claude Code installed another way works too. The app needs the native `claude.exe`, not a `.cmd` or `.ps1` wrapper.
`demo/live.ps1` finds it behind npm's wrapper, in `%USERPROFILE%\.local\bin`, or behind a link, and otherwise takes
`-ClaudeExecutable C:\path\to\claude.exe`.

## Get the code

```powershell
git clone https://github.com/joslat/Constellate.git
cd Constellate
```

Every command below runs from the root of the clone. A path with spaces works. Clone outside OneDrive and any other
synced folder, for example into `C:\src`: Windows marks those folders as links, and the app refuses to run from under
a link. On many Windows 11 PCs, `Documents` is in OneDrive.

## Step 1: verify the recorded run, without opening anything

```powershell
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
```

This fetches the pinned Relate 1.0.1 binary into `tools/relate/bin/` and checks its SHA-256, builds the app,
imports the 22 recorded observations of the 18 November Claude Code run into a fresh store, and prints a report.
No window opens and no model runs. The first two lines name the binary:

```text
Relate 1.0.1, win-x64, SHA256 08f3e1ba00737c4600b73605ad8fa576b5eee7706bb03dd33e05d9276836ae4a
C:\path\to\Constellate\tools\relate\bin\relate-windows-amd64.exe
```

The report that follows is JSON, about 920 lines. Near its end, `StaleHolders` lists the two sessions that
received the replaced rule, the Importer and the Proposer, with the Importer's check as `false`. Then come the
passing check and the path from it to the approved sentence:

```text
      "Passed": true,
      "FaultRow": 17,
      "Boundary": "before",
      "RowCount": 24,
      "Missing": [],
```

```text
      "SaidBy": "you",
      "Words": "The importer must save each row and its checkpoint together.",
```

The last line is `"UiInitialized": false`, and the command exits with 0 (`$LASTEXITCODE`).

## Step 2: open the app on the recorded run

```powershell
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Moment Passing
```

The same command without `-Verify` opens the window at the moment the fix passes. Close the window to stop.

<a href="images/app/replay-first-screen.png"><img src="images/app/replay-first-screen.png" alt="The app on the recorded run: four Claude Code sessions on one line, Importer, Control, Proposer and Fixer; above them the rule import.checkpoint, R1 replaced and R2 the recorded sentence; amber lines to the two sessions that received R1; below, the Importer's ImportBatch.cs failed with 23 rows and the Fixer's passed with 24; at the foot, 1 Proposal waits, 2 Rule changed and 3 Fix passes"></a>

*Step 2: the recorded run at the moment the fix passes.*

Four Claude Code sessions stand on one line, with the rule `import.checkpoint` above them: R1, replaced, and R2, the
recorded sentence. Amber lines mark the two sessions that received R1, and below each session is what it made: the
Importer's `ImportBatch.cs` failed with 23 rows, the Fixer's passed with 24.

<a href="images/app/timeline.png"><img align="right" width="420" src="images/app/timeline.png" alt="The Timeline view of the same recorded run: each session on its own row, deliveries, the Importer's failed check with 23 rows and the Fixer's passing one with 24 rows"></a>

The button **Passed · 24 rows · Trace this result to the recorded sentence** lights the path from the passing check
back to the sentence ([the path](images/app/replay-path.png)). The buttons **1 Proposal waits**, **2 Rule changed**
and **3 Fix passes** at the foot move the clock. **Timeline** in the left rail shows the same run in time (right).

A replay is read-only: nothing you click approves anything.

<br clear="right">

## Step 3: live, with one line

```powershell
pwsh demo/live.ps1
```

[`demo/live.ps1`](../demo/live.ps1) checks the tools above and stops with a sentence that says what to install if
one is missing. It then fetches the pinned Relate binary, builds the app in Release, makes a new, empty Git
workspace under `%LOCALAPPDATA%\Constellate\workspaces\` and starts the app in live mode on it. It prints the
workspace's path and the line that reopens it later (`pwsh demo/live.ps1 -Workspace C:\path\to\workspace`). The
checkpoint demo runs once per workspace, so each launch without `-Workspace` gets a new one. To see what it would
run without starting anything:

```powershell
pwsh demo/live.ps1 -DryRun
```

It prints what it found and the commands a real launch runs: `git init` for the new workspace, then the `dotnet`
build and run.

| Switch | What it does |
|---|---|
| `-Workspace` | Names an existing Git folder |
| `-NoBuild` | Skips the build. It needs an earlier build by `demo/live.ps1`; step 1 builds into `.relate/replay-build`, which does not count |
| `-ClaudeExecutable` | Names `claude.exe` |
| `-LiveRoot` | Moves the run folders |
| `-VerifyStartup` | Starts the store and the mind host without a window or a model, prints a report and closes them |

Live mode needs a model. Choose one of the two routes from the README:

| Route | Provider and model | What to do |
|---|---|---|
| Your own Claude Code | Anthropic, Claude Sonnet. The app starts each checkpoint session with `--model sonnet` and without your Claude Code settings, so the model you chose there is not used | Sign in once: run `claude`, then `/login`. Then `pwsh demo/live.ps1`. The app starts that command line and holds no key of its own. The launcher does not check the sign-in |
| Bitdeer | Bitdeer, model `zai-org/GLM-5.3`, driven through the Claude Code command line | In the same window: `$env:BITDEER_API_KEY = Read-Host 'Bitdeer API key' -MaskInput`, then `pwsh demo/live.ps1 -BitdeerModel zai-org/GLM-5.3` |

A key typed into a command line is saved in your PowerShell history; `Read-Host` keeps it out. The launcher never
prints it, and the app passes it only to the Claude Code processes it starts ([`.env.example`](../.env.example) names
the same variable). On the Bitdeer route the launcher always turns on the app's client limits: each session runs with
`--max-budget-usd 0.25`, by Claude Code's own cost estimate, and `--max-turns 8`, with caps on output and context
tokens. The signed-in route runs without these caps, on the account Claude Code is signed in with.

In the app, in order, with the labels it shows today:

1. The window opens on **Workspace**. In the card **Checkpoint demo**, click **Start checkpoint task**. Two
   Claude Code sessions, the Importer and the Control, each write one file. Wait until they finish.
2. Click **Review immutable files**, under **What next** or under **CHECKPOINT TASK** in the right-hand
   **Inspector**. Inspector shows `ImportBatch.cs` and `SummaryExport.cs`. Click **Run local recovery check**. It
   compiles the two files on this PC, stops the importer before it writes row 17 and resumes it. No model runs in
   this step. The check fails with 23 rows; row 17 is missing.
3. <a href="walkthrough/images/starchart/workspace-proposal-waits.png"><img align="right" width="400" src="walkthrough/images/starchart/workspace-proposal-waits.png" alt="The Workspace canvas while a proposal waits: R1 dashed, R2 a dashed amber proposal with a line to the Proposer, which stands large in an amber ring; the Importer's failed check below"></a>
   Click **Ask for a rule proposal**. A third session receives the rule and the failed check and proposes a new
   revision. When the banner at the foot of the centre appears, click **Inspect pending input**, or **Review and
   answer the proposal** under **What next**. Read the proposal in Inspector.
4. At the foot of the right panel, under **COMPOSER · RULE APPROVAL**, type your rule in the box that says
   *Your sentence becomes the rule, word for word*, and click **Approve rule**. Your sentence becomes the rule as
   you typed it. Only this button approves; no agent can.
5. Click **Continue with the approved rule**. A fourth session starts with the task id only, receives your rule and
   rewrites the importer. Then click **Review corrected files** and **Run local recovery check** again. The check
   passes with 24 rows.
6. <a href="walkthrough/images/starchart/workspace-path.png"><img align="right" width="400" src="walkthrough/images/starchart/workspace-path.png" alt="The path lit in white from the Fixer's passing check through its ImportBatch.cs, the Fixer and its delivery to R2 and the sentence; R1 replaced on the left, with amber lines to the two sessions that received it"></a>
   Click **Passed · 24 rows · Trace this result to your sentence** above **Essential**. The path runs from the
   passing check through the file, the session and the rule to your sentence.

<br clear="right">

The two pictures on the right are the recorded run replayed in the app on 5 December, at item 3 and at item 6. A live
run draws the same story around your own sentence.

## Step 4: live, on your own project

The checkpoint demo is a fixed story. To use Constellate on your own work, give the launcher a Git folder of yours:

```powershell
New-Item -ItemType Directory C:\src\my-project
git -C C:\src\my-project init
"# My project" | Set-Content C:\src\my-project\README.md
git -C C:\src\my-project add README.md
git -C C:\src\my-project commit -m "First commit"
pwsh demo/live.ps1 -Workspace C:\src\my-project
```

The folder must be the top folder of a Git repository, in a plain local folder, not under OneDrive or a link. The
workspaces verified below each had one commit. The launcher does the same checks and build as in step 3 and opens
the app on that folder. Its ledger goes into `C:\src\my-project\.relate\` and the items you approve into
`C:\src\my-project\.mind\`.

<a href="walkthrough/images/interface/start-a-session.png"><img align="right" width="420" src="walkthrough/images/interface/start-a-session.png" alt="The form Start a session over the Timeline view: New task, the model Sonnet, Keep this chat ticked, and a task brief"></a>

In the app, **Start session…** on the Workspace or Timeline view opens the form **Start a session** (right, in a live
run on 8 December). Write the task brief, choose Sonnet or Haiku, and click **Start Claude Code**. Say in the chat how
you like to work. The session proposes it as an item, and you approve it in the composer.

[Walk along with me](walkthrough/README.md) goes through this from part 5 on: the session, what to tell Claude,
approving, the memory at each level, the Overseer and Settings, replay, and a second project that receives your
personal items.

<br clear="right">

### Running tests

The sessions Constellate starts read, write and edit files in the workspace and use Constellate's four tools. Since
8 December they can also run the project's tests, and nothing else, through Claude Code's Bash tool. A session started
with **Review shared rules only** gets no shell.

| Allowed | Refused, without asking |
|---|---|
| `npm test`, `node --test`, `dotnet test`, `pytest`, `python -m pytest`, `python3 -m pytest`, `python -m unittest`, `python3 -m unittest`, alone | Every other command |
| The same, followed by plain file or folder names inside the project, such as `node --test test/sum.test.js` | A test command joined to anything: `npm test && ls`, `npm test \| tail`, `npm test > out.txt` |
| A name is letters, digits and `_ . / -`; it may not start with `-` or `/` and may not contain `..` | Any option: `--import`, `--require`, `-e`, `--test-reporter-destination`, `pytest -q`, `dotnet test --filter` |
| | Quotes, variables, wildcards, and paths outside the project |

A hook the app gives each session refuses all of these. If the hook stops answering during a session (it crashes, its
file is gone, or it takes over 15 seconds), Claude Code's own rules still refuse any option, `..`, a redirection to a
file or `$(…)`, the readers and shells they name (`ls`, `cat`, `grep`, `git log` and others) alone or joined to a test
command, and any path into `.mind`, `.relate` or `.git`. They do not refuse everything the hook does: a test command
joined to a command Claude Code counts as read-only, or given a path outside the project, then runs.

Before it offers a session Bash, the app tries the hook once on a command it must refuse and one it must admit. If
either answer is wrong, the session starts without Bash, and its chat says: *Running tests is off for this session:
the test-command guard did not start.*

The session reports the counts in its reply. The app records a tool call named Bash, not its command or its output,
so a test result is not drawn as a check.

The guard limits the command line. It catches mistakes; it is not a boundary for a session that means to get round it:

- Test code can do whatever you can: read, change and delete your files inside the project and outside it (`.mind`,
  `.relate`, `.git` and `CLAUDE.md` included, which the session's own file tools may not touch), start other
  programs, use the network. There is no sandbox on Windows.
- The session writes the files that decide what a test command runs: the `test` script in `package.json`, a
  `conftest.py` or `pytest.ini`, a project file. So `npm test` can run any command, and a test can stop the hook for
  the rest of the session. A test file a session leaves behind runs on the next `npm test`.
- What tests change is not recorded. Only the session's own Write and Edit calls become file versions.
- The credentials can be found. The session's mind-host token and the path of its private launch folder are kept out
  of Claude Code's environment; the Constellate bridge gets both by name from that folder's `mcp.json`. Claude Code
  removes the credentials it holds (on the Bitdeer route, `ANTHROPIC_AUTH_TOKEN`) from every program it starts. Yet a
  test can find the folder from the command line of the Claude Code process that started it, read that process's
  memory, or read Claude Code's own sign-in file. The token works only while that session runs, and only for its four
  tools, none of which approves a rule.
- Each refusal by the hook shows the session the path of its private launch folder, because Claude Code prints the
  hook's command line with it.

## If something goes wrong

These are the problems seen while writing this page, or that the code shows.

| What you see | What it means and what to do |
|---|---|
| `...live.ps1 cannot be loaded because running scripts is disabled on this system`, or `live.ps1: PowerShell 7.4 or later is needed; this is 5.1...` | You ran the script in Windows PowerShell, which on a new PC refuses all scripts. Install PowerShell 7 and use `pwsh`, not `powershell` |
| `live.ps1: This clone is under ..., which is a link or a synced folder such as OneDrive` | Clone the repository again into a plain local folder, for example `C:\src`, and run it from there |
| `live.ps1: .NET SDK 10 is needed and the dotnet command was not found` | Install the SDK and open a new window. If `dotnet` is found but the SDK is older, the message lists the installed SDKs |
| `live.ps1: The Claude Code command line (claude) was not found` | Install Claude Code and open a new window, or pass `-ClaudeExecutable C:\path\to\claude.exe` |
| `live.ps1: The app needs the native claude.exe, not the wrapper ...claude.cmd` | Pass the `claude.exe` itself. For an npm install it is in `node_modules\@anthropic-ai\claude-code\bin\` beside the wrapper |
| `live.ps1: -BitdeerModel needs your Bitdeer key in BITDEER_API_KEY` | Set the key in the same window, as in the table above, or leave out `-BitdeerModel` |
| `live.ps1: The value of BITDEER_API_KEY is not one the app accepts` | The app takes a key of 16 to 8192 characters with no spaces or control characters. Set it again with `Read-Host`, as in the table above |
| `live.ps1: The app accepts Bitdeer models named zai-org/GLM- and a version...` | The app accepts only that model family on the Bitdeer route, with a version of letters, digits, `.`, `_` or `-` |
| `live.ps1: The workspace must be the top folder of a Git repository` | Pass the folder that holds `.git`, or leave out `-Workspace` and the launcher makes a new one |
| `live.ps1: ... is reached through a link at ...`, or `The workspace is under ...` | The app refuses a workspace, `dotnet.exe` or `claude.exe` under a symbolic link, a junction or a synced folder such as OneDrive. Use a plain local folder |
| `live.ps1: The app has not been built in Release here yet` | You passed `-NoBuild` before `demo/live.ps1` had built the app. Run it once without `-NoBuild` |
| `Startup arguments unavailable: Set a valid BITDEER_API_KEY in the launching process and check --claude-bitdeer-model.` | From the app: the key or the model name broke the rules above. `demo/live.ps1` checks the same rules first |
| **Saved run; generation unavailable; history preserved.** in Inspector | The checkpoint demo runs once per workspace. The finished run stays readable. For a new run, start `pwsh demo/live.ps1` again without `-Workspace` |
| A second window on the same workspace does not start | Each workspace has one writer. Close the first window |
| *Running tests is off for this session: the test-command guard did not start.* beside **Start session…** or in the session's chat | The hook that checks each test command did not answer as it must within 15 seconds when the app tried it, so the session started without a shell: it still works with Read, Write and Edit and its four tools, but cannot run tests. Close the app, start it again, then start a new session. In the run log (`%LOCALAPPDATA%\Constellate\logs`), that session's `session/ended` line shows `testsOff` as true; the log does not say why the hook did not answer |

## Removing it

Constellate installs nothing system-wide. It writes only in these places:

| Folder | What |
|---|---|
| The clone | `tools/relate/bin/` (the Relate binary), `bin/` and `obj/` folders of the build, and `.relate/` (the replays' stores and build). Deleting the clone removes them all |
| `%LOCALAPPDATA%\Constellate\workspaces\` | One folder for each launch without `-Workspace`. Its `workspace` folder holds the live ledger and the workspace's identity in `.relate/`, and the rules you approve, as files, in `.mind/` |
| `.relate/` and `.mind/` in a folder given with `-Workspace` | The same, in that folder. If it is this clone, the approved rules show as changes to the clone's `.mind/` |
| `%LOCALAPPDATA%\Constellate\live\` | The private folders of each live run, or the folder you gave with `-LiveRoot` |
| `%USERPROFILE%\.nuget\packages\` | .NET packages downloaded by the build, shared with other .NET projects |

Claude Code keeps its own session files under your profile, as it does when you run it yourself. To remove the
tools, use `winget uninstall` with the same ids.

## On a Mac or Linux

Live mode is tested on Windows and, since 11 December 2026, on a Mac; not yet on Linux. What
runs elsewhere today:

- **Paths 1 to 3** of [Setup and run](../README.md#setup-and-run). The explorer runs in any browser. The `relate`
  lines run in bash or zsh; `pwsh tools/relate/Get-Relate.ps1` fetches the pinned Relate 1.0.1 for macOS on either
  chip and for Linux. The README's bash lines passed on GitHub's macOS runner on 7 December. Path 3's script was run
  on Windows only; the one `relate serve` command needs no script.
- **[Step 1](#step-1-verify-the-recorded-run-without-opening-anything)**, the recorded run verified without a window,
  passed on GitHub's macOS and Linux runners on 5 and 7 December. It needs PowerShell 7.4 or later and the .NET SDK
  10.0.4xx; Linux x64 also needs glibc 2.39 or newer and ICU
  ([host requirements](reviews/2026-12-03-relate-binary-host-requirements.md)).
- **The app's window** opened on GitHub's macOS and Linux runners on 9 December, replaying the recorded run
  ([macOS](images/app/window-macos-2026-12-09.png), [Linux](images/app/window-linux-2026-12-09.png)); the Mac bundle,
  for both chips, opened its window there when launched as Finder launches it. On 10 December the macOS download also
  opened on a real Mac, a rented Mac mini with macOS 27. The macOS
  and Linux downloads are on the release page, each with its own `START-HERE.txt`; the macOS ones are signed ad hoc and
  not notarised, so in the extracted folder run `xattr -dr com.apple.quarantine .` then `open Constellate.app`. Few
  people have opened them on their own computer yet: [the testing guide](beta-testing.md) says what to try, and the
  [report form](https://github.com/joslat/Constellate/issues/new?template=tried-it.yml) takes the run log
  (`~/Library/Logs/Constellate` on a Mac, `~/.local/state/constellate/logs` on Linux) if you can.
- **Live mode** ran on that rented Mac on 11 December with the v0.1.2 download and real Claude Code sessions: a new
  workspace, the Overseer keeping a session going, a rule approved and followed by the next session, and a chat resumed
  after a restart ([what ran](reviews/2026-12-11-mac-live-findings.md)). Start it with `./constellate --live` in the
  download's folder. Sign Claude Code in from the Mac's own Terminal first ([the testing guide](beta-testing.md#6-live-mode-optional) says why). Not yet on Linux.

## What was verified

All on one PC: Windows 11 Pro 10.0.26200 x64, .NET SDK 10.0.403, PowerShell 7.7.0, Git 2.56.0 and Claude Code
2.1.337 installed through npm, with the tools already installed and the .NET packages already downloaded.

| Date | What ran | Result |
|---|---|---|
| 6 December | Step 1 | Exit 0 in 24 seconds, with the build output of an earlier run present, and the lines shown above |
| 6 December | The app's Release build into an empty folder | 36 seconds, no errors |
| 6 December | `pwsh demo/live.ps1 -DryRun`, then each of its failure messages once: Windows PowerShell 5.1, no `dotnet`, no `claude`, the npm wrapper, a missing `claude.exe`, Bitdeer without a key, a Bitdeer key of 14 characters and one with a space, a wrong Bitdeer model, `zai-org/GLM-` alone, a missing workspace, a folder without Git, a clone reached through a junction, and `-NoBuild` before a build | Found every tool and printed the commands; each failure as in the table above. A workspace path with a space passed, and Windows PowerShell 5.1 under the `Restricted` policy refused the script |
| 6 December | `winget show` for every id in the table | All found; none installed by this check |
| 6 December | `pwsh demo/live.ps1 -VerifyStartup`, on a workspace it made itself and on one passed with `-Workspace` | Exit 0: the store and the mind host started, the report said `ModelExecuted: false`, and nothing was left running |
| 6 December | The app's window in live mode, opened through the launcher | Opened on its "Checkpoint demo" card; nothing was pressed in it |
| 6 December | The signed-in Claude Code route, end to end through this launcher, a script pressing the app's buttons | Ran end to end ([log](reviews/2026-12-06-live-take.md)) |
| 8 December, from 05:20 | A new clone from GitHub into `C:\src\Constellate`, `pwsh tools/relate/Get-Relate.ps1`, a workspace made as in step 4 (one commit holding the walkthrough's `RELATE-WASM.md`), and `pwsh demo/live.ps1 -Workspace C:\src\what-can-i-cook` | The app opened in about a minute. Real Claude Code sessions, started from **Start session…**, built the page with their own tests, and a second workspace made the same way received the personal items kept in the first. A script pressed the app's buttons, typing the owner's words; the [review](reviews/2026-12-08-rehearsal-merged-build.md) lists what worked and the thirteen problems found |
| 8 December | A zip built by [`tools/release/New-Bundle.ps1`](../tools/release/New-Bundle.ps1) from a clean checkout, extracted into an empty folder | Its recorded-run check, live startup check and dry run passed, without a window and without a model. The window was not opened from it |

Not yet verified:

- Step 2's command was not run while this page was checked. Its picture is the app replaying the same recording on
  5 December.
- The signed-in Claude Code route with a person at the keyboard; see
  [What works today, and what comes next](../README.md#what-works-today-and-what-comes-next).
- A truly clean PC, with nothing installed and no .NET packages downloaded. The first build there also downloads
  those packages, which was not timed.
- A clone inside OneDrive. The launcher's check was run through a junction, which Windows marks the same way.
- Live mode on macOS and Linux. The app's window has opened there, on GitHub's runners, replaying the recorded run.
