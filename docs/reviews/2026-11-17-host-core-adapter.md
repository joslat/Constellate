# Host caller and shared discovery adapter

Frozen Host candidate `6665c7d26de7f1190f30e7843e37e8d43fc89c2b` is based on Root's isolated
`c7e9fd5` integration base: current reviewed Main plus separately reviewed schema2 and transaction
core. Main itself remains schema1. Four Host-only paths change: the project reference,
WorkspaceInitialization.cs, its component note and RealLedgerFlowTests.cs.

The acyclic Host→Store reference reuses read-only Git discovery and removes the duplicated
implementation. Config byte publication, ACL/race guards and bridge semantics are unchanged.
The real-loop fixture owns its exact Git root, binds/reconciles it before Host startup and keeps
the actual HTTP/MCP/controlled recovery-worker/user-word/export/provenance assertions. A genuine
publication-directory obstruction verifies committed approval/Pending/original receipt, followed
by same-intent recovery and composer retry; it uses a valid binary and source binding.

Owner old-caller89695 ends0passed/1failed at the required source guard. Affected82297 passes
114/0/0,16.0924s; full58027 passes209/0/0,16.4018s, with durable TRX/log/exit. Earlier restore
permission failures occur before tests and are setup evidence; successful owner restore5782ff
follows without package or settings changes. Controlled fixture workers ran; no native Copilot,
auth/model, actual Root init/store/ACL, UI or reference-project work ran.

## Reviews and shared-pointer correction

Independent design `lifecycle_design_review` closes the four-path source review without findings.
Independent correctness `host_caller_correctness` finds one P2 at the reused shared helper:
FileInfo.Length is checked before a second, unbounded file read. Concurrent pointer growth or
replacement can bypass the old bounded Host reader, and appended CR/LF is trimmed before format
validation. No native race reproduction is claimed.

Root fixes the shared helper centrally rather than restoring duplicate Host code. PointerAsync
opens and owns a FileStream; the internal reader borrows it and applies the existing8192-byte
bounded reader before UTF8 decoding/trimming. The test assembly alone receives internal access.
Three deterministic cases cover underreported length with an oversized newline suffix, exact
Unicode byte boundary and cancellation without consuming bytes or stealing stream ownership.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~GitWorkspacePointerTests|FullyQualifiedName~SharedMindSourceTests" --logger "console;verbosity=minimal" --logger "trx;LogFileName=pointer-bounds.trx" --results-directory .relate/pointer-bounds
```

Original86188 terminates exit0:13passed/0failed/0skipped,24seconds. Durable TRX is retained.
No native filesystem-growth RED is manufactured. Correctness and design independently verify
the exact three-path correction and hashes, and close the P2 with no remaining source findings.
Correctness reads the saved TRX; neither reviewer executes tests/builds/native actions.

The correction must be applied to the isolated Host base and the resulting Host behavior checked
before its gate closes. Main/Core/App/platform integration and full R7/None file approval/B7
remain separate unfinished obligations.

Root commits the independently reviewed shared correction on Main as212b266, then applies ONLY
its three source/project/test paths to the isolated Host/Core base as
`cc6edf18a91639d145213b7ccd6e5db6539cee64`. Host candidate6665c7d remains byte-identical.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal" --logger "trx;LogFileName=host-pointer-full.trx" --results-directory .relate/host-pointer-verification
```

Original63563 terminates exit0:209passed/0failed/0skipped,15seconds, with durable TRX in the
isolated worktree. This closes the local Host adapter/P2 gate. It is not Main schema2 or App/
platform/full B7 acceptance. Main still uses schema1 until coordinated caller integration.

Root preserves old Store branch0c6a845 and prepares its clean worktree on track/store-publisher
atcc6edf1 for the next R7 publisher cohort. Its scope is source-bound intent/checkpoint/dirty-vault
protection, not the next sessionless file-candidate approval increment. App startup remains
independently assigned within the same B7 package.

## Main pointer platform verification

Reviewed Main2deaf74a19aa9d54efe742e06ea41927440acf95 is pushed without force to the approved
private main branch. Original CI44016950772 attempt1 completes success: Windows133817045174,
macOS133817044946 and Linux133817045279 all close successfully.
This run includes the central pointer fix and documentation, not the isolated schema2/Core/
Host adapter/App/publisher implementation. Earlier74bffed platform evidence remains separate.

Decoded original Windows133817045174, macOS133817044946 and Linux133817045279 logs each confirm
the exact pushed SHA,11 suites/1,512passed/
0failed/0skipped, build0warnings/errors and dashboard freshness. Store78 includes the three
new pointer cases. Windows additionally passes58 initialization diagnostics (normal console
summary Total tests58/Passed58 and successful initialization step). The pointer platform gate
is closed; isolated Core/Host/App and full B7 acceptance remain open. Exact full-suite command:

```powershell
dotnet test Constellate.slnx --configuration Release --no-build -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFilePrefix=ci"
```

Root also runs `./demo/replay.ps1 -Verify -Moment Passing` against this Main source. Original
43956 terminates exit0:21 authored events all have committed receipts and Applied projection,
onlychat1 is stale, the passing check has24 rows with the expected provenance/exact user words,
and UiInitialized=false. Owner-context CIM confirms exact Relate child46296 absent. No actual
Copilot source, native/manual UI or schema2 caller acceptance is inferred from this replay.
