// The Weaver, who made the Strand. A blind spinner the size of the dark: velvet the colour of no light at all, a pearl face
// with its eyes sewn shut, eight arms turned from lace bobbins, a reed comb and silver needles for a crown.
// Drawn from the front. 4.5 px per game pixel (144 per unit); shapes are given in game pixels from the middle of the body.
{
  const K = window.K20, { G, S, ell } = K, B = 'boss/weaver', P = 144, Q = 4.5, M = p => p.map(([x, y]) => [x * Q, y * Q]), RED = '#d8263a', DRED = '#a01a30';
  const VEL = ['#07050e', '#161026', '#2a2144', '#4a3d70', '#8d7fb4'], NIGHT = ['#050409', '#0e0a18', '#1b152c', '#30284a', '#5a4e7c'], SIL = ['#2b2850', '#63688f', '#a3a9c9', '#e0e4f0', '#ffffff'], IVO = ['#5c4860', '#a58e94', '#dccbb8', '#f7eedc', '#fffef6'], PEARL = ['#6a5c84', '#b0a4bc', '#e4d9d6', '#fbf5ea', '#ffffff'], BR = K.BRASS;
  const sp = (n, [x0, y0, x1, y1], fn, g = 6) => { const [a, b, c, d] = [x0 * Q - 12, y0 * Q - 12, x1 * Q + 12, y1 * Q + 12].map(Math.round), w = c - a, h = d - b; sprite(`${B}.${n}`, w, h, P, -a / w, 1 + b / h, k => { k.translate(-a, -b); fn(k); }, g); };
  const mir = p => p.map(([x, y]) => [-x, y]), sym = p => [...p, ...mir(p).reverse()];
  // a body along a path whose half-width is w(u)
  const tube = (pts, w) => { const p = spline(pts), l = [], r = []; for (let i = 0; i < p.length; i++) { const u = i / (p.length - 1), a = p[Math.max(0, i - 1)], b = p[Math.min(p.length - 1, i + 1)], d = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, nx = -(b[1] - a[1]) / d, ny = (b[0] - a[0]) / d, k = w(u); l.push([p[i][0] + nx * k, p[i][1] + ny * k]); r.push([p[i][0] - nx * k, p[i][1] - ny * k]); } return [...l, ...r.reverse()]; };
  const bead = (c, x, y, r, cols = PEARL, w = 6) => { G(c, ell(x, y, r, r), cols, { round: 1, w, size: r * .5, seed: (x + y) | 0, sh: .3 }); K.hi(c, [[x - r * .55, y - r * .1], [x - r * .3, y - r * .5], [x + r * .05, y - r * .62]], r * .22); };
  const moon = (c, x, y, r, ph, rot = 0) => { const s = ell(x, y, r, r); fill(c, s, '#120d22'); clipTo(c, s, () => { G(c, s, SIL, { w: 0, size: r * .5, base: .82, sh: .1 }); if (ph < 1) fill(c, ell(x + Math.cos(rot) * r * 2 * ph * 1.02, y + Math.sin(rot) * r * 2 * ph, r * 1.03, r * 1.03), '#120d22'); }); ink(c, [...s, s[0]], 5, { closed: true, col: '#a3a9c9' }); };
  const star = (c, x, y, r, col = '#e0e4f0') => { for (let i = 0; i < 4; i++) { const a = i * 1.5708; ink(c, [[x, y], [x + Math.cos(a) * r, y + Math.sin(a) * r]], r * .34, { col, t0: 0, t1: .95 }); } };

  // ================================================================= the great bobbin of her body, from which the thread comes
  sp('sac', [-134, -232, 134, 24], c => {
    const X = 0, Y = -104 * Q, rx = 122 * Q, ry = 104 * Q, sh = S(M([[0, -210], [60, -200], [106, -164], [122, -108], [112, -52], [74, -8], [0, 8], [-74, -8], [-112, -52], [-122, -108], [-106, -164], [-60, -200]]));
    for (const s of [-1, 1, 0]) { const t = S(M([[s * 17 - 9, -200], [s * 21 - 7, -218], [s * 23, -228], [s * 21 + 7, -218], [s * 17 + 9, -200]])); G(c, t, IVO, { seed: s + 4, w: 9, size: 12 }); ink(c, M([[s * 19 - 7, -210], [s * 19 + 7, -210]]), 5, { a: .7 }); fill(c, blob(s * 23 * Q, -226 * Q, 11, 11, 9, .05), RED); }
    fill(c, sh, '#0a0714'); clipTo(c, sh, () => {
      const n = 30; for (let i = 0; i < n; i++) { const v = lerp(-1.02, 1.02, i / (n - 1)), y = Y + v * ry, bow = 46 * (1 - v * v) + 12, col = i % 7 === 3 ? '#8d86a8' : i % 7 === 4 ? '#5b5480' : mix('#1b1530', '#3a3060', hs2(i) * .9); yarn(c, spline([[X - rx * 1.05, y - bow * .4], [X - rx * .5, y + bow * .55], [X, y + bow], [X + rx * .5, y + bow * .55], [X + rx * 1.05, y - bow * .4]]), 33, col, { seed: i, lo: .6, hi: .32, edge: .8 }); }
      for (const a of [-.5, .42]) for (let k = 0; k < 3; k++) yarn(c, spline(M([[-124 * Math.sign(a) , -170 + k * 9], [0, -106 + k * 9 + a * 20], [124 * Math.sign(a), -34 + k * 9]])), 27, k === 1 ? '#6d6592' : '#2e2650', { seed: k, lo: .6, hi: .35 });
      const g = c.createRadialGradient(-50 * Q, -165 * Q, 40, -14 * Q, -112 * Q, 560); g.addColorStop(0, 'rgba(214,206,255,.34)'); g.addColorStop(.4, 'rgba(120,100,190,.06)'); g.addColorStop(.72, 'rgba(8,4,20,.42)'); g.addColorStop(1, 'rgba(4,2,12,.92)'); c.fillStyle = g; c.fillRect(-700, -1100, 1400, 1300);
    });
    // the moon's month, embroidered over the crown of it
    for (let i = -3; i <= 3; i++) { const a = -1.571 + i * .38, x = Math.cos(a) * 100 * Q, y = -100 * Q + Math.sin(a) * 86 * Q; moon(c, x, y, i ? 38 : 47, i ? 1 - Math.abs(i) * .27 : 1, i < 0 ? Math.PI : 0); } for (let i = -3; i < 3; i++) { const a = -1.571 + (i + .5) * .38; star(c, Math.cos(a) * 102 * Q, -100 * Q + Math.sin(a) * 88 * Q, 17); }
    // her mark: a red spool with a waist like an hourglass
    const h = S(M([[-17, -174], [17, -174], [12, -162], [4, -153], [12, -144], [17, -132], [-17, -132], [-12, -144], [-4, -153], [-12, -162]])); G(c, h, K.REDS, { seed: 4, w: 11, size: 13, base: .74 }); for (let i = 0; i < 4; i++) for (const k of [-1, 1]) ink(c, spline(M([[-13 + i * 2.6, -153 + k * (17 - i * 3.4)], [0, -151 + k * (17 - i * 3.4)], [13 - i * 2.6, -153 + k * (17 - i * 3.4)]])), 5, { col: '#ffa48c', a: .65 }); for (const y of [-175, -131]) G(c, tube(M([[-21, y], [21, y]]), () => 3.4 * Q), BR.slice(0, 5), { seed: -y, w: 9, size: 9 });
    outline(c, sh, 14, { seed: 2 }); K.hi(c, M([[-112, -120], [-98, -160], [-58, -193]]), 9, '#b9b0e0', .8);
  });
  // phase two: she comes open, and the red pours through
  const rip = (c, s) => { const e = M([[s * 104, -150], [s * 86, -132], [s * 94, -112], [s * 72, -92], [s * 90, -70], [s * 70, -44], [s * 62, -18], [s * 78, -40], [s * 104, -66], [s * 98, -90], [s * 114, -112], [s * 106, -132]]); fill(c, e, '#2a0312'); return e; };
  sp('tear', [-126, -160, 126, -4], c => { for (const s of [-1, 1]) { const e = rip(c, s); clipTo(c, e, () => { for (let i = 0; i < 16; i++) yarn(c, spline(M([[s * 60, -160 + i * 11], [s * 90, -152 + i * 11 + (i % 3) * 3], [s * 122, -166 + i * 11]])), 27, ['#e8303f', '#ff5a4a', DRED][i % 3], { seed: i, edge: .7 }); }); outline(c, K.cw(e), 9); const r = Rng(s + 7); for (let i = 0; i < 8; i++) { const [x, y] = e[(i * 3 + 1) % 12]; ink(c, spline([[x, y], [x + r.r(-28, 28), y + r.r(10, 34)], [x + r.r(-40, 40), y + r.r(30, 78)]]), 9, { t0: 0 }); ink(c, spline([[x, y], [x + r.r(-28, 28), y + r.r(10, 34)], [x + r.r(-34, 34), y + r.r(30, 66)]]), 5, { col: '#ff6a5a', t0: 0 }); } } });
  sp('tear.glow', [-160, -200, 160, 40], c => { for (const s of [-1, 1]) { glow(c, s * 90 * Q, -90 * Q, 330, '#ff3040', .5); } }, 0);

  // ================================================================= crown
  // the reed of the first loom, worn as a comb
  sp('reed', [-116, -112, 116, 30], c => {
    const arc = (r, a0 = -2.95, a1 = -.19, n = 30) => [...Array(n + 1)].map((_, i) => { const a = lerp(a0, a1, i / n); return [Math.cos(a) * r * Q, Math.sin(a) * r * .97 * Q]; }); for (let i = 0; i <= 38; i++) { const a = lerp(-2.98, -.16, i / 38), p = [[Math.cos(a) * 66 * Q, Math.sin(a) * 64 * Q], [Math.cos(a) * 100 * Q, Math.sin(a) * 97 * Q]]; ink(c, p, 12, { t0: 0, t1: 0 }); ink(c, p, 6, { col: i % 2 ? '#e8e2d6' : '#a89fae', t0: 0, t1: 0 }); }
    for (const [r, w] of [[102, 9], [82, 5]]) { const s = [...arc(r + w / 2), ...arc(r - w / 2).reverse()]; G(c, s, r > 90 ? BR.slice(0, 5) : SIL, { seed: r, w: 9, size: 16, tone: (x, y) => .62 - x / 1700 - y / 1500, flow: (x, y) => Math.atan2(y, x) + 1.57 }); }
    for (let i = 0; i < 9; i++) { const a = lerp(-2.8, -.34, i / 8); bead(c, Math.cos(a) * 102 * Q, Math.sin(a) * 99 * Q, i === 4 ? 27 : 19, PEARL, 6); }
  });
  const ray = (n, L, w, cols, top) => sp(n, [-14, -L - 8, 14, 8], c => { const y = -L * Q, sh = [[-w, 0], [-w * .82, y * .62], [0, y], [w * .82, y * .62], [w, 0]]; G(c, sh, cols, { cyl: 1, w: 8, size: 10, ang: 1.57, sh: .15, seed: L }); K.hi(c, [[-w * .35, -60], [-w * .3, y * .6]], 4); if (top) top(c, y); }, 4);
  ray('ray1', 136, 17, SIL); ray('ray2', 168, 15, IVO); ray('ray3', 146, 14, SIL);

  // ================================================================= arms: every limb drawn pointing right from its joint
  sp('up', [-22, -24, 206, 24], c => {
    const s = tube(M([[-8, 0], [60, -5], [130, 3], [196, 0]]), u => (u < .16 ? lerp(13, 17, u / .16) : lerp(17, 10, (u - .16) / .84)) * Q); G(c, s, VEL, { seed: 4, w: 12, size: 26, ang: .05, sh: 0, tone: (x, y) => .52 - y / 150 - x / 4200, in: () => { for (let i = 0; i < 7; i++) { const x = (24 + i * 24) * Q; ink(c, spline([[x - 10, -90], [x + 12, 0], [x - 6, 90]]), 7, { a: .5 }); } } });
    for (const [x, h] of [[44, 17], [92, 15], [140, 13.4]]) { const q = [[x - 5, -h], [x + 1, -h * .3], [x + 1, h * .3], [x - 5, h]]; ink(c, spline(M(q)), 26, { t0: 0, t1: 0 }); ink(c, spline(M(q)), 17, { col: '#b7bbd6', t0: 0, t1: 0 }); ink(c, spline(M(q.map(([a, b]) => [a - .7, b]))), 4, { col: '#ffffff', a: .8 }); for (const k of [-.55, 0, .55]) star(c, (x + 22) * Q, h * k * Q, 13, '#cfd3e8'); }
    G(c, tube(M([[184, 0], [204, 0]]), u => lerp(11, 14, u) * Q), SIL, { seed: 2, w: 10, size: 13, tone: (x, y) => .74 - y / 130 }); K.hi(c, M([[20, -11], [70, -13], [120, -8]]), 6, '#b9b0e0', .7);
  });
  const fore = (n, win, win2) => sp(n, [-20, -20, 206, 18], c => {
    // a lace bobbin turned from bone
    const pr = [[0, 5], [.07, 6], [.1, 9], [.13, 6], [.2, 5.4], [.24, 10], [.3, 11.6], [.42, 9.8], [.5, 6.4], [.54, 9], [.57, 6], [.72, 4.6], [.84, 4.2], [.88, 7.4], [.92, 5], [1, 4]], w = u => { for (let i = 1; i < pr.length; i++) if (u <= pr[i][0]) { const [a, x] = pr[i - 1], [b, y] = pr[i]; return lerp(x, y, smooth(a, b, u)) * Q; } return 4 * Q; };
    const s = tube([[0, 0], [100 * Q, 0], [200 * Q, 0]], w); G(c, s, IVO, { seed: 5, w: 11, size: 15, ang: 0, sh: 0, tone: (x, y) => .74 - y / 62 }); for (const u of [.1, .54, .88]) ink(c, spline([[u * 200 * Q - 12, -w(u)], [u * 200 * Q - 4, 0], [u * 200 * Q - 12, w(u)]]), 6, { a: .85 });
    for (let i = 0; i < 9; i++) { const x = (50 + i * 5.4) * Q, h = w((50 + i * 5.4) / 200) + 9; yarn(c, spline([[x - 9, -h], [x + 6, 0], [x - 9, h]]), 25, i % 3 ? win : win2, { seed: i + 2, lo: .5 }); } const g = c.createLinearGradient(0, 0, 0, 14 * Q); g.addColorStop(0, 'rgba(20,8,40,0)'); g.addColorStop(1, 'rgba(20,8,40,.6)'); c.save(); c.globalCompositeOperation = 'source-atop'; c.fillStyle = g; c.fillRect(0, 0, 960, 90); c.restore();
    K.hi(c, M([[112, -2.6], [150, -2], [170, -1.8]]), 6); bead(c, 0, 0, 13.5 * Q, SIL, 11); fill(c, blob(0, 0, 17, 17, 10, .04), RED); outline(c, blob(0, 0, 17, 17, 10, .04), 5);
  });
  fore('fore', '#4a3f74', '#8a80b0'); fore('forered', '#d8263a', '#a01a30');
  // hands: long porcelain fingers, a silver thimble on the first
  const finger = (c, pts, w0, w1, o = {}) => { const s = tube(M(pts), u => lerp(w0, w1, u) * Q * (1 + .16 * Math.exp(-Math.pow((u - .48) * 9, 2)))); G(c, s, o.cols || PEARL, { seed: o.seed || 2, w: 9, size: 9, sh: .25, base: .72 }); const m = spline(M(pts)), a = m[Math.floor(m.length * .48)], b = m[Math.floor(m.length * .5)], dx = b[0] - a[0], dy = b[1] - a[1], d = Math.hypot(dx, dy) || 1; ink(c, [[a[0] - dy / d * 9, a[1] + dx / d * 9], [a[0] + dy / d * 9, a[1] - dx / d * 9]], 4, { a: .7 }); if (o.th) { const i0 = Math.floor(m.length * .7), t = tube(m.slice(i0), u => lerp(w1 * 1.7, w1 * 1.35, u) * Q); G(c, t, SIL, { seed: 3, w: 8, size: 7, base: .74 }); for (let k = 0; k < 4; k++) { const q = m[Math.floor(lerp(i0, m.length - 4, (k + .6) / 4))]; fill(c, blob(q[0], q[1], 4, 4, 6), '#454a74'); } } };
  const palm = (c, p) => { G(c, S(M(p)), PEARL, { seed: 7, w: 10, size: 14, base: .72 }); G(c, tube(M([[-7, 0], [3, 0]]), () => 7.2 * Q), SIL, { seed: 2, w: 8, size: 9, base: .7 }); };
  sp('hand', [-12, -40, 72, 40], c => { finger(c, [[22, 8], [36, 20], [50, 32]], 4, 2, { seed: 4 }); finger(c, [[12, -9], [20, -22], [34, -32]], 4.4, 2.3, { seed: 5 }); finger(c, [[24, 4], [42, 9], [62, 17]], 4.3, 2.1, { seed: 6 }); finger(c, [[25, -6], [44, -11], [64, -14]], 4.4, 2.1, { seed: 7, th: 1 }); finger(c, [[26, -1], [46, -1], [70, 2]], 4.5, 2.1, { seed: 8 }); palm(c, [[0, -7], [14, -11], [28, -10], [32, 0], [28, 10], [14, 11], [0, 7]]); });
  sp('claw', [-12, -34, 66, 48], c => { finger(c, [[12, -8], [26, -26], [44, -22], [50, -8]], 4.4, 1.8, { seed: 5 }); for (const [y, L, t] of [[10, 34, 0], [5, 46, 0], [-6, 60, 1], [0, 56, 0]]) finger(c, [[22, y], [22 + L * .55, y - 7], [22 + L * .72, y + 12], [18 + L * .55, y + 34]], 4.5, 1.8, { seed: L, th: t }); palm(c, [[0, -7], [14, -11], [28, -10], [32, 0], [28, 11], [14, 11], [0, 7]]); });
  sp('pinch', [-12, -44, 62, 30], c => { finger(c, [[18, -9], [30, -24], [48, -38]], 4, 2, { seed: 3 }); finger(c, [[22, -8], [38, -18], [58, -26]], 4.2, 2, { seed: 4 }); finger(c, [[24, -4], [42, -12], [54, -8]], 4.3, 2.2, { seed: 6 }); finger(c, [[24, 1], [38, -6], [48, 3]], 4.5, 2.4, { seed: 7, th: 1 }); finger(c, [[14, 9], [30, 14], [46, 6]], 4.6, 2.6, { seed: 8 }); palm(c, [[0, -7], [14, -12], [28, -10], [31, 0], [26, 10], [14, 12], [0, 7]]); });
  // the needle she works with: held at 0,0, point to the right
  const needle = (c, a, b, w, th) => { const s = [[a, -w * .55], [a + 14, -w], [lerp(a, b, .4), -w], [b, 0], [lerp(a, b, .4), w], [a + 14, w], [a, w * .55]]; G(c, s, SIL, { seed: 3, w: 8, size: 9, ang: 0, sh: 0, tone: (x, y) => .82 - y / w * .3 }); fill(c, ell(a + 26, 0, 17, w * .42), INK); K.hi(c, [[a + 60, -w * .35], [lerp(a, b, .55), -w * .4]], 4); if (th) { const t = spline([[a + 26, 2], [a - 22, 26], [a - 58, -8], [a - 104, 22]]); ink(c, t, 15, { t0: 0, t1: .4 }); ink(c, t, 9, { col: RED, t0: 0, t1: .5 }); } };
  sp('pin', [-30, -5, 78, 5], c => needle(c, -29 * Q, 77 * Q, 13), 3); sp('needle', [-62, -8, 32, 8], c => needle(c, -34 * Q, 31 * Q, 13, 1), 3);

  // ================================================================= cloth
  sp('skirt', [-84, -8, 84, 104], c => { const s = [...spline(M([[-66, 0], [-74, 44], [-78, 74]])), ...M([[-70, 66], [-62, 88], [-54, 72], [-44, 98], [-34, 78], [-22, 104], [-11, 82], [0, 103], [11, 82], [22, 104], [34, 78], [44, 98], [54, 72], [62, 88], [70, 66]]), ...spline(M([[78, 74], [74, 44], [66, 0]]))]; G(c, s, NIGHT, { seed: 8, w: 11, size: 24, ang: 1.5, tone: (x, y) => .4 + Math.sin(x / 26) * .2 - y / 1700 }); for (let i = -5; i <= 5; i++) ink(c, spline(M([[i * 12, 4], [i * 13, 40], [i * 13.4, 76]])), 7, { a: .7 }); K.stitch(c, spline(M([[-72, 52], [-30, 66], [0, 69], [30, 66], [72, 52]])), 24, 13, 5, '#8d86b0'); });
  // a warp end with its weight
  const tail = (n, L, cols, r) => sp(n, [-16, -4, 16, L + 30], c => { const y = L * Q; ink(c, spline([[0, 0], [5, y * .5], [0, y]]), 12, { t0: 0, t1: 0 }); ink(c, spline([[0, 0], [5, y * .5], [0, y]]), 6, { col: '#efe7d8', t0: 0, t1: 0 }); const d = ell(0, y + r * Q * .8, r * Q, r * Q * 1.08); G(c, d, cols, { round: 1, seed: L, w: 9, size: 12 }); const h = ell(0, y + r * Q * .5, r * Q * .32, r * Q * .34); fill(c, h, INK); });
  tail('tail1', 62, IVO, 12); tail('tail2', 44, SIL, 10); tail('tail3', 78, VEL.map((q, i) => mix(q, SIL[i], .35)), 11);
  sp('drape', [-64, -10, 22, 138], c => {   // the left shoulder's; the right one is mirrored
    const s = [...spline(M([[8, -4], [-18, 2], [-40, 32], [-52, 76], [-60, 116]])), ...M([[-52, 104], [-48, 130], [-38, 108], [-30, 134], [-22, 110], [-12, 128], [-6, 104]]), ...spline(M([[4, 92], [12, 50], [16, 10], [8, -4]]))]; G(c, s, VEL, { seed: 3, w: 12, size: 26, ang: 1.75, tone: (x, y) => .5 + Math.sin((x + y * .32) / 25) * .17 - y / 1900, in: () => { K.stitch(c, spline(M([[-58, 92], [-36, 102], [-8, 92], [8, 84]])), 22, 13, 6, '#c9cde2'); for (const [x, y] of [[-34, 62], [-14, 40], [-20, 80]]) star(c, x * Q, y * Q, 17); } }); for (const q of [[[-2, 6], [-22, 48], [-30, 96]], [[6, 10], [-4, 50], [-8, 90]]]) ink(c, spline(M(q)), 8, { a: .75 });
  });
  sp('mantle', [-104, -84, 104, 140], c => {
    const hem = []; for (let i = 0; i <= 16; i++) hem.push([lerp(-98, 98, i / 16), (i % 2 ? 128 : 108) + Math.cos((i / 16 - .5) * 3) * 9]);
    const s = [...spline(M([[0, -78], [-40, -70], [-70, -44], [-84, 0], [-92, 56], [-98, 108]])), ...M(hem), ...spline(M([[98, 108], [92, 56], [84, 0], [70, -44], [40, -70], [0, -78]]))];
    G(c, s, VEL, { seed: 11, w: 13, size: 32, ang: 1.5, sh: .45, tone: (x, y) => .47 + Math.sin(x / (34 + y * .02)) * .15 - Math.abs(x + 90) / 1900 - y / 2600, in: () => {
      for (const x of [-64, -40, 40, 64]) { ink(c, spline(M([[x * .7, -30], [x * .92, 30], [x * 1.12, 116]])), 11, { a: .8 }); ink(c, spline(M([[x * .7 - 3, -20], [x * .92 - 3, 30], [x * 1.12 - 3, 100]])), 4, { col: '#7d6fa6', a: .6 }); }
      // woven chevrons, then the border: the Strand as she remembers it
      for (let k = 0; k < 2; k++) { const y = 56 + k * 12, z = []; for (let i = 0; i <= 18; i++) z.push([(-90 + i * 10) * Q, (y + (i % 2 ? 6 : 0) + Math.cos((i / 18 - .5) * 3) * 8) * Q]); ink(c, z, 8, { col: k ? '#6f669a' : '#c9cde2', t0: 0, t1: 0 }); }
      const b = [...Array(25)].map((_, i) => [lerp(-100, 100, i / 24) * Q, (90 + Math.cos((i / 24 - .5) * 3) * 9) * Q]); ink(c, b, 50, { col: '#0d0918', t0: 0, t1: 0 }); for (const d of [-26, 26]) ink(c, b.map(([x, y]) => [x, y + d]), 6, { col: '#a3a9c9', t0: 0, t1: 0 }); yarn(c, b, 13, RED, { seed: 2 }); for (let i = 0; i < 15; i++) { const [x, y] = b[Math.round(1 + i * 22 / 14)]; bead(c, x, y, i % 5 === 2 ? 21 : 11, PEARL, 5); }
    } });
    for (let i = 1; i < 16; i++) { const [x, y] = hem[i]; if (i % 2) continue; ink(c, spline(M([[x, y - 2], [x + 1, y + 7], [x - 1, y + 16]])), 9, { t0: 0 }); ink(c, spline(M([[x, y - 2], [x + 1, y + 7], [x - 1, y + 14]])), 5, { col: '#e8e2d6', t0: 0 }); }
  });
  sp('hood', [-80, -100, 80, 86], c => {
    const s = S(M([[0, -94], [34, -88], [60, -58], [70, -14], [74, 34], [66, 66], [36, 78], [0, 82], [-36, 78], [-66, 66], [-74, 34], [-70, -14], [-60, -58], [-34, -88]])), h = S(M([[0, -72], [30, -64], [48, -36], [54, 4], [44, 46], [22, 68], [0, 72], [-22, 68], [-44, 46], [-54, 4], [-48, -36], [-30, -64]]));
    G(c, s, VEL, { seed: 21, w: 13, size: 26, sh: .4, tone: (x, y) => .56 - x / 1500 - y / 1500 + Math.sin(Math.atan2(y, x) * 9) * .07, flow: (x, y) => Math.atan2(y, x) + 1.57 }); fill(c, h, '#040208'); clipTo(c, h, () => { const g = c.createRadialGradient(0, 0, 160, 0, 0, 330); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(90,60,130,.5)'); c.fillStyle = g; c.fillRect(-300, -360, 600, 720); });
    const rim = k => [...h, h[0]].map(([x, y]) => [x * k, y * k]); ink(c, rim(1.02), 25, { closed: true, wob: .08 }); ink(c, rim(1.02), 16, { closed: true, col: '#c4c8de', wob: .1 }); K.stitch(c, rim(1.13), 27, 15, 7, RED); K.hi(c, M([[-64, -20], [-52, -60], [-28, -82]]), 9, '#b9b0e0', .75);
  });

  // ================================================================= the face
  const FACE = [[0, -66], [24, -61], [39, -38], [41, -8], [34, 18], [22, 40]];
  const brow = c => {};
  sp('mask', [-48, -74, 48, 50], c => {
    const s = [...spline(M(FACE)), ...spline(M([[22, 40], [12, 43], [0, 44], [-12, 43], [-22, 40]])), ...spline(M(mir(FACE).reverse()))];
    G(c, s, PEARL, { seed: 9, w: 0, size: 22, sh: .32, tone: (x, y) => .86 - Math.hypot((x + 60) / 330, (y + 130) / 470) * .42, in: () => {} });
    outline(c, K.cw(s), 13, { seed: 5 }); brow(c); K.hi(c, M([[-32, -34], [-22, -54], [-8, -61]]), 12);
    // three first beads, on the thread that made them
    yarn(c, spline(M([[0, -66], [0, -50], [0, -34]])), 9, RED, { seed: 1 }); for (const [y, r] of [[-54, 4], [-44, 5.4], [-32, 7.4]]) { fill(c, ell(0, y * Q, r * Q, r * Q), INK); G(c, ell(0, y * Q, r * Q - 6, r * Q - 6), K.REDS, { round: 1, w: 0, size: 6 }); fill(c, blob(-r * 1.2, y * Q - r * 1.6, r * .9, r * .8, 8), '#ffd8cc'); }
  });
  sp('jaw', [-28, -10, 28, 36], c => { const s = S(M([[-23, -6], [0, -3], [23, -6], [17, 12], [8, 26], [0, 31], [-8, 26], [-17, 12]])); G(c, s, PEARL, { seed: 4, w: 12, size: 14, base: .6, sh: .4 }); });
  sp('maw', [-26, -18, 26, 30], c => { const s = S(M([[-22, -10], [0, -14], [22, -10], [18, 12], [0, 24], [-18, 12]])); fill(c, s, '#160208'); clipTo(c, s, () => { for (let i = 0; i < 7; i++) yarn(c, spline(M([[-16 + i * 5.4, -18], [-14 + i * 4.8 + (i % 2) * 3, 4], [-15 + i * 5, 30]])), 17, i % 2 ? RED : DRED, { seed: i }); }); });
  // her mouth is a seam too: pulled shut, until she bites
  sp('seam', [-24, -8, 24, 10], c => {});
  sp('sew', [-40, -24, 40, 14], c => { for (const s of [-1, 1]) ink(c, spline(M([[s * 10, -8], [s * 14, -3], [s * 20, -1], [s * 26, -3], [s * 30, -8]])), 17, { t0: .15, t1: .15 }); });
  sp('wake', [-38, -20, 38, 10], c => { for (const s of [-1, 1]) { const e = ell(s * 20 * Q, -6 * Q, 8.5 * Q, 12 * Q, 0, 20); fill(c, e, '#fff6dc'); outline(c, e, 9); } });
  sp('eyes.glow', [-60, -46, 60, 32], c => { for (const s of [-1, 1]) glow(c, s * 20 * Q, -6 * Q, 130, '#ff3a48', .75); }, 0);
  sp('weep', [-7, -3, 7, 58], c => {}, 4);
  sp('crack', [-10, -72, 42, 44], c => { const p = M([[16, -64], [11, -44], [22, -30], [14, -12], [27, 6], [19, 24], [24, 38]]); ink(c, p, 16, { t0: 0, t1: .3 }); for (const q of [[[22, -30], [36, -34]], [[14, -12], [4, 0], [7, 10]], [[27, 6], [38, 4]]]) ink(c, M(q), 9, { t0: 0 }); ink(c, p, 6, { col: '#ff4a50', t0: .1, t1: .5 }); const s = M([[24, -58], [36, -44], [40, -30], [30, -34], [21, -31], [14, -44]]); fill(c, s, '#12030c'); outline(c, K.cw(s), 8); clipTo(c, s, () => { for (let i = 0; i < 4; i++) yarn(c, spline(M([[10, -52 + i * 8], [26, -46 + i * 8], [44, -54 + i * 8]])), 17, i % 2 ? RED : DRED, { seed: i }); }); });

  // ================================================================= what she works with
  sp('shuttle', [-62, -20, 62, 20], c => {
    const s = S(M([[61, 0], [38, -10], [8, -16], [-24, -15], [-48, -8], [-61, 0], [-48, 8], [-24, 15], [8, 16], [38, 10]])); G(c, s, IVO, { seed: 6, w: 12, size: 18, ang: 0, sh: .2, tone: (x, y) => .74 - y / 170 }); for (const k of [-1, 1]) { const t = S(M([[k * 61, 0], [k * 46, -8], [k * 42, 0], [k * 46, 8]])); G(c, t, SIL, { w: 8, size: 8, base: .75 }); }
    const w = S(M([[30, 0], [20, -8.6], [-20, -9.4], [-32, 0], [-20, 9.4], [20, 8.6]])); fill(c, w, '#0c0710'); clipTo(c, w, () => { for (let i = 0; i < 12; i++) yarn(c, spline(M([[-28 + i * 5, -12], [-25 + i * 5, 0], [-28 + i * 5, 12]])), 23, i % 4 ? RED : DRED, { seed: i }); }); outline(c, w, 9); K.hi(c, M([[-40, -7], [-10, -12.4], [24, -11]]), 7); for (const x of [-38, 37]) star(c, x * Q, 0, 15, '#6a5c84');
  });
  sp('plat', [-68, -5, 68, 34], c => {   // a scrap of floor, woven while you wait. Its top edge is at 0
    const r = Rng(6); for (let i = 0; i < 18; i++) { const x = -62 + i * 7.3, L = r.r(10, 20); ink(c, spline(M([[x, 12], [x + 1, 14 + L * .5], [x + r.r(-3, 3), 13 + L]])), 9, { t0: 0 }); ink(c, spline(M([[x, 12], [x + 1, 14 + L * .5], [x + r.r(-3, 3), 12 + L]])), 5, { col: i % 3 ? '#e8e2d6' : RED, t0: 0 }); }
    const s = K.poly(M([[-66, 0], [66, 0], [66, 15], [-66, 15]]), 3, 3, 40); G(c, s, IVO, { seed: 3, w: 11, size: 16, ang: 0, base: .74, sh: .2 }); clipTo(c, s, () => { for (let k = 0; k < 2; k++) for (let i = 0; i < 20; i++) { const x = -68 + i * 7 + k * 3.5, y = 4 + k * 6; ink(c, M([[x, y + 2.6], [x + 3, y - 2], [x + 6, y + 2.6]]), 7, { col: k ? RED : '#5c4f84', t0: .15, t1: .15 }); } }); K.hi(c, M([[-62, 1.4], [0, 1], [62, 1.4]]), 5);
  });
  sprite(`${B}.yarn`, 256, 32, 300, .5, .5, c => yarn(c, spline([[-20, 16], [276, 16]]), 18, '#e6ddd0', { seed: 3, lo: .8, edge: 1.3 }), 4);
  sprite(`${B}.halo`, 16, 64, 128, .5, .5, c => { const g = c.createLinearGradient(0, 0, 0, 64); for (let i = 0; i <= 8; i++) { const v = 1 - Math.abs(i / 4 - 1); g.addColorStop(i / 8, `rgba(255,255,255,${v * v * (3 - 2 * v)})`); } c.fillStyle = g; c.fillRect(0, 0, 16, 64); }, 0);
  // the cloth she shuts the room with: 256 wide and 600 tall in the game, charted cell by cell. It repeats sideways; its foot is the floor
  tiled(`${B}.tapestry`, 512, 1200, 64, .5, .5, (c, W, H) => {
    const CW = 16, CH = 10, r = Rng(11), RD = '#a3243a', BN = '#cdc2b2', GD = '#b0813c', css = q => { q = typeof q === 'string' ? mix(q, q, 0) : q; return `rgb(${q.map(v => Math.round(v)).join(',')})`; }, BASE = ['#1c1732', '#221c3d', '#292148'];
    const pick = (x, y) => {   // x in 0..512, y in 0..1200, both the middle of a cell
      const u = x - 256, zig = (h, q = 64) => Math.abs(((x + q / 2) % q) - q / 2) / (q / 2) * h;
      if (y < 60) return y > 10 && y < 22 ? BN : Math.abs(y - 28 - zig(24)) < 7 ? RD : null;
      if (y < 380) { const d = Math.hypot(u, y - 220); if (d < 104) return Math.hypot(u + 44, y - 200) < 92 ? (d > 92 ? GD : null) : BN; if (d > 124 && d < 136) return RD; const e = Math.hypot(Math.abs(u) - 256, y - 220); if (e < 34) return e < 14 ? RD : BN; if (Math.abs(y - 74) < 6 || Math.abs(y - 366) < 6) return GD; return null; }
      if (y < 600) { const a = Math.abs(((x + 32) % 128) - 64) / 64, b = Math.abs(((y - 380) % 110) - 55) / 55, k = a + b; return k < .3 ? GD : k < .5 ? null : k < .72 ? RD : k > 1.28 && k < 1.5 ? BN : null; }
      if (y < 960) { const v = y - 780, d = Math.hypot(u, v), a = Math.atan2(v, u), pt = Math.abs(Math.cos(a * 4)), R = 70 + 92 * Math.pow(pt, 1.6); if (d < 26) return GD; if (d < 44) return null; if (d < R) return d > R - 24 ? BN : RD; const e = Math.abs(Math.abs(u) - 256) + Math.abs(v) * .8; if (e < 62) return e < 26 ? RD : e > 44 ? BN : null; if (Math.abs(y - 614) < 6 || Math.abs(y - 946) < 6) return GD; return null; }
      if (y < 1090) return Math.abs(y - 1010 - zig(50)) < 9 ? BN : Math.abs(y - 1036 - zig(50)) < 7 ? RD : null;
      return y < 1104 ? BN : y < 1130 ? RD : y > 1130 + zig(62, 64) ? BN : null; };
    fill(c, [[-20, 0], [W + 200, 0], [W + 200, H], [-20, H]], '#0c0918');
    for (let j = 0; j < H / CH; j++) for (let i = -1; i < (W + 200) / CW; i++) {
      const odd = j % 2, x = i * CW + odd * CW / 2, y = j * CH, wx = ((x + CW / 2) % W + W) % W, k = pick(wx, y + CH / 2), q = hs2(((i + 32) % 32) * 7 + j * 131), col = k ? mix(k, '#120d22', .06 + q * .2) : BASE[Math.floor(q * 3)];
      c.fillStyle = css(col); c.beginPath(); c.moveTo(x + .6, y + CH * .62); c.quadraticCurveTo(x + CW * .5, y - 1, x + CW - .6, y + CH * .38); c.quadraticCurveTo(x + CW * .5, y + CH + 1, x + .6, y + CH * .62); c.fill();
      c.strokeStyle = css(mix(col, '#ffffff', k ? .3 : .16)); c.lineWidth = 1.2; c.beginPath(); c.moveTo(x + 3, y + CH * .46); c.quadraticCurveTo(x + CW * .5, y + 1.6, x + CW - 3, y + CH * .32); c.stroke(); }
  }, 0);
  // what a caught bead is sewn down with: a flower of eight petals, stitched in satin
  sp('rosette', [-92, -92, 92, 92], c => {
    const petal = (a, R, wd, col, lo, n) => { const ca = Math.cos(a), sa = Math.sin(a), at = (u, v) => [(ca * u - sa * v) * Q, (sa * u + ca * v) * Q], w = u => wd * Math.sin(Math.PI * Math.pow(Math.max(0, (u - 22) / (R - 22)), .8)); const rim = []; for (let i = 0; i <= 14; i++) { const u = lerp(22, R, i / 14); rim.push(at(u, w(u))); } for (let i = 14; i >= 0; i--) { const u = lerp(22, R, i / 14); rim.push(at(u, -w(u))); } fill(c, rim, '#120c20'); for (let i = 1; i < n; i++) { const u = lerp(22, R, i / n), v = w(u); for (const s of [-1, 1]) { ink(c, [at(u - 3, 0), at(u + v * .45, s * v)], 27, { t0: 0, t1: .12, seed: i }); ink(c, [at(u - 3, 0), at(u + v * .43, s * v * .96)], 17, { col: mix(col, lo, hs2(i + s * 9 + a * 5) * .8), t0: 0, t1: .12, seed: i }); } } ink(c, [at(24, 0), at(R - 4, 0)], 9, { col: lo, t0: .2, t1: .6 }); };
    for (let i = 0; i < 8; i++) petal((i + .5) * .7854, 74, 11, '#e8dfcf', '#a99db8', 15); for (let i = 0; i < 8; i++) petal(i * .7854, 86, 14, '#e0344a', '#8c1a30', 17);
    for (let i = 0; i < 16; i++) { const a = i * .3927 + .196; bead(c, Math.cos(a) * 88 * Q * (i % 2 ? .86 : .96), Math.sin(a) * 88 * Q * (i % 2 ? .86 : .96), 11, BR, 4); }
    const o = ell(0, 0, 21 * Q, 21 * Q); ink(c, [...o, o[0]], 17, { t0: 0, t1: 0 }); ink(c, [...o, o[0]], 9, { col: '#ffcf72', t0: 0, t1: 0 });
  });
  // the heddle bar she catches when her own thread is gone
  sp('bar', [-190, -12, 190, 12], c => { G(c, tube(M([[-184, 0], [184, 0]]), u => (Math.abs(u - .5) > .46 ? 10 : 6.4) * Q), K.DARKWOOD.map(q => mix(q, '#3a3348', .4)), { seed: 5, w: 11, size: 17, ang: 0, sh: 0, tone: (x, y) => .66 - y / 90 }); for (const k of [-1, 1]) for (let i = 0; i < 5; i++) { const x = k * (150 + i * 4.6) * Q; yarn(c, spline([[x - 4, -34], [x + 6, 0], [x - 4, 34]]), 19, '#e8e2d6', { seed: i }); } for (let i = -5; i <= 5; i++) ink(c, M([[i * 24, -5.6], [i * 24 + 1, 5.6]]), 6, { a: .6 }); });
  sp('post', [-34, -300, 34, 0], c => { const s = tube(M([[0, 0], [0, -150], [0, -300]]), u => (u < .05 || u > .95 ? 28 : u < .1 || u > .9 ? 20 : 23 + Math.sin(u * 6.283 * 3) * 3) * Q); G(c, s, ['#0a0a0f', '#1d1c26', '#383644', '#625f70', '#a39fac'], { seed: 5, w: 13, size: 30, ang: 1.57, sh: .3, tone: x => .55 - x / 330 }); for (const y of [-22, -40, -150, -262, -280]) { ink(c, spline(M([[-24, y - 3], [0, y + 3], [24, y - 3]])), 8, { a: .85, t0: 0, t1: 0 }); } for (let i = 0; i < 12; i++) yarn(c, spline(M([[-27, -120 - i * 5.4], [0, -114 - i * 5.4], [27, -120 - i * 5.4]])), 26, i % 5 === 2 ? '#8a8494' : '#d8d1c4', { seed: i, lo: .6 }); K.hi(c, M([[-15, -60], [-17, -100]]), 7, '#c9c4d0', .6); });
  // the new Strand, still on the loom: every bead in its place but one
  sp('cloth', [-222, -6, 222, 92], c => {
    const s = K.poly(M([[-220, 0], [220, 0], [220, 74], [-220, 74]]), 4, 2, 60); fill(c, s, '#15121f'); clipTo(c, s, () => { for (let k = 0; k < 9; k++) for (let i = 0; i < 56; i++) { const x = -224 + i * 8, y = 4 + k * 8.2; ink(c, M([[x, y + 5], [x + 4, y - 1], [x + 8, y + 5]]), 9, { col: ['#2b2540', '#3d3658', '#231e36'][(k + (i >> 1)) % 3], t0: 0, t1: 0 }); } for (const y of [5, 69]) ink(c, M([[-222, y], [222, y]]), 13, { col: '#c9c3d4', t0: 0, t1: 0 }); }); outline(c, s, 11);
    const at = u => [lerp(-205, 205, u) * Q, (22 + Math.sin(u * Math.PI) * 26) * Q]; yarn(c, spline([...Array(18)].map((_, i) => at(i / 17))), 15, RED, { seed: 3 }); for (let i = 0; i < 27; i++) { const [x, y] = at((i + .5) / 27), big = [2, 6, 10, 16, 20, 24].includes(i); if (i === 13) { const o = ell(x, y, 34, 34); fill(c, o, '#15121f'); ink(c, [...o, o[0]], 13, { closed: true }); ink(c, [...o, o[0]], 7, { closed: true, col: '#ffd479' }); continue; } bead(c, x, y, big ? 38 : 21, big ? [PEARL, K.FIRE, K.GLASS, BR, K.MOSS, K.BLUE][[2, 6, 10, 16, 20, 24].indexOf(i)] : PEARL, big ? 9 : 6); }
    const r = Rng(9); for (let i = 0; i < 70; i++) { const x = -218 + i * 6.3, L = r.r(8, 17); ink(c, M([[x, 74], [x + r.r(-2, 2), 74 + L]]), 6, { col: '#d8d1c4', t0: 0 }); }
  });

  // ================================================================= the loom that works by itself
  // the beam she walks under: repeats every 440. Its underside is at 0
  sp('beam', [-221, -56, 221, 22], c => {
    const W = K.DARKWOOD.map(q => mix(q, '#2c2640', .45)); G(c, K.poly(M([[-224, -40], [224, -40], [224, 0], [-224, 0]]), 5, 3, 90), W, { seed: 12, w: 13, size: 24, ang: 0, sh: .25, tone: (x, y) => .3 - y / 420 });
    for (const y of [-31, -20, -9]) ink(c, spline(M([[-222, y], [-90, y + 2], [60, y - 2], [222, y]])), 6, { a: .55, t0: 0, t1: 0 });
    for (const X of [-165, -55, 55, 165]) { G(c, S(M([[X - 13, -45], [X + 13, -45], [X + 14, 5], [X - 14, 5]])), BR.slice(0, 5), { cyl: 1, w: 10, size: 12, ang: 1.57 }); fill(c, blob(X * Q, -20 * Q, 17, 17, 9, .06), INK); }
    for (let i = 0; i < 22; i++) { const x = (-210 + i * 20) * Q; if ([1, 2, 7, 8, 13, 18].includes(i)) continue; yarn(c, spline([[x - 5, -42 * Q], [x + 8, -20 * Q], [x - 4, 5 * Q]]), 17, i % 5 === 4 ? RED : '#c9c2b4', { seed: i, lo: .55 }); }
  });
  // a heddle: a frame of wires she lifts and drops. Its top edge is at 0
  sp('heddle', [-104, -14, 104, 100], c => {
    for (let i = 0; i < 17; i++) { const x = -84 + i * 10.5; ink(c, M([[x, 8], [x, 76]]), 9, { t0: 0, t1: 0 }); ink(c, M([[x, 8], [x, 76]]), 4, { col: '#c9cde2', t0: 0, t1: 0 }); fill(c, ell(x * Q, (40 + (i % 2) * 5) * Q, 8, 15), INK); ink(c, [...ell(x * Q, (40 + (i % 2) * 5) * Q, 8, 15)], 4, { closed: true, col: '#e0e4f0' }); }
    const rail = (y, h, seed) => G(c, K.poly(M([[-96, y], [96, y], [96, y + h], [-96, y + h]]), 4, 2, 40), IVO, { seed, w: 12, size: 16, ang: 0, base: .72, sh: .25 }); rail(74, 10, 5); rail(0, 14, 3); for (let i = 0; i < 26; i++) { const x = -92 + i * 7.4; ink(c, M([[x, 10], [x + 3, 5], [x + 6, 10]]), 7, { col: i % 6 === 3 ? RED : '#5c4f84', t0: .15, t1: .15 }); }
    for (const X of [-90, 90]) { G(c, S(M([[X - 6, -5], [X + 6, -5], [X + 7, 88], [X - 7, 88]])), BR.slice(0, 5), { cyl: 1, w: 9, size: 10, ang: 1.57 }); } K.hi(c, M([[-78, 2.6], [0, 2], [70, 2.6]]), 7);
  });
  // the reed: a wall of steel teeth that beats the cloth home. One 50 px length of it, teeth to the right
  sp('comb', [-26, -26, 46, 26], c => {
    for (const y of [-19, -6, 7, 20]) { const s = M([[-6, y - 4.6], [24, y - 3], [44, y], [24, y + 3], [-6, y + 4.6]]); G(c, s, SIL, { seed: y + 30, w: 10, size: 9, ang: 0, tone: (x, Y) => .85 - (Y / Q - y) / 11 }); K.hi(c, M([[2, y - 1.6], [28, y - .8]]), 4); }
    G(c, M([[-22, -26], [-2, -26], [-2, 26], [-22, 26]]), K.DARKWOOD.map(q => mix(q, '#3a3348', .3)), { seed: 6, w: 11, size: 17, ang: 1.57, sh: .2, tone: x => .6 - x / 260 }); ink(c, M([[-12, -26], [-12, 26]]), 7, { col: RED, t0: 0, t1: 0 });
  });
  sp('combend', [-36, -16, 54, 16], c => { G(c, S(M([[-26, -9], [30, -9], [44, 0], [30, 9], [-26, 9]])), BR.slice(0, 5), { seed: 3, w: 12, size: 13, ang: 0 }); for (const x of [-14, 4]) fill(c, blob(x * Q, 0, 13, 13, 9, .06), INK); });
  // where all her threads meet: the one place to cut
  sp('knot', [-46, -44, 46, 60], c => {
    for (let i = 0; i < 5; i++) { const a = [-1, -.45, .1, .5, 1][i]; yarn(c, spline(M([[a * 14, 12], [a * 24, 34], [a * 20 + (i % 2 ? 5 : -5), 50 + i % 3 * 3]])), 19, i % 2 ? DRED : RED, { seed: i }); }
    fill(c, blob(0, 0, 30 * Q, 28 * Q, 14, .05), '#3a0510'); const r = Rng(4); for (let i = 0; i < 15; i++) { const a = i * 2.4, b = a + 2.5 + r.r(-.3, .3), k = 28 - i % 3 * 2; yarn(c, spline(M([[Math.cos(a) * k, Math.sin(a) * k], [r.r(-10, 10), r.r(-10, 10)], [Math.cos(b) * k, Math.sin(b) * k]])), 31, [RED, '#e8404c', DRED][i % 3], { seed: i, edge: 1 }); }
    K.hi(c, M([[-20, -10], [-12, -21], [2, -25]]), 9, '#ffc4b8');
  });

  // ================================================================= the puppet. at(x, y): game pixels from the middle of the body
  const R = [], at = (n, x, y, o = {}) => R.push({ art: `${B}.${n}`, x: +(x / 32).toFixed(3), y: +((85 - y) / 32).toFixed(3), m: 'none', ...o });
  const arm = (i, s, parts) => { const sx = s * (40 + i * 5), sy = -44 + i * 20, a = [-1, -.4, .28, .85][i], dir = s > 0 ? -a * 57.3 : 180 + a * 57.3; for (const p of parts) { const d = p === 'up' ? 0 : p === 'fore' ? 130 : p === 'hand' ? 258 : 300; at(p, sx + Math.cos(a) * s * d, sy + Math.sin(a) * d, { r: +dir.toFixed(1), k: .9 }); } };
  // order matters: Weaver.cs finds the parts by their place in this list
  for (const [i, s] of [[0, -1], [0, 1], [2, -1], [2, 1]]) arm(i, s, ['up', 'fore', 'hand', 'pin']);                                 // 0-15 the far arms
  at('tear.glow', 0, -36); at('sac', 0, -36); at('tear', 0, -36);                                                                    // 16-18
  for (const [i, s] of [[1, -1], [1, 1], [3, -1], [3, 1]]) arm(i, s, ['up']);                                                        // 19-22 the near arms, above the elbow
  for (let i = -5; i <= 5; i++) at(i === 0 ? 'ray1' : i % 2 ? 'ray3' : 'ray2', 0, -26, { r: -i * 15 });                               // 23-33
  at('reed', 0, -26); at('skirt', 0, 84);                                                                                           // 34-35
  for (const [n, x] of [['tail1', -60], ['tail2', -30], ['tail3', 4], ['tail2', 34], ['tail1', 62]]) at(n, x, 118);                  // 36-40
  at('mantle', 0, 0); at('drape', -66, -44); at('drape', 66, -44, { f: 1 }); at('hood', 0, -8);                                      // 41-44
  at('maw', 0, 40); at('jaw', 0, 38); at('mask', 0, -6); at('wake', 0, -10); at('eyes.glow', 0, -10); at('sew', 0, -10); at('crack', 0, -6); at('weep', -21, -8); at('weep', 21, -8, { f: 1 }); at('seam', 0, 34);   // 45-54
  for (const [i, s] of [[1, -1], [1, 1], [3, -1], [3, 1]]) arm(i, s, ['fore', 'hand', 'pin']);                                       // 55-66
  rig(B, R);

  // ================================================================= her likeness, for the Hall
  sprite('face/weaver', 300, 300, 200, .5, .5, c => {
    const s = ell(150, 150, 140, 140); fill(c, s, '#0b0815'); c.save(); trace(c, s); c.closePath(); c.clip(); const d = (n, x, y, k, r = 0) => { const q = SPR[`${B}.${n}`], im = draw(`${B}.${n}`); c.save(); c.translate(x, y); c.rotate(r); c.scale(k, k); c.drawImage(im, -q.px * q.w, -(1 - q.py) * q.h); c.restore(); };
    const g = c.createRadialGradient(150, 130, 20, 150, 150, 150); g.addColorStop(0, '#6a5c94'); g.addColorStop(1, '#171028'); c.fillStyle = g; c.fillRect(0, 0, 300, 300); const k = .34; for (let i = -5; i <= 5; i++) d(i === 0 ? 'ray1' : i % 2 ? 'ray3' : 'ray2', 150, 150, k * .82, i * .262); d('reed', 150, 150, k * .92); d('mantle', 150, 190, k); d('hood', 150, 160, k); d('jaw', 150, 160 + 45 * Q * k, k); d('mask', 150, 162, k); d('sew', 150, 162 - 5 * Q * k, k); d('seam', 150, 162 + 40 * Q * k, k); c.restore(); outline(c, s, 7);
  });
}
