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
// Sessions are named as the app names them: a Coding session by its place among the Coding starts (Coding 1, 2, 3).
OPTIONAL MATCH (earlier:Session) WHERE earlier.role = s.role AND earlier.started <= s.started
WITH s, t, r, d, copy, count(DISTINCT earlier) AS n
RETURN CASE WHEN s.role = 'Coding' THEN 'Coding ' + toString(n) ELSE coalesce(s.role, s.id) END AS session,
       s.started AS started,
       t.goal AS task,
       coalesce(r.scope, 'workspace') AS rung,
       coalesce(d.kind, copy.kind, 'rule') AS kind,
       coalesce(d.key, copy.key) AS key,
       r.text AS words
ORDER BY started, rung, key, words
