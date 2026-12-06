using System.Text;
using System.Text.RegularExpressions;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>One line of PLAN.md, "- [ ] step" or "- [x] step". A tick is the session's own claim, written in the file.</summary>
internal sealed record PlanStep(int Number, string Text, bool Ticked)
{
    /// <summary>The recorded version from which the tick has stood without a break: who wrote it, and when it was observed.</summary>
    internal ArtifactNode? TickedIn { get; init; }
    internal DateTimeOffset? TickedAt { get; init; }
    /// <summary>The other files recorded after the previous tick and up to this one.</summary>
    internal IReadOnlyList<ArtifactNode> FilesBefore { get; init; } = [];
}

/// <summary>
/// The work plan (W3), read from the latest recorded version of PLAN.md at the root of the workspace. Each recorded version
/// is read from its own recorded bytes, so a tick is attributed to the session that wrote the version in which it appeared.
/// Nothing here says a step is done: a tick is what a session wrote.
/// </summary>
internal sealed partial record WorkPlan(ArtifactNode Version, DateTimeOffset? VersionAt, IReadOnlyList<PlanStep> Steps,
    IReadOnlyList<ArtifactNode> FilesSinceLastTick)
{
    [GeneratedRegex(@"^\s*[-*]\s+\[([ xX])\]\s+(.*\S)\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex StepLine();

    internal IReadOnlyList<PlanStep> Open => Steps.Where(step => !step.Ticked).ToArray();

    /// <summary>Every recorded version of PLAN.md, in ledger order.</summary>
    internal static IReadOnlyList<ArtifactNode> Versions(ReplayScene scene) => scene.Artifacts.Values
        .Where(file => file.Path == OverseerPlanFollowUp.PlanPath).OrderBy(file => file.ObservationSequence).ToArray();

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
                TickedIn = tickedIn, TickedAt = tickedIn is null ? null : observedAt(tickedIn.ObservationSequence)
            });
        }

        var others = scene.Artifacts.Values.Where(file => file.Path != OverseerPlanFollowUp.PlanPath)
            .OrderBy(file => file.ObservationSequence).ToArray();
        var ticks = steps.Where(step => step.TickedIn is not null).Select(step => step.TickedIn!.ObservationSequence).Distinct().Order().ToArray();
        IReadOnlyList<ArtifactNode> Between(long after, long through) => others
            .Where(file => file.ObservationSequence > after && file.ObservationSequence <= through)
            .DistinctBy(file => file.Path, StringComparer.Ordinal).ToArray();
        steps = steps.Select(step => step.TickedIn is not { } version ? step : step with
        {
            FilesBefore = Between(ticks.LastOrDefault(tick => tick < version.ObservationSequence), version.ObservationSequence)
        }).ToList();
        return new(latest.Version, observedAt(latest.Version.ObservationSequence), steps,
            Between(ticks.LastOrDefault(), long.MaxValue));

        static bool Ticked(IReadOnlyList<(string Text, bool Ticked)> version, string text, int occurrence)
        {
            var same = version.Where(step => step.Text == text).ToArray();
            return occurrence < same.Length && same[occurrence].Ticked;
        }
    }

    /// <summary>
    /// The Overseer's draft for a session that stopped while steps are open: the open steps, the first open step's words, and
    /// the practices and preferences this session received, each in its latest delivered words. Null when every step is
    /// ticked or the words would not fit in one follow-up.
    /// </summary>
    internal OverseerPlanFollowUp? Draft(ReplayScene scene, string session, Guid permission, bool standing, int ordinal)
    {
        var open = Open;
        if (open.Count == 0 || open.Count > OverseerPlanFollowUp.MaxOpen) return null;
        var received = scene.Deliveries.Where(delivery => delivery.Session == session)
            .Select(delivery => scene.Rules.GetValueOrDefault(delivery.Revision))
            .OfType<RuleNode>()
            .Where(rule => rule.Kind is DecisionKind.Practice or DecisionKind.Preference && !string.IsNullOrWhiteSpace(rule.Text))
            .GroupBy(rule => rule.Key, StringComparer.Ordinal)
            .Select(group => group.Last())
            .TakeLast(OverseerPlanFollowUp.MaxReceived)
            .Select(rule => new OverseerReceivedItem(rule.Key, rule.Id, rule.Kind, rule.Text!))
            .ToArray();
        var draft = new OverseerPlanFollowUp(Version.Id, open.Select(step => step.Number).ToArray(), open[0].Text, received,
            permission, standing, ordinal);
        return draft.Prompt.Length <= ContractLimits.MaxTaskBriefLength && open[0].Text.Length <= ContractLimits.MaxRevisionTextLength
            ? draft : null;
    }
}
