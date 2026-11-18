# Nullable allowance observations

18November2026. F5-A starts from779c49df. This supports percentage-only vendor reports without
inventing request counts, unlimited status, overage or permissions. It is part of the active
budget/hand-over phase; whole F5 and track F remain open.

## Component reviews

The Budget owner changed the existing model/policy and added29 behavioral cases. Freeze
`1276F9CD2FECE70D8FACE80E067DC4E1640FD8FE723D3C39EAF272B7EA75A2DD`
pins exactly three files. Both independent correctness/design reviewers closed with no required
findings. They checked null versus literal zero/false, every present numeric bound, tightest-window
selection and80% threshold, known-count delta prerequisites, acquisition/reset guards, retained
strict Copilot parsing, unchanged eight existing files and stable pre/post source hashes.

The saved component command was:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore -m:1 --logger 'trx;LogFileName=budget-tests-v1.trx' --results-directory .relate/f5-a --logger 'console;verbosity=minimal'
dotnet build src/Constellate.Budget/Constellate.Budget.csproj -c Release --no-restore -m:1
```

Observed exit0:101passed/0failed/0skipped (29new,72existing),848ms. The completed TRX has101
unique results/definitions/entries and no errors/timeouts/unexecuted cases. Component build
exit0:0warnings/0errors,1.01s. No manufactured behavior RED is claimed for a new nullable API.

## Coordinated App integration

Root copied the exact reviewed Budget files for integration and changed only App allowance
formatting plus its existing allowance tests. Missing percentages have no percent suffix;
missing counters, overage and flags say “not reported.” Literal zero/false retain their visible
values. Three new headless cases cover a missing or percentage-only window and literal zero/false,
including unchanged canonical ledger events. This does not enable Claude/Codex account readers.

Verification is retained in `.relate/budget-readers/nullable-integration-v1`. The current solution
build passed with0warnings/0errors,26.88s. The integrated Budget suite passed101/0/0,822ms.
App allowance tests passed25/0/0,1m52s, including all three new cases. Both independent integration
reviews closed with no required findings. The five source hashes stayed identical before/after
the original verification command (terminal exit0). The App TRX hash is
`C81507AFE939CE99B6A2E574ACA3A239AE3E6E9670D1E8E6EE15503391D94A42`.
The nullable model and its App compatibility are accepted together as one buildable increment.

```powershell
dotnet build Constellate.slnx -c Release --nologo
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-build --nologo --logger 'trx;LogFileName=budget.trx' --results-directory .relate/budget-readers/nullable-integration-v1
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --nologo --filter 'FullyQualifiedName~Constellate.App.Tests.AllowanceTests' --logger 'trx;LogFileName=app.trx' --results-directory .relate/budget-readers/nullable-integration-v1
```

No native desktop UI, model, quota/account request, login, reset spending, paid-usage change,
hosted CI, current macOS/Linux run or current complete solution test suite ran for this increment.
