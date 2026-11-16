# Fixture and check recorder, initial Gate 1 increment

Implementation 5310082 owns fixture/CheckpointLab, Checks and its tests. Separate compiled R1/R2
sources run in worker processes against flushed fixture-output snapshots. R1 advances cursor
before row insertion; stopping at row17 and resuming leaves 23 rows, missing17. R2 replaces one
snapshot containing row and cursor, recovers24 exactly once. This is experimental import output,
not another ledger database. Durability covers process interruption, not power loss.

Independent correctness reviewer plan_scope_review found three issues: raw-only/202/missing
projection receipts accepted, artifact-event identity substitution, and invented agent FileWritten
provenance from a check-time source snapshot. Fixed by requiring HTTP200 with explicit applied
metadata and posting only /checks for an already registered immutable artifact. Full digest and
local source are checked before send. Removing /events removes its substitution/fabrication
surface. Four focused regressions failed before fixes; all13 Checks tests passed afterward.
Independent design reviewer contract_tool_review accepted the component boundaries and confirmed
the same projection finding. Both re-reviews accepted with no remaining material findings in scope.

Coordinator integration commands, run from the main checkout:

```
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release
Passed! Failed:0, Passed:10, Skipped:0, exit0.
dotnet test tests/Constellate.Checks.Tests/Constellate.Checks.Tests.csproj -c Release
Passed! Failed:0, Passed:13, Skipped:0, exit0.
```

Implementation worker also ran:

```
dotnet fixture/CheckpointLab/bin/Release/net10.0/CheckpointLab.dll check r1 fixture/CheckpointLab/.runs
exit1; worker interruption17, resume0; rowCount23, cursor24, missing[17], no duplicates/wrong payloads.
dotnet fixture/CheckpointLab/bin/Release/net10.0/CheckpointLab.dll check r2 fixture/CheckpointLab/.runs
exit0; worker interruption17, resume0; rowCount24, cursor24, missing[], no duplicates/wrong payloads.
```

Observed source SHA256: R1 065a1d17e446809b28beca1d798c767799fb6c717b03c37cc6ee78fb0c37250f;
R2 385cad4f649cfdf1493ea4509baaf62f358705de8071f9370d733ef25be358bd;
unchanged exporter f44c803e9cdc587368e4716481ccfd46674207cf610dd2eee0b843320f6d5cdd.
The runner verifies copied source snapshots against embedded compiled-source bytes.

Not run: real HTTP host/Relate receipts, full integrated story, macOS/Linux or Gate2 AgentEval.
This increment is reviewed and integrated; whole-track acceptance still requires those dependencies.
No reference code was copied, built or run. The earlier kit brief was consulted read-only.
