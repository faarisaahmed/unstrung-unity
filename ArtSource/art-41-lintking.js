// The Lint King, Sovereign of Fluff: a thin, proud, threadbare king lost inside an enormous mantle of everything ever swept under the rug. Crowned with a thimble; fences with a needle. Faces left.
{
  const K = window.K20, { S, G, ell } = K, B = 'boss/lintking', P = 150;
  const LINT = ['#150d28', '#352a4e', '#665a80', '#9d92ab', '#d3c8ca', '#fbf0e0'], FUR = ['#6b5a78', '#a596a4', '#dccfc6', '#f7eddc', '#fffdf4'], WINE = ['#1a0616', '#3f0d26', '#6f1b38', '#a03350', '#d2707a'], GOLD = ['#3b1d2a', '#80482a', '#c98a2e', '#f3c255', '#fff0b0', '#fffbe0'];
  const DYE = ['#7f93bd', '#c98aa2', '#d6c890', '#6fa08c', '#b8606a'], BTN = [['#3c0c2c', '#7c1a35', '#b8324a', '#e4626a', '#ffb09a'], K.BLUE, K.BRASS, ['#17302e', '#2f5f4c', '#5d9a68', '#a2cc88', '#e6f2c0']];
  const hair = (c, x, y, a, L, w, col, sd, al = 1) => { const r = Rng(sd + 1), b = a + r.r(-1, 1); ink(c, spline([[x, y], [x + Math.cos(a) * L * .55, y + Math.sin(a) * L * .55], [x + Math.cos(b) * L, y + Math.sin(b) * L]]), w, { col, t0: 0, t1: .9, seed: sd, a: al }); };
  // a wad of lint: ragged edge, combed gouache, stray fibres in every colour of the wash
  const lint = (c, x, y, rx, ry, cols = LINT, o = {}) => {
    const { n = 60, seed = 5, amp = .055, w = 12, fz = 1, size = 34, out = 1, dye = 0, dark = .5 } = o, r = Rng(seed), p = [], m = Math.min(rx, ry);
    for (let i = 0; i < n; i++) { const a = (i + r.r(-.38, .38)) / n * 6.2832, k = i % 2 ? r.r(1, 1 + amp * 1.7) : r.r(1 - amp * 1.1, 1 - amp * .1); p.push([x + Math.cos(a) * rx * k, y + Math.sin(a) * ry * k]); } const sh = spline(p, true, 2.5);
    G(c, sh, cols, { size, seed, w: 0, sh: dark, bend: .7, n: .3, tone: (X, Y) => { const dx = (X - x) / rx, dy = (Y - y) / ry; return .86 - Math.hypot(dx + .38, dy + .46) * .46; }, flow: (X, Y) => Math.atan2(Y - y, X - x) + .8 + (n2(X / 70, Y / 60) - .5) * 2.2, in: () => {
      const N = rx * ry / 260 * fz, L0 = m * .1 + 7; for (let i = 0; i < N; i++) { const a = r.r(0, 6.283), k = Math.sqrt(r.r(.02, 1)), X = x + Math.cos(a) * rx * k, Y = y + Math.sin(a) * ry * k, li = -Math.cos(a) * k * .5 - Math.sin(a) * k * .7 + r.r(-.35, .35); hair(c, X, Y, a + r.r(-1.1, 1.1), r.r(.7, 1.7) * L0, r.r(2, 4.2), li > .06 ? r.p([cols[cols.length - 1], cols[cols.length - 2]]) : r.p([cols[0], cols[1]]), i, .75); }
      for (let i = 0; i < dye; i++) { const a = r.r(0, 6.283), k = r.r(.1, .85); let X = x + Math.cos(a) * rx * k, Y = y + Math.sin(a) * ry * k, d = r.r(0, 6.283); const q = [[X, Y]]; for (let j = 0; j < 4; j++) { d += r.r(-1.2, 1.2); X += Math.cos(d) * m * .1; Y += Math.sin(d) * m * .1; q.push([X, Y]); } ink(c, spline(q), 5, { col: DYE[i % 5], a: .9, seed: i }); }
    } });
    if (w) outline(c, sh, w, { seed }); if (out) for (let i = 0; i < n * .9 * out; i++) { const a = r.r(0, 6.283), X = x + Math.cos(a) * rx, Y = y + Math.sin(a) * ry; hair(c, X, Y, a + r.r(-.8, .8), r.r(.5, 1.5) * (m * .09 + 12), w * .55, r() < .8 ? INK : r.p(DYE), i + seed); } return sh;
  };
  const pin = (c, x0, y0, x1, y1, col, R = 15, w = 8) => { ink(c, [[x0, y0], [x1, y1]], w + 7, { t0: 0, t1: 0, wob: .1 }); ink(c, [[x0, y0], [x1, y1]], w, { col: '#d3d9ee', t0: 0, t1: 0, wob: .1 }); ink(c, [[x0 - 1, y0 - 1], [x1 - 1, y1 - 1]], w * .3, { col: '#ffffff', t0: 0, t1: 0 }); G(c, ell(x1, y1, R, R), col, { round: 1, w: Math.max(5, R * .4), sh: .2, size: 7 }); K.hi(c, [[x1 - R * .5, y1 - R * .1], [x1 - R * .2, y1 - R * .55]], R * .28); };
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
  // -------------------------------------------------------------- the mantle. Pivot: his shoulders. It pours away to the right like smoke
  const SMOKE = ['#160e2c', '#2f2450', '#544a74', '#8b82a4', '#c9c0cc', '#fdf2e6'], LINING = ['#12040f', '#280818', '#470f27', '#6f1a35', '#9a3246'];
  // a small loose lock on an edge
  const lock = (c, x, y, a, L, turn, col, w = 15) => { const b = a + turn, q = spline([[x - Math.cos(a) * L * .7, y - Math.sin(a) * L * .7], [x, y], [x + Math.cos(a) * L * .5, y + Math.sin(a) * L * .5], [x + Math.cos(b) * L, y + Math.sin(b) * L]]); ink(c, q, w + 12, { t0: .45, t1: .7, min: .04 }); return () => ink(c, q, w, { col, t0: .5, t1: .75, min: .02 }); };
  // several great tongues of lint painted as ONE mass: ink only round the whole, folds inside. each: { p, w, t0, t1 }
  const mass = (c, list, sd = 1, o = {}) => {
    const r = Rng(sd * 7), T = list.map((q, i) => tube(q.p, q.w, { rag: 7, rl: 34, seed: sd + i })), late = [];
    for (const t of T) { c.save(); c.lineJoin = 'round'; trace(c, t.sh); c.closePath(); c.fillStyle = c.strokeStyle = INK; c.lineWidth = o.ow || 20; c.stroke(); c.fill(); c.restore(); }
    T.forEach((t, k) => { const n = (list[k].locks ?? 7) * .8; for (let i = 0; i < n; i++) { const u = r.r(.3, .97), p = t.e[Math.floor(u * (t.e.length - 1))], s = i % 3 ? -1 : 1; late.push([k, lock(c, p.x + p.nx * s * p.w * .92, p.y + p.ny * s * p.w * .92, p.a + s * -r.r(.08, .3), r.r(44, 96) * (.5 + p.w / 90), s * -r.r(.15, .6), SMOKE[s > 0 === (p.ny < 0) ? 4 : 2], 13 + p.w * .05)]); } });
    T.forEach((t, k) => {
      const q = list[k]; limb(c, t, q.cols || SMOKE, { t0: q.t0, t1: q.t1, form: q.form ?? .42, w: 0, seed: sd + k, size: 36, cut: .1, sh: q.sh ?? .42, n: .14, in: () => {
        for (let i = 0; i < 13; i++) { const v = r.r(-.8, .85), a = r.r(0, .5), l = t.line(v, a, a + r.r(.25, .5)), up = t.near(...l[0]), lit = v * (up.nx * LX + up.ny * LY); ink(c, l, r.r(4, 10), { col: lit > .1 ? '#fff6ea' : lit > -.2 ? SMOKE[2] : SMOKE[0], a: lit > .1 ? .6 : .55, t0: .5, t1: .6, seed: i + sd }); }
        for (let i = 0; i < (q.dye || 0); i++) { const a = r.r(.2, .7); ink(c, t.line(r.r(-.5, .5), a, a + .1), 5, { col: DYE[i % 5], a: .85, seed: i }); } } });
      for (const s of [-1, 1]) if (q.fold !== 0) ink(c, t.line(s, .04, q.fold || .5), 9, { t0: .2, t1: .7, seed: k + 3 }); late.forEach(l => l[0] === k && l[1]());
    }); return T;
  };
  const mantle = c => {
    // the inside of it, wine dark, seen past his legs
    const inside = S([[230, 354], [330, 350], [420, 470], [476, 660], [540, 840], [600, 952], [510, 966], [440, 944], [386, 960], [352, 880], [306, 700], [250, 520]]);
    G(c, inside, LINING, { size: 30, w: 11, sh: .5, seed: 3, tone: (x, y) => .5 - (x - 200) / 620 + Math.sin((x - 180) / (18 + (y - 140) / 22)) * .13, flow: (x, y) => 1.35 - (x - 230) / 900 });
    clipTo(c, inside, () => { for (const [a, b] of [[290, 420], [320, 470], [350, 520]]) ink(c, spline([[a, 370], [lerp(a, b, .4), 640], [b, 950]]), 15, { col: '#12040f', a: .75, t0: .5, t1: .1 }); });
    mass(c, [
      { p: [[330, 420], [420, 640], [560, 820], [760, 912], [980, 934], [1160, 912], [1270, 880]], w: [150, 240, 250, 180, 96, 46, 6], t0: .2, t1: .5, dye: 3, locks: 9 },
      { p: [[330, 380], [480, 520], [660, 660], [860, 716], [1040, 672], [1130, 580], [1110, 506]], w: [150, 280, 290, 200, 120, 54, 6], t0: .3, t1: .62, dye: 4, locks: 8 },
      { p: [[320, 360], [470, 330], [650, 380], [850, 400], [1030, 300], [1090, 150], [1010, 60], [930, 92]], w: [130, 250, 290, 250, 170, 104, 54, 6], t0: .42, t1: .84, dye: 5, locks: 9 },
      { p: [[330, 350], [430, 270], [560, 230], [690, 236], [786, 190], [800, 120]], w: [90, 120, 116, 80, 40, 5], t0: .5, t1: .84, locks: 4 },
    ], 4);
  };
  sprite(B + '.mantle', 1310, 1010, P, 260 / 1310, 1 - 340 / 1010, mantle, 7);
  // after the second bell: moth, sword and temper have been at it
  sprite(B + '.mantle2', 1310, 1010, P, 260 / 1310, 1 - 340 / 1010, c => {
    mantle(c); const r = Rng(8), bite = (p, w, sd) => { const t = tube(p, w, { rag: 26, rl: 11, seed: sd }); c.save(); c.globalCompositeOperation = 'destination-out'; fill(c, t.sh, '#000000'); c.restore(); outline(c, t.sh, 9, { seed: sd }); for (let i = 0; i < 5; i++) { const u = .15 + i * .16, a = t.line(1, u, u + .05)[0], b = t.line(-1, u + .06, u + .12)[0]; if (a && b) yarn(c, spline([a, [(a[0] + b[0]) / 2 + 4, (a[1] + b[1]) / 2 + 12], b]), 5, i % 2 ? SMOKE[4] : SMOKE[2], { seed: i }); } };
    bite([[700, 372], [800, 420], [900, 400], [960, 350]], [6, 52, 60, 5], 3); bite([[600, 610], [700, 690], [810, 712]], [6, 62, 5], 5); bite([[840, 900], [930, 912], [1010, 906]], [5, 36, 5], 6); bite([[560, 480], [610, 520], [640, 560]], [5, 30, 5], 9);
    // whole ends torn away
    for (const [pts, sd] of [[[[1020, 20], [930, 30], [900, 120], [960, 150], [1010, 110], [1052, 128], [1080, 60]], 4], [[[1080, 470], [1060, 560], [1100, 590], [1060, 620], [1090, 660], [1170, 620], [1190, 480]], 5]]) { c.save(); c.globalCompositeOperation = 'destination-out'; fill(c, K.poly(pts, sd, 6, 16), '#000000'); c.restore(); }
    for (const [x, y, a] of [[1000, 108, -2.6], [1040, 124, -1.9], [1066, 588, -.6], [1070, 624, -.2], [1080, 640, .3]]) for (let i = 0; i < 3; i++) { const b = a + r.r(-.5, .5), L = r.r(40, 84); lock(c, x + r.r(-8, 8), y + r.r(-8, 8), b, L, r.r(-.6, .6), SMOKE[2 + i], 11)(); }
  }, 7);
  // the other half, folded away until he throws it open. It opens to the left, lining outward
  sprite(B + '.wing', 900, 900, P, 820 / 900, 1 - 240 / 900, c => {
    mass(c, [
      { p: [[770, 360], [620, 560], [450, 720], [260, 760], [120, 690], [80, 600]], w: [160, 270, 240, 150, 70, 6], t0: .3, t1: .6, locks: 7 },
      { p: [[760, 300], [560, 370], [360, 450], [190, 420], [80, 320], [96, 240]], w: [160, 270, 230, 150, 74, 6], t0: .36, t1: .72, dye: 4, locks: 7 },
      { p: [[760, 240], [600, 160], [430, 200], [270, 190], [150, 110], [180, 40]], w: [130, 230, 210, 150, 76, 6], t0: .44, t1: .84, dye: 3, locks: 6 }], 14);
    const s = S([[840, 230], [680, 260], [510, 380], [420, 530], [400, 690], [460, 790], [540, 760], [600, 842], [690, 806], [780, 870], [840, 810], [852, 510]]);
    G(c, s, LINING, { size: 30, w: 12, sh: .35, seed: 6, tone: (x, y) => .34 + (x - 420) / 1300 + Math.sin((x + y * .35) / 34) * .13, flow: (x, y) => 1.9 - (x - 440) / 900 });
    clipTo(c, s, () => { for (const [a, b, e] of [[510, 560, 830], [610, 680, 860], [730, 780, 870]]) ink(c, spline([[830, 240], [a + 90, 420], [a, 630], [b - 60, e]]), 14, { col: '#12040f', a: .7, t0: .6, t1: .1 }); });
    const e = spline([[820, 240], [680, 266], [516, 386], [430, 534], [412, 690], [464, 780]]); ink(c, e, 22, { t0: 0 }); ink(c, e, 12, { col: GOLD[3], t0: 0, t1: .3 });
  }, 7);
  // the collar stands up behind his head: low in front, a great horn of fluff behind. Pivot: shoulders
  sprite(B + '.collar', 620, 660, P, 230 / 620, 1 - 520 / 660, c => {
    mass(c, [{ p: [[230, 560], [360, 540], [470, 450], [516, 310], [476, 170], [380, 90], [330, 120]], w: [110, 170, 180, 160, 110, 56, 5], t0: .4, t1: .86, dye: 3, locks: 6, fold: 0 }], 21, { ow: 22 });
    const s = S([[90, 516], [150, 430], [260, 390], [340, 300], [372, 180], [420, 260], [424, 390], [360, 510], [250, 552], [150, 556]]); G(c, s, LINING, { size: 20, w: 11, seed: 2, sh: .35, tone: (x, y) => .3 + (530 - y) / 700 + Math.sin((x - y) / 19) * .08, flow: () => -1 });
    const e = spline([[96, 510], [152, 434], [260, 393], [340, 302], [372, 186]]); ink(c, e, 19, { t0: 0 }); ink(c, e, 10, { col: GOLD[3], t0: 0, t1: .2 });
    mass(c, [{ p: [[330, 560], [210, 588], [110, 560], [50, 490]], w: [80, 104, 80, 6], t0: .5, t1: .84, locks: 4, fold: 0 }], 23);
  }, 6);
  // what hangs over the near shoulder, and the long loose end behind his arm
  sprite(B + '.flap', 340, 560, P, 150 / 340, 1 - 60 / 560, c => { mass(c, [{ p: [[150, 60], [190, 190], [176, 320], [214, 430], [270, 500]], w: [80, 130, 104, 64, 6], t0: .56, t1: .44, dye: 3, locks: 5, fold: 0 }], 31); }, 6);
  sprite(B + '.pad', 340, 320, P, 170 / 340, 1 - 90 / 320, c => { mass(c, [{ p: [[190, 110], [226, 180], [272, 286]], w: [76, 80, 5], t0: .3, t1: .4, locks: 2, fold: 0 }, { p: [[176, 90], [184, 180], [176, 290]], w: [110, 92, 5], t0: .5, t1: .46, locks: 2, fold: .8 }, { p: [[226, 80], [130, 84], [92, 160], [96, 236]], w: [104, 118, 70, 5], t0: .8, t1: .62, dye: 2, locks: 3, fold: .3 }], 42); }, 6);
  // -------------------------------------------------------------- how little is inside. Limbs point left from the joint
  const DOUB = ['#2a0a1e', '#54152f', '#8a2a44', '#b9525c', '#dc8f80'], HOSE = ['#150c28', '#2c2046', '#4a3a68', '#75648f', '#a698b0'], GLOVE = ['#5f4a68', '#a08a94', '#d8c4b4', '#f5e8d2', '#fffaee'];
  const frays = (c, x, y, n, a, L, cols, sd) => { const r = Rng(sd); for (let i = 0; i < n; i++) { const X = x + r.r(-1, 1) * 14, b = a + r.r(-.5, .5), l = L * r.r(.5, 1.2); yarn(c, spline([[X, y], [X + Math.cos(b) * l * .5, y + Math.sin(b) * l * .5 + 3], [X + Math.cos(b + .4) * l, y + Math.sin(b + .4) * l]]), 5, r.p(cols), { t1: .6, seed: i }); } };
  const uarm = cols => c => { const t = tube([[250, 70], [190, 60], [110, 68], [46, 70]], [92, 84, 52, 42]); limb(c, t, cols, { t0: .62, t1: .5, w: 11, in: () => { for (const u of [.12, .27]) { const q = [t.line(.8, u, u + .02)[0], t.line(0, u + .06, u + .1)[0], t.line(-.8, u, u + .02)[0]]; ink(c, spline(q), 17, { col: '#1a0616' }); ink(c, spline(q), 8, { col: '#e8d2b8', t0: .4, t1: .4 }); } K.stitch(c, t.line(.1, .5, 1), 18, 9, 4, '#e8a89a', 0); } }); };
  const farm = cols => c => { const t = tube([[290, 65], [200, 58], [120, 62], [72, 64]], [46, 46, 34, 30]); limb(c, t, cols, { t0: .56, t1: .62, w: 11, in: () => { fill(c, ell(212, 60, 17, 9, .3), '#170717'); ink(c, spline([[200, 54], [212, 66], [226, 56]]), 4, { col: '#e8a89a' }); } }); const cuff = K.poly([[98, 42], [70, 26], [52, 40], [58, 52], [44, 62], [58, 74], [46, 90], [72, 100], [98, 84]], 3, 1.5, 14); G(c, cuff, FUR, { w: 9, size: 11, sh: .35, seed: 2 }); ink(c, spline([[98, 44], [94, 64], [98, 84]]), 11, { col: GOLD[2], t0: .1, t1: .1 }); };
  const DOUBF = ['#1a0616', '#350c24', '#571a34', '#7a2d44', '#9c4a56'];
  sprite(B + '.uarm', 310, 140, P, 250 / 310, .5, uarm(DOUB), 5); sprite(B + '.uarm2', 310, 140, P, 250 / 310, .5, uarm(DOUBF), 5);
  sprite(B + '.farm', 330, 130, P, 290 / 330, .5, farm(DOUB), 5); sprite(B + '.farm2', 330, 130, P, 290 / 330, .5, farm(DOUBF), 5);
  // gloves: long, thin, very well bred. Pivot: the grip / the palm
  const finger = (c, p, w, sd) => limb(c, tube(p, [w, w * .92, w * .55]), GLOVE, { w: 7, t0: .6, t1: .72, size: 7, sh: .35, seed: sd });
  sprite(B + '.hand', 170, 170, P, .45, .5, c => { finger(c, [[126, 74], [96, 48], [58, 52]], 24, 1); G(c, S([[140, 66], [140, 104], [104, 112], [78, 100], [76, 70], [104, 60]]), GLOVE, { w: 9, size: 11 }); for (let i = 0; i < 4; i++) finger(c, [[108 - i * 9, 66 + i * 4], [80 - i * 6, 82 + i * 2], [84 - i * 5, 110 - i * 3]], 20, i + 2); }, 4);
  sprite(B + '.hand2', 220, 220, P, 130 / 220, .5, c => { finger(c, [[118, 126], [92, 152], [82, 184]], 20, 1); for (const [i, a, L] of [[0, .62, 88], [1, .3, 104], [2, -.02, 108], [3, -.36, 92]]) { const x = 104, y = 108 - (1.4 - i) * 9; finger(c, [[x, y], [x - Math.cos(a) * L * .55, y + Math.sin(a) * L * .55 - 4], [x - Math.cos(a) * L, y + Math.sin(a) * L + 6]], 19, i + 3); } G(c, S([[158, 92], [158, 128], [120, 138], [94, 126], [92, 96], [120, 84]]), GLOVE, { w: 9, size: 11 }); }, 4);
  // legs like two candle ends in stockings that have run
  const run = (c, t, a, b, v) => { const l = t.line(v, a, b); ink(c, l, 10, { col: '#120a20', a: .8, t0: .3, t1: .3 }); for (let i = 3; i < l.length - 3; i += 5) { const p = t.near(...l[i]); ink(c, [[l[i][0] - p.nx * 6, l[i][1] - p.ny * 6], [l[i][0] + p.nx * 6, l[i][1] + p.ny * 6]], 3, { col: '#a698b0', t0: 0, t1: 0 }); } };
  const thigh = cols => c => { const t = tube([[235, 60], [130, 54], [40, 60]], [66, 54, 36]); limb(c, t, cols, { t0: .5, t1: .58, w: 11, in: () => run(c, t, .5, .92, -.1) }); }, shin = cols => c => { const t = tube([[245, 60], [190, 66], [110, 58], [42, 60]], [38, 48, 26, 20]); limb(c, t, cols, { t0: .58, t1: .5, w: 11, in: () => run(c, t, .12, .45, .1) }); const g = [t.line(1.25, .06, .1)[0], t.line(0, .07, .1)[0], t.line(-1.25, .06, .1)[0]]; ink(c, spline(g), 18, { t0: 0, t1: 0 }); ink(c, spline(g), 9, { col: GOLD[3], t0: 0, t1: 0 }); };
  const HOSEF = ['#0f0820', '#1f1636', '#352a50', '#50446c', '#6e6286'];
  sprite(B + '.thigh', 290, 120, P, 235 / 290, .5, thigh(HOSE), 5); sprite(B + '.thigh2', 290, 120, P, 235 / 290, .5, thigh(HOSEF), 5); sprite(B + '.shin', 290, 120, P, 245 / 290, .5, shin(HOSE), 5); sprite(B + '.shin2', 290, 120, P, 245 / 290, .5, shin(HOSEF), 5);
  // shoe: pivot at the ankle; a point that has gone up in the world
  const shoe = cols => c => { G(c, S([[196, 24], [208, 62], [214, 104], [196, 108], [190, 92], [150, 104], [84, 108], [36, 90], [16, 52], [24, 26], [40, 40], [54, 62], [96, 60], [140, 40], [158, 18]]), cols, { size: 13, w: 10, seed: 3 }); G(c, ell(26, 26, 11, 11), GOLD, { round: 1, w: 6, size: 5 }); G(c, K.poly([[122, 38], [150, 30], [158, 56], [130, 64]]), GOLD, { w: 7, size: 7 }); K.hi(c, [[56, 72], [96, 72], [120, 66]], 5, '#f0b0a0'); };
  sprite(B + '.shoe', 230, 124, P * 1.18, 178 / 230, 1 - 28 / 124, shoe(DOUB), 5); sprite(B + '.shoe2', 230, 124, P * 1.18, 178 / 230, 1 - 28 / 124, shoe(DOUBF), 5);
  // the doublet, cut for a bigger man. Pivot: hips. Neck at 0,-268
  const torso = c => {
    c.translate(170, 330); const tails = [[[-54, -30], [-74, 40], [-58, 96], [-40, 44], [-34, -20]], [[-26, -30], [-34, 50], [-8, 118], [2, 40], [4, -24]], [[8, -30], [18, 40], [46, 88], [52, 30], [44, -26]]]; tails.forEach((q, i) => G(c, S(q), DOUBF, { w: 9, size: 13, seed: i + 1, sh: .4 }));
    limb(c, tube([[4, -178], [2, -230], [-12, -292]], [34, 24, 24]), GLOVE, { t0: .3, t1: .55, w: 9, size: 9, sh: .5 });
    const s = S([[-40, 2], [-36, -58], [-58, -122], [-86, -176], [-70, -200], [-20, -204], [30, -206], [74, -196], [88, -170], [60, -112], [42, -54], [46, 2], [4, 12]]);
    G(c, s, DOUB, { size: 22, w: 12, seed: 5, sh: .2, tone: (x, y) => .74 - (x + 60) / 230 - (y + 200) / 900, flow: (x, y) => 1.5 - x / 300 });
    clipTo(c, s, () => { plane(c, [[16, -210], [100, -220], [100, 20], [22, 20], [8, -60], [30, -130]], '#1c0a3c', .42); for (const [x0, x1] of [[-52, -30], [-6, 12], [58, 30]]) ink(c, spline([[x0, -190], [(x0 + x1) / 2 + 2, -110], [x1 * .6, -40]]), 6, { col: '#2a0a1e', a: .7, t0: .4, t1: .4 });
      fill(c, S([[34, -150], [50, -128], [40, -96], [22, -104], [16, -132]]), '#0c0312'); });   // a moth hole: nobody home
    outline(c, S([[34, -150], [50, -128], [40, -96], [22, -104], [16, -132]]), 6); for (const y of [-138, -122, -108]) yarn(c, spline([[16, y], [32, y + 4], [48, y - 2]]), 4, '#b9525c', { seed: y });
    [[-44, -176, BTN[2]], [-36, -136, BTN[1]], [-28, -98, BTN[2]], [-24, -60, BTN[3]]].forEach(([x, y, q], i) => K.btn(c, x, y, 12 - i * .6, q, { w: 5, seed: i + 2 })); const w = spline([[-46, -26], [0, -14], [48, -28]]); ink(c, w, 22, { t0: 0, t1: 0 }); ink(c, w, 12, { col: GOLD[2], t0: 0, t1: 0 }); G(c, K.poly([[-26, -34], [4, -30], [2, -4], [-26, -8]]), GOLD, { w: 7, size: 7 });
  };
  sprite(B + '.torso', 340, 470, P, .5, 1 - 330 / 470, torso, 6);
  // third phase: the doublet bursts, and there is only a button in there, burning
  const HOLE = S([[-44, -166], [-10, -186], [34, -172], [52, -130], [36, -86], [4, -62], [-28, -86], [-48, -124]]);
  sprite(B + '.hole', 340, 470, P, .5, 1 - 330 / 470, c => { c.translate(170, 330); fill(c, HOLE, '#0c0312'); clipTo(c, HOLE, () => { for (let i = 0; i < 4; i++) limb(c, tube([[46, -160 + i * 26], [0, -148 + i * 26], [-44, -158 + i * 25]], [9, 11, 8]), GLOVE, { w: 5, size: 5, t0: .3, t1: .5 }); }); outline(c, HOLE, 10); const r = Rng(4); for (let i = 0; i < 26; i++) { const p = HOLE[Math.floor(i / 26 * HOLE.length)]; hair(c, p[0], p[1], Math.atan2(p[1] + 124, p[0]) + r.r(-.7, .7), r.r(14, 34), 6, r.p(['#8a2a44', '#b9525c', INK]), i); } }, 4);
  sprite(B + '.heart', 120, 120, P, .5, .5, c => K.btn(c, 60, 60, 38, ['#5a1020', '#b52a1e', '#f2632e', '#ffb35a', '#fff0b4'], { th: '#fff0d0', seed: 7, w: 9 }), 4);
  sprite(B + '.heart.glow', 420, 420, P, .5, .5, c => glow(c, 210, 210, 205, '#ff6a35', .8), 0);
  // -------------------------------------------------------------- the face: a long linen mask, chin first. Pivot: where the neck goes in
  const MASK = ['#5b4660', '#9a8088', '#d3b9a6', '#f3e2c6', '#fffaf0'], mask = c => {
    const s = S([[44, -186], [6, -206], [-38, -192], [-66, -148], [-78, -92], [-92, -30], [-106, 34], [-88, 40], [-46, 4], [0, -24], [38, -62], [58, -120]]);
    G(c, s, MASK, { size: 20, w: 12, seed: 4, sh: .15, tone: (x, y) => .86 - (x + 90) / 300 - Math.max(0, y + 60) / 300, flow: (x, y) => 1.9 });
    clipTo(c, s, () => { plane(c, [[24, -214], [70, -200], [80, -60], [0, -10], [-60, 20], [-104, 48], [-80, 6], [-30, -36], [6, -70], [18, -130]], '#2a1448', .42); plane(c, [[-70, -70], [-46, -62], [-34, -40], [-62, -8], [-88, 6]], '#6a4a6a', .28); K.stitch(c, spline([[10, -204], [2, -160], [-4, -124]]), 16, 8, 4, '#8a2a44', 0); ink(c, spline([[42, -110], [26, -96], [30, -78], [16, -64]]), 5, { col: '#3a2440' }); });
  };
  sprite(B + '.mask', 260, 300, P * .86, 140 / 260, 1 - 230 / 300, c => { c.translate(140, 230); mask(c); }, 4);
  const eyeAt = (c, x, y, w, h, tl) => { c.save(); c.translate(x, y); c.rotate(tl); fill(c, S([[-w * .98, h * .16], [-w * .5, -h * .5], [w * .4, -h * .84], [w * 1.12, -h * .86], [w * .86, h * .12], [w * .24, h * .6], [-w * .5, h * .56]]), '#160a1e'); const e = S([[-w * .8, h * .16], [-w * .2, -h * .16], [w * .8, -h * .42], [w * .66, h * .1], [w * .16, h * .48], [-w * .4, h * .46]]); G(c, e, ['#c04a10', '#f0902a', '#ffc650', '#ffe99a', '#fffbdc'], { w: 0, size: 6, sh: 0, tone: () => .74 }); c.restore(); };
  sprite(B + '.eye1', 100, 80, P * .72, .5, .5, c => eyeAt(c, 50, 40, 21, 22, .5), 3); sprite(B + '.eye2', 100, 80, P * .72, .5, .5, c => eyeAt(c, 50, 40, 28, 25, .12), 3);
  sprite(B + '.eyes.glow', 360, 220, P, .5, .5, c => { glow(c, 130, 112, 88, '#ffa030', .3); glow(c, 212, 108, 96, '#ffa030', .3); }, 0);
  // the crown: a tall tilted thimble, pins for points. Pivot: the rim
  const crown = c => {
    const x = 190; for (const [dx, a, col, L] of [[-46, -.5, BTN[0], 118], [-20, -.2, FUR, 140], [10, .06, GOLD, 178], [38, .3, K.BLUE, 132], [58, .58, BTN[0], 112]]) pin(c, x + dx * .75, 214, x + dx * .75 + Math.sin(a) * L, 208 - Math.cos(a) * L, col, L > 170 ? 19 : 14, 8);
    const s = [...spline([[x - 76, 410], [x - 66, 320], [x - 50, 206], [x - 24, 176], [x + 24, 176], [x + 50, 206], [x + 66, 320], [x + 76, 410]]), ...spline([[x + 50, 424], [x, 430], [x - 50, 424]])]; G(c, s, K.STEEL, { cyl: 1, w: 12, ang: 1.5, size: 20, seed: 6 });
    clipTo(c, s, () => { for (let j = 0; j < 6; j++) for (let i = -3; i <= 3; i++) { const X = x + (i + (j % 2) * .5) * (16 + j * 1.4), Y = 208 + j * 28 + Math.abs(i) * -1.5; fill(c, blob(X, Y, 6.2, 5.6, 8), '#3c3f6a'); fill(c, blob(X + 1.5, Y + 2.5, 3.2, 2.6, 7), '#ffffff', .8); } plane(c, [[x + 34, 190], [x + 100, 200], [x + 110, 430], [x + 46, 430], [x + 30, 320]], '#1c0a3c', .36); ink(c, spline([[x + 30, 206], [x + 20, 240], [x + 42, 276], [x + 28, 316]]), 7); });
    const band = [...spline([[x - 90, 366], [x - 42, 380], [x + 42, 380], [x + 90, 366]]), ...spline([[x + 95, 420], [x + 42, 438], [x - 42, 438], [x - 95, 420]])]; G(c, band, GOLD, { size: 13, w: 11, cyl: 1, ang: 0 }); G(c, S([[x - 20, 378], [x + 2, 406], [x - 20, 434], [x - 42, 406]]), BTN[0], { round: 1, w: 7, size: 8, sh: .2 }); K.hi(c, [[x - 58, 350], [x - 54, 280], [x - 38, 226]], 8);
  };
  sprite(B + '.crown', 400, 460, P, 190 / 400, 1 - 420 / 460, crown, 5);
  // bareheaded: what the crown was hiding
  sprite(B + '.wild', 340, 300, P, .5, 1 - 250 / 300, c => { const r = Rng(6); for (let i = 0; i < 26; i++) { const u = i / 25, a = -2.7 + u * 2.5, x = 170 + (u - .5) * 86, y = 246 - Math.sin(u * 3.14) * 16, L = r.r(70, 170), b = a + .9 * u + r.r(-.3, .3), q = spline([[x, y], [x + Math.cos(a) * L * .5, y + Math.sin(a) * L * .5], [x + Math.cos(b) * L, y + Math.sin(b) * L]]); ink(c, q, 17, { t0: 0, t1: .8, seed: i }); ink(c, q, 9, { t0: 0, t1: .8, seed: i, col: r.p([SMOKE[2], SMOKE[3], SMOKE[4], SMOKE[4], DYE[i % 5]]) }); } }, 5);
  // the rapier: a sacking needle, a button for a guard, its eye for a pommel. Pivot in the grip, pointing left: 5.2 units of blade
  const FX = 850; sprite(B + '.needle', 1040, 200, P, FX / 1040, .5, c => {
    const y = 100; G(c, [[70, y + 1], [200, y - 7], [560, y - 13], [FX + 90, y - 16], [FX + 140, y - 26], [FX + 172, y - 12], [FX + 172, y + 12], [FX + 140, y + 26], [FX + 90, y + 16], [560, y + 13], [200, y + 8]], K.STEEL, { ang: 0, size: 14, w: 11, seed: 5, sh: 0, tone: (X, Y) => .74 - (Y - y) / 26 }); K.hi(c, [[180, y - 2], [420, y - 5], [690, y - 6]], 6); const e = ell(FX + 128, y, 24, 9); fill(c, e, INK);
    for (let i = 0; i < 6; i++) { const x = FX - 34 + i * 17; ink(c, spline([[x, y - 21], [x + 6, y], [x, y + 21]]), 18, { t0: 0, t1: 0 }); ink(c, spline([[x, y - 19], [x + 6, y], [x, y + 19]]), 11, { col: i % 2 ? '#6f1b38' : '#a03350', t0: 0, t1: 0 }); }
    c.save(); c.translate(FX - 66, y); c.scale(.42, 1); K.btn(c, 0, 0, 84, GOLD, { th: '#7a2034', seed: 5, w: 14 }); c.restore();
    yarn(c, spline([[FX + 128, y + 4], [FX + 150, y + 40], [FX + 128, y + 66], [FX + 146, y + 90]]), 11, GOLD[3], { t1: .5 });
  }, 4);
  // -------------------------------------------------------------- rolled up in his own mantle: a pinwheel of fluff with a king somewhere in it. R 290 px = 62 game px
  const ball = c => {
    const C = 440, arm = (a0, R0, R1, turn) => { const q = []; for (let i = 0; i <= 7; i++) { const u = i / 7, a = a0 + turn * u, R = lerp(R0, R1, u); q.push([C + Math.cos(a) * R, C + Math.sin(a) * R]); } return q; };
    for (const [a, L] of [[.4, 1], [2.9, .94]]) { c.save(); c.translate(C, C); c.rotate(a); c.translate(-L * 330, 0); c.rotate(-.5); c.translate(-150, -30); shoe(DOUB)(c); c.restore(); }
    for (const [a, col] of [[1.5, BTN[0]], [3.9, GOLD], [5.4, K.BLUE]]) pin(c, C + Math.cos(a) * 190, C + Math.sin(a) * 190, C + Math.cos(a) * 366, C + Math.sin(a) * 366, col, 18, 9);
    mass(c, [0, 1, 2, 3, 4].map(i => ({ p: arm(i * 1.257 + .3, 120, i % 2 ? 330 : 400, 1.75), w: [150, 220, 200, 110, 6], t0: .24, t1: .8, dye: 2, locks: 3, fold: .7 })), 50);
    mass(c, [0, 1, 2].map(i => ({ p: arm(i * 2.09 + 1.1, 20, 225, 2.3), w: [90, 140, 120, 64, 6], cols: i === 1 ? LINING : SMOKE, t0: i === 1 ? .4 : .3, t1: .86, locks: 1, fold: .9 })), 60, { ow: 16 });
    K.btn(c, C + 160, C - 110, 32, K.BLUE, { th: '#f3dcb8' }); K.btn(c, C - 150, C + 150, 36, GOLD, { th: '#7a2034' });
  };
  sprite(B + '.ball', 880, 880, P, .5, .5, ball, 7);
  sprite(B + '.slit', 330, 170, P, .5, .5, c => { const s = lint(c, 165, 85, 120, 48, ['#070311', '#0f081e', '#1a1030', '#2c1d48'], { n: 36, seed: 4, amp: .12, w: 9, out: 0, size: 14, fz: .3 }); const r = Rng(3); for (let i = 0; i < 30; i++) { const a = i / 30 * 6.283; hair(c, 165 + Math.cos(a) * 126, 85 + Math.sin(a) * 52, a + 3.14 + r.r(-.7, .7), r.r(14, 28), 8, r.p([LINT[2], LINT[3], LINT[4]]), i); } eyeAt(c, 112, 86, 28, 28, .45); eyeAt(c, 212, 84, 34, 30, .05); }, 4);
  // a band of the whirlwind: runs round and round. And his shadow
  tiled(B + '.swirl', 768, 150, P, .5, .5, (c, W, H, T) => { const r = Rng(5), top = x => 26 + wave(x, W, 3, 7, 6, 26) * 13, bot = x => 124 + wave(x, W, 5, 7, 6, 26) * 13, X = []; for (let x = -190; x <= W + 370; x += 4) X.push(x); const s = [...X.map(x => [x, top(x)]), ...X.slice().reverse().map(x => [x, bot(x)])]; paint(c, s, { cols: LINT, size: 24, seed: 4, tone: (x, y) => .74 - (y - 20) / 190 + wave(x, W, 9, 5, 4, 14) * .1, flow: () => .06 }); for (let i = 0; i < 120; i++) { const x0 = r.r(0, W), y0 = r.r(32, 118), L = r.r(60, 190); T(x0, x => ink(c, spline([[x, y0], [x + L * .5, y0 + 5], [x + L, y0 - 2]]), r.r(3, 6), { col: i % 9 === 0 ? DYE[i % 5] : i % 2 ? LINT[4] : LINT[0], a: .8, seed: i })); } ink(c, X.map(x => [x, top(x)]), 11, { t0: 0, t1: 0 }); ink(c, X.map(x => [x, bot(x)]), 13, { t0: 0, t1: 0 }); for (let i = 0; i < 40; i++) { const x0 = r.r(0, W), d = r.s(); T(x0, x => hair(c, x, d < 0 ? top(x) : bot(x), d * 1.2 + (d < 0 ? -.3 : .3), r.r(14, 26), 7, INK, i)); } }, 5);
  sprite(B + '.shadow', 400, 80, P, .5, .5, c => { const s = ell(200, 40, 180, 26); fill(c, s, '#1a0a14', .55); hatch(c, s, { ang: .5, gap: 12, len: 40, w: 4, a: .6 }); }, 0);
  // -------------------------------------------------------------- what he throws, and the marks his needle leaves
  BTN.forEach((q, i) => sprite(`shot/lintking_btn${i}`, 130, 130, 200, .5, .5, c => K.btn(c, 65, 65, 52, q, { th: '#fff0d0', seed: i + 2, w: 10 }), 4));
  sprite('shot/lintking_puff', 260, 230, 150, .5, .5, c => { const r = Rng(6), q = []; for (let i = 0; i < 90; i++) { const a = i / 90 * 6.283, k = .9 + Math.abs(Math.sin(a * 4.5 + .4)) * .16 + Math.sin(a * 2 + 1) * .05; q.push([130 + Math.cos(a) * 102 * k, 115 + Math.sin(a) * 86 * k]); } G(c, q, ['#2b2142', '#5a4e72', '#978ba6', '#d3c7cc', '#fbf0e0'], { round: 1, w: 11, size: 22, seed: 4, bend: .9, flow: (x, y) => Math.atan2(y - 115, x - 130) + 1.6, in: () => { for (const [x, y, R, a0] of [[92, 96, 42, 2], [166, 88, 36, 3], [170, 148, 38, 4], [104, 158, 32, 1.4]]) { const e = spline(Array.from({ length: 9 }, (_, i) => { const a = a0 + i * .52, k = R * (1 - i * .05); return [x + Math.cos(a) * k, y + Math.sin(a) * k * .86]; })); ink(c, e, 7, { col: '#40345a', a: .75 }); ink(c, e.map(([X, Y]) => [X - 4, Y - 5]), 4, { col: '#fffaf0', a: .7 }); } for (let i = 0; i < 5; i++) ink(c, spline([[60 + i * 30, 70 + r.r(0, 90)], [80 + i * 30, 60 + r.r(0, 90)], [104 + i * 26, 74 + r.r(0, 90)]]), 4, { col: DYE[i], a: .9 }); } }); for (let i = 0; i < 26; i++) { const a = r.r(0, 6.283); hair(c, 130 + Math.cos(a) * 98, 115 + Math.sin(a) * 82, a + r.r(-1, 1), r.r(12, 26), 6, INK, i); } }, 5);
  sprite('shot/lintking_gaze', 130, 60, 150, .5, .5, c => { for (const x of [36, 94]) { G(c, ell(x, 30, 17, 15), ['#d2601c', '#ffad3a', '#ffe07a', '#fffbdc'], { round: 1, w: 7, size: 6, sh: 0 }); fill(c, ell(x - 3, 31, 4, 10), '#180a14'); } }, 0);
  sprite('shot/lintking_thimble', 230, 190, 150, .5, .5, c => { c.translate(115, 95); c.rotate(-1.5708); c.translate(-95, -112); const x = 95, s = [...spline([[x - 70, 190], [x - 58, 100], [x - 42, 48], [x, 30], [x + 42, 48], [x + 58, 100], [x + 70, 190]]), ...spline([[x + 40, 200], [x, 204], [x - 40, 200]])]; G(c, s, K.STEEL, { cyl: 1, w: 11, ang: 1.5, size: 14 }); clipTo(c, s, () => { for (let j = 0; j < 5; j++) for (let i = -3; i <= 3; i++) fill(c, blob(x + (i + (j % 2) * .5) * 17, 62 + j * 21, 5.5, 5, 7), '#3c3f6a'); }); G(c, K.poly([[x - 76, 174], [x + 76, 174], [x + 78, 202], [x - 78, 202]]), GOLD, { w: 9, size: 9, cyl: 1 }); K.hi(c, [[x - 42, 150], [x - 34, 80], [x - 20, 52]], 8); }, 4);
  const streak = (c, p, w) => { ink(c, p, w, { col: '#cfd4ec', a: .5, t0: .7, t1: .12 }); ink(c, p, w * .55, { col: '#fffaf0', a: .95, t0: .8, t1: .1 }); };
  sprite('shot/lintking_lance', 640, 110, 100, .5, .5, c => { for (const [y, w, x] of [[55, 38, 10], [26, 9, 130], [86, 11, 90]]) streak(c, spline([[620 - x, y], [320, y + (y - 55) * .1], [14 + x, 55 + (y - 55) * .6]]), w); }, 0);
  sprite('shot/lintking_arc', 700, 700, 100, .5, .5, c => { const o = [], q = [], C = 350; for (let i = 0; i <= 50; i++) { const u = i / 50, a = 2.5 + u * 2.35, k = Math.sin(Math.pow(u, 1.8) * 3.14); o.push([C + Math.cos(a) * 325, C + Math.sin(a) * 325]); q.push([C + Math.cos(a) * (325 - 150 * k), C + Math.sin(a) * (325 - 150 * k)]); } fill(c, [...o, ...q.reverse()], '#cfd4ec', .55); const m = []; for (let i = 0; i <= 50; i++) { const u = i / 50, a = 2.5 + u * 2.35, k = Math.sin(Math.pow(u, 1.8) * 3.14); m.push([C + Math.cos(a) * (325 - 60 * k), C + Math.sin(a) * (325 - 60 * k)]); } fill(c, [...o, ...m.reverse()], '#fffaf0', .95); for (const R of [240, 205]) ink(c, spline(Array.from({ length: 9 }, (_, i) => { const a = 3.1 + i * .16; return [C + Math.cos(a) * R, C + Math.sin(a) * R]; })), 7, { col: '#fffaf0', a: .8 }); }, 0);
  sprite('shot/lintking_star', 90, 90, 150, .5, .5, c => { const s = S(Array.from({ length: 10 }, (_, i) => { const a = i / 10 * 6.283 - 1.57, R = i % 2 ? 17 : 38; return [45 + Math.cos(a) * R, 45 + Math.sin(a) * R]; }), 2); G(c, s, GOLD, { round: 1, w: 7, size: 8, sh: 0 }); }, 0);
  // -------------------------------------------------------------- a courtier: a pinch of the king, with a bow and a pike
  sprite(B + '.ct_leg', 60, 110, 300, .5, .9, c => { ink(c, spline([[30, 8], [24, 50], [32, 92]]), 13, { t0: 0, t1: 0 }); ink(c, spline([[42, 96], [26, 98], [10, 94]]), 15, { t1: .5 }); }, 3);
  sprite(B + '.ct_body', 340, 330, 300, .5, .42, c => { lint(c, 170, 190, 116, 104, LINT, { n: 42, seed: 21, amp: .1, w: 10, size: 24, dye: 6 }); for (const s of [-1, 1]) G(c, S([[196, 78], [196 + s * 34, 44], [196 + s * 64, 48], [196 + s * 62, 100], [196 + s * 30, 104]]), K.PINK, { w: 8, size: 11, seed: s + 3 }); G(c, ell(196, 78, 15, 17), K.PINK, { round: 1, w: 7 }); }, 6);
  sprite(B + '.ct_face', 190, 120, 300, .5, .5, c => { lint(c, 95, 60, 72, 42, ['#070311', '#0f081e', '#1a1030', '#2c1d48'], { n: 24, seed: 3, amp: .1, w: 6, out: 0, size: 10, fz: .4 }); for (const [x, r] of [[64, 15], [122, 13]]) { G(c, ell(x, 62, r * 1.1, r), ['#d2601c', '#ffad3a', '#ffe07a', '#fffbdc'], { round: 1, w: 5, size: 5, sh: 0 });  }   }, 4);
  sprite(B + '.ct_pike', 80, 420, 300, .5, .4, c => { pin(c, 40, 20, 40, 384, BTN[0], 21, 10); ink(c, [[40, 60], [40, 6]], 10, { t1: .9, t0: 0 }); }, 3);
  rig('foe/lk_courtier', [{ art: B + '.ct_leg', x: .14, y: .3, m: 'leg', a: 30, ph: 3.14 }, { art: B + '.ct_body', x: 0, y: .42, m: 'wind', a: .2 }, { art: B + '.ct_face', x: -.14, y: .4, m: 'look', a: .04 }, { art: B + '.ct_leg', x: -.12, y: .28, m: 'leg', a: 30 }, { art: B + '.ct_pike', x: -.42, y: .46, m: 'arm', a: 34, r: 8 }]);
  // -------------------------------------------------------------- put together, standing (LintKing.Draw moves every part from here)
  const bone = (n, ax, ay, bx, by, L) => ({ art: `${B}.${n}`, x: +ax.toFixed(3), y: +ay.toFixed(3), r: +(Math.atan2(by - ay, bx - ax) * 57.2958 - 180).toFixed(1) }), at = (n, x, y, o = {}) => ({ art: `${B}.${n}`, x, y, ...o });
  rig(B, [at('mantle', .1, 4.15), at('mantle2', .1, 4.15), at('wing', .1, 4.15), at('wild', 0, 6), at('collar', .15, 4.1), bone('uarm2', -.35, 3.85, -1, 2.95), bone('farm2', -1, 2.95, -1.75, 3.9), bone('hand2', -1.75, 3.9, -2.5, 4.05),
    bone('thigh2', .3, 2.5, .5, 1.25), bone('shin2', .5, 1.25, 1.05, .2), at('shoe2', 1.05, .22), at('torso', .15, 2.5, { r: 3 }), at('hole', .15, 2.5), at('heart.glow', .1, 3.3, { m: 'pulse', a: .14, s: 7 }), at('heart', .1, 3.3, { m: 'pulse', a: .1, s: 7 }), bone('thigh', .02, 2.5, -.58, 1.35), bone('shin', -.58, 1.35, -.82, .12), at('shoe', -.82, .16),
    at('flap', .5, 4.05), at('mask', -.05, 4.46), at('eyes.glow', -.36, 5.2, { k: .8 }), at('eye1', -.52, 5.2, { m: 'eye', a: .03 }), at('eye2', -.04, 5.28, { m: 'eye', a: .03 }), at('crown', .06, 5.84, { r: -13 }), at('needle', -2.1, 2.4, { r: -20 }), bone('uarm', .35, 3.82, -.5, 2.8), bone('farm', -.5, 2.8, -1.95, 2.42), at('hand', -2.1, 2.4, { r: -20 }), at('pad', .4, 4), at('ball', 0, 1.94), at('slit', -.4, 2.1)].map(p => ({ m: 'none', ...p })));
  sprite('face/lintking', 300, 300, 200, .5, .5, c => { const s = ell(150, 150, 139, 139); clipTo(c, s, () => { const put = (f, x, y, k, a = 0) => { c.save(); c.translate(x, y); c.rotate(a); c.scale(k, k); f(c); c.restore(); }; G(c, ell(150, 150, 150, 150), SMOKE, { w: 0, size: 34, tone: (x, y) => .36 - (x + y - 300) / 1500, flow: (x, y) => Math.atan2(y - 260, x - 60) + 1.5, sh: .3 }); put(cc => { cc.translate(-230, -520); SPR[B + '.collar'].fn(cc); }, 168, 282, .62); put(mask, 150, 244, .84); put(cc => { eyeAt(cc, -56, -98, 21, 22, .5); eyeAt(cc, 4, -106, 28, 25, .12); }, 150, 244, .84); put(cc => { cc.translate(-190, -420); crown(cc); }, 156, 106, .5, .2); put(cc => { cc.translate(-170, -90); SPR[B + '.pad'].fn(cc); }, 206, 282, .8); }); outline(c, s, 9); }, 5);
  // ============================================================== his hall
  // the heap he sleeps in: a hill of sweepings with things lost in it. Pivot: middle of its foot
  sprite(B + '.heap', 1500, 760, P, .5, 1 - 716 / 760, c => {
    pin(c, 1130, 420, 1250, 176, BTN[0], 24, 11); pin(c, 420, 440, 318, 214, K.BLUE, 22, 11);
    fill(c, ell(820, 380, 170, 150), SMOKE[1]); mass(c, [
      { p: [[760, 700], [770, 560], [780, 420], [790, 330]], w: [420, 440, 330, 120], t0: .16, t1: .3, locks: 0, fold: 0 },
      { p: [[760, 640], [1000, 610], [1200, 560], [1340, 610], [1450, 690]], w: [200, 330, 270, 160, 8], t0: .24, t1: .46, dye: 3, locks: 8 },
      { p: [[760, 640], [520, 600], [320, 560], [170, 620], [60, 696]], w: [200, 340, 280, 160, 8], t0: .4, t1: .7, dye: 3, locks: 8 },
      { p: [[980, 640], [1060, 470], [1010, 330], [890, 250], [800, 260]], w: [240, 330, 270, 160, 8], t0: .26, t1: .5, dye: 2, locks: 6 },
      { p: [[520, 650], [470, 490], [540, 330], [690, 220], [830, 196], [900, 250]], w: [240, 340, 330, 220, 110, 8], t0: .46, t1: .86, dye: 4, locks: 7 },
      { p: [[620, 690], [700, 560], [840, 500], [960, 540], [1000, 640]], w: [200, 280, 250, 170, 8], t0: .44, t1: .74, dye: 4, locks: 5 },
    ], 71);
    K.btn(c, 372, 600, 46, K.BLUE, { th: '#f3dcb8', seed: 3 }); K.btn(c, 1180, 612, 40, BTN[0], { th: '#ffd9b0', seed: 5 }); K.btn(c, 850, 640, 34, GOLD, { th: '#7a2034', seed: 6 });
    const comb = K.poly([[590, 420], [720, 380], [730, 410], [600, 452]]); G(c, comb, GOLD, { w: 9, size: 10 }); for (let i = 0; i < 8; i++) ink(c, [[606 + i * 16, 446 - i * 5], [614 + i * 16, 492 - i * 5]], 8, { t0: 0, t1: .2 });
    yarn(c, spline([[930, 420], [1010, 460], [1080, 430], [1130, 500], [1090, 560]]), 12, '#c23a3a', { t1: .5 });
  }, 7);
  // a cloud of it, thick enough to stand on. Pivot: the middle of its top
  sprite(B + '.cloud', 1000, 420, P, .5, 1 - 120 / 420, c => {
    mass(c, [
      { p: [[500, 250], [690, 270], [850, 220], [930, 130], [890, 70]], w: [150, 190, 150, 80, 6], t0: .3, t1: .6, dye: 2, locks: 5 },
      { p: [[500, 240], [310, 270], [150, 230], [70, 150], [110, 90]], w: [150, 190, 150, 80, 6], t0: .5, t1: .84, dye: 2, locks: 5 },
      { p: [[330, 220], [440, 310], [590, 340], [720, 300], [760, 250]], w: [120, 170, 150, 90, 6], t0: .3, t1: .4, dye: 2, locks: 4 },
      { p: [[210, 180], [360, 176], [520, 178], [680, 176], [810, 184]], w: [70, 130, 140, 120, 8], t0: .66, t1: .8, dye: 3, locks: 4, fold: .8 },
    ], 81);
    K.btn(c, 640, 262, 26, K.BLUE, { th: '#f3dcb8', seed: 4 });
  }, 6);
  // the long red carpet, seen from the side: a band that repeats. And its roll
  const RUG = ['#2a0716', '#5c1128', '#97203a', '#c63d49', '#e98274'];
  tiled(B + '.carpet', 512, 74, 150, .5, .5, (c, W, H, T) => { const X = []; for (let x = -40; x <= W + 240; x += 6) X.push(x); const top = x => 14 + wave(x, W, 3, 5, 4, 20) * 5, s = [...X.map(x => [x, top(x)]), ...X.slice().reverse().map(x => [x, 58 + wave(x, W, 4, 7, 4, 20) * 4])]; paint(c, s, { cols: RUG, size: 15, seed: 3, tone: (x, y) => .82 - (y - 10) / 80, flow: () => .03 }); ink(c, X.map(x => [x, top(x) + 15]), 9, { col: GOLD[3], t0: 0, t1: 0 }); for (let i = 0; i < 8; i++) T(i * 64 + 20, x => { fill(c, [[x, 36], [x + 14, 44], [x, 52], [x - 14, 44]], GOLD[4]); ink(c, [[x + 24, 60], [x + 22, 71]], 5, { col: GOLD[2], t0: 0, t1: .3 }); ink(c, [[x + 38, 60], [x + 39, 72]], 5, { col: GOLD[3], t0: 0, t1: .3 }); }); ink(c, X.map(x => [x, top(x)]), 9, { t0: 0, t1: 0 }); ink(c, X.map(x => [x, 58 + wave(x, W, 4, 7, 4, 20) * 4]), 9, { t0: 0, t1: 0 }); }, 4);
  sprite(B + '.rugroll', 340, 340, P, .5, .5, c => { G(c, ell(170, 170, 150, 148), RUG, { round: 1, w: 12, size: 20, seed: 4 }); const q = []; for (let i = 0; i < 70; i++) { const a = i * .34, R = 138 - i * 1.85; q.push([170 + Math.cos(a) * R, 170 + Math.sin(a) * R]); } ink(c, spline(q), 15, { col: GOLD[3], t0: 0, t1: .2 }); ink(c, spline(q.map(([x, y]) => [x + 5, y + 7])), 9, { t0: 0, t1: .2 }); fill(c, ell(170, 170, 12, 12), INK); K.hi(c, [[66, 120], [90, 80], [130, 52]], 9, '#ffd0b8'); }, 4);
  // rolled carpets standing on end, the pillars of the hall. Pivot: foot
  const pillar = (cols, trim, sd) => c => { const t = tube([[165, 2210], [168, 1500], [162, 800], [166, 120]], [214, 206, 208, 200], { flat: 1, step: 14 }); limb(c, t, cols, { t0: .4, t1: .56, w: 13, size: 26, seed: sd, sh: .45, cut: .2, form: .4, in: () => {
      for (let y = 210; y < 2200; y += 236) { const z = K.poly([[165, y], [250, y + 104], [165, y + 208], [80, y + 104]], 1.5, sd, 16); fill(c, z, trim[1], .85); outline(c, z, 6, { seed: y }); fill(c, K.poly([[165, y + 52], [206, y + 104], [165, y + 156], [124, y + 104]], 1.5, sd, 16), trim[0], .9); for (const s of [-1, 1]) fill(c, ell(165 + s * 78, y + 222, 11, 11), trim[1], .8); }
      ink(c, spline([[222, 120], [226, 900], [218, 1500], [224, 2210]]), 12, { col: '#120a20', a: .6, t0: 0, t1: 0 }); } });
    G(c, ell(166, 110, 101, 62), cols, { round: 1, w: 12, size: 14 }); const q = []; for (let i = 0; i < 40; i++) { const a = i * .4, R = 1 - i / 44; q.push([166 + Math.cos(a) * 88 * R, 110 + Math.sin(a) * 52 * R]); } ink(c, spline(q), 9, { col: trim[1], t0: 0, t1: .2 });
    for (const y of [620, 1560]) { const b = spline([[54, y - 8], [110, y + 18], [220, y + 18], [276, y - 8]]); ink(c, b, 44, { t0: 0, t1: 0 }); ink(c, b, 28, { col: GOLD[3], t0: 0, t1: 0 }); K.stitch(c, b, 16, 8, 6, GOLD[1], 0); yarn(c, spline([[120, y + 20], [96, y + 90], [118, y + 150]]), 15, GOLD[3], { t1: .4 }); yarn(c, spline([[136, y + 20], [146, y + 80], [136, y + 128]]), 13, GOLD[2], { t1: .4 }); } };
  sprite(B + '.pillar', 330, 2250, P, .5, 1 - 2215 / 2250, pillar(RUG, ['#f0c866', '#3f0d26'], 4), 5);
  sprite(B + '.pillar2', 330, 2250, P, .5, 1 - 2215 / 2250, pillar(['#130b2a', '#2b2257', '#4d4391', '#7f78bd', '#bdb8e0'], ['#e8a0a8', '#f3d9a0'], 9), 5);
  // the drift: what lay under the carpet, knee deep. A band that repeats
  tiled(B + '.drift', 768, 190, P, .5, .5, (c, W, H, T) => { const r = Rng(9), top = x => 62 - Math.abs(Math.sin(x / W * 9.4248)) * 26 - Math.abs(Math.sin(x / W * 15.708 + 1)) * 14, X = []; for (let x = -190; x <= W + 236; x += 6) X.push(x); const s = [...X.map(x => [x, top(x)]), [W + 236, 186], [-190, 186]]; paint(c, s, { cols: SMOKE, size: 28, seed: 6, tone: (x, y) => .95 - (y - 20) / 190 + wave(x, W, 8, 5, 4, 14) * .12, flow: x => .1 + wave(x, W, 5, 3, 4, 30) * .8 }); for (let i = 0; i < 90; i++) { const x0 = r.r(0, W), k = r.r(0, 1), L = r.r(30, 90), a = r.r(-.5, .5); T(x0, x => { const y = lerp(top(x) + 8, 170, k); ink(c, spline([[x, y], [x + L * .5, y - 9 + a * 12], [x + L, y + a * 20]]), r.r(3, 7), { col: i % 11 === 0 ? DYE[i % 5] : i % 3 ? SMOKE[5] : SMOKE[2], a: .7, seed: i }); }); } ink(c, X.map(x => [x, top(x)]), 11, { t0: 0, t1: 0 }); for (let i = 0; i < 34; i++) { const x0 = r.r(0, W), L = r.r(16, 34), a = r.r(-.5, .5); T(x0, x => hair(c, x, top(x), -1.5 + a, L, 7, i % 4 ? INK : DYE[i % 5], i)); } }, 5);

}
