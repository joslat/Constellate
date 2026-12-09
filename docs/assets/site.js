// getconstellate.dev: the one script every page loads. No dependency, no request to another site.
//
// Every page: the header (its band once you scroll, the Menu button on a phone, Pause), the dust on one canvas and a
// few soft discs that move at a tenth of the scroll or less.
// The home page also has the hero: six of Starchart's marks scattered round the title as in the film's first seconds,
// drawn in SVG; the links of the "Explore" menu sit on them. They lean toward the pointer; as you scroll down they
// gather into the logo, the lines turn from Relate's colours to the white path back to your words, and the hero is
// gone by 90% of the screen's height. Then: sections rising into view once, the video posters, the Copy button.
//
// Less motion (prefers-reduced-motion), or Pause: one still picture, nothing moves. The loop runs only while the hero
// is on screen and the tab is visible: about 60 frames a second during the entrance and while you scroll or point,
// about 30 at rest. The device pixel ratio is capped at 2.
(() => {
  'use strict';
  window.constellateSite = true;
  const doc = document.documentElement;
  const reduce = window.matchMedia('(prefers-reduced-motion: reduce)');
  const fine = window.matchMedia('(hover: hover) and (pointer: fine)');
  const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
  const lerp = (a, b, t) => a + (b - a) * t;
  const smooth = (a, b, v) => { const x = clamp((v - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); };
  const ease = (p) => (p < 0.5 ? 4 * p * p * p : 1 - Math.pow(-2 * p + 2, 3) / 2);
  const hex = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
  const mix = (a, b, t) => { const x = hex(a), y = hex(b); return `rgb(${x.map((v, i) => Math.round(lerp(v, y[i], t))).join(',')})`; };
  const $ = (s, r = document) => r.querySelector(s);
  const $$ = (s, r = document) => Array.from(r.querySelectorAll(s));
  let paused = false;
  const still = () => paused || reduce.matches;

  // ------------------------------------------------------------------------------------------ the header
  const menuBtn = $('.menu-btn');
  const setMenu = (open) => { doc.classList.toggle('menu-open', open); if (menuBtn) menuBtn.setAttribute('aria-expanded', String(open)); };
  if (menuBtn) {
    menuBtn.addEventListener('click', () => setMenu(!doc.classList.contains('menu-open')));
    document.addEventListener('keydown', (e) => { if (e.key === 'Escape' && doc.classList.contains('menu-open')) { setMenu(false); menuBtn.focus(); } });
    document.addEventListener('click', (e) => { if (doc.classList.contains('menu-open') && !e.target.closest('.top')) setMenu(false); });
    $$('.top nav a').forEach((a) => a.addEventListener('click', () => setMenu(false)));
  }
  const toggle = $('#sky-toggle');
  function showToggle() {
    if (!toggle) return;
    toggle.hidden = reduce.matches;
    toggle.setAttribute('aria-pressed', String(paused));
    const label = $('.label', toggle);
    if (label) label.textContent = paused ? 'Play' : 'Pause';
    // The icon says what a press does: a triangle while paused (press to play), two bars while it moves.
    const icon = $('svg path', toggle);
    if (icon) {
      icon.setAttribute('d', paused ? 'M3.2 1.8 L10.4 6 L3.2 10.2 Z' : 'M3.5 2v8M8.5 2v8');
      icon.setAttribute('fill', paused ? 'currentColor' : 'none');
      icon.setAttribute('stroke', paused ? 'none' : 'currentColor');
    }
    toggle.setAttribute('aria-label', paused ? 'Play the sky' : 'Pause the sky');
  }

  // ------------------------------------------------------------------------------------------ the dust
  const dust = $('#dust');
  const dctx = dust && dust.getContext ? dust.getContext('2d') : null;
  let W = 0, H = 0, dpr = 1, specks = [];
  const pointer = { x: 0, y: 0, tx: 0, ty: 0, px: -1e4, py: -1e4, on: false };
  function seedDust() {
    const n = W < 760 ? 60 : Math.round(clamp((W * H) / 13000, 120, 170));
    specks = Array.from({ length: n }, () => ({
      x: Math.random(), y: Math.random(), r: 0.4 + Math.random() * 0.7, a: 0.15 + Math.random() * 0.35,
      p: Math.random() * 6.28, w: 6.28 / (4000 + Math.random() * 5000),
    }));
  }
  function drawDust(t) {
    if (!dctx) return;
    dctx.clearRect(0, 0, W, H);
    dctx.fillStyle = '#d9e2f2';
    const ox = pointer.x * 2, oy = pointer.y * 2;
    for (const s of specks) {
      dctx.globalAlpha = s.a * (t === undefined ? 1 : 1 + 0.3 * Math.sin(t * s.w + s.p));
      dctx.beginPath(); dctx.arc(s.x * W + ox, s.y * H + oy, s.r, 0, 6.2832); dctx.fill();
    }
    dctx.globalAlpha = 1;
  }

  // ------------------------------------------------------------------------------------------ the discs
  const discs = $$('.discs i').map((el) => ({ el, f: parseFloat(el.dataset.f) || 0.05 }));
  function placeDiscs(y) { for (const d of discs) d.el.style.transform = still() ? '' : `translate3d(0, ${(-y * d.f).toFixed(1)}px, 0)`; }

  // ------------------------------------------------------------------------------------------ the hero
  const hero = $('.hero');
  const sky = $('#hero-sky');
  const svg = $('#marks');
  const H0 = hero && sky && svg ? makeHero() : null;

  function makeHero() {
    const text = $('.hero-text', hero);
    const names = ['session', 'proposal', 'rule', 'words', 'check', 'file'];
    const ORDER = ['session', 'rule', 'proposal', 'words', 'check', 'file'];
    // Where each sits, as shares of the hero, and its size in pixels: the film's frame at 2.5 seconds.
    const AT = { session: [0.15, 0.24, 104], proposal: [0.42, 0.09, 80], rule: [0.79, 0.19, 84], words: [0.89, 0.52, 68], check: [0.70, 0.82, 56], file: [0.27, 0.80, 56] };
    // The logo's points on its 512 grid, centred on the C, and each mark's size there.
    const LOGO = { check: [130, 123, 23], file: [-32, 137, 22], session: [-112, 5, 46], rule: [-32, -127, 36], words: [130, -113, 24] };
    const M = {};
    for (const n of names) {
      const g = $(`.mk-g[data-mark="${n}"]`, svg);
      M[n] = { g, halo: $('.halo', g), link: $(`.mark-menu a[data-mark="${n}"]`, hero), x: 0, y: 0, r: 0, sx: 0, sy: 0, ph: Math.random() * 6.28, per: 9000 + Math.random() * 5000, near: 0, lean: [0, 0] };
    }
    const lines = $$('#lines line', svg).map((el) => ({ el, a: el.dataset.a, b: el.dataset.b, base: el.getAttribute('stroke') }));
    const glowS = $('#glow-s', svg), glowW = $('#glow-w', svg), glint = $('#glint', svg);
    const bokeh = $$('.bokeh i', hero).map((el) => ({ el, d: parseFloat(el.dataset.d) || 6 }));
    const menu = $('.mark-menu', hero);
    let HW = 0, HH = 0, sc = 1, hot = '', hotFocus = false, glintAt = 0, glintLine = null, glintDur = 900, nextGlint = 2600;
    // The sky with its marks; below 760 px across or 521 px down, home.css shows the marks as a list instead.
    const wide = () => window.matchMedia('(min-width: 760px) and (min-height: 521px)').matches;

    function layout() {
      HW = hero.clientWidth; HH = hero.clientHeight;
      svg.setAttribute('viewBox', `0 0 ${HW} ${HH}`);
      svg.setAttribute('preserveAspectRatio', 'none');
      sc = HW < 1280 || HH < 820 ? 0.8 : 1;
      // The words' box, from layout (not from the entrance's moving transform).
      const box = { l: text.offsetLeft, t: text.offsetTop, r: text.offsetLeft + text.offsetWidth, b: text.offsetTop + text.offsetHeight };
      const cx0 = (box.l + box.r) / 2, cy0 = (box.t + box.b) / 2;
      const keep = (m) => {
        m.sx = clamp(m.sx, m.r + 14, HW - m.r - 14);
        m.sy = clamp(m.sy, 64 + m.r + 10, HH - m.r - 12);
      };
      // Away from the box: straight out from its nearest point, or sideways when the edge of the screen is in the way.
      const away = (m, by) => {
        const qx = clamp(m.sx, box.l, box.r), qy = clamp(m.sy, box.t, box.b);
        let dx = m.sx - qx, dy = m.sy - qy;
        if (!dx && !dy) { dx = m.sx - cx0; dy = m.sy - cy0; }
        const d = Math.hypot(dx, dy) || 1, x0 = m.sx, y0 = m.sy;
        m.sx += (dx / d) * by; m.sy += (dy / d) * by; keep(m);
        const moved = Math.hypot(m.sx - x0, m.sy - y0);
        if (moved < by * 0.6) { m.sx += Math.sign(m.sx - cx0 || 1) * (by - moved); keep(m); }
      };
      for (const n of names) {
        const m = M[n];
        m.sx = AT[n][0] * HW; m.sy = AT[n][1] * HH;
        if (HW < 1280) m.sx = HW / 2 + (m.sx - HW / 2) * 1.08;
        m.r = (AT[n][2] / 2) * sc;
        keep(m);
      }
      // The clear zone: no mark within 96 px of the words and no line within 40 px; nudge until it holds.
      for (let k = 0; k < 60; k++) {
        let moved = false;
        for (const n of names) {
          const m = M[n];
          const d = Math.hypot(Math.max(box.l - m.sx, 0, m.sx - box.r), Math.max(box.t - m.sy, 0, m.sy - box.b)) - m.r;
          if (d < 102) { away(m, Math.min(24, 103 - d)); moved = true; }
        }
        for (const ln of lines) {
          const A = M[ln.a], B = M[ln.b];
          const d = segBoxDist(A.sx, A.sy, B.sx, B.sy, box);
          if (d < 46) { away(A, Math.min(12, 47 - d)); away(B, Math.min(12, 47 - d)); moved = true; }
        }
        if (!moved) break;
      }
      // On a smaller or shorter screen that placement can push a label off the edge or two marks onto each other.
      // Then the marks are placed again with their labels counted and a clear zone that shrinks until all fits.
      const tight = wordsBox(box);
      if (wide() && faults(tight, 0, 0) > 0) {
        replace(tight);
        // Still a label cut or two marks on each other: smaller marks.
        if (faults(tight, 0, 0, false) > 0) { sc = 0.64; for (const n of names) M[n].r = (AT[n][2] / 2) * sc; replace(tight); }
      }
      // A line that still runs near the words: the words sit in a pool of the sky's blue (home.css), and the line
      // fades under it instead of crossing them.
      hero.classList.toggle('crowded', wide() && uniqueLines().some((ln) => segBoxDist(M[ln.a].sx, M[ln.a].sy, M[ln.b].sx, M[ln.b].sy, tight) < 14));
      for (const n of names) if (M[n].link) M[n].link.style.setProperty('--r', `${Math.round(M[n].r)}px`);
    }

    // The words' own extent across (not the block's full width), and the block's height down.
    function wordsBox(box) {
      const left = hero.getBoundingClientRect().left;
      let l = Infinity, r = -Infinity;
      for (const el of text.children) {
        const range = document.createRange(); range.selectNodeContents(el);
        const b = range.getBoundingClientRect();
        if (b.width) { l = Math.min(l, b.left - left); r = Math.max(r, b.right - left); }
      }
      return Number.isFinite(l) ? { l: l - 8, t: box.t, r: r + 8, b: box.b } : box;
    }
    // A mark and its link's label (with the word shown above it on hover): two boxes at (x, y), and the room both take.
    function foot(m, x, y) {
      const lbl = m.link && $('.lbl', m.link), w = lbl ? lbl.offsetWidth : 0, h = lbl ? lbl.offsetHeight : 0, side = m.link ? m.link.dataset.side : '';
      const mark = { l: x - m.r, r: x + m.r, t: y - m.r, b: y + m.r };
      const label = side === 'left' ? { l: x - m.r - 14 - w, r: x - m.r - 14, t: y - 26, b: y + h / 2 }
        : side === 'right' ? { l: x + m.r + 14, r: x + m.r + 14 + w, t: y - 26, b: y + h / 2 }
        : { l: x - w / 2, r: x + w / 2, t: y + m.r, b: y + m.r + 14 + h };
      return { l: Math.min(mark.l, label.l), r: Math.max(mark.r, label.r), t: Math.min(mark.t, label.t), b: Math.max(mark.b, label.b), parts: [mark, label] };
    }
    const rectGap = (a, b) => Math.hypot(Math.max(b.l - a.r, 0, a.l - b.r), Math.max(b.t - a.b, 0, a.t - b.b));
    const partsGap = (f, box) => Math.min(...f.parts.map((p) => rectGap(p, box)));
    const overlap = (a, b, g) => a.l < b.r + g && b.l < a.r + g && a.t < b.b + g && b.t < a.b + g;
    const partsOverlap = (fa, fb, g) => fa.parts.some((p) => fb.parts.some((q) => overlap(p, q, g)));
    const uniqueLines = () => lines.filter((ln) => ln.el.classList.contains('ln'));
    // What is wrong with the placement: a label off the screen, under the header or in the fade at the foot; a mark
    // or label on the words, or nearer than `clear`; two marks or labels on each other; a line across the words.
    function faults(box, clear, gap, withLines = true) {
      let n = 0;
      const F = names.map((k) => foot(M[k], M[k].sx, M[k].sy));
      for (const f of F) {
        if (f.l < 4 || f.r > HW - 4 || f.t < 64 || f.b > HH - 36) n++;
        if (partsGap(f, box) < Math.max(clear, 1)) n++;
      }
      for (let i = 0; i < F.length; i++) for (let j = i + 1; j < F.length; j++) if (partsOverlap(F[i], F[j], gap)) n++;
      if (withLines) for (const ln of uniqueLines()) if (segBoxDist(M[ln.a].sx, M[ln.a].sy, M[ln.b].sx, M[ln.b].sy, box) < Math.max(clear * 0.4, 12)) n++;
      return n;
    }
    function replace(box) {
      const B = { l: 12, r: HW - 12, t: 72, b: HH - 48 };
      const fits = (m, x, y) => { const f = foot(m, x, y); return f.l >= B.l - 0.5 && f.r <= B.r + 0.5 && f.t >= B.t - 0.5 && f.b <= B.b + 0.5; };
      const fit = (m) => {
        const f = foot(m, m.sx, m.sy);
        if (f.l < B.l) m.sx += B.l - f.l; else if (f.r > B.r) m.sx -= f.r - B.r;
        if (f.t < B.t) m.sy += B.t - f.t; else if (f.b > B.b) m.sy -= f.b - B.b;
      };
      // The shortest straight move, across or down, that takes the mark and its label `clear` away from the words.
      const push = (m, clear) => {
        const f = foot(m, m.sx, m.sy);
        const moves = [[box.l - clear - f.r, 0], [box.r + clear - f.l, 0], [0, box.t - clear - f.b], [0, box.b + clear - f.t]];
        let best = null, bestFit = false, bestD = Infinity;
        for (const [dx, dy] of moves) {
          const ok = fits(m, m.sx + dx, m.sy + dy), d = Math.abs(dx) + Math.abs(dy);
          if ((ok && !bestFit) || (ok === bestFit && d < bestD)) { best = [dx, dy]; bestFit = ok; bestD = d; }
        }
        m.sx += best[0]; m.sy += best[1]; fit(m);
      };
      // A line too near the words: move one end a step the way that takes the line furthest from them.
      const ease = (ln, clear) => {
        let pick = null, far = segBoxDist(M[ln.a].sx, M[ln.a].sy, M[ln.b].sx, M[ln.b].sy, box);
        for (const end of [ln.a, ln.b]) {
          const m = M[end];
          for (const [dx, dy] of [[0, -12], [0, 12], [-12, 0], [12, 0]]) {
            if (!fits(m, m.sx + dx, m.sy + dy) || partsGap(foot(m, m.sx + dx, m.sy + dy), box) < clear) continue;
            const o = ln.a === end ? M[ln.b] : M[ln.a];
            const d = segBoxDist(m.sx + dx, m.sy + dy, o.sx, o.sy, box);
            if (d > far + 0.5) { far = d; pick = [m, dx, dy]; }
          }
        }
        if (pick) { pick[0].sx += pick[1]; pick[0].sy += pick[2]; }
        return !!pick;
      };
      let best = null, least = Infinity;
      for (const clear of [96, 80, 64, 52, 40, 30, 22]) {
        for (const n of names) {
          const m = M[n];
          m.sx = AT[n][0] * HW; m.sy = AT[n][1] * HH;
          if (HW < 1280) m.sx = HW / 2 + (m.sx - HW / 2) * 1.08;
          fit(m);
        }
        for (let k = 0; k < 90; k++) {
          let moved = false;
          for (const n of names) if (partsGap(foot(M[n], M[n].sx, M[n].sy), box) < clear - 0.5) { push(M[n], clear); moved = true; }
          for (const ln of uniqueLines()) {
            if (segBoxDist(M[ln.a].sx, M[ln.a].sy, M[ln.b].sx, M[ln.b].sy, box) < clear * 0.45 && ease(ln, clear)) moved = true;
          }
          // Two marks or labels on each other: apart along the shorter way, half each.
          for (let i = 0; i < names.length; i++) for (let j = i + 1; j < names.length; j++) {
            const a = M[names[i]], b = M[names[j]], fa = foot(a, a.sx, a.sy), fb = foot(b, b.sx, b.sy);
            let p = null, q = null;
            for (const pa of fa.parts) for (const pb of fb.parts) if (!p && overlap(pa, pb, 14)) { p = pa; q = pb; }
            if (!p) continue;
            const ox = Math.min(p.r, q.r) - Math.max(p.l, q.l) + 14, oy = Math.min(p.b, q.b) - Math.max(p.t, q.t) + 14;
            const sx = Math.sign((q.l + q.r) - (p.l + p.r)) || 1, sy = Math.sign((q.t + q.b) - (p.t + p.b)) || 1;
            if (ox < oy) { a.sx -= sx * ox / 2; b.sx += sx * ox / 2; } else { a.sy -= sy * oy / 2; b.sy += sy * oy / 2; }
            fit(a); fit(b); moved = true;
          }
          if (!moved) break;
        }
        const n = faults(box, clear * 0.9, 6);
        if (n < least) { least = n; best = names.map((k) => [M[k].sx, M[k].sy]); }
        if (!n) break;
      }
      names.forEach((k, i) => { M[k].sx = best[i][0]; M[k].sy = best[i][1]; });
    }

    function segBoxDist(x1, y1, x2, y2, b) {
      let best = 1e9;
      for (let i = 0; i <= 24; i++) {
        const x = lerp(x1, x2, i / 24), y = lerp(y1, y2, i / 24);
        const dx = Math.max(b.l - x, 0, x - b.r), dy = Math.max(b.t - y, 0, y - b.b);
        best = Math.min(best, Math.hypot(dx, dy));
      }
      return best;
    }

    function frame(t) {
      const s = still() ? 0 : window.scrollY || 0;
      const vh = window.innerHeight;
      const g = wide() ? clamp(s / (0.8 * vh), 0, 1) : 0, eg = ease(g);
      // Gathered, the logo sits in the sky still in view above the film, smaller as the film rises.
      const vis = Math.max(0, HH - s);
      const S = clamp((vis - 64) * 0.72, 70, 300), k = S / 326, cy = 64 + Math.max(0, vis - 64) / 2;
      const P = {};
      for (const n of ORDER) {
        const m = M[n];
        let x = m.sx, y = m.sy;
        if (!still()) {
          x += Math.sin(t / m.per * 6.28 + m.ph) * 3 + pointer.x * 18;
          y += Math.cos(t / (m.per * 1.13) * 6.28 + m.ph) * 3 + pointer.y * 18;
          // A mark near the pointer leans toward it, a little.
          const dx = pointer.px - x, dy = pointer.py - y, d = Math.hypot(dx, dy);
          m.near = lerp(m.near, pointer.on && d < 140 ? 1 : 0, 0.12);
          if (d > 1) { x += (dx / d) * 6 * m.near; y += (dy / d) * 6 * m.near; }
        }
        let scale = sc * (1 + 0.06 * m.near);
        if (n === 'proposal') {
          const pg = ease(clamp(g / 0.7, 0, 1));
          x = lerp(x, P.rule ? P.rule[0] : M.rule.sx, pg); y = lerp(y, P.rule ? P.rule[1] : M.rule.sy, pg);
          m.g.style.opacity = g > 0 ? String(1 - pg) : '';
        } else if (g > 0) {
          const L = LOGO[n];
          x = lerp(x, HW / 2 + L[0] * k, eg); y = lerp(y, cy + L[1] * k, eg);
          scale = lerp(scale, (L[2] * k) / (AT[n][2] / 2), eg);
        }
        P[n] = [x, y];
        m.x = x; m.y = y;
        m.g.setAttribute('transform', `translate(${x.toFixed(1)} ${y.toFixed(1)}) scale(${scale.toFixed(3)})`);
        const h = hot === n ? (hotFocus ? 0.45 : 0.35) : 0.35 * m.near;
        m.halo.style.setProperty('--h', h.toFixed(3));
        if (m.link) { m.link.style.setProperty('--x', `${x.toFixed(1)}px`); m.link.style.setProperty('--y', `${y.toFixed(1)}px`); }
      }
      const white = smooth(0.55, 0.85, g);
      for (const ln of lines) {
        const A = P[ln.a], B = P[ln.b];
        ln.el.setAttribute('x1', A[0].toFixed(1)); ln.el.setAttribute('y1', A[1].toFixed(1));
        ln.el.setAttribute('x2', B[0].toFixed(1)); ln.el.setAttribute('y2', B[1].toFixed(1));
        ln.el.setAttribute('stroke', white ? mix(ln.base, '#f0efec', white) : ln.base);
        if (ln.a === 'proposal') ln.el.style.opacity = g > 0 ? String(1 - smooth(0, 0.7, g)) : '';
      }
      const glow = smooth(0.8, 1, g);
      glowS.setAttribute('cx', P.session[0]); glowS.setAttribute('cy', P.session[1]); glowS.setAttribute('r', (92 * k).toFixed(1)); glowS.setAttribute('opacity', (0.38 / 0.9 * glow).toFixed(3));
      glowW.setAttribute('cx', P.words[0]); glowW.setAttribute('cy', P.words[1]); glowW.setAttribute('r', (78 * k).toFixed(1)); glowW.setAttribute('opacity', (0.42 / 0.8 * glow).toFixed(3));
      // A glint runs along one line now and then, and along the pointed mark's line at once.
      if (!still() && !glintLine && t > nextGlint && g === 0) { glintLine = lines[1 + 2 * Math.floor(Math.random() * 5)]; glintAt = t; glintDur = 900; }
      if (glintLine) {
        const p = (t - glintAt) / glintDur;
        if (p >= 1) { glintLine = null; glint.style.opacity = '0'; nextGlint = t + 6000 + Math.random() * 3000; }
        else {
          const A = P[glintLine.a], B = P[glintLine.b], e = ease(p);
          glint.setAttribute('transform', `translate(${lerp(A[0], B[0], e).toFixed(1)} ${lerp(A[1], B[1], e).toFixed(1)})`);
          glint.style.opacity = String(Math.sin(p * Math.PI));
        }
      }
      // Scrolling: the hero's sky stays in place while the page moves over it, and is gone by 90% of the screen.
      if (!still() && wide()) {
        sky.style.transform = s > 0 && s < HH ? `translate3d(0, ${s.toFixed(1)}px, 0)` : '';
        sky.style.opacity = s > 0 ? String((1 - smooth(0.78 * vh, 0.9 * vh, s)).toFixed(3)) : '';
        text.style.opacity = s > 0 ? String((1 - smooth(0.1 * vh, 0.55 * vh, s)).toFixed(3)) : '';
        text.style.transform = s > 0 ? `translate3d(0, ${(s * 0.4).toFixed(1)}px, 0)` : '';
        menu.style.opacity = s > 0 ? String((1 - smooth(0.03 * vh, 0.3 * vh, s)).toFixed(3)) : '';
        menu.style.visibility = g > 0.45 ? 'hidden' : '';
      } else { sky.style.transform = sky.style.opacity = text.style.opacity = text.style.transform = menu.style.opacity = menu.style.visibility = ''; }
      for (const b of bokeh) b.el.style.transform = still() ? '' : `translate3d(${(pointer.x * b.d).toFixed(1)}px, ${(pointer.y * b.d).toFixed(1)}px, 0)`;
    }

    // Pointing at a mark, or focusing its link: its lines go white, a glint runs along one, the others dim.
    function setHot(n, focus) {
      hot = n; hotFocus = !!focus;
      svg.classList.toggle('dim', !!n);
      for (const k of names) M[k].g.classList.toggle('hot', k === n);
      for (const ln of lines) ln.el.classList.toggle('hot', !!n && (ln.a === n || ln.b === n));
      if (n && !still()) { glintLine = lines.find((ln) => ln.el.classList.contains('ln') && (ln.a === n || ln.b === n)) || null; glintAt = clock; glintDur = 600; }
      kick();
    }
    for (const n of names) {
      const a = M[n].link;
      if (!a) continue;
      a.addEventListener('pointerenter', () => setHot(n, false));
      a.addEventListener('pointerleave', () => { if (hot === n && !hotFocus) setHot('', false); });
      a.addEventListener('focus', () => setHot(n, true));
      a.addEventListener('blur', () => { if (hot === n) setHot('', false); });
    }
    return { layout, frame };
  }

  // ------------------------------------------------------------------------------------------ the loop
  let raf = 0, timer = 0, clock = 0, last = 0, lively = 0, heroInView = !!H0;
  const startedAt = performance.now();
  const entrance = () => !doc.classList.contains('seen') && performance.now() - startedAt < 2600;
  function tick(now) {
    raf = 0;
    clock += last ? Math.min(100, now - last) : 16; last = now;
    pointer.x = lerp(pointer.x, pointer.tx, 0.08); pointer.y = lerp(pointer.y, pointer.ty, 0.08);
    drawDust(clock);
    if (H0) H0.frame(clock);
    schedule();
  }
  function schedule() {
    if (raf || timer || still() || document.hidden || !H0 || !heroInView) return;
    // About 60 frames a second while something happens, about 30 at rest.
    if (entrance() || performance.now() - lively < 400) raf = window.requestAnimationFrame(tick);
    else timer = window.setTimeout(() => { timer = 0; raf = window.requestAnimationFrame(tick); }, 34);
  }
  function stop() { if (raf) window.cancelAnimationFrame(raf); if (timer) window.clearTimeout(timer); raf = timer = 0; last = 0; }
  // One frame, for a change that is not motion: a resize, a hover while still, a scroll while still.
  function kick() { if (raf || timer) return; window.requestAnimationFrame(() => { drawDust(); if (H0) H0.frame(clock); }); }
  function poke() { lively = performance.now(); if (!raf && timer) { window.clearTimeout(timer); timer = 0; } schedule(); }

  function resize() {
    W = window.innerWidth; H = window.innerHeight; dpr = Math.min(window.devicePixelRatio || 1, 2);
    if (dctx) { dust.width = Math.round(W * dpr); dust.height = Math.round(H * dpr); dctx.setTransform(dpr, 0, 0, dpr, 0, 0); seedDust(); }
    if (H0) H0.layout();
    drawDust(); if (H0) H0.frame(clock);
  }

  // ------------------------------------------------------------------------------------------ events
  window.addEventListener('pointermove', (e) => {
    if (!fine.matches || e.pointerType !== 'mouse') return;
    pointer.on = true; pointer.px = e.clientX; pointer.py = e.clientY;
    pointer.tx = clamp(e.clientX / Math.max(W, 1) * 2 - 1, -1, 1); pointer.ty = clamp(e.clientY / Math.max(H, 1) * 2 - 1, -1, 1);
    poke();
  }, { passive: true });
  document.addEventListener('pointerleave', () => { pointer.on = false; pointer.tx = pointer.ty = 0; poke(); });
  let resizeTimer = 0;
  window.addEventListener('resize', () => { window.clearTimeout(resizeTimer); resizeTimer = window.setTimeout(resize, 120); });
  let scrollRaf = 0;
  window.addEventListener('scroll', () => {
    const y = window.scrollY || 0;
    doc.classList.toggle('scrolled', y > 24);
    doc.classList.toggle('past-hero', !H0 || y > window.innerHeight * 0.6);
    if (!scrollRaf) scrollRaf = window.requestAnimationFrame(() => { scrollRaf = 0; placeDiscs(window.scrollY || 0); });
    if (H0) { if (raf || timer) poke(); else if (!still()) { poke(); kick(); } }
  }, { passive: true });
  document.addEventListener('visibilitychange', () => { if (document.hidden) stop(); else schedule(); });
  const onMotion = () => { showToggle(); if (still()) { stop(); resize(); } else schedule(); };
  if (reduce.addEventListener) reduce.addEventListener('change', onMotion); else if (reduce.addListener) reduce.addListener(onMotion);
  if (toggle) toggle.addEventListener('click', () => { paused = !paused; if (paused) stop(); resize(); placeDiscs(window.scrollY || 0); showToggle(); schedule(); });
  if (H0 && 'IntersectionObserver' in window) {
    new IntersectionObserver((entries) => { heroInView = entries.some((e) => e.isIntersecting); if (heroInView) schedule(); else stop(); }, { threshold: 0 }).observe(hero);
  }

  // ------------------------------------------------------------------------------------------ rising into view
  const rise = $$('.rise');
  for (const el of rise) {
    const sibs = Array.from(el.parentElement.children).filter((c) => c.classList.contains('rise'));
    const i = Math.min(sibs.indexOf(el), 4);
    if (i > 0) el.style.setProperty('--d', `${i * 70}ms`);
  }
  if (!doc.classList.contains('motion') || !('IntersectionObserver' in window)) rise.forEach((el) => el.classList.add('in'));
  else {
    const io = new IntersectionObserver((entries) => {
      for (const e of entries) if (e.isIntersecting) { e.target.classList.add('in'); io.unobserve(e.target); }
    }, { rootMargin: '0px 0px -10% 0px', threshold: 0.15 });
    rise.forEach((el) => io.observe(el));
  }

  // ------------------------------------------------------------------------------------------ the videos
  // Each .video's YouTube id is its data-youtube (an address works too). Empty: its poster stays, with a dashed ring.
  // With an id, the poster is a button that swaps in YouTube's player from youtube-nocookie.com, and only then.
  function youtubeId(v) {
    const text = (v || '').trim();
    if (/^[A-Za-z0-9_-]{11}$/.test(text)) return text;
    try {
      const u = new URL(text, window.location.href), host = u.hostname.replace(/^(www|m)\./, '');
      const id = host === 'youtu.be' ? u.pathname.slice(1).split('/')[0]
        : /^youtube(-nocookie)?\.com$/.test(host) ? u.searchParams.get('v') || (u.pathname.match(/^\/(?:embed|shorts|live)\/([^/?#]+)/) || [])[1] || '' : '';
      return /^[A-Za-z0-9_-]{11}$/.test(id) ? id : '';
    } catch (e) { return ''; }
  }
  // The poster is a link to YouTube in the page itself, so it works without this script; here it plays in place.
  // A click with Ctrl, Cmd, Shift or the middle button still opens YouTube, as a link does.
  for (const v of $$('.video[data-youtube]')) {
    const id = youtubeId(v.dataset.youtube), poster = $('.poster-btn', v), here = $('.play-here', v);
    if (!id || !poster) continue;
    const title = v.dataset.title || 'The video', length = v.dataset.length, start = parseInt(v.dataset.start || '0', 10) || 0;
    if ('disabled' in poster) poster.disabled = false;
    poster.setAttribute('aria-label', `Play ${title.toLowerCase()} here${length ? `, ${length}` : ''}; loads YouTube`);
    const play = () => {
      if (!poster.isConnected) return;
      const f = document.createElement('iframe');
      f.src = `https://www.youtube-nocookie.com/embed/${id}?autoplay=1&rel=0${start > 0 ? `&start=${start}` : ''}`;
      f.title = title;
      f.allow = 'autoplay; encrypted-media; picture-in-picture; fullscreen';
      f.allowFullscreen = true;
      f.referrerPolicy = 'strict-origin-when-cross-origin';
      poster.replaceWith(f);
      if (here) here.hidden = true;
      f.focus();
    };
    poster.addEventListener('click', (e) => {
      if (e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
      e.preventDefault();
      play();
    });
    if (here) {
      here.hidden = false;
      here.addEventListener('click', () => { play(); v.scrollIntoView({ block: 'nearest', behavior: reduce.matches ? 'auto' : 'smooth' }); });
    }
  }

  // ------------------------------------------------------------------------------------------ copy
  for (const b of $$('button.copy[data-copy]')) {
    b.addEventListener('click', async () => {
      const pre = document.getElementById(b.dataset.copy);
      const text = pre ? pre.textContent.trim() : '';
      try { await navigator.clipboard.writeText(text); b.textContent = 'Copied'; }
      catch (e) { const r = document.createRange(); r.selectNodeContents(pre); const sel = window.getSelection(); sel.removeAllRanges(); sel.addRange(r); b.textContent = 'Selected'; }
      window.setTimeout(() => { b.textContent = 'Copy'; }, 1600);
    });
  }

  doc.classList.toggle('scrolled', (window.scrollY || 0) > 24);
  doc.classList.toggle('past-hero', !H0 || (window.scrollY || 0) > window.innerHeight * 0.6);
  showToggle();
  resize();
  placeDiscs(window.scrollY || 0);
  schedule();
})();
