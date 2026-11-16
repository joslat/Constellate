using System.Text.Json;

namespace CheckpointLab;

public sealed record InputRow(int Id, string Payload);
public sealed record ImportState(int Cursor, InputRow[] Rows);
public enum WriteBoundary { Before, After }

/// <summary>Fixture output, not a ledger database. Each replacement is flushed before publication.</summary>
public sealed class DurableStateFile(string path)
{
    public ImportState Read() => File.Exists(path)
        ? JsonSerializer.Deserialize<ImportState>(File.ReadAllText(path)) ?? throw new InvalidDataException("Import state is empty.")
        : new ImportState(0, []);

    public void Commit(ImportState state)
    {
        var temporary = path + ".pending";
        using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(file, state);
            file.Flush(flushToDisk: true);
        }
        File.Move(temporary, path, overwrite: true);
    }

    public static InputRow[] Input() => Enumerable.Range(1, 24)
        .Select(id => new InputRow(id, $"payload-{id:D2}")).ToArray();
}
