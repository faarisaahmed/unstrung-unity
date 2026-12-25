// The Reflection, "Bead, Again": Bead's own ball of thread, but wound from black mirror glass. Same lumps, same stray ends, same two plain eyes,
// everything warm turned cold: a silver rim for the red, pale burning eyes for the dark ones, a cyan thread with a splinter tied in its knot.
// 256 px = 1 unit, foot at 0,0, y down, the ball's middle at 0,-128. It never mirrors: like Bead, only the face slides across.
{
  const K = window.K20, { G, poly, ell } = K, B = 'boss/reflection', P = 256, R = 128, CY = -128;
  const CYAN = '#5fd8dc', PALE = '#d8f6ff', NIGHT = '#0b0818', SILV = ['#17142e', '#46507c', '#8fa6cc', '#d6e6f6', '#ffffff'], GLASS = ['#0d0a20', '#1b1a3c', '#34406e', '#6fa3c0', '#d8f6ff'];
  const lone = (n, b, p, d, ppu = P, g = 5) => { const [x0, y0, x1, y1] = b, w = x1 - x0, h = y1 - y0; sprite(n.includes('/') ? n : `${B}.${n}`, w, h, ppu, (p[0] - x0) / w, 1 - (p[1] - y0) / h, c => { c.translate(-x0, -y0); d(c); }, g); };

  // the windings turn when it rolls
  const wound = c => {   // exactly Bead's lumpy winding, cowlick and all, in black glass with cold ends
    c.save(); c.translate(-14, -R * .93); beadCurl(c, [CYAN, '#2f96a4', '#1f6a80']); c.restore();
    beadBall(c, R - 6, { cols: ['#14112c', '#1a1738', '#211f46', '#282a56', '#3c4a80', '#2a2f5c'], mixes: ['#0e0c22', '#6fa0c4'], slips: [CYAN, '#2f96a4', '#5fd8dc'], end: CYAN, dark: '#06040f', heart: NIGHT });
  };
  // the polish stays put: a window of light, a silver rim, planes of cut glass
  const polish = c => {
    const sh = blob(0, 0, R * .93, R * .9, 22, .02, 4); clipTo(c, sh, () => {
      const g = c.createRadialGradient(-44, -52, 20, -10, -12, R * 1.2); g.addColorStop(0, 'rgba(200,245,255,.3)'); g.addColorStop(.3, 'rgba(120,200,230,.05)'); g.addColorStop(.6, 'rgba(8,4,30,.2)'); g.addColorStop(.74, 'rgba(6,2,24,.36)'); g.addColorStop(.88, 'rgba(6,2,24,0)'); c.fillStyle = g; c.fillRect(-R, -R, R * 2, R * 2);
      fill(c, [[-128, 8], [-24, -128], [22, -128], [-112, 60]], PALE, .11); fill(c, [[-60, 118], [96, -92], [112, -70], [-36, 128]], PALE, .1);
      fill(c, spline([[-96, -40], [-70, -84], [-34, -106], [-28, -92], [-60, -66], [-80, -30]], true), '#ffffff', .82); fill(c, ell(-90, -12, 8, 11), '#ffffff', .8);
    });
  };
  const cracks = [[[[-118, -40], [-74, -22], [-52, 14], [-70, 52], [-58, 92]], [[-52, 14], [-14, 44]], [[-74, -22], [-62, -60]]], [[[118, -30], [84, -50], [70, -86]], [[84, -50], [56, -34]], [[100, 62], [62, 48], [34, 74], [40, 112]], [[62, 48], [70, 14]], [[-20, -118], [-8, -84], [22, -70]]]];
  const crack = n => c => { for (const p of cracks[n]) { ink(c, p, 24, { col: CYAN, a: .22, t0: .1, t1: .2 }); ink(c, p, 12, { col: '#0a0618', t0: .1, t1: .4 }); ink(c, p, 6.5, { col: '#e8fdff', t0: .1, t1: .5 }); } };
  // splinters of the mirror it came out of, that follow it about like a broken crown. Point up, tied with a turn of thread.
  const splinter = (c, L, W, k, tie, s) => {
    const q = poly([[-W * .2, 18], [-W * .5, -L * .34], [k * W, -L], [W * .5, -L * .5], [W * .26, 18]], s, .8, 26); G(c, q, SILV, { size: 15, seed: s, w: 0, base: .55, sh: .25 });
    clipTo(c, q, () => { fill(c, [[-W, 20], [-W * .5, -L * .34], [k * W, -L], [0, -L * .4], [0, 20]], '#ffffff', .4); fill(c, [[W * .1, 20], [W * .06, -L * .42], [k * W, -L], [W, -L * .4], [W, 20]], '#1d2a58', .55); fill(c, [[-W, -L * .2], [W, -L * .5], [W, -L * .36], [-W, -L * .08]], CYAN, .5); ink(c, [[0, 18], [0, -L * .4], [k * W, -L]], 3.5, { col: '#4a5c90', a: .8 }); });
    outline(c, q, 8, { seed: s }); if (tie) for (const y of [2, -10]) yarn(c, spline([[-W * .36, y], [0, y + 7], [W * .4, y - 2]]), 9, CYAN, { seed: y + 9 });
  };
  const pale = (c, mad) => {   // Bead's eye turned inside out; angry, the top is sliced away toward the middle
    const e = blob(0, 0, 25, 40, 12, .02, 2), brow = [[-60, -20], [60, -44], [60, -90], [-60, -90]]; c.save(); if (mad) { trace(c, [[-70, 80], [-70, -6], [70, -46], [70, 80]]); c.closePath(); c.clip(); }
    glow(c, 0, 0, 74, '#8ff0fa', .5); fill(c, e, '#e6fdff'); clipTo(c, e, () => { const g = c.createRadialGradient(0, 4, 8, 0, 4, 50); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(.55, 'rgba(200,250,255,.7)'); g.addColorStop(1, 'rgba(70,200,222,.95)'); c.fillStyle = g; c.fillRect(-50, -60, 100, 120); }); outline(c, e, 8, { seed: 2 }); c.restore();
    if (mad) ink(c, [[-50, -10], [0, -25], [52, -42]], 17, { t0: .5, t1: .3 });
  };
  const slit = c => { fill(c, blob(0, 0, 1, 1, 6), PALE, .02); };   // its eyes are as plain as Bead's: nothing in them
  const at = (n, x = 0, y = CY) => ({ n, at: [x, y] });
  K.cast(B, P, [
    ...[0, 1, 2, 3].map(i => ({ ...at('sp' + (i + 1)), b: [-50, -190, 50, 40], p: [0, 0], d: c => splinter(c, [150, 112, 172, 96][i], [48, 40, 44, 36][i], [.1, -.2, 0, .24][i], i != 1, i + 3) })),
    ...[1, 2, 3, 4].map(i => ({ n: 'x', use: `${B}.sp${i}`, at: [0, CY], r: 180 })),
    { ...at('aura.glow'), b: [-240, -240, 240, 240], p: [0, 0], d: c => K.halo(c, 0, 0, 236, '#6fe0ee', .5), m: 'pulse', a: .05, s: 3, g: 0 },
    { ...at('ball'), b: [-200, -214, 200, 200], p: [0, 0], d: wound },
    { ...at('shade'), b: [-148, -148, 148, 148], p: [0, 0], d: polish, g: 3 },
    { ...at('crack1.glow'), b: [-140, -140, 140, 140], p: [0, 0], d: crack(0), g: 0 },
    { ...at('crack2.glow'), b: [-140, -140, 140, 140], p: [0, 0], d: crack(1), g: 0 },
    { ...at('eye.glow', -34, CY), b: [-80, -80, 80, 80], p: [0, 0], d: c => pale(c, 0), g: 0 }, { n: 'x', use: B + '.eye.glow', at: [34, CY] },
    { ...at('slit', -34, CY), b: [-30, -44, 30, 44], p: [0, 0], d: slit, g: 0 }, { n: 'x', use: B + '.slit', at: [34, CY] },
  ]);
  lone('mad.glow', [-94, -94, 94, 94], [0, 0], c => pale(c, 1), P, 0);
  lone('lid.glow', [-60, -40, 60, 40], [0, 0], c => { ink(c, spline([[-42, -10], [0, 12], [42, -12]]), 18, { t0: .3, t1: .3 }); ink(c, spline([[-38, -11], [0, 9], [38, -13]]), 7, { col: '#9ff0f6', t0: .3, t1: .3 }); }, P, 0);

  // ================================================================= its thread
  sprite(B + '.thread', 256, 32, 300, .5, .5, c => yarn(c, spline([[-20, 16], [276, 16]]), 17, CYAN, { seed: 3 }), 4);
  sprite(B + '.smear', 256, 256, 100, .5, .5, c => { const r = Rng(8); for (let i = 0; i < 62; i++) { const v = Math.pow(r(), .55), y = 252 - v * 244, x1 = r.r(70, 256) * lerp(.5, 1, v), w = r.r(3, 11) * lerp(.5, 1.15, v); ink(c, spline([[-6, y], [x1 * .5, y + r.r(-3, 3)], [x1, y + r.r(-2, 2)]]), w, { col: ramp(['#ffffff', '#8ff0f6', '#2a7fa8'], r() * .9 + (1 - v) * .4), a: lerp(.25, .95, v), t0: 0, t1: .8, seed: i }); } }, 0);
  // the end of it: the same fat knot as Bead's, with a splinter of glass through it. Points right.
  lone('knot', [-80, -70, 130, 70], [0, 0], c => { c.save(); c.translate(26, 0); c.rotate(Math.PI / 2); splinter(c, 96, 40, 0, 0, 4); c.restore(); yarn(c, spline([[-22, -5], [-48, -26], [-58, 6], [-26, 22]]), 18, '#2f96a4', { seed: 5 }); yarn(c, spline([[-22, 24], [-22, -12], [8, -26], [22, -2], [8, 26], [-18, 24]]), 21, CYAN, { seed: 4 }); yarn(c, spline([[-20, -2], [0, 2], [20, 16]]), 19, '#8feaee', { seed: 7 }); }, 300);
  lone(`shot/reflection_shard`, [-130, -46, 130, 46], [30, 0], c => { for (const [y, L, w, col] of [[-12, -118, 9, '#2f96a4'], [0, -126, 12, CYAN], [13, -108, 9, '#8feaee']]) yarn(c, spline([[-10, y * .5], [-52, y], [-84, y * 1.6 + 5], [L, y * 1.7 - 4]]), w, col, { t1: .85, seed: L + 300 }); c.save(); c.translate(-6, 0); c.rotate(Math.PI / 2); splinter(c, 126, 54, 0, 1, 6); c.restore(); }, 200);
  // the frame of a hand mirror, closing round it when it is about to strike
  lone('oval', [-150, -186, 150, 186], [0, 0], c => { const q = ell(0, 0, 132, 168, 0, 40); ink(c, q, 20, { closed: true }); ink(c, q, 11, { col: PALE, closed: true }); for (let i = 0; i < 12; i++) { const a = i / 12 * 6.283; fill(c, blob(Math.cos(a) * 132, Math.sin(a) * 168, 8, 8, 10), i % 2 ? CYAN : '#ffffff'); } }, 200, 0);

  // ================================================================= the great mirror it lives in, whole and broken
  const glassOf = [0, -392, 206, 300];
  const mirror = broke => c => {
    const [x, y, w, h] = glassOf, inner = ell(x, y, w, h, 0, 40), outer = ell(x, y, w + 48, h + 50, 0, 40);
    for (const s of [-1, 1]) { yarn(c, spline([[s * 236, -300], [s * 262, -150], [s * 232, -40]]), 26, '#46507c', { seed: 3 + s }); G(c, ell(s * 226, -26, 54, 24), SILV, { w: 9, size: 16 }); G(c, ell(s * 250, -330, 24, 24), SILV, { w: 8, size: 10 }); }
    for (let i = -3; i <= 3; i++) { const a = i * .25; c.save(); c.translate(x + Math.sin(a) * (w + 34), y - Math.cos(a) * (h + 34)); c.rotate(a); splinter(c, 118 - Math.abs(i) * 18, 46, 0, 1, 5 + i); c.restore(); }
    G(c, outer, SILV, { w: 12, size: 24, base: .5 });
    for (let i = 0; i < 30; i++) { const a = i / 30 * 6.283, X = x + Math.cos(a) * (w + 25), Y = y + Math.sin(a) * (h + 26); G(c, ell(X, Y, 12, 12), i % 3 ? ['#14122c', '#2a2a55', '#46507c', '#8fa6cc', '#ffffff'] : ['#1d5a68', '#2f96a4', CYAN, '#c8fbfc', '#ffffff'], { w: 5, size: 6 }); }
    G(c, inner, GLASS, { w: 10, size: 34, ang: -1, base: .32 });
    clipTo(c, inner, () => {
      fill(c, [[x - w, y + 120], [x + 60, y - h], [x + 130, y - h], [x - w, y + 230]], PALE, .16); fill(c, [[x - 90, y + h], [x + w, y - 90], [x + w, y - 40], [x - 40, y + h]], PALE, .1); glow(c, x, y + h - 60, 190, CYAN, .3);
      if (!broke) return; const o = [x - 6, y + 150], r = Rng(3), rim = [];
      for (let i = 0; i < 15; i++) { const a = i / 15 * 6.283 + r.r(-.12, .12), d = (i % 2 ? 78 : 132) * r.r(.85, 1.2); rim.push([o[0] + Math.cos(a) * d, o[1] + Math.sin(a) * d * 1.05]); const far = [o[0] + Math.cos(a + r.r(-.1, .1)) * 460, o[1] + Math.sin(a + r.r(-.1, .1)) * 620], mid = [lerp(rim[i][0], far[0], .4) + r.r(-16, 16), lerp(rim[i][1], far[1], .4) + r.r(-16, 16)]; if (i % 2 == 0) { ink(c, [rim[i], mid, far], 9, { t0: 0, t1: .5 }); ink(c, [rim[i], mid, far].map(([X, Y]) => [X - 3, Y - 2]), 3.5, { col: PALE, a: .9, t0: 0, t1: .6 }); } }
      for (const k of [1.7, 2.6]) for (let i = 0; i < 15; i += 2) { const p = rim[i], q = rim[(i + 2) % 15], f = v => [o[0] + (v[0] - o[0]) * k, o[1] + (v[1] - o[1]) * k]; if ((i / 2 + (k > 2 ? 1 : 0)) % 3) ink(c, [f(p), f(q)], 4, { col: PALE, a: .7 }); }
      fill(c, rim, '#05030c'); ink(c, [...rim, rim[0]], 9, { closed: true }); ink(c, [...rim, rim[0]].map(([X, Y]) => [X, Y + 4]), 4.5, { col: PALE, closed: true });
    });
    if (broke) for (const [X, a, L, s] of [[-150, -1.3, 70, 3], [-60, 1.35, 90, 4], [70, -1.45, 64, 5], [160, 1.2, 80, 6]]) { c.save(); c.translate(X, -10); c.rotate(a); splinter(c, L, 34, 0, 0, s); c.restore(); }
  };
  lone('mirror', [-300, -900, 300, 10], [0, 0], mirror(0), 130, 7); lone('mirror2', [-300, -900, 300, 10], [0, 0], mirror(1), 130, 7);
  lone('sheen', [-220, -706, 220, -78], [0, 0], c => { const [x, y, w, h] = glassOf, q = ell(x, y, w - 4, h - 4, 0, 40); clipTo(c, q, () => { fill(c, q, '#1b2a55', .42); fill(c, [[x - w, y + 150], [x + 40, y - h], [x + 150, y - h], [x - w, y + 290]], '#ffffff', .22); fill(c, [[x - 60, y + h], [x + w, y - 60], [x + w, y - 20], [x - 20, y + h]], '#ffffff', .14); }); }, 130, 0);

  // a bar of the room as it is on the other side: the same bar, in glass. 0,0 = its upper left corner; 7 units long
  lone('bar', [-26, -20, 936, 62], [0, 0], c => { const q = poly([[-14, 2], [40, -4], [880, -4], [924, 4], [918, 34], [860, 42], [30, 42], [-10, 32]], 5, 1.4, 60); G(c, q, SILV, { size: 14, seed: 6, w: 0, base: .5, sh: .3 }); clipTo(c, q, () => { fill(c, [[-20, -6], [930, -6], [930, 6], [-20, 6]], '#ffffff', .75); for (let i = 0; i < 9; i++) { const x = 40 + i * 104; fill(c, [[x, 50], [x + 40, -10], [x + 62, -10], [x + 22, 50]], i % 2 ? PALE : CYAN, .32); ink(c, [[x + 70, 44], [x + 84, 16], [x + 78, -4]], 3.5, { col: '#4a5c90', a: .7 }); } }); outline(c, q, 9, { seed: 3 }); for (const x of [120, 450, 790]) for (const k of [0, 12, 24]) yarn(c, spline([[x + k, -8], [x + k + 4, 18], [x + k, 46]]), 11, CYAN, { seed: x + k }); }, 130, 5);

  // ================================================================= its head, for the hoop
  sprite('face/reflection', 300, 300, 200, .5, .5, c => {
    c.save(); trace(c, ell(150, 150, 140, 140)); c.closePath(); c.clip(); c.translate(150, 158); for (const [a, L, i] of [[-1.05, 100, 1], [-.62, 120, 2], [-.2, 104, 3], [.2, 124, 4], [.62, 106, 5], [1.05, 118, 6]]) { c.save(); c.rotate(a); c.translate(0, -88); splinter(c, L * .62, 42, 0, 1, i); c.restore(); }
    c.scale(.86, .86); wound(c); polish(c); crack(0)(c); for (const s of [-1, 1]) { c.save(); c.translate(-20 + s * 42, 4); c.save(); c.scale(s * 1.08, 1.08); pale(c, 1); c.restore(); c.translate(-5, 8); slit(c); c.restore(); } c.restore();
  });
}
