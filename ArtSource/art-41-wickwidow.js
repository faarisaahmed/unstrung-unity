// Wickwidow, Who Weeps Wax: a widow the size of a hearse. Her abdomen is a pincushion in mourning velvet, stuck with candles;
// her face a porcelain doll's under a lace veil; her legs hat-pins dipped in tallow. Faces left. 150 px per unit, feet at y 0.
{
  const K = window.K20, { G, S, ell } = K, B = 'boss/wickwidow', P = 150;
  const JET = ['#0b0812', '#1d1424', '#3a2739', '#75505a', '#d49a76'], FAR = ['#0a0710', '#150e1b', '#241826', '#3b2833', '#6b4a48'], VELVET = ['#0c0814', '#21152b', '#432845', '#7a4a62', '#cf8f7c'];
  const WAX = ['#7d4a34', '#b98350', '#e6bf82', '#fbe6b8', '#fffbe9'], PORC = ['#7d5a72', '#b99aa4', '#e6d3c8', '#fbf2e2', '#ffffff'], EMBER = ['#7a1c14', '#c8401c', '#ff8a2c', '#ffd069', '#fff6cf'], CREAM = '#f3e3c0';
  const parts = [], add = q => parts.push(q);

  // wax poured over an edge, with drips. pts: the top line left to right; ls: drip lengths
  const pour = (c, top, th, ls, seed, w = 8) => {
    const r = Rng(seed), n = ls.length, at = u => top[Math.min(top.length - 1, Math.round(u * (top.length - 1)))], q = [];
    for (let i = 0; i < n; i++) { const [xa, ya] = at(i / n), [xm, ym] = at((i + .5) / n), k = (at((i + 1) / n)[0] - xa) * .3; q.push([xa, ya + th * r.r(.6, .85)], [xm - k, ym + th], [xm - k * .8, ym + th + ls[i] * .6], [xm, ym + th + ls[i]], [xm + k * .8, ym + th + ls[i] * .6], [xm + k, ym + th]); }
    const e = at(1); q.push([e[0], e[1] + th * .6]); const sh = [...top, ...spline(q).reverse()];
    G(c, sh, WAX, { seed, w, size: 15, tone: (x, y) => { const b = at(clamp((x - top[0][0]) / (e[0] - top[0][0]))); return .98 - (y - b[1]) / th * .2 - (x - top[0][0]) / (e[0] - top[0][0]) * .3; }, sh: .35 });
    for (let i = 0; i < n; i++) if (ls[i] > th * .5) { const [xm, ym] = at((i + .5) / n); K.hi(c, [[xm - 5, ym + th * .5], [xm - 6, ym + th + ls[i] * .55]], 5, '#fffdf2', .8); }
    return sh;
  };
  const candle = (c, x, y, w, h, seed, o = {}) => {
    const r = Rng(seed), T = y - h, b = h * (o.bend || 0), X = t => x + b * t * t, sh = S([[x - w * .56, y], [X(.5) - w * .5, y - h * .5], [X(1) - w * .5, T + 4], [X(1) + w * .5, T + 6], [X(.5) + w * .5, y - h * .5], [x + w * .56, y], [x, y + w * .16]]);
    G(c, sh, o.cols || WAX, { seed, w: 8, size: w * .3, ang: 1.57, tone: (px, py) => .7 - (px - X((y - py) / h)) / w * .55 + smooth(h * .45, 0, py - T) * .3, sh: .3 });
    for (const [k, l, z] of [[-.36, r.r(.35, .6), .14], [.05, r.r(.18, .34), .12], [.38, r.r(.3, .7), .14]]) { const dx = X(1) + k * w, L = Math.min(h * l, w * 1.7), d = S([[dx - w * z, T + 4], [dx + w * z, T + 4], [dx + w * z * .8 - b * l, T + L * .7], [dx - b * l, T + L], [dx - w * z * .9 - b * l, T + L * .7]]); G(c, d, WAX, { seed: seed + 3, w: 4, size: 7, base: .86, sh: .2 }); }
    G(c, ell(X(1), T + 2, w * .53, w * .17), WAX, { seed: seed + 1, w: 6, size: 7, base: .95, gx: .05, gy: 0, sh: .1 }); K.line(c, [[X(1) - w * .26, T + 5], [X(1), T + w * .09], [X(1) + w * .28, T + 4]], 5, { col: '#c98a4c' });
    ink(c, spline([[X(1), T + 2], [X(1) + 2, T - 11], [X(1) - 3, T - 21]]), 7, { t0: 0, t1: .4 }); return [X(1), T - 14];
  };

  // ---- legs: velvet wound on wire, a jet bead for a knee, a hat-pin dipped in tallow
  const LF = [3.7, 3.1, 3.2, 3.7], LT = [5.8, 4.9, 5, 5.9];
  const HIP = [[-1.95, 2.1], [-1.3, 1.95], [-.75, 1.95], [-.35, 2.15]], FOOT = [[-6.4, 0], [-4.3, 0], [2.5, 0], [5.3, 0]];
  const ik = (H, F, a, b) => { let dx = F[0] - H[0], dy = F[1] - H[1], d = clamp(Math.hypot(dx, dy), Math.abs(a - b) + .05, a + b - .02); const l = Math.hypot(dx, dy) || 1; dx /= l; dy /= l; const m = (a * a - b * b + d * d) / (2 * d), h = Math.sqrt(Math.max(0, a * a - m * m)), s = dx > 0 ? 1 : -1; return [H[0] + dx * m - dy * h * s, H[1] + dy * m + dx * h * s]; };
  const leg = (i, far) => {
    const n = (far ? 'far' : 'near') + i, C = far ? FAR : JET, a = LF[i] * P, b = LT[i] * P, H = [HIP[i][0] + (far ? .25 : 0), HIP[i][1] + (far ? .12 : 0)], F = [FOOT[i][0] * (far ? .84 : 1) + (far ? .2 : 0), 0], N = ik(H, F, LF[i], LT[i]), rot = (A, D) => Math.atan2(D[0] - A[0], A[1] - D[1]) * 57.2958, W = i === 0 ? 1.12 : 1;
    const femur = { n: n + 'a', b: [-46, -40, 46, a + 40], p: [0, 0], at: [H[0] * P, -H[1] * P], r: rot(H, N), d: c => {
      const sh = S([[-19 * W, -14], [19 * W, -14], [27 * W, a * .3], [20 * W, a * .75], [15 * W, a + 8], [-15 * W, a + 8], [-20 * W, a * .75], [-27 * W, a * .3]]);
      G(c, sh, C, { seed: i + 3, w: 9, size: 13, ang: 1.2, tone: x => .5 - x / 50 }); if (!far) { for (const t of [.2, .27, .34, .72, .78]) yarn(c, spline([[-26 * W, a * t - 5], [0, a * t + 6], [26 * W, a * t - 5]]), 10, t > .5 ? '#e0bd86' : '#5b3a58', { seed: t * 90, edge: .8 }); K.hi(c, [[-13, a * .4], [-11, a * .66]], 5, '#f0b48c', .7); }
      const r = Rng(i + 5); for (let k = 0; k < 13; k++) { const y = a * r.r(.1, .95), s = k % 2 ? 1 : -1; ink(c, spline([[s * 20 * W, y], [s * 32 * W, y + 5], [s * 41 * W, y + 15]]), 5, { t0: 0, t1: .8, seed: k }); } } };
    const tibia = { n: n + 'b', b: [-60, -50, 60, b + 6], p: [0, 0], at: [N[0] * P, -N[1] * P], r: rot(N, F), d: c => {
      const m = y => Math.sin(y / b * 3.14) * -13, e = [], g = []; for (let k = 0; k <= 12; k++) { const u = k / 12, y = u * b, w = (lerp(17, 10, u) + (u > .55 ? 7 * smooth(.55, .66, u) : 0)) * W * (u > .72 ? 1 - smooth(.72, 1, u) * .93 : 1); e.push([m(y) - w, y]); g.push([m(y) + w, y]); }
      const sh = [...spline(e), ...spline(g).reverse()]; G(c, sh, C, { seed: i + 8, w: 8, size: 11, ang: 1.5, tone: (x, y) => .52 - (x - m(y)) / 34, in: () => {
        const y0 = b * .6, q = [[-70, b + 40], [-70, y0 + 34], [-15, y0 + 8], [-9, y0 - 14], [-2, y0 + 10], [5, y0 - 34], [12, y0 + 6], [18, y0 - 8], [70, y0 + 20], [70, b + 40]]; G(c, spline(q), far ? ['#3a2430', '#5c3e3c', '#86634e', '#a98762', '#cfae80'] : WAX, { seed: 5, w: 6, size: 10, ang: 1.5, tone: x => .78 - (x + 5) / 44, sh: .1 }); } }); outline(c, sh, 8, { seed: 4 });
      const r = Rng(i + 9); for (let k = 0; k < 10; k++) { const y = b * r.r(.1, .56), s = k % 2 ? 1 : -1; ink(c, spline([[m(y) + s * 14, y], [m(y) + s * 25, y + 8], [m(y) + s * 31, y + 22]]), 4.5, { t0: 0, t1: .8, seed: k }); }
      if (!far) K.hi(c, [[m(b * .3) - 5, b * .16], [m(b * .3) - 5, b * .46]], 5, '#e8a884', .6);
      const kn = ell(0, 0, 30 * W, 28 * W); G(c, kn, C, { round: 1, seed: 2, w: 8, size: 12 }); if (!far) { G(c, S([[-27, -10], [-16, -30], [4, -34], [24, -22], [27, -4], [18, 6], [14, 26], [8, 36], [4, 18], [-4, 4], [-10, 16], [-15, 18], [-19, 2]]), WAX, { seed: i + 2, w: 6, size: 9, base: .85 }); K.hi(c, [[-13, -20], [2, -25]], 5); } } };
    return [femur, tibia];
  };
  for (const i of [3, 2, 1, 0]) leg(i, 1).forEach(add);
  // ---- the pincushion: centre (1.95, 2.95), candles behind the wax first
  const AX = 1.95 * P, AY = -2.95 * P, RX = 372, RY = 286;
  const CAN = [[-.98, 62, 250, -.1], [-.62, 74, 330, -.05], [-.2, 84, 395, 0], [.2, 66, 300, .03], [.52, 76, 352, .08], [.88, 60, 236, .14], [1.18, 50, 170, .22]];
  CAN.forEach(([a, w, h, bend], i) => { const x = AX + Math.sin(a) * RX * .8, y = AY - Math.cos(a) * RY * .72, r = -a * 26; add({ n: 'c' + i, b: [-w - 40, -h - 46, w + 60, 26], p: [0, 0], at: [x, y], r, d: c => candle(c, 0, 0, w, h, i * 5 + 3, { bend }) }); });
  add({ n: 'bulb', b: [AX - 420, AY - 330, AX + 440, AY + 330], p: [AX, AY], d: c => {
    const sh = S([[AX - 355, AY + 40], [AX - 330, AY - 120], [AX - 200, AY - 240], [AX, AY - 284], [AX + 210, AY - 250], [AX + 345, AY - 120], [AX + 392, AY + 30], [AX + 330, AY + 170], [AX + 170, AY + 262], [AX - 40, AY + 272], [AX - 230, AY + 206], [AX - 325, AY + 130]]);
    const seams = []; for (const [k, b] of [[-.98, 0], [-.6, .1], [-.14, .2], [.34, .2], [.74, .1]]) { const p = []; for (let j = 0; j <= 14; j++) { const v = j / 14 * 2 - 1; p.push([AX + 20 + k * RX * Math.sqrt(Math.max(0, 1 - v * v * .94)) + v * v * 24, AY + v * RY]); } seams.push(spline(p)); }
    G(c, sh, VELVET, { seed: 4, w: 14, size: 34, n: .12, tone: (x, y) => { let d = 1e9; for (const s of seams) for (let j = 0; j < s.length; j += 9) d = Math.min(d, Math.hypot(s[j][0] - x, s[j][1] - y)); return .62 - (x - AX) / RX * .2 - (y - AY) / RY * .3 - smooth(56, 0, d) * .28; }, flow: (x, y) => 1.57 + (x - AX) / RX * (y - AY) / RY * .9, in: () => {
      for (const s of seams) { ink(c, s, 13, { t0: .1, t1: .1 }); K.stitch(c, s.map(([x, y]) => [x + 15, y]), 30, 15, 5, '#c79a86'); }
      const r = Rng(8); for (let i = 0; i < 150; i++) { const x = AX + r.r(-350, 370), y = AY + r.r(-120, 260); ink(c, [[x, y], [x + r.r(-4, 4), y + r.r(10, 22)]], 3, { col: r.p(['#8f5a70', '#0d0714', '#5a3854']), a: .5, t1: .8 }); }
    } });
    // the hourglass, worked in satin stitch the colour of a coal
    const hx = AX - 86, hy = AY + 112, hg = K.poly([[hx - 66, hy - 78], [hx + 66, hy - 84], [hx + 14, hy], [hx + 70, hy + 76], [hx - 58, hy + 84], [hx - 12, hy + 2]], 4, 1.5, 20); G(c, hg, EMBER, { seed: 3, w: 9, size: 12, ang: 0, base: .56, in: () => { for (let i = 0; i < 24; i++) ink(c, [[hx - 80, hy - 86 + i * 7.4], [hx + 80, hy - 89 + i * 7.4]], 2.5, { col: '#6a1410', a: .5 }); } });
    // poured tallow
    const top = []; for (let j = 0; j <= 60; j++) { const a = lerp(-1.36, 1.44, j / 60); top.push([AX + Math.sin(a) * (RX + 8), AY - Math.cos(a) * (RY + 14)]); } pour(c, top, 74, [44, 128, 34, 176, 62, 214, 30, 118, 44, 156, 26, 70], 6, 10);
    for (const [x, y, q] of [[AX + 306, AY + 96, 0], [AX + 240, AY + 170, 1]]) { ink(c, [[x, y], [x + 60, y + 34 + q * 20]], 9, { t0: 0, t1: 0 }); G(c, ell(x + 66, y + 38 + q * 20, 19, 18), K.CREAM, { round: 1, w: 6 }); }   // forgotten pearl pins
  } });
  add({ n: 'cracks.glow', b: [AX - 400, AY - 160, AX + 410, AY + 300], p: [AX, AY], g: 0, d: c => { const r = Rng(6); for (const [k, v0, v1, W] of [[-.98, -.1, .6, 13], [-.14, -.25, .86, 20], [.34, .05, .8, 15], [.74, -.3, .55, 19]]) { const p = []; for (let j = 0; j <= 11; j++) { const v = lerp(v0, v1, j / 11); p.push([AX + 20 + k * RX * Math.sqrt(1 - v * v * .94) + v * v * 24 + (j % 2 ? 1 : -1) * r.r(4, 11), AY + v * RY]); } const s = [p]; for (const j of [3, 6, 8]) { const [x, y] = p[j], d = j % 2 ? 1 : -1; s.push([[x, y], [x + d * r.r(24, 36), y + r.r(-4, 16)], [x + d * r.r(48, 74), y + r.r(10, 36)]]); } s.forEach((q, i) => { const e = K.poly ? q : q, w = i ? W * .55 : W; ink(c, e, w * 3.2, { col: '#ff5a1c', a: .22, t0: .4, t1: .5 }); ink(c, e, w * 1.5, { col: '#e8501c', a: 1, t0: .4, t1: .6 }); ink(c, e, w, { col: '#ff9c34', t0: .4, t1: .6 }); ink(c, e, w * .45, { col: '#fff2ba', t0: .5, t1: .7 }); }); } } });
  for (const [i, x, y, w, h, b] of [[7, -214, -196, 66, 128, -.14], [8, 112, -230, 78, 164, .04], [9, 268, -140, 58, 96, .2]]) add({ n: 'c' + i, b: [-w - 40, -h - 46, w + 60, 46], p: [0, 0], at: [AX + x, AY + y], r: -x * .06, d: c => { const p = ell(0, 6, w * .95, w * .34, 0, 14, .06, i); G(c, p, WAX, { seed: i, w: 7, size: 10, base: .8 }); candle(c, 0, 0, w, h, i * 5 + 3, { bend: b }); } });

  // ---- waist and shoulders, then the two near forelegs over them
  add({ n: 'thorax', b: [-430, -470, 30, -150], p: [-200, -310], d: c => { G(c, ell(-20, -318, 58, 56), JET, { round: 1, w: 9, seed: 6 }); const s = S([[-390, -300], [-350, -400], [-230, -448], [-100, -416], [-34, -330], [-70, -230], [-190, -180], [-320, -204]]); G(c, s, VELVET, { seed: 9, w: 12, size: 24, base: .56, in: () => { for (const k of [0, 1, 2]) K.stitch(c, spline([[-330 + k * 92, -430], [-306 + k * 88, -320], [-330 + k * 86, -190]]), 26, 13, 5, '#c79a86'); } }); for (const y of [0, 1, 2]) K.btn(c, -92 - y * 82, -392 + Math.abs(y - 1) * -6 + 14, 19, JET, { seed: y, w: 5 }); } });
  for (const i of [3, 2, 1, 0]) leg(i, 0).forEach(add);

  // ---- the head. Local origin: centre of the mask
  const HX = -2.62 * P, HY = -2.9 * P, h = q => add({ ...q, p: q.p || [0, 0], at: [HX + (q.p || [0, 0])[0], HY + (q.p || [0, 0])[1]] });
  // lace: scalloped hem, net, little rosettes
  const lace = (c, sh, hem, seed, sc = 1) => { fill(c, sh, '#120b18', .95); clipTo(c, sh, () => { for (let d = -700; d < 900; d += 17 * sc) { ink(c, [[d, -500], [d + 500, 500]], 2.2, { col: '#6d5268', a: .6, t0: 0, t1: 0 }); ink(c, [[d + 500, -500], [d, 500]], 2.2, { col: '#6d5268', a: .6, t0: 0, t1: 0 }); } }); outline(c, sh, 9, { seed }); for (const [x, y, r] of hem) { fill(c, blob(x, y, r, r, 12, .03), '#120b18'); const o = blob(x, y, r * .92, r * .92, 12, .02); ink(c, [...o, o[0]], 6, { closed: true }); ink(c, [...o, o[0]], 3, { col: '#a98698', closed: true, a: .9 }); for (let k = 0; k < 6; k++) fill(c, blob(x + Math.cos(k * 1.047) * r * .5, y + Math.sin(k * 1.047) * r * .5, r * .15, r * .15, 6), '#c9a6ae'); fill(c, blob(x, y, r * .17, r * .17, 6), '#e6c8c0'); } };
  h({ n: 'veil', b: [-130, -330, 430, 330], p: [20, -250], m: 'sway', a: 2.2, s: 1.5, d: c => { const sh = S([[-90, -240], [20, -312], [150, -276], [262, -150], [330, 10], [388, 170], [340, 236], [262, 250], [196, 288], [128, 262], [60, 200], [10, 60]]), hem = [[386, 176, 27], [350, 226, 27], [300, 254, 27], [246, 278, 27], [190, 292, 27], [136, 272, 26], [90, 234, 25]]; lace(c, sh, hem, 5); for (const p of [[[60, -270], [190, -120], [286, 170]], [[20, -240], [130, -40], [186, 230]], [[110, -286], [250, -110], [346, 130]]]) { ink(c, spline(p), 13, { col: '#0a0610', a: .7 }); ink(c, spline(p.map(([x, y]) => [x - 9, y + 1])), 5, { col: '#94707f', a: .75 }); } } });
  // a ruff of pleated black-edged linen
const ruff = c => { const r = Rng(3); for (let k = 0; k < 15; k++) { const i = k % 2 ? 14 - (k >> 1) : k >> 1, a = lerp(3.05, -.35, i / 14), x0 = 24 + Math.cos(a) * 70, y0 = 92 + Math.sin(a) * 60, L = 128 + r.r(-8, 8), x1 = 24 + Math.cos(a) * (70 + L), y1 = 92 + Math.sin(a) * (52 + L), nx = -Math.sin(a), ny = Math.cos(a), s = S([[x0 - nx * 14, y0 - ny * 14], [x1 - nx * 32, y1 - ny * 32], [x1 + Math.cos(a) * 14, y1 + Math.sin(a) * 14], [x1 + nx * 32, y1 + ny * 32], [x0 + nx * 14, y0 + ny * 14]]); G(c, s, ['#4a3450', '#80627a', '#b8979c', '#e3c9bb', '#fbeede'], { seed: k, w: 7, size: 13, ang: a, base: .5, tone: (x, y) => .58 + ((x - x0) * nx + (y - y0) * ny) / 70 - (x - 24) / 900 }); ink(c, spline([[x1 - nx * 30, y1 - ny * 30], [x1 + Math.cos(a) * 14, y1 + Math.sin(a) * 14], [x1 + nx * 30, y1 + ny * 30]]), 11, { col: '#1a1020' }); } };
  h({ n: 'ruff', b: [-220, -40, 270, 290], p: [30, 130], d: ruff });
  for (const [n, x, s, k] of [['fangb', 34, 1, .7], ['fanga', -66, -1, .76]]) h({ n, b: [x - 60, 130, x + 70, 400], p: [x, 176], d: c => { c.translate(x, 176); c.scale(k, k); const sh = S([[-30, -20], [28, -22], [36, 40], [30, 104], [4, 160], [-34, 200], [-20, 150], [-26, 100], [-38, 40]]); G(c, sh, JET, { seed: 5, w: 9, size: 13, base: .55 }); clipTo(c, sh, () => G(c, S([[-60, 230], [-46, 120], [-20, 128], [-8, 108], [8, 126], [40, 96], [60, 230]]), K.CREAM, { seed: 2, w: 6, size: 9, base: .7 })); outline(c, sh, 9); K.hi(c, [[-17, 8], [-14, 72]], 6, '#f0b48c', .8); } });
  const MASK = S([[-6, -196], [-92, -218], [-158, -160], [-178, -60], [-168, 40], [-132, 128], [-78, 196], [-34, 218], [18, 196], [92, 134], [146, 46], [164, -60], [150, -158], [86, -216]]);
  const face = c => {
    G(c, MASK, PORC, { seed: 7, w: 12, size: 26, n: .07, tone: (x, y) => .93 - Math.hypot((x + 60) / 250, (y + 60) / 330) * .62, sh: .38, in: () => {
      for (const p of [[[150, -150], [96, -120], [110, -84], [80, -70]], [[-160, 40], [-128, 50], [-120, 84]], [[96, -120], [70, -136]]]) ink(c, spline(p), 4.5, { col: '#6a465c', a: .85 });
    } });
    for (const x of [-94, 54]) { const e = ell(x, -8, 40, 54, 0, 22); fill(c, e, '#140b18'); outline(c, e, 8); }
  };
  // tears of tallow, long dried
  const tears = c => {};
  const crown = c => { candle(c, 72, -186, 48, 84, 21, { bend: .12 }); candle(c, -92, -186, 46, 72, 23, { bend: -.12 }); candle(c, -14, -186, 58, 128, 22); const top = spline([[-166, -160], [-120, -214], [-60, -232], [0, -226], [62, -234], [120, -214], [160, -158]]); pour(c, top, 38, [40, 74, 22, 58, 26, 70, 34], 9, 9); };
  h({ n: 'mask', b: [-200, -244, 190, 240], d: c => { face(c); tears(c); } });
  const eyeB = (c, r) => { fill(c, ell(0, 0, r * .92, r * 1.4, 0, 20), '#ffb04a'); fill(c, ell(0, 0, r * .66, r * 1.1, 0, 20), '#fff3cf'); };
  h({ n: 'eyes.glow', b: [-190, -120, 160, 110], g: 0, d: c => { glow(c, -92, -8, 92, '#ff8a2c', .75); glow(c, 58, -8, 92, '#ff8a2c', .75); } });
  h({ n: 'eye1', b: [-124, -50, -60, 34], p: [-92, -8], m: 'eye', a: .07, d: c => { c.translate(-92, -8); eyeB(c, 26); } });
  h({ n: 'eye2', b: [26, -50, 90, 34], p: [58, -8], m: 'eye', a: .07, d: c => { c.translate(58, -8); eyeB(c, 25); } });
  h({ n: 'brow', b: [-140, -170, 120, -90], p: [-14, -128], d: c => { for (const [x, y, r] of [[-112, -124, 12], [-60, -144, 15], [28, -146, 15], [84, -128, 12]]) { fill(c, blob(x, y, r + 5, r + 5, 10), '#140b18'); G(c, blob(x, y, r, r, 10), EMBER, { round: 1, w: 3, size: 5, seed: 3 }); fill(c, blob(x - r * .3, y - r * .3, r * .3, r * .3, 7), '#fffbe8'); } } });
  // phase 2: the glaze splits. phase 3: a cheek falls in and the fire behind it shows
  h({ n: 'crack', b: [-190, -220, 190, 230], d: c => { clipTo(c, MASK, () => { for (const p of [[[20, -220], [6, -150], [40, -110], [22, -72]], [[40, -110], [92, -100], [128, -50], [170, -44]], [[70, 44], [96, 92], [70, 128], [92, 170]], [[-176, -30], [-140, -20], [-132, 40], [-160, 70]]]) { ink(c, spline(p), 11, { t0: .1, t1: .5 }); ink(c, spline(p.map(([x, y]) => [x + 6, y + 3])), 4, { col: '#fffaf0', a: .8 }); } }); } });
  h({ n: 'hole', b: [-30, -230, 200, 230], d: c => { clipTo(c, MASK, () => { const s = K.poly([[96, -230], [70, -170], [100, -128], [62, -84], [118, -58], [104, 30], [132, 60], [82, 96], [96, 150], [190, 170], [200, -230]], 5, 3, 22); fill(c, s, '#1a0a14'); G(c, S([[210, -160], [140, -130], [128, -40], [150, 40], [130, 100], [210, 140]]), EMBER, { seed: 4, w: 0, size: 16, tone: x => .2 + (x - 120) / 130 }); outline(c, s, 10, { seed: 2 }); ink(c, s.map(([x, y]) => [x - 6, y + 2]).slice(0, Math.floor(s.length * .62)), 5, { col: '#fffaf0', a: .7 }); }); outline(c, MASK, 12, { seed: 9 }); } });
  h({ n: 'crown', b: [-215, -350, 215, -60], p: [0, -190], d: crown });
  K.cast(B, P, parts);

  // ---- loose things
  sprite(B + '.flame', 130, 230, P, .5, 20 / 230, c => { glow(c, 65, 150, 62, '#ff9a3c', .55); K.flame(c, 65, 212, 170, { cols: ['#d8551c', '#ff9430', '#ffc655', '#fff0ae', '#ffffff'], w: 6 }); }, 3);
  sprite('shot/wickwidow_tear', 260, 130, 200, .5, .5, c => { const s = S([[14, 65], [90, 42], [160, 22], [214, 26], [246, 65], [214, 104], [160, 108], [90, 88]]); G(c, s, WAX, { seed: 3, w: 11, size: 16, base: .75, tone: (x, y) => .5 + x / 420 - (y - 65) / 180 }); fill(c, blob(196, 70, 24, 22, 10, .05), '#ff9a3c', .85); fill(c, blob(200, 70, 12, 11, 8, .05), '#fff3c0'); K.hi(c, [[110, 48], [170, 34]], 9); }, 4);
  sprite('shot/wickwidow_pool', 420, 130, 150, .5, 26 / 130, c => { const s = S([[16, 104], [44, 80], [96, 72], [150, 78], [204, 66], [270, 76], [330, 70], [384, 84], [404, 106], [370, 118], [210, 122], [50, 118]]); G(c, s, WAX, { seed: 6, w: 10, size: 13, base: .8, gy: .1, ang: 0 }); for (const [x, r] of [[96, 13], [230, 17], [326, 11]]) { const e = ell(x, 90, r, r * .7); ink(c, [...e, e[0]], 5, { closed: true, col: '#7d4a34' }); K.hi(c, [[x - r * .5, 86], [x, 82]], 4); } }, 4);
  sprite('shot/wickwidow_pillar', 220, 1000, 150, .5, 20 / 1000, c => { const mk = (w, H, n) => { const l = [], r = []; for (let i = 0; i <= n; i++) { const u = i / n, k = w * (1 - Math.pow(u, 2.2)) * (.8 + .2 * Math.sin(i * 2.4 + w)), m = Math.sin(u * 6 + w) * 12 * u; l.push([110 + m - k, 980 - u * H]); r.push([110 + m + k * (.85 + .3 * (i % 2)), 980 - u * H + (i % 2 ? 18 : 0)]); } return spline([...l, ...r.reverse()], true); }; const s = mk(84, 950, 11); G(c, s, ['#7a1c14', '#c8401c', '#f06a20', '#ff9a34', '#ffc655'], { seed: 3, w: 12, size: 26, ang: 1.57, tone: (x, y) => .75 - Math.abs(x - 110) / 150 - (980 - y) / 2200, sh: 0 }); fill(c, mk(54, 800, 10), '#ffb743', .95); fill(c, mk(30, 620, 9), '#ffe58e'); fill(c, mk(13, 420, 7), '#fffbe2'); }, 5);
  sprite('shot/wickwidow_silk', 512, 64, 300, .5, .5, c => { yarn(c, spline([[-20, 28], [540, 28]]), 14, '#f1e2c4', { seed: 3, lo: .35 }); for (const [x, r] of [[128, 15], [384, 18]]) { G(c, S([[x - r, 26], [x, 26 - r], [x + r, 26], [x + r * .7, 42], [x, 58], [x - r * .7, 42]]), WAX, { round: 1, w: 5, size: 7, seed: r }); } }, 4);
  sprite('shot/wickwidow_puddle', 960, 170, P, .5, 24 / 170, c => { const top = spline([[24, 142], [90, 104], [190, 84], [300, 66], [410, 48], [520, 44], [640, 62], [760, 86], [870, 106], [936, 142]]); const s = [...top, ...spline([[930, 152], [480, 160], [30, 152]])]; G(c, s, WAX, { seed: 8, w: 12, size: 22, ang: 0, tone: (x, y) => .95 - (y - 50) / 170 - x / 2600 }); for (const [x, y, r] of [[170, 112, 18], [300, 96, 26], [690, 98, 24], [800, 118, 16]]) { const e = ell(x, y, r, r * .8); G(c, e, WAX, { round: 1, w: 6, seed: r, size: 8 }); } for (const x of [410, 500]) { fill(c, blob(x, 84, 27, 22, 10), '#140b18'); G(c, blob(x, 84, 18, 15, 10), EMBER, { round: 1, w: 4, size: 6 }); } }, 5);
  // the stroke a swing leaves on the air: a dry brush of light, thin at the tail
  sprite('shot/wickwidow_sweep', 640, 160, 200, .5, .5, c => { const r = Rng(7), s = S([[8, 80], [200, 46], [420, 22], [600, 14], [636, 80], [600, 146], [420, 138], [200, 114]]); fill(c, s, '#f6dcae', .5); outline(c, s, 7, { seed: 3 }); clipTo(c, s, () => { for (let i = 0; i < 26; i++) { const y = r.r(8, 152), x = r.r(60, 420); ink(c, spline([[x, 80 + (y - 80) * .6], [(x + 650) / 2, y], [660, y + r.r(-4, 4)]]), r.r(5, 15), { col: i % 3 ? '#fff3d8' : '#ffffff', a: r.r(.55, .95), t0: .7, t1: 0, seed: i }); } }); }, 4);
  // ---- the candle wheels of her parlour: hung on a chain, and lying where she dropped them
  const IRON = ['#120d14', '#2b2029', '#4d3a40', '#7f6258', '#c99a70'];
  const wheel = (c, x, y, rx, ry, cs, seed, broken) => {
    const back = [], front = []; for (let i = 0; i <= 24; i++) { const a = i / 24 * Math.PI; back.push([x - Math.cos(a) * rx, y - Math.sin(a) * ry]); front.push([x - Math.cos(a) * rx, y + Math.sin(a) * ry]); }
    ink(c, back, 40, { t0: 0, t1: 0, col: '#0d0910' }); ink(c, back, 24, { t0: 0, t1: 0, col: '#33262c' });
    for (const a of [.5, 1.35, 2.2]) { const dx = Math.cos(a) * rx, dy = Math.sin(a) * ry; ink(c, [[x - dx, y - dy], [x + dx, y + dy]], 24, { t0: 0, t1: 0, col: '#0d0910' }); ink(c, [[x - dx, y - dy - 2], [x + dx, y + dy - 2]], 11, { t0: 0, t1: 0, col: '#4d3a40' }); }
    G(c, ell(x, y + 4, 52, 34), IRON, { round: 1, seed, w: 9, size: 10 });
    cs.forEach(([a, h, b], i) => { if (Math.sin(a) < 0) candle(c, x + Math.cos(a) * rx, y + Math.sin(a) * ry + 4, 44, h, seed + i, { bend: b }); });
    const band = [...front, ...front.map(([px, py]) => [px, py + 44]).reverse()]; G(c, band, IRON, { seed: seed + 5, w: 11, size: 14, ang: 0, tone: (px, py) => .62 - (px - x) / rx * .22 - Math.abs(px - x) / rx * .12, sh: .3 });
    for (let i = 1; i < 8; i++) { const [px, py] = front[i * 3]; G(c, ell(px, py + 22, 9, 10), IRON, { round: 1, w: 4, size: 5, seed: i }); } K.stitch(c, front.map(([px, py]) => [px, py + 36]), 26, 12, 4, '#a07a5c');
    cs.forEach(([a, h, b], i) => { if (Math.sin(a) >= 0) { const px = x + Math.cos(a) * rx, py = y + Math.sin(a) * ry; G(c, S([[px - 44, py - 2], [px, py - 14], [px + 44, py - 2], [px + 40, py + 14], [px + 22, py + 18], [px + 16, py + 58 + i * 7], [px + 4, py + 18], [px - 14, py + 20], [px - 22, py + 44], [px - 34, py + 14]]), WAX, { seed: i + 4, w: 7, size: 10, base: .8 }); candle(c, px, py + 2, 46, h, seed + i * 3, { bend: b }); } });
  };
  sprite(B + '.wheel', 760, 760, P, .5, 10 / 760, c => {
    for (let i = 0; i < 9; i++) { const y = 26 + i * 30, e = i % 2 ? ell(380, y, 8, 21) : ell(380, y, 15, 21); ink(c, [...e, e[0]], 15, { closed: true, col: '#0d0910' }); ink(c, [...e, e[0]], 6, { closed: true, col: '#7f6258' }); }
    for (const [x, y] of [[96, 560], [664, 560], [300, 622], [470, 505]]) { ink(c, spline([[380, 296], [(380 + x) / 2 + (x - 380) * .06, (296 + y) / 2 - 14], [x, y]]), 17, { t0: 0, t1: 0, col: '#0d0910' }); ink(c, spline([[378, 296], [(380 + x) / 2 + (x - 380) * .06 - 2, (296 + y) / 2 - 16], [x - 2, y]]), 7, { t0: 0, t1: 0, col: '#8f6c58' }); }
    G(c, ell(380, 292, 30, 26), IRON, { round: 1, w: 8, size: 9, seed: 3 }); wheel(c, 380, 570, 290, 70, [[-2.3, 78, 0], [-.85, 92, .04], [3.02, 104, -.05], [2.1, 132, .02], [1.1, 116, -.03], [.1, 96, .06]], 7);
  }, 4);
  sprite(B + '.wreck', 900, 520, P, .5, 24 / 520, c => {
    for (const [x, y, w, h, a, s] of [[196, 486, 58, 172, 1.2, 3], [716, 490, 56, 146, -1.3, 8]]) { c.save(); c.translate(x, y); c.rotate(a); candle(c, 0, 0, w, h, s); c.restore(); }
    for (const [x0, x1, x2, s] of [[250, 262, 300, 2], [640, 628, 596, 5]]) { const p = spline([[x0, 494], [x1, 340], [x2, 150]]); ink(c, p, 50, { t0: 0, t1: 0, col: '#0d0910' }); ink(c, p, 31, { t0: 0, t1: 0, col: '#4d3a40' }); ink(c, p.map(([x, y]) => [x - 8, y]), 7, { t0: .1, t1: .1, col: '#a07a5c' }); }
    wheel(c, 450, 112, 330, 46, [], 11); G(c, S([[118, 86], [260, 66], [450, 58], [640, 66], [786, 88], [770, 120], [690, 112], [672, 168], [640, 112], [520, 118], [500, 214], [474, 120], [330, 116], [306, 176], [280, 112], [180, 120], [164, 150], [140, 114]]), WAX, { seed: 9, w: 9, size: 15, base: .74, gy: .2 });
    for (let i = 0; i < 6; i++) { const x = 392 + i * 34, y = 486 - Math.abs(i - 2) * 7, e = i % 2 ? ell(x, y, 22, 9, .2) : ell(x, y, 21, 15, -.2); ink(c, [...e, e[0]], 14, { closed: true, col: '#0d0910' }); ink(c, [...e, e[0]], 6, { closed: true, col: '#7f6258' }); }
    G(c, S([[330, 500], [400, 470], [470, 478], [540, 466], [600, 500]]), WAX, { seed: 3, w: 8, size: 11, base: .6 });
  }, 4);
  sprite('face/wickwidow', 300, 300, 200, .5, .5, c => { trace(c, ell(150, 150, 140, 140)); c.closePath(); c.clip(); c.translate(150, 172); c.scale(.55, .55); lace(c, S([[-330, -330], [330, -330], [330, 330], [-330, 330]]), [], 5); ruff(c); face(c); tears(c); for (const [x, y, r] of [[-112, -124, 12], [-60, -144, 15], [28, -146, 15], [84, -128, 12]]) { fill(c, blob(x, y, r + 5, r + 5, 10), '#140b18'); G(c, blob(x, y, r, r, 10), EMBER, { round: 1, w: 3, size: 5, seed: 3 }); } for (const x of [-92, 58]) { c.save(); c.translate(x, -8); eyeB(c, 26); c.restore(); } crown(c); for (const [x, y, s] of [[-14, -306, 76], [-100, -250, 56], [82, -262, 60]]) K.flame(c, x, y, s, { cols: ['#d8551c', '#ff9430', '#ffc655', '#fff0ae', '#ffffff'], w: 7 }); }, 4);
}
