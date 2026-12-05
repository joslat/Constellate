// The only statements that write the build graph. Build-Graph.ps1 runs this file once, unchanged.
// Every value read from Git or from the tracker arrives as a parameter bound from a JSON file
// (relate --fetch-params). No statement text is built from repository content.
// Each statement ends with a semicolon at the end of its line. Comments carry no semicolons.
CREATE INDEX commit_hash IF NOT EXISTS FOR (n:Commit) ON (n.hash);
CREATE INDEX file_path IF NOT EXISTS FOR (n:File) ON (n.path);
CREATE INDEX brief_id IF NOT EXISTS FOR (n:Brief) ON (n.id);
CREATE INDEX decision_key IF NOT EXISTS FOR (n:Decision) ON (n.key);
CREATE INDEX revision_id IF NOT EXISTS FOR (n:Revision) ON (n.id);
CREATE INDEX track_id IF NOT EXISTS FOR (n:Track) ON (n.id);
CREATE INDEX task_id IF NOT EXISTS FOR (n:Task) ON (n.id);
CREATE INDEX record_path IF NOT EXISTS FOR (n:Record) ON (n.path);
CREATE (:BuildGraph {schema: $meta.schema, builtFrom: $meta.builtFrom, source: 'git'});
UNWIND $commits AS r CREATE (:Commit {hash: r.hash, short: r.short, at: r.at, day: r.day, subject: r.subject, docsOnly: r.docsOnly, fileCount: r.fileCount, parents: r.parents});
UNWIND $parents AS r MATCH (c:Commit {hash: r.child}) MATCH (p:Commit {hash: r.parent}) CREATE (c)-[:PARENT {index: r.index}]->(p);
UNWIND $files AS r CREATE (:File {path: r.path, area: r.area, inTree: r.inTree});
UNWIND $touched AS r MATCH (c:Commit {hash: r.hash}) MATCH (f:File {path: r.path}) CREATE (c)-[:TOUCHED {status: r.status}]->(f);
UNWIND $briefs AS r MATCH (c:Commit {hash: r.firstSeenIn}) CREATE (:Brief {id: r.id, at: r.at, blobs: r.blobs})-[:FIRST_SEEN_IN]->(c);
UNWIND $madeUnder AS r MATCH (c:Commit {hash: r.hash}) MATCH (b:Brief {id: r.brief}) CREATE (c)-[:MADE_UNDER]->(b);
UNWIND $decisions AS r CREATE (:Decision {key: r.key, title: r.title, path: r.path});
UNWIND $revisions AS r MATCH (c:Commit {hash: r.introducedBy}) CREATE (:Revision {id: r.id, decision: r.decision, seq: r.seq, text: r.text, at: r.at, basis: 'recorded in Git'})-[:INTRODUCED_BY]->(c);
UNWIND $supersedes AS r MATCH (n:Revision {id: r.newer}) MATCH (o:Revision {id: r.older}) CREATE (n)-[:SUPERSEDES]->(o);
UNWIND $heads AS r MATCH (d:Decision {key: r.decision}) MATCH (v:Revision {id: r.revision}) CREATE (d)-[:HEAD]->(v);
UNWIND $includes AS r MATCH (b:Brief {id: r.brief}) MATCH (v:Revision {id: r.revision}) CREATE (b)-[:INCLUDES]->(v);
UNWIND $tracks AS r CREATE (:Track {id: r.id, name: r.name});
UNWIND $tasks AS r MATCH (k:Track {id: r.track}) CREATE (:Task {id: r.id, title: r.title, status: r.status, phase: r.phase})-[:IN_TRACK]->(k);
UNWIND $dependsOn AS r MATCH (a:Task {id: r.task}) MATCH (b:Task {id: r.dependsOn}) CREATE (a)-[:DEPENDS_ON]->(b);
UNWIND $records AS r CREATE (:Record {path: r.path, kind: r.kind, date: r.date});
UNWIND $cites AS r MATCH (x:Record {path: r.record}) MATCH (c:Commit {hash: r.hash}) CREATE (x)-[:CITES]->(c);
UNWIND $evidencedBy AS r MATCH (t:Task {id: r.task}) MATCH (x:Record {path: r.record}) CREATE (t)-[:EVIDENCED_BY]->(x);
