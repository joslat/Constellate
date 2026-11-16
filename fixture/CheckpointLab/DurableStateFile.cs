using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Text.Json;

namespace CheckpointLab;

public sealed record InputRow(int Id, string Payload);
public sealed record ImportState(int Cursor, InputRow[] Rows);
public enum WriteBoundary { Before, After }

/// <summary>Fixture output, not a ledger database. Each replacement is flushed before publication.</summary>
public sealed class DurableStateFile(string path)
{
    public const string CommitOperationDataKey = "CheckpointLab.DurableCommitOperation";

    public ImportState Read() => File.Exists(path)
        ? JsonSerializer.Deserialize<ImportState>(File.ReadAllText(path)) ?? throw new InvalidDataException("Import state is empty.")
        : new ImportState(0, []);

    public void Commit(ImportState state)
    {
        var temporary = path + ".pending";
        FileStream file;
        try { file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None); }
        catch (Exception error) { TagCommitFault(error, "pending-open"); throw; }
        try
        {
            try { JsonSerializer.Serialize(file, state); }
            catch (Exception error) { TagCommitFault(error, "serialize"); throw; }
            try { file.Flush(flushToDisk: true); }
            catch (Exception error) { TagCommitFault(error, "flush"); throw; }
        }
        finally
        {
            // Preserve using's disposal/unwind behavior, while identifying a directly caught close failure.
            try { file.Dispose(); }
            catch (Exception error) { TagCommitFault(error, "close"); throw; }
        }
        Publish(temporary, path);
    }

    private static void Publish(string temporary, string destination)
    {
        const int attempts = 5, pauseMilliseconds = 25, budgetMilliseconds = 250;
        var started = Stopwatch.GetTimestamp();
        ExceptionDispatchInfo? first = null;
        for (var attempt = 1; ; attempt++)
        {
            try { File.Move(temporary, destination, overwrite: true); return; }
            catch (Exception error)
            {
                TagCommitFault(error, "publish");
                if (!OperatingSystem.IsWindows() || error is not UnauthorizedAccessException ||
                    error.HResult != unchecked((int)0x80070005)) throw;
                first ??= ExceptionDispatchInfo.Capture(error);
                if (attempt >= attempts || Stopwatch.GetElapsedTime(started).TotalMilliseconds + pauseMilliseconds > budgetMilliseconds)
                    first.Throw();
                Thread.Sleep(pauseMilliseconds);
                if (Stopwatch.GetElapsedTime(started).TotalMilliseconds >= budgetMilliseconds) first.Throw();
            }
        }
    }

    private static void TagCommitFault(Exception error, string operation)
    {
        try { error.Data[CommitOperationDataKey] = operation; }
        catch (Exception) { } // Diagnostic tagging must not replace the original exception.
    }

    public static InputRow[] Input() => Enumerable.Range(1, 24)
        .Select(id => new InputRow(id, $"payload-{id:D2}")).ToArray();
}
