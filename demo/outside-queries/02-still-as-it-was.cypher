// What is still as it was when a rule said something else. For every replaced revision of a rule that is still in
// the file: the files in the tree whose last change was made under a brief that held those words (and so not the
// current ones), leaving out the commit that replaced the words, which changed its files together with the rule.
// One row per replaced revision; per area in 02b. Runs on any outside store. A file counts under every replaced
// revision its last change was made under, so the rows overlap. The graph shows what was in the files when the
// change was made, not that anyone read or followed it.
// Observed: relate, 45 rows; the most files under "Branching and pull requests" #4 (2,182 files, replaced
// 2026-12-03) and under "Toolchain" #1 (1,452 files, replaced 2026-11-24 by deb659e; see query 10).
// goose, 42 rows; the most under AGENTS.md "Test" #1 (1,220 files, replaced 2026-10-09 by 3a17633; see query 11).
// browser-use, 1 row: CLAUDE.md "CLAUDE.md" #1, 21 files, replaced by 9830b54 (see query 12).
MATCH (d:Decision)-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(old:Revision)
MATCH (newer:Revision)-[:SUPERSEDES]->(old)
MATCH (newer)-[:INTRODUCED_BY]->(replacing:Commit)
MATCH (old)<-[:INCLUDES]-(b:Brief)<-[:MADE_UNDER]-(c:Commit)<-[:LAST_CHANGED_BY]-(f:File)
WHERE c <> replacing AND NOT EXISTS { (b)-[:INCLUDES]->(current) }
WITH d, old, newer, replacing, collect(DISTINCT f.path) AS paths, collect(DISTINCT f.area) AS areas, min(c.day) AS firstDay, max(c.day) AS lastDay
RETURN d.path AS file, d.title AS rule, old.id AS replaced, left(old.at, 10) AS wordsFrom, left(newer.at, 10) AS replacedOn,
       replacing.short AS replacedIn, size(paths) AS files, size(areas) AS areas, firstDay, lastDay
ORDER BY files DESC, replaced;