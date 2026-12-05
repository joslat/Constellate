// Where does this file's rule come from? The file's latest commit, the brief in that commit's parent
// tree, every revision in that brief, and the commit that first carried each revision's words.
// Observed at 6728032: demo/constellate-loop.rl was last changed by 6b11315 on 5 December under brief-025,
// which holds 47 revisions; the newest two came from d249a74, the 4 December judge-first replan.
MATCH (f:File {path: 'demo/constellate-loop.rl'})<-[:TOUCHED]-(c:Commit)
WITH c ORDER BY c.at DESC LIMIT 1
MATCH (c)-[:MADE_UNDER]->(b:Brief)-[:INCLUDES]->(v:Revision)-[:INTRODUCED_BY]->(i:Commit)
RETURN c.short AS lastCommit, c.day AS madeOn, b.id AS brief, v.id AS revision,
       i.short AS introducedBy, i.day AS introducedOn, left(v.text, 90) AS words
ORDER BY i.at DESC, v.id
