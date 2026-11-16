CREATE (a:Session {id:'A'}),(b:Session {id:'B'}),(c:Session {id:'C'}),(d:Session {id:'D'}),
       (t1:Task {id:'T1', status:'open'}),(t2:Task {id:'T2', status:'open'}),(t3:Task {id:'T3', status:'open'}),(t4:Task {id:'T4', status:'done'}),
       (a)-[:CLAIMED]->(t1),(b)-[:CLAIMED]->(t2),(c)-[:CLAIMED]->(t3),(d)-[:CLAIMED]->(t4),
       (t1)-[:DEPENDS_ON]->(t2),(t2)-[:DEPENDS_ON]->(t1),(t3)-[:DEPENDS_ON]->(t1),(t3)-[:DEPENDS_ON]->(t4);
MATCH (s:Session)-[:CLAIMED]->(:Task)-[:DEPENDS_ON]->(t:Task)<-[:CLAIMED]-(h:Session)
WHERE t.status <> 'done' AND s <> h
MERGE (s)-[:WAITS_ON {task: t.id}]->(h);
MATCH (s:Session)-[w:WAITS_ON]->(h:Session) RETURN s.id AS waiting, h.id AS on_whom, w.task AS for_task ORDER BY waiting;
MATCH p = (s:Session) (()-[:WAITS_ON]->()){1,6} (s) RETURN s.id AS in_cycle, [n IN nodes(p) | n.id] AS cycle ORDER BY in_cycle;
MATCH p = (t:Task) (()-[:DEPENDS_ON]->()){1,6} (t) RETURN t.id AS task_in_cycle, length(p) AS hops ORDER BY task_in_cycle;
MATCH (s:Session) WHERE EXISTS { MATCH (s) (()-[:WAITS_ON]->()){1,6} (s) } RETURN collect(s.id) AS deadlocked;
