// The constellation: wiring for the page. Every number shown is computed here from the data files.
import { decodeBuild, decodeLoop, staleWork, docsShare, commitsUnder, revisionsInForce, findDecision, shareUnder } from './model.js';
import * as Q from './cypher.js';
import { createSky } from './sky.js';
import { createLoopView } from './loopview.js';
import { WASM_PACKAGE, WASM_VERSION, loadEngine, fillLoop, fillBuild, countStore, countsMatch } from './live.js';

const REPO = 'https://github.com/joslat/Constellate';
const nf = new Intl.NumberFormat('en-GB');
const n = (x) => nf.format(x);
const pct = (a, b) => Math.round((100 * a) / b);
const MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
const longDay = (iso) => { const [y, m, d] = iso.slice(0, 10).split('-').map(Number); return `${d} ${MONTHS[m - 1]} ${y}`; };
const shortDay = (iso) => { const [, m, d] = iso.slice(0, 10).split('-').map(Number); return `${d} ${MONTHS[m - 1].slice(0, 3)}`; };
const plural = (k, one, many) => `${n(k)} ${k === 1 ? one : many}`;
/** "on 5 Dec" for one day, "from 5 Dec to 7 Dec" for two; fmt formats one end. */
const span = (a, b, fmt = shortDay) => (a === b ? `on ${fmt(a)}` : `from ${fmt(a)} to ${fmt(b)}`);
const motionQuery = window.matchMedia('(prefers-reduced-motion: reduce)');
let paused = false;                       // the page's own Pause button
let reducedMotion = motionQuery.matches;
const still = () => reducedMotion || paused;
let festive = false;
const $ = (s) => document.querySelector(s);
/** Replaces a box's children, skipping the null, false and 0 that optional parts leave behind. */
const fill = (box, parts) => box.replaceChildren(...[parts].flat(Infinity).filter((x) => x != null && x !== false && x !== 0 && x !== ''));

/** Creates an element. Text is always set as text, never parsed as HTML. */
function h(tag, attrs = {}, ...children) {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs || {})) {
    if (v == null || v === false) continue;
    if (k === 'class') el.className = v;
    else if (k.startsWith('on')) el.addEventListener(k.slice(2), v);
    else el.setAttribute(k, v === true ? '' : v);
  }
  for (const c of children.flat(Infinity)) if (c != null && c !== false) el.append(c instanceof Node ? c : String(c));
  return el;
}
const facts = (pairs) => h('dl', { class: 'facts' }, pairs.filter(Boolean).flatMap(([k, v]) => [h('dt', {}, k), h('dd', {}, v)]));
const link = (href, text) => h('a', { href, rel: 'noopener' }, text);

const state = { view: 'build', selected: null, finding: null, loopMode: 'path', loopSelected: null };
let B, LP, QF, RAW, sky, loopView, share, findings;

async function main() {
  const get = (p) => fetch(p).then((r) => { if (!r.ok) throw new Error(`${p}: HTTP ${r.status}`); return r.json(); });
  let raw;
  try { raw = await Promise.all([get('data/build.json'), get('data/loop.json'), get('data/queries.json')]); }
  catch (e) { $('#status').textContent = `The data files could not be loaded: ${e.message}`; return; }
  RAW = { build: raw[0], loop: raw[1] };
  [B, LP, QF] = [decodeBuild(raw[0]), decodeLoop(raw[1]), raw[2]];
  B.citedBy = new Map();
  for (const r of B.records) for (const c of r.cites) { if (!B.citedBy.has(c)) B.citedBy.set(c, []); B.citedBy.get(c).push(r); }
  share = docsShare(B);
  findings = computeFindings();
  $('#status').hidden = true;
  document.body.classList.add('ready');

  fillFacts();
  fillFindings();
  fillSearch();
  fillRules();
  fillLoopSide();

  // With motion on, the sky first paints itself from the first day to the last, and then opens on the finding.
  const openOnFinding = () => { if (findings.stale && !state.selected && !state.finding) pickBuild(findings.first, 'harness'); };
  sky = createSky($('#sky'), B, { onPick: (o, via) => pickBuild(o, null, via), onHover: tip, onIntroDone: openOnFinding, reducedMotion: still });
  loopView = createLoopView($('#loopsky'), LP, { onPick: (o, via) => pickLoop(o, via), onHover: tip, reducedMotion: still });
  // On a small screen the list of rules is the easiest way to pick, so it starts open.
  if (window.matchMedia('(max-width: 640px)').matches) $('#rules').open = true;
  fillLoopNodes();
  setupLive();
  const motionButton = $('#motion');
  const showMotion = () => {
    motionButton.hidden = reducedMotion;                     // nothing moves, so there is nothing to pause
    motionButton.textContent = paused ? 'Play motion' : 'Pause motion';
    motionButton.setAttribute('aria-pressed', String(paused));
    sky.motionChanged(); loopView.motionChanged();
  };
  motionButton.addEventListener('click', () => { paused = !paused; showMotion(); });
  // A second colour theme for the constellation, Green tree. Night sky is the default; the note says what the colours are.
  const festiveButton = $('#festive');
  const setTheme = (green) => {
    festive = green;
    festiveButton.setAttribute('aria-pressed', String(green));
    $('#theme-night').setAttribute('aria-pressed', String(!green));
    $('#festive-note').hidden = !green;
    sky.setFestive(green);
    announce(green ? $('#festive-note').textContent : 'Night sky theme.');
  };
  festiveButton.addEventListener('click', () => setTheme(true));
  $('#theme-night').addEventListener('click', () => setTheme(false));
  motionQuery.addEventListener('change', (e) => { reducedMotion = e.matches; showMotion(); });
  showMotion();

  // The first paint already shows a finding: the Copilot-first rule, and the work made under it.
  if (findings.stale && still()) { state.selected = findings.first; state.finding = 'harness'; }

  document.querySelectorAll('.switch button').forEach((b) => b.addEventListener('click', () => setView(b.dataset.view, true)));
  window.addEventListener('hashchange', () => setView(location.hash === '#loop' ? 'loop' : 'build', false));
  setView(location.hash === '#loop' ? 'loop' : 'build', false);
}

// ---- Facts and findings --------------------------------------------------------------------------

function computeFindings() {
  const harness = findDecision(B, 'agents.loop.first-harness');
  const first = harness?.revisions[0];
  const stale = first && !first.isHead ? staleWork(first) : null;
  // The third finding: the lean-delivery paragraph that entered AGENTS.md on 29 November.
  const lean = findDecision(B, 'agents.delivery.2026-11-29-lean');
  const leanRev = lean?.revisions[0] ?? null;
  const leanShare = leanRev ? shareUnder(B, leanRev) : null;
  return { harness, first, stale, lean, leanRev, leanShare };
}

function fillFacts() {
  const m = B.meta, c = m.counts, l = LP.meta.counts;
  const short = m.builtFrom.slice(0, 7);
  const days = B.days.length;
  $('#build-lede').replaceChildren(
    `Every point below the horizon is one of the ${n(B.commits.length)} commits in this repository's history, made on ${plural(days, 'day', 'days')} ${span(B.days[0], B.days[days - 1]).replace(/^from /, 'between ').replace(' to ', ' and ')}. Above it are the ${n(B.decisions.length)} rules in the brief files, with each change of their words. Pick a rule to see what was made while its words were in the briefs; pick a commit or a file to follow it back to the rules in force.`);
  $('#build-store').replaceChildren(
    'Store ', h('code', {}, m.store), ', built from commit ', link(`${REPO}/commit/${m.builtFrom}`, short), ': ',
    `${n(c.nodes)} nodes and ${n(c.relationships)} relationships, ${n(c.entries)} entries. Constellate is built for a task or a week of work; it performs well up to about 20,000 entries in one store.`);
  const sessions = LP.sessions;
  const checks = LP.of('Check').sort((a, b) => (a.props.at < b.props.at ? -1 : 1));
  const runStart = sessions[0]?.props.started, runEnd = checks[checks.length - 1]?.props.at;
  const drawnLabels = new Set(['Session', 'Revision', 'Interaction', 'Artifact', 'Check']);
  const notDrawn = LP.all.filter((x) => !drawnLabels.has(x.label) && x.label !== 'Decision');
  const scene = notDrawn.filter((x) => x.label === 'SceneEvent').length;
  const others = [...new Set(notDrawn.filter((x) => x.label !== 'SceneEvent').map((x) => x.label))].sort();
  $('#loop-lede').replaceChildren(
    `The public recording of one live Claude Code run on ${longDay(runStart)}, ${runStart.slice(11, 16)} to ${runEnd.slice(11, 16)} UTC: ${plural(sessions.length, 'session', 'sessions')} on one task. One agent wrote the importer from a rule nobody had stated, and its check failed; another proposed a rule; the owner approved the sentence; a fresh session received it from the tool and fixed the file.`);
  $('#loop-store').replaceChildren(
    'Store ', h('code', {}, LP.meta.store), `: ${n(l.nodes)} nodes and ${n(l.relationships)} relationships, ${n(l.entries)} entries. The sentence was proposed by an agent and approved by the owner, and is kept word for word. Not drawn here: ${plural(scene, 'scene event', 'scene events')} and ${plural(notDrawn.length - scene, 'bookkeeping node', 'bookkeeping nodes')} (${others.join(', ')}); they are in the store and in the live query box below. The same run in a read-only preview of the product: `,
    link('../memory-navigator.html', 'Memory Navigator'), '.');
  $('#live-build-count').textContent = n(c.entries);
  $('#live-loop-count').textContent = n(l.entries);
}

function findingButton(id, title, number, onClick) {
  return h('button', { type: 'button', class: 'finding', 'data-finding': id, 'aria-pressed': 'false', onclick: onClick },
    h('span', { class: 'f-title' }, title), h('span', { class: 'f-number' }, number));
}

function fillFindings() {
  const box = $('#findings');
  const f = findings;
  if (f.stale) {
    box.append(findingButton('harness', 'What was built under the Copilot-first rule and never touched since',
      `${plural(f.stale.code.length, 'code or test file', 'code and test files')}, ${plural(f.stale.files.length, 'file', 'files')} in all`,
      () => toggleFinding('harness', () => pickBuild(f.first, 'harness'))));
  }
  const t = share.total, p = pct(t.docsOnly, t.commits);
  box.append(findingButton('docs', t.docsOnly * 2 > t.commits ? 'More than half of all commits changed only documentation' : `${p}% of all commits changed only documentation`,
    `${n(t.docsOnly)} of ${plural(t.commits, 'commit', 'commits')} (${p}%)`,
    () => toggleFinding('docs', () => { state.selected = null; state.finding = 'docs'; refreshBuild(); })));
  if (f.leanShare && f.leanShare.under.commits && f.leanShare.other.commits) {
    const { under: u, other: o } = f.leanShare;
    box.append(findingButton('lean', 'A rule in the brief is not a rule followed',
      `Lean delivery entered the brief on ${shortDay(f.leanRev.at)}: ${pct(u.docsOnly, u.commits)}% of the ${plural(u.commits, 'commit', 'commits')} made under it changed only documentation, ${pct(o.docsOnly, o.commits)}% of the ${n(o.commits)} before`,
      () => toggleFinding('lean', () => pickBuild(f.leanRev, 'lean'))));
  }
}

function toggleFinding(id, apply) {
  if (state.finding === id) { state.finding = null; state.selected = null; refreshBuild(); return; }
  apply();
}

// ---- Build view ----------------------------------------------------------------------------------

/** On a narrow screen the panel sits below the drawing: after a tap on a mark, bring it into view. */
const stacked = window.matchMedia('(max-width: 980px)');
function reveal(via) {
  if (via === 'pointer' && stacked.matches) $('#inspector').scrollIntoView({ behavior: still() ? 'auto' : 'smooth', block: 'nearest' });
}
/** One short line for a screen reader, in place of reading the whole panel after every step. */
function announce(text) { $('#sr-status').textContent = text; }

function pickBuild(obj, finding = null, via = null) {
  if (obj && obj.kind === 'brief') obj = obj.firstSeenIn;   // a brief on the horizon picks the commit that first carried it
  state.selected = obj || null;
  state.finding = finding;
  refreshBuild();
  if (obj) reveal(via);
}

function buildSummary() {
  const s = state.selected;
  if (!s) return state.finding === 'docs' ? 'Showing the share of commits that changed only documentation, day by day.' : 'Nothing picked. The whole build is on screen.';
  if (s.kind === 'revision') return `${s.decision.key} revision ${s.seq}, ${s.isHead ? 'current' : 'replaced'} words. ${plural(commitsUnder(s).length, 'commit', 'commits')} made under it.`;
  if (s.kind === 'commit') return `Commit ${s.short}, ${shortDay(s.at)}, ${s.files.length ? plural(s.files.length, 'file', 'files') : 'no files of its own'}${s.docsOnly ? ', documentation only' : ''}.`;
  if (s.kind === 'file') return `File ${s.path}, changed by ${plural(s.touches.length, 'commit', 'commits')}.`;
  return '';
}

function refreshBuild() {
  sky.setState({ selected: state.selected, mode: state.finding === 'docs' ? 'docs' : null });
  document.querySelectorAll('#findings .finding').forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.finding === state.finding)));
  document.querySelectorAll('#rules-list button').forEach((b) => b.setAttribute('aria-current', String(b.dataset.rev === state.selected?.id)));
  if (state.view !== 'build') return;   // the panel beside the sky belongs to the view on screen
  announce(buildSummary());
  renderBuildInspector();
  renderCypher(buildCypher());
}

function buildCypher() {
  const s = state.selected;
  if (state.finding === 'docs') return Q.fromFile(QF, 'demo/build-queries/04-commits-that-touched-no-code.cypher', 'Per day: commits, documentation-only commits and merges.');
  if (state.finding === 'lean' && s === findings.leanRev) return Q.shareUnder(s);
  if (state.finding === 'harness' && s === findings.first) {
    return Q.fromFile(QF, 'demo/build-queries/01b-work-under-a-replaced-rule-totals.cypher', 'The totals behind the first finding: files made under the Copilot-first revision and never changed under the current one.',
      ['demo/build-queries/01-work-under-a-replaced-rule.cypher']);
  }
  if (!s) return Q.overview();
  if (s.kind === 'revision') return Q.revision(s);
  if (s.kind === 'commit') return Q.commit(s);
  if (s.kind === 'file') return Q.file(QF, s);
  return Q.overview();
}

const pickButton = (obj, text) => h('button', { type: 'button', class: 'linkish', onclick: () => pickBuild(obj) }, text);

function renderBuildInspector() {
  const box = $('#inspector');
  const s = state.selected;
  let body;
  if (state.finding === 'docs') body = inspectDocs();
  else if (state.finding === 'lean' && s === findings.leanRev) body = inspectLean(s);
  else if (!s) body = inspectOverview();
  else if (s.kind === 'revision') body = inspectRevision(s);
  else if (s.kind === 'commit') body = inspectCommit(s);
  else if (s.kind === 'file') body = inspectFile(s);
  fill(box, body);
}

function inspectOverview() {
  const multi = B.decisions.filter((d) => d.revisions.length > 1).length;
  const merges = B.commits.filter((c) => c.band < 0).length;
  return [
    h('p', { class: 'kind' }, 'On screen'),
    h('h2', {}, 'The whole build'),
    h('p', {}, `${plural(B.decisions.length, 'rule', 'rules')} in three brief files, ${plural(B.revisions.length, 'revision', 'revisions')} of their words (${plural(multi, 'rule', 'rules')} changed at least once), ${plural(B.briefs.length, 'state', 'states')} of the briefs on the horizon, ${plural(B.commits.length, 'commit', 'commits')} and ${plural(B.files.length, 'file', 'files')}.`),
    h('ul', { class: 'readme' },
      h('li', {}, 'Above the horizon are the rules in the three brief files, as committed: one row per rule, one star per revision, at the time it entered the tree. A bigger star had more commits made while it was in the briefs. A hollow, struck star was replaced; a line runs to the words that replaced it.'),
      h('li', {}, 'The horizon carries the brief states: each small diamond is a new state of AGENTS.md, docs/execution-rules.md and docs/build-authority.md together.'),
      h('li', {}, `Below is what was made. A commit sits in the first band it touched, from the top, so the docs band holds exactly the commits that changed only documentation (hollow rings). Commits with no files of their own, ${n(merges)} of them, sit on the thin line under the horizon. Grey dust is the files, each at its last change.`),
      h('li', {}, 'Pick a star, and faint lines fan out to the commits made while its words were in the briefs. Amber means it needs your eye: work made under words that have since been replaced, and not touched since. White is the path you asked for.')),
  ];
}

function inspectLean(v) {
  const { under: u, other: o } = findings.leanShare;
  const share = (a) => `${pct(a.docsOnly, a.commits)}%`;
  const noMerge = (a) => `${pct(a.docsOnly, a.commits - a.merges)}%`;
  const row = (name, a) => h('tr', {}, h('td', {}, name), h('td', {}, n(a.commits)), h('td', {}, n(a.docsOnly)), h('td', {}, share(a)), h('td', {}, noMerge(a)));
  return [
    h('p', { class: 'kind' }, 'Finding'),
    h('h2', {}, 'A rule in the brief is not a rule followed'),
    h('p', {}, ['On ', longDay(v.at), ', commit ', pickButton(v.introducedBy, v.introducedBy.short), ` added a paragraph to ${v.decision.path} that asks for pragmatic, lean delivery: the smallest adequate implementation and evidence. `,
      `${plural(u.commits, 'commit was', 'commits were')} made while it was in the briefs, ${span(u.firstDay, u.lastDay)}; ${n(u.docsOnly)} of them (${share(u)}) changed only documentation. `,
      `Of the ${plural(o.commits, 'commit', 'commits')} made before it was in the briefs, ${span(o.firstDay, o.lastDay)}, ${n(o.docsOnly)} (${share(o)}) did.`]),
    h('table', { class: 'days' },
      h('thead', {}, h('tr', {}, h('th', { scope: 'col' }, ''), h('th', { scope: 'col' }, 'Commits'), h('th', { scope: 'col' }, 'Docs only'), h('th', { scope: 'col' }, 'Share'), h('th', { scope: 'col' }, 'Without merges'))),
      h('tbody', {}, row('Before', o), row('Under it', u))),
    h('p', { class: 'muted' }, `Merges list no files and never count as documentation-only: ${plural(o.merges, 'merge', 'merges')} before, ${n(u.merges)} under it, so the last column leaves them out. Documentation-only is decided by path, as in query 04.`),
    h('p', {}, 'The graph shows what was in the brief files when the work was done. It does not show whether an agent read these words or followed them, and a share of documentation-only commits does not measure lean delivery.'),
    h('details', { class: 'words' }, h('summary', {}, `The words, as committed (${v.id})`), h('pre', {}, v.text)),
  ];
}

function inspectRevision(v) {
  const d = v.decision, under = commitsUnder(v), stale = staleWork(v);
  const twins = B.revisions.filter((x) => x !== v && x.introducedBy === v.introducedBy);
  const briefIds = v.briefs.map((b) => b.id).sort();
  const out = [
    h('p', { class: 'kind' }, v.isHead ? 'Rule revision · current' : 'Rule revision · replaced'),
    h('h2', {}, h('code', {}, `${d.key} #${v.seq}`)),
    h('p', { class: 'muted' }, `${d.title}, in ${d.path}`),
    facts([
      ['Entered the tree', [`${longDay(v.at)}, by `, pickButton(v.introducedBy, v.introducedBy.short)]],
      ['State', v.isHead ? `Current: these are the words at ${B.meta.builtFrom.slice(0, 7)}`
        : ['Replaced on ', longDay(v.supersededBy.at), ' by ', h('button', { type: 'button', class: 'linkish', onclick: () => pickBuild(v.supersededBy) }, `#${v.supersededBy.seq}`)]],
      ['Briefs that held it', `${n(v.briefs.length)}${briefIds.length ? ` (${span(briefIds[0], briefIds[briefIds.length - 1], (x) => x).replace(/^on /, '').replace(/^from /, '')})` : ''}`],
      ['Commits made under it', under.length ? `${n(under.length)}, ${span(under[0].day, under[under.length - 1].day)}` : 'none'],
      twins.length && ['Same commit also brought', h('ul', { class: 'twins' }, twins.slice(0, 6).map((t) => h('li', {}, h('button', { type: 'button', class: 'linkish', onclick: () => pickBuild(t) }, t.id))),
        twins.length > 6 ? h('li', { class: 'muted' }, `and ${n(twins.length - 6)} more`) : null)],
    ]),
  ];
  if (stale) {
    const list = stale.code;
    out.push(h('div', { class: 'stale' },
      h('p', {}, h('strong', {}, `${plural(stale.files.length, 'file', 'files')}, ${n(stale.code.length)} of them ${stale.code.length === 1 ? 'a code or test file' : 'code and test files'}`),
        `, ${stale.files.length === 1 ? 'was' : 'were'} changed under these words, ${stale.files.length === 1 ? 'is' : 'are'} still in the tree, and ${stale.files.length === 1 ? 'was' : 'were'} never changed under the current words (#${stale.current.seq}).`),
      h('p', { class: 'muted' }, `Code and test files are any file under src/, tests/ or fixture/ that is not .md; ${n(stale.copilotInName.length)} of them ${stale.copilotInName.length === 1 ? 'has' : 'have'} “copilot” in the name. The rest: ${plural(stale.md.length, '.md file', '.md files')} (${plural(stale.datedReviews.length, 'dated review record', 'dated review records')}) and ${plural(stale.files.length - stale.code.length - stale.md.length, 'other', 'others')}. ${plural(stale.commits.length, 'commit', 'commits')} changed them, ${n(stale.codeCommits.length)} of those code or tests${stale.firstDay ? `, ${span(stale.firstDay, stale.lastDay)}` : ''}.`),
      list.length ? h('details', {}, h('summary', {}, list.length === 1 ? 'The code or test file' : `The ${n(list.length)} code and test files`),
        h('ul', { class: 'paths' }, list.map((f) => h('li', {}, pickButton(f, f.path))))) : null));
  }
  out.push(h('details', { class: 'words', open: true }, h('summary', {}, 'The words, as committed'), h('pre', {}, v.text)));
  return out;
}

function inspectCommit(c) {
  const inForce = revisionsInForce(c);
  const cited = B.citedBy.get(c) || [];
  const shown = c.files.slice(0, 120);
  return [
    h('p', { class: 'kind' }, c.merge ? 'Commit · merge' : c.docsOnly ? 'Commit · documentation only' : 'Commit'),
    h('h2', {}, h('code', {}, c.short), ' ', c.subject),
    facts([
      ['Committed', `${c.at.replace('T', ' ').replace('Z', ' UTC')} (committer's day ${c.day})`],
      ['Made under', c.brief ? [`${c.brief.id}, which held ${plural(c.brief.revisions.length, 'revision', 'revisions')}`] : 'no brief: the first commit has no parent'],
      ['Changed', c.files.length ? plural(c.files.length, 'file', 'files') : 'no files of its own'],
      cited.length && ['Cited by', plural(cited.length, 'record', 'records')],
      ['On GitHub', link(`${REPO}/commit/${c.hash}`, `commit ${c.short}`)],
    ]),
    inForce.length ? h('div', {}, h('h3', {}, 'Newest revisions in force'),
      h('ul', { class: 'paths' }, inForce.slice(0, 5).map((v) => h('li', {}, pickButton(v, v.id), h('span', { class: 'muted' }, ` ${shortDay(v.at)}`)))),
      inForce.length > 5 ? h('p', { class: 'muted' }, `and ${n(inForce.length - 5)} older; the thin lines in the sky reach all of them.`) : null) : null,
    c.files.length ? h('details', { open: c.files.length <= 12 }, h('summary', {}, `Files changed (${n(c.files.length)})`),
      h('ul', { class: 'paths' }, shown.map(({ file, status }) => h('li', {}, h('span', { class: 'status', title: { A: 'added', M: 'modified', D: 'deleted', T: 'type changed' }[status] }, status), ' ', pickButton(file, file.path)))),
      c.files.length > shown.length ? h('p', { class: 'muted' }, `and ${n(c.files.length - shown.length)} more; the query lists them all.`) : null) : null,
    cited.length ? h('details', {}, h('summary', {}, `Records that cite it (${n(cited.length)})`),
      h('ul', { class: 'paths' }, cited.map((r) => h('li', {}, link(`${REPO}/blob/${B.meta.builtFrom}/${r.path}`, r.path))))) : null,
  ];
}

function inspectFile(f) {
  const touches = [...f.touches].reverse();
  const last = f.last, inForce = last ? revisionsInForce(last) : [];
  return [
    h('p', { class: 'kind' }, f.inTree ? 'File · in the tree' : 'File · no longer in the tree'),
    h('h2', {}, h('code', { class: 'path' }, f.path)),
    facts([
      ['Area', f.area],
      ['Changed by', `${plural(f.touches.length, 'commit', 'commits')}${f.touches.length ? `, ${span(f.touches[0].day, last.day)}` : ''}`],
      last && ['Last change', [pickButton(last, last.short), ` ${last.subject}`]],
      last && ['Made under', last.brief ? `${last.brief.id}, which held ${plural(last.brief.revisions.length, 'revision', 'revisions')}` : 'no brief'],
    ]),
    inForce.length ? h('div', {}, h('h3', {}, 'Newest revisions in force at its last change'),
      h('ul', { class: 'paths' }, inForce.slice(0, 5).map((v) => h('li', {}, pickButton(v, v.id), h('span', { class: 'muted' }, ` ${shortDay(v.at)}, by ${v.introducedBy.short}`))))) : null,
    h('p', { class: 'muted' }, 'This is lineage: the brief that was in the tree when the file last changed. It does not pick out the rules that bear on this file.'),
    h('details', { open: touches.length <= 8 }, h('summary', {}, `Every commit that changed it (${n(touches.length)})`),
      h('ul', { class: 'paths' }, touches.map((c) => h('li', {}, pickButton(c, c.short), h('span', { class: 'muted' }, ` ${c.day} ${c.subject}`))))),
  ];
}

function inspectDocs() {
  const t = share.total;
  return [
    h('p', { class: 'kind' }, 'Finding'),
    h('h2', {}, `${n(t.docsOnly)} of ${n(t.commits)} commits changed only documentation`),
    h('p', {}, `That is ${pct(t.docsOnly, t.commits)}%. A commit counts when every path it changed is under docs/ or is a .md file at the root; merges list no files and never count (${n(t.merges)} of them). The rule is by path, so this is a lower bound for commits that touched no code.`),
    h('table', { class: 'days' }, h('thead', {}, h('tr', {}, h('th', { scope: 'col' }, 'Day'), h('th', { scope: 'col' }, 'Commits'), h('th', { scope: 'col' }, 'Docs only'), h('th', { scope: 'col' }, 'Share'))),
      h('tbody', {}, share.days.map((d) => h('tr', {}, h('td', {}, shortDay(d.day)), h('td', {}, n(d.commits)), h('td', {}, n(d.docsOnly)), h('td', {}, `${pct(d.docsOnly, d.commits)}%`))))),
    h('p', { class: 'muted' }, 'Days are the committer\'s own calendar day, as query 04 groups them.'),
  ];
}

function fillSearch() {
  const list = $('#find-list');
  const opts = [...B.files.map((f) => f.path), ...B.revisions.map((v) => v.id)];
  list.replaceChildren(...opts.map((o) => h('option', { value: o })));
  const input = $('#find');
  const go = () => {
    const q = input.value.trim();
    if (!q) return;
    const f = B.files.find((x) => x.path === q);
    const v = B.revisions.find((x) => x.id === q);
    const c = /^[0-9a-f]{4,40}$/i.test(q) ? B.commits.filter((x) => x.hash.startsWith(q.toLowerCase())) : [];
    const hit = f || v || (c.length === 1 ? c[0] : null);
    $('#find-msg').textContent = hit ? '' : c.length > 1 ? `${n(c.length)} commits start with ${q}; type more of the hash.` : `Nothing matches “${q}”. Pick a path or a rule from the list, or type a commit hash.`;
    if (hit) pickBuild(hit);
  };
  input.addEventListener('change', go);
  input.addEventListener('keydown', (e) => { if (e.key === 'Enter') { e.preventDefault(); go(); } });
  $('#clear').addEventListener('click', () => { input.value = ''; $('#find-msg').textContent = ''; pickBuild(null); });
}

function fillRules() {
  const groups = new Map();
  for (const d of B.decisions) { if (!groups.has(d.path)) groups.set(d.path, []); groups.get(d.path).push(d); }
  const box = $('#rules-list');
  for (const [path, ds] of groups) {
    box.append(h('h3', {}, path), h('ul', {}, ds.map((d) => h('li', {}, h('span', { class: 'rk' }, d.key), ' ',
      d.revisions.map((v) => h('button', { type: 'button', class: 'rev' + (v.isHead ? '' : ' old'), 'data-rev': v.id,
        title: `${v.id}, ${shortDay(v.at)}${v.isHead ? ', current' : ', replaced'}`, onclick: () => pickBuild(v) }, `#${v.seq}`))))));
  }
  $('#rules-sum').textContent = `All ${n(B.decisions.length)} rules and their ${n(B.revisions.length)} revisions, as a list`;
}

// ---- Tooltip -------------------------------------------------------------------------------------

/** What the pointer is over, in words: what kind of mark it is, its facts, what the mark means, what a click does. */
function tipParts(o) {
  const hhmm = (iso) => (iso ? iso.slice(11, 16) : '');
  if (o.kind === 'commit') {
    const rules = o.brief ? revisionsInForce(o).length : 0;
    return { kind: o.merge ? 'Commit · a merge' : o.docsOnly ? 'Commit · documentation only' : 'Commit',
      title: `${o.short} · ${shortDay(o.at)}`, body: o.subject,
      facts: [o.files.length ? plural(o.files.length, 'file changed', 'files changed') : 'lists no files of its own',
        o.brief ? `${plural(rules, 'rule revision', 'rule revisions')} in the brief when it was made` : 'made before any brief held a rule'],
      what: 'One point is one commit, placed in the area of the files it changed. A ring changed only documentation.',
      act: 'Click to follow it up to the rules in force when it was made.' };
  }
  if (o.kind === 'revision') {
    const under = commitsUnder(o).length, stale = staleWork(o);
    return { kind: o.isHead ? 'Rule · current words' : 'Rule · replaced words', title: `${o.decision.key} #${o.seq}`, body: o.decision.title,
      facts: [`in the briefs from ${shortDay(o.at)}`, `${plural(under, 'commit', 'commits')} made while these words were in the briefs`],
      warn: stale && stale.files.length ? `${plural(stale.files.length, 'file', 'files')} changed under these words and not touched since they were replaced` : null,
      what: 'A star is a rule’s words at one moment. Filled is current; hollow and struck through is replaced. Its size is the number of commits made under it.',
      act: 'Click to light everything made under these words.' };
  }
  if (o.kind === 'brief') {
    return { kind: 'Brief', title: `${o.id} · ${shortDay(o.at)}`,
      facts: [`${plural(o.revisions.length, 'rule revision', 'rule revisions')} in force`, `${plural(o.commits.length, 'commit', 'commits')} made under it`],
      what: 'A diamond on the horizon is the rule files as they stood at one commit. Its words were in force until the next diamond.',
      act: 'Click to open the commit that first carried it.' };
  }
  if (o.kind === 'file') {
    return { kind: o.inTree ? 'File' : 'File · no longer in the tree', title: o.path,
      facts: [`${plural(o.touches.length, 'commit', 'commits')} changed it`, o.last ? `last changed ${shortDay(o.last.at)}` : null],
      what: 'A speck of dust is one file, placed at its last change.',
      act: 'Click to see the commits that changed it and the rules in force at its last change.' };
  }
  if (o.kind === 'region') {
    const when = o.day ? `${shortDay(o.day)}: ${plural(o.dayCount.n, 'commit', 'commits')} that day` : null;
    if (o.region === 'rule') return { kind: 'Rule row', title: o.decision.key, body: o.decision.title,
      facts: [`${plural(o.decision.revisions.length, 'revision', 'revisions')} of its words, in ${o.decision.path}`, when],
      what: 'Each star on this row is this rule’s words at one moment. An arrow runs from replaced words to the words that replaced them.' };
    if (o.region === 'horizon') return { kind: 'The horizon', title: 'Rules above, work below', facts: [when],
      what: 'Each diamond is a commit that changed a rule file. Time runs from left to right.' };
    if (o.region === 'merges') return { kind: 'Row', title: 'Commits that list no files', facts: [when],
      what: 'Merges and empty commits sit just under the horizon. They never count as documentation only.' };
    if (o.region === 'band') return { kind: 'Area', title: `${o.band.label} · ${o.band.note}`,
      facts: [`${plural(o.commits, 'commit', 'commits')} and ${plural(o.files, 'file', 'files')} drawn here`, when],
      what: 'A commit that changed several areas sits in the one highest on the screen.' };
    if (o.region === 'axis') return { kind: 'Day', title: longDay(o.day),
      facts: [plural(o.dayCount.n, 'commit', 'commits'), o.dayCount.n ? `${n(o.dayCount.d)} changed only documentation (${pct(o.dayCount.d, o.dayCount.n)}%)` : null],
      what: 'Days are in UTC.' };
    return null;
  }
  // Marks of the recorded loop.
  const p = o.props || {};
  if (o.label === 'Session') return { kind: 'Session', title: `${p.role} · Claude Code`, facts: [p.started ? `started ${hhmm(p.started)} UTC` : null],
    what: 'One chat of an agent. The lines above it are the rules it was given; below it is what it made.', act: 'Click to read its record.' };
  if (o.label === 'Revision') {
    const said = p.basis === 'user-stated' && p.state === 'approved';
    const seq = o.decision ? o.decision.revisions.indexOf(o) + 1 : 0;
    return { kind: said ? 'Rule · said by you' : p.state === 'superseded' ? 'Rule · replaced' : p.state === 'proposed' ? 'Rule · an assumption, not approved' : `Rule · ${p.state}`,
      title: `${o.decision?.props.key ?? 'revision'} R${seq}`, body: p.text,
      what: 'A rule’s words at one moment. Only the owner’s own sentence becomes an approved rule.', act: 'Click to read its record.' };
  }
  if (o.label === 'Interaction') return { kind: 'Your words', body: `“${p.text}”`, facts: [p.at ? `recorded at ${hhmm(p.at)} UTC` : null],
    what: 'The sentence the owner approved, kept word for word. The approved rule is made from it.', act: 'Click to read its record.' };
  if (o.label === 'Artifact') return { kind: 'File version', title: p.path, facts: [o.session ? `written by the ${o.session.props.role} session` : null],
    what: 'One version of a file that a session wrote.', act: 'Click to read its record.' };
  if (o.label === 'Check') return { kind: p.passed ? 'Check · passed' : 'Check · failed', title: `${p.rowCount} rows arrived`,
    facts: [(p.missing || []).length ? `row ${p.missing.join(', ')} missing` : 'none missing'],
    what: 'A test result, tied to the file version it ran against.', act: 'Click to read its record.' };
  if (o.label) return { kind: o.label, title: p.role ?? p.path ?? p.key ?? '' };
  return null;
}

let tipKey = null;
function tip(o, x, y) {
  const el = $('#tip');
  if (!o) { el.hidden = true; tipKey = null; return; }
  // The same mark under a moving pointer keeps its text; only the position follows.
  const key = o.kind === 'region' ? `${o.region}|${o.decision?.key ?? o.band?.id ?? ''}|${o.day}` : o;
  if (key !== tipKey) {
    const parts = tipParts(o);
    if (!parts) { el.hidden = true; tipKey = null; return; }
    tipKey = key;
    el.classList.toggle('quiet', o.kind === 'region');
    fill(el, [
      h('p', { class: 'tip-kind' }, parts.kind),
      parts.title ? h('p', { class: 'tip-title' }, parts.title) : null,
      parts.body ? h('p', { class: 'tip-body' }, parts.body) : null,
      (parts.facts || []).filter(Boolean).map((f) => h('p', { class: 'tip-fact' }, f)),
      parts.warn ? h('p', { class: 'tip-warn' }, parts.warn) : null,
      parts.what ? h('p', { class: 'tip-what' }, parts.what) : null,
      parts.act ? h('p', { class: 'tip-act' }, parts.act) : null,
    ]);
  }
  el.hidden = false;
  const w = el.offsetWidth, hgt = el.offsetHeight;
  el.style.left = Math.max(6, Math.min(window.innerWidth - w - 6, x + 16)) + 'px';
  el.style.top = Math.max(6, y - hgt - 14 < 0 ? Math.min(window.innerHeight - hgt - 6, y + 20) : y - hgt - 14) + 'px';
}
// ---- The Cypher panel ----------------------------------------------------------------------------

let currentCypher = null;
function renderCypher(view) {
  currentCypher = view;
  $('#cy-title').textContent = view.title;
  const file = $('#cy-file');
  file.replaceChildren();
  if (view.file) file.append('File: ', link(`${REPO}/blob/main/${view.file}`, view.file));
  else if (view.basedOn) file.append('Written for this view from ', link(`${REPO}/blob/main/${view.basedOn}`, view.basedOn), '. Save it as query.cypher.');
  else file.append('Written for this view. Save it as query.cypher.');
  if (view.also?.length) file.append(h('br'), 'Also: ', ...view.also.map((p) => h('button', { type: 'button', class: 'linkish', onclick: () => renderCypher(Q.fromFile(QF, p, 'The same question per area: code and test files made under the replaced revision.')) }, p)));
  $('#cy-text').textContent = view.text;
  const cmd = Q.commandLines(view);
  $('#cy-bash').textContent = cmd.bash;
  $('#cy-ps').textContent = cmd.powershell;
  $('#cy-copied').textContent = '';
}

async function copyText(text, out) {
  try { await navigator.clipboard.writeText(text); out.textContent = 'Copied.'; }
  catch { out.textContent = 'Copy failed here; select the text and copy it.'; }
}

// ---- The loop view -------------------------------------------------------------------------------

function fillLoopSide() {
  document.querySelectorAll('#loop-modes button').forEach((b) => b.addEventListener('click', () => { state.loopMode = b.dataset.mode; state.loopSelected = null; refreshLoop(); }));
}

function fillLoopNodes() {
  const nodes = loopView.drawnNodes();
  const name = (x) => x.label === 'Session' ? `${x.props.role} session` : x.label === 'Artifact' ? `${x.props.path} (${x.session?.props.role ?? ''})`
    : x.label === 'Check' ? `${x.props.passed ? 'Passed' : 'Failed'} check, ${x.props.rowCount} rows` : x.label === 'Interaction' ? 'Your words'
    : x.label === 'Revision' ? `${x.decision?.props.key ?? 'revision'} R${(x.decision?.revisions.indexOf(x) ?? -1) + 1}, ${x.props.state}` : x.label;
  $('#loop-nodes').replaceChildren(...nodes.map((x) => h('li', {}, h('button', { type: 'button', 'data-node': x.id, onclick: () => pickLoop(x) }, name(x)))));
}

function pickLoop(node, via = null) { state.loopSelected = node || null; refreshLoop(); if (node) reveal(via); }

function refreshLoop() {
  loopView.setState({ selected: state.loopSelected, mode: state.loopMode });
  document.querySelectorAll('#loop-modes button').forEach((b) => b.setAttribute('aria-pressed', String(!state.loopSelected && b.dataset.mode === state.loopMode)));
  document.querySelectorAll('#loop-nodes button').forEach((b) => b.setAttribute('aria-current', String(Number(b.dataset.node) === state.loopSelected?.id)));
  if (state.view !== 'loop') return;
  const box = $('#inspector');
  const s = state.loopSelected;
  announce(s ? `${s.label === 'Interaction' ? 'The approved sentence' : s.label}${s.props.role ? ' ' + s.props.role : s.props.path ? ' ' + s.props.path : s.props.key ? ' ' + s.props.key : ''}.`
    : { path: 'The white path, from the passing check to the approved sentence.', stale: 'Who held the replaced rule.', proof: 'The whole proof.' }[state.loopMode]);
  if (s) { fill(box, inspectLoopNode(s)); renderCypher(Q.loopNode(s)); return; }
  const files = { path: 'demo/queries/02-path-to-your-words.cypher', stale: 'demo/queries/01-stale-work.cypher', proof: 'demo/queries/03-full-proof.cypher' };
  const titles = { path: 'From the passing check back to the sentence you approved.', stale: 'Who still holds the replaced rule, what they made with it, and how its check went.', proof: 'The whole proof in one query.' };
  fill(box, inspectLoopMode(state.loopMode));
  renderCypher(Q.fromFile(QF, files[state.loopMode], titles[state.loopMode]));
}

const loopPick = (x, text) => h('button', { type: 'button', class: 'linkish', onclick: () => pickLoop(x) }, text);

function inspectLoopMode(mode) {
  const p = LP.paths[0];
  const failed = LP.of('Check').find((c) => c.props.passed === false);
  const pathPart = p ? [
    h('h2', {}, 'From the passing check to your words'),
    h('ol', { class: 'hops' },
      h('li', {}, loopPick(p.check, `Check passed, ${p.check.props.rowCount} rows`)),
      h('li', {}, 'against ', loopPick(p.artifact, p.artifact.props.path)),
      h('li', {}, 'written by the ', loopPick(p.session, `${p.session.props.role} session`)),
      h('li', {}, `which received a packet (${p.session.received.find((x) => x.packet === p.packet)?.delivery.basis ?? 'delivery not reported'})`),
      h('li', {}, 'holding ', loopPick(p.revision, `the ${p.revision.props.state} revision`), ` (basis: ${p.revision.props.basis})`),
      h('li', {}, 'made from ', loopPick(p.words, 'your words'))),
    h('blockquote', { class: 'yours' }, p.words.props.text),
  ] : [h('p', {}, 'No passing check with a path to your words is in this store.')];
  const stalePart = [
    h('h2', {}, 'Who held the replaced rule'),
    h('ul', { class: 'paths' }, LP.stale.map((s) => h('li', {}, loopPick(s.session, `${s.session.props.role} session`),
      s.session.produced.length ? [' wrote ', s.session.produced.map((a) => [a.props.path, a.checks.map((c) => `, and its check ${c.props.passed ? 'passed' : 'failed'} with ${c.props.rowCount} rows`)])] : ' made no file'))),
    LP.stale[0] ? h('p', { class: 'muted' }, 'The replaced rule, an assumption an agent made: ', h('q', {}, LP.stale[0].replaced.props.text)) : null,
  ];
  if (mode === 'path') return [h('p', { class: 'kind' }, 'The white path'), ...pathPart];
  if (mode === 'stale') return [h('p', { class: 'kind' }, 'In amber'), ...stalePart];
  return [h('p', { class: 'kind' }, 'The whole proof'),
    failed && p ? h('p', {}, `${failed.props.rowCount} rows before (row ${failed.props.missing.join(', ')} missing), ${p.check.props.rowCount} after.`) : null,
    ...stalePart, ...pathPart];
}

function inspectLoopNode(x) {
  const rows = Object.entries(x.props).map(([k, v]) => {
    const text = typeof v === 'string' ? v : JSON.stringify(v);
    return [k, text.length > 160 ? h('details', {}, h('summary', {}, text.slice(0, 80) + '…'), h('pre', {}, text)) : text];
  });
  const rels = [...x.out.map((r) => ({ r, other: r.end, dir: '→' })), ...x.in.map((r) => ({ r, other: r.start, dir: '←' }))];
  const nm = (o) => o.props.role ?? o.props.key ?? o.props.path ?? o.props.name ?? o.props.id ?? o.label;
  return [
    h('p', { class: 'kind' }, x.label),
    h('h2', {}, x.props.role ?? x.props.path ?? x.props.key ?? (x.label === 'Interaction' ? 'Your words' : x.label)),
    facts(rows),
    h('h3', {}, `Relationships (${n(rels.length)})`),
    h('ul', { class: 'paths' }, rels.map(({ r, other, dir }) => h('li', {}, h('code', {}, `${dir} ${r.type}`), ' ', loopPick(other, `${other.label} ${nm(other)}`.slice(0, 90))))),
  ];
}

// ---- Switching views -----------------------------------------------------------------------------

function setView(view, push) {
  state.view = view;
  document.querySelectorAll('.switch button').forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.view === view)));
  for (const id of ['build-tools', 'build-legend', 'build-honesty', 'build-lede', 'findings', 'sky', 'sky-help', 'rules']) $('#' + id).hidden = view !== 'build';
  for (const id of ['loop-tools', 'loop-legend', 'loop-honesty', 'loop-lede', 'loopsky', 'loop-help', 'loop-nodes-box']) $('#' + id).hidden = view !== 'loop';
  $('#theme').hidden = view !== 'build';
  $('#festive-note').hidden = view !== 'build' || !festive;
  if (push) history.replaceState(null, '', view === 'loop' ? '#loop' : location.pathname + location.search);
  // The loop drawing lays out its marks only once its canvas is visible; the list below it follows.
  if (view === 'build') { sky.resize(); refreshBuild(); } else { loopView.resize(); fillLoopNodes(); refreshLoop(); }
}

// ---- Live Cypher ---------------------------------------------------------------------------------

// The engine's read-only mode is set when a store is created (new RelateDb(true)), and the page must write
// to fill its store, so it cannot refuse a write up front. Instead, after every run it reads the engine's own
// write counters and recounts the store against the data file's counts, and says so when anything changed.
const live = { set: 'loop', dbs: {}, changed: {}, writes: {}, RelateDb: null };

function setupLive() {
  $('#live-version').textContent = `${WASM_PACKAGE} ${WASM_VERSION}`;
  const q = $('#live-q');
  q.value = QF.files.find((f) => f.path === 'demo/queries/02-path-to-your-words.cypher')?.text ?? 'MATCH (n) RETURN labels(n)[0] AS label, count(*) AS n ORDER BY label';
  const ex = $('#live-examples');
  ex.append(...QF.files.map((f) => h('option', { value: f.path }, f.path)));
  ex.addEventListener('change', () => {
    const f = QF.files.find((x) => x.path === ex.value);
    if (!f) return;
    q.value = f.text; setLiveSet(f.store === Q.BUILD_STORE ? 'build' : 'loop');
  });
  document.querySelectorAll('#live-sets button').forEach((b) => b.addEventListener('click', () => setLiveSet(b.dataset.set)));
  $('#live-run').addEventListener('click', runLive);
  q.addEventListener('keydown', (e) => { if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) { e.preventDefault(); runLive(); } });
  $('#cy-copy').addEventListener('click', () => copyText(currentCypher.text, $('#cy-copied')));
  $('#cy-run').addEventListener('click', async () => {
    q.value = currentCypher.text; setLiveSet(currentCypher.store === Q.BUILD_STORE ? 'build' : 'loop');
    $('#live').scrollIntoView({ behavior: reducedMotion ? 'auto' : 'smooth', block: 'start' });
    // A query from the panel always runs on a store that matches the committed one.
    if (live.changed[live.set]) { dropStore(live.set); live.refilledNote = true; }
    runLive();
  });
  $('#live-reset').addEventListener('click', async () => {
    const btn = $('#live-reset');
    btn.disabled = true;
    try { dropStore(live.set); await ensureStore(live.set); } catch (e) { $('#live-status').textContent = `The store could not be filled again: ${e.message}`; }
    finally { btn.disabled = false; }
    $('#live-out').replaceChildren();
    $('#live-time').textContent = '';
  });
  document.querySelectorAll('[data-copy]').forEach((b) => b.addEventListener('click', () => copyText($('#' + b.dataset.copy).textContent, $('#cy-copied'))));
  setLiveSet('loop');
}

function setLiveSet(set) {
  live.set = set;
  document.querySelectorAll('#live-sets button').forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.set === set)));
  if (live.dbs[set]) showStoreState(set); else { $('#live-changed').hidden = true; }
}

function dropStore(set) {
  try { live.dbs[set]?.free?.(); } catch { /* the engine may already have released it */ }
  delete live.dbs[set];
  live.changed[set] = false;
  live.writes[set] = 0;
  if (live.filled) delete live.filled[set];
}

const storeName = (set) => (set === 'build' ? 'build' : 'loop');

/** Says what the store holds now: unchanged and matching the committed counts, or changed in this tab. */
function showStoreState(set, recount = null, keepFillText = false) {
  const status = $('#live-status'), box = $('#live-changed');
  const counts = recount ?? live.filled?.[set]?.counts;
  if (live.changed[set]) {
    status.textContent = '';
    const c = RAW[set].meta.counts, w = live.writes[set] || 0;
    const nr = (x) => `${plural(x.nodes, 'node', 'nodes')} and ${plural(x.relationships, 'relationship', 'relationships')}`;
    const what = !counts ? ''
      : counts.nodes === c.nodes && counts.relationships === c.relationships
        ? `It still holds ${nr(counts)}, as the committed ${storeName(set)} store does, but ${w ? `the engine reported ${plural(w, 'write', 'writes')}, so ` : ''}properties, labels or relationships may differ. `
        : `It now holds ${nr(counts)}; the committed ${storeName(set)} store holds ${nr(c)}. `;
    $('#live-changed-text').textContent = `This store was changed in this tab. ${what}Answers here may no longer match the committed store until you reset it.`;
    box.hidden = false;
    return;
  }
  box.hidden = true;
  if (recount) status.textContent = `${keepFillText ? status.textContent + ' ' : ''}Checked after this run: the ${storeName(set)} store still holds ${plural(recount.nodes, 'node', 'nodes')} and ${plural(recount.relationships, 'relationship', 'relationships')}, and its counts by label and type match the committed store's. The engine reported no writes.`;
}

async function ensureStore(set) {
  if (live.dbs[set]) return live.dbs[set];
  const status = $('#live-status');
  if (!live.RelateDb) {
    status.textContent = `Loading ${WASM_PACKAGE} ${WASM_VERSION} from jsDelivr…`;
    const t = performance.now();
    live.RelateDb = await loadEngine();
    live.engineMs = performance.now() - t;
  }
  const db = new live.RelateDb();
  const raw = RAW[set];
  const t0 = performance.now();
  if (set === 'build') {
    const bar = $('#live-progress');
    bar.hidden = false; bar.value = 0;
    await fillBuild(db, raw, (done, total, what) => { bar.max = total; bar.value = done; status.textContent = `Filling the build store: ${what} (${done} of ${total} batches)…`; });
    bar.hidden = true;
  } else fillLoop(db, raw);
  const ms = performance.now() - t0;
  const counts = countStore(db);
  const ok = countsMatch(counts, raw.meta);
  live.dbs[set] = db;
  live.changed[set] = false;
  live.filled = live.filled || {};
  live.filled[set] = { ms, counts, ok };
  $('#live-changed').hidden = true;
  status.textContent = `${live.refilledNote ? 'The store had been changed in this tab, so the page filled it again before this run. ' : ''}${set === 'build' ? 'Build' : 'Loop'} store filled in ${fmtMs(ms)}${live.engineMs != null ? ` (the engine itself loaded in ${fmtMs(live.engineMs)})` : ''}: ${plural(counts.nodes, 'node', 'nodes')} and ${plural(counts.relationships, 'relationship', 'relationships')}, ${plural(counts.entries, 'entry', 'entries')}. ${ok ? 'The counts by label and type match the committed store\'s.' : 'The counts do NOT match the committed store\'s; treat answers here with care.'}`;
  live.engineMs = null;
  live.refilledNote = false;
  return db;
}

/** Sum of the engine's write counters in one result envelope (nodes_created, properties_set and so on). */
const writesIn = (env) => Object.values(env?.stats || {}).reduce((s, x) => s + (typeof x === 'number' ? x : 0), 0);
const fmtMs = (ms) => (ms >= 1000 ? `${(ms / 1000).toFixed(1)} s` : `${Math.round(ms)} ms`);

async function runLive() {
  const btn = $('#live-run'), out = $('#live-out'), status = $('#live-status');
  btn.disabled = true;
  const set = live.set;
  try {
    const fresh = !live.dbs[set];
    const db = await ensureStore(set);
    const text = $('#live-q').value;
    const t = performance.now();
    let envelopes;
    try { envelopes = db.executeScript(text).map((e) => JSON.parse(e)); }
    finally {
      // Whatever ran, check the store: the engine's write counters, then a recount against the data file.
      if (live.dbs[set] === db) {
        try {
          const recount = countStore(db);
          const wrote = (envelopes || []).reduce((s, e) => s + writesIn(e), 0);
          live.writes[set] = (live.writes[set] || 0) + wrote;
          if (wrote > 0 || !countsMatch(recount, RAW[set].meta)) live.changed[set] = true;
          showStoreState(set, recount, fresh);
        } catch { live.changed[set] = true; showStoreState(set); }
      }
    }
    const wall = performance.now() - t;
    out.replaceChildren(...envelopes.map((env, i) => renderEnvelope(env, i, envelopes.length)));
    if (!envelopes.length) out.replaceChildren(h('p', { class: 'muted' }, 'Nothing ran: the text holds no statement.'));
    const failed = envelopes.find((e) => e.error);
    $('#live-time').textContent = failed ? '' : `${plural(envelopes.length, 'statement', 'statements')} in ${fmtMs(wall)} in this page, on the ${storeName(set)} store.`;
  } catch (e) {
    const trapped = e instanceof WebAssembly.RuntimeError || /recursive use|unreachable/i.test(String(e?.message));
    if (trapped) { live.dbs = {}; live.changed = {}; live.writes = {}; $('#live-changed').hidden = true; }
    status.textContent = live.RelateDb ? `The query could not run: ${e.message}${trapped ? ' The engine stopped; the store will be filled again on the next run.' : ''}`
      : `Relate's WebAssembly package could not be loaded here (${e.message}). The queries beside the sky still run on the committed .rl file with the relate binary.`;
  } finally { btn.disabled = false; }
}

function renderEnvelope(env, i, total) {
  const head = total > 1 ? h('p', { class: 'kind' }, `Statement ${i + 1}`) : null;
  if (env.error) return h('div', { class: 'env' }, head, h('p', { class: 'error' }, `Error: ${typeof env.error === 'string' ? env.error : JSON.stringify(env.error)}`));
  const cols = env.columns || [], rows = env.rows || [];
  const cap = 500;
  const cell = (v) => v == null ? h('span', { class: 'null' }, 'null') : typeof v === 'object' ? JSON.stringify(v) : String(v);
  const engineMs = env.elapsed_ms != null ? `, ${env.elapsed_ms.toFixed(1)} ms in the engine` : '';
  return h('div', { class: 'env' }, head,
    h('p', { class: 'muted' }, `${plural(rows.length, 'row', 'rows')}${engineMs}${rows.length > cap ? `; the first ${cap} are shown` : ''}.`),
    cols.length ? h('div', { class: 'table-wrap' }, h('table', {}, h('thead', {}, h('tr', {}, cols.map((c) => h('th', { scope: 'col' }, c)))),
      h('tbody', {}, rows.slice(0, cap).map((r) => h('tr', {}, cols.map((c) => h('td', {}, cell(r[c])))))))) : null);
}

main();
