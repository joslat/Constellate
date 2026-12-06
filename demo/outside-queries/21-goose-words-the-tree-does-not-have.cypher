// goose only (demo/outside/goose.rl). How long each quoted phrase has stood in the GitHub Copilot instructions.
// The phrases are words that name something the tree at fa09753 does not have. That part was read outside the
// graph, with git, and is in demo/outside/README.md beside its commands. The store holds no file contents, so this
// query answers only for the words: for each rule whose current words hold the phrase, the revision in which the
// phrase first appears, walking back from the current words over a variable-length SUPERSEDES path while every
// revision on it holds the phrase. Then that revision's date and commit, how many revisions of the rule have
// carried the phrase, of how many in all, and how many commits were made while a revision carrying it stood
// (MADE_UNDER a brief that INCLUDES one), with how many of them are in the store's scope (on or after 2025-09-01).
// The third phrase starts at lint:check because revisions 1 and 2 say `npm run lint:check` and 3 and 4 say
// `pnpm run lint:check`. Observed at fa09753: all three phrases since fb68966 on 2025-11-11, in all 4 revisions of
// the rule "What Our CI Checks", 3401 commits, every one of them in scope.
UNWIND ['`cargo test --jobs 2`', 'libdbus, gnome-keyring, libxcb', 'lint:check` - ESLint + Prettier'] AS phrase
MATCH (d:Decision)-[:HEAD]->(head:Revision)
WHERE head.text CONTAINS phrase
MATCH run = (head)-[:SUPERSEDES*0..]->(first:Revision)
WHERE all(v IN nodes(run) WHERE v.text CONTAINS phrase)
  AND NOT EXISTS { (first)-[:SUPERSEDES]->(older:Revision) WHERE older.text CONTAINS phrase }
MATCH whole = (head)-[:SUPERSEDES*0..]->(oldest:Revision)
WHERE NOT EXISTS { (oldest)-[:SUPERSEDES]->(:Revision) }
MATCH (first)-[:INTRODUCED_BY]->(since:Commit)
WITH phrase, d, first, since, nodes(run) AS carriers, length(whole) + 1 AS revisionsOfTheRule
UNWIND carriers AS v
MATCH (c:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(v)
RETURN phrase, d.path AS file, d.title AS rule, first.seq AS firstRevision, left(first.at, 10) AS since, since.short AS sinceCommit,
       size(carriers) AS revisionsCarryingIt, revisionsOfTheRule,
       count(DISTINCT c) AS commitsWhileItStood, sum(CASE WHEN c.inScope THEN 1 ELSE 0 END) AS inScope,
       min(c.day) AS firstDay, max(c.day) AS lastDay,
       [x IN carriers | x.id] AS carriedBy
ORDER BY since, phrase, rule;
