using System.Security.Cryptography;
using System.Text;

namespace Constellate.Contracts;

/// <summary>
/// A session started on a task that already exists (7 December 2026; see docs/contract-decisions-continue-task.md). The event
/// keeps the person's own instruction for that one session beside the task's brief, which it does not replace. It names the
/// session the host will start, so that the session's first observations can be checked against it.
/// </summary>
public static class TaskContinuationEvent
{
    public const string SourcePrefix = "host:task-continued:";

    /// <summary>The source of the continuation that requested this session: one per session, so a retry returns its receipt.</summary>
    public static string Identity(string workspace, string session)
    {
        var input = $"{Encoding.UTF8.GetByteCount(workspace)}:{workspace}{Encoding.UTF8.GetByteCount(session)}:{session}";
        return SourcePrefix + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
    }
}
