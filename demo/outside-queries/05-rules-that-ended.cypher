// Rules that ended: headings no longer in the file at the built commit, with their number of revisions, the date
// of their last words, and the date the next state of the instruction files without them was first seen. A rule
// whose heading was renamed ends here and its new heading begins as a new rule. When every instruction file was
// deleted, no state is recorded, so the date is when an instruction file next appeared. Runs on any outside store.
// Observed: relate 2 rules ("Writing guidance", "How to add a cookbook recipe"); goose 5, among them the whole
// .cursorrules file; browser-use 124 (108 from AGENTS.md, 16 from CLAUDE.md); for 95 of them the next state
// without them was first seen on 2026-11-05.
MATCH (d:Decision {inTree: false})
MATCH (last:Revision {decision: d.key}) WHERE NOT EXISTS { (:Revision)-[:SUPERSEDES]->(last) }
MATCH (b:Brief)-[:INCLUDES]->(last)
WITH d, last, max(b.at) AS lastBriefWithIt
OPTIONAL MATCH (after:Brief) WHERE after.at > lastBriefWithIt
WITH d, last, min(after.at) AS nextState
RETURN d.path AS file, d.title AS rule, last.seq AS revisions, left(last.at, 10) AS lastWordsFrom, left(nextState, 10) AS nextStateWithoutItOn
ORDER BY nextStateWithoutItOn DESC, file, rule;