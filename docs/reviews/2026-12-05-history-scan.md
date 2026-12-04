# History scan before publication, 5 December 2026

Question: can `main` be made public with its full history? The owner approved publishing it. This scan looks
for what must be fixed or excluded first.

**Verdict: safe to publish as is.** No credential, private key, token, `.env` file or forbidden file was found in
any commit reachable from `main` or in the current tree. Two low-sensitivity items remain in history, listed below.
Delete the 13 remote branches outside `main` before publication (list at the end), as planned.

## Scope

- Every commit reachable from `main`: 1092 commits (`git rev-list --count main`), head `8603128`. The full-history
  patch is 27.5 MB. Only added lines were scanned.
- The current tree: 1286 tracked files (`git ls-files`).
- A separate pass over the 13 branches on `origin` that are not ancestors of `main`. Each has one commit that
  `main` does not contain.
- No scanner was available. `gitleaks` and `trufflehog` are not installed on this machine, so the scan uses the
  regular expressions below.
- Not scanned: the content of binary files (PNG images under `docs/figures/` and `docs/images/`), and the
  GitHub-side data that is not in Git (issues, pull requests, Actions logs, releases).

## Commands

```text
git log -p main --no-color -U0 > .relate/wave-a/publish-ci/log.txt
python -I <scan.py> log.txt        # regular expressions over lines that start with "+"
git grep -nIE '<pattern>'          # the same patterns over the current tree
git log main --name-only --pretty=format: | sort -u | grep -Ei '<forbidden names>'
git rev-list --objects --all | git cat-file --batch-check | awk '$3 > 2000000'
git log -p -U0 main..<branch>      # for each of the 13 branches
```

Patterns, by name: Anthropic `sk-ant-`, OpenAI `sk-`, GitHub `ghp_` `gho_` `ghu_` `ghs_` `ghr_` `github_pat_`,
AWS `AKIA` `ASIA`, Google `AIza`, Azure `AccountKey=` `SharedAccessKey=` `sig=`, private key blocks, `Bearer <24+
characters>`, assignments of `api key`, `secret`, `token`, `password` to a quoted value of 12 or more characters,
connection strings with a password, `scheme://user:password@`, e-mail addresses, Windows, Linux and macOS home
paths. Also: lines mentioning Bitdeer next to a key assignment; the host name of this machine; strings of 40 or
more letters and digits.

## Counts (history of `main`, added lines)

| Pattern | Paths | Hits |
|---|---|---|
| Anthropic, OpenAI, GitHub, AWS, Google, Azure keys | 0 | 0 |
| Private key blocks | 0 | 0 |
| Bearer tokens | 0 | 0 |
| Connection strings with a password | 0 | 0 |
| Secret, token or password assigned to a long quoted value | 11 | 13 |
| `scheme://user:password@` | 1 | 1 |
| E-mail addresses | 30 | 33 |
| Windows or macOS user-profile paths (`C:\Users\<name>`) | 3 | 4 |
| Linux home paths (`/home/<name>`) | 0 | 0 |
| Machine name of this computer | 0 | 0 |
| Forbidden paths ever committed (`.relate/`, `references.local.md`, `.env`, key files, transcripts) | 0 | 0 |
| Blobs larger than 2 MB, anywhere in the repository | 1 | 1 |

Long letter-and-digit strings (429 distinct) were sampled by context. They are `sourceFingerprint`, `evidenceId`,
`sha256` and `sourceRevision` values, test names and Git object ids.

## Findings

| # | Class | Where | What | Verdict |
|---|---|---|---|---|
| 1 | Assignment pattern | 11 test and fixture files, for example `tests/Constellate.Mind.Host.Tests/StdioBridgeTests.cs`, `fixture/CheckpointLab/Tests/SourceRecoveryTests.cs` (commits `ec58355d`, `75753fd1`, `65443608`, `0daecc6f`, `dafeea8a`, `cdffe791`, `6c0ddf99`, `0ef9e4cb`, `6411184d`, `1671685b`, `8aa0c01c`, `6cf0c49d`, `ec83ffec`) | Test strings such as `"private-secret"`, `"synthetic-bridge-secret-"`, `"never-print-this"`. They are canaries that the tests check never reach an output. | Harmless: invented values, not live. |
| 2 | URL with credentials | `tests/Constellate.Memory.Tests/OllamaMemoryEmbeddingsTests.cs`, commit `5288ada3`; also on the branch `backup/2026-11-20/memory-index` | `http://name:secret@127.0.0.1/` as test input for URL rejection | Harmless: placeholder. |
| 3 | E-mail addresses | 30 paths | 41 `fixture@example.invalid`, 5 `controlled@example.invalid`, 2 `lab@example.invalid`, `git@github.com` (an SSH prefix in `src/Constellate.Store.Relate/GitHubRetractionReview.cs`), and the contact addresses inside third-party licence notices under `tools/release/notices/` (`dotnet@microsoft.com`, and the zlib, tmds-dbus authors) | Harmless: invented, or the public copyright lines of licences. No personal address was found. |
| 4 | User-profile paths | Present only in history: `tests/Constellate.Recorder.Hooks.Tests/ClaudeSourceQualification.md` (`43c8b0df`), `src/Constellate.Recorder.Hooks/StandardCliQualification.md` (`30d48bd4`), `docs/reviews/2026-11-17-standard-cli-replan.md` (`121df27b`, `9530331e`) | `C:\Users\<account name>\...` paths to the Claude executable, the npm folder and NuGet config | Low sensitivity. See below. |
| 5 | Account name in other history lines | 9 paths, 17 added lines in total, all docs and qualification notes: `docs/build-start-command-output.md` (5), `docs/reviews/2026-11-17-standard-cli-replan.md` (3), `src/Constellate.Recorder.Hooks/StandardCliQualification.md` (2), `docs/reviews/2026-11-16-baseline-readiness.md` (2), and one each in `tests/Constellate.Recorder.Hooks.Tests/ClaudeSourceQualification.md`, `docs/reviews/2026-11-29-demo-entry-readiness.md`, `docs/reviews/2026-11-26-c9-resume-after-cleanup.md`, `docs/reviews/2026-11-19-host-memory-indexing.md`, `docs/reviews/2026-11-16-recorder-feasibility.md` | The Windows account name appears in a path or a `git` warning. The current tree contains none (`git grep` finds 0). | Low sensitivity, history only. See below. |
| 6 | GitHub handle and checkout path | 50 tracked files in the current tree, 452 added lines in history | The owner's public GitHub handle in URLs (`github.com/<handle>/Constellate`, `github.com/<handle>/agent-memory-dotnet`) and the build checkout path `C:\git\<handle>\Constellate\...` in review documents and progress data | Harmless: the handle is public. The checkout path reveals a folder layout only. |
| 7 | Large blob | `docs/reviews/2026-11-25-payload-notice-matrix.json`, 2.0 MB | A generated review matrix | Harmless. It is the only blob over 2 MB. |
| 8 | Bitdeer | Scripts that read `$env:BITDEER_API_KEY` | The variable name only. No value on any line. | Harmless. |

### Items 4 and 5 in detail

Personal paths are in history only. The current tree has no `C:\Users\<name>` path and no account name. Removing
them would need a history rewrite (`git filter-repo` replacing the strings in 9 paths) and a force push, and it
would change every later commit hash that the documents cite. The values are not secrets and do not give access to
anything. The choice is the owner's. The scan's recommendation is to publish as is.

### Current tree, checked separately

- Credentials and key patterns: 0 hits.
- `.relate/`, `references.local.md`, `.env` files, key files: none tracked (`git ls-files`).
- E-mail addresses: only the invented and licence ones in finding 3.
- User-profile paths and the account name: 0 hits.

## Remote branches that are not ancestors of `main`

13 branches on `origin` (from `git branch -r --no-merged main`). Each carries one commit that is not in `main`.
Scanned with the same patterns: no credentials, no private keys, no forbidden files. Two hits were harmless: the
placeholder URL of finding 2 (`backup/2026-11-20/memory-index`) and `fixture@example.invalid` in
`codex/a-artifact-commit-projection` and `codex/a-git-artifact-proof`. Delete all 13 on GitHub before
publication, as planned.

```text
origin/backup/2026-11-20/app-test-workload
origin/backup/2026-11-20/handover-policy
origin/backup/2026-11-20/handover-recipient
origin/backup/2026-11-20/interaction-memory-host
origin/backup/2026-11-20/linux-cli-host
origin/backup/2026-11-20/linux-cli-recorder
origin/backup/2026-11-20/memory-index
origin/backup/2026-11-20/readback-first-line-observation
origin/backup/2026-11-20/replay-kit-tooling
origin/codex/a-artifact-commit-projection
origin/codex/a-git-artifact-proof
origin/codex/d-handover-recording
origin/codex/d-ux-round2
```

The other 17 remote heads are `main` and 16 branches whose tip is already an ancestor of `main`
(`git branch -r --merged main`; `git ls-remote --heads origin` lists 30 heads in all). They add nothing to what `main` contains.

## Not run

- `gitleaks` and `trufflehog` (not installed).
- Any scan of images, of GitHub issues, pull requests or Actions logs, or of other clones of the repository.

## Corrections after the independent check

A second agent re-scanned the history with its own patterns. It found no credential either, and
it corrected this record in five places:

- **Commit metadata was not in scope above.** Every commit on `main` carries the owner's
  personal e-mail address as author and committer. Publishing the full history makes that
  address public in `git log` and in GitHub's patch views. This is not a secret. It is
  personal data, and the choice is the owner's: accept it, or rewrite the history to a
  no-reply address before the first public push.
- **Commit messages were not scanned above**, only added lines. The independent scan of the
  messages found no credential. The three newest messages carry a `Claude-Session` link. The
  link is access-controlled, and it becomes a public identifier.
- **The account-name findings are one class, not two.** All 17 lines, in 9 paths, are Windows
  user-profile paths. They exist in history only.
- The Windows account name is a substring of the owner's public GitHub handle, so those paths
  reveal nothing that the repository address does not.
- The e-mail hit count in the table is approximate; every hit is a fixture address, an SSH
  prefix or a licence-notice contact.

The verdict stands for file contents: no credential, key, token or forbidden file. The
commit-metadata address is the one open decision.