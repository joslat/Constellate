// The constellation: wiring for the page. Every number shown is computed here from the data files.
// The build view shows one dataset at a time: this repository's own build (data/build.json), or the public Git
// history of an outside repository (data/outside-<name>.json, listed in data/datasets.json, fetched when chosen).
import { decodeBuild, decodeLoop, staleWork, docsShare, commitsUnder, revisionsInForce, findDecision, shareUnder,
  mostRewritten, rulesOlderThanFiles, underInstructions, rewritesSince, commitsMadeUnderBoth, phraseStood, pathsTheTreeNoLongerHas, loopTimeline, timeKey, wordedBy } from './model.js';
import * as Q from './cypher.js';
import { createSky } from './sky.js';
import { createLoopView } from './loopview.js';
import { WASM_PACKAGE, WASM_VERSION, loadEngine, fillLoop, fillBuild, fillOutside, outsideIsWhole, countStore, countsMatch } from './live.js';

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

const state = { view: 'build', repo: 'constellate', selected: null, finding: null, loopMode: 'path', loopSelected: null, loopIndex: 0 };
// B is the dataset on screen in the build view; BUILD is this repository's own build, always loaded.
// LT is the recorded loop in time: its moments, and the three story steps (model.js loopTimeline).
let B, BUILD, LP, LT, QF, QO, RAW, sky, loopView, share, findings;
let DATASETS = [{ name: 'constellate', file: 'build.json', kind: 'build' }];
const loaded = new Map();                 // outside datasets already fetched, by name
const get = (p) => fetch(p).then((r) => { if (!r.ok) throw new Error(`${p}: HTTP ${r.status}`); return r.json(); });
/** "relatedb/relate" from "https://github.com/relatedb/relate". */
const repoName = (url) => url.replace(/^https:\/\/github\.com\//, '');

async function main() {
  let raw;
  try { raw = await Promise.all([get('data/build.json'), get('data/loop.json'), get('data/queries.json')]); }
  catch (e) { $('#status').textContent = `The data files could not be loaded: ${e.message}`; return; }
  RAW = { build: raw[0], loop: raw[1] };
  [BUILD, LP, QF] = [decodeBuild(raw[0]), decodeLoop(raw[1]), raw[2]];
  LT = loopTimeline(LP);
  state.loopIndex = LT.last;
  BUILD.citedBy = new Map();
  for (const r of BUILD.records) for (const c of r.cites) { if (!BUILD.citedBy.has(c)) BUILD.citedBy.set(c, []); BUILD.citedBy.get(c).push(r); }
  // The list of datasets is small. Without it the page still shows this repository's own build.
  try { DATASETS = (await get('data/datasets.json')).datasets; } catch { /* only this repository's build */ }

  // The address can name a repository: ?repo=relate opens on its history.
  const wanted = new URLSearchParams(location.search).get('repo');
  const ds = wanted ? DATASETS.find((d) => d.name === wanted) : null;
  let first = BUILD, note = '';
  if (wanted && !ds) note = `No repository named “${wanted}” is in this page's data; this is this repository's own build.`;
  if (ds && ds.kind === 'outside') {
    try { first = await loadDataset(ds); state.repo = ds.name; }
    catch (e) { note = `The data for ${ds.name} could not be loaded (${e.message}); this is this repository's own build.`; }
  }
  $('#status').textContent = note;
  $('#status').hidden = !note;
  document.body.classList.add('ready');

  fillRepos();
  fillLoopFacts();
  setupSearch();
  fillLoopSide();

  loopView = createLoopView($('#loopsky'), LP, LT, { onPick: (o, via) => pickLoop(o, via), onHover: tip, reducedMotion: still });
  setupReplay();
  useDataset(first);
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
  motionButton.addEventListener('click', () => { paused = !paused; if (paused) pauseReplay(); showMotion(); });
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

  document.querySelectorAll('.switch button').forEach((b) => b.addEventListener('click', () => setView(b.dataset.view, true)));
  window.addEventListener('hashchange', () => setView(location.hash === '#loop' ? 'loop' : 'build', false));
  window.addEventListener('popstate', () => {
    const wanted = new URLSearchParams(location.search).get('repo');
    const ds = DATASETS.find((d) => d.name === wanted) ?? DATASETS[0];
    chooseRepo(ds.name, false);
  });
  setView(location.hash === '#loop' ? 'loop' : 'build', false);
}

// ---- Choosing a repository -----------------------------------------------------------------------

/** Fetches and decodes an outside dataset the first time it is chosen. */
async function loadDataset(ds) {
  if (loaded.has(ds.name)) return loaded.get(ds.name);
  const status = $('#status');
  status.textContent = `Loading the Git history of ${ds.repository ? repoName(ds.repository) : ds.name}…`;
  status.hidden = false;
  const t = performance.now();
  const raw = await get(`data/${ds.file}`);
  const model = decodeBuild(raw);
  model.dataset = ds;
  model.raw = raw;                          // the live box fills its copy of the store from the same file
  model.loadMs = performance.now() - t;
  loaded.set(ds.name, model);
  status.hidden = true;
  return model;
}

function fillRepos() {
  const box = $('#repos');
  if (DATASETS.length < 2) { box.hidden = true; return; }
  const label = (d) => (d.kind === 'build' ? 'Constellate, this repository' : d.repository ? repoName(d.repository) : d.name);
  fill(box, [h('span', { class: 'repos-label', id: 'repos-label' }, 'Whose history'),
    DATASETS.map((d) => h('button', { type: 'button', 'data-repo': d.name, 'aria-pressed': String(d.name === state.repo), title: d.description ?? null,
      onclick: () => chooseRepo(d.name) }, label(d)))]);
}

/** Chooses a dataset. A click adds an entry to the history; Back and Forward choose again without one. */
async function chooseRepo(name, push = true) {
  const ds = DATASETS.find((d) => d.name === name);
  if (!ds || (name === state.repo && B)) return;
  let model = BUILD;
  if (ds.kind === 'outside') {
    document.querySelectorAll('#repos button').forEach((b) => { b.disabled = true; });
    try { model = await loadDataset(ds); }
    catch (e) { $('#status').textContent = `The data for ${ds.name} could not be loaded: ${e.message}`; $('#status').hidden = false; return; }
    finally { document.querySelectorAll('#repos button').forEach((b) => { b.disabled = false; }); }
  }
  state.repo = name;
  if (push) {
    const url = new URL(location.href);
    if (ds.kind === 'build') url.searchParams.delete('repo'); else url.searchParams.set('repo', name);
    history.pushState(null, '', url.pathname + url.search + url.hash);
  }
  useDataset(model);
  setView(state.view, false);
  announce(model.outside ? `Showing the Git history of ${repoName(model.meta.repository)}.` : 'Showing the build of this repository.');
}

/** Puts a dataset on screen: facts, findings, search, the list of rules and a fresh sky. */
function useDataset(model) {
  B = model;
  QO = B.outside ? Q.outsideFiles(B.meta) : null;
  share = docsShare(B);
  findings = computeFindings();
  state.selected = null; state.finding = null;
  document.querySelectorAll('#repos button').forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.repo === state.repo)));
  fillFacts();
  fillFindings();
  fillSearchList();
  fillRules();
  // A new dataset gets a new canvas: the old sky's loops and observers stop with it.
  if (sky) { sky.destroy(); const old = $('#sky'); old.replaceWith(old.cloneNode(false)); }
  // With motion on, the sky first paints itself from the first day to the last, and then opens on the finding.
  const openOnFinding = () => { if (findings.opening && !state.selected && !state.finding) pickBuild(findings.opening.selected, findings.opening.finding); };
  sky = createSky($('#sky'), B, { onPick: (o, via) => pickBuild(o, null, via), onHover: tip, onIntroDone: openOnFinding, reducedMotion: still });
  if (festive) sky.setFestive(true);
  if (findings.opening && still()) { state.selected = findings.opening.selected; state.finding = findings.opening.finding; }
  document.title = B.outside ? `${repoName(B.meta.repository)} · The constellation · Constellate` : 'The constellation · Constellate';
  if (live.ready) liveFollows();
}

// ---- Facts and findings --------------------------------------------------------------------------

function computeFindings() {
  if (B.outside) return computeOutsideFindings();
  const harness = findDecision(B, 'agents.loop.first-harness');
  const first = harness?.revisions[0];
  const stale = first && !first.isHead ? staleWork(first) : null;
  // The third finding: the lean-delivery paragraph that entered AGENTS.md on 29 November.
  const lean = findDecision(B, 'agents.delivery.2026-11-29-lean');
  const leanRev = lean?.revisions[0] ?? null;
  const leanShare = leanRev ? shareUnder(B, leanRev) : null;
  return { harness, first, stale, lean, leanRev, leanShare, opening: stale ? { selected: first, finding: 'harness' } : null };
}

/**
 * An outside repository's cards: each finding of the dataset (its words and numbers come from a committed query,
 * run by the exporter), then the most rewritten rule (query 01) and the rules older than the files they name
 * (query 06), both counted here from the data and checked against Relate by test/check-model.mjs.
 */
function computeOutsideFindings() {
  // A card about quoted words carries the revisions that hold them; the page walks the same path from the data.
  const cards = B.meta.findings.map((f, k) => ({ id: `finding-${k}`, f, revision: B.revisions[f.revisionIndex],
    carriers: f.carriers ? f.carriers.map((i) => B.revisions[i]) : null, stood: f.phrase != null ? phraseStood(B.revisions[f.revisionIndex], f.phrase) : null }))
    .filter((x) => x.revision && x.revision.id === x.f.revision);
  const rewrites = mostRewritten(B), named = rulesOlderThanFiles(B), under = underInstructions(B);
  const opening = cards[0] ? { selected: cards[0].revision, finding: cards[0].id } : null;
  return { outside: true, cards, rewrites, named, under, opening };
}

function fillFacts() {
  const m = B.meta, c = m.counts;
  const short = m.builtFrom.slice(0, 7);
  const days = B.days.length;
  const between = span(B.days[0], B.days[days - 1]).replace(/^from /, 'between ').replace(' to ', ' and ');
  $('#switch-build').textContent = B.outside ? `The history of ${repoName(m.repository)}` : 'The build of this repository';
  if (!B.outside) {
    $('#build-lede').replaceChildren(
      `Every point below the horizon is one of the ${n(B.commits.length)} commits in this repository's history, made on ${plural(days, 'day', 'days')} ${between}. Above it are the ${n(B.decisions.length)} rules in the brief files, with each change of their words. Pick a rule to see what was made while its words were in the briefs; pick a commit or a file to follow it back to the rules in force.`);
    $('#build-store').replaceChildren(
      'Store ', h('code', {}, m.store), ', built from commit ', link(`${REPO}/commit/${m.builtFrom}`, short), ': ',
      `${n(c.nodes)} nodes and ${n(c.relationships)} relationships, ${n(c.entries)} entries. Constellate is built for a task or a week of work; it performs well up to about 20,000 entries in one store.`);
    return;
  }
  // An outside repository: what it is, in plain words, before anything else.
  const name = repoName(m.repository), inScope = B.commits.filter((x) => x.inScope).length;
  const fileNames = B.groups.map(([p]) => p);
  const commitLink = link(`${m.repository}/commit/${m.builtFrom}`, short);
  fill($('#outside-note'), [
    h('strong', {}, 'This is public Git history of ', link(m.repository, name), ', read by Constellate.'),
    ` It shows what was in ${name}'s instruction files (${fileNames.join(', ')}) when each commit was made, not what any person or agent read or followed. No people are in the data: it holds no author, committer, e-mail address or login. Licence of the repository: ${m.licence}.`]);
  $('#build-lede').replaceChildren(
    `Every point below the horizon is one of the ${n(B.commits.length)} commits held from ${name}'s history, made on ${plural(days, 'day', 'days')} between ${longDay(B.days[0])} and ${longDay(B.days[days - 1])}${m.since ? `. Of these, ${n(inScope)} were made on or after ${longDay(m.since)}, the period this store covers; the others are earlier commits the graph needs` : ''}. Above it are the ${n(B.decisions.length)} rules found in its instruction files, one for each heading, with each change of their words. Pick a rule to see the files last changed while its words were in place. Pick a commit or a file to follow it back to the words in force.`);
  const ended = B.decisions.filter((d) => d.ended).length;
  fill($('#outside-honesty-list'), [
    h('li', {}, 'It is read from the public Git history of ', link(m.repository, name), ' at commit ', commitLink, ` (${m.builtFromAt.slice(0, 10)}), with git log, git ls-tree and git cat-file only; nothing in that repository was built or run. The words of each rule are that repository's own text, under its licence, ${m.licence}.`),
    h('li', {}, `Scope: ${m.scope}`),
    h('li', {}, `Rules are found mechanically: each heading of ${fileNames.join(', ')} is one rule, and the text before the first heading is one more. A renamed heading ends one rule and begins another${ended ? `, so ${plural(ended, 'rule is', 'rules are')} no longer in the files` : ''}.`),
    h('li', {}, '“Made under” means the words were in the instruction files of the commit\'s first parent, not that an agent or a person read them or followed them. Git records commits, not agent sessions: no harness, model or session is attached to a commit.'),
    h('li', {}, 'The store keeps each file\'s last change, not every commit that touched it. So the most it says about work is “last changed while these words stood, and not since”. A commit whose files were all changed again later has no area here and sits in the row “changed again”.'),
    B.namedPaths.length ? h('li', {}, `The store holds the ${plural(B.namedPaths.length, 'file path', 'file paths')} that the rules' words name and Git knows as a file, found by the importer with no list given: ${n(B.namedPaths.filter((p) => p.inTree).length)} in the tree and ${n(B.namedPaths.filter((p) => !p.inTree).length)} that left it, each with the commit it left in. A folder, a file name with no folder and a path that was never a file in the history this store covers (${m.since ? `the commits since ${longDay(m.since)}` : 'every commit'}) are not held, and a rename is a path that left.`) : null,
    h('li', {}, 'Not read: nested instruction files, .cursor/rules/, .claude/, and imports such as @AGENTS.md in CLAUDE.md. More in ', link(`${REPO}/blob/main/demo/outside/README.md`, 'demo/outside/README.md'), '.'),
  ]);
  $('#outside-store').replaceChildren(
    'Store ', h('code', {}, m.store), `: ${n(c.nodes)} nodes and ${n(c.relationships)} relationships, ${n(c.entries)} entries. Constellate keeps one store under 20,000 entries. `, m.derived);
}

function fillLoopFacts() {
  const l = LP.meta.counts, c = BUILD.meta.counts;
  const sessions = LP.sessions;
  const checks = LP.of('Check').sort((a, b) => (a.props.at < b.props.at ? -1 : 1));
  const runStart = sessions[0]?.props.started, runEnd = checks[checks.length - 1]?.props.at;
  const drawnLabels = new Set(['Session', 'Revision', 'Interaction', 'Artifact', 'Check']);
  const notDrawn = LP.all.filter((x) => !drawnLabels.has(x.label) && x.label !== 'Decision');
  const scene = notDrawn.filter((x) => x.label === 'SceneEvent').length;
  const others = [...new Set(notDrawn.filter((x) => x.label !== 'SceneEvent').map((x) => x.label))].sort();
  const linked = notDrawn.filter((x) => x.label === 'SceneEvent' && LP.outs(x, 'RECORDS').length).length;
  $('#loop-lede').replaceChildren(
    `The public recording of one live Claude Code run on ${longDay(runStart)}, ${runStart.slice(11, 16)} to ${runEnd.slice(11, 16)} UTC: ${plural(sessions.length, 'session', 'sessions')} on one task. One session received an assumption nobody had approved and wrote the importer; its check failed. Another session proposed a rule. The owner approved one sentence, and it became the rule. A fresh session received it from the tool and wrote the importer again; that check passed.`);
  $('#loop-store').replaceChildren(
    'Store ', h('code', {}, LP.meta.store), `: ${n(l.nodes)} nodes and ${n(l.relationships)} relationships, ${n(l.entries)} entries. The sentence was proposed by an agent and approved by the owner, and is kept word for word. Not drawn here: ${plural(scene, 'scene event', 'scene events')}, the recorded event log (${linked === scene ? 'each' : `${n(linked)} of them`} linked in the store to the node it recorded, by RECORDS), from which the replay takes the moment of a proposal, an approval and each file written, and which the panel lists at each moment; and ${plural(notDrawn.length - scene, 'bookkeeping node', 'bookkeeping nodes')} (${others.join(', ')}). All are in the store and in the live query box below. The same run in a read-only preview of the product: `,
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
  box.replaceChildren();
  const f = findings;
  if (f.outside) { fillOutsideFindings(box); return; }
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

function fillOutsideFindings(box) {
  const f = findings;
  for (const card of f.cards) {
    box.append(findingButton(card.id, card.f.title, card.f.line, () => toggleFinding(card.id, () => pickBuild(card.revision, card.id))));
  }
  const top = f.rewrites[0];
  if (top) {
    const ties = f.rewrites.filter((r) => r.revisions === top.revisions).length;
    box.append(findingButton('rewrites', `The most rewritten rule: “${top.rule}”`,
      `${n(top.revisions)} revisions of its words in ${top.file}, ${span(top.dates[0], top.dates[top.dates.length - 1], longDay)}${ties > 1 ? `; ${plural(ties - 1, 'other rule has', 'other rules have')} as many` : ''}. A variable-length path over SUPERSEDES counts them.`,
      () => toggleFinding('rewrites', () => pickBuild(top.newest, 'rewrites'))));
  }
  if (f.named.length) {
    const rules = new Set(f.named.map((r) => r.revision)).size, files = new Set(f.named.map((r) => r.file)).size;
    box.append(findingButton('named', 'Rules older than the files they name',
      `${plural(rules, 'current rule names', 'current rules name')} ${plural(files, 'file', 'files')} in the tree that changed after the words were written: ${plural(f.named.length, 'pair', 'pairs')}`,
      () => toggleFinding('named', () => { state.selected = null; state.finding = 'named'; refreshBuild(); })));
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
  if (B.outside) {
    if (!s) return state.finding === 'named' ? `Showing ${plural(findings.named.length, 'rule and file pair', 'rule and file pairs')}: current rules that name a file changed after their words.` : `Nothing picked. The whole history of ${repoName(B.meta.repository)} is on screen.`;
    if (s.kind === 'revision') return `${s.decision.path}, rule ${s.decision.title}, revision ${s.seq}, ${s.isHead ? 'current' : s.supersededBy ? 'replaced' : 'no longer in the file'}. ${plural(commitsUnder(s).length, 'commit', 'commits')} made under it.`;
    if (s.kind === 'commit') return `Commit ${s.short}, ${shortDay(s.at)} ${s.at.slice(0, 4)}, the last change of ${plural(s.files.length, 'file', 'files')} in the tree${s.docsOnly ? ', documentation only' : ''}.`;
    if (s.kind === 'file') return `File ${s.path}, last changed by ${s.last ? s.last.short : 'no commit held'}.`;
    return '';
  }
  if (!s) return state.finding === 'docs' ? 'Showing the share of commits that changed only documentation, day by day.' : 'Nothing picked. The whole build is on screen.';
  if (s.kind === 'revision') return `${s.decision.key} revision ${s.seq}, ${s.isHead ? 'current' : 'replaced'} words. ${plural(commitsUnder(s).length, 'commit', 'commits')} made under it.`;
  if (s.kind === 'commit') return `Commit ${s.short}, ${shortDay(s.at)}, ${s.files.length ? plural(s.files.length, 'file', 'files') : 'no files of its own'}${s.docsOnly ? ', documentation only' : ''}.`;
  if (s.kind === 'file') return `File ${s.path}, changed by ${plural(s.touches.length, 'commit', 'commits')}.`;
  return '';
}

/** The revisions that carry a finding's quoted words, while that finding is on and its revision is picked. */
function carriedNow() {
  const card = findings?.outside ? findings.cards.find((x) => x.id === state.finding) : null;
  return card && card.carriers && state.selected === card.revision ? card.carriers : null;
}

function refreshBuild() {
  sky.setState({ selected: state.selected, mode: state.finding === 'docs' || state.finding === 'named' ? state.finding : null, carry: carriedNow() });
  document.querySelectorAll('#findings .finding').forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.finding === state.finding)));
  document.querySelectorAll('#rules-list button').forEach((b) => b.setAttribute('aria-current', String(b.dataset.rev === state.selected?.id)));
  if (state.view !== 'build') return;   // the panel beside the sky belongs to the view on screen
  announce(buildSummary());
  renderBuildInspector();
  renderCypher(buildCypher());
}

function buildCypher() {
  const s = state.selected;
  if (B.outside) return outsideCypher();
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

/** The Cypher panel for an outside repository: a finding's committed query file, or a query written for the pick. */
function outsideCypher() {
  const s = state.selected, store = B.meta.store;
  const card = findings.cards.find((x) => x.id === state.finding);
  if (card && s === card.revision) {
    const statement = card.f.statement ? ` Statement ${card.f.statement + 1} filled the card.` : '';
    // Query 22 is given no phrase: its rows are the paths the graph found, and the card names one of them by its rule.
    if (card.f.path != null) return Q.fromFile(QO, card.f.query, `The query behind “${card.f.title}”, run by the exporter on ${store}. It is given no phrase and no parameter: one row per rule and path the graph found, and the row for “${card.f.phrase}”${card.f.row?.rule ? ` in “${card.f.row.rule}”` : ''} filled the card.`);
    if (card.f.row) return Q.fromFile(QO, card.f.query, `The query behind “${card.f.title}”, run by the exporter on ${store}: one row per quoted phrase, and the row for “${card.f.phrase}”${card.f.row.rule ? ` in “${card.f.row.rule}”` : ''} filled the card.`);
    return Q.fromFile(QO, card.f.query, `The query behind “${card.f.title}”, run by the exporter on ${store}; its one row filled the card.${statement}`,
      card.f.values.files != null ? ['demo/outside-queries/02-still-as-it-was.cypher', 'demo/outside-queries/02b-still-as-it-was-by-area.cypher'] : []);
  }
  if (state.finding === 'rewrites' && s === findings.rewrites[0]?.newest) return Q.fromFile(QO, 'demo/outside-queries/01-most-rewritten-rules.cypher', 'The most rewritten rules: a variable-length path over SUPERSEDES from each rule\'s newest words back to its first.');
  if (state.finding === 'named' && !s) return Q.fromFile(QO, 'demo/outside-queries/06-rules-older-than-the-files-they-name.cypher', 'Current rules whose words name a file in the tree that was last changed after the words.');
  if (!s) return { ...Q.overview(store), outside: true, also: ['demo/outside-queries/04-work-after-the-first-instruction-file.cypher', 'demo/outside-queries/05-rules-that-ended.cypher'] };
  if (s.kind === 'revision') return Q.outsideRevision(s, store);
  if (s.kind === 'commit') return Q.outsideCommit(s, store);
  if (s.kind === 'file') return Q.outsideFile(s, store);
  return { ...Q.overview(store), outside: true };
}

const pickButton = (obj, text) => h('button', { type: 'button', class: 'linkish', onclick: () => pickBuild(obj) }, text);

function renderBuildInspector() {
  const box = $('#inspector');
  const s = state.selected;
  let body;
  if (B.outside) body = inspectOutside(s);
  else if (state.finding === 'docs') body = inspectDocs();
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

// ---- The build view of an outside repository -------------------------------------------------------

const ghCommit = (c) => link(`${B.meta.repository}/commit/${c.hash}`, `commit ${c.short}`);
const ruleName = (v) => `${v.decision.title} #${v.seq}`;
const stateOf = (v) => (v.isHead ? 'current' : v.supersededBy ? 'replaced' : 'no longer in the file');

function inspectOutside(s) {
  const card = findings.cards.find((x) => x.id === state.finding);
  if (card && s === card.revision) return inspectOutsideFinding(card);
  if (state.finding === 'rewrites' && s === findings.rewrites[0]?.newest) return inspectRewrites();
  if (state.finding === 'named' && !s) return inspectNamed();
  if (!s) return inspectOutsideOverview();
  if (s.kind === 'revision') return inspectOutsideRevision(s);
  if (s.kind === 'commit') return inspectOutsideCommit(s);
  if (s.kind === 'file') return inspectOutsideFile(s);
  return [];
}

const notFollowed = () => h('p', { class: 'muted' }, 'The graph shows what was in the instruction files when each commit was made. It does not show whether any person or agent read those words or followed them.');

function inspectOutsideOverview() {
  const u = findings.under, m = B.meta;
  const multi = B.decisions.filter((d) => d.revisions.length > 1).length, ended = B.decisions.filter((d) => d.ended).length;
  const name = repoName(m.repository);
  return [
    h('p', { class: 'kind' }, 'On screen'),
    h('h2', {}, `The history of ${name}`),
    h('p', {}, `${plural(B.decisions.length, 'rule', 'rules')} in ${plural(B.groups.length, 'instruction file', 'instruction files')}${ended ? ` (${n(ended)} no longer in the files)` : ''}, ${plural(B.revisions.length, 'revision', 'revisions')} of their words (${plural(multi, 'rule', 'rules')} changed at least once), ${plural(B.briefs.length, 'state', 'states')} of the instruction files on the horizon, ${plural(B.commits.length, 'commit', 'commits')} and ${plural(B.files.length, 'file', 'files')} in the tree.`),
    h('p', {}, `${n(u.under.commits)} of the ${plural(u.inScope, 'commit', 'commits')} ${m.since ? 'in scope ' : ''}were made with an instruction file in the tree; the first state of the files was first seen on ${longDay(u.firstBrief.at)}. ${n(u.filesUnder)} of the ${plural(B.files.length, 'file', 'files')} in the tree were last changed under one.`),
    h('ul', { class: 'readme' },
      h('li', {}, `Above the horizon are the rules in ${B.groups.map(([p]) => p).join(', ')}: one row per heading, one star per revision of its words, at the time it entered the file. A bigger star had more commits made while it stood. A hollow, struck star was replaced, or is the last words of a rule no longer in the file, whose row stops where it ended.`),
      h('li', {}, 'The horizon carries the states of the instruction files: each small diamond is a new state of all of them together.'),
      h('li', {}, 'Below is the work, by the largest top-level folders. The store keeps each file\'s last change, not every touch, so a commit sits in the highest band among the files whose last change it is; a commit whose files were all changed again later sits in “changed again”. Grey dust is the files, each at its last change.'),
      m.since ? h('li', {}, `The narrow strip at the left, before the dashed line, is time before ${longDay(m.since)}: only the earlier commits the graph needs are held there.`) : null,
      h('li', {}, 'Pick a star, and faint lines fan out to the commits made while its words stood. Amber marks the files last changed while words that have since been replaced stood, and not since. White is the path you asked for.')),
  ];
}

/** The files last changed while a replaced revision stood, and not since: the amber box in the panel. */
function lastChangedBox(v, s) {
  const top = s.areas.slice(0, 5);
  const cap = 400;
  return h('div', { class: 'stale' },
    h('p', {}, h('strong', {}, `${plural(s.files.length, 'file', 'files')} in the tree`), ` ${s.files.length === 1 ? 'was' : 'were'} last changed while these words stood, and not since${s.replacing ? `, leaving out ${s.replacing.short}, the commit that replaced the words` : ''}.`),
    s.files.length ? h('p', { class: 'muted' }, `${plural(s.commits.length, 'commit', 'commits')} made those last changes, ${span(s.firstDay, s.lastDay, longDay)}, in ${plural(s.areas.length, 'area', 'areas')}; the most in ${top.map((a) => `${a.area} (${n(a.files)})`).join(', ')}.`) : null,
    s.files.length ? h('details', {}, h('summary', {}, s.files.length === 1 ? 'The file' : `The ${n(s.files.length)} files`),
      h('ul', { class: 'paths' }, s.files.slice(0, cap).map((f) => h('li', {}, pickButton(f, f.path)))),
      s.files.length > cap ? h('p', { class: 'muted' }, `and ${n(s.files.length - cap)} more; the query lists them all.`) : null) : null,
    h('p', { class: 'muted' }, 'A file counts here only by where its last change was made. The store does not hold its earlier changes, and the graph does not show whether the file is wrong.'));
}

/** The words as committed, with each place the quoted phrase stands marked. */
function markedWords(text, phrase) {
  const parts = text.split(phrase);
  return parts.flatMap((p, k) => (k ? [h('mark', {}, phrase), p] : [p]));
}

/**
 * A finding about quoted words: the words, how long they have stood (from the query's row, and the page's own walk
 * over SUPERSEDES from the data), the revisions that carry them, and what the tree has, read outside the graph with
 * git, with the commands beside it. A card filled from query 22 carries the path the graph found (f.path): the
 * store itself holds what the tree has, as a NamedPath that LEFT_IN a commit, and git reads the same facts again.
 */
function inspectWordsFinding(card) {
  const v = card.revision, f = card.f, st = card.stood, carriers = card.carriers ?? [];
  const rows = Object.entries(f.values).map(([k, x]) => [k, Array.isArray(x) ? x.join(', ') : String(x)]);
  const found = f.path != null ? pathsTheTreeNoLongerHas(B).find((r) => r.head === v && r.namedPath.path === f.path) : null;
  return [
    h('p', { class: 'kind' }, f.path != null ? 'Finding · found by the graph, no phrase given' : 'Finding · words and the tree'),
    h('h2', {}, f.title),
    h('blockquote', { class: 'quoted' }, h('code', {}, f.phrase)),
    h('p', { class: 'finding-line' }, f.line),
    h('p', { class: 'muted' }, 'Every number and date in that line is filled from the row of the query beside this panel, run on the committed store.'),
    st ? h('p', {}, `Walking back over SUPERSEDES from the current words, the page finds the same: ${plural(st.carriers.length, 'revision carries', 'revisions carry')} the words, of ${n(st.revisionsOfTheRule)}, the first of them #${st.first.seq} of ${longDay(st.first.at)}, and ${plural(st.commits.length, 'commit was', 'commits were')} made while one of them stood${st.commits.length ? `, ${span(st.commits[0].day, st.commits[st.commits.length - 1].day, longDay)}` : ''}. Ringed in the sky.`) : null,
    h('ol', { class: 'hops' }, carriers.map((x) => h('li', {}, pickButton(x, `#${x.seq}`), ` ${longDay(x.at)}, by `, pickButton(x.introducedBy, x.introducedBy.short)))),
    found ? h('p', {}, 'The store holds the path these words name, ', h('code', {}, found.namedPath.path), ', as a NamedPath that is not in the tree. It left the tree in ', pickButton(found.left, found.left.short),
      ` on ${longDay(found.left.day)}`, found.last ? ['; the last commit that had the file is ', pickButton(found.last, found.last.short)] : null, '. ',
      found.after ? `Walking the data file's own rows, the page finds the same count as the query: ${n(found.after.length)} of the ${plural(found.commits.length, 'commit', 'commits')} made while the rule named the path have a first-parent line that goes back to that commit, so they were made after the file had left the tree.` : null) : null,
    f.tree ? h('div', { class: 'tree-read' },
      h('h3', {}, f.path != null ? 'The same facts, read again with git' : 'What the tree has, read outside the graph, with git'),
      h('p', {}, f.tree.says),
      f.path != null
        ? h('p', { class: 'muted' }, 'The importer read these facts from Git and wrote them into the store as (:Revision)-[:NAMES]->(:NamedPath)-[:LEFT_IN]->(:Commit); the query beside this panel reads them back with no phrase given. These are commands on a bare clone that read them again, and what they printed.')
        : [h('p', { class: 'muted' }, 'How long the words have stood is not how long the tree has lacked what they name. Where the tree changed after the words were written, the commands below give that commit and the commits made since.'),
          h('p', { class: 'muted' }, 'The store holds no file contents, so this part is not a query. These are the commands, on a bare clone, and what they printed.')],
      f.tree.read.map((r) => h('div', { class: 'git-read' }, h('pre', { class: 'cmd' }, r.command), h('pre', { class: 'out' }, r.output || '(no output)')))) : null,
    h('details', {}, h('summary', {}, 'The query\'s row, as exported'), facts(rows)),
    notFollowed(),
    h('details', { class: 'words' }, h('summary', {}, `The words, as committed (${v.decision.path}, ${ruleName(v)})`), h('pre', {}, markedWords(v.text, f.phrase))),
  ];
}

function inspectOutsideFinding(card) {
  if (card.f.phrase != null) return inspectWordsFinding(card);
  const v = card.revision, f = card.f, s = staleWork(v), under = commitsUnder(v);
  const rows = Object.entries(f.values).map(([k, x]) => [k, Array.isArray(x) ? x.join(', ') : String(x)]);
  // A finding about two texts at once: the card's number is the commits made while both stood.
  const w = f.withIndex != null ? B.revisions[f.withIndex] : null;
  const both = w ? commitsMadeUnderBoth(v, w) : null;
  return [
    h('p', { class: 'kind' }, 'Finding'),
    h('h2', {}, f.title),
    h('p', { class: 'finding-line' }, f.line),
    h('p', { class: 'muted' }, 'Every number and date in that line is filled from the one row of the query beside this panel, run on the committed store.'),
    s ? lastChangedBox(v, s)
      : w ? h('p', {}, `${plural(both.length, 'commit was', 'commits were')} made while both texts stood, ${ruleName(v)} in ${v.decision.path} and `, pickButton(w, `${ruleName(w)} in ${w.decision.path}`),
        `${both.length ? `, ${span(both[0].day, both[both.length - 1].day, longDay)}` : ''}: the number on the card. For context, ${plural(under.length, 'commit was', 'commits were')} made under the picked words in all; the fan in the sky reaches those.`)
        : h('p', {}, `The picked words, ${ruleName(v)} in ${v.decision.path}, are ${stateOf(v)}. ${plural(under.length, 'commit was', 'commits were')} made while they stood${under.length ? `, ${span(under[0].day, under[under.length - 1].day, longDay)}` : ''}; the fan in the sky reaches them.`),
    h('details', {}, h('summary', {}, 'The query\'s row, as exported'), facts(rows)),
    notFollowed(),
    h('details', { class: 'words' }, h('summary', {}, `The words, as committed (${v.decision.path}, ${ruleName(v)})`), h('pre', {}, v.text)),
  ];
}

function inspectRewrites() {
  const top = findings.rewrites.slice(0, 10), d = findings.rewrites[0].decision;
  return [
    h('p', { class: 'kind' }, 'Finding'),
    h('h2', {}, 'The most rewritten rules'),
    h('p', {}, 'A variable-length path over SUPERSEDES, from each rule\'s newest words back to its first, counts its revisions. These are the rules with the longest paths, as query 01 lists them.'),
    h('table', { class: 'days' },
      h('thead', {}, h('tr', {}, h('th', { scope: 'col' }, 'Rule'), h('th', { scope: 'col' }, 'Revisions'), h('th', { scope: 'col' }, 'From'), h('th', { scope: 'col' }, 'To'))),
      h('tbody', {}, top.map((r) => h('tr', {}, h('td', {}, pickButton(r.newest, `${r.file} · ${r.rule}`), r.stillInFile ? null : h('span', { class: 'muted' }, ' (no longer in the file)')),
        h('td', {}, n(r.revisions)), h('td', {}, shortDay(r.dates[0]) + ' ' + r.dates[0].slice(0, 4)), h('td', {}, shortDay(r.dates[r.dates.length - 1]) + ' ' + r.dates[r.dates.length - 1].slice(0, 4)))))),
    h('h3', {}, `Every revision of “${d.title}”`),
    h('ol', { class: 'hops' }, d.revisions.map((v) => h('li', {}, pickButton(v, `#${v.seq}`), ` ${longDay(v.at)}, by `, pickButton(v.introducedBy, v.introducedBy.short), h('span', { class: 'muted' }, ` ${v.introducedBy.subject}`)))),
    notFollowed(),
  ];
}

function inspectNamed() {
  const rows = findings.named;
  return [
    h('p', { class: 'kind' }, 'Finding'),
    h('h2', {}, 'Rules older than the files they name'),
    h('p', {}, `${plural(rows.length, 'pair', 'pairs')}: a current rule whose words contain the path of a file in the tree, and that file was last changed after the words were written. The rule may still be right: the file changed and the words did not.`),
    h('p', { class: 'muted' }, 'In the sky, a thin line joins each rule to the file it names. It is a match of the path in the rule\'s text, not a relationship in the store.'),
    h('ul', { class: 'paths named' }, rows.map(({ revision: v, file: f }) => h('li', {}, pickButton(v, `${v.decision.path} · ${v.decision.title}`),
      h('span', { class: 'muted' }, ` words from ${longDay(v.at)}, names `), pickButton(f, f.path),
      h('span', { class: 'muted' }, `, last changed ${longDay(f.last.day)} by `), pickButton(f.last, f.last.short)))),
    notFollowed(),
  ];
}

function inspectOutsideRevision(v) {
  const d = v.decision, under = commitsUnder(v), stale = staleWork(v);
  const before = under.filter((c) => !c.inScope).length;
  const twins = B.revisions.filter((x) => x !== v && x.introducedBy === v.introducedBy);
  return [
    h('p', { class: 'kind' }, `Rule revision · ${stateOf(v)}`),
    h('h2', {}, h('code', {}, `${d.title} #${v.seq}`)),
    h('p', { class: 'muted' }, `A heading of ${d.path}; key `, h('code', {}, d.key)),
    facts([
      ['Entered the file', [`${longDay(v.at)}, by `, pickButton(v.introducedBy, v.introducedBy.short)]],
      ['State', v.isHead ? `Current: these are the words at ${B.meta.builtFrom.slice(0, 7)}`
        : v.supersededBy ? ['Replaced on ', longDay(v.supersededBy.at), ' by ', pickButton(v.supersededBy, `#${v.supersededBy.seq}`)]
          : `The heading is not in ${d.path} at ${B.meta.builtFrom.slice(0, 7)}${d.endedAt ? `; the next state of the instruction files without it was first seen on ${longDay(d.endedAt)}` : ''}.`],
      ['States that held it', n(v.briefs.length)],
      ['Commits made under it', under.length ? `${n(under.length)}, ${span(under[0].day, under[under.length - 1].day, longDay)}${before ? `; ${n(before)} of them before the scope` : ''}` : 'none in this store'],
      twins.length && ['Same commit also brought', h('ul', { class: 'twins' }, twins.slice(0, 6).map((t) => h('li', {}, pickButton(t, `${t.decision.path} · ${ruleName(t)}`))),
        twins.length > 6 ? h('li', { class: 'muted' }, `and ${n(twins.length - 6)} more`) : null)],
    ]),
    stale ? lastChangedBox(v, stale) : null,
    h('details', { class: 'words', open: true }, h('summary', {}, 'The words, as committed'), h('pre', {}, v.text)),
  ];
}

function inspectOutsideCommit(c) {
  const inForce = revisionsInForce(c), shown = c.files.slice(0, 200);
  return [
    h('p', { class: 'kind' }, ['Commit', c.docsOnly ? ' · documentation only' : '', c.inScope ? '' : ' · before the scope'].join('')),
    h('h2', {}, h('code', {}, c.short), ' ', c.subject),
    facts([
      ['Committed', `${c.at.replace('T', ' ').replace('Z', ' UTC')} (committer's day ${c.day})`],
      ['Subject', `${c.subject ? `“${c.subject}”. ` : 'Not kept. '}Only a conventional-commit prefix and a pull-request number are kept, because the other words of a subject can name a person. The full subject is on GitHub.`],
      ['Made under', c.brief ? `${c.brief.id}, which held ${plural(c.brief.revisions.length, 'revision', 'revisions')}` : 'no instruction file in its first parent\'s tree'],
      ['Changed', c.fileCount ? `${plural(c.fileCount, 'path', 'paths')} against its first parent` : 'no paths against its first parent (a merge or an empty commit)'],
      ['Last change of', plural(c.files.length, 'file in the tree', 'files in the tree')],
      ['On GitHub', ghCommit(c)],
    ]),
    inForce.length ? h('div', {}, h('h3', {}, 'Newest revisions in force'),
      h('ul', { class: 'paths' }, inForce.slice(0, 5).map((v) => h('li', {}, pickButton(v, `${v.decision.path} · ${ruleName(v)}`), h('span', { class: 'muted' }, ` ${longDay(v.at)}`)))),
      inForce.length > 5 ? h('p', { class: 'muted' }, `and ${n(inForce.length - 5)} older; the thin lines in the sky reach all of them.`) : null) : null,
    c.files.length ? h('details', { open: c.files.length <= 12 }, h('summary', {}, `Files whose last change it is (${n(c.files.length)})`),
      h('ul', { class: 'paths' }, shown.map(({ file }) => h('li', {}, pickButton(file, file.path)))),
      c.files.length > shown.length ? h('p', { class: 'muted' }, `and ${n(c.files.length - shown.length)} more; the query lists them all.`) : null) : null,
    h('p', { class: 'muted' }, 'The store keeps each file\'s last change only, so the files this commit changed that were changed again later are not listed.'),
  ];
}

function inspectOutsideFile(f) {
  const last = f.last, inForce = last ? revisionsInForce(last) : [];
  const now = inForce.map((v) => ({ v, k: rewritesSince(v) }));
  const current = now.filter((x) => x.k === 0).length, ended = now.filter((x) => x.k == null).length, since = now.length - current - ended;
  const word = (x) => (x.k == null ? 'rule no longer in the file' : x.k === 0 ? 'still the current words' : `${plural(x.k, 'rewrite', 'rewrites')} since`);
  return [
    h('p', { class: 'kind' }, 'File · in the tree'),
    h('h2', {}, h('code', { class: 'path' }, f.path)),
    facts([
      ['Area', f.area],
      last && ['Last change', [pickButton(last, last.short), ` ${longDay(last.day)}, ${last.subject}`]],
      last && ['Made under', last.brief ? `${last.brief.id}, which held ${plural(last.brief.revisions.length, 'revision', 'revisions')}` : 'no instruction file in the tree'],
    ]),
    inForce.length ? h('div', {},
      h('p', {}, `Of the ${plural(inForce.length, 'revision', 'revisions')} in force at its last change, ${n(current)} ${current === 1 ? 'is' : 'are'} still the current words, ${n(since)} ${since === 1 ? 'was' : 'were'} rewritten since, and ${plural(ended, 'rule is', 'rules are')} no longer in the files.`),
      h('h3', {}, 'Newest revisions in force at its last change'),
      h('ul', { class: 'paths' }, now.slice(0, 8).map((x) => h('li', {}, pickButton(x.v, `${x.v.decision.path} · ${ruleName(x.v)}`), h('span', { class: 'muted' }, ` ${shortDay(x.v.at)} ${x.v.at.slice(0, 4)}: ${word(x)}`)))),
      inForce.length > 8 ? h('p', { class: 'muted' }, `and ${n(inForce.length - 8)} older; the query lists them all.`) : null) : null,
    h('p', { class: 'muted' }, 'This is lineage: what was in the instruction files when the file last changed. It does not pick out the rules that bear on this file, and the store does not hold the file\'s earlier changes.'),
  ];
}

// ---- Search and the list of rules ----------------------------------------------------------------

function fillSearchList() {
  const list = $('#find-list');
  const opts = [...B.files.map((f) => f.path), ...B.revisions.map((v) => v.id)];
  list.replaceChildren(...opts.map((o) => h('option', { value: o })));
  const example = B.outside ? (B.files.find((f) => f.path === '.github/workflows/ci.yml') ?? B.files.find((f) => f.path === 'README.md') ?? B.files[0])?.path : 'demo/constellate-loop.rl';
  $('#find').placeholder = example ? `for example ${example}` : '';
  $('#find').value = ''; $('#find-msg').textContent = '';
}

function setupSearch() {
  const input = $('#find');
  /* The listeners below read B, the dataset on screen, when they run. */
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
  const groups = new Map(B.groups.map(([p]) => [p, []]));
  for (const d of B.decisions) { if (!groups.has(d.path)) groups.set(d.path, []); groups.get(d.path).push(d); }
  const box = $('#rules-list');
  box.replaceChildren();
  // An outside rule's key is its file and heading line; the list shows the heading, under its file.
  const name = (d) => (B.outside ? d.title : d.key);
  for (const [path, ds] of groups) {
    if (!ds.length) continue;
    box.append(h('h3', {}, path), h('ul', {}, ds.map((d) => h('li', {}, h('span', { class: 'rk' + (d.ended ? ' ended' : ''), title: d.ended ? 'No longer in the file' : null }, name(d)), ' ',
      d.revisions.map((v) => h('button', { type: 'button', class: 'rev' + (v.isHead ? '' : ' old'), 'data-rev': v.id,
        title: `${v.id}, ${shortDay(v.at)}${B.outside ? ' ' + v.at.slice(0, 4) : ''}, ${v.isHead ? 'current' : v.supersededBy ? 'replaced' : 'no longer in the file'}`, onclick: () => pickBuild(v) }, `#${v.seq}`))))));
  }
  $('#rules-sum').textContent = `All ${n(B.decisions.length)} rules and their ${n(B.revisions.length)} revisions, as a list`;
}

// ---- Tooltip -------------------------------------------------------------------------------------

/** What the pointer is over, in words: what kind of mark it is, its facts, what the mark means, what a click does. */
function tipParts(o) {
  const hhmm = (iso) => (iso ? iso.slice(11, 16) : '');
  if (B.outside && ['commit', 'revision', 'brief', 'file', 'region'].includes(o.kind)) return outsideTipParts(o);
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
    // In the replay, the state and the words it had at the moment on screen, as the event log recorded them.
    const r = loopView?.scene().revisions.get(o) ?? p;
    const said = r.basis === 'user-stated' && r.state === 'approved';
    const seq = o.decision ? o.decision.revisions.indexOf(o) + 1 : 0;
    const by = said ? wordedBy(LP, o) : null;
    return { kind: said ? (by ? `Rule · approved by you · proposed by ${by.props.role ?? 'a session'}` : 'Rule · approved') : r.state === 'superseded' ? 'Rule · replaced' : r.state === 'proposed' ? (seq > 1 ? 'Rule · proposed, waits for approval' : 'Rule · an assumption, not approved') : `Rule · ${r.state}`,
      title: `${o.decision?.props.key ?? 'revision'} R${seq}`, body: r.text,
      facts: [r.at ? `${said ? 'approved' : r.state === 'superseded' ? 'replaced' : 'recorded'} at ${hhmm(r.at)} UTC` : null],
      what: 'A rule’s words at one moment. An agent can propose words; only the owner’s approval makes them the rule.', act: 'Click to read its record.' };
  }
  if (o.label === 'Interaction') return { kind: 'The approved sentence', body: `“${p.text}”`, facts: [p.at ? `recorded at ${hhmm(p.at)} UTC` : null],
    what: 'The sentence the owner approved, kept word for word. The approved rule is made from it.', act: 'Click to read its record.' };
  if (o.label === 'Artifact') return { kind: 'File version', title: p.path, facts: [o.session ? `written by the ${o.session.props.role} session` : null],
    what: 'One version of a file that a session wrote.', act: 'Click to read its record.' };
  if (o.label === 'Check') return { kind: p.passed ? 'Check · passed' : 'Check · failed', title: `${p.rowCount} rows arrived`,
    facts: [(p.missing || []).length ? `row ${p.missing.join(', ')} missing` : 'none missing'],
    what: 'A test result, tied to the file version it ran against.', act: 'Click to read its record.' };
  if (o.label) return { kind: o.label, title: p.role ?? p.path ?? p.key ?? '' };
  return null;
}

/** The same explanations, worded for an outside store: instruction files, each file's last change only. */
function outsideTipParts(o) {
  const year = (iso) => `${shortDay(iso)} ${iso.slice(0, 4)}`;
  if (o.kind === 'commit') {
    const rules = o.brief ? revisionsInForce(o).length : 0;
    return { kind: ['Commit', o.docsOnly ? ' · documentation only' : '', o.inScope ? '' : ' · before the scope'].join(''),
      title: `${o.short} · ${year(o.at)}`, body: o.subject,
      facts: [o.fileCount ? plural(o.fileCount, 'path changed', 'paths changed') : 'lists no changed paths',
        `the last change of ${plural(o.files.length, 'file', 'files')} in the tree`,
        o.brief ? `${plural(rules, 'rule revision', 'rule revisions')} in the instruction files when it was made` : 'made with no instruction file in the tree'],
      what: 'One point is one commit, in the highest band among the files whose last change it is. A ring changed only documentation; “changed again” holds commits whose files all changed later.',
      act: 'Click to follow it up to the words in force when it was made.' };
  }
  if (o.kind === 'revision') {
    const under = commitsUnder(o).length, stale = staleWork(o);
    return { kind: `Rule · ${o.isHead ? 'current words' : o.supersededBy ? 'replaced words' : 'no longer in the file'}`, title: `${o.decision.title} #${o.seq}`, body: o.decision.path,
      facts: [`in the file from ${year(o.at)}`, `${plural(under, 'commit', 'commits')} made while these words stood`],
      warn: stale && stale.files.length ? `${plural(stale.files.length, 'file', 'files')} last changed while these words stood, and not since` : null,
      what: 'A star is a rule’s words at one moment. Filled is current; hollow and struck through is replaced, or the newest revision of a rule no longer in the file. Its size is the number of commits made under it.',
      act: 'Click to light everything made under these words.' };
  }
  if (o.kind === 'brief') {
    return { kind: 'Instruction files', title: `${o.id} · ${year(o.at)}`,
      facts: [`${plural(o.revisions.length, 'rule revision', 'rule revisions')} in force`, `${plural(o.commits.length, 'commit', 'commits')} made under it`],
      what: 'A diamond on the horizon is the instruction files as they stood at one commit. Their words stood until the next diamond.',
      act: 'Click to open the commit that first carried it.' };
  }
  if (o.kind === 'file') {
    return { kind: 'File', title: o.path, facts: [o.last ? `last changed ${year(o.last.at)} by ${o.last.short}` : null],
      what: 'A speck of dust is one file in the tree, placed at its last change. The store keeps no earlier change.',
      act: 'Click to see the words in force at its last change.' };
  }
  const when = o.day ? `${year(o.day)}: ${plural(o.dayCount.n, 'commit', 'commits')} that day` : null;
  if (o.region === 'rule') return { kind: 'Rule row', title: o.decision.title, body: o.decision.path,
    facts: [`${plural(o.decision.revisions.length, 'revision', 'revisions')} of its words${o.decision.ended ? '; no longer in the file' : ''}`, when],
    what: 'Each star on this row is this rule’s words at one moment. An arrow runs from replaced words to the words that replaced them.' };
  if (o.region === 'horizon') return { kind: 'The horizon', title: 'Rules above, work below', facts: [when],
    what: 'Each diamond is a commit that changed an instruction file. Time runs from left to right.' };
  if (o.region === 'merges') return { kind: 'Row', title: 'Commits that list no changed paths', facts: [when],
    what: 'Merges and empty commits sit just under the horizon. They never count as documentation only.' };
  if (o.region === 'band') return { kind: 'Area', title: `${o.band.label} · ${o.band.note}`,
    facts: [`${plural(o.commits, 'commit', 'commits')} and ${plural(o.files, 'file', 'files')} drawn here`, when],
    what: o.band.later ? 'This store keeps only each file’s last change, so these commits have no area in it.' : 'A commit sits in the highest band among the files whose last change it is.' };
  if (o.region === 'axis') return { kind: 'Day', title: longDay(o.day),
    facts: [plural(o.dayCount.n, 'commit', 'commits'), o.dayCount.n ? `${n(o.dayCount.d)} changed only documentation (${pct(o.dayCount.d, o.dayCount.n)}%)` : null],
    what: 'Days are in UTC.' };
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
  const alsoView = (p) => (view.outside ? Q.fromFile(QO, p, `${p}, on ${view.store}.`) : Q.fromFile(QF, p, 'The same question per area: code and test files made under the replaced revision.'));
  if (view.also?.length) file.append(h('br'), 'Also: ', ...view.also.map((p, i) => [i ? h('br') : '', h('button', { type: 'button', class: 'linkish', onclick: () => renderCypher(alsoView(p)) }, p)]).flat().filter(Boolean));
  // The query runs in the page when the live box can fill a copy of its store: this project's two stores, and an
  // outside store that holds a whole history. Any other outside query runs on its .rl file with the binary.
  const runsHere = setOfStore(view.store) != null;
  $('#cy-run').hidden = !runsHere;
  $('#cy-live-note').hidden = runsHere;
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
  // A mode lights the drawing at the end of the recording: from an earlier moment, it goes to the end first.
  document.querySelectorAll('#loop-modes button').forEach((b) => b.addEventListener('click', () => {
    pauseReplay();
    state.loopMode = b.dataset.mode; state.loopSelected = null;
    if (state.loopIndex !== LT.last) setLoopIndex(LT.last, 'sweep', 'mode'); else refreshLoop('mode');
  }));
}

// ---- The replay: the recorded run, moment by moment ------------------------------------------------
// The clock steps through the moments the store recorded (LT.moments), in order. The waits between them are
// shortened to a fixed beat, and held longer at a story step; every time on screen is a recorded time.

const STEP_MS = 700, HOLD_MS = 2600;
const replay = { playing: false, timer: 0, opened: false };
const hms = (iso) => (iso ? iso.slice(11, 19) : '');
const stepAt = (i) => LT.steps.find((s) => s.index === i && i >= 0) ?? null;
const roleOf = (s) => s?.props.role ?? 'unnamed';
const revName = (v) => `revision ${v.decision ? v.decision.revisions.indexOf(v) + 1 : '?'} of ${v.decision?.props.key ?? 'a rule'}`;
const missingOf = (c) => ((c.props.missing || []).length ? `row ${c.props.missing.join(', ')} missing` : 'none missing');
/** Whole minutes between two recorded times, from their exact keys. */
const minutesBetween = (a, b) => Math.round((Date.parse(timeKey(b).slice(0, 23) + 'Z') - Date.parse(timeKey(a).slice(0, 23) + 'Z')) / 60000);

function setupReplay() {
  fill($('#rp-steps'), LT.steps.filter((s) => s.index >= 0).map((s) => h('button', { type: 'button', 'data-step': s.id, 'aria-pressed': 'false',
    onclick: () => { pauseReplay(); state.loopSelected = null; setLoopIndex(s.index, s.index > state.loopIndex ? 'fast' : 'none'); } }, s.name)));
  $('#rp-play').addEventListener('click', () => (replay.playing ? pauseReplay(true) : playReplay(true)));
  $('#rp-start').addEventListener('click', () => { pauseReplay(); state.loopSelected = null; setLoopIndex(0, 'none'); });
  $('#rp-end').addEventListener('click', () => { pauseReplay(); state.loopSelected = null; setLoopIndex(LT.last, 'sweep'); });
  const clock = $('#rp-clock');
  clock.max = String(LT.last);
  clock.addEventListener('input', () => {
    pauseReplay(); state.loopSelected = null;
    const i = Number(clock.value);
    setLoopIndex(i, i === state.loopIndex + 1 ? 'play' : i > state.loopIndex ? 'fast' : 'none');
  });
  const first = LT.moments[0], last = LT.moments[LT.last];
  const unplaced = new Set(LT.unplaced.filter((x) => x.node).map((x) => x.node)).size;
  $('#rp-note').textContent = `The clock steps through the ${n(LT.moments.length)} moments the store recorded, in order, from ${hms(first.at)} to ${hms(last.at)} UTC on ${longDay(first.at)}; `
    + 'the waits between them are shortened. Each mark appears at the time the store recorded for it.'
    + (unplaced ? ` ${plural(unplaced, 'mark has', 'marks have')} no recorded time and ${unplaced === 1 ? 'appears' : 'appear'} only at the end.` : '');
}

/** Moves the clock to moment i. how: the way new marks arrive (see loopview.js). say: what the status line says. */
function setLoopIndex(i, how, say = 'moment') {
  state.loopIndex = Math.max(0, Math.min(LT.last, i));
  loopView.setState({ index: state.loopIndex, how });
  refreshLoop(say);
}

// byPerson: the Play button was pressed. Only then does the page scroll the sky into view; the replay that starts
// by itself when the sky is first seen leaves the page where the reader put it.
function playReplay(byPerson = false) {
  replay.playing = true;
  state.loopSelected = null;
  if (state.loopIndex >= LT.last) setLoopIndex(0, 'play', null);
  else refreshLoop(null);
  announce(`Playing the recording from ${hms(LT.moments[state.loopIndex].at)} UTC.`);
  const sky = $('#loopsky'), box = sky.getBoundingClientRect();
  if (byPerson && box.height <= window.innerHeight && (box.top < 0 || box.bottom > window.innerHeight)) sky.scrollIntoView({ block: 'nearest', behavior: still() ? 'auto' : 'smooth' });
  scheduleReplay();
}
function scheduleReplay() {
  clearTimeout(replay.timer);
  replay.timer = setTimeout(() => {
    if (!replay.playing) return;
    if (document.hidden) { scheduleReplay(); return; }      // a background tab keeps its place
    const next = state.loopIndex + 1;
    if (next >= LT.last) replay.playing = false;
    setLoopIndex(next, 'play', stepAt(next) || next >= LT.last ? 'moment' : null);
    if (replay.playing) scheduleReplay();
  }, stepAt(state.loopIndex) ? HOLD_MS : STEP_MS);
}
function pauseReplay(say = false) {
  if (!replay.playing) return;
  replay.playing = false;
  clearTimeout(replay.timer);
  refreshLoop(null);
  if (say) announce(`Paused at ${hms(LT.moments[state.loopIndex].at)} UTC.`);
}

/** The first time the loop view is shown, the replay plays once from the start, unless nothing may move. */
function openLoop() {
  if (replay.opened) return;
  replay.opened = true;
  if (still()) { setLoopIndex(LT.last, 'none', 'mode'); return; }
  setLoopIndex(0, 'play', null);
  whenSeen($('#loopsky'), () => { if (!replay.playing && state.loopIndex === 0 && !still()) playReplay(); });
}

/** Runs fn once, when a good part of el is on screen in a visible tab: a replay nobody can see tells nothing. */
function whenSeen(el, fn) {
  let seen = false, done = false;
  const run = () => {
    if (done || !seen || document.hidden) return;
    done = true; io.disconnect(); document.removeEventListener('visibilitychange', run);
    fn();
  };
  const io = new IntersectionObserver((es) => { seen = es[es.length - 1].isIntersecting; run(); }, { threshold: 0.35 });
  io.observe(el);
  document.addEventListener('visibilitychange', run);
}

/** One or two plain sentences for what the moment on screen recorded, built from the recorded values. */
function momentText(sc) {
  const step = stepAt(sc.index);
  if (step) return stepText(step, sc);
  const out = [];
  const prev = sc.index > 0 ? LT.moments[sc.index - 1] : null;
  const gap = prev ? minutesBetween(prev.at, sc.at) : 0;
  for (const x of sc.arrived) {
    const v = x.node;
    if (x.kind === 'session') {
      const task = LP.outs(v, 'WORKS_ON')[0];
      out.push(`The ${roleOf(v)} session started${task?.props.goal ? ` on the task “${task.props.goal}”` : ''}.`);
    } else if (x.kind === 'revision') {
      const by = LP.outs(v, 'PROPOSED_BY')[0], r = x.record ?? {}, first = v.decision?.revisions.indexOf(v) === 0;
      out.push(first && r.basis === 'agent-inferred' ? `The ${roleOf(by)} session proposed ${revName(v)}, an assumption nobody approved.`
        : `The ${roleOf(by)} session proposed ${revName(v)}.`);
    } else if (x.kind === 'delivery') {
      const basis = x.session.received.find((y) => y.packet === x.packet)?.delivery.basis;
      out.push(`The ${roleOf(x.session)} session received ${revName(x.revision)}${basis ? ` (${basis})` : ''}.`);
    }
    else if (x.kind === 'artifact') out.push(`The ${roleOf(v.session)} session wrote ${v.props.path}.`);
    else if (x.kind === 'check') out.push(`The check of ${LP.outs(v, 'CHECKED_AGAINST')[0]?.props.path ?? 'a file'} ${v.props.passed ? 'passed' : 'failed'}: ${v.props.rowCount} rows arrived, ${missingOf(v)}.`);
    else if (x.kind === 'words') out.push(`The owner's answer was recorded: “${v.props.text}”`);
    else if (x.kind === 'state' && x.record.state === 'approved') out.push(`The owner approved it, and it became ${revName(v)}.`);
    else if (x.kind === 'state' && x.record.state === 'superseded') out.push(`${revName(v)[0].toUpperCase()}${revName(v).slice(1)} is replaced.`);
  }
  if (gap >= 10 && out.length) out[0] = `${n(gap)} minutes later, ${out[0][0].toLowerCase()}${out[0].slice(1)}`;
  return out.join(' ');
}

/** The sentences of a story step, from the recorded values of that moment. */
function stepText(step, sc) {
  const v = LT.changed, rec = sc.revisions.get(v);
  if (step.id === 'proposal') {
    const by = LP.outs(v, 'PROPOSED_BY')[0], evidence = LP.outs(v, 'SUPPORTED_BY')[0];
    const old = v.decision.revisions[v.decision.revisions.indexOf(v) - 1], oldRec = old ? sc.revisions.get(old) : null;
    return `The ${roleOf(by)} session proposed a new revision of ${v.decision.props.key}${evidence ? `, with the ${evidence.props.passed ? 'passing' : 'failed'} check as its evidence: ${evidence.props.rowCount} rows arrived, ${missingOf(evidence)}` : ''}. `
      + `It waits for the owner${oldRec && oldRec.state === 'proposed' && oldRec.basis === 'agent-inferred' ? `; until then the rule is still revision ${n(v.decision.revisions.indexOf(old) + 1)}, an assumption nobody approved` : ''}.`;
  }
  if (step.id === 'approval') {
    const held = sc.stale.filter((x) => x.decision === v.decision);
    const oldName = held[0] ? revName(held[0].replaced).replace(/ of .*$/, '') : 'the replaced revision';
    return `The owner approved one sentence, and it became ${revName(v)}: “${rec?.text ?? v.props.text}” `
      + `${plural(held.length, 'session', 'sessions')} received the replaced ${oldName} and nothing newer${held.length ? `: ${held.map((x) => roleOf(x.session)).join(' and ')}, marked in amber` : ''}.`;
  }
  const p = LP.paths.find((x) => x.check === LT.passing);
  if (!p) return '';
  const after = timeKey(p.session.props.started) > LT.approval.key;
  return `The ${roleOf(p.session)} session${after ? ', started after the approval,' : ''} received ${revName(p.revision)} and wrote ${p.artifact.props.path}. `
    + `Its check passed: ${p.check.props.rowCount} rows arrived, ${missingOf(p.check)}.`;
}

/** One sentence for the screen reader at a moment. */
function momentLine(sc) {
  const step = stepAt(sc.index), when = `${hms(sc.at)} UTC`;
  if (step) {
    const v = LT.changed;
    if (step.id === 'proposal') return `Step ${step.name}, ${when}: the ${roleOf(LP.outs(v, 'PROPOSED_BY')[0])} session proposed a new revision of ${v.decision.props.key}, and it waits for the owner.`;
    if (step.id === 'approval') return `Step ${step.name}, ${when}: the owner approved one sentence, and ${plural(sc.stale.length, 'session', 'sessions')} received the replaced revision.`;
    const p = LP.paths.find((x) => x.check === LT.passing);
    return `Step ${step.name}, ${when}: the ${roleOf(p?.session)} session received ${p ? revName(p.revision) : 'the new revision'}, and its check passed with ${p?.check.props.rowCount} rows.`;
  }
  const first = momentText(sc).split(/(?<=[.”])\s/)[0];
  return `${sc.index === 0 ? 'Start of the recording, ' : ''}${when}: ${first}`;
}

/** The controls, the caption and the facts a test reads off the canvas, for the moment on screen. */
function showReplay(sc) {
  const step = stepAt(sc.index);
  const play = $('#rp-play');
  play.textContent = replay.playing ? 'Pause' : sc.atEnd ? 'Play again' : sc.index === 0 ? 'Play the recording' : 'Play from here';
  play.setAttribute('aria-pressed', String(replay.playing));
  const reached = [...LT.steps].reverse().find((s) => s.index >= 0 && s.index <= sc.index);
  document.querySelectorAll('#rp-steps button').forEach((b) => {
    b.setAttribute('aria-pressed', String(step?.id === b.dataset.step));
    b.classList.toggle('reached', !!reached && LT.steps.findIndex((s) => s.id === b.dataset.step) <= LT.steps.indexOf(reached));
  });
  $('#rp-start').disabled = sc.index === 0;
  $('#rp-end').disabled = sc.atEnd;
  const clock = $('#rp-clock');
  clock.value = String(sc.index);
  clock.setAttribute('aria-valuetext', `${hms(sc.at)} UTC, ${step ? step.name : `moment ${sc.index + 1} of ${LT.moments.length}`}`);
  $('#rp-time').textContent = `${hms(sc.at)} UTC · moment ${n(sc.index + 1)} of ${n(LT.moments.length)}`;
  $('#rp-head').textContent = step ? step.name : sc.atEnd ? 'The end of the recording' : `${hms(sc.at)} UTC`;
  $('#rp-text').textContent = momentText(sc);
  $('#rp-caption').classList.toggle('step', !!step);
  $('#loop-modes').classList.toggle('waiting', !sc.atEnd);
  // What is on screen, for anyone who reads the page's markup (and for the browser check).
  const c = $('#loopsky').dataset;
  c.moment = String(sc.index); c.at = sc.at ?? ''; c.step = step?.id ?? '';
  c.sessions = sc.sessions.map(roleOf).join(',');
  c.checks = sc.checks.map((x) => `${x.props.rowCount}:${x.props.passed ? 'passed' : 'failed'}`).join(',');
  c.stale = sc.stale.map((x) => roleOf(x.session)).join(',');
  c.rules = [...sc.revisions].map(([v, r]) => `${v.decision?.props.key ?? '?'} R${v.decision ? v.decision.revisions.indexOf(v) + 1 : '?'}:${r?.state ?? 'unknown'}`).join(',');
  c.files = sc.artifacts.map((a) => `${a.props.path}:${roleOf(a.session)}`).join(',');
  c.words = sc.visible.has(LP.of('Interaction')[0]) ? 'yes' : 'no';
  c.path = sc.path && sc.atEnd ? 'yes' : 'no';
}

function inspectLoopMoment(sc) {
  const step = stepAt(sc.index);
  const markName = (x) => (x.kind === 'session' ? `${roleOf(x.node)} session` : x.kind === 'delivery' ? `${roleOf(x.session)} received ${revName(x.revision)}`
    : x.kind === 'revision' ? `${revName(x.node)}, ${x.record?.state ?? 'recorded'}` : x.kind === 'state' ? `${revName(x.node)}, ${x.record.state === 'superseded' ? 'replaced' : x.record.state}`
      : x.kind === 'artifact' ? `${x.node.props.path} (${roleOf(x.node.session)})` : x.kind === 'check' ? `check, ${x.node.props.rowCount} rows` : x.kind === 'words' ? 'the approved sentence' : x.kind);
  const placed = sc.arrived.filter((x) => ['session', 'delivery', 'revision', 'state', 'artifact', 'check', 'words'].includes(x.kind));
  const eventLine = (e) => h('li', {}, h('code', {}, `${e.seq}`), ` ${hms(e.at)} · ${e.kind ?? 'not reported'}${e.session ? ` · ${roleOf(e.session)}` : ''}`);
  return [
    h('p', { class: 'kind' }, 'The recording, moment by moment'),
    h('h2', {}, `${step ? `${step.name} · ` : ''}${hms(sc.at)} UTC`),
    facts([
      ['Recorded at', `${sc.at.replace('T', ' ').replace('Z', ' UTC')}`],
      ['Placed by', h('ul', { class: 'twins' }, placed.map((x) => h('li', {}, `${markName(x)}: `, h('code', {}, x.source))))],
      ['On screen', `${plural(sc.sessions.length, 'session', 'sessions')}, ${plural(sc.revisions.size, 'rule revision', 'rule revisions')}, ${plural(sc.deliveries.length, 'delivery', 'deliveries')}, ${plural(sc.artifacts.length, 'file version', 'file versions')}, ${plural(sc.checks.length, 'check', 'checks')}`],
    ]),
    h('details', {}, h('summary', {}, `The event log by then: ${n(sc.events.length)} of ${plural(LT.events.length, 'entry', 'entries')}`),
      h('ul', { class: 'paths' }, sc.events.map(eventLine))),
    h('p', { class: 'muted' }, 'The three buttons under the drawing light the end of the recording. The Cypher below asks the store what it had recorded by this moment.'),
  ];
}

function fillLoopNodes() {
  const nodes = loopView.drawnNodes();
  const name = (x) => x.label === 'Session' ? `${x.props.role} session` : x.label === 'Artifact' ? `${x.props.path} (${x.session?.props.role ?? ''})`
    : x.label === 'Check' ? `${x.props.passed ? 'Passed' : 'Failed'} check, ${x.props.rowCount} rows` : x.label === 'Interaction' ? 'The approved sentence'
    : x.label === 'Revision' ? `${x.decision?.props.key ?? 'revision'} R${(x.decision?.revisions.indexOf(x) ?? -1) + 1}, ${x.props.state}` : x.label;
  $('#loop-nodes').replaceChildren(...nodes.map((x) => h('li', {}, h('button', { type: 'button', 'data-node': x.id, onclick: () => pickLoop(x) }, name(x)))));
}

function pickLoop(node, via = null) {
  pauseReplay();
  state.loopSelected = node || null;
  // A mark the store had not recorded yet at the moment on screen: go to the end, where it is.
  if (node && !loopView.scene().visible.has(node)) setLoopIndex(LT.last, 'sweep', 'mode'); else refreshLoop('mode');
  if (node) reveal(via);
}

/** say: 'mode' (the status line names the pick or the mode), 'moment' (it says the moment), or null (it is left as it is). */
function refreshLoop(say = 'mode') {
  loopView.setState({ selected: state.loopSelected, mode: state.loopMode });
  const sc = loopView.scene();
  showReplay(sc);
  document.querySelectorAll('#loop-modes button').forEach((b) => b.setAttribute('aria-pressed', String(sc.atEnd && !state.loopSelected && b.dataset.mode === state.loopMode)));
  document.querySelectorAll('#loop-nodes button').forEach((b) => b.setAttribute('aria-current', String(Number(b.dataset.node) === state.loopSelected?.id)));
  if (state.view !== 'loop') return;
  const box = $('#inspector');
  const s = state.loopSelected;
  if (say === 'moment' && !s) announce(momentLine(sc));
  else if (say === 'mode' || (say && s)) {
    announce(s ? `${s.label === 'Interaction' ? 'The approved sentence' : s.label}${s.props.role ? ' ' + s.props.role : s.props.path ? ' ' + s.props.path : s.props.key ? ' ' + s.props.key : ''}.`
      : sc.atEnd ? { path: 'The white path, from the passing check to the approved sentence.', stale: 'Who held the replaced rule.', proof: 'The whole proof.' }[state.loopMode] : momentLine(sc));
  }
  if (s) { fill(box, inspectLoopNode(s)); renderCypher(Q.loopNode(s)); return; }
  if (!sc.atEnd) {
    fill(box, inspectLoopMoment(sc));
    const step = stepAt(sc.index);
    renderCypher(Q.loopMoment(sc.at, step?.name));
    return;
  }
  const files = { path: 'demo/queries/02-path-to-your-words.cypher', stale: 'demo/queries/01-stale-work.cypher', proof: 'demo/queries/03-full-proof.cypher' };
  const titles = { path: 'From the passing check back to the sentence you approved.', stale: 'Who still holds the replaced rule, what they made, and how its check went.', proof: 'The whole proof in one query.' };
  fill(box, inspectLoopMode(state.loopMode));
  renderCypher(Q.fromFile(QF, files[state.loopMode], titles[state.loopMode]));
}

const loopPick = (x, text) => h('button', { type: 'button', class: 'linkish', onclick: () => pickLoop(x) }, text);

function inspectLoopMode(mode) {
  const p = LP.paths[0];
  const failed = LP.of('Check').find((c) => c.props.passed === false);
  const pathPart = p ? [
    h('h2', {}, 'From the passing check to the approved sentence'),
    h('ol', { class: 'hops' },
      h('li', {}, loopPick(p.check, `Check passed, ${p.check.props.rowCount} rows`)),
      h('li', {}, 'against ', loopPick(p.artifact, p.artifact.props.path)),
      h('li', {}, 'written by the ', loopPick(p.session, `${p.session.props.role} session`)),
      h('li', {}, `which received a packet (${p.session.received.find((x) => x.packet === p.packet)?.delivery.basis ?? 'delivery not reported'})`),
      h('li', {}, 'holding ', loopPick(p.revision, `the ${p.revision.props.state} revision`), ` (basis: ${p.revision.props.basis})`),
      h('li', {}, 'made from ', loopPick(p.words, 'the approved sentence'))),
    h('blockquote', { class: 'yours' }, p.words.props.text),
  ] : [h('p', {}, 'No passing check with a path to an approved sentence is in this store.')];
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
    h('h2', {}, x.props.role ?? x.props.path ?? x.props.key ?? (x.label === 'Interaction' ? 'The approved sentence' : x.label)),
    loopView.scene().atEnd ? null : h('p', { class: 'muted' }, `The replay is at ${hms(loopView.scene().at)} UTC. This is the record as the store holds it at the end of the recording.`),
    facts(rows),
    h('h3', {}, `Relationships (${n(rels.length)})`),
    h('ul', { class: 'paths' }, rels.map(({ r, other, dir }) => h('li', {}, h('code', {}, `${dir} ${r.type}`), ' ', loopPick(other, `${other.label} ${nm(other)}`.slice(0, 90))))),
  ];
}

// ---- Switching views -----------------------------------------------------------------------------

function setView(view, push) {
  state.view = view;
  document.querySelectorAll('.switch button').forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.view === view)));
  for (const id of ['build-tools', 'build-lede', 'findings', 'sky', 'sky-help', 'rules']) $('#' + id).hidden = view !== 'build';
  // What belongs to this repository's own build, and what belongs to an outside repository's history.
  for (const id of ['build-legend', 'build-honesty']) $('#' + id).hidden = view !== 'build' || B.outside;
  for (const id of ['outside-legend', 'outside-honesty', 'outside-note']) $('#' + id).hidden = view !== 'build' || !B.outside;
  $('#repos').hidden = view !== 'build' || DATASETS.length < 2;
  $('#live-outside-note').hidden = !B.outside;
  for (const id of ['loop-tools', 'loop-modes', 'loop-legend', 'loop-honesty', 'loop-line', 'loop-lede', 'loopsky', 'loop-help', 'loop-nodes-box']) $('#' + id).hidden = view !== 'loop';
  $('#theme').hidden = view !== 'build';
  $('#festive-note').hidden = view !== 'build' || !festive;
  if (push) history.replaceState(null, '', view === 'loop' ? location.pathname + location.search + '#loop' : location.pathname + location.search);
  // The loop drawing lays out its marks only once its canvas is visible; the list below it follows. The first
  // time it is shown, the replay plays once from the start.
  if (view === 'build') { pauseReplay(); sky.resize(); refreshBuild(); } else { loopView.resize(); fillLoopNodes(); if (replay.opened) refreshLoop(); else openLoop(); }
}

// ---- Live Cypher ---------------------------------------------------------------------------------

// The engine's read-only mode is set when a store is created (new RelateDb(true)), and the page must write
// to fill its store, so it cannot refuse a write up front. Instead, after every run it reads the engine's own
// write counters and recounts the store against the data file's counts, and says so when anything changed.
// The box holds a copy of the recorded loop ('loop'), of this repository's build ('build'), and of each outside
// store the page can copy exactly ('outside:<name>'): one that holds a whole history, once its data file is loaded.
const live = { set: 'loop', dbs: {}, changed: {}, writes: {}, RelateDb: null, ready: false, typed: false, examples: new Map() };

/** The outside dataset on screen when the page can fill an exact copy of its store, or null. */
const liveOutside = () => (B?.outside && outsideIsWhole(B.raw) ? B : null);
const outsideSet = (model) => `outside:${model.dataset.name}`;
const isOutsideSet = (set) => set.startsWith('outside:');
/** The data file a store of the box is filled from: its parsed content, and its address beside the page. */
const rawOf = (set) => (isOutsideSet(set) ? loaded.get(set.slice(8)).raw : RAW[set]);
const dataFileOf = (set) => `data/${isOutsideSet(set) ? loaded.get(set.slice(8)).dataset.file : `${set}.json`}`;
/** The store of the box that copies a committed store, or null when the page fills no copy of it. */
function setOfStore(store) {
  if (store === Q.BUILD_STORE) return 'build';
  if (store === Q.LOOP_STORE) return 'loop';
  const m = liveOutside();
  return m && m.meta.store === store ? outsideSet(m) : null;
}

function setupLive() {
  $('#live-version').textContent = `${WASM_PACKAGE} ${WASM_VERSION}`;
  const q = $('#live-q');
  q.addEventListener('input', () => { live.typed = true; });
  const ex = $('#live-examples');
  ex.addEventListener('change', () => {
    const f = live.examples.get(ex.value);
    if (!f) return;
    q.value = f.text; live.typed = false; setLiveSet(f.set);
  });
  $('#live-sets').addEventListener('click', (e) => { const b = e.target.closest('button[data-set]'); if (b) setLiveSet(b.dataset.set); });
  $('#live-run').addEventListener('click', runLive);
  q.addEventListener('keydown', (e) => { if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) { e.preventDefault(); runLive(); } });
  $('#cy-copy').addEventListener('click', () => copyText(currentCypher.text, $('#cy-copied')));
  $('#cy-run').addEventListener('click', async () => {
    // The query beside the sky runs on the copy of its own store: the repository on screen, or the loop.
    const set = setOfStore(currentCypher.store);
    if (!set) return;
    q.value = currentCypher.text; live.typed = false; setLiveSet(set);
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
  live.ready = true;
  liveFollows();
}

/** A committed outside query runs in the box when it takes no parameter and is not written for another store. */
function runsInBox(f, store) {
  const code = f.text.split('\n').filter((l) => !l.trimStart().startsWith('//')).join('\n');
  const named = f.text.match(/demo\/outside\/[\w.-]+\.rl/g) ?? [];
  return !/\$[A-Za-z_]/.test(code) && (!named.length || named.includes(store));
}

/**
 * The box follows the repository on screen. An outside repository whose store the page can copy exactly gets a
 * store button and its committed queries in the list, and keeps them for the rest of the visit. Unless the visitor
 * has typed a query of their own, the box opens on the repository on screen: its copy and its query 01, or the
 * recorded loop and its query 02.
 */
function liveFollows() {
  const m = liveOutside();
  if (m && !document.querySelector(`#live-sets [data-set="${outsideSet(m)}"]`)) {
    $('#live-sets').append(h('button', { type: 'button', 'data-set': outsideSet(m), 'aria-pressed': 'false' },
      `${repoName(m.meta.repository)} (${n(m.meta.counts.entries)} entries, filled on first run)`));
  }
  fillLiveExamples();
  fillLiveNote();
  if (live.typed) return;
  const first = m ? live.examples.get(`${outsideSet(m)}|demo/outside-queries/01-most-rewritten-rules.cypher`) : live.examples.get('demo/queries/02-path-to-your-words.cypher');
  const text = first?.text ?? 'MATCH (n) RETURN labels(n)[0] AS label, count(*) AS n ORDER BY label';
  // A new opening query: what the last one returned, on another store, does not stay under it.
  if ($('#live-q').value !== text) { $('#live-out').replaceChildren(); $('#live-time').textContent = ''; $('#live-status').textContent = ''; }
  $('#live-q').value = text;
  setLiveSet(first?.set ?? 'loop');
}

function fillLiveExamples() {
  const groups = [['This repository: the recorded loop and the build', QF.files.map((f) => ({ key: f.path, path: f.path, text: f.text, set: f.store === Q.BUILD_STORE ? 'build' : 'loop' }))]];
  for (const model of loaded.values()) {
    if (!outsideIsWhole(model.raw)) continue;
    const set = outsideSet(model);
    groups.push([repoName(model.meta.repository), model.meta.queryFiles.filter((f) => runsInBox(f, model.meta.store)).map((f) => ({ key: `${set}|${f.path}`, path: f.path, text: f.text, set }))]);
  }
  live.examples = new Map(groups.flatMap(([, items]) => items.map((x) => [x.key, x])));
  fill($('#live-examples'), [h('option', { value: '' }, 'Choose a file…'),
    groups.map(([label, items]) => h('optgroup', { label }, items.map((x) => h('option', { value: x.key }, x.path))))]);
}

/** Under the box's first paragraph: whether the outside repository on screen is in the box, and exactly what its copy holds. */
function fillLiveNote() {
  const box = $('#live-outside-note');
  if (!B.outside) { box.replaceChildren(); return; }
  const m = B.meta, c = m.counts, name = repoName(m.repository), file = `data/${B.dataset.file}`;
  if (!liveOutside()) {
    // The reason is the store's scope. A whole history with no state of the instruction files has another one.
    const scoped = m.since != null || m.commitsHeld !== m.commitsInHistory;
    fill(box, h('p', { class: 'muted' }, h('strong', {}, `${name} is not in this box.`),
      m.since ? ` Its store holds the commits made on or after ${longDay(m.since)} (${n(m.commitsInScope)} of the ${n(m.commitsInHistory)} in its history) and the earlier commits the graph needs.` : '',
      scoped ? [' For each commit the store keeps Git\'s count of its parents (', h('code', {}, 'Commit.parents'), '), and for each parent its place among them (', h('code', {}, 'PARENT.index'),
        '). The data file, ', h('code', {}, file), ', carries neither as a value: it lists the parents the store holds. A parent that lies before the scope is held only when the graph needs it, and where one is not held the page cannot work either value out.']
        : [' The data file, ', h('code', {}, file), ', holds no state of the instruction files, and the page reads the names of those files from the states.'],
      ' So the page fills no copy of this store, rather than one that differs from it. Every query beside the sky runs on the committed ',
      h('code', {}, '.rl'), ' file with the ', h('code', {}, 'relate'), ' binary instead. A store that holds a repository\'s whole history is copied exactly, and is then in this box.'));
    return;
  }
  fill(box, [
    h('p', {}, h('strong', {}, `${name} is in this box.`), ' The first time a query runs on it, the page fills an in-memory copy of ', h('code', {}, m.store), ' from this page\'s data file, ', h('code', {}, file),
      `: ${n(c.nodes)} nodes and ${n(c.relationships)} relationships, ${n(c.entries)} entries, with the labels, relationship types and properties of the committed store. Nothing is left out.`),
    h('details', {}, h('summary', {}, 'What the copy holds, and where each part comes from'),
      h('ul', {},
        h('li', {}, `From the tables of the data file: every node (${Object.keys(c.nodesByLabel).join(', ')}) with its properties, and every relationship (${Object.keys(c.relationshipsByType).join(', ')}).`),
        h('li', {}, 'Worked out, because the data file does not carry them as values: ', h('code', {}, 'Commit.parents'), ', the number of a commit\'s parents, and ', h('code', {}, 'PARENT.index'),
          `, a parent's place among them. The data file lists the parents of each commit that the store holds, in order, and this store holds the whole history (${n(m.commitsHeld)} of ${n(m.commitsInHistory)} commits), so each list is complete. `,
          h('code', {}, 'BuildGraph.instructionFiles'), ' is read from the file names in the states of the instruction files (', h('code', {}, 'Brief.blobs'), ').'),
        h('li', {}, 'Written by the page\'s fill statements, as ', link(`${REPO}/blob/main/tools/buildgraph/write-outside-graph.cypher`, 'tools/buildgraph/write-outside-graph.cypher'), ' wrote them in the store: ',
          h('code', {}, 'BuildGraph.source'), ' (\'git\') and ', h('code', {}, 'Revision.basis'), ' (\'recorded in Git\').'),
        h('li', {}, 'Checked in the page: the counts by label and by relationship type, after filling and after every run. Checked against the committed store by ',
          link(`${REPO}/blob/main/docs/explore/test/check-browser.mjs`, 'test/check-browser.mjs'), ': every node with its properties, every relationship with its ends and properties, and the rows of each committed query this box lists for it.'))),
  ]);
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

/** What a store of the box is called in a sentence, and the committed store it copies. */
const storeName = (set) => (isOutsideSet(set) ? `copy of ${repoName(rawOf(set).meta.repository)}` : `${set} store`);
const committedOf = (set) => rawOf(set).meta.store;

/** Says what the store holds now: unchanged and matching the committed counts, or changed in this tab. */
function showStoreState(set, recount = null, keepFillText = false) {
  const status = $('#live-status'), box = $('#live-changed');
  const counts = recount ?? live.filled?.[set]?.counts;
  if (live.changed[set]) {
    status.textContent = '';
    const c = rawOf(set).meta.counts, w = live.writes[set] || 0;
    const nr = (x) => `${plural(x.nodes, 'node', 'nodes')} and ${plural(x.relationships, 'relationship', 'relationships')}`;
    const what = !counts ? ''
      : counts.nodes === c.nodes && counts.relationships === c.relationships
        ? `It still holds ${nr(counts)}, as the committed store ${committedOf(set)} does, but ${w ? `the engine reported ${plural(w, 'write', 'writes')}, so ` : ''}properties, labels or relationships may differ. `
        : `It now holds ${nr(counts)}; the committed store ${committedOf(set)} holds ${nr(c)}. `;
    $('#live-changed-text').textContent = `The ${storeName(set)} was changed in this tab. ${what}Answers here may no longer match the committed store until you reset it.`;
    box.hidden = false;
    return;
  }
  box.hidden = true;
  if (recount) status.textContent = `${keepFillText ? status.textContent + ' ' : ''}Checked after this run: the ${storeName(set)} still holds ${plural(recount.nodes, 'node', 'nodes')} and ${plural(recount.relationships, 'relationship', 'relationships')}, and its counts by label and type match those of the committed store, ${committedOf(set)}. The engine reported no writes.`;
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
  const raw = rawOf(set);
  const t0 = performance.now();
  if (set === 'loop') fillLoop(db, raw);
  else {
    const bar = $('#live-progress');
    bar.hidden = false; bar.value = 0;
    try {
      await (set === 'build' ? fillBuild : fillOutside)(db, raw, (done, total, what) => { bar.max = total; bar.value = done; status.textContent = `Filling the ${storeName(set)} from ${dataFileOf(set)}: ${what} (${done} of ${total} batches)…`; });
    } finally { bar.hidden = true; }
  }
  const ms = performance.now() - t0;
  const counts = countStore(db);
  const ok = countsMatch(counts, raw.meta);
  live.dbs[set] = db;
  live.changed[set] = false;
  live.filled = live.filled || {};
  live.filled[set] = { ms, counts, ok };
  $('#live-changed').hidden = true;
  const title = storeName(set);
  status.textContent = `${live.refilledNote ? 'The store had been changed in this tab, so the page filled it again before this run. ' : ''}${title[0].toUpperCase() + title.slice(1)} filled from ${dataFileOf(set)} in ${fmtMs(ms)}${live.engineMs != null ? ` (the engine itself loaded in ${fmtMs(live.engineMs)})` : ''}: ${plural(counts.nodes, 'node', 'nodes')} and ${plural(counts.relationships, 'relationship', 'relationships')}, ${plural(counts.entries, 'entry', 'entries')}. ${ok ? `The counts by label and type match those of the committed store, ${committedOf(set)}.` : `The counts do NOT match those of the committed store, ${committedOf(set)}; treat answers here with care.`}`;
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
    let envelopes, wall;
    // The time shown is the statements' own: the engine's run and reading its answer, not the check that follows.
    try { envelopes = db.executeScript(text).map((e) => JSON.parse(e)); wall = performance.now() - t; }
    finally {
      // Whatever ran, check the store: the engine's write counters, then a recount against the data file.
      if (live.dbs[set] === db) {
        try {
          const recount = countStore(db);
          const wrote = (envelopes || []).reduce((s, e) => s + writesIn(e), 0);
          live.writes[set] = (live.writes[set] || 0) + wrote;
          if (wrote > 0 || !countsMatch(recount, rawOf(set).meta)) live.changed[set] = true;
          showStoreState(set, recount, fresh);
        } catch { live.changed[set] = true; showStoreState(set); }
      }
    }
    out.replaceChildren(...envelopes.map((env, i) => renderEnvelope(env, i, envelopes.length)));
    if (!envelopes.length) out.replaceChildren(h('p', { class: 'muted' }, 'Nothing ran: the text holds no statement.'));
    const failed = envelopes.find((e) => e.error);
    $('#live-time').textContent = failed ? '' : `${plural(envelopes.length, 'statement', 'statements')} ran in ${fmtMs(wall)} in your browser, on Relate's WebAssembly build, on a copy of ${committedOf(set)} filled from this page's data file, ${dataFileOf(set)}.`;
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
