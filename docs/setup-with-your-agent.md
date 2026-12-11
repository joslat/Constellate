# Leave it to your agent

You use a coding agent every day. Let it set up Constellate for you. The repository carries a setup skill,
[`constellate-setup`](../.agents/skills/constellate-setup/SKILL.md), that Claude Code, GitHub Copilot and Codex read
on their own. Your agent checks what this PC has, tells you what is missing, installs it once you say yes, and runs
the way in you choose. You answer a few questions. It never touches a password or a key.

```mermaid
flowchart LR
  you["You: set up Constellate"] --> find["Your agent finds the skill"]
  find --> check["Checks the tools<br/>(no need to ask)"]
  check --> gap{"Anything missing?"}
  gap -- yes --> install["Asks, then installs<br/>with winget"]
  gap -- no --> way["Recommends a way in"]
  install --> way
  way --> run["Asks, then runs it"]
  run --> report["Reports what ran,<br/>and what did not"]
```

## Three steps

**1. Get the code.** Clone into a plain local folder, for example `C:\src`, not under OneDrive:

```powershell
git clone https://github.com/joslat/Constellate.git
cd Constellate
```

**2. Open your agent in the clone and call the skill.**

| Your agent | Type | It finds the skill in |
|---|---|---|
| Claude Code | `/constellate-setup` | `.claude/skills/` |
| GitHub Copilot, in VS Code or the Copilot CLI | `/constellate-setup` | `.github/skills/` |
| Codex | `$constellate-setup` | `.agents/skills/` |

Or just say *set up Constellate*. All three find it from a plain request too. The three files are identical, and
[`Test-Submission.ps1`](../tools/submission/Test-Submission.ps1) fails if they drift apart.

**3. Answer its questions.** It asks what you want to see, then recommends the simplest of the five ways in that shows
it. The browser explorer needs nothing at all, and the last way runs the app live on your own project with your Claude
Code. Before it installs a tool, opens a window or starts a live run, it asks you.

No clone yet? Paste this into any of the three agents, from any folder:

> Clone https://github.com/joslat/Constellate.git into a folder I choose, then follow
> .agents/skills/constellate-setup/SKILL.md.

## What it does on its own, and what it asks

| Without asking | Only after you say yes | Never |
|---|---|---|
| Checks `pwsh`, `git`, `dotnet`, the Visual C++ runtime and `claude` | Installs a missing tool, with the `winget` id from the [Windows guide](setup-windows.md#what-you-need) | Types, reads or asks for a password, sign-in code or key. You run `claude`, then `/login`, yourself |
| Finds out where it is: the clone, the system and chip, a synced folder | Opens the app's window | Changes a file Git tracks |
| Reads `git status` | Writes a file outside the clone, such as your agent's MCP settings | Works round a check that was refused. It reports it as *not checked* and gives you the command to run |
| | Starts a live run, which uses the model Claude Code is signed in with | Invents its own switches or scripts. It uses the repository's commands |

It ends with a short report: what it checked, what it installed and ran, each with its key output line, what it did
not do and why, and where to go next.

## What it looked like

On 9 December 2026, in a fresh clone, Claude Code was given `/constellate-setup` and *check only: install nothing,
open nothing, change nothing*. It answered in 72 seconds. Part of its answer, word for word, with two rows of the table
left out:

> This PC has every prerequisite for all five ways in. I installed nothing, opened nothing, started no run and changed
> no file, and `git status` is still clean.
>
> | Tool | Found | Needed | Status |
> |---|---|---|---|
> | PowerShell 7 | `PowerShell 7.7.0` | 7.4 or later | OK |
> | Git | `git version 2.56.0.windows.4` | 2.x | OK |
> | .NET SDK (in the clone) | `10.0.403` (10.0.400 is also installed) | 10.0.4xx | OK |
> | Claude Code (way 5 only) | `2.1.337 (Claude Code)` | a version | OK |
> | Claude Code signed in | not checked; no command checks this | way 5 only | Please confirm |
>
> **The app:** way 4, starting with the check that opens no window. I'd start here: it fetches Relate, builds the app
> and runs the recorded loop, with no model, no key and no window.

GitHub Copilot and Codex found the skill too, by its name and from a plain request. Where Copilot's permissions
refused a check, it reported the check as not checked, not as missing, and did not look for a way round it.

## Keep it for every project

The skill works from any folder: outside a clone, it offers to clone first. To have it everywhere, copy the folder
into your personal skills folder:

```powershell
Copy-Item -Recurse .agents/skills/constellate-setup "$HOME/.claude/skills/"    # Claude Code
Copy-Item -Recurse .agents/skills/constellate-setup "$HOME/.copilot/skills/"   # GitHub Copilot
Copy-Item -Recurse .agents/skills/constellate-setup "$HOME/.agents/skills/"    # Codex
```

A personal copy does not update itself. Copy it again after you pull.

## Where it stands

- **Checked:** on 9 December 2026, in all three agents on Windows, check-only. Each found the skill by its name and
  by a plain request, reported the tools and installed nothing. The full run through an agent (fetch Relate, build,
  verify the recorded run) was not done. The commands it runs are the ones in [Setup and run](../README.md#setup-and-run),
  and those are checked.
- **Systems:** the app's window and live mode are tested on Windows, and since 11 December live mode on one Mac. On a Mac or
  Linux the skill offers the browser, the `relate` command line, your own agent and the check without a window, and
  says why. On a Mac it points to the testing guide for live mode.
- **Sandboxes:** an agent's sandbox can hide a tool that is installed. In one Codex run, PowerShell and Claude Code
  were not on the sandbox's path. The skill now asks you to run that check in your own terminal before it suggests
  an install.

Rather do it by hand? [Constellate on a clean Windows 11 PC](setup-windows.md) has every step, and the skill follows
it. Then [Walk along with me](walkthrough/README.md) goes from the first session to the Overseer at work.
