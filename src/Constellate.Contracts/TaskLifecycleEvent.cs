namespace Constellate.Contracts;

public static class TaskLifecycleEvent
{
    public const string FinishSourcePrefix = "host:task-finished:";
    public const string EndRequestSourcePrefix = "host:session-end-requested:";
    public const string ArchiveSourcePrefix = "host:task-archive:";
    public const string SessionEvidence = "session";
    public const string FileEvidence = "file-version";
    public const string CheckEvidence = "check";
}

public sealed record TaskEvidenceReference(string Kind, string Id);
