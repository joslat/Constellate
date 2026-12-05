namespace Constellate.App;

/// <summary>A relationship's identity for motion: its type and its ends. Facts such as the clock or an acknowledgement
/// that change later do not make it a new relationship.</summary>
internal readonly record struct MemoryGraphEdgeId(string Type, MemoryGraphKey From, MemoryGraphKey To)
{
    internal static MemoryGraphEdgeId Of(MemoryGraphEdge edge) => new(edge.Type, edge.From, edge.To);
}

/// <summary>
/// Pure timing, ordering and sizing rules for the Memory Navigator graph. Motion only changes how the
/// recorded graph arrives on screen; the final frame is the still graph with the same faint glow on every node.
/// </summary>
internal static class MemoryGraphMotion
{
    /// <summary>The faint glow every node keeps after the wave, as a share of the peak. The same for every node.</summary>
    internal const double RestGlow = .15;
    /// <summary>The longest whole reveal, whatever the size of the graph.</summary>
    internal const double MaxRevealSeconds = 1.8;
    /// <summary>The time a node's glow takes to fall from its peak to the resting glow.</summary>
    internal const double GlowDecaySeconds = .4;
    internal const double MaxStepSeconds = .45;
    internal const double MinRadiusScale = .85;
    internal const double MaxRadiusScale = 1.6;
    /// <summary>A node with this many relationships keeps the base radius.</summary>
    internal const double ReferenceRelationships = 3;

    internal const double HaloSeconds = .3;
    internal const double RingSeconds = 1.1;
    internal const double RingStagger = .3;
    internal const int RingCount = 2;
    internal const double LightStart = .25;
    internal const double LightSeconds = .75;
    internal const double TrailFadeSeconds = .5;
    internal const double PulseRiseSeconds = .08;
    internal const double PulseFallSeconds = .5;
    /// <summary>The travelling light repeats on this cycle while a node stays selected.</summary>
    internal const double CycleSeconds = 2.5;

    /// <summary>
    /// Wave order by graph distance. Start nodes are those with no incoming relationship in this graph; when there
    /// are none, the nodes of the first column. When <paramref name="shown"/> names nodes already on screen, those
    /// are the start instead. Nodes the walk cannot reach start a new walk from the same rule, so every node has a level.
    /// </summary>
    internal static IReadOnlyDictionary<MemoryGraphKey, int> Levels(IEnumerable<MemoryGraphKey> nodes,
        IEnumerable<MemoryGraphEdge> edges, Func<MemoryGraphKind, int> column, IReadOnlySet<MemoryGraphKey>? shown = null)
    {
        var keys = nodes.ToArray();
        var known = keys.ToHashSet();
        var outgoing = new Dictionary<MemoryGraphKey, List<MemoryGraphKey>>();
        var incoming = new HashSet<MemoryGraphKey>();
        foreach (var edge in edges)
        {
            if (!known.Contains(edge.From) || !known.Contains(edge.To)) continue;
            if (!outgoing.TryGetValue(edge.From, out var targets)) outgoing[edge.From] = targets = [];
            targets.Add(edge.To);
            if (edge.From != edge.To) incoming.Add(edge.To);
        }
        var levels = new Dictionary<MemoryGraphKey, int>();
        var seeds = shown is { Count: > 0 } ? keys.Where(shown.Contains).ToArray() : [];
        while (levels.Count < keys.Length)
        {
            if (seeds.Length == 0)
            {
                var open = keys.Where(key => !levels.ContainsKey(key)).ToArray();
                seeds = open.Where(key => !incoming.Contains(key)).ToArray();
                if (seeds.Length == 0)
                {
                    var first = open.Min(key => column(key.Kind));
                    seeds = open.Where(key => column(key.Kind) == first).ToArray();
                }
            }
            var frontier = new Queue<MemoryGraphKey>();
            foreach (var seed in seeds) { levels[seed] = 0; frontier.Enqueue(seed); }
            seeds = [];
            while (frontier.Count > 0)
            {
                var key = frontier.Dequeue();
                if (!outgoing.TryGetValue(key, out var targets)) continue;
                foreach (var next in targets)
                    if (levels.TryAdd(next, levels[key] + 1)) frontier.Enqueue(next);
            }
        }
        return levels;
    }

    /// <summary>Relationships per node in this graph. A relationship from a node to itself counts once.</summary>
    internal static IReadOnlyDictionary<MemoryGraphKey, int> Relationships(MemoryGraph graph)
    {
        var counts = graph.Nodes.Keys.ToDictionary(key => key, _ => 0);
        foreach (var edge in graph.Edges)
        {
            if (counts.ContainsKey(edge.From)) counts[edge.From]++;
            if (edge.To != edge.From && counts.ContainsKey(edge.To)) counts[edge.To]++;
        }
        return counts;
    }

    /// <summary>Square-root size by recorded relationships, clamped so a node never shrinks or grows past readability.</summary>
    internal static double RadiusScale(int relationships) =>
        Math.Clamp(Math.Sqrt(Math.Max(0, relationships) / ReferenceRelationships), MinRadiusScale, MaxRadiusScale);

    /// <summary>The time between one level and the next. Deep graphs take shorter steps so the wave stays inside the cap.</summary>
    internal static double RevealStep(int deepestLevel) =>
        Math.Min(MaxStepSeconds, (MaxRevealSeconds - GlowDecaySeconds) / (Math.Max(0, deepestLevel) + .5));

    /// <summary>The whole wave: the deepest level's fade, then its glow settling to rest.</summary>
    internal static double RevealDuration(int deepestLevel)
    {
        var step = RevealStep(deepestLevel);
        return Math.Max(0, deepestLevel) * step + step / 2 + GlowDecaySeconds;
    }

    internal static double NodeStart(int level, double step) => level * step;

    /// <summary>Opacity of a node arriving at its level: it fades in over half a step.</summary>
    internal static double NodeAppearance(int level, double step, double seconds) =>
        EaseOut(Part(seconds - NodeStart(level, step), step / 2));

    /// <summary>Glow of a node in the wave: rises with its fade, then falls to the resting glow.</summary>
    internal static double NodeGlow(int level, double step, double seconds)
    {
        var since = seconds - NodeStart(level, step);
        if (since <= 0) return 0;
        if (since < step / 2) return EaseOut(since / (step / 2));
        return RestGlow + (1 - RestGlow) * (1 - EaseInOut(Part(since - step / 2, GlowDecaySeconds)));
    }

    /// <summary>Drawn share of a relationship whose source is at <paramref name="fromLevel"/>. It reaches its target as the next level starts.</summary>
    internal static double EdgeProgress(int fromLevel, double step, double seconds)
    {
        var start = NodeStart(fromLevel, step) + step / 4;
        return EaseInOut(Part(seconds - start, NodeStart(fromLevel + 1, step) - start));
    }

    /// <summary>
    /// The level a relationship is drawn from. Normally its source's level; when its target sits deeper (a relationship
    /// from a later walk into a node the first walk reached), it starts later so it still arrives as its target appears.
    /// </summary>
    internal static int EdgeLevel(int fromLevel, int toLevel) => Math.Max(fromLevel, toLevel - 1);

    /// <summary>Continues a fade that a replaced wave had already started, so nothing on screen dims or jumps.</summary>
    internal static double Resume(double floor, double part) => Math.Clamp(floor, 0, 1) + (1 - Math.Clamp(floor, 0, 1)) * Math.Clamp(part, 0, 1);

    /// <summary>Below this opacity a node, line or caption is not yet visible enough to take the pointer.</summary>
    internal const double HitOpacity = .2;

    internal static double HaloOpacity(double seconds) => EaseOut(Part(seconds, HaloSeconds));

    /// <summary>A widening ring around the selected node, only in the first pass: growth 0..1 and its fading opacity, or null.</summary>
    internal static (double Growth, double Opacity)? Ring(int index, double seconds)
    {
        var since = seconds - index * RingStagger;
        if (index < 0 || index >= RingCount || since <= 0 || since >= RingSeconds) return null;
        var part = since / RingSeconds;
        return (EaseOut(part), .45 * (1 - part));
    }

    /// <summary>Time inside the current repeat of the travelling light.</summary>
    internal static double CyclePhase(double seconds) => seconds <= 0 ? 0 : seconds % CycleSeconds;

    /// <summary>Position of the travelling light along its relationship, From to To, or null when no light is on it.</summary>
    internal static double? LightProgress(double phase) => phase < LightStart || phase > LightStart + LightSeconds ? null
        : EaseInOut((phase - LightStart) / LightSeconds);

    /// <summary>Opacity of the brighter trail the light leaves behind; it fades after the light arrives.</summary>
    internal static double TrailOpacity(double phase)
    {
        if (phase < LightStart) return 0;
        var arrived = LightStart + LightSeconds;
        return phase <= arrived ? 1 : 1 - Part(phase - arrived, TrailFadeSeconds);
    }

    /// <summary>When the light leaves the source and when it reaches the target, inside a cycle.</summary>
    internal static double DepartureTime => LightStart;
    internal static double ArrivalTime => LightStart + LightSeconds;

    /// <summary>A short glow as the light passes a node at <paramref name="passTime"/>; 0..1 above the resting glow.</summary>
    internal static double Pulse(double phase, double passTime)
    {
        var since = phase - passTime;
        if (since < 0) return 0;
        return since < PulseRiseSeconds ? since / PulseRiseSeconds : 1 - Part(since - PulseRiseSeconds, PulseFallSeconds);
    }

    /// <summary>The part of each cycle with something moving. Outside it the canvas timer stops.</summary>
    internal static double ActiveSeconds => Math.Max(Math.Max(ArrivalTime + TrailFadeSeconds, ArrivalTime + PulseRiseSeconds + PulseFallSeconds),
        (RingCount - 1) * RingStagger + RingSeconds);

    internal static bool SelectionMoving(double seconds) => CyclePhase(seconds) < ActiveSeconds;

    /// <summary>Seconds from now until the next cycle starts.</summary>
    internal static double NextCycleDelay(double seconds) => CycleSeconds - CyclePhase(seconds);

    internal static double EaseInOut(double part)
    {
        part = Math.Clamp(part, 0, 1);
        return part < .5 ? 4 * part * part * part : 1 - Math.Pow(-2 * part + 2, 3) / 2;
    }

    internal static double EaseOut(double part) => 1 - Math.Pow(1 - Math.Clamp(part, 0, 1), 3);

    private static double Part(double elapsed, double duration) => duration <= 0 ? 1 : Math.Clamp(elapsed / duration, 0, 1);
}
