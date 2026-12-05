# The build graph: Constellate on Constellate

`demo/constellate-build.rl` is a Relate store of this repository's own build, read from Git. It
asks the product's two questions of a real build that lasted three weeks:

- What was done under a rule that was later replaced?
- Where does this file's rule come from?

The rules are the standing briefs that every coding agent in this repository was told to read:
`AGENTS.md`, `docs/execution-rules.md` and `docs/build-authority.md`. The store is a separate
demonstration store. It is not the workspace ledger, and nothing in it was typed into the
composer. Every fact in it is derived from Git, and the labels below say how.

## Rebuild it

You need Git, PowerShell 7 and the pinned relate binary. From the repository root:

```powershell
./tools/relate/Get-Relate.ps1                           # downloads and checks the pinned binary, sets $env:CONSTELLATE_RELATE_BINARY
pwsh -NoProfile -File tools/buildgraph/Build-Graph.ps1 # writes demo/constellate-build.rl from HEAD
```

`Build-Graph.ps1` takes `-Ref <commit>` (default `HEAD`) and `-Destination <path>` (default
`demo/constellate-build.rl`). It builds into a scratch directory store under
`.relate/buildgraph-work`, clones that to one `.rl` file, checks the counts in the clone against
the counts it planned, and only then replaces the destination. It stops before writing anything
if the store would hold more than 20,000 entries (nodes plus relationships), and prints the
counts by label and relationship type and the total. The same `-Ref` gives the same counts. A
shallow clone does not work: the importer needs every parent.

The committed store was built from `67280325960bad39b9ec28eb831c9d2817569ece`. Each later commit
adds to the history, so a build from a newer `HEAD` has more entries. To reproduce the committed
counts exactly, ask the store what it was built from and pass that commit:

```powershell
'MATCH (b:BuildGraph) RETURN b.builtFrom' | & $env:CONSTELLATE_RELATE_BINARY query -d demo/constellate-build.rl --read-only --json
pwsh -NoProfile -File tools/buildgraph/Build-Graph.ps1 -Ref 67280325960bad39b9ec28eb831c9d2817569ece -Destination ./check.rl
```

Always open a committed `.rl` file with `--read-only`: relate rewrites a `.rl` file it opens for
writing. On Windows, relate 1.0.1 sometimes hangs or ends with an access violation after it has
printed a correct result. The importer therefore runs every relate call with a time limit and
judges it by its output, and it checks the finished store by counting.

### What the build printed on 5 December 2026

`pwsh -NoProfile -File tools/buildgraph/Build-Graph.ps1` at `6728032`, in 9 seconds on the
owner's Windows machine:

| Label | Count | Relationship | Count |
| --- | ---: | --- | ---: |
| `Commit` | 1,098 | `PARENT` | 1,186 |
| `File` | 1,307 | `TOUCHED` | 6,742 |
| `Brief` | 26 | `MADE_UNDER` | 1,097 |
| `Decision` | 48 | `FIRST_SEEN_IN` | 26 |
| `Revision` | 70 | `INCLUDES` | 999 |
| `Track` | 8 | `INTRODUCED_BY` | 70 |
| `Task` | 101 | `SUPERSEDES` | 22 |
| `Record` | 263 | `HEAD` | 48 |
| `BuildGraph` | 1 | `IN_TRACK` | 101 |
| | | `DEPENDS_ON` | 189 |
| | | `CITES` | 1,000 |
| | | `EVIDENCED_BY` | 224 |
| **Nodes** | **2,922** | **Relationships** | **11,704** |

Total: 14,626 entries, under the limit of 20,000. `TOUCHED` is the largest part (6,742). The
same counts came from a second build at the same commit and from a build of a fresh clone.

13 of the 48 decisions have more than one revision: `agents.loop.first-harness` (2),
`agents.delivery.tracker` (2), `agents.delivery.2026-11-17` (2), `execution.02-order` (6),
`execution.coordination` (3), `execution.06-integration` (2), `execution.07-progress` (2),
`execution.storage-hygiene` (2), `execution.08-gates` (2), `execution.09-human-decisions` (3),
`authority.2026-11-29-spending` (2), `authority.2026-12-02-takeover` (5) and
`authority.2026-12-03-priority` (2).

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
| `(Record)-[:CITES]->(Commit)` | | The record's text holds a run of 7 to 40 lowercase hex characters that is the start of exactly one commit hash in the graph. A run counts even when a letter is glued to it, because the tracker's text often drops spaces (`at6d24d6cb`). Runs that match no commit, or more than one, are counted and dropped; at `6728032` there were 3,535 such runs |
| `(Task)-[:EVIDENCED_BY]->(Record)` | | A path in the task's `evidence` field, read relative to `docs/` with any `#anchor` removed, is a `Record`. At `6728032`, 56 evidence items point to files that cite no commit or are not under the record folders, and so link to nothing |

### The manifest, `rules.json`

`rules.json` names the brief files, the tracker, the record folders and 48 decisions. Each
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
Two entries carry a judgment that the reader should know about:

- `execution.coordination` follows two headings. On 29 November, commit `506c2bf` replaced the
  section "Proportionate coordination" (added 18 November) with "Lean delivery" in the same
  place, so the manifest treats them as one decision: revision 1 is the proportionate text and
  revisions 2 and 3 are the lean text.
- `agents.delivery.tracker` follows the sentence "Keep docs/progress-data.json and
  docs/progress.html current". From 16 November it was its own paragraph. On 29 November the
  lean-delivery sentences were written directly above it, so its paragraph became the 29 November
  paragraph, and revision 2 has the same text as `agents.delivery.2026-11-29-lean#1`.

The three dates the plan asks for are revisions with their committed words:
`agents.loop.first-harness#2` (17 November, `121df27`: "now Claude Code under the user's 17
November replan"), `agents.delivery.2026-11-29-lean#1` and `execution.coordination#2` (29
November, `506c2bf`), and `agents.delivery.2026-12-04#1` and `authority.2026-12-04-replan#1` (4
December, `d249a74`).

## The queries

Four queries in `demo/build-queries/`. Each starts with a comment that says what it answers and
what was observed. Run one with:

```powershell
Get-Content demo/build-queries/01-work-under-a-replaced-rule.cypher -Raw |
  & $env:CONSTELLATE_RELATE_BINARY query -d demo/constellate-build.rl --read-only --json --max-rows 0
```

Times are relate's `elapsed_ms` on the committed store, two runs each, on the owner's Windows
machine on 5 December 2026:

| Query | Rows | elapsed_ms | Result at `6728032` |
| --- | ---: | --- | --- |
| `01-work-under-a-replaced-rule` | 26 | 205.9, 215.2 | 233 files still in the tree, in 26 areas, were changed by 200 commits made on 16 and 17 November while the brief said the loop's first harness was GitHub Copilot, and by no commit made after the brief said Claude Code. Most are in `docs/reviews` (69) and `src/Constellate.Recorder.Ahp` (29). 12 of the file names say Copilot, for example `src/Constellate.Recorder.Ahp/CopilotSdkMindBridge.cs` and `src/Constellate.Budget/StrictCopilotQuotaReader.cs`. 306 commits were made under the replaced revision and 790 under the current one |
| `02-file-back-to-its-rules` | 47 | 3.6, 3.5 | `demo/constellate-loop.rl` was last changed by `6b11315` on 5 December, under `brief-025`. That brief holds 47 revisions; the newest two were introduced by `d249a74`, the 4 December judge-first replan |
| `03-evidence-older-than-code` | 7 | 270.2, 232.8 | Of the 47 done tasks in tracks A to G whose tracker evidence cites a commit, 38 cite only commits older than the newest commit in their track's project folders. This says the code changed after the evidence; it does not say the evidence is wrong. The graph has no link from a track to its folders, so the query carries the map from the Layout section of `AGENTS.md` as a literal. Track H (6 such tasks) has no folder there and is left out |
| `04-commits-that-touched-no-code` | 17 | 9.2, 4.0 | 583 of 1,098 commits changed only documentation. On 4 December, 125 of 195 (64%) did. 89 merges list no files and are not counted as documentation-only |

## Tests

```powershell
pwsh -NoProfile -File tools/buildgraph/Test-BuildGraph.ps1
```

The test builds a repository of six commits in a temporary folder (fixed dates, one merge, a rule
that changes on the main line and another that changes on the merged side branch, a tracker with
two tasks, a review that cites a commit three ways and a deleted file). It runs the importer and
checks the exact count of every label and relationship type, the `SUPERSEDES` chain and verbatim
text of the changed rule, the brief each commit was made under (first parent, not last), a build
at an earlier commit, that the same commit gives the same counts, and that a build above
`-MaxEntries` fails without writing a file. It uses no test framework and exits 1 on any failure.
On 5 December it printed `PASSED: 64 checks`.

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
- **Which decisions exist is a reading of the briefs.** The 48 anchors in `rules.json` were
  chosen by reading the history. Text outside them is not in the store.
- **Merges carry no files.** A merge's own conflict resolutions, if any, are not recorded.

## Size

Constellate performs well up to about 20,000 entries in one store and is meant for short and
medium tasks. This store holds 14,626 entries for three weeks of one repository. The importer
fails above 20,000 rather than write a larger store.
