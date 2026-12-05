// Per day: commits, commits that changed only documentation (docs/ or a root *.md), and merges,
// which list no files of their own and so never count as documentation-only.
// Observed at 6728032: 583 of 1,098 commits changed only documentation; 4 December: 125 of 195 (64%).
MATCH (c:Commit)
RETURN c.day AS day, count(c) AS commits,
       sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) AS docsOnly,
       sum(CASE WHEN c.parents > 1 THEN 1 ELSE 0 END) AS merges,
       round(100.0 * sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) / count(c)) AS docsOnlyPercent
ORDER BY day
