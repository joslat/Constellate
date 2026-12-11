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
        var words = packagedRecording ? "the recorded sentence" : ReplayLabels.OwnerSentence(path.Count > 0 ? scene.Words.GetValueOrDefault(path[5]) : null);
        var guidance = passed is null ? null : path.Count > 0
            ? "Select the passing check to light the recorded path back to " + words + "."
            : "A unique recorded path to " + words + " is unavailable for this check.";
        string summary;
        if (scene.PendingProposals.Any()) summary = Goal(scene);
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
            var changed = scene.Rules.Values.Where(rule => rule.WordsId is not null).OrderBy(rule => rule.At).LastOrDefault();
            // The sessions holding an earlier revision of the rule that changed (issue 12: this counted the recorded run's rule
            // only, so a live workspace always read 0).
            var stale = changed is null ? 0 : scene.StaleHolders(changed.Key).Count(session => filter is null || session.Harness == filter);
            summary = (packagedRecording ? "The recorded sentence changed the rule"
                : ReplayLabels.OwnerSentenceTitle(changed is null ? null : scene.Words.GetValueOrDefault(changed.WordsId!)) + " changed the rule") +
                $" · {stale} session{(stale == 1 ? "" : "s")} received an earlier revision";
        }
        else summary = Goal(scene);

        var controls = scene.Deliveries.Where(delivery => scene.Rules.GetValueOrDefault(delivery.Revision)?.Key == "summary.format" &&
            HarnessPresentation.IncludesSession(scene, filter, delivery.Session)).ToArray();
        var sessions = controls.Select(delivery => delivery.Session).Distinct(StringComparer.Ordinal).ToArray();
        // Each line is a short headline and, where it has one, the caveat that Essential leaves to Full detail.
        var (headline, caveat) = controls.Length == 0 ? filter is null ? ("Control · summary-format rule delivery is not reported at this selected time.", (string?)null)
                : ("Control · no summary-format deliveries shown for this harness.", null)
            : sessions.Length != 1 || controls.Select(item => item.Revision).Distinct(StringComparer.Ordinal).Count() != 1
                ? ("Control · several summary-format deliveries are recorded. Inspect them separately.", "Isolation and outcomes are not inferred.")
            : scene.Deliveries.Any(delivery => delivery.Session == sessions[0] && scene.Rules.GetValueOrDefault(delivery.Revision)?.Key == "import.checkpoint")
                ? ("Control · received the summary-format rule and the importer rule.", "Isolation is not established.")
                : ("Control · received a separate rule about summary formatting.", "Importer-rule receipt is not reported; isolation is not proven.");
        return new ReplayNarrative(summary, caveat is null ? headline : headline + " " + caveat, guidance) { ControlHeadline = headline };
    }

    /// <summary>The Control line without its caveat, for the Essential footer. The full line is <see cref="ControlSummary"/>.</summary>
    public string ControlHeadline { get; init; } = ControlSummary;

    /// <summary>
    /// The task's goal as recorded: the recorded run's declared goal; otherwise the brief the owner wrote for the open task, or
    /// else for the task of the latest session (issue 12: a live task's goal is its brief, kept apart from the recorded run's).
    /// </summary>
    private static string Goal(ReplayScene scene)
    {
        if (scene.Goal is { } declared) return declared;
        var task = scene.OpenTask ?? scene.Sessions.Values.Where(session => session.Task is { } id && scene.TaskBriefs.ContainsKey(id))
            .OrderBy(session => session.Started).LastOrDefault()?.Task;
        if (task is null || !scene.TaskBriefs.TryGetValue(task, out var brief) || string.IsNullOrWhiteSpace(brief)) return "Task goal not reported";
        var line = brief.Trim().Split('\n')[0].Trim();
        return line.Length <= 140 ? line : line[..139].TrimEnd() + "…";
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
    internal static string Session(ReplayScene scene, string id) => scene.Sessions.GetValueOrDefault(id)?.Name ?? "Role not reported";
    internal static string TaskBrief(string brief)
    {
        var line = brief.AsSpan().TrimStart();
        var newline = line.IndexOfAny('\r', '\n');
        if (newline >= 0) line = line[..newline].TrimEnd();
        if (line.Length <= 72) return line.ToString();
        return line[..(char.IsHighSurrogate(line[71]) ? 71 : 72)].ToString() + "…";
    }
    /// <summary>"your sentence", or "the approved sentence" where a session proposed these exact words and the
    /// owner approved them as written.</summary>
    internal static string OwnerSentence(WordsNode? words) => words?.ProposedBy is null ? "your sentence" : "the approved sentence";
    internal static string OwnerSentenceTitle(WordsNode? words) => words?.ProposedBy is null ? "Your sentence" : "The approved sentence";
    internal static string WordsAuthor(string author, bool packagedRecording) => author == "you"
        ? packagedRecording ? "Recorded author" : "You"
        : author;
    internal static string Result(CheckNode check) => check.IsFileDigest ? (check.Passed ? "File digest matches" : "File digest differs") : (check.Passed ? "Passed" : "Failed") +
        (check.Rows is { } rows ? " · " + rows + " rows" : " · row count not reported");
    /// <summary>What the check's recorded fault row means: the check injects a stop there, then reports what was lost.
    /// Built only from the recorded fault row, missing rows and result.</summary>
    internal static string InjectedStop(CheckNode check, bool boundary = false)
    {
        if (check.FaultRow is not { } row) return boundary ? "Fault location: not reported" : "Fault location not reported";
        var outcome = check.Missing switch
        {
            { Count: 1 } missing => "row " + missing[0] + " lost",
            { Count: > 1 } missing => "rows " + string.Join(", ", missing) + " lost",
            // A pass whose missing rows are not reported does not show a recovery.
            null => "lost rows not reported",
            _ when check.Passed => "recovered",
            _ => "no rows lost"
        };
        return "Stop injected at row " + row + (boundary ? ", " + (check.Boundary ?? "boundary not reported") + " its write" : "") + " · " + outcome;
    }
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
        : scene.Words.TryGetValue(id, out var words) ? words.Author != "you" ? "Recorded words · " + words.Author
            : packagedRecording ? "Recorded sentence" : OwnerSentenceTitle(words)
        : scene.Deliveries.Any(delivery => delivery.Packet == id) ? "Delivery" : "Observation not reported";
    internal static string Tip(ReplayScene scene, string id, bool full, bool packagedRecording = false)
    {
        var type = scene.Rules.ContainsKey(id) ? "rule" : scene.Sessions.ContainsKey(id) ? "agent session"
            : scene.TaskBriefs.ContainsKey(id) ? "task request"
            : scene.Artifacts.ContainsKey(id) ? "observed file" : scene.Checks.ContainsKey(id) ? "check result"
            : scene.Words.ContainsKey(id) ? "sentence" : "recorded observation";
        return "Select to see the evidence for this " + type + ", " + Item(scene, id, packagedRecording) + "; selecting approves nothing and starts no work." +
            (full ? "\nIdentity: " + id + (scene.Artifacts.TryGetValue(id, out var file) ? "\nPath: " + file.Path + "\nDigest: " + file.Digest : "") : "");
    }
}
