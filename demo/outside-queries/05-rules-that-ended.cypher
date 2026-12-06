// Rules that ended: headings no longer in the file at the built commit, with their number of revisions, the
// revision whose words stood last and the date those words were first seen, and the date the next state of the
// instruction files without the rule was first seen. A revision is a distinct text, so the words that stood last
// are not always the newest revision: in browser-use two rules went back to their first words before they ended
// (query 07). A rule whose heading was renamed ends here and its new heading begins as a new rule. When every
// instruction file was deleted, no state is recorded, so the date is when an instruction file next appeared.
// Runs on any outside store.
// Observed: relate 2 rules ("Writing guidance", "How to add a cookbook recipe"); goose 5, among them the whole
// .cursorrules file; browser-use 124 (108 from AGENTS.md, 16 from CLAUDE.md); for 97 of them the next state
// without them was first seen on 2026-11-05.
MATCH (d:Decision {inTree: false})
MATCH (v:Revision {decision: d.key})<-[:INCLUDES]-(b:Brief)
WITH d, max(v.seq) AS revisions, max(b.at) AS lastBriefWithIt
MATCH (:Brief {at: lastBriefWithIt})-[:INCLUDES]->(stood:Revision {decision: d.key})
OPTIONAL MATCH (after:Brief) WHERE after.at > lastBriefWithIt
WITH d, revisions, stood, min(after.at) AS nextState
RETURN d.path AS file, d.title AS rule, revisions, stood.seq AS lastWordsWereRevision, left(stood.at, 10) AS lastWordsFrom,
       left(nextState, 10) AS nextStateWithoutItOn
ORDER BY nextStateWithoutItOn DESC, file, rule;
