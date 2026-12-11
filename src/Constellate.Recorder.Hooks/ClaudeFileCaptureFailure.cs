using System.Text.Json;
using System.Text.RegularExpressions;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Where the file hook is in one call, for <see cref="ClaudeFileCaptureFailure"/> when the call fails.</summary>
internal sealed class ClaudeFileHookProgress
{
    internal string Stage { get; set; } = "config";
    internal string? Phase { get; set; }
    internal string? Tool { get; set; }
    internal long? Ordinal { get; set; }
}

/// <summary>
/// Why the file hook stopped a session's file recording, in fixed words only, written once beside <c>capture.failed</c>
/// (issue 2, 11 December 2026). It holds the stage, the exception's type name, whether the hook's 15 s ran out, the phase, the
/// tool, the ordinal the boundary would have had and when. Never the tool's input, a path, file content or an error message.
/// </summary>
internal sealed record ClaudeFileCaptureFailure(int Version, DateTimeOffset At, string Stage, string Exception, bool TimedOut,
    string? Phase, string? Tool, long? Ordinal)
{
    internal const string FileName = "capture.failure.json";
    private const int MaxBytes = 2048;

    /// <summary>Every stage the hook names, in its order.</summary>
    internal static readonly string[] Stages = ["config", "read-input", "validate", "lock", "read-boundaries", "limit-boundaries",
        "limit-versions", "limit-paths", "snapshot", "limit-bytes", "boundary-write"];

    private static readonly Regex TypeName = new("^[A-Za-z][A-Za-z0-9]{0,63}$", RegexOptions.CultureInvariant);

    /// <summary>The record in <paramref name="directory"/>, or null when there is none or it is not one the hook writes.</summary>
    internal static async Task<ClaudeFileCaptureFailure?> ReadAsync(string directory, CancellationToken ct)
    {
        var path = Path.Combine(directory, FileName);
        if (!File.Exists(path)) return null;
        try
        {
            var bytes = await ClaudeFileCaptureFiles.ReadPrivateAsync(path, MaxBytes, ct).ConfigureAwait(false);
            var record = JsonSerializer.Deserialize<ClaudeFileCaptureFailure>(bytes, ClaudeFileCaptureFiles.Json);
            return record is { Version: 1, Stage: { } stage, Exception: { } type } && Stages.Contains(stage) && TypeName.IsMatch(type) &&
                record.Phase is null or "pre" or "post" && record.Tool is null or "Write" or "Edit" &&
                record.Ordinal is null or (>= 1 and <= ClaudeFileCaptureFiles.MaxBoundaries + 1) ? record : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or
            ArgumentException or NotSupportedException) { return null; }
    }
}

/// <summary>
/// A process's file recording stopped: from then on, files it writes are not in the ledger (fail closed). <see cref="Stage"/> is
/// the hook's stage (<see cref="ClaudeFileCaptureFailure.Stages"/>) when the hook said why, "hook" when it did not, or "recorder"
/// when the recorder can take no more. Fixed words only.
/// </summary>
public sealed record ClaudeFileCaptureStop(DateTimeOffset At, string Stage, string? Exception, bool TimedOut, string? Phase, string? Tool,
    long? Ordinal)
{
    /// <summary>The stage in a few plain words, for the window. The stage itself is for the run log.</summary>
    public string Why => Stage switch
    {
        "limit-paths" => "the session wrote more files than recording keeps (" + ClaudeFileCaptureFiles.MaxPaths + ")",
        "limit-versions" or "limit-boundaries" => "the session saved files more often than recording keeps (" + ClaudeFileCaptureFiles.MaxVersions + " times)",
        "limit-bytes" => "the session's files grew larger than recording keeps",
        "recorder" => "the recorder could not keep a change",
        _ when TimedOut => "the file hook ran out of time",
        _ => "the file hook could not record a change"
    };

    /// <summary>
    /// The stop as its session's observation, so the ledger keeps it and the Timeline marks it (issue 2), under the identity of the
    /// run whose recording stopped. Fixed words only: a stage outside the contract's is said as "hook", and an exception name, phase,
    /// tool or ordinal the contract does not take is left out.
    /// </summary>
    public SceneEvent Observation(string run, string workspace, string session) => new(0, FileCaptureStopEvent.Identity(run), At,
        workspace, session, HarnessId.ClaudeCode, SceneKind.FileCaptureStopped, Observed.Observed, Payload());

    private JsonElement Payload()
    {
        var capture = new Dictionary<string, object>
        {
            ["stage"] = FileCaptureStopEvent.Stages.Contains(Stage) ? Stage : "hook",
            ["timedOut"] = TimedOut
        };
        if (FileCaptureStopEvent.IsExceptionName(Exception)) capture["exception"] = Exception!;
        if (Phase is "pre" or "post") capture["phase"] = Phase;
        if (Tool is "Write" or "Edit") capture["tool"] = Tool;
        if (Ordinal is >= 1 and <= 1_000_000) capture["ordinal"] = Ordinal.Value;
        return JsonSerializer.SerializeToElement(new { Capture = capture });
    }

    /// <summary>A recorded stop's words back, from an applied <see cref="SceneKind.FileCaptureStopped"/> payload; null otherwise.</summary>
    public static ClaudeFileCaptureStop? From(JsonElement payload, DateTimeOffset at)
    {
        if (payload.ValueKind != JsonValueKind.Object || !payload.TryGetProperty("Capture", out var capture) ||
            capture.ValueKind != JsonValueKind.Object || Text(capture, "stage") is not { } stage ||
            !capture.TryGetProperty("timedOut", out var timedOut) || timedOut.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            return null;
        return new(at, stage, Text(capture, "exception"), timedOut.GetBoolean(), Text(capture, "phase"), Text(capture, "tool"),
            capture.TryGetProperty("ordinal", out var ordinal) && ordinal.TryGetInt64(out var number) ? number : null);
    }

    private static string? Text(JsonElement value, string name) =>
        value.TryGetProperty(name, out var item) && item.ValueKind == JsonValueKind.String ? item.GetString() : null;
}
