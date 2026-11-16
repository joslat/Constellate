# Approved contract application: commands and evidence

16 November 2026. P1-P9 approved; standing autonomous build authority recorded in
[build-authority.md](../build-authority.md). The goal's amended objective was verified active
through the native goal tool after the documented [thread/goal/set API](https://learn.chatgpt.com/docs/app-server)
was used at the user's explicit request. No raw goal database files were edited.

## Goal amendment

The tool's status-only update interface cannot amend objective text. The local documented stdio
app-server API applied the requested objective and active status; native get_goal independently
confirmed the amended authority and active state. Previous accounting was captured by the client:

```text
Previous goal status: blocked; prior usage: 229315 tokens, 1199 seconds.
PASS: goal objective amended (2441 characters) and status active.
PASS: standing autonomy, contract amendments and track/task replanning are explicitly included.
The documented goal API resets usage accounting when the objective changes; previous usage is recorded above.
```

The API documentation notes accounting replacement behavior; the native readback retained prior
usage in its returned accounting. Goal completion is not claimed. The objective includes the
user's actual delegation and references the execution rules and authority record.

## Contract / solution commands

````powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release
````

Exit code: 0.

```text
  Determining projects to restore...
  All projects are up-to-date for restore.
  Constellate.Contracts -> C:\git\joslat\Constellate\src\Constellate.Contracts\bin\Release\net10.0\Constellate.Contracts.dll
  Constellate.Contracts.Tests -> C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll
Test run for C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.

Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 117 ms - Constellate.Contracts.Tests.dll (net10.0)
```

````powershell
$ErrorActionPreference = 'Stop'
$binary = 'lab/09-agentmemory-on-relate/relate.exe'
$hash = (Get-FileHash -LiteralPath $binary -Algorithm SHA256).Hash
if ($hash -ne '08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A') { throw 'Pinned Relate binary checksum differs.' }
New-Item -ItemType Directory -Path 'artifacts/contract-schema' -Force | Out-Null
cmd /c "lab\09-agentmemory-on-relate\relate.exe query -d artifacts\contract-schema\store < src\Constellate.Contracts\schema.cypher"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Output 'Schema v1 applied to the isolated contract-validation store.'
````

Exit code: 0.

```text
relate collects anonymous usage metrics; disable anytime: relate telemetry off
timings:
  {"elapsed_ms":2.5531,"execute_ms":2.1869,"lex_parse_ms":0.0040999999999999995,"lower_ms":0.0021,"parse_ms":0.3523,"plan_ms":0.0015,"result_generation_ms":0.0015,"rewrite_ms":0.0003}
planCache:
  miss
timings:
  {"elapsed_ms":0.6669999999999999,"execute_ms":0.6026,"lex_parse_ms":0.0027,"lower_ms":0.0012,"parse_ms":0.06219999999999999,"plan_ms":0.0006,"result_generation_ms":0.0003,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
timings:
  {"elapsed_ms":0.5584,"execute_ms":0.4657,"lex_parse_ms":0.0098,"lower_ms":0.003,"parse_ms":0.0903,"plan_ms":0.0009,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.0006}
planCache:
  miss
timings:
  {"elapsed_ms":0.5514,"execute_ms":0.5096999999999999,"lex_parse_ms":0.0023,"lower_ms":0.0007999999999999999,"parse_ms":0.0399,"plan_ms":0.0007,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
timings:
  {"elapsed_ms":0.5159,"execute_ms":0.46759999999999996,"lex_parse_ms":0.0027,"lower_ms":0.0009,"parse_ms":0.0463,"plan_ms":0.0006,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
timings:
  {"elapsed_ms":0.5603,"execute_ms":0.4823,"lex_parse_ms":0.0086,"lower_ms":0.0015,"parse_ms":0.0758,"plan_ms":0.0007,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
timings:
  {"elapsed_ms":0.5496,"execute_ms":0.4939,"lex_parse_ms":0.0058000000000000005,"lower_ms":0.001,"parse_ms":0.0536,"plan_ms":0.0007,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.0003}
planCache:
  miss
timings:
  {"elapsed_ms":0.4707,"execute_ms":0.4177,"lex_parse_ms":0.0027,"lower_ms":0.001,"parse_ms":0.0511,"plan_ms":0.0007999999999999999,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
timings:
  {"elapsed_ms":0.6932,"execute_ms":0.6053000000000001,"lex_parse_ms":0.022799999999999997,"lower_ms":0.0042,"parse_ms":0.0772,"plan_ms":0.0036,"result_generation_ms":0.0003,"rewrite_ms":0.00039999999999999996}
planCache:
  miss
timings:
  {"elapsed_ms":0.5868,"execute_ms":0.5385,"lex_parse_ms":0.0027,"lower_ms":0.0011,"parse_ms":0.0463,"plan_ms":0.0007,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
timings:
  {"elapsed_ms":0.5381,"execute_ms":0.49030000000000007,"lex_parse_ms":0.0026,"lower_ms":0.0009,"parse_ms":0.0458,"plan_ms":0.0006,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
timings:
  {"elapsed_ms":0.5625,"execute_ms":0.5189,"lex_parse_ms":0.0027,"lower_ms":0.0011,"parse_ms":0.0419,"plan_ms":0.0007,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
timings:
  {"elapsed_ms":0.5413,"execute_ms":0.49470000000000003,"lex_parse_ms":0.003,"lower_ms":0.001,"parse_ms":0.0448,"plan_ms":0.0006,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
timings:
  {"elapsed_ms":1.0005000000000002,"execute_ms":0.7424000000000001,"lex_parse_ms":0.0058000000000000005,"lower_ms":0.0076,"parse_ms":0.25070000000000003,"plan_ms":0.0033,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.00039999999999999996}
planCache:
  miss
Schema v1 applied to the isolated contract-validation store.
```

````powershell
dotnet build Constellate.slnx -c Release --no-restore
````

Exit code: 0.

```text
  Constellate.Contracts -> C:\git\joslat\Constellate\src\Constellate.Contracts\bin\Release\net10.0\Constellate.Contracts.dll
  Constellate.Memory -> C:\git\joslat\Constellate\src\Constellate.Memory\bin\Release\net10.0\Constellate.Memory.dll
  Constellate.Recorder.Ahp -> C:\git\joslat\Constellate\src\Constellate.Recorder.Ahp\bin\Release\net10.0\Constellate.Recorder.Ahp.dll
  Constellate.Recorder.Hooks -> C:\git\joslat\Constellate\src\Constellate.Recorder.Hooks\bin\Release\net10.0\Constellate.Recorder.Hooks.dll
  Constellate.Checks -> C:\git\joslat\Constellate\src\Constellate.Checks\bin\Release\net10.0\Constellate.Checks.dll
  Constellate.Mind -> C:\git\joslat\Constellate\src\Constellate.Mind\bin\Release\net10.0\Constellate.Mind.dll
  Constellate.Contracts.Tests -> C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll
  Constellate.Store.Relate -> C:\git\joslat\Constellate\src\Constellate.Store.Relate\bin\Release\net10.0\Constellate.Store.Relate.dll
  Constellate.Budget -> C:\git\joslat\Constellate\src\Constellate.Budget\bin\Release\net10.0\Constellate.Budget.dll
  Constellate.App -> C:\git\joslat\Constellate\src\Constellate.App\bin\Release\net10.0\Constellate.App.dll
  Constellate.Mind.Host -> C:\git\joslat\Constellate\src\Constellate.Mind.Host\bin\Release\net10.0\Constellate.Mind.Host.dll
  Constellate.Checks.Tests -> C:\git\joslat\Constellate\tests\Constellate.Checks.Tests\bin\Release\net10.0\Constellate.Checks.Tests.dll
  Constellate.Recorder.Ahp.Tests -> C:\git\joslat\Constellate\tests\Constellate.Recorder.Ahp.Tests\bin\Release\net10.0\Constellate.Recorder.Ahp.Tests.dll
  Constellate.Memory.Tests -> C:\git\joslat\Constellate\tests\Constellate.Memory.Tests\bin\Release\net10.0\Constellate.Memory.Tests.dll
  Constellate.App.Tests -> C:\git\joslat\Constellate\tests\Constellate.App.Tests\bin\Release\net10.0\Constellate.App.Tests.dll
  Constellate.Mind.Host.Tests -> C:\git\joslat\Constellate\tests\Constellate.Mind.Host.Tests\bin\Release\net10.0\Constellate.Mind.Host.Tests.dll
  Constellate.Recorder.Hooks.Tests -> C:\git\joslat\Constellate\tests\Constellate.Recorder.Hooks.Tests\bin\Release\net10.0\Constellate.Recorder.Hooks.Tests.dll
  Constellate.Mind.Tests -> C:\git\joslat\Constellate\tests\Constellate.Mind.Tests\bin\Release\net10.0\Constellate.Mind.Tests.dll
  Constellate.Budget.Tests -> C:\git\joslat\Constellate\tests\Constellate.Budget.Tests\bin\Release\net10.0\Constellate.Budget.Tests.dll
  Constellate.Store.Relate.Tests -> C:\git\joslat\Constellate\tests\Constellate.Store.Relate.Tests\bin\Release\net10.0\Constellate.Store.Relate.Tests.dll

Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:03.03
```

````powershell
dotnet test Constellate.slnx -c Release --no-build
````

Exit code: 0.

```text
Test run for C:\git\joslat\Constellate\tests\Constellate.App.Tests\bin\Release\net10.0\Constellate.App.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Checks.Tests\bin\Release\net10.0\Constellate.Checks.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Budget.Tests\bin\Release\net10.0\Constellate.Budget.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Mind.Host.Tests\bin\Release\net10.0\Constellate.Mind.Host.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Memory.Tests\bin\Release\net10.0\Constellate.Memory.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Store.Relate.Tests\bin\Release\net10.0\Constellate.Store.Relate.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Recorder.Ahp.Tests\bin\Release\net10.0\Constellate.Recorder.Ahp.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Recorder.Hooks.Tests\bin\Release\net10.0\Constellate.Recorder.Hooks.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Mind.Tests\bin\Release\net10.0\Constellate.Mind.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
[xUnit.net 00:00:00.21]     Constellate.Store.Relate.Tests.CheckpointStoryTests.ReplayIntoEmptyStoreMatchesSeedGraphAndHeadlineQueries [SKIP]

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 19 ms - Constellate.App.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 8 ms - Constellate.Checks.Tests.dll (net10.0)
  Skipped Constellate.Store.Relate.Tests.CheckpointStoryTests.ReplayIntoEmptyStoreMatchesSeedGraphAndHeadlineQueries [1 ms]


Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 16 ms - Constellate.Memory.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     1, Total:     2, Duration: 26 ms - Constellate.Store.Relate.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 23 ms - Constellate.Recorder.Ahp.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 24 ms - Constellate.Mind.Host.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 19 ms - Constellate.Budget.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 5 ms - Constellate.Recorder.Hooks.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 17 ms - Constellate.Mind.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:    33, Skipped:     0, Total:    33, Duration: 183 ms - Constellate.Contracts.Tests.dll (net10.0)
```

## Real Relate schema checks

The isolated store is artifacts/contract-schema/store, outside committed data. The binary's
SHA-256 matched the pinned release before execution. The following fixed scratch query inputs
were used (not runtime statements formed from user text):

````cypher
// source-first.cypher
CREATE (:SceneEvent {workspace:'schema-check', sourceId:'first', seq:1});
// source-conflict.cypher
CREATE (:SceneEvent {workspace:'schema-check', sourceId:'first', seq:2});
// sequence-conflict.cypher
CREATE (:SceneEvent {workspace:'schema-check', sourceId:'second', seq:1});
// version-change.cypher
MATCH (schema:ConstellateSchema {id:'constellate-ledger'}) SET schema.version = 99, schema.lastSeq = 17;
// metadata-read.cypher
MATCH (schema:ConstellateSchema {id:'constellate-ledger'}) RETURN schema.version AS version, schema.lastSeq AS lastSeq;
MATCH (e:SceneEvent) RETURN count(e) AS events;
````

````powershell
cmd /c "lab\09-agentmemory-on-relate\relate.exe query -d artifacts\contract-schema\store < artifacts\contract-schema\source-first.cypher"
````

Expected exit: 0; actual: 0.

```text
relate collects anonymous usage metrics; disable anytime: relate telemetry off
timings:
  {"elapsed_ms":3.0554,"execute_ms":2.6459,"lex_parse_ms":0.0044,"lower_ms":0.0059,"parse_ms":0.3942,"plan_ms":0.002,"result_generation_ms":0.0017000000000000001,"rewrite_ms":0.00039999999999999996}
planCache:
  miss
```

````powershell
cmd /c "lab\09-agentmemory-on-relate\relate.exe query -d artifacts\contract-schema\store < artifacts\contract-schema\source-conflict.cypher"
````

Expected exit: nonzero; actual: 1.

```text
relate collects anonymous usage metrics; disable anytime: relate telemetry off
semantic error: ConstraintValidationFailed: `scene_event_source` uniqueness
```

````powershell
cmd /c "lab\09-agentmemory-on-relate\relate.exe query -d artifacts\contract-schema\store < artifacts\contract-schema\sequence-conflict.cypher"
````

Expected exit: nonzero; actual: 1.

```text
relate collects anonymous usage metrics; disable anytime: relate telemetry off
semantic error: ConstraintValidationFailed: `scene_event_sequence` uniqueness
```

````powershell
cmd /c "lab\09-agentmemory-on-relate\relate.exe query -d artifacts\contract-schema\store < artifacts\contract-schema\version-change.cypher"
````

Expected exit: 0; actual: 0.

```text
relate collects anonymous usage metrics; disable anytime: relate telemetry off
timings:
  {"elapsed_ms":2.8988,"execute_ms":2.3614,"lex_parse_ms":0.0063999999999999994,"lower_ms":0.0097,"parse_ms":0.5166,"plan_ms":0.007,"result_generation_ms":0.0015999999999999999,"rewrite_ms":0.00039999999999999996}
planCache:
  miss
```

````powershell
cmd /c "lab\09-agentmemory-on-relate\relate.exe query -d artifacts\contract-schema\store < src\Constellate.Contracts\schema.cypher"
````

Expected exit: 0; actual: 0.

```text
relate collects anonymous usage metrics; disable anytime: relate telemetry off
timings:
  {"elapsed_ms":1.4430999999999998,"execute_ms":1.1184,"lex_parse_ms":0.0042,"lower_ms":0.002,"parse_ms":0.312,"plan_ms":0.0013,"result_generation_ms":0.0014,"rewrite_ms":0.0003}
planCache:
  miss
note: write statement 1 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.11,"execute_ms":0.0576,"lex_parse_ms":0.0027,"lower_ms":0.001,"parse_ms":0.0502,"plan_ms":0.0007,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
note: write statement 2 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.0569,"execute_ms":0.034,"lex_parse_ms":0.0018,"lower_ms":0.0007,"parse_ms":0.0219,"plan_ms":0.0005,"result_generation_ms":0.0,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
note: write statement 3 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.0424,"execute_ms":0.0268,"lex_parse_ms":0.0019,"lower_ms":0.0006,"parse_ms":0.0147,"plan_ms":0.0005,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
note: write statement 4 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.07339999999999999,"execute_ms":0.039400000000000004,"lex_parse_ms":0.0024,"lower_ms":0.0007999999999999999,"parse_ms":0.0324,"plan_ms":0.0006,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.00019999999999999998}
planCache:
note: write statement 5 of 14 changed nothing; the graph is unchanged
  miss
timings:
  {"elapsed_ms":0.0419,"execute_ms":0.027200000000000002,"lex_parse_ms":0.0019,"lower_ms":0.0006,"parse_ms":0.0138,"plan_ms":0.0005,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
note: write statement 6 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.11220000000000001,"execute_ms":0.0702,"lex_parse_ms":0.0042,"lower_ms":0.0015,"parse_ms":0.039799999999999995,"plan_ms":0.001,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.0003}
planCache:
  miss
note: write statement 7 of 14 changed nothing; the graph is unchanged
note: write statement 8 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.06609999999999999,"execute_ms":0.0462,"lex_parse_ms":0.0023,"lower_ms":0.0007999999999999999,"parse_ms":0.0188,"plan_ms":0.0006,"result_generation_ms":0.0,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
timings:
  {"elapsed_ms":0.07289999999999999,"execute_ms":0.043300000000000005,"lex_parse_ms":0.0025,"lower_ms":0.0009,"parse_ms":0.0281,"plan_ms":0.0007,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
note: write statement 9 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.0499,"execute_ms":0.032100000000000004,"lex_parse_ms":0.0019,"lower_ms":0.0007999999999999999,"parse_ms":0.016900000000000002,"plan_ms":0.0005,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
note: write statement 10 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.0678,"execute_ms":0.0361,"lex_parse_ms":0.0022,"lower_ms":0.0007999999999999999,"parse_ms":0.0304,"plan_ms":0.0005,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
note: write statement 11 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.048600000000000004,"execute_ms":0.0297,"lex_parse_ms":0.002,"lower_ms":0.0007999999999999999,"parse_ms":0.018000000000000002,"plan_ms":0.0005,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
note: write statement 12 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.09330000000000001,"execute_ms":0.054200000000000005,"lex_parse_ms":0.0043,"lower_ms":0.0015,"parse_ms":0.037,"plan_ms":0.0011,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
note: write statement 13 of 14 changed nothing; the graph is unchanged
timings:
  {"elapsed_ms":0.44949999999999996,"execute_ms":0.206,"lex_parse_ms":0.0051,"lower_ms":0.007,"parse_ms":0.2356,"plan_ms":0.0038,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00039999999999999996}
planCache:
  miss
note: write statement 14 of 14 changed nothing; the graph is unchanged
```

````powershell
cmd /c "lab\09-agentmemory-on-relate\relate.exe query -d artifacts\contract-schema\store < artifacts\contract-schema\metadata-read.cypher"
````

Expected exit: 0; actual: 0.

```text
relate collects anonymous usage metrics; disable anytime: relate telemetry off
rows[1]{version,lastSeq}:
  99,17
timings:
  {"elapsed_ms":1.7476,"execute_ms":1.224,"lex_parse_ms":0.0955,"lower_ms":0.12689999999999999,"parse_ms":0.32239999999999996,"plan_ms":0.17029999999999998,"result_generation_ms":0.0018,"rewrite_ms":0.016}
planCache:
  miss
rows[1]{events}:
  1
timings:
  {"elapsed_ms":0.175,"execute_ms":0.0514,"lex_parse_ms":0.022799999999999997,"lower_ms":0.0342,"parse_ms":0.0777,"plan_ms":0.0396,"result_generation_ms":0.0005,"rewrite_ms":0.0049}
planCache:
  miss
```

## Observed result and limits

33 focused contract tests passed. Solution build: 0 warnings, 0 errors. Solution tests: 42 passed,
0 failed, 1 intentionally skipped store replay. The fixture's 21 deterministic SourceIds and
proposal Decision.key validate under the strict loop schema; the seed's SHA-256 is unchanged.
Real Relate accepts the composite constraints and refuses duplicate source/sequence values.
Reapplication preserves an existing version99/lastSeq17 marker; A still must implement runtime
unsupported-version refusal. The full graph replay remains unrun until A's real store exists.
No platform build outside Windows, live harness or reference-project execution ran here.
