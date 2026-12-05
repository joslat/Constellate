// Per day: commits, commits that changed only documentation (docs/ or a root *.md), and merges,
// which list no files of their own and so never count as documentation-only.
// docsOnly is decided by path, so it is a lower bound for commits that changed no code (LICENSE or a .md under
// src/ is not docs/). Observed at 1795fbc: 584 of 1,102 commits changed only documentation; 4 December: 125 of 195 (64%).
MATCH (c:Commit)
RETURN c.day AS day, count(c) AS commits,
       sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) AS docsOnly,
       sum(CASE WHEN c.parents > 1 THEN 1 ELSE 0 END) AS merges,
       round(100.0 * sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) / count(c)) AS docsOnlyPercent
ORDER BY day
