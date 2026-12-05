// How much of the repository's work was made after its first instruction file appeared. Statement 1: the
// store's scope and the first state of the instruction files. Statement 2: commits in scope by whether they were
// made under an instruction file (MADE_UNDER exists: an instruction file was in the first parent's tree).
// Statement 3: files in the tree by whether their last change was made under one. Runs on any outside store; with
// a scope, statement 2 counts only the commits in scope (inScope), and the scope is in statement 1.
// Observed: relate, every commit (1,163): the first commit carried AGENTS.md and CLAUDE.md on 2026-11-06; 1,162
// of 1,163 commits were made under them; 4,092 of 5,146 files were last changed under them, 1,054 last changed by
// the first commit. goose, commits since 2025-09-01 (4,021 of 6,175): first instruction file .cursorrules on
// 2025-01-24; 3,983 of the 4,021 were made under one, the other 38 from 2025-09-01 to 2025-09-05; 2,219 of 2,638
// files were last changed under one. browser-use, since 2025-09-01 (5,168 of 11,126): first CLAUDE.md on
// 2025-05-25; 5,167 of 5,168 made under one; 142 of 148 files last changed under one.
MATCH (g:BuildGraph)
MATCH (first:Brief)-[:FIRST_SEEN_IN]->(fc:Commit)
WITH g, first, fc ORDER BY first.at LIMIT 1
RETURN g.dataset AS dataset, g.repository AS repository, g.scope AS scope, g.commitsInHistory AS commitsInHistory, first.id AS firstBrief, left(first.at, 10) AS firstInstructionFileOn,
       fc.short AS firstSeenIn, [x IN first.blobs WHERE NOT x ENDS WITH '@missing'] AS files;
MATCH (c:Commit {inScope: true})
WITH EXISTS { (c)-[:MADE_UNDER]->(:Brief) } AS madeUnderInstructions, c
RETURN madeUnderInstructions, count(c) AS commits, sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) AS docsOnly,
       sum(CASE WHEN c.parents > 1 THEN 1 ELSE 0 END) AS merges, min(c.day) AS firstDay, max(c.day) AS lastDay
ORDER BY madeUnderInstructions;
MATCH (f:File)-[:LAST_CHANGED_BY]->(c:Commit)
WITH EXISTS { (c)-[:MADE_UNDER]->(:Brief) } AS lastChangedUnderInstructions, f
RETURN lastChangedUnderInstructions, count(f) AS filesInTree
ORDER BY lastChangedUnderInstructions;