# E actual exporter summaries: prerequisite validation

Author plan_scope_review, fixture-and-checks worktree based on55dd4cf. Exactly four modified files:
SourceRecoveryExperiment.cs, ObservedSourceBuild.cs, LiveSourceRecovery.md and SourceRecoveryTests.cs.
Independent correctness contract_design_review and design lifecycle_design_review closed with no
required findings. They inspected source/tests/docs and whitespace; neither reran the owner's
tests or executed SDK/model/UI actions.

## Problem and behavior

The runner previously accepted a stable constant or malformed exporter summary. An exporter that
always returned the expected24-row string could pass its control prerequisite even though it did
not summarize the supplied rows. This could obscure the independent control in the live story.

The fixed private control worker now actually calls the observed exporter on empty input and a
reversed three-row subset (IDs24,23,22), as well as all24 rows. The parent compares those actual
strings, the repeated all-input control and the recovered-row summary with the approved exact
format over the corresponding supplied or independently read durable rows. The existing pure
formatter is an ordinal oracle only; results retain the observed strings. Invalid/missing control
output throws InvalidDataException before any RecoveryMeasurement is constructed. It does not
become a false importer check, a replacement exporter or canonical source fallback.

Byte/artifact/worker digest and PID binding, bounds, timeout/cancellation and existing cleanup
remain unchanged. Optional private receipt fields fail closed when absent in the required control
receipt. No public contract, endpoint, command surface, database writer or dependency was added.
These representative probes do not prove arbitrary exporter correctness; trusted-source review
and actual-input checks remain required. The implementation stays a trusted local fixture.

## Regression evidence

Before production changes, five malformed/false/constant-output cases failed because the expected
exception was absent. A stronger set then reproduced three failures, including constant24 on an
R2/all24 recovery and a false subset summary. The final twelve new cases cover both constant24
importers, subset order, malformed spacing/count/extrema/newline, wrong recovered23-row output,
unstable repeated control and valid empty/unordered durable rows.

Owner commands:

```powershell
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~ConstantTwentyFourSummary|FullyQualifiedName~InvalidControlSummary|FullyQualifiedName~ActualExporterSummary|FullyQualifiedName~RepeatedAllInputControl|FullyQualifiedName~AllInputAndEmptySummaries|FullyQualifiedName~CorrectControlProbes" --logger "console;verbosity=minimal"
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
git diff --check
```

Affected12 passed/0 failed/0 skipped, exit0,36seconds. Full fixture38 passed/0 failed/0 skipped,
exit0,1minute17seconds, including the10 unchanged canonical cases. Whitespace/scope guards pass.
No actual model-produced source, SDK session, host/ledger integration, UI or new CI ran for this
candidate. Author commit b0814d6 is integrated in f045a55 with reviewed C diagnostics. Coordinator
ran `dotnet test Constellate.slnx -c Release --no-restore --verbosity quiet`: exit0,670 passed/
0 failed/0 skipped across all11 suites. Fixture38 takes1minute18seconds. Actual model-source
integration and new cross-platform CI for this correction remain unrun; the live story stays open.
