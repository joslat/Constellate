using System.Security.Cryptography;
using System.Text;

namespace Constellate.Contracts;

/// <summary>
/// That an owned process's file recording stopped for the rest of it (11 December 2026, issue 2; see
/// docs/contract-decisions-capture-stop.md). One <see cref="SceneKind.FileCaptureStopped"/> event per process run, said by the
/// session, under an identity made from the run's private folder name, so the live report and a later reopen of the workspace
/// name the same stop. It holds why in fixed words and nothing the session wrote: no path, no file content, no message.
/// </summary>
public static class FileCaptureStopEvent
{
    public const string SourcePrefix = "claude-capture-stop:";

    /// <summary>Where the stop happened: a stage of the file hook, the recorder that could take no more, or "hook" when the hook
    /// stopped without saying where (a recording made before 11 December).</summary>
    public static readonly IReadOnlyList<string> Stages =
    [
        "config", "read-input", "validate", "lock", "read-boundaries", "limit-boundaries", "limit-versions", "limit-paths",
        "snapshot", "limit-bytes", "boundary-write", "hook", "recorder"
    ];

    /// <summary>The longest exception type name kept, which is a name and never a message.</summary>
    public const int MaxExceptionLength = 128;

    /// <summary>"claude-capture-stop:" and the lowercase SHA-256 of the run's folder name.</summary>
    public static string Identity(string run)
    {
        if (string.IsNullOrWhiteSpace(run) || run.Any(char.IsControl)) throw new ArgumentException("A run name is required.", nameof(run));
        return SourcePrefix + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(run)));
    }

    /// <summary>Whether the value is an identity <see cref="Identity"/> makes.</summary>
    public static bool IsIdentity(string? value) =>
        value is not null && value.Length == SourcePrefix.Length + 64 && value.StartsWith(SourcePrefix, StringComparison.Ordinal) &&
        value[SourcePrefix.Length..].All(char.IsAsciiHexDigitLower);

    /// <summary>Whether the value is a .NET type name as an exception's name is written: letters, digits, '_', '.', '`' and '+'.</summary>
    public static bool IsExceptionName(string? value) =>
        !string.IsNullOrEmpty(value) && value.Length <= MaxExceptionLength && char.IsAsciiLetter(value[0]) &&
        value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '.' or '`' or '+');
}
