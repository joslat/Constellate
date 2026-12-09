using System.Diagnostics;
using System.Globalization;
using Constellate.Checks;
using Constellate.Contracts;
using Constellate.Store.Relate;

namespace Constellate.App;

/// <summary>Which store read sits behind an Inspector section: the sessions that hold a replaced revision of a rule, or
/// the path from a check back to the words.</summary>
internal enum StoreQueryKind { Stale, Trace }

internal sealed record StoreQueryStatement(string Step, string Cypher);

/// <summary>What one explicit run returned: the rows as the store call gave them, the app's own wall-clock time around the
/// call, and whether the rows agree with what the Inspector draws from the loaded events at the same position.</summary>
internal sealed record StoreQueryOutcome(ReplayDocument Document, long Seq, IReadOnlyList<string> Rows, double Milliseconds,
    bool Agrees, string Agreement, string? Failure = null);

/// <summary>
/// The query behind a drawn path. The statements are <see cref="LedgerStatements"/>, the exact text the Relate store runs;
/// a run calls the existing store read and nothing else. Nothing here writes, and nothing is shown that the store did not
/// return.
/// </summary>
internal static class StoreQueryPresentation
{
    internal static IReadOnlyList<StoreQueryStatement> Statements(StoreQueryKind kind) => kind == StoreQueryKind.Stale
        ?
        [
            new("Step 1 · the rule's current revision", LedgerStatements.StaleHead),
            new("Step 2 · every SUPERSEDES pair", LedgerStatements.StaleSupersedes),
            new("Step 3 · sessions given a replaced revision and none newer, what they made, and its checks", LedgerStatements.StaleHolders)
        ]
        : [new("The path from the check to the words", LedgerStatements.Trace)];

    internal static string Introduction(StoreQueryKind kind) => kind == StoreQueryKind.Stale
        ? "The store's FindStaleAsync runs these three statements in one transaction. Between steps 2 and 3 the store follows " +
          "the SUPERSEDES pairs back from the current revision, in its own code, to make $ancestors. It returns no rows, without " +
          "running the later steps, when the rule has no current revision or the current revision replaces none."
        : "The store's TraceAsync runs this one statement.";

    internal static IReadOnlyList<string> Parameters(StoreQueryKind kind, string workspace, string target) => kind == StoreQueryKind.Stale
        ?
        [
            "Step 1: $workspace = " + Quoted(workspace) + ", $key = " + Quoted(target),
            "Step 2: no parameters",
            "Step 3: $ancestors = every revision the head (the id step 1 returned) replaces, found over step 2's pairs"
        ]
        : ["$check = " + Quoted(target)];

    internal static async Task<StoreQueryOutcome> RunAsync(IMindStore store, StoreQueryKind kind, string target,
        ReplayDocument document, ReplayScene scene, CancellationToken ct)
    {
        var clock = Stopwatch.StartNew();
        try
        {
            if (kind == StoreQueryKind.Stale)
            {
                var holders = await store.FindStaleAsync(target, ct).ConfigureAwait(false);
                var elapsed = clock.Elapsed.TotalMilliseconds;
                var (agrees, agreement) = CompareStale(scene, target, holders);
                return new(document, scene.Seq, holders.Select(Row).ToArray(), elapsed, agrees, agreement);
            }
            var paths = await store.TraceAsync(target, ct).ConfigureAwait(false);
            var took = clock.Elapsed.TotalMilliseconds;
            var (same, text) = CompareTrace(scene, target, paths);
            return new(document, scene.Seq, paths.Select(Row).ToArray(), took, same, text);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return new(document, scene.Seq, [], clock.Elapsed.TotalMilliseconds, false, "",
                "The store did not answer: " + (error is MindStoreException refused ? refused.Message : "the query failed."));
        }
    }

    /// <summary>The sessions and files the Inspector draws under "Received an earlier revision": the in-memory answer from events.</summary>
    internal static IReadOnlyList<(SessionNode Holder, IReadOnlyList<ArtifactNode> Files)> DrawnStale(ReplayScene scene, string key)
    {
        var previous = scene.Heads.TryGetValue(key, out var current) ? scene.Ancestors(current) : null;
        // As the store's step 3: a replaced revision counts for a session only when it received no revision newer than it.
        var received = scene.Deliveries.ToLookup(delivery => delivery.Session, StringComparer.Ordinal);
        var earlier = scene.Deliveries.Where(delivery => previous?.Contains(delivery.Revision) == true &&
                !received[delivery.Session].Any(other => scene.Ancestors(other.Revision).Contains(delivery.Revision)))
            .ToLookup(delivery => delivery.Session, StringComparer.Ordinal);
        return scene.StaleHolders(key).Select(holder => (holder, (IReadOnlyList<ArtifactNode>)scene.Artifacts.Values
            .Where(file => file.Session == holder.Id && earlier[holder.Id].Any(delivery => delivery.CanAssociate(file))).ToArray())).ToArray();
    }

    internal static (bool Agrees, string Text) CompareStale(ReplayScene scene, string key, IReadOnlyList<StaleHolder> rows)
    {
        var drawn = DrawnStale(scene, key);
        var drawnFiles = drawn.ToDictionary(item => item.Holder.Id, item => item.Files.Select(file => file.Id).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
        var returned = rows.GroupBy(row => row.Session, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.SelectMany(row => row.Produced).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
        string Name(string session) => (scene.Sessions.GetValueOrDefault(session)?.Name ?? rows.FirstOrDefault(row => row.Session == session)?.Role) is { } role ? role + " (" + session + ")" : session;
        var differences = new List<string>();
        var onlyStore = returned.Keys.Where(session => !drawnFiles.ContainsKey(session)).Order(StringComparer.Ordinal).ToArray();
        var onlyDrawn = drawnFiles.Keys.Where(session => !returned.ContainsKey(session)).Order(StringComparer.Ordinal).ToArray();
        if (onlyStore.Length > 0) differences.Add("returned by the store, not drawn: " + string.Join(", ", onlyStore.Select(Name)));
        if (onlyDrawn.Length > 0) differences.Add("drawn, not returned by the store: " + string.Join(", ", onlyDrawn.Select(Name)));
        foreach (var session in returned.Keys.Where(drawnFiles.ContainsKey).Order(StringComparer.Ordinal))
            if (!returned[session].SetEquals(drawnFiles[session]))
                differences.Add("files for " + Name(session) + ": the store returned " + Count(returned[session].Count, "file") +
                    ", the drawing lists " + Count(drawnFiles[session].Count, "file"));
        if (differences.Count > 0) return (false, "Differs from the list drawn above. " + Sentence(string.Join("; ", differences)));
        var files = drawnFiles.Values.Sum(set => set.Count);
        return (true, drawn.Count == 0 ? "Agrees with the list drawn above: no session is drawn, and the store returned none."
            : "Agrees with the list drawn above: the same " + Count(drawn.Count, "session") + " and " + Count(files, "file") + ".");
    }

    internal static (bool Agrees, string Text) CompareTrace(ReplayScene scene, string checkId, IReadOnlyList<Provenance> rows)
    {
        var drawn = scene.Trace(checkId);
        var paths = rows.Select(row => (row.Passed, row.Artifact, row.Session, row.Packet, row.Revision, row.SaidBy, row.Words)).Distinct().ToArray();
        if (drawn.Count == 0)
            return paths.Length switch
            {
                0 => (true, "Agrees with the drawing: no unique path is drawn, and the store returned none."),
                1 => (false, "Differs from the drawing: the store returned one path, and the drawing shows none."),
                _ => (true, "The store returned " + paths.Length + " distinct paths. The drawing draws a path only when there is exactly one, so it shows none.")
            };
        if (paths.Length != 1)
            return (false, "Differs from the path drawn: the store returned " + (paths.Length == 0 ? "no path" : paths.Length + " distinct paths") + ".");
        var path = paths[0];
        var check = scene.Checks.GetValueOrDefault(checkId);
        var words = scene.Words.GetValueOrDefault(drawn[5]);
        var differences = new List<string>();
        if (check?.Passed != path.Passed) differences.Add("the check's result");
        if (drawn[1] != path.Artifact) differences.Add("the file");
        if (drawn[2] != path.Session) differences.Add("the session");
        if (drawn[3] != path.Packet) differences.Add("the packet");
        if (drawn[4] != path.Revision) differences.Add("the revision");
        if (words?.Text != path.Words || words?.Author != path.SaidBy) differences.Add("the words");
        return differences.Count == 0
            ? (true, "Agrees with the path drawn: the same check result, file, session, packet, revision and words.")
            : (false, "Differs from the path drawn: " + string.Join(", ", differences) + ".");
    }

    /// <summary>One returned row, field by field, under the names the statement returns.</summary>
    internal static string Row(StaleHolder row) =>
        "session: " + row.Session + "\nrole: " + (row.Role ?? "null") + "\nholds: " + row.Holds + "\npacket: " + row.Packet +
        "\nproduced: [" + string.Join(", ", row.Produced) + "]\nchecks: [" + string.Join(", ", row.Checks.Select(Bool)) + "]";

    internal static string Row(Provenance row) =>
        "passed: " + Bool(row.Passed) + "\nartifact: " + row.Artifact + "\nsession: " + row.Session + "\npacket: " + row.Packet +
        "\nrevision: " + row.Revision + "\nsaidBy: " + row.SaidBy + "\nwords: " + Quoted(row.Words) +
        "\nproposedBy: " + (row.ProposedBy ?? "null") + "\nevidence: " + (row.Evidence ?? "null");

    internal static string Answered(StoreQueryOutcome outcome) =>
        (outcome.Rows.Count == 0 ? "The store call returned no rows" : "The store call returned " + Count(outcome.Rows.Count, "row")) +
        " in " + outcome.Milliseconds.ToString("0.#", CultureInfo.InvariantCulture) + " ms, measured by the app's wall clock around the call " +
        "(not Relate's own timing).";

    private static string Bool(bool value) => value ? "true" : "false";
    private static string Quoted(string value) => "\"" + value + "\"";
    private static string Count(int count, string noun) => count + " " + noun + (count == 1 ? "" : "s");
    private static string Sentence(string text) => char.ToUpperInvariant(text[0]) + text[1..] + ".";
}

/// <summary>One line per revision issued to the session that wrote a file version, computed from the loaded canonical
/// records by the existing behaviour check <see cref="RecordedBehaviorChecks.RuleIssuedBeforeWrite"/>.</summary>
internal sealed record RuleIssuanceLine(string Text, string Notice, string? Packet);

internal static class RuleIssuancePresentation
{
    internal const string Prefix = "Rule issued before this file was written: ";
    internal const string Caveat = "Issued before the write is not proof that the model read the rule or used it.";

    internal static IReadOnlyList<RuleIssuanceLine> For(ReplayDocument document, ReplayScene scene, ArtifactNode artifact)
    {
        if (document.Origin == ReplayOrigin.AuthoredFixture || document.Records.Count == 0)
            return [new(Prefix + "not reported", "An authored design preview has no canonical records to check.", null)];
        var deliveries = scene.Deliveries.Where(delivery => delivery.CanAssociate(artifact) && scene.Rules.ContainsKey(delivery.Revision))
            .GroupBy(delivery => delivery.Revision, StringComparer.Ordinal).Select(group => group.First()).ToArray();
        if (deliveries.Length == 0)
            return [new(Prefix + "not reported", "No recorded delivery to this session is associated with this file version.", null)];
        // The check sees only what is loaded at this position: nothing later than the scene is used.
        var records = document.Records.Where(record => record.Event.Seq <= scene.Seq).ToArray();
        return deliveries.Select(delivery =>
        {
            var key = scene.Rules[delivery.Revision].Key;
            BehaviorResult result;
            try { result = RecordedBehaviorChecks.RuleIssuedBeforeWrite(records, new(scene.Workspace, artifact.Session), key, delivery.Revision, artifact.Id); }
            catch (MindStoreException) { result = new("rule-issued-before-write", BehaviorOutcome.NotReported, [], "The recorded identifiers could not be checked."); }
            var outcome = result.Outcome switch { BehaviorOutcome.Passed => "passed", BehaviorOutcome.Failed => "failed", _ => "not reported" };
            return new RuleIssuanceLine(Prefix + outcome + (deliveries.Length > 1 ? " · " + key : ""), result.Notice, delivery.Packet);
        }).ToArray();
    }
}
