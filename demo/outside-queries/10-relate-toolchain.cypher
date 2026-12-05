// relate only (demo/outside/relate.rl). The headline for relatedb/relate. Statement 1: the Toolchain rule of
// AGENTS.md before and after its last change, and the files in the tree last changed while the old words stood
// (made under a brief that held them, not by the commit that changed them), with the Rust files among them.
// Statement 2: those Rust files by area.
// Observed at bd56080: on 2026-11-24 deb659e changed "- MSRV: Rust 1.88" to "- MSRV: Rust 1.99, pinned 1.99.1
// (ADR-0671)". 1,452 files in the tree, 537 of them Rust files (of 2,571 in the tree), were last changed by 294
// commits made while the old words stood, and not since. Most in relate/relate-executor (134), surfaces/relate-cli
// (52), relate/relate-storage (45).
MATCH (:Decision {key: 'AGENTS.md|## Toolchain'})-[:HEAD]->(current:Revision)-[:SUPERSEDES]->(old:Revision)
MATCH (current)-[:INTRODUCED_BY]->(replacing:Commit)
MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)<-[:LAST_CHANGED_BY]-(f:File)
WHERE c <> replacing
WITH current, old, replacing, collect(f) AS stale, collect(DISTINCT c) AS changers
MATCH (r:File) WHERE r.path ENDS WITH '.rs'
WITH current, old, replacing, stale, changers, count(r) AS rustFilesInTree
RETURN old.id AS replaced, current.id AS current, replacing.day AS replacedOn, replacing.short AS replacedIn,
       split([l IN split(old.text, '\n') WHERE l CONTAINS 'MSRV'][0], '. ')[0] AS before,
       split([l IN split(current.text, '\n') WHERE l CONTAINS 'MSRV'][0], '. ')[0] AS after,
       size(stale) AS files, size([f IN stale WHERE f.path ENDS WITH '.rs']) AS rustFiles, rustFilesInTree,
       size(changers) AS commits;
MATCH (:Decision {key: 'AGENTS.md|## Toolchain'})-[:HEAD]->(current:Revision)-[:SUPERSEDES]->(old:Revision)
MATCH (current)-[:INTRODUCED_BY]->(replacing:Commit)
MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)<-[:LAST_CHANGED_BY]-(f:File)
WHERE c <> replacing AND f.path ENDS WITH '.rs'
RETURN f.area AS area, count(f) AS rustFiles, max(c.day) AS lastChanged
ORDER BY rustFiles DESC, area
LIMIT 8;