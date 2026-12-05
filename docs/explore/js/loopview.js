// The recorded loop, drawn as the product draws it: sessions on a trail in time order (not to scale),
// what each received above it, what it made below it. Amber is work done under a rule that has since
// been replaced; white is yours, and the white path runs from the passing check to your sentence.
// Motion follows edges that are in the store: a light runs the white path, the stale deliveries march
// towards the sessions that hold them, and small lights run along the other deliveries. It stops for
// prefers-reduced-motion, for the page's Pause button, when the tab is hidden and when off screen.

const C = {
  bg: '#0f1829', trail: '#5b7299', text: '#f0f4fc', muted: '#b5c3d8', faint: '#8494ad', harness: '#a2caff',
  amber: '#ffc46b', white: '#ffffff', replaced: '#93a0b6', pass: '#9ae3c4', fail: '#ffa8b2', delivery: 'rgba(162,202,255,.55)',
};

function hexagon(ctx, x, y, r) {
  ctx.beginPath();
  for (let i = 0; i < 6; i++) { const a = Math.PI / 6 + (i * Math.PI) / 3; ctx[i ? 'lineTo' : 'moveTo'](x + r * Math.cos(a), y + r * Math.sin(a)); }
  ctx.closePath();
}
const hhmm = (iso) => (iso ? iso.slice(11, 16) : '');

export function createLoopView(canvas, loop, { onPick, onHover, reducedMotion = () => false }) {
  const ctx = canvas.getContext('2d');
  const drawn = [];        // { node, x, y, r }
  const pos = new Map();
  let state = { selected: null, mode: 'path' };
  let hover = null, L = null;
  let loopId = 0, onScreen = true;
  let intro = { state: 'pending', start: 0 };   // the opening sweep, in session order: pending -> running -> done
  const INTRO_MS = 2800;
  const moving = () => !reducedMotion() && onScreen && !document.hidden;

  const staleSessions = new Set(loop.stale.map((s) => s.session));
  const replacedHeld = new Map(loop.stale.map((s) => [s.session, s.replaced]));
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
    // Revisions sit above the first session that received them, or above the one that proposed them.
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
    ctx.fillStyle = color; ctx.fillText(t, x, y);
    if (strike) {
      const w = ctx.measureText(t).width, x0 = align === 'right' ? x - w : align === 'center' ? x - w / 2 : x;
      ctx.strokeStyle = color; ctx.lineWidth = 1; ctx.beginPath(); ctx.moveTo(x0, y); ctx.lineTo(x0 + w, y); ctx.stroke();
    }
  }
  function diamond(x, y, r) { ctx.beginPath(); ctx.moveTo(x, y - r); ctx.lineTo(x + r, y); ctx.lineTo(x, y + r); ctx.lineTo(x - r, y); ctx.closePath(); }
  function line(a, b, color, width = 1, dash = null, offset = 0) {
    const [ax, ay] = pos.get(a), [bx, by] = pos.get(b);
    ctx.strokeStyle = color; ctx.lineWidth = width; ctx.setLineDash(dash || []); ctx.lineDashOffset = offset;
    ctx.beginPath(); ctx.moveTo(ax, ay); ctx.lineTo(bx, by); ctx.stroke(); ctx.setLineDash([]); ctx.lineDashOffset = 0;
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
      const [x, y] = pts[i];
      glow(x, y, (15 + 24 * age) * size, rgb, 0.62 * (1 - age));
      ctx.strokeStyle = `rgba(${rgb},${0.75 * (1 - age)})`; ctx.lineWidth = 1.3;
      ctx.beginPath(); ctx.arc(x, y, (12 + 17 * age) * size, 0, Math.PI * 2); ctx.stroke();
    }
  }

  function draw() {
    if (!L) return;
    const { W, H, left, right, trailY, narrow } = L;
    ctx.clearRect(0, 0, W, H);
    ctx.fillStyle = C.bg; ctx.fillRect(0, 0, W, H);
    const showPath = state.mode === 'path' || state.mode === 'proof';
    const showStale = state.mode === 'stale' || state.mode === 'proof';
    const sel = state.selected;
    const mv = moving(), now = performance.now();

    // Decision rows.
    for (const d of L.decisions) {
      const [, y] = pos.get(d.revisions[0]);
      ctx.strokeStyle = 'rgba(162,202,255,.12)'; ctx.lineWidth = 1; ctx.beginPath(); ctx.moveTo(left - 20, y); ctx.lineTo(right + 20, y); ctx.stroke();
      if (!narrow) label(d.props.key, 14, y, C.muted, { mono: true, size: 12 });
      else label(d.props.key, 8, y - 25, C.muted, { mono: true, size: 11 });
    }
    // Trail.
    ctx.strokeStyle = C.trail; ctx.lineWidth = 1; ctx.beginPath(); ctx.moveTo(left - 24, trailY); ctx.lineTo(right + 24, trailY); ctx.stroke();
    label('Sessions in time order, not to scale →', 10, H - 12, C.faint, { size: 10.5 });

    // The opening sweep uncovers the drawing from the first session to the last.
    let front = null;
    if (intro.state === 'running') {
      const k = Math.min(1, (now - intro.start) / INTRO_MS);
      const e = k < 0.5 ? 2 * k * k : 1 - Math.pow(-2 * k + 2, 2) / 2;
      front = e * (W + 60);
      if (k >= 1) { intro = { state: 'done', start: 0 }; front = null; }
    }
    ctx.save();
    if (front !== null) { ctx.beginPath(); ctx.rect(0, 0, front, H); ctx.clip(); }

    // Deliveries: revision to session. Old deliveries are amber and dashed.
    for (const s of loop.sessions) {
      for (const x of s.received) for (const v of x.revisions) {
        const old = replacedHeld.get(s) === v;
        line(v, s, old ? (showStale || !showPath ? C.amber : 'rgba(255,196,107,.55)') : C.delivery, old ? 1.4 : 1, old ? [5, 4] : null, old && mv ? -now / 55 : 0);
      }
    }
    // Your words, and the revision made from them.
    for (const v of loop.of('Revision')) for (const w of loop.outs(v, 'DERIVED_FROM')) line(v, w, 'rgba(255,255,255,.5)', 1);
    // Supersedes, between revisions of one decision.
    for (const d of loop.decisions) for (let i = 1; i < d.revisions.length; i++) {
      const [ax, ay] = pos.get(d.revisions[i - 1]), [bx] = pos.get(d.revisions[i]);
      ctx.setLineDash([2, 3]); ctx.strokeStyle = C.replaced; ctx.beginPath(); ctx.moveTo(ax + 12, ay); ctx.lineTo(bx - 12, ay); ctx.stroke(); ctx.setLineDash([]);
      if (!narrow) label('replaced by', (ax + bx) / 2, ay - 9, C.faint, { align: 'center', size: 10.5 });
    }
    // Made: session to artifact to check.
    for (const s of loop.sessions) for (const a of s.produced) {
      line(s, a, 'rgba(181,195,216,.5)');
      for (const c of a.checks) line(a, c, 'rgba(181,195,216,.5)');
    }

    // The white path.
    if (showPath && path) {
      for (const [a, b] of [[path.check, path.artifact], [path.artifact, path.session], [path.session, path.revision], [path.revision, path.words]]) line(a, b, C.white, 2);
    }

    // Lights along edges that are in the store, under the marks.
    if (mv) {
      ctx.save(); ctx.globalCompositeOperation = 'lighter';
      let i = 0;
      for (const s of loop.sessions) for (const x of s.received) for (const v of x.revisions) {
        const old = replacedHeld.get(s) === v;
        const k = ((now / (old ? 1500 : 1900)) + i * 0.37) % 1.6, rgb = old ? '255,196,107' : '162,202,255';
        spark([v, s], k, rgb, old ? 0.9 : 0.7);
        arrivals([v, s], k, rgb, old ? 0.9 : 0.75);      // the session lights as the rule reaches it
        i++;
      }
      if (showPath && path) {
        const hops = [path.check, path.artifact, path.session, path.revision, path.words];
        for (const lag of [0, 0.5]) {
          const k = ((now / 2600) + lag) % 1.25;
          spark(hops, k, '255,255,255', 1.3);
          arrivals(hops, k, '255,255,255');                // each hop lights as the path passes through it
        }
        const breath = 0.5 + 0.5 * Math.sin(now / 700);
        const [wx, wy] = pos.get(path.words), [cx, cy] = pos.get(path.check);
        glow(wx, wy, 22 + 8 * breath, '255,255,255', 0.20 + 0.14 * breath);
        glow(cx, cy, 20 + 6 * breath, '154,227,196', 0.16 + 0.10 * breath);
      }
      if (hover && pos.has(hover)) { const [hx, hy] = pos.get(hover); glow(hx, hy, 26 + 5 * Math.sin(now / 260), '200,224,255', 0.32); }
      ctx.restore();
    }

    // Marks.
    for (const v of loop.of('Revision')) drawRevision(v);
    for (const w of loop.of('Interaction')) {
      const [x, y] = pos.get(w);
      ctx.beginPath(); ctx.arc(x, y, 8, 0, Math.PI * 2); ctx.strokeStyle = C.white; ctx.lineWidth = 1.6; ctx.stroke();
      ctx.beginPath(); ctx.arc(x, y, 2.6, 0, Math.PI * 2); ctx.fillStyle = C.white; ctx.fill();
      const onLeft = x > W * 0.55, tx = x + (onLeft ? -16 : 16), align = onLeft ? 'right' : 'left';
      const room = (onLeft ? x : W - x) - 24;
      label(`Your words, ${hhmm(w.props.at)} UTC`, tx, y - 7, C.white, { align, size: narrow ? 11 : 12, weight: 600 });
      label(`“${w.props.text}”`, tx, y + 9, C.text, { align, size: narrow ? 10.5 : 12, max: room });
    }
    loop.sessions.forEach((s) => {
      const [x, y] = pos.get(s);
      const stale = staleSessions.has(s);
      if (stale && showStale) { ctx.beginPath(); ctx.arc(x, y, 17, 0, Math.PI * 2); ctx.strokeStyle = C.amber; ctx.lineWidth = 1.6; ctx.stroke(); }
      hexagon(ctx, x, y, 11); ctx.fillStyle = C.bg; ctx.fill(); ctx.strokeStyle = C.harness; ctx.lineWidth = 1.5; ctx.stroke();
      label('CC', x, y + 0.5, C.harness, { align: 'center', size: 8.5, weight: 700 });
      const ly = y + 30;
      label(s.props.role, x, ly, C.text, { align: 'center', size: 12.5, weight: 600 });
      label(`started ${hhmm(s.props.started)}`, x, ly + 15, C.faint, { align: 'center', size: 10.5 });
      if (stale && showStale) label('received a rule since replaced', x, y - 26, C.amber, { align: 'center', size: narrow ? 9.5 : 10.5, weight: 600 });
    });
    for (const s of loop.sessions) for (const a of s.produced) {
      const [x, y] = pos.get(a);
      const amber = showStale && staleSessions.has(s);
      ctx.beginPath(); ctx.arc(x, y, 7, 0, Math.PI * 2); ctx.fillStyle = C.bg; ctx.fill(); ctx.strokeStyle = amber ? C.amber : C.muted; ctx.lineWidth = 1.4; ctx.stroke();
      if (narrow) label(a.props.path, x, y + 17, C.text, { mono: true, size: 10, align: 'center', max: 96 });
      else label(a.props.path, x + 12, y, C.text, { mono: true, size: 11.5 });
      for (const c of a.checks) {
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
    // Selection and hover.
    for (const [o, color, r] of [[sel, C.white, 21], [hover !== sel ? hover : null, 'rgba(255,255,255,.7)', 19]]) {
      if (!o || !pos.has(o)) continue;
      const [x, y] = pos.get(o);
      ctx.setLineDash(o === sel ? [] : [3, 3]); ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); ctx.strokeStyle = color; ctx.lineWidth = 1.5; ctx.stroke(); ctx.setLineDash([]);
    }
    ctx.restore();
    if (front !== null) {
      // The light at the front of the sweep, and a glow on each mark as it is uncovered.
      ctx.save(); ctx.globalCompositeOperation = 'lighter';
      const band = ctx.createLinearGradient(front - 120, 0, front, 0);
      band.addColorStop(0, 'rgba(170,205,255,0)'); band.addColorStop(1, 'rgba(190,220,255,.16)');
      ctx.fillStyle = band; ctx.fillRect(front - 120, 0, 120, H);
      for (const d of drawn) {
        const behind = front - d.x;
        if (behind < 0 || behind > 150) continue;
        const a = 1 - behind / 150;
        glow(d.x, d.y, d.r + 10 + 16 * a, d.node.label === 'Interaction' ? '255,255,255' : '190,220,255', 0.6 * a);
      }
      ctx.restore();
    }
  }

  function drawRevision(v) {
    const [x, y] = pos.get(v);
    const p = v.props, narrow = L.narrow;
    const said = p.basis === 'user-stated' && p.state === 'approved';
    const replaced = p.state === 'superseded';
    const waiting = !said && !replaced && p.state === 'proposed';
    diamond(x, y, 9); ctx.fillStyle = said ? C.white : C.bg; ctx.fill();
    ctx.setLineDash(said ? [] : [3, 2]); ctx.strokeStyle = said ? C.white : replaced ? C.replaced : waiting ? C.amber : C.muted; ctx.lineWidth = 1.4; ctx.stroke(); ctx.setLineDash([]);
    if (said) { ctx.beginPath(); ctx.arc(x, y, 2.4, 0, Math.PI * 2); ctx.fillStyle = C.bg; ctx.fill(); }
    const seq = v.decision ? v.decision.revisions.indexOf(v) + 1 : 0;
    const head = `R${seq} · ${said ? 'said by you' : replaced ? 'replaced' : waiting ? 'an assumption, not approved' : p.state}`;
    const color = said ? C.white : replaced ? C.replaced : waiting ? C.amber : C.muted;
    const onLeft = x > L.W * 0.62;
    const tx = x + (onLeft ? -16 : 16), align = onLeft ? 'right' : 'left';
    const room = Math.min(onLeft ? x - 24 : L.W - x - 24, narrow ? L.W / 2 - 64 : Infinity);
    label(head, tx, y - 7, color, { size: narrow ? 10.5 : 12, weight: 600, align, strike: replaced, max: room });
    label(p.text, tx, y + 9, C.muted, { size: narrow ? 10 : 11, align, max: Math.min(room, narrow ? 150 : 330) });
  }

  function hit(px, py) {
    let best = null, bd = Infinity;
    for (const d of drawn) { const dist = Math.hypot(d.x - px, d.y - py); if (dist <= d.r + 6 && dist < bd) { bd = dist; best = d.node; } }
    return best;
  }
  const local = (e) => { const r = canvas.getBoundingClientRect(); return [e.clientX - r.left, e.clientY - r.top]; };
  canvas.addEventListener('pointermove', (e) => { const o = hit(...local(e)); if (o !== hover) { hover = o; canvas.style.cursor = o ? 'pointer' : 'default'; draw(); } onHover(o, e.clientX, e.clientY); });
  canvas.addEventListener('pointerleave', () => { hover = null; draw(); onHover(null); });
  canvas.addEventListener('click', (e) => onPick(hit(...local(e)), 'pointer'));
  canvas.addEventListener('keydown', (e) => {
    const order = drawn.map((d) => d.node);
    if (e.key === 'Escape') { onPick(null, 'key'); e.preventDefault(); return; }
    if (!['ArrowRight', 'ArrowLeft', 'ArrowDown', 'ArrowUp'].includes(e.key)) return;
    e.preventDefault();
    const d = e.key === 'ArrowRight' || e.key === 'ArrowDown' ? 1 : -1;
    const i = order.indexOf(state.selected);
    onPick(order[(i + d + order.length) % order.length] ?? order[0], 'key');
  });
  new ResizeObserver(() => layout()).observe(canvas);

  function tick() { loopId = 0; if (!L || !moving()) return; draw(); loopId = requestAnimationFrame(tick); }
  /** Starts the lights if they may run, or settles on the still drawing if they may not. */
  function wake() {
    if (!L) return;
    if (moving()) {
      if (intro.state === 'pending') intro = state.selected ? { state: 'done', start: 0 } : { state: 'running', start: performance.now() };
      if (!loopId) loopId = requestAnimationFrame(tick);
    } else {
      if (reducedMotion()) intro = { state: 'done', start: 0 };
      cancelAnimationFrame(loopId); loopId = 0; draw();
    }
  }
  document.addEventListener('visibilitychange', wake);
  new IntersectionObserver((entries) => { onScreen = entries[entries.length - 1].isIntersecting; wake(); }).observe(canvas);

  return {
    setState(next) { state = { ...state, ...next }; if (next.selected) intro = { state: 'done', start: 0 }; draw(); wake(); },
    motionChanged: wake,
    drawnNodes: () => drawn.map((d) => d.node),
    resize: layout,
  };
}
