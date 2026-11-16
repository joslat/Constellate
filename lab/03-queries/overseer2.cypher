MATCH (i:Intervention)-[:RESOLVES]->(s:Stall)-[:OF]->(:Session)-[:RUN_BY]->(a:Agent)
OPTIONAL MATCH (i)-[:BASED_ON]->(m)
RETURN i.at AS at, a.name AS agent, s.kind AS stall, i.level AS level, i.text AS answer, collect(m.id) AS sources
ORDER BY at DESC;
MATCH (i:Intervention)-[:BASED_ON]->(d:Decision)-[:MADE_IN]->(:Session)-[:RUN_BY]->(author:Agent), (i)-[:RESOLVES]->(:Stall)-[:OF]->(:Session)-[:RUN_BY]->(asker:Agent)
RETURN asker.name AS asked_by, author.name AS decided_by, d.id AS decision;
