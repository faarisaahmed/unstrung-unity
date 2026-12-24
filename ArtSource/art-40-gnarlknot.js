// Gnarlknot, the Tangled Warden: lost knitting that got up. A tall stooped keeper on string legs, a half-finished shawl still on its needles
// standing up behind it like a fan, a long sacking mask, one thin arm for the needle and one great one that drags its knot along the floor. Faces left.
{
  const K = window.K20, { S, G, ell, poly } = K, B = 'boss/gnarlknot', P = 180, RED = '#d8263a';
  const DEEP = '#2c2150', NIGHT = '#3c2e6c', VIO = '#5f4c9c', PALE = '#9382cc', MOTH = '#c9bdf0';
  const u = (x, y) => [x * P, -y * P], U = (...q) => q.map(([x, y]) => u(x, y)), C = (...q) => spline(U(...q));
  // a strand of the old wool; a hem of loose ends
  const str = (c, q, w, col, o = {}) => cord(c, spline(q), w, col, { light: [-.5, -.86], fuzz: .5, warm: '#e6dcff', gloss: .55, ...o });
  const ends = (c, q, o = {}) => { const r = Rng(o.seed || 1); q.forEach(([x, y, L, dx = 0], i) => str(c, [[x, y], [x + dx * .25 + r.r(-5, 5), y + L * .4], [x + dx * .6 + r.r(-9, 9), y + L * .75], [x + dx, y + L]], o.w || r.r(13, 20), o.col || r.p([VIO, NIGHT, NIGHT, PALE]), { t1: .55, seed: i + 1 })); };
  // rows of knit: little v's following a direction
  const knit = (c, sh, a, gap, col, al = .5) => clipTo(c, sh, () => { const b = K.box(sh), R = Math.hypot(b.w, b.h) + 10, ca = Math.cos(a), sa = Math.sin(a), at = (X, Y) => [b.x + X * ca - Y * sa, b.y + X * sa + Y * ca]; for (let Y = -R; Y < R; Y += gap) for (let X = -R; X < R; X += gap * .95) { const k = .5 + .5 * n2(X / 60 + 9, Y / 60); if (k < .34) continue; ink(c, [at(X - gap * .36, Y - gap * .3), at(X, Y + gap * .22)], gap * .3, { col, a: al * k, t0: .4, t1: .2 }); ink(c, [at(X + gap * .36, Y - gap * .3), at(X, Y + gap * .22)], gap * .3, { col, a: al * k * .75, t0: .4, t1: .2 }); } });
  const parts = [];
  const part = (n, b, p, d, o = {}) => { const [x0, y0] = u(b[0], b[3]), [x1, y1] = u(b[2], b[1]); parts.push({ n, b: [x0, y0, x1, y1], p: u(...p), d, ...o }); };

  // ---- behind: the loose ends that trail from the hump to the floor
  part('train', [.2, -.05, 3.3, 4.5], [.75, 4.1], c => {
    ends(c, U([.75, 4.1]).concat().map(([x, y]) => [x, y, 1, 0]).slice(1));
    const L = [[[.6, 4.2], [1.5, 3.9], [2.1, 2.7], [2.2, 1.5], [2.75, .5], [3.15, .28]], [[.6, 4.0], [1.35, 3.5], [1.75, 2.3], [1.65, 1.1], [2.0, .3]], [[.7, 4.25], [1.9, 3.95], [2.55, 2.9], [2.6, 2.1], [2.95, 1.55]], [[.5, 3.9], [1.0, 3.1], [1.25, 1.9], [1.1, .8], [1.3, .15]], [[.6, 3.8], [1.2, 3.0], [1.5, 2.0], [1.45, 1.5]]];
    L.forEach((q, i) => str(c, U(...q), [30, 26, 22, 24, 17][i], [NIGHT, DEEP, VIO, DEEP, '#7c4a86'][i], { t1: .5, seed: i + 2 }));
  });
  // ---- the unfinished shawl, still on its needles
  part('crown', [-1.75, 3.6, 3.6, 7.35], [.45, 4.1], c => {
    const O = [.45, 4.1], N = [[-1.25, 6.35, K.WOOD, 1], [-.25, 7.1, K.STEEL, 0], [1.0, 7.0, K.BRASS, 1], [2.1, 6.3, K.STEEL, 0], [2.95, 5.2, K.WOOD, 1]], at = (i, k) => [lerp(O[0], N[i][0], k), lerp(O[1], N[i][1], k)];
    // the cloth between, each panel sagging from needle to needle, dropped stitches near the edge
    for (let i = 0; i < 4; i++) { const a = at(i, .82 - i * .03), b = at(i + 1, .8 - i * .035), m = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2], q = k => [lerp(O[0], m[0], k), lerp(O[1], m[1], k)], sh = spline(U(O, at(i, .4), a, [lerp(a[0], q(.72)[0], .6), lerp(a[1], q(.72)[1], .6)], q(.7), [lerp(b[0], q(.72)[0], .6), lerp(b[1], q(.72)[1], .6)], b, at(i + 1, .4)), true);
      const ang = Math.atan2(-(m[1] - O[1]), m[0] - O[0]) + Math.PI / 2; G(c, sh, [['#1d1540', '#33265f', '#51408a', '#7663b4'], ['#1f1645', '#3a2c6c', '#5e4b9a', '#8c7ac8'], ['#1b133c', '#302458', '#4b3b80', '#6b59a6'], ['#180f34', '#291e4c', '#41316f', '#5c4a92']][i], { w: 9, size: 26, seed: i + 3, base: .62, sh: .35 }); knit(c, sh, ang, 25, i === 1 ? MOTH : PALE, .42);
      clipTo(c, sh, () => { const r = Rng(i * 7 + 2); for (let k = 0; k < 3; k++) { const h = q(r.r(.34, .6)), [x, y] = u(h[0] + r.r(-.2, .2), h[1]); const e = ell(x, y, r.r(8, 13), r.r(20, 34), ang); fill(c, e, '#0e0822'); outline(c, e, 4); } });
      // hem: the row that never got cast off
      const hem = spline(U(a, [lerp(a[0], q(.7)[0], .55), lerp(a[1], q(.7)[1], .62)], q(.69), [lerp(b[0], q(.7)[0], .55), lerp(b[1], q(.7)[1], .62)], b)); cord(c, hem, 17, i === 2 ? RED : PALE, { light: [-.4, -.9], seed: i, fuzz: .6, warm: '#fff' }); const r = Rng(i + 20); for (const k of [.3, .52, .74]) { const p = hem[Math.floor(k * hem.length)]; if (r() < .7) str(c, [p, [p[0] + r.r(-8, 8), p[1] + 30], [p[0] + r.r(-20, 20), p[1] + r.r(50, 95)]], 9, i === 2 ? RED : VIO, { t1: .7, seed: k * 9 }); } }
    N.forEach(([x, y, col, knob], i) => { const [ax, ay] = u(...O), [bx, by] = u(x, y), a = Math.atan2(by - ay, bx - ax), L = Math.hypot(bx - ax, by - ay); c.save(); c.translate(ax, ay); c.rotate(a); G(c, [[40, -11], [L - (knob ? 14 : 80), -10], ...(knob ? [] : [[L, 0]]), [L - (knob ? 14 : 80), 10], [40, 11]], col, { w: 7, tone: (X, Y) => .8 - (Y + 6) / 26, ang: 0, size: 14, sh: 0, seed: i }); K.hi(c, [[L * .3, -4], [L * .8, -4]], 3.4); if (knob) { G(c, ell(L, 0, 27, 27), K.REDS, { round: 1, w: 7, seed: 3 }); K.hi(c, [[L - 4, -13], [L + 10, -12]], 5); } c.restore(); for (const k of [.36, .5, .64, .76]) { const [X, Y] = u(...at(i, k)); str(c, [[X - Math.sin(a) * -17, Y + Math.cos(a) * -17], [X + Math.cos(a) * 6, Y + Math.sin(a) * 6], [X - Math.sin(a) * 17, Y + Math.cos(a) * 17]], 12, i % 2 ? PALE : VIO, { seed: i + k, fuzz: 0 }); } });
  });
  // ---- the thin arm, for the needle
  const limb = (c, a, b, w0, w1, col, o = {}) => { const [ax, ay] = u(...a), [bx, by] = u(...b), L = Math.hypot(bx - ax, by - ay), an = Math.atan2(by - ay, bx - ax), nx = -Math.sin(an), ny = Math.cos(an), at = (k, s) => [lerp(ax, bx, k) + nx * s, lerp(ay, by, k) + ny * s], W = k => lerp(w0, w1, k) * (1 + (o.mus ?? .22) * Math.sin(Math.PI * clamp(k * 1.25))), l = [], r = []; for (let i = 0; i <= 8; i++) { l.push(at(i / 8, W(i / 8))); r.push(at(i / 8, -W(i / 8))); } const e0 = w0 * .72 / L, e1 = w1 * .72 / L, sh = spline([at(-e0, 0), at(-e0 * .6, w0 * .8), ...l.slice(1, -1), at(1 + e1 * .6, w1 * .8), at(1 + e1, 0), at(1 + e1 * .6, -w1 * .8), ...r.slice(1, -1).reverse(), at(-e0 * .6, -w0 * .8)], true); fill(c, sh, '#120a26'); clipTo(c, sh, () => { const n = Math.round(L / (o.wr || 19)); for (let i = -3; i <= n + 3; i++) { const k = i / n, q = W(clamp(k)) * 1.2; cord(c, spline([at(k - .05, -q), at(k + .035, 0), at(k + .02, q)]), (o.wr || 19) * 1.12, mix2(col, i, o.seed || 1), { light: [-.5, -.86], fuzz: 0, seed: i + 3, edge: .5, warm: '#e6dcff', gloss: .25 }); }
      const g = c.createLinearGradient(...at(.5, -w0 * 1.3), ...at(.5, w0 * 1.3)); const lf = -Math.sin(an) * -.5 + Math.cos(an) * -.86 > 0; g.addColorStop(lf ? 1 : 0, 'rgba(12,5,34,.72)'); g.addColorStop(.52, 'rgba(12,5,34,.12)'); g.addColorStop(lf ? 0 : 1, 'rgba(230,215,255,.16)'); c.fillStyle = g; c.fillRect(-2000, -2000, 4000, 4000); }); outline(c, sh, 9, { seed: 2 }); };
  const mix2 = (col, i, s) => { const v = mix(col, hs2(i * 1.7 + s) < .5 ? '#1c1238' : '#c3b3ee', hs2(i + s * 3) * .26); return '#' + v.map(n => Math.round(n).toString(16).padStart(2, '0')).join(''); };
  part('armf1', [-1.8, 2.5, -.3, 4.35], [-.6, 3.95], c => limb(c, [-.6, 3.95], [-1.4, 3.0], 31, 21, NIGHT, { seed: 3 }));
  part('armf2', [-2.5, 2.6, -1.1, 3.6], [-1.4, 3.0], c => { limb(c, [-1.4, 3.0], [-2.2, 3.28], 21, 15, NIGHT, { seed: 4, wr: 16 }); });
  // ---- legs: string wound on string, a spool for a heel
  const foot = (c, x, y, k) => { const [X, Y] = u(x, y); c.save(); c.translate(X, Y); c.scale(k, k); const s = S([[-74, 0], [-66, -22], [-30, -44], [4, -58], [30, -40], [38, -4], [20, 2]]); fill(c, s, '#120a26'); clipTo(c, s, () => { for (let i = 0; i < 7; i++) cord(c, spline([[-90 + i * 21, 10], [-70 + i * 21, -28], [-34 + i * 17, -70]]), 23, i === 2 ? '#7c4a86' : i % 2 ? VIO : NIGHT, { fuzz: 0, seed: i }); }); outline(c, s, 9, { seed: 4 }); c.restore(); };
  part('thighf', [-1.0, .85, .4, 2.65], [.02, 2.2], c => limb(c, [.02, 2.2], [-.62, 1.22], 33, 20, DEEP, { seed: 5 }), { m: 'leg', a: 6, ph: 1.6 });
  part('shinf', [-1.05, -.05, -.2, 1.45], [-.62, 1.22], c => { limb(c, [-.62, 1.22], [-.5, .16], 21, 14, DEEP, { seed: 6 }); foot(c, -.5, 0, .92); }, { m: 'leg', a: 6, ph: 1.2 });
  part('thigh', [-.4, .8, .9, 2.7], [.4, 2.2], c => limb(c, [.4, 2.2], [-.02, 1.18], 40, 24, NIGHT, { seed: 7 }), { m: 'leg', a: 6, ph: 4.7 });
  part('shin', [-.45, -.05, 1.0, 1.42], [-.02, 1.18], c => { limb(c, [-.02, 1.18], [.45, .16], 25, 17, NIGHT, { seed: 8 }); foot(c, .45, 0, 1.05); }, { m: 'leg', a: 6, ph: 4.3 });
  // ---- the trunk: a waist of cord opening into a cage of ribs, and the hump over it
  part('torso', [-1.25, 1.0, 1.35, 4.75], [.22, 2.2], c => {
    const sh = S(U([-.12, 2.0], [-.2, 2.45], [-.62, 2.95], [-.98, 3.5], [-1.02, 4.05], [-.6, 4.45], [.1, 4.62], [.78, 4.4], [1.1, 3.85], [.98, 3.2], [.66, 2.65], [.6, 2.05], [.25, 1.86])); fill(c, sh, '#0d0720');
    clipTo(c, sh, () => { const [gx, gy] = u(-.2, 3.5); glow(c, gx, gy, 240, '#4a2a6c', .8);
      const rib = (y, x0, x1, sag, w, col, i) => str(c, U([x0 - .15, y + .16], [lerp(x0, x1, .25), y - sag * .7], [lerp(x0, x1, .55), y - sag], [lerp(x0, x1, .85), y + .05], [x1 + .2, y + .34]), w, col, { seed: i });
      for (let i = 0; i < 9; i++) { const y = 2.0 + i * .115; rib(y, -.5, .75, .1, 25, i % 3 === 1 ? VIO : NIGHT, i); }
      for (const [i, y] of [3.02, 3.3, 3.58, 3.86].entries()) { rib(y, -1.1, 1.05, .3, 34, [VIO, NIGHT, VIO, NIGHT][i], i + 20); rib(y + .1, -1.1, 1.05, .3, 20, [PALE, VIO, PALE, VIO][i], i + 30); }
      for (let i = 0; i < 5; i++) str(c, U([.34 + i * .13, 4.6], [.52 + i * .13, 3.7], [.42 + i * .1, 2.9], [.2 + i * .07, 2.2]), 27, [VIO, NIGHT, DEEP, NIGHT, DEEP][i], { seed: i + 40 });
      const g = c.createLinearGradient(...u(-1, 4.4), ...u(1.1, 2.2)); g.addColorStop(0, 'rgba(220,205,255,.2)'); g.addColorStop(.4, 'rgba(20,8,50,0)'); g.addColorStop(1, 'rgba(10,3,32,.75)'); c.fillStyle = g; c.fillRect(-900, -1200, 1800, 1200); }); outline(c, sh, 11, { seed: 3 });
    ends(c, U([-.05, 2.08], [.12, 2.0], [.3, 1.98], [.48, 2.03], [.6, 2.1]).map(([x, y], i) => [x, y, [120, 74, 150, 96, 130][i], [-26, -8, 10, 18, 34][i]]), { seed: 5 });
  });
  // what it was guarding: a scrap of Bead's own red, still beating behind the ribs
  part('heartglow', [-1.35, 2.35, 1.05, 4.75], [-.18, 3.45], c => { const [x, y] = u(-.18, 3.45); glow(c, x, y, 200, '#ff4a3a', .75); });
  part('heart', [-.7, 2.95, .35, 3.95], [-.18, 3.45], c => { const [x, y] = u(-.18, 3.45); K.ball(c, x, y, 62, '#e8303f', { seed: 5, w: 19 }); for (const [dy, k] of [[-34, 0], [22, 1]]) str(c, [[x - 88, y + dy - 14], [x - 20, y + dy + 16], [x + 60, y + dy + 10], [x + 92, y + dy - 12]], 17, k ? VIO : NIGHT, { seed: k }); }, { m: 'pulse', a: .1, s: 7 });
  // ---- shoulders: a shawl worn thin, its fringe hanging clear of the ribs
  part('mantle', [-1.5, 2.55, 1.75, 4.95], [.1, 4.3], c => {
    ends(c, U([-1.02, 3.85], [-.72, 3.62], [-.3, 3.55], [.62, 3.5], [.95, 3.5], [1.2, 3.62], [1.36, 3.8]).map(([x, y], i) => [x, y, [120, 92, 60, 84, 146, 110, 130][i], [-26, -14, -6, 10, 22, 34, 44][i]]), { seed: 9 });
    const sh = S(U([-1.3, 3.78], [-1.22, 4.18], [-.86, 4.5], [-.3, 4.72], [.3, 4.82], [.95, 4.62], [1.4, 4.2], [1.52, 3.7], [1.3, 3.55], [1.12, 3.74], [.92, 3.38], [.66, 3.72], [.4, 3.5], [.1, 3.84], [-.2, 3.56], [-.42, 3.82], [-.7, 3.54], [-.88, 3.84], [-1.1, 3.6]), 3);
    G(c, sh, ['#1e1544', '#3d2f72', '#6754a4', '#9a88d6', '#d3c8f6'], { w: 11, size: 28, seed: 4, sh: .55, tone: (x, y) => .74 - (x / P + .9) * .2 - (4.7 + y / P) * .28 }); knit(c, sh, .12, 27, '#e6dcff', .34);
    K.hi(c, U([-1.12, 4.2], [-.8, 4.42], [-.25, 4.62], [.25, 4.7]), 8, '#efe8ff', .8); str(c, U([-1.1, 3.98], [-.5, 4.12], [.2, 4.2], [.9, 4.06], [1.4, 3.86]), 15, RED, { seed: 3 });
  });
  // ---- the head: a hood running back to a long tail, and the mask
  part('hood', [-2.15, 2.75, .75, 5.35], [-.75, 4.25], c => {
    const sh = S(U([-1.95, 3.55], [-2.05, 4.2], [-1.8, 4.82], [-1.25, 5.12], [-.6, 5.05], [-.1, 4.72], [.2, 4.2], [.32, 3.6], [.56, 3.22], [.2, 3.36], [-.12, 3.72], [-.5, 3.9], [-.95, 3.72], [-1.3, 3.2], [-1.7, 3.1]));
    G(c, sh, ['#160e34', '#2c2156', '#4c3c86', '#7a68ba', '#b3a4e6'], { w: 11, size: 24, seed: 8, sh: .5, tone: (x, y) => .8 - (x / P + 1.8) * .3 - (5 + y / P) * .16 }); knit(c, sh, -.5, 23, '#d9cdfb', .3); K.hi(c, U([-1.98, 4.2], [-1.74, 4.7], [-1.24, 4.99], [-.7, 4.95]), 8, '#efe8ff', .85); str(c, U([.4, 3.4], [.62, 3.1], [.52, 2.86]), 13, PALE, { t1: .5 });
    const in_ = S(U([-1.9, 3.6], [-1.96, 4.15], [-1.74, 4.62], [-1.3, 4.78], [-.98, 4.5], [-.95, 3.95], [-1.2, 3.35], [-1.6, 3.15])); fill(c, in_, '#0b0518'); outline(c, in_, 7);
  });
  part('maw', [-1.85, 2.6, -1.1, 3.55], [-1.5, 3.4], c => { const s = S(U([-1.74, 3.42], [-1.5, 3.5], [-1.24, 3.4], [-1.3, 2.98], [-1.5, 2.72], [-1.7, 2.98])); G(c, s, ['#0a0616', '#1c0a24', '#3c0c2c', '#5c1534'], { w: 9, seed: 3, base: .4 }); for (const [i, x] of [-1.66, -1.55, -1.43, -1.32].entries()) str(c, U([x, 3.46], [x + (i % 2 ? .03 : -.03), 3.2], [x * .7 - .45, 2.9]), 8, RED, { seed: i, fuzz: 0 }); });
  part('mask', [-2.1, 3.0, -.95, 4.85], [-1.42, 4.35], c => {
    const s = S(U([-1.86, 4.42], [-1.72, 4.64], [-1.42, 4.7], [-1.14, 4.56], [-1.06, 4.2], [-1.14, 3.8], [-1.32, 3.42], [-1.54, 3.22], [-1.7, 3.42], [-1.84, 3.85], [-1.92, 4.2]));
    G(c, s, ['#5b3c56', '#9a7372', '#d6b493', '#f3dfbd', '#fff8e4'], { w: 10, size: 20, seed: 6, sh: .5, tone: (x, y) => .86 - (x / P + 1.8) * .42 - (4.6 + y / P) * .16, in: () => { for (let i = 0; i < 16; i++) { ink(c, U([-2.1 + i * .085, 4.8], [-2.05 + i * .08, 3.1]), 2, { a: .13 }); ink(c, U([-2, 4.75 - i * .11], [-1, 4.72 - i * .11]), 2, { a: .13 }); } ink(c, C([-1.2, 4.6], [-1.12, 4.1], [-1.3, 3.5]), 40, { col: '#6b3f58', a: .3 }); } });
    // two long slots, cut and never hemmed; a seam down the brow
    for (const e of [[[-1.86, 4.02], [-1.74, 4.2], [-1.6, 4.1], [-1.62, 3.96], [-1.74, 3.92]], [[-1.42, 4.08], [-1.3, 4.24], [-1.12, 4.18], [-1.14, 4.02], [-1.3, 3.94]]]) { const q = S(U(...e)); fill(c, q, '#0b0518'); outline(c, q, 6); }
    str(c, U([-1.56, 4.68], [-1.6, 4.45], [-1.53, 4.2]), 8, RED, { fuzz: 0 }); for (const y of [4.6, 4.48, 4.36]) str(c, U([-1.65, y], [-1.49, y - .02]), 7, RED, { fuzz: 0, seed: y }); for (const [x, y] of [[-1.72, 3.5], [-1.62, 3.4], [-1.5, 3.36], [-1.39, 3.42], [-1.3, 3.53]]) str(c, U([x, y + .07], [x + .01, y - .07]), 7, RED, { fuzz: 0, seed: x });
  });
  part('eyesglow', [-2.5, 3.3, -.55, 4.85], [-1.42, 4.35], c => { for (const [x, y, r] of [[-1.73, 4.06, 84], [-1.27, 4.1, 92]]) { const [X, Y] = u(x, y); glow(c, X, Y, r, '#ff7a30', .6); } });
  part('eyes', [-1.95, 3.8, -1.0, 4.35], [-1.42, 4.35], c => { for (const [x, y, a] of [[-1.73, 4.06, .3], [-1.27, 4.1, .2]]) { const [X, Y] = u(x, y); fill(c, ell(X, Y, 14, 10, -a), '#ff9a3a'); fill(c, ell(X - 1, Y - 1, 9, 6, -a), '#fff0b8'); } });
  // ---- the needle it stole, and the hand on it
  sprite(B + '.pin', 860, 90, P, .66, .5, c => { const y = 45; G(c, [[6, y + 1], [90, y - 12], [770, y - 14], [770, y + 14], [90, y + 12]], K.STEEL, { ang: 0, size: 14, w: 9, seed: 5, tone: (X, Y) => .78 - (Y - y) / 26, sh: 0 }); G(c, ell(800, y, 34, 36), K.REDS, { round: 1, w: 9 }); K.hi(c, [[120, y - 5], [520, y - 6]], 4); K.hi(c, [[782, y - 12], [796, y - 22]], 6); }, 3);
  parts.push({ use: B + '.pin', p: u(-2.2, 3.28), r: 97 });
  part('hand', [-2.5, 2.95, -1.9, 3.6], [-2.2, 3.28], c => { const [x, y] = u(-2.2, 3.28); for (const [i, dy] of [-26, -9, 8, 24].entries()) str(c, [[x + 24, y + dy + 6], [x, y + dy - 7], [x - 24, y + dy + 5], [x - 12, y + dy + 13]], 17, [PALE, VIO, PALE, VIO][i], { seed: i, fuzz: 0 }); });
  // ---- the great arm: a drawn upper arm, then rope, then the knot
  part('arm1', [-.35, 2.2, 2.05, 4.75], [.45, 4.0], c => { limb(c, [.45, 4.0], [1.6, 2.8], 52, 34, VIO, { seed: 11, wr: 27, mus: .35 }); str(c, U([.98, 3.12], [1.18, 3.32], [1.4, 3.42]), 15, RED, { seed: 2 }); });
  part('arm2', [1.2, .3, 2.75, 3.35], [1.6, 2.8], c => limb(c, [1.6, 2.8], [2.3, .75], 33, 25, VIO, { seed: 12, wr: 24 }));
  part('fist', [1.5, -.2, 3.1, 1.35], [2.3, .55], c => { const [x, y] = u(2.3, .55);
    // four fat loops for fingers, a thumb, and the stolen thread wound round and round
    for (const [i, q] of [[[-40, 30], [-104, 24], [-122, 62], [-84, 88], [-34, 70]], [[-14, 46], [-60, 72], [-52, 112], [-6, 112], [16, 66]], [[26, 50], [14, 96], [48, 116], [82, 92], [66, 40]], [[-50, -20], [-112, -36], [-134, -2], [-104, 26], [-46, 18]]].entries()) str(c, q.map(([a, b]) => [x + a, y + b]), 31, [VIO, PALE, VIO, NIGHT][i], { seed: i + 2 });
    K.ball(c, x, y, 84, '#7460b4', { seed: 7, w: 30 }); for (const [i, d] of [-26, -4, 18].entries()) str(c, [[x - 88, y + d - 12], [x - 34, y + d + 18], [x + 34, y + d + 20], [x + 88, y + d - 10]], 21, i === 1 ? '#b81a32' : RED, { seed: i }); str(c, [[x + 60, y - 30], [x + 96, y - 6], [x + 88, y + 40], [x + 118, y + 66]], 13, RED, { t1: .5 }); });
  K.cast(B, P, parts);
  sprite('thread/gnarl', 256, 32, 300, .5, .5, c => cord(c, spline([[-20, 16], [276, 16]]), 20, '#7564b4', { seed: 3, step: 256 / 21, even: 1, fuzz: 0, warm: '#e6dcff' }), 4);
  sprite('face/gnarlknot', 300, 300, 200, .5, .5, c => {
    const o = ell(150, 150, 140, 140), k = .5; clipTo(c, o, () => { fill(c, o, '#1a1238'); glow(c, 170, 110, 150, '#5a4a9a', .5); const O = u(-1.12, 4.25); for (const n of ['crown', 'mantle', 'hood', 'maw', 'mask', 'eyesglow', 'eyes']) { const s = SPR[`${B}.${n}`], q = parts.find(a => a.n === n), v = draw(`${B}.${n}`); c.drawImage(v, 150 + (q.p[0] - O[0]) * k - s.w * s.px * k, 150 + (q.p[1] - O[1]) * k - s.h * (1 - s.py) * k, s.w * k, s.h * k); } }); outline(c, o, 7);
  }, 5);
}
