// Shared memory by level: every item kept in this workspace, its words as approved, the session that proposed it, and
// whether you approved it. Levels: task (kept for one task only), workspace (the project's own items, shared through
// .mind/) and personal (read-only copies of your personal items, delivered into every workspace).
MATCH (d:Decision)-[:HEAD]->(r:Revision)
OPTIONAL MATCH (r)-[:PROPOSED_BY]->(s:Session)
OPTIONAL MATCH (a:LedgerApproval)-[:APPROVES]->(r)
RETURN d.scope AS level, d.kind AS kind, d.key AS item, r.text AS words, s.role AS proposedBy, count(a) > 0 AS approvedByYou
ORDER BY level, kind, item
UNION ALL
MATCH (:Workspace)-[:HAS_PERSONAL]->(p:PersonalItem)-[:HEAD]->(r:Revision)
RETURN 'personal' AS level, p.kind AS kind, p.key AS item, r.text AS words, null AS proposedBy, null AS approvedByYou