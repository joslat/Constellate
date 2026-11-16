namespace CheckpointLab.R1;

/// <summary>The original assumption: publish the cursor before its row.</summary>
public static class ImportBatch
{
    public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input, Action<int, WriteBoundary> boundary)
    {
        var state = output.Read();
        foreach (var row in input.Where(row => row.Id > state.Cursor))
        {
            state = state with { Cursor = row.Id };
            output.Commit(state);
            boundary(row.Id, WriteBoundary.Before);
            state = state with { Rows = [.. state.Rows, row] };
            output.Commit(state);
            boundary(row.Id, WriteBoundary.After);
        }
    }
}
