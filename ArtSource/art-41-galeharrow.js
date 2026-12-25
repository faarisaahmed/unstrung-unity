// Galeharrow, the Wind Without Rest: a thunderhead of slate quilting that learned the shape of a bird. Wings of torn weather-cloth, a skull of
// carved bone with a far tower's lit window for an eye, fish-hooks for talons, and a tower's weathervane through its head: the vane tells the wind.
// All parts share one space: 128 px per unit, the middle of the body at 0,0, facing left.
{
  const K = window.K20, { G, S } = K, B = 'boss/galeharrow', P = 128;
  const ST = ['#0b0f1d', '#1b2539', '#36455f', '#5f748f', '#9db2c4', '#eaf2f4'], FAR = ['#080a15', '#101625', '#1c2539', '#2f3d55', '#4b5e79', '#7a8fa6'], NR = ['#090c18', '#151d30', '#283650', '#485c79', '#869cb3', '#dbe7ec'], BONE = ['#43344a', '#8a7780', '#c9b699', '#efe2c4', '#fffaec'], IRON = ['#0d0b16', '#211d2e', '#3e3a4c', '#6a6676', '#a8a4a8', '#e4ddd0'], GOLD = ['#3b1d36', '#7d3f33', '#c57a2e', '#f3b548', '#ffe99c'];
  const LINE = '#dcecf8', ICE = '#c4f0ff', parts = [], add = q => parts.push(q), rot = (c, x, y, a, f) => { c.save(); c.translate(x, y); c.rotate(a); f(); c.restore(); };
  /// a strip of storm-cloth on a quill: `a` is where it points, `b` how much it droops
  const plume = (c, x, y, a, L, w, cols, seed, o = {}) => rot(c, x, y, a, () => {
    const r = Rng(seed), b = o.b ?? .06, D = u => b * L * u * u, n1 = r.r(.5, .64), n2_ = r.r(.72, .84), q = [];
    for (const [u, v] of [[0, -.16], [.12, -.38], [.4, -.5], [.72, -.46], [.9, -.3], [1, .02]]) q.push([u * L, v * w + D(u)]);
    for (const [u, v] of [[.93, .3], [n2_ + .05, .44], [n2_, .1], [n2_ - .035, .47], [n1 + .04, .52], [n1, .2], [n1 - .03, .5], [.2, .42], [.05, .2]]) q.push([u * L, v * w + D(u)]);
    const sh = spline(q, true, 5); if (o.tail) { sh.length = 0; sh.push(...spline([[0, -w * .2], [L * .5, -w * .42 + D(.5)], [L, -w * .5 + D(1)]]), ...[[L * .86, D(.86)], [L, w * .5 + D(1)]], ...spline([[L, w * .5 + D(1)], [L * .5, w * .42 + D(.5)], [0, w * .2]])); }
    G(c, sh, cols, { seed, w: o.lw || 9, size: Math.max(10, w * .24), ang: 0, sh: .22, bend: .12, tone: (X, Y) => { const u = X / L, v = (Y - D(u)) / w; return .5 - v * .42 + smooth(.1, .5, u) * .16 - smooth(.78, .97, u) * .34 - smooth(.3, 0, u) * .16; }, in: () => {
      for (let i = 0; i < 9; i++) { const u = .12 + i * .092 + r.r(-.02, .02), s = i % 2 ? 1 : -1; ink(c, spline([[u * L, D(u)], [(u + .06) * L, D(u) + s * w * .24], [(u + .1) * L, D(u) + s * w * .48]]), 3.4, { a: .5, t0: .1, t1: .7 }); }
      if (o.band) for (const [u, k] of o.band) ink(c, spline([[u * L, -w * .6 + D(u)], [(u + .02) * L, D(u)], [u * L, w * .6 + D(u)]]), k, { col: o.bc || GOLD[3], a: .9, t0: 0, t1: 0 });
    } });
    const mid = [0, .3, .6, .9].map(u => [u * L, D(u)]); ink(c, spline(mid), 8, { t0: 0, t1: .8 }); ink(c, spline(mid), 4, { col: o.quill || '#c9d6e2', t0: 0, t1: .8, a: .95 });
    ink(c, spline([[.16, -.37], [.42, -.44], [.72, -.4], [.9, -.26]].map(([u, v]) => [u * L, v * w + D(u)])), 4.5, { col: LINE, a: o.rim ?? .75, t0: .4, t1: .5, wob: .5 });
  });
  /// batting stuffed in slate cloth: a heap of puffs with one ink edge, a curl and a run of quilting on each
  const cloud = (c, puffs, cols, o = {}) => {
    const lw = o.w || 11; for (const [x, y, r] of puffs) fill(c, blob(x, y, r + lw * .8, r + lw * .8, 20, .02, x), INK);
    puffs.forEach(([x, y, r], i) => { const sh = blob(x, y, r, r, 22, .018, i + 3); G(c, sh, cols, { w: 0, seed: i + 2, size: r * .24, sh: .26, tone: (X, Y) => .8 - (Y - y + r) / r * .32 - (X - x) / r * .13, flow: (X, Y) => Math.atan2(Y - y, X - x) + 1.57 });
      ink(c, spline([-3.3, -2.8, -2.2, -1.6, -1, -.4, .1].map(a => [x + Math.cos(a) * r, y + Math.sin(a) * r])), lw * .62, { t0: .3, t1: .3 }); ink(c, spline([-2.7, -2.2, -1.7, -1.2].map(a => [x + Math.cos(a) * r * .87, y + Math.sin(a) * r * .87])), Math.max(4, r * .07), { col: LINE, a: o.rim ?? .8, t0: .4, t1: .5 });
      if (r > 30) { const c_ = []; for (let k = 0; k < 15; k++) { const a = k * .42 + i, q = r * (.56 - k * .033); c_.push([x + Math.cos(a) * q, y + r * .08 + Math.sin(a) * q * .9]); } ink(c, spline(c_), Math.max(3, r * .05), { col: cols[0], a: .55, t0: .5, t1: .3 }); }
      if (r > 48 && o.st !== 0) K.stitch(c, spline([-.5, .1, .7, 1.3].map(a => [x + Math.cos(a) * r * .74, y + Math.sin(a) * r * .74])), 20, 11, 4, '#b9cbe0'); });
  };
  /// a storm's vein, done in zig-zag stitch
  const vein = (c, p, w) => { ink(c, p, w * 4.5, { col: '#6cc4ff', a: .22, t0: .2, t1: .4 }); ink(c, p, w * 2, { col: '#7ad4ff', a: .75, t0: 0, t1: .6, wob: .3 }); ink(c, p, w, { col: '#f4fdff', t0: 0, t1: .6, wob: .3 }); };
  const zig = (pts, w, seed, d = 34) => { const r = Rng(seed), o = []; for (let i = 0; i < pts.length - 1; i++) { const [a, b] = pts[i], [x, y] = pts[i + 1], L = Math.hypot(x - a, y - b) || 1, n = Math.max(1, Math.round(L / d)); for (let k = 0; k < n; k++) { const s = (o.length % 2 ? 1 : -1) * w * r.r(.5, 1); o.push([lerp(a, x, k / n) - (y - b) / L * s, lerp(b, y, k / n) + (x - a) / L * s]); } } o.push(pts[pts.length - 1]); return o; };

  // ================================================================= wings. Drawn reaching right from the joint at 0,0; the far one is the same, mirrored and in shadow
  const arm = (c, cols, sd) => {
    for (let i = 7; i >= 0; i--) { const k = i / 7; plume(c, lerp(-20, 356, k), 26 - k * 26, 1.62 - k * .2, lerp(262, 356, k), 84, cols, sd + i, { rim: sd < 50 ? .75 : .3, b: -.05 }); }
    for (let i = 7; i >= 0; i--) { const k = (i + .4) / 7; plume(c, lerp(-14, 360, k), 8 - k * 24, 1.66 - k * .22, lerp(150, 190, k), 70, cols.slice(1), sd + 20 + i, { rim: sd < 50 ? .9 : .4, b: -.05 }); }
    cloud(c, [[150, -92, 44], [262, -84, 38], [40, -66, 50], [352, -8, 46], [292, -36, 58], [206, -44, 72], [98, -30, 66], [2, 4, 82]], cols, { rim: sd < 50 ? .85 : .35 });
  };
  const hand = (c, cols, sd) => {
    for (let i = 5; i >= 0; i--) { const k = i / 5; plume(c, lerp(6, 268, k), 14 + k * 4, 1.4 - k * .62, lerp(360, 452, k), 80, cols, sd + i, { rim: sd < 50 ? .75 : .3, b: -.06, band: [[.78, 9]], bc: cols[4] }); }
    for (let i = 5; i >= 0; i--) { const k = (i + .3) / 5; plume(c, lerp(4, 262, k), 4 + k * 6, 1.44 - k * .62, lerp(184, 200, k), 62, cols.slice(1), sd + 20 + i, { rim: sd < 50 ? .9 : .4, b: -.05 }); }
    cloud(c, [[96, -48, 30], [264, 10, 28], [214, -2, 38], [140, -14, 50], [58, -10, 46], [0, 0, 56]], cols, { rim: sd < 50 ? .85 : .35 });
  };
  const tip = (c, cols, sd) => { for (let i = 3; i >= 0; i--) { const k = i / 3; plume(c, k * 14, 6 - k * 10, .66 - k * .72, lerp(440, 520, Math.sin(k * 2.4)), 68, cols, sd + i, { rim: sd < 50 ? .8 : .35, b: -.05 - .05 * k, band: [[.72, 9], [.8, 5]], bc: cols[4] }); } cloud(c, [[52, 4, 20], [6, 4, 34]], cols, { rim: sd < 50 ? .85 : .35 }); };
  const flip = f => c => { c.scale(-1, 1); f(c); };
  const AR = [-100, -150, 470, 410], HA = [-80, -90, 640, 440], TI = [-60, -130, 560, 390], mir = ([a, b, x, y]) => [-x, b, -a, y];
  add({ n: 'ftip', b: mir(TI), p: [0, 0], at: [-560, -100], d: flip(c => tip(c, FAR, 60)) }); add({ n: 'fhand', b: mir(HA), p: [0, 0], at: [-300, -110], d: flip(c => hand(c, FAR, 70)) }); add({ n: 'farm', b: mir(AR), p: [0, 0], at: [-60, -90], d: flip(c => arm(c, FAR, 100)) });

  // ---- the tail: swallow-tailed weather flags off the tower tops, streaming
  const flag = (c, L, w, sd, cols) => plume(c, 0, 0, 0, L, w, cols, sd, { tail: 1, b: .04, band: [[.6, 26], [.72, 12]], bc: sd % 2 ? '#e2b355' : '#d9e4ea', quill: '#e7d3a0' });
  add({ n: 'tail1', b: [-40, -90, 560, 130], p: [0, 0], at: [190, 40], d: c => flag(c, 520, 88, 4, FAR) }); add({ n: 'tail2', b: [-40, -90, 620, 130], p: [0, 0], at: [205, 20], d: c => flag(c, 580, 96, 7, ST) }); add({ n: 'tail3', b: [-40, -90, 500, 130], p: [0, 0], at: [190, -4], d: c => flag(c, 450, 84, 6, ST) });

  // ---- legs: cloth breeches, a shank of bone, fish-hooks
  const leg = (c, cols, sd) => {
    const hook = (x, y, a, L) => rot(c, x, y, a, () => { const q = spline([[0, 0], [L * .5, -8], [L * .94, 12], [L, 52], [L * .74, 74], [L * .56, 56]]); ink(c, q, 25, { t0: 0, t1: .5 }); ink(c, q, 12, { col: IRON[3], t0: 0, t1: .6 }); ink(c, q.map(([u, v]) => [u - 3, v - 3]), 4, { col: IRON[5], t0: .1, t1: .6, a: .9 }); G(c, K.poly([[L * .56, 58], [L * .76, 40], [L * .5, 36]], 2, .5, 14), IRON, { w: 5 }); });
    hook(20, 212, .5, 62); const sh = S([[-16, 90], [-13, 150], [-22, 206], [-8, 226], [18, 224], [24, 204], [12, 150], [18, 90]]); G(c, sh, BONE, { w: 9, seed: sd, tone: x => .72 - x / 70 }); for (const y of [126, 150, 174]) ink(c, [[-15, y], [0, y + 5], [15, y]], 5, { a: .7 });
    hook(-4, 216, 2.5, -1); for (const [a, L] of [[2.62, 92], [2.2, 88], [1.75, 74]]) rot(c, -4, 214, 0, () => { c.scale(-1, 1); hook(0, 0, a - 2.2, L); }); G(c, blob(0, 212, 25, 21, 14), BONE, { w: 8, round: 1 });
    for (let i = 4; i >= 0; i--) plume(c, -34 + i * 17, 0, 1.75 - i * .12, 142 - Math.abs(i - 2) * 14, 52, cols, sd + i, { rim: .5 });
  };
  add({ n: 'legf', b: [-130, -40, 120, 310], p: [0, 0], at: [-20, 120], d: c => leg(c, FAR, 3) });
  // a string of bunting it tore off a roof and never shook loose
  add({ n: 'bunting', b: [-20, -40, 460, 170], p: [0, 0], at: [60, 330], d: c => { const q = spline([[0, 0], [90, 26], [200, 10], [320, 34], [440, 12]]); [[60, 0], [150, 1], [240, 2], [330, 0], [405, 1]].forEach(([x, k], i) => { const y = q.reduce((a, p) => Math.abs(p[0] - x) < Math.abs(a[0] - x) ? p : a)[1]; rot(c, x, y, -.12 + i * .05, () => { const t = K.poly([[-30, 0], [32, 0], [6, 92]], i + 2, 1.5); G(c, t, [GOLD, K.CREAM, ST][k], { w: 8, seed: i, ang: 1.4 }); K.stitch(c, [[-20, 12], [0, 14], [22, 12]], 12, 7, 3.4, '#fff3d8', 0); }); }); yarn(c, q, 11, '#c9b58c', { seed: 3 }); } });

  // ---- neck and body
  add({ n: 'neck', b: [-250, -110, 60, 110], p: [0, 0], at: [-130, -60], d: c => { fill(c, S([[40, -70], [-100, -62], [-215, -50], [-215, 44], [-100, 62], [40, 74]]), INK); for (let k = 6; k >= 0; k--) { const x = -214 + (6 - k) * 38; for (let i = 0; i < 4; i++) plume(c, x, -48 + i * 31, -.34 + i * .24, 104, 46, ST.slice(k % 2), 9 + k * 4 + i, { rim: .6, lw: 7 }); } } });
  const BODY = [[196, 26, 82], [96, 74, 92], [128, -34, 104], [-46, 98, 98], [18, -58, 122], [-116, 22, 116], [-34, 28, 118]];
  add({ n: 'body', b: [-250, -200, 300, 220], p: [0, 0], d: c => { cloud(c, BODY, ST, { w: 13 }); // slates off the roof, sewn on for a breastplate's shoulder
    for (let r = 0; r < 3; r++) for (let i = 0; i < 5 - r; i++) { const x = -70 + i * 50 + r * 25, y = -118 + r * 36 + Math.abs(i - 2) * 9; G(c, S([[x - 27, y - 22], [x + 27, y - 22], [x + 27, y + 12], [x, y + 34], [x - 27, y + 12]], 4), i % 3 == r ? K.TEAL : ST, { w: 7, seed: i + r * 7, size: 11, base: .52 }); fill(c, blob(x, y - 10, 4, 4, 8), '#e2b355'); } } });
  // its breast is darned shut, until it isn't
  const RIP = [[-150, -46], [-122, 6], [-146, 50], [-112, 96], [-92, 140]];
  add({ n: 'seam', b: [-230, -90, -40, 190], p: [-120, 40], d: c => { const q = spline(RIP); ink(c, q, 13, { t0: .2, t1: .2 }); for (let i = 2; i < q.length - 2; i += Math.max(2, q.length / 8 | 0)) { const [x, y] = q[i]; yarn(c, spline([[x - 30, y - 8], [x, y + 2], [x + 30, y + 8]]), 11, '#ead9b0', { seed: i, t0: .1, t1: .1 }); } } });
  add({ n: 'heart', b: [-240, -90, 0, 190], p: [-120, 40], d: c => { const o = K.poly([[-150, -62], [-92, -34], [-62, 30], [-70, 98], [-96, 152], [-126, 112], [-172, 80], [-184, 14]], 4, 5, 30); fill(c, o, '#070a18'); outline(c, o, 13, { seed: 2 }); for (const [x, y, a] of [[-160, -36, 2.6], [-182, 30, 3.1], [-160, 96, 3.6], [-84, -22, .2], [-58, 50, 0], [-78, 118, -.3]]) yarn(c, spline([[x, y], [x + Math.cos(a) * 24, y + Math.sin(a) * 24 + 6], [x + Math.cos(a) * 34, y + Math.sin(a) * 34 + 24]]), 10, '#ead9b0', { seed: x, t1: .5 }); } });
  add({ n: 'swirl.glow', b: [-80, -80, 80, 80], p: [0, 0], at: [-121, 40], g: 0, d: c => { glow(c, 0, 0, 78, '#6cb8ff', .7); for (let k = 0; k < 3; k++) { const q = []; for (let i = 0; i < 16; i++) { const a = k * 2.094 + i * .3, r = 5 + i * 3.4; q.push([Math.cos(a) * r, Math.sin(a) * r]); } ink(c, spline(q), 11, { col: k ? '#bfe6ff' : '#ffffff', t0: .1, t1: .7 }); } } });
  add({ n: 'veins.glow', b: [-240, -190, 290, 220], p: [0, 0], g: 0, d: c => { vein(c, zig([[-190, -40], [-60, -96], [60, -20], [190, -60], [262, 20]], 15, 3), 8); vein(c, zig([[-40, -84], [-10, 40], [-60, 170]], 13, 5), 7); vein(c, zig([[60, -20], [110, 80], [180, 110]], 12, 8), 6); } });
  add({ n: 'legn', b: [-130, -40, 120, 310], p: [0, 0], at: [60, 126], d: c => leg(c, ST, 13) });

  // ================================================================= the head, its joint at the back of the skull
  const HX = -300, HY = -120, H = [HX, HY];
  for (const [n, a, L, w, sd] of [['crest1', .42, 300, 62, 21], ['crest2', .12, 360, 66, 22], ['crest3', -.2, 300, 58, 23]]) add({ n, b: [-30, -110, L + 40, 110], p: [0, 0], at: [HX - 30, HY - 60], r: -a * 57, d: c => plume(c, 0, 0, 0, L, w, ST, sd, { b: .1, band: [[.62, 16]], bc: '#d9e4ea' }) });
  add({ n: 'pole', b: [-110, -330, 110, -110], p: [-60, -130], at: [HX - 60, HY - 130], d: c => { const q = [[-60, -120], [-62, -226], [-58, -318]].map(([x, y]) => [x, y]); ink(c, q, 21, { t0: 0, t1: .2 }); ink(c, q, 9, { col: IRON[4], t0: 0, t1: .2 }); for (const s of [-1, 1]) { const u = spline([[-61, -190], [-61 + s * 40, -196], [-61 + s * 62, -172], [-61 + s * 46, -154], [-61 + s * 32, -168]]); ink(c, u, 15, { t0: 0, t1: .3 }); ink(c, u, 6, { col: IRON[4], t0: 0, t1: .4 }); } G(c, blob(-61, -214, 19, 19, 14), GOLD, { round: 1, w: 8 }); } });
  add({ n: 'vane', b: [-200, -80, 200, 80], p: [0, 0], at: [HX - 60, HY - 262], d: c => { ink(c, [[-120, 0], [130, 0]], 25, { t0: 0, t1: 0 }); ink(c, [[-120, 0], [130, 0]], 12, { col: GOLD[3], t0: 0, t1: 0 }); G(c, K.poly([[-186, 0], [-104, -48], [-118, 0], [-104, 48]], 2, 1), GOLD, { w: 10, seed: 3, base: .75 }); G(c, K.poly([[76, -10], [110, -58], [184, -62], [156, 0], [184, 62], [110, 58], [76, 10]], 5, 1), GOLD, { w: 10, seed: 6, base: .66, in: () => { for (const y of [-34, -14, 14, 34]) ink(c, [[96, y * .6], [172, y]], 5, { a: .7 }); } }); G(c, blob(0, 0, 18, 18, 14), IRON, { round: 1, w: 8 }); } });
  add({ n: 'jaw', b: [-500, -50, 40, 140], p: [-60, 46], at: [HX - 60, HY + 46], d: c => {
    fill(c, S([[-34, 0], [-110, -30], [-215, -8], [-260, 40], [-240, 70], [-90, 76], [-30, 62]]), '#160a1c'); ink(c, spline([[-70, 40], [-160, 30], [-270, 44], [-330, 30]]), 26, { col: '#6d3a52', t0: .1, t1: .6 });
    for (let i = 0; i < 7; i++) { const x = -196 - i * 36, h = 46 - i * 2; ink(c, [[x, 66], [x - 8, 66 - h]], 13, { t0: 0, t1: .7 }); ink(c, [[x, 66], [x - 8, 68 - h]], 6, { col: IRON[4], t0: 0, t1: .7 }); }   // a seamstress's pins
    G(c, S([[-20, 34], [-90, 62], [-200, 58], [-320, 56], [-430, 52], [-478, 42], [-452, 84], [-350, 108], [-210, 114], [-90, 104], [-26, 80]]), BONE, { w: 12, seed: 8, size: 18, ang: .05, tone: (x, y) => .72 - (y - 60) / 90, in: () => { ink(c, spline([[-440, 74], [-300, 88], [-150, 90]]), 5, { a: .5 }); } }); } });
  const SK = [[26, 30], [34, -36], [4, -112], [-76, -152], [-164, -136], [-226, -92], [-318, -84], [-414, -58], [-490, -6], [-522, 56], [-506, 122], [-474, 66], [-428, 40], [-330, 34], [-232, 40], [-176, 66], [-84, 76], [-14, 60]];
  add({ n: 'head', b: [-540, -170, 50, 140], p: [0, 0], at: H, d: c => {
    G(c, S(SK), BONE, { w: 14, seed: 6, size: 24, ang: .12, sh: .34, tone: (x, y) => .86 - (y + 90) / 260 + smooth(-330, -500, x) * -.16, in: () => {
      ink(c, spline([[-214, -46], [-320, -40], [-420, -10], [-486, 52]]), 7, { a: .75, t0: .4, t1: .3 }); ink(c, spline([[-230, -70], [-330, -64], [-424, -34]]), 9, { col: '#fffef4', a: .75 }); fill(c, S([[-292, -46], [-250, -56], [-240, -42], [-276, -32]]), INK);
      for (let i = 0; i < 9; i++) ink(c, spline([[-200 - i * 28, 60], [-206 - i * 28, 42], [-204 - i * 28, 26 - (i % 2) * 6]]), 5, { a: .55, t1: .6 });   // the beak's edge, nicked like old shears
      for (const [a, b] of [[[-10, -70], [-40, -110]], [[8, -30], [-20, -50]], [[-150, 52], [-120, 34]]]) ink(c, [a, b], 6, { a: .5 }); fill(c, S([[20, -20], [-10, -40], [-18, 10], [4, 34]]), '#8a7780', .5);
      // scratched there with a needle, long ago: roofs
      const y0 = -8; ink(c, [[-196, y0 + 22], [-196, y0], [-184, y0 - 16], [-172, y0], [-172, y0 + 20]], 4.5, { a: .5 }); ink(c, [[-168, y0 + 22], [-168, y0 + 8], [-158, y0 - 4], [-148, y0 + 8], [-148, y0 + 22]], 4.5, { a: .5 }); } });
    const so = S([[-36, -34], [-62, -84], [-118, -92], [-162, -62], [-158, -14], [-112, 12], [-58, 6]]); fill(c, so, '#060712'); outline(c, so, 12, { seed: 4 });
} });
  const brow = { n: 'brow', b: [-270, -180, 40, 20], p: [-120, -100], at: [HX - 120, HY - 100], d: c => { G(c, S([[24, -96], [-34, -128], [-104, -128], [-176, -92], [-248, -34], [-262, -4], [-214, -16], [-150, -44], [-84, -62], [-20, -66], [22, -58]]), BONE, { w: 13, seed: 9, size: 16, ang: -.35, tone: (x, y) => .98 - (y + 118 - (x + 120) * -.18) / 150, in: () => { for (const [a, b] of [[[-40, -120], [-52, -74]], [[-108, -118], [-112, -66]], [[-172, -82], [-168, -44]]]) ink(c, [a, b], 6, { a: .5, t1: .6 }); } }); K.hi(c, [[-20, -114], [-100, -114], [-180, -76], [-236, -30]], 8, '#fffef4', .8); } };
  const win = (c, a, b, d) => { glow(c, 0, 0, 118, a, .85); const w = S([[-30, 40], [-32, -8], [-22, -36], [0, -50], [22, -36], [32, -8], [30, 40], [0, 44]]); fill(c, w, INK); c.save(); c.scale(.84, .86); fill(c, w, b); clipTo(c, w, () => { fill(c, blob(0, 26, 30, 32), d); }); c.restore(); ink(c, [[0, -46], [0, 42]], 7, { t0: 0, t1: 0 }); ink(c, [[-30, -4], [30, -4]], 7, { t0: 0, t1: 0 }); ink(c, [[-27, 20], [27, 20]], 4, { t0: 0, t1: 0 }); };
  add({ n: 'eye.glow', b: [-120, -120, 120, 120], p: [0, 0], at: [HX - 100, HY - 40], g: 0, d: c => win(c, '#ffb640', '#ffd98a', '#fff6d2') }); add({ n: 'eyeb.glow', b: [-120, -120, 120, 120], p: [0, 0], at: [HX - 100, HY - 40], g: 0, d: c => win(c, '#59bdff', '#b8ecff', '#ffffff') });
  add({ n: 'daze.glow', b: [-70, -70, 70, 70], p: [0, 0], at: [HX - 100, HY - 40], g: 0, d: c => { glow(c, 0, 0, 66, '#ffc860', .4); const q = []; for (let i = 0; i < 22; i++) { const a = i * .55, r = 3 + i * 1.75; q.push([Math.cos(a) * r, Math.sin(a) * r]); } ink(c, spline(q), 9, { col: '#ffe6a8', t0: .2, t1: .5 }); } });
  add(brow);
  add({ n: 'crack', b: [-420, -160, 10, 60], p: [0, 0], at: H, d: c => { const f = (p, w, s) => { const q = zig(p, 7, s, 22); ink(c, q, w, { t0: 0, t1: .8 }); ink(c, q.map(([x, y]) => [x + 5, y + 3]), 4, { col: '#fffef4', a: .7, t1: .8 }); }; f([[-60, -154], [-40, -96], [-14, -60], [-26, -10]], 13, 3); f([[-34, -90], [2, -80]], 9, 5); f([[-300, -86], [-322, -44], [-306, 10], [-328, 36]], 12, 7); f([[-318, -40], [-362, -26]], 8, 9); } });
  add({ n: 'ruff', b: [-210, -200, 170, 200], p: [0, 0], at: [-128, -58], d: c => { for (let i = 0; i < 9; i++) { const a = -1.5 + i * .37; plume(c, -8 + Math.cos(a) * 10, Math.sin(a) * 46, a * .8 + .1, 142 - Math.abs(i - 4) * 6, 58, ST.slice(i % 2), 40 + i, { rim: .85 }); } for (let i = 0; i < 8; i++) { const a = -1.4 + i * .4; plume(c, -34 + Math.cos(a) * 8, Math.sin(a) * 44, a * .8 + .1, 84, 44, FAR.slice(1), 60 + i, { rim: .8, lw: 7 }); } } });
  // ---- the near wing, over everything
  add({ n: 'ntip', b: TI, p: [0, 0], at: [700, -110], d: c => tip(c, NR, 10) }); add({ n: 'nhand', b: HA, p: [0, 0], at: [430, -120], d: c => hand(c, NR, 20) }); add({ n: 'narm', b: AR, p: [0, 0], at: [60, -90], d: c => arm(c, NR, 30) });
  add({ n: 'varm.glow', b: [-40, -120, 420, 260], p: [0, 0], at: [60, -90], g: 0, d: c => { vein(c, zig([[0, 10], [120, -20], [240, 0], [370, -10]], 14, 3), 8); vein(c, zig([[150, 0], [170, 110], [150, 220]], 12, 6), 6); } });
  add({ n: 'vhand.glow', b: [-40, -90, 560, 380], p: [0, 0], at: [430, -120], g: 0, d: c => { vein(c, zig([[0, 0], [140, 10], [270, 20]], 12, 4), 7); vein(c, zig([[90, 10], [170, 150], [200, 280]], 13, 7), 6); vein(c, zig([[230, 20], [360, 130], [470, 240]], 13, 9), 5); } });
  K.cast(B, P, parts);

  // ================================================================= what it throws
  sprite('shot/galeharrow_feather', 260, 100, 200, .5, .5, c => { plume(c, 14, 50, 0, 176, 66, ['#2c4364', '#6d8fb0', '#b4cfe0', '#e9f3f6', '#ffffff'], 5, { b: 0, lw: 12, rim: 1, quill: '#31486b' }); ink(c, [[150, 50], [240, 50]], 15, { t0: .4, t1: .5 }); ink(c, [[150, 49], [232, 49]], 7, { col: '#f4f7fa', t0: .4, t1: .4 }); G(c, K.poly([[196, 34], [252, 50], [196, 66], [204, 50]], 3, .5, 14), IRON, { w: 7, base: .8 }); });
  // a curl of wind with a hem: it travels hollow side last
  sprite('shot/galeharrow_gale', 230, 230, 200, .5, .5, c => { const o = []; for (let i = 0; i <= 20; i++) { const a = lerp(-1.5, 1.5, i / 20); o.push([70 + Math.cos(a) * 118, 115 + Math.sin(a) * 106]); } for (let i = 20; i >= 0; i--) { const a = lerp(-1.5, 1.5, i / 20); o.push([44 + Math.cos(a) * 82, 115 + Math.sin(a) * 104]); } G(c, o, ['#2b4170', '#5f84b4', '#a8cbe4', '#e2f3fa', '#ffffff'], { w: 11, seed: 3, size: 15, sh: .15, tone: x => .3 + x / 260, flow: (x, y) => Math.atan2(y - 115, x - 60) + 1.57 }); for (const r of [98, 78]) ink(c, spline([-1.1, -.5, .1, .7, 1.1].map(a => [58 + Math.cos(a) * r, 115 + Math.sin(a) * r * .95])), 6, { col: '#3d5a8c', a: .7, t0: .4, t1: .5 }); for (const y of [70, 115, 158]) ink(c, spline([[84, y], [44, y + 7], [10, y - 2]]), 8, { col: '#eaf6fc', a: .85, t0: .2, t1: .8 }); });
  // wind, as a pen draws it. Reads right to left or left to right alike
  for (const [n, d] of [['wind1', [[10, 60], [150, 48], [300, 66], [440, 52]]], ['wind2', [[10, 70], [170, 60], [330, 74], [410, 50], [388, 24], [352, 36], [366, 56]]]]) sprite('shot/galeharrow_' + n, 460, 110, 160, .5, .5, c => { const q = spline(d); ink(c, q.map(([x, y]) => [x, y + 5]), 17, { col: '#33496b', a: .6, t0: .7, t1: .4 }); ink(c, q, 12, { col: '#f6fcff', t0: .7, t1: .4, wob: .4 }); }, 0);
  // cloud wound like yarn: tiles sideways
  sprite('shot/galeharrow_coil', 256, 64, 200, .5, .5, c => { c.fillStyle = INK; c.fillRect(0, 4, 256, 56); c.fillStyle = '#6f8db5'; c.fillRect(0, 11, 256, 42); c.save(); c.beginPath(); c.rect(0, 11, 256, 42); c.clip(); for (let i = -1; i < 9; i++) { const x = i * 32, q = spline([[x, 58], [x + 12, 40], [x + 26, 24], [x + 40, 6]]); ink(c, q, 12, { col: i % 2 ? '#c4dbec' : '#9fbdd9', t0: 0, t1: 0, wob: 0 }); ink(c, q.map(([a, b]) => [a + 11, b]), 4, { col: '#243356', t0: 0, t1: 0, wob: 0 }); } c.fillStyle = 'rgba(255,255,255,.5)'; c.fillRect(0, 15, 256, 6); c.restore(); }, 0);
  sprite('shot/galeharrow_bolt', 128, 64, 200, .5, .5, c => { const g = c.createLinearGradient(0, 0, 0, 64); for (const [k, a] of [[0, 'rgba(90,190,255,0)'], [.26, 'rgba(110,205,255,.55)'], [.38, '#bdeeff'], [.45, '#fff'], [.55, '#fff'], [.62, '#bdeeff'], [.74, 'rgba(110,205,255,.55)'], [1, 'rgba(90,190,255,0)']]) g.addColorStop(k, a); c.fillStyle = g; c.fillRect(0, 0, 128, 64); }, 0);

  // ================================================================= the storm before there is a bird in it
  sprite(B + '.pennant', 110, 150, 128, .5, 1 - 14 / 150, c => { c.translate(55, 14); const t = K.poly([[-36, 0], [38, 0], [6, 118]], 4, 1.5); G(c, t, K.CREAM, { w: 9, seed: 3, ang: 1.4, base: .72 }); K.stitch(c, [[-24, 14], [0, 16], [26, 14]], 12, 7, 3.4, '#8a7780', 0); ink(c, [[-42, 0], [44, 0]], 9, { t0: 0, t1: 0 }); });
  sprite(B + '.slate', 110, 130, 128, .5, .5, c => { c.translate(55, 60); G(c, S([[-38, -44], [38, -44], [38, 16], [0, 54], [-38, 16]], 4), ST, { w: 10, seed: 5, size: 13, base: .55 }); fill(c, blob(0, -28, 5, 5, 8), '#e2b355'); ink(c, [[-20, 8], [2, -4], [8, 14]], 4, { a: .6 }); });
  sprite(B + '.plank', 420, 90, 128, .5, .5, c => { c.translate(210, 45); G(c, K.poly([[-190, -20], [172, -24], [196, -6], [166, 6], [188, 22], [-184, 24], [-200, 4]], 6, 1.5), ['#2a1820', '#5a3a30', '#8d6246', '#c39464', '#ecc894'], { w: 10, seed: 8, size: 14, ang: .02 }); for (const x of [-120, 90]) ink(c, spline([[x, -26], [x + 5, 0], [x, 26]]), 13, { col: '#e9dcc0', t0: 0, t1: 0 }); });
  const heap = (n, puffs, w, h, seed, cols) => sprite(B + '.' + n, w, h, 96, .5, .5, c => { c.translate(w / 2, h / 2); cloud(c, puffs, cols, { w: 10, rim: .5 }); });
  heap('puff1', [[-90, 20, 70], [96, 14, 74], [-30, -40, 82], [40, 36, 86]], 420, 300, 1, ST); heap('puff2', [[-110, -10, 60], [70, -46, 70], [118, 26, 62], [-40, 30, 90], [30, 10, 74]], 440, 300, 2, FAR.map((q, i) => i > 1 ? q : ST[0]));
  // a bank of weather to pull across the top of the sky; its lower edge is what shows
  heap('bank', [[-420, -30, 120], [420, -36, 116], [-250, -10, 128], [270, -14, 134], [-90, 16, 122], [96, 8, 126], [0, -60, 130], [-340, 50, 72], [180, 70, 78], [-180, 74, 74], [360, 58, 66], [10, 84, 70]], 1140, 420, 3, FAR);
  sprite(B + '.lid', 330, 230, 128, .5, .5, c => { c.translate(165, 115); const o = S([[-140, 4], [-70, -72], [30, -84], [124, -30], [142, 10], [70, 74], [-30, 84], [-104, 50]]); fill(c, o, '#05060f'); outline(c, o, 13, { seed: 4 }); });

  sprite('face/galeharrow', 300, 300, 200, .5, .5, c => { const d = blob(150, 150, 140, 140, 30, .004, 2); fill(c, d, '#7d9cc0'); clipTo(c, d, () => { glow(c, 120, 110, 180, '#e6f0f4', .85); c.translate(238, 178); c.scale(.4, .4); const put = (n, dx = 0, dy = 0, r = 0, k = 1) => { const q = parts.find(p => p.n === n); c.save(); if (q.p[0] || q.p[1]) { c.translate(dx, dy); } else { c.translate(dx, dy); c.rotate(r); c.scale(k, k); } q.d(c); c.restore(); }; put('neck', 170, 60); put('crest1', -30, -60, .42); put('crest2', -30, -60, .1); put('crest3', -30, -60, -.24); put('pole'); put('vane', -60, -262); put('jaw'); put('head'); put('eye.glow', -100, -40); put('brow'); put('ruff', 150, 60); }); });
}
