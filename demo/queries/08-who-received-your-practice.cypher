// Who received your practice? Every session given its exact words, when, and how.
MATCH (s:Session)-[d:RECEIVED]->(:Packet)-[:INCLUDES]->(r:Revision)
WHERE r.text = 'Every part gets a unit test, and the whole page gets an integration test.'
MATCH (earlier:Session {role: s.role}) WHERE earlier.started <= s.started
WITH s, d, count(DISTINCT earlier) AS n
RETURN s.role + ' ' + toString(n) AS session, d.at AS received, d.basis AS how
ORDER BY received
