// Query 02 per area: for every replaced revision of a rule still in the file, the files in the tree last changed
// under it (not by the commit that replaced it), counted by area. An area is the first two folders of a path, the
// folder of a file one folder deep, or root. Runs on any outside store.
// Observed: relate 2,006 rows; goose 781 rows; browser-use 10 rows.
MATCH (d:Decision)-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(old:Revision)
MATCH (newer:Revision)-[:SUPERSEDES]->(old)
MATCH (newer)-[:INTRODUCED_BY]->(replacing:Commit)
MATCH (old)<-[:INCLUDES]-(b:Brief)<-[:MADE_UNDER]-(c:Commit)<-[:LAST_CHANGED_BY]-(f:File)
WHERE c <> replacing AND NOT EXISTS { (b)-[:INCLUDES]->(current) }
WITH d, old, newer, f.area AS area, collect(DISTINCT f.path) AS paths
RETURN d.title AS rule, old.id AS replaced, left(newer.at, 10) AS replacedOn, area, size(paths) AS files
ORDER BY replaced, files DESC, area;