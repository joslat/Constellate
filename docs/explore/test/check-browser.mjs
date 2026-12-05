// Opens the explorer in a real headless Chrome, once for this repository's build and once for each outside
// dataset in docs/explore/data/datasets.json, and checks what a visitor sees.
//
//   node docs/explore/test/check-browser.mjs --puppeteer <folder that holds node_modules/puppeteer-core>
//        [--chrome <chrome.exe>] [--out <folder for screenshots>] [--profile <empty folder for Chrome's profile>]
//        [--relate <relate binary>]
//
// puppeteer-core is not a dependency of this repository: the check takes it from a folder you name. It serves
// docs/ with `python -m http.server` on a free port bound to 127.0.0.1 and stops it at the end. For each dataset:
// the page loads with no console error and no failed request; the sky draws (its first draw is timed by the page
// itself) and animates (frame times are measured); each finding card, clicked, shows the numbers the data file
// gives (computed here with the page's own model.js); the screenshot is saved.
//
// Then the box "Run Cypher here", which loads Relate's WebAssembly build from jsDelivr, so the browser needs the
// network. What the box shows is compared with what the relate binary returns for the same text on the committed
// store, opened with --read-only (the binary defaults to $CONSTELLATE_RELATE_BINARY, then
// tools/relate/bin/relate-<os>-<arch>). On every view the recorded loop runs in the box. On this repository's
// view a finding's query runs on the build copy. For an outside repository whose store holds its whole history,
// the box opens on its copy: query 01 runs; the copy's counts by label and type, every node with its properties
// and every relationship with its ends and properties equal the store's; every committed query the box lists,
// and the query beside each finding and each pick, returns the store's rows; a write is noticed and the copy is
// filled again. For an outside repository whose store has a scope, the box holds no copy and says why, and the
// reason is checked on the store. Exits 1 on any failure.
import { createRequire } from 'node:module';
import { spawn, spawnSync } from 'node:child_process';
import { readFileSync, mkdirSync, existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import net from 'node:net';
import path from 'node:path';
import { decodeBuild, staleWork, docsShare, findDecision, shareUnder, mostRewritten, rulesOlderThanFiles, commitsMadeUnderBoth } from '../js/model.js';
import { outsideIsWhole } from '../js/live.js';

const args = Object.fromEntries(process.argv.slice(2).reduce((acc, a, i, all) => (a.startsWith('--') ? [...acc, [a.slice(2), all[i + 1]]] : acc), []));
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
if (!args.puppeteer) { console.error('Give --puppeteer <folder that holds node_modules/puppeteer-core>.'); process.exit(2); }
const require = createRequire(path.join(args.puppeteer, 'noop.js'));
const puppeteer = require('puppeteer-core');
const chrome = args.chrome || 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const out = args.out || 'D:/Constellate-scratch/outside-shots';
const profile = args.profile || path.join(out, '..', 'chrome-profile-explorer');
mkdirSync(out, { recursive: true });

const nf = new Intl.NumberFormat('en-GB');
const n = (x) => nf.format(x);
const read = (p) => JSON.parse(readFileSync(path.join(root, p), 'utf8'));
const datasets = read('docs/explore/data/datasets.json').datasets;
const queries = read('docs/explore/data/queries.json');
const osName = { win32: 'windows', darwin: 'macos', linux: 'linux' }[process.platform];
const archName = { x64: 'amd64', arm64: 'arm64' }[process.arch];
const relate = args.relate || process.env.CONSTELLATE_RELATE_BINARY ||
  path.join(root, 'tools/relate/bin', `relate-${osName}-${archName}${process.platform === 'win32' ? '.exe' : ''}`);
if (!existsSync(relate)) { console.error(`relate binary not found: ${relate}`); process.exit(2); }

/** The store's own answer: one list of rows per statement. relate 1.0.1 can hang at exit, so the run has a time limit. */
function storeRows(store, text) {
  const r = spawnSync(relate, ['query', '-d', store, '--read-only', '--json', '--max-rows', '0'], { cwd: root, input: text, encoding: 'utf8', timeout: 120000, maxBuffer: 1 << 28 });
  const results = (r.stdout || '').split(/\r?\n/).filter((l) => l.startsWith('{')).map((l) => JSON.parse(l));
  const bad = results.find((x) => x.error);
  if (bad) throw new Error(`relate: ${JSON.stringify(bad.error)}`);
  return results.map((x) => x.data);
}

let passed = 0, failed = 0;
function check(name, ok, detail = '') {
  if (ok) { passed++; console.log(`ok    ${name}${detail ? `: ${detail}` : ''}`); } else { failed++; console.log(`FAIL  ${name}${detail ? `: ${detail}` : ''}`); }
}

// ---- The box "Run Cypher here" -------------------------------------------------------------------

const canon = (v) => (Array.isArray(v) ? v.map(canon) : v && typeof v === 'object' ? Object.fromEntries(Object.keys(v).sort().map((k) => [k, canon(v[k])])) : v);
/** A value as the box writes it in a table cell; a list or a map with its keys in order. */
const cellOf = (v) => (v == null ? 'null' : typeof v === 'object' ? JSON.stringify(canon(v)) : String(v));
const SHOWN = 500;   // the box shows the first 500 rows of a statement

/** Presses a Run button and returns what the box then shows: its status, its timing line and each statement's table. */
async function liveRun(page, button = '#live-run') {
  await page.$eval('#live-time', (el) => { el.textContent = ''; });
  await page.click(button);
  await page.waitForFunction(() => !document.querySelector('#live-run').disabled && (document.querySelector('#live-time').textContent !== ''
    || document.querySelector('#live-out').childElementCount > 0 || /could not/.test(document.querySelector('#live-status').textContent)), { timeout: 240000 });
  return page.evaluate(() => ({
    status: document.querySelector('#live-status').textContent, time: document.querySelector('#live-time').textContent,
    set: document.querySelector('#live-sets [aria-pressed="true"]')?.dataset.set ?? null,
    changed: document.querySelector('#live-changed').hidden ? null : document.querySelector('#live-changed-text').textContent,
    envs: [...document.querySelectorAll('#live-out .env')].map((env) => ({
      error: env.querySelector('.error')?.textContent ?? null, line: env.querySelector('p.muted')?.textContent ?? '',
      cols: [...env.querySelectorAll('thead th')].map((th) => th.textContent),
      rows: [...env.querySelectorAll('tbody tr')].map((tr) => [...tr.children].map((td) => td.textContent)) })),
  }));
}
/** Picks a finding card. A click on a pressed card clears it, and the opening sweep may press the first card at any moment. */
async function pressCard(page, id) {
  const card = `#findings [data-finding="${id}"]`;
  for (let i = 0; i < 3; i++) {
    if (await page.$eval(card, (b) => b.getAttribute('aria-pressed')) === 'true') return;
    await page.click(card);
    await new Promise((r) => setTimeout(r, 400));
  }
}
const setQuery = (page, text) => page.$eval('#live-q', (el, v) => { el.value = v; }, text);

/** '' when the box shows the store's rows for the same text, statement by statement and in order; else the first difference. */
function difference(shown, stored) {
  if (shown.length !== stored.length) return `${shown.length} statements in the page, ${stored.length} on the store${shown.find((e) => e.error) ? `: ${shown.find((e) => e.error).error}` : ''}`;
  for (let i = 0; i < stored.length; i++) {
    const env = shown[i], rows = stored[i];
    if (env.error) return `statement ${i + 1}: ${env.error}`;
    const count = Number(((env.line.match(/^([\d,]+) rows?/) || [])[1] ?? '').replace(/,/g, '') || NaN);
    if (count !== rows.length) return `statement ${i + 1}: ${env.line} in the page, ${rows.length} rows on the store`;
    if (env.rows.length !== Math.min(rows.length, SHOWN)) return `statement ${i + 1}: ${env.rows.length} rows in the table`;
    for (let k = 0; k < env.rows.length; k++) {
      if (Object.keys(rows[k]).sort().join('|') !== [...env.cols].sort().join('|')) return `statement ${i + 1}: columns ${env.cols.join(', ')} in the page, ${Object.keys(rows[k]).join(', ')} on the store`;
      for (let c = 0; c < env.cols.length; c++) {
        const v = rows[k][env.cols[c]], text = env.rows[k][c];
        let got = text;
        if (v != null && typeof v === 'object') { try { got = JSON.stringify(canon(JSON.parse(text))); } catch { /* compared as it is */ } }
        if (got !== cellOf(v)) return `statement ${i + 1}, row ${k + 1}, ${env.cols[c]}: page ${text.slice(0, 90)}, store ${cellOf(v).slice(0, 90)}`;
      }
    }
  }
  return '';
}
/** "10 rows in 24 ms (engine 3.1 ms)" for the report, from what the box says about its own run. */
const timing = (shown) => `${shown.envs.map((e) => (e.line.match(/^[\d,]+ rows?/) || ['?'])[0]).join(' and ')} in ${(shown.time.match(/ran in ([\d.]+ m?s)/) || [])[1] ?? '?'} (engine ${shown.envs.map((e) => (e.line.match(/([\d.]+ ms) in the engine/) || [])[1] ?? '?').join(', ')})`;
const WHERE = (store, file) => `in your browser, on Relate's WebAssembly build, on a copy of ${store} filled from this page's data file, ${file}.`;
const nodeKey = (x) => `CASE labels(${x})[0] WHEN 'Commit' THEN ${x}.hash WHEN 'File' THEN ${x}.path WHEN 'Brief' THEN ${x}.id WHEN 'Decision' THEN ${x}.key WHEN 'Revision' THEN ${x}.id ELSE 'graph' END`;
const DUMP = {
  nodes: { row: 'labels(n) AS labels, properties(n) AS p', match: 'MATCH (n)', map: '{labels: labels(n), p: properties(n)}' },
  relationships: { row: `type(r) AS t, labels(a)[0] AS al, ${nodeKey('a')} AS a, labels(b)[0] AS bl, ${nodeKey('b')} AS b, properties(r) AS p`, match: 'MATCH (a)-[r]->(b)',
    map: `{t: type(r), al: labels(a)[0], a: ${nodeKey('a')}, bl: labels(b)[0], b: ${nodeKey('b')}, p: properties(r)}` },
};
const COUNTS = 'MATCH (n) RETURN labels(n)[0] AS label, count(*) AS count ORDER BY label;\nMATCH ()-[r]->() RETURN type(r) AS type, count(*) AS count ORDER BY type;';
// Per store: commits whose stored count of parents is not the number of PARENT links held, and commits with a held
// parent whose stored index is not its place in the list of held parents. Both are 0 when every parent is held.
const HELD = 'MATCH (c:Commit) OPTIONAL MATCH (c)-[p:PARENT]->(:Commit) WITH c, count(p) AS held, collect(p.index) AS places WITH c, held, size([i IN range(1, held) WHERE NOT i IN places]) AS gaps RETURN sum(CASE WHEN held <> c.parents THEN 1 ELSE 0 END) AS countDiffers, sum(CASE WHEN gaps > 0 THEN 1 ELSE 0 END) AS placeDiffers;';
const loopText = queries.files.find((f) => f.path === 'demo/queries/02-path-to-your-words.cypher').text;

/**
 * The live box on the view of one dataset. Returns lines for the report: load and fill times, and each query's time.
 */
async function checkLive(page, ds, raw, m) {
  const tag = ds.name, perf = [];
  // Changing the viewport to a phone and back reloads the page: wait until it is ready again.
  await page.waitForFunction(() => document.body.classList.contains('ready') && document.querySelector('#live-q').value !== '', { timeout: 30000 });
  await page.evaluate(() => window.scrollTo(0, 0));
  const whole = ds.kind === 'outside' && outsideIsWhole(raw);
  const set = whole ? `outside:${ds.name}` : 'loop';
  const box = await page.evaluate(() => ({ sets: [...document.querySelectorAll('#live-sets button')].map((b) => b.dataset.set), pressed: document.querySelector('#live-sets [aria-pressed="true"]')?.dataset.set,
    q: document.querySelector('#live-q').value, noteHidden: document.querySelector('#live-outside-note').hidden, note: document.querySelector('#live-outside-note').innerText.replace(/\s+/g, ' ').trim() }));
  check(`${tag}: the live box offers the loop, the build${whole ? ' and this repository\'s copy, and opens on the copy' : ', and opens on the loop'}`,
    JSON.stringify(box.sets) === JSON.stringify(whole ? ['loop', 'build', set] : ['loop', 'build']) && box.pressed === set, `${box.sets.join(', ')}; pressed ${box.pressed}`);
  /** Runs what is in the box, or the query beside the sky, and compares what the box shows with the store's answer. */
  const compare = async (name, store, cypher, button = '#live-run') => {
    const shown = await liveRun(page, button);
    const diff = difference(shown.envs, storeRows(store, cypher));
    check(`${tag}: ${name} returns the store's rows in the page`, diff === '', diff || timing(shown));
    return shown;
  };
  /** The query beside the sky: its button is shown, and it runs on the copy of its own store. */
  const beside = async (name, store) => {
    const cy = await page.evaluate(() => ({ hidden: document.querySelector('#cy-run').hidden, text: document.querySelector('#cy-text').textContent, cmd: document.querySelector('#cy-bash').textContent }));
    check(`${tag}: ${name}: “Run it in this page” is offered, for a query on ${store}`, !cy.hidden && cy.cmd.includes(store), cy.cmd);
    if (cy.hidden) return null;
    const shown = await compare(`${name}, run from beside the sky,`, store, cy.text, '#cy-run');
    perf.push(`${name}: ${timing(shown)}`);
    return shown;
  };

  if (ds.kind === 'build') {
    check('constellate: the box opens on query 02 of the recorded loop, and no outside note is shown', box.q === loopText && box.noteHidden);
    const first = await compare('query 02 of the recorded loop', 'demo/constellate-loop.rl', loopText);
    check('constellate: the box says where the loop query ran', first.time.endsWith(WHERE('demo/constellate-loop.rl', 'data/loop.json')), first.time);
    perf.push((first.status.match(/^Loop store filled[^:]*/) || [''])[0], `loop 02: ${timing(first)}`);
    await pressCard(page, 'harness');
    const built = await beside('the first finding\'s query (01b)', 'demo/constellate-build.rl');
    check('constellate: the build copy is filled from data/build.json and its counts match', /^Build store filled from data\/build\.json in /.test(built?.status ?? '') && built.status.includes('The counts by label and type match those of the committed store, demo/constellate-build.rl.'), (built?.status ?? '').slice(0, 220));
    perf.push((built?.status.match(/^Build store filled[^:]*/) || [''])[0]);
    return perf;
  }

  const name = raw.meta.repository.replace('https://github.com/', ''), store = raw.meta.store, c = raw.meta.counts;
  const [held] = storeRows(store, HELD);
  if (!whole) {
    // A store with a scope: no copy, and the page says why. The reason is read from the store itself.
    check(`${tag}: the box says this repository is not in it, and why`, !box.noteHidden && box.note.startsWith(`${name} is not in this box.`) && box.note.includes('Commit.parents') && box.note.includes('PARENT.index')
      && box.note.includes(`${n(raw.meta.commitsInScope)} of the ${n(raw.meta.commitsInHistory)} in its history`) && box.note.includes('So the page fills no copy of this store'), box.note.slice(0, 200));
    check(`${tag}: the reason is true of the store: commits whose count of parents is not the number of PARENT links held`, held[0].countDiffers > 0, `${held[0].countDiffers} commits differ in the count; in ${held[0].placeDiffers} a held parent's index is not its place among the held parents`);
    await pressCard(page, 'finding-0');
    const cy = await page.evaluate(() => ({ run: document.querySelector('#cy-run').hidden, note: document.querySelector('#cy-live-note').hidden ? null : document.querySelector('#cy-live-note').innerText, cmd: document.querySelector('#cy-bash').textContent }));
    check(`${tag}: beside a finding, “Run it in this page” is not offered, and the page says the query runs with the binary`, cy.run && cy.note?.startsWith('This query does not run in the page') && cy.cmd.includes(store), cy.note ?? 'no note');
    const loop = await compare('query 02 of the recorded loop, on this view,', 'demo/constellate-loop.rl', loopText);
    perf.push(`loop 02: ${timing(loop)}`);
    return perf;
  }

  // A store that holds its whole history: the box holds a copy, filled from the data file.
  const q01 = raw.meta.queryFiles.find((f) => f.path === 'demo/outside-queries/01-most-rewritten-rules.cypher').text;
  check(`${tag}: the box says this repository is in it, what the copy holds, and that nothing is left out`, !box.noteHidden && box.note.startsWith(`${name} is in this box.`)
    && box.note.includes(`${n(c.nodes)} nodes and ${n(c.relationships)} relationships, ${n(c.entries)} entries`) && box.note.includes('Nothing is left out.') && box.note.includes(`data/${ds.file}`), box.note.slice(0, 200));
  check(`${tag}: the store holds every parent of every commit, so the data file's lists of parents are complete`, held[0].countDiffers === 0 && held[0].placeDiffers === 0, JSON.stringify(held[0]));
  check(`${tag}: the box opens on query 01`, box.q === q01);
  const first = await compare('query 01 (the most rewritten rules), run in the live box,', store, q01);
  check(`${tag}: the box says where it ran`, first.time.endsWith(WHERE(store, `data/${ds.file}`)) && first.set === set, first.time);
  check(`${tag}: the copy is filled from the data file, and the page finds its counts equal to the committed store's`, first.status.startsWith(`Copy of ${name} filled from data/${ds.file} in `)
    && first.status.includes(`${n(c.nodes)} nodes and ${n(c.relationships)} relationships, ${n(c.entries)} entries. The counts by label and type match those of the committed store, ${store}.`)
    && first.status.includes('The engine reported no writes.'), first.status.slice(0, 260));
  perf.push(`${(first.status.match(/^Copy of [^:]*/) || [''])[0]}`, `01-most-rewritten-rules: ${timing(first)}`);
  await page.$eval('#live', (el) => el.scrollIntoView());
  await page.screenshot({ path: path.join(out, `${ds.name}-live.png`) });

  // Parity: counts by label and by type, then every node and every relationship, read from the page's own copy.
  await setQuery(page, COUNTS);
  const counted = await liveRun(page);
  const [labels, types] = storeRows(store, COUNTS);
  const diffCounts = difference(counted.envs, [labels, types]);
  check(`${tag}: parity, nodes by label, page against store`, diffCounts === '', diffCounts || labels.map((r) => `${r.label} ${n(r.count)}`).join(', '));
  check(`${tag}: parity, relationships by type, page against store`, diffCounts === '', diffCounts || types.map((r) => `${r.type} ${n(r.count)}`).join(', '));
  for (const [what, d] of Object.entries(DUMP)) {
    await setQuery(page, `${d.match} RETURN collect(${d.map}) AS all`);
    const shown = await liveRun(page);
    let inPage = [];
    try { inPage = JSON.parse(shown.envs[0].rows[0][0]).map((x) => JSON.stringify(canon(x))).sort(); } catch (e) { inPage = [`unreadable: ${e.message}`]; }
    const inStore = storeRows(store, `${d.match} RETURN ${d.row};`)[0].map((x) => JSON.stringify(canon(x))).sort();
    const a = new Set(inPage), b = new Set(inStore);
    const onlyPage = inPage.filter((x) => !b.has(x)), onlyStore = inStore.filter((x) => !a.has(x));
    check(`${tag}: parity, every ${what === 'nodes' ? 'node with its labels and properties' : 'relationship with its type, ends and properties'}, page against store`,
      inPage.length === inStore.length && !onlyPage.length && !onlyStore.length, `${n(inPage.length)} in the page, ${n(inStore.length)} on the store, ${onlyPage.length} only in the page, ${onlyStore.length} only on the store${onlyStore[0] ? `: ${onlyStore[0].slice(0, 160)}` : ''}`);
  }

  // Every committed query the box lists for this repository.
  const listed = await page.$$eval('#live-examples option', (os, prefix) => os.filter((o) => o.value.startsWith(prefix)).map((o) => ({ value: o.value, path: o.textContent })), `${set}|`);
  check(`${tag}: the list of committed queries holds this repository's`, listed.length > 0 && listed.some((o) => o.path === raw.meta.findings[0].query), listed.map((o) => o.path.split('/').pop()).join(', '));
  for (const o of listed) {
    await page.select('#live-examples', o.value);
    const file = raw.meta.queryFiles.find((f) => f.path === o.path);
    const shown = await compare(o.path.split('/').pop(), store, file.text);
    perf.push(`${o.path.split('/').pop().replace('.cypher', '')}: ${timing(shown)}`);
  }

  // Beside the sky: each finding's own query, and the queries the page writes for a pick, run on this copy.
  await page.evaluate(() => window.scrollTo(0, 0));
  for (const id of await page.$$eval('#findings .finding', (bs) => bs.map((b) => b.dataset.finding))) {
    await pressCard(page, id);
    const shown = await beside(`card ${id}`, store);
    if (id === 'finding-0' && shown) {
      const f = raw.meta.findings[0], row = shown.envs[f.statement];
      const got = Object.fromEntries(row.cols.map((col, k) => [col, row.rows[0][k]]));
      check(`${tag}: the finding's row, run in the page, holds the values on its card`, Object.entries(f.values).every(([k, v]) => got[k] === cellOf(v)), Object.keys(f.values).map((k) => `${k} ${got[k]}`).join(', ').slice(0, 200));
    }
    await page.evaluate(() => window.scrollTo(0, 0));
  }
  const v = m.revisions[raw.meta.findings[0].revisionIndex];
  const picks = [['a picked file', m.files.find((f) => f.last && f.last.brief).path], ['a picked revision', v.id], ['a picked commit', mostRewritten(m)[0].newest.introducedBy.hash]];
  for (const [what, value] of picks) {
    await page.$eval('#find', (el, x) => { el.value = x; el.dispatchEvent(new Event('change')); }, value);
    await new Promise((r) => setTimeout(r, 400));
    await beside(what, store);
    await page.evaluate(() => window.scrollTo(0, 0));
  }

  // A statement that writes is noticed, and a query from beside the sky runs on a copy filled again.
  await setQuery(page, 'CREATE (:Probe {made: \'in this tab\'})');
  const wrote = await liveRun(page);
  check(`${tag}: a write in the box is noticed`, (wrote.changed ?? '').startsWith(`The copy of ${name} was changed in this tab.`) && wrote.changed.includes(`${n(c.nodes + 1)} nodes`), wrote.changed ?? 'no notice');
  await page.evaluate(() => window.scrollTo(0, 0));
  const again = await beside('after the write, the picked commit\'s query', store);
  check(`${tag}: the copy was filled again before that run`, (again?.status ?? '').startsWith('The store had been changed in this tab, so the page filled it again before this run.') && again.changed === null, (again?.status ?? '').slice(0, 160));

  // The recorded loop still runs in the box on this view.
  await page.click('#live-sets [data-set="loop"]');
  await setQuery(page, loopText);
  const loop = await compare('query 02 of the recorded loop, on this view,', 'demo/constellate-loop.rl', loopText);
  check(`${tag}: the box says the loop query ran on the loop's copy`, loop.time.endsWith(WHERE('demo/constellate-loop.rl', 'data/loop.json')) && loop.set === 'loop', loop.time);
  perf.push(`loop 02: ${timing(loop)}`);
  // Leave the box as a visitor to this view finds it: on this repository's copy, with its query 01.
  await page.select('#live-examples', `${set}|demo/outside-queries/01-most-rewritten-rules.cypher`);
  return perf;
}

const freePort = () => new Promise((resolve) => { const s = net.createServer(); s.listen(0, '127.0.0.1', () => { const { port } = s.address(); s.close(() => resolve(port)); }); });
const port = await freePort();
const server = spawn('python', ['-m', 'http.server', String(port), '--bind', '127.0.0.1', '--directory', path.join(root, 'docs')], { stdio: 'ignore' });
const base = `http://127.0.0.1:${port}/explore/`;
for (let i = 0; i < 50; i++) { try { if ((await fetch(base)).ok) break; } catch { /* not up yet */ } await new Promise((r) => setTimeout(r, 200)); }

const browser = await puppeteer.launch({ executablePath: chrome, headless: true, userDataDir: profile, args: ['--no-first-run', '--no-default-browser-check'] });
const report = [];
try {
  for (const ds of datasets) {
    const raw = read(`docs/explore/data/${ds.file}`), m = decodeBuild(raw);
    const page = await browser.newPage();
    await page.setViewport({ width: 1440, height: 1000 });
    const problems = [];
    page.on('console', (msg) => { if (msg.type() === 'error') problems.push(`console: ${msg.text()}`); });
    page.on('pageerror', (e) => problems.push(`page error: ${e.message}`));
    page.on('requestfailed', (r) => problems.push(`request failed: ${r.url()} ${r.failure()?.errorText}`));
    page.on('response', (r) => { if (r.status() >= 400) problems.push(`HTTP ${r.status()}: ${r.url()}`); });
    const requests = [];
    page.on('request', (r) => requests.push(r.url().replace(base, '')));
    const url = ds.kind === 'build' ? base : `${base}?repo=${ds.name}`;
    const t0 = Date.now();
    await page.goto(url, { waitUntil: 'load' });
    await page.waitForSelector('body.ready #findings .finding', { timeout: 30000 });
    await page.waitForFunction(() => performance.getEntriesByName('constellate:sky-first-draw').length > 0, { timeout: 30000 });
    const ready = Date.now() - t0;
    const firstDraw = await page.evaluate(() => performance.getEntriesByName('constellate:sky-first-draw').map((e) => ({ ms: e.duration, at: e.startTime, ...e.detail })));
    // Frame times (requestAnimationFrame intervals over 3 s): first while the opening sweep runs, then with the
    // sky opened on its first finding, when lights run along the fan of a picked rule.
    const measureFrames = () => page.evaluate(() => new Promise((resolve) => {
      const times = []; let last = performance.now(); const end = last + 3000;
      const step = (now) => { times.push(now - last); last = now; if (now < end) requestAnimationFrame(step); else resolve(times); };
      requestAnimationFrame(step);
    }));
    const stats = (frames) => {
      const sorted = [...frames].sort((a, b) => a - b);
      return { frames: frames.length, mean: frames.reduce((s, x) => s + x, 0) / frames.length, p95: sorted[Math.floor(sorted.length * 0.95)], max: sorted[sorted.length - 1] };
    };
    const frameStats = stats(await measureFrames());
    // The sweep ends and the sky opens on the first finding.
    await new Promise((r) => setTimeout(r, 2500));
    const pickedStats = stats(await measureFrames());
    await page.screenshot({ path: path.join(out, `${ds.name}-opening.png`) });
    await page.screenshot({ path: path.join(out, `${ds.name}-page.png`), fullPage: true });

    const text = async (sel) => page.$eval(sel, (el) => el.innerText.replace(/\s+/g, ' ').trim()).catch(() => '');
    const head = await page.evaluate(() => ({ title: document.title, lede: document.querySelector('#build-lede').innerText, switchLabel: document.querySelector('#switch-build').innerText,
      note: document.querySelector('#outside-note').hidden ? null : document.querySelector('#outside-note').innerText,
      buildHonesty: !document.querySelector('#build-honesty').hidden, outsideHonesty: !document.querySelector('#outside-honesty').hidden,
      pressed: document.querySelector('#repos button[aria-pressed="true"]')?.dataset.repo, cards: [...document.querySelectorAll('#findings .finding')].map((b) => b.dataset.finding),
      gutter: null, cypherStore: document.querySelector('#cy-bash').textContent }));
    const store = ds.kind === 'build' ? 'demo/constellate-build.rl' : raw.meta.store;
    check(`${ds.name}: the chooser marks it`, head.pressed === ds.name, head.pressed);
    check(`${ds.name}: the Cypher commands name its store`, head.cypherStore.includes(store), head.cypherStore);
    if (ds.kind === 'outside') {
      const name = raw.meta.repository.replace('https://github.com/', '');
      check(`${ds.name}: the notice says what this is, near the top`, head.note && head.note.includes(`This is public Git history of ${name}, read by Constellate.`) && head.note.includes('not what any person or agent read or followed') && head.note.includes('No people are in the data'), head.note);
      check(`${ds.name}: the lede counts its commits and rules`, head.lede.includes(`${n(m.commits.length)} commits held from ${name}`) && head.lede.includes(`${n(m.decisions.length)} rules`), head.lede.slice(0, 160));
      check(`${ds.name}: only the outside honesty block is shown`, head.outsideHonesty && !head.buildHonesty);
      const honesty = await text('#outside-honesty');
      check(`${ds.name}: honesty block gives repository, commit, licence, scope and entries`, honesty.includes(raw.meta.builtFrom.slice(0, 7)) && honesty.includes(raw.meta.licence) && honesty.includes(raw.meta.scope) && honesty.includes(`${n(raw.meta.counts.entries)} entries`), honesty.slice(0, 120));
      const page1 = await text('main');
      check(`${ds.name}: nothing about this repository's own build is on screen`, !/Copilot-first|brief files|execution-rules|build-authority|constellate-build\.rl/.test(page1.replace(/Run Cypher here[\s\S]*$/, '')));
    } else {
      check('constellate: no outside notice, the build honesty block is shown', head.note === null && head.buildHonesty && !head.outsideHonesty);
      check('constellate: the switch names this repository', head.switchLabel === 'The build of this repository', head.switchLabel);
    }

    // Each finding card, clicked, shows the numbers of the data.
    const expected = [];
    if (ds.kind === 'build') {
      const first = findDecision(m, 'agents.loop.first-harness').revisions[0], s = staleWork(first);
      expected.push(['harness', [`${n(s.files.length)} files, ${n(s.code.length)} of them code and test files`]]);
      const t = docsShare(m).total;
      expected.push(['docs', [`${n(t.docsOnly)} of ${n(t.commits)} commits changed only documentation`]]);
      const lean = findDecision(m, 'agents.delivery.2026-11-29-lean').revisions[0], sh = shareUnder(m, lean);
      expected.push(['lean', [`Before ${n(sh.other.commits)} ${n(sh.other.docsOnly)}`, `Under it ${n(sh.under.commits)} ${n(sh.under.docsOnly)}`]]);
    } else {
      raw.meta.findings.forEach((f, k) => {
        const v = m.revisions[f.revisionIndex], s = staleWork(v);
        const want = [f.line];
        if (s && f.values.files != null) want.push(`${n(f.values.files)} files in the tree were last changed while these words stood`);
        if (f.withIndex != null) want.push(`${n(commitsMadeUnderBoth(v, m.revisions[f.withIndex]).length)} commits were made while both texts stood`);
        expected.push([`finding-${k}`, want]);
      });
      const top = mostRewritten(m)[0];
      if (top) expected.push(['rewrites', [`${top.file} · ${top.rule} ${n(top.revisions)}`, `Every revision of “${top.rule}”`]]);
      const named = rulesOlderThanFiles(m);
      if (named.length) expected.push(['named', [`${n(named.length)} pairs`]]);
    }
    check(`${ds.name}: the cards are the expected ones`, JSON.stringify(head.cards) === JSON.stringify(expected.map(([id]) => id)), head.cards.join(', '));
    for (const [id, wants] of expected) {
      const pressed = await page.$eval(`#findings [data-finding="${id}"]`, (b) => b.getAttribute('aria-pressed'));
      if (pressed === 'true') await page.click(`#findings [data-finding="${id}"]`);   // the opening finding: toggle off, then on
      await page.click(`#findings [data-finding="${id}"]`);
      await new Promise((r) => setTimeout(r, 900));
      const panel = await text('#inspector');
      for (const w of wants) check(`${ds.name}: card ${id} panel shows “${w.slice(0, 90)}”`, panel.includes(w.replace(/\s+/g, ' ')), panel.includes(w.replace(/\s+/g, ' ')) ? '' : panel.slice(0, 300));
      const cy = await text('#cy-bash');
      check(`${ds.name}: card ${id} Cypher runs on ${store}`, cy.includes(store), cy);
      await page.screenshot({ path: path.join(out, `${ds.name}-card-${id}.png`) });
    }

    // Hover over a star, step with the keyboard, change theme, pause.
    const star = await page.evaluate(() => { const c = document.querySelector('#sky').getBoundingClientRect(); return { x: c.left, y: c.top, w: c.width, h: c.height }; });
    await page.click(`#findings [aria-pressed="true"]`).catch(() => {});
    let tipShown = false;
    for (let y = star.y + 50; y < star.y + star.h * 0.4 && !tipShown; y += 4) {
      for (let x = star.x + 140; x < star.x + star.w - 20 && !tipShown; x += 9) {
        await page.mouse.move(x, y);
        tipShown = await page.$eval('#tip', (el) => !el.hidden && /Rule ·/.test(el.textContent));
      }
    }
    check(`${ds.name}: pointing at a star explains it`, tipShown, tipShown ? (await text('#tip')).slice(0, 120) : 'no rule tooltip found');
    if (tipShown) await page.screenshot({ path: path.join(out, `${ds.name}-hover.png`) });
    await page.mouse.move(5, 5);
    await page.focus('#sky');
    await page.keyboard.press('ArrowRight');
    await page.keyboard.press('ArrowRight');
    await new Promise((r) => setTimeout(r, 300));
    const sr = await text('#sr-status');
    check(`${ds.name}: arrow keys step to a commit, and the screen-reader line says so`, /^Commit [0-9a-f]{7}/.test(sr), sr);
    await page.keyboard.press('ArrowDown');
    await new Promise((r) => setTimeout(r, 300));
    check(`${ds.name}: arrow down steps to a rule revision`, /revision 1|#1/.test(await text('#sr-status')) || / revision \d/.test(await text('#sr-status')), await text('#sr-status'));
    // A file pick: the panel follows the file back to the words in force.
    const filePath = m.files.find((f) => f.last)?.path;
    await page.$eval('#find', (el, v) => { el.value = v; el.dispatchEvent(new Event('change')); }, filePath);
    await new Promise((r) => setTimeout(r, 500));
    const filePanel = await text('#inspector');
    check(`${ds.name}: search picks a file and the panel shows it`, filePanel.includes(filePath), filePath);
    await page.click('#festive');
    await new Promise((r) => setTimeout(r, 500));
    await page.screenshot({ path: path.join(out, `${ds.name}-green-tree.png`) });
    await page.click('#theme-night');
    await page.click('#motion');
    const paused = await page.$eval('#motion', (b) => b.textContent);
    check(`${ds.name}: the Pause button pauses`, paused === 'Play motion', paused);
    await page.click('#motion');
    await page.keyboard.press('Escape');

    // A narrow screen.
    await page.setViewport({ width: 390, height: 860, isMobile: true, hasTouch: true });
    await new Promise((r) => setTimeout(r, 800));
    await page.screenshot({ path: path.join(out, `${ds.name}-narrow.png`) });
    const rulesOpen = await page.$eval('#sky', (c) => c.getBoundingClientRect().width);
    check(`${ds.name}: the sky fits a narrow screen`, rulesOpen <= 390, `${Math.round(rulesOpen)} px wide`);
    await page.setViewport({ width: 1440, height: 1000 });

    // The box “Run Cypher here”, and “Run it in this page” beside the sky.
    const live = await checkLive(page, ds, raw, m);
    await page.evaluate(() => window.scrollTo(0, 0));

    if (ds.kind === 'build') {
      await page.click('.switch button[data-view="loop"]');
      await new Promise((r) => setTimeout(r, 3500));
      await page.screenshot({ path: path.join(out, 'constellate-loop.png') });
      check('constellate: the recorded loop view still opens', (await text('#loop-lede')).startsWith('The public recording of one live Claude Code run'));
      await page.click('.switch button[data-view="build"]');
    } else {
      // Choosing this repository again from an outside one puts its own build back, and its own words only.
      await page.click('#repos [data-repo="constellate"]');
      await new Promise((r) => setTimeout(r, 1200));
      const boxNow = () => page.evaluate(() => ({ sets: [...document.querySelectorAll('#live-sets button')].map((b) => b.dataset.set), pressed: document.querySelector('#live-sets [aria-pressed="true"]')?.dataset.set,
        q: document.querySelector('#live-q').value, shown: document.querySelector('#live-out').childElementCount, note: document.querySelector('#live-outside-note').hidden }));
      const back = await page.evaluate(() => ({ url: location.search, note: document.querySelector('#outside-note').hidden, lede: document.querySelector('#build-lede').innerText }));
      check(`${ds.name}: choosing Constellate again shows its own build`, back.url === '' && back.note && back.lede.includes("commits in this repository's history"), JSON.stringify(back).slice(0, 160));
      const box = await boxNow();
      check(`${ds.name}: back on Constellate, the box opens on the recorded loop again, with no outside note`, box.pressed === 'loop' && box.q === loopText && box.note, `pressed ${box.pressed}`);
      if (outsideIsWhole(raw)) {
        const set = `outside:${ds.name}`;
        check(`${ds.name}: its copy stays on offer in the box, and its last answer is not left under the loop's query`, box.sets.includes(set) && box.shown === 0, box.sets.join(', '));
        // A query the visitor typed stays, with its store, when the repository changes.
        await page.click(`#repos [data-repo="${ds.name}"]`);
        await new Promise((r) => setTimeout(r, 1200));
        await page.focus('#live-q');
        await page.keyboard.type('// mine ');
        const mine = await boxNow();
        await page.click('#repos [data-repo="constellate"]');
        await new Promise((r) => setTimeout(r, 1200));
        const kept = await boxNow();
        check(`${ds.name}: a query the visitor typed stays in the box, with its store, when the repository changes`, mine.pressed === set && mine.q.includes('// mine ') && kept.q === mine.q && kept.pressed === set, `pressed ${kept.pressed}`);
      }
    }
    const fetched = requests.filter((r) => r.includes('data/'));
    check(`${ds.name}: data files fetched`, ds.kind === 'build' ? !fetched.some((r) => r.includes('outside-')) : fetched.filter((r) => r.includes('outside-')).every((r) => r.endsWith(ds.file)), fetched.join(', '));
    check(`${ds.name}: no console error and no failed request`, problems.length === 0, problems.join(' | ').slice(0, 400));
    report.push({ dataset: ds.name, readyMs: ready, firstDraw, frameStats, pickedStats, commits: m.commits.length, files: m.files.length, revisions: m.revisions.length, live });
    await page.close();
  }
} finally {
  await browser.close();
  server.kill();
}
for (const r of report) {
  console.log(`perf  ${r.dataset}: ${n(r.commits)} commits, ${n(r.files)} files, ${n(r.revisions)} revisions; page ready ${r.readyMs} ms; first sky draw ${r.firstDraw.map((d) => `${d.ms.toFixed(1)} ms`).join(', ')}; ` +
    [['during the opening sweep', r.frameStats], ['opened on the first finding', r.pickedStats]].map(([k, s]) => `${k}: ${s.frames} frames in 3 s, mean ${s.mean.toFixed(1)} ms, p95 ${s.p95.toFixed(1)} ms, max ${s.max.toFixed(1)} ms`).join('; '));
}
for (const r of report) console.log(`live  ${r.dataset}: ${r.live.filter(Boolean).join('; ')}`);
console.log(`${failed ? 'FAILED' : 'PASSED'}: ${passed} passed, ${failed} failed. Screenshots in ${out}`);
process.exit(failed ? 1 : 0);
