// The explorer's data model. Pure functions over the data files, with no DOM, so that Node can check
// every number the page shows against Relate's own answer to the same question.

/** The bands below the horizon, top to bottom. A commit sits in the first band it touched. */
export const BANDS = [
  { id: 'src', label: 'src', note: 'product code' },
  { id: 'tests', label: 'tests', note: 'test projects' },
  { id: 'fixture', label: 'fixture', note: 'the demo fixture' },
  { id: 'demo', label: 'demo', note: 'stores, replay, queries' },
  { id: 'tools', label: 'tools', note: 'scripts' },
  { id: 'other', label: 'other', note: 'lab, .github, .mind, root files' },
  { id: 'docs', label: 'docs', note: 'docs/ and root .md' },
];
const BAND_INDEX = Object.fromEntries(BANDS.map((b, i) => [b.id, i]));

/** The band of one path. docs/ and a *.md file at the root are documentation, as docsOnly decides it. */
export function bandOf(path) {
  if (path.startsWith('docs/') || (!path.includes('/') && path.toLowerCase().endsWith('.md'))) return BAND_INDEX.docs;
  const top = path.split('/')[0];
  return top in BAND_INDEX && top !== 'other' && top !== 'docs' ? BAND_INDEX[top] : BAND_INDEX.other;
}

/** Code and test files, as query 01 counts them: under src/, tests/ or fixture/, and not .md. */
export function isCodeOrTest(path) {
  return (path.startsWith('src/') || path.startsWith('tests/') || path.startsWith('fixture/')) && !path.endsWith('.md');
}

export function decodeBuild(raw) {
  const t = (s) => Date.parse(s);
  const files = raw.files.rows.map(([path, area, inTree], i) => ({
    i, kind: 'file', path, area: raw.areas[area], inTree, band: bandOf(path), touches: [], last: null }));
  const briefs = raw.briefs.rows.map(([id, at, firstSeenIn, blobs], i) => ({
    i, kind: 'brief', id, at, t: t(at), firstSeenIn, blobs, revisions: [], commits: [] }));
  const commits = raw.commits.rows.map(([hash, short, at, day, subject, docsOnly, brief, parents, fileIdx, status], i) => ({
    i, kind: 'commit', hash, short, at, t: t(at), day, subject, docsOnly, brief: brief == null ? null : briefs[brief],
    parents, merge: parents.length > 1, files: fileIdx.map((f, k) => ({ file: files[f], status: status[k] })), band: -1 }));
  for (const c of commits) {
    c.parents = c.parents.map((p) => commits[p]);
    c.band = c.files.length ? Math.min(...c.files.map((x) => x.file.band)) : -1;
    if (c.brief) c.brief.commits.push(c);
    for (const { file } of c.files) file.touches.push(c);
  }
  for (const b of briefs) b.firstSeenIn = commits[b.firstSeenIn];
  for (const f of files) {
    // Latest commit that touched the file: the one with the latest committer date (ties: the later row).
    f.touches.sort((a, b) => a.t - b.t || a.i - b.i);
    f.last = f.touches[f.touches.length - 1] ?? null;
  }
  const decisions = raw.decisions.rows.map(([key, title, path, head], i) => ({ i, kind: 'decision', key, title, path, head, revisions: [] }));
  const revisions = raw.revisions.rows.map(([id, decision, seq, text, at, introducedBy, supersedes, inBriefs], i) => ({
    i, kind: 'revision', id, decision: decisions[decision], seq, text, at, t: t(at), introducedBy: commits[introducedBy],
    supersedes, supersededBy: null, briefs: inBriefs.map((b) => briefs[b]), isHead: false }));
  for (const v of revisions) {
    v.decision.revisions.push(v);
    if (v.supersedes != null) { v.supersedes = revisions[v.supersedes]; v.supersedes.supersededBy = v; }
    for (const b of v.briefs) b.revisions.push(v);
  }
  for (const d of decisions) { d.head = revisions[d.head]; d.head.isHead = true; d.revisions.sort((a, b) => a.seq - b.seq); }
  const records = raw.records.rows.map(([path, kind, date, cites]) => ({ path, kind, date, cites: cites.map((c) => commits[c]) }));
  const days = [...new Set(commits.map((c) => c.day))].sort();
  return { meta: raw.meta, areas: raw.areas, commits, files, briefs, decisions, revisions, records, days,
    tracks: raw.tracks.rows, tasks: raw.tasks.rows, t0: Math.min(...commits.map((c) => c.t)), t1: Math.max(...commits.map((c) => c.t)) };
}

/** Commits made under a brief that held this revision. */
export function commitsUnder(revision) {
  const set = new Set(revision.briefs);
  return revision.briefs.length ? [].concat(...[...set].map((b) => b.commits)).sort((a, b) => a.t - b.t || a.i - b.i) : [];
}

/**
 * Work made under a replaced revision: files still in the tree that commits made under it changed,
 * and that no commit made under the decision's current revision changed. The shape of query 01.
 * Returns null for a revision that is the current one.
 */
export function staleWork(revision) {
  if (revision.isHead) return null;
  const current = revision.decision.head;
  const touchedUnderCurrent = new Set();
  for (const c of commitsUnder(current)) for (const { file } of c.files) touchedUnderCurrent.add(file);
  const files = new Set(), changers = new Set(), codeChangers = new Set();
  for (const c of commitsUnder(revision)) {
    for (const { file } of c.files) {
      if (!file.inTree || touchedUnderCurrent.has(file)) continue;
      files.add(file); changers.add(c);
      if (isCodeOrTest(file.path)) codeChangers.add(c);
    }
  }
  const list = [...files].sort((a, b) => (a.path < b.path ? -1 : a.path > b.path ? 1 : 0));
  const code = list.filter((f) => isCodeOrTest(f.path));
  const days = [...changers].map((c) => c.day).sort();
  return {
    current, files: list, code,
    md: list.filter((f) => f.path.endsWith('.md')),
    datedReviews: list.filter((f) => f.path.startsWith('docs/reviews/20')),
    copilotInName: code.filter((f) => f.path.split('/').pop().toLowerCase().includes('copilot')),
    commits: [...changers].sort((a, b) => a.t - b.t), codeCommits: [...codeChangers],
    firstDay: days[0] ?? null, lastDay: days[days.length - 1] ?? null,
  };
}

/** Per day: commits, documentation-only commits and merges, as query 04 counts them. */
export function docsShare(model) {
  const byDay = new Map(model.days.map((d) => [d, { day: d, commits: 0, docsOnly: 0, merges: 0 }]));
  for (const c of model.commits) {
    const r = byDay.get(c.day);
    r.commits++; if (c.docsOnly) r.docsOnly++; if (c.parents.length > 1) r.merges++;
  }
  const days = [...byDay.values()];
  const total = { commits: model.commits.length, docsOnly: days.reduce((s, d) => s + d.docsOnly, 0), merges: days.reduce((s, d) => s + d.merges, 0) };
  return { days, total };
}

/**
 * Commits made under a brief that held this revision, against every other commit (made before the words
 * were in the briefs, or under no brief at all): count, documentation-only, merges and day range of each.
 */
export function shareUnder(model, revision) {
  const under = new Set(commitsUnder(revision));
  const sum = (list) => {
    const days = list.map((c) => c.day).sort();
    return { commits: list.length, docsOnly: list.filter((c) => c.docsOnly).length, merges: list.filter((c) => c.parents.length > 1).length,
      firstDay: days[0] ?? null, lastDay: days[days.length - 1] ?? null };
  };
  return { under: sum([...under]), other: sum(model.commits.filter((c) => !under.has(c))) };
}

/** Revisions in force for a commit: those in the brief it was made under, newest first (query 02's order). */
export function revisionsInForce(commit) {
  if (!commit.brief) return [];
  return [...commit.brief.revisions].sort((a, b) => (a.at < b.at ? 1 : a.at > b.at ? -1 : a.id < b.id ? -1 : a.id > b.id ? 1 : 0));
}

export function findDecision(model, key) { return model.decisions.find((d) => d.key === key) ?? null; }

// ---- The recorded loop -------------------------------------------------------------------------

export function decodeLoop(raw) {
  const nodes = new Map();
  for (const [id, labels, props] of raw.nodes.rows) nodes.set(id, { id, label: labels[0], labels, props, out: [], in: [] });
  const rels = raw.relationships.rows.map(([id, type, start, end, props]) => {
    const r = { id, type, start: nodes.get(start), end: nodes.get(end), props };
    r.start.out.push(r); r.end.in.push(r); return r;
  });
  const all = [...nodes.values()];
  const of = (label) => all.filter((n) => n.label === label);
  const outs = (n, type) => n.out.filter((r) => r.type === type).map((r) => r.end);
  const ins = (n, type) => n.in.filter((r) => r.type === type).map((r) => r.start);

  const sessions = of('Session').sort((a, b) => (a.props.started < b.props.started ? -1 : 1));
  const decisions = of('Decision');
  for (const d of decisions) {
    const head = outs(d, 'HEAD')[0] ?? null;
    const chain = [];
    for (let v = head; v; v = outs(v, 'SUPERSEDES')[0]) chain.unshift(v);
    d.head = head; d.revisions = chain;
    for (const v of chain) v.decision = d;
  }
  // What each session received: packet, the revisions in it, and the delivery's properties.
  for (const s of sessions) {
    s.received = s.out.filter((r) => r.type === 'RECEIVED').map((r) => ({ packet: r.end, delivery: r.props, revisions: outs(r.end, 'INCLUDES') }));
    s.produced = outs(s, 'PRODUCED');
    for (const a of s.produced) { a.session = s; a.checks = ins(a, 'CHECKED_AGAINST'); }
  }
  // Holders of a replaced revision who received nothing newer: the shape of demo/queries/01-stale-work.cypher.
  const stale = [];
  for (const d of decisions) {
    for (const old of d.revisions.filter((v) => v !== d.head)) {
      for (const s of sessions) {
        const got = (v) => s.received.some((x) => x.revisions.includes(v));
        if (got(old) && !got(d.head)) stale.push({ session: s, decision: d, replaced: old });
      }
    }
  }
  // The white path: passing check, artifact, session, packet, revision, your words (demo/queries/02).
  const paths = [];
  for (const check of of('Check').filter((c) => c.props.passed === true)) {
    for (const artifact of outs(check, 'CHECKED_AGAINST')) {
      for (const session of ins(artifact, 'PRODUCED')) {
        for (const x of session.received) {
          for (const revision of x.revisions) {
            for (const words of outs(revision, 'DERIVED_FROM')) paths.push({ check, artifact, session, packet: x.packet, revision, words });
          }
        }
      }
    }
  }
  return { meta: raw.meta, nodes, rels, all, of, outs, ins, sessions, decisions, stale, paths };
}
