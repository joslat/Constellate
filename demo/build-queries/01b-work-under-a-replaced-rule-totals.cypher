// The totals behind query 01, so that every number in its comment can be read from output.
// Statement 1: all files still in the tree that query 01's rule selects, before the code-and-test filter, with the
// .md files and the dated review records (docs/reviews/20*) among them, and the distinct commits that changed them.
// Statement 2: every commit by the revision of agents.loop.first-harness in the brief it was made under.
// Observed at 1795fbc: 233 files in the tree, of which 115 code and test files (12 with Copilot in the name, any
// case), 112 .md files and 69 dated review records; 200 commits changed them, 67 of those changed code or tests,
// all on 16-17 November. 306 commits were made under the replaced revision #1, 794 under the current #2, and 2
// (the first two) under no brief that holds the rule.
MATCH (:Decision {key: 'agents.loop.first-harness'})-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(old:Revision)
MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)-[:TOUCHED]->(f:File {inTree: true})
WHERE NOT EXISTS { (f)<-[:TOUCHED]-(:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(current) }
WITH f.path AS path, c, (f.path STARTS WITH 'src/' OR f.path STARTS WITH 'tests/' OR f.path STARTS WITH 'fixture/') AND NOT f.path ENDS WITH '.md' AS code
WITH collect(DISTINCT path) AS paths, collect(DISTINCT CASE WHEN code THEN path END) AS codePaths,
     collect(DISTINCT c.hash) AS commits, collect(DISTINCT CASE WHEN code THEN c.hash END) AS codeCommits, min(c.day) AS firstDay, max(c.day) AS lastDay
RETURN size(paths) AS filesInTree, size(codePaths) AS codeAndTestFiles,
       size([p IN codePaths WHERE toLower(last(split(p, '/'))) CONTAINS 'copilot']) AS codeAndTestFilesWithCopilotInName,
       size([p IN paths WHERE p ENDS WITH '.md']) AS mdFiles, size([p IN paths WHERE p STARTS WITH 'docs/reviews/20']) AS datedReviewRecords,
       size(commits) AS commits, size(codeCommits) AS commitsOnCodeAndTest, firstDay, lastDay;
MATCH (c:Commit) OPTIONAL MATCH (c)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(v:Revision {decision: 'agents.loop.first-harness'})
RETURN coalesce(v.id, 'none') AS revisionInForce, count(c) AS commitsMadeUnderIt, min(c.day) AS firstDay, max(c.day) AS lastDay
ORDER BY revisionInForce;
