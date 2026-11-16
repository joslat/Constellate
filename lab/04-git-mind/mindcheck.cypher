MATCH (a:Decision {status:'active'}), (b:Decision {status:'active'})
WHERE a.question = b.question AND a.name < b.name
RETURN 'two active decisions answer one question' AS problem, a.question AS about, [a.name, b.name] AS items;
MATCH (a), (b) WHERE a.id IS NOT NULL AND a.id = b.id AND a.name < b.name
RETURN 'one id on two items' AS problem, a.id AS about, [a.name, b.name] AS items;
MATCH (m)-[r]->(n) WHERE size(keys(n)) <= 1
RETURN 'link to something nobody wrote down' AS problem, labels(n)[0] + '/' + n.name AS about, collect(m.name) AS items;
MATCH (n) WHERE (n:Decision OR n:Fact) AND n.by IS NULL
RETURN 'no author recorded' AS problem, labels(n)[0] AS about, collect(n.name) AS items;
MATCH (a:Decision)-[:SUPERSEDES]->(b:Decision) WHERE b.status = 'active'
RETURN 'superseded decision is still active' AS problem, b.name AS about, [a.name] AS items;
