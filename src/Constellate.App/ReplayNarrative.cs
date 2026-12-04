using Constellate.Contracts;

namespace Constellate.App;

/// <summary>Shared display facts come only from the applied prefix, not from a story's expected outcome.</summary>
public sealed record ReplayNarrative(string Summary, string ControlSummary, string? PassingPathGuidance)
{
    public static ReplayNarrative For(ReplayScene scene, bool packagedRecording = false) => For(scene, packagedRecording, null);

    internal static ReplayNarrative For(ReplayScene scene, bool packagedRecording, HarnessId? filter)
    {
        var passed = scene.Checks.Values.LastOrDefault(check => !check.IsFileDigest && check.Passed && HarnessPresentation.IncludesCheck(scene, filter, check));
        var path = passed is null ? [] : scene.Trace(passed.Id);
        var words = packagedRecording ? "the recorded words" : "your words";
        var guidance = passed is null ? null : path.Count > 0
            ? "Select the passing check to light the recorded path back to " + words + "."
            : "A unique recorded path to " + words + " is unavailable for this check.";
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
        else if (scene.Rules.Values.Any(rule => rule.WordsId is not null))
        {
            var stale = scene.StaleHolders("import.checkpoint").Count(session => filter is null || session.Harness == filter);
            summary = (packagedRecording ? "Recorded words changed the rule" : "Your words changed the rule") +
                $" · {stale} session{(stale == 1 ? "" : "s")} received an earlier revision";
        }
        else summary = scene.Goal ?? "Task goal not reported";

        var controls = scene.Deliveries.Where(delivery => scene.Rules.GetValueOrDefault(delivery.Revision)?.Key == "summary.format" &&
            HarnessPresentation.IncludesSession(scene, filter, delivery.Session)).ToArray();
        var sessions = controls.Select(delivery => delivery.Session).Distinct(StringComparer.Ordinal).ToArray();
        var controlSummary = controls.Length == 0 ? filter is null ? "Comparison exporter · summary-format rule delivery is not reported at this selected time."
                : "Comparison exporter · no summary-format deliveries shown for this harness."
            : sessions.Length != 1 || controls.Select(item => item.Revision).Distinct(StringComparer.Ordinal).Count() != 1
                ? "Comparison exporter · several summary-format deliveries are recorded. Inspect them separately; isolation and outcomes are not inferred."
            : scene.Deliveries.Any(delivery => delivery.Session == sessions[0] && scene.Rules.GetValueOrDefault(delivery.Revision)?.Key == "import.checkpoint")
                ? "Comparison exporter · received the summary-format rule and the importer rule. Isolation is not established."
                : "Comparison exporter · received a separate rule about summary formatting. Importer-rule receipt is not reported; isolation is not proven.";
        return new ReplayNarrative(summary, controlSummary, guidance);
    }
}

public static class ReplayTime
{
    public static string Format(DateTimeOffset? value, bool seconds = false) => value?.ToUniversalTime()
        .ToString(seconds ? "HH:mm:ss 'UTC'" : "HH:mm 'UTC'") ?? "not reported";
    public static string Short(DateTimeOffset value) => value.ToUniversalTime().ToString("HH:mm");
}

// Human labels explain observed items; they never replace their literal words or identities.
internal static class ReplayLabels
{
    internal static string Rule(string key) => key switch
    { "import.checkpoint" => "Importer recovery rule", "summary.format" => "Summary export format", _ => key };
    internal static string Session(ReplayScene scene, string id) => scene.Sessions.GetValueOrDefault(id)?.Role ?? "Role not reported";
    internal static string TaskBrief(string brief)
    {
        var line = brief.AsSpan().TrimStart();
        var newline = line.IndexOfAny('\r', '\n');
        if (newline >= 0) line = line[..newline].TrimEnd();
        if (line.Length <= 72) return line.ToString();
        return line[..(char.IsHighSurrogate(line[71]) ? 71 : 72)].ToString() + "…";
    }
    internal static string WordsAuthor(string author, bool packagedRecording) => author == "you"
        ? packagedRecording ? "Recorded author" : "You"
        : author;
    internal static string Result(CheckNode check) => check.IsFileDigest ? (check.Passed ? "File digest matches" : "File digest differs") : (check.Passed ? "Passed" : "Failed") +
        (check.Rows is { } rows ? " · " + rows + " rows" : " · row count not reported");
    internal static string MissingRows(IReadOnlyList<int>? missing) => missing switch
    {
        null => "Missing rows: not reported",
        { Count: 0 } => "Missing rows: none",
        { Count: 1 } => "Missing row: " + missing[0],
        _ => "Missing rows: " + string.Join(", ", missing)
    };
    internal static string Item(ReplayScene scene, string id, bool packagedRecording = false) => scene.Rules.TryGetValue(id, out var rule) ? Rule(rule.Key)
        : scene.TaskBriefs.TryGetValue(id, out var brief) ? TaskBrief(brief)
        : scene.Sessions.ContainsKey(id) ? Session(scene, id)
        : scene.Artifacts.TryGetValue(id, out var file) ? Path.GetFileName(file.Path.Replace('\\', '/'))
        : scene.Checks.TryGetValue(id, out var check) ? Result(check)
        : scene.Words.TryGetValue(id, out var words) ? packagedRecording ? "Exact recorded sentence"
            : words.Author == "you" ? "Your exact recorded sentence" : "Recorded words · " + words.Author
        : scene.Deliveries.Any(delivery => delivery.Packet == id) ? "Recorded rule packet" : "Observation not reported";
    internal static string Tip(ReplayScene scene, string id, bool full, bool packagedRecording = false)
    {
        var type = scene.Rules.ContainsKey(id) ? "Rule" : scene.Sessions.ContainsKey(id) ? "Agent session"
            : scene.TaskBriefs.ContainsKey(id) ? "Task request"
            : scene.Artifacts.ContainsKey(id) ? "Observed file" : scene.Checks.ContainsKey(id) ? "Check result"
            : scene.Words.ContainsKey(id) ? "Recorded sentence" : "Recorded observation";
        return "TYPE: " + type + "\nNAME: " + Item(scene, id, packagedRecording) + "\nUSE: Select to inspect its evidence. Selection does not approve or start work." +
            (full ? "\nIdentity: " + id + (scene.Artifacts.TryGetValue(id, out var file) ? "\nPath: " + file.Path + "\nDigest: " + file.Digest : "") : "");
    }
}
