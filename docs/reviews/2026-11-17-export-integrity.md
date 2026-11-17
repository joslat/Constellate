# A4: exported vault digest framing

A4 was reopened within B7 after a real file-set counterexample bypassed the old export conflict
check. Removing exported notes and folding their path/NUL/content encoding into `.gitignore`
produced the same unframed hash and incorrectly allowed publication. Owner original31908 ended
exit1, with1passed/1failed,10.5655seconds; the behavioral RED is retained in vault-frame-red.trx.

## Isolated repair and reviews

Owner commit `f6fdb95e42476515b369446438ff9348a9eec49f` changes exactly three paths:
MindExport.cs (MindHashAsync only), ReviewRegressionTests.cs and MindExportIntegrity.md. It
normalizes path separators, keeps exact file bytes and uses the already reviewed framed digest.
There is no unframed compatibility fallback: old checkpoint mismatches take the existing
Conflict path. Other migration/recovery/options changes are excluded.

Independent correctness (`contract_tool_review`) and design (`lifecycle_design_review`) reviews
close the immutable commit with no required findings. They verify scope/whitespace, failure
safety, reuse and the actual legacy-API regression's conflict/config/deleted-note assertions.
Neither reviewer runs tests, native processes or edits files.

## Main verification

Root cherry-picks only this repair as `1da37fa9aa471de94cffe91b3510ac07a63c7c15` after the reviewed
source API is on Main. The schema and transaction core are not part of this integration.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~RealLedgerFlowTests --logger "console;verbosity=minimal"
./demo/replay.ps1 -Verify -Moment Passing
```

Original52815 runs the two test commands sequentially and terminates exit0: Store75/0/0 in
25seconds and actual HTTP/MCP-to-Relate Host3/0/0 in5seconds. Original79640 replay exits0:
21committed/Applied authored events, onlychat-1 stale, expected passing24-row check and exact
sentence/provenance, UI uninitialized. Exact child41588 is absent in Root's owner-context check.
The replay executes no harness or recovery check.

A4 remains in review until corrected-source platform verification. Main's last full local suite
is the earlier composer checkpoint's1,498 tests; targeted checks above are not a new solution
total. Core schema2, source-bound publication, actual Copilot and native UI remain outside this
repair's acceptance.

Reviewed source/A4 code and the independent test-only fixture correction are pushed through
`74bffed51039b3fa12c1d6c727a49a768fbf18ed`. Original
[CI44013107870](https://github.com/joslat/Constellate/actions/runs/44013107870), attempt1, is live:
Windows133804540633, macOS133804540627 and Linux133804540360. All three pass freshness; retain
these original jobs through terminal results. No new all-platform or full-solution result is claimed.

All original jobs then complete successfully. Root decodes the exact74bffed source SHA, build,
freshness and every suite from each job: all11suites/1,509passed/0failed/0skipped on each OS,
including Store75, Contracts169, Host208 and Recorder585. Windows additionally passes58/58
initialization diagnostics. Run44013107870 attempt1 is completed/success. A4's repair gate closes;
the old Linux failure remains historical evidence, with its scheduling cause unconfirmed.

This platform proof also accepts the guarded None/composer prerequisite and reviewed source API.
It excludes the newer shared-pointer correction and isolated Core/App/Host adapters; those still
need their own integrated verification before full B7 acceptance.
