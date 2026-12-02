using System.Globalization;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private void RenderSessionSettings(SessionNode session)
    {
        var settings = SessionSettingsAtSelection(session);
        Section("RUNNING WITH");
        Detail("Model · " + AtStartup(settings.Model), name: "SessionReportedModel");
        Detail("Context · " + (settings.ContextWindow is { } window
            ? window.ToString("N0", CultureInfo.InvariantCulture) + "-token window reported in CLI result · use not reported"
            : "not reported"), name: "SessionReportedContext");
        Detail("Effort · " + AtStartup(settings.Effort), name: "SessionReportedEffort");
        Detail("Mode · " + AtStartup(settings.Mode), name: "SessionReportedMode");
        Detail("Session settings are read-only here.");

        static string AtStartup(string? value) => value is null ? "not reported" : value + " · reported at startup";
    }

    private (string? Model, long? ContextWindow, string? Effort, string? Mode) SessionSettingsAtSelection(SessionNode session)
    {
        if (session.Harness != HarnessId.ClaudeCode) return default;
        string? model = null, effort = null, mode = null, run = null, nativeSession = null;
        long settingsOrdinal = 0;
        long? context = null;
        foreach (var record in _controller.Document.Records)
        {
            var item = record.Event;
            if (item.Seq > _controller.Scene.Seq) break;
            if (record.Metadata.Projection != ProjectionDisposition.RawOnly || item.Session != session.Id ||
                item.Harness != session.Harness || item.Kind != SceneKind.HarnessObserved || item.How != Observed.Observed ||
                !item.Payload.TryGetProperty("Cli", out var cli)) continue;
            var startup = Label(cli, "type") == "system" && Label(cli, "subtype") == "init";
            var hasSettings = cli.TryGetProperty("settings", out var settings);
            if (!startup && !hasSettings) continue;
            var reportedRun = cli.GetProperty("run").GetString()!;
            var ordinal = cli.GetProperty("ordinal").GetInt64();
            if (item.SourceId != SceneEventValidation.CliFrameSourceId(reportedRun, ordinal, item.Kind)) continue;
            var reportedSession = Label(cli, "nativeSessionId");
            if (startup)
            {
                run = reportedRun; nativeSession = reportedSession;
                settingsOrdinal = ordinal;
                model = hasSettings ? Label(settings, "model") : null;
                effort = hasSettings ? Label(settings, "effort") : null;
                mode = hasSettings ? Label(settings, "permissionMode") : null;
                context = null;
            }
            else if (hasSettings && model is not null && run == reportedRun && nativeSession == reportedSession &&
                model == Label(settings, "model") && ordinal > settingsOrdinal)
            {
                context = settings.GetProperty("contextWindow").GetInt64();
                settingsOrdinal = ordinal;
            }
        }
        return (model, context, effort, mode);

        static string? Label(JsonElement settings, string name) =>
            settings.TryGetProperty(name, out var value) ? value.GetString() : null;
    }
}
