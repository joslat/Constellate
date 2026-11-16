# Lab: the checks behind the document

Folders 01 to 08 ran on Relate 1.0.0, Linux x64, on 12 November 2026, in a sandbox.
Folder 09 ran on Relate 1.0.1 on 15 November 2026, partly in that sandbox and partly in the Linux machine
that the Claude app runs on your PC.
Nothing was run on Windows or macOS. Timings are from those machines and are only indicative.

You need the `relate` 1.0.0 binary on your PATH (or set `RELATE=/path/to/relate`),
and for the C# projects the .NET 10 SDK plus Relate's C library (`relate_ffi`) on the library path.

| Folder | What it checks | Result |
| --- | --- | --- |
| `01-binding/` | Calls Relate's C library from C# through P/Invoke: open, connect, query, read values, read the plan | Worked on Linux x64 |
| `02-two-minds/` | Opens two directory stores in one process, overlays personal items into the workspace store as read-only, runs one statement across both | Worked; overlay of 2 items in 2.6 ms |
| `03-queries/seed.cypher`, `search.cypher` | Sample workspace graph; vector and full-text `SEARCH` followed by traversal in one statement | Worked |
| `03-queries/waitfor.cypher` | Derives `WAITS_ON` from claims and task dependencies, then finds a deadlock as a cycle | Two sessions in a loop found in about 2 ms |
| `03-queries/overseer.cypher`, `overseer2.cypher` | An intervention, the decision it rests on, and who made that decision | `Codex, Claude Code, D-7` in 0.32 ms |
| `03-queries/affected.cypher` | After a correction: who was given the old decision, and what they changed while holding it | 2 of 3 sample sessions named in 0.74 ms |
| `04-git-mind/reproduce.sh` | Six checks on a Markdown mind in Git; see below | All six reproduce |
| `04-git-mind/mindcheck.cypher` | The five graph checks to run after every merge | 4 problems found on the sample |
| `05-bolt/bolt_check.py` | Relate's Bolt server with the official Neo4j Python driver | Worked |
| `05-bolt/Program.cs` | The same with Neo4j.Driver for .NET | Not confirmed on 12 November: the sandbox had no IPv6 and driver 6.x could not open a socket. Confirmed on 15 November by `09-agentmemory-on-relate/BoltFromDotNet` |
| `09-agentmemory-on-relate/` | The Neo4j driver for .NET against `relate serve`; AgentMemory 2.3.1 from NuGet, unchanged, on Relate; the ledger's seed and its three queries | Driver: six of six checks with 5.28.4, 6.3.0 and 6.5.1. AgentMemory: 13 of 13 steps. The three queries return the expected rows. AgentMemory's coding service cannot start: Relate has one database |

## Running the queries

```bash
relate query < 03-queries/waitfor.cypher
relate query --param id=D-12 < 03-queries/affected.cypher
```

## `04-git-mind/reproduce.sh`

```bash
RELATE=/path/to/relate ./04-git-mind/reproduce.sh
```

It works in a throwaway folder and prints what to expect before each result:

1. Creates a Markdown mind with a decision, a fact and a full-text index.
2. Copies only the `.md` files, as a fresh clone would hold. Opening without the Markdown flag fails.
   With the flag, nodes and relationships are back, the index is not, and replaying one schema file restores search.
3. Edits a file while the store is closed (picked up at the next open), then while a server holds it open
   (the final checkpoint fails; with a pending write the next open fails until the edit is reverted; then nothing is lost).
4. Merges two branches that each add an active decision for the same question. Git reports no conflict.
   The five checks in `mindcheck.cypher` report four problems, running on a temporary copy so the repository is not touched.
5. Asks Git whether two branches would conflict, with `git merge-tree --write-tree`, without touching a working tree.
6. Shows that `PROFILE` runs the statement it measures and `EXPLAIN` does not.

Step 3 uses port 7477 on localhost for a few seconds.

## What these checks changed in the design

- The mind host never holds `.mind/` open: it opens, writes, checkpoints and closes.
- A fresh clone needs one first run that replays a schema file.
- `constellate check` runs the five queries on a copy after every merge, and can run as a GitHub Action.
- Query playback profiles reads only.

## 06-stores: three stores and the .relate folder

`reproduce.sh` reruns the three checks behind the Application tab's "Stores and folders" section.
It needs the `relate` binary and Git, and works in a throwaway folder.

```
RELATE_BIN=/path/to/relate bash 06-stores/reproduce.sh
```

1. A Markdown mind that also holds a `.gitattributes` file, a JSON file and a text file in a subfolder.
   The engine ignores all three. A `README.md` at the root of the mind comes back as a node with the label `Vault`.
2. A directory store created under `.relate/store`, in a folder whose own `.gitignore` holds `*`.
   The engine's files sit in `.cypherlite/` inside the store.
3. A linked Git worktree. `git rev-parse --git-common-dir` returns the home repository's `.git` folder,
   which is how the server finds the one working store that every worktree shares.

These checks decided three things: the working store lives in `.relate/` and ignores itself,
`.mind/` holds nothing but the mind, and one working store serves all worktrees of a repository.

## 07-style: colours and the mock-up

- `contrast.py` prints the WCAG contrast of every interface colour, agent hue and state colour on the four surfaces.
  The numbers in the Application tab's token table come from it.
- `mock.py` draws `night-chart.svg`, the true-colour mock-up shown in the Application tab.
  Render it with `rsvg-convert -w 2880 night-chart.svg -o night-chart.png`. It expects the Inter and JetBrains Mono fonts.
  The mock-up is a drawing of the design. It is not a screenshot of running code.

## 08-mockups: the application screens, the logo and the animation

The twenty-eight mock-ups in the Screens tab are drawn by eight Python files. Three more draw the pictures of the
repository's README.

| File | What it draws |
| --- | --- |
| `lib.py` | The colours, the marks and the frame of the first eighteen screens |
| `screens_a.py` | The five earlier Workspace now screens, numbers 03 to 07 |
| `screens_b.py` | The earlier Presence, Timeline and Memory screens, numbers 01, 02 and 08 to 13 |
| `screens_c.py` | The composer sheet and the kit, numbers 14 and 15 |
| `screens_d.py` | The workflow run on the canvas and on the timeline, and the session sheet, numbers 16 to 18 |
| `lib2.py` | The one-harness frame on top of `lib.py`: the scope bar with a budget gauge and hearts for each attached harness, and the marks for rules, sessions, files and checks |
| `screens_e.py` | Workspace now on the checkpoint story: waiting, impact, a fresh chat, worktrees, a second harness. Numbers 19 to 23 |
| `screens_f.py` | Timeline, Memory, Presence, the budget sheet and the hand-over sheet. Numbers 24 to 28 |
| `fig_tracks.py` | The figure in the build plan: eight tracks over four weeks, with the four gates |
| `brand.py` | New on 15 November. The logo, the fourteen marks of the visual language, and the how-it-works figure. It writes to `brand/` |
| `anim.py` | New. The loop as 19 frames of Workspace now, from the first assumption to the path back to your words. It writes `anim/loop-00.svg` to `loop-18.svg` |
| `make_gif.py` | New. Renders the 19 frames at 1440 px and joins them into `anim/constellate-loop.gif`: 24.9 seconds, no sound, one palette for all frames |

```
python3 screens_a.py && python3 screens_b.py && python3 screens_c.py && python3 screens_d.py
python3 screens_e.py && python3 screens_f.py && python3 fig_tracks.py
for f in out/*.svg; do rsvg-convert -w 2880 "$f" -o "${f%.svg}.png"; done

python3 brand.py && python3 anim.py && python3 make_gif.py
rsvg-convert -w 512 brand/logo.svg -o brand/logo.png
for f in marks how-it-works; do rsvg-convert -w 2880 "brand/$f.svg" -o "brand/$f.png"; done
```

The pictures in `docs/images` were made this way. The last frame of the animation is
`anim/loop-18.png`. A rebuilt GIF shows the same frames; its colour table can differ by a few levels from the
file in `docs/images`, which was joined before `make_gif.py` was written down.

Every frame of the animation, and the logo, are drawings of the design. None is a recording of running code.

The files in `docs/mockups` carry a number in front of the name that the scripts do not write, so that they sort in the
order they were drawn.

They need Pillow for measuring text, and the Inter and JetBrains Mono fonts. The font paths at the top of `lib.py` are
the ones on the Linux machine that drew them; change them to yours. To move the composer back to the foot of the window,
or to try another layout, change `frame()` and `composer()` in `lib.py`: every screen redraws from them.

## 09-agentmemory-on-relate: Relate directly, and AgentMemory on Relate

This folder has its own README with the commands, the output of each run, and the commands for Windows, which have
not been run. The write-up is `docs/design/using-relate.md`.

These checks decided three things: the ledger is written directly as Cypher over Bolt with the Neo4j driver for .NET,
AgentMemory runs unchanged on the same store as the memory layer, and AgentMemory's coding service stays out for now.
