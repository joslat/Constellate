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
| `relate.rl` | [relatedb/relate](https://github.com/relatedb/relate) | `bd56080d070f730d76c90dc3d85ba3daef1478b1` | 2026-12-05 11:53 | Apache-2.0 | Every commit reachable from bd56080 (1163 commits). |
| `goose.rl` | [block/goose](https://github.com/block/goose) | `fa09753f35bfbfc42686c79b2f7e59268ceb9e56` | 2026-12-04 15:59 | Apache-2.0 | Commits made on or after 2025-09-01 (committer date, UTC): 4021 of the 6175 commits reachable from fa09753, plus 1 earlier commit that first carried a state of the instruction files and 140 earlier commits that last changed a file in the tree. PARENT links only held commits. |
| `browser-use.rl` | [browser-use/browser-use](https://github.com/browser-use/browser-use) | `f109c3840bbbc707277928d5ffc0b3d3626f261b` | 2026-12-02 08:06 | MIT | Commits made on or after 2025-09-01 (committer date, UTC): 5168 of the 11126 commits reachable from f109c38, plus 7 earlier commits that first carried a state of the instruction files and 12 earlier commits that last changed a file in the tree. PARENT links only held commits. |

The scope text is the store's own, quoted as `MATCH (g:BuildGraph) RETURN g.scope` returns it. goose and
browser-use do not fit whole under the limit of 20,000 entries (the importer refused both whole histories: goose
would hold 23,140 entries and browser-use 36,823), so they hold the commits since 1 September 2025 (goose's first
`AGENTS.md` came on 5 September 2025) and the earlier commits the graph needs. Every number quoted below from those
two stores is within that scope. The text of each instruction file is the repository's, under its licence;
`THIRD-PARTY-NOTICES.md` at the root of this repository gives the attribution each licence asks for.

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
| NamedPath | 35 | 15 | 20 |
| PARENT | 1,162 | 4,033 | 6,911 |
| LAST_CHANGED_BY | 5,146 | 2,638 | 148 |
| MADE_UNDER | 1,162 | 3,983 | 5,179 |
| FIRST_SEEN_IN | 38 | 42 | 26 |
| INTRODUCED_BY | 67 | 83 | 199 |
| SUPERSEDES | 45 | 47 | 67 |
| HEAD | 20 | 31 | 8 |
| INCLUDES | 778 | 1,093 | 1,475 |
| NAMES | 132 | 46 | 115 |
| IS_FILE | 31 | 10 | 15 |
| LEFT_IN | 4 | 5 | 5 |
| **Nodes** | **6,472** | **6,977** | **5,713** |
| **Relationships** | **8,585** | **12,011** | **14,148** |
| **Entries** | **15,057** | **18,988** | **19,861** |

`NamedPath`, `NAMES`, `IS_FILE` and `LEFT_IN` were added on 6 December 2026 (see
[Paths the tree no longer has, found by the graph](#paths-the-tree-no-longer-has-found-by-the-graph)). Every other
row is as it was before: the stores were rebuilt at the same commits and the importer gave the same counts. They
add 202 entries to relate, 76 to goose and 155 to browser-use, which is now 139 entries below the limit.

| Store | Bytes | Build time | Rules with more than one revision |
| --- | ---: | ---: | --- |
| `relate.rl` | 430,080 | 7 s | most: "Merge bar and review-loop bounds", 8 revisions |
| `goose.rl` | 618,496 | 11 s | most: "Structure", 8 revisions |
| `browser-use.rl` | 643,072 | 10 s | most: "Architecture", 5 revisions in each of `AGENTS.md` and `CLAUDE.md` |

Build times are wall-clock for one run of the importer on the owner's Windows machine with the pinned Relate
1.0.1, on 6 December 2026, while other jobs ran on the machine. Before the named paths were added, all three stores
also opened, read-only, with Relate 1.5.0 and gave the same node and relationship totals; the rebuilt stores were
not opened with that binary again. The explorer fills a copy of `relate.rl` in Relate 1.5.0's WebAssembly build
from its data file, and `docs/explore/test/check-browser.mjs` checks that every node and relationship of the copy
equals the store's.

## Schema: how it differs from the build store

The labels and relationships follow `demo/constellate-build.rl` (see `tools/buildgraph/README.md`), with these
differences:

- **Rules are found mechanically, with no manifest.** The instruction files are `AGENTS.md`, `CLAUDE.md`,
  `GEMINI.md`, `.cursorrules` and `.github/copilot-instructions.md`, at those exact paths. Each heading is one
  `Decision`; its text is the heading line and its body up to the next heading of any level. The text before the
  first heading, or the whole of a file with no heading, is one more rule, keyed `<file>|(before the first
  heading)`. A key is `<file>|<heading line>`, so a heading that is renamed, or moved to another level, is a rule
  that ends and a new rule that begins. A heading that repeats in one file gets ` (2)`, ` (3)`. Lines inside code
  fences are never headings; a fence closes only with the character that opened it, at least as many times.
- **No `TOUCHED`.** A store holds one `File` per path in the tree of the built commit and one
  `(File)-[:LAST_CHANGED_BY]->(Commit)` to the latest commit (by committer date) that changed it. `fileCount` and
  `docsOnly` stay on each `Commit`.
- **A `Brief` is a state of the five instruction files together.** A commit made when none of them existed has no
  `MADE_UNDER`; there is no empty brief.
- **`Decision.inTree`.** A rule whose heading is not in the tree of the built commit has no `HEAD`, and
  `inTree` is false.
- **`NamedPath`, `NAMES`, `IS_FILE`, `LEFT_IN`.** The file paths a rule's words name, found by the importer with no
  list given to it: `(:Revision)-[:NAMES {written}]->(:NamedPath {path, inTree})`, with
  `(:NamedPath)-[:IS_FILE]->(:File)` when the path is in the tree of the built commit and
  `(:NamedPath)-[:LEFT_IN]->(:Commit)` when it is not. The build store has none of these. The rule, what it leaves
  out and why are under [Paths the tree no longer has, found by the graph](#paths-the-tree-no-longer-has-found-by-the-graph).
- **`Commit.inScope`.** False for the earlier commits a scoped store holds only because the graph needs them.
  `PARENT` links only commits the store holds.
- **`BuildGraph`** records `dataset`, `repository`, `licence`, `builtFrom`, `builtFromAt`, `scope` in words,
  `since`, `commitsInHistory`, `commitsHeld`, `commitsInScope`, the instruction files, `source: 'git'`,
  `kind: 'outside'` and `derived`, which says that the store is derived from Git and is not a workspace ledger.
- **No person.** The importer asks Git for hash, parents, committer date and subject only. Free words in a subject
  can name a person, so `Commit.subject` keeps only what cannot: `Merge pull request #N` or `Merge branch` for a
  merge, otherwise `Revert` or a lower-case conventional-commit prefix (`fix(cli):`, `v1:`) followed by the
  pull-request number that ends the subject (`(#733)`). A subject with neither is stored empty. The full subject
  is on GitHub. A file in a folder named `authors` (a blog's author pictures, in goose) keeps its folder and
  extension, and its name becomes `name-withheld-` and the first 12 hex digits of the SHA-256 of its path. There
  are no `Task`, `Track` or `Record` nodes.

## What the stores show

Each finding below is one query's output, run with
`relate query -d demo/outside/<store>.rl --read-only --json --max-rows 0`. The words before and after were also
read with `git show <commit>:<file>` at the two commits, and they match the store's revisions.

Every number in the words of each finding is in the output block below it, and
`tools/buildgraph/Test-OutsideGraph.ps1` runs queries 10, 11 and 12 and checks that each block equals the query's
answer.

### relate: files last changed while the old toolchain words stood

On 24 November 2026, commit `deb659e` changed the Toolchain rule of `AGENTS.md` from `- MSRV: Rust 1.88` to
`- MSRV: Rust 1.99, pinned 1.99.1 (ADR-0671)`. Of the 2,571 Rust files in the tree, 537 were last changed while
the 1.88 words stood, and not since: 1,452 files in all, last changed by 294 commits. Most of the Rust files are in
`relate/relate-executor` (134), `surfaces/relate-cli` (52) and `relate/relate-storage` (45), statement 2 of the
same query. Query: `demo/outside-queries/10-relate-toolchain.cypher`. Output, statement 1:

```json
{"after":"- MSRV: Rust 1.99, pinned 1.99.1 (ADR-0671)","before":"- MSRV: Rust 1.88","commits":294,"current":"AGENTS.md|## Toolchain#2","files":1452,"replaced":"AGENTS.md|## Toolchain#1","replacedIn":"deb659e","replacedOn":"2026-11-24","rustFiles":537,"rustFilesInTree":2571}
```

This counts files by when they last changed, and nothing else. It says nothing about whether any of these files
builds, or raises a lint, under the new toolchain.

### goose: AGENTS.md and the Copilot review rules describe the keyring differently

On 9 October 2026, commit `3a17633` added `export GOOSE_DISABLE_KEYRING=1  # avoid system keyring prompts` to the
Test rule of `AGENTS.md`; its earlier words had no keyring line. The GitHub Copilot code-review instructions, rule
"What Our CI Checks (`.github/workflows/ci.yml`)", still say `- Installs system dependencies (libdbus,
gnome-keyring, libxcb)`, a line in that rule since 11 November 2025; the rule's current text dates from 2 July
2026. `ci.yml` was last changed on 23 November 2026 (`7388c7c`). 370 commits, from 9 October to 4 December 2026,
were made while both texts stood. Query: `demo/outside-queries/11-goose-two-harnesses.cypher`. Output:

```json
{"agentsChangedIn":"3a17633","agentsChangedOn":"2026-10-09","agentsSaidItBefore":false,"agentsSays":"export GOOSE_DISABLE_KEYRING=1  # avoid system keyring prompts","ciLastChanged":"2026-11-23","ciLastChangedBy":"7388c7c","commitsMadeUnderBoth":370,"copilotLineSince":"2025-11-11","copilotSays":"- Installs system dependencies (libdbus, gnome-keyring, libxcb)","copilotWordsFrom":"2026-07-02","firstDay":"2026-10-09","lastDay":"2026-12-04"}
```

*Read outside the graph, with `git show`:* `3a17633` changed `.github/workflows/ci.yml`, `AGENTS.md` and one
source file, not `.github/copilot-instructions.md`. At `fa09753`, `ci.yml` no longer contains `gnome-keyring`; at
`b83b194`, the commit that wrote the Copilot rule's current words, it did. So the Copilot code-review instructions
describe a CI step that `ci.yml` no longer has. Four other workflows under `.github/workflows` install
`gnome-keyring` at `fa09753`, among them `pr-smoke-test.yml`, which runs on pull requests to `main`; the commands
are under [browser-use, and what was read and left out](#browser-use-and-what-was-read-and-left-out). The graph
does not show what Copilot, or anyone, did with either
text.

### browser-use: files last changed while the 0.x description stood

On 4 November 2026 (committer's day; 5 November in UTC), commit `9830b54` changed the opening of `CLAUDE.md` from
"Browser-Use is an async python >= 3.11 library that implements AI browser driver abilities using LLMs + CDP
(Chrome DevTools Protocol)" to "Browser Use 1.0 is a browser agent on [Pydantic AI](https://ai.pydantic.dev)". 21
of the 148 files in the tree were last changed while the old words stood, and not since.

The change to `CLAUDE.md` came at the end of a run of 29 commits made the same day on its first-parent line, which
the query finds with a variable-length path back over `PARENT` (index 1) while the committer's day stays the same.
3 of the 21 files were last changed by those commits (`.pre-commit-config.yaml`, `bin/test.sh`,
`browser_use/repl/__init__.py`), so they are part of the same evening's work and are counted apart. The other 18
were last changed from 2 September 2025 to 15 October 2026; 10 of them are not images under `static/`, among them
`.github/CONTRIBUTING.md`, `bin/lint.sh` and `browser_use/__main__.py`. Query:
`demo/outside-queries/12-browser-use-before-1.0.cypher`. Output:

```json
{"after":"Browser Use 1.0 is a browser agent on [Pydantic AI](https://ai.pydantic.dev)","before":"Browser-Use is an async python >= 3.11 library that implements AI browser driver abilities using LLMs + CDP (Chrome DevTools Protocol)","files":21,"filesBySameDayCommits":3,"filesInTree":148,"firstDay":"2025-09-02","lastDay":"2026-10-15","oldWordsFrom":"2025-08-31","otherFiles":18,"otherNotImages":[".github/CONTRIBUTING.md",".github/ISSUE_TEMPLATE/3_feature_request.yml",".github/workflows/stale-bot.yml","bin/lint.sh","browser_use/__main__.py","skills/cloud/references/api-v3.md","skills/cloud/references/api-v4.md","skills/cloud/references/guides/chat-ui.md","skills/cloud/references/patterns.md","skills/cloud/references/sessions.md"],"replacedIn":"9830b54","replacedOn":"2026-11-04","sameDayCommits":29,"sameDayPaths":[".pre-commit-config.yaml","bin/test.sh","browser_use/repl/__init__.py"]}
```

The graph shows when these files last changed, not whether any of them disagrees with the 1.0 description.

## Words that name what the tree does not have

An agent read each instruction file at the pinned commit and checked paths, commands, counts and settings it
names against the tree at that commit, with git plumbing on the bare clone. A second agent then tried to refute
each claim, looking for a rename, a submodule, a generated file or a reading under which the words still hold.
An agent then checked each claim that survived again, command by command, with the commands shown below, and a
claim is listed here only when those commands confirm it.

Each finding has two parts. How long the words have stood is the graph's: queries 20 and 21 hold the quoted
phrases as constants and, for each rule whose current words hold one, walk back from the current words over a
variable-length `SUPERSEDES` path while every revision on it holds the phrase, then count the revisions on that
path and the commits made under a brief that included one of them. What the tree has cannot come from the graph
for a command, a count or a setting, because the stores hold paths and no file contents: it is read outside the
graph, with git, and each command is given beside its output. For a file path the words name, the stores now hold
whether the tree has it: [the next section](#paths-the-tree-no-longer-has-found-by-the-graph) finds the path below
with no phrase given. `$RELATE` and `$GOOSE` stand for the bare clones made under [Rebuild](#rebuild), and
every command is plumbing on them. Each store count of commits was also counted with `git rev-list --count`, and
the two agree. How long the words have stood is not how long the tree has lacked what they name. Where the tree
changed after the words were written, the git part gives the commit that changed it and the commits made since.

Query: `demo/outside-queries/20-relate-words-the-tree-does-not-have.cypher` on `relate.rl`. Output, one row per
phrase and rule:

```json
{"carriedBy":["AGENTS.md|## Cypher dialect#4","AGENTS.md|## Cypher dialect#3","AGENTS.md|## Cypher dialect#2","AGENTS.md|## Cypher dialect#1"],"commitsWhileItStood":1162,"file":"AGENTS.md","firstDay":"2026-11-06","firstRevision":1,"lastDay":"2026-12-05","phrase":"(`RELATE_PARSER=planner-ir`)","revisionsCarryingIt":4,"revisionsOfTheRule":4,"rule":"Cypher dialect","since":"2026-11-06","sinceCommit":"eb2e7a3"}
{"carriedBy":["AGENTS.md|### 3. CLI usage and flags#2","AGENTS.md|### 3. CLI usage and flags#1"],"commitsWhileItStood":1162,"file":"AGENTS.md","firstDay":"2026-11-06","firstRevision":1,"lastDay":"2026-12-05","phrase":"`lab fs-to-graph`","revisionsCarryingIt":2,"revisionsOfTheRule":2,"rule":"3. CLI usage and flags","since":"2026-11-06","sinceCommit":"eb2e7a3"}
{"carriedBy":["AGENTS.md|## Cypher dialect#4","AGENTS.md|## Cypher dialect#3","AGENTS.md|## Cypher dialect#2","AGENTS.md|## Cypher dialect#1"],"commitsWhileItStood":1162,"file":"AGENTS.md","firstDay":"2026-11-06","firstRevision":1,"lastDay":"2026-12-05","phrase":"relate-core/src/preview.rs","revisionsCarryingIt":4,"revisionsOfTheRule":4,"rule":"Cypher dialect","since":"2026-11-06","sinceCommit":"eb2e7a3"}
{"carriedBy":["AGENTS.md|## Merge bar and review-loop bounds#8","AGENTS.md|## Merge bar and review-loop bounds#7","AGENTS.md|## Merge bar and review-loop bounds#6","AGENTS.md|## Merge bar and review-loop bounds#5","AGENTS.md|## Merge bar and review-loop bounds#4","AGENTS.md|## Merge bar and review-loop bounds#3","AGENTS.md|## Merge bar and review-loop bounds#2","AGENTS.md|## Merge bar and review-loop bounds#1"],"commitsWhileItStood":1162,"file":"AGENTS.md","firstDay":"2026-11-06","firstRevision":1,"lastDay":"2026-12-05","phrase":"relate-core/src/preview.rs","revisionsCarryingIt":8,"revisionsOfTheRule":8,"rule":"Merge bar and review-loop bounds","since":"2026-11-06","sinceCommit":"eb2e7a3"}
{"carriedBy":["AGENTS.md|## Merge bar and review-loop bounds#8","AGENTS.md|## Merge bar and review-loop bounds#7","AGENTS.md|## Merge bar and review-loop bounds#6","AGENTS.md|## Merge bar and review-loop bounds#5"],"commitsWhileItStood":693,"file":"AGENTS.md","firstDay":"2026-11-18","firstRevision":5,"lastDay":"2026-12-05","phrase":"8 light crates' unit suites","revisionsCarryingIt":4,"revisionsOfTheRule":8,"rule":"Merge bar and review-loop bounds","since":"2026-11-18","sinceCommit":"1ff7391"}
```

Query: `demo/outside-queries/21-goose-words-the-tree-does-not-have.cypher` on `goose.rl`. Output, one row per
phrase and rule:

```json
{"carriedBy":[".github/copilot-instructions.md|### What Our CI Checks (`.github/workflows/ci.yml`)#4",".github/copilot-instructions.md|### What Our CI Checks (`.github/workflows/ci.yml`)#3",".github/copilot-instructions.md|### What Our CI Checks (`.github/workflows/ci.yml`)#2",".github/copilot-instructions.md|### What Our CI Checks (`.github/workflows/ci.yml`)#1"],"commitsWhileItStood":3401,"file":".github/copilot-instructions.md","firstDay":"2025-11-11","firstRevision":1,"inScope":3401,"lastDay":"2026-12-04","phrase":"`cargo test --jobs 2`","revisionsCarryingIt":4,"revisionsOfTheRule":4,"rule":"What Our CI Checks (`.github/workflows/ci.yml`)","since":"2025-11-11","sinceCommit":"fb68966"}
{"carriedBy":[".github/copilot-instructions.md|### What Our CI Checks (`.github/workflows/ci.yml`)#4",".github/copilot-instructions.md|### What Our CI Checks (`.github/workflows/ci.yml`)#3",".github/copilot-instructions.md|### What Our CI Checks (`.github/workflows/ci.yml`)#2",".github/copilot-instructions.md|### What Our CI Checks (`.github/workflows/ci.yml`)#1"],"commitsWhileItStood":3401,"file":".github/copilot-instructions.md","firstDay":"2025-11-11","firstRevision":1,"inScope":3401,"lastDay":"2026-12-04","phrase":"lint:check` - ESLint + Prettier","revisionsCarryingIt":4,"revisionsOfTheRule":4,"rule":"What Our CI Checks (`.github/workflows/ci.yml`)","since":"2025-11-11","sinceCommit":"fb68966"}
```

### relate: `AGENTS.md` lists `lab fs-to-graph`; the CLI's command words have no `lab`

**The words.** `AGENTS.md`, rule "3. CLI usage and flags", lines 112 to 115 at `bd56080`
(`git --git-dir=$RELATE show bd56080d070f:AGENTS.md | sed -n '112,115p'`):

```text
- Exit-after lifecycle verbs = **positional commands**, first argument
  only: `skill install|remove`, `upgrade` (alias `update`), `telemetry
  on|off|status`, `pull`, `push` (ADR-0401), `info`, `lab fs-to-graph`,
  `lab git-to-graph`, `serve` (ADR-0232, ADR-0248; runs until
```

**How long, from the graph.** "`lab fs-to-graph`" has stood since 2026-11-06 (`eb2e7a3`, the first commit), in 2
of the rule's 2 revisions; 1,162 commits were made while it stood. With git,
`git --git-dir=$RELATE rev-list --count eb2e7a3a..bd56080d070f` prints `1162`.

**What the tree has, read outside the graph, with git.** At `bd56080` the command words of the CLI do not include
`lab`, and no source file of the CLI holds `"lab"` as a quoted string. `docs/api/cli/spec.md` says the importers
mount as `relate run fs-to-graph` and `relate run git-to-graph`, and that `lab` is not a command word. The spec has
said so since the first commit, and the CLI source held no quoted `"lab"` there either.

```text
$ git --git-dir=$RELATE show bd56080d070f:surfaces/relate-cli/src/flags/lifecycle.rs | sed -n '/COMMAND_WORDS: &\[&str\] = &\[/,/^\];/p' | tr -d ' \n'
pub(crate)constCOMMAND_WORDS:&[&str]=&["query","clone","skill","upgrade","update","telemetry","feedback","agent-feedback","pull","push","import","run","info","serve","agent-context","extension",];
$ git --git-dir=$RELATE grep -n -F '"lab"' bd56080d070f -- surfaces/relate-cli/src
$ git --git-dir=$RELATE grep -n -F '"lab"' eb2e7a3a -- surfaces/relate-cli/src
$ git --git-dir=$RELATE show bd56080d070f:docs/api/cli/spec.md | grep -n -e 'not a command word' -e 'mount as'
1703:(a checkout's history) mount as `relate run fs-to-graph` /
1722:2026-10-28 user direction): no stub, no compat — `lab` is not a command word
$ git --git-dir=$RELATE log --format='%h %cs' -S'is not a command word' bd56080d070f -- docs/api/cli/spec.md
eb2e7a3a 2026-11-06
```

### relate: `AGENTS.md` names `relate-core/src/preview.rs`; 156 commits before `bd56080` it became `preview/mod.rs`

**The words.** `AGENTS.md` names the path in two rules: "Merge bar and review-loop bounds", lines 548 and 549, and
"Cypher dialect", line 730 (`git --git-dir=$RELATE show bd56080d070f:AGENTS.md | sed -n '548,549p;729,730p'`):

```text
  registry (LABS-703; the `PreviewFeatures` seam,
  relate-core/src/preview.rs) so levels/profiles need no new machinery
fails with the authored `preview feature '<name>' is not enabled: set
RELATE_PREVIEW=<name>` error. The registry (`relate-core/src/preview.rs`)
```

**How long, from the graph.** "relate-core/src/preview.rs" has stood since 2026-11-06 (`eb2e7a3`) in both rules:
in 8 of the 8 revisions of "Merge bar and review-loop bounds" and in 4 of the 4 revisions of "Cypher dialect".
1,162 commits were made while it stood in each. The file was renamed 156 commits before `bd56080`, counted with git
below; until then the tree had `preview.rs`. Query 22 now finds this path with no phrase given, and counts the 156
in the graph: see [Paths the tree no longer has, found by the graph](#paths-the-tree-no-longer-has-found-by-the-graph).

**What the tree has, read outside the graph, with git.** Commit `6aa28251` renamed `preview.rs` to
`preview/mod.rs` on 2026-12-02, and 156 commits have been made since. At `bd56080` the tree has
`relate/relate-core/src/preview/mod.rs` and `preview/tests.rs`, and no `preview.rs`.

```text
$ git --git-dir=$RELATE ls-tree -r --name-only bd56080d070f -- relate/relate-core/src | grep preview
relate/relate-core/src/preview/mod.rs
relate/relate-core/src/preview/tests.rs
$ git --git-dir=$RELATE diff -M --name-status 6aa28251^ 6aa28251 -- relate/relate-core/src/
R065	relate/relate-core/src/preview.rs	relate/relate-core/src/preview/mod.rs
A	relate/relate-core/src/preview/tests.rs
$ git --git-dir=$RELATE log -1 --format='%h %cs' 6aa28251
6aa28251 2026-12-02
$ git --git-dir=$RELATE rev-list --count 6aa28251..bd56080d070f
156
$ git --git-dir=$RELATE cat-file -t eb2e7a3a:relate/relate-core/src/preview.rs
blob
$ git --git-dir=$RELATE log --format='%h %cs' --diff-filter=D bd56080d070f -- relate/relate-core/src/preview.rs
6aa28251 2026-12-02
```

### relate: `AGENTS.md` says "8 light crates"; the draft smoke job in `ci.yml` lists 9

**The words.** `AGENTS.md`, rule "Merge bar and review-loop bounds", lines 608 to 610
(`git --git-dir=$RELATE show bd56080d070f:AGENTS.md | sed -n '608,610p'`):

```text
- **Open every PR as draft.** Drafts run the fast gate only — clippy,
  lint, the draft smoke lane (8 light crates' unit suites on a warm
  shared cache), three opencode reviews (code/stellar, security, rust).
```

**How long, from the graph.** "8 light crates' unit suites" has stood since 2026-11-18 (`1ff7391`), revision 5 of
the rule, in 4 of its 8 revisions; 693 commits were made while it stood. With git,
`git --git-dir=$RELATE rev-list --count 1ff7391d..bd56080d070f` prints `693`.

**What the tree has, read outside the graph, with git.** At `bd56080` the draft smoke job in
`.github/workflows/ci.yml` says "the 9 light crates", and its test step names nine. The step named the same nine at
`1ff7391d`, the commit that wrote "8 light crates".

```text
$ git --git-dir=$RELATE show bd56080d070f:.github/workflows/ci.yml | grep -n -e 'the 9 light crates' -e 'Light unit suites'
455:    # test lanes): the 9 light crates — warm dev-v2 shared cache, nextest
489:      - name: Light unit suites (core, catalog, model, parser, error, splitter, front, formatter, feedback)
$ git --git-dir=$RELATE show 1ff7391d:.github/workflows/ci.yml | grep -n 'Light unit suites'
380:      - name: Light unit suites (core, catalog, model, parser, error, splitter, front, formatter, feedback)
$ git --git-dir=$RELATE log --format='%h %cs' -S"8 light crates" bd56080d070f -- AGENTS.md
1ff7391d 2026-11-18
```

### relate: `AGENTS.md` gives `RELATE_PARSER=planner-ir`; outside Markdown the tree names it only in comments

**The words.** `AGENTS.md`, rule "Cypher dialect", lines 752 to 754
(`git --git-dir=$RELATE show bd56080d070f:AGENTS.md | sed -n '752,754p'`):

```text
Query front-end = **Relate's parser** via `relate-front` (ADR-0046); the
historical planner-IR parser is diagnostic-only
(`RELATE_PARSER=planner-ir`). The pattern engines carry the same
```

**How long, from the graph.** "(`RELATE_PARSER=planner-ir`)" has stood since 2026-11-06 (`eb2e7a3`), in 4 of the
rule's 4 revisions; 1,162 commits were made while it stood.

**What the tree has, read outside the graph, with git.** At `bd56080`, outside Markdown files, `RELATE_PARSER`
appears only in three doc comments that call it a precedent, and no file outside Markdown holds `planner-ir`.
ADR-0519 says `RELATE_PARSER`, "retired by ADR-0277", "was a diagnostic" engine switch. At the first commit the
same three files were the only ones outside Markdown to name it.

```text
$ git --git-dir=$RELATE grep -n RELATE_PARSER bd56080d070f -- ':!*.md'
bd56080d070f:relate/relate-executor/src/graph/services.rs:259:    /// `RELATE_PATTERN_ENGINE` once (the `RELATE_PARSER`
bd56080d070f:relate/relate-executor/src/pattern_engine.rs:4://! `RELATE_PARSER` precedent's resolution site and precedence,
bd56080d070f:relate/relate/src/open_config.rs:581:/// `RELATE_PARSER` precedent's resolution site and precedence. See
$ git --git-dir=$RELATE grep -n -F 'planner-ir' bd56080d070f -- ':!*.md'
$ git --git-dir=$RELATE show bd56080d070f:docs/adr/0519-diagnostic-pattern-engine-switch.md | sed -n 33p | sed -E 's/\[(ADR-[0-9]+)\]\([^)]*\)/\1/g'
`RELATE_PARSER` (ADR-0046, retired by ADR-0277) was a diagnostic
$ git --git-dir=$RELATE grep -c RELATE_PARSER eb2e7a3a -- ':!*.md'
eb2e7a3a:relate/relate-executor/src/graph/services.rs:1
eb2e7a3a:relate/relate-executor/src/pattern_engine.rs:1
eb2e7a3a:relate/relate/src/open_config.rs:1
```

### goose: the Copilot instructions list `cargo test --jobs 2`; `ci.yml` runs `cargo test --locked`

**The words.** `.github/copilot-instructions.md`, rule "What Our CI Checks (`.github/workflows/ci.yml`)", line 57
at `fa09753` (`git --git-dir=$GOOSE show fa09753f35bf:.github/copilot-instructions.md | sed -n '53p;57p'`):

```text
### What Our CI Checks (`.github/workflows/ci.yml`)
- `cargo test --jobs 2` - All tests
```

**How long, from the graph.** "`cargo test --jobs 2`" has stood since 2025-11-11 (`fb68966`), in 4 of the rule's 4
revisions; 3,401 commits were made while it stood, all of them on or after 1 September 2025 and so all held in this
store. With git, `git --git-dir=$GOOSE rev-list --count fb68966b1..fa09753f35bf` prints `3401`.

**What the tree has, read outside the graph, with git.** At `fa09753` no file under `.github` holds `--jobs`
except the Copilot instructions, and the Rust test step of `ci.yml` runs `cargo test --locked`. `cargo test --jobs 2`
left `ci.yml` in `d4f66f485` on 2025-11-14, and 3,372 commits have been made since.

```text
$ git --git-dir=$GOOSE grep -n -e '--jobs' fa09753f35bf -- .github
fa09753f35bf:.github/copilot-instructions.md:57:- `cargo test --jobs 2` - All tests
$ git --git-dir=$GOOSE show fa09753f35bf:.github/workflows/ci.yml | grep -n -x ' *cargo test --locked'
104:          cargo test --locked
$ git --git-dir=$GOOSE log --format='%h %cs' -S'--jobs 2' fa09753f35bf -- .github/workflows/ci.yml
d4f66f485 2025-11-14
48a38dc03 2025-08-03
9606948a9 2025-07-10
$ git --git-dir=$GOOSE show d4f66f485 -- .github/workflows/ci.yml | grep '^[-+] .*cargo test'
-          cargo test --jobs 2
+          cargo test -- --skip scenario_tests::scenarios::tests
+          cargo test --jobs 1 scenario_tests::scenarios::tests
$ git --git-dir=$GOOSE rev-list --count d4f66f485..fa09753f35bf
3372
```

### goose: the Copilot instructions call `lint:check` "ESLint + Prettier"; the script runs no Prettier

**The words.** `.github/copilot-instructions.md`, same rule, line 62
(`git --git-dir=$GOOSE show fa09753f35bf:.github/copilot-instructions.md | sed -n 62p`):

```text
- `pnpm run lint:check` - ESLint + Prettier
```

**How long, from the graph.** The quoted phrase starts at `lint:check`, because revisions 1 and 2 say
`npm run lint:check` and revisions 3 and 4 say `pnpm run lint:check`. "lint:check` - ESLint + Prettier" has stood
since 2025-11-11 (`fb68966`), in 4 of the rule's 4 revisions; 3,401 commits were made while it stood, all held in
this store.

**What the tree has, read outside the graph, with git.** At `fa09753` `lint:check` in `ui/desktop/package.json` runs
`typecheck`, `eslint` and `i18n:check`, and no file under `.github/workflows` holds `prettier` or `format:check`;
`ci.yml` runs `pnpm run lint:check`. At `fb68966b1`, where the words were written, `lint:check` ran `typecheck` and
`eslint`, and no workflow held `prettier` either.

```text
$ git --git-dir=$GOOSE show fa09753f35bf:ui/desktop/package.json | grep -n '"lint:check"'
34:    "lint:check": "pnpm run typecheck && eslint \"src/**/*.{ts,tsx}\" --max-warnings 0 --no-warn-ignored && pnpm run i18n:check",
$ git --git-dir=$GOOSE grep -n -i -e prettier -e format:check fa09753f35bf -- .github/workflows
$ git --git-dir=$GOOSE grep -n 'lint:check' fa09753f35bf -- .github/workflows
fa09753f35bf:.github/workflows/ci.yml:412:        run: source ../../bin/activate-hermit && pnpm run lint:check
$ git --git-dir=$GOOSE show fb68966b1:ui/desktop/package.json | grep -n '"lint:check"'
31:    "lint:check": "npm run typecheck && eslint \"src/**/*.{ts,tsx}\" --max-warnings 0 --no-warn-ignored",
$ git --git-dir=$GOOSE grep -n -i prettier fb68966b1 -- .github/workflows
$ git --git-dir=$GOOSE log --format='%h %cs' -S'lint:check` - ESLint + Prettier' fa09753f35bf -- .github/copilot-instructions.md
fb68966b1 2025-11-11
```

### browser-use, and what was read and left out

The same reading of browser-use's `AGENTS.md` and `CLAUDE.md` at `f109c38` found no path, command or setting that
the tree at that commit does not have.

Four more claims were read and are not listed above. In goose, the Copilot instructions say, under the rule that
names `ci.yml`, that CI "Installs system dependencies (libdbus, gnome-keyring, libxcb)". At `fa09753` `ci.yml`
holds no `gnome-keyring`, and four other workflows install it, among them `pr-smoke-test.yml` ("Live Provider
Tests"), which runs on pull requests to `main`:

```text
$ git --git-dir=$GOOSE grep -n gnome-keyring fa09753f35bf -- .github/workflows
fa09753f35bf:.github/workflows/create-version-bump-pr.yaml:39:          sudo apt install -y libdbus-1-dev gnome-keyring libxcb1-dev
fa09753f35bf:.github/workflows/model-toolcall-conformance.yml:44:          sudo apt install -y libdbus-1-dev gnome-keyring libxcb1-dev jq
fa09753f35bf:.github/workflows/patch-release.yaml:34:        sudo apt install -y libdbus-1-dev gnome-keyring libxcb1-dev
fa09753f35bf:.github/workflows/pr-smoke-test.yml:63:          sudo apt install -y libdbus-1-dev gnome-keyring libxcb1-dev
$ git --git-dir=$GOOSE show fa09753f35bf:.github/workflows/pr-smoke-test.yml | sed -n '1,4p;16p'
on:
  pull_request:
    branches:
      - main
name: Live Provider Tests
```

In relate, `AGENTS.md` says to dispatch the baseline workflow
"on `ubuntu-24.04`", while the workflow runs on a repository variable whose value is not in the tree. In relate,
`AGENTS.md` says the memory-shape load test "is not in the CI compare set"; the sentence still describes the
`loadtest-baselines` job, while a separate per-PR job compares it. In goose, `AGENTS.md` points to
`providers/base.rs` for the Provider trait, and that file exists and re-exports the trait.

## Paths the tree no longer has, found by the graph

Queries 20 and 21 above count how long a phrase has stood, and a person gave them the phrase. Query 22 is given
nothing: no phrase, no parameter, no name of a store. It asks, of any outside store: for each rule that is in the
tree, which file paths do its current words name that the repository had at some commit the store covers and that the tree of the
built commit does not have? One of the hand-found phrases above, `relate-core/src/preview.rs`, is such a path, and
the query returns it, in both rules, and nothing else.

**How the importer finds a named path.** For every revision of every rule, from Git facts only:

1. A candidate is a longest run of the characters `A-Z a-z 0-9 _ . - / ~ @ +` in the revision's text. So a space, a
   backtick, a quote, a bracket, a comma and a colon end it, and a `:line` after a path is cut off.
2. It is dropped when it holds no `/`. It is dropped when the character just before or just after it is one of
   `* { } < > $ %` or a backslash: a glob, a placeholder, a variable, a Windows path. It is dropped when the character
   before it is `:` or it starts with `//`: a URL.
3. Full stops at its end and `./` at its start are removed. It is then dropped when it starts with `/` or `~`, ends
   with `/` (a folder), or has an empty, `.` or `..` part.
4. Git decides whether what is left is a path. The paths Git knows are those in the tree of the built commit and
   those changed by a commit in the store's scope (`git log --name-only`). The candidate is the path equal to it, or
   else the only such path that ends with `/` and the candidate: `AGENTS.md` of relate writes
   `relate-core/src/preview.rs` for `relate/relate-core/src/preview.rs`. A candidate that matches no path, or that
   ends more than one path and equals none, is not stored.
5. A path that is in the tree of the built commit is stored with `inTree: true` and `IS_FILE` its `File`.
6. A path that is not in the tree is looked for, with `git cat-file --batch-check`, in the tree of every commit. The
   newest commit in scope on the first-parent line of the built commit that has it as a file is the last that had
   it. The next commit on that line is the one it `LEFT_IN`. A path that no commit in scope on that line has is not
   stored.

The rule prefers missing a path to inventing one. What it leaves out:

- **A path that never existed in the history the store covers is not stored**, marked or otherwise. Such a token
  is an example (`tests/ci/test_specific_test.py` in browser-use), two words joined by a slash (`parse/emit`,
  `kill/reap`, `I/O`), a branch (`origin/main`), a package (`@hey-api/openapi-ts`), or a path in another place
  (`.venv/bin/activate`). Git cannot tell these apart from a file that was meant and never written, so none of
  them is a finding, and each stored one would cost entries under the limit of 20,000. The importer prints how many
  it left out: 34 tokens in relate, 17 in goose, 24 in browser-use.
- **A token that names a file somewhere else can be stored as a path of this history.** An example, a path in
  another repository or the tail of a URL that equals a path of this history, or is the end of exactly one, is
  stored as that path. None of the rows of the three committed stores is of that kind (each was read with git).
- **Some true paths are not candidates:** a path set in bold or italics, behind `@`, straight after a colon,
  inside an HTML tag or inside a URL.
- **A file in a folder named `authors` is not stored.**
- **A folder is not a named path.** goose's `AGENTS.md` says "Never: Recreate `ui/desktop/src/api`", a folder the
  tree at `fa09753` does not have (`git --git-dir=$GOOSE ls-tree -r --name-only fa09753f35bf -- ui/desktop/src/api`
  prints nothing) and that the words say is not to be made again. A rule about folders would return that line as a
  row.
- **A file name with no `/`** (`ci.yml`, `Justfile`) is not a candidate: too many files share a name.
- **"In the history" means in the history the store covers.** `relate.rl` covers every commit. `goose.rl` and
  `browser-use.rl` cover the commits since 1 September 2025, so there a path counts only when a commit made on or
  after that day, on the first-parent line of the built commit, had it. A file that left before that day is, for
  those two stores, a path that never existed.
- **A rename is a path that left.** The importer reads Git with `--no-renames`. That `preview.rs` became
  `preview/mod.rs` is read with git, in the section above; the graph holds only that the path left.

**The model.** `(:Revision)-[:NAMES {written}]->(:NamedPath {path, inTree})`. `written` is the candidate as the words
write it, and `path` the repository path Git resolved it to. `(:NamedPath)-[:IS_FILE]->(:File)` when the path is in
the tree. `(:NamedPath)-[:LEFT_IN]->(:Commit)` when it is not: the commit, on the first-parent line of the built
commit, whose tree is the first without the file. That commit's first parent, one `PARENT` hop with `index: 1`, is
the last commit that had it. There is no `everInHistory` property, because a path that was never in the covered
history is not stored: every `NamedPath` either is in the tree or left it.

| Named paths | relate | goose | browser-use |
| --- | ---: | ---: | ---: |
| `NamedPath` nodes | 35 | 15 | 20 |
| in the tree (`IS_FILE`) | 31 | 10 | 15 |
| left the tree (`LEFT_IN`) | 4 | 5 | 5 |
| `NAMES` relationships | 132 | 46 | 115 |
| revisions that name a path, of all revisions | 49 of 67 | 28 of 83 | 20 of 199 |
| left the tree and named by a rule's current words | 1, in 2 rules | 0 | 0 |

**The query.** `demo/outside-queries/22-paths-the-tree-no-longer-has.cypher`. From each rule's `HEAD` revision it
follows `NAMES` to a `NamedPath` with `inTree: false`, and `LEFT_IN` to the commit. It walks back over a
variable-length `SUPERSEDES` path while every revision on it `NAMES` the same path, as query 20 does while every
revision holds the phrase. It walks forward from the commit the path left in, over `PARENT` with `index: 1` (a
quantified path pattern), to every commit whose first-parent line goes back to that commit: each of those was made
from a tree that no longer had the file. `commitsAfterItLeft` is how many of them were made under a brief that
included a revision naming the path. That count is the finding: commits made while the words named a file the tree
no longer had. It says what the words name and what the tree has. It does not say that anyone read the words, or
followed them.

Query: `demo/outside-queries/22-paths-the-tree-no-longer-has.cypher` on `relate.rl`. Output, one row per
rule and path:

```json
{"carriedBy":["AGENTS.md|## Cypher dialect#4","AGENTS.md|## Cypher dialect#3","AGENTS.md|## Cypher dialect#2","AGENTS.md|## Cypher dialect#1"],"commitsAfterItLeft":156,"commitsWhileItStood":1162,"file":"AGENTS.md","firstRevision":1,"lastInTree":"1322a94","leftIn":"6aa2825","leftOn":"2026-12-02","path":"relate/relate-core/src/preview.rs","revisionsCarryingIt":4,"revisionsOfTheRule":4,"rule":"Cypher dialect","since":"2026-11-06","sinceCommit":"eb2e7a3","written":"relate-core/src/preview.rs"}
{"carriedBy":["AGENTS.md|## Merge bar and review-loop bounds#8","AGENTS.md|## Merge bar and review-loop bounds#7","AGENTS.md|## Merge bar and review-loop bounds#6","AGENTS.md|## Merge bar and review-loop bounds#5","AGENTS.md|## Merge bar and review-loop bounds#4","AGENTS.md|## Merge bar and review-loop bounds#3","AGENTS.md|## Merge bar and review-loop bounds#2","AGENTS.md|## Merge bar and review-loop bounds#1"],"commitsAfterItLeft":156,"commitsWhileItStood":1162,"file":"AGENTS.md","firstRevision":1,"lastInTree":"1322a94","leftIn":"6aa2825","leftOn":"2026-12-02","path":"relate/relate-core/src/preview.rs","revisionsCarryingIt":8,"revisionsOfTheRule":8,"rule":"Merge bar and review-loop bounds","since":"2026-11-06","sinceCommit":"eb2e7a3","written":"relate-core/src/preview.rs"}
```

On `goose.rl` the query returns no row, and on `browser-use.rl` the query returns no row. Each of those stores
holds 5 named paths that left the tree, and no rule's current words name one of them: every revision that names one
has been replaced, or its rule has ended. `tools/buildgraph/Test-OutsideGraph.ps1` runs the query on the three
stores and checks the block above and these two empty answers.

### relate: both rows, read again with git

`AGENTS.md`, in the rules "Cypher dialect" and "Merge bar and review-loop bounds", writes
`relate-core/src/preview.rs`. The file `relate/relate-core/src/preview.rs` left the tree in `6aa2825` on 2 December
2026 and was last in it at `1322a94`. Each rule has named it since `eb2e7a3` on 6 November 2026, the first commit,
in every one of its revisions (4 of 4, and 8 of 8). 156 of the 1,162 commits made while each rule named it were
made after the file had left the tree.

Each fact of the two rows, with git on the bare clone. The words are in `AGENTS.md` at the built commit, under
those two headings:

```text
$ git --git-dir=$RELATE show bd56080d070f:AGENTS.md | awk '/^#{1,6} /{h=$0} /relate-core\/src\/preview\.rs/{print NR": "h}'
549: ## Merge bar and review-loop bounds
730: ## Cypher dialect
```

One path in the history ends with those words, and no path in the tree of the built commit does:

```text
$ git --git-dir=$RELATE log --format= --name-only --no-renames bd56080d070f | sort -u | grep 'relate-core/src/preview\.rs$'
relate/relate-core/src/preview.rs
$ git --git-dir=$RELATE ls-tree -r --name-only bd56080d070f | grep -c 'relate-core/src/preview\.rs$'
0
```

The file is in the tree of `1322a94` and not in the tree of its child, `6aa2825`, made on 2 December 2026:

```text
$ git --git-dir=$RELATE rev-parse --short=7 6aa2825^
1322a94
$ git --git-dir=$RELATE cat-file -t 1322a94:relate/relate-core/src/preview.rs
blob
$ git --git-dir=$RELATE cat-file -t 6aa2825:relate/relate-core/src/preview.rs
fatal: path 'relate/relate-core/src/preview.rs' does not exist in '6aa2825'
$ git --git-dir=$RELATE log -1 --format='%h %cs' 6aa2825
6aa28251 2026-12-02
```

156 commits follow `6aa2825`. The history has no merge, so every one of them has `6aa2825` on its first-parent
line, which is what the query walks:

```text
$ git --git-dir=$RELATE rev-list --count 6aa2825..bd56080d070f
156
$ git --git-dir=$RELATE rev-list --count --min-parents=2 bd56080d070f
0
```

The words have been in `AGENTS.md` since the first commit, and 1,162 commits follow it:

```text
$ git --git-dir=$RELATE log --format='%h %cs' -S'relate-core/src/preview.rs' bd56080d070f -- AGENTS.md
eb2e7a3a 2026-11-06
$ git --git-dir=$RELATE rev-list --count eb2e7a3a..bd56080d070f
1162
```

`git log -S` shows one commit because the count of the words in `AGENTS.md` changed once, when they were first
written. The 12 revisions the graph walks are changes to other words of the two rules.

### Rows that would not be findings

Every row the query returns on the three stores is listed above, and both are true: 2 rows on relate, none on
goose and none on browser-use. No row was hidden. Tokens that would have made false rows are kept out by the
importer's rule, before anything is stored, for the reasons given under "What it leaves out": a path that never
existed, a folder, a URL, a glob, a placeholder.

A row says only that the words name a path the tree no longer has. A rule can name a file in order to say that it is gone, and the
query cannot tell: it returns the row, and its count is still true. Neither sentence above says the file is gone. The two sentences of `AGENTS.md`
are quoted under "relate: `AGENTS.md` names `relate-core/src/preview.rs`" above: one calls the path "the
`PreviewFeatures` seam", the other says "The registry (`relate-core/src/preview.rs`) is the single feature-name
table".

## The queries

`demo/outside-queries/`. Each file starts with a comment that says what it returns and what was observed. 01 to 07
and 22 run on any outside store; 10, 11, 12, 20 and 21 each name the one store they are for. Times are relate's
`elapsed_ms`, two runs each, Relate 1.0.1 on the owner's Windows machine, 5 December 2026 (20, 21 and 22 on
6 December, while other jobs ran on the machine; 01 to 21 were timed before the named paths were added, and were
not timed again); a file with several statements has one pair per statement.

| Query | relate | goose | browser-use |
| --- | --- | --- | --- |
| `01-most-rewritten-rules` (variable-length `SUPERSEDES` path) | 10 rows; 3.3, 3.6 | 10 rows; 4.0, 4.0 | 10 rows; 4.8, 5.6 |
| `02-still-as-it-was` | 45 rows; 290.5, 315.8 | 42 rows; 285.2, 301.6 | 1 row; 26.2, 24.9 |
| `02b-still-as-it-was-by-area` | 2,006 rows; 289.2, 294.3 | 781 rows; 298.2, 312.3 | 10 rows; 26.0, 28.6 |
| `03-file-back-to-the-words` (`--param path=...`) | 21 rows; 7.7, 8.2 | 31 rows; 12.7, 13.0 | 98 rows; 34.5, 32.7 |
| `04-work-after-the-first-instruction-file` | 3 statements; 2.1, 2.2; 7.9, 8.1; 23.6, 22.2 | 2.3, 2.0; 27.1, 25.9; 12.3, 13.5 | 2.2, 2.5; 36.6, 46.5; 1.1, 1.2 |
| `05-rules-that-ended` | 2 rows; 2.7, 2.8 | 5 rows; 3.2, 3.2 | 124 rows; 37.7, 30.3 |
| `06-rules-older-than-the-files-they-name` | 10 rows; 167.2, 165.8 | 9 rows; 57.2, 56.7 | 28 rows; 3.5, 3.5 |
| `07-words-that-came-back` (variable-length `SUPERSEDES` path) | 0 and 1 rows; 10.1, 10.1; 0.2, 0.2 | 1 and 1 rows; 11.5, 11.4; 0.3, 0.2 | 2 and 1 rows; 7.4, 8.0; 0.3, 0.3 |
| `10-relate-toolchain` | 1 and 8 rows; 89.4, 88.8; 4.5, 5.8 | | |
| `11-goose-two-harnesses` (variable-length `SUPERSEDES` path) | | 1 row; 14.6, 14.5 | |
| `12-browser-use-before-1.0` (quantified path over `PARENT`) | | | 1 row; 16.7, 16.0 |
| `20-relate-words-the-tree-does-not-have` (variable-length `SUPERSEDES` path) | 5 rows; 72.5, 54.1 | | |
| `21-goose-words-the-tree-does-not-have` (variable-length `SUPERSEDES` path) | | 2 rows; 55.6, 54.6 | |
| `22-paths-the-tree-no-longer-has` (no phrase; variable-length `SUPERSEDES` path, quantified path over `PARENT`) | 2 rows; 36.2, 36.8 | 0 rows; 2.8, 2.4 | 0 rows; 2.5, 2.9 |

The files given to query 03 were `relate/relate-executor/src/adjacency/bitpack.rs`, `.github/workflows/ci.yml` and
`.github/CONTRIBUTING.md`.

## What these stores do not know

- **No file contents.** A store holds the paths in the tree and the words of the instruction files, not what any
  other file says. So whether the tree has a command, a count or a setting the words name is read with git, outside
  the graph, and each such fact above is given beside the command that printed it. Queries 20 and 21 answer only how
  long the words stood. For a file path the words name, the store does hold whether the tree has it and the commit
  it left in, and query 22 answers from the graph alone.
- **Named paths are files with a `/`, and only those Git knows.** A folder, a file name with no folder, a path
  that never existed in the covered history and a path that ends more than one file are not stored. A rename is a
  path that left: the store does not hold what the file became.
- **A path leaves on the first-parent line.** `LEFT_IN` is the commit on the first-parent line of the built commit
  whose tree is the first without the file. Query 22 counts as "after it left" the commits whose own first-parent
  line goes back to that commit. A commit on a side branch that was made from a tree that still had the file, and
  merged later, is not counted; `git rev-list --count <commit>..<built>` counts it. In relate the two counts are the
  same, because its history has no merge. The importer warns when a path came back on such a line after it left;
  it did not warn for any of the three stores.
- **Words in the tree, not words read.** `MADE_UNDER` is the state of the instruction files in a commit's first
  parent. Nothing here observes what an agent or a person loaded, read or followed. Git records commits, not
  sessions.
- **A last change, not every change.** Without `TOUCHED`, a store knows only the latest commit that changed each
  file in the tree. "Last changed while the old words stood" means exactly that: the file has not changed since,
  under any words. It does not mean the file disagrees with the new words.
- **The commit that changed a rule is left out of the stale count.** It is made under the old words (its first
  parent's), but it changed its files together with the rule, so queries 02, 10 and 12 leave it out. Commits made
  just before it in the same piece of work are not left out by 02 and 10; query 12 counts apart the run of commits
  made the same day on the replacing commit's first-parent line.
- **A rule is a heading.** A revision is a change of the heading's text, including a typo or a reflow. A renamed
  heading ends one rule and begins another, so its history is split. Text above the first heading is one rule.
- **A revision is a distinct text.** When a rule's words go back to an earlier text (a revert, or a branch made
  before the change and merged after it), the state that holds them includes the earlier revision again; no new
  revision is made. `SUPERSEDES` orders the texts by when each was first seen, so it is not every change. Query 07
  lists the rules where this happened (none in relate, one in goose, two in browser-use) and counts the current
  rules whose current revision is not their newest (none in any of the three).
- **The latest change is by committer date.** On a tie, the later commit in topological order wins. Merges list no
  files (`--diff-merges=off`); their changes are on the commits they merge.
- **Scope.** goose and browser-use hold the commits since 1 September 2025 and the earlier commits the graph needs.
  Query 04 counts commits in scope only.
- **Subjects are cut short.** A commit subject keeps only its conventional-commit prefix and pull-request number
  (see above), so the store cannot say what a commit was about in words.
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
