// Done tasks whose newest cited commit is older than the newest commit in their track's project folders.
// The graph has no track-to-folder link: the map is copied from the Layout of AGENTS.md. H has no folder.
// Observed at 6728032: 38 of 47 such tasks in A-G. Code kept changing after the evidence; not proof it is wrong.
WITH {A: ['Store.Relate'], B: ['Mind', 'Mind.Host'], C: ['Recorder.Ahp', 'Recorder.Hooks'], D: ['App'],
      E: ['Checks'], F: ['Budget'], G: ['Memory']} AS layout
MATCH (k:Track) WHERE k.id IN keys(layout)
MATCH (c:Commit)-[:TOUCHED]->(f:File)
WHERE any(p IN layout[k.id] WHERE f.area IN ['src/Constellate.' + p, 'tests/Constellate.' + p + '.Tests'])
WITH k, max(c.at) AS newestCode
MATCH (k)<-[:IN_TRACK]-(t:Task {status: 'done'})-[:EVIDENCED_BY]->(:Record)-[:CITES]->(e:Commit)
WITH k, newestCode, t, max(e.at) AS newestEvidence
RETURN k.id AS track, left(newestCode, 10) AS newestCode, count(t) AS doneWithCitedEvidence,
       sum(CASE WHEN newestEvidence < newestCode THEN 1 ELSE 0 END) AS evidenceOlder, min(left(newestEvidence, 10)) AS oldest
ORDER BY track
