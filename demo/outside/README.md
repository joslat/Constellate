# Outside stores: the same questions, asked of other people's repositories

These three Relate stores ask Constellate's two questions of public repositories that keep instructions for
coding agents in Git (`AGENTS.md`, `CLAUDE.md`, `.github/copilot-instructions.md` and the like):

- What is still as it was when a rule said something else?
- Where does this file's rule come from?

Each store is derived from Git by `tools/buildgraph/Build-OutsideGraph.ps1`. It is not a workspace ledger: it
records no session, agent or person, and nothing in it was typed into Constellate's composer. A commit "made under"
a rule means that the rule's words were in the instruction files of the commit's first parent, not that anyone
read them or followed them.

## Where each store came from

All three were cloned on 5 December 2026 as bare clones, read with `git log`, `git ls-tree` and `git cat-file`
only, and never checked out, built or run.

| Store | Repository | Built from | Commit date (UTC) | Licence | Scope |
| --- | --- | --- | --- | --- | --- |
| `relate.rl` | [relatedb/relate](https://github.com/relatedb/relate) | `bd56080d070f730d76c90dc3d85ba3daef1478b1` | 2026-12-05 11:53 | Apache-2.0 | Every commit reachable from `bd56080` (1163 commits) |
| `goose.rl` | [block/goose](https://github.com/block/goose) | `fa09753f35bfbfc42686c79b2f7e59268ceb9e56` | 2026-12-04 15:59 | Apache-2.0 | Commits made on or after 2025-09-01: 4021 of the 6175 commits reachable from `fa09753`, plus 1 earlier commit that first carried a state of the instruction files and 140 earlier commits that last changed a file in the tree |
| `browser-use.rl` | [browser-use/browser-use](https://github.com/browser-use/browser-use) | `f109c3840bbbc707277928d5ffc0b3d3626f261b` | 2026-12-02 08:06 | MIT | Commits made on or after 2025-09-01: 5168 of the 11126 commits reachable from `f109c38`, plus 7 earlier commits that first carried a state of the instruction files and 12 earlier commits that last changed a file in the tree |

The scope text is the store's own: `MATCH (g:BuildGraph) RETURN g.scope`. goose and browser-use do not fit whole
under the limit of 20,000 entries (the importer refused both whole histories: goose would hold 23,071 entries and
browser-use 36,668), so they hold the commits since 1 September 2025 (goose's first `AGENTS.md`
came on 5 September 2025) and the earlier commits the graph needs. Every number quoted below from those two stores
is within that scope. The text of each instruction file is the repository's, under its licence; see the
repository's `LICENSE` file for its copyright notice.

## What each store holds

Counted with `MATCH (n) RETURN labels(n)[0], count(*)` and `MATCH ()-[r]->() RETURN type(r), count(*)` on each
store. `tools/buildgraph/Test-OutsideGraph.ps1` reads this table and checks every cell against the stores.

| Entry | relate | goose | browser-use |
| --- | ---: | ---: | ---: |
| BuildGraph | 1 | 1 | 1 |
| Commit | 1,163 | 4,162 | 5,187 |
| File | 5,146 | 2,638 | 148 |
| Brief | 38 | 42 | 26 |
| Decision | 22 | 36 | 132 |
| Revision | 67 | 83 | 199 |
| PARENT | 1,162 | 4,033 | 6,911 |
| LAST_CHANGED_BY | 5,146 | 2,638 | 148 |
| MADE_UNDER | 1,162 | 3,983 | 5,179 |
| FIRST_SEEN_IN | 38 | 42 | 26 |
| INTRODUCED_BY | 67 | 83 | 199 |
| SUPERSEDES | 45 | 47 | 67 |
| HEAD | 20 | 31 | 8 |
| INCLUDES | 778 | 1,093 | 1,475 |
| **Nodes** | **6,437** | **6,962** | **5,693** |
| **Relationships** | **8,418** | **11,950** | **14,013** |
| **Entries** | **14,855** | **18,912** | **19,706** |

| Store | Bytes | Build time | Rules with more than one revision |
| --- | ---: | ---: | --- |
| `relate.rl` | 491,520 | 8.8 s | most: "Merge bar and review-loop bounds", 8 revisions |
| `goose.rl` | 737,280 | 10.9 s | most: "Structure", 8 revisions |
| `browser-use.rl` | 753,664 | 10.1 s | most: "Architecture", 5 revisions in each of `AGENTS.md` and `CLAUDE.md` |

Build times are wall-clock for one run of the importer on the owner's Windows machine with the pinned Relate
1.0.1. All three stores also open, read-only, with Relate 1.5.0 and give the same node and relationship totals.

## Schema: how it differs from the build store

The labels and relationships follow `demo/constellate-build.rl` (see `tools/buildgraph/README.md`), with these
differences:

- **Rules are found mechanically, with no manifest.** The instruction files are `AGENTS.md`, `CLAUDE.md`,
  `GEMINI.md`, `.cursorrules` and `.github/copilot-instructions.md`, at those exact paths. Each heading is one
  `Decision`; its text is the heading line and its body up to the next heading of any level. The text before the
  first heading, or the whole of a file with no heading, is one more rule, keyed `<file>|(before the first
  heading)`. A key is `<file>|<heading line>`, so a heading that is renamed, or moved to another level, is a rule
  that ends and a new rule that begins. A heading that repeats in one file gets ` (2)`, ` (3)`. Lines inside code
  fences are never headings.
- **No `TOUCHED`.** A store holds one `File` per path in the tree of the built commit and one
  `(File)-[:LAST_CHANGED_BY]->(Commit)` to the latest commit (by committer date) that changed it. `fileCount` and
  `docsOnly` stay on each `Commit`.
- **A `Brief` is a state of the five instruction files together.** A commit made when none of them existed has no
  `MADE_UNDER`; there is no empty brief.
- **`Decision.inTree`.** A rule whose heading is not in the tree of the built commit has no `HEAD`, and
  `inTree` is false.
- **`Commit.inScope`.** False for the earlier commits a scoped store holds only because the graph needs them.
  `PARENT` links only commits the store holds.
- **`BuildGraph`** records `dataset`, `repository`, `licence`, `builtFrom`, `builtFromAt`, `scope` in words,
  `since`, `commitsInHistory`, `commitsHeld`, `commitsInScope`, the instruction files, `source: 'git'`,
  `kind: 'outside'` and `derived`, which says that the store is derived from Git and is not a workspace ledger.
- **No person.** The importer asks Git for hash, parents, committer date and subject only. A merge subject keeps
  only `Merge pull request #N` or `Merge branch`; an `@login` becomes `@(login removed)` and an e-mail address
  becomes `(e-mail removed)`. There are no `Task`, `Track` or `Record` nodes.

## What the stores show

Each finding below is one query's output, run with
`relate query -d demo/outside/<store>.rl --read-only --json --max-rows 0`. The words before and after were also
read with `git show <commit>:<file>` at the two commits, and they match the store's revisions.

### relate: the Rust toolchain moved; 537 Rust files have not changed since

On 24 November 2026, commit `deb659e` changed the Toolchain rule of `AGENTS.md` from `- MSRV: Rust 1.88` to
`- MSRV: Rust 1.99, pinned 1.99.1 (ADR-0671)`. Of the 2,571 Rust files in the tree, 537 were last changed while
the 1.88 words stood, and not since: 1,452 files in all, last changed by 294 commits. Most are in
`relate/relate-executor` (134), `surfaces/relate-cli` (52) and `relate/relate-storage` (45). Query:
`demo/outside-queries/10-relate-toolchain.cypher`. Output, statement 1:

```json
{"after":"- MSRV: Rust 1.99, pinned 1.99.1 (ADR-0671)","before":"- MSRV: Rust 1.88","commits":294,"current":"AGENTS.md|## Toolchain#2","files":1452,"replaced":"AGENTS.md|## Toolchain#1","replacedIn":"deb659e","replacedOn":"2026-11-24","rustFiles":537,"rustFilesInTree":2571}
```

*Interpretation, not a count:* the same rule says that clippy on different Rust versions fires different lints,
and that its sanctioned allowances cover pre-existing lints "in untouched files only". These 537 files are the
untouched ones. The graph does not show whether they raise any lint.

### goose: two harnesses, two descriptions of the test setup

On 9 October 2026, commit `3a17633` added `export GOOSE_DISABLE_KEYRING=1  # avoid system keyring prompts` to the
Test rule of `AGENTS.md`; its earlier words had no keyring line. The GitHub Copilot review instructions, rule
"What Our CI Checks (`.github/workflows/ci.yml`)", still say `- Installs system dependencies (libdbus,
gnome-keyring, libxcb)`, words from 2 July 2026. `ci.yml` was last changed on 23 November 2026 (`7388c7c`). 370
commits, from 9 October to 4 December 2026, were made while both texts stood. Query:
`demo/outside-queries/11-goose-two-harnesses.cypher`. Output:

```json
{"agentsChangedIn":"3a17633","agentsChangedOn":"2026-10-09","agentsSaidItBefore":false,"agentsSays":"export GOOSE_DISABLE_KEYRING=1  # avoid system keyring prompts","ciLastChanged":"2026-11-23","ciLastChangedBy":"7388c7c","commitsMadeUnderBoth":370,"copilotSays":"- Installs system dependencies (libdbus, gnome-keyring, libxcb)","copilotWordsFrom":"2026-07-02","firstDay":"2026-10-09","lastDay":"2026-12-04"}
```

*Read outside the graph, with `git show`:* `3a17633` ("Use GOOSE_DISABLE_KEYRING when running tests") changed
`.github/workflows/ci.yml`, `AGENTS.md` and one source file, not `.github/copilot-instructions.md`. At `fa09753`,
`ci.yml` no longer contains `gnome-keyring`; at `b83b194`, the commit that wrote the Copilot rule's current words,
it did. *Interpretation:* the reviewer Copilot is given describes a CI step that the CI no longer has.

### browser-use: 21 files last changed under the 0.x description

On 4 November 2026 (committer's day; 5 November in UTC), commit `9830b54` changed the opening of `CLAUDE.md` from
"Browser-Use is an async python >= 3.11 library that implements AI browser driver abilities using LLMs + CDP
(Chrome DevTools Protocol)" to "Browser Use 1.0 is a browser agent on [Pydantic AI](https://ai.pydantic.dev)". 21
of the 148 files in the tree were last changed while the old words stood, and not since; 13 of them are not images
under `static/`, among them `.github/CONTRIBUTING.md` (17 May 2026), `bin/lint.sh`, `bin/test.sh` and
`browser_use/__main__.py`. Query: `demo/outside-queries/12-browser-use-before-1.0.cypher`. Output:

```json
{"after":"Browser Use 1.0 is a browser agent on [Pydantic AI](https://ai.pydantic.dev)","before":"Browser-Use is an async python >= 3.11 library that implements AI browser driver abilities using LLMs + CDP (Chrome DevTools Protocol)","files":21,"filesInTree":148,"firstDay":"2025-09-02","lastDay":"2026-11-04","notImages":[".github/CONTRIBUTING.md",".github/ISSUE_TEMPLATE/3_feature_request.yml",".github/workflows/stale-bot.yml",".pre-commit-config.yaml","bin/lint.sh","bin/test.sh","browser_use/__main__.py","browser_use/repl/__init__.py","skills/cloud/references/api-v3.md","skills/cloud/references/api-v4.md","skills/cloud/references/guides/chat-ui.md","skills/cloud/references/patterns.md","skills/cloud/references/sessions.md"],"oldWordsFrom":"2025-08-31","replacedIn":"9830b54","replacedOn":"2026-11-04"}
```

*Interpretation:* these are the files to check first against the 1.0 description. The graph does not show that
any of them is wrong.

## The queries

`demo/outside-queries/`. Each file starts with a comment that says what it returns and what was observed. 01 to 06
run on any outside store; 10, 11 and 12 each name the one store they are for. Times are relate's `elapsed_ms`, two
runs each, Relate 1.0.1 on the owner's Windows machine, 5 December 2026; a file with several statements has one
pair per statement.

| Query | relate | goose | browser-use |
| --- | --- | --- | --- |
| `01-most-rewritten-rules` (variable-length `SUPERSEDES` path) | 10 rows; 3.7, 3.5 | 10 rows; 3.8, 3.8 | 10 rows; 5.1, 5.0 |
| `02-still-as-it-was` | 45 rows; 509.4, 336.5 | 42 rows; 494.8, 317.9 | 1 row; 44.5, 43.6 |
| `02b-still-as-it-was-by-area` | 2,006 rows; 302.9, 307.6 | 781 rows; 320.7, 335.5 | 10 rows; 38.3, 29.4 |
| `03-file-back-to-the-words` (`--param path=...`) | 21 rows; 8.4, 8.3 | 31 rows; 21.2, 18.0 | 98 rows; 34.5, 35.4 |
| `04-work-after-the-first-instruction-file` | 3 statements; 5.5, 3.2; 16.7, 15.1; 37.1, 42.3 | 2.6, 2.3; 31.2, 25.7; 13.8, 11.7 | 2.3, 3.1; 38.3, 40.8; 1.0, 1.2 |
| `05-rules-that-ended` | 2 rows; 4.4, 3.0 | 5 rows; 3.3, 3.2 | 124 rows; 38.2, 38.7 |
| `06-rules-older-than-the-files-they-name` | 12 rows; 155.2, 157.6 | 10 rows; 63.6, 69.9 | 32 rows; 3.6, 3.4 |
| `10-relate-toolchain` | 1 and 8 rows; 89.6, 95.6; 4.5, 5.3 | | |
| `11-goose-two-harnesses` | | 1 row; 23.3, 22.4 | |
| `12-browser-use-before-1.0` | | | 1 row; 14.3, 14.8 |

The files given to query 03 were `relate/relate-executor/src/adjacency/bitpack.rs`, `.github/workflows/ci.yml` and
`.github/CONTRIBUTING.md`.

## What these stores do not know

- **Words in the tree, not words read.** `MADE_UNDER` is the state of the instruction files in a commit's first
  parent. Nothing here observes what an agent or a person loaded, read or followed. Git records commits, not
  sessions.
- **A last change, not every change.** Without `TOUCHED`, a store knows only the latest commit that changed each
  file in the tree. "Last changed while the old words stood" means exactly that: the file has not changed since,
  under any words. It does not mean the file disagrees with the new words.
- **The commit that changed a rule is left out of the stale count.** It is made under the old words (its first
  parent's), but it changed its files together with the rule, so queries 02, 10 and 12 leave it out.
- **A rule is a heading.** A revision is a change of the heading's text, including a typo or a reflow. A renamed
  heading ends one rule and begins another, so its history is split. Text above the first heading is one rule.
- **The latest change is by committer date.** On a tie, the later commit in topological order wins. Merges list no
  files (`--diff-merges=off`); their changes are on the commits they merge.
- **Scope.** goose and browser-use hold the commits since 1 September 2025 and the earlier commits the graph needs.
  Query 04 counts commits in scope only.
- **Subjects are kept as written, apart from logins and e-mail addresses.** A person named in plain words in a
  subject is not removed.
- **Instruction files elsewhere are not read.** Only the five paths above, at the root (and `.github/`). Nested
  `AGENTS.md` files, `.cursor/rules/`, `.claude/` and imported files are not modelled; `CLAUDE.md` that holds only
  `@AGENTS.md` is one rule with that line as its text.

## Rebuild

Clone each repository bare, with hooks off, outside this repository, and build from the pinned commit. From the
repository root, with PowerShell 7:

```powershell
./tools/relate/Get-Relate.ps1
git -c core.hooksPath=NUL clone --bare https://github.com/relatedb/relate.git D:/Constellate-scratch/outside/relate
pwsh -NoProfile -File tools/buildgraph/Build-OutsideGraph.ps1 -Repository D:/Constellate-scratch/outside/relate `
  -Name relate -Url https://github.com/relatedb/relate -Licence Apache-2.0 `
  -Ref bd56080d070f730d76c90dc3d85ba3daef1478b1 -Destination .relate/check-relate.rl

git -c core.hooksPath=NUL clone --bare https://github.com/block/goose.git D:/Constellate-scratch/outside/goose
pwsh -NoProfile -File tools/buildgraph/Build-OutsideGraph.ps1 -Repository D:/Constellate-scratch/outside/goose `
  -Name goose -Url https://github.com/block/goose -Licence Apache-2.0 `
  -Ref fa09753f35bfbfc42686c79b2f7e59268ceb9e56 -Since 2025-09-01 -Destination .relate/check-goose.rl

git -c core.hooksPath=NUL clone --bare https://github.com/browser-use/browser-use.git D:/Constellate-scratch/outside/browser-use
pwsh -NoProfile -File tools/buildgraph/Build-OutsideGraph.ps1 -Repository D:/Constellate-scratch/outside/browser-use `
  -Name browser-use -Url https://github.com/browser-use/browser-use -Licence MIT `
  -Ref f109c3840bbbc707277928d5ffc0b3d3626f261b -Since 2025-09-01 -Destination .relate/check-browser-use.rl
```

Each build prints its counts by label and type; they should equal the table above. The bytes of the `.rl` file
differ from build to build. Run one query:

```powershell
Get-Content demo/outside-queries/10-relate-toolchain.cypher -Raw |
  & $env:CONSTELLATE_RELATE_BINARY query -d demo/outside/relate.rl --read-only --json --max-rows 0
```

Always open a committed store with `--read-only`: relate rewrites a `.rl` file it opens for writing. Without
`--max-rows 0` the CLI stops at 100 rows. Then write the explorer's data and run the tests:

```powershell
pwsh -NoProfile -File tools/buildgraph/Export-OutsideData.ps1
pwsh -NoProfile -File tools/buildgraph/Test-OutsideGraph.ps1
```
