// Commits made under a brief that held the lean-delivery words of 29 November, and the commits before them.
// Observed on the store built from 1795fbc: before, 639 commits, 317 documentation only (50%); under it, 463 commits,
// 267 documentation only (58%). The graph shows what was in the brief when work was done, not whether it was followed.
MATCH (v:Revision {id: 'agents.delivery.2026-11-29-lean#1'})
MATCH (c:Commit)
WITH c, EXISTS { (c)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(v) } AS madeUnderIt
RETURN madeUnderIt, count(c) AS commits,
       sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) AS docsOnly,
       sum(CASE WHEN c.parents > 1 THEN 1 ELSE 0 END) AS merges,
       min(c.day) AS firstDay, max(c.day) AS lastDay
ORDER BY madeUnderIt;
