// getconstellate.dev, the home page: the sky behind it, and the two video slots.
//
// The sky is decoration drawn in Starchart's shapes (hexagons for sessions, diamonds for rules, dashed amber diamonds
// for proposals, rings for files, squares for checks, a white ring for your words), at different depths, joined by
// thin lines. Now and then a line lights in Relate's colour, a glint running along it: Relate builds the bridges.
// It shows no recorded data. It moves slowly, stops for prefers-reduced-motion, pauses when the tab is hidden or the
// visitor presses Pause, takes no pointer and no focus, and the page reads the same without it.
//
// The videos: each slot's YouTube address is the href of its "a.watch" link in index.html, empty until the video
// is published. Empty, the slot says "Coming at submission" (CSS alone does that). With an address, the link shows,
// and this script adds "Play it here", which loads YouTube's player from youtube-nocookie.com only when pressed.
(() => {
  'use strict';

  // ---------------------------------------------------------------------------------------------- the sky
  const canvas = document.getElementById('sky');
  const toggle = document.getElementById('sky-toggle');
  const ctx = canvas && canvas.getContext ? canvas.getContext('2d') : null;
  const reduce = window.matchMedia('(prefers-reduced-motion: reduce)');
  const scheme = window.matchMedia('(prefers-color-scheme: light)');

  const KINDS = [['session', 0.24], ['rule', 0.25], ['file', 0.19], ['check', 0.17], ['proposal', 0.09], ['words', 0.06]];
  const FRAME_MS = 33;          // about 30 frames a second is enough for a sky this slow
  const TRAVEL_MS = 1300;       // a glint crosses one bridge
  const FADE_MS = 2200;         // then the bridge fades
  const RING_MS = 900;          // the mark it reaches rings once
  const MAX_BRIDGES = 3;

  let W = 0, H = 0, dpr = 1, seededW = 0;
  let marks = [], dust = [], edges = [], bridges = [];
  let colours = {};
  let raf = 0, lastFrame = 0, lastTick = 0, nextBridgeAt = 0, paused = false, clock = 0;

  const rand = (a, b) => a + Math.random() * (b - a);
  const wrap = (v, l) => ((v % l) + l) % l;
  const ease = (p) => (p < 0.5 ? 2 * p * p : 1 - Math.pow(-2 * p + 2, 2) / 2);

  function pickKind() {
    let r = Math.random();
    for (const [kind, share] of KINDS) { if ((r -= share) < 0) return kind; }
    return 'rule';
  }

  function readColours() {
    const cs = getComputedStyle(document.documentElement);
    const v = (name) => cs.getPropertyValue(name).trim();
    colours = {
      ink: v('--sky-ink'), file: v('--sky-file'), words: v('--sky-words'), cc: v('--sky-cc'), amber: v('--sky-amber'),
      green: v('--sky-green'), relate: v('--sky-relate'), dust: v('--sky-dust'), line: v('--sky-line'),
      alpha: parseFloat(v('--sky-alpha')) || 1,
    };
  }

  function seed() {
    const area = W * H;
    const n = Math.round(Math.min(60, Math.max(14, area / 24000)));
    marks = [];
    for (let i = 0; i < n; i++) {
      const kind = pickKind();
      const r = Math.random();
      const z = r < 0.45 ? rand(0.34, 0.52) : r < 0.8 ? rand(0.58, 0.78) : rand(0.82, 1);   // far, middle, near
      const angle = rand(0, Math.PI * 2);
      const speed = rand(0.0012, 0.0028) * z;            // a share of the screen a second: a few pixels
      marks.push({ kind, z, x: Math.random(), y: Math.random(), vx: Math.cos(angle) * speed, vy: Math.sin(angle) * speed * 0.7,
        claude: kind === 'session' && Math.random() < 0.6, px: 0, py: 0, ringAt: -1e9 });
    }
    const dn = Math.round(Math.min(240, area / 5600));
    dust = [];
    for (let i = 0; i < dn; i++) {
      dust.push({ x: Math.random(), y: Math.random(), r: rand(0.35, 1.1), a: rand(0.18, 0.55), p: rand(0, Math.PI * 2), s: rand(0.25, 0.7), z: rand(0.1, 0.3) });
    }
    bridges = [];
    seededW = W;
  }

  function resize() {
    const w = window.innerWidth, h = window.innerHeight;
    dpr = Math.min(window.devicePixelRatio || 1, 2);
    W = w; H = h;
    canvas.width = Math.round(w * dpr);
    canvas.height = Math.round(h * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    if (!marks.length || Math.abs(w - seededW) / Math.max(seededW, 1) > 0.25) seed();
  }

  // Where a mark is on screen: it drifts, wraps at a margin, and nearer marks move more as the page scrolls.
  function place(scrollY) {
    const M = 40, LW = W + 2 * M, LH = H + 2 * M;
    for (const m of marks) {
      m.px = wrap(m.x * LW, LW) - M;
      m.py = wrap(m.y * LH - scrollY * m.z * 0.08, LH) - M;
    }
  }

  function findEdges() {
    edges = [];
    const scale = Math.min(1, Math.max(0.7, W / 1200));
    for (let i = 0; i < marks.length; i++) {
      for (let j = i + 1; j < marks.length; j++) {
        const a = marks[i], b = marks[j];
        if (Math.abs(a.z - b.z) > 0.2) continue;
        const z = (a.z + b.z) / 2;
        const max = 175 * (0.55 + 0.5 * z) * scale;
        const d = Math.hypot(a.px - b.px, a.py - b.py);
        if (d < max) edges.push({ i, j, d, max, z });
      }
    }
  }

  // ----- drawing

  // Points left and right, flat on top and below, as in the logo and the app.
  function hexagon(x, y, r) {
    ctx.beginPath();
    for (let k = 0; k < 6; k++) {
      const t = (Math.PI / 3) * k;
      const px = x + r * Math.cos(t), py = y + r * Math.sin(t);
      if (k === 0) ctx.moveTo(px, py); else ctx.lineTo(px, py);
    }
    ctx.closePath();
  }

  function diamond(x, y, r) {
    ctx.beginPath();
    ctx.moveTo(x, y - r); ctx.lineTo(x + r, y); ctx.lineTo(x, y + r); ctx.lineTo(x - r, y);
    ctx.closePath();
  }

  function roundedSquare(x, y, s, c) {
    const h = s / 2;
    ctx.beginPath();
    if (ctx.roundRect) ctx.roundRect(x - h, y - h, s, s, c);
    else ctx.rect(x - h, y - h, s, s);
  }

  function drawMark(m, now) {
    const size = 4.5 + 7.5 * m.z;
    const alpha = (0.17 + 0.45 * m.z) * colours.alpha;
    const x = m.px, y = m.py;
    ctx.lineWidth = 0.9 + 0.9 * m.z;
    ctx.setLineDash([]);
    ctx.globalAlpha = alpha;
    switch (m.kind) {
      case 'session': {
        const c = m.claude ? colours.cc : colours.ink;
        hexagon(x, y, size);
        ctx.fillStyle = c; ctx.globalAlpha = alpha * 0.16; ctx.fill();
        ctx.globalAlpha = alpha; ctx.strokeStyle = c; ctx.stroke();
        break;
      }
      case 'rule':
        diamond(x, y, size * 0.95);
        ctx.strokeStyle = colours.ink; ctx.stroke();
        ctx.beginPath(); ctx.arc(x, y, Math.max(0.9, size * 0.17), 0, Math.PI * 2); ctx.fillStyle = colours.ink; ctx.fill();
        break;
      case 'proposal':
        ctx.setLineDash([2.6, 2.2]);
        diamond(x, y, size * 0.95);
        ctx.strokeStyle = colours.amber; ctx.stroke();
        ctx.setLineDash([]);
        break;
      case 'file':
        ctx.beginPath(); ctx.arc(x, y, size * 0.52, 0, Math.PI * 2);
        ctx.strokeStyle = colours.file; ctx.stroke();
        break;
      case 'check':
        roundedSquare(x, y, size * 1.05, size * 0.22);
        ctx.strokeStyle = colours.green; ctx.stroke();
        if (m.z > 0.78) {
          const s = size * 0.3;
          ctx.beginPath(); ctx.moveTo(x - s, y + s * 0.05); ctx.lineTo(x - s * 0.25, y + s * 0.8); ctx.lineTo(x + s * 1.05, y - s * 0.75);
          ctx.stroke();
        }
        break;
      case 'words': {
        const g = ctx.createRadialGradient(x, y, 0, x, y, size * 2.6);
        g.addColorStop(0, colours.words); g.addColorStop(1, 'transparent');
        ctx.globalAlpha = alpha * 0.18; ctx.fillStyle = g;
        ctx.beginPath(); ctx.arc(x, y, size * 2.6, 0, Math.PI * 2); ctx.fill();
        ctx.globalAlpha = alpha;
        ctx.beginPath(); ctx.arc(x, y, size * 0.62, 0, Math.PI * 2); ctx.strokeStyle = colours.words; ctx.stroke();
        ctx.beginPath(); ctx.arc(x, y, Math.max(1, size * 0.2), 0, Math.PI * 2); ctx.fillStyle = colours.words; ctx.fill();
        break;
      }
    }
    // The mark a glint reached rings once, in Relate's colour.
    const since = now - m.ringAt;
    if (since >= 0 && since < RING_MS) {
      const p = since / RING_MS;
      ctx.globalAlpha = (1 - p) * 0.75 * colours.alpha;
      ctx.strokeStyle = colours.relate; ctx.lineWidth = 1.2;
      ctx.beginPath(); ctx.arc(x, y, size * (1.1 + p * 1.3), 0, Math.PI * 2); ctx.stroke();
    }
  }

  function drawBridge(b, now) {
    const a = marks[b.a], c = marks[b.b];
    if (!a || !c) return;
  if (Math.hypot(c.px - a.px, c.py - a.py) > 240) return;   // an end that wrapped round the screen: never a line across the page
    const t = now - b.start;
    const p = ease(Math.min(1, Math.max(0, t / TRAVEL_MS)));
    const fade = t <= TRAVEL_MS ? 1 : Math.max(0, 1 - (t - TRAVEL_MS) / FADE_MS);
    if (fade <= 0) return;
    const ex = a.px + (c.px - a.px) * p, ey = a.py + (c.py - a.py) * p;
    ctx.setLineDash([]);
    ctx.strokeStyle = colours.relate;
    ctx.lineCap = 'round';
    ctx.globalAlpha = 0.16 * fade * colours.alpha; ctx.lineWidth = 5;
    ctx.beginPath(); ctx.moveTo(a.px, a.py); ctx.lineTo(ex, ey); ctx.stroke();
    ctx.globalAlpha = 0.85 * fade * colours.alpha; ctx.lineWidth = 1.3;
    ctx.beginPath(); ctx.moveTo(a.px, a.py); ctx.lineTo(ex, ey); ctx.stroke();
    if (t < TRAVEL_MS) {
      ctx.fillStyle = colours.relate;
      ctx.globalAlpha = 0.3 * colours.alpha; ctx.beginPath(); ctx.arc(ex, ey, 6, 0, Math.PI * 2); ctx.fill();
      ctx.globalAlpha = 0.95 * colours.alpha; ctx.beginPath(); ctx.arc(ex, ey, 2, 0, Math.PI * 2); ctx.fill();
    }
  }

  function draw(now) {
    ctx.clearRect(0, 0, W, H);
    // Dust: the plain stars, far away.
    ctx.fillStyle = colours.dust;
    const sy = window.scrollY || 0;
    for (const s of dust) {
      const tw = paused || reduce.matches ? 1 : 0.62 + 0.38 * Math.sin(now / 1000 * s.s + s.p);
      ctx.globalAlpha = s.a * tw * colours.alpha;
      const y = wrap(s.y * H - (reduce.matches ? 0 : sy * s.z * 0.05), H);
      ctx.beginPath(); ctx.arc(s.x * W, y, s.r, 0, Math.PI * 2); ctx.fill();
    }
    // The thin lines between marks that are near each other at the same depth.
    ctx.strokeStyle = colours.line;
    ctx.setLineDash([]);
    for (const e of edges) {
      const a = marks[e.i], b = marks[e.j];
      ctx.globalAlpha = (1 - e.d / e.max) * 0.3 * e.z * colours.alpha;
      ctx.lineWidth = 0.5 + 0.5 * e.z;
      ctx.beginPath(); ctx.moveTo(a.px, a.py); ctx.lineTo(b.px, b.py); ctx.stroke();
    }
    for (const b of bridges) drawBridge(b, now);
    for (const m of marks) drawMark(m, now);
    ctx.globalAlpha = 1;
  }

  // ----- the bridges: one line lights, and sometimes the next one from where it arrived

  function startBridge(now, from) {
    if (!edges.length || bridges.length >= MAX_BRIDGES) return;
    let choices = edges.filter((e) => e.z > 0.5);
    if (from !== undefined) choices = edges.filter((e) => (e.i === from.at || e.j === from.at) && e.i !== from.prev && e.j !== from.prev);
    if (!choices.length) return;
    const e = choices[Math.floor(Math.random() * choices.length)];
    const forward = from !== undefined ? e.i === from.at : Math.random() < 0.5;
    const a = forward ? e.i : e.j, b = forward ? e.j : e.i;
    bridges.push({ a, b, start: now, hops: from !== undefined ? from.hops + 1 : 1, arrived: false });
  }

  function tick(now) {
    raf = window.requestAnimationFrame(tick);
    if (now - lastFrame < FRAME_MS) return;
    const dt = Math.min(0.1, (now - (lastTick || now)) / 1000);
    lastTick = now; lastFrame = now;
    clock += dt * 1000;
    for (const m of marks) { m.x = wrap(m.x + m.vx * dt, 1); m.y = wrap(m.y + m.vy * dt, 1); }
    place(window.scrollY || 0);
    findEdges();
    bridges = bridges.filter((b) => marks[b.a] && marks[b.b] && Math.hypot(marks[b.b].px - marks[b.a].px, marks[b.b].py - marks[b.a].py) <= 240);
    for (const b of bridges) {
      if (!b.arrived && clock - b.start >= TRAVEL_MS) {
        b.arrived = true;
        const target = marks[b.b];
        if (target) target.ringAt = clock;
        if (b.hops < 4 && Math.random() < 0.55) startBridge(clock, { at: b.b, prev: b.a, hops: b.hops });
      }
    }
    bridges = bridges.filter((b) => clock - b.start < TRAVEL_MS + FADE_MS);
    if (clock >= nextBridgeAt) { startBridge(clock); nextBridgeAt = clock + rand(1400, 2800); }
    draw(clock);
  }

  function start() {
    if (raf || paused || reduce.matches || document.hidden) return;
    lastTick = 0; lastFrame = 0;
    raf = window.requestAnimationFrame(tick);
  }

  function stop() {
    if (raf) window.cancelAnimationFrame(raf);
    raf = 0;
  }

  // One still frame: for reduced motion, and when paused. A few bridges stay lit so that the idea still reads.
  function still() {
    place(reduce.matches ? 0 : window.scrollY || 0);
    findEdges();
    if (reduce.matches) {
      const lit = edges.filter((e) => e.z > 0.5).slice(0, 4);
      bridges = lit.map((e) => ({ a: e.i, b: e.j, start: clock - TRAVEL_MS, hops: 1, arrived: true }));
    }
    draw(clock);
  }

  function showToggle() {
    if (!toggle) return;
    toggle.hidden = reduce.matches;
    toggle.setAttribute('aria-pressed', String(paused));
    toggle.querySelector('.label').textContent = paused ? 'Play the sky' : 'Pause the sky';
  }

  if (ctx) {
    readColours();
    resize();
    if (reduce.matches) still(); else start();
    showToggle();

    let resizeTimer = 0;
    window.addEventListener('resize', () => {
      window.clearTimeout(resizeTimer);
      resizeTimer = window.setTimeout(() => { resize(); if (!raf) still(); }, 150);
    });
    document.addEventListener('visibilitychange', () => { if (document.hidden) stop(); else start(); });
    const onScheme = () => { readColours(); if (!raf) still(); };
    const onMotion = () => { showToggle(); if (reduce.matches) { stop(); still(); } else { bridges = []; start(); } };
    if (scheme.addEventListener) { scheme.addEventListener('change', onScheme); reduce.addEventListener('change', onMotion); }
    else if (scheme.addListener) { scheme.addListener(onScheme); reduce.addListener(onMotion); }
    if (toggle) {
      toggle.addEventListener('click', () => {
        paused = !paused;
        if (paused) { stop(); still(); } else start();
        showToggle();
      });
    }
  }

  // ---------------------------------------------------------------------------------------------- the videos
  function youtubeId(address) {
    try {
      const url = new URL(address, window.location.href);
      const host = url.hostname.replace(/^(www|m)\./, '');
      let id = '';
      if (host === 'youtu.be') id = url.pathname.slice(1).split('/')[0];
      else if (host === 'youtube.com' || host === 'youtube-nocookie.com') {
        id = url.searchParams.get('v') || (url.pathname.match(/^\/(?:embed|shorts|live)\/([^/?#]+)/) || [])[1] || '';
      }
      return /^[A-Za-z0-9_-]{11}$/.test(id) ? id : '';
    } catch (error) {
      return '';
    }
  }

  for (const link of document.querySelectorAll('a.watch')) {
    const box = link.closest('.video');
    if (!box) continue;
    const address = (link.getAttribute('href') || '').trim();
    if (!address) { box.setAttribute('data-state', 'soon'); continue; }
    box.setAttribute('data-state', 'ready');
    link.target = '_blank';
    link.rel = 'noopener';
    const id = youtubeId(address);
    const screen = box.querySelector('.screen');
    if (!id || !screen) continue;
    const title = (box.querySelector('h3') || {}).textContent || 'The video';
    const play = document.createElement('button');
    play.type = 'button';
    play.className = 'play';
    play.textContent = 'Play it here';
    play.setAttribute('aria-label', `Play ${title} here. This loads YouTube's player.`);
    play.addEventListener('click', () => {
      const frame = document.createElement('iframe');
      frame.src = `https://www.youtube-nocookie.com/embed/${id}?autoplay=1&rel=0`;
      frame.title = title;
      frame.allow = 'autoplay; encrypted-media; picture-in-picture; fullscreen';
    
      frame.referrerPolicy = 'strict-origin-when-cross-origin';
      screen.replaceChildren(frame);
      frame.focus();
    });
    screen.append(play);
    const note = document.createElement('p');
    note.className = 'small';
    note.textContent = "Play it here loads YouTube's player, from youtube-nocookie.com, only when you press it.";
    link.closest('p').after(note);
  }
})();
