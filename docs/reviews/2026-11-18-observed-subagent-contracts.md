# Observed sub-agent contract review

18 November 2026. Scope: SG1/SG2 contract-only increment following the accepted actual LIVE
phase. Root authored the amendment, validation/binding code and 31 new behavioral cases.
Store, Host, Recorder and App implementation/acceptance are downstream work, not established here.

## Correctness

Independent reviewer contract_event_review initially closed with no required findings. Scope:
EventContext.cs, SceneEventValidation.cs, SceneEventValidation.Runs.cs, Ledger.md,
RunObservationTests.cs and contract-decisions-subagents.md. The review checked closed grammar,
trusted scope/member binding, Observed/Runs authority including All, explicit public source mask,
legacy raw-only behavior and receipt invariants assigned to the later Store increment.
The reviewer independently read the initial terminal TRX and confirmed280 passed including31 cases.
That closure was superseded for the legacy Run-bearing compatibility finding below. Final
correctness re-review is now closed with no required findings: the discriminator correction
and final288-test evidence were reviewed together.

## Design

Independent lifecycle_design_review found required Medium M1: before this amendment a raw
RunStarted payload such as `{"Run":{"id":"legacy-group"}}` was legal. Selecting new strict
validation by mere Run presence rejected that old record during serialization/replay, before
raw-only metadata could protect it. The known21/132 stories have no Run events, but the broader
compatibility promise still required a fix.

Root replaced that selection with explicit `runProtocol:"observed-subagents-v1"` on new events.
Unmarked historical Run-bearing payloads remain raw-only and round-trip. Five exact legacy
regressions and three invalid-discriminator/incomplete-grammar cases were added. Contracts now
pass288/0/0. Final independent design review is closed with no remaining required findings.
The reviewer independently read288passed/0non-passed, including39newcases, and verified the
reviewed source. Trusted binding remains separate from payload authority; a small partial
validator adds no framework or new store operation. Derived grouping and response observations
preserve the design without inventing native parentage or task outcomes.

M1 is resolved. This accepts SG1/SG2 for downstream implementation; it does not accept C10/D12
or any whole track. Both final reviews combine source and test evidence without an extra
runner/pin approval round.

## Verification

Root ran on current Windows, terminal exit0:

```powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore -m:1 --logger "trx;LogFileName=subagent-contracts-v2.trx" --results-directory .relate/subagents/contracts-v2 --logger "console;verbosity=minimal"
```

Output: Passed288, Failed0, Skipped0; test duration87ms. Both Contracts and its test project
compiled; no warnings/errors were printed. Private TRX is
`.relate/subagents/contracts-v2/subagent-contracts-v2.trx`. The earlier v1/280 pass is retained.
`git diff --check` passed.
Progress generation/check passed with8tracks/73milestones; historical whole-solution baseline
remains1984 and is not relabelled as a new-source whole-solution pass.

Not run: downstream Store/Host/Recorder/App tests or integration, new actual model capture,
native UI, current macOS/Linux or hosted Actions. The actual132-event recording, authored story
and seed were not edited. No reference source was copied/adapted, and no reference project ran.
