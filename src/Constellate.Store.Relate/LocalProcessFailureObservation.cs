namespace Constellate.Store.Relate;

// Fixed observations of the original local process operation, never command, path, input or output text.
// Linked cancellation includes caller cancellation; these facts do not identify when a timer or native exit occurred.
// The await boundary records these facts only after a child was obtained and linked cancellation was observed.
internal sealed record LocalProcessFailureObservation
{
    private const string Key = "Constellate.LocalProcessFailure/v1";

    public long? StartEnteredMs { get; init; }
    public long? StartReturnedMs { get; init; }
    public long? FailureObservedMs { get; init; }
    public bool? CallerCancellationRequested { get; init; }
    public bool? LinkedCancellationRequested { get; init; }
    public TaskStatus? StdoutAtFailure { get; init; }
    public TaskStatus? StderrAtFailure { get; init; }
    public TaskStatus? WriteAtFailure { get; init; }
    public TaskStatus? ExitAtFailure { get; init; }
    public long? CleanupEnteredMs { get; init; }
    public bool? ExitedBeforeStop { get; init; }
    public bool? StopRequested { get; init; }
    public long? CleanupFinishedMs { get; init; }
    public bool? CleanupJoined { get; init; }
    public TaskStatus? StdoutAfterCleanup { get; init; }
    public TaskStatus? StderrAfterCleanup { get; init; }
    public TaskStatus? WriteAfterCleanup { get; init; }
    public TaskStatus? ExitAfterCleanup { get; init; }
    public TaskStatus? ReapAfterCleanup { get; init; }
    public int? ExitCode { get; init; }

    internal static void TryAttach(Exception error, LocalProcessFailureObservation observation)
    {
        try { error.Data[Key] = observation; } catch { }
    }

    internal static LocalProcessFailureObservation? TryRead(Exception error)
    {
        try { return error.Data[Key] as LocalProcessFailureObservation; }
        catch { return null; }
    }
}
