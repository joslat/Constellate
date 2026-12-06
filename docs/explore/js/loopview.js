// The recorded loop, drawn as the product draws it: sessions on a trail in time order (not to scale),
// what each received above it, what it made below it. Amber is work done under a rule that has since
// been replaced; white is what the owner approved, and the white path runs from the passing check to that sentence.
//
// The drawing shows one moment of the recorded run (model.js loopAt): only what the store had recorded by then,
// each rule in the state it was in. As the replay moves forward, marks arrive in the page's motion language: a
// mark fades in with a glow, a line draws from its start to its end with a light at its head, and the mark it
// reaches lights as it arrives. A jump to the end uncovers the new marks behind a band of light, left to right
// (the opening sweep). Motion follows edges that are in the store. It stops for prefers-reduced-motion, for the
// page's Pause button, when the tab is hidden and when off screen; then marks simply appear.
import { loopAt, wordedBy } from './model.js';

const C = {
  bg: '#0f1829', trail: '#5b7299', text: '#f0f4fc', muted: '#b5c3d8', faint: '#8494ad', harness: '#a2caff',
  amber: '#ffc46b', white: '#ffffff', replaced: '#93a0b6', pass: '#9ae3c4', fail: '#ffa8b2', delivery: 'rgba(162,202,255,.55)',
};
const FADE_MS = 650, LINE_MS = 750, GLOW_MS = 1100, INTRO_MS = 2800, FAST_MS = 110;

function hexagon(ctx, x, y, r) {
  ctx.beginPath();
  for (let i = 0; i < 6; i++) { const a = Math.PI / 6 + (i * Math.PI) / 3; ctx[i ? 'lineTo' : 'moveTo'](x + r * Math.cos(a), y + r * Math.sin(a)); }
  ctx.closePath();
}
const hhmm = (iso) => (iso ? iso.slice(11, 16) : '');
const clamp01 = (x) => Math.max(0, Math.min(1, x));
const ease = (k) => (k < 0.5 ? 2 * k * k : 1 - Math.pow(-2 * k + 2, 2) / 2);
/** The share of the sweep's time at which its front reaches a share y of the width (the inverse of ease). */
const uncover = (y) => (y < 0.5 ? Math.sqrt(y / 2) : 1 - Math.sqrt(2 * (1 - y)) / 2);

export function createLoopView(canvas, loop, timeline, { onPick, onHover, reducedMotion = () => false }) {
  const ctx = canvas.getContext('2d');
  const drawn = [];        // { node, x, y, r }
  const pos = new Map();
  let state = { selected: null, mode: 'path', index: timeline.last };
  let scene = loopAt(loop, timeline, state.index);
  let hover = null, L = null;
  let loopId = 0, onScreen = true;
  const born = new Map();  // item id -> page time at which it arrives on screen; absent: it is simply there
  let sweep = null;        // { start } while the band of light uncovers a jump to the end
  const moving = () => !reducedMotion() && onScreen && !document.hidden;
  const path = loop.paths[0] ?? null;

  function layout() {
    const W = Math.max(300, canvas.clientWidth), narrow = W < 640;
    const H = narrow ? 600 : 540;
    canvas.style.height = H + 'px';
    const dpr = Math.min(2, window.devicePixelRatio || 1);
    canvas.width = Math.round(W * dpr); canvas.height = Math.round(H * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    const left = narrow ? 40 : 170, right = W - (narrow ? 40 : 170);
    const n = loop.sessions.length;
    const sx = (i) => (n === 1 ? (left + right) / 2 : left + (i * (right - left)) / (n - 1));
    const trailY = Math.round(H * (narrow ? 0.5 : 0.52));
    L = { W, H, narrow, left, right, trailY };
    pos.clear(); drawn.length = 0;
    loop.sessions.forEach((s, i) => pos.set(s, [sx(i), trailY]));
    // Revisions sit above the first session that received them, or above the one that proposed them. Every mark
    // keeps the place it has at the end of the recording, so nothing moves while the replay runs.
    const rowYs = narrow ? [H * 0.22, H * 0.33] : [H * 0.25, H * 0.37];
    const decisions = [...loop.decisions].sort((a, b) => firstX(a) - firstX(b));
    decisions.forEach((d, row) => {
      const y = rowYs[Math.min(row, rowYs.length - 1)];
      d.revisions.forEach((v) => pos.set(v, [revisionX(v), y]));
      L['row' + row] = { d, y };
    });
    L.decisions = decisions;
    for (const v of loop.of('Revision')) for (const w of loop.outs(v, 'DERIVED_FROM')) pos.set(w, [pos.get(v)[0], H * 0.08]);
    for (const s of loop.sessions) for (const a of s.produced) {
      pos.set(a, [pos.get(s)[0], trailY + H * 0.16]);
      a.checks.forEach((c, k) => pos.set(c, [pos.get(s)[0] + k * 26, trailY + H * 0.31]));
    }
    for (const [node, [x, y]] of pos) drawn.push({ node, x, y, r: node.label === 'Session' ? 15 : 11 });
    draw();
  }
  function receivers(v) { return loop.sessions.filter((s) => s.received.some((x) => x.revisions.includes(v))); }
  function revisionX(v) {
    const r = receivers(v);
    const s = v.props.state === 'superseded' || !r.length ? (r[0] ?? loop.outs(v, 'PROPOSED_BY')[0]) : r[r.length - 1];
    return pos.get(s)?.[0] ?? L.left;
  }
  function firstX(d) { return Math.min(...d.revisions.map((v) => pos.get(receivers(v)[0] ?? loop.outs(v, 'PROPOSED_BY')[0])?.[0] ?? 0)); }

  function label(text, x, y, color, { align = 'left', size = 12, weight = 400, mono = false, strike = false, max = 0 } = {}) {
    ctx.font = `${weight} ${size}px ${mono ? 'ui-monospace, "Cascadia Mono", Consolas, monospace' : 'system-ui, -apple-system, "Segoe UI", sans-serif'}`;
    ctx.textAlign = align; ctx.textBaseline = 'middle';
    let t = text;
    if (max && ctx.measureText(t).width > max) { while (t.length > 4 && ctx.measureText(t + '…').width > max) t = t.slice(0, -1); t += '…'; }
    // A centred label near an edge of the drawing stays inside it.
    if (align === 'center' && L) { const half = ctx.measureText(t).width / 2; x = Math.max(half + 4, Math.min(L.W - half - 4, x)); }
    ctx.fillStyle = color; ctx.fillText(t, x, y);
    if (strike) {
      const w = ctx.measureText(t).width, x0 = align === 'right' ? x - w : align === 'center' ? x - w / 2 : x;
      ctx.strokeStyle = color; ctx.lineWidth = 1; ctx.beginPath(); ctx.moveTo(x0, y); ctx.lineTo(x0 + w, y); ctx.stroke();
    }
  }
  function diamond(x, y, r) { ctx.beginPath(); ctx.moveTo(x, y - r); ctx.lineTo(x + r, y); ctx.lineTo(x, y + r); ctx.lineTo(x - r, y); ctx.closePath(); }
  /** A line from a to b, drawn a share k of the way from a. */
  function line(a, b, color, width = 1, dash = null, offset = 0, k = 1) {
    if (k <= 0) return;
    const [ax, ay] = pos.get(a), [bx, by] = pos.get(b);
    ctx.strokeStyle = color; ctx.lineWidth = width; ctx.setLineDash(dash || []); ctx.lineDashOffset = offset;
    ctx.beginPath(); ctx.moveTo(ax, ay); ctx.lineTo(ax + (bx - ax) * k, ay + (by - ay) * k); ctx.stroke(); ctx.setLineDash([]); ctx.lineDashOffset = 0;
  }
  function glow(x, y, r, rgb, alpha) {
    const g = ctx.createRadialGradient(x, y, 0, x, y, r);
    g.addColorStop(0, `rgba(${rgb},${alpha})`); g.addColorStop(1, `rgba(${rgb},0)`);
    ctx.fillStyle = g; ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); ctx.fill();
  }
  /** The point a share k of the way along a line through these marks. */
  function along(nodes, k) {
    const pts = nodes.map((o) => pos.get(o)), seg = [];
    let len = 0;
    for (let i = 1; i < pts.length; i++) { const d = Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]); seg.push(d); len += d; }
    let d = Math.max(0, Math.min(1, k)) * len;
    for (let i = 0; i < seg.length; i++) {
      if (d <= seg[i] || i === seg.length - 1) { const u = seg[i] ? Math.min(1, d / seg[i]) : 0; return [pts[i][0] + (pts[i + 1][0] - pts[i][0]) * u, pts[i][1] + (pts[i + 1][1] - pts[i][1]) * u]; }
      d -= seg[i];
    }
    return pts[pts.length - 1];
  }
  /** One light on its way along a line through these marks, with a short tail. */
  function spark(nodes, k, rgb, size = 1) {
    if (k < 0 || k > 1) return;
    const [hx, hy] = along(nodes, k), [tx, ty] = along(nodes, k - 0.07);
    const fade = Math.min(1, k * 8, (1 - k) * 8);
    const tail = ctx.createLinearGradient(tx, ty, hx, hy);
    tail.addColorStop(0, `rgba(${rgb},0)`); tail.addColorStop(1, `rgba(${rgb},${0.8 * fade})`);
    ctx.strokeStyle = tail; ctx.lineWidth = 1.6 * size; ctx.beginPath(); ctx.moveTo(tx, ty); ctx.lineTo(hx, hy); ctx.stroke();
    glow(hx, hy, 9 * size, rgb, 0.6 * fade);
    ctx.fillStyle = `rgba(255,255,255,${0.95 * fade})`; ctx.beginPath(); ctx.arc(hx, hy, 1.4 * size, 0, Math.PI * 2); ctx.fill();
  }

  /** A mark lights for a moment when a light reaches it: a glow and a ring that widen and fade. */
  function arrivals(nodes, k, rgb, size = 1) {
    const pts = nodes.map((n) => pos.get(n)), cum = [0];
    for (let i = 1; i < pts.length; i++) cum.push(cum[i - 1] + Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]));
    const len = cum[cum.length - 1];
    if (!len) return;
    for (let i = 1; i < pts.length; i++) {
      const age = (k - cum[i] / len) / 0.17;
      if (age < 0 || age >= 1) continue;
      ring(pts[i][0], pts[i][1], age, rgb, size);
    }
  }
  function ring(x, y, age, rgb, size = 1) {
    glow(x, y, (15 + 24 * age) * size, rgb, 0.62 * (1 - age));
    ctx.strokeStyle = `rgba(${rgb},${0.75 * (1 - age)})`; ctx.lineWidth = 1.3;
    ctx.beginPath(); ctx.arc(x, y, (12 + 17 * age) * size, 0, Math.PI * 2); ctx.stroke();
  }

  // ---- Arrival of an item: how far it has faded in, how far its line is drawn ----
  const itemOf = new Map();
  for (const it of timeline.items) itemOf.set(it.id, it);
  const nodeId = (node) => `n${node.id}`;
  /** 0 before the item arrives, rising to 1 as it fades in. */
  function shown(id, now) { const b = born.get(id); return b == null ? 1 : clamp01((now - b) / FADE_MS); }
  /** The share of a line drawn so far. */
  function drawnShare(id, now) { const b = born.get(id); return b == null ? 1 : clamp01((now - b) / LINE_MS); }

  function draw() {
    if (!L) return;
    const { W, H, left, right, trailY, narrow } = L;
    const now = performance.now(), mv = moving();
    ctx.clearRect(0, 0, W, H);
    ctx.fillStyle = C.bg; ctx.fillRect(0, 0, W, H);
    const atEnd = scene.atEnd;
    const showPath = atEnd && (state.mode === 'path' || state.mode === 'proof') && !!scene.path;
    // At the end the mode decides; earlier in the replay, holders of a replaced rule are marked as soon as it is replaced.
    const showStale = atEnd ? state.mode === 'stale' || state.mode === 'proof' : scene.stale.length > 0;
    const staleSessions = new Set(scene.stale.map((s) => s.session));
    const replacedHeld = new Map(scene.stale.map((s) => [s.session, s.replaced]));
    const sel = state.selected;
    const vis = (node) => scene.visible.has(node);
    const alphaOf = (node) => (vis(node) ? shown(nodeId(node), now) : 0);

    // Decision rows, once a revision of the rule is recorded.
    for (const d of L.decisions) {
      const first = d.revisions.find(vis);
      if (!first) continue;
      const [, y] = pos.get(d.revisions[0]);
      ctx.globalAlpha = alphaOf(first);
      ctx.strokeStyle = 'rgba(162,202,255,.12)'; ctx.lineWidth = 1; ctx.beginPath(); ctx.moveTo(left - 20, y); ctx.lineTo(right + 20, y); ctx.stroke();
      if (!narrow) label(d.props.key, 14, y, C.muted, { mono: true, size: 12 });
      else label(d.props.key, 8, y - 25, C.muted, { mono: true, size: 11 });
      ctx.globalAlpha = 1;
    }
    // Trail.
    ctx.strokeStyle = C.trail; ctx.lineWidth = 1; ctx.beginPath(); ctx.moveTo(left - 24, trailY); ctx.lineTo(right + 24, trailY); ctx.stroke();
    label('Sessions in time order, not to scale →', 10, H - 12, C.faint, { size: 10.5 });

    let front = null;
    if (sweep) {
      const k = Math.min(1, (now - sweep.start) / INTRO_MS);
      front = ease(k) * (W + 60);
      if (k >= 1) { sweep = null; front = null; }
    }

    // Deliveries: revision to session, drawn from the rule towards the session. Old deliveries are amber and dashed.
    for (const x of scene.deliveries) {
      const s = x.session, v = x.revision, k = drawnShare(x.id, now);
      const old = replacedHeld.get(s) === v;
      line(v, s, old ? (showStale || !showPath ? C.amber : 'rgba(255,196,107,.55)') : C.delivery, old ? 1.4 : 1, old ? [5, 4] : null, old && mv ? -now / 55 : 0, k);
    }
    // A proposal from a session that never received the revision: amber and dashed while it waits, faint after.
    for (const x of scene.items) {
      if (x.kind !== 'proposed') continue;
      const waiting = scene.revisions.get(x.to)?.state === 'proposed';
      line(x.from, x.to, waiting ? C.amber : 'rgba(181,195,216,.28)', waiting ? 1.3 : 1, [4, 3], waiting && mv ? -now / 70 : 0, drawnShare(x.id, now));
      if (waiting && !narrow && drawnShare(x.id, now) === 1) {
        const [ax, ay] = pos.get(x.from), [bx, by] = pos.get(x.to);
        label('proposed', (ax + bx) / 2 + 8, (ay + by) / 2, C.amber, { size: 10.5 });
      }
    }
    // Your words, and the revision made from them: drawn from the words to the revision.
    for (const x of scene.items) if (x.kind === 'derived') line(x.from, x.to, 'rgba(255,255,255,.5)', 1, null, 0, drawnShare(x.id, now));
    // Supersedes, between revisions of one decision.
    for (const x of scene.items) {
      if (x.kind !== 'supersedes') continue;
      const [ax, ay] = pos.get(x.from), [bx] = pos.get(x.to), k = drawnShare(x.id, now);
      const x0 = ax + 12, x1 = x0 + (bx - 12 - x0) * k;
      ctx.setLineDash([2, 3]); ctx.strokeStyle = C.replaced; ctx.beginPath(); ctx.moveTo(x0, ay); ctx.lineTo(x1, ay); ctx.stroke(); ctx.setLineDash([]);
      if (!narrow && k === 1) label('replaced by', (ax + bx) / 2, ay - 9, C.faint, { align: 'center', size: 10.5 });
    }
    // Made: session to artifact to check.
    for (const x of scene.items) if (x.kind === 'produced' || x.kind === 'checked') line(x.from, x.to, 'rgba(181,195,216,.5)', 1, null, 0, drawnShare(x.id, now));

    // The white path.
    if (showPath) {
      const p = scene.path;
      for (const [a, b] of [[p.check, p.artifact], [p.artifact, p.session], [p.session, p.revision], [p.revision, p.words]]) line(a, b, C.white, 2);
    }

    // Lights along edges that are in the store, under the marks.
    if (mv) {
      ctx.save(); ctx.globalCompositeOperation = 'lighter';
      let i = 0;
      for (const x of scene.deliveries) {
        if (drawnShare(x.id, now) < 1) { i++; continue; }
        const old = replacedHeld.get(x.session) === x.revision;
        const k = ((now / (old ? 1500 : 1900)) + i * 0.37) % 1.6, rgb = old ? '255,196,107' : '162,202,255';
        spark([x.revision, x.session], k, rgb, old ? 0.9 : 0.7);
        arrivals([x.revision, x.session], k, rgb, old ? 0.9 : 0.75);      // the session lights as the rule reaches it
        i++;
      }
      if (showPath) {
        const p = scene.path, hops = [p.check, p.artifact, p.session, p.revision, p.words];
        for (const lag of [0, 0.5]) {
          const k = ((now / 2600) + lag) % 1.25;
          spark(hops, k, '255,255,255', 1.3);
          arrivals(hops, k, '255,255,255');                // each hop lights as the path passes through it
        }
        const breath = 0.5 + 0.5 * Math.sin(now / 700);
        const [wx, wy] = pos.get(p.words), [cx, cy] = pos.get(p.check);
        glow(wx, wy, 22 + 8 * breath, '255,255,255', 0.20 + 0.14 * breath);
        glow(cx, cy, 20 + 6 * breath, '154,227,196', 0.16 + 0.10 * breath);
      }
      // Arrivals of the replay: a light at the head of each line being drawn, and a ring on each mark that arrives.
      for (const [id, b] of born) {
        const it = itemOf.get(id);
        if (now > b + LINE_MS + GLOW_MS + FADE_MS) { born.delete(id); continue; }   // arrived: it is simply there now
        if (!it || now < b) continue;
        if (it.from && it.to) {
          const k = (now - b) / LINE_MS;
          const rgb = it.kind === 'derived' ? '255,255,255' : it.kind === 'proposed' ? '255,196,107' : '162,202,255';
          if (k < 1) spark([it.from, it.to], k, rgb, 1.1);
          const age = (now - b - LINE_MS) / GLOW_MS;
          if (age >= 0 && age < 1) { const [x, y] = pos.get(it.to); ring(x, y, age, rgb, 0.9); }
        } else if (it.node && pos.has(it.node)) {
          const age = (now - b) / GLOW_MS;
          if (age >= 0 && age < 1) {
            const [x, y] = pos.get(it.node);
            const rgb = it.node.label === 'Interaction' || (it.record?.state === 'approved') ? '255,255,255'
              : it.node.label === 'Check' ? (it.node.props.passed ? '154,227,196' : '255,168,178') : it.record?.state === 'superseded' ? '255,196,107' : '190,220,255';
            ring(x, y, age, rgb, 1);
          }
        }
      }
      if (hover && pos.has(hover) && vis(hover)) { const [hx, hy] = pos.get(hover); glow(hx, hy, 26 + 5 * Math.sin(now / 260), '200,224,255', 0.32); }
      ctx.restore();
    }

    // Marks. Two revisions on one row share it: the later one keeps its words, the earlier one gets the room left.
    const roomOf = new Map();
    for (const d of L.decisions) {
      const row = d.revisions.filter(vis).sort((a, b) => pos.get(a)[0] - pos.get(b)[0]);
      for (let k = 0; k + 1 < row.length; k++) {
        const a = row[k], b = row[k + 1], [ax] = pos.get(a), [bx] = pos.get(b);
        if (ax > W * 0.62) continue;                      // a's words go left: nothing to share with b
        const bLeft = bx > W * 0.62, nb = revisionLabels(b, scene.revisions.get(b));
        const used = (text, size, weight) => (bLeft ? Math.min(measure(text, size, weight), labelRoom(b).max) + 28 : 28);
        roomOf.set(a, { head: Math.max(60, bx - ax - 16 - used(nb.head, nb.headSize, 600)), text: Math.max(60, bx - ax - 16 - used(nb.text, nb.textSize, 400)) });
      }
    }
    for (const v of loop.of('Revision')) if (vis(v)) { ctx.globalAlpha = alphaOf(v); drawRevision(v, scene.revisions.get(v), roomOf.get(v)); }
    for (const w of loop.of('Interaction')) {
      if (!vis(w)) continue;
      ctx.globalAlpha = alphaOf(w);
      const [x, y] = pos.get(w);
      ctx.beginPath(); ctx.arc(x, y, 8, 0, Math.PI * 2); ctx.strokeStyle = C.white; ctx.lineWidth = 1.6; ctx.stroke();
      ctx.beginPath(); ctx.arc(x, y, 2.6, 0, Math.PI * 2); ctx.fillStyle = C.white; ctx.fill();
      const onLeft = x > W * 0.55, tx = x + (onLeft ? -16 : 16), align = onLeft ? 'right' : 'left';
      const room = (onLeft ? x : W - x) - 24;
      label(`Approved sentence, ${hhmm(w.props.at)} UTC`, tx, y - 7, C.white, { align, size: narrow ? 11 : 12, weight: 600 });
      label(`“${w.props.text}”`, tx, y + 9, C.text, { align, size: narrow ? 10.5 : 12, max: room });
    }
    for (const s of loop.sessions) {
      if (!vis(s)) continue;
      ctx.globalAlpha = alphaOf(s);
      const [x, y] = pos.get(s);
      const stale = staleSessions.has(s);
      if (stale && showStale) { ctx.beginPath(); ctx.arc(x, y, 17, 0, Math.PI * 2); ctx.strokeStyle = C.amber; ctx.lineWidth = 1.6; ctx.stroke(); }
      hexagon(ctx, x, y, 11); ctx.fillStyle = C.bg; ctx.fill(); ctx.strokeStyle = C.harness; ctx.lineWidth = 1.5; ctx.stroke();
      label('CC', x, y + 0.5, C.harness, { align: 'center', size: 8.5, weight: 700 });
      const ly = y + 30;
      label(s.props.role, x, ly, C.text, { align: 'center', size: 12.5, weight: 600 });
      label(`started ${hhmm(s.props.started)}`, x, ly + 15, C.faint, { align: 'center', size: 10.5 });
      if (stale && showStale) label('received a rule since replaced', x, y - 26, C.amber, { align: 'center', size: narrow ? 9.5 : 10.5, weight: 600 });
    }
    for (const s of loop.sessions) for (const a of s.produced) {
      if (!vis(a)) continue;
      ctx.globalAlpha = alphaOf(a);
      const [x, y] = pos.get(a);
      const amber = showStale && staleSessions.has(s);
      ctx.beginPath(); ctx.arc(x, y, 7, 0, Math.PI * 2); ctx.fillStyle = C.bg; ctx.fill(); ctx.strokeStyle = amber ? C.amber : C.muted; ctx.lineWidth = 1.4; ctx.stroke();
      if (narrow) label(a.props.path, x, y + 17, C.text, { mono: true, size: 9.5, align: 'center', max: Math.min(96, (right - left) / Math.max(1, loop.sessions.length - 1) - 8) });
      else label(a.props.path, x + 12, y, C.text, { mono: true, size: 11.5 });
      for (const c of a.checks) {
        if (!vis(c)) continue;
        ctx.globalAlpha = alphaOf(c);
        const [cx, cy] = pos.get(c);
        const ok = c.props.passed === true, col = ok ? C.pass : C.fail;
        ctx.fillStyle = C.bg; ctx.fillRect(cx - 8, cy - 8, 16, 16); ctx.strokeStyle = col; ctx.lineWidth = 1.5; ctx.strokeRect(cx - 7.5, cy - 7.5, 15, 15);
        ctx.beginPath();
        if (ok) { ctx.moveTo(cx - 4, cy); ctx.lineTo(cx - 1, cy + 3.5); ctx.lineTo(cx + 4.5, cy - 4); } else { ctx.moveTo(cx - 4, cy - 4); ctx.lineTo(cx + 4, cy + 4); ctx.moveTo(cx + 4, cy - 4); ctx.lineTo(cx - 4, cy + 4); }
        ctx.stroke();
        const missing = (c.props.missing || []).length ? `row ${c.props.missing.join(', ')} missing` : 'none missing';
        if (narrow) {
          label(`${ok ? 'Passed' : 'Failed'} · ${c.props.rowCount}`, cx, cy + 19, col, { size: 10.5, weight: 600, align: 'center' });
          label(missing, cx, cy + 33, C.faint, { size: 9.5, align: 'center', max: 96 });
        } else {
          label(`${ok ? 'Passed' : 'Failed'} · ${c.props.rowCount} rows`, cx + 13, cy - 6, col, { size: 12, weight: 600 });
          label(missing, cx + 13, cy + 9, C.faint, { size: 10.5 });
        }
      }
    }
    ctx.globalAlpha = 1;
    // Selection and hover.
    for (const [o, color, r] of [[sel, C.white, 21], [hover !== sel ? hover : null, 'rgba(255,255,255,.7)', 19]]) {
      if (!o || !pos.has(o) || !vis(o)) continue;
      const [x, y] = pos.get(o);
      ctx.setLineDash(o === sel ? [] : [3, 3]); ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); ctx.strokeStyle = color; ctx.lineWidth = 1.5; ctx.stroke(); ctx.setLineDash([]);
    }
    if (front !== null) {
      // The light at the front of the sweep, and a glow on each new mark as it is uncovered.
      ctx.save(); ctx.globalCompositeOperation = 'lighter';
      const band = ctx.createLinearGradient(front - 120, 0, front, 0);
      band.addColorStop(0, 'rgba(170,205,255,0)'); band.addColorStop(1, 'rgba(190,220,255,.16)');
      ctx.fillStyle = band; ctx.fillRect(front - 120, 0, 120, H);
      for (const d of drawn) {
        if (!vis(d.node) || !born.has(nodeId(d.node))) continue;
        const behind = front - d.x;
        if (behind < 0 || behind > 150) continue;
        const a = 1 - behind / 150;
        glow(d.x, d.y, d.r + 10 + 16 * a, d.node.label === 'Interaction' ? '255,255,255' : '190,220,255', 0.6 * a);
      }
      ctx.restore();
    }
  }

  function measure(text, size, weight) {
    ctx.font = `${weight} ${size}px system-ui, -apple-system, "Segoe UI", sans-serif`;
    return ctx.measureText(text).width;
  }
  /** The two lines beside a revision, in the state it is in at the moment on screen. */
  function revisionLabels(v, rec) {
    const p = rec ?? v.props, narrow = L.narrow;
    const said = p.basis === 'user-stated' && p.state === 'approved';
    const replaced = p.state === 'superseded';
    const waiting = !said && !replaced && p.state === 'proposed';
    const seq = v.decision ? v.decision.revisions.indexOf(v) + 1 : 0;
    const change = waiting && seq > 1;    // a proposed change to a rule that already had words
    // Where a session proposed these exact words, the label says so; where the sentence differs from every proposal, it names no proposer.
    const by = said ? wordedBy(loop, v) : null;
    const head = `R${seq} · ${said ? `approved by you${by ? ` · proposed by ${by.props.role ?? 'a session'}` : ''}, ${hhmm(p.at)} UTC` : replaced ? 'replaced' : change ? 'proposed, waits on you' : waiting ? 'an assumption, not approved' : p.state}`;
    return { p, said, replaced, waiting, head, text: p.text ?? '', headSize: narrow ? 10.5 : 12, textSize: narrow ? 10 : 11 };
  }
  function labelRoom(v) {
    const [x] = pos.get(v), narrow = L.narrow, onLeft = x > L.W * 0.62;
    const room = Math.min(onLeft ? x - 24 : L.W - x - 24, narrow ? L.W / 2 - 64 : Infinity);
    return { onLeft, room, max: Math.min(room, narrow ? 150 : 330) };
  }
  function drawRevision(v, rec, shared) {
    const [x, y] = pos.get(v);
    const { said, replaced, waiting, head, text, headSize, textSize } = revisionLabels(v, rec);
    diamond(x, y, 9); ctx.fillStyle = said ? C.white : C.bg; ctx.fill();
    ctx.setLineDash(said ? [] : [3, 2]); ctx.strokeStyle = said ? C.white : replaced ? C.replaced : waiting ? C.amber : C.muted; ctx.lineWidth = 1.4; ctx.stroke(); ctx.setLineDash([]);
    if (said) { ctx.beginPath(); ctx.arc(x, y, 2.4, 0, Math.PI * 2); ctx.fillStyle = C.bg; ctx.fill(); }
    const color = said ? C.white : replaced ? C.replaced : waiting ? C.amber : C.muted;
    const { onLeft, room, max } = labelRoom(v);
    const tx = x + (onLeft ? -16 : 16), align = onLeft ? 'right' : 'left';
    label(head, tx, y - 7, color, { size: headSize, weight: 600, align, strike: replaced, max: Math.min(room, shared?.head ?? Infinity) });
    label(text, tx, y + 9, C.muted, { size: textSize, align, max: Math.min(max, shared?.text ?? Infinity) });
  }

  function visibleDrawn() { return drawn.filter((d) => scene.visible.has(d.node)); }
  function hit(px, py) {
    let best = null, bd = Infinity;
    for (const d of visibleDrawn()) { const dist = Math.hypot(d.x - px, d.y - py); if (dist <= d.r + 6 && dist < bd) { bd = dist; best = d.node; } }
    return best;
  }
  const local = (e) => { const r = canvas.getBoundingClientRect(); return [e.clientX - r.left, e.clientY - r.top]; };
  canvas.addEventListener('pointermove', (e) => { const o = hit(...local(e)); if (o !== hover) { hover = o; canvas.style.cursor = o ? 'pointer' : 'default'; draw(); } onHover(o, e.clientX, e.clientY); });
  canvas.addEventListener('pointerleave', () => { hover = null; draw(); onHover(null); });
  canvas.addEventListener('click', (e) => onPick(hit(...local(e)), 'pointer'));
  canvas.addEventListener('keydown', (e) => {
    const order = visibleDrawn().map((d) => d.node);
    if (e.key === 'Escape') { onPick(null, 'key'); e.preventDefault(); return; }
    if (!['ArrowRight', 'ArrowLeft', 'ArrowDown', 'ArrowUp'].includes(e.key) || !order.length) return;
    e.preventDefault();
    const d = e.key === 'ArrowRight' || e.key === 'ArrowDown' ? 1 : -1;
    const i = order.indexOf(state.selected);
    onPick(order[(i + d + order.length) % order.length] ?? order[0], 'key');
  });
  new ResizeObserver(() => layout()).observe(canvas);

  const frames = (on) => { canvas.dataset.frames = on ? 'on' : 'off'; };
  frames(false);
  function tick() { loopId = 0; if (!L || !moving()) { frames(false); return; } draw(); loopId = requestAnimationFrame(tick); }
  /** Starts the lights if they may run, or settles on the still drawing if they may not. */
  function wake() {
    if (!L) return;
    if (moving()) {
      if (!loopId) { loopId = requestAnimationFrame(tick); frames(true); }
    } else {
      // Nothing may move: whatever was on its way is simply there.
      born.clear(); sweep = null;
      cancelAnimationFrame(loopId); loopId = 0; frames(false); draw();
    }
  }
  document.addEventListener('visibilitychange', wake);
  new IntersectionObserver((entries) => { onScreen = entries[entries.length - 1].isIntersecting; wake(); }).observe(canvas);

  /**
   * Moves the drawing to another moment. how: 'play' (the next moment: its marks arrive now), 'fast' (a jump: the
   * new marks arrive quickly in recorded order), 'sweep' (a jump to the end: a band of light uncovers them, left to
   * right), or 'none'. Going back removes what was recorded later at once.
   */
  function moveTo(index, how) {
    const before = scene;
    scene = loopAt(loop, timeline, index);
    const had = new Set(before.items.map((x) => x.id));
    for (const id of [...born.keys()]) if (!scene.items.some((x) => x.id === id)) born.delete(id);
    if (!moving() || how === 'none' || !L) { born.clear(); sweep = null; return; }
    const now = performance.now();
    const fresh = scene.items.filter((x) => !had.has(x.id));
    const momentOf = (x) => (x.key == null ? timeline.last + 1 : timeline.moments.findIndex((m) => m.key === x.key));
    if (how === 'sweep') sweep = { start: now };
    for (const x of fresh) {
      // A mark that a line of the same moment reaches arrives when the line does.
      const reached = !x.from && fresh.some((e) => e.to === x.node && e.key === x.key);
      let at = now;
      if (how === 'fast') at = now + Math.max(0, momentOf(x) - before.index - 1) * FAST_MS;
      if (how === 'sweep') {
        const xs = x.from ? Math.min(pos.get(x.from)[0], pos.get(x.to)[0]) : pos.get(x.node)?.[0] ?? 0;
        at = now + INTRO_MS * uncover(clamp01(xs / (L.W + 60)));
      }
      born.set(x.id, at + (reached && how !== 'sweep' ? LINE_MS * 0.8 : 0));
    }
  }

  return {
    setState(next) {
      if (next.index != null && next.index !== state.index) moveTo(next.index, next.how ?? 'none');
      state = { ...state, ...next };
      draw(); wake();
    },
    motionChanged: wake,
    /** Every mark of the drawing, in the order the list below it shows them. */
    drawnNodes: () => drawn.map((d) => d.node),
    scene: () => scene,
    /** True while a mark of the replay is still on its way. */
    arriving: () => { const now = performance.now(); return !!sweep || [...born.values()].some((b) => now < b + LINE_MS + GLOW_MS); },
    resize: layout,
  };
}
