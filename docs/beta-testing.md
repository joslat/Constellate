# Help test Constellate on a Mac or Linux

Constellate runs live on Windows and on a Mac. The Mac and Linux downloads were built and checked on GitHub's machines,
and on 10 and 11 December the Mac download ran on a rented Mac mini with macOS 27, live with real Claude Code sessions
([what ran](reviews/2026-12-11-mac-live-findings.md)). But few people have opened the downloads on their own
computer yet. Twenty
minutes of your time tells me what works, and "it worked" is as useful a report as "it broke". Thank you.

You need a Mac with macOS 14 or newer (Apple silicon or Intel), or Linux x64 with glibc 2.39 or newer, ICU and
Fontconfig (Ubuntu 24.04 or later, for example). Steps 1 to 4 need no account, no key and no model.

## 1. Download

From the [release page](https://github.com/joslat/Constellate/releases/latest), the file for your machine:

| Your machine | The file |
|---|---|
| Mac with Apple silicon (M1 or later) | `Constellate-osx-arm64.zip` |
| Mac with an Intel chip | `Constellate-osx-x64.zip` |
| Linux x64 | `Constellate-linux-x64.tar.gz` |

`SHA256SUMS.txt` beside them holds each file's checksum.

Safari unzips a download by itself and deletes the zip, so there is nothing left to check. To check the file,
download it in Terminal instead and check it before you unzip it (for an Intel Mac, use `osx-x64`):

```bash
curl -LO https://github.com/joslat/Constellate/releases/latest/download/Constellate-osx-arm64.zip
curl -LO https://github.com/joslat/Constellate/releases/latest/download/SHA256SUMS.txt
grep Constellate-osx-arm64.zip SHA256SUMS.txt | shasum -a 256 -c
```

It should print `Constellate-osx-arm64.zip: OK`. Or, in Safari's settings, under General, turn off
**Open "safe" files after downloading** before you download.

## 2. Open it

**On a Mac.** Unzip the download if Safari has not done it already. The app is signed ad hoc and not notarised by
Apple, so macOS blocks a plain double-click the first time. In Terminal, type `cd` and a space, drag the unzipped
folder onto the window, press Return, then:

```bash
xattr -dr com.apple.quarantine .
open Constellate.app
```

macOS may ask once if Terminal can open files in your Downloads folder: allow it. This way needs no password.

Without Terminal, on macOS 15 and later:

1. Double-click **Constellate.app** and click **Done** on the warning.
2. Open **System Settings > Privacy & Security** and click **Open Anyway**.
3. Click **Open Anyway** again in the next dialog.
4. Enter an administrator's password.

On 10 December this way was followed up to the password, not further.

**On Linux:**

```bash
tar -xzf Constellate-linux-x64.tar.gz
cd Constellate-linux-x64
./constellate
```

## 3. Look

The window opens on a recorded run: four Claude Code sessions, a rule that changed, a check that failed with 23 rows
and one that passed with 24. Try these three things, and note what you see:

1. Press **Passed · 24 rows · Trace this result to the recorded sentence**. A path should light from the check back to
   the sentence a person approved.
2. Open **Memory** in the left rail, then the layouts **List**, **Graph** and **Mixed**.
3. In Memory, choose the scope **Git history**. It opens the stores inside the app, read-only.

A screenshot of anything that looks wrong helps a lot.

## 4. The check without a window

In the same folder, in a terminal:

```bash
./constellate --verify
```

It prints a JSON report. It should end with `"UiInitialized": false` and hold 22 recorded events, a check that passed
with 24 rows, and the approved sentence. Copy all of it.

## 5. The logs

**The run log**, one file per run, named `constellate-<date>-<number>.jsonl`. Send the newest:

| System | Where | To open the folder |
|---|---|---|
| Mac | `~/Library/Logs/Constellate` | `open ~/Library/Logs/Constellate` |
| Linux | `~/.local/state/constellate/logs` | `xdg-open ~/.local/state/constellate/logs` |

It holds what started, which Relate the app found, what failed and why. It never holds keys, tokens, passwords,
prompts, chat text or file contents, and your home folder shows as `~`. Open it first if you like: one JSON line per
event.

**If the app crashed on a Mac**, also the crash report: in `~/Library/Logs/DiagnosticReports`, the newest file whose
name starts with `Constellate` or `relate`. And, if it would not open at all, the system's log for the last twenty
minutes:

```bash
log show --last 20m --style syslog --predicate 'process CONTAINS "Constellate" OR process CONTAINS "relate"' > constellate-system-log.txt
```

A crash report and the system log can name your Mac's user and other programs. Read them before you send them.

## 6. Live mode (optional)

Only if you use Claude Code. Live mode has run on one Mac so far, end to end with real Claude Code sessions, so how far it gets on yours is the news. It needs
Claude Code signed in, Git and the .NET 10 SDK.

On a Mac, sign Claude Code in from the Mac's own Terminal (`claude`, then `/login`), and start live mode there too.
Claude Code keeps the sign-in in your login Keychain, so over SSH it shows as signed out. Git comes with Apple's
Command Line Tools: if Git is missing, run `xcode-select --install`. In the folder:

```bash
./constellate --live
```

It checks Git, .NET and that Claude Code is signed in, and says what is missing. Or it opens the app and asks for a
workspace: a Git folder of yours, or a new, empty one. The sessions use the account Claude Code is signed in with.

## 7. Send it

- **The report form:** [I tried a download](https://github.com/joslat/Constellate/issues/new?template=tried-it.yml).
  It asks which download, how far it got, the check's output, and takes the log files as attachments.
- **Or message me on LinkedIn:** [Jose Luis Latorre Millas](https://www.linkedin.com/in/joslat/). Tell me what you
  tried and what happened, and I'll ask for the logs if I need them.

Thank you for your time. Every report is read.
