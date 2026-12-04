# Build-start command output

15 November 2026. Full output of executable preflight, solution checks, the local data audit and final inventory. Read-only file inspection and file creation are summarized in the [report](build-start-report.md); reference-project source is not reproduced.

In the recorded diagnostics, `<user-profile>` stands for the operator's Windows home directory.

Preflight working directory: `C:\git\joslat\Constellate\lab\09-agentmemory-on-relate`. Solution working directory: `C:\git\joslat\Constellate`. Normal-user retries used identical commands after sandbox access failures. No check source, package version or database route changed. Both hidden servers were stopped; both startup shells then exited 0 with no additional shell output.

## Windows preflight

### 1

```powershell
curl.exe --fail --location --output relate.exe https://github.com/relatedb/relate/releases/download/v1.0.1/relate-windows-amd64.exe
```

Exit code: 1.

```text
curl: (35) schannel: AcquireCredentialsHandle failed: SEC_E_NO_CREDENTIALS (0x8009030e) - No credentials are available in the security package
```

### 2

```powershell
curl.exe --fail --location --output SHA256SUMS https://github.com/relatedb/relate/releases/download/v1.0.1/SHA256SUMS
```

Exit code: 1.

```text
curl: (35) schannel: AcquireCredentialsHandle failed: SEC_E_NO_CREDENTIALS (0x8009030e) - No credentials are available in the security package
```

### 3

```powershell
curl.exe --fail --location --output relate.exe https://github.com/relatedb/relate/releases/download/v1.0.1/relate-windows-amd64.exe
```

Exit code: 0.

```text
  % Total    % Received % Xferd  Average Speed  Time    Time    Time   Current
                                 Dload  Upload  Total   Spent   Left   Speed

  0      0   0      0   0      0      0      0                              0
  0      0   0      0   0      0      0      0                              0
  0      0   0      0   0      0      0      0                              0

  0      0   0      0   0      0      0      0                              0
 70 33.25M  70 23.44M   0      0 15.82M      0   00:02   00:01   00:01 23.12M
100 33.25M 100 33.25M   0      0 18.67M      0   00:01   00:01         23.12M
100 33.25M 100 33.25M   0      0 18.66M      0   00:01   00:01         23.12M
100 33.25M 100 33.25M   0      0 18.66M      0   00:01   00:01         23.12M
```

### 4

```powershell
curl.exe --fail --location --output SHA256SUMS https://github.com/relatedb/relate/releases/download/v1.0.1/SHA256SUMS
```

Exit code: 0.

```text
  % Total    % Received % Xferd  Average Speed  Time    Time    Time   Current
                                 Dload  Upload  Total   Spent   Left   Speed

  0      0   0      0   0      0      0      0                              0
  0      0   0      0   0      0      0      0                              0
  0      0   0      0   0      0      0      0                              0

  0      0   0      0   0      0      0      0                              0
100    466 100    466   0      0    871      0                              0
100    466 100    466   0      0    870      0                              0
100    466 100    466   0      0    870      0                              0
```

### 5

```powershell
$ErrorActionPreference = 'Stop'
$checksumLine = @(Get-Content -LiteralPath '.\SHA256SUMS' | Where-Object { $_ -match '\s+\*?relate-windows-amd64\.exe$' })
if ($checksumLine.Count -ne 1) { throw 'Expected exactly one Windows binary checksum in SHA256SUMS.' }
$expectedChecksum = ($checksumLine[0] -split '\s+')[0].ToUpperInvariant()
$actualChecksum = (Get-FileHash -LiteralPath '.\relate.exe' -Algorithm SHA256).Hash
Write-Output "Release SHA256: $expectedChecksum"
Write-Output "Local SHA256:   $actualChecksum"
if ($actualChecksum -cne $expectedChecksum) { throw 'SHA256 mismatch. The binary will not be run.' }
Write-Output 'SHA256 verified against v1.0.1/SHA256SUMS.'
.\relate.exe --version
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
```

Exit code: 0.

```text
Release SHA256: 08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A
Local SHA256:   08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A
SHA256 verified against v1.0.1/SHA256SUMS.
Relate v1.0.1
License: Apache 2.0 (binary)
```

### 6

```powershell
cmd /c ".\relate.exe query -d .\db < seed.cypher"
```

Exit code: 0.

```text
relate collects anonymous usage metrics; disable anytime: relate telemetry off
timings:
  {"elapsed_ms":4.021,"execute_ms":2.8122,"lex_parse_ms":0.0085,"lower_ms":0.0031999999999999997,"parse_ms":1.1898,"plan_ms":0.0015999999999999999,"result_generation_ms":0.0026,"rewrite_ms":0.0005}
planCache:
  miss
timings:
  {"elapsed_ms":0.9349999999999999,"execute_ms":0.851,"lex_parse_ms":0.0034000000000000002,"lower_ms":0.0009,"parse_ms":0.0812,"plan_ms":0.0007,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.00009999999999999999}
planCache:
  miss
timings:
  {"elapsed_ms":0.5326000000000001,"execute_ms":0.4789,"lex_parse_ms":0.0025,"lower_ms":0.0009,"parse_ms":0.0514,"plan_ms":0.0006,"result_generation_ms":0.00009999999999999999,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
timings:
  {"elapsed_ms":0.5106,"execute_ms":0.467,"lex_parse_ms":0.0024,"lower_ms":0.001,"parse_ms":0.0416,"plan_ms":0.0007,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.00019999999999999998}
planCache:
  miss
timings:
  {"elapsed_ms":4.0371,"execute_ms":1.8007,"lex_parse_ms":0.11309999999999999,"lower_ms":0.1777,"parse_ms":2.1597999999999997,"plan_ms":0.0625,"result_generation_ms":0.00019999999999999998,"rewrite_ms":0.0037}
planCache:
  miss
```

### 7

```powershell
$ErrorActionPreference = 'Stop'
$evidenceDirectory = 'C:\git\joslat\Constellate\artifacts\windows-preflight'
New-Item -ItemType Directory -Path $evidenceDirectory -Force | Out-Null
$server = Start-Process .\relate.exe -ArgumentList 'serve','--database','.\db','--bolt','17688','--auth','constellate:lab-only' -WindowStyle Hidden -PassThru -RedirectStandardOutput "$evidenceDirectory\ledger-server.stdout.log" -RedirectStandardError "$evidenceDirectory\ledger-server.stderr.log"
$server.Id | Set-Content -LiteralPath "$evidenceDirectory\ledger-server.pid"
Write-Output "Started ledger server PID $($server.Id)."
$ready = $false
$deadline = (Get-Date).AddSeconds(15)
while ((Get-Date) -lt $deadline) {
  $server.Refresh()
  if ($server.HasExited) { break }
  if ((Get-Content -LiteralPath "$evidenceDirectory\ledger-server.stderr.log" -Raw) -match 'Bolt.*listening|listening.*Bolt|bolt://') { $ready = $true; break }
  if ((Get-Content -LiteralPath "$evidenceDirectory\ledger-server.stdout.log" -Raw) -match 'Bolt.*listening|listening.*Bolt|bolt://') { $ready = $true; break }
  Start-Sleep -Milliseconds 200
}
Get-Content -LiteralPath "$evidenceDirectory\ledger-server.stdout.log"
Get-Content -LiteralPath "$evidenceDirectory\ledger-server.stderr.log"
if (-not $ready) { throw 'Ledger server did not report Bolt readiness.' }
```

Startup reported ready; shell exit code 0 after cleanup.

```text
Started ledger server PID 68096.
auth: basic (from --auth)
serve: Bolt listening on bolt://127.0.0.1:17688 (auth: basic)
```

### 8

```powershell
dotnet run -c Release --project BoltFromDotNet -p:DriverVersion=6.3.0 -- bolt://127.0.0.1:17688 constellate lab-only stale.cypher
```

Exit code: 1.

```text
C:\Program Files\dotnet\sdk\10.0.403\NuGet.targets(782,5): error : Failed to read NuGet.Config due to unauthorized access. Path: '<user-profile>\AppData\Roaming\NuGet\NuGet.Config'. [C:\git\joslat\Constellate\lab\09-agentmemory-on-relate\BoltFromDotNet\BoltFromDotNet.csproj]
C:\Program Files\dotnet\sdk\10.0.403\NuGet.targets(782,5): error :   Access to the path '<user-profile>\AppData\Roaming\NuGet\NuGet.Config' is denied. [C:\git\joslat\Constellate\lab\09-agentmemory-on-relate\BoltFromDotNet\BoltFromDotNet.csproj]

The build failed. Fix the build errors and run again.
```

### 9

```powershell
dotnet run -c Release --project BoltFromDotNet -p:DriverVersion=6.3.0 -- bolt://127.0.0.1:17688 constellate lab-only stale.cypher
```

Exit code: 0.

```text
driver 6.3.0 | .NET 10.0.14 | Microsoft Windows 10.0.26200 | server agent: Relate/1.0.1 | protocol: 5.4
1 stale: chat-1 Implementer holds checkpoint-r1 via ctx-import-01, produced [ImportBatch.cs@1]
2 head: The importer must save each row and its checkpoint together. | at is ZonedDateTime = 2026-11-16T10:47:00Z
3 rollback leaves Tmp count = 0
4 constraint enforced: ClientException
5 two concurrent writes both applied, n = 2
6 300 Bolt round trips from .NET: 0.66 ms each
```

### 10

```powershell
$ErrorActionPreference = 'Stop'
$evidenceDirectory = 'C:\git\joslat\Constellate\artifacts\windows-preflight'
$server = Start-Process .\relate.exe -ArgumentList 'serve','--database','.\db-am','--bolt','17689','--auth','constellate:lab-only' -WindowStyle Hidden -PassThru -RedirectStandardOutput "$evidenceDirectory\memory-server.stdout.log" -RedirectStandardError "$evidenceDirectory\memory-server.stderr.log"
$server.Id | Set-Content -LiteralPath "$evidenceDirectory\memory-server.pid"
Write-Output "Started AgentMemory server PID $($server.Id)."
$ready = $false
$deadline = (Get-Date).AddSeconds(15)
while ((Get-Date) -lt $deadline) {
  $server.Refresh()
  if ($server.HasExited) { break }
  if ((Get-Content -LiteralPath "$evidenceDirectory\memory-server.stderr.log" -Raw) -match 'Bolt.*listening|listening.*Bolt|bolt://') { $ready = $true; break }
  if ((Get-Content -LiteralPath "$evidenceDirectory\memory-server.stdout.log" -Raw) -match 'Bolt.*listening|listening.*Bolt|bolt://') { $ready = $true; break }
  Start-Sleep -Milliseconds 200
}
Get-Content -LiteralPath "$evidenceDirectory\memory-server.stdout.log"
Get-Content -LiteralPath "$evidenceDirectory\memory-server.stderr.log"
if (-not $ready) { throw 'AgentMemory server did not report Bolt readiness.' }
```

Startup reported ready; shell exit code 0 after cleanup.

```text
Started AgentMemory server PID 35392.
auth: basic (from --auth)
serve: Bolt listening on bolt://127.0.0.1:17689 (auth: basic)
```

### 11

```powershell
dotnet run -c Release --project AgentMemoryOnRelate -- bolt://127.0.0.1:17689 constellate lab-only
```

Exit code: 0.

```text
OK    bootstrap the schema (constraints, indexes, vector indexes, migrations)
OK    resolve the short-term and long-term services
OK    add a conversation and two messages
OK    read the messages back: 2 message(s)
OK    search messages by vector: 2 hit(s)
OK    add an entity
OK    add two facts
OK    supersede the first fact with the second: returned True
OK    read facts by subject: the cursor, then the row | each row and its checkpoint together
OK    search facts by vector: 1 hit(s), first: each row and its checkpoint together
OK    add a preference and search it: 1 hit(s)
OK    search entities by vector: 1 hit(s)
OK    assemble recall for a query (the full read path): RecallResult

13 step(s) passed, 0 failed
```

### 12

```powershell
$ErrorActionPreference = 'Stop'
$evidenceDirectory = 'C:\git\joslat\Constellate\artifacts\windows-preflight'
foreach ($serverName in @('ledger-server', 'memory-server')) {
  $serverProcessId = [int](Get-Content -LiteralPath "$evidenceDirectory\$serverName.pid")
  $serverProcess = Get-Process -Id $serverProcessId -ErrorAction SilentlyContinue
  if ($null -ne $serverProcess) {
    if ($serverProcess.Path -ne 'C:\git\joslat\Constellate\lab\09-agentmemory-on-relate\relate.exe') { throw "Unexpected process at PID $serverProcessId; refusing to stop it." }
    Stop-Process -Id $serverProcessId
    Write-Output "Stopped $serverName PID $serverProcessId."
  }
}
```

Exit code: 0.

```text
Stopped ledger-server PID 68096.
Stopped memory-server PID 35392.
```

## Solution and draft checks

### 1

```powershell
dotnet restore Constellate.slnx
```

Exit code: 0.

```text
  Determining projects to restore...
  Restored C:\git\joslat\Constellate\src\Constellate.Store.Relate\Constellate.Store.Relate.csproj (in 122 ms).
  Restored C:\git\joslat\Constellate\src\Constellate.Mind.Host\Constellate.Mind.Host.csproj (in 117 ms).
  Restored C:\git\joslat\Constellate\src\Constellate.Memory\Constellate.Memory.csproj (in 118 ms).
  Restored C:\git\joslat\Constellate\src\Constellate.Contracts\Constellate.Contracts.csproj (in 118 ms).
  Restored C:\git\joslat\Constellate\src\Constellate.Mind\Constellate.Mind.csproj (in 119 ms).
  Restored C:\git\joslat\Constellate\src\Constellate.Budget\Constellate.Budget.csproj (in 121 ms).
  Restored C:\git\joslat\Constellate\src\Constellate.Recorder.Hooks\Constellate.Recorder.Hooks.csproj (in 126 ms).
  Restored C:\git\joslat\Constellate\src\Constellate.Recorder.Ahp\Constellate.Recorder.Ahp.csproj (in 121 ms).
  Restored C:\git\joslat\Constellate\src\Constellate.App\Constellate.App.csproj (in 88 ms).
  Restored C:\git\joslat\Constellate\src\Constellate.Checks\Constellate.Checks.csproj (in 109 ms).
  Restored C:\git\joslat\Constellate\tests\Constellate.App.Tests\Constellate.App.Tests.csproj (in 397 ms).
  Restored C:\git\joslat\Constellate\tests\Constellate.Mind.Tests\Constellate.Mind.Tests.csproj (in 397 ms).
  Restored C:\git\joslat\Constellate\tests\Constellate.Checks.Tests\Constellate.Checks.Tests.csproj (in 395 ms).
  Restored C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\Constellate.Contracts.Tests.csproj (in 397 ms).
  Restored C:\git\joslat\Constellate\tests\Constellate.Store.Relate.Tests\Constellate.Store.Relate.Tests.csproj (in 363 ms).
  Restored C:\git\joslat\Constellate\tests\Constellate.Memory.Tests\Constellate.Memory.Tests.csproj (in 383 ms).
  Restored C:\git\joslat\Constellate\tests\Constellate.Mind.Host.Tests\Constellate.Mind.Host.Tests.csproj (in 399 ms).
  Restored C:\git\joslat\Constellate\tests\Constellate.Recorder.Hooks.Tests\Constellate.Recorder.Hooks.Tests.csproj (in 398 ms).
  Restored C:\git\joslat\Constellate\tests\Constellate.Budget.Tests\Constellate.Budget.Tests.csproj (in 399 ms).
  Restored C:\git\joslat\Constellate\tests\Constellate.Recorder.Ahp.Tests\Constellate.Recorder.Ahp.Tests.csproj (in 431 ms).
```

### 2

```powershell
dotnet build Constellate.slnx -c Release --no-restore
```

Exit code: 0.

```text
  Constellate.Contracts -> C:\git\joslat\Constellate\src\Constellate.Contracts\bin\Release\net10.0\Constellate.Contracts.dll
  Constellate.App -> C:\git\joslat\Constellate\src\Constellate.App\bin\Release\net10.0\Constellate.App.dll
  Constellate.Store.Relate -> C:\git\joslat\Constellate\src\Constellate.Store.Relate\bin\Release\net10.0\Constellate.Store.Relate.dll
  Constellate.Checks -> C:\git\joslat\Constellate\src\Constellate.Checks\bin\Release\net10.0\Constellate.Checks.dll
  Constellate.Recorder.Ahp -> C:\git\joslat\Constellate\src\Constellate.Recorder.Ahp\bin\Release\net10.0\Constellate.Recorder.Ahp.dll
  Constellate.Memory -> C:\git\joslat\Constellate\src\Constellate.Memory\bin\Release\net10.0\Constellate.Memory.dll
  Constellate.Mind.Host -> C:\git\joslat\Constellate\src\Constellate.Mind.Host\bin\Release\net10.0\Constellate.Mind.Host.dll
  Constellate.Budget -> C:\git\joslat\Constellate\src\Constellate.Budget\bin\Release\net10.0\Constellate.Budget.dll
  Constellate.Recorder.Hooks -> C:\git\joslat\Constellate\src\Constellate.Recorder.Hooks\bin\Release\net10.0\Constellate.Recorder.Hooks.dll
  Constellate.Mind -> C:\git\joslat\Constellate\src\Constellate.Mind\bin\Release\net10.0\Constellate.Mind.dll
  Constellate.Memory.Tests -> C:\git\joslat\Constellate\tests\Constellate.Memory.Tests\bin\Release\net10.0\Constellate.Memory.Tests.dll
  Constellate.Store.Relate.Tests -> C:\git\joslat\Constellate\tests\Constellate.Store.Relate.Tests\bin\Release\net10.0\Constellate.Store.Relate.Tests.dll
  Constellate.Contracts.Tests -> C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll
  Constellate.Recorder.Ahp.Tests -> C:\git\joslat\Constellate\tests\Constellate.Recorder.Ahp.Tests\bin\Release\net10.0\Constellate.Recorder.Ahp.Tests.dll
  Constellate.App.Tests -> C:\git\joslat\Constellate\tests\Constellate.App.Tests\bin\Release\net10.0\Constellate.App.Tests.dll
  Constellate.Budget.Tests -> C:\git\joslat\Constellate\tests\Constellate.Budget.Tests\bin\Release\net10.0\Constellate.Budget.Tests.dll
  Constellate.Mind.Tests -> C:\git\joslat\Constellate\tests\Constellate.Mind.Tests\bin\Release\net10.0\Constellate.Mind.Tests.dll
  Constellate.Mind.Host.Tests -> C:\git\joslat\Constellate\tests\Constellate.Mind.Host.Tests\bin\Release\net10.0\Constellate.Mind.Host.Tests.dll
  Constellate.Checks.Tests -> C:\git\joslat\Constellate\tests\Constellate.Checks.Tests\bin\Release\net10.0\Constellate.Checks.Tests.dll
  Constellate.Recorder.Hooks.Tests -> C:\git\joslat\Constellate\tests\Constellate.Recorder.Hooks.Tests\bin\Release\net10.0\Constellate.Recorder.Hooks.Tests.dll

Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:06.54
```

### 3

```powershell
dotnet test Constellate.slnx -c Release --no-build
```

Exit code: 0.

```text
Test run for C:\git\joslat\Constellate\tests\Constellate.Mind.Tests\bin\Release\net10.0\Constellate.Mind.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Mind.Host.Tests\bin\Release\net10.0\Constellate.Mind.Host.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Store.Relate.Tests\bin\Release\net10.0\Constellate.Store.Relate.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Recorder.Hooks.Tests\bin\Release\net10.0\Constellate.Recorder.Hooks.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Memory.Tests\bin\Release\net10.0\Constellate.Memory.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Recorder.Ahp.Tests\bin\Release\net10.0\Constellate.Recorder.Ahp.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.App.Tests\bin\Release\net10.0\Constellate.App.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Budget.Tests\bin\Release\net10.0\Constellate.Budget.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Checks.Tests\bin\Release\net10.0\Constellate.Checks.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.A total of 1 test files matched the specified pattern.

A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 13 ms - Constellate.Store.Relate.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 13 ms - Constellate.Recorder.Ahp.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 14 ms - Constellate.Mind.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 13 ms - Constellate.Mind.Host.Tests.dll (net10.0)


Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 13 ms - Constellate.Contracts.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 14 ms - Constellate.Checks.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 18 ms - Constellate.App.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 17 ms - Constellate.Recorder.Hooks.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 13 ms - Constellate.Budget.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 14 ms - Constellate.Memory.Tests.dll (net10.0)
```

### 4

```powershell
dotnet restore Constellate.slnx
```

Exit code: 0.

```text
  Determining projects to restore...
  Restored C:\git\joslat\Constellate\tests\Constellate.Store.Relate.Tests\Constellate.Store.Relate.Tests.csproj (in 363 ms).
  19 of 20 projects are up-to-date for restore.
```

### 5

```powershell
dotnet build Constellate.slnx -c Release --no-restore
```

Exit code: 0.

```text
  Constellate.Contracts -> C:\git\joslat\Constellate\src\Constellate.Contracts\bin\Release\net10.0\Constellate.Contracts.dll
  Constellate.Mind.Host -> C:\git\joslat\Constellate\src\Constellate.Mind.Host\bin\Release\net10.0\Constellate.Mind.Host.dll
  Constellate.Budget -> C:\git\joslat\Constellate\src\Constellate.Budget\bin\Release\net10.0\Constellate.Budget.dll
  Constellate.Recorder.Ahp -> C:\git\joslat\Constellate\src\Constellate.Recorder.Ahp\bin\Release\net10.0\Constellate.Recorder.Ahp.dll
  Constellate.Store.Relate -> C:\git\joslat\Constellate\src\Constellate.Store.Relate\bin\Release\net10.0\Constellate.Store.Relate.dll
  Constellate.Memory -> C:\git\joslat\Constellate\src\Constellate.Memory\bin\Release\net10.0\Constellate.Memory.dll
  Constellate.Recorder.Hooks -> C:\git\joslat\Constellate\src\Constellate.Recorder.Hooks\bin\Release\net10.0\Constellate.Recorder.Hooks.dll
  Constellate.Checks -> C:\git\joslat\Constellate\src\Constellate.Checks\bin\Release\net10.0\Constellate.Checks.dll
  Constellate.Mind -> C:\git\joslat\Constellate\src\Constellate.Mind\bin\Release\net10.0\Constellate.Mind.dll
  Constellate.Contracts.Tests -> C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll
  Constellate.App -> C:\git\joslat\Constellate\src\Constellate.App\bin\Release\net10.0\Constellate.App.dll
  Constellate.Mind.Host.Tests -> C:\git\joslat\Constellate\tests\Constellate.Mind.Host.Tests\bin\Release\net10.0\Constellate.Mind.Host.Tests.dll
  Constellate.Recorder.Ahp.Tests -> C:\git\joslat\Constellate\tests\Constellate.Recorder.Ahp.Tests\bin\Release\net10.0\Constellate.Recorder.Ahp.Tests.dll
  Constellate.Mind.Tests -> C:\git\joslat\Constellate\tests\Constellate.Mind.Tests\bin\Release\net10.0\Constellate.Mind.Tests.dll
  Constellate.App.Tests -> C:\git\joslat\Constellate\tests\Constellate.App.Tests\bin\Release\net10.0\Constellate.App.Tests.dll
  Constellate.Recorder.Hooks.Tests -> C:\git\joslat\Constellate\tests\Constellate.Recorder.Hooks.Tests\bin\Release\net10.0\Constellate.Recorder.Hooks.Tests.dll
  Constellate.Budget.Tests -> C:\git\joslat\Constellate\tests\Constellate.Budget.Tests\bin\Release\net10.0\Constellate.Budget.Tests.dll
  Constellate.Memory.Tests -> C:\git\joslat\Constellate\tests\Constellate.Memory.Tests\bin\Release\net10.0\Constellate.Memory.Tests.dll
  Constellate.Checks.Tests -> C:\git\joslat\Constellate\tests\Constellate.Checks.Tests\bin\Release\net10.0\Constellate.Checks.Tests.dll
  Constellate.Store.Relate.Tests -> C:\git\joslat\Constellate\tests\Constellate.Store.Relate.Tests\bin\Release\net10.0\Constellate.Store.Relate.Tests.dll

Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:02.54
```

### 6

```powershell
dotnet test Constellate.slnx -c Release --no-build
```

Exit code: 0.

```text
Test run for C:\git\joslat\Constellate\tests\Constellate.App.Tests\bin\Release\net10.0\Constellate.App.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Checks.Tests\bin\Release\net10.0\Constellate.Checks.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Recorder.Ahp.Tests\bin\Release\net10.0\Constellate.Recorder.Ahp.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Store.Relate.Tests\bin\Release\net10.0\Constellate.Store.Relate.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Budget.Tests\bin\Release\net10.0\Constellate.Budget.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Mind.Tests\bin\Release\net10.0\Constellate.Mind.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Mind.Host.Tests\bin\Release\net10.0\Constellate.Mind.Host.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Memory.Tests\bin\Release\net10.0\Constellate.Memory.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Recorder.Hooks.Tests\bin\Release\net10.0\Constellate.Recorder.Hooks.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.A total of 1 test files matched the specified pattern.

[xUnit.net 00:00:00.20]     Constellate.Store.Relate.Tests.CheckpointStoryTests.ReplayIntoEmptyStoreMatchesSeedGraphAndHeadlineQueries [SKIP]


Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 12 ms - Constellate.App.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 11 ms - Constellate.Mind.Host.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 18 ms - Constellate.Checks.Tests.dll (net10.0)
  Skipped Constellate.Store.Relate.Tests.CheckpointStoryTests.ReplayIntoEmptyStoreMatchesSeedGraphAndHeadlineQueries [1 ms]

Passed!  - Failed:     0, Passed:     1, Skipped:     1, Total:     2, Duration: 21 ms - Constellate.Store.Relate.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 12 ms - Constellate.Mind.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 17 ms - Constellate.Contracts.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 12 ms - Constellate.Recorder.Ahp.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 21 ms - Constellate.Memory.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 13 ms - Constellate.Budget.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 16 ms - Constellate.Recorder.Hooks.Tests.dll (net10.0)
```

### 7

```powershell
dotnet run -c Release --project artifacts/contract-audit/ContractAudit.csproj
```

Exit code: 0.

```text
demo/seed.cypher matches the lab seed byte for byte.
21 lines deserialize as SceneEvent; sequence is strictly increasing and timestamps are seed anchors.
All 23 seed identities occur; no extra id/key identity is introduced.
All authored fixture observations are explicitly Inferred; graph replay remains unrun pending track A.
```

## Final inventory

### 1

```powershell
git status --short --branch; git diff --check; git diff --exit-code -- LICENSE; git check-ignore lab/09-agentmemory-on-relate/relate.exe lab/09-agentmemory-on-relate/SHA256SUMS lab/09-agentmemory-on-relate/db lab/09-agentmemory-on-relate/db-am artifacts/contract-audit/Program.cs
```

Exit code: 0.

```text
warning: unable to access '<user-profile>/.config/git/ignore': Permission denied
warning: unable to access '<user-profile>/.config/git/ignore': Permission denied
## main...origin/main
?? .github/
?? .gitignore
?? AGENTS.md
?? CLAUDE.md
?? Constellate.slnx
?? Directory.Build.props
?? README.md
?? demo/
?? docs/
?? fixture/
?? global.json
?? lab/
?? src/
?? tests/
?? tools/
warning: unable to access '<user-profile>/.config/git/ignore': Permission denied
lab/09-agentmemory-on-relate/relate.exe
lab/09-agentmemory-on-relate/SHA256SUMS
lab/09-agentmemory-on-relate/db
lab/09-agentmemory-on-relate/db-am
artifacts/contract-audit/Program.cs
```

### 2

```powershell
$ErrorActionPreference = 'Stop'
$sourceProjects = @(Get-ChildItem -LiteralPath 'src' -Directory | ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Filter '*.csproj' -File })
$testProjects = @(Get-ChildItem -LiteralPath 'tests' -Directory | ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Filter '*.csproj' -File })
if ($sourceProjects.Count -ne 10 -or $testProjects.Count -ne 10) { throw 'Expected ten source projects and ten test projects.' }
Write-Output 'Inventory: 10 source projects, 10 matching test projects.'
$externalReferences = @(rg -n 'C:|agent-memory-dotnet|AgentEval' src tests -g '*.csproj')
if ($externalReferences.Count -gt 0) { throw 'Unexpected external path or reference-project dependency.' }
Write-Output 'Project files contain no reference-project paths or dependencies.'
$whitespace = @(rg -n '[ \t]+$' src tests .github docs/tracks docs/reuse.md Directory.Build.props global.json Constellate.slnx)
if ($whitespace.Count -gt 0) { $whitespace; throw 'Trailing whitespace found.' }
Write-Output 'Draft source, project files, CI and track briefs have no trailing whitespace.'
```

Exit code: 0.

```text
Inventory: 10 source projects, 10 matching test projects.
Project files contain no reference-project paths or dependencies.
Draft source, project files, CI and track briefs have no trailing whitespace.
```


## Report verification

The first local link scan mistakenly treated fenced PowerShell code as Markdown links; it stopped with `Test-Path : Illegal characters in path.` The scan below excludes fenced code and passed.

````powershell
$ErrorActionPreference = 'Stop'
$contractFiles = Get-ChildItem -LiteralPath 'src/Constellate.Contracts' -File | Where-Object { $_.Extension -in @('.cs', '.md', '.cypher') }
$openEntries = @($contractFiles | Select-String -SimpleMatch 'OPEN:')
$reportedEntries = @(Get-Content -LiteralPath 'docs/build-start-report.md' | Where-Object { $_ -match '^\d+\. ' })
if ($openEntries.Count -ne 27 -or $reportedEntries.Count -ne $openEntries.Count) { throw 'OPEN list does not match contract entries.' }
Write-Output 'Report includes all 27 contract OPEN entries.'
foreach ($documentPath in @('docs/build-start-report.md', 'docs/build-start-command-output.md')) {
  $document = Get-Content -LiteralPath $documentPath -Raw
  $document = [regex]::Replace($document, '(?ms)^```[^\r\n]*\r?\n.*?^```[^\r\n]*(?:\r?\n|$)', '')
  $documentFolder = Split-Path $documentPath
  foreach ($match in [regex]::Matches($document, '\]\(([^)]+)\)')) {
    $target = $match.Groups[1].Value
    if ($target -match '^https?://') { continue }
    if (-not (Test-Path -LiteralPath (Join-Path $documentFolder $target))) { throw "Broken link in ${documentPath}: $target" }
  }
}
Write-Output 'All local report and command-log links resolve.'
$liveServers = @(Get-Process -Name 'relate' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq 'C:\git\joslat\Constellate\lab\09-agentmemory-on-relate\relate.exe' })
if ($liveServers.Count -gt 0) { throw 'A preflight server was left running.' }
Write-Output 'No preflight Relate child is running.'
rg -n '^## (Done|Ran|Not run|Taken|Open)' docs/build-start-report.md
rg -n '^##' docs/build-start-command-output.md
````

Exit code: 0.

```text
Report includes all 27 contract OPEN entries.
All local report and command-log links resolve.
No preflight Relate child is running.
6:## Done
19:## Ran
45:## Not run
54:## Taken
60:## Open
7:## Windows preflight
9:### 1
21:### 2
33:### 3
56:### 4
78:### 5
104:### 6
136:### 7
167:### 8
182:### 9
200:### 10
230:### 11
256:### 12
279:## Solution and draft checks
281:### 1
313:### 2
350:### 3
401:### 4
415:### 5
452:### 6
505:### 7
520:## Final inventory
522:### 1
533:## main...origin/main
557:### 2
```
