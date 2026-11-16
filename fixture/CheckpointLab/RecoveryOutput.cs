namespace CheckpointLab;

/// <summary>The recovery verdict is the same for authored fixtures and independently observed source.</summary>
internal sealed record RecoveryOutput(bool Passed, IReadOnlyList<int> Missing,
    IReadOnlyList<int> Duplicates, IReadOnlyList<int> IncorrectPayloads)
{
    internal static RecoveryOutput Evaluate(ImportState state)
    {
        if (state.Rows is null || state.Rows.Any(row => row is null))
            throw new InvalidDataException("Importer produced invalid durable state.");
        var expected = DurableStateFile.Input();
        var missing = expected.Where(row => state.Rows.All(actual => actual.Id != row.Id)).Select(row => row.Id).ToArray();
        var duplicates = state.Rows.GroupBy(row => row.Id).Where(group => group.Count() > 1).Select(group => group.Key).ToArray();
        var incorrect = state.Rows.Where(row => !expected.Contains(row)).Select(row => row.Id).ToArray();
        var passed = state.Cursor == 24 && state.Rows.Length == 24 && missing.Length == 0 && duplicates.Length == 0 && incorrect.Length == 0;
        return new(passed, missing, duplicates, incorrect);
    }
}
