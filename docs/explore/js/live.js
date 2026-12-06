// Live Cypher in the browser: Relate's own WebAssembly build, an in-memory store, filled from the
// same data files the page draws. Every value reaches the store as a parameter of a fixed statement
// written below; no statement text is ever built from data. The build statements repeat the shapes
// of tools/buildgraph/write-graph.cypher, which wrote demo/constellate-build.rl, and the outside statements
// those of tools/buildgraph/write-outside-graph.cypher, which wrote the stores in demo/outside/.

export const WASM_PACKAGE = '@relate/relate-wasm';
export const WASM_VERSION = '1.5.0';
export const WASM_BASE = `https://cdn.jsdelivr.net/npm/${WASM_PACKAGE}@${WASM_VERSION}/`;

let enginePromise = null;

/** Loads the pinned package once. Resolves to the RelateDb class. */
export function loadEngine() {
  if (!enginePromise) {
    enginePromise = (async () => {
      const mod = await import(WASM_BASE + 'relate.js');
      await mod.default({ module_or_path: WASM_BASE + 'relate_bg.wasm' });
      return mod.RelateDb;
    })();
    enginePromise.catch(() => { enginePromise = null; });
  }
  return enginePromise;
}

/** Runs one statement and returns the parsed envelope; throws on an engine error. */
export function run(db, query, params) {
  const envelope = JSON.parse(db.execute(query, params == null ? null : JSON.stringify(params)));
  if (envelope.error) throw new Error(typeof envelope.error === 'string' ? envelope.error : JSON.stringify(envelope.error));
  return envelope;
}

const BATCH = 1000;

function batches(rows) {
  const out = [];
  for (let i = 0; i < rows.length; i += BATCH) out.push(rows.slice(i, i + BATCH));
  return out;
}

// ---- The build graph ---------------------------------------------------------------------------

const BUILD_INDEXES = [
  'CREATE INDEX commit_hash IF NOT EXISTS FOR (n:Commit) ON (n.hash)',
  'CREATE INDEX file_path IF NOT EXISTS FOR (n:File) ON (n.path)',
  'CREATE INDEX brief_id IF NOT EXISTS FOR (n:Brief) ON (n.id)',
  'CREATE INDEX decision_key IF NOT EXISTS FOR (n:Decision) ON (n.key)',
  'CREATE INDEX revision_id IF NOT EXISTS FOR (n:Revision) ON (n.id)',
  'CREATE INDEX track_id IF NOT EXISTS FOR (n:Track) ON (n.id)',
  'CREATE INDEX task_id IF NOT EXISTS FOR (n:Task) ON (n.id)',
  'CREATE INDEX record_path IF NOT EXISTS FOR (n:Record) ON (n.path)',
];

const BUILD_STEPS = [
  ['meta', "UNWIND $rows AS r CREATE (:BuildGraph {schema: r.schema, builtFrom: r.builtFrom, source: 'git'})"],
  ['commits', 'UNWIND $rows AS r CREATE (:Commit {hash: r.hash, short: r.short, at: r.at, day: r.day, subject: r.subject, docsOnly: r.docsOnly, fileCount: r.fileCount, parents: r.parents})'],
  ['parents', 'UNWIND $rows AS r MATCH (c:Commit {hash: r.child}) MATCH (p:Commit {hash: r.parent}) CREATE (c)-[:PARENT {index: r.index}]->(p)'],
  ['files', 'UNWIND $rows AS r CREATE (:File {path: r.path, area: r.area, inTree: r.inTree})'],
  ['touched', 'UNWIND $rows AS r MATCH (c:Commit {hash: r.hash}) MATCH (f:File {path: r.path}) CREATE (c)-[:TOUCHED {status: r.status}]->(f)'],
  ['briefs', 'UNWIND $rows AS r MATCH (c:Commit {hash: r.firstSeenIn}) CREATE (:Brief {id: r.id, at: r.at, blobs: r.blobs})-[:FIRST_SEEN_IN]->(c)'],
  ['madeUnder', 'UNWIND $rows AS r MATCH (c:Commit {hash: r.hash}) MATCH (b:Brief {id: r.brief}) CREATE (c)-[:MADE_UNDER]->(b)'],
  ['decisions', 'UNWIND $rows AS r CREATE (:Decision {key: r.key, title: r.title, path: r.path})'],
  ['revisions', "UNWIND $rows AS r MATCH (c:Commit {hash: r.introducedBy}) CREATE (:Revision {id: r.id, decision: r.decision, seq: r.seq, text: r.text, at: r.at, basis: 'recorded in Git'})-[:INTRODUCED_BY]->(c)"],
  ['supersedes', 'UNWIND $rows AS r MATCH (n:Revision {id: r.newer}) MATCH (o:Revision {id: r.older}) CREATE (n)-[:SUPERSEDES]->(o)'],
  ['heads', 'UNWIND $rows AS r MATCH (d:Decision {key: r.decision}) MATCH (v:Revision {id: r.revision}) CREATE (d)-[:HEAD]->(v)'],
  ['includes', 'UNWIND $rows AS r MATCH (b:Brief {id: r.brief}) MATCH (v:Revision {id: r.revision}) CREATE (b)-[:INCLUDES]->(v)'],
  ['tracks', 'UNWIND $rows AS r CREATE (:Track {id: r.id, name: r.name})'],
  ['tasks', 'UNWIND $rows AS r MATCH (k:Track {id: r.track}) CREATE (:Task {id: r.id, title: r.title, status: r.status, phase: r.phase})-[:IN_TRACK]->(k)'],
  ['dependsOn', 'UNWIND $rows AS r MATCH (a:Task {id: r.task}) MATCH (b:Task {id: r.dependsOn}) CREATE (a)-[:DEPENDS_ON]->(b)'],
  ['records', 'UNWIND $rows AS r CREATE (:Record {path: r.path, kind: r.kind, date: r.date})'],
  ['cites', 'UNWIND $rows AS r MATCH (x:Record {path: r.record}) MATCH (c:Commit {hash: r.hash}) CREATE (x)-[:CITES]->(c)'],
  ['evidencedBy', 'UNWIND $rows AS r MATCH (t:Task {id: r.task}) MATCH (x:Record {path: r.record}) CREATE (t)-[:EVIDENCED_BY]->(x)'],
];

/** Turns build.json (tables of row indexes) back into the parameter lists of the write statements. */
export function buildParameterLists(raw) {
  const rows = (t) => t.rows;
  const C = rows(raw.commits), F = rows(raw.files), B = rows(raw.briefs), D = rows(raw.decisions), V = rows(raw.revisions);
  const R = rows(raw.records), K = rows(raw.tracks), T = rows(raw.tasks);
  const L = { meta: [{ schema: raw.meta.schema, builtFrom: raw.meta.builtFrom }], commits: [], parents: [], files: [], touched: [],
    briefs: [], madeUnder: [], decisions: [], revisions: [], supersedes: [], heads: [], includes: [], tracks: [], tasks: [],
    dependsOn: [], records: [], cites: [], evidencedBy: [] };
  for (const f of F) L.files.push({ path: f[0], area: raw.areas[f[1]], inTree: f[2] });
  for (const c of C) {
    L.commits.push({ hash: c[0], short: c[1], at: c[2], day: c[3], subject: c[4], docsOnly: c[5], fileCount: c[8].length, parents: c[7].length });
    c[7].forEach((p, i) => L.parents.push({ child: c[0], parent: C[p][0], index: i + 1 }));
    c[8].forEach((f, i) => L.touched.push({ hash: c[0], path: F[f][0], status: c[9][i] }));
    if (c[6] != null) L.madeUnder.push({ hash: c[0], brief: B[c[6]][0] });
  }
  for (const b of B) L.briefs.push({ id: b[0], at: b[1], firstSeenIn: C[b[2]][0], blobs: b[3] });
  for (const d of D) { L.decisions.push({ key: d[0], title: d[1], path: d[2] }); L.heads.push({ decision: d[0], revision: V[d[3]][0] }); }
  for (const v of V) {
    L.revisions.push({ id: v[0], decision: D[v[1]][0], seq: v[2], text: v[3], at: v[4], introducedBy: C[v[5]][0] });
    if (v[6] != null) L.supersedes.push({ newer: v[0], older: V[v[6]][0] });
    for (const b of v[7]) L.includes.push({ brief: B[b][0], revision: v[0] });
  }
  for (const k of K) L.tracks.push({ id: k[0], name: k[1] });
  for (const t of T) {
    L.tasks.push({ id: t[0], title: t[1], status: t[2], phase: t[3], track: K[t[4]][0] });
    for (const d of t[5]) L.dependsOn.push({ task: t[0], dependsOn: T[d][0] });
    for (const e of t[6]) L.evidencedBy.push({ task: t[0], record: R[e][0] });
  }
  for (const r of R) { L.records.push({ path: r[0], kind: r[1], date: r[2] }); for (const c of r[3]) L.cites.push({ record: r[0], hash: C[c][0] }); }
  return L;
}

/** Number of statement runs that a fill makes, for a progress bar. */
function stepCount(indexes, steps, lists) {
  return indexes.length + steps.reduce((n, [k]) => n + Math.max(1, Math.ceil(lists[k].length / BATCH)), 0);
}
export function buildStepCount(lists) { return stepCount(BUILD_INDEXES, BUILD_STEPS, lists); }

/** Runs the index statements, then each write statement over its parameter list, a batch at a time. */
async function fillSteps(db, indexes, steps, lists, onProgress, yieldToPage) {
  const total = stepCount(indexes, steps, lists);
  let done = 0;
  for (const q of indexes) { run(db, q); onProgress(++done, total, 'indexes'); }
  for (const [key, q] of steps) {
    const parts = lists[key].length ? batches(lists[key]) : [];
    for (const part of parts) {
      run(db, q, { rows: part });
      onProgress(++done, total, key);
      await yieldToPage();
    }
    if (!parts.length) onProgress(++done, total, key);
  }
}

const nextTask = () => new Promise((r) => setTimeout(r, 0));

/**
 * Fills an empty in-memory store with the build graph. Yields to the page between batches so the
 * progress bar can paint. onProgress(done, total, label).
 */
export async function fillBuild(db, raw, onProgress = () => {}, yieldToPage = nextTask) {
  await fillSteps(db, BUILD_INDEXES, BUILD_STEPS, buildParameterLists(raw), onProgress, yieldToPage);
}

// ---- An outside repository's history -----------------------------------------------------------
// The statements repeat the shapes of tools/buildgraph/write-outside-graph.cypher, which wrote the stores in
// demo/outside/, in the same order. An outside data file (Export-OutsideData.ps1) does not carry two things its
// store holds: Commit.parents, Git's count of a commit's parents, and PARENT.index, a parent's place among them.
// It lists, for each commit, the parents the store holds, in index order. When the store holds the whole history
// every parent is held, so the count is the length of that list and the index is the place in it. When the store
// has a scope (meta.since), some parents lie before it and are not held, and neither value can be worked out:
// the page fills no copy of such a store.

// The first five indexes: commit, file, brief, decision, revision. An outside store has no track, task or record,
// and has one more index, on the paths the words name.
const OUTSIDE_INDEXES = [...BUILD_INDEXES.slice(0, 5), 'CREATE INDEX named_path IF NOT EXISTS FOR (n:NamedPath) ON (n.path)'];

const OUTSIDE_STEPS = [
  ['meta', "UNWIND $rows AS r CREATE (:BuildGraph {schema: r.schema, kind: r.kind, source: 'git', dataset: r.dataset, repository: r.repository, licence: r.licence, builtFrom: r.builtFrom, builtFromAt: r.builtFromAt, scope: r.scope, since: r.since, commitsInHistory: r.commitsInHistory, commitsHeld: r.commitsHeld, commitsInScope: r.commitsInScope, instructionFiles: r.instructionFiles, derived: r.derived})"],
  ['commits', 'UNWIND $rows AS r CREATE (:Commit {hash: r.hash, short: r.short, at: r.at, day: r.day, subject: r.subject, docsOnly: r.docsOnly, fileCount: r.fileCount, parents: r.parents, inScope: r.inScope})'],
  ['parents', 'UNWIND $rows AS r MATCH (c:Commit {hash: r.child}) MATCH (p:Commit {hash: r.parent}) CREATE (c)-[:PARENT {index: r.index}]->(p)'],
  ['files', 'UNWIND $rows AS r CREATE (:File {path: r.path, area: r.area, inTree: r.inTree})'],
  ['lastChanged', 'UNWIND $rows AS r MATCH (f:File {path: r.path}) MATCH (c:Commit {hash: r.hash}) CREATE (f)-[:LAST_CHANGED_BY]->(c)'],
  ['briefs', 'UNWIND $rows AS r MATCH (c:Commit {hash: r.firstSeenIn}) CREATE (:Brief {id: r.id, at: r.at, blobs: r.blobs})-[:FIRST_SEEN_IN]->(c)'],
  ['madeUnder', 'UNWIND $rows AS r MATCH (c:Commit {hash: r.hash}) MATCH (b:Brief {id: r.brief}) CREATE (c)-[:MADE_UNDER]->(b)'],
  ['decisions', 'UNWIND $rows AS r CREATE (:Decision {key: r.key, title: r.title, path: r.path, inTree: r.inTree})'],
  ['revisions', "UNWIND $rows AS r MATCH (c:Commit {hash: r.introducedBy}) CREATE (:Revision {id: r.id, decision: r.decision, seq: r.seq, text: r.text, at: r.at, basis: 'recorded in Git'})-[:INTRODUCED_BY]->(c)"],
  ['supersedes', 'UNWIND $rows AS r MATCH (n:Revision {id: r.newer}) MATCH (o:Revision {id: r.older}) CREATE (n)-[:SUPERSEDES]->(o)'],
  ['heads', 'UNWIND $rows AS r MATCH (d:Decision {key: r.decision}) MATCH (v:Revision {id: r.revision}) CREATE (d)-[:HEAD]->(v)'],
  ['includes', 'UNWIND $rows AS r MATCH (b:Brief {id: r.brief}) MATCH (v:Revision {id: r.revision}) CREATE (b)-[:INCLUDES]->(v)'],
  ['namedPaths', 'UNWIND $rows AS r CREATE (:NamedPath {path: r.path, inTree: r.inTree})'],
  ['names', 'UNWIND $rows AS r MATCH (v:Revision {id: r.revision}) MATCH (p:NamedPath {path: r.path}) CREATE (v)-[:NAMES {written: r.written}]->(p)'],
  ['isFile', 'UNWIND $rows AS r MATCH (p:NamedPath {path: r.path}) MATCH (f:File {path: r.path}) CREATE (p)-[:IS_FILE]->(f)'],
  ['leftIn', 'UNWIND $rows AS r MATCH (p:NamedPath {path: r.path}) MATCH (c:Commit {hash: r.hash}) CREATE (p)-[:LEFT_IN]->(c)'],
];

/**
 * True when an outside data file can rebuild its store exactly: the store holds the whole history (no scope, and
 * as many commits held as the history has), and at least one state of the instruction files, whose blobs name them.
 */
export function outsideIsWhole(raw) {
  const m = raw?.meta;
  return !!m && m.kind === 'outside' && m.since == null && m.commitsHeld === m.commitsInHistory
    && raw.commits.rows.length === m.commitsHeld && raw.briefs.rows.length > 0;
}

/** Turns a whole-history outside data file back into the parameter lists of the write statements. */
export function outsideParameterLists(raw) {
  if (!outsideIsWhole(raw)) throw new Error('This data file cannot rebuild an exact copy of its store: the store has a scope, and the file does not carry a commit\'s count of parents or a parent\'s index.');
  const m = raw.meta;
  const C = raw.commits.rows, F = raw.files.rows, B = raw.briefs.rows, D = raw.decisions.rows, V = raw.revisions.rows;
  // BuildGraph.instructionFiles is every path the importer looks for. meta.instructionFiles names only the files
  // that hold a rule; each brief's blobs name all of them, in the importer's order, as "path@blob".
  const pathsOf = (blobs) => blobs.map((x) => x.slice(0, x.lastIndexOf('@')));
  const instructionFiles = pathsOf(B[0][3]);
  for (const b of B) if (JSON.stringify(pathsOf(b[3])) !== JSON.stringify(instructionFiles)) throw new Error(`The states of the instruction files do not name the same files (${b[0]}).`);
  for (const f of m.instructionFiles) if (!instructionFiles.includes(f.path)) throw new Error(`No state of the instruction files names ${f.path}.`);
  const L = { meta: [{ schema: m.schema, kind: m.kind, dataset: m.name, repository: m.repository, licence: m.licence, builtFrom: m.builtFrom, builtFromAt: m.builtFromAt,
    scope: m.scope, since: m.since, commitsInHistory: m.commitsInHistory, commitsHeld: m.commitsHeld, commitsInScope: m.commitsInScope, instructionFiles, derived: m.derived }],
    commits: [], parents: [], files: [], lastChanged: [], briefs: [], madeUnder: [], decisions: [], revisions: [], supersedes: [], heads: [], includes: [],
    namedPaths: [], names: [], isFile: [], leftIn: [] };
  for (const f of F) {
    L.files.push({ path: f[0], area: raw.areas[f[1]], inTree: f[2] });
    if (f[3] != null) L.lastChanged.push({ path: f[0], hash: C[f[3]][0] });
  }
  for (const c of C) {
    L.commits.push({ hash: c[0], short: c[1], at: c[2], day: c[3], subject: c[4], docsOnly: c[5], fileCount: c[10], parents: c[7].length, inScope: c[11] });
    c[7].forEach((p, i) => L.parents.push({ child: c[0], parent: C[p][0], index: i + 1 }));
    if (c[6] != null) L.madeUnder.push({ hash: c[0], brief: B[c[6]][0] });
  }
  for (const b of B) L.briefs.push({ id: b[0], at: b[1], firstSeenIn: C[b[2]][0], blobs: b[3] });
  for (const d of D) {
    L.decisions.push({ key: d[0], title: d[1], path: d[2], inTree: d[4] });
    // A rule no longer in the file has no HEAD in the store; its head column then names its last revision.
    if (d[4]) L.heads.push({ decision: d[0], revision: V[d[3]][0] });
  }
  for (const v of V) {
    L.revisions.push({ id: v[0], decision: D[v[1]][0], seq: v[2], text: v[3], at: v[4], introducedBy: C[v[5]][0] });
    if (v[6] != null) L.supersedes.push({ newer: v[0], older: V[v[6]][0] });
    for (const b of v[7]) L.includes.push({ brief: B[b][0], revision: v[0] });
  }
  // The paths the words name: a path in the tree IS_FILE the File of the same path; one that is not LEFT_IN a commit.
  const P = raw.namedPaths?.rows ?? [];
  for (const p of P) {
    L.namedPaths.push({ path: p[0], inTree: p[1] });
    if (p[2] != null) L.isFile.push({ path: F[p[2]][0] });
    if (p[3] != null) L.leftIn.push({ path: p[0], hash: C[p[3]][0] });
  }
  for (const x of raw.names?.rows ?? []) L.names.push({ revision: V[x[0]][0], path: P[x[1]][0], written: x[2] });
  return L;
}

/** Fills an empty in-memory store with a whole-history outside graph. Throws for a store with a scope. */
export async function fillOutside(db, raw, onProgress = () => {}, yieldToPage = nextTask) {
  await fillSteps(db, OUTSIDE_INDEXES, OUTSIDE_STEPS, outsideParameterLists(raw), onProgress, yieldToPage);
}

// ---- The recorded loop -------------------------------------------------------------------------
// The loop store's labels and relationship types are a fixed list. A label or type in the data that
// is not in this list stops the load: the statement for it does not exist, and none is written.

const LOOP_LABELS = ['Artifact', 'Check', 'ConstellateSchema', 'Decision', 'Harness', 'Interaction', 'LedgerApproval',
  'LedgerProposal', 'Packet', 'Revision', 'SceneEvent', 'Session', 'Task', 'Workspace'];
const LOOP_TYPES = ['ANSWERS', 'APPROVES', 'CHECKED_AGAINST', 'DERIVED_FROM', 'HAS_DECISION', 'HAS_PROPOSAL', 'HAS_TASK', 'HEAD',
  'INCLUDES', 'MADE_BY', 'PRODUCED', 'PROPOSED_BY', 'PROPOSES', 'RECEIVED', 'RECORDS', 'RUN_ON', 'SUPERSEDES', 'SUPPORTED_BY',
  'WORKS_ON'];
// A temporary key ties relationships to the nodes they join; it is removed when the load ends.
const LOOP_NODE = Object.fromEntries(LOOP_LABELS.map((l) => [l, `UNWIND $rows AS r CREATE (n:${l}) SET n = r.properties, n.\`_loadKey\` = r.id`]));
const LOOP_REL = Object.fromEntries(LOOP_TYPES.map((t) => [t,
  `UNWIND $rows AS r MATCH (a {\`_loadKey\`: r.start}) MATCH (b {\`_loadKey\`: r.end}) CREATE (a)-[x:${t}]->(b) SET x = r.properties`]));

export function fillLoop(db, raw) {
  const byLabel = new Map();
  for (const [id, labels, properties] of raw.nodes.rows) {
    if (labels.length !== 1 || !LOOP_NODE[labels[0]]) throw new Error(`The loop data holds a label this page does not know: ${labels.join(':')}`);
    if (!byLabel.has(labels[0])) byLabel.set(labels[0], []);
    byLabel.get(labels[0]).push({ id, properties });
  }
  for (const [label, rows] of byLabel) run(db, LOOP_NODE[label], { rows });
  const byType = new Map();
  for (const [, type, start, end, properties] of raw.relationships.rows) {
    if (!LOOP_REL[type]) throw new Error(`The loop data holds a relationship type this page does not know: ${type}`);
    if (!byType.has(type)) byType.set(type, []);
    byType.get(type).push({ start, end, properties });
  }
  for (const [type, rows] of byType) run(db, LOOP_REL[type], { rows });
  run(db, 'MATCH (n) REMOVE n.`_loadKey`');
}

/** Counts the store by label and type, to compare with the data file's meta.counts. */
export function countStore(db) {
  const labels = run(db, 'MATCH (n) RETURN labels(n)[0] AS label, count(*) AS count ORDER BY label').rows;
  const types = run(db, 'MATCH ()-[r]->() RETURN type(r) AS type, count(*) AS count ORDER BY type').rows;
  const nodes = labels.reduce((s, r) => s + r.count, 0), relationships = types.reduce((s, r) => s + r.count, 0);
  return { labels, types, nodes, relationships, entries: nodes + relationships };
}

/** True when the store holds exactly the counts the data file's meta block states. */
export function countsMatch(counts, meta) {
  const a = meta.counts;
  if (counts.nodes !== a.nodes || counts.relationships !== a.relationships) return false;
  for (const r of counts.labels) if (a.nodesByLabel[r.label] !== r.count) return false;
  for (const r of counts.types) if (a.relationshipsByType[r.type] !== r.count) return false;
  return true;
}
