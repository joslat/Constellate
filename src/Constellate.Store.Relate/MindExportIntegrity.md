# Export file-set digest integrity

This narrow A4 repair reuses the reviewed source digest framing in the existing exporter's
`MindHashAsync`. The previous path/NUL/content concatenation allowed deleting Markdown notes
and appending their exact path/content bytes to `.gitignore` to retain the same digest. Actual
owned recovery then incorrectly returned `Succeeded` and recreated the deleted notes.

The new digest binds its domain, file count, each UTF-8 path length and each content length.
Paths remain ordinally ordered and file bytes remain exact. It changes no export authority,
file selection, schema, options, source binding or publication choreography. A persisted old
unframed hash cannot establish equality with the new digest; conflicting recovery preserves
the existing vault. Full source-bound publication/reconciliation remains separate B7 work.

The independent regression uses only existing TestStore/export and IMindStore operations. It
performs an actual owned export, collapses its notes into configuration bytes, resets the
original approval's pending intent and requires Conflict, unchanged configuration and no
recreated notes. It needs no Core options, lifecycle API or schema2 runtime behavior.

Original `31908` at the regression's former Core-test location exited1:1passed/1failed,
10.5655s; the collision returned Succeeded instead of Conflict. After framing, focused Core
`16965` passed19/0/0 in1.5302min and full Store `48328` passed90/0/0 in1.5089min, both against
the then-current Core WIP build. These are not isolated Main evidence.

The regression was then moved to `ReviewRegressionTests`, using its existing legacy helpers:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~ReviewRegressionTests.VaultRecoveryCannotConfuse --logger "console;verbosity=normal" --logger "trx;LogFileName=export-integrity-isolated-test.trx" --results-directory .relate/core-review-results
```

Direct terminal `01be0f` exited0:1passed/0failed/0skipped,5.3475s. Compilation still included
uncommitted Core WIP; isolated Main application/verification is owned by Root. The partial
commit contains only the hash-method hunk, this regression and this note. Core recovery/source
guards, test-factory adaptations, schema and transaction work are excluded. No SDK/model,
generated-source execution, UI, reference project or actual Root vault action ran.
