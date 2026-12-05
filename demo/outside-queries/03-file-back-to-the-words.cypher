// From a file back to the words in force when it was last changed: the path File -LAST_CHANGED_BY-> Commit
// -MADE_UNDER-> Brief -INCLUDES-> Revision, and from each revision forward to its rule's current words over
// SUPERSEDES, so that "now" says whether the words still stand, how many rewrites came since, or that the rule
// is no longer in the file. Runs on any outside store; give the file as a parameter, for example
//   relate query -d demo/outside/goose.rl --read-only --json --max-rows 0 --param path=.github/workflows/ci.yml
// Observed: relate, relate/relate-executor/src/adjacency/bitpack.rs, last changed by 101e848 on 2026-11-11 under
// brief-008: 21 rows; 6 still the current words, 14 rewritten since, 1 rule no longer in the file.
// goose, .github/workflows/ci.yml, last changed by 7388c7c on 2026-11-23 under brief-042: 31 rows, all current.
// browser-use, .github/CONTRIBUTING.md, last changed by 553c211 on 2026-05-17 under brief-019: 98 rows; 97 rules
// no longer in the files, 1 rewritten since.
MATCH (f:File {path: $path})-[:LAST_CHANGED_BY]->(c:Commit)
OPTIONAL MATCH (c)-[:MADE_UNDER]->(b:Brief)-[:INCLUDES]->(v:Revision)
OPTIONAL MATCH p = (:Decision)-[:HEAD]->(:Revision)-[:SUPERSEDES*0..]->(v)
RETURN f.path AS file, c.short AS lastChangedBy, c.day AS changedOn, b.id AS brief, v.decision AS rule, v.seq AS revision,
       left(v.at, 10) AS wordsFrom,
       CASE WHEN v IS NULL THEN 'no instruction file in the tree' WHEN p IS NULL THEN 'rule no longer in the file'
            WHEN length(p) = 1 THEN 'still the current words' ELSE toString(length(p) - 1) + ' rewrites since' END AS now
ORDER BY length(p) DESC, rule;