// The path from a file to the brief in force: the file's latest commit, the brief in that commit's first parent
// tree (MADE_UNDER), how many revisions that brief holds, and its five newest revisions with the commit that first
// carried each one's words. It shows lineage; it does not pick out the rules that bear on this file.
// Observed at 1795fbc: demo/constellate-loop.rl was last changed by 6b11315 on 5 December under brief-025, which
// holds 46 revisions. The newest two came from d249a74, the 4 December judge-first replan; then 9f75a08
// (authority.2026-12-02-takeover#5), fba62d8 and c86cfbd.
MATCH (f:File {path: 'demo/constellate-loop.rl'})<-[:TOUCHED]-(c:Commit)
WITH c ORDER BY c.at DESC LIMIT 1
MATCH (c)-[:MADE_UNDER]->(b:Brief)-[:INCLUDES]->(held:Revision)
WITH c, b, count(held) AS revisionsInBrief
MATCH (b)-[:INCLUDES]->(v:Revision)-[:INTRODUCED_BY]->(i:Commit)
RETURN c.short AS lastCommit, c.day AS madeOn, b.id AS brief, revisionsInBrief, v.id AS revision,
       left(v.at, 10) AS revisionDate, i.short AS introducedBy, left(v.text, 90) AS words
ORDER BY v.at DESC, v.id
LIMIT 5;
