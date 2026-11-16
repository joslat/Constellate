// Who was given a decision that has since been corrected, and what did they change while they held it?
// Model: a correction is a new item that SUPERSEDES the old one. Recall writes GIVEN when it returns an item to a session.
// Run:  relate query --param id=D-12 < affected.cypher
CREATE (d7:Decision {id:'D-7', name:'retry-3x', status:'superseded'}),
       (d12:Decision {id:'D-12', name:'no-retry-idempotent', status:'active'})-[:SUPERSEDES]->(d7),
       (cc:Agent {name:'Claude Code'}), (cx:Agent {name:'Codex'}), (cp:Agent {name:'Copilot'}),
       (s1:Session {id:'S1'})-[:RUN_BY]->(cc), (s2:Session {id:'S2'})-[:RUN_BY]->(cx), (s3:Session {id:'S3'})-[:RUN_BY]->(cp),
       (s1)-[:GIVEN {at:10, via:'recall'}]->(d7),
       (s2)-[:GIVEN {at:12, via:'overseer'}]->(d7),
       (s2)-[:GIVEN {at:40, via:'recall'}]->(d12),
       (s3)-[:GIVEN {at:41, via:'recall'}]->(d12),
       (f1:File {path:'src/Payments/PaymentClient.cs'}), (f2:File {path:'tests/PaymentClientTests.cs'}), (f3:File {path:'README.md'}),
       (s1)-[:PRODUCED]->(:Change {at:8})-[:TOUCHES]->(f3),
       (s1)-[:PRODUCED]->(:Change {at:20})-[:TOUCHES]->(f1),
       (s1)-[:PRODUCED]->(:Change {at:25})-[:TOUCHES]->(f2),
       (s2)-[:PRODUCED]->(:Change {at:30})-[:TOUCHES]->(f1);
MATCH (new:Decision {id: $id}) (()-[:SUPERSEDES]->()){1,5} (old:Decision)
      <-[g:GIVEN]-(s:Session)-[:RUN_BY]->(a:Agent)
WITH new, s, a, min(g.at) AS from_t
OPTIONAL MATCH (s)-[n:GIVEN]->(new)
WITH s, a, from_t, min(n.at) AS until_t
OPTIONAL MATCH (s)-[:PRODUCED]->(c:Change)-[:TOUCHES]->(f:File)
WHERE c.at >= from_t AND (until_t IS NULL OR c.at < until_t)
RETURN s.id AS session, a.name AS agent,
       until_t IS NULL AS still_on_the_old_one,
       collect(DISTINCT f.path) AS changed_while_holding_it
ORDER BY session;
