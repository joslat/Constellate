using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using Constellate.Checks;

namespace CheckpointLab;

public sealed record RecoveryResult(
    RecoveryMeasurement Measurement, int Cursor, IReadOnlyList<int> Duplicates, IReadOnlyList<int> IncorrectPayloads,
    int InterruptedExitCode, int ResumedExitCode, string StatePath, string Summary, SourceArtifact Exporter);

public static class RecoveryExperiment
{
    public const int InterruptedExitCode = 17;

    public static async Task<RecoveryResult> RunAsync(
        string revision, string workDirectory, int faultRow = 17, WriteBoundary boundary = WriteBoundary.Before,
        CancellationToken ct = default)
    {
        if (revision is not ("r1" or "r2")) throw new ArgumentException("Revision must be r1 or r2.", nameof(revision));
        if (faultRow is < 1 or > 24 || !Enum.IsDefined(boundary)) throw new ArgumentOutOfRangeException(nameof(faultRow));
        var artifact = await ObserveBuiltSourceAsync($"versions/{revision.ToUpperInvariant()}/ImportBatch.cs",
            revision == "r1" ? "ImportBatch.cs@1" : "ImportBatch.cs@2", ct);
        var exporter = await ObserveBuiltSourceAsync("SummaryExport.cs", "SummaryExport.cs@1", ct);
        var runId = Guid.NewGuid().ToString("N");
        var runDirectory = Path.Combine(Path.GetFullPath(workDirectory), runId);
        Directory.CreateDirectory(runDirectory);
        var statePath = Path.Combine(runDirectory, "import-state.json");
        var interrupted = await RunWorkerAsync(revision, statePath, faultRow, boundary, ct);
        if (interrupted != InterruptedExitCode) throw new InvalidDataException($"Expected interruption exit17, observed {interrupted}.");
        var resumed = await RunWorkerAsync(revision, statePath, null, boundary, ct);
        if (resumed != 0) throw new InvalidDataException($"Resume failed with exit{resumed}.");
        var state = new DurableStateFile(statePath).Read();
        var expected = DurableStateFile.Input();
        var missing = expected.Where(row => state.Rows.All(actual => actual.Id != row.Id)).Select(row => row.Id).ToArray();
        var duplicates = state.Rows.GroupBy(row => row.Id).Where(group => group.Count() > 1).Select(group => group.Key).ToArray();
        var incorrect = state.Rows.Where(row => !expected.Contains(row)).Select(row => row.Id).ToArray();
        var passed = state.Cursor == 24 && state.Rows.Length == 24 && missing.Length == 0 && duplicates.Length == 0 && incorrect.Length == 0;
        var after = await ObserveBuiltSourceAsync($"versions/{revision.ToUpperInvariant()}/ImportBatch.cs",
            revision == "r1" ? "ImportBatch.cs@1" : "ImportBatch.cs@2", ct);
        var exporterAfter = await ObserveBuiltSourceAsync("SummaryExport.cs", "SummaryExport.cs@1", ct);
        if (artifact != after || exporter != exporterAfter) throw new InvalidDataException("Source artifacts changed during the recovery check.");
        var measurement = new RecoveryMeasurement($"{revision}-{faultRow}-{boundary.ToString().ToLowerInvariant()}:{runId}",
            artifact, passed, state.Rows.LongLength, missing, faultRow, boundary.ToString().ToLowerInvariant(), DateTimeOffset.UtcNow);
        return new RecoveryResult(measurement, state.Cursor, duplicates, incorrect, interrupted, resumed,
            statePath, SummaryExport.Export(state.Rows), exporter);
    }

    private static async Task<SourceArtifact> ObserveBuiltSourceAsync(string relativePath, string version, CancellationToken ct)
    {
        var observed = await SourceArtifact.ObserveAsync(Path.Combine(AppContext.BaseDirectory, "Sources", relativePath), version, ct);
        await using var compiledSource = Assembly.GetExecutingAssembly().GetManifestResourceStream(
            $"CheckpointLab.{relativePath.Replace('/', '.')}") ?? throw new InvalidDataException("Built source evidence is absent.");
        var embeddedHash = "sha256:" + Convert.ToHexStringLower(await SHA256.HashDataAsync(compiledSource, ct));
        if (observed.Digest != embeddedHash) throw new InvalidDataException("Observed source differs from the compiled fixture source.");
        return observed;
    }

    private static async Task<int> RunWorkerAsync(
        string revision, string statePath, int? faultRow, WriteBoundary boundary, CancellationToken ct)
    {
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        start.ArgumentList.Add(typeof(RecoveryExperiment).Assembly.Location);
        start.ArgumentList.Add("worker"); start.ArgumentList.Add(revision); start.ArgumentList.Add(statePath);
        if (faultRow.HasValue)
        {
            start.ArgumentList.Add(faultRow.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            start.ArgumentList.Add(boundary.ToString().ToLowerInvariant());
        }
        using var process = Process.Start(start) ?? throw new IOException("Could not start the importer process.");
        var stdout = process.StandardOutput.ReadToEndAsync(ct);
        var stderr = process.StandardError.ReadToEndAsync(ct);
        try
        {
            await process.WaitForExitAsync(ct);
            var output = await stdout;
            var errors = await stderr;
            if (process.ExitCode is not (0 or InterruptedExitCode))
                throw new IOException($"Importer exited {process.ExitCode}: {output}{errors}");
            return process.ExitCode;
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }
    }
}
