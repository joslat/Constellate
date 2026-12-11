using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    /// <summary>
    /// That a Claude Code process's file recording stopped for the rest of it (11 December 2026, issue 2): said by its session,
    /// observed, under its own identity, with why in fixed words. A closed object that can hold no path, file content or message;
    /// see <see cref="FileCaptureStopEvent"/>.
    /// </summary>
    private static bool CaptureStop(SceneEvent observed)
    {
        if (observed.Kind != SceneKind.FileCaptureStopped || observed.Session is null || observed.Harness != HarnessId.ClaudeCode ||
            observed.At == default || observed.How != Observed.Observed || !FileCaptureStopEvent.IsIdentity(observed.SourceId))
            Invalid("A file recording stop requires its observed Claude Code session, its time and its own identity.");
        Object(observed.Payload, ["Capture"]);
        var capture = observed.Payload.GetProperty("Capture");
        Object(capture, ["stage", "timedOut"], ["exception", "phase", "tool", "ordinal"]);
        OneOf(capture, "stage", [.. FileCaptureStopEvent.Stages]);
        Boolean(capture, "timedOut");
        if (capture.TryGetProperty("exception", out var exception) &&
            (exception.ValueKind != JsonValueKind.String || !FileCaptureStopEvent.IsExceptionName(exception.GetString())))
            Invalid("A file recording stop names an exception by its type name only.");
        if (capture.TryGetProperty("phase", out _)) OneOf(capture, "phase", "pre", "post");
        if (capture.TryGetProperty("tool", out _)) OneOf(capture, "tool", "Write", "Edit");
        OptionalInteger(capture, "ordinal", 1, 1_000_000);
        return true;
    }
}
