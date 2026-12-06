// The sky: the build of this repository on one canvas. Time runs left to right. Above the horizon are
// the rules (one row per decision, one star per revision); the horizon carries the brief states; below
// it is the work (one point per commit, in the band of the files it touched, and files as dust).
//
// Two layers. The base layer holds every mark and is redrawn only when something changes. The motion
// layer is drawn over it on each frame: stars breathe, and sparks travel along edges that are in the
// graph (a commit to the brief it was made under, a picked star to the commits made under it, a picked
// commit up its path). The first time the sky is on screen it is painted once from the first day to the
// last, in recorded order, with a light at the front. Motion adds no mark and no number. It stops for prefers-reduced-motion, for the
// page's own Pause button, when the tab is hidden and when the sky is off screen.

import { commitsUnder, staleWork, revisionsInForce, rulesOlderThanFiles } from './model.js';

const C = {
  skyTop: '#132039', skyLow: '#0f1829', ground: '#0b1322', grid: 'rgba(92,116,156,.28)', horizon: '#5b7299',
  text: '#f0f4fc', muted: '#b5c3d8', faint: '#8494ad',
  track: 'rgba(162,202,255,.16)', star: '#cfe2ff', replaced: '#93a0b6', brief: '#a2caff',
  code: '#86aee6', docs: '#a99ce0', dust: 'rgba(181,195,216,.30)', merge: 'rgba(181,195,216,.45)',
  lit: '#e8f1ff', amber: '#ffc46b', amberDust: 'rgba(255,196,107,.95)', white: '#ffffff', docsBright: '#d3c8ff',
};
const HOUR = 3600e3, DAY = 24 * HOUR;
const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

function frac(text) {
  // A stable number in [0, 1) from a string (FNV-1a), to spread marks inside their band.
  let h = 2166136261;
  for (let i = 0; i < text.length; i++) { h ^= text.charCodeAt(i); h = Math.imul(h, 16777619); }
  return ((h >>> 0) % 100000) / 100000;
}

const FAN_CAP = 1200;        // more lines than any revision has today; above it the fan draws an even sample and says so
const nf = new Intl.NumberFormat('en-GB');

const INTRO_MS = 4200;       // the opening sweep, from the first day to the last
const LIGHTS = ['255,84,84', '96,160,255', '84,224,128', '255,214,84'];   // tree lights: decoration only, see setFestive
const TRAIL = 110;           // how far behind the sweep's front a mark still glows, in pixels

export function createSky(canvas, model, { onPick, onHover, onIntroDone = () => {}, reducedMotion = () => false }) {
  // The rule files above the horizon and the bands below it come with the dataset: this repository's three brief
  // files and seven bands, or an outside repository's instruction files and its largest top-level folders.
  const GROUPS = model.groups, BANDS = model.bands;
  const main = canvas.getContext('2d');
  const baseCanvas = document.createElement('canvas');
  const ctx = baseCanvas.getContext('2d');   // every mark is drawn on the base layer
  const frameCanvas = document.createElement('canvas');   // the sky with no marks yet, for the opening sweep
  const fctx = frameCanvas.getContext('2d');
  let intro = { state: 'pending', start: 0 };              // pending -> running -> done
  let dpr = 1;
  // A star's size says how many commits were made while its words were in the briefs.
  const underCount = new Map(model.revisions.map((v) => [v, commitsUnder(v).length]));
  const maxUnder = Math.max(1, ...underCount.values());
  const starsBySize = [...model.revisions].sort((a, b) => underCount.get(b) - underCount.get(a));
  const count = (k, one, many) => `${nf.format(k)} ${k === 1 ? one : many}`;
  const commitsByTime = [...model.commits].sort((a, b) => a.t - b.t || a.i - b.i);
  const rowOrder = [];
  for (const [path] of GROUPS) {
    const ds = model.decisions.filter((d) => d.path === path).sort((a, b) => a.revisions[0].t - b.revisions[0].t || (a.key < b.key ? -1 : 1));
    rowOrder.push(ds);
  }
  const revisionOrder = rowOrder.flat().flatMap((d) => d.revisions);
  const bandWeight = BANDS.map((_, i) => Math.sqrt(model.commits.filter((c) => c.band === i).length + 0.3 * model.files.filter((f) => f.band === i).length) + 3);

  let L = null;               // layout
  let state = { selected: null, mode: null };
  let derived = null;         // what the selection lights
  let hover = null;
  let grid = null;
  let anim = 1, animStart = 0, raf = 0;
  const sparks = [], flashes = [];   // the motion layer's particles
  let loop = 0, lastTick = 0, spawnDebt = 0, onScreen = true;
  let festive = false;        // the Green tree colour theme. Marks stay where the data puts them; only colours change.
  const commitsWithBrief = model.commits.filter((c) => c.brief);
  const docsCommits = commitsWithBrief.filter((c) => c.docsOnly);
  const headStars = model.revisions.filter((v) => v.isHead);
  // Rules whose words name a file that changed after them (query 06); drawn only when that finding is on.
  let named = null;
  const commitsByDay = new Map();
  for (const c of model.commits) { const r = commitsByDay.get(c.day) || { n: 0, d: 0 }; r.n++; if (c.docsOnly) r.d++; commitsByDay.set(c.day, r); }

  function resize() {
    const W = Math.max(300, canvas.clientWidth);
    const narrow = W < 640;
    let H = narrow ? 560 : Math.round(Math.min(740, Math.max(600, W * 0.6)));
    const gutter = narrow ? 8 : 126, right = W - 12, top = 44, axisH = 30;
    const gap = 7, rows = rowOrder.flat().length;
    // An outside repository can have many more rules than this one; each row keeps a least height, and the sky
    // grows taller rather than letting rows run into each other. This repository's own sky never needs it.
    const minRow = model.outside ? (narrow ? 3 : 3.6) : 0;
    // An outside group with one or two rules still gets room for its gutter label, so labels do not touch.
    const minGroup = model.outside && !narrow ? 18 : 0, groupRows = rowOrder.map((ds) => ds.length);
    const groupPad = (rh) => groupRows.reduce((s, n) => s + Math.max(0, minGroup - n * rh), 0);
    let horizon = Math.round(H * 0.45);
    const needed = Math.ceil(top + 14 + rows * minRow + groupPad(minRow) + gap * (GROUPS.length - 1));
    if (needed > horizon) { H += needed - horizon; horizon = needed; }
    const bottom = H - axisH;
    canvas.style.height = H + 'px';
    dpr = Math.min(2, window.devicePixelRatio || 1);
    canvas.width = baseCanvas.width = frameCanvas.width = Math.round(W * dpr); canvas.height = baseCanvas.height = frameCanvas.height = Math.round(H * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    sparks.length = 0; flashes.length = 0;
    const t0 = model.t0 - 4 * HOUR, t1 = model.t1 + 4 * HOUR;
    // Time runs left to right. With a scope (an outside store that holds the commits since a day, and the earlier
    // ones the graph needs), the time before the scope is pressed into a narrow strip at the left.
    let x, tAt, scope = null;
    if (model.scopeStart && model.t0 < model.scopeStart) {
      const pre = Math.round(Math.min(64, (right - gutter) * 0.07)), gapPx = 8, s = model.scopeStart;
      const a = gutter + pre + gapPx;
      x = (t) => (t < s ? gutter + ((t - t0) / (s - t0)) * pre : a + ((t - s) / (t1 - s)) * (right - a));
      tAt = (px) => (px < gutter + pre + gapPx / 2 ? t0 + ((px - gutter) / pre) * (s - t0) : s + ((px - a) / (right - a)) * (t1 - s));
      scope = { start: s, x: gutter + pre + gapPx / 2, preRight: gutter + pre, mainLeft: a };
    } else {
      x = (t) => gutter + ((t - t0) / (t1 - t0)) * (right - gutter);
      tAt = (px) => t0 + ((px - gutter) / (right - gutter)) * (t1 - t0);
    }
    // Rule rows.
    const free = horizon - 14 - top - gap * (GROUPS.length - 1);
    let rowH = free / rows;
    for (let k = 0; k < 3; k++) rowH = Math.max(1, (free - groupPad(rowH)) / rows);
    const rowY = new Map(), groupSpan = [];
    let y = top;
    rowOrder.forEach((ds) => {
      // The group's rows sit in the middle of its span, which is at least minGroup tall.
      const span = Math.max(ds.length * rowH, minGroup);
      const start = y + (span - ds.length * rowH) / 2;
      let ry = start + rowH / 2;
      for (const d of ds) { rowY.set(d, ry); ry += rowH; }
      groupSpan.push([start, ry - rowH / 2]);
      y += span + gap;
    });
    // Bands.
    const mergeY = horizon + 10, bandTop = horizon + 20, bandBottom = bottom - 4;
    const minH = 16, sum = bandWeight.reduce((a, b) => a + b, 0);
    const avail = bandBottom - bandTop - (BANDS.length - 1) * 2;
    let hs = bandWeight.map((w) => Math.max(minH, (w / sum) * avail));
    const scale = (avail - hs.filter((h) => h === minH).length * minH) / hs.filter((h) => h > minH).reduce((a, b) => a + b, 0);
    hs = hs.map((h) => (h === minH ? h : h * scale));
    const bands = []; let by = bandTop;
    for (const h of hs) { bands.push({ y0: by, h }); by += h + 2; }
    L = { W, H, narrow, gutter, right, top, horizon, bottom, axisH, t0, t1, x, tAt, scope, rowY, rowH, groupSpan, mergeY, bands, pos: new Map() };
    // Positions.
    for (const v of model.revisions) L.pos.set(v, [x(v.t), rowY.get(v.decision)]);
    for (const b of model.briefs) L.pos.set(b, [x(b.t), horizon]);
    for (const c of model.commits) {
      if (c.band < 0) { L.pos.set(c, [x(c.t), mergeY + (frac(c.hash) - 0.5) * 6]); continue; }
      const band = bands[c.band];
      L.pos.set(c, [x(c.t), band.y0 + 3 + frac(c.hash) * (band.h - 6)]);
    }
    for (const f of model.files) {
      if (!f.last) continue;
      const band = bands[f.band];
      L.pos.set(f, [x(f.last.t) + (frac(f.path + '#') - 0.5) * 3, band.y0 + 2 + frac(f.path) * (band.h - 4)]);
    }
    buildGrid();
    draw();
  }

  function buildGrid() {
    const cell = 12, cols = Math.ceil(L.W / cell) + 1, rows = Math.ceil(L.H / cell) + 1;
    grid = { cell, cols, cells: new Array(cols * rows) };
    const add = (obj, r) => {
      const [px, py] = L.pos.get(obj);
      const gx = Math.floor(px / cell), gy = Math.floor(py / cell);
      const k = gy * cols + gx;
      (grid.cells[k] ||= []).push({ obj, x: px, y: py, r });
    };
    for (const f of model.files) if (f.last) add(f, 1);
    for (const c of model.commits) add(c, 2);
    for (const b of model.briefs) add(b, 3);
    for (const v of model.revisions) add(v, 4);
  }

  function hitTest(px, py, radius) {
    const { cell, cols } = grid;
    let best = null, bestScore = Infinity;
    const reach = Math.ceil(radius / cell);
    const gx = Math.floor(px / cell), gy = Math.floor(py / cell);
    for (let j = gy - reach; j <= gy + reach; j++) {
      for (let i = gx - reach; i <= gx + reach; i++) {
        if (i < 0 || j < 0 || i >= cols) continue;
        for (const e of grid.cells[j * cols + i] || []) {
          const d = Math.hypot(e.x - px, e.y - py);
          if (d > radius) continue;
          const score = d - e.r * 2.5; // prefer rules, then briefs, then commits, then files
          if (score < bestScore) { bestScore = score; best = e.obj; }
        }
      }
    }
    return best;
  }

  // ---- What a selection lights ----------------------------------------------------------------
  function derive() {
    const s = state.selected;
    derived = { lit: new Set(), litBriefs: new Set(), amberFiles: new Set(), amberCommits: new Set(), path: null, ring: new Set(), fan: null, stale: null, carry: null };
    canvas.dataset.carriers = '0';
    if (!s) return;
    if (s.kind === 'revision' && state.carry?.length) {
      // A finding about quoted words: every revision that carries them, and the commits made while any one stood.
      const carry = state.carry;
      const under = [...new Set(carry.flatMap((v) => commitsUnder(v)))].sort((a, b) => a.t - b.t || a.i - b.i);
      for (const c of under) derived.lit.add(c);
      for (const v of carry) for (const b of v.briefs) derived.litBriefs.add(b);
      const step = Math.max(1, Math.ceil(under.length / FAN_CAP));
      derived.fan = { all: under.length, drawn: under.filter((_, i) => i % step === 0) };
      derived.carry = carry;
      for (const v of carry) derived.ring.add(v);
      canvas.dataset.carriers = String(carry.length);
      canvas.dataset.carriedCommits = String(under.length);
      return;
    }
    if (s.kind === 'revision') {
      const under = commitsUnder(s);
      for (const c of under) derived.lit.add(c);
      for (const b of s.briefs) derived.litBriefs.add(b);
      const stale = staleWork(s);
      derived.stale = stale;
      if (stale) { for (const f of stale.files) derived.amberFiles.add(f); for (const c of stale.commits) derived.amberCommits.add(c); }
      // The fan: one faint line from the star to each commit made under it (an even sample above FAN_CAP).
      const step = Math.max(1, Math.ceil(under.length / FAN_CAP));
      derived.fan = { all: under.length, drawn: under.filter((_, i) => i % step === 0) };
      derived.ring.add(s);
    } else if (s.kind === 'commit') {
      derived.path = pathFrom(s);
      for (const { file } of s.files) derived.ring.add(file);
    } else if (s.kind === 'file') {
      for (const c of touchesOf(s)) derived.lit.add(c);
      derived.ring.add(s);
      if (s.last) derived.path = pathFrom(s.last);
    }
  }

  /** The commits drawn as having changed a file: every touch here, or only its last change in an outside store. */
  function touchesOf(f) { return model.outside ? (f.last ? [f.last] : []) : f.touches; }

  function pathFrom(commit) {
    if (!commit.brief) return { commit, brief: null, revisions: [] };
    return { commit, brief: commit.brief, revisions: revisionsInForce(commit) };
  }

  // ---- Drawing ----------------------------------------------------------------------------------
  function dot(x, y, r, fill) { ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); ctx.fillStyle = fill; ctx.fill(); }
  function ring(x, y, r, stroke, width = 1) { ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); ctx.strokeStyle = stroke; ctx.lineWidth = width; ctx.stroke(); }
  function diamond(x, y, r, fill, stroke) {
    ctx.beginPath(); ctx.moveTo(x, y - r); ctx.lineTo(x + r, y); ctx.lineTo(x, y + r); ctx.lineTo(x - r, y); ctx.closePath();
    if (fill) { ctx.fillStyle = fill; ctx.fill(); }
    if (stroke) { ctx.strokeStyle = stroke; ctx.lineWidth = 1; ctx.stroke(); }
  }
  function label(text, x, y, color, { align = 'left', size = 11, weight = 400, baseline = 'middle', bg = null } = {}) {
    ctx.font = `${weight} ${size}px system-ui, -apple-system, "Segoe UI", sans-serif`;
    ctx.textAlign = align; ctx.textBaseline = baseline;
    if (bg) {
      const w = ctx.measureText(text).width, x0 = align === 'right' ? x - w : align === 'center' ? x - w / 2 : x;
      ctx.fillStyle = bg; ctx.fillRect(x0 - 3, y - size * 0.7, w + 6, size * 1.4);
    }
    ctx.fillStyle = color; ctx.fillText(text, x, y);
  }
  const fmtDay = (t) => { const d = new Date(t); return `${d.getUTCDate()} ${MONTHS[d.getUTCMonth()]}`; };
  /** The largest font size, at most `size`, at which a gutter label fits in `width` pixels. */
  function fitSize(text, width, size) {
    ctx.font = `400 ${size}px system-ui, -apple-system, "Segoe UI", sans-serif`;
    const w = ctx.measureText(text).width;
    return w <= width ? size : Math.max(8, Math.floor(size * (width / w) * 10) / 10);
  }

  function drawFrame() {
    const { W, H, horizon, bottom, gutter, right, x } = L;
    ctx.clearRect(0, 0, W, H);
    const g = ctx.createLinearGradient(0, 0, 0, horizon);
    g.addColorStop(0, C.skyTop); g.addColorStop(1, C.skyLow);
    ctx.fillStyle = g; ctx.fillRect(0, 0, W, horizon);
    ctx.fillStyle = C.ground; ctx.fillRect(0, horizon, W, H - horizon);
    // Haze: soft light behind the marks. It is decoration, larger and fainter than any mark.
    for (const [fx, fy, fr, col] of [[0.24, 0.30, 0.34, '92,140,220'], [0.66, 0.16, 0.30, '120,110,220'], [0.88, 0.62, 0.26, '80,150,210']]) {
      const hx = gutter + (right - gutter) * fx, hy = horizon * fy, hr = (right - gutter) * fr;
      const hz = ctx.createRadialGradient(hx, hy, 0, hx, hy, hr);
      hz.addColorStop(0, `rgba(${col},.11)`); hz.addColorStop(1, `rgba(${col},0)`);
      ctx.fillStyle = hz; ctx.fillRect(0, 0, W, horizon);
    }
    const glow = ctx.createLinearGradient(0, horizon - 46, 0, horizon + 30);
    glow.addColorStop(0, 'rgba(120,160,230,0)'); glow.addColorStop(0.6, 'rgba(120,160,230,.10)'); glow.addColorStop(1, 'rgba(120,160,230,0)');
    ctx.fillStyle = glow; ctx.fillRect(gutter, horizon - 46, right - gutter, 76);
    // Day grid and axis. Over a long history a line per day would fill the sky, so it becomes a line per month.
    const from = L.scope ? L.scope.start : L.t0;
    const first = Math.ceil(from / DAY) * DAY;
    const pxPerDay = x(first + DAY) - x(first);
    ctx.lineWidth = 1;
    if (pxPerDay >= 3) {
      const every = Math.max(1, Math.ceil(46 / pxPerDay));
      for (let t = first, k = 0; t <= L.t1; t += DAY, k++) {
        const px = Math.round(x(t)) + 0.5;
        ctx.strokeStyle = C.grid; ctx.beginPath(); ctx.moveTo(px, L.top - 6); ctx.lineTo(px, bottom); ctx.stroke();
        if (k % every === 0 && px + 42 < W) label(fmtDay(t), px + 3, bottom + 14, C.muted, { size: 11 });
      }
    } else {
      const d0 = new Date(from);
      const every = Math.max(1, Math.ceil(62 / (pxPerDay * 30.4)));
      for (let m = d0.getUTCMonth() + (d0.getUTCDate() > 1 ? 1 : 0), y = d0.getUTCFullYear(), k = 0; ; m++, k++) {
        const t = Date.UTC(y, m, 1);
        if (t > L.t1) break;
        const px = Math.round(x(t)) + 0.5, d = new Date(t);
        ctx.strokeStyle = C.grid; ctx.beginPath(); ctx.moveTo(px, L.top - 6); ctx.lineTo(px, bottom); ctx.stroke();
        if (k % every === 0 && px + 56 < W) label(`${MONTHS[d.getUTCMonth()]} ${d.getUTCFullYear()}`, px + 3, bottom + 14, C.muted, { size: 11 });
      }
    }
    if (L.scope) {
      // The strip before the scope: only the earlier commits the graph needs, pressed together in time order.
      const s = L.scope;
      ctx.fillStyle = 'rgba(11,19,34,.55)'; ctx.fillRect(gutter, L.top - 6, s.preRight - gutter + 2, bottom - L.top + 6);
      ctx.strokeStyle = C.faint; ctx.setLineDash([3, 3]); ctx.beginPath(); ctx.moveTo(Math.round(s.x) + 0.5, L.top - 6); ctx.lineTo(Math.round(s.x) + 0.5, bottom); ctx.stroke(); ctx.setLineDash([]);
      label('earlier', (gutter + s.preRight) / 2, bottom + 14, C.faint, { size: 10.5, align: 'center' });
      label(`scope from ${fmtDay(s.start)} ${new Date(s.start).getUTCFullYear()}`, s.x + 4, L.top - 14, C.faint, { size: 10 });
    }
    // Horizon.
    ctx.strokeStyle = C.horizon; ctx.lineWidth = 1;
    ctx.beginPath(); ctx.moveTo(gutter - (L.narrow ? 0 : 6), horizon + 0.5); ctx.lineTo(right, horizon + 0.5); ctx.stroke();
    // Gutter labels.
    if (!L.narrow) {
      label('THE RULES AS COMMITTED', 10, 13, C.text, { size: 10.5, weight: 650 });
      L.groupSpan.forEach(([a, b], i) => {
        ctx.strokeStyle = C.grid; ctx.beginPath(); ctx.moveTo(gutter - 8.5, a); ctx.lineTo(gutter - 8.5, b); ctx.stroke();
        label(GROUPS[i][1], gutter - 14, (a + b) / 2, C.muted, { align: 'right', size: fitSize(GROUPS[i][1], gutter - 18, 11) });
      });
      label(model.outside ? 'file states' : 'briefs', gutter - 14, horizon, C.brief, { align: 'right', size: 11 });
      label('no files', gutter - 14, L.mergeY + 2, C.faint, { align: 'right', size: 10 });
      label('WHAT WAS MADE', 10, bottom + 14, C.text, { size: 10.5, weight: 650 });
      BANDS.forEach((b, i) => label(b.label, gutter - 14, L.bands[i].y0 + L.bands[i].h / 2, b.later ? C.faint : C.muted, { align: 'right', size: fitSize(b.label, gutter - 18, 11) }));
    } else {
      if (!state.selected || state.selected.kind !== 'revision') label('rules as committed', gutter + 2, 12, C.text, { size: 10.5, weight: 650 });
    }

    // The opening sweep uncovers the marks from left to right; this is the sky before any of them.
    if (intro.state === 'running') { fctx.setTransform(1, 0, 0, 1, 0, 0); fctx.clearRect(0, 0, frameCanvas.width, frameCanvas.height); fctx.drawImage(baseCanvas, 0, 0); }

    const sel = state.selected, dim = !!sel || !!state.mode;

    // Rule tracks and stars. The biggest stars are drawn first, so that small ones stay visible on top.
    ctx.globalAlpha = dim ? 0.55 : 1;
    for (const [d, y] of L.rowY) {
      // A rule's track runs from its first words to now; for a rule no longer in the file, to the state without it.
      const x0 = x(d.revisions[0].t), x1 = d.ended ? (d.endedAt ? x(Date.parse(d.endedAt)) : x(d.last.t)) : right;
      ctx.strokeStyle = C.track; ctx.lineWidth = 1;
      ctx.beginPath(); ctx.moveTo(x0, y + 0.5); ctx.lineTo(x1, y + 0.5); ctx.stroke();
      if (d.ended) { ctx.beginPath(); ctx.moveTo(x1 + 0.5, y - 2); ctx.lineTo(x1 + 0.5, y + 3); ctx.stroke(); }
    }
    for (const v of model.revisions) if (v.supersededBy) drawSupersession(v, false);
    for (const v of starsBySize) drawStar(v, false);
    // Briefs on the horizon.
    for (const b of model.briefs) { const [bx] = L.pos.get(b); diamond(bx, horizon, 3, C.skyLow, C.brief); }
    ctx.globalAlpha = dim ? 0.3 : 1;
    // Files as dust, then commits.
    for (const f of model.files) { if (!f.last) continue; const [fx, fy] = L.pos.get(f); ctx.fillStyle = festive ? 'rgba(96,190,128,.5)' : C.dust; ctx.fillRect(fx - 0.6, fy - 0.6, 1.3, 1.3); }
    for (const c of model.commits) drawCommit(c, false);
    ctx.globalAlpha = 1;

    if (state.mode === 'docs') drawDocsShare();
    if (state.mode === 'named') drawNamed();
    if (sel) drawSelection(sel);
    // On a narrow sky the band names sit inside the plot, so they are drawn last, over the marks.
    if (L.narrow) BANDS.forEach((b, i) => label(b.label, right - 2, L.bands[i].y0 + 7, C.muted, { align: 'right', size: 10, bg: 'rgba(11,19,34,.8)' }));
    if (hover && hover !== sel) drawHover(hover);
  }

  function starR(v) {
    // Large enough to read at a glance, small enough that stars on neighbouring rows stay apart.
    const most = Math.max(model.outside ? 3 : 4.5, Math.min(L.narrow ? 5 : 7, L.rowH * 1.05));
    return Math.min(most, 2.4 + (most - 2.4) * Math.sqrt(underCount.get(v) / maxUnder));
  }

  /** The line from replaced words to the words that replaced them, with an arrowhead at the newer star. */
  function drawSupersession(v, bright) {
    const [sx, sy] = L.pos.get(v), [nx, ny] = L.pos.get(v.supersededBy);
    const a = sx + starR(v) + 2, b = nx - starR(v.supersededBy) - 3;
    if (b - a < 4) return;
    ctx.strokeStyle = bright ? 'rgba(240,246,255,.95)' : 'rgba(190,206,230,.62)'; ctx.lineWidth = bright ? 1.7 : 1.3;
    ctx.beginPath(); ctx.moveTo(a, sy); ctx.lineTo(b, ny); ctx.stroke();
    ctx.fillStyle = ctx.strokeStyle;
    ctx.beginPath(); ctx.moveTo(b + 1, ny); ctx.lineTo(b - 4, ny - 3); ctx.lineTo(b - 4, ny + 3); ctx.closePath(); ctx.fill();
  }

  function drawStar(v, bright) {
    const [sx, sy] = L.pos.get(v);
    const r = starR(v);
    if (!v.isHead) {
      // Replaced words, or the newest revision of a rule no longer in the file: a hollow star, dashed, struck through.
      const col = bright ? C.white : '#a9b6cc';
      dot(sx, sy, r, C.skyLow);
      ctx.setLineDash([2, 1.6]); ring(sx, sy, r, col, 1.3); ctx.setLineDash([]);
      ctx.strokeStyle = col; ctx.lineWidth = 1.3; ctx.beginPath(); ctx.moveTo(sx - r - 2, sy); ctx.lineTo(sx + r + 2, sy); ctx.stroke();
      return;
    }
    // Current words: a filled star with a soft glow; the larger ones carry four thin rays.
    const g = ctx.createRadialGradient(sx, sy, 0, sx, sy, r * 2.8);
    g.addColorStop(0, bright ? 'rgba(255,255,255,.45)' : 'rgba(162,202,255,.26)');
    g.addColorStop(1, 'rgba(162,202,255,0)');
    dot(sx, sy, r * 2.8, g);
    if (r > 4) {
      ctx.strokeStyle = bright ? 'rgba(255,255,255,.7)' : 'rgba(207,226,255,.42)'; ctx.lineWidth = 1;
      const k = r * 2.3;
      ctx.beginPath(); ctx.moveTo(sx - k, sy); ctx.lineTo(sx + k, sy); ctx.moveTo(sx, sy - k); ctx.lineTo(sx, sy + k); ctx.stroke();
    }
    dot(sx, sy, r, bright ? C.white : '#e3eeff');
  }

  function drawFan(sel) {
    if (!derived.fan) return;
    const [sx, sy] = L.pos.get(sel);
    const k = 1 - Math.pow(1 - anim, 3);
    const strokeAll = (list, color) => {
      ctx.strokeStyle = color; ctx.lineWidth = 1; ctx.beginPath();
      for (const c of list) { const [cx, cy] = L.pos.get(c); ctx.moveTo(sx, sy); ctx.lineTo(sx + (cx - sx) * k, sy + (cy - sy) * k); }
      ctx.stroke();
    };
    const plain = derived.fan.drawn.filter((c) => !derived.amberCommits.has(c));
    const amber = derived.fan.drawn.filter((c) => derived.amberCommits.has(c));
    strokeAll(plain, festive ? 'rgba(110,220,150,.09)' : 'rgba(214,228,255,.075)');
    strokeAll(amber, festive ? 'rgba(110,220,150,.16)' : 'rgba(255,196,107,.17)');
    if (derived.fan.drawn.length < derived.fan.all) {
      label(`the fan shows ${nf.format(derived.fan.drawn.length)} of ${nf.format(derived.fan.all)} commits, evenly spaced`, L.right - 4, L.horizon - 9, C.faint, { align: 'right', size: 10, bg: 'rgba(15,24,41,.8)' });
    }
  }

  function drawCommit(c, bright, color) {
    const [cx, cy] = L.pos.get(c);
    // With the tree lights on, every commit is a green needle, lit ones a brighter green: no colour carries meaning then.
    if (festive) color = c.band < 0 ? '#2f8f57' : bright ? (c.docsOnly ? '#9af0bd' : '#6fe39b') : (c.docsOnly ? '#63d08f' : '#3fae6a');
    if (c.band < 0) { ctx.fillStyle = color || C.merge; ctx.fillRect(cx - 0.5, cy - 2, 1, 4); return; }
    if (c.docsOnly) ring(cx, cy, bright ? 2.4 : 1.8, color || C.docs, bright ? 1.4 : 1);
    else dot(cx, cy, bright ? 2.6 : 2, color || C.code);
  }

  function drawSelection(sel) {
    const { horizon } = L;
    if (sel.kind === 'revision') drawFan(sel);
    // Lit commits and briefs.
    for (const b of derived.litBriefs) { const [bx] = L.pos.get(b); diamond(bx, horizon, 4, C.brief, C.white); }
    for (const c of derived.lit) drawCommit(c, true, derived.amberCommits.has(c) ? C.amber : C.lit);
    for (const c of derived.amberCommits) if (!derived.lit.has(c)) drawCommit(c, true, C.amber);
    for (const f of derived.amberFiles) { const [fx, fy] = L.pos.get(f); dot(fx, fy, 1.9, festive ? '#58c488' : C.amberDust); }
    if (sel.kind === 'revision') {
      for (const v of sel.decision.revisions) if (v.supersededBy) drawSupersession(v, true);
      for (const v of sel.decision.revisions) drawStar(v, true);
      const [sx, sy] = L.pos.get(sel);
      ring(sx, sy, starR(sel) + 5, C.white, 1.5);
      // Quoted words: a ring on every revision that carries them, and the caption counts those and their commits.
      if (derived.carry) {
        for (const v of derived.carry) { const [vx, vy] = L.pos.get(v); ring(vx, vy, starR(v) + 3.5, C.white, 1.2); }
        const name = model.outside ? sel.decision.title : sel.decision.key;
        label(`${name.length > 60 ? name.slice(0, 59) + '…' : name}: the quoted words`, L.right - 2, 12, C.white, { align: 'right', size: L.narrow ? 11 : 12, weight: 600 });
        label(`in ${count(derived.carry.length, 'revision', 'revisions')} · ${count(derived.fan.all, 'commit', 'commits')} made while one stood`, L.right - 2, 27, C.muted, { align: 'right', size: L.narrow ? 10 : 11, weight: 500 });
        if (derived.path) drawPath(derived.path);
        return;
      }
      // The caption sits above the rule rows, at the top right, so it never hides a star.
      const k = underCount.get(sel);
      const status = sel.isHead ? ' (current)' : sel.supersededBy ? ' (replaced)' : ' (no longer in the file)';
      const name = model.outside ? `${sel.decision.path} · ${sel.decision.title}` : sel.decision.key;
      const title = `${name.length > 70 ? name.slice(0, 69) + '…' : name} #${sel.seq}${status}`;
      label(title, L.right - 2, 12, C.white, { align: 'right', size: L.narrow ? 11 : 12, weight: 600 });
      const amberWord = festive ? '' : 'amber: ';
      const sub = !derived.stale ? `${count(k, 'commit', 'commits')} made under it`
        : derived.stale.light ? `${count(k, 'commit', 'commits')} made under it · ${amberWord}${count(derived.stale.files.length, 'file', 'files')} last changed while it stood, not since`
          : `${count(k, 'commit', 'commits')} made under it · ${amberWord}${count(derived.stale.files.length, 'file', 'files')} not changed while #${derived.stale.current.seq} has stood`;
      label(sub, L.right - 2, 27, derived.stale && !festive ? C.amber : C.muted, { align: 'right', size: L.narrow ? 10 : 11, weight: 500 });
      if (!sel.isHead && sel.decision.head) { const [nx, ny] = L.pos.get(sel.decision.head); ring(nx, ny, starR(sel.decision.head) + 4, C.star, 1); }
    }
    if (derived.path) drawPath(derived.path);
    for (const o of derived.ring) {
      if (o.kind === 'file' && o.last) {
        const [fx, fy] = L.pos.get(o);
        if (sel.kind === 'file') {
          ctx.strokeStyle = 'rgba(255,255,255,.35)'; ctx.lineWidth = 1;
          for (const c of touchesOf(o)) { const [cx, cy] = L.pos.get(c); ctx.beginPath(); ctx.moveTo(fx, fy); ctx.lineTo(cx, cy); ctx.stroke(); }
          ring(fx, fy, 5, C.white, 1.5);
        } else dot(fx, fy, 1.8, C.white);
      }
    }
  }

  function drawPath(p) {
    const k = anim;
    const [cx, cy] = L.pos.get(p.commit);
    ring(cx, cy, 6, C.white, 2);
    if (!p.brief) return;
    const [bx, by] = L.pos.get(p.brief);
    const seg1 = Math.min(1, k * 2);
    ctx.strokeStyle = C.white; ctx.lineWidth = 2;
    ctx.beginPath(); ctx.moveTo(cx, cy); ctx.lineTo(cx + (bx - cx) * seg1, cy + (by - cy) * seg1); ctx.stroke();
    if (k < 0.5) return;
    const seg2 = Math.min(1, (k - 0.5) * 2);
    p.revisions.forEach((v, i) => {
      const [vx, vy] = L.pos.get(v);
      ctx.strokeStyle = i < 5 ? 'rgba(255,255,255,.9)' : 'rgba(255,255,255,.22)'; ctx.lineWidth = i < 5 ? 1.5 : 1;
      ctx.beginPath(); ctx.moveTo(bx, by); ctx.lineTo(bx + (vx - bx) * seg2, by + (vy - by) * seg2); ctx.stroke();
    });
    for (const v of p.revisions) drawStar(v, true);
    diamond(bx, by, 5, C.white, C.white);
  }

  function drawDocsShare() {
    const { x, horizon, bottom } = L;
    const byDay = new Map();
    for (const c of model.commits) { const r = byDay.get(c.day) || { n: 0, d: 0 }; r.n++; if (c.docsOnly) r.d++; byDay.set(c.day, r); }
    const span = bottom - horizon - 22;
    for (const [day, r] of byDay) {
      const t = Date.parse(day + 'T00:00:00Z');
      const x0 = x(t) + 1, x1 = x(t + DAY) - 1, h = span * (r.d / r.n);
      ctx.fillStyle = 'rgba(169,156,224,.16)'; ctx.fillRect(x0, bottom - h, x1 - x0, h);
      ctx.fillStyle = 'rgba(211,200,255,.8)'; ctx.fillRect(x0, bottom - h, x1 - x0, 1.5);
      if (x1 - x0 > 30 && r.n >= 4) label(`${Math.round((100 * r.d) / r.n)}%`, (x0 + x1) / 2, bottom - h - 8, C.docsBright, { align: 'center', size: 10.5, weight: 600, bg: 'rgba(11,19,34,.7)' });
    }
    for (const c of model.commits) if (c.docsOnly) { const [cx, cy] = L.pos.get(c); dot(cx, cy, 2.1, C.docsBright); }
  }

  /**
   * Current rules whose words name a file that was last changed after them (query 06): a thin line from the star
   * to the file. It is a match of the path in the rule's text, not a relationship in the store.
   */
  function drawNamed() {
    named ||= rulesOlderThanFiles(model);
    ctx.lineWidth = 1;
    for (const { revision: v, file: f } of named) {
      const [sx, sy] = L.pos.get(v), [fx, fy] = L.pos.get(f);
      ctx.strokeStyle = festive ? 'rgba(110,220,150,.35)' : 'rgba(198,182,255,.42)';
      ctx.beginPath(); ctx.moveTo(sx, sy); ctx.lineTo(fx, fy); ctx.stroke();
    }
    for (const { revision: v, file: f } of named) {
      const [fx, fy] = L.pos.get(f);
      ring(fx, fy, 3.2, festive ? '#9af0bd' : C.docsBright, 1.3);
      drawStar(v, true);
    }
  }

  function drawHover(o) {
    const [hx, hy] = L.pos.get(o);
    ring(hx, hy, o.kind === 'revision' ? starR(o) + 4 : 5, 'rgba(255,255,255,.8)', 1);
  }

  let drawn = 0;
  function draw() {
    if (!L) return;
    const t = performance.now();
    drawFrame(); composite(performance.now());
    // The first full draw of a sky is timed, so that a test can read how long the largest dataset takes.
    if (!drawn++) performance.measure('constellate:sky-first-draw', { start: t, end: performance.now(), detail: { commits: model.commits.length, files: model.files.length } });
  }

  // ---- The motion layer ---------------------------------------------------------------------------
  const moving = () => !reducedMotion() && onScreen && !document.hidden;

  function composite(now) {
    main.setTransform(1, 0, 0, 1, 0, 0);
    main.clearRect(0, 0, canvas.width, canvas.height);
    main.drawImage(baseCanvas, 0, 0);
    let front = null;
    if (intro.state === 'running') {
      const k = Math.min(1, (now - intro.start) / INTRO_MS);
      const e = k < 0.5 ? 2 * k * k : 1 - Math.pow(-2 * k + 2, 2) / 2;      // ease in and out
      front = L.gutter - 6 + e * (L.right + TRAIL + 6 - (L.gutter - 6));
      const sx = Math.max(0, Math.floor(front * dpr));
      if (sx < canvas.width) main.drawImage(frameCanvas, sx, 0, canvas.width - sx, canvas.height, sx, 0, canvas.width - sx, canvas.height);
      if (k >= 1) { endIntro(); return; }
    }
    if (!moving()) return;
    main.setTransform(dpr, 0, 0, dpr, 0, 0);
    main.save();
    main.globalCompositeOperation = 'lighter';
    if (front !== null) { main.beginPath(); main.rect(0, 0, front, L.H); main.clip(); }
    drawTwinkle(now);
    drawHorizonLight(now);
    drawSparks(now);
    drawPings(now);
    main.restore();
    if (front !== null) drawFront(front);
  }

  /** The light at the front of the opening sweep: each mark glows as it is uncovered, then settles. */
  function drawFront(front) {
    main.save();
    main.globalCompositeOperation = 'lighter';
    const x0 = Math.max(L.gutter, front - 90), x1 = Math.min(front, L.right + 2);
    if (x1 > x0) {
      const band = main.createLinearGradient(x0, 0, x1, 0);
      band.addColorStop(0, 'rgba(170,205,255,0)'); band.addColorStop(1, 'rgba(190,220,255,.17)');
      main.fillStyle = band; main.fillRect(x0, L.top - 8, x1 - x0, L.bottom - L.top + 8);
      if (front <= L.right) { main.fillStyle = 'rgba(225,238,255,.55)'; main.fillRect(front - 1, L.top - 8, 1.2, L.bottom - L.top + 8); }
    }
    for (const m of introMarks()) {
      const behind = front - m.x;
      if (behind < 0 || behind > TRAIL) continue;
      const a = 1 - behind / TRAIL;                                  // 1 at the front, 0 where the glow has settled
      if (m.kind === 'revision') {
        glowDot(m.x, m.y, m.r * 3 + 16 * a, '255,255,255', 0.75 * a);
        main.strokeStyle = `rgba(255,255,255,${0.6 * a})`; main.lineWidth = 1.2;
        main.beginPath(); main.arc(m.x, m.y, m.r + 3 + 20 * (1 - a), 0, Math.PI * 2); main.stroke();
      } else if (m.kind === 'brief') glowDot(m.x, m.y, 6 + 8 * a, '162,202,255', 0.7 * a);
      else { main.fillStyle = `rgba(${m.rgb},${0.6 * a})`; main.beginPath(); main.arc(m.x, m.y, 2.2 + 1.8 * a, 0, Math.PI * 2); main.fill(); }
    }
    main.restore();
  }

  let introList = null, introListFor = null;
  function introMarks() {
    if (introList && introListFor === L) return introList;
    introListFor = L; introList = [];
    for (const v of model.revisions) { const [x, y] = L.pos.get(v); introList.push({ kind: 'revision', x, y, r: starR(v) }); }
    for (const b of model.briefs) { const [x, y] = L.pos.get(b); introList.push({ kind: 'brief', x, y }); }
    for (const c of model.commits) { const [x, y] = L.pos.get(c); introList.push({ kind: 'commit', x, y, rgb: c.docsOnly ? '198,182,255' : '134,174,230' }); }
    return introList;
  }

  function endIntro() {
    if (intro.state === 'done') return;
    const ran = intro.state === 'running';
    intro = { state: 'done', start: 0 };
    if (ran) draw();
    onIntroDone();
  }

  function glowDot(x, y, r, rgb, alpha) {
    const g = main.createRadialGradient(x, y, 0, x, y, r);
    g.addColorStop(0, `rgba(${rgb},${alpha})`); g.addColorStop(1, `rgba(${rgb},0)`);
    main.fillStyle = g; main.beginPath(); main.arc(x, y, r, 0, Math.PI * 2); main.fill();
  }

  /** Current words breathe; each star keeps its own slow rhythm. */
  function drawTwinkle(now) {
    const sel = state.selected, quiet = !!sel || !!state.mode;
    const litStars = new Set(sel?.kind === 'revision' ? sel.decision.revisions : derived?.path ? derived.path.revisions : []);
    for (const v of festive ? model.revisions : headStars) {      // as tree lights, every star is a bulb, replaced ones too
      const [sx, sy] = L.pos.get(v), r = starR(v), f = frac(v.id);
      const s = 0.5 + 0.5 * Math.sin(now / 1000 * (0.5 + f * 0.9) + f * 40);
      const lit = litStars.has(v);
      if (festive) {
        // Tree lights: each star blinks in one of four colours, on its own rhythm.
        // With a rule picked, its own revisions carry the light and the rest step back.
        const on = (Math.sin(now / 1000 * (1.1 + f * 1.3) + f * 40) > -0.2 ? 1 : 0.18) * (sel && !litStars.has(v) ? 0.3 : 1);
        const rgb = LIGHTS[Math.floor(f * 997) % LIGHTS.length];
        glowDot(sx, sy, r * 3.4 + 5, rgb, 0.5 * on);
        main.fillStyle = `rgba(${rgb},${0.8 * on})`; main.beginPath(); main.arc(sx, sy, r + 0.6, 0, Math.PI * 2); main.fill();
        continue;
      }
      glowDot(sx, sy, r * (2.6 + 1.9 * s), lit ? '255,255,255' : '162,202,255', (lit ? 0.28 : quiet ? 0.06 : 0.11) * (0.3 + 0.7 * s));
    }
  }

  /** A slow light along the horizon, in the direction of time. */
  function drawHorizonLight(now) {
    const span = L.right - L.gutter, w = 190;
    const hx = L.gutter - w + ((now / 11000) % 1) * (span + 2 * w);
    const g = main.createLinearGradient(hx - w, 0, hx + w, 0);
    g.addColorStop(0, 'rgba(162,202,255,0)'); g.addColorStop(0.5, 'rgba(190,220,255,.5)'); g.addColorStop(1, 'rgba(162,202,255,0)');
    main.save(); main.beginPath(); main.rect(L.gutter, L.horizon - 2, span, 4); main.clip();
    main.fillStyle = g; main.fillRect(hx - w, L.horizon - 1, 2 * w, 2);
    main.restore();
  }

  const pick = (list) => list[Math.floor(Math.random() * list.length)];

  /** One spark along an edge that is in the graph. What it follows depends on what is picked. */
  function spawn(now) {
    const sel = state.selected;
    let pts, rgb, flash = true;      // a small flash where the light arrives
    if (sel?.kind === 'revision' && derived.fan?.drawn.length) {
      const c = pick(derived.fan.drawn);                       // star -> a commit made under it
      pts = [L.pos.get(sel), L.pos.get(c)];
      rgb = derived.amberCommits.has(c) ? '255,196,107' : '214,228,255';
    } else if (derived?.path?.brief) {
      const p = derived.path, top = p.revisions.slice(0, 5);   // commit -> its brief -> a rule in force
      pts = [L.pos.get(p.commit), L.pos.get(p.brief)];
      if (top.length) pts.push(L.pos.get(pick(top)));
      rgb = '255,255,255';
    } else if (!sel) {
      const from = state.mode === 'docs' ? docsCommits : commitsWithBrief;
      if (!from.length) return;
      const c = pick(from);                                    // a commit -> the brief it was made under
      pts = [L.pos.get(c), L.pos.get(c.brief)];
      rgb = c.docsOnly ? '198,182,255' : '134,174,230';
    } else return;
    let len = 0; const seg = [];
    for (let i = 1; i < pts.length; i++) { const d = Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]); seg.push(d); len += d; }
    if (len < 6) return;
    if (festive) rgb = pick(LIGHTS);
    sparks.push({ pts, seg, len, rgb, flash, born: now, dur: 700 + len * 3.2 + Math.random() * 500, hit: 1, passed: seg[0] });
  }

  function pointOn(s, k) {
    let d = Math.max(0, Math.min(1, k)) * s.len;
    for (let i = 0; i < s.seg.length; i++) {
      if (d <= s.seg[i] || i === s.seg.length - 1) {
        const u = s.seg[i] ? Math.min(1, d / s.seg[i]) : 0, a = s.pts[i], b = s.pts[i + 1];
        return [a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u];
      }
      d -= s.seg[i];
    }
    return s.pts[s.pts.length - 1];
  }

  function drawSparks(now) {
    const sel = state.selected;
    const cap = sel?.kind === 'revision' ? 70 : derived?.path?.brief ? 10 : sel ? 0 : L.narrow ? 16 : 34;
    const perSecond = sel?.kind === 'revision' ? 34 : derived?.path?.brief ? 5 : 11;
    spawnDebt = Math.min(6, spawnDebt + perSecond * Math.min(0.1, (now - lastTick) / 1000));
    while (spawnDebt >= 1) { spawnDebt -= 1; if (sparks.length < cap) spawn(now); }
    for (let i = sparks.length - 1; i >= 0; i--) {
      const s = sparks[i], age = Math.max(0, (now - s.born) / s.dur);      // a frame can carry an older time stamp than the one a light was born with
      if (age >= 1) { if (s.flash) flashes.push({ at: s.pts[s.pts.length - 1], born: now, rgb: s.rgb }); sparks.splice(i, 1); continue; }
      const k = age * age * (3 - 2 * age);                      // ease in and out
      // A mark on the way lights as the spark passes through it.
      while (s.hit < s.pts.length - 1 && k * s.len >= s.passed) { flashes.push({ at: s.pts[s.hit], born: now, rgb: s.rgb }); s.passed += s.seg[s.hit]; s.hit++; }
      const [hx, hy] = pointOn(s, k), [tx, ty] = pointOn(s, k - 0.09);
      const fade = Math.min(1, age * 6, (1 - age) * 5);
      const tail = main.createLinearGradient(tx, ty, hx, hy);
      tail.addColorStop(0, `rgba(${s.rgb},0)`); tail.addColorStop(1, `rgba(${s.rgb},${0.75 * fade})`);
      main.strokeStyle = tail; main.lineWidth = 1.4; main.beginPath(); main.moveTo(tx, ty); main.lineTo(hx, hy); main.stroke();
      glowDot(hx, hy, 6.5, s.rgb, 0.55 * fade);
      main.fillStyle = `rgba(255,255,255,${0.9 * fade})`; main.beginPath(); main.arc(hx, hy, 1.1, 0, Math.PI * 2); main.fill();
    }
    for (let i = flashes.length - 1; i >= 0; i--) {
      // The mark a spark reaches glows: a light that widens and fades, and a thin ring. Longer and larger as a tree light.
      const f = flashes[i], age = Math.max(0, (now - f.born) / (festive ? 1300 : 640));
      if (age >= 1) { flashes.splice(i, 1); continue; }
      glowDot(f.at[0], f.at[1], (festive ? 9 : 6) + 15 * age, f.rgb, (festive ? 0.9 : 0.72) * (1 - age));
      main.strokeStyle = `rgba(${f.rgb},${0.6 * (1 - age)})`; main.lineWidth = 1;
      main.beginPath(); main.arc(f.at[0], f.at[1], 3.5 + 9 * age, 0, Math.PI * 2); main.stroke();
      if (festive) { main.fillStyle = `rgba(${f.rgb},${1 - age})`; main.beginPath(); main.arc(f.at[0], f.at[1], 2.4, 0, Math.PI * 2); main.fill(); }
    }
  }

  /** A ring that widens from the picked mark, and a soft light under the pointer. */
  function drawPings(now) {
    const sel = state.selected;
    const at = sel && sel.kind !== 'file' ? L.pos.get(sel) : sel?.kind === 'file' && sel.last ? L.pos.get(sel) : null;
    if (at) {
      const k = (now % 2400) / 2400, r0 = sel.kind === 'revision' ? starR(sel) + 5 : 6;
      main.strokeStyle = `rgba(255,255,255,${0.55 * (1 - k)})`; main.lineWidth = 1.2;
      main.beginPath(); main.arc(at[0], at[1], r0 + 22 * k, 0, Math.PI * 2); main.stroke();
      glowDot(at[0], at[1], r0 + 12 + 34 * k, '255,255,255', 0.20 * (1 - k));           // a soft light widening from the pick
      glowDot(at[0], at[1], (r0 + 14) * (0.5 + 0.5 * anim), '255,255,255', 0.24);     // its halo, which fades in with the pick
    }
    if (hover) {
      const [hx, hy] = L.pos.get(hover), s = 0.5 + 0.5 * Math.sin(now / 260);
      const amber = !festive && (derived?.amberCommits.has(hover) || derived?.amberFiles.has(hover));
      glowDot(hx, hy, 15 + 5 * s, amber ? '255,196,107' : '200,224,255', 0.34 + 0.16 * s);
    }
  }

  function tick(now) {
    loop = 0;
    if (!L || !moving()) return;
    composite(now);
    lastTick = now;
    loop = requestAnimationFrame(tick);
  }
  /** Starts the motion layer if it may run, or settles on the still base layer if it may not. */
  function wake() {
    if (!L) return;
    if (moving()) {
      if (intro.state === 'pending') {
        // Nothing picked yet: paint the sky once from the first day to the last. With a pick already made, skip it.
        if (state.selected || state.mode) intro = { state: 'done', start: 0 };
        else { intro = { state: 'running', start: performance.now() }; draw(); }
      }
      if (!loop) { lastTick = performance.now(); loop = requestAnimationFrame(tick); }
    } else {
      if (reducedMotion()) endIntro();
      cancelAnimationFrame(loop); loop = 0; sparks.length = 0; flashes.length = 0; composite(performance.now());
    }
  }
  document.addEventListener('visibilitychange', wake);
  const seen = new IntersectionObserver((entries) => { onScreen = entries[entries.length - 1].isIntersecting; wake(); });
  seen.observe(canvas);

  // ---- What the pointer is over when it is over no mark -------------------------------------------
  function regionAt(px, py) {
    if (!L || px < 0 || py < L.top - 12 || px > L.W) return null;
    const t = L.tAt(px);
    const day = px >= L.gutter && px <= L.right ? new Date(t).toISOString().slice(0, 10) : null;
    const dayCount = day ? commitsByDay.get(day) || { n: 0, d: 0 } : null;
    const base = { kind: 'region', day, dayCount };
    if (py > L.bottom) return day ? { ...base, region: 'axis' } : null;
    if (Math.abs(py - L.horizon) <= 5) return { ...base, region: 'horizon' };
    if (py < L.horizon) {
      let best = null, bd = L.rowH / 2 + 1;
      for (const [d, y] of L.rowY) { const dist = Math.abs(y - py); if (dist < bd) { bd = dist; best = d; } }
      return best ? { ...base, region: 'rule', decision: best } : null;
    }
    if (Math.abs(py - L.mergeY) <= 6) return { ...base, region: 'merges' };
    const i = L.bands.findIndex((b) => py >= b.y0 && py <= b.y0 + b.h);
    if (i < 0) return null;
    return { ...base, region: 'band', band: BANDS[i],
      commits: model.commits.filter((c) => c.band === i).length, files: model.files.filter((f) => f.band === i).length };
  }

  function animate(ms) {
    cancelAnimationFrame(raf);
    if (reducedMotion()) { anim = 1; draw(); return; }
    anim = 0; animStart = performance.now();
    const step = (now) => { anim = Math.min(1, (now - animStart) / ms); draw(); if (anim < 1) raf = requestAnimationFrame(step); };
    raf = requestAnimationFrame(step);
  }

  // ---- Pointer and keyboard -----------------------------------------------------------------------
  function localPoint(e) { const r = canvas.getBoundingClientRect(); return [e.clientX - r.left, e.clientY - r.top]; }
  canvas.addEventListener('pointermove', (e) => {
    const [px, py] = localPoint(e);
    const o = hitTest(px, py, e.pointerType === 'touch' ? 16 : 9);
    if (o !== hover) { hover = o; canvas.style.cursor = o ? 'pointer' : 'default'; draw(); }
    onHover(o || regionAt(px, py), e.clientX, e.clientY);
  });
  canvas.addEventListener('pointerleave', () => { hover = null; draw(); onHover(null); });
  canvas.addEventListener('click', (e) => {
    const [px, py] = localPoint(e);
    const o = hitTest(px, py, e.pointerType === 'touch' ? 18 : 10);
    onPick(o, 'pointer');
  });
  canvas.addEventListener('keydown', (e) => {
    const s = state.selected;
    let next;
    if (e.key === 'ArrowRight' || e.key === 'ArrowLeft') {
      const d = e.key === 'ArrowRight' ? 1 : -1;
      const from = s?.kind === 'commit' ? s : s?.kind === 'file' ? s.last : s?.kind === 'revision' ? s.introducedBy : null;
      const i = from ? commitsByTime.indexOf(from) : d > 0 ? -1 : commitsByTime.length;
      next = commitsByTime[Math.max(0, Math.min(commitsByTime.length - 1, i + d))];
    } else if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      const d = e.key === 'ArrowDown' ? 1 : -1;
      const i = s?.kind === 'revision' ? revisionOrder.indexOf(s) : d > 0 ? -1 : revisionOrder.length;
      next = revisionOrder[Math.max(0, Math.min(revisionOrder.length - 1, i + d))];
    } else if (e.key === 'Home') next = commitsByTime[0];
    else if (e.key === 'End') next = commitsByTime[commitsByTime.length - 1];
    else if (e.key === 'Escape') { onPick(null, 'key'); e.preventDefault(); return; }
    else return;
    e.preventDefault();
    onPick(next, 'key');
  });

  const sized = new ResizeObserver(() => resize());
  sized.observe(canvas);

  return {
    /** Stops every loop and observer, for when another dataset takes the sky's place. */
    destroy() {
      cancelAnimationFrame(loop); cancelAnimationFrame(raf); loop = 0;
      document.removeEventListener('visibilitychange', wake);
      seen.disconnect(); sized.disconnect();
      L = null;
    },
    setState(next) {
      const changed = next.selected !== state.selected;
      state = { ...state, ...next };
      derive();
      if (changed) { sparks.length = 0; flashes.length = 0; }
      if ((next.selected || next.mode) && intro.state === 'running') endIntro();     // a pick ends the opening sweep
      if (changed && (derived.path || derived.fan)) animate(derived.fan ? 750 : 420); else { cancelAnimationFrame(raf); anim = 1; draw(); }
      wake();
    },
    /** The reduced-motion setting changed while the page was open: finish any animation at once. */
    motionChanged() { if (reducedMotion()) { cancelAnimationFrame(raf); anim = 1; draw(); } wake(); },
    /** The Green tree theme. Lights in four colours follow the same real edges; every commit and file turns green. Colour only. */
    setFestive(on) { festive = !!on; sparks.length = 0; flashes.length = 0; draw(); wake(); },
    positionOf(o) { return L?.pos.get(o) ?? null; },
    resize,
  };
}
