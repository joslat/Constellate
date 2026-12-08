using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>
/// The one place that names what Claude Code is told in order to keep its own session and to continue it.
/// Without retention the launcher passes <c>--no-session-persistence</c>, as it always has. With retention it leaves that
/// flag out, so Claude Code keeps the chat in its own storage; a continuation adds <c>--resume</c> and the saved native id.
/// Source for both flags: docs/tracks/D-workbench-and-lifecycle.md (<c>claude --help</c> on 2.1.336 listed resume by session
/// id and stated that <c>--no-session-persistence</c> disables it) and docs/design/application.md. On 8 December 2026 a
/// real Claude Code 2.1.337 launched from this code without the first flag kept its chat, and a later process launched with
/// <c>--resume</c> and the saved id continued that chat (docs/reviews/2026-12-08-chat-resume-real.md).
/// </summary>
public sealed class ClaudeChatRetention
{
    internal const string DisablePersistenceFlag = "--no-session-persistence";
    internal const string ResumeFlag = "--resume";

    /// <summary>The native session to continue, or null for a first process whose native session is to be kept.</summary>
    public string? ResumeNativeSession { get; init; }

    /// <summary>
    /// For a continued process: the highest frame ordinal the ledger already holds for this session. The frames of this
    /// process are numbered after it, so that within the session one ordinal still names one frame. Each process starts
    /// its own count at one, and the ledger ties a command to its echo and its result by ordinal within the session.
    /// </summary>
    public long FramesBefore { get; init; }

    /// <summary>Called once, with the native session id this process reported in its first initialization frame.</summary>
    public required Func<string, CancellationToken, Task> NativeSessionObserved { get; init; }

    /// <summary>Read once, after the process has exited: true when the owner ended the chat, so this exit closes it.</summary>
    public required Func<bool> EndRequested { get; init; }

    internal static string[] Arguments(ClaudeChatRetention? retention) =>
        retention is null ? [DisablePersistenceFlag]
        : retention.ResumeNativeSession is { } native ? [ResumeFlag, native] : [];

    /// <summary>A bounded printable native id that can stand alone as one process argument.</summary>
    public static bool IsNativeSessionId(string? value) =>
        value is { Length: > 0 and <= ContractLimits.MaxIdentifierLength } && value[0] != '-' &&
        value.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_' or '.' or '/' or ':');

    public override string ToString() => "One opted-in native chat retention";
}

/// <summary>
/// What Constellate itself keeps in order to continue one opted-in chat: where Claude Code's own session is, and how the
/// owned process was started. It holds no message, no reply and no credential.
/// While the chat is open its ledger session has no end. The observed exit of its last process is held here, so that
/// ending the chat without starting Claude Code again can record that exit as the session's end.
/// </summary>
/// <param name="LastExitAt">When the exit of the chat's last process was observed, with <paramref name="LastExitCode"/>.</param>
/// <param name="LastExitUnsettled">
/// That exit was observed, but the cleanup of the process was not confirmed. It is kept to be shown, and it never becomes a
/// session end: the ledger takes one only after the process, its streams and its bridge have settled.
/// </param>
/// <param name="ResumeRefused">Claude Code did not continue this chat when asked, so it is not offered again.</param>
public sealed record ClaudeChatResumeRecord(int Version, string Workspace, string Session, string Task, string Harness,
    string NativeSession, string Checkout, string Model, bool RuleReadOnly, DateTimeOffset? LastExitAt = null, int? LastExitCode = null,
    bool LastExitUnsettled = false, bool ResumeRefused = false);

/// <summary>Private files under the app's run root, one for each kept chat. Never inside a workspace repository.</summary>
public static class ClaudeChatResumeRecords
{
    public const string Folder = "resumable-chats";
    public const string HarnessName = "claude-code";
    private const int MaxBytes = 8192;
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static string PathFor(string runsRoot, string workspace, string session) => Path.Combine(runsRoot, Folder,
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(workspace + "\0" + session))) + ".json");

    public static async Task WriteAsync(string runsRoot, ClaudeChatResumeRecord record, CancellationToken ct)
    {
        if (!IsValid(record)) throw new InvalidDataException("The chat resume record is invalid.");
        var folder = Path.Combine(runsRoot, Folder);
        // The record is the app's own. It is never written inside the workspace repository, nor around it.
        ClaudeFileCaptureFiles.Separate(record.Checkout, folder);
        if (Directory.Exists(folder)) StandardCliLaunch.RealPath(folder);
        else StandardCliLaunch.CreatePrivate(folder);
        var path = PathFor(runsRoot, record.Workspace, record.Session);
        var stage = path + ".new-" + Guid.NewGuid().ToString("N");
        try
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
            Platform.Current.RestrictNewFile(options);
            await using (var file = new FileStream(stage, options))
            {
                await file.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(record, Json), ct).ConfigureAwait(false);
                await file.FlushAsync(ct).ConfigureAwait(false);
            }
            File.Move(stage, path, overwrite: true);
        }
        finally { if (File.Exists(stage)) File.Delete(stage); }
    }

    /// <summary>Every readable record of this workspace and checkout. A file that does not fit is left alone and not offered.</summary>
    public static IReadOnlyList<ClaudeChatResumeRecord> Read(string runsRoot, string workspace, string checkout)
    {
        var folder = Path.Combine(runsRoot, Folder);
        var found = new List<ClaudeChatResumeRecord>();
        try
        {
            if (!Directory.Exists(folder)) return found;
            StandardCliLaunch.RealPath(folder);
            foreach (var path in Directory.EnumerateFiles(folder, "*.json").Take(4096))
            {
                try
                {
                    var file = new FileInfo(path);
                    if (file.Length is < 2 or > MaxBytes || (file.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    var record = JsonSerializer.Deserialize<ClaudeChatResumeRecord>(File.ReadAllBytes(path), Json);
                    if (record is null || !IsValid(record) || record.Workspace != workspace ||
                        !ClaudeFileCaptureFiles.Same(record.Checkout, checkout) ||
                        !string.Equals(Path.GetFileName(path), Path.GetFileName(PathFor(runsRoot, workspace, record.Session)), StringComparison.Ordinal))
                        continue;
                    found.Add(record);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException) { }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException) { }
        return found;
    }

    public static void Delete(string runsRoot, string workspace, string session)
    {
        try { File.Delete(PathFor(runsRoot, workspace, session)); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    private static bool IsValid(ClaudeChatResumeRecord record)
    {
        const string task = "task:", session = "session:";
        // The session is its task's first ("session:" and the task's identity) or another session on the same task.
        return record is { Version: 1, Harness: HarnessName, Model: "sonnet" or "haiku" } &&
            record.LastExitAt.HasValue == record.LastExitCode.HasValue && (record.LastExitAt.HasValue || !record.LastExitUnsettled) &&
            record.Workspace is { Length: > 0 and <= ContractLimits.MaxIdentifierLength } &&
            record.Task is { } owned && owned.StartsWith(task, StringComparison.Ordinal) &&
            Guid.TryParseExact(owned[task.Length..], "N", out _) && record.Session is { } kept && kept.StartsWith(session, StringComparison.Ordinal) &&
            Guid.TryParseExact(kept[session.Length..], "N", out _) &&
            ClaudeChatRetention.IsNativeSessionId(record.NativeSession) &&
            record.Checkout is { Length: > 0 } checkout && Path.IsPathFullyQualified(checkout);
    }
}
