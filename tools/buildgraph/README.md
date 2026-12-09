# The build graph: Constellate on Constellate

`demo/constellate-build.rl` is a Relate store of this repository's own build, read from Git. It
asks the product's two questions of a real build that lasted three weeks:

- Which files were changed only while a rule's replaced words stood?
- Where does this file's rule come from?

The rules are the standing briefs that every coding agent in this repository was told to read:
`AGENTS.md`, `docs/execution-rules.md` and `docs/build-authority.md`. The store is a separate
demonstration store. It is not the workspace ledger, and nothing in it was typed into the
composer. Every fact in it is derived from Git, and the labels below say how.

## Rebuild it

You need Git, PowerShell 7 and the pinned relate binary. The shipped store is pinned: it was
built from one named commit, recorded in its `BuildGraph` node, and it is rebuilt deliberately,
not on every commit. To check it, ask the store which commit it was built from, build that
commit into a scratch file, and compare the counts. From the repository root:

```powershell
./tools/relate/Get-Relate.ps1      # downloads and checks the pinned binary, sets $env:CONSTELLATE_RELATE_BINARY
& $env:CONSTELLATE_RELATE_BINARY query -d demo/constellate-build.rl --read-only --json 'MATCH (b:BuildGraph) RETURN b.builtFrom AS builtFrom'
pwsh -NoProfile -File tools/buildgraph/Build-Graph.ps1 -Ref <builtFrom> -Destination .relate/check-build.rl
```

The build prints its counts by label and relationship type and the total; they should equal the
table below. To count the shipped store the same way:

```powershell
"MATCH (n) RETURN labels(n)[0] AS label, count(*) AS n ORDER BY label;`nMATCH ()-[r]->() RETURN type(r) AS type, count(*) AS n ORDER BY type;" |
  & $env:CONSTELLATE_RELATE_BINARY query -d demo/constellate-build.rl --read-only --json
```

`Build-Graph.ps1` takes `-Ref <commit>` (default `HEAD`) and `-Destination <path>` (default
`demo/constellate-build.rl`). It builds into a scratch directory store under
`.relate/buildgraph-work`, clones that to one `.rl` file, checks the counts in the clone against
the counts it planned, and only then replaces the destination. The same `-Ref` gives the same
counts; the bytes of the `.rl` file differ from build to build. A shallow clone does not work:
the importer needs every parent.

**Build from `HEAD` instead.** `pwsh -NoProfile -File tools/buildgraph/Build-Graph.ps1` with no
arguments builds the current `HEAD` and overwrites `demo/constellate-build.rl`. Do this only to
move the pin on purpose. Every commit adds to the store: a build at `1795fbc~200` (`d6a60ae`, 902 commits) held
12,360 entries and the build at `1795fbc` (1,102 commits) holds 14,740, about 12 entries per
commit. The importer refuses, before it writes anything, to build a store above 20,000 entries
(nodes plus relationships), so a build from a much later `HEAD` stops with an error instead of
writing a larger store.

Always open a committed `.rl` file with `--read-only`: relate rewrites a `.rl` file it opens for
writing. On Windows, relate 1.0.1 sometimes hangs or ends with an access violation after it has
printed a correct result; if a command has printed its result and does not return, stop it with
Ctrl+C and keep the result. The importer therefore runs every relate call with a time limit and
judges it by its output, and it checks the finished store by counting.

### What the shipped store holds

Built on 5 December 2026 from `1795fbcac88520db7bba7490ec9edf0269981a1d` with
`Build-Graph.ps1 -Ref 1795fbcac88520db7bba7490ec9edf0269981a1d`, in 8 seconds on the owner's
Windows machine. The file is 356,352 bytes.

| Label | Count | Relationship | Count |
| --- | ---: | --- | ---: |
| `Commit` | 1,102 | `PARENT` | 1,190 |
| `File` | 1,326 | `TOUCHED` | 6,768 |
| `Brief` | 26 | `MADE_UNDER` | 1,101 |
| `Decision` | 47 | `FIRST_SEEN_IN` | 26 |
| `Revision` | 68 | `INCLUDES` | 975 |
| `Track` | 8 | `INTRODUCED_BY` | 68 |
| `Task` | 101 | `SUPERSEDES` | 21 |
| `Record` | 274 | `HEAD` | 47 |
| `BuildGraph` | 1 | `IN_TRACK` | 101 |
| | | `DEPENDS_ON` | 189 |
| | | `CITES` | 1,074 |
| | | `EVIDENCED_BY` | 227 |
| **Nodes** | **2,953** | **Relationships** | **11,787** |

Total: 14,740 entries, under the limit of 20,000. `TOUCHED` is the largest part (6,768).

12 of the 47 decisions have more than one revision: `agents.loop.first-harness` (2),
`agents.delivery.2026-11-17` (2), `execution.02-order` (6), `execution.coordination` (3),
`execution.06-integration` (2), `execution.07-progress` (2), `execution.storage-hygiene` (2),
`execution.08-gates` (2), `execution.09-human-decisions` (3), `authority.2026-11-29-spending` (2),
`authority.2026-12-02-takeover` (5) and `authority.2026-12-03-priority` (2). Every decision is in
every brief state from the one where it first appears to the last one, with no gap.

## Schema as built

Every value reaches the store as a parameter. `write-graph.cypher` holds the only statements
that write; `Build-Graph.ps1` runs it once, unchanged, and binds each list from a JSON file with
`relate query --fetch-params`. No statement text is built from repository content.

### Nodes

| Label | Properties | Where each fact comes from |
| --- | --- | --- |
| `BuildGraph` | `schema` (1), `builtFrom`, `source` (`'git'`) | One node. `builtFrom` is the full hash of `-Ref` |
| `Commit` | `hash`, `short`, `at`, `day`, `subject`, `docsOnly`, `fileCount`, `parents` | Every commit reachable from `-Ref` through any parent (`git log --topo-order`). `short` is the first 7 characters of `hash`. `at` is the committer date in UTC (`yyyy-MM-ddTHH:mm:ssZ`). `day` is the committer's calendar day in the committer's own time zone. `subject` is the first line of the message. `fileCount` is the number of paths the commit changed against its first parent; merges list none (`--diff-merges=off`), because their changes are already on the commits they merge. `docsOnly` is true when the commit changed at least one path and every path is under `docs/` or is a `*.md` file at the root; it is false for merges. `parents` is the number of parents |
| `File` | `path`, `area`, `inTree` | Every path any commit changed. `area` is `src/<project>`, `tests/<project>` or `docs/<folder>` for a file inside a subfolder of those three, otherwise the top folder (`demo`, `tools`, `lab`, `fixture`, `.github`, `docs`, `src`), or `root` for a file at the root. `inTree` is true when the path exists in the tree of `-Ref` |
| `Brief` | `id`, `at`, `blobs` | Each distinct state of the three brief files together, identified by their three blob ids (`git cat-file --batch-check`); a missing file is part of the state. `id` is `brief-NNN` in the order the states first appear. `at` is the date of the first commit whose tree holds the state. `blobs` lists `path@blob-id` or `path@missing` |
| `Decision` | `key`, `title`, `path` | One per entry in `rules.json` whose anchor matched text in at least one commit. The key, title and file are the manifest's |
| `Revision` | `id`, `decision`, `seq`, `text`, `at`, `basis` (`'recorded in Git'`) | Each distinct text the decision's anchor located, in the order it first appeared. `id` is `<key>#<seq>`. `text` is the committed text, verbatim, with line endings as LF and blank lines at both ends removed. `at` is the date of the commit that introduced it |
| `Track` | `id`, `name` | `tracks[]` in `docs/progress-data.json` as it is at `-Ref` |
| `Task` | `id`, `title`, `status`, `phase` | `tracks[].tasks[]` in the same file |
| `Record` | `path`, `kind`, `date` | Each tracked Markdown file under `docs/reviews`, `docs/tracks` or `docs/acceptance` at `-Ref` that cites at least one commit. `kind` is `review`, `track` or `acceptance`. `date` is the date at the start of the file name, or else the day of the latest commit that changed the file |

### Relationships

| Relationship | Properties | Meaning and basis |
| --- | --- | --- |
| `(Commit)-[:PARENT]->(Commit)` | `index` (1 is the first parent) | Git's parent list |
| `(Commit)-[:TOUCHED]->(File)` | `status` | The commit changed the file against its first parent. `status` is Git's letter: `A`, `M`, `D` or `T`. Renames are not detected: a rename is a `D` of the old path and an `A` of the new one |
| `(Commit)-[:MADE_UNDER]->(Brief)` | | The brief state in the commit's first parent tree: what an agent starting that work would have found in the tree. One per commit that has a parent |
| `(Brief)-[:FIRST_SEEN_IN]->(Commit)` | | The first commit, parents before children, whose own tree holds the state |
| `(Brief)-[:INCLUDES]->(Revision)` | | The brief state contains these words, for every decision whose anchor matches in it |
| `(Decision)-[:HEAD]->(Revision)` | | The revision whose text is in the tree of `-Ref` |
| `(Revision)-[:SUPERSEDES]->(Revision)` | | Newer to older, for consecutive revisions of one decision. Derived from two versions of the text |
| `(Revision)-[:INTRODUCED_BY]->(Commit)` | | The first commit whose tree carried the words |
| `(Task)-[:IN_TRACK]->(Track)` | | As the tracker nests them |
| `(Task)-[:DEPENDS_ON]->(Task)` | | The task's `dependsOn` field, split on spaces. Ids the tracker does not list are skipped with a warning |
| `(Record)-[:CITES]->(Commit)` | | The record's text holds a run of 7 to 40 lowercase hex characters that is the start of exactly one commit hash in the graph. The records often drop spaces, so a hash is often glued to a word. A letter g to z ends the run by itself (`at6d24d6cb`). A letter a to f does not (`merged4835036`), so a run that resolves to no commit is tried again with 1 to 3 leading letters a to f removed, and is kept when the rest has at least 7 characters and resolves to exactly one commit. At `1795fbc`, 162 runs resolved that way and added 74 (record, commit) pairs; a hand check of 25 of those pairs found 25 real citations. 3,427 runs matched no commit, or more than one, and were dropped |
| `(Task)-[:EVIDENCED_BY]->(Record)` | | A path in the task's `evidence` field, read relative to `docs/` with any `#anchor` removed, is a `Record`. At `1795fbc`, 53 evidence items point to files that cite no commit or are not under the record folders, and so link to nothing |

### The manifest, `rules.json`

`rules.json` names the brief files, the tracker, the record folders and 47 decisions. Each
decision names one brief file and an anchor that locates its text mechanically:

| Anchor | Locates |
| --- | --- |
| `section` + `item: N` | The list item that starts with `N.` under that heading, with its indented continuation lines. Used for the 13 numbered rules of `AGENTS.md` |
| `section` + `startsWith` | The paragraph under that heading whose first line starts with the given words. Used for the loop's first-harness sentence and the dated paragraphs under "Current delivery authority" |
| `section` + `contains` | The paragraph under that heading that contains the given words |
| `headings: [...]` | The first of these headings found, and its body up to the next heading of any level, heading line included |
| `between: [begin, end]` | The lines between two marker lines |

A section runs from its heading to the next heading of the same or a higher level. Lines inside
code fences are never headings.

The manifest was written by reading the history of the three files (`git log -p --follow`).
One entry carries a judgment, and one rule was left out:

- `execution.coordination` follows two headings. On 29 November, commit `506c2bf` replaced the
  section "Proportionate coordination" (added 18 November) with "Lean delivery" in the same
  place, so the manifest treats them as one decision: revision 1 is the proportionate text and
  revisions 2 and 3 are the lean text.
- The sentence "Keep docs/progress-data.json and docs/progress.html current" is not a decision
  of its own. Until 29 November it was its own paragraph in `AGENTS.md`. On 29 November the
  lean-delivery sentences were written directly above it with no blank line between, so from
  then on it is part of `agents.delivery.2026-11-29-lean`. A paragraph anchor on it would have
  recorded a second revision, and a `SUPERSEDES` edge, for words that did not change.

The three dates the plan asks for are revisions with their committed words:
`agents.loop.first-harness#2` (17 November, `121df27`: "now Claude Code under the user's 17
November replan"), `agents.delivery.2026-11-29-lean#1` and `execution.coordination#2` (29
November, `506c2bf`), and `agents.delivery.2026-12-04#1` and `authority.2026-12-04-replan#1` (4
December, `d249a74`).

## The queries

Six files in `demo/build-queries/`. Each starts with a comment that says what it answers and
what was observed. Run one with:

```powershell
Get-Content demo/build-queries/01-work-under-a-replaced-rule.cypher -Raw |
  & $env:CONSTELLATE_RELATE_BINARY query -d demo/constellate-build.rl --read-only --json --max-rows 0
```

Times are relate's `elapsed_ms` on the shipped store, two runs each, on the owner's Windows
machine on 5 December 2026. `01b` holds two statements; its times are given per statement.

| Query | Rows | elapsed_ms | Result at `1795fbc` |
| --- | ---: | --- | --- |
| `01-work-under-a-replaced-rule` | 18 | 54.6, 72.9 | 115 code and test files (any file under `src/`, `tests/` or `fixture/` that is not `.md`) are still in the tree, were changed on 16 and 17 November while the brief said the loop's first harness was GitHub Copilot, and were changed by no commit made after the brief said Claude Code. They are in 18 areas; most are in `src/Constellate.Recorder.Ahp` (25) and `tests/Constellate.Store.Relate.Tests` (20). 12 of them have Copilot in the file name (any case), for example `src/Constellate.Recorder.Ahp/CopilotCodingRun.cs` and `src/Constellate.Budget/StrictCopilotQuotaReader.cs`. Dated review records are left out: a record of a past day is not expected to change |
| `01b-work-under-a-replaced-rule-totals` | 1 and 3 | 177.8 and 54.7; 152.2 and 48.4 | Before the code-and-test filter, 233 files in the tree: 112 `.md` files, 69 of them dated review records. 200 commits changed the 233 files; 67 of them changed the code and test files. 306 commits were made under the replaced revision, 794 under the current one, and the first 2 under no brief that holds the rule |
| `02-file-back-to-its-rules` | 5 | 3.2, 3.5 | The path from a file to the brief in force. `demo/constellate-loop.rl` was last changed by `6b11315` on 5 December, under `brief-025`, which holds 46 revisions. The five newest are listed; the newest two were introduced by `d249a74`, the 4 December judge-first replan. The query shows lineage; it does not pick out the rules that bear on the file |
| `03-evidence-older-than-code` | 7 | 79.3, 78.9 | Of the 48 done tasks in tracks A to G whose tracker evidence cites a commit, 47 cite only commits older than the newest commit in their track's areas. This is a weak signal: it shows that the code changed after the evidence, not that the evidence is wrong, and any change counts, however small. The graph has no link from a track to its folders, so the query carries the map from the Layout section of `AGENTS.md` as a literal, with `fixture` in track E. Track H (6 such tasks) has no folder there and is left out |
| `04-commits-that-touched-no-code` | 17 | 3.8, 3.5 | 584 of 1,102 commits changed only documentation. On 4 December, 125 of 195 (64%) did. 89 merges list no files and are not counted as documentation-only |
| `05-share-under-a-rule` | 2 | 32.4, 31.8 | Commits made under a brief that held the lean-delivery words of 29 November: 463, of which 267 changed only documentation (58%). Before it: 639, of which 317 did (50%). The graph shows what was in the brief, not whether it was followed |

## Explorer data

```powershell
pwsh -NoProfile -File tools/buildgraph/Export-ExplorerData.ps1
```

runs fixed `--read-only` queries on `demo/constellate-build.rl` and `demo/constellate-loop.rl`
and writes three files: `docs/explore/data/build.json`, `docs/explore/data/loop.json` and
`docs/explore/data/queries.json`, which holds the text of the committed query files. `build.json` holds
the commits (with their parents, touched files and status letters, and the brief each was made
under), files, briefs, decisions, revisions (with the commit that introduced each, the revision
it supersedes and the briefs that include it), records with their cited commits, tracks and
tasks. `loop.json` holds every node and relationship of the loop store. Tables are
`{columns, rows}`, and a reference to another table is a row index, so no string repeats. Each
file has a `meta` block with the store, `builtFrom` (build store), counts by label and type, the
total entries, the queries that drew it and the script that wrote it. The output is ordered and
carries no time stamp: deleting both files and running the script again gave the same SHA-256.
On 5 December, from the shipped stores, `build.json` was 422,073 bytes and `loop.json` 40,356. On 6 December the
loop store gained the links of its event log; `loop.json` is 41,236 bytes and `build.json` is unchanged.

To review citations by hand, `Build-Graph.ps1 -CitationLog <file>` writes one line per resolved
hex run: the record, the run, the commit, and `exact` or `stripped`.

## Tests

```powershell
pwsh -NoProfile -File tools/buildgraph/Test-BuildGraph.ps1
```

The test builds a repository of six commits in a temporary folder (fixed dates, one merge, a rule
that changes on the main line and another that changes on the merged side branch, a tracker with
two tasks, a review that cites a commit three ways, a review that cites two commits with letters
a to f glued in front of their hashes, and a deleted file). It runs the importer and
checks the exact count of every label and relationship type, the `SUPERSEDES` chain and verbatim
text of the changed rule, the glued citations, the brief each commit was made under (first parent, not last), a build
at an earlier commit, that the same commit gives the same counts, and that a build above
`-MaxEntries` fails without writing a file. It uses no test framework and exits 1 on any failure.
On 5 December it printed `PASSED: 66 checks`.

## Outside repositories: `Build-OutsideGraph.ps1`

`Build-OutsideGraph.ps1` builds the same kind of store for any Git repository that keeps agent instructions in
files, with no manifest. It reads a local clone (a bare clone is enough) with `git log`, `git ls-tree` and
`git cat-file` only, and writes through the fixed statements in `write-outside-graph.cypher`, every value a
parameter bound with `--fetch-params`. `Build-Graph.ps1` and `demo/constellate-build.rl` are unchanged.

```powershell
pwsh -NoProfile -File tools/buildgraph/Build-OutsideGraph.ps1 -Repository <bare clone> -Name <short name> `
  -Url <repository URL> -Licence <SPDX id> -Ref <commit> -Destination demo/outside/<name>.rl [-Since yyyy-MM-dd] [-MaxEntries 20000]
```

- **Instruction files:** `AGENTS.md`, `CLAUDE.md`, `GEMINI.md`, `.cursorrules` and
  `.github/copilot-instructions.md`, at those exact paths, in any commit. A symbolic link is recorded in the brief
  state and holds no rules.
- **Rules:** each heading of an instruction file is one `Decision` (key `<file>|<heading line>`), its text the
  heading and its body up to the next heading of any level, as the `headings` anchor above. The text before the
  first heading, or a file with no heading, is one more rule. A renamed heading is a rule that ends and a new rule
  that begins. A repeated heading in one file gets ` (2)`.
- **Revisions, briefs and `MADE_UNDER`** as in the build store. A commit made when no instruction file existed has
  no `MADE_UNDER`.
- **Files:** one `File` per path in the tree of `-Ref` and one `LAST_CHANGED_BY` to the latest commit (committer
  date) that changed it, instead of `TOUCHED`.
- **Named paths:** for every revision, the file paths its text names, found with no list given:
  `(:Revision)-[:NAMES {written}]->(:NamedPath {path, inTree})`, `(:NamedPath)-[:IS_FILE]->(:File)` when the path is
  in the tree of `-Ref`, and `(:NamedPath)-[:LEFT_IN]->(:Commit)` when it is not. A candidate is a run of path
  characters that holds a `/` and is not a URL, a glob, a placeholder or a folder (`Get-NamedPathTokens` in the
  script states the rule). Git decides whether it is a path: it must equal a path in the tree of `-Ref` or one
  changed by a commit in scope, or be the end of exactly one such path. A path not in the tree is looked for with
  `git cat-file --batch-check` in every commit: the newest commit in scope on the first-parent line of `-Ref` that
  has the file is the last that had it, and the next commit on that line is the one it `LEFT_IN`. A candidate that
  was never a file in the covered history is not stored, because Git cannot tell an example or another
  repository's path from a file that was meant, and each one would cost entries. The importer prints how many it
  left out, and warns when a path came back, after it left, on a line it counts as later.
- **Scope:** `-Since` holds the commits made on or after that day (UTC), plus the earlier commits that first carried
  a state of the instruction files and those that last changed a file in the tree. `Commit.inScope` marks the
  first kind; the `BuildGraph` node records the scope in words.
- **No person:** the log asks for hash, parents, committer date and subject only. A subject keeps only its
  conventional-commit prefix and final pull-request number (or `Merge pull request #N`, `Merge branch`, `Revert`),
  because its other words can name a person; a file in a folder named `authors` has its name replaced by a hash.
  The attribution for the instruction-file text the stores hold is in `THIRD-PARTY-NOTICES.md`.
- **Limit:** it refuses, before it writes anything, a store above `-MaxEntries` (20,000).

The three shipped stores, their sources, counts, findings and limits are in `demo/outside/README.md`; their
queries are in `demo/outside-queries/`. `Export-OutsideData.ps1` writes `docs/explore/data/outside-<name>.json`
and `docs/explore/data/datasets.json` from the stores; a store's finding cards come from
`demo/outside/<name>.cards.json`, whose numbers are filled from the named query's output. A card about quoted words
(queries 20 and 21, one row per phrase) names its row, and the exporter takes the revisions that carry the words
from that row; the card's `tree` holds what the tree has, as words beside the git commands that printed it,
because the stores hold no file contents. A card filled from query 22 (paths the tree no longer has, found with no
phrase given) names its row by its rule; its `tree` holds the git commands that read the same facts again. The data
file also carries the `NamedPath` nodes and `NAMES` relationships, and the page fills them into its copy of a
whole-history store.
`Test-OutsideGraph.ps1` builds a synthetic repository (with a two-parent merge), checks the importer, the queries,
the scope and the limit, then a rule that names a file a later commit deletes beside a path that never existed
(with a side branch merged after the deletion) and query 22 on it, and checks the committed stores, their
subjects, their named paths, the outputs of queries 10 to 12 and the rows of query 22 against
`demo/outside/README.md`. On 6 December it printed `PASSED: 174 checks`.

## What this graph does not know

- **Git records commits, not sessions.** No harness, model or session is attached to a commit. A
  commit may hold the work of several sessions, or one session may span many commits.
- **`MADE_UNDER` means the brief was in the tree, not that an agent read it.** It is the state of
  the three files in the commit's first parent. Nothing here observes what a session loaded.
- **Rule text is what was committed, not what the owner typed.** The briefs were written and
  edited by agents and the owner together. Where a brief quotes the owner, the quote is as the
  brief has it. The product's ledger keeps the owner's sentence as typed; this store does not.
- **Tasks and evidence links are what the tracker declares.** `Task`, `Track`, `DEPENDS_ON` and
  `EVIDENCED_BY` repeat `docs/progress-data.json` at the built commit. A citation is a hash in a
  record's text, not a check that the record verified that commit.
- **Which decisions exist is a reading of the briefs.** The 47 anchors in `rules.json` were
  chosen by reading the history. Text outside them is not in the store.
- **Only three brief files are modelled as rules.** `AGENTS.md`, `docs/execution-rules.md` and
  `docs/build-authority.md`. The 4 December paragraph of `AGENTS.md` tells agents to follow
  the submission plan and the direction note (both in the private strategy folder now); neither is modelled, and neither are
  `CLAUDE.md` or the track briefs in `docs/tracks`.
- **A revision is a change of text at an anchor, not a change of meaning.** A paragraph anchor
  takes the whole paragraph, so words written into or against it make a new revision even when
  the rule's own words did not change. A text that returns to an earlier version makes no new
  revision: the importer matches it to the revision it had before.
- **`docsOnly` is decided by path.** It is true only when every changed path is under `docs/` or
  is a `*.md` file at the root. A commit that changed only `LICENSE`, a `.md` file under `src/`
  or a font licence is not counted, so the documentation-only count (584) is a lower bound for
  commits that touched no code.
- **Citations can be missed.** Only tracked `.md` files under `docs/reviews`, `docs/tracks` and
  `docs/acceptance` at the built commit are read. A hash with letters a to f glued after it, or
  more than three glued in front, is missed, and so is an abbreviation that matches more than
  one commit. A citation is also not a check that the record verified that commit.
- **Tasks and tracks have no folders.** The graph does not link a track to its project folders;
  query 03 carries the map from the Layout section of `AGENTS.md` as a literal.
- **Merges carry no files.** A merge's own conflict resolutions, if any, are not recorded.
  `MADE_UNDER` follows the first parent only.

## Size

Constellate performs well up to about 20,000 entries in one store and is meant for short and
medium tasks. This store holds 14,740 entries for three weeks of one repository, 5,260 below the
limit. The importer fails above 20,000 rather than write a larger store.
