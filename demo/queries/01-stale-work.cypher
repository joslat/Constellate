// Who still holds a replaced rule for import.checkpoint, what did they make, and how did its checks go?
// The path over SUPERSEDES has any length: a session holding the rule from three revisions ago is found the same way.
// A session is listed for the newest replaced revision it received: one that also received a newer revision is not listed for the older one.
// Expect 2 rows: the Importer (ImportBatch.cs, check failed, 23 rows, row 17 missing) and the Proposer (no file, no check).
MATCH (:Decision {key: 'import.checkpoint'})-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(replaced:Revision)
MATCH (holder:Session)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(replaced)
WHERE NOT EXISTS { (holder)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(newer:Revision) WHERE (newer)-[:SUPERSEDES*1..]->(replaced) }
OPTIONAL MATCH (holder)-[:PRODUCED]->(artifact:Artifact)
OPTIONAL MATCH (check:Check)-[:CHECKED_AGAINST]->(artifact)
RETURN holder.role AS session,
       replaced.text AS replacedRule,
       artifact.path AS produced,
       check.passed AS checkPassed,
       check.rowCount AS rows,
       check.missing AS missingRows
ORDER BY session
