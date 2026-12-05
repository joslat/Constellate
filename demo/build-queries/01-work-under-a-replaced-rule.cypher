// What was built under a rule that was later replaced? Files still in the tree, touched by commits made under
// a brief carrying a replaced revision of agents.loop.first-harness, and never touched under the current one.
// Observed at 6728032: 233 files in 26 areas from 200 commits of 16-17 November, when the loop's first harness
// was GitHub Copilot. Most: docs/reviews 69, src/Constellate.Recorder.Ahp 29. 12 file names say Copilot.
MATCH (:Decision {key: 'agents.loop.first-harness'})-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(old:Revision)
MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)-[:TOUCHED]->(f:File {inTree: true})
WHERE NOT EXISTS { (f)<-[:TOUCHED]-(:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(current) }
WITH f.area AS area, collect(DISTINCT f.path) AS paths, collect(DISTINCT c.short) AS shorts
RETURN area, size(paths) AS files, size(shorts) AS commits, paths[0..3] AS examples
ORDER BY files DESC, area
