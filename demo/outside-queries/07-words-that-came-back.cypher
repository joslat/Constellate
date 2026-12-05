// Rules whose words went back to an earlier text. A revision is a distinct text, so when the words return (a
// revert, or a branch made before a change and merged after it) a later state of the instruction files includes
// an older revision than an earlier state did, over a variable-length SUPERSEDES path. Statement 2: current rules
// whose current revision is superseded by a newer one. Runs on any outside store.
// Observed: relate 0 rows; goose 1 row (Copilot's "Project-Specific Context"); browser-use 2 rows ("Vision &
// Processing" and "2. Name Actions Directly" in AGENTS.md). Statement 2: 0 on all three.
MATCH (earlier:Brief)-[:INCLUDES]->(newer:Revision)-[:SUPERSEDES*1..]->(older:Revision)<-[:INCLUDES]-(later:Brief)
WHERE earlier.at < later.at
RETURN older.decision AS rule, newer.seq AS newerSeq, older.seq AS olderSeq, min(left(later.at, 10)) AS backOn, count(DISTINCT later) AS laterStates
ORDER BY rule, newerSeq, olderSeq;
MATCH (d:Decision)-[:HEAD]->(v:Revision)<-[:SUPERSEDES]-(newer:Revision)
RETURN count(DISTINCT d) AS currentRulesNotAtTheirNewestWords;
