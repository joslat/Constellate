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
        var rows = await ReadAsync(DecisionHeadsQuery, new { workspace = options.Workspace }, ct);
        if (rows.GroupBy(row => row["key"].As<string>()).Any(group => group.Count() > 1))
            throw Error(MindStoreError.DataIntegrityError, "Decision has multiple heads.");
        return rows.Select(row =>
        {
            var revision = RevisionFrom(row["r"].As<INode>(), true) with { Kind = DecisionKind.Read(row["kind"].As<string?>()) };
            return MindPolicy.Summarize(row["key"].As<string>(), revision);
        }).ToArray();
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
        var rows = await ReadAsync("""
            MATCH (c:Check {id:$check})-[:CHECKED_AGAINST]->(a:Artifact)<-[:PRODUCED]-(s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision)-[:DERIVED_FROM]->(i:Interaction)
            WHERE p.acknowledgedSequence IS NULL OR a.observedSequence > p.acknowledgedSequence
            OPTIONAL MATCH (r)-[:PROPOSED_BY]->(by:Session)
            OPTIONAL MATCH (r)-[:SUPPORTED_BY]->(ev:Check)
            RETURN c.passed AS passed,a.id AS artifact,s.id AS session,p.id AS packet,r.id AS revision,i.author AS saidBy,
                   i.text AS words,by.id AS proposedBy,ev.id AS evidence ORDER BY session,packet,revision,proposedBy,evidence
            """, new { check = checkId }, ct);
        return rows.Select(row => new Provenance(row["passed"].As<bool>(), row["artifact"].As<string>(), row["session"].As<string>(), row["packet"].As<string>(), row["revision"].As<string>(), row["saidBy"].As<string>(), row["words"].As<string>(), row["proposedBy"].As<string?>(), row["evidence"].As<string?>())).ToArray();
    }

    public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct)
    {
        SceneEventValidation.Identifier(key);
        return WriteAsync(tx => FindStaleInTransactionAsync(tx, key), ct);
    }

    private async Task<IReadOnlyList<StaleHolder>> FindStaleInTransactionAsync(IAsyncQueryRunner tx, string key)
    {
        var heads = await Rows(tx, "MATCH (w:Workspace {id:$workspace})-[:HAS_DECISION]->(d:Decision {key:$key})-[:HEAD]->(r:Revision) RETURN r.id AS id", new { workspace = options.Workspace, key });
        if (heads.Count == 0) return [];
        if (heads.Count != 1) throw Error(MindStoreError.DataIntegrityError, "Decision has multiple heads.");
        var head = heads[0]["id"].As<string>();
        var edges = await Rows(tx, "MATCH (newer:Revision)-[:SUPERSEDES]->(older:Revision) RETURN newer.id AS newer,older.id AS older");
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
        var rows = await Rows(tx, """
            MATCH (s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(old:Revision)
            WHERE old.id IN $ancestors AND NOT EXISTS { (s)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(:Revision {id:$head}) }
            OPTIONAL MATCH (s)-[:PRODUCED]->(a:Artifact)
            WHERE p.acknowledgedSequence IS NULL OR a.observedSequence > p.acknowledgedSequence
            OPTIONAL MATCH (c:Check)-[:CHECKED_AGAINST]->(a)
            RETURN s.id AS session,s.role AS role,old.id AS holds,p.id AS packet,collect(DISTINCT a.id) AS produced,
                   collect(DISTINCT c.passed) AS checks ORDER BY session,packet,holds
            """, new { ancestors = ancestors.ToArray(), head });
        return rows.Select(row => new StaleHolder(row["session"].As<string>(), row["role"].As<string?>(), row["holds"].As<string>(), row["packet"].As<string>(), row["produced"].As<List<string>>().Order(StringComparer.Ordinal).ToArray(), row["checks"].As<List<bool>>().Order().ToArray())).ToArray();
    }

    private static T Value<T>(INode node, string key) => node.Properties.TryGetValue(key, out var value) ? value.As<T>() : default!;
}
