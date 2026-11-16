using Xunit;

namespace CheckpointLab.Tests;

public sealed class DurableStateFileTests
{
    [Theory]
    [InlineData("pending-open")]
    [InlineData("publish")]
    public void RealFileCommitFaultRetainsOriginalErrorAndTagsOnlyTheDirectlyCaughtOperation(string operation)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "DurableRuns", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "private-controlled-secret-state.json");
        var pending = path + ".pending";
        if (operation == "pending-open") Directory.CreateDirectory(pending);
        else { Directory.CreateDirectory(path); File.WriteAllText(pending, "controlled pending file"); }

        var expected = Record.Exception(() =>
        {
            if (operation == "pending-open")
            {
                using var file = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None);
            }
            else File.Move(pending, path, overwrite: true);
        });
        var state = new ImportState(1, [new InputRow(1, "payload-01")]);
        var actual = Record.Exception(() => new DurableStateFile(path).Commit(state));

        Assert.NotNull(expected); Assert.NotNull(actual);
        Assert.Equal(expected.GetType(), actual.GetType()); Assert.Equal(expected.HResult, actual.HResult);
        Assert.Equal(operation, actual.Data["CheckpointLab.DurableCommitOperation"]);
        Assert.Contains("System.IO.", actual.StackTrace, StringComparison.Ordinal);
        Assert.Contains(nameof(DurableStateFile.Commit), actual.StackTrace, StringComparison.Ordinal);
        Assert.False(File.Exists(path));
        if (operation == "publish")
        {
            var retained = new DurableStateFile(pending).Read();
            Assert.Equal(state.Cursor, retained.Cursor); Assert.Equal(state.Rows, retained.Rows);
        }
    }
}
