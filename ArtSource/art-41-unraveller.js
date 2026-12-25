// The Unraveller, End of Every Thread. What waits past the frayed edge: a tall, lean cutter, bent under its own long back, with the head of a gilt-eyed
// needle for a face. One arm ends in tailor's shears whose blades are cut out of the dark; the other is all fingers. Below the ribs its coat has come undone
// into long strips, and it walks on those. An embroidery hoop hangs behind it for a halo. Faces LEFT. 4.5 px per game pixel (144 per unit); shapes are given
// in game pixels from each part's joint.
{
  const K = window.K20, F = window.FIG41, { G, S, ell } = K, B = 'boss/unraveller', P = 144, Q = 4.5, M = p => p.map(([x, y]) => [x * Q, y * Q]), V = '#d07bff';
  const COAT = ['#0a0516', '#1d1236', '#38245e', '#5f4690', '#9a82c8', '#d9c8f4'], ROSE = ['#2a0826', '#5a1650', '#95307f', '#cf62b0', '#f3b0e0', '#ffe2f4'], PALE = ['#372a58', '#6a5a94', '#a293c6', '#d3c8ea', '#f4eefb', '#ffffff'], DIM = ['#07030e', '#120a22', '#22153c', '#3a2860', '#5c4688', '#8a74b8'];
  const VOID = ['#040207', '#100919', '#211332', '#3f2659', '#8a63b0'], LIN = ['#2a0826', '#5a1650', '#95307f', '#cf62b0', '#f3b0e0'], BONE = ['#5b4872', '#a493b8', '#dcd1e4', '#f8f3f8', '#ffffff'], HOOP = ['#4b2d40', '#8c6257', '#cda47c', '#eed8ac', '#fff6dc'], GILT = K.BRASS;
  const sp = (n, [x0, y0, x1, y1], fn, g = 6) => { const [a, b, c, d] = [x0 * Q - 12, y0 * Q - 12, x1 * Q + 12, y1 * Q + 12].map(Math.round), w = c - a, h = d - b; sprite(n.includes('/') ? n : `${B}.${n}`, w, h, P, -a / w, 1 + b / h, k => { k.translate(-a, -b); fn(k); }, g); };
  // strips: hung from the middle of their top edge, bent by the game along a line
  const strip = (n, w, h, fn, g = 6) => sprite(`${B}.${n}`, Math.round(w * Q), Math.round(h * Q), P, .5, 1, c => { c.translate(w * Q / 2, 0); fn(c); }, g);
  const tube = (pts, w) => F.tube(pts, w), mixes = (p, q, k) => p.map(v => mix(v, q, k));
  const loose = (c, x, y, a, L, w, col, seed) => { const r = Rng(seed), k = r.r(-.5, .5), p = spline([[x, y], [x + Math.cos(a) * L * .5 - Math.sin(a) * L * k * .4, y + Math.sin(a) * L * .5 + Math.cos(a) * L * k * .4], [x + Math.cos(a + k) * L, y + Math.sin(a + k) * L]]); ink(c, p, w + 5, { t0: 0, t1: .5 }); ink(c, p, w, { col, t0: 0, t1: .6 }); };
  // where the cloth is simply not there
  const gap = (c, x, y, rx, ry, seed) => { const r = Rng(seed), o = []; for (let i = 0; i < 14; i++) { const a = i / 14 * 6.283, k = i % 2 ? r.r(.95, 1.2) : r.r(.7, .88); o.push([x + Math.cos(a) * rx * k, y + Math.sin(a) * ry * k]); } const h = K.poly(o, seed, 2, 18); fill(c, h, '#030106'); clipTo(c, h, () => { glow(c, x, y + ry * .5, Math.max(rx, ry) * 1.3, V, .75); for (let i = 0; i < 3; i++) ink(c, spline([[x - rx * 1.2, y - ry * .5 + i * ry * .5], [x, y - ry * .3 + i * ry * .5], [x + rx * 1.2, y - ry * .55 + i * ry * .5]]), 4, { col: '#e9c6ff', a: .8 }); }); ink(c, [...h, h[0]], 6, { closed: true, col: '#c99af0' }); for (let i = 0; i < 6; i++) { const [X, Y] = o[(i * 5) % 14]; loose(c, X, Y, Math.atan2(Y - y, X - x) + .7, r.r(24, 46), 4, '#b98ae0', i + seed); } };
  const TH = ['#2c1846', '#43255f', '#1b0f2c', '#5d3a86', '#341d50', '#7a52a6'], LOST = ['#e8dcea', '#d98ac4', '#d9b060', '#7fb0b0', '#a9b7e0', '#c8483f'];

  // ================================================================= the hoop: thin beech, a few threads still strung across it, mostly air
  const R = 74 * Q, arc = (a0, a1, r, n = 40) => [...Array(n + 1)].map((_, i) => { const a = lerp(a0, a1, i / n); return [Math.cos(a) * r, Math.sin(a) * r]; });
  const rim = (c, a0, a1, seed) => {
    const n = 60, l = [], q = [], e = u => (u < .02 || u > .98 ? .4 : 1); for (let i = 0; i <= n; i++) { const u = i / n, a = lerp(a0, a1, u), h = 19 * e(u); l.push([Math.cos(a) * (R + h), Math.sin(a) * (R + h)]); q.push([Math.cos(a) * (R - h), Math.sin(a) * (R - h)]); }
    G(c, [...l, ...q.reverse()], HOOP, { seed, w: 11, size: 15, sh: 0, tone: (x, y) => .62 - (x + y) / R * .3, flow: (x, y) => Math.atan2(y, x) + 1.57 }); ink(c, arc(lerp(a0, a1, .03), lerp(a0, a1, .97), R - 4, 50), 5, { a: .7 });
    for (const [a, s] of [[a0, -1], [a1, 1]]) for (let i = 0; i < 3; i++) { const r = R - 10 + i * 10, L = 24 + hs2(i + seed) * 34, x = Math.cos(a) * r, y = Math.sin(a) * r, d = a + s * 1.57; ink(c, [[x, y], [x + Math.cos(d) * L, y + Math.sin(d) * L]], 14, { t0: 0, t1: .9 }); ink(c, [[x, y], [x + Math.cos(d) * (L - 8), y + Math.sin(d) * (L - 8)]], 7, { col: HOOP[3], t0: 0, t1: .9 }); } };
  const web = (c, list) => { for (const [a, b, k] of list) { const p = [Math.cos(a) * R, Math.sin(a) * R], q = [Math.cos(b) * R, Math.sin(b) * R], m = [(p[0] + q[0]) / 2 * k, (p[1] + q[1]) / 2 * k + 14]; ink(c, spline([p, m, q]), 9, { t0: .1, t1: .1 }); ink(c, spline([p, m, q]), 4.5, { col: '#e9c6ff', t0: .1, t1: .1 }); } };
  const screw = c => { const y = -R - 4; G(c, K.poly([[-28, y - 20], [28, y - 20], [28, y + 20], [-28, y + 20]], 2), GILT, { seed: 3, w: 9, size: 11 }); G(c, tube([[-56, y], [52, y]], () => 7), GILT, { seed: 5, w: 7, size: 8 }); G(c, ell(-64, y, 15, 19), GILT, { seed: 6, w: 8, size: 8, round: 1 }); };
  sp('hoop', [-86, -92, 86, 86], c => { web(c, [[-.5, 2.2, 1], [-2.3, .4, .9], [-1.2, 1.1, 1]]); rim(c, .62, 6.66, 2); screw(c); });
  sp('hoopa', [-86, -92, 40, 86], c => { web(c, [[2, 4.4, .8]]); rim(c, 1.6, 4.64, 4); });
  sp('hoopb', [-40, -92, 86, 86], c => { rim(c, -1.5, .9, 7); screw(c); loose(c, R * .62, R * .78, 1.2, 150, 6, '#cf62b0', 4); });
  sp('chip1', [-86, -86, 20, 10], c => rim(c, 3.3, 4.5, 9)); sp('chip2', [10, -66, 86, 66], c => rim(c, -.6, .5, 11));
  sp('halo.glow', [-150, -150, 150, 150], c => { glow(c, 0, 0, 660, V, .5); glow(c, 0, 0, 330, '#f6d8ff', .3); }, 0);
  sp('rays.glow', [-170, -170, 170, 170], c => { for (let i = 0; i < 14; i++) { const a = i / 14 * 6.283, w = .04 + .05 * hs2(i), L = (100 + 60 * hs2(i + 9)) * Q, g = c.createRadialGradient(0, 0, 60, 0, 0, L); g.addColorStop(0, 'rgba(246,216,255,.7)'); g.addColorStop(.5, 'rgba(208,123,255,.35)'); g.addColorStop(1, 'rgba(208,123,255,0)'); c.fillStyle = g; c.beginPath(); c.moveTo(0, 0); c.lineTo(Math.cos(a - w) * L, Math.sin(a - w) * L); c.lineTo(Math.cos(a + w) * L, Math.sin(a + w) * L); c.fill(); } }, 0);

  // ================================================================= the coat: one long bent back, narrow at the waist, torn into strips below it
  const FRONT = [[-22, 0], [-33, 12], [-36, 32], [-31, 58], [-20, 92], [-15, 116], [-20, 134]], BACK = [[24, 134], [17, 114], [24, 88], [38, 58], [42, 34], [34, 14], [18, 2]];
  const at_ = (list, y) => { const l = list[0][1] > list[list.length - 1][1] ? list.slice().reverse() : list; let i = 0; while (i < l.length - 2 && l[i + 1][1] < y) i++; const k = clamp((y - l[i][1]) / (l[i + 1][1] - l[i][1])); return lerp(l[i][0], l[i + 1][0], k); };
  const coat = (c, kind) => {
    const hem = [[-20, 134], [-23, 152], [-13, 140], [-8, 158], [0, 141], [7, 160], [13, 140], [22, 153], [24, 134]], s = [...spline(M(FRONT)), ...M(hem).slice(1, -1), ...spline(M(BACK)), ...spline(M([[18, 2], [-2, -1], [-22, 0]]))].map(([x, y]) => [x, Math.max(6, y)]);
    F.drape(c, s, y => at_(FRONT, y / Q) * Q, y => at_(BACK, y / Q) * Q, COAT, { n: 5, seed: 7, base: .5, amp: .42, right: .42, down: .12, size: 24, w: 13, y0: 0, y1: 150 * Q, lw: 9, sharp: .12 });
    clipTo(c, s, () => {
      // the lapel: one long plane of its lining, turned out, from the collar to the waist
      const lap = [...spline(M([[-24, 2], [-37, 26], [-33, 56], [-20, 98], [-15, 118]])), ...spline(M([[-13, 118], [-11, 86], [-12, 60], [-5, 40], [-12, 28], [2, 4]]))]; F.drape(c, lap, y => at_(FRONT, y / Q) * Q, () => 0, ROSE, { n: 2, seed: 3, base: .62, amp: .25, right: .3, down: .22, w: 9, size: 18, y0: 0, y1: 120 * Q, lines: 0 });
      ink(c, spline(M([[24, 20], [16, 52], [6, 92], [3, 126]])), 8, { t0: .5, t1: .3, a: .8 });
      K.hi(c, M([[-31, 14], [-34, 32], [-29, 58]]), 10, '#ffe2f4', .8);
      // ribs, or only the marks of the stitches that held them
      for (let i = 0; i < 5; i++) { const y = 46 + i * 13, x = 10 - i * 1.8, L = 17 - i * 2.2; ink(c, spline(M([[x - L * .3, y], [x + L * .5, y - 4], [x + L, y + 2]])), 11, { t0: .2, t1: .5 }); ink(c, spline(M([[x - L * .3, y - .6], [x + L * .5, y - 4.8], [x + L, y + 1.2]])), 5.5, { col: '#e9d8ff', t0: .2, t1: .5 }); }
      if (kind > 1) for (const [x, y, a, b, sd] of [[22, 34, 7, 9, 4], [-2, 98, 5, 8, 7], [29, 62, 5, 6, 9]]) gap(c, x * Q, y * Q, a * Q, b * Q, sd);
      if (kind > 2) { const r = K.poly(M([[-8, 30], [-14, 52], [-10, 68], [-15, 90], [-9, 120], [-4, 146], [8, 146], [6, 116], [9, 92], [4, 70], [8, 50], [2, 34]]), 5, 3, 40); fill(c, r, '#030106'); clipTo(c, r, () => { glow(c, -3 * Q, 88 * Q, 230, V, .9); glow(c, -3 * Q, 72 * Q, 110, '#ffffff', .5); for (let i = 0; i < 9; i++) yarn(c, spline(M([[-22, 34 + i * 12], [-3, 41 + i * 12 + (i % 3) * 3], [18, 32 + i * 12]])), 9, i % 3 ? '#e9c6ff' : '#cf62b0', { seed: i }); }); ink(c, [...r, r[0]], 9, { closed: true }); }
    });
    ink(c, spline(M([[-13.5, 117], [2, 121], [17, 116]])), 30, { t0: .05, t1: .05 }); yarn(c, spline(M([[-13.5, 117], [2, 121], [17, 116]])), 21, '#f3b548', { seed: 5 });
  };
  for (const k of [1, 2, 3]) strip('coat' + k, 104, 164, c => coat(c, k));

  // ================================================================= the strips it walks on. Outside dark, lining bright, ends pulled to threads
  const ribbon = (n, W, L, cols, seed, o = {}) => strip(n, W + 26, L, c => {
    const r = Rng(seed), side = k => u => { const y = u * L * .8, w = W * (.36 + .16 * Math.sin(u * 2.7) ) * (o.w ?? 1); return [k * w + Math.sin(u * 5 + seed) * 2.2, y]; }, l = [...Array(13)].map((_, i) => side(-1)(i / 12)), q = [...Array(13)].map((_, i) => side(1)(i / 12)), a = l[12][0], b = q[12][0], end = []; const n_ = 5; for (let i = 0; i <= n_; i++) { const x = lerp(a, b, i / n_); if (i) end.push([lerp(a, b, (i - .5) / n_), L * .8 - 4 - r.r(0, 8)]); if (i && i < n_) end.push([x, L * (.84 + r.r(0, .06))]); }
    for (let i = 0; i < 7; i++) { const x = lerp(a, b, (i + .5) / 7), y = L * r.r(.76, .82), z = r.r(-8, 8), p = spline(M([[x, y], [x + z, lerp(y, L, .5)], [x - z * .5, L * r.r(.93, .985)]])); ink(c, p, 12, { t0: 0, t1: .6 }); ink(c, p, 7, { col: [cols[4], cols[3], '#cf62b0', '#e9c6ff'][(i + seed) % 4], t0: 0, t1: .7 }); }
    const s = [...spline(M(l)), ...M(end), ...spline(M(q)).reverse()].map(([x, y]) => [x, Math.max(4, y)]), X = k => y => side(k)(clamp(y / Q / L / .8))[0] * Q;
    F.drape(c, s, X(-1), X(1), cols, { n: o.n || 3, seed, base: o.base ?? .52, amp: .5, right: .34, down: o.down ?? -.05, size: 18, w: 11, y0: 0, y1: L * .8 * Q, lw: 7 });
    // the turned edge, where the lining shows
    const e = spline(M(l.map(([x, y]) => [x + 2.4, y]))); ink(c, e, 13, { col: o.edge || '#cf62b0', t0: .1, t1: .1 }); ink(c, e.map(([x, y]) => [x - 3, y]), 5, { col: '#ffe2f4', t0: .2, t1: .3, a: .9 }); K.stitch(c, spline(M(q.map(([x, y]) => [x - 4, y]))), 30, 14, 5, cols[4]); });
  ribbon('rib0', 27, 176, COAT, 3); ribbon('rib1', 20, 168, ROSE, 8, { edge: '#ffe2f4', n: 2 }); ribbon('rib2', 22, 180, COAT, 12, { edge: '#a293c6' }); ribbon('rib3', 17, 164, mixes(PALE, '#6a4a90', .3), 17, { edge: '#ffffff', n: 2 });
  ribbon('back0', 26, 176, DIM, 5, { edge: '#5a1650' }); ribbon('back1', 18, 166, mixes(ROSE, '#1a0a26', .55), 9, { edge: '#95307f', n: 2 });

  // ================================================================= hood and face; the joint is the neck. The head hangs forward, the hood's long tail runs back over the shoulders
  sp('hood', [-40, -84, 124, 50], c => {
    yarn(c, spline(M([[104, -48], [116, -44], [116, -30], [110, -18]])), 11, '#c99af0', { seed: 2 }); G(c, tube(M([[111, -20], [108, -11]]), () => 13), GILT, { seed: 3, w: 8, size: 9 });
    const s = S(M([[-27, -6], [-31, -28], [-25, -54], [-9, -72], [14, -74], [44, -64], [76, -54], [106, -50], [76, -40], [48, -32], [32, -18], [36, 2], [48, 18], [36, 30], [14, 26], [2, 38], [-9, 32], [-20, 14]]));
    G(c, s, COAT, { seed: 21, w: 13, size: 22, sh: .2, base: .5, tone: (x, y) => .58 - x / 900 - y / 700 + Math.sin(Math.atan2(y + 60, x + 110) * 9) * .13, flow: (x, y) => Math.atan2(y + 90, x + 110) + 1.57 });
    for (const [q, w] of [[[[2, -68], [28, -58], [60, -52]], 8], [[[8, -62], [22, -42], [22, -14], [30, 14]], 9], [[[0, 18], [12, 14], [26, 22]], 8]]) ink(c, spline(M(q)), w, { a: .85, t0: .6, t1: .4 }); K.hi(c, M([[-28, -34], [-22, -54], [-8, -68], [12, -71]]), 12, '#d9c8f4', .9); K.hi(c, M([[30, -65], [56, -58], [80, -52]]), 8, '#d9c8f4', .7);
    const m = S(M([[-14, -62], [2, -54], [10, -34], [9, -8], [1, 18], [-9, 28], [-21, 12], [-28, -10], [-26, -40]])); G(c, m, ROSE, { seed: 5, w: 10, size: 14, sh: .3, base: .6 }); const i = S(M([[-13, -56], [-1, -49], [5, -32], [4, -8], [-3, 13], [-10, 20], [-19, 7], [-24, -12], [-22, -38]])); fill(c, i, '#030106'); ink(c, [...i, i[0]], 6, { closed: true });
  });
  const FACE = S(M([[0, -39], [9, -29], [14, -14], [15, 1], [11, 18], [5, 33], [0, 45], [-5, 33], [-11, 18], [-15, 1], [-14, -14], [-9, -29]])), SLOT = S(M([[0, -27], [4.4, -18], [5, -7], [3.4, 3], [0, 9], [-3.4, 3], [-5, -7], [-4.4, -18]]));
  const face = c => {
    paint(c, K.cw(FACE), { cols: BONE, seed: 9, size: 16, tone: (x, y) => .74 - x / 170 - y / 900, flow: (x, y) => Math.atan2(y + 40, x) + 1.57 }); clipTo(c, FACE, () => { fill(c, S(M([[16, -20], [6, 6], [0, 46], [20, 40]])), '#a493b8', .55); });
    outline(c, K.cw(FACE), 11, { seed: 5 }); ink(c, [...SLOT, SLOT[0]], 19, { closed: true }); ink(c, [...SLOT, SLOT[0]], 11, { col: '#f3b548', closed: true }); fill(c, SLOT, '#030106'); K.hi(c, M([[-11, -10], [-9, -24], [-4, -33]]), 8); };
  sp('mask', [-20, -44, 20, 50], face);
  const crack = c => { const p = M([[9, -34], [5, -26], [10, -18], [6, -6], [12, 2], [6, 12], [9, 24]]); ink(c, p, 12, { t0: 0, t1: .4 }); for (const q of [[[10, -18], [15, -20]], [[12, 2], [16, 5]], [[6, 12], [-2, 17], [-5, 25]]]) ink(c, M(q), 8, { t0: 0 }); ink(c, p, 4.5, { col: '#f0d0ff', t0: .1, t1: .5 }); };
  sp('mask2', [-20, -44, 20, 50], c => { face(c); crack(c); });
  const EDGE = [[24, -10], [14, -6], [9, 2], [4, 0], [1, 9], [-5, 8], [-8, 17], [-14, 14], [-24, 20]];
  sp('mask3', [-20, -44, 20, 50], c => { c.save(); c.beginPath(); for (const [x, y] of M([[-60, -90], [60, -90], ...EDGE])) c.lineTo(x, y); c.closePath(); c.clip(); face(c); crack(c); c.restore(); ink(c, M(EDGE.slice(1, 8)), 11, { t0: .1, t1: .1 }); ink(c, M(EDGE.slice(1, 8).map(([x, y]) => [x, y - 1.4])), 5, { col: '#ffffff', t0: .1, t1: .1 }); });
  // what was behind it: no face, only the place where the threads go in
  sp('wild', [-26, -8, 26, 54], c => { const y = 20 * Q; for (let i = 0; i < 15; i++) { const a = i / 15 * 6.283 + .2, r = (13 + 12 * hs2(i)) * Q, p = spline([[Math.cos(a) * 20, y + Math.sin(a) * 20], [Math.cos(a + .35) * r * .62, y + Math.sin(a + .35) * r * .62], [Math.cos(a + .2) * r, y + Math.sin(a + .2) * r]]); ink(c, p, 11, { t0: 0, t1: .7 }); ink(c, p, 6, { col: i % 4 ? '#c99af0' : LOST[i % 6], t0: 0, t1: .8 }); } });
  sp('slot.glow', [-36, -56, 36, 40], c => { glow(c, 0, -9 * Q, 150, V, .75); glow(c, 0, -9 * Q, 56, '#ffffff', .5); }, 0); sp('wild.glow', [-46, -30, 46, 70], c => { glow(c, 0, 20 * Q, 200, V, .8); }, 0);
  sp('glint.spark', [-6, -12, 6, 12], c => { glow(c, 0, 0, 38, '#f6d8ff', .8); fill(c, ell(0, 0, 7, 32), '#ffffff'); }, 0); sp('rent.glow', [-60, -70, 60, 70], c => glow(c, 0, 0, 250, V, .6), 0);

  // ================================================================= arms: drawn pointing right from the joint
  const sleeve = (n, cols, seed) => sp(n, [-18, -20, 112, 46], c => {
    for (const [x, L, a] of [[60, 30, 1.9], [74, 40, 1.7], [88, 26, 1.4], [96, 34, 1.2]]) loose(c, x * Q, 6 * Q, a, L * Q * .8, 8, x % 4 ? '#cf62b0' : cols[4], x);
    const s = [...spline(M([[-12, 4], [-8, -12], [8, -16], [40, -10], [76, -9], [100, -11]])), ...M([[103, 0], [98, 8], [94, 25], [86, 13], [79, 32], [70, 14], [62, 22], [54, 11]]), ...spline(M([[54, 11], [30, 11], [6, 15], [-12, 4]]))];
    paint(c, K.cw(s), { cols, seed, size: 18, tone: (x, y) => .62 - y / 130 + Math.sin(x / 34 + y / 60) * .13, flow: (x, y) => .12 }); clipTo(c, s, () => { for (const [a, b] of [[14, 50], [36, 78], [62, 96]]) ink(c, spline(M([[a, -8], [(a + b) / 2, 1], [b, 7]])), 7, { a: .8, t0: .5, t1: .5 }); }); outline(c, K.cw(s), 11, { seed: 4 }); K.hi(c, M([[0, -12], [30, -9], [70, -6.5]]), 8, cols[5], .85); K.stitch(c, M([[97, -9], [98, 6], [92, 18]]), 22, 12, 5, '#ffe2f4'); });
  sleeve('sleeve', COAT, 3); sleeve('sleeve2', DIM, 6);
  const bone = (n, cols, w0, w1, seed) => sp(n, [-10, -11, 106, 13], c => { F.limb(c, 98 * Q, [w0, w0 * .72, w1 * .9, w1].map(v => v * Q), cols, { seed, w: 9, size: 13, in: () => { for (let i = 0; i < 6; i++) { const x = (58 + i * 6) * Q; yarn(c, spline([[x - 8, -40], [x + 6, 0], [x - 3, 40]]), 15, i % 3 ? '#95307f' : '#e9c6ff', { seed: i }); } } }); });
  bone('fore', BONE, 6, 4, 6); bone('fore2', BONE, 7, 6.4, 9);
  const finger = (c, pts, w0, w1, seed) => { const s = tube(M(pts), u => lerp(w0, w1, u) * Q * (1 + .24 * Math.exp(-Math.pow((u - .42) * 9, 2)))); G(c, s, BONE, { seed, w: 8, size: 8, sh: .3, base: .72 }); };
  const palm = c => { G(c, S(M([[-3, -4.6], [10, -7], [20, -5], [21, 4], [11, 7], [-3, 4.6]])), BONE, { seed: 3, w: 9, size: 10, base: .72 }); G(c, tube(M([[-7, 0], [2, 0]]), () => 6 * Q), GILT, { seed: 2, w: 8, size: 8 }); };
  sp('hand', [-14, -40, 92, 46], c => { finger(c, [[8, 5], [18, 18], [22, 38]], 3, .9, 4); finger(c, [[16, -4], [38, -22], [62, -30], [74, -24]], 3.2, .8, 5); finger(c, [[19, -2], [46, -11], [74, -9], [86, 0]], 3.3, .8, 6); finger(c, [[19, 2], [44, 3], [68, 11], [78, 22]], 3.3, .8, 7); finger(c, [[15, 5], [36, 15], [54, 29], [58, 41]], 3, .8, 8); palm(c); });
  sp('pluck', [-14, -36, 80, 30], c => { finger(c, [[14, -5], [30, -26], [54, -31], [66, -24]], 3, .8, 4); finger(c, [[16, -4], [38, -20], [62, -19], [72, -10]], 3.1, .8, 5); finger(c, [[18, 0], [40, -10], [56, -2], [60, 6]], 3.3, .9, 6); finger(c, [[9, 6], [30, 17], [50, 14], [60, 6]], 3.2, .9, 7); palm(c); });

  // ================================================================= the shears. Pivot at 0,0, points right; the edge that cuts is on top. The upper blade grows out of the forearm; the lower keeps the last of the handles
  const LEN = 186, blade = (c, cut, big) => {
    if (!big) { const sh = spline(M([[4, 4], [-12, -8], [-22, -20]])), l = ell(-35 * Q, -31 * Q, 21 * Q, 13 * Q, .62, 30), ring = [...l, l[0]]; ink(c, sh, 54, { t0: 0, t1: 0 }); ink(c, ring, 44, { closed: true }); ink(c, sh, 35, { col: '#c57a2e', t0: 0, t1: 0 }); ink(c, ring, 26, { col: '#c57a2e', closed: true }); ink(c, ring.map(([x, y]) => [x - 3, y - 5]), 11, { col: '#ffe99c', closed: true }); ink(c, sh.map(([x, y]) => [x - 5, y - 4]), 9, { col: '#ffe99c' }); }
    const s = [...spline(M([[2, -6], [-8, 8], [10, 22], [60, 32], [112, 28], [156, 15], [LEN, -1]])), ...spline(M([[LEN, -1], [110, -4.4], [40, -5], [2, -6]]))]; c.save(); if (cut) { c.beginPath(); for (const [x, y] of M([[-120, -80], [cut + 8, -80], [cut, -4], [cut + 7, 4], [cut - 3, 12], [cut + 5, 20], [cut - 2, 60], [-120, 60]])) c.lineTo(x, y); c.clip(); }
    fill(c, s, '#07030e'); clipTo(c, s, () => { const g = c.createLinearGradient(0, -20, 0, 32 * Q); g.addColorStop(0, 'rgba(208,123,255,.55)'); g.addColorStop(.25, 'rgba(90,40,150,.25)'); g.addColorStop(1, 'rgba(10,4,20,0)'); c.fillStyle = g; c.fillRect(-60, -40, 1000, 220); const r = Rng(big ? 3 : 8); for (let i = 0; i < 34; i++) { const x = r.r(20, 165) * Q, y = r.r(0, 24) * Q, k = r.r(2, 5); fill(c, blob(x, y, k, k, 7), i % 4 ? '#c99af0' : '#ffffff', r.r(.4, .9)); }
      const back = spline(M([[4, 14], [60, 25], [112, 21], [156, 10], [LEN - 6, -1]])); ink(c, back, 30, { col: '#5a5480', t0: 0, t1: .3 }); ink(c, back.map(([x, y]) => [x, y + 6]), 15, { col: '#a19bc4', t0: 0, t1: .4 }); });
    outline(c, K.cw(s), 13, { seed: 4 }); ink(c, spline(M([[10, -5], [60, -4.4], [110, -4], [LEN - 1, -1]])), 13, { col: '#ffffff', t0: .2, t1: .25 }); c.restore(); };
  sp('blade1', [-14, -12, LEN + 6, 40], c => blade(c, 0, 1)); sp('blade2', [-66, -58, LEN + 6, 40], c => blade(c, 0, 0)); sp('stub1', [-14, -12, 160, 40], c => blade(c, 120, 1)); sp('stub2', [-66, -58, 160, 40], c => blade(c, 120, 0));
  sp('edge.glow', [-6, -26, LEN + 24, 26], c => { const g = c.createLinearGradient(0, -24 * Q, 0, 24 * Q); g.addColorStop(0, 'rgba(208,123,255,0)'); g.addColorStop(.5, 'rgba(236,200,255,.75)'); g.addColorStop(1, 'rgba(208,123,255,0)'); c.fillStyle = g; const s = S(M([[0, -8], [90, -22], [LEN + 14, 0], [90, 22], [0, 8]])); c.save(); trace(c, s); c.closePath(); c.clip(); c.fillRect(-40, -120, 1100, 240); c.restore(); }, 0);
  sp('rivet', [-10, -10, 10, 10], c => { G(c, ell(0, 0, 8 * Q, 8 * Q), GILT, { round: 1, w: 10, size: 12, seed: 2 }); ink(c, M([[-4.5, -2.6], [4.5, 2.6]]), 8); K.hi(c, M([[-4.5, -2], [-2.6, -4.5], [1, -5]]), 6); });
  // where the arm stops and the shears begin; the joint is the wrist, 22 behind the pivot
  sp('cuff', [-26, -14, 26, 16], c => { G(c, S(M([[-22, -6.4], [0, -8.5], [20, -7], [24, 0], [20, 9], [0, 9.5], [-22, 7]])), GILT, { seed: 4, w: 10, size: 12, base: .55 }); for (let i = 0; i < 4; i++) { const x = (-15 + i * 7) * Q; ink(c, [[x - 5, -9 * Q], [x + 5, 10 * Q]], 25); yarn(c, spline([[x - 5, -9 * Q], [x + 7, 0], [x + 3, 10 * Q]]), 18, i % 2 ? '#e9c6ff' : '#cf62b0', { seed: i }); } });

  // ================================================================= what it does to things
  sp('shot/unraveller_hook', [-34, -18, 24, 20], c => { const p = spline(M([[-30, 0], [0, 0], [14, -1], [19, 7], [11, 14], [4, 9]])); ink(c, p, 34, { t0: .05, t1: .2 }); ink(c, p, 20, { col: '#a19bc4', t0: .05, t1: .25 }); ink(c, p.map(([x, y]) => [x - 1, y - 4]), 7, { col: '#ffffff', t0: .1, t1: .4 }); fill(c, ell(-22 * Q, 0, 16, 5), INK); }, 4);
  sp('shot/unraveller_end', [-36, -14, 20, 14], c => { glow(c, 0, 0, 56, V, .4); const p = spline(M([[-32, 5], [-22, -7], [-11, 6], [0, -4], [12, 0]])); yarn(c, p, 21, '#e9c6ff', { seed: 3, t0: .2 }); for (const a of [-.5, 0, .5]) loose(c, 12 * Q, 0, a, 24, 5, '#ffffff', a * 9 + 6); }, 4);
  // a length of floor coming undone. The floor's surface is at 0
  sp('rip', [-100, -74, 100, 26], c => { const r = Rng(4); for (let i = 0; i < 30; i++) { const x = lerp(-94, 94, i / 29), L = r.r(22, 68), p = spline(M([[x, 6], [x + r.r(-7, 7), -L * .5], [x + r.r(-13, 13), -L]])); ink(c, p, 12, { t0: 0, t1: .6 }); ink(c, p, 6.5, { col: ['#cf62b0', '#e9c6ff', '#95307f', '#d07bff', '#ffffff'][i % 5], t0: 0, t1: .7 }); } const t = []; for (let i = 0; i <= 26; i++) t.push([lerp(-98, 98, i / 26), (i % 2 ? -15 : -6) - r.r(0, 5)]); const s = M([...t, [98, 12], [60, 20], [20, 13], [-30, 22], [-70, 13], [-98, 18]]); fill(c, s, '#030106'); clipTo(c, s, () => glow(c, 0, 26 * Q, 420, V, .4)); ink(c, M(t), 12, { t0: 0, t1: 0 }); ink(c, M(t), 6, { col: '#f0c8ff', t0: 0, t1: 0 }); });
  sp('gash', [-56, -30, 56, 18], c => { const r = Rng(7); for (let i = 0; i < 13; i++) { const u = i / 12, x = lerp(-44, 44, u), a = lerp(-2.7, -.44, u); loose(c, x * .7 * Q, 0, a, r.r(70, 150), 7, ['#cf62b0', '#e9c6ff', '#95307f'][i % 3], i); } const s = K.poly(M([[-52, 2], [-30, -9], [-16, -3], [-4, -11], [10, -4], [26, -10], [52, 2], [30, 12], [0, 15], [-30, 12]]), 4, 2, 30); G(c, s, LIN, { seed: 3, w: 11, size: 14, base: .45 }); fill(c, S(M([[-34, 2], [0, -4], [34, 2], [0, 8]])), '#030106'); });
  sp('seam', [-33, -9, 33, 9], c => { ink(c, M([[-34, 0], [34, 0]]), 5, { col: '#f0c8ff', a: .7, t0: 0, t1: 0 }); for (const x of [-16, 16]) for (const k of [-1, 1]) { ink(c, M([[x - 8 * k, -6.4], [x + 8 * k, 6.4]]), 16, { t0: .1, t1: .1 }); ink(c, M([[x - 8 * k, -6.4], [x + 8 * k, 6.4]]), 9, { col: '#fbecff', t0: .1, t1: .1 }); } }, 3);
  sprite(`${B}.yarn`, 256, 32, 300, .5, .5, c => yarn(c, spline([[-20, 16], [276, 16]]), 18, '#e6ddf0', { seed: 3, lo: .8, edge: 1.3 }), 4);
  sprite(`${B}.soft`, 16, 64, 128, .5, .5, c => { const g = c.createLinearGradient(0, 0, 0, 64); for (let i = 0; i <= 8; i++) { const v = 1 - Math.abs(i / 4 - 1); g.addColorStop(i / 8, `rgba(255,255,255,${v * v * (3 - 2 * v)})`); } c.fillStyle = g; c.fillRect(0, 0, 16, 64); }, 0);
  sprite(`${B}.dark`, 1024, 1024, 20, .5, .5, c => { const g = c.createRadialGradient(512, 512, 90, 512, 512, 330); g.addColorStop(0, 'rgba(5,2,10,0)'); g.addColorStop(.5, 'rgba(5,2,10,.5)'); g.addColorStop(1, 'rgba(5,2,10,1)'); c.fillStyle = g; c.fillRect(0, 0, 1024, 1024); }, 0);

  // ================================================================= what hangs in its room, and what is left of the floor
  // a sailmaker's needle on a cut thread, point down. The knot it hangs by is at 0
  sp('pin', [-16, -40, 16, 118], c => {
    ink(c, spline(M([[0, -38], [-2, -18], [0, 2]])), 9); yarn(c, spline(M([[0, -40], [-2, -18], [0, 2]])), 9, '#e9c6ff', { seed: 2 }); ink(c, ell(0, 9 * Q, 6 * Q, 11 * Q), 16, { closed: true }); const body = S(M([[-7, 9], [-6, 0], [0, -4], [6, 0], [7, 9], [6, 40], [2.4, 92], [0, 114], [-2.4, 92], [-6, 40]]));
    G(c, body, PALE, { seed: 4, w: 11, size: 12, base: .62 }); fill(c, S(M([[-2.6, 9], [0, 2], [2.6, 9], [0, 20]])), '#12081f'); K.hi(c, M([[-3.4, 26], [-2.6, 60], [-.8, 96]]), 8, '#ffffff', .95); for (let i = 0; i < 4; i++) yarn(c, spline(M([[-8, 25 + i * 5], [0, 28 + i * 5], [8, 25 + i * 5]])), 17, i % 2 ? '#cf62b0' : '#e9c6ff', { seed: i }); loose(c, 6 * Q, 42 * Q, 1.1, 70, 6, '#cf62b0', 5); }, 4);
  // a piece of the ground, torn out of it: felt on top, cloth showing where it was cut, threads hanging. Its surface is at 0
  for (const [n, sd] of [['scrap1', 3], ['scrap2', 8]]) sp(n, [-108, -26, 108, 104], c => {
    const r = Rng(sd), low = []; for (let i = 0; i <= 14; i++) { const u = i / 14; low.push([lerp(98, -98, u), 16 + Math.sin(u * 3.14) * (34 + 14 * Math.sin(u * 5 + sd)) + (i % 2 ? 9 : -3) + r.r(-3, 3)]); }
    for (let i = 0; i < 17; i++) { const [x, y] = low[1 + (i * 5) % 13]; loose(c, (x + r.r(-6, 6)) * Q, (y - 6) * Q, 1.57 + r.r(-.25, .25), r.r(90, 230), 6, ['#cf62b0', '#e9c6ff', '#95307f', '#5a1650'][i % 4], i + sd); }
    const top = []; for (let i = 0; i <= 12; i++) top.push([lerp(-102, 102, i / 12), r.r(-1.5, 1.5)]); const s = K.poly(M([...top, ...low]), sd, 2, 30); G(c, s, ['#12041a', '#2a0826', '#4a1244', '#702461', '#a04388'], { seed: sd, w: 13, size: 22, base: .4 });
    clipTo(c, s, () => { for (let k = 0; k < 4; k++) { const p = []; for (let i = 0; i <= 10; i++) p.push([lerp(-100, 100, i / 10), 15 + k * 12 + Math.sin(i * 1.3 + k + sd) * 3]); ink(c, spline(M(p)), 7, { col: '#1b0518', a: .8 }); K.stitch(c, spline(M(p.map(([x, y]) => [x, y + 4]))), 34, 17, 5, '#cf62b0'); } glow(c, -40 * Q, 0, 330, '#f0c8ff', .25); });
    const e = spline(M(top)); ink(c, e, 26, { t0: .05, t1: .05 }); ink(c, e.map(([x, y]) => [x, y - 3]), 15, { col: '#f4e6f8', t0: .05, t1: .05 }); for (let i = 0; i < 15; i++) { const x = lerp(-94, 94, i / 14) + r.r(-4, 4), L = r.r(8, 20), p = spline(M([[x, 1], [x + r.r(-3, 3), -L * .6], [x + r.r(-7, 7), -L]])); ink(c, p, 9, { t0: 0, t1: .6 }); ink(c, p, 5, { col: '#f4e6f8', t0: 0, t1: .7 }); } }, 5);

  // ================================================================= the puppet. at(x, y): game pixels, foot at 0,0. Unraveller.cs moves every part, and finds them by their place in this list
  const L = [], at = (n, x, y, o = {}) => L.push({ art: `${B}.${n}`, x: +(x / 32).toFixed(3), y: +(-y / 32).toFixed(3), m: 'none', ...o });
  for (const n of ['halo.glow', 'rays.glow', 'hoop', 'hoopa', 'hoopb', 'chip1', 'chip2', 'chip1', 'chip2']) at(n, 34, -262);   // 0-8
  at('sleeve2', 14, -240, { r: 260 }); at('fore', 10, -150, { r: 270 }); at('hand', 10, -70, { r: 270 });                    // 9-11 the far arm
  at('rent.glow', 0, -180); at('hood', -40, -232); for (const n of ['wild', 'wild.glow', 'mask', 'mask2', 'mask3', 'slot.glow', 'glint.spark']) at(n, -56, -246);   // 12-20
  at('fore2', -40, -160, { r: 180 }); at('sleeve', -16, -238, { r: 250 }); at('blade2', -150, -160, { r: 172 }); at('edge.glow', -150, -160, { r: 180 }); at('blade1', -150, -160, { r: 180 }); at('rivet', -150, -160); at('cuff', -128, -160, { r: 180 });   // 21-27
  rig(B, L);

  // ================================================================= its likeness, for the Hall
  sprite('face/unraveller', 300, 300, 200, .5, .5, c => {
    const s = ell(150, 150, 140, 140); fill(c, s, '#0b0512'); c.save(); trace(c, s); c.closePath(); c.clip(); const d = (n, x, y, k, r = 0) => { const q = SPR[`${B}.${n}`], im = draw(`${B}.${n}`); c.save(); c.translate(x, y); c.rotate(r); c.scale(k, k); c.drawImage(im, -q.px * q.w, -(1 - q.py) * q.h); c.restore(); };
    const g = c.createRadialGradient(130, 130, 20, 150, 150, 150); g.addColorStop(0, '#b45fc0'); g.addColorStop(1, '#2a0f3c'); c.fillStyle = g; c.fillRect(0, 0, 300, 300); const k = .52; d('hoop', 196, 120, .36); d('coat1', 200, 150, k, -.35); d('hood', 146, 172, k); d('mask', 124, 134, k); d('slot.glow', 124, 134, k); d('glint.spark', 124, 134 - 9 * Q * k, k); c.restore(); outline(c, s, 7);
  });
}
