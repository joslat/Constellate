using Constellate.Contracts;

namespace Constellate.App;

/// <summary>Shared display facts come only from the applied prefix, not from a story's expected outcome.</summary>
public sealed record ReplayNarrative(string Summary, string ControlSummary, string? PassingPathGuidance)
{
    public static ReplayNarrative For(ReplayScene scene)
    {
        var passed = scene.Checks.Values.LastOrDefault(check => check.Passed);
        var path = passed is null ? [] : scene.Trace(passed.Id);
        var guidance = passed is null ? null : path.Count > 0
            ? "Select the passing check to light the recorded path back to your words."
            : "A unique recorded path to your words is unavailable for this check.";
        string summary;
        if (scene.PendingProposals.Any()) summary = scene.Goal ?? "Task goal not reported";
        else if (passed is not null)
        {
            var approved = path.Count > 0 ? scene.Rules.GetValueOrDefault(path[4]) : null;
            var session = path.Count > 0 ? scene.Sessions.GetValueOrDefault(path[2]) : null;
            summary = approved?.Basis == "user-stated" && session is not null
                ? approved.At is not null && session.Started >= approved.At
                    ? "A fresh session was given the approved rule · the recovery check passes"
                    : "A session was given the approved rule · the recovery check passes"
                : "The recovery check passes · a unique recorded path is unavailable";
        }
        else summary = scene.Rules.Values.Any(rule => rule.WordsId is not null)
            ? $"Your words changed the rule · {scene.StaleHolders("import.checkpoint").Count} session worked from its earlier revision"
            : scene.Goal ?? "Task goal not reported";

        var control = scene.Deliveries.FirstOrDefault(delivery => scene.Rules.GetValueOrDefault(delivery.Revision)?.Key == "summary.format");
        var controlSummary = control is null ? "CONTROL · no summary.format delivery at this clock position"
            : "CONTROL  ◇ summary.format · " + control.Session + " was given the independent exporter rule";
        return new ReplayNarrative(summary, controlSummary, guidance);
    }
}

public static class ReplayTime
{
    public static string Format(DateTimeOffset? value, bool seconds = false) => value?.ToUniversalTime()
        .ToString(seconds ? "HH:mm:ss 'UTC'" : "HH:mm 'UTC'") ?? "not reported";
    public static string Short(DateTimeOffset value) => value.ToUniversalTime().ToString("HH:mm");
}
