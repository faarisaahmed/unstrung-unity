// The Prism Warden, Keeper of the Many Lights: a knight of black jet glass in a sequinned cape, with a lighthouse lens for a face,
// a crown of cut crystal and a hand mirror for a buckler. All drawn in one space: 150 px = 1 unit, foot at 0,0, y down. Faces left.
// Drawn twice: once in jet, once in clear glass (`prismwarden_g`), which the game tints: the four colours it splits into.
for (const GL of [false, true]) {
  const K = window.K20, { G, S, poly, ell } = K, B = GL ? 'boss/prismwarden_g' : 'boss/prismwarden', P = 150;
  const JET = GL ? ['#4c4660', '#aba6bc', '#e4e1ec', '#f8f7fb', '#ffffff'] : ['#0a0615', '#191030', '#33235a', '#6650a0', '#cdbcf4'], JET2 = GL ? ['#423c54', '#908aa4', '#c8c4d6', '#ebe9f2', '#ffffff'] : ['#0a0615', '#130c26', '#251a46', '#463572', '#8a76bc'], ICE = ['#7d5fae', '#b79fda', '#e4d6f4', '#faf4fd', '#ffffff'], AQUA = ['#164a70', '#2f93a4', '#86e2d0', '#d6fff0', '#ffffff'], VELVET = GL ? ['#464058', '#9892ac', '#cbc7da', '#e8e6f0', '#ffffff'] : ['#0b0719', '#170f30', '#2c1e52', '#4c3a80', '#8672b8'], GOLD = K.BRASS;
  const ROSE = '#ff8fc4', SUN = '#ffd874', MINT = '#9ff0d6', SKY = '#9ccbff', EDGE = '#e8dbff', SPEC = [ROSE, SUN, MINT, SKY];
  const at = (q, x, y, a = 0) => q.map(([X, Y]) => [x + X * Math.cos(a) - Y * Math.sin(a), y + X * Math.sin(a) + Y * Math.cos(a)]);
  const plane = (c, q, cols, t, seed = 1, size = 15) => paint(c, poly(q, seed, .5, 30), { cols, size, seed, layers: 2, alpha: .55, bend: .05, tone: (x, y) => t, flow: () => .95 });
  // a cut plate of glass: flat facets, a cold light along the upper left edges
  const plate = (c, pts, cols, facets, o = {}) => { const s = poly(pts, o.seed || 1, .9, 24); G(c, s, cols, { size: 18, seed: o.seed || 1, w: 0, base: .42, sh: .35 }); clipTo(c, s, () => { facets.forEach(([q, t], i) => plane(c, q, cols, t, (o.seed || 1) + i)); facets.forEach(([q]) => ink(c, [...q, q[0]], 2.6, { col: EDGE, a: .32, t0: 0, t1: 0 })); }); if (o.hi) for (const h of o.hi) ink(c, h, o.hw || 5, { col: '#f6eeff', a: .85, t0: .4, t1: .4 }); outline(c, s, o.w || 9, { seed: (o.seed || 1) + 2 }); return s; };
  // a cut crystal: base centre at x,y, pointing up at angle a
  const cry = (c, x, y, a, L, W, o = {}) => {
    const cols = o.cols || ICE, T = q => at(q, x, y, a), k = o.sh || .7, bt = o.bt ?? .72, s = poly(T([[-W * bt / 2, 0], [-W / 2, -L * k], [(o.tip || 0) * W, -L], [W / 2, -L * k * 1.03], [W * bt / 2, 0]]), o.seed || 1, .6, 26);
    G(c, s, cols, { size: clamp(W * .3, 6, 18), seed: o.seed || 1, w: 0, base: .6, sh: .1 });
    clipTo(c, s, () => { const tp = [(o.tip || 0) * W, -L]; plane(c, T([[-W * .6, 2], [-W * .5, -L * k], tp, [-W * .12, -L * k * .96], [-W * .1, 2]]), cols, .98, 2); plane(c, T([[W * .2, 2], [W * .2, -L * k * .98], tp, [W * .55, -L * k], [W * .6, 2]]), cols, .2, 3); const tint = o.tint || ROSE; fill(c, T([[-W * .1, 2], [-W * .12, -L * k * .96], [W * .2, -L * k * .98], [W * .2, 2]]), tint, .26); fill(c, T([[W * .2, 0], [W * .2, -L * .3], [W * .6, -L * .5], [W * .6, 0]]), o.tint2 || SKY, .3);
      ink(c, T([[-W * .11, 0], [-W * .12, -L * k * .96], tp]), 2.6, { col: '#8a6bb8', a: .7, t0: 0, t1: 0 }); ink(c, T([[W * .2, 0], [W * .2, -L * k * .98], tp]), 2.6, { col: '#6b4c9c', a: .7, t0: 0, t1: 0 }); ink(c, T([[-W * .3, -L * .12], [-W * .36, -L * k * .9]]), Math.max(3, W * .09), { col: '#ffffff', a: .95, t0: .3, t1: .3 }); });
    outline(c, s, o.lw || clamp(W * .14, 5, 9), { seed: o.seed || 1 });
  };
  const gem = (c, x, y, r, col, o = {}) => { const n = o.n || 8, p = [], q = []; for (let i = 0; i < n; i++) { const a = i / n * 6.283 + (o.a || .2); p.push([x + Math.cos(a) * r, y + Math.sin(a) * r * (o.sq || 1)]); q.push([x + Math.cos(a) * r * .55, y + Math.sin(a) * r * .55 * (o.sq || 1)]); } fill(c, p, col); for (let i = 0; i < n; i++) { const j = (i + 1) % n, a = (i + .5) / n * 6.283 + (o.a || .2), l = .5 - Math.cos(a) * .3 - Math.sin(a) * .4; fill(c, [p[i], p[j], q[j], q[i]], l > .5 ? mix(col, '#ffffff', (l - .5) * 1.5) : mix(col, '#2a1450', (.5 - l) * 1.2)); } fill(c, q, mix(col, '#ffffff', .45)); K.hi(c, [[x - r * .4, y - r * .1], [x - r * .12, y - r * .38]], Math.max(2.4, r * .16)); outline(c, poly(p, 1, .4, 12), o.lw || Math.max(4, r * .2)); };
  const seq = (c, x, y, r, col) => { fill(c, ell(x, y, r, r), mix(col, '#2a1450', .25)); fill(c, ell(x - r * .15, y - r * .2, r * .7, r * .66), mix(col, '#ffffff', .3)); fill(c, ell(x, y, r * .2, r * .2), INK); ink(c, [...ell(x, y, r, r), [x + r, y]], 2.4, { closed: true }); };
  const strap = (c, pts, w, cols = GOLD) => { ink(c, spline(pts), w + 8, { t0: 0, t1: 0, wob: .1 }); ink(c, spline(pts), w, { col: cols[2], t0: 0, t1: 0, wob: .1 }); ink(c, spline(pts.map(([x, y]) => [x - 1, y - w * .2])), w * .35, { col: cols[4], t0: .1, t1: .1 }); };
  const R = [], part = (n, b, p, d, o = {}) => R.push({ n, b, p, d, ...o });

  // ================================================================= crown
  const HX = -56, HY = -832, CX = -34, CY = -838;
  part('lens.glow', [-330, -1106, 218, -558], [HX, HY], c => K.halo(c, HX, HY, 268, '#ffd2e2', .85));
  const ray = (L, W, tint, seed) => c => { cry(c, 0, 0, 0, L, W, { tint, seed, tint2: MINT }); G(c, poly([[-W * .5, -6], [-W * .56, -34], [W * .56, -34], [W * .5, -6]], 2), GOLD, { w: 6, size: 9 }); };
  const rays = [-66, -40, -14, 14, 42, 70, 98];
  const RP = (i, d = 92) => { const a = rays[i] * Math.PI / 180; return [CX + Math.sin(a) * d, CY - Math.cos(a) * d]; };
  part('ray1', [-34, -262, 34, 6], [0, 0], ray(255, 56, ROSE, 3), { at: RP(3), r: -rays[3] });
  part('ray2', [-28, -182, 28, 6], [0, 0], ray(176, 46, SUN, 5), { at: RP(0), r: -rays[0] });
  part('ray3', [-28, -222, 28, 6], [0, 0], ray(214, 50, MINT, 8), { at: RP(1), r: -rays[1] });
  for (const [i, u] of [[2, 'ray1'], [4, 'ray3'], [5, 'ray1'], [6, 'ray2']]) part('x', 0, 0, 0, { use: `${B}.${u}`, at: RP(i), r: -rays[i], k: i == 5 ? .86 : 1 });

  // ================================================================= cape: three hanging lengths of black velvet, sewn with sequins
  const cape = (pts, seed, folds, seqs, torn) => c => {
    const s = poly(pts, seed, 2, 30); G(c, s, VELVET, { size: 26, seed, w: 0, base: .42, ang: 1.45, n: .3, in: () => { for (const f of folds) { ink(c, spline(f), 30, { col: GL ? '#6a5a9c' : '#060310', a: .45, t0: .5, t1: .1, seed }); ink(c, spline(f.map(([x, y]) => [x - 22, y])), 9, { col: '#a893dc', a: .4, t0: .5, t1: .4, seed }); } } });
    clipTo(c, s, () => { const r = Rng(seed + 9); for (const [x, y, q] of seqs) seq(c, x, y, r.r(8, 13), r.p(SPEC)); }); outline(c, s, 10, { seed });
    for (const [x, y, L, i] of torn) { ink(c, [[x, y - 6], [x + 2, y + 16]], 4); cry(c, x + 2, y + L + 14, 0, L, 17, { seed: i + 1, sh: .8, lw: 4.5, tint: SPEC[i % 4] }); }
  };
  part('cape1', [-10, -720, 330, -6], [60, -690], cape([[24, -712], [118, -706], [182, -600], [226, -420], [262, -220], [300, -92], [240, -122], [206, -44], [158, -118], [104, -70], [84, -150], [40, -400]], 4, [[[110, -640], [152, -420], [196, -200], [214, -90]], [[70, -600], [96, -360], [120, -130]]], [[186, -470], [214, -330], [160, -300], [250, -190], [196, -180], [140, -190], [128, -470], [232, -260]], [[300, -92, 34, 0], [206, -44, 34, 1], [104, -70, 34, 2]]));
  part('cape2', [-60, -720, 230, -6], [70, -690], cape([[-20, -712], [110, -712], [150, -560], [176, -340], [196, -120], [150, -148], [120, -50], [72, -132], [26, -56], [-10, -150], [-24, -420]], 7, [[[60, -650], [84, -420], [104, -130]], [[14, -620], [30, -380], [36, -120]]], [[120, -430], [90, -300], [140, -220], [50, -250], [100, -160], [40, -420], [62, -540]], [[196, -120, 30, 3], [120, -50, 34, 0], [26, -56, 32, 1]]));
  part('cape3', [-30, -720, 280, -230], [62, -690], cape([[10, -712], [116, -708], [174, -590], [206, -460], [240, -330], [184, -372], [168, -290], [126, -400], [92, -316], [66, -430], [28, -470]], 5, [[[104, -640], [140, -480], [176, -340]]], [[150, -520], [176, -440], [116, -470]], [[240, -330, 26, 0], [168, -290, 30, 2]]), { use2: 1 });

  // ================================================================= far arm and the mirror it carries
  const glove = (c, x, y, cols) => { G(c, S([[x - 34, y - 26], [x - 40, y + 4], [x - 30, y + 34], [x - 4, y + 44], [x + 26, y + 34], [x + 34, y + 2], [x + 28, y - 28]]), cols, { w: 8, size: 10 }); for (const i of [0, 1, 2]) ink(c, spline([[x - 34 + i * 3, y + 2 + i * 13], [x - 14, y + 4 + i * 13], [x + 2, y + i * 12]]), 4, { a: .9 }); };
  const upper = (cols, seed) => c => { plate(c, [[-30, -18], [30, -18], [36, 60], [26, 138], [0, 156], [-26, 138], [-36, 60]], cols, [[[[-36, -18], [-4, -18], [-8, 150], [-36, 100]], .72], [[[8, -18], [40, -18], [40, 130], [6, 156]], .2]], { seed, hi: [[[-24, 0], [-28, 60], [-22, 118]]] }); };
  const fore = (cols, seed) => c => { plate(c, [[-28, -20], [28, -20], [40, 34], [28, 122], [-26, 122], [-42, 40]], cols, [[[[-44, -20], [-2, -20], [-6, 122], [-34, 122]], .75], [[[10, -20], [44, -20], [40, 122], [8, 122]], .22]], { seed, hi: [[[-30, 20], [-30, 50], [-20, 104]]] }); plate(c, [[-26, -22], [0, -44], [28, -22], [18, 14], [0, 28], [-18, 14]], ICE, [[[[-30, -44], [0, -44], [0, 28], [-26, 10]], .95], [[[0, -44], [30, -44], [30, 14], [0, 28]], .3]], { seed: seed + 3, w: 6 }); strap(c, [[-28, 118], [0, 124], [28, 118]], 11); };
  const BS = [92, -684], FS = [-124, -684];
  part('upper2', [-44, -26, 44, 164], [0, 0], upper(JET2, 11), { at: BS });
  part('fore2', [-50, -52, 50, 172], [0, 0], c => { fore(JET2, 12)(c); glove(c, 0, 138, JET2); }, { at: [BS[0], BS[1] + 140] });
  part('buck', [-108, -330, 108, 60], [0, 0], c => {   // a lady's hand mirror, held up like a buckler
    strap(c, [[0, 44], [0, -96]], 24); G(c, ell(0, 44, 20, 16), GOLD, { w: 7, round: 1 }); const o = ell(0, -204, 96, 104); G(c, o, GOLD, { w: 10, size: 18 }); for (let i = 0; i < 12; i++) { const a = i / 12 * 6.283; fill(c, blob(Math.cos(a) * 86, -204 + Math.sin(a) * 94, 7, 7, 8), i % 2 ? '#fff4c8' : '#8a4a2c'); } const g = ell(0, -204, 72, 80); G(c, g, ['#8d74c4', '#c3b2ea', '#eee4fb', '#ffffff'], { w: 7, size: 20, base: .55, ang: -.9, in: () => { fill(c, [[-80, -170], [30, -300], [62, -290], [-60, -140]], '#ffffff', .75); fill(c, [[-20, -120], [80, -240], [84, -218], [0, -116]], '#ffffff', .5); fill(c, [[-60, -300], [10, -300], [-80, -220]], ROSE, .3); fill(c, [[20, -110], [90, -200], [90, -110]], MINT, .4); } });
  }, { at: [BS[0], BS[1] + 278], r: 158 });

  // ================================================================= legs
  const thigh = (cols, seed) => c => { plate(c, [[-46, -30], [46, -30], [50, 60], [34, 190], [-30, 190], [-52, 70]], cols, [[[[-56, -30], [-8, -30], [-10, 190], [-40, 190]], .74], [[[14, -30], [56, -30], [50, 190], [8, 190]], .2]], { seed, hi: [[[-38, 0], [-42, 70], [-30, 160]]] }); strap(c, [[-48, 96], [0, 106], [46, 94]], 10); };
  const shin = (cols, seed) => c => {
    plate(c, [[-34, -16], [36, -16], [46, 60], [28, 176], [-24, 176], [-44, 60]], cols, [[[[-48, -16], [-6, -16], [-6, 176], [-34, 176]], .76], [[[14, -16], [50, -16], [44, 176], [8, 176]], .2]], { seed, hi: [[[-32, 24], [-34, 70], [-20, 150]]] });
    cry(c, 0, 26, 0, 84, 58, { seed, sh: .55, bt: .5, lw: 7 }); };
  const boot = (cols, seed) => c => { plate(c, [[-28, -18], [34, -18], [52, 26], [46, 38], [-122, 38], [-126, 24], [-70, 0]], cols, [[[[-130, 22], [-28, -18], [10, -18], [-10, 38], [-130, 38]], .7], [[[10, -18], [60, -2], [60, 38], [6, 38]], .22]], { seed: seed + 1, hi: [[[-108, 21], [-66, 8], [-30, -6]]] }); strap(c, [[-30, -20], [0, -14], [32, -20]], 11); };
  const HB = [52, -396], HF = [-46, -396];
  part('thigh2', [-60, -40, 60, 200], [0, 0], thigh(JET2, 21), { at: HB }); part('shin2', [-60, -64, 62, 186], [0, 0], shin(JET2, 22), { at: [HB[0], -218] }); part('foot2', [-134, -34, 62, 44], [0, 0], boot(JET2, 22), { at: [HB[0], -36] });
  part('thigh', [-60, -40, 60, 200], [0, 0], thigh(JET, 23), { at: HF }); part('shin', [-60, -64, 62, 186], [0, 0], shin(JET, 24), { at: [HF[0], -218] }); part('foot', [-134, -34, 62, 44], [0, 0], boot(JET, 24), { at: [HF[0], -36] });
  part('skirt', [-120, -470, 124, -250], [0, -405], c => { for (const [x, a, L, i] of [[70, -.24, 150, 1], [-66, .24, 150, 2], [32, -.1, 176, 3], [-34, .1, 180, 4], [0, 0, 196, 5]]) { const q = z => at(z, x, -440, a); plate(c, q([[-30, 0], [30, 0], [34, L * .7], [0, L], [-34, L * .7]]), JET, [[q([[-36, 0], [0, 0], [0, L], [-36, L * .7]]), .66], [q([[4, 0], [36, 0], [36, L * .7], [0, L]]), .2]], { seed: 30 + i, w: 7, hi: [q([[-22, 26], [-24, L * .62]])] }); seq(c, ...q([[0, L * .66]])[0], 11, SPEC[i % 4]); } strap(c, [[-104, -440], [0, -428], [104, -440]], 20); gem(c, -8, -434, 24, SUN, { lw: 6 }); });

  // ================================================================= torso: a corset of jet over the light it keeps
  const TOR = [[-150, -716], [-60, -742], [40, -742], [130, -716], [128, -640], [92, -520], [78, -424], [-84, -424], [-100, -520], [-146, -640]];
  const cage = (c, y0, y1) => { const w = poly([[-54, y0], [-6, y0 - 30], [42, y0], [46, (y0 + y1) / 2 + 20], [-6, y1], [-60, (y0 + y1) / 2 + 20]], 3, .8); return w; };
  part('heart.glow', [-190, -780, 180, -410], [-6, -596], c => K.halo(c, -6, -596, 176, '#ffb8dc', .75), { m: 'pulse', a: .07, s: 3 });
  part('torso', [-162, -754, 142, -412], [0, -405], c => {
    const w = cage(c, -664, -520);
    plate(c, TOR, JET, [[[[-150, -716], [-60, -742], [-30, -670], [-80, -640], [-146, -640]], .66], [[[-146, -640], [-80, -640], [-62, -520], [-84, -424], [-100, -520]], .8], [[[-62, -520], [-6, -490], [48, -520], [40, -424], [-84, -424]], .44], [[[48, -520], [92, -520], [128, -640], [66, -650]], .16], [[[-30, -670], [40, -742], [130, -716], [128, -640], [66, -650]], .3]], { seed: 41, hi: [[[-138, -700], [-136, -644], [-98, -530]], [[-120, -716], [-66, -732]]] });
    G(c, w, ['#8a3a7c', '#e87ab4', '#ffc48a', '#fff0c0', '#ffffff'], { w: 0, size: 16, sh: 0, tone: (x, y) => 1.1 - Math.hypot((x + 6) / 70, (y + 596) / 90) * .8 }); clipTo(c, w, () => { SPEC.forEach((q, i) => fill(c, [[-80, -640 + i * 26], [70, -670 + i * 26], [70, -654 + i * 26], [-80, -624 + i * 26]], q, .5)); }); outline(c, w, 8);
    for (const i of [0, 1, 2, 3]) strap(c, [[-58, -640 + i * 32], [-8, -652 + i * 36], [44, -640 + i * 32]], 9, ICE); strap(c, [[-6, -694], [-6, -492]], 11); for (const i of [0, 1, 2]) for (const s of [-1, 1]) ink(c, [[-6 - s * 16, -478 + i * 16], [-6 + s * 16, -466 + i * 16]], 4.5, { col: SUN, t0: .2, t1: .2 }); strap(c, [[-146, -712], [-60, -736], [40, -736], [126, -712]], 12);
  });
  // the same corset with its plates blown out: bare stays round a naked light
  part('torso3', [-162, -754, 142, -412], [0, -405], c => {
    for (const [x, b] of [[-104, -36], [-56, -20], [36, 18], [82, 34]]) strap(c, [[x, -712], [x + b * .4 - 12, -610], [x * .62, -430]], 12, ICE); for (const i of [0, 1, 2, 3]) strap(c, [[-124 + i * 12, -676 + i * 60], [-8, -660 + i * 64], [108 - i * 10, -676 + i * 60]], 10);
    plate(c, [[-150, -716], [-60, -742], [40, -742], [130, -716], [122, -680], [84, -694], [60, -668], [10, -700], [-26, -672], [-70, -700], [-104, -660], [-146, -676]], JET, [[[[-150, -716], [-60, -742], [-70, -700], [-104, -660], [-146, -676]], .74], [[[40, -742], [130, -716], [122, -680], [60, -668]], .22]], { seed: 43, hi: [[[-138, -704], [-66, -730]]] });
    plate(c, [[-92, -462], [-60, -486], [-30, -456], [4, -480], [40, -452], [82, -478], [78, -424], [-84, -424]], JET, [[[[-92, -462], [-60, -486], [-30, -456], [-30, -424], [-84, -424]], .7]], { seed: 44 });
  });
  part('heart', [-66, -680, 54, -512], [-6, -596], c => { const q = [[-6, -672], [44, -606], [-6, -520], [-56, -606]]; G(c, poly(q, 2, .6), ['#e87ab4', '#ffc48a', '#fff0c0', '#ffffff'], { w: 0, base: .7, sh: 0 }); fill(c, [[-6, -672], [44, -606], [-6, -606]], MINT, .7); fill(c, [[-6, -606], [44, -606], [-6, -520]], ROSE, .75); fill(c, [[-56, -606], [-6, -606], [-6, -520]], SUN, .6); fill(c, [[-6, -672], [-6, -606], [-56, -606]], '#ffffff', .8); ink(c, [[-56, -606], [44, -606]], 3.5, { a: .6 }); ink(c, [[-6, -672], [-6, -520]], 3.5, { a: .6 }); outline(c, poly(q, 2, .6), 8); }, { m: 'pulse', a: .08, s: 6 });

  // ================================================================= shoulders: perfume-bottle stoppers of cut glass
  const paul = (cols, spikes, seed) => c => { for (const [x, y, a, L, W, i] of spikes) cry(c, x, y, a, L, W, { seed: seed + i, tint: SPEC[i % 4], cols: cols === JET2 ? ICE.map(q => mix(q, '#5b438c', .35)) : ICE }); plate(c, [[-92, 10], [-80, -44], [-30, -76], [34, -74], [82, -38], [90, 14], [60, 50], [0, 34], [-62, 50]], cols, [[[[-92, 10], [-80, -44], [-30, -76], [-24, -10], [-62, 50]], .82], [[[-30, -76], [34, -74], [30, -8], [0, 34], [-24, -10]], .5], [[[34, -74], [82, -38], [90, 14], [60, 50], [30, -8]], .18]], { seed, hi: [[[-78, 2], [-70, -38], [-28, -64]]] }); strap(c, [[-78, 34], [-30, 16], [0, 12], [40, 18], [78, 34]], 11); };
  part('paul2', [-110, -220, 200, 66], [0, 0], paul(JET2, [[44, -30, 1.28, 140, 50, 1], [30, -50, .82, 170, 54, 2]], 51), { at: [BS[0] + 14, BS[1] - 6] });

  // ================================================================= head
  const hood = c => {   // a gorget and a cowl of jet round the lens
    plate(c, [[-96, -716], [-20, -756], [62, -722], [44, -690], [-20, -676], [-80, -690]], JET2, [[[[-96, -716], [-20, -756], [-24, -676], [-80, -690]], .7]], { seed: 61 });
    plate(c, [[-60, -986], [22, -960], [84, -880], [92, -790], [56, -716], [-26, -700], [-96, -724], [-150, -800], [-146, -890], [-108, -952]], JET, [[[[-60, -986], [22, -960], [84, -880], [10, -880], [-56, -940]], .5], [[[84, -880], [92, -790], [56, -716], [20, -760], [10, -880]], .16], [[[-60, -986], [-56, -940], [-150, -860], [-146, -890], [-108, -952]], .85]], { seed: 62, hi: [[[-140, -870], [-104, -940], [-62, -974]]] });
  };
  const lens = c => {   // brass bezel, then rings of ground glass like a lighthouse lamp
    const z = ell(HX, HY, 118, 118, 0, 30, .006); G(c, z, GOLD, { w: 10, size: 16 }); for (let i = 0; i < 16; i++) { const a = i / 16 * 6.283; fill(c, blob(HX + Math.cos(a) * 105, HY + Math.sin(a) * 105, 6.5, 6.5, 8), i % 2 ? '#fff6cf' : '#7a3c2c'); }
    const g = ell(HX, HY, 92, 92); G(c, g, ['#d4649c', '#ffb0b8', '#ffe2a8', '#fffbe6', '#ffffff'], { w: 0, size: 14, sh: 0, tone: (x, y) => 1.12 - Math.hypot(x - HX + 12, y - HY + 14) / 120, flow: (x, y) => Math.atan2(y - HY, x - HX) + 1.57, bend: .1 });
    clipTo(c, g, () => { [[80, SKY], [64, MINT], [48, SUN], [32, ROSE]].forEach(([r, q]) => { ink(c, [...ell(HX, HY, r, r), [HX + r, HY]], 7, { col: q, a: .85, closed: true }); ink(c, [...ell(HX, HY, r + 6, r + 6), [HX + r + 6, HY]], 2.6, { col: '#6a3a78', a: .7, closed: true }); }); for (let i = 0; i < 12; i++) { const a = i / 12 * 6.283 + .1; ink(c, [[HX + Math.cos(a) * 36, HY + Math.sin(a) * 36], [HX + Math.cos(a) * 92, HY + Math.sin(a) * 92]], 2.6, { col: '#8a5a90', a: .5 }); } fill(c, [[HX - 80, HY - 20], [HX - 20, HY - 86], [HX + 4, HY - 86], [HX - 76, HY + 8]], '#ffffff', .6); });
    outline(c, g, 8);
  };
  const iris = (c, x = HX, y = HY) => { const q = [[x, y - 50], [x + 22, y], [x, y + 50], [x - 22, y]]; fill(c, q, '#150a24'); fill(c, [[x, y - 32], [x + 10, y], [x, y + 32], [x - 10, y]], '#7a2a78'); fill(c, blob(x - 7, y - 16, 6, 9, 9), '#ffffff'); outline(c, poly(q, 2, .5), 5); };
  const lid = k => c => { const g = ell(HX, HY, 94, 94), y = HY - 94 + 94 * k, y2 = HY + 94 - 94 * k * (k == 1 ? 1.04 : .84), tl = 16 * (1 - k * .3); for (const [q, s] of [[[[HX - 110, HY - 110], [HX + 110, HY - 110], [HX + 110, y - tl], [HX, y + 4], [HX - 110, y + tl]], 1], [[[HX - 110, HY + 110], [HX + 110, HY + 110], [HX + 110, y2 + 4], [HX, y2 + 8], [HX - 110, y2 + 4]], 2]]) clipTo(c, g, () => { G(c, poly(q, s, .5), JET, { w: 9, size: 16, base: .5, ang: .1 }); for (let i = 1; i < 5; i++) { const Y = s == 1 ? y - i * 22 : y2 + i * 22; ink(c, spline([[HX - 96, Y + tl * .8 * (s == 1 ? 1 : 0)], [HX, Y + 4], [HX + 96, Y - tl * .6 * (s == 1 ? 1 : 0)]]), 3, { col: EDGE, a: .45 }); } }); ink(c, [...g, g[0]], 7, { closed: true }); };
  part('hood', [-164, -1000, 106, -664], [-10, -716], hood);
  part('lens', [-184, -960, 72, -704], [HX, HY], lens);
  part('iris', [HX - 30, HY - 58, HX + 30, HY + 58], [HX, HY], c => iris(c), { m: 'look', a: .11 });
  part('lid', [HX - 104, HY - 104, HX + 104, HY + 104], [HX, HY], lid(.62));
  part('crack', [HX - 124, HY - 124, HX + 124, HY + 124], [HX, HY], c => { for (const p of [[[-20, -118], [8, -70], [-14, -34], [22, 0], [6, 30]], [[-14, -34], [-50, -18], [-86, -30]], [[22, 0], [64, 14], [88, 52]]]) { const q = p.map(([x, y]) => [HX + x, HY + y]); ink(c, q, 8, { t0: 0, t1: .7 }); ink(c, q.map(([x, y]) => [x - 2, y - 2]), 2.6, { col: '#ffffff', t0: 0, t1: .7 }); } });

  // ================================================================= sword arm
  part('upper', [-44, -26, 44, 164], [0, 0], upper(JET, 71), { at: FS });
  part('fore', [-50, -52, 50, 136], [0, 0], fore(JET, 72), { at: [FS[0], FS[1] + 140] });
  const SW = 720, blade = c => {
    const y = 0, tipx = -SW, up = [[-34, -30], [-470, -40], [-600, -34], [tipx, 6], [-590, 36], [-470, 40], [-34, 30]], s = poly(up, 5, .8, 40);
    G(c, s, ICE, { w: 0, size: 18, base: .62, sh: 0, ang: 0 }); clipTo(c, s, () => { plane(c, [[-30, -46], [-610, -46], [tipx, 6], [-560, -8], [-30, -8]], ICE, .97, 3, 18); plane(c, [[-30, 12], [-560, 12], [tipx, 6], [-590, 46], [-30, 46]], ICE, .22, 4, 18); SPEC.forEach((q, i) => fill(c, [[-120 - i * 120, 12], [-180 - i * 120, 46], [-240 - i * 120, 46], [-180 - i * 120, 12]], q, .55)); SPEC.forEach((q, i) => fill(c, [[-30, -8 + i * 5], [-560, -8 + i * 5], [-560, -3 + i * 5], [-30, -3 + i * 5]], q, .75)); ink(c, [[-30, -8], [-560, -8], [tipx, 6]], 3.4, { col: '#7d5fae', t0: 0, t1: 0 }); ink(c, [[-30, 12], [-560, 12], [tipx, 6]], 3.4, { col: '#5b3f8c', t0: 0, t1: 0 }); for (const x of [-150, -290, -430]) ink(c, [[x, -46], [x - 24, -8]], 2.8, { col: '#8a6bb8', a: .7 }); K.hi(c, [[-80, -27], [-440, -34]], 7, '#ffffff', .95); K.hi(c, [[-500, -32], [-650, -8]], 6, '#ffffff', .95); });
    outline(c, s, 9, { seed: 4 });
    cry(c, -30, -14, -.5, 92, 40, { seed: 3, lw: 6, tint: MINT }); cry(c, -30, 14, Math.PI + .5, 92, 40, { seed: 4, lw: 6, tint: ROSE }); G(c, poly([[-52, -34], [-20, -34], [-14, 34], [-46, 34]], 3), GOLD, { w: 7, size: 10 }); gem(c, -33, 0, 15, ROSE, { lw: 4 });
    G(c, poly([[-18, -13], [66, -12], [66, 12], [-18, 13]], 2), ['#3c0c2c', '#7c2160', '#c04a90', '#f39ac8'], { w: 7, size: 8 }); for (let i = 0; i < 5; i++) ink(c, [[-8 + i * 16, -13], [2 + i * 16, 13]], 3.4, { col: '#ffd6ea', a: .9, t0: 0, t1: 0 }); gem(c, 84, 0, 25, MINT, { lw: 6 });
  };
  part('sword', [-SW - 8, -108, 116, 108], [0, 0], blade, { at: [FS[0] - 40, FS[1] + 270], r: 24 });
  part('fist', [-46, -48, 46, 52], [0, 0], c => glove(c, 0, 0, JET), { at: [FS[0] - 40, FS[1] + 270] });
  part('paul', [-250, -200, 108, 66], [0, 0], paul(JET, [[-40, -8, -1.72, 120, 46, 0], [-52, -34, -1.24, 190, 60, 1], [-34, -54, -.8, 150, 52, 2]], 55), { at: [FS[0] - 2, FS[1] - 8] });

  const Skip = new Set(['cape3', 'torso3']), extra = R.filter(q => Skip.has(q.n)); K.cast(B, P, R.filter(q => !Skip.has(q.n)));
  // pieces swapped in later, or that stand in the room: sprites without a place in the rig
  const lone = (n, b, p, d, ppu = P) => { const [x0, y0, x1, y1] = b.map((v, i) => v + (i < 2 ? -14 : 14)), w = x1 - x0, h = y1 - y0; sprite(`${B}.${n}`, Math.round(w), Math.round(h), ppu, (p[0] - x0) / w, 1 - (p[1] - y0) / h, c => { c.translate(-x0, -y0); d(c); }, 6); };
  for (const q of extra) lone(q.n, q.b, q.p, q.d);
  lone('lid0', [HX - 104, HY - 104, HX + 104, HY + 104], [HX, HY], lid(1)); lone('lid1', [HX - 104, HY - 104, HX + 104, HY + 104], [HX, HY], lid(.84));
  lone('paulb', [-110, -140, 108, 66], [0, 0], paul(JET, [[-40, -50, -.62, 74, 50, 2], [14, -56, .1, 52, 48, 3]], 58));
  if (GL) continue;   // the rest stands in the room or belongs to the white one
  // the light itself: a silk ribbon of colours round a white core
  sprite(B + '.beam', 256, 64, 200, .5, .5, c => { const r = Rng(4), bands = [[4, 9, '#e0609c'], [11, 9, ROSE], [18, 8, SUN], [25, 16, '#ffffff'], [39, 8, MINT], [46, 9, SKY], [53, 9, '#8a7ae8']]; for (const [y, h, q] of bands) { c.fillStyle = css(q); c.fillRect(0, y, 256, h); } for (let i = 0; i < 90; i++) { const y = r.r(6, 58); ink(c, [[-20, y], [276, y]], r.r(1, 2.4), { col: r() < .6 ? '#ffffff' : '#a04a90', a: r.r(.12, .4), t0: 0, t1: 0, seed: i }); } c.fillStyle = css('#ffffff', .92); c.fillRect(0, 26, 256, 13); ink(c, [[-20, 4], [276, 4]], 4.5, { t0: 0, t1: 0, col: '#4a1a50' }); ink(c, [[-20, 60], [276, 60]], 4.5, { t0: 0, t1: 0, col: '#2f1f5c' }); }, 0);
  lone('burst', [-120, -120, 120, 120], [0, 0], c => { for (let i = 0; i < 12; i++) { const a = i / 12 * 6.283, L = i % 2 ? 70 : 112, w = .13; fill(c, [[Math.cos(a - w) * 30, Math.sin(a - w) * 30], [Math.cos(a) * L, Math.sin(a) * L], [Math.cos(a + w) * 30, Math.sin(a + w) * 30]], SPEC[i % 4]); } fill(c, blob(0, 0, 40, 40, 14, .06), '#ffffff'); fill(c, blob(0, 0, 54, 54, 14, .08), '#ffffff', .5); });

  // ================================================================= the glass it plants and the mirrors it walks through
  const cluster = (c, H, W) => { cry(c, -W * .42, 4, -.3, H * .6, W * .5, { cols: AQUA, seed: 2, tint: SUN, lw: 7 }); cry(c, W * .44, 4, .28, H * .5, W * .46, { cols: AQUA, seed: 3, tint: SUN, lw: 7 }); cry(c, 0, 6, 0, H, W * .78, { cols: AQUA, seed: 4, tint: ROSE, sh: .78, bt: .9, lw: 9 }); };
  lone('prism', [-160, -470, 164, 12], [0, 0], c => { cluster(c, 452, 150); strap(c, [[-52, -70], [0, -56], [54, -72]], 10); strap(c, [[-52, -96], [0, -82], [54, -98]], 10); });
  for (const [n, L] of [['chip1', [[[-20, -140], [10, -200], [-14, -270]]]], ['chip2', [[[-20, -140], [10, -200], [-14, -270], [20, -330]], [[30, -90], [-10, -150], [36, -210]], [[-14, -270], [-44, -300]]]]]) lone(n, [-70, -350, 70, -60], [0, 0], c => { for (const p of L) { ink(c, p, 9, { t0: .2, t1: .5 }); ink(c, p.map(([x, y]) => [x - 3, y - 1]), 3, { col: '#ffffff' }); } });
  lone('spike', [-170, -672, 160, 12], [0, 0], c => { cry(c, -52, 4, -.2, 380, 62, { cols: AQUA, seed: 5, tint: SKY, lw: 7 }); cry(c, 54, 4, .18, 320, 56, { cols: AQUA, seed: 6, tint: SUN, lw: 7 }); cry(c, 0, 6, .01, 656, 100, { cols: AQUA, seed: 7, tint: ROSE, sh: .82, bt: .95, lw: 9 }); });
  lone('shard', [-10, -30, 190, 30], [110, 0], c => { cry(c, 0, 0, 1.5708, 180, 46, { cols: AQUA, seed: 3, tint: SUN, sh: .56, bt: .35, lw: 6 }); });
  lone('pendant', [-150, -180, 150, 190], [0, 0], c => { const q = [[0, -168], [136, -40], [84, 120], [0, 176], [-84, 120], [-136, -40]]; plate(c, q, ICE, [[[[0, -168], [-136, -40], [-50, -40]], .97], [[[0, -168], [-50, -40], [50, -40]], .8], [[[0, -168], [50, -40], [136, -40]], .5], [[[-136, -40], [-50, -40], [-84, 120]], .75], [[[-50, -40], [50, -40], [0, 176], [-84, 120]], .92], [[[50, -40], [136, -40], [84, 120], [0, 176]], .25]], { seed: 9, w: 11 }); clipTo(c, poly(q, 9, .9, 24), () => SPEC.forEach((z, i) => fill(c, [[-60 + i * 26, -40], [-36 + i * 26, -40], [-6 + i * 14, 176], [-20 + i * 14, 176]], z, .55))); K.hi(c, [[-110, -46], [-20, -134]], 9); });
  const frame = (c, x, y, w, h, o) => { const a = ell(x, y, w, h, 0, 34), g = ell(x, y, w - 36, h - 36, 0, 34); for (let i = 0; i < o.n; i++) { const t = i / o.n * 6.283, X = x + Math.cos(t) * (w - 2), Y = y + Math.sin(t) * (h - 2); seq(c, X, Y, 17, SPEC[i % 4]); } G(c, a, GOLD, { w: 11, size: 24 }); G(c, g, ['#4a3488', '#8e78c8', '#cfc0ee', '#f4ecfc', '#ffffff'], { w: 9, size: 34, ang: -1, base: .5, in: () => { fill(c, [[x - w, y + h * .2], [x + w * .4, y - h], [x + w * .8, y - h], [x - w * .7, y + h * .5]], '#ffffff', .5); fill(c, [[x - w * .3, y + h], [x + w, y - h * .2], [x + w, y], [x, y + h]], '#ffffff', .32); fill(c, [[x - w, y - h], [x - w * .1, y - h], [x - w, y - h * .2]], ROSE, .3); fill(c, [[x + w * .1, y + h], [x + w, y + h * .1], [x + w, y + h]], MINT, .3); } }); };
  lone('mirror', [-240, -960, 240, 8], [0, 0], c => {   // a cheval glass on brass feet
    for (const s of [-1, 1]) { strap(c, [[s * 196, -36], [s * 204, -400], [s * 192, -640]], 20); G(c, ell(s * 192, -660, 22, 22), GOLD, { w: 8, round: 1 }); strap(c, [[s * 226, -4], [s * 200, -48], [s * 120, -66]], 20); } strap(c, [[-196, -70], [0, -56], [196, -70]], 18); frame(c, 0, -466, 172, 390, { n: 22 }); cry(c, -44, -838, -.36, 70, 34, { seed: 2, lw: 6 }); cry(c, 44, -838, .36, 70, 34, { seed: 3, lw: 6 }); cry(c, 0, -842, 0, 96, 44, { seed: 4, lw: 7, tint: SUN }); }, 130);
  lone('mirrorh', [-165, -420, 165, 330], [0, 0], c => { yarn(c, spline([[-4, -420], [2, -360], [0, -280]]), 15, '#f0a8cc', { seed: 2 }); frame(c, 0, 0, 142, 260, { n: 18 }); G(c, ell(0, -268, 24, 22), GOLD, { w: 8, round: 1 }); for (const [x, y, a] of [[0, 250, 3.14], [-60, 226, 3.5], [60, 226, 2.8]]) cry(c, x, y, a, 60, 28, { seed: 3, lw: 5.5 }); }, 130);
  lone('gleam', [-130, -260, 130, 260], [0, 0], c => { for (const k of [1, .8, .58]) fill(c, ell(0, 0, 126 * k, 252 * k, 0, 26, .01), '#ffffff', .34); }, 130);

  lone('shelf', [-330, -40, 330, 120], [0, 0], c => {   // a looking-glass laid flat on two threads of crystal: somewhere to stand when the wood is gone
    for (const [x, a, L] of [[-250, 3.0, 84], [-150, 3.2, 60], [-40, 3.1, 104], [80, 3.2, 70], [170, 3.05, 96], [262, 3.25, 62]]) cry(c, x, 26, a, L, 40, { cols: AQUA, seed: 4 + L % 5, tint: SPEC[L % 4], lw: 6 });
    plate(c, [[-320, -24], [320, -24], [306, 22], [230, 38], [-230, 38], [-306, 22]], ICE, [[[[-320, -24], [320, -24], [320, -8], [-320, -8]], .97], [[[-320, -8], [-60, -8], [-120, 38], [-320, 38]], .7], [[[90, -8], [320, -8], [320, 38], [40, 38]], .25]], { seed: 12, w: 9, hi: [[[-300, -14], [0, -16], [200, -14]]] }); strap(c, [[-300, 26], [0, 34], [300, 26]], 9); for (const x of [-200, -66, 66, 200]) seq(c, x, 14, 13, SPEC[Math.abs(x) % 4]);
  }, 130);
  // ================================================================= its head, for the hoop
  sprite('face/prismwarden', 300, 300, 200, .5, .5, c => { c.save(); trace(c, ell(150, 150, 140, 140)); c.closePath(); c.clip(); c.translate(150, 158); c.scale(.92, .92); c.translate(-HX + -6, -HY); for (let i = 0; i < 7; i++) { const [x, y] = RP(i, 92); c.save(); c.translate(x, y); c.rotate(rays[i] * Math.PI / 180); ray([176, 214, 255, 255, 214, 220, 176][i], 54, SPEC[i % 4], i + 2)(c); c.restore(); } hood(c); lens(c); iris(c, HX - 12); lid(.55)(c); c.restore(); });
}
