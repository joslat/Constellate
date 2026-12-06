// What did each session receive, and from which rung of the memory ladder?
// Rungs: workspace (the workspace's own items, shared through .mind/), task (kept for that session's task only) and
// personal (a read-only copy of your personal item, given where no workspace or task item uses its key). Words are
// what the session was given, exactly. On demo/constellate-loop.rl every row is a workspace rule: that store was
// recorded before the ladder existed. Run it on a live workspace's working store to see all three rungs.
MATCH (s:Session)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(r:Revision)
OPTIONAL MATCH (d:Decision)-[:HEAD]->(:Revision)-[:SUPERSEDES*0..]->(r)
OPTIONAL MATCH (copy:PersonalItem {key: r.personalKey})
OPTIONAL MATCH (s)-[:WORKS_ON]->(t:Task)
WITH DISTINCT s, t, r, d, copy
RETURN coalesce(s.role, s.id) AS session,
       t.goal AS task,
       coalesce(r.scope, 'workspace') AS rung,
       coalesce(d.kind, copy.kind, 'rule') AS kind,
       coalesce(d.key, copy.key) AS key,
       r.text AS words
ORDER BY session, rung, key, words
