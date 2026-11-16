namespace CheckpointLab.R2;

/// <summary>The corrected rule: publish each row and its cursor in one durable replacement.</summary>
public static class ImportBatch
{
    public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input, Action<int, WriteBoundary> boundary)
    {
        var state = output.Read();
        foreach (var row in input.Where(row => row.Id > state.Cursor))
        {
            boundary(row.Id, WriteBoundary.Before);
            state = new ImportState(row.Id, [.. state.Rows, row]);
            output.Commit(state);
            boundary(row.Id, WriteBoundary.After);
        }
    }
}
