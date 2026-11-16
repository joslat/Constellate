using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using Xunit;

namespace CheckpointLab.Tests;

public sealed class DurableStateFileTests
{
    [Fact]
    public void ReleasedWindowsTargetPublishesTheSameFlushedPendingStateAfterItsFirstNativeFailure()
    {
        if (!OperatingSystem.IsWindows()) return;
        var sample = PublicationCase();
        using var holder = new FileStream(sample.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var owner = Environment.CurrentManagedThreadId; Exception? first = null; var releaseFailed = false;
        void OnError(object? sender, FirstChanceExceptionEventArgs args)
        {
            if (Environment.CurrentManagedThreadId != owner || first is not null ||
                args.Exception is not UnauthorizedAccessException { HResult: unchecked((int)0x80070005) }) return;
            first = args.Exception;
            try { holder.Dispose(); } catch (Exception) { releaseFailed = true; }
        }
        Exception? actual;
        AppDomain.CurrentDomain.FirstChanceException += OnError;
        try { actual = Record.Exception(() => new DurableStateFile(sample.Path).Commit(sample.Next)); }
        finally { AppDomain.CurrentDomain.FirstChanceException -= OnError; }
        Assert.True(first is not null, "The controlled target did not produce its required native access failure.");
        Assert.False(releaseFailed);
        Assert.True(actual is null, "Publication did not recover after the controlled target handle was released.");
        Assert.Equal("publish", first!.Data[DurableStateFile.CommitOperationDataKey]);
        EqualState(sample.Next, new DurableStateFile(sample.Path).Read());
        Assert.False(File.Exists(sample.Path + ".pending"));
    }

    [Fact]
    public void PermanentlyHeldWindowsTargetIsBoundedAndRethrowsTheFirstNativeErrorWithBothStatesRetained()
    {
        if (!OperatingSystem.IsWindows()) return;
        var sample = PublicationCase();
        using var holder = new FileStream(sample.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var owner = Environment.CurrentManagedThreadId; Exception? first = null;
        var errors = new HashSet<Exception>(ReferenceEqualityComparer.Instance);
        void OnError(object? sender, FirstChanceExceptionEventArgs args)
        {
            if (Environment.CurrentManagedThreadId != owner ||
                args.Exception is not UnauthorizedAccessException { HResult: unchecked((int)0x80070005) }) return;
            first ??= args.Exception; errors.Add(args.Exception);
        }
        Exception? actual; var timer = Stopwatch.StartNew();
        AppDomain.CurrentDomain.FirstChanceException += OnError;
        try { actual = Record.Exception(() => new DurableStateFile(sample.Path).Commit(sample.Next)); }
        finally { AppDomain.CurrentDomain.FirstChanceException -= OnError; }
        timer.Stop();
        Assert.True(first is not null && ReferenceEquals(first, actual), "Exhaustion did not retain the exact first native exception.");
        Assert.InRange(errors.Count, 1, 5);
        Assert.True(errors.Count >= 2 || timer.Elapsed >= TimeSpan.FromMilliseconds(250), "Publication made no bounded recovery attempt.");
        Assert.True(timer.Elapsed < TimeSpan.FromSeconds(2), "Controlled publication exceeded its bounded failure allowance.");
        Assert.Equal(unchecked((int)0x80070005), actual!.HResult);
        Assert.Equal("publish", actual.Data[DurableStateFile.CommitOperationDataKey]);
        Assert.Contains("System.IO.", actual.StackTrace, StringComparison.Ordinal);
        Assert.Contains(nameof(DurableStateFile.Commit), actual.StackTrace, StringComparison.Ordinal);
        EqualState(sample.Old, new DurableStateFile(sample.Path).Read());
        EqualState(sample.Next, new DurableStateFile(sample.Path + ".pending").Read());
    }

    [Fact]
    public void AWindowsSharingViolationDuringPublicationStopsImmediatelyWithItsOwnOriginalError()
    {
        if (!OperatingSystem.IsWindows()) return;
        var sample = PublicationCase();
        using var holder = new FileStream(sample.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        FileStream? pendingHolder = null; var switchFailed = false;
        var owner = Environment.CurrentManagedThreadId; Exception? first = null; Exception? sharing = null;
        var errors = new HashSet<Exception>(ReferenceEqualityComparer.Instance);
        void OnError(object? sender, FirstChanceExceptionEventArgs args)
        {
            if (Environment.CurrentManagedThreadId != owner) return;
            if (args.Exception is UnauthorizedAccessException { HResult: unchecked((int)0x80070005) })
            {
                errors.Add(args.Exception);
                if (first is not null) return;
                first = args.Exception;
                try
                {
                    pendingHolder = new FileStream(sample.Path + ".pending", FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    holder.Dispose();
                }
                catch (Exception) { switchFailed = true; }
            }
            else if (args.Exception is IOException { HResult: unchecked((int)0x80070020) })
            { sharing ??= args.Exception; errors.Add(args.Exception); }
        }
        Exception? actual;
        AppDomain.CurrentDomain.FirstChanceException += OnError;
        try { actual = Record.Exception(() => new DurableStateFile(sample.Path).Commit(sample.Next)); }
        finally { AppDomain.CurrentDomain.FirstChanceException -= OnError; pendingHolder?.Dispose(); }
        Assert.False(switchFailed);
        Assert.True(sharing is not null && ReferenceEquals(sharing, actual), "A noneligible publication error was replaced or retried.");
        Assert.Equal(2, errors.Count);
        Assert.Equal(unchecked((int)0x80070020), actual!.HResult);
        Assert.Equal("publish", actual.Data[DurableStateFile.CommitOperationDataKey]);
        EqualState(sample.Old, new DurableStateFile(sample.Path).Read());
        EqualState(sample.Next, new DurableStateFile(sample.Path + ".pending").Read());
    }

    private static (string Path, ImportState Old, ImportState Next) PublicationCase()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "DurableRuns", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "controlled-publication.json");
        var old = new ImportState(1, [new InputRow(1, "payload-01")]);
        var next = new ImportState(2, [.. old.Rows, new InputRow(2, "payload-02")]);
        File.WriteAllText(path, JsonSerializer.Serialize(old));
        return (path, old, next);
    }

    private static void EqualState(ImportState expected, ImportState actual)
    { Assert.Equal(expected.Cursor, actual.Cursor); Assert.Equal(expected.Rows, actual.Rows); }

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
