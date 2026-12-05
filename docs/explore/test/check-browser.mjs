// Opens the explorer in a real headless Chrome, once for this repository's build and once for each outside
// dataset in docs/explore/data/datasets.json, and checks what a visitor sees.
//
//   node docs/explore/test/check-browser.mjs --puppeteer <folder that holds node_modules/puppeteer-core>
//        [--chrome <chrome.exe>] [--out <folder for screenshots>] [--profile <empty folder for Chrome's profile>]
//
// puppeteer-core is not a dependency of this repository: the check takes it from a folder you name. It serves
// docs/ with `python -m http.server` on a free port bound to 127.0.0.1 and stops it at the end. For each dataset:
// the page loads with no console error and no failed request; the sky draws (its first draw is timed by the page
// itself) and animates (frame times are measured); each finding card, clicked, shows the numbers the data file
// gives (computed here with the page's own model.js); the screenshot is saved. Exits 1 on any failure.
import { createRequire } from 'node:module';
import { spawn } from 'node:child_process';
import { readFileSync, mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import net from 'node:net';
import path from 'node:path';
import { decodeBuild, staleWork, docsShare, findDecision, shareUnder, mostRewritten, rulesOlderThanFiles, commitsMadeUnderBoth } from '../js/model.js';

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

let passed = 0, failed = 0;
function check(name, ok, detail = '') {
  if (ok) { passed++; console.log(`ok    ${name}${detail ? `: ${detail}` : ''}`); } else { failed++; console.log(`FAIL  ${name}${detail ? `: ${detail}` : ''}`); }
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
      const back = await page.evaluate(() => ({ url: location.search, note: document.querySelector('#outside-note').hidden, lede: document.querySelector('#build-lede').innerText }));
      check(`${ds.name}: choosing Constellate again shows its own build`, back.url === '' && back.note && back.lede.includes("commits in this repository's history"), JSON.stringify(back).slice(0, 160));
    }
    const fetched = requests.filter((r) => r.includes('data/'));
    check(`${ds.name}: data files fetched`, ds.kind === 'build' ? !fetched.some((r) => r.includes('outside-')) : fetched.filter((r) => r.includes('outside-')).every((r) => r.endsWith(ds.file)), fetched.join(', '));
    check(`${ds.name}: no console error and no failed request`, problems.length === 0, problems.join(' | ').slice(0, 400));
    report.push({ dataset: ds.name, readyMs: ready, firstDraw, frameStats, pickedStats, commits: m.commits.length, files: m.files.length, revisions: m.revisions.length });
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
console.log(`${failed ? 'FAILED' : 'PASSED'}: ${passed} passed, ${failed} failed. Screenshots in ${out}`);
process.exit(failed ? 1 : 0);
