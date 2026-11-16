CREATE (cc:Agent {name:'Claude Code'}),(cx:Agent {name:'Codex'}),
       (s1:Session {id:'S1'})-[:RUN_BY]->(cc),(s2:Session {id:'S2'})-[:RUN_BY]->(cx),
       (d:Decision {id:'D-7', text:'Retry with exponential backoff and jitter', at: 100})-[:MADE_IN]->(s1),
       (sym:Symbol {name:'PaymentClient.Send'}),(d)-[:ABOUT]->(sym),
       (st:Stall {kind:'question', since: 200, text:'Which retry policy should PaymentClient.Send use?'})-[:OF]->(s2),
       (i:Intervention {level: 2, at: 201, text:'Use exponential backoff with jitter (D-7).'})-[:RESOLVES]->(st),
       (i)-[:BASED_ON]->(d),(ov:Overseer {name:'overseer'}),(i)-[:BY]->(ov);
MATCH (i:Intervention)-[:RESOLVES]->(s:Stall)-[:OF]->(se:Session)-[:RUN_BY]->(a:Agent)
OPTIONAL MATCH (i)-[:BASED_ON]->(m)
RETURN a.name AS agent, s.kind AS stall, i.level AS level, i.text AS answer, collect(m.id) AS sources
ORDER BY i.at DESC;
MATCH (i:Intervention)-[:BASED_ON]->(d:Decision)-[:MADE_IN]->(:Session)-[:RUN_BY]->(author:Agent), (i)-[:RESOLVES]->(:Stall)-[:OF]->(:Session)-[:RUN_BY]->(asker:Agent)
RETURN asker.name AS asked_by, author.name AS decided_by, d.id AS decision;
