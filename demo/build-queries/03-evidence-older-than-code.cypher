// Done tasks whose newest cited commit is older than the newest commit in their track's areas. A weak signal: it
// shows the code changed after the evidence, not that the evidence is wrong; any touch counts, however small.
// The graph has no track-to-folder link: the map below is copied from the Layout of AGENTS.md, which also gives
// fixture/CheckpointLab to track E. Track H has no folder there and is left out.
// Observed at 1795fbc: 47 of 48 such tasks in A-G; only one task in B has evidence newer than its code.
WITH {A: ['src/Constellate.Store.Relate', 'tests/Constellate.Store.Relate.Tests'],
      B: ['src/Constellate.Mind', 'tests/Constellate.Mind.Tests', 'src/Constellate.Mind.Host', 'tests/Constellate.Mind.Host.Tests'],
      C: ['src/Constellate.Recorder.Ahp', 'tests/Constellate.Recorder.Ahp.Tests', 'src/Constellate.Recorder.Hooks', 'tests/Constellate.Recorder.Hooks.Tests'],
      D: ['src/Constellate.App', 'tests/Constellate.App.Tests'], E: ['src/Constellate.Checks', 'tests/Constellate.Checks.Tests', 'fixture'],
      F: ['src/Constellate.Budget', 'tests/Constellate.Budget.Tests'], G: ['src/Constellate.Memory', 'tests/Constellate.Memory.Tests']} AS layout
MATCH (k:Track) WHERE k.id IN keys(layout)
MATCH (c:Commit)-[:TOUCHED]->(f:File) WHERE f.area IN layout[k.id]
WITH k, max(c.at) AS newestCode
MATCH (k)<-[:IN_TRACK]-(t:Task {status: 'done'})-[:EVIDENCED_BY]->(:Record)-[:CITES]->(e:Commit)
WITH k, newestCode, t, max(e.at) AS newestEvidence
RETURN k.id AS track, left(newestCode, 10) AS newestCode, count(t) AS doneWithCitedEvidence,
       sum(CASE WHEN newestEvidence < newestCode THEN 1 ELSE 0 END) AS evidenceOlder, min(left(newestEvidence, 10)) AS oldest
ORDER BY track;
