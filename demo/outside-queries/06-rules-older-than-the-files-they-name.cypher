// The other direction: current rules whose words name a file in the tree (the path appears in the rule's text)
// that was last changed after the words were written. The rule may still be right; the file changed and the
// words did not. The instruction files themselves (BuildGraph.instructionFiles) are left out on the file side: an
// instruction file changes whenever any of its rules does, so a rule that names one says nothing here. Runs on any
// outside store.
// Observed: relate 10 rows, among them "Final gates (CI, `.github/workflows/ci.yml`)", words from 2026-11-06,
// and ci.yml last changed 2026-12-01. goose 9 rows, among them Copilot's "What Our CI Checks
// (`.github/workflows/ci.yml`)", words from 2026-07-02, and ci.yml last changed 2026-11-23 (see query 11).
// browser-use 28 rows.
MATCH (g:BuildGraph)
MATCH (d:Decision)-[:HEAD]->(v:Revision)
MATCH (f:File)-[:LAST_CHANGED_BY]->(c:Commit)
WHERE v.text CONTAINS f.path AND c.at > v.at AND NOT f.path IN g.instructionFiles
RETURN d.path AS file, d.title AS rule, left(v.at, 10) AS wordsFrom, f.path AS names, c.day AS fileLastChanged, c.short AS lastChangedBy
ORDER BY file, rule, names;
