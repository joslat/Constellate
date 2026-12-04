using System.Text.Json;
using Constellate.Checks;

namespace CheckpointLab;

public sealed record SourceRecoveryLimits
{
    public TimeSpan BuildTimeout { get; init; } = TimeSpan.FromMinutes(2);
    public TimeSpan WorkerTimeout { get; init; } = TimeSpan.FromSeconds(15);
    internal void Validate()
    {
        foreach (var value in new[] { BuildTimeout, WorkerTimeout })
            if (value <= TimeSpan.Zero || value > TimeSpan.FromMinutes(3))
                throw new ArgumentOutOfRangeException(nameof(value), "Source recovery deadlines must be positive and at most three minutes.");
    }
}

public sealed record SourceRecoveryResult(RecoveryResult Recovery, string RunDirectory, string AssemblyDigest,
    string ControlSummary, int InterruptedProcessId, int ResumedProcessId);

/// <summary>
/// Compiles and tests app-owned observed source. This is a trusted local fixture, not a sandbox or an ingestion service.
/// A build, identity or execution error produces no RecoveryMeasurement. It never substitutes the canonical importer.
/// </summary>
public static class SourceRecoveryExperiment
{
    public static Task<SourceRecoveryResult> RunAsync(SourceArtifact importer, SourceArtifact exporter,
        string ownedWorkDirectory, string dotnetPath, int faultRow = 17, WriteBoundary boundary = WriteBoundary.Before,
        SourceRecoveryLimits? limits = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dotnetPath);
        return RunCoreAsync(importer, exporter, ownedWorkDirectory, faultRow, boundary, limits, ct, dotnetPath);
    }

    public static Task<SourceRecoveryResult> RunAsync(SourceArtifact importer, SourceArtifact exporter,
        string ownedWorkDirectory, int faultRow = 17, WriteBoundary boundary = WriteBoundary.Before,
        SourceRecoveryLimits? limits = null, CancellationToken ct = default) =>
        RunCoreAsync(importer, exporter, ownedWorkDirectory, faultRow, boundary, limits, ct, null);

    private static async Task<SourceRecoveryResult> RunCoreAsync(SourceArtifact importer, SourceArtifact exporter,
        string ownedWorkDirectory, int faultRow, WriteBoundary boundary, SourceRecoveryLimits? limits, CancellationToken ct, string? dotnetPath)
    {
        if (faultRow is < 1 or > 24 || !Enum.IsDefined(boundary)) throw new ArgumentOutOfRangeException(nameof(faultRow));
        limits ??= new(); limits.Validate();
        ct.ThrowIfCancellationRequested();
        var build = await ObservedSourceBuild.CreateAsync(importer, exporter, ownedWorkDirectory, limits, ct, dotnetPath);
        try
        {
            var statePath = Path.Combine(build.Directory, "import-state.json");
            var baselinePath = Path.Combine(build.Directory, "control.json");
            var faultPath = Path.Combine(build.Directory, "fault.json");
            var resumedPath = Path.Combine(build.Directory, "resumed.json");
            var control = await build.RunWorkerAsync("control", [baselinePath], limits.WorkerTimeout, ct);
            if (control.ExitCode != 0) throw new InvalidDataException("Observed exporter could not complete; no recovery result is available.");
            var baseline = await ReadAsync<WorkerSummary>(baselinePath, ct);
            if (baseline.ProcessId != control.ProcessId || baseline.Summary is null || baseline.ControlSummary is null)
                throw new InvalidDataException("Observed exporter returned an invalid control receipt.");
            await build.VerifyAsync(ct);
            RequireSummary(baseline.Summary, DurableStateFile.Input());
            RequireSummary(baseline.ControlSummary, DurableStateFile.Input());
            RequireSummary(baseline.EmptySummary, []);
            RequireSummary(baseline.SubsetSummary, DurableStateFile.Input().Reverse().Take(3));

            var interrupted = await build.RunWorkerAsync("interrupt", [statePath, faultPath,
                faultRow.ToString(System.Globalization.CultureInfo.InvariantCulture), boundary.ToString().ToLowerInvariant()], limits.WorkerTimeout, ct);
            if (interrupted.ExitCode != RecoveryExperiment.InterruptedExitCode)
                throw new InvalidDataException("The observed importer did not reach the requested interruption; no recovery result is available.");
            var fault = await ReadAsync<WorkerFault>(faultPath, ct);
            if (fault.ProcessId != interrupted.ProcessId || fault.Row != faultRow || fault.Boundary != boundary.ToString().ToLowerInvariant())
                throw new InvalidDataException("The requested importer boundary was not observed.");
            await build.VerifyAsync(ct);

            var resumed = await build.RunWorkerAsync("resume", [statePath, resumedPath], limits.WorkerTimeout, ct);
            if (resumed.ExitCode != 0) throw new InvalidDataException("Observed importer resume failed; no recovery result is available.");
            var summary = await ReadAsync<WorkerSummary>(resumedPath, ct);
            if (summary.ProcessId != resumed.ProcessId || summary.Summary is null || summary.ControlSummary != baseline.ControlSummary)
                throw new InvalidDataException("The observed exporter control did not remain stable.");
            await build.VerifyAsync(ct);
            RequireSummary(summary.ControlSummary, DurableStateFile.Input());

            // The parent measures durable output itself; importer stdout cannot claim a pass or a row count.
            await build.RetainResultAsync(statePath, ct);
            var retainedStatePath = build.EvidencePath(statePath);
            var stateInfo = new FileInfo(retainedStatePath);
            if (!stateInfo.Exists || stateInfo.Length > 1_048_576) throw new InvalidDataException("Observed durable output is absent or exceeds one MiB.");
            var state = new DurableStateFile(retainedStatePath).Read();
            var evaluated = RecoveryOutput.Evaluate(state);
            RequireSummary(summary.Summary, state.Rows);
            var retainedImporter = build.Importer with { Path = build.EvidencePath(build.Importer.Path) };
            var retainedExporter = build.Exporter with { Path = build.EvidencePath(build.Exporter.Path) };
            var measurement = new RecoveryMeasurement("observed-" + faultRow + "-" + boundary.ToString().ToLowerInvariant() + ":" + Guid.NewGuid().ToString("N"),
                retainedImporter, evaluated.Passed, state.Rows.LongLength, evaluated.Missing, faultRow, boundary.ToString().ToLowerInvariant(), DateTimeOffset.UtcNow);
            return new(new(measurement, state.Cursor, evaluated.Duplicates, evaluated.IncorrectPayloads, interrupted.ExitCode, resumed.ExitCode,
                retainedStatePath, summary.Summary, retainedExporter), build.EvidenceDirectory, build.AssemblyDigest, baseline.ControlSummary,
                interrupted.ProcessId, resumed.ProcessId);
        }
        catch (Exception error)
        {
            build.RecordFailure(error);
            throw;
        }
    }

    private static void RequireSummary(string? actual, IEnumerable<InputRow> rows)
    {
        // The fixed formatter is an oracle only; results retain the actual observed exporter output.
        var expected = SummaryExport.Export(rows);
        if (!string.Equals(actual?.Replace("; ", ";", StringComparison.Ordinal), expected.Replace("; ", ";", StringComparison.Ordinal), StringComparison.Ordinal))
            throw new InvalidDataException("Observed exporter summary does not match its supplied rows; no recovery result is available.");
    }

    private static async Task<T> ReadAsync<T>(string path, CancellationToken ct)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length > 65_536) throw new InvalidDataException("Observed worker receipt is missing or too large.");
        return JsonSerializer.Deserialize<T>(await File.ReadAllTextAsync(path, ct))
            ?? throw new InvalidDataException("Observed worker receipt is invalid.");
    }

    private sealed record WorkerFault(int ProcessId, int Row, string Boundary);
    private sealed record WorkerSummary(int ProcessId, string Summary, string ControlSummary,
        string? EmptySummary = null, string? SubsetSummary = null);
}
