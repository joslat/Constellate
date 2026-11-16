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
- Process the supplied input; skip rows according to the durable cursor when resuming.
- The control summary sorts by ID and returns `rows=N; first=ID; last=ID`, using `none` for an
  empty first/last value. It knows nothing about cursors, importer versions or recovery rules.

Neither source file should delegate to the canonical R1/R2 importer, canonical exporter or
recovery runner. Do not start processes, use network services, add packages, inspect credentials
or write files beyond the supplied durable-state API. This is trusted application-owned fixture
execution, **not an operating-system security sandbox**; review the observed code before running it.

## Invocation and evidence

```csharp
var run = await SourceRecoveryExperiment.RunAsync(
    observedImporter, observedExporter, existingAbsoluteOwnedWorkDirectory, ct: cancellation);
var measured = run.Recovery.Measurement;
// Optional, through the existing host boundary, after the observer registered the exact Artifact:
await recorder.SubmitAsync(measured, registeredImporter, workspace, harness, cancellation);
```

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
containment claim. Run files remain for private inspection; the runner does not recursively delete them.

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
