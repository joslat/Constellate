// The only statements that write an outside build graph. Build-OutsideGraph.ps1 runs this file once, unchanged.
// Every value read from Git arrives as a parameter bound from a JSON file (relate --fetch-params).
// No statement text is built from repository content.
// Each statement ends with a semicolon at the end of its line. Comments carry no semicolons.
CREATE INDEX commit_hash IF NOT EXISTS FOR (n:Commit) ON (n.hash);
CREATE INDEX file_path IF NOT EXISTS FOR (n:File) ON (n.path);
CREATE INDEX brief_id IF NOT EXISTS FOR (n:Brief) ON (n.id);
CREATE INDEX decision_key IF NOT EXISTS FOR (n:Decision) ON (n.key);
CREATE INDEX revision_id IF NOT EXISTS FOR (n:Revision) ON (n.id);
CREATE INDEX named_path IF NOT EXISTS FOR (n:NamedPath) ON (n.path);
CREATE (:BuildGraph {schema: $meta.schema, kind: 'outside', source: 'git', dataset: $meta.dataset, repository: $meta.repository, licence: $meta.licence, builtFrom: $meta.builtFrom, builtFromAt: $meta.builtFromAt, scope: $meta.scope, since: $meta.since, commitsInHistory: $meta.commitsInHistory, commitsHeld: $meta.commitsHeld, commitsInScope: $meta.commitsInScope, instructionFiles: $meta.instructionFiles, derived: $meta.derived});
UNWIND $commits AS r CREATE (:Commit {hash: r.hash, short: r.short, at: r.at, day: r.day, subject: r.subject, docsOnly: r.docsOnly, fileCount: r.fileCount, parents: r.parents, inScope: r.inScope});
UNWIND $parents AS r MATCH (c:Commit {hash: r.child}) MATCH (p:Commit {hash: r.parent}) CREATE (c)-[:PARENT {index: r.index}]->(p);
UNWIND $files AS r CREATE (:File {path: r.path, area: r.area, inTree: true});
UNWIND $lastChanged AS r MATCH (f:File {path: r.path}) MATCH (c:Commit {hash: r.hash}) CREATE (f)-[:LAST_CHANGED_BY]->(c);
UNWIND $briefs AS r MATCH (c:Commit {hash: r.firstSeenIn}) CREATE (:Brief {id: r.id, at: r.at, blobs: r.blobs})-[:FIRST_SEEN_IN]->(c);
UNWIND $madeUnder AS r MATCH (c:Commit {hash: r.hash}) MATCH (b:Brief {id: r.brief}) CREATE (c)-[:MADE_UNDER]->(b);
UNWIND $decisions AS r CREATE (:Decision {key: r.key, title: r.title, path: r.path, inTree: r.inTree});
UNWIND $revisions AS r MATCH (c:Commit {hash: r.introducedBy}) CREATE (:Revision {id: r.id, decision: r.decision, seq: r.seq, text: r.text, at: r.at, basis: 'recorded in Git'})-[:INTRODUCED_BY]->(c);
UNWIND $supersedes AS r MATCH (n:Revision {id: r.newer}) MATCH (o:Revision {id: r.older}) CREATE (n)-[:SUPERSEDES]->(o);
UNWIND $heads AS r MATCH (d:Decision {key: r.decision}) MATCH (v:Revision {id: r.revision}) CREATE (d)-[:HEAD]->(v);
UNWIND $includes AS r MATCH (b:Brief {id: r.brief}) MATCH (v:Revision {id: r.revision}) CREATE (b)-[:INCLUDES]->(v);
UNWIND $namedPaths AS r CREATE (:NamedPath {path: r.path, inTree: r.inTree});
UNWIND $names AS r MATCH (v:Revision {id: r.revision}) MATCH (p:NamedPath {path: r.path}) CREATE (v)-[:NAMES {written: r.written}]->(p);
UNWIND $isFile AS r MATCH (p:NamedPath {path: r.path}) MATCH (f:File {path: r.path}) CREATE (p)-[:IS_FILE]->(f);
UNWIND $leftIn AS r MATCH (p:NamedPath {path: r.path}) MATCH (c:Commit {hash: r.hash}) CREATE (p)-[:LEFT_IN]->(c);
