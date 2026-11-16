// The judge's question: which session received this revision, and what did it produce?
MATCH (a:Artifact)<-[:PRODUCED]-(s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision {id: $revision})
RETURN s.id AS session, p.id AS packet, r.id AS revision, a.id AS artifact ORDER BY session
