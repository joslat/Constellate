// Runs on any outside store, with no parameter and no phrase: the graph finds the words itself. For each rule that
// is in the tree, the file paths its current words name that the tree of the built commit no longer has.
// The importer wrote, from Git facts only, (:Revision)-[:NAMES {written}]->(:NamedPath {path, inTree}) for every path
// a revision's text names that Git knows as a file, and (:NamedPath)-[:LEFT_IN]->(:Commit) for a path that is not in
// the tree: the commit on the first-parent line of the built commit that took it out. That commit's first parent is
// the last commit that had the file. A token that was never a file in the history the store covers is not stored.
// The query walks back from the current words over a variable-length SUPERSEDES path while every revision on it
// NAMES the path, as query 20 does for a phrase. Then it walks forward from the commit the path left in, over PARENT
// with index 1 (a quantified path pattern), to every commit whose first-parent line goes back to it: those were
// made after the path had left the tree. commitsAfterItLeft counts the commits made under a brief that INCLUDES a
// revision naming the path, among them: commits made while the words named a file the tree no longer had.
// It says what the words name and what the tree has, not that anyone read the words or followed them.
// Observed, relatedb/relate at bd56080: 2 rows. AGENTS.md writes relate-core/src/preview.rs in "Cypher dialect"
// (4 of 4 revisions) and in "Merge bar and review-loop bounds" (8 of 8), since eb2e7a3 on 2026-11-06. The path
// relate/relate-core/src/preview.rs left the tree in 6aa2825 on 2026-12-02 and was last in it at 1322a94. 156 of
// the 1,162 commits made while each rule named it were made after it left.
// block/goose at fa09753 and browser-use/browser-use at f109c38: 0 rows. Each store holds 5 named paths that left
// the tree, and no rule's current words name one of them.
MATCH (d:Decision)-[:HEAD]->(head:Revision)-[n:NAMES]->(p:NamedPath {inTree: false})-[:LEFT_IN]->(left:Commit)-[:PARENT {index: 1}]->(last:Commit)
MATCH run = (head)-[:SUPERSEDES*0..]->(first:Revision)
WHERE all(v IN nodes(run) WHERE EXISTS { (v)-[:NAMES]->(p) })
  AND NOT EXISTS { (first)-[:SUPERSEDES]->(:Revision)-[:NAMES]->(p) }
MATCH whole = (head)-[:SUPERSEDES*0..]->(oldest:Revision)
WHERE NOT EXISTS { (oldest)-[:SUPERSEDES]->(:Revision) }
MATCH (first)-[:INTRODUCED_BY]->(introducing:Commit)
WITH d, n, p, left, last, first, introducing, nodes(run) AS carriers, length(whole) + 1 AS revisionsOfTheRule
OPTIONAL MATCH (left) (()<-[:PARENT {index: 1}]-())+ (later:Commit)
WITH d, n, p, left, last, first, introducing, carriers, revisionsOfTheRule, collect(DISTINCT later) AS afterItLeft
UNWIND carriers AS v
OPTIONAL MATCH (c:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(v)
WITH d, n, p, left, last, first, introducing, carriers, revisionsOfTheRule, afterItLeft, collect(DISTINCT c) AS under
RETURN d.path AS file, d.title AS rule, n.written AS written, p.path AS path,
       left.day AS leftOn, left.short AS leftIn, last.short AS lastInTree,
       first.seq AS firstRevision, left(first.at, 10) AS since, introducing.short AS sinceCommit,
       size(carriers) AS revisionsCarryingIt, revisionsOfTheRule,
       size(under) AS commitsWhileItStood, size([c IN under WHERE c IN afterItLeft]) AS commitsAfterItLeft,
       [x IN carriers | x.id] AS carriedBy
ORDER BY file, rule, path;
