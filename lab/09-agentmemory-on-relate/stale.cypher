// Who still holds a superseded revision of this decision, and what did they change while holding it?
MATCH (d:Decision {key: $key})-[:HEAD]->(head:Revision)
MATCH (head) (()-[:SUPERSEDES]->()){1,5} (old:Revision)
MATCH (s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(old)
WHERE NOT EXISTS { (s)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(head) }
OPTIONAL MATCH (s)-[:PRODUCED]->(a:Artifact)
OPTIONAL MATCH (c:Check)-[:CHECKED_AGAINST]->(a)
RETURN s.id AS session, s.role AS role, old.id AS holds, p.id AS packet,
       collect(DISTINCT a.id) AS produced, collect(DISTINCT c.passed) AS checks
ORDER BY session
