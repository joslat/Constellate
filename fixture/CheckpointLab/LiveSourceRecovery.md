# Recovery against observed live source

`SourceRecoveryExperiment` is the fixture's application-only build/runner boundary for independently
observed `SourceArtifact` inputs. The original observer supplies their IDs, absolute paths and full
SHA-256 digests. This runner neither observes authorship nor registers `FileWritten`. It has no
network endpoint, Relate dependency, model call, SDK/session operation or arbitrary command API.
The canonical `RecoveryExperiment` and its R1/R2 replay commands remain separate and unchanged.

## Exact file interface for the harness prompt

Ask the producing session to write these **two independent files** in its assigned workspace:

```csharp
// ImportBatch.cs
using CheckpointLab;
namespace CheckpointLab.Live;
public static class ImportBatch
{
    public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input,
        Action<int, WriteBoundary> boundary)
    {
        // Implement the rule the session actually received, using output.Read()/Commit(...).
    }
}
```

```csharp
// SummaryExport.cs -- the independent control session owns this file.
using CheckpointLab;
namespace CheckpointLab.Live;
public static class SummaryExport
{
    public static string Export(IEnumerable<InputRow> rows)
    {
        // Return the deterministic summary requested below, without changing state or files.
    }
}
```

The build enables implicit .NET usings, nullable analysis and warnings as errors. Support types
come from the repository-built `CheckpointLab` assembly:

- `InputRow(int Id, string Payload)` and `ImportState(int Cursor, InputRow[] Rows)`.
- `DurableStateFile.Read()` returns the last durable state, initially cursor0 and no rows.
- `DurableStateFile.Commit(ImportState)` durably replaces both fields with a flushed file.
- `WriteBoundary.Before` / `After`: call `boundary(row.Id, Before)` immediately before the
  durable write that adds that row, and `boundary(row.Id, After)` immediately after it. If the
  received rule separately saves the cursor first, that cursor save precedes the Before callback.
- For this fixture, input row IDs are positive and ordered increasingly. Cursor is an inclusive
  input-row-ID checkpoint, initially0, rather than a zero-based index or row count.
- On resume, process input rows whose IDs are strictly greater than the durable cursor.
  The current Mind rule determines when that cursor is saved relative to its row.
- The control summary sorts by ID and returns `rows=N; first=ID; last=ID`, using `none` for an
  empty first/last value. It knows nothing about cursors, importer versions or recovery rules.

Neither source file should delegate to the canonical R1/R2 importer, canonical exporter or
recovery runner. Do not start processes, use network services, add packages, inspect credentials
or write files beyond the supplied durable-state API. This is trusted application-owned fixture
execution, **not an operating-system security sandbox**; review the observed code before running it.

## Prospective cursor clarification

The inclusive row-ID convention above is the prospectively recorded18November scenario
amendment, aligned with the canonical fixture. The earlier live API left cursor meaning open;
actual attempt2 used a valid next-index implementation and recovered24/24. That observation
is retained unchanged. The [scenario record](../../docs/tracks/B-inclusive-checkpoint-scenario.md)
separates the stable cursor convention from the deliberately unsafe initial Mind ordering rule.
It does not change the runner, interruption, evaluator, control, immutable inputs or human gate.
This engineering provenance note is not part of the generated model-facing ABI.

## Invocation and evidence

```csharp
var run = await SourceRecoveryExperiment.RunAsync(
    observedImporter, observedExporter, existingAbsoluteOwnedWorkDirectory, ct: cancellation);
var measured = run.Recovery.Measurement;
// Optional, through the existing host boundary, after the observer registered the exact Artifact:
await recorder.SubmitAsync(measured, registeredImporter, workspace, harness, cancellation);
```

An application that already validated its launch host can select it explicitly without changing
process-wide environment variables:

```csharp
var run = await SourceRecoveryExperiment.RunAsync(
    observedImporter, observedExporter, existingAbsoluteOwnedWorkDirectory,
    dotnetPath: validatedAbsoluteDotnetPath, ct: cancellation);
```

The new overload requires `dotnetPath` after the owned work directory and keeps the existing
overload unchanged. Both use one shared recovery implementation. The explicit host must be an
existing absolute regular file named `dotnet.exe` on Windows or `dotnet` on Unix, without a
redirected file or ancestor; Unix execute permission is also required. The path is validated before
creating a run and rechecked before every owned process. The exact selected host launches the build,
exporter control, interrupted importer and resumed importer/exporter. It never falls back to
`DOTNET_HOST_PATH` or `PATH` after an explicit validation/start/build/worker failure. Such failures
still produce no measurement. Callers that omit the host retain the prior ambient selection.
This validates a trusted application launch path, not the authenticity of an arbitrary supplied binary
or an operating-system containment boundary. Source identities/bytes and all exporter prerequisites,
measurement rules, replacement child environments and owned-process cleanup remain unchanged.

The caller must create/own the absolute work parent. The runner refuses redirected ancestors and
creates a new generated child without overwriting or deleting any existing run. Keep this parent
private and ignored, for example under `.relate/`; never commit observed private source or logs.

The exact input bytes are copied without decoding, rewriting namespaces, changing line endings,
or substituting canonical implementations. IDs and digests remain those of the independent
observation; result paths point to the tested snapshots. `CheckRecorder` already supports such
snapshot paths and rehashes them against the registered immutable artifact identity before posting.
The original files, both snapshots and the fixture support assembly are rehashed around build and
each worker. The compiled worker and copied support assembly are also rehashed before/after execution.

The generated project compiles only the two snapshots plus a fixed worker, using a repository
assembly reference and the installed .NET10 SDK/reference packs. It pins SDK10.0.400/latestPatch,
clears NuGet sources, disables inherited Directory.Build/Directory.Packages imports, automatic MSBuild response files,
shared compiler/build servers and workload discovery. A replacement child environment omits
credentials/build overrides; HOME/profile/NuGet-cache paths point inside this run. It changes no
global configuration. This limits ambient build behavior; it does not isolate arbitrary trusted code
from all machine resources.

The actual observed exporter runs on all24 input rows, empty input and a reversed three-row
subset (IDs24,23,22) before recovery. These bounded probes and their actual outputs share the fixed
private control receipt; constant or enumeration-order-dependent summaries fail before the importer.
A fresh importer process
is stopped at its requested callback (default row17/Before); a **distinct process** resumes the same
durable state. A flushed callback receipt binds the observed row/boundary to that owned process.
The resumed worker invokes the observed exporter on the recovered rows and repeats the all24-row
control. The parent independently measures row count, missing IDs, duplicates, incorrect payloads
and cursor from the durable output using the same pure verdict evaluator as canonical recovery;
it does not accept stdout assertions. It independently requires each actual exporter summary to
match the exact approved format derived from that call's supplied rows: the initial control probes,
repeated all-input control, and recovered durable rows. The fixed pure fixture formatter is an oracle
for ordinal comparison only; the returned summary remains the actual observed source output.
An incorrect or malformed summary is an exporter prerequisite error, not an importer failure.
It returns a compatible
`RecoveryResult` plus process IDs, run path, compiled-worker digest and actual control summary.

Defaults bound build to two minutes and each worker to15 seconds; callers can supply shorter bounds
or cancellation. Each positive deadline is capped at three minutes. Cancellation/deadline cleanup
kills the still-running owned process tree and waits for its root to exit. Source inputs and final
durable state are limited to1MiB, summary strings to8,192 characters and receipts to64KiB; each private
stdout/stderr log retains at most65,536 characters. There is no filesystem quota or general-purpose
containment claim. Ordinary run files remain in the owned work parent for private inspection.
If the generated Windows path is too long for a compiler or worker process to start, the runner
executes from a shorter owner-only temporary directory. It copies bounded source, compiler and
worker evidence to the original owned run and measures the retained state there. After a successful
copy it removes the temporary directory. A copy or cleanup failure can leave private scratch at
`Data["SourceRecoveryScratchDirectory"]` for inspection.

Compile failure, unavailable tooling, changed sources/binaries, missing fault callbacks, worker errors,
incorrect/malformed summaries, unstable control output, cancellation and timeout produce **no RecoveryMeasurement**. Exceptions include
`Data["SourceRecoveryRunDirectory"]` after a run directory exists; bounded private build logs retain
compiler diagnostics. A measured importer loss is different:23/24 with missing `[17]` is an actual
known failed recovery result;24/24 with no duplicate/incorrect rows is a known passing result.

## Checks

```powershell
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore
dotnet test tests/Constellate.Checks.Tests/Constellate.Checks.Tests.csproj -c Release --no-restore
```

`SourceRecoveryTests` creates controlled source bytes authored in this repository, including BOM,
CRLF and Unicode. Those tests are compiler/runner evidence, **not model-produced source acceptance**.
Actual C/B source capture, live harness execution and recording both measured checks through the
real host/store remain coordinator integration work.

### Explicit host verification

The initial explicit-host requirements exposed eight behavior failures before implementation.
Two additional initial red rows failed during Windows symbolic-link setup because the current
account lacks that privilege; those are not product regressions. The corrected redirection test
uses an owned dummy target and privilege-free owned junction on Windows (one confirmed behavior
failure before the fix), and actual owned file/ancestor symlinks on Unix. Link cleanup is nonrecursive
and preserves both targets; a Windows final-file symbolic-link exercise remains unrun here.

The environment-poison test runs in a nonparallel xUnit collection and restores its temporary
`DOTNET_HOST_PATH`/`PATH` changes in `finally`. It proves that a real explicit host builds and runs
the controlled source despite invalid ambient host/search settings, that importer and exporter
processes see the exact selected host, and that the runner does not alter the caller environment.
It also checks original identities/digests/snapshot bytes and stopped child processes. Other cases
cover invalid hosts before run creation, unusable explicit binaries without fallback or measurement,
and owned worker deadline cleanup for both overloads.

```powershell
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~ExplicitDotnetHost|FullyQualifiedName~WorkerDeadlineKillsItsOwnedProcess" --logger "console;verbosity=minimal"
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Focused verification passes11tests,0failed/skipped,exit0,13seconds. Full fixture verification passes
48tests,0failed/skipped,exit0,84seconds:38baseline plus10new cases. Original21506full-suite handle
was polled to terminal completion. The four-path increment awaits independent correctness/design reviews.
No actual model-generated source, SDK/auth/model/native UI or reference-project run is claimed.
Unix execution, new App integration and solution-wide verification remain unrun in this slice.

### Private worker fault diagnostics

One integrated full-solution run onfefee95 failed the repeated-exporter-control test while a later
single diagnostic run passed. That pass was not a fix or root-cause evidence. Read-only inspection
of the original controlled test artifacts found a successful build, correct initial exporter probes,
the row17/Before receipt, no resumed receipt, durable cursor23 with22rows and a complete pending
cursor24 write with the same22rows. This locates divergence during resumed importer persistence
before the repeated exporter control. It does not identify the original exception or establish a
sharing violation, timeout, transient failure or defect in the exporter prerequisite.

The worker had discarded every caught exception and returned2 with empty stderr. This scoped
observability correction retains that same failure exit and emits one short line to the existing
bounded private stderr log: a closed worker phase, a closed category and numeric32-bit HResult.
Phases describe arguments, control export/receipt, importer, recovered export, repeated control and
resume receipt. Categories are data, io, access, cancelled, argument or other. Arbitrary exception
types, messages, stacks, paths and source never enter this diagnostic line. Diagnostic output failure
does not replace the original exit code. There is no change to durability, exporter checks, measurement,
deadlines, retries, host selection or cleanup; a failed worker still produces no measurement.

If the repeated-control test itself fails unexpectedly, a best-effort `failure-context.json` under its
private owned test work directory retains only the generated run basename, last-started process
stage, fixed outer exception category/HResult and receipt/pending-file presence. It neither reads
nor republishes stderr/source/exception message text, records no absolute path, and is bounded by
its fixed schema plus a validated GUID run basename. It never masks the original assertion or
execution failure. The existing exact exception, exporter-control and wrong23-row assertions remain.

```powershell
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~OwnedWorkerFaultDiagnostics|FullyQualifiedName~FailureContextKeepsBounded" --logger "console;verbosity=minimal"
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

The four new requirements first failed4/0,exit1, then passed4/0/0,exit0,9seconds. They deliberately
throw controlled errors in import/control-export/repeated-control and prove fixed diagnostics,
privacy and no resumed receipt/measurement. Full fixture verification passes52tests,0failed/skipped,
exit0,95seconds:48baseline plus4new cases. Original26918full-suite handle was polled to terminal
completion. The three-path increment remains uncommitted for independent correctness/design reviews. Original failure artifacts
are untouched and the original cause remains unknown. No unchanged original-case rerun beyond the
authorized full suite, model-generated source, SDK/auth/model/native UI or reference execution occurred.

### Direct durable commit operation diagnostics

Two later retained Windows failures reported `phase=import category=access hresult=80070005`:
one during resume, with durable cursor24/22rows and pending cursor24/23rows; the other during
interruption, with durable cursor11/11rows and pending cursor12/11rows. Valid pending JSON does
not establish that flushing or closing completed, or that publication failed. Neither incident's
exact operation or cause is known; this diagnostic increment is not a persistence fix.

`DurableStateFile.Commit` now best-effort tags an original caught exception through
`Data[DurableStateFile.CommitOperationDataKey]`. Each tag identifies the directly caught call:
`pending-open`, `serialize`, `flush`, `close` or `publish`. Bare rethrows retain that exception,
HResult and throwing stack. Explicit `try/finally` performs the same disposal as the previous
`using`: a close failure during unwinding still replaces an earlier body failure. In that case
the tag identifies the caught close failure; it does not recover the displaced earlier error.
No operation is inferred from a last-entered phase or retained file. Tagging failure leaves the
original exception untouched and may leave the operation unreported.

The worker accepts only those five exact string values and appends ` operation=VALUE` to its
existing private diagnostic line. Missing, unknown, malformed, nonstring or unreadable tags do
not enter output; the ordinary phase/category/HResult line remains unchanged. No arbitrary
value is converted to text. Messages, paths, stacks, source and payloads remain private. The
worker still returns2 and the parent produces no measurement. File creation, serialization,
flush-to-disk, disposal and overwrite publication retain their existing order and arguments;
there are no retries, delays, deadline, permission or global-setting changes.

Deterministic real-directory conflicts exercise `pending-open` and `publish`, comparing the
original system exception type/HResult and retaining its system/Commit stack. Actual worker
cases prove the fixed operation suffix, private-path exclusion, expected receipt stage and no
measurement. Malformed and unknown tags prove that arbitrary diagnostic text is excluded.
Ordinary nondurable errors retain their previous exact output. Serialization, flush and close
failures are not injected or claimed as runtime verification; no generic I/O test seam was added.

```powershell
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~RealFileCommitFault|FullyQualifiedName~DurableCommitFaultReports|FullyQualifiedName~UnrecognizedDurableCommitTags|FullyQualifiedName~OwnedWorkerFaultDiagnostics|FullyQualifiedName~FailureContextKeepsBounded" --logger "console;verbosity=minimal"
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

The four new operation requirements first failed4/0, exit1. Focused verification then passes
10tests,0failed/skipped, exit0,25seconds. Full fixture verification passes58tests,0failed/skipped,
exit0,2minutes5seconds:52baseline plus6new cases. Original22814full-suite handle was polled to
terminal completion. The five-path increment awaits independent correctness/design reviews.
The retained incident directories remain untouched; no original-case repetition or solution-wide
retry is used as evidence of a fix. Model, SDK/auth, native UI and reference execution remain unrun.

### Bounded Windows publication resilience

The coordinator explicitly replanned this backend incident from further native-holder attribution
to a small publication-resilience change. Later original runs directly reported Windows
`phase=import category=access hresult=80070005 operation=publish`, including two interruption
failures before row17. A separate one-run, three-case owned-file experiment observed normal
publication succeed, a pending-source handle without delete sharing fail with io/80070020, and
a target handle without delete sharing fail with access/80070005. This demonstrates a compatible
controlled failure condition, not the actor or cause of any original failure. The source-reviewed
Restart Manager scratch qualifier remains ignored, unbuilt, unexecuted and deferred; it is not
fixture instrumentation or evidence of original attribution.

`Commit` now retries only `File.Move(pending, destination, overwrite: true)` when Windows returns
exactly an `UnauthorizedAccessException` with HResult80070005. There are at most5 total publication
attempts, fixed25millisecond waits, and a250millisecond elapsed guard checked before waiting and
before another attempt. The already-serialized, flushed and closed pending file is reused. No
serialization, flushing, close, worker, build, check or test is retried. Other platforms, exception
types, HRESULTs and operations retain immediate failure. An error with a different type/HResult
on a later attempt also propagates immediately as that original error.

Exhaustion rethrows the exact first eligible publication exception using `ExceptionDispatchInfo`,
preserving its HResult, original throwing stack and fixed `publish` operation tag. An unsuccessful
move does not trigger delete/copy or an alternate publication strategy; the old durable state and
flushed pending state remain retained. Successful recovery is the same overwrite publication and
must still satisfy every original recovery/exporter assertion. There are no public tuning knobs,
ACL/AV/security/global-setting changes, or changes to worker deadlines. The elapsed guard bounds
additional retry scheduling; it cannot impose a hard timeout on an individual filesystem call or
OS scheduling. An outer caller deadline still takes precedence, including shorter supplied limits.

Three controlled Windows real-file requirements first fail3/0, exit1. They release a target only
after its actual first native80070005, retain a permanent hold to verify bounded exhaustion and
exact first-exception identity, and switch to a pending-source hold to prove80070020 immediately
propagates without further retry or replacement. A temporary current-thread first-chance observer
supplies deterministic test synchronization and captures native exception identities; it is
always removed in `finally`, adds no production seam and records no arbitrary exception text.
The old and pending states, original error identity/HResult/stack, and successful exact output
are asserted. Those held-handle branches run only on Windows; Unix durability remains covered
by the ordinary recovery tests, without claiming Windows-lock behavior there.

```powershell
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~ReleasedWindowsTarget|FullyQualifiedName~PermanentlyHeldWindowsTarget|FullyQualifiedName~AWindowsSharingViolation" --logger "console;verbosity=minimal"
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~DurableStateFileTests|FullyQualifiedName~DurableCommitFaultReports|FullyQualifiedName~UnrecognizedDurableCommitTags|FullyQualifiedName~OwnedWorkerFaultDiagnostics|FullyQualifiedName~FailureContextKeepsBounded" --logger "console;verbosity=minimal"
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Focused verification passes13tests,0failed/skipped, exit0,24seconds. Full fixture verification
passes61tests,0failed/skipped, exit0,2minutes2seconds:58baseline plus3new cases. Original14817full
handle was polled to terminal completion. The three-path candidate awaits final independent
correctness/design rechecks. Original failed runs remain untouched. No original-case isolated rerun, full-solution
retry, RM/native-debugger execution, model/SDK/auth/native UI or reference execution occurred in
this increment. This is bounded behavior resilience with original actor/cause still unknown.
