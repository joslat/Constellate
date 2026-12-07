using System.Text;
using System.Text.RegularExpressions;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>One line of PLAN.md, "- [ ] step" or "- [x] step". A tick is the session's own claim, written in the file.</summary>
internal sealed record PlanStep(int Number, string Text, bool Ticked)
{
    /// <summary>
    /// The step's words as the plan shows them and the Overseer quotes them: without a leading repeat of the step's own number
    /// ("3. ", "3) ", "Step 3: "), so that the number is written once. The number is the step's place in the plan; words that
    /// start with any other number are kept as written.
    /// </summary>
    internal string Words => WorkPlan.WithoutOwnNumber(Number, Text);

    /// <summary>The recorded version from which the tick has stood without a break: who wrote that version, and when it was observed.</summary>
    internal ArtifactNode? TickedIn { get; init; }
    internal DateTimeOffset? TickedAt { get; init; }
    /// <summary>The tick was already there in the first recorded version of the plan: who made it is not reported.</summary>
    internal bool TickedWhenFirstRecorded { get; init; }
    /// <summary>The other files recorded after the previous tick, or after the plan's first recorded version, and up to this one.</summary>
    internal IReadOnlyList<ArtifactNode> FilesBefore { get; init; } = [];
}

/// <summary>
/// The work plan (W3), read from the latest recorded version of PLAN.md at the root of the workspace. Each recorded version
/// is read from its own recorded bytes, so a tick is placed in the recorded version in which it appeared. Who typed it is
/// not reported: a version can carry an edit the session did not make. Nothing here says a step is done: a tick is what a
/// session wrote.
/// </summary>
internal sealed partial record WorkPlan(ArtifactNode Version, DateTimeOffset? VersionAt, IReadOnlyList<PlanStep> Steps,
    IReadOnlyList<ArtifactNode> FilesSinceLastTick)
{
    [GeneratedRegex(@"^\s*[-*]\s+\[([ xX])\]\s+(.*\S)\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex StepLine();

    [GeneratedRegex(@"^(?:step\s+)?(?<number>[0-9]{1,9})(?:[.)]|\s*:)\s+(?=\S)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex LeadingNumber();

    /// <summary>The words without a leading "3. ", "3) " or "Step 3: " when 3 is <paramref name="number"/>; otherwise the words as written.</summary>
    internal static string WithoutOwnNumber(int number, string text)
    {
        var match = LeadingNumber().Match(text);
        return match.Success && int.Parse(match.Groups["number"].Value, System.Globalization.CultureInfo.InvariantCulture) == number
            ? text[match.Length..] : text;
    }

    internal IReadOnlyList<PlanStep> Open => Steps.Where(step => !step.Ticked).ToArray();

    /// <summary>
    /// The latest version was written by a session Constellate did not start in this workspace. Its steps are shown, and the
    /// Overseer offers its draft for one Send only, never under a standing permission.
    /// </summary>
    internal bool WrittenOutside { get; init; }

    /// <summary>Every recorded version of PLAN.md, in ledger order.</summary>
    internal static IReadOnlyList<ArtifactNode> Versions(ReplayScene scene) => scene.Artifacts.Values
        .Where(file => file.Path == OverseerPlanFollowUp.PlanPath).OrderBy(file => file.ObservationSequence).ToArray();

    /// <summary>The version was written by a session that Constellate started from a task the owner wrote in this workspace.</summary>
    internal static bool StartedHere(ReplayScene scene, ArtifactNode version) =>
        scene.Sessions.GetValueOrDefault(version.Session)?.Task is { } task && scene.TaskBriefs.ContainsKey(task);

    internal static IReadOnlyList<(string Text, bool Ticked)> Parse(ReadOnlySpan<byte> bytes) => Encoding.UTF8.GetString(bytes)
        .TrimStart('﻿').Split('\n').Select(line => StepLine().Match(line.TrimEnd('\r')))
        .Where(match => match.Success).Select(match => (match.Groups[2].Value, match.Groups[1].Value != " ")).ToArray();

    /// <summary>The plan at this scene, or null when no version was recorded or the bytes of a version are not available.</summary>
    internal static WorkPlan? From(ReplayScene scene, Func<long, DateTimeOffset?> observedAt, Func<ArtifactNode, byte[]?> recorded)
    {
        var versions = Versions(scene);
        if (versions.Count == 0) return null;
        var read = new List<(ArtifactNode Version, IReadOnlyList<(string Text, bool Ticked)> Steps)>();
        foreach (var version in versions)
        {
            if (recorded(version) is not { } bytes) return null;
            read.Add((version, Parse(bytes)));
        }

        // A step is known by its words and their place among equal words. Its tick dates from the earliest version from which
        // every later version shows it ticked.
        var latest = read[^1];
        var first = read[0].Version;
        var steps = new List<PlanStep>();
        foreach (var (step, index) in latest.Steps.Select((step, index) => (step, index)))
        {
            var occurrence = latest.Steps.Take(index).Count(earlier => earlier.Text == step.Text);
            ArtifactNode? tickedIn = null;
            if (step.Ticked)
                for (var at = read.Count - 1; at >= 0 && Ticked(read[at].Steps, step.Text, occurrence); at--)
                    tickedIn = read[at].Version;
            steps.Add(new(index + 1, step.Text, step.Ticked)
            {
                TickedIn = tickedIn, TickedAt = tickedIn is null ? null : observedAt(tickedIn.ObservationSequence),
                TickedWhenFirstRecorded = tickedIn is not null && tickedIn.Id == first.Id
            });
        }

        // The file lists start at the plan's first recorded version: files recorded before the plan existed are not its work.
        var others = scene.Artifacts.Values.Where(file => file.Path != OverseerPlanFollowUp.PlanPath)
            .OrderBy(file => file.ObservationSequence).ToArray();
        var ticks = steps.Where(step => step.TickedIn is not null).Select(step => step.TickedIn!.ObservationSequence).Distinct().Order().ToArray();
        IReadOnlyList<ArtifactNode> Between(long after, long through) => others
            .Where(file => file.ObservationSequence > after && file.ObservationSequence <= through)
            .DistinctBy(file => file.Path, StringComparer.Ordinal).ToArray();
        steps = steps.Select(step => step.TickedIn is not { } version ? step : step with
        {
            FilesBefore = Between(ticks.Where(tick => tick < version.ObservationSequence).DefaultIfEmpty(first.ObservationSequence).Last(),
                version.ObservationSequence)
        }).ToList();
        return new(latest.Version, observedAt(latest.Version.ObservationSequence), steps,
            Between(ticks.DefaultIfEmpty(first.ObservationSequence).Last(), long.MaxValue))
        {
            WrittenOutside = !StartedHere(scene, latest.Version)
        };

        static bool Ticked(IReadOnlyList<(string Text, bool Ticked)> version, string text, int occurrence)
        {
            var same = version.Where(step => step.Text == text).ToArray();
            return occurrence < same.Length && same[occurrence].Ticked;
        }
    }

    /// <summary>
    /// The Overseer's draft for a session that stopped while steps are open: the open steps, the first open step's words, and
    /// the practices and preferences this session received and the items kept for its own task, each quoted only while the revision it received is the current,
    /// approved one and is not retracted for future delivery. Null when every step is ticked, or when the draft cannot be
    /// one follow-up; then <paramref name="unavailable"/> says why.
    /// </summary>
    internal OverseerPlanFollowUp? Draft(ReplayScene scene, string session, Guid permission, bool standing, int ordinal, out string? unavailable)
    {
        unavailable = null;
        var open = Open;
        if (open.Count == 0) return null;
        if (open.Count > OverseerPlanFollowUp.MaxOpen)
        {
            unavailable = "No draft: " + open.Count + " steps are open, and one follow-up names at most " + OverseerPlanFollowUp.MaxOpen + ".";
            return null;
        }
        if (open.FirstOrDefault(step => step.Number > OverseerPlanFollowUp.MaxStep) is { } past)
        {
            unavailable = "No draft: step " + past.Number + " is open, and a follow-up names steps up to " + OverseerPlanFollowUp.MaxStep + " only.";
            return null;
        }
        // From every rung (W5): the workspace's practices and preferences, every item kept for this task whatever its kind (a
        // rule too, 7 December walkthrough) and the personal practices and preferences no local item overrides, each quoted
        // only while it is what this session would be given now. The workspace's rules are not quoted.
        var task = scene.Sessions.GetValueOrDefault(session)?.Task;
        var received = scene.Deliveries.Where(delivery => delivery.Session == session)
            .Select(delivery => scene.RevisionOf(delivery.Revision))
            .OfType<RuleNode>()
            .Where(rule => rule.State == "approved" && !string.IsNullOrWhiteSpace(rule.Text) && Current(scene, rule, task) &&
                (rule.Kind is DecisionKind.Practice or DecisionKind.Preference || rule.Scope == DecisionScope.Task))
            .DistinctBy(rule => rule.Id, StringComparer.Ordinal)
            .TakeLast(OverseerPlanFollowUp.MaxReceived)
            .Select(rule => new OverseerReceivedItem(rule.Key, rule.Id, rule.Kind, rule.Text!) { Scope = rule.Scope })
            .ToArray();
        // The step number is carried in Open; the quoted words do not repeat it.
        var draft = new OverseerPlanFollowUp(Version.Id, open.Select(step => step.Number).ToArray(), open[0].Words, received,
            permission, standing, ordinal);
        if (draft.Prompt.Length <= ContractLimits.MaxTaskBriefLength && open[0].Words.Length <= ContractLimits.MaxRevisionTextLength) return draft;
        unavailable = "No draft: the next step's words and the practices received do not fit in one follow-up.";
        return null;
    }

    /// <summary>True while this revision is what a session of this task is given for its key: the current revision of a
    /// workspace item or of the task's own item, not retracted for future delivery; or the current personal copy of a key no
    /// local item overrides.</summary>
    private static bool Current(ReplayScene scene, RuleNode rule, string? task) => rule.Scope switch
    {
        DecisionScope.Personal => scene.PersonalHeads.GetValueOrDefault(rule.Key) == rule.Id && scene.OverriddenBy(rule.Key, task) is null,
        DecisionScope.Task when rule.Task != task => false,
        _ => scene.Heads.GetValueOrDefault(rule.Key) == rule.Id && scene.RuleRetractionFor(rule.Id)?.Review is null
    };
}
