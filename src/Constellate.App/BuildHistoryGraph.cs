using System.Globalization;
using Avalonia;

namespace Constellate.App;

/// <summary>Whose query-result links are drawn: one rule's replaced revisions, or every replaced revision with files in one area.</summary>
internal readonly record struct BuildHistoryFocus(string? Rule, string? Area)
{
    internal static BuildHistoryFocus None => default;
}

/// <summary>
/// Projects what a store derived from Git answered into the Memory Navigator's graph. Decisions, revisions, HEAD and SUPERSEDES
/// are stored in the store. A line from a replaced revision to an area is one row of a query, not a stored
/// relationship, and every place that describes it says so.
/// </summary>
internal static class BuildHistoryGraph
{
    internal const string QueryResult = "QUERY_RESULT";
    internal const string Basis = "recorded in Git";
    /// <summary>The revision whose replaced words left the most behind in the README's main finding. Used only to choose
    /// what is selected first, when the store holds it; nothing drawn comes from this name.</summary>
    internal const string Headline = "agents.loop.first-harness#1";

    /// <summary>For each outside repository, the replaced revision behind its finding in <c>demo/outside/README.md</c>. Used only
    /// to choose what is selected first, when the store holds it; nothing drawn comes from these names.</summary>
    private static readonly Dictionary<string, string> OutsideHeadlines = new(StringComparer.Ordinal)
    {
        ["https://github.com/relatedb/relate"] = "AGENTS.md|## Toolchain#1",
        ["https://github.com/block/goose"] = "AGENTS.md|### Test#1",
        ["https://github.com/browser-use/browser-use"] = "CLAUDE.md|# CLAUDE.md#1"
    };

    internal const string QueryResultDescription = "Query result, not a stored relationship: files still in the tree that commits changed " +
        "while a brief held these words, and that no commit has changed under the rule's current words.";
    internal const string OutsideQueryResultDescription = "Query result, not a stored relationship: files in the tree whose last change was " +
        "made while a brief held these words, not by the commit that replaced them, and that have not changed since.";
    internal const string HeadDescription = "Stored in the store, derived from Git: the rule points to the revision whose words are " +
        "in the tree of the commit the store was built from.";
    internal const string SupersedesDescription = "Stored in the store, derived from Git: the newer words of this rule replace the " +
        "older words, consecutive versions of the committed text. Its arrow is dashed.";
    internal const string OutsideSupersedesDescription = "Stored in the store, derived from Git: the newer words of this rule replace the " +
        "older words. Revisions are the rule's distinct texts in the order each was first seen, so words that came back are not a new " +
        "revision. Its arrow is dashed.";

    internal static IReadOnlyDictionary<string, string> Relationships { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["HEAD"] = HeadDescription,
        ["SUPERSEDES"] = SupersedesDescription,
        [QueryResult] = QueryResultDescription
    };
    internal static IReadOnlyDictionary<string, string> OutsideRelationships { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["HEAD"] = HeadDescription,
        ["SUPERSEDES"] = OutsideSupersedesDescription,
        [QueryResult] = OutsideQueryResultDescription
    };

    internal static string QueryResultMeaning(BuildHistory history) => history.Outside is null ? QueryResultDescription : OutsideQueryResultDescription;

    /// <summary>The revision selected when the store is first drawn, or null when the store does not hold it.</summary>
    internal static string? HeadlineOf(BuildHistory history)
    {
        var id = history.Outside is null ? Headline : history.Outside.Repository is { } repository ? OutsideHeadlines.GetValueOrDefault(repository) : null;
        return id is not null && history.Rules.Any(row => row.Revision == id) ? id : null;
    }

    internal const double RowSpacing = 34;
    internal const double ChainSpacing = 28;
    internal const double ClusterWidth = 430;
    internal const double FlankSpacing = 26;
    internal const double FlankGap = 70;
    internal const double FlankBulge = 26;
    internal const double SideLabelWidth = 214;

    internal static MemoryGraph Create(BuildHistory history, BuildHistoryFocus focus)
    {
        var nodes = new Dictionary<MemoryGraphKey, MemoryGraphNode>();
        var edges = new List<MemoryGraphEdge>();
        var spans = history.Commits.GroupBy(span => span.Revision, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var rules = history.Rules.GroupBy(row => row.Decision, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal).ToArray();
        var ruleOf = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var rule in rules)
        {
            var first = rule.First();
            var decision = Key(MemoryGraphKind.Decision, rule.Key);
            var revisions = rule.GroupBy(row => row.Revision, StringComparer.Ordinal).Select(group => group.First()).ToArray();
            (string, string?)[] facts = [("Rule key", rule.Key), ("Brief file", first.Path ?? "not reported"),
                ("Revisions in the store", revisions.Length.ToString(CultureInfo.InvariantCulture))];
            // The outside stores record whether the rule's heading is in the tree of the built commit; the build store does not.
            if (first.InTree is { } inTree) facts = [.. facts, ("Heading in the tree of the built commit", inTree ? "yes" : "no, so the rule has no HEAD")];
            nodes.TryAdd(decision, new(decision, first.Title ?? rule.Key, null, facts));
            var older = revisions.Select(row => row.Supersedes).OfType<string>().ToHashSet(StringComparer.Ordinal);
            foreach (var row in revisions)
            {
                ruleOf[row.Revision] = rule.Key;
                var key = Key(MemoryGraphKind.Revision, row.Revision);
                var (state, tag) = State(row, older.Contains(row.Revision));
                var day = Day(row.At);
                var span = spans.GetValueOrDefault(row.Revision);
                nodes.TryAdd(key, new(key, "R" + row.Seq.ToString(CultureInfo.InvariantCulture) + " · " + tag, row.Text,
                [
                    ("Rule", (first.Title ?? rule.Key) + " · " + rule.Key), ("Revision id", row.Revision), ("State", state),
                    ("Introduced by", (row.IntroducedBy ?? "commit not reported") + " on " + (day ?? "date not reported")),
                    ("Commits made under a brief that held these words", span is null ? "0"
                        : span.Commits.ToString(CultureInfo.InvariantCulture) + " (" + (span.FirstDay ?? "not reported") + " to " + (span.LastDay ?? "not reported") + ")"),
                    ("Basis", Basis)
                ]));
            }
        }
        var areaRows = history.Areas.Where(row => ruleOf.ContainsKey(row.Revision)).ToArray();
        foreach (var area in areaRows.GroupBy(row => row.Area, StringComparer.Ordinal))
        {
            var key = Key(MemoryGraphKind.Area, area.Key);
            nodes.TryAdd(key, new(key, area.Key, null,
                [("Area", area.Key), ("Replaced revisions that left files here", area.Select(row => row.Revision).Distinct(StringComparer.Ordinal).Count().ToString(CultureInfo.InvariantCulture)),
                 ("Basis", "query result over the store")]));
        }
        var meaning = QueryResultMeaning(history);
        foreach (var row in history.Rules)
        {
            if (row.Head) edges.Add(new("HEAD", Key(MemoryGraphKind.Decision, row.Decision), Key(MemoryGraphKind.Revision, row.Revision)) { Description = HeadDescription });
            if (row.Supersedes is { } older && nodes.ContainsKey(Key(MemoryGraphKind.Revision, older)))
                edges.Add(new("SUPERSEDES", Key(MemoryGraphKind.Revision, row.Revision), Key(MemoryGraphKind.Revision, older))
                    { Description = history.Outside is null ? SupersedesDescription : OutsideSupersedesDescription });
        }
        foreach (var row in areaRows.Where(row => focus.Rule is { } rule && ruleOf[row.Revision] == rule || focus.Area is { } area && row.Area == area))
            edges.Add(new(QueryResult, Key(MemoryGraphKind.Revision, row.Revision), Key(MemoryGraphKind.Area, row.Area))
            {
                Caption = Files(row.Files), CaptionAtTarget = true, Description = meaning, Basis = "query result"
            });
        var unique = edges.Distinct().ToArray();
        return MemoryGraph.Create(nodes.Values, unique, Layout(rules.Select(rule => (rule.Key,
            rule.GroupBy(row => row.Revision, StringComparer.Ordinal).Select(group => group.First()).OrderByDescending(row => row.Head).ThenByDescending(row => row.Seq)
                .Select(row => row.Revision).ToArray())).ToArray(),
            areaRows.Select(row => row.Area).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray()));
    }

    /// <summary>The rule a selection belongs to, or the area it is; a relationship keeps the focus it was drawn under.</summary>
    internal static BuildHistoryFocus FocusOf(BuildHistory history, MemoryGraphSelection selection, BuildHistoryFocus current)
    {
        if (selection.Node is not { } node) return current;
        return node.Kind switch
        {
            MemoryGraphKind.Decision => new(node.Id, null),
            MemoryGraphKind.Revision when history.Rules.FirstOrDefault(row => row.Revision == node.Id) is { } row => new(row.Decision, null),
            MemoryGraphKind.Area => new(null, node.Id),
            _ => current
        };
    }

    /// <summary>The sentence that says which query-result lines are drawn and which are not.</summary>
    internal static string FocusSentence(BuildHistory history, BuildHistoryFocus focus, MemoryGraph graph)
    {
        var drawn = graph.Edges.Where(edge => edge.Type == QueryResult).ToArray();
        var revisions = history.Areas.Select(row => row.Revision).Distinct(StringComparer.Ordinal).Count();
        var subject = focus.Area is { } area ? "the area " + area
            : focus.Rule is { } rule ? "the rule " + (history.Rules.FirstOrDefault(row => row.Decision == rule)?.Title ?? rule)
            : null;
        var sources = drawn.Select(edge => edge.From.Id).Distinct(StringComparer.Ordinal).ToArray();
        // One replaced revision's rows count distinct files each, so their sum is a count of files; across revisions a file can repeat.
        var total = sources.Length == 1
            ? ", " + Files(history.Areas.Where(row => row.Revision == sources[0] && drawn.Any(edge => edge.To.Id == row.Area)).Sum(row => row.Files)) +
              (history.Outside is null ? " changed while " : " last changed while ") + sources[0] +
              (graph.Nodes.GetValueOrDefault(new(MemoryGraphKind.Revision, sources[0])) is { } source ? " (" + source.Label + ")" : "") +
              (history.Outside is null ? " stood, and not while the current words have stood" : " stood")
            : ", from " + sources.Length.ToString(CultureInfo.InvariantCulture) + " replaced revisions; each line gives its own count";
        var scope = subject is null ? "No query-result lines are drawn yet"
            : drawn.Length == 0 ? "No query-result lines for " + subject + ": the query returned no rows for it"
            : "Query-result lines drawn for " + subject + ": " + drawn.Length.ToString(CultureInfo.InvariantCulture) + " of " +
              history.Areas.Count.ToString(CultureInfo.InvariantCulture) + " rows" + total;
        return scope + ". " + revisions.ToString(CultureInfo.InvariantCulture) + (revisions == 1 ? " replaced revision has" : " replaced revisions have") +
            " such areas; select a rule, a revision or an area to draw its lines.";
    }

    internal const string Ended = "last words before the heading left the tree";

    /// <summary>A revision's state, from what the store holds: current when HEAD points to it, replaced when a newer revision
    /// SUPERSEDES it, and its rule's last words when the store says the rule's heading is not in the tree. Only a replaced
    /// revision is drawn amber. Anything else is not reported.</summary>
    internal static (string State, string Tag) State(BuildRuleRow row, bool superseded) =>
        row.Head ? ("current", "current")
        : superseded ? ("replaced", "replaced")
        : row.InTree == false ? (Ended, "last words")
        : ("not reported", "not reported");

    internal static string Files(long files) => files.ToString("N0", CultureInfo.InvariantCulture) + (files == 1 ? " file" : " files");

    private static string? Day(string? at) => at is null ? null : at.Length >= 10 ? at[..10] : at;

    private static MemoryGraphKey Key(MemoryGraphKind kind, string id) => new(kind, id);

    /// <summary>
    /// Rules sit in the middle as short chains, the rule first and its revisions after it, newest first, packed into rows.
    /// Areas stand on two curved flanks, left and right, with their names on the outside, so the lines from a revision
    /// to its areas never cross an area's name.
    /// </summary>
    internal static MemoryGraphLayout Layout(IReadOnlyList<(string Rule, string[] Revisions)> rules, IReadOnlyList<string> areas)
    {
        var positions = new Dictionary<MemoryGraphKey, Point>();
        var rows = new List<List<(string Rule, string[] Revisions)>>();
        var width = 0d;
        foreach (var rule in rules)
        {
            var chain = (1 + rule.Revisions.Length) * ChainSpacing;
            if (rows.Count == 0 || width > 0 && width + chain > ClusterWidth) { rows.Add([]); width = 0; }
            rows[^1].Add(rule);
            width += chain + ChainSpacing;
        }
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var rowWidth = row.Sum(rule => (1 + rule.Revisions.Length) * ChainSpacing + ChainSpacing) - 2 * ChainSpacing;
            var x = -rowWidth / 2;
            var y = (index - (rows.Count - 1) / 2d) * RowSpacing;
            foreach (var (rule, revisions) in row)
            {
                positions[Key(MemoryGraphKind.Decision, rule)] = new(x, y);
                for (var step = 0; step < revisions.Length; step++)
                    positions[Key(MemoryGraphKind.Revision, revisions[step])] = new(x + (step + 1) * ChainSpacing, y);
                x += (revisions.Length + 2) * ChainSpacing;
            }
        }
        var sides = new Dictionary<MemoryGraphKey, int>();
        var leftCount = (areas.Count + 1) / 2;
        var tallest = Math.Max(1, Math.Max(leftCount, areas.Count - leftCount) - 1) / 2d * FlankSpacing;
        for (var index = 0; index < areas.Count; index++)
        {
            var left = index < leftCount;
            var count = left ? leftCount : areas.Count - leftCount;
            var place = left ? index : index - leftCount;
            var y = (place - (count - 1) / 2d) * FlankSpacing;
            var x = ClusterWidth / 2 + FlankGap + FlankBulge * (1 - Math.Pow(y / tallest, 2));
            var key = Key(MemoryGraphKind.Area, areas[index]);
            positions[key] = new(left ? -x : x, y);
            sides[key] = left ? -1 : 1;
        }
        return new(positions, sides, SideLabelWidth);
    }
}
