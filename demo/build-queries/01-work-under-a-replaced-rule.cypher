// What was built under a rule that was later replaced? Code and test files (any file under src/, tests/ or
// fixture/ that is not .md) still in the tree, changed by commits made under a brief that carried a replaced
// revision of agents.loop.first-harness, and changed by no commit made under the current revision. Per area:
// files, distinct commits (a commit can count in several areas), files with Copilot in the name (any case).
// Totals are in 01b. Dated review records are left out here: a record of a past day is not expected to change.
// Observed at 1795fbc: 115 code and test files in 18 areas, all changed on 16-17 November, when the loop's first
// harness was GitHub Copilot. Most: src/Constellate.Recorder.Ahp 25, tests/Constellate.Store.Relate.Tests 20.
// 12 of them have Copilot in the name, e.g. src/Constellate.Recorder.Ahp/CopilotCodingRun.cs.
MATCH (:Decision {key: 'agents.loop.first-harness'})-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(old:Revision)
MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)-[:TOUCHED]->(f:File {inTree: true})
WHERE (f.path STARTS WITH 'src/' OR f.path STARTS WITH 'tests/' OR f.path STARTS WITH 'fixture/') AND NOT f.path ENDS WITH '.md'
  AND NOT EXISTS { (f)<-[:TOUCHED]-(:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(current) }
WITH f.area AS area, collect(DISTINCT f.path) AS paths, collect(DISTINCT c.short) AS shorts
RETURN area, size(paths) AS files, size(shorts) AS commits,
       size([p IN paths WHERE toLower(last(split(p, '/'))) CONTAINS 'copilot']) AS copilotInName, paths[0..3] AS examples
ORDER BY files DESC, area;
