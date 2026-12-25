// Inkwraith: a bottle of ink that spilled over a shelf of stories and drank them all. Very tall, sharp in the shoulder, still pouring;
// the neck of its bottle for a crown, pen nibs for nails, and a shard of saucer for a face. Painted straight; the engine bends it. Faces left.
{
  const K = window.K20, { S, G, ell } = K, B = 'boss/inkwraith', P = 128, INKY = '#07060f', LILAC = '#9d92ee', PALE = '#cfc6ff', CREAM = '#f3e4c2';
  const WET = ['#04030a', '#0a0818', '#15112c', '#282150', '#51479a', '#9a8ff0'], PORC = ['#6b5f86', '#a79db4', '#d8cfd0', '#f2ebdf', '#ffffff'], STEEL = ['#2b2850', '#6a6f9c', '#b0b6d6', '#e9ecf8', '#ffffff'], GOLD = ['#3b1d2a', '#7a4a2a', '#c78c34', '#f0c25a', '#fff0b4'], GLASS = ['#1c3a5e', '#3d7a9c', '#7fc4d2', '#d2f6f2', '#ffffff'];
  // a shape of wet ink: pale rim outside, black inside, a thin inner light
  const wet = (c, s, w = 9, o = {}) => { ink(c, [...s, s[0], s[1]], w * 2.1, { col: INK, closed: true, wob: .2 }); ink(c, [...s, s[0], s[1]], w * 1.25, { col: o.rim || LILAC, closed: true, wob: .35 }); fill(c, s, INKY); if (o.tone !== 0) clipTo(c, s, () => { const b = K.box(s); paint(c, s, { cols: WET, size: o.size || 18, seed: o.seed || 1, layers: 2, alpha: .8, tone: (x, y) => .3 - (x - b.x) / b.w * .14 - (y - b.y) / b.h * .12, flow: o.flow || (() => 1.5) }); }); };
  const shine = (c, pts, w = 8, a = .8, col = PALE) => ink(c, spline(pts), w, { col, a, t0: .5, t1: .5 });
  const drop = (x, y, r, L) => S([[x, y - L], [x + r * .35, y - L * .4], [x + r, y], [x + r * .7, y + r * .75], [x, y + r], [x - r * .7, y + r * .75], [x - r, y], [x - r * .35, y - L * .4]]);
  // ---- ink as one body: any number of shapes, inked round the whole, a rim of light only where the lamp finds it (upper left)
  const tube = (pts, ws, o = {}) => {
    const q = spline(pts, false, 4), n = q.length, L = [0]; for (let i = 1; i < n; i++) L.push(L[i - 1] + Math.hypot(q[i][0] - q[i - 1][0], q[i][1] - q[i - 1][1])); const T = L[n - 1] || 1, sd = o.seed || 1;
    const at = u => { const t = clamp(u) * (ws.length - 1), i = Math.min(ws.length - 2, Math.floor(t)), f = t - i; return lerp(ws[i], ws[i + 1], f * f * (3 - 2 * f)) / 2; };
    const e = q.map((p, i) => { const A = q[Math.max(0, i - 1)], D = q[Math.min(n - 1, i + 1)], d = Math.hypot(D[0] - A[0], D[1] - A[1]) || 1, u = L[i] / T; return { x: p[0], y: p[1], nx: (D[1] - A[1]) / d, ny: -(D[0] - A[0]) / d, w: at(u), u, a: Math.atan2(D[1] - A[1], D[0] - A[0]) }; });
    const side = s => e.map((p, i) => { const j = (n1(L[i] / 90 + s * 40 + sd * 9) - .5) * Math.min(8, p.w * .25); return [p.x + p.nx * s * (p.w + j), p.y + p.ny * s * (p.w + j)]; }), l = side(1), r = side(-1);
    return { sh: [...l, ...r.slice().reverse()], e, line: (v, a = 0, b = 1) => e.filter(p => p.u >= a && p.u <= b).map(p => [p.x + p.nx * p.w * v, p.y + p.ny * p.w * v]) };
  };
  const union = (shapes, dx = 0, dy = 0) => { const p = new Path2D(); for (const s of shapes) K.cw(s).forEach(([x, y], i) => i ? p.lineTo(x + dx, y + dy) : p.moveTo(x + dx, y + dy)); return p; };
  // rim: how far the light creeps in, in px
  const pour = (c, shapes, o = {}) => {
    const { rim = 9, w = 20, tone, flow = () => 1.5, seed = 5, size = 30, col = '#a79bf2' } = o, U = union(shapes); c.save(); c.lineJoin = 'round'; c.strokeStyle = css(INK); c.lineWidth = w; c.stroke(U); c.fillStyle = css(INK); c.fill(U); c.restore();
    c.save(); c.clip(U); c.fillStyle = css(col); c.fill(U); c.clip(union(shapes, rim * .8, rim)); let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9; for (const s of shapes) for (const [x, y] of s) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
    paint(c, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], { cols: WET, size, seed, layers: 3, alpha: .8, flow, tone: tone || ((x, y) => .3 - (x - x0) / (x1 - x0) * .2) }); if (o.in) o.in(); c.restore();
  };
  // a ribbon of light lying on something wet: broad in the middle, gone at both ends
  const gleam = (c, pts, w, col = '#7d71d8', a = .85) => { const q = spline(pts); ink(c, q, w, { col, a, t0: .55, t1: .6, min: .02, wob: .35, seed: w }); ink(c, q.slice(q.length * .25 | 0, q.length * .62 | 0).map(([x, y]) => [x - w * .1, y - w * .05]), w * .4, { col: '#e6e0ff', a: a * .95, t0: .6, t1: .6, min: .02 }); };
  // the crown a drop makes when it lands
  const splash = (x, w, h, n, sd) => { const r = Rng(sd), o = []; for (let i = 0; i < n; i++) { const u = n > 1 ? i / (n - 1) * 2 - 1 : 0, H = h * (1 - Math.abs(u) * .45) * r.r(.75, 1.15), X = x + u * w; o.push(tube([[x + u * w * .5, 14], [X, -H * .3], [X + u * H * .3, -H * .7], [X + u * H * .75, -H]], [w * .7, w * .34, w * .2, 3], { seed: sd + i }).sh); } return o; };

  // -------------------------------------------------------------- the figure: a long back, sharp shoulders, a gown that is still pouring. Foot at 0,0
  const trunk = S([[-46, -500], [-34, -600], [-46, -694], [-78, -764], [-134, -812], [-210, -852], [-296, -916], [-216, -890], [-140, -880], [-78, -892], [-38, -920], [-30, -950], [-58, -972], [-86, -1024], [-84, -1088], [-42, -1132], [20, -1136], [74, -1110], [94, -1050], [76, -984], [42, -952], [48, -918], [94, -896], [170, -892], [240, -916], [330, -976], [264, -884], [190, -826], [112, -776], [72, -704], [46, -610], [54, -500], [4, -440]]);
  const plume = [tube([[40, -1110], [130, -1128], [214, -1084], [270, -1000], [340, -956], [420, -984]], [70, 84, 66, 44, 22, 3], { seed: 3 }), tube([[60, -1050], [136, -1016], [176, -950], [214, -902]], [50, 54, 30, 3], { seed: 4 })];
  const falls = [
    tube([[22, -640], [66, -480], [136, -340], [236, -200], [362, -84], [516, -4]], [50, 124, 160, 128, 84, 34], { seed: 14 }), tube([[40, -530], [112, -340], [146, -170], [142, 0]], [50, 80, 34, 70], { seed: 13 }), tube([[4, -640], [8, -470], [26, -310], [14, -150], [-10, 0]], [50, 110, 84, 42, 96], { seed: 12 }),
    tube([[-8, -640], [-42, -490], [-62, -340], [-116, -180], [-218, -66], [-346, -2]], [50, 96, 112, 86, 58, 26], { seed: 11 }), tube([[40, -600], [150, -490], [270, -400], [390, -352], [500, -384]], [50, 100, 76, 36, 3], { seed: 15 })];
  const hem = [...splash(-318, 34, 96, 4, 1), ...splash(-6, 40, 52, 3, 2), ...splash(144, 26, 60, 3, 3), ...splash(470, 44, 128, 5, 4)];
  const drawBody = c => {
    pour(c, [...plume.map(t => t.sh), ...falls.map(t => t.sh), ...hem, trunk], { rim: 10, w: 19, flow: (x, y) => y > -520 ? 1.57 - (x / (y + 640)) * .9 : 1.57 + x / 500, tone: (x, y) => .24 - x / 1300 + (n2(x / 46, y / 150) - .5) * .22 + smooth(-700, -900, y) * .06, in: () => {
      // folds: the dark between the falls runs up into the waist
      for (const q of [[[-14, -640], [-24, -480], [-22, -330], [-50, -200]], [[20, -640], [44, -470], [78, -320], [90, -170]], [[36, -600], [110, -440], [170, -300], [190, -180]]]) ink(c, spline(q), 26, { col: '#030208', a: .95, t0: .5, t1: .2 });
      ink(c, spline([[10, -900], [22, -800], [10, -690], [6, -580]]), 30, { col: '#030208', a: .8, t0: .3, t1: .5 });
      gleam(c, [[-250, -876], [-160, -826], [-88, -756], [-50, -670], [-36, -570]], 22); gleam(c, [[-46, -540], [-74, -380], [-120, -230], [-210, -100], [-290, -40]], 26); gleam(c, [[0, -480], [4, -330], [2, -180], [-20, -50]], 15, '#5a4fb4'); gleam(c, [[70, -520], [150, -380], [250, -240], [360, -130], [450, -62]], 30); gleam(c, [[110, -330], [136, -200], [130, -70]], 9, '#5a4fb4');
      gleam(c, [[80, -570], [160, -504], [262, -424], [360, -380]], 13); gleam(c, [[110, -880], [160, -846], [110, -790], [66, -700]], 13, '#4b419a', .8); gleam(c, [[60, -1124], [140, -1122], [214, -1070], [268, -1000]], 18); gleam(c, [[-40, -950], [-26, -920], [-60, -888]], 8, '#5a4fb4');
      c.textAlign = 'center'; for (const [t, x, y, s, a, al] of [['once upon', -84, -300, 34, -1.22, .5], ['her name', 214, -296, 38, .86, .55]]) { c.save(); c.translate(x, y); c.rotate(a); c.font = `italic ${s}px Georgia`; c.fillStyle = css('#cfc6ff', al); c.fillText(t, 0, 0); c.restore(); }
      const g = c.createLinearGradient(0, -120, 0, 10); g.addColorStop(0, 'rgba(4,3,12,0)'); g.addColorStop(1, 'rgba(4,3,12,.75)'); c.fillStyle = g; c.fillRect(-420, -120, 940, 160);
    } });
    for (const [x, y, r] of [[526, -372, 10], [556, -346, 6], [448, -1010, 8], [470, -1040, 5]]) { const d = drop(x, y, r, r * 2); ink(c, [...d, d[0]], 9, { closed: true }); fill(c, d, '#15112c'); K.hi(c, [[x - r * .5, y], [x - r * .2, y - r]], 4, '#a79bf2'); }
  };
  // -------------------------------------------------------------- the face: a long shard of a white saucer, its blue band still on it. Centre at 0,0
  const CHINA = ['#5a4f80', '#9a90b4', '#d3ccd6', '#f3eee6', '#ffffff'], shell = S([[-34, 206], [-68, 120], [-86, 20], [-78, -76], [-40, -150], [18, -172], [62, -138], [74, -56], [56, 40], [20, 130]]);
  const slit = (x, y, w, h, a) => { const C = Math.cos(a), s = Math.sin(a); return S([[-w * .3, -h], [w * .8, -h * .3], [w * .5, h * .6], [-w * .1, h], [-w, h * .2], [-w * .8, -h * .5]].map(([X, Y]) => [x + X * C - Y * s, y + X * s + Y * C])); };
  const EL = slit(-42, -14, 15, 40, .16), ER = slit(24, -24, 19, 48, -.14);
  const drawMask = (c, torn) => {
    const cut = torn ? K.poly([[-34, 206], [-68, 120], [-86, 20], [-78, -76], [-40, -150], [-6, -166], [-20, -120], [8, -92], [-14, -50], [6, -10], [-16, 34], [10, 70], [-10, 112], [8, 142]], 3, 1.5, 16) : shell; if (torn) fill(c, cut.map(([x, y]) => [x + 9, y + 5]), '#3a2f6a');
    G(c, cut, CHINA, { size: 22, seed: 3, w: 14, sh: .1, tone: (x, y) => .92 - (x + 80) / 330 - smooth(0, 200, y) * .2, flow: (x, y) => 1.5 - x / 260, in: () => {
      fill(c, S([[36, -180], [100, -140], [100, 60], [20, 210], [-30, 220], [18, 90], [44, -20], [50, -100]]), '#2a1a5c', .4);
      for (const [d, w, col] of [[20, 12, '#3f66b8'], [36, 4, '#3f66b8']]) ink(c, spline([[-34 + d * .3, 206 - d * 1.6], [-68 + d, 116], [-86 + d, 20], [-78 + d, -72], [-40 + d * .8, -150 + d * .8], [18, -172 + d]]), w, { col, a: .85, t0: .1, t1: .3 });
    } });
    ink(c, spline([[10, -168], [0, -130], [14, -108], [2, -84]]), 8, { t0: 0, t1: .6 }); ink(c, spline([[14, -108], [34, -98], [40, -84]]), 5, { t0: 0, t1: .6 }); ink(c, spline([[-74, 70], [-52, 62], [-40, 78], [-22, 72]]), 6, { t0: 0, t1: .6 });
    for (const s of torn ? [EL] : [EL, ER]) { fill(c, s, '#04030a'); outline(c, s, 7); } K.hi(c, [[-74, -30], [-68, -86], [-36, -136]], 9);
  };
  const eyeArt = (c, x, y, r) => { const e = ell(x, y, r * .5, r * .92, 0, 24); fill(c, e, '#fff6ea'); outline(c, e, r * .14); }, lit = (c, s, x, y) => { glow(c, x, y, 62, '#b8a4ff', .7); fill(c, s.map(([X, Y]) => [lerp(X, x, .3), lerp(Y, y, .26)]), '#f4eeff'); };
  // the neck of the bottle it came out of, broken off, worn as a crown. Pivot: the ring
  const drawCrown = c => {
    const s = K.poly([[-92, 26], [-112, -40], [-118, -128], [-84, -62], [-66, -96], [-44, -46], [-22, -214], [16, -58], [40, -104], [58, -50], [112, -164], [106, -40], [92, 26], [46, 42], [0, 46], [-46, 42]], 7, 1.5, 22); c.save(); c.globalAlpha = .93; G(c, s, GLASS, { size: 16, w: 12, seed: 6, tone: (x, y) => .66 - x / 300 - y / 420 + Math.sin(x / 15) * .08 }); c.restore();
    clipTo(c, s, () => fill(c, S([[34, -200], [130, -190], [130, 60], [30, 60], [44, -30]]), '#1a1450', .4)); const l = ell(0, 26, 98, 20, 0, 30); ink(c, l, 28, { closed: true, wob: .1 }); ink(c, [...l, l[0], l[1]], 16, { col: '#4a94ac', closed: true, wob: .1 }); ink(c, l.slice(2, 40).map(([x, y]) => [x, y + 2]), 6, { col: '#a9e6ea', a: .8 }); K.hi(c, [[-90, 4], [-100, -50], [-104, -96]], 8, '#ffffff', .95); K.hi(c, [[-26, -40], [-24, -110], [-20, -170]], 7, '#ffffff', .9);
  };
  K.cast(B, P, [
    { n: 'halo.glow', b: [-560, -1420, 560, -300], p: [0, -860], d: c => glow(c, 0, -860, 555, '#8f84ff', .34), g: 0 },
    { n: 'pool', b: [-480, -50, 640, 70], p: [0, 0], d: c => { pour(c, [S([[-460, 6], [-330, -10], [-190, -4], [-100, -14], [0, -18], [90, -8], [190, -14], [330, -10], [480, -14], [620, 6], [440, 26], [230, 30], [40, 42], [-160, 34], [-330, 26]])], { rim: 6, w: 18, flow: () => 0, size: 16 }); gleam(c, [[-380, 2], [-280, -6], [-190, 0]], 9); gleam(c, [[250, -8], [340, -10], [410, -2]], 7); } },
    { n: 'body', b: [-440, -1170, 620, 40], p: [0, 0], d: drawBody },
    { n: 'crown', b: [-130, -230, 130, 70], p: [0, 0], at: [0, -1130], d: drawCrown },
    { n: 'label', b: [-60, -20, 70, 170], p: [0, 0], at: [90, -1110], m: 'sway', a: 8, s: 1.8, d: c => { ink(c, spline([[0, -6], [6, 24], [2, 50]]), 6, { col: '#d8263a', t0: 0, t1: 0 }); const s = K.poly([[-36, 60], [4, 36], [44, 58], [46, 146], [22, 138], [4, 152], [-16, 140], [-40, 148]], 4, 2, 18); G(c, s, ['#5d3f4e', '#a07a68', '#d9b98c', '#f2dfb2', '#fff6dc'], { size: 12, w: 8 }); c.font = 'italic bold 38px Georgia'; c.textAlign = 'center'; c.fillStyle = '#2a2048'; c.fillText('Ink', 3, 110); fill(c, blob(2, 56, 6, 6, 8), INK); } },
    { n: 'mask', b: [-110, -190, 100, 224], p: [0, 0], at: [-34, -1010], d: c => drawMask(c, 0) },
    { n: 'maskb', b: [-110, -190, 100, 224], p: [0, 0], at: [-34, -1010], d: c => drawMask(c, 1) },
    { n: 'look.glow', b: [-120, -110, 110, 90], p: [0, 0], at: [-34, -1010], d: c => { lit(c, EL, -42, -14); lit(c, ER, 24, -24); }, g: 0 },
    { n: 'big.glow', b: [-130, -130, 130, 130], p: [0, 0], at: [-6, -1030], d: c => { glow(c, 0, 0, 128, '#ff8fd6', .6); eyeArt(c, 0, 0, 74); }, g: 2 },
  ]);
  sprite(B + '.eye.glow', 150, 130, 128, .5, .5, c => { glow(c, 75, 65, 60, '#b39cff', .5); eyeArt(c, 75, 65, 36); }, 2);
  // an arm: runs left to right, shoulder to wrist. Thin, wet, lit along the top
  sprite(B + '.limb', 1024, 176, 128, 0, .5, c => {
    const t = [], b = []; for (let i = 0; i <= 50; i++) { const x = -10 + i * 21; t.push([x, 44 + (n1(i * .5) - .5) * 12]); b.push([x, 126 + (n1(i * .45 + 9) - .5) * 16]); } const r = Rng(8), ds = []; for (let i = 0; i < 5; i++) { const x = 220 + i * 160 + r.r(-20, 20), L = r.r(14, 30); ds.push(drop(x, 128 + L * .8, r.r(7, 11), L + 12)); }
    pour(c, [[...spline(t), ...spline(b.slice().reverse())], ...ds], { rim: 9, w: 22, size: 22, flow: () => .05, tone: (x, y) => .34 - (y - 60) / 260 }); for (let i = 0; i < 4; i++) gleam(c, [[30 + i * 250, 74], [120 + i * 250, 68], [230 + i * 250, 76]], 14);
  }, 6);
  // what hangs from it: a sleeve in long wet tatters. Top edge follows the arm, shoulder end at the left
  sprite(B + '.sleeve', 760, 460, 128, 0, 1, c => {
    const top = [[4, 8], [200, 4], [400, 6], [600, 4], [756, 10]], low = [[756, 40], [700, 90], [640, 210], [606, 330], [596, 440], [566, 330], [540, 230], [500, 200], [470, 300], [436, 400], [416, 300], [390, 210], [340, 190], [316, 270], [276, 350], [262, 250], [226, 160], [170, 150], [120, 190], [96, 130], [40, 60]];
    pour(c, [[...spline(top), ...spline(low)]], { rim: 9, w: 18, size: 26, flow: () => 1.45, tone: (x, y) => .26 - y / 1500 + Math.sin(x / 34 + y / 90) * .08, in: () => { for (const x of [130, 250, 360, 470, 580]) ink(c, spline([[x + 40, 0], [x + 24, 110], [x + 16, 260]]), 22, { col: '#030208', a: .9, t0: .1, t1: .7 }); for (const [x, L] of [[190, 200], [420, 280], [590, 320]]) gleam(c, [[x + 10, 30], [x, L * .5], [x - 6, L]], 14, '#6a5fc4'); } });
    for (const [x, y] of [[596, 446], [276, 356], [437, 406]]) { const d = drop(x, y, 9, 20); fill(c, d, INK); }
  }, 6);
  const nib = (c, a, L, w, x0 = 0, y0 = 0) => { c.save(); c.translate(x0, y0); c.rotate(a); const s = S([[10, -w * .5], [-L * .22, -w * .62], [-L * .5, -w * .56], [-L * .8, -w * .2], [-L, 0], [-L * .8, w * .2], [-L * .5, w * .56], [-L * .22, w * .62], [10, w * .5]]); G(c, s, STEEL, { size: 12, w: 10, tone: (x, y) => .86 - y / w * .5 + x / L * .1, sh: .3, in: () => fill(c, S([[-L * .66, -w], [-L * .72, 0], [-L * .66, w], [-L * 1.1, w], [-L * 1.1, -w]]), INKY) }); ink(c, [[-L * .32, 0], [-L * .96, 0]], 5, { t0: 0 }); fill(c, blob(-L * .32, 0, 7, 7, 9), INK); K.hi(c, [[-L * .1, -w * .34], [-L * .4, -w * .34], [-L * .62, -w * .2]], 5); const b = S([[24, -w * .6], [-L * .1, -w * .7], [-L * .1, w * .7], [24, w * .6]]); G(c, b, GOLD, { size: 8, w: 8 }); c.restore(); };
  // a long hand pointing left: four thin fingers of ink, each with a pen nib for a nail, and a thumb. Pivot at the wrist
  const hand = (c, x, y) => { c.save(); c.translate(x, y); const F = [[[[-40, 14], [-46, 58], [-84, 92]], .75, 66], [[[-60, -24], [-120, -64], [-176, -60]], -.12, 84], [[[-66, -8], [-136, -20], [-196, -4]], .16, 92], [[[-62, 10], [-126, 22], [-176, 48]], .5, 84], [[[-54, 18], [-100, 52], [-138, 92]], .82, 72]];
    for (const [p, a, L] of F) { const q = p[2]; nib(c, -a, L, 27, q[0], q[1]); } pour(c, [S([[50, -26], [0, -34], [-50, -36], [-78, -14], [-74, 16], [-40, 28], [0, 24], [50, 24]]), ...F.map(([p], i) => tube(p, [34, 24, 27], { seed: i + 2 }).sh)], { rim: 6, w: 15, size: 14, flow: () => .1 }); gleam(c, [[24, -18], [-20, -24], [-60, -18]], 9); c.restore(); };
  sprite(B + '.hand', 420, 300, 128, 340 / 420, .5, c => hand(c, 340, 140), 5);
  sprite(B + '.spike', 90, 210, 128, .5, 40 / 210, c => { c.translate(45, 160); c.rotate(1.5708); nib(c, 0, 140, 46); }, 5);
  // ------------------------------------------------------------------ what it leaves about
  sprite(B + '.ripple', 460, 120, 128, .5, .5, c => { const s = S([[20, 62], [90, 42], [170, 38], [230, 14], [296, 36], [370, 42], [440, 62], [360, 84], [230, 96], [100, 84]]); wet(c, s, 9, { flow: () => 0 }); for (const x of [170, 292]) { glow(c, x, 56, 30, '#b8a4ff', .8); fill(c, S([[x - 17, 56], [x, 48], [x + 17, 55], [x, 64]]), '#f2ecff'); } shine(c, [[96, 56], [140, 50]], 7); }, 4);
  sprite(B + '.splash', 640, 640, 128, .5, 60 / 640, c => { const r = Rng(6), p = [[40, 596]]; for (let i = 0; i < 9; i++) { const u = i / 8, x = 90 + u * 460, h = 150 + Math.sin(u * 3.1416) * 380 * (i % 2 ? .58 : 1), l = (u - .5) * 130; p.push([x + l - 12, 580 - h], [x + l + 12, 580 - h + 5]); if (i < 8) p.push([x + 30 + l * .4, 580 - h * .3]); } p.push([600, 596], [320, 616]); wet(c, spline(p, true), 11, { size: 26 }); for (let i = 0; i < 7; i++) { const x = 140 + i * 60; shine(c, [[x, 540], [x + (x - 320) * .1, 440], [x + (x - 320) * .22, 360 + Math.abs(i - 3) * 34]], 8, .6); } for (let i = 0; i < 12; i++) { const a = r.r(-2.7, -.45), d = r.r(330, 500), q = r.r(9, 19), x = 320 + Math.cos(a) * d * .62, y = 570 + Math.sin(a) * d; fill(c, blob(x, y, q + 6, q + 6, 10), LILAC); fill(c, blob(x, y, q, q, 10), INKY); } }, 4);
  sprite(B + '.bubble', 90, 90, 128, .5, .5, c => { const s = blob(45, 45, 32, 32, 14, .02); ink(c, [...s, s[0]], 15, { closed: true }); ink(c, [...s, s[0]], 8, { col: LILAC, closed: true }); fill(c, s, '#15112c', .85); shine(c, [[26, 42], [32, 28], [46, 23]], 7, .95, '#ffffff'); }, 2);
  // a drip gathering on the ceiling: hangs down from its pivot
  sprite(B + '.gather', 150, 190, 128, .5, 176 / 190, c => { const s = S([[4, -10], [30, 22], [52, 42], [58, 84], [50, 124], [75, 166], [100, 124], [92, 84], [98, 42], [120, 22], [146, -10]]); wet(c, s, 9); shine(c, [[60, 116], [58, 128], [66, 146]], 7, .95); }, 4);
  // the flood's surface: repeats
  tiled(B + '.flood', 768, 260, 128, .5, 200 / 260, (c, W, H, T) => { const a = x => 46 + wave(x, W, 3, 5, 1, 7) * 17, t = []; for (let x = -10; x <= W + 190; x += 7) t.push([x, a(x)]); ink(c, t, 30, { t0: 0, t1: 0 }); ink(c, t, 17, { col: LILAC, t0: 0, t1: 0, wob: .35 }); fill(c, [...t, [W + 200, 262], [-20, 262]], INKY); ink(c, t.map(([x, y]) => [x, y + 24]), 6, { col: '#5a4fb4', t0: 0, t1: 0, a: .8 }); const r = Rng(6); c.textAlign = 'center'; for (const [w, x, y] of [['once', 90, 118], ['little', 262, 150], ['thread', 440, 112], ['home', 610, 152], ['never', 160, 200], ['again', 520, 208]]) T(x, X => { c.font = 'italic 40px Georgia'; c.fillStyle = 'rgba(185,174,255,.42)'; c.fillText(w, X, y); }); for (let i = 0; i < 8; i++) { const X = r.r(0, W), q = r.r(7, 15), y = a(X) - r.r(4, 14); T(X, x => { fill(c, blob(x, y, q + 5, q + 5, 10), LILAC); fill(c, blob(x, y, q, q, 10), INKY); }); } }, 4);
  // ------------------------------------------------------------------ the other body: what the ink runs on walls in. Low, long-necked, still dripping. Head end left, belly down; the engine gives it legs and hangs the mask on the neck. Pivot: the middle
  sprite(B + '.crawl', 1000, 520, 128, 540 / 1000, .5, c => {
    c.translate(540, 260); const torso = tube([[-210, -10], [-120, -52], [0, -66], [130, -40], [230, 10]], [96, 150, 172, 140, 66], { seed: 3 }), neck = tube([[-150, -40], [-250, -70], [-330, -44], [-372, 8]], [110, 74, 54, 50], { seed: 5 }), belly = tube([[-150, 20], [-20, 40], [130, 26]], [70, 92, 50], { seed: 8 });
    const tails = [[[190, 0], [300, 30], [380, 6], [440, 34]], [[180, 24], [270, 80], [350, 92], [410, 130]], [[170, -30], [280, -40], [360, -84], [430, -78]]].map((p, i) => tube(p, [70, 44, 24, 5], { seed: 11 + i })), spikes = [[-110, -96, -84, 92], [-30, -128, -30, 118], [58, -118, 40, 104], [136, -84, 74, 84]].map(([x, y, lx, L], i) => tube([[x, y + 34], [x + lx * .3 + 14, y - L * .45], [x + 40 + i * 12, y - L]], [52, 26, 5], { seed: 20 + i }));
    const drips = [[-90, 74, 13, 46], [10, 92, 16, 64], [96, 72, 11, 40]].map(([x, y, r, L]) => drop(x, y + L * .4, r, L));
    pour(c, [...tails.map(t => t.sh), ...spikes.map(t => t.sh), belly.sh, torso.sh, neck.sh, ...drips], { rim: 9, w: 20, size: 26, flow: (x, y) => .1, tone: (x, y) => .34 - y / 420 - (x + 300) / 2600 });
    gleam(c, neck.line(.45, .15, .9), 12); gleam(c, torso.line(.55, .1, .62), 17); gleam(c, torso.line(.1, .4, .9), 9); for (const t of tails) gleam(c, t.line(.3, .15, .7), 8); for (const t of spikes) gleam(c, t.line(-.3, .15, .8), 6);
  }, 6);
  // Bead's shadow, when it has stopped being Bead's: a lopsided ball and a loose end, flat black. Stands on its pivot
  sprite(B + '.shade', 420, 380, 128, .5, 40 / 380, c => { const s = S([[60, 338], [44, 250], [62, 150], [128, 74], [212, 48], [296, 78], [346, 146], [360, 238], [338, 322], [290, 346], [200, 350], [110, 350]]); c.globalAlpha = .92; fill(c, s, '#05040c'); ink(c, spline([[300, 100], [352, 66], [372, 30], [404, 34]]), 22, { col: '#05040c', t0: 0, t1: .3 }); c.globalAlpha = .5; ink(c, [...s, s[0], s[1]], 10, { col: '#3b3277', closed: true, wob: .6 }); }, 3);
  // what it spits. Shots turn to face the way they fly: nose to the right
  sprite('shot/inkwraith_drop', 170, 90, 160, 110 / 170, .5, c => { c.translate(110, 45); c.rotate(-1.5708); const s = drop(0, 0, 28, 92); wet(c, s, 7, { size: 10 }); shine(c, [[-14, 4], [-12, -14], [-5, -32]], 7, .95); }, 3);
  sprite('shot/inkwraith_gob', 240, 200, 160, .55, .5, c => { const s = S([[210, 100], [190, 146], [138, 168], [86, 152], [40, 160], [66, 126], [14, 104], [62, 78], [36, 40], [92, 50], [142, 30], [192, 54]]); wet(c, s, 9, { size: 16 }); shine(c, [[106, 60], [142, 48], [172, 60]], 8, .9); for (const [x, y] of [[150, 88], [150, 122]]) { glow(c, x, y, 24, '#b8a4ff', .8); fill(c, blob(x, y, 9, 7, 10), '#f2ecff'); } }, 3);
  sprite('face/inkwraith', 300, 300, 200, .5, .5, c => { const R = ell(150, 150, 139, 139); c.save(); clipTo(c, R, () => { G(c, ell(150, 150, 150, 150), ['#141a48', '#26347c', '#4458ac', '#7a8ad0'], { w: 0, size: 34, tone: (x, y) => .8 - Math.hypot(x - 90, y - 80) / 330, flow: (x, y) => Math.atan2(y - 80, x - 90) + 1.57, sh: .3 }); c.save(); c.translate(162, 748); c.scale(.55, .55); drawBody(c); c.translate(4, -1120); c.rotate(.12); drawCrown(c); c.rotate(-.12); c.translate(-38, 110); drawMask(c, 0); lit(c, EL, -42, -14); lit(c, ER, 24, -24); c.restore(); }); c.restore(); outline(c, R, 9); }, 5);
}
