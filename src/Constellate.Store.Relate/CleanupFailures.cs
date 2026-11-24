namespace Constellate.Store.Relate;

// Fixed cleanup stages and exception types only; never messages, paths, commands or source content.
internal static class CleanupFailures
{
    internal static void TryAttach(Exception primary, IReadOnlyList<(string Stage, Exception Error)> failures)
    {
        if (failures.Count == 0) return;
        try
        {
            var previous = primary.Data["Constellate.CleanupFailures/v1"] as IReadOnlyList<string> ?? [];
            primary.Data["Constellate.CleanupFailures/v1"] = Array.AsReadOnly(previous.Concat(failures
                .Select(failure => failure.Stage + ":" + failure.Error.GetType().FullName)).ToArray());
        }
        catch { /* Unavailable diagnostics must not replace the original error. */ }
    }
}
