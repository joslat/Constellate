// The Cypher behind each view. Where a view is one of the committed query files, the panel shows that
// file's text exactly (from data/queries.json). Otherwise it shows a query written here in the same
// shape, with the picked value written in as a quoted literal, so that a judge can paste it as it is.
// These texts are for display and for the judge to run; the page fills its own store with parameters.

export const BUILD_STORE = 'demo/constellate-build.rl';
export const LOOP_STORE = 'demo/constellate-loop.rl';

/** A Cypher string literal. */
export function lit(value) {
  return "'" + String(value).replace(/\\/g, '\\\\').replace(/'/g, "\\'") + "'";
}

export function fromFile(queries, filePath, title, also = []) {
  const f = queries.files.find((x) => x.path === filePath);
  if (!f) return null;
  return { title, file: f.path, store: f.store, text: f.text, also };
}

export function overview() {
  return {
    title: 'What the sky draws: every decision and revision above the horizon, every commit and file below it.',
    store: BUILD_STORE,
    text: `// What the sky draws, counted.
MATCH (d:Decision) WITH count(d) AS decisions
MATCH (v:Revision) WITH decisions, count(v) AS revisions
MATCH (b:Brief) WITH decisions, revisions, count(b) AS briefs
MATCH (c:Commit) WITH decisions, revisions, briefs, count(c) AS commits,
     sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) AS docsOnlyCommits
MATCH (f:File)
RETURN decisions, revisions, briefs, commits, docsOnlyCommits, count(f) AS files;
`,
  };
}

export function revision(v) {
  const key = v.decision.key;
  if (v.isHead) {
    return {
      title: `The commits made under ${v.id}, the current words of ${key}.`,
      store: BUILD_STORE,
      text: `// Commits made under a brief that held ${v.id}, the current revision of ${key}.
MATCH (v:Revision {id: ${lit(v.id)}})-[:INTRODUCED_BY]->(i:Commit)
MATCH (v)<-[:INCLUDES]-(b:Brief)<-[:MADE_UNDER]-(c:Commit)
RETURN v.id AS revision, i.short AS introducedBy, left(v.at, 10) AS introducedOn,
       count(DISTINCT b) AS briefs, count(c) AS commitsMadeUnderIt, min(c.day) AS firstDay, max(c.day) AS lastDay;
`,
    };
  }
  return {
    title: `Work made under ${v.id}, a revision that was later replaced, and never changed under the current words.`,
    store: BUILD_STORE,
    text: `// Work made under ${v.id}, which was later replaced: files still in the tree that commits made
// under it changed, and that no commit made under the current revision of ${key} has changed.
// The shape of demo/build-queries/01b; code and test files are any file under src/, tests/ or fixture/ that is not .md.
MATCH (old:Revision {id: ${lit(v.id)}})
MATCH (:Decision {key: ${lit(key)}})-[:HEAD]->(current:Revision)
MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)-[:TOUCHED]->(f:File {inTree: true})
WHERE NOT EXISTS { (f)<-[:TOUCHED]-(:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(current) }
WITH collect(DISTINCT f.path) AS paths, collect(DISTINCT c.hash) AS commits
RETURN size(paths) AS filesInTree,
       size([p IN paths WHERE (p STARTS WITH 'src/' OR p STARTS WITH 'tests/' OR p STARTS WITH 'fixture/') AND NOT p ENDS WITH '.md']) AS codeAndTestFiles,
       size(commits) AS commitsThatChangedThem;
MATCH (:Revision {id: ${lit(v.id)}})<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)
RETURN count(c) AS commitsMadeUnderIt, min(c.day) AS firstDay, max(c.day) AS lastDay;
`,
  };
}

/** The third finding: commits made under a brief that held a revision, against all the others. */
export function shareUnder(v) {
  return {
    title: `Commits made under a brief that held ${v.id}, against every other commit: how many changed only documentation.`,
    store: BUILD_STORE,
    text: `// Commits made under a brief that held ${v.id}, against every other commit (made before
// the words were in the brief files, or under no brief). docsOnly is decided by path, as in query 04;
// a merge lists no files and is never documentation-only. This shows what was in the brief, not what was followed.
MATCH (v:Revision {id: ${lit(v.id)}})
MATCH (c:Commit)
WITH c, EXISTS { (c)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(v) } AS madeUnderIt
RETURN madeUnderIt, count(c) AS commits,
       sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) AS docsOnly,
       sum(CASE WHEN c.parents > 1 THEN 1 ELSE 0 END) AS merges,
       min(c.day) AS firstDay, max(c.day) AS lastDay
ORDER BY madeUnderIt;
`,
  };
}

export function commit(c) {
  return {
    title: `Commit ${c.short}: the brief it was made under, the revisions in force, and the files it changed.`,
    store: BUILD_STORE,
    text: `// Commit ${c.short}: the brief in its first parent's tree, and the revisions that brief held, newest first.
MATCH (c:Commit {hash: ${lit(c.hash)}})-[:MADE_UNDER]->(b:Brief)-[:INCLUDES]->(v:Revision)
RETURN c.short AS commit, c.subject AS subject, b.id AS brief, v.id AS revision, left(v.at, 10) AS revisionDate
ORDER BY v.at DESC, v.id;
// The files it changed, with Git's status letter.
MATCH (c:Commit {hash: ${lit(c.hash)}})-[t:TOUCHED]->(f:File)
RETURN t.status AS status, f.path AS path
ORDER BY path;
`,
  };
}

export function file(queries, f) {
  if (f.path === 'demo/constellate-loop.rl') {
    return fromFile(queries, 'demo/build-queries/02-file-back-to-its-rules.cypher', `The path from ${f.path} to the brief in force: query 02 as committed.`);
  }
  return {
    title: `The path from ${f.path} to the brief in force: query 02 with this path.`,
    store: BUILD_STORE,
    basedOn: 'demo/build-queries/02-file-back-to-its-rules.cypher',
    text: `// The path from a file to the brief in force: the file's latest commit, the brief in that commit's first parent
// tree (MADE_UNDER), how many revisions that brief holds, and its five newest revisions with the commit that first
// carried each one's words. Query 02, with this file's path.
MATCH (f:File {path: ${lit(f.path)}})<-[:TOUCHED]-(c:Commit)
WITH c ORDER BY c.at DESC LIMIT 1
MATCH (c)-[:MADE_UNDER]->(b:Brief)-[:INCLUDES]->(held:Revision)
WITH c, b, count(held) AS revisionsInBrief
MATCH (b)-[:INCLUDES]->(v:Revision)-[:INTRODUCED_BY]->(i:Commit)
RETURN c.short AS lastCommit, c.day AS madeOn, b.id AS brief, revisionsInBrief, v.id AS revision,
       left(v.at, 10) AS revisionDate, i.short AS introducedBy, left(v.text, 90) AS words
ORDER BY v.at DESC, v.id
LIMIT 5;
`,
  };
}

/** A node of the loop store and its relationships. */
export function loopNode(n) {
  const [prop, value] = n.props.id != null ? ['id', n.props.id] : n.props.key != null ? ['key', n.props.key] : ['path', n.props.path];
  return {
    title: `${n.label} ${value}: its properties and every relationship.`,
    store: LOOP_STORE,
    text: `// One ${n.label} of the recorded loop, and every relationship it has.
MATCH (n:${n.label} {${prop}: ${lit(value)}})
OPTIONAL MATCH (n)-[r]-(m)
RETURN properties(n) AS node, type(r) AS relationship, startNode(r) = n AS outgoing,
       labels(m)[0] AS other, coalesce(m.role, m.key, m.path, m.id) AS otherName
ORDER BY relationship, other;
`,
  };
}

export function commandLines(view) {
  const file = view.file ?? 'query.cypher';
  return {
    bash: `relate query -d ${view.store} --read-only --markdown < ${file}`,
    powershell: `Get-Content -Raw ${file} | relate query -d ${view.store} --read-only --markdown`,
  };
}
