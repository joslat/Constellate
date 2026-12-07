using Constellate.Contracts;
using Constellate.Mind;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private const string DecisionHeadsQuery = """
        MATCH (w:Workspace {id:$workspace})-[:HAS_DECISION]->(d:Decision)-[:HEAD]->(r:Revision)
        WHERE r.deliveryRetracted IS NULL OR r.deliveryRetracted = false
        RETURN d.key AS key,d.kind AS kind,r ORDER BY key
        """;
    public async Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct)
    {
        if (afterSeq < 0 || pageSize < 1 || pageSize > ContractLimits.MaxEventPageSize)
            throw Error(MindStoreError.InvalidInput, "Invalid event page bounds.");
        var rows = await ReadAsync("MATCH (e:SceneEvent {workspace:$workspace}) WHERE e.seq > $after RETURN e ORDER BY e.seq LIMIT $limit", new { workspace = options.Workspace, after = afterSeq, limit = pageSize + 1 }, ct);
        var items = rows.Take(pageSize).Select(row => Recorded(row["e"].As<INode>())).ToArray();
        return new(items, rows.Count > pageSize ? items[^1].Event.Seq : null);
    }

    public async Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct)
    {
        if (taskId is not null)
        {
            SceneEventValidation.Identifier(taskId);
            var tasks = await ReadAsync("MATCH (w:Workspace {id:$workspace})-[:HAS_TASK]->(t:Task {id:$task}) RETURN t", new { workspace = options.Workspace, task = taskId }, ct);
            if (tasks.Count == 0) throw Error(MindStoreError.NotFound, "Task is not registered in this workspace.");
        }
        if (taskId is not null)
        {
            // What this task's sessions are given (W5): one statement decides it, with every item's scope.
            await using var session = driver.AsyncSession();
            var delivered = Delivered(await DeliverableAsync(session, taskId).WaitAsync(ct));
            return delivered.Select(item => MindPolicy.Summarize(item.Key, item.Revision)).ToArray();
        }
        var rows = await ReadAsync(DecisionHeadsQuery, new { workspace = options.Workspace }, ct);
        if (rows.GroupBy(row => row["key"].As<string>()).Any(group => group.Count() > 1))
            throw Error(MindStoreError.DataIntegrityError, "Decision has multiple heads.");
        return rows.Select(row =>
        {
            var revision = RevisionFrom(row["r"].As<INode>(), true) with
            { Kind = DecisionKind.Read(row["kind"].As<string?>()), Scope = DecisionScope.Workspace };
            return MindPolicy.Summarize(row["key"].As<string>(), revision);
        }).ToArray();
    }

    /// <summary>One row of <see cref="LedgerStatements.Deliverable"/>: an item a session of the task may be given, with its
    /// scope, or a personal item that a local item overrides.</summary>
    private sealed record DeliverableItem(string Key, string Kind, string Scope, Revision Revision, string? OverriddenBy);

    private async Task<IReadOnlyList<DeliverableItem>> DeliverableAsync(IAsyncQueryRunner runner, string? task)
    {
        var rows = await Rows(runner, LedgerStatements.Deliverable, new { workspace = options.Workspace, task });
        return rows.Select(row =>
        {
            var kind = row["kind"].As<string>();
            var scope = row["scope"].As<string>();
            return new DeliverableItem(row["key"].As<string>(), kind, scope,
                RevisionFrom(row["r"].As<INode>(), true) with { Kind = kind, Scope = scope }, row["overriddenBy"].As<string?>());
        }).ToArray();
    }

    /// <summary>What is delivered: every item no local item overrides. A key names at most one of them.</summary>
    private static IReadOnlyList<DeliverableItem> Delivered(IReadOnlyList<DeliverableItem> items)
    {
        var delivered = items.Where(item => item.OverriddenBy is null).ToArray();
        if (delivered.GroupBy(item => item.Key, StringComparer.Ordinal).Any(group => group.Count() > 1))
            throw Error(MindStoreError.DataIntegrityError, "Decision has multiple heads.");
        return delivered;
    }

    /// <summary>The task this session was started for, or null when it has none.</summary>
    private static async Task<string?> SessionTaskAsync(IAsyncQueryRunner tx, string session)
    {
        var rows = await Rows(tx, "MATCH (:Session {id:$session})-[:WORKS_ON]->(t:Task) RETURN t.id AS id", new { session });
        if (rows.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Session works on more than one task.");
        return rows.Count == 0 ? null : rows[0]["id"].As<string>();
    }

    public async Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct)
    {
        SceneEventValidation.Identifier(checkId);
        var rows = await ReadAsync("MATCH (c:Check {id:$id})-[:CHECKED_AGAINST]->(a:Artifact) RETURN c,a", new { id = checkId }, ct);
        if (rows.Count == 0) throw Error(MindStoreError.NotFound, "Check does not exist.");
        if (rows.Count != 1) throw Error(MindStoreError.DataIntegrityError, "Check does not identify one artifact version.");
        var c = rows[0]["c"].As<INode>();
        var a = rows[0]["a"].As<INode>();
        return new(new(checkId, Value<bool?>(c, "passed"), Value<int?>(c, "faultRow"), Value<string?>(c, "boundary"),
            Value<long?>(c, "rowCount"), c.Properties.TryGetValue("missing", out var missing) ? missing.As<List<int>>() : null,
            c.Properties.TryGetValue("at", out var at) ? Date(at) : null)
            { Kind = Value<string?>(c, "kind"), ObservedDigest = Value<string?>(c, "observedDigest") },
            new(a["id"].As<string>(), Value<string?>(a, "path"), Value<string?>(a, "digest"), Value<string?>(a, "commit")));
    }

    public async Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct)
    {
        SceneEventValidation.Identifier(revisionId);
        var rows = await ReadAsync("""
            MATCH (a:Artifact)<-[:PRODUCED]-(s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision {id:$revision})
            WHERE p.acknowledgedSequence IS NULL OR a.observedSequence > p.acknowledgedSequence
            RETURN s.id AS session,p.id AS packet,r.id AS revision,a.id AS artifact ORDER BY session,packet,artifact
            """, new { revision = revisionId }, ct);
        return rows.Select(row => new RevisionRecipient(row["session"].As<string>(), row["packet"].As<string>(), row["revision"].As<string>(), row["artifact"].As<string>())).ToArray();
    }

    public async Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct)
    {
        SceneEventValidation.Identifier(checkId);
        var rows = await ReadAsync(LedgerStatements.Trace, new { check = checkId }, ct);
        return rows.Select(row => new Provenance(row["passed"].As<bool>(), row["artifact"].As<string>(), row["session"].As<string>(), row["packet"].As<string>(), row["revision"].As<string>(), row["saidBy"].As<string>(), row["words"].As<string>(), row["proposedBy"].As<string?>(), row["evidence"].As<string?>())).ToArray();
    }

    public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct)
    {
        SceneEventValidation.Identifier(key);
        return WriteAsync(tx => FindStaleInTransactionAsync(tx, key), ct);
    }

    private async Task<IReadOnlyList<StaleHolder>> FindStaleInTransactionAsync(IAsyncQueryRunner tx, string key)
    {
        var heads = await Rows(tx, LedgerStatements.StaleHead, new { workspace = options.Workspace, key });
        if (heads.Count == 0) return [];
        if (heads.Count != 1) throw Error(MindStoreError.DataIntegrityError, "Decision has multiple heads.");
        var head = heads[0]["id"].As<string>();
        var edges = await Rows(tx, LedgerStatements.StaleSupersedes);
        var graph = edges.GroupBy(row => row["newer"].As<string>()).ToDictionary(group => group.Key, group => group.Select(row => row["older"].As<string>()).Distinct().ToArray());
        var ancestors = new HashSet<string>(StringComparer.Ordinal);
        var active = new HashSet<string>(StringComparer.Ordinal);
        void Visit(string id)
        {
            if (!active.Add(id)) throw Error(MindStoreError.DataIntegrityError, "Revision supersession contains a cycle.");
            if (graph.TryGetValue(id, out var parents)) foreach (var parent in parents)
            {
                if (active.Contains(parent)) throw Error(MindStoreError.DataIntegrityError, "Revision supersession contains a cycle.");
                if (ancestors.Add(parent)) Visit(parent);
            }
            active.Remove(id);
        }
        Visit(head);
        if (ancestors.Count == 0) return [];
        var rows = await Rows(tx, LedgerStatements.StaleHolders, new { ancestors = ancestors.ToArray(), head });
        return rows.Select(row => new StaleHolder(row["session"].As<string>(), row["role"].As<string?>(), row["holds"].As<string>(), row["packet"].As<string>(), row["produced"].As<List<string>>().Order(StringComparer.Ordinal).ToArray(), row["checks"].As<List<bool>>().Order().ToArray())).ToArray();
    }

    private static T Value<T>(INode node, string key) => node.Properties.TryGetValue(key, out var value) ? value.As<T>() : default!;
}
