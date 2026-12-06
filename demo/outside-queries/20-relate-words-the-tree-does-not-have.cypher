// relate only (demo/outside/relate.rl). How long each quoted phrase has stood in AGENTS.md. The phrases are words
// that name something the tree at bd56080 does not have. That part was read outside the graph, with git, and is in
// demo/outside/README.md beside its commands. The store holds no file contents, so this query answers only for the
// words: for each rule whose current words hold the phrase, the revision in which the phrase first appears, walking
// back from the current words over a variable-length SUPERSEDES path while every revision on it holds the phrase.
// Then that revision's date and commit, how many revisions of the rule have carried the phrase, of how many in all,
// and how many commits were made while a revision carrying it stood (MADE_UNDER a brief that INCLUDES one).
// Observed at bd56080: "`lab fs-to-graph`", "relate-core/src/preview.rs" (in two rules) and
// "(`RELATE_PARSER=planner-ir`)" since the first commit, 2026-11-06, 1162 commits. "8 light crates' unit suites"
// since 1ff7391 on 2026-11-18, in 4 of the 8 revisions of its rule, 693 commits.
UNWIND ['`lab fs-to-graph`', 'relate-core/src/preview.rs', "8 light crates' unit suites", '(`RELATE_PARSER=planner-ir`)'] AS phrase
MATCH (d:Decision)-[:HEAD]->(head:Revision)
WHERE head.text CONTAINS phrase
MATCH run = (head)-[:SUPERSEDES*0..]->(first:Revision)
WHERE all(v IN nodes(run) WHERE v.text CONTAINS phrase)
  AND NOT EXISTS { (first)-[:SUPERSEDES]->(older:Revision) WHERE older.text CONTAINS phrase }
MATCH whole = (head)-[:SUPERSEDES*0..]->(oldest:Revision)
WHERE NOT EXISTS { (oldest)-[:SUPERSEDES]->(:Revision) }
MATCH (first)-[:INTRODUCED_BY]->(introducing:Commit)
WITH phrase, d, first, introducing, nodes(run) AS carriers, length(whole) + 1 AS revisionsOfTheRule
UNWIND carriers AS v
MATCH (c:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(v)
RETURN phrase, d.path AS file, d.title AS rule, first.seq AS firstRevision, left(first.at, 10) AS since, introducing.short AS sinceCommit,
       size(carriers) AS revisionsCarryingIt, revisionsOfTheRule,
       count(DISTINCT c) AS commitsWhileItStood, min(c.day) AS firstDay, max(c.day) AS lastDay,
       [x IN carriers | x.id] AS carriedBy
ORDER BY since, phrase, rule;
