// Draws callouts on a screenshot for the written guide (docs/walkthrough/): numbered markers, arrows from a label to a
// point, boxes around a region, and a band under the picture with a caption, the key to the numbers and the picture's
// source. Colours are the app's Night palette; the text is Inter when its files are found, else Segoe UI or the system's.
//
// No npm package: it fills annotate.html (beside this file) with the picture and the spec, opens it in a headless Chrome
// or Edge already on the machine, talks to it over the DevTools protocol with Node's own WebSocket (Node 22 or later), and
// saves the page's pixels as a PNG at the picture's own size (one CSS pixel is one pixel). Nothing is sent anywhere: the
// page is a local file and loads nothing from the network.
//
//   node tools/docs/annotate.mjs <spec.json> [more specs...] [--in <picture.png>] [--out <annotated.png>]
//        [--chrome <path to chrome or msedge>] [--fonts <folder with inter-latin-*-normal.woff2>]
//
// --in and --out take the place of the spec's "in" and "out", and work with one spec only. Chrome is found from
// --chrome, then CHROME_PATH, then the usual install folders. Inter is found from --fonts, then CONSTELLATE_FONTS,
// then the video kit's folder on the machine where the guide is made (D:/Constellate/video/fonts).
//
// A spec is JSON. Coordinates are pixels of the input picture, from its top left corner, whatever "crop" keeps:
// {
//   "in": "picture.png",                 relative to the spec's folder
//   "out": "annotated.png",              relative to the spec's folder; default: <in>.annotated.png
//   "crop": [x, y, width, height],       keep only this part of the picture (default: all of it)
//   "accent": "amber",                   amber (default), white, violet, blue, green, red, or a CSS colour
//   "labelWidth": 280,                   the widest a label grows before it wraps, in pixels
//   "caption": "One short sentence.",    the band's first line
//   "source": "Where the picture came from: the take, its step and time.",
//   "markers": [{ "at": [x, y], "n": 1, "key": "What 1 points at" }],
//   "arrows":  [{ "from": [x, y], "to": [x, y], "text": "Label", "n": 2, "key": "...", "bend": 0, "dashed": false }],
//   "boxes":   [{ "rect": [x, y, w, h], "text": "Label", "n": 3, "key": "...", "dashed": false,
//                "labelSide": "above" | "below", "labelAt": [x, y] }]
// }
// An arrow's label is centred on "from" and the arrow runs from its edge to "to"; "bend" curves it by that many pixels.
// A marker's or box's "key" (with its "n") is listed in the band. The tool prints a warning when a label had to be moved
// to stay inside the picture, or a point is outside it, and exits with 1 when a spec could not be drawn.
import { spawn } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const argv = process.argv.slice(2);
const options = {}; const specs = [];
for (let i = 0; i < argv.length; i++) {
  if (argv[i].startsWith('--')) options[argv[i].slice(2)] = argv[++i];
  else specs.push(argv[i]);
}
if (specs.length === 0) { console.error('Give a spec file: node tools/docs/annotate.mjs <spec.json> [--in <png>] [--out <png>]'); process.exit(2); }
if (specs.length > 1 && (options.in || options.out)) { console.error('--in and --out work with one spec only.'); process.exit(2); }
if (typeof WebSocket !== 'function') { console.error(`Node ${process.versions.node} has no WebSocket; use Node 22 or later.`); process.exit(2); }

function findChrome() {
  const local = process.env.LOCALAPPDATA || '';
  const candidates = [options.chrome, process.env.CHROME_PATH,
    'C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Google/Chrome/Application/chrome.exe',
    local && path.join(local, 'Google/Chrome/Application/chrome.exe'),
    'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', 'C:/Program Files/Microsoft/Edge/Application/msedge.exe',
    '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', '/Applications/Chromium.app/Contents/MacOS/Chromium',
    '/usr/bin/google-chrome', '/usr/bin/chromium', '/usr/bin/chromium-browser'].filter(Boolean);
  const found = candidates.find((c) => existsSync(c));
  if (!found) { console.error(`No Chrome, Chromium or Edge found. Looked in:\n  ${candidates.join('\n  ')}\nGive one with --chrome.`); process.exit(2); }
  return found;
}

function fontFaces() {
  const folders = [options.fonts, process.env.CONSTELLATE_FONTS, 'D:/Constellate/video/fonts'].filter(Boolean);
  for (const folder of folders) {
    const faces = [400, 500, 600].map((w) => [w, path.join(folder, `inter-latin-${w}-normal.woff2`)]).filter(([, f]) => existsSync(f));
    if (faces.length) {
      return { folder, css: faces.map(([w, f]) => `@font-face { font-family: 'Inter'; font-style: normal; font-weight: ${w}; ` +
        `src: url(data:font/woff2;base64,${readFileSync(f).toString('base64')}) format('woff2'); }`).join('\n') };
    }
  }
  return { folder: null, css: '' };
}

/** Width and height from a PNG's header. */
function pngSize(bytes, file) {
  if (bytes.readUInt32BE(0) !== 0x89504e47 || bytes.toString('ascii', 12, 16) !== 'IHDR') throw new Error(`${file} is not a PNG`);
  return [bytes.readUInt32BE(16), bytes.readUInt32BE(20)];
}

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

/** A connection to the browser over the DevTools protocol: send a command, wait for an event. */
async function devtools(url) {
  const ws = new WebSocket(url);
  await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = () => reject(new Error('The DevTools connection failed.')); });
  let next = 0; const pending = new Map(); const waiting = [];
  ws.onmessage = (message) => {
    const m = JSON.parse(message.data);
    if (m.id && pending.has(m.id)) {
      const { resolve, reject } = pending.get(m.id); pending.delete(m.id);
      if (m.error) reject(new Error(`${m.error.message} ${m.error.data || ''}`.trim())); else resolve(m.result);
    } else if (m.method) {
      const i = waiting.findIndex((w) => w.method === m.method && w.session === m.sessionId);
      if (i >= 0) waiting.splice(i, 1)[0].resolve(m.params);
    }
  };
  return {
    send: (method, params = {}, session) => new Promise((resolve, reject) => {
      const id = ++next; pending.set(id, { resolve, reject });
      ws.send(JSON.stringify(session ? { id, method, params, sessionId: session } : { id, method, params }));
    }),
    once: (method, session) => new Promise((resolve) => waiting.push({ method, session, resolve })),
    close: () => ws.close(),
  };
}

async function main() {
  const template = readFileSync(path.join(here, 'annotate.html'), 'utf8');
  const fonts = fontFaces();
  const chrome = findChrome();
  const jobs = specs.map((file) => {
    const specPath = path.resolve(file);
    const spec = JSON.parse(readFileSync(specPath, 'utf8'));
    const base = path.dirname(specPath);
    const input = path.resolve(options.in ? process.cwd() : base, options.in || spec.in || '');
    if (!spec.in && !options.in) throw new Error(`${file}: give "in" or --in.`);
    const output = options.out ? path.resolve(options.out) : spec.out ? path.resolve(base, spec.out)
      : input.replace(/\.png$/i, '') + '.annotated.png';
    return { file, spec, input, output };
  });
  // Chrome's profile and the filled pages live beside the first output, not on the system drive, and are removed after.
  const work = path.join(path.dirname(jobs[0].output), `.annotate-${process.pid}`);
  mkdirSync(work, { recursive: true });
  const browser = spawn(chrome, ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--no-first-run', '--no-default-browser-check',
    '--disable-extensions', '--force-device-scale-factor=1', '--remote-debugging-port=0', `--user-data-dir=${path.join(work, 'profile')}`, 'about:blank'],
  { stdio: 'ignore' });
  let failed = 0;
  try {
    const portFile = path.join(work, 'profile', 'DevToolsActivePort');
    for (let i = 0; i < 150 && !existsSync(portFile); i++) await sleep(100);
    if (!existsSync(portFile)) throw new Error(`Chrome did not open its DevTools port (${chrome}).`);
    await sleep(100);
    const [port, endpoint] = readFileSync(portFile, 'utf8').split(/\r?\n/);
    const cdp = await devtools(`ws://127.0.0.1:${port}${endpoint}`);
    const { targetId } = await cdp.send('Target.createTarget', { url: 'about:blank' });
    const { sessionId } = await cdp.send('Target.attachToTarget', { targetId, flatten: true });
    await cdp.send('Page.enable', {}, sessionId);
    for (const [n, job] of jobs.entries()) {
      try {
        const bytes = readFileSync(job.input);
        const [iw, ih] = pngSize(bytes, job.input);
        const crop = job.spec.crop || [0, 0, iw, ih];
        if (crop[0] < 0 || crop[1] < 0 || crop[0] + crop[2] > iw || crop[1] + crop[3] > ih) throw new Error(`the crop ${crop.join(', ')} is outside the ${iw} x ${ih} picture`);
        const filled = { ...job.spec, crop, imageWidth: iw, imageHeight: ih, image: `data:image/png;base64,${bytes.toString('base64')}` };
        const page = template.replace('/*FONTS*/', () => fonts.css).replace('/*SPEC*/', () => JSON.stringify(filled).replace(/</g, '\\u003c'));
        const pagePath = path.join(work, `page-${n}.html`);
        writeFileSync(pagePath, page);
        await cdp.send('Emulation.setDeviceMetricsOverride', { width: crop[2], height: crop[3] + 600, deviceScaleFactor: 1, mobile: false }, sessionId);
        const loaded = cdp.once('Page.loadEventFired', sessionId);
        await cdp.send('Page.navigate', { url: pathToFileURL(pagePath).href }, sessionId);
        await Promise.race([loaded, sleep(20000).then(() => { throw new Error('the page did not load in 20 s'); })]);
        const { result, exceptionDetails } = await cdp.send('Runtime.evaluate', { expression: 'window.__annotated', awaitPromise: true, returnByValue: true }, sessionId);
        if (exceptionDetails) throw new Error(`the page failed: ${exceptionDetails.exception?.description || exceptionDetails.text}`);
        const { width, height, warnings, interFaces } = result.value;
        await cdp.send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false }, sessionId);
        const shot = await cdp.send('Page.captureScreenshot', { format: 'png', clip: { x: 0, y: 0, width, height, scale: 1 }, captureBeyondViewport: true }, sessionId);
        mkdirSync(path.dirname(job.output), { recursive: true });
        writeFileSync(job.output, Buffer.from(shot.data, 'base64'));
        console.log(`${job.output}  ${width} x ${height}  (from ${path.basename(job.input)}; font: ${interFaces ? `Inter, ${interFaces} weights` : 'Inter not found, system font'})`);
        for (const w of warnings) console.log(`  warning: ${w}`);
      } catch (error) {
        failed++;
        console.error(`${job.file}: ${error.message}`);
      }
    }
    await cdp.send('Browser.close').catch(() => {});
    cdp.close();
  } finally {
    const exited = new Promise((r) => browser.once('exit', r));
    await Promise.race([exited, sleep(5000)]);
    if (browser.exitCode === null) browser.kill();
    for (let i = 0; i < 10; i++) {
      try { rmSync(work, { recursive: true, force: true }); break; } catch { await sleep(300); }
    }
  }
  if (failed) process.exit(1);
}

main().catch((error) => { console.error(error.message); process.exit(1); });
