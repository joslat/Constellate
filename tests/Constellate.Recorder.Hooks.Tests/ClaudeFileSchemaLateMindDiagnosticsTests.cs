using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    [Fact]
    public async Task LateMindAfterFileSequenceReportsItsActualGuardWithoutOverwritingFirstRefusal()
    {
        var run = new MetadataRun();
        await run.ReadAsync(); await run.FirstWriteUseAsync();
        Assert.False(run.Capture.Failed); Assert.False(run.Capture.Completed);
        var before = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.Equal(JsonValueKind.Null, before.GetProperty("FirstRefusal").ValueKind);
        Assert.Equal(1, before.GetProperty("Calls").GetArrayLength()); // Existing guard admitted a file call only after read proof.
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(Use("late-mind", "mcp__constellate__read_handover",
            new { task = Options().TaskId })));
        Assert.Equal("claude_schema_unconfirmed", error.Message); Assert.True(run.Capture.Failed);
        var first = FirstSchemaRefusal(run.Capture);
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(Use("another-late-mind", "mcp__constellate__read_handover",
            new { task = Options().TaskId })));
        Assert.Equal(first.GetRawText(), FirstSchemaRefusal(run.Capture).GetRawText());
        Assert.Equal(1, JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetArrayLength());
        Assert.Equal("ToolDispatch", first.GetProperty("Stage").GetString());
        Assert.Equal("MindCallAfterFileSequence", first.GetProperty("Code").GetString());
        Assert.False(run.Capture.Completed);
    }
}
