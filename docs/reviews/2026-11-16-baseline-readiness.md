# Integration-baseline readiness

16 November 2026. Read-only preparation while the P1-P9 contract approval is pending.
The previous goal turn made progress by creating execution rules, the goal, briefs, milestone
slices and a reviewed decision package. This continuation revalidated the approval boundary and
collected new evidence needed before implementation worktrees can be created.

## Findings

- Current tracked baseline is `61127d0 Initial commit`, with one tracked file (the existing LICENSE).
- The inventory contained 180 candidate untracked files before this report was added. The design,
  scaffold, contracts and execution documents therefore need an explicit integration baseline;
  creating worktrees from the current commit would omit them.
- Repository ignore rules exclude references.local.md, the downloaded Relate executable/checksum,
  both lab databases and the temporary audit artifacts.
- No candidate path matched the forbidden/private-path or generated/runtime-file name checks.
  This is a filename inventory, not proof about every file's contents.
- Git reported that the sandbox could not read the user's global ignore file. The repository's
  observed ignore matches above succeeded; recheck in the normal Git context before committing.
- The contract package still says proposed, not approved. There is no user answer approving it.

## Next action

After explicit approval, apply only the agreed contract changes, validate/review them, inspect
and commit the intended baseline, then create track-owned worktrees from it. Do not infer contract
approval from the goal continuation. No implementation can safely bypass that human decision.

## Ran

From the repository root:

````powershell
$ErrorActionPreference = 'Stop'
Write-Output 'Current tracked baseline:'
git log -1 --format='%h %s'
$tracked = @(git ls-files)
$pending = @(git ls-files --others --exclude-standard)
Write-Output "Tracked files: $($tracked.Count)"
Write-Output "Candidate untracked files: $($pending.Count)"
Write-Output 'Candidate files by top-level folder:'
$pending | Group-Object { ($_ -split '/')[0] } | Sort-Object Name | ForEach-Object { Write-Output "$($_.Name): $($_.Count)" }
$privatePaths = @($pending | Where-Object { $_ -match '(^|/)(\.relate|\.aws|\.codex|\.agents|secrets?|credentials?|traces|transcripts?)(/|$)|references\.local\.md$|(^|/)\.env($|\.)|\.(auth-token|key|pem|pfx|p12)$' })
$generatedFiles = @($pending | Where-Object { $_ -match '(^|/)(bin|obj|TestResults|artifacts)(/|$)|\.(exe|dll|rl|log)$' })
if ($privatePaths.Count -gt 0) { Write-Output 'Private-path candidates require review:'; $privatePaths } else { Write-Output 'PASS: no forbidden/private path names in candidate baseline.' }
if ($generatedFiles.Count -gt 0) { Write-Output 'Generated/runtime candidates require review:'; $generatedFiles } else { Write-Output 'PASS: no generated/runtime binaries, stores or logs in candidate baseline.' }
Write-Output 'Ignore rules for local reference index, executable, checksum and databases:'
git check-ignore references.local.md lab/09-agentmemory-on-relate/relate.exe lab/09-agentmemory-on-relate/SHA256SUMS lab/09-agentmemory-on-relate/db lab/09-agentmemory-on-relate/db-am artifacts/contract-audit/Program.cs
Write-Output 'Tracked protected-path baseline:'
$tracked | Where-Object { $_ -match '^src/Constellate.Contracts/|^demo/(seed\.cypher|checkpoint-story\.events\.jsonl)$' }
Write-Output 'Contract approval status:'
rg -n 'Status: proposed|Await an explicit response' docs/contract-decisions-v1.md docs/execution-plan.md
Write-Output 'No Git index, commit, worktree, source or protected-file mutation was performed.'
````

Exit code: 0. The recorded warnings use `<user-profile>` for the Windows home directory.

```text
Current tracked baseline:
61127d0 Initial commit
warning: unable to access '<user-profile>/.config/git/ignore': Permission denied
Tracked files: 1
Candidate untracked files: 180
Candidate files by top-level folder:
.github: 1
.gitignore: 1
AGENTS.md: 1
CLAUDE.md: 1
Constellate.slnx: 1
demo: 3
Directory.Build.props: 1
docs: 87
fixture: 1
global.json: 1
lab: 44
README.md: 1
src: 15
tests: 21
tools: 1
PASS: no forbidden/private path names in candidate baseline.
PASS: no generated/runtime binaries, stores or logs in candidate baseline.
Ignore rules for local reference index, executable, checksum and databases:
warning: unable to access '<user-profile>/.config/git/ignore': Permission denied
references.local.md
lab/09-agentmemory-on-relate/relate.exe
lab/09-agentmemory-on-relate/SHA256SUMS
lab/09-agentmemory-on-relate/db
lab/09-agentmemory-on-relate/db-am
artifacts/contract-audit/Program.cs
Tracked protected-path baseline:
Contract approval status:
docs/execution-plan.md:67:The P1-P9 approval question has been presented to the user. Await an explicit response before
docs/contract-decisions-v1.md:3:16 November 2026. Status: proposed, not approved. No protected file has been changed.
No Git index, commit, worktree, source or protected-file mutation was performed.
```

## Not run

No commit, index change, worktree creation, protected-file change, build, test, live harness run,
reference-project execution or implementation track ran. This continuation changes only this
preparation report and the execution tracker. The goal remains active; contract approval is pending.
