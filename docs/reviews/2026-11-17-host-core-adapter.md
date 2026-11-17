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
