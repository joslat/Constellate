# Exact Relate writer-sidecar ignore

## Observed problem and correction

The checksum-pinned1.0.1 private-copy experiment creates `.cypherlite.writer` alongside the
already known engine cache and lock. Workspace initialization generated `.cypherlite/` and
`*.lock` ignores only, leaving this engine lease file eligible for Git. This violates the
existing engine-data exclusion policy; it is part of B7 startup, not a later addition.

Root adds the exact `.cypherlite.writer` line to generated `.mind/.gitignore` and to this
repository's committed ignore policy. No broader prefix or Markdown pattern is introduced.
Existing user comments, CRLF and entries remain preserved; repeated initialization is unchanged.
No Root initialization, engine open, ACL repair or actual ledger write runs for this correction.

## Regression and focused checks

The new owned-repository test uses actual `git check-ignore` and `git ls-files` to require the
exact sidecar be ignored while `rule.md` and `.cypherlite.writer.md` remain visible. It also
requires a second initialization plan to make0changes. The fixture Git helper now returns its
already captured stdout so the test can assert actual Git visibility without another helper.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~InitIgnoresExactEngineWriterSidecarButKeepsRuleNotesVisibleToGit --logger "console;verbosity=minimal"
```

Original23232 terminates exit1:1failed/0passed/0skipped (chunk95feae), at the exact
`check-ignore` assertion before the production correction. Fixture setup itself succeeds.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~WorkspaceInitializationTests --logger "console;verbosity=minimal"
```

After correction, original38653 terminates exit0:52passed/0failed/0skipped,15seconds
(chunkff0fbd). This includes the visibility regression and existing preservation/idempotence cases.

## Independent reviews and integration

Correctness (`contract_tool_review`) and design (`lifecycle_design_review`) independently close
the frozen three-path source/test/ignore diff with no required findings. All supplied hashes match:

| File | SHA256 |
|---|---|
| WorkspaceConfiguration.cs |7EEC7156594FFC323C67EBD0B6AAF38070218ED42E86D7ABA4A551A006BACA3E |
| WorkspaceInitializationTests.cs |3D4BFCA42CE975103C150F312591A5E9EBC85020C4669D6D01508CB27D832489 |
| .mind/.gitignore |98442890E7579EE9D907B09815099616DD61170F6E870AA874C8D25710C6F9A4 |

Both reviews cover exact-name scope, actual Git visibility, CRLF/user-comment preservation,
idempotence and unchanged fixture process settlement. Neither reviewer edits or executes tests,
native engine, ACL, model or UI actions. Publication and binding algorithms are unchanged.

Root runs the integrated solution command below as original60147 against the reviewed source
committed at3f7adcdf4f269cccd1211d3a069066aad4cb38c7. The original operation terminates exit0:
all 11 suites, 1,447 passed, 0 failed, 0 skipped. Host increases from194 to195; other suite counts
remain unchanged. Memory's one test is still a scaffold, not feature acceptance.

```powershell
dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"
```

Root then runs `./demo/replay.ps1 -Verify -Moment Passing` as original30295, terminal exit0.
Decoded output has21committed/Applied authored events, onlychat-1 stale, the expected passing
24-row check and exact sentence/provenance, and `UiInitialized=false`. Exact child75588 is absent
in the owner-context CIM check. This is authored replay; it executes no recovery check or harness.

New changed-source platform verification remains next. No loader, actual Copilot or full B7
acceptance is claimed. No original source, Root ACL/init or UI action runs for this correction.

Reviewed source and evidence are pushed througha7207de1ac232c5668cb41fff3273f9b791294ee to
the already-approved private main branch. Original
[CI44004740873](https://github.com/joslat/Constellate/actions/runs/44004740873), attempt1, is
in progress at that exact SHA. Its original jobs are Windows133777201869, macOS133777201932
and Linux133777201584. All three have passed dashboard freshness; platform test results remain
pending. Retain these jobs rather than launch another run because live logs are unavailable.

All original jobs then complete successfully. Root decodes each job log and verifies the exact
source SHA, build/freshness and all 11 suites: 1,447 passed, 0 failed, 0 skipped on each OS,
including Contracts131 and Host195. Windows separately reports58/58 initialization diagnostics
passed. Run44004740873 attempt1 is completed/success at exacta7207de. This closes the writer-ignore
slice's platform acceptance; newer None/composer and Store source/runtime candidates remain separate.
