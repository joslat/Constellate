using Constellate.Checks;
using Xunit;

namespace CheckpointLab.Tests;

public sealed class RecoveryTests
{
    [Theory]
    [InlineData("r1", 17, WriteBoundary.Before, 23)]
    [InlineData("r2", 17, WriteBoundary.Before, 24)]
    [InlineData("r1", 17, WriteBoundary.After, 24)]
    [InlineData("r2", 17, WriteBoundary.After, 24)]
    [InlineData("r1", 7, WriteBoundary.Before, 23)]
    [InlineData("r2", 7, WriteBoundary.Before, 24)]
    [InlineData("r1", 7, WriteBoundary.After, 24)]
    [InlineData("r2", 7, WriteBoundary.After, 24)]
    public async Task SeparateProcessesRecoverTheObservedRowsAndPayloads(string revision, int row, WriteBoundary boundary, int count)
    {
        var directory = Path.Combine(Path.GetTempPath(), "constellate-recovery-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var result = await RecoveryExperiment.RunAsync(revision, directory, row, boundary, timeout.Token);
            Assert.Equal(17, result.InterruptedExitCode);
            Assert.Equal(0, result.ResumedExitCode);
            Assert.Equal(24, result.Cursor);
            Assert.Equal(count, result.Measurement.RowCount);
            Assert.Equal(count == 24, result.Measurement.Passed);
            Assert.Equal(count == 24 ? [] : new[] { row }, result.Measurement.Missing);
            Assert.Empty(result.Duplicates);
            Assert.Empty(result.IncorrectPayloads);
            Assert.Equal(count, new DurableStateFile(result.StatePath).Read().Rows.Length);
            Assert.Equal(result.Measurement.Artifact,
                await SourceArtifact.ObserveAsync(result.Measurement.Artifact.Path, revision == "r1" ? "ImportBatch.cs@1" : "ImportBatch.cs@2"));
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task ImporterArtifactsAreDistinctAndTheExporterControlStaysUnchanged()
    {
        var directory = Path.Combine(Path.GetTempPath(), "constellate-control-" + Guid.NewGuid().ToString("N"));
        try
        {
            var first = await RecoveryExperiment.RunAsync("r1", directory);
            var second = await RecoveryExperiment.RunAsync("r2", directory);
            Assert.NotEqual(first.Measurement.Artifact.Path, second.Measurement.Artifact.Path);
            Assert.NotEqual(first.Measurement.Artifact.Digest, second.Measurement.Artifact.Digest);
            Assert.NotEqual(first.Measurement.Artifact.Id, second.Measurement.Artifact.Id);
            Assert.Equal(first.Exporter, second.Exporter);
            Assert.Equal("rows=24; first=1; last=24", SummaryExport.Export(DurableStateFile.Input().Reverse()));
            Assert.Equal("rows=0; first=none; last=none", SummaryExport.Export([]));
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task InvalidExperimentInputsDoNotStartAWorker()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => RecoveryExperiment.RunAsync("made-up", Path.GetTempPath()));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => RecoveryExperiment.RunAsync("r1", Path.GetTempPath(), 25));
    }
}
