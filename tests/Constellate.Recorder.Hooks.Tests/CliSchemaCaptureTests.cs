using System.Text;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class CliSchemaCaptureTests(ITestOutputHelper diagnosticOutput)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BothStreamsReachTheOriginalDrainsAndOnlyDefaultModeRetainsRawMarkers(bool schemaOnly)
    {
        var launch = await PrepareAsync("schema-markers");
        var frames = 0;
        var consumer = new CliFrameConsumer((bytes, _, _) =>
        {
            using var frame = JsonDocument.Parse(bytes);
            Assert.Equal("synthetic-schema", frame.RootElement.GetProperty("type").GetString());
            Assert.Equal(SyntheticCliProgram.SchemaStdoutMarker, frame.RootElement.GetProperty("value").GetString());
            frames++; return Task.CompletedTask;
        }, () => false, () => frames == 1);
        // Omit the new argument for the default case, so accidental default changes are visible.
        await using var run = schemaOnly ? new OwnedStandardCliRun(launch, consumer, persistRawOutput: false)
            : new OwnedStandardCliRun(launch, consumer);
        var starts = 0;
        var original = run.ExecuteAsync(_ => { starts++; return Task.CompletedTask; });
        Assert.Same(original, run.ExecuteAsync(_ => throw new InvalidOperationException("second-start")));
        var result = await original.WaitAsync(TimeSpan.FromSeconds(35));
        Assert.Equal(StandardCliOutcome.Completed, result.Outcome);
        Assert.Equal(0, result.ExitCode);
        Assert.True(result.ChildClosed && result.PipesDrained);
        Assert.False(result.CallOutcomeUncertain);
        Assert.Equal(Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(new
            { type = "synthetic-schema", value = SyntheticCliProgram.SchemaStdoutMarker }) + Environment.NewLine), result.StdoutBytes);
        Assert.Equal(Encoding.UTF8.GetByteCount(SyntheticCliProgram.SchemaStderrMarker + Environment.NewLine), result.StderrBytes);
        Assert.Equal(1, frames); Assert.Equal(1, starts);
        var close = run.DisposeAsync().AsTask();
        await close.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Same(close, run.DisposeAsync().AsTask());
        Assert.True(original.IsCompletedSuccessfully);
        if (!schemaOnly)
        {
            Assert.Contains(SyntheticCliProgram.SchemaStdoutMarker, await File.ReadAllTextAsync(Path.Combine(launch.Directory, "stdout.jsonl")), StringComparison.Ordinal);
            Assert.Contains(SyntheticCliProgram.SchemaStderrMarker, await File.ReadAllTextAsync(Path.Combine(launch.Directory, "stderr.raw")), StringComparison.Ordinal);
        }
        else
        {
            AssertNoRawFiles(launch);
            // Scan the entire owned launch tree, including config/workspace/metadata, after originals joined.
            var files = Directory.GetFiles(launch.Directory, "*", SearchOption.AllDirectories);
            Assert.NotEmpty(files);
            foreach (var path in files)
            {
                var text = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(path));
                foreach (var marker in new[] { SyntheticCliProgram.SchemaStdoutMarker, SyntheticCliProgram.SchemaStderrMarker })
                {
                    Assert.DoesNotContain(marker, path, StringComparison.Ordinal);
                    Assert.DoesNotContain(marker, text, StringComparison.Ordinal);
                }
            }
        }
    }

    [Fact]
    public async Task NoRawModeRequiresAnExplicitConsumerBeforeStartingAnyChild()
    {
        var launch = await PrepareAsync("schema-markers");
        Assert.Throws<ArgumentNullException>(() => new OwnedStandardCliRun(launch, null, persistRawOutput: false));
        AssertNoRawFiles(launch);
    }

    [Theory]
    [InlineData("flood", StandardCliOutcome.CaptureLimit)]
    [InlineData("schema-stdout-flood", StandardCliOutcome.CaptureLimit)]
    [InlineData("schema-long-frame", StandardCliOutcome.InvalidProtocol)]
    [InlineData("invalid", StandardCliOutcome.InvalidProtocol)]
    public async Task NoRawModePreservesBothByteCapsFrameCapAndProtocolFailureWithJoinedOriginals(string mode, StandardCliOutcome expected)
    {
        var limit = mode == "schema-long-frame" ? 1_048_576 : 1024;
        var launch = await PrepareAsync(mode, limit);
        var consumer = new CliFrameConsumer((bytes, _, _) =>
        {
            using var frame = JsonDocument.Parse(bytes);
            return Task.CompletedTask;
        }, () => false, () => true);
        await using var run = new OwnedStandardCliRun(launch, consumer, persistRawOutput: false);
        var original = run.ExecuteAsync(_ => Task.CompletedTask);
        var result = await original.WaitAsync(TimeSpan.FromSeconds(35));
        Assert.Equal(expected, result.Outcome);
        Assert.True(result.ChildClosed && result.PipesDrained);
        Assert.True(result.CallOutcomeUncertain);
        Assert.Null(result.Observation);
        if (mode == "flood") Assert.True(result.StderrBytes > limit);
        if (mode == "schema-stdout-flood") Assert.True(result.StdoutBytes > limit);
        if (mode == "schema-long-frame") Assert.InRange(result.StdoutBytes, 262145, limit);
        var close = run.DisposeAsync().AsTask();
        await close.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Same(close, run.DisposeAsync().AsTask());
        Assert.True(original.IsCompletedSuccessfully);
        AssertNoRawFiles(launch);
    }

    private async Task<StandardCliLaunch> PrepareAsync(string mode, int limit = 1_048_576)
    {
        try
        {
            return await StandardCliLaunch.PrepareAsync(
                new(StandardCliHarness.ClaudeCode, StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(),
                    typeof(SyntheticCliProgram).Assembly.Location, ClaudeCaptureTests.PrivateRoot(), "import.checkpoint", StandardCliProtocolTests.Binding())
                {
                    Timeout = TimeSpan.FromSeconds(30), CaptureByteLimit = limit,
                    ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", mode, "claude"]
                });
        }
        catch (InvalidDataException error) when (error.Message == "standard_cli_launch_invalid")
        {
            try
            {
                object? Read(string key) { try { return error.Data[key]; } catch { return null; } }
                string? Text(string key, string[] allowed) => Read(key) is string value && allowed.Contains(value, StringComparer.Ordinal) ? value : null;
                int? Number(string key) => Read(key) is int value ? value : null;
                bool? Flag(string key) => Read(key) is bool value ? value : null;
                string? Status(string key) => Text(key, ["Created", "WaitingForActivation", "WaitingToRun", "Running",
                    "WaitingForChildrenToComplete", "RanToCompletion", "Canceled", "Faulted"]);
                object Snapshot(string prefix) => new
                {
                    Phase = Text(prefix + ".Phase", ["wait-for-original-exit-and-drains", "check-original-exit-code", "after-original-settlement"]),
                    Kind = Text(prefix + ".Kind", ["cancelled", "io", "timeout", "invalid-data", "process", "other"]),
                    IOExceptionHResult = Number(prefix + ".IOExceptionHResult"),
                    ChildExited = Flag(prefix + ".ChildExited"), ExitCode = Number(prefix + ".ExitCode"),
                    CallerCancelled = Flag(prefix + ".CallerCancelled"), LinkedCancelled = Flag(prefix + ".LinkedCancelled"),
                    ExitTask = Status(prefix + ".ExitTask"), StdoutTask = Status(prefix + ".StdoutTask"),
                    StderrTask = Status(prefix + ".StderrTask"), SettlementTask = Status(prefix + ".SettlementTask"),
                    StdoutCharacters = Number(prefix + ".StdoutCharacters"), StderrCharacters = Number(prefix + ".StderrCharacters")
                };
                diagnosticOutput.WriteLine(JsonSerializer.Serialize(new
                {
                    Fixture = "CliSchemaCaptureTests", Boundary = "StandardCliPreparationRefusal",
                    FirstPreTermination = Snapshot("GitInit.First"), FinalSameOriginalSettlement = Snapshot("GitInit.Final"),
                    Interpretation = "cancellation-flags-are-observations-not-cause"
                }));
            }
            catch { }
            throw;
        }
    }
    private static void AssertNoRawFiles(StandardCliLaunch launch)
    {
        Assert.False(File.Exists(Path.Combine(launch.Directory, "stdout.jsonl")));
        Assert.False(File.Exists(Path.Combine(launch.Directory, "stderr.raw")));
    }
}
