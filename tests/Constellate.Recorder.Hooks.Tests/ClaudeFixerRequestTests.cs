using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeFixerRequestTests
{
    [Theory]
    [InlineData("task:only")]
    [InlineData("task:\"café🌟\"\\branch")]
    public async Task OriginalChildReceivesExactlyTaskIdBytesWithoutPrefixOrNewline(string task)
    {
        var options = await OptionsAsync(task, "");
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        byte[]? received = null;
        await using var owner = new OwnedStandardCliRun(launch, new CliFrameConsumer((bytes, _, _) =>
        {
            using var frame = JsonDocument.Parse(bytes);
            received = Convert.FromBase64String(frame.RootElement.GetProperty("bytes").GetString()!); return Task.CompletedTask;
        }, () => false, () => received is not null));
        var result = await owner.ExecuteAsync(_ => Task.CompletedTask).WaitAsync(TimeSpan.FromSeconds(35));
        Assert.Equal(StandardCliOutcome.Completed, result.Outcome);
        Assert.Equal(Encoding.UTF8.GetBytes(task), received);
        Assert.Equal(task, launch.Prompt);
        var args = launch.StartInfo().ArgumentList.ToArray();
        Assert.Equal(ClaudeCodingOptions.FixerPolicy, args[Array.IndexOf(args, "--append-system-prompt") + 1]);
        Assert.False(args.Any(value => new[] { task, options.ExpectedRevision!.Id, options.ExpectedRevision.Text, "caller ABI content" }.Any(hint => value.Contains(hint, StringComparison.Ordinal))), "caller-data-relocated-to-argv");
    }

    [Theory]
    [InlineData("arbitrary caller hint")]
    [InlineData("approved:r2")]
    [InlineData("Human's exact approved sentence.")]
    [InlineData("Move the durable checkpoint before the write; a paraphrase must not pass.")]
    [InlineData(" ")]
    public async Task FixerRejectsAllNonemptyCallerInstructionsRatherThanRelocatingThem(string instructions)
    {
        var options = await OptionsAsync("task:only", instructions);
        Assert.Throws<InvalidDataException>(() => options.Validate());
        Assert.Equal("task:only", options.Prompt);
    }

    private static async Task<ClaudeCodingOptions> OptionsAsync(string task, string instructions)
    {
        var launch = ClaudeCaptureTests.LaunchOptions("stdin-capture");
        var failed = Path.Combine(launch.PrivateParent, "failed.cs"); var bytes = Encoding.UTF8.GetBytes("// Sealed failed source\r\n");
        await File.WriteAllBytesAsync(failed, bytes);
        var sink = new ClaudeCaptureTests.RecordingSink();
        return new(launch, ClaudeCodingRole.Fixer, task, instructions, Encoding.UTF8.GetBytes("caller ABI content"), sink.Record,
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray()))
        {
            FailedImporter = new(failed, ClaudeSourceCapture.Digest(bytes), "artifact:failed"),
            ExpectedRevision = new("approved:r2", "Human's exact approved sentence.", "user-stated", "approved", DateTimeOffset.UtcNow, true)
        };
    }
}
