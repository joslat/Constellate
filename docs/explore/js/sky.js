// The sky: the build of this repository on one canvas. Time runs left to right. Above the horizon are
// the rules (one row per decision, one star per revision); the horizon carries the brief states; below
// it is the work (one point per commit, in the band of the files it touched, and files as dust).

import { BANDS, commitsUnder, staleWork, revisionsInForce } from './model.js';

const C = {
  skyTop: '#132039', skyLow: '#0f1829', ground: '#0b1322', grid: 'rgba(92,116,156,.28)', horizon: '#5b7299',
  text: '#f0f4fc', muted: '#b5c3d8', faint: '#8494ad',
  track: 'rgba(162,202,255,.16)', star: '#cfe2ff', replaced: '#93a0b6', brief: '#a2caff',
  code: '#86aee6', docs: '#a99ce0', dust: 'rgba(181,195,216,.30)', merge: 'rgba(181,195,216,.45)',
  lit: '#e8f1ff', amber: '#ffc46b', amberDust: 'rgba(255,196,107,.95)', white: '#ffffff', docsBright: '#d3c8ff',
};
const GROUPS = [['AGENTS.md', 'AGENTS.md'], ['docs/execution-rules.md', 'execution-rules.md'], ['docs/build-authority.md', 'build-authority.md']];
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

export function createSky(canvas, model, { onPick, onHover, reducedMotion = () => false }) {
  const ctx = canvas.getContext('2d');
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

  function resize() {
    const W = Math.max(300, canvas.clientWidth);
    const narrow = W < 640;
    const H = narrow ? 560 : Math.round(Math.min(740, Math.max(600, W * 0.6)));
    canvas.style.height = H + 'px';
    const dpr = Math.min(2, window.devicePixelRatio || 1);
    canvas.width = Math.round(W * dpr); canvas.height = Math.round(H * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    const gutter = narrow ? 8 : 126, right = W - 12, top = 44, axisH = 30;
    const horizon = Math.round(H * 0.45), bottom = H - axisH;
    const t0 = model.t0 - 4 * HOUR, t1 = model.t1 + 4 * HOUR;
    const x = (t) => gutter + ((t - t0) / (t1 - t0)) * (right - gutter);
    // Rule rows.
    const gap = 7, rows = rowOrder.flat().length;
    const rowH = (horizon - 14 - top - gap * (GROUPS.length - 1)) / rows;
    const rowY = new Map(), groupSpan = [];
    let y = top + rowH / 2;
    rowOrder.forEach((ds, g) => {
      const start = y - rowH / 2;
      for (const d of ds) { rowY.set(d, y); y += rowH; }
      groupSpan.push([start, y - rowH / 2]);
      y += gap;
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
    L = { W, H, narrow, gutter, right, top, horizon, bottom, axisH, t0, t1, x, rowY, rowH, groupSpan, mergeY, bands, pos: new Map() };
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
    derived = { lit: new Set(), litBriefs: new Set(), amberFiles: new Set(), amberCommits: new Set(), path: null, ring: new Set(), fan: null, stale: null };
    if (!s) return;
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
      for (const c of s.touches) derived.lit.add(c);
      derived.ring.add(s);
      if (s.last) derived.path = pathFrom(s.last);
    }
  }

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

  function drawFrame() {
    const { W, H, horizon, bottom, gutter, right, x } = L;
    ctx.clearRect(0, 0, W, H);
    const g = ctx.createLinearGradient(0, 0, 0, horizon);
    g.addColorStop(0, C.skyTop); g.addColorStop(1, C.skyLow);
    ctx.fillStyle = g; ctx.fillRect(0, 0, W, horizon);
    ctx.fillStyle = C.ground; ctx.fillRect(0, horizon, W, H - horizon);
    // Day grid and axis.
    const first = Math.ceil(L.t0 / DAY) * DAY;
    const pxPerDay = x(first + DAY) - x(first);
    const every = Math.max(1, Math.ceil(46 / pxPerDay));
    ctx.lineWidth = 1;
    for (let t = first, k = 0; t <= L.t1; t += DAY, k++) {
      const px = Math.round(x(t)) + 0.5;
      ctx.strokeStyle = C.grid; ctx.beginPath(); ctx.moveTo(px, L.top - 6); ctx.lineTo(px, bottom); ctx.stroke();
      if (k % every === 0 && px + 42 < W) label(fmtDay(t), px + 3, bottom + 14, C.muted, { size: 11 });
    }
    // Horizon.
    ctx.strokeStyle = C.horizon; ctx.lineWidth = 1;
    ctx.beginPath(); ctx.moveTo(gutter - (L.narrow ? 0 : 6), horizon + 0.5); ctx.lineTo(right, horizon + 0.5); ctx.stroke();
    // Gutter labels.
    if (!L.narrow) {
      label('THE RULES AS COMMITTED', 10, 13, C.text, { size: 10.5, weight: 650 });
      L.groupSpan.forEach(([a, b], i) => {
        ctx.strokeStyle = C.grid; ctx.beginPath(); ctx.moveTo(gutter - 8.5, a); ctx.lineTo(gutter - 8.5, b); ctx.stroke();
        label(GROUPS[i][1], gutter - 14, (a + b) / 2, C.muted, { align: 'right', size: 11 });
      });
      label('briefs', gutter - 14, horizon, C.brief, { align: 'right', size: 11 });
      label('no files', gutter - 14, L.mergeY + 2, C.faint, { align: 'right', size: 10 });
      label('WHAT WAS MADE', 10, bottom + 14, C.text, { size: 10.5, weight: 650 });
      BANDS.forEach((b, i) => label(b.label, gutter - 14, L.bands[i].y0 + L.bands[i].h / 2, C.muted, { align: 'right', size: 11 }));
    } else {
      if (!state.selected || state.selected.kind !== 'revision') label('rules as committed', gutter + 2, 12, C.text, { size: 10.5, weight: 650 });
    }

    const sel = state.selected, dim = !!sel || state.mode === 'docs';

    // Rule tracks and stars. The biggest stars are drawn first, so that small ones stay visible on top.
    ctx.globalAlpha = dim ? 0.55 : 1;
    for (const [d, y] of L.rowY) {
      const x0 = x(d.revisions[0].t);
      ctx.strokeStyle = C.track; ctx.lineWidth = 1;
      ctx.beginPath(); ctx.moveTo(x0, y + 0.5); ctx.lineTo(right, y + 0.5); ctx.stroke();
    }
    for (const v of model.revisions) if (v.supersededBy) drawSupersession(v, false);
    for (const v of starsBySize) drawStar(v, false);
    // Briefs on the horizon.
    for (const b of model.briefs) { const [bx] = L.pos.get(b); diamond(bx, horizon, 3, C.skyLow, C.brief); }
    ctx.globalAlpha = dim ? 0.3 : 1;
    // Files as dust, then commits.
    for (const f of model.files) { if (!f.last) continue; const [fx, fy] = L.pos.get(f); ctx.fillStyle = C.dust; ctx.fillRect(fx - 0.6, fy - 0.6, 1.3, 1.3); }
    for (const c of model.commits) drawCommit(c, false);
    ctx.globalAlpha = 1;

    if (state.mode === 'docs') drawDocsShare();
    if (sel) drawSelection(sel);
    // On a narrow sky the band names sit inside the plot, so they are drawn last, over the marks.
    if (L.narrow) BANDS.forEach((b, i) => label(b.label, right - 2, L.bands[i].y0 + 7, C.muted, { align: 'right', size: 10, bg: 'rgba(11,19,34,.8)' }));
    if (hover && hover !== sel) drawHover(hover);
  }

  function starR(v) {
    // Large enough to read at a glance, small enough that stars on neighbouring rows stay apart.
    const most = Math.max(4.5, Math.min(L.narrow ? 5 : 7, L.rowH * 1.05));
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
    if (v.supersededBy) {
      // Replaced words: a hollow star, dashed, struck through.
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
    strokeAll(plain, 'rgba(214,228,255,.075)');
    strokeAll(amber, 'rgba(255,196,107,.17)');
    if (derived.fan.drawn.length < derived.fan.all) {
      label(`the fan shows ${nf.format(derived.fan.drawn.length)} of ${nf.format(derived.fan.all)} commits, evenly spaced`, L.right - 4, L.horizon - 9, C.faint, { align: 'right', size: 10, bg: 'rgba(15,24,41,.8)' });
    }
  }

  function drawCommit(c, bright, color) {
    const [cx, cy] = L.pos.get(c);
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
    for (const f of derived.amberFiles) { const [fx, fy] = L.pos.get(f); dot(fx, fy, 1.9, C.amberDust); }
    if (sel.kind === 'revision') {
      for (const v of sel.decision.revisions) if (v.supersededBy) drawSupersession(v, true);
      for (const v of sel.decision.revisions) drawStar(v, true);
      const [sx, sy] = L.pos.get(sel);
      ring(sx, sy, starR(sel) + 5, C.white, 1.5);
      // The caption sits above the rule rows, at the top right, so it never hides a star.
      const k = underCount.get(sel);
      label(`${sel.decision.key} #${sel.seq}${sel.isHead ? ' (current)' : ' (replaced)'}`, L.right - 2, 12, C.white, { align: 'right', size: L.narrow ? 11 : 12, weight: 600 });
      const sub = derived.stale
        ? `${count(k, 'commit', 'commits')} made under it · amber: ${count(derived.stale.files.length, 'file', 'files')} not touched under #${derived.stale.current.seq}`
        : `${count(k, 'commit', 'commits')} made under it`;
      label(sub, L.right - 2, 27, derived.stale ? C.amber : C.muted, { align: 'right', size: L.narrow ? 10 : 11, weight: 500 });
      if (!sel.isHead) { const [nx, ny] = L.pos.get(sel.decision.head); ring(nx, ny, starR(sel.decision.head) + 4, C.star, 1); }
    }
    if (derived.path) drawPath(derived.path);
    for (const o of derived.ring) {
      if (o.kind === 'file' && o.last) {
        const [fx, fy] = L.pos.get(o);
        if (sel.kind === 'file') {
          ctx.strokeStyle = 'rgba(255,255,255,.35)'; ctx.lineWidth = 1;
          for (const c of o.touches) { const [cx, cy] = L.pos.get(c); ctx.beginPath(); ctx.moveTo(fx, fy); ctx.lineTo(cx, cy); ctx.stroke(); }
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

  function drawHover(o) {
    const [hx, hy] = L.pos.get(o);
    ring(hx, hy, o.kind === 'revision' ? starR(o) + 4 : 5, 'rgba(255,255,255,.8)', 1);
  }

  function draw() { if (L) drawFrame(); }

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
    onHover(o, e.clientX, e.clientY);
  });
  canvas.addEventListener('pointerleave', () => { hover = null; draw(); onHover(null); });
  canvas.addEventListener('click', (e) => {
    const [px, py] = localPoint(e);
    const o = hitTest(px, py, e.pointerType === 'touch' ? 18 : 10);
    onPick(o);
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
    else if (e.key === 'Escape') { onPick(null); e.preventDefault(); return; }
    else return;
    e.preventDefault();
    onPick(next);
  });

  new ResizeObserver(() => resize()).observe(canvas);

  return {
    setState(next) {
      const changed = next.selected !== state.selected;
      state = { ...state, ...next };
      derive();
      if (changed && (derived.path || derived.fan)) animate(derived.fan ? 750 : 420); else { cancelAnimationFrame(raf); anim = 1; draw(); }
    },
    /** The reduced-motion setting changed while the page was open: finish any animation at once. */
    motionChanged() { if (reducedMotion()) { cancelAnimationFrame(raf); anim = 1; draw(); } },
    positionOf(o) { return L?.pos.get(o) ?? null; },
    resize,
  };
}
