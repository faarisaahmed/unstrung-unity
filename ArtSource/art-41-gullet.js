// Gullet, the Cistern Leviathan: a deep-water thing made of what the evening gowns left behind. Whalebone jaws, a cage of corset stays with
// nothing in it, torn silk for fins, and one lit glass float on a stalk. Head parts share one space: 160 px per unit, centre 0,0, facing left.
{
  const K = window.K20, { S, G, ell } = K, B = 'boss/gullet', r0 = Rng(5);
  const VEL = ['#0f0820', '#211338', '#3a2152', '#5d3a6e', '#94698f'], SAT = ['#57405f', '#937685', '#c9ad9f', '#ecd9bd', '#fdf3dc'], BONE = ['#6b5268', '#a98b85', '#dcc5a4', '#f6e8ca', '#fffbee'], TUL = ['#171038', '#2a2658', '#474a86', '#7d88b8'], SILK = ['#10061a', '#331038', '#6a2456', '#a8507a', '#e8a4ac'];
  const pearl = (c, x, y, r, stage = 0, w = 5) => { const s = blob(x, y, r, r, 12, .015, 3); G(c, s, stage > 2 ? ['#3a1f7a', '#7a4fc8', '#b48cf4', '#e6d2ff', '#ffffff'] : ['#3f6f90', '#7fb8c4', '#c2e9e4', '#f2fff6', '#ffffff'], { round: 1, w, sh: .25, size: Math.max(5, r * .5) }); K.hi(c, [[x - r * .5, y - r * .1], [x - r * .2, y - r * .55]], r * .22); };
  const thread = (c, p, w, col, o) => yarn(c, spline(p), w, col, o);
  const B10ell = (x, y, a, b, t0, t1) => spline([...Array(16)].map((_, i) => { const t = lerp(t0, t1, i / 15); return [x + Math.cos(t) * a, y + Math.sin(t) * b]; }));
  // ---- figure drawing: limbs and tongues of cloth as tapering tubes, lit from the upper left, with one hard shadow plane
  const tube = (pts, ws, o = {}) => {
    const q = spline(pts, false, o.step || 4), n = q.length, L = [0]; for (let i = 1; i < n; i++) L.push(L[i - 1] + Math.hypot(q[i][0] - q[i - 1][0], q[i][1] - q[i - 1][1])); const T = L[n - 1] || 1, R = Rng(o.seed || 1);
    const at = u => { const t = clamp(u) * (ws.length - 1), i = Math.min(ws.length - 2, Math.floor(t)), f = t - i; return lerp(ws[i], ws[i + 1], f * f * (3 - 2 * f)) / 2; };
    const e = q.map((p, i) => { const A = q[Math.max(0, i - 1)], D = q[Math.min(n - 1, i + 1)], d = Math.hypot(D[0] - A[0], D[1] - A[1]) || 1, u = L[i] / T; return { x: p[0], y: p[1], nx: (D[1] - A[1]) / d, ny: -(D[0] - A[0]) / d, w: at(u), u, a: Math.atan2(D[1] - A[1], D[0] - A[0]) }; });
    const side = s => e.map((p, i) => { const j = o.rag ? (n1(L[i] / (o.rl || 13) + s * 40 + (o.seed || 1) * 9) - .42) * o.rag * Math.min(1, p.w / 12) : 0; return [p.x + p.nx * s * (p.w + j), p.y + p.ny * s * (p.w + j)]; });
    const cap = (p, s) => { if (p.w < 4) return []; const o = []; for (let k = 1; k < 7; k++) { const a = k / 7 * 3.1416, X = Math.cos(a), Y = Math.sin(a) * s; o.push([p.x + (p.nx * X + Math.cos(p.a) * Y) * p.w, p.y + (p.ny * X + Math.sin(p.a) * Y) * p.w]); } return o; };
    const l = side(1), r = side(-1), sh = [...l, ...(o.flat ? [] : cap(e[n - 1], 1)), ...r.slice().reverse(), ...(o.flat ? [] : cap(e[0], -1).reverse())], few = e.filter((_, i) => i % 5 === 0 || i === n - 1);
    const near = (x, y) => { let m = 1e9, b = few[0]; for (const p of few) { const d = (x - p.x) ** 2 + (y - p.y) ** 2; if (d < m) { m = d; b = p; } } return b; };
    return { sh, e, l, r, near, line: (v, a = 0, b = 1) => e.filter(p => p.u >= a && p.u <= b).map(p => [p.x + p.nx * p.w * v, p.y + p.ny * p.w * v]) };
  };
  const LX = -.6, LY = -.8;
  // paint a tube: t0 -> t1 is its base tone from root to tip
  const limb = (c, t, cols, o = {}) => {
    const { t0 = .5, t1 = .5, form = .3, w = 10, sh = .4, cut = .3, seed = 3, size = 16, n = .12, sc = '#1c0a3c' } = o;
    paint(c, t.sh, { cols, size, seed, alpha: .8, flow: (x, y) => t.near(x, y).a, bend: .2, tone: (x, y) => { const p = t.near(x, y), s = clamp(((x - p.x) * p.nx + (y - p.y) * p.ny) / (p.w || 1), -1, 1); return lerp(t0, t1, p.u) + form * s * (p.nx * LX + p.ny * LY) + (n2(x / 24 + seed, y / 21) - .5) * n + (o.fold ? o.fold(p.u, s) : 0); } });
    clipTo(c, t.sh, () => { if (sh) { const A = [], B = []; for (const p of t.e) { const d = p.nx * LX + p.ny * LY, k = d > 0 ? -1 : 1, c0 = cut + (1 - Math.min(1, Math.abs(d) * 2.2)) * (.9 - cut) + Math.sin(p.u * 11 + seed) * .07; A.push([p.x + p.nx * k * p.w * c0, p.y + p.ny * k * p.w * c0]); B.push([p.x + p.nx * k * p.w * 1.6, p.y + p.ny * k * p.w * 1.6]); } fill(c, [...A, ...B.reverse()], sc, sh); } if (o.in) o.in(t); });
    if (w) outline(c, t.sh, w, { seed }); return t;
  };
  // a flat plane of paint over what is already there
  const plane = (c, pts, col, a = .5, close = true) => fill(c, close ? spline(pts, true) : spline(pts), col, a);
  // ---------------------------------------------------------------- the head: all beak. Long bone jaws too narrow for the teeth in them.
  const SK = ['#080a1c', '#141a38', '#28325a', '#48608a', '#93b9c8'], FN = ['#10163a', '#22306a', '#3d5c92', '#7fb0c4', '#d6f0e4'], BN = ['#54476a', '#93808e', '#d0bda6', '#f2e6cb', '#fffcf0'], PL = ['#12071c', '#30123a', '#5e2650', '#94506c', '#d79a98'];
  // a needle tooth: root, how far it reaches, how it bends
  const fang = (c, x, y, X, Y, w, bend = 0, dark = 0) => { const mx = (x + X) / 2 + (Y - y) * bend, my = (y + Y) / 2 - (X - x) * bend, t = tube([[x, y], [mx, my], [X, Y]], [w, w * .72, 2], { flat: 1 }); fill(c, t.sh, dark ? '#8d8ba8' : '#efe7d6'); clipTo(c, t.sh, () => fill(c, [...t.line(.05), ...t.line(1.3).reverse()], dark ? '#4e4f78' : '#a39aae', .85)); outline(c, t.sh, 7); };
  const maskSh = n => S(n < 3 ? [[196, -20], [172, -86], [96, -132], [6, -140], [-70, -112], [-150, -82], [-300, -64], [-450, -56], [-570, -66], [-640, -48], [-672, 2], [-664, 46], [-628, 16], [-560, 4], [-430, 8], [-290, 2], [-160, 12], [-60, 22], [50, 14], [140, 30]] : [[150, 8], [128, -52], [84, -74], [44, -50], [6, -104], [-70, -112], [-150, -82], [-300, -64], [-450, -56], [-570, -66], [-640, -48], [-672, 2], [-664, 46], [-628, 16], [-560, 4], [-430, 8], [-290, 2], [-160, 12], [-60, 22], [50, 14]]);
  const mask = n => c => {
    const s = maskSh(n); G(c, s, BN, { size: 30, seed: 7, w: 11, tone: (x, y) => .72 - x / 1500 - smooth(-70, 40, y - Math.max(0, x) * .1) * .34 + (n2(x / 60, y / 30) - .5) * .12, flow: x => x > -80 ? -.3 : .02, in: () => {
      fill(c, S([[-672, 60], [-640, -4], [-560, -22], [-430, -18], [-290, -24], [-160, -14], [-70, 0], [10, -30], [90, -44], [200, -30], [220, 80], [-300, 80]]), '#4a3560', .42);            // the under plane, one hard shadow
      fill(c, S([[-640, -46], [-560, -60], [-440, -50], [-300, -58], [-150, -76], [-60, -106], [20, -130], [90, -122], [20, -112], [-60, -86], [-150, -58], [-300, -42], [-450, -36], [-570, -44]]), '#fffdf2', .8);
      for (const q of [[[-600, -28], [-440, -22], [-260, -30], [-130, -36]], [[110, -110], [140, -70], [146, -20]]]) ink(c, spline(q), 5, { col: '#6a5470', a: .75, t0: .3, t1: .6 });
      ink(c, spline([[-624, -30], [-596, -38], [-580, -30]]), 9, { t0: .3, t1: .4 });
    } });
    // the eye is a long slot under the brow
    fill(c, S([[-112, -52], [-60, -84], [10, -92], [66, -70], [38, -42], [-30, -30], [-86, -34]]), '#0a0718'); ink(c, spline([[-140, -58], [-64, -100], [16, -108], [92, -76]]), 13, { t0: .5, t1: .5 });
    const crack = (p, w) => { ink(c, spline(p, false, 6), w + 5, { col: '#fff6de', a: .7, t0: .1, t1: .5 }); ink(c, p, w, { t0: 0, t1: .5 }); };
    if (n > 1) { crack([[-30, -138], [-14, -112], [-40, -96]], 9); crack([[-250, -66], [-262, -40], [-232, -20], [-250, 4]], 9); crack([[-232, -20], [-190, -26], [-170, -14]], 6); }
    if (n > 2) { crack([[-420, -56], [-404, -30], [-428, -10], [-416, 6]], 9); crack([[-404, -30], [-370, -34]], 6); crack([[-530, -60], [-520, -34], [-540, -14]], 7); }
  };
  const skull = c => { // gum and cheek in the dark under the bone, and the upper teeth
    for (const [x, L, w, b, dk] of [[-470, 54, 13, .1, 1], [-350, 66, 14, .1, 1], [-160, 60, 13, .1, 1], [-606, 118, 20, .14], [-530, 70, 15, .1], [-412, 150, 22, .12], [-292, 84, 17, .1], [-222, 112, 18, .1], [-100, 62, 15, .08], [-40, 44, 13, .06]]) fang(c, x, 0, x + L * .16, L, w, b, dk);
    const s = S([[214, 40], [206, -44], [120, -100], [-60, -70], [-300, -30], [-600, -20], [-560, 26], [-420, 26], [-280, 24], [-130, 40], [-10, 60], [70, 104], [150, 124], [206, 100]]); G(c, s, SK, { size: 24, seed: 3, w: 11, base: .34, ang: .1 });
  };
  const lower = spline([[180, 62], [40, 74], [-160, 78], [-380, 62], [-540, 34], [-640, -14]]);
  const jaw = c => {
    const s = S([[212, 40], [150, 40], [40, 66], [-160, 74], [-380, 58], [-540, 30], [-650, -26], [-700, -44], [-676, 22], [-590, 72], [-420, 108], [-200, 126], [20, 134], [150, 126], [216, 92]]);
    for (const [x, y, X, Y, w, b, dk] of [[-500, 44, -510, -14, 13, -.1, 1], [-260, 72, -262, 10, 13, -.1, 1], [-630, 0, -612, -190, 24, .16], [-560, 34, -556, -56, 17, .1], [-452, 54, -436, -118, 21, .14], [-340, 66, -334, -14, 16, .1], [-190, 78, -176, -44, 18, .12], [-80, 78, -76, 16, 14, .08]]) fang(c, x, y, X, Y, w, b, dk);
    G(c, s, BN, { size: 24, seed: 8, w: 11, tone: (x, y) => .6 - x / 1700 - smooth(50, 120, y) * .4, flow: () => .05, in: () => { fill(c, S([[-690, 0], [-590, 46], [-420, 82], [-200, 98], [20, 104], [230, 80], [230, 160], [-600, 160]]), '#4a3560', .5); ink(c, spline([[-660, -26], [-540, 40], [-380, 68], [-160, 84], [40, 78]]), 7, { col: '#fffcf0', a: .8, t0: .2, t1: .6 }); fill(c, S([[60, 40], [120, 90], [90, 150], [240, 150], [240, 20]]), '#141a38', .85); } });
  };
  // the web of skin in the corner of the mouth; drawn for a gape of 52 degrees, the engine opens and shuts it
  const lining = c => { const o = [168, 46], A = .4538, p = (t, r) => [o[0] - Math.cos(t * A) * r, o[1] + Math.sin(t * A) * r], e = []; for (let i = 0; i <= 24; i++) { const t = i / 12 - 1; e.push(p(t, 170 + 330 * Math.pow(Math.abs(t), 2.2) + (n1(i * 1.7) - .5) * 40)); } const sh = [o, ...spline(e, false, 5), o];
    paint(c, sh, { cols: PL, size: 24, seed: 4, layers: 4, tone: (x, y) => { const d = Math.hypot(x - o[0], y - o[1]) / 420; return .08 + d * .6 + Math.sin(Math.atan2(y - o[1], o[0] - x) * 30) * .1; }, flow: (x, y) => Math.atan2(y - o[1], x - o[0]) }); for (const t of [-.7, -.35, .02, .4, .74]) ink(c, spline([p(t * .7, 40), p(t * .9, 110), p(t, 150 + 260 * t * t)]), 6, { col: '#1a0722', a: .8, t0: .4, t1: .2 }); outline(c, sh, 9); };
  const sac = c => { // the gulper's pouch, slung from the jaw to the throat
    const s = S([[176, 96], [40, 112], [-160, 112], [-380, 92], [-470, 66], [-420, 150], [-330, 240], [-190, 306], [-30, 304], [96, 236], [168, 160]]);
    G(c, s, PL, { size: 30, seed: 6, w: 11, tone: (x, y) => .74 - (x + 480) / 1100 - smooth(120, 310, y + x * .16) * .36 + Math.sin((x + y * .5) / 26) * .06, flow: () => 1.2, in: () => { fill(c, S([[-420, 170], [-300, 220], [-140, 262], [20, 240], [190, 120], [200, 340], [-420, 340]]), '#12071c', .45); } });
    for (let i = 0; i < 6; i++) { const x = -390 + i * 88, m = -160 + (x + 160) * .7; ink(c, spline([[x, 104], [lerp(x, m, .4) - 12, 190], [m, 282 - Math.abs(m + 130) * .2]]), 6, { col: '#12071c', a: .8, t0: .1, t1: .6 }); } K.hi(c, [[-404, 120], [-366, 180], [-300, 230]], 9, '#ffd9cf', .7);
  };
  // rays with torn silk between them. R: [root, middle, tip] for each ray, front to back
  const sail = (c, R, o = {}) => { const { cut = .5, cols = FN, w = 14, seed = 2, ow = 9 } = o, sp = R.map(q => spline(q, false, 6)), m = []; const at = (q, k) => q[Math.min(q.length - 1, Math.round(k * (q.length - 1)))];
    m.push(...sp[0].filter((_, i) => i % 5 === 0 && i < sp[0].length * (1 - (typeof cut === 'number' ? cut : cut[0]) * .45))); sp.forEach((q, i) => { if (i) { const a = sp[i - 1], k = typeof cut === 'number' ? cut : cut[(i - 1) % cut.length], A = at(a, 1 - k * .45), Z = at(q, 1 - k * .75), M = at(a, 1 - k), N = at(q, 1 - k); m.push(A, [lerp(M[0], N[0], .4), lerp(M[1], N[1], .4)], [lerp(M[0], N[0], .6) + 6, lerp(M[1], N[1], .6) - 5], Z); } if (i === sp.length - 1) m.push(at(q, .9)); }); m.push(...sp[sp.length - 1].slice().reverse().filter((_, i) => i % 6 === 0)); m.push(sp[sp.length - 1][0]);
    paint(c, m, { cols, size: 22, seed, alpha: .85, tone: (x, y) => { let d = 1e9, b = 0; sp.forEach((q, i) => { for (let j = 0; j < q.length; j += 6) { const e = Math.hypot(q[j][0] - x, q[j][1] - y); if (e < d) { d = e; b = j / q.length; } } }); return .16 + b * .5 - Math.min(.16, d / 240) + (n2(x / 30, y / 30) - .5) * .14; }, flow: () => { const q = R[R.length >> 1]; return Math.atan2(q[2][1] - q[0][1], q[2][0] - q[0][0]); } }); outline(c, m, ow);
    sp.forEach((q, i) => { ink(c, q, w + 11, { t0: 0, t1: .7 }); ink(c, q, w, { col: '#c9b7a4', t0: 0, t1: .75 }); ink(c, q.map(([x, y]) => [x - 1.5, y - 2.5]), w * .4, { col: '#fffaf0', t0: .2, t1: .6 }); }); };
  const crest = c => sail(c, [[[60, -96], [200, -236], [420, -330]], [[110, -84], [330, -190], [600, -232]], [[160, -50], [340, -90], [520, -92]], [[180, -10], [290, -14], [400, 14]]], { cut: [.62, .5, .55], w: 17 });
  const fin = c => sail(c, [[[196, 60], [250, 210], [230, 400]], [[206, 64], [330, 200], [390, 350]], [[214, 60], [360, 140], [500, 220]]], { cut: [.66, .5], w: 15, seed: 5 });
  const EY = S([[-84, -50], [-44, -72], [8, -78], [44, -66], [12, -50], [-40, -42]]);
  const eye = (c, hot) => { fill(c, EY, hot ? '#e2caff' : '#d8fbf2'); clipTo(c, EY, () => fill(c, S([[-90, -44], [-30, -54], [50, -62], [50, -30], [-80, -30]]), hot ? '#9a6bea' : '#7cc4cc', .9)); };

  const parts = [
    { n: 'crest', b: [30, -350, 620, 40], p: [120, -60], d: crest, m: 'sway', a: 3, s: 2.4 }, { n: 'fin', b: [170, 30, 520, 420], p: [206, 60], d: fin, m: 'sway', a: 9, s: 3.1 },
    { n: 'sac', b: [-490, 50, 190, 320], p: [150, 46], d: sac }, { n: 'lining', b: [-360, -190, 184, 280], p: [150, 46], d: lining }, { n: 'jaw', b: [-720, -200, 226, 144], p: [150, 46], d: jaw },
    { n: 'skull', b: [-630, -110, 224, 160], d: skull }, { n: 'mask1', b: [-690, -154, 206, 56], d: mask(1) }, { n: 'mask2', b: [-690, -154, 206, 56], d: mask(2) }, { n: 'mask3', b: [-690, -154, 206, 56], d: mask(3) },
    { n: 'eye.glow', b: [-150, -170, 110, 50], p: [-20, -60], d: c => { c.save(); c.translate(-20, -60); c.rotate(-.16); c.scale(1, .62); glow(c, 0, 0, 120, '#bdf6ff', .8); c.restore(); } }, { n: 'eye', b: [-100, -90, 60, -30], p: [-20, -60], d: c => eye(c, 0), m: 'eye', a: .05 }, { n: 'eye3', b: [-100, -90, 60, -30], p: [-20, -60], d: c => eye(c, 1), m: 'eye', a: .05 },
  ];
  K.cast(B, 160, parts);
  sprite('face/gullet', 300, 300, 200, .5, .5, c => {
    const disc = blob(150, 150, 136, 136, 24, .006, 2); paint(c, disc, { cols: ['#0c2350', '#173e74', '#2a6494', '#5e9fb8', '#a8dcd8'], size: 26, seed: 3, tone: (x, y) => .62 - Math.hypot(x - 96, y - 96) / 330, flow: () => 1.4 });
    clipTo(c, disc, () => { c.save(); c.translate(196, 146); c.scale(.3, .3); c.rotate(.1); const neck = tube([[120, 0], [300, 60], [330, 300], [200, 620]], [130, 130, 120, 120], { flat: 1 }); crest(c); limb(c, neck, SK, { t0: .4, t1: .3, w: 12 }); fin(c); c.save(); c.translate(150, 46); c.rotate(-.42); c.translate(-150, -46); jaw(c); c.restore(); skull(c); mask(1)(c); eye(c, 0);
      ink(c, spline([[-20, -130], [-60, -330], [-240, -420], [-380, -300]]), 26); ink(c, spline([[-20, -130], [-60, -330], [-240, -420], [-380, -300]]), 11, { col: '#8fb0c4' }); glow(c, -384, -240, 190, '#ffd27a', .7); const g = blob(-384, -240, 64, 64, 14, .01); G(c, g, ['#b4522a', '#ec9438', '#ffcc62', '#fff0b4', '#ffffff'], { round: 1, w: 13 }); c.restore(); }); outline(c, disc, 9);
  });
  // ---------------------------------------------------------------- the body, laid out straight: 3 px to a game pixel, head end at the left, the spine at CY.
  // A back, a sail in three torn pieces, and a cage of whalebone stays with nothing in it. Gullet.Ribs() must match rib().
  const LEN = 2040, CY = 290, back = u => (13.5 - 1.5 * u) * Math.pow(Math.max(0, 1 - u), .5) * 3 + 6, rib = u => 3 * 62 * Math.pow(Math.sin(Math.PI * Math.pow(clamp((u - .07) / .6), .72)), .8);
  const bodyArt = stage => c => {
    const r = Rng(40), top = [], bot = [], sk = stage > 2 ? ['#090616', '#190f34', '#33205c', '#5f429a', '#b493e6'] : SK, fn = stage > 2 ? ['#170a34', '#2e1660', '#54309a', '#9672d0', '#e0ccff'] : FN;
    for (let x = 4; x <= LEN; x += 6) { const u = x / LEN; top.push([x, CY - back(u) + wave(x, 4096, 5, 4, 8, 40) * 2]); bot.push([x, CY + back(u) * (.9 + .16 * Math.sin(x / 20)) + wave(x, 4096, 9, 4, 8, 40) * 2]); }
    const ray = (x, h, lean) => [[x - 8, CY - 6], [x + h * lean * .3, CY - h * .6], [x + h * lean, CY - h]];
    // big, middle, small; each piece leans back and is torn deeper as the fight goes on
    const cut = [[.55, .45, .7, .5], [.72, .5, .86, .62], [.84, .7, .9, .74]][stage - 1];
    const front = [60, 128, 200, 280, 366, 452].map((x, i) => ray(x, [176, 262, 270, 232, 170, 104][i] * (stage > 1 && i === 3 || stage > 2 && i === 1 ? .6 : 1), .62)), mid = [840, 906, 976, 1050, 1126].map((x, i) => ray(x, [110, 176, 168, 128, 78][i] * (stage > 1 && i === 2 ? .55 : 1), .8)), low = [1450, 1510, 1572, 1636].map((x, i) => ray(x, [64, 104, 92, 56][i], 1));
    for (const [k, q] of [front, mid, low].entries()) sail(c, q, { cut, w: 12 - k * 2, seed: 5 + k, cols: fn, ow: 8 });
    // fins under the tail
    sail(c, [[[1310, CY], [1360, CY + 60], [1440, CY + 96]], [[1366, CY], [1440, CY + 74], [1540, CY + 128]], [[1420, CY], [1490, CY + 50], [1580, CY + 70]]], { cut, w: 9, seed: 9, cols: fn, ow: 8 });
    // the stays: each one a hook, long at the chest, and water between
    const X = []; for (let x = 176; x < LEN * .66; x += 58 + x * .006) X.push(x); X.forEach((x, i) => { const L = rib(x / LEN); if (L < 24) return; const gone = stage > 1 && i === 5 || stage > 2 && (i === 9 || i === 13) ? .45 : 1, l = L * gone * (i % 2 ? .93 : 1), t = tube([[x, CY + 4], [x + l * .3, CY + l * .34], [x + l * .3, CY + l * .74], [x + l * .02, CY + l]], [21, 19, 14, gone < 1 ? 10 : 3], { flat: 1, seed: i + 1 });
      limb(c, t, BN, { t0: .34, t1: .74, form: .3, w: 9, sh: .5, cut: .1, seed: i + 2, size: 10, sc: '#4a3560' }); });
    // two threads still lace the front of the cage
    const lace = (a, k, w, col) => { const p = []; for (let i = a; i < X.length && rib(X[i] / LEN) > 40; i++) { const x = X[i], l = rib(x / LEN); p.push([x + l * .33, CY + l * k + (i % 2 ? 7 : -7)]); } if (stage < 3) thread(c, p, w, col, { seed: a, edge: .6 }); }; lace(0, .52, 8, '#8fc4cc');
    const sh = [...top, [LEN + 4, CY], ...bot.slice().reverse()]; paint(c, sh, { cols: sk, size: 22, seed: 6, layers: 4, tone: (x, y) => { const v = (y - CY) / back(x / LEN); return .5 - v * .3 + (n2(x / 30, y / 15) - .5) * .16; }, flow: () => .04 });
    clipTo(c, sh, () => { fill(c, [...top.map(([x]) => [x, CY + back(x / LEN) * (.2 + .1 * Math.sin(x / 70))]), [LEN, CY + 60], [0, CY + 60]], '#070618', .55); ink(c, top.map(([x, y]) => [x, y + 10]), 7, { col: stage > 2 ? '#c9a8ff' : '#b7dbe2', a: .75, t0: .02, t1: .4, wob: .9 });
      for (let x = 30; x < LEN - 80; x += 58) ink(c, spline([[x + 10, CY - back(x / LEN)], [x - 2, CY], [x + 8, CY + back(x / LEN)]]), 5, { a: .7, t0: .1, t1: .3 }); });
    ink(c, top, 10, { t0: .01, t1: .06 }); ink(c, bot, 11, { t0: .01, t1: .06 });
    if (stage > 1) for (let i = 0; i < stage * 4; i++) { const x = r.r(90, LEN * .6), L = r.r(50, 120), w = r.r(10, 20); ink(c, spline([[x, CY + 6], [x + r.r(-5, 5), CY + 20 + L * .5], [x + r.r(-6, 6), CY + 20 + L]]), w, { col: '#0a0416', t0: 0, t1: .5, seed: i }); fill(c, blob(x, CY + 22 + L, w * .5, w * .7, 9, .1), '#0a0416'); }
    for (let i = 0; i < 10; i++) { const u = (32 + i * 57.4) / 680; pearl(c, u * LEN, CY - 4, 12 * Math.pow(1 - u, .4) + 3, stage, 4.5); }
  };
  for (const n of [1, 2, 3]) sprite(`${B}.body${n}`, 2048, 512, 96, 0, 0, bodyArt(n), 6);
  sprite(B + '.pearl.glow', 128, 128, 128, .5, .5, c => { glow(c, 64, 64, 62, '#ffffff', .9); fill(c, blob(64, 64, 13, 13, 10, .02), '#ffffff'); }, 0);
  // ---- the whip end of its tail: 4 px to a game pixel, root at the left, a hooked fluke at the tip
  sprite(B + '.whip', 920, 320, 128, 0, .5, c => {
    const Y = 160, t = tube([[-20, Y], [240, Y + 6], [520, Y - 6], [790, Y]], [128, 100, 62, 30], { flat: 1 });
    for (const [x, L] of [[90, 100], [200, 86], [310, 92], [420, 66], [520, 60], [610, 42]]) { const q = S([[x - 34, Y - 20], [x + L * .5, Y - 40 - L * .55], [x + L * 1.15, Y - 46 - L * .62], [x + L * .7, Y - 34 - L * .2], [x + 40, Y - 10]]); G(c, q, FN, { size: 12, w: 8, seed: x, base: .5 }); }
    const fl = S([[760, Y], [812, Y - 40], [838, Y - 96], [828, Y - 150], [884, Y - 96], [908, Y - 30], [866, Y - 6], [900, Y + 26], [888, Y + 80], [836, Y + 118], [846, Y + 70], [812, Y + 28]]); G(c, fl, BN, { size: 16, w: 10, seed: 4, tone: (x, y) => .8 - (x - 760) / 300 - (y - Y) / 600, in: () => { fill(c, S([[790, Y], [850, Y - 30], [880, Y - 100], [930, Y - 60], [900, Y + 100], [850, Y + 60]]), '#4a3560', .45); } });
    limb(c, t, SK, { t0: .4, t1: .62, w: 11, sh: .5, cut: .05, seed: 3, in: () => { for (let i = 0; i < 13; i++) { const x = 20 + i * 58; ink(c, spline([[x + 12, Y - 64], [x - 6, Y], [x + 12, Y + 64]]), 5, { a: .65 }); } ink(c, t.line(-.62), 8, { col: '#b7dbe2', a: .7, wob: .6 }); ink(c, t.line(.62), 8, { col: '#b7dbe2', a: .0, wob: .6 }); } });
  }, 6);
  // the lure: a glass net-float with a little light shut in it, hung with silk
  sprite(B + '.lure', 250, 370, 160, .5, 1 - 130 / 370, c => {
    for (let i = 0; i < 7; i++) thread(c, [[125 + (i - 3) * 9, 184], [125 + (i - 3) * 19 + (i % 2 ? 8 : -8), 260], [125 + (i - 3) * 16, 352 - Math.abs(i - 3) * 16]], 9, i % 2 ? '#e0a458' : '#fff0c4', { t1: .5, seed: i });
    const g = blob(125, 126, 78, 78, 18, .008); paint(c, g, { cols: ['#b4522a', '#ec9438', '#ffcc62', '#fff0b4', '#ffffff'], size: 22, seed: 3, layers: 4, tone: (x, y) => 1.08 - Math.hypot(x - 122, y - 130) / 92, flow: (x, y) => Math.atan2(y - 126, x - 125) + 1.57 }); for (const s of [-1, 1]) for (const k of [.3, .9]) ink(c, spline([[125 - s * 8, 50], [125 + s * 74 * k, 104], [125 + s * 70 * k, 160], [125 + s * 8, 202]]), 5.5, { col: '#5a2436', t0: .05, t1: .05 }); outline(c, g, 10); K.hi(c, [[76, 116], [86, 86], [108, 70]], 10); K.disc(c, 125, 50, 34, 11, 16, K.BRASS, 3, 7);
  }, 4);
  sprite(B + '.lure.glow', 512, 512, 128, .5, .5, c => K.halo(c, 256, 256, 250, '#ffffff', .75), 0);

  // ---- water that is thread, and ink that is ink
  const WAT = ['#1d5a86', '#3f8db4', '#8ccbd8', '#d4f3ee', '#ffffff'];
  sprite(B + '.splash', 640, 460, 128, .5, 24 / 460, c => { const r = Rng(8); for (let i = 0; i < 34; i++) { const u = i / 33 * 2 - 1, a = u * .95 + r.r(-.08, .08), L = (400 - Math.abs(u) * 190) * r.r(.6, 1), x = 320 + u * 120, X = x + Math.sin(a) * L * .85, Y = 440 - Math.cos(a) * L, p = spline([[x, 450], [x + Math.sin(a) * L * .32, 450 - Math.cos(a) * L * .6], [X, Y], [X + u * 26 + 5, Y + 26]]), w = r.r(9, 19); ink(c, p, w + 7, { col: '#0f3355', t0: 0, t1: .4 }); ink(c, p, w, { col: r.p(WAT.slice(1)), t0: 0, t1: .4, seed: i }); } for (let i = 0; i < 16; i++) { const u = r.r(-1, 1), x = 320 + u * 270, y = 40 + Math.abs(u) * 190 + r.r(-20, 60), R = r.r(6, 14); G(c, blob(x, y, R, R * 1.15, 10, .03, i), WAT, { round: 1, w: 4.5, size: 6 }); } });
  sprite(B + '.ripple', 480, 84, 128, .5, .5, c => { for (const [k, w, a] of [[1, 9, 1], [.66, 6, .8], [.36, 4, .6]]) { const e = B10ell(240, 42, 222 * k, 30 * k, .15, 3.05), f = B10ell(240, 42, 222 * k, 30 * k, 3.3, 6.1); for (const q of [e, f]) { ink(c, q, w + 5, { col: '#0f3355', a: a * .7, t0: .3, t1: .3 }); ink(c, q, w, { col: '#e6fbf6', a, t0: .3, t1: .3, wob: .5 }); } } }, 0);
  const wave_ = (n, cols, line, foam) => sprite(B + n, 330, 340, 128, .5, 0, c => { // rolls left. Bottom of the picture is under the surface.
    const s = spline([[322, 340], [286, 250], [226, 150], [140, 66], [70, 44], [28, 74], [20, 122], [44, 150], [78, 128], [92, 150], [76, 220], [58, 340]]); fill(c, s, cols[1]);
    clipTo(c, s, () => { for (let i = 0; i < 13; i++) { const k = i / 12, p = spline([[lerp(66, 330, k), 350], [lerp(96, 296, k), 240], [lerp(104, 236, k), lerp(170, 150, k)], [lerp(96, 150, k), lerp(130, 60, k)], [lerp(66, 74, k), lerp(116, 38, k)], [lerp(40, 14, k), lerp(134, 84, k)]]); thread(c, p, 25, mix(cols[1 + i % 3], cols[0], .1 + k * .2), { seed: i, lo: .35, hi: .35, edge: .5 }); } }); ink(c, s, 12, { t0: 0, t1: 0, col: line });
    const r = Rng(3); for (let i = 0; i < 9; i++) { const p = [[30, 80], [48, 56], [78, 38], [112, 44], [146, 60], [18, 110], [176, 86], [38, 146], [204, 116]][i], R = r.r(13, 21); G(c, blob(p[0], p[1], R, R, 9, .08, i), foam, { round: 1, w: 5, size: 8 }); } });
  wave_('.wave', WAT, INK, ['#8ccbd8', '#d4f3ee', '#ffffff']); wave_('.wave3', ['#120828', '#2a1650', '#4e2f92', '#8d68d6'], INK, ['#5a3aa0', '#a684ea', '#eadcff']);
  sprite(B + '.jet', 256, 128, 128, .5, .5, c => { const r = Rng(6); for (let i = 0; i < 9; i++) { const y = 20 + i * 11, k = Math.abs(i - 4) / 4, a = r.r(-5, 5); ink(c, spline([[-20, y], [64, y + a], [128, y], [192, y - a], [276, y]]), 19, { col: mix('#1c517c', '#0d2744', k), t0: 0, t1: 0, wob: 0 }); } for (let i = 0; i < 7; i++) { const y = 32 + i * 10.6, k = Math.abs(i - 3) / 3, a = r.r(-6, 6); ink(c, spline([[-20, y], [64, y + a], [128, y], [192, y - a], [276, y]]), 10, { col: ['#ffffff', '#c8f0ee', '#7cc0d2', '#4794ba'][Math.round(k * 3)], t0: 0, t1: 0, wob: 0 }); } }, 4);
  sprite(B + '.ink', 170, 120, 128, .36, .5, c => { const s = S([[14, 60], [34, 22], [76, 14], [112, 38], [158, 58], [112, 80], [76, 106], [34, 98]]); G(c, s, ['#07030f', '#160a2c', '#331a62', '#7a56c4'], { round: 1, w: 8, size: 13 }); K.hi(c, [[36, 48], [54, 32], [78, 30]], 8, '#d9c6ff'); });
  sprite(B + '.puddle', 300, 90, 128, .5, .28, c => { const s = S([[10, 62], [50, 44], [92, 50], [128, 32], [176, 44], [224, 38], [262, 54], [292, 66], [228, 80], [120, 84], [40, 78]]); G(c, s, ['#07030f', '#160a2c', '#2b1656', '#5a3aa0'], { w: 8, size: 16, base: .5 }); K.hi(c, [[86, 60], [140, 48], [196, 56]], 5, '#cdb6ff'); });
  sprite(B + '.slick', 700, 420, 128, .5, 1, c => { const r = Rng(13); for (let pass = 0; pass < 2; pass++) for (let i = 0; i < 26; i++) { const x = r.r(80, 620), y = r.r(10, 330) * (1 - Math.abs(x - 350) / 700), R = r.r(44, 96); fill(c, blob(x, y + 30, R, R * .8, 12, .12, i), pass ? '#1a0c36' : '#080312', pass ? .35 : .85); } for (let i = 0; i < 12; i++) { const x = r.r(90, 560), y = r.r(40, 260); ink(c, spline([[x, y], [x + 30, y - 18], [x + 62, y - 6], [x + 66, y + 18], [x + 44, y + 24]]), 6, { col: '#7a56c4', a: .6, t0: .4, t1: .5 }); } ink(c, spline([[40, 14], [180, 8], [350, 14], [520, 8], [660, 14]]), 12, { col: '#8f6ae0', a: .9 }); fadeSides(c, 700, 420); });
  function fadeSides(c, W, H) { c.save(); c.globalCompositeOperation = 'destination-in'; const g = c.createLinearGradient(0, 0, W, 0); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(.13, 'rgba(0,0,0,1)'); g.addColorStop(.87, 'rgba(0,0,0,1)'); g.addColorStop(1, 'rgba(0,0,0,0)'); c.fillStyle = g; c.fillRect(0, 0, W, H); c.restore(); }
  // where the clasp shuts: teeth marks, facing left
  sprite(B + '.snap', 460, 300, 128, .5, .5, c => { for (const s of [-1, 1]) for (let i = 0; i < 8; i++) { const x = 60 + i * 48, y = 150 + s * (118 - Math.pow((i - 3.5) / 3.5, 2) * 46), L = 74 - Math.abs(i - 3.5) * 8, q = B10.poly([[x - 13, y], [x + 13, y], [x + 2, y - s * L]], 1, i + 2); fill(c, q, '#fff8e4'); ink(c, [...q, q[0]], 7, { t0: 0, t1: 0 }); } for (const s of [-1, 1]) ink(c, spline([[26, 150 + s * 86], [130, 150 + s * 130], [290, 150 + s * 134], [436, 150 + s * 90]]), 12, { col: '#fff8e4', t0: .4, t1: .4 }); }, 0);
  sprite(B + '.shard', 90, 110, 160, .5, .5, c => { G(c, B10.poly([[14, 30], [52, 8], [80, 44], [60, 100], [26, 82]], 2, 3), BONE, { w: 8, size: 12 }); });
}
