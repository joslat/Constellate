namespace Constellate.Store.Relate;

/// <summary>
/// The exact text of the statements behind two of the store's reads, so that a view can show what Relate runs.
/// <see cref="RelateMindStore.TraceAsync"/> runs <see cref="Trace"/>. <see cref="RelateMindStore.FindStaleAsync"/> runs
/// <see cref="StaleHead"/>, <see cref="StaleSupersedes"/> and <see cref="StaleHolders"/> in that order in one transaction;
/// between the second and the third the store follows the SUPERSEDES pairs back from the head in its own code to make
/// <c>$ancestors</c>, and it stops with no rows when the rule has no head or the head replaces nothing. Every value reaches
/// these statements as a parameter; no text is ever joined into them.
/// </summary>
public static class LedgerStatements
{
    /// <summary>From a check to the words its revision was derived from. Parameter: <c>$check</c>.</summary>
    public const string Trace = """
        MATCH (c:Check {id:$check})-[:CHECKED_AGAINST]->(a:Artifact)<-[:PRODUCED]-(s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision)-[:DERIVED_FROM]->(i:Interaction)
        WHERE p.acknowledgedSequence IS NULL OR a.observedSequence > p.acknowledgedSequence
        OPTIONAL MATCH (r)-[:PROPOSED_BY]->(by:Session)
        OPTIONAL MATCH (r)-[:SUPPORTED_BY]->(ev:Check)
        RETURN c.passed AS passed,a.id AS artifact,s.id AS session,p.id AS packet,r.id AS revision,i.author AS saidBy,
               i.text AS words,by.id AS proposedBy,ev.id AS evidence ORDER BY session,packet,revision,proposedBy,evidence
        """;

    /// <summary>The rule's current revision: a workspace item, or an item kept for one of the workspace's tasks (W5).
    /// Parameters: <c>$workspace</c>, <c>$key</c>.</summary>
    public const string StaleHead = """
        MATCH (d:Decision {key:$key})-[:HEAD]->(r:Revision)
        WHERE EXISTS { (:Workspace {id:$workspace})-[:HAS_DECISION]->(d) } OR EXISTS { (:Workspace {id:$workspace})-[:HAS_TASK]->(:Task)-[:HAS_DECISION]->(d) }
        RETURN r.id AS id
        """;

    /// <summary>
    /// What a session of one task may be given, from each rung of the ladder (W5): the workspace's items, the items kept for
    /// that task, and the read-only copies of the owner's personal items. Local beats general: a personal item whose key a
    /// workspace item or one of this task's items uses is returned with <c>overriddenBy</c> set to that key, and is not
    /// delivered. A revision retracted for future delivery is not returned. The store runs this one statement to decide what
    /// read_decision issues, what list_decisions lists for a task, what a hand-over's context requires and what an Overseer
    /// follow-up may quote. Parameters: <c>$workspace</c>, <c>$task</c> (null for a session with no task: then no task items).
    /// </summary>
    public const string Deliverable = """
        MATCH (w:Workspace {id:$workspace})
        CALL {
          WITH w
          MATCH (w)-[:HAS_DECISION]->(d:Decision)-[:HEAD]->(r:Revision)
          RETURN d.key AS key, d.kind AS kind, 'workspace' AS scope, r, null AS overriddenBy
          UNION ALL
          WITH w
          MATCH (w)-[:HAS_TASK]->(:Task {id:$task})-[:HAS_DECISION]->(d:Decision)-[:HEAD]->(r:Revision)
          RETURN d.key AS key, d.kind AS kind, 'task' AS scope, r, null AS overriddenBy
          UNION ALL
          WITH w
          MATCH (w)-[:HAS_PERSONAL]->(p:PersonalItem)-[:HEAD]->(r:Revision)
          OPTIONAL MATCH (local:Decision {key:p.key})-[:HEAD]->(:Revision)
          WHERE EXISTS { (w)-[:HAS_DECISION]->(local) } OR EXISTS { (w)-[:HAS_TASK]->(:Task {id:$task})-[:HAS_DECISION]->(local) }
          RETURN p.key AS key, p.kind AS kind, 'personal' AS scope, r, local.key AS overriddenBy
        }
        WITH key, kind, scope, r, overriddenBy
        WHERE r.deliveryRetracted IS NULL OR r.deliveryRetracted = false
        RETURN key, coalesce(kind, 'rule') AS kind, scope, r, overriddenBy
        ORDER BY key, scope
        """;

    /// <summary>Every replacement pair. No parameters.</summary>
    public const string StaleSupersedes = "MATCH (newer:Revision)-[:SUPERSEDES]->(older:Revision) RETURN newer.id AS newer,older.id AS older";

    /// <summary>Sessions that received a replaced revision and no newer revision of it, with what they made and how it was
    /// checked. A newer revision is any that SUPERSEDES it over one or more steps, the head among them, so a session that
    /// received two replaced revisions is listed once, for the newer of the two. Parameter: <c>$ancestors</c>.</summary>
    public const string StaleHolders = """
        MATCH (s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(old:Revision)
        WHERE old.id IN $ancestors AND NOT EXISTS { (s)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(newer:Revision) WHERE (newer)-[:SUPERSEDES*1..]->(old) }
        OPTIONAL MATCH (s)-[:PRODUCED]->(a:Artifact)
        WHERE p.acknowledgedSequence IS NULL OR a.observedSequence > p.acknowledgedSequence
        OPTIONAL MATCH (c:Check)-[:CHECKED_AGAINST]->(a)
        RETURN s.id AS session,s.role AS role,old.id AS holds,p.id AS packet,collect(DISTINCT a.id) AS produced,
               collect(DISTINCT c.passed) AS checks ORDER BY session,packet,holds
        """;
}
