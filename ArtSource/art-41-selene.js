// Selene, the Unstrung Moon: a great satin pincushion of a moon, crowned with pearl-headed pins, wearing the night as a mantle, coming apart into silver thread.
// Everything is drawn round (0,0) = the middle of the moon, y down, 180 px to the unit. R is her rim.
{
  const K = window.K20, { S, G, ell, poly } = K, B = 'boss/selene', P = 180, R = 742, CY = 675, TAU = 6.2832;
  const SATIN = ['#454b86', '#7f88bd', '#b9c1e0', '#e6e5ea', '#fbf4e4', '#fffdf6'], NIGHT = ['#080a20', '#121840', '#212c66', '#3c4c96', '#7488cc', '#b9c8f0'], SILVER = ['#2b3262', '#66709f', '#a9b4d4', '#dfe5f2', '#ffffff'], PEARL = ['#6a6a9a', '#aeb2d2', '#e6e2ea', '#fff6e8', '#ffffff'], ROSE = ['#3a1a40', '#74345c', '#b06080', '#dc97a2', '#f8cfc4'], GOLD = ['#5a4150', '#a5805f', '#dcb878', '#f8e3a8', '#fffbe6'], RED = K.RED;
  const at = (a, r) => [Math.cos(a) * r, Math.sin(a) * r], arc = (r, a0, a1, n = 40) => [...Array(n + 1)].map((_, i) => at(lerp(a0, a1, i / n), r));
  const star = (c, x, y, r, col = '#eef2ff', a = 1) => { for (const [an, k] of [[0, 1], [1.571, 1], [.785, .5], [2.356, .5]]) ink(c, [[x - Math.cos(an) * r * k, y - Math.sin(an) * r * k], [x, y], [x + Math.cos(an) * r * k, y + Math.sin(an) * r * k]], r * .34, { col, a, t0: .5, t1: .5, wob: .05, min: .05 }); };
  const pearl = (c, x, y, r, cols = PEARL) => { const b = blob(x, y, r, r, 16, .01, 2); G(c, b, cols, { round: 1, w: Math.max(3.5, r * .17), size: r * .5, sh: .3 }); K.hi(c, [[x - r * .55, y - r * .15], [x - r * .4, y - r * .5], [x - r * .05, y - r * .64]], r * .2); };
  const crescent = (r, k = .42, j = .8) => { const o = []; for (let i = 0; i <= 30; i++) o.push(at(lerp(-2.05, 2.05, i / 30), r)); const q = []; for (let i = 0; i <= 30; i++) { const a = lerp(2.3, -2.3, i / 30); q.push([Math.cos(a) * r * j - r * k, Math.sin(a) * r * j]); } return [...o, ...q.filter(p => p[0] > Math.cos(2.05) * r && Math.hypot(...p) < r * 1.01)]; };

  // ---------------------------------------------------------------- the disc
  const disc = c => {
    const rim = arc(R, 0, TAU, 160).slice(0, -1), tang = (x, y) => Math.atan2(y, x) + 1.57;
    G(c, rim, SATIN, { size: 62, w: 0, sh: 0, flow: (x, y) => tang(x + 170, y + 220), tone: (x, y) => { const d = Math.hypot(x / R + .28, y / R + .34); return 1.0 - d * .34 + Math.sin(d * 15) * .025; }, n: .1, layers: 3 });
    clipTo(c, rim, () => {
      // seas and craters: patches of paler silk sewn on by hand
      const sea = (x, y, rx, ry, rot, seed) => { const s = ell(x, y, rx, ry, rot, 14, .07, seed); G(c, s, ['#7f88bd', '#a3add4', '#c6cde6', '#dfe2ee'], { size: 40, w: 0, sh: .12, seed, flow: (X, Y) => tang(X, Y) }); ink(c, [...s, s[0]], 5, { col: '#5b6398', closed: true, a: .75 }); const q = ell(x, y, rx + 10, ry + 10, rot, 14, .07, seed); for (let i = 0; i < q.length; i += 11) { const [a, b] = q[i], d = Math.hypot(a - x, b - y); ink(c, [[a - (a - x) / d * 24, b - (b - y) / d * 24], [a + (a - x) / d * 5, b + (b - y) / d * 5]], 5, { col: '#6a73a8', t0: .2, t1: .2, a: .9 }); } };
      sea(-505, 175, 118, 92, .5, 3); sea(-395, 395, 84, 66, -.3, 5); sea(470, -330, 105, 76, .7, 7); sea(-560, -190, 70, 92, .1, 9); sea(330, 470, 100, 70, -.4, 11);
      // the dark limb
      const lim = (x, y) => clamp((Math.hypot(x + 150, y + 165) - R * .93) / 190);
      c.save(); c.beginPath(); c.rect(-R, -R, R * 2, R * 2); c.moveTo(-150 + R * .97, -165); c.arc(-150, -165, R * .97, 0, TAU, true); c.clip(); c.fillStyle = 'rgba(58,60,122,.42)'; c.fillRect(-R, -R, R * 2, R * 2); c.restore();
      hatch(c, rim, { ang: 2.36, gap: 17, len: 70, w: 5, col: '#262c60', a: .62, where: lim });
      // moon phases embroidered over her brow
      for (let i = 0; i < 7; i++) { const a = -1.571 + (i - 3) * .265, [x, y] = at(a, R * .805), r = i === 3 ? 0 : 35 - Math.abs(i - 3) * 2; if (!r) continue; const o = ell(x, y, r, r), sd = i < 3 ? -1 : 1, k = Math.abs(i - 3); fill(c, o, '#2a3470'); clipTo(c, o, () => { const f = [0, .5, 1.05, 1.62][k]; fill(c, ell(x + sd * r * f, y, r * 1.04, r * 1.04), '#fff6e0'); }); outline(c, o, 6); ink(c, [...ell(x, y, r + 11, r + 11), [x + r + 11, y]], 3.4, { col: '#5b6398', closed: true, a: .8 }); }
      for (let i = 0; i < 8; i++) { const [x, y] = at(-1.571 + (i - 3.5) * .265, R * .82); if (Math.abs(i - 3.5) > .6) star(c, x, y, 13, '#4a5596'); }
    });
    // the thread she is wound with, at the rim
    for (let k = 1; k >= 0; k--) yarn(c, arc(R - 13 - k * 30, -.4, TAU - .4, 260), 31, k ? '#98a3cc' : '#cdd5ec', { seed: k + 3, lo: .42, hi: .6, edge: k ? .5 : .7 });
    outline(c, arc(R + 3, 0, TAU, 200), 17, { seed: 4 });
    ink(c, arc(R - 66, 2.7, 4.6, 50), 9, { col: '#ffffff', a: .75 });
  };
  const almond = [[-178, 26], [-112, -56], [-14, -100], [88, -74], [176, 4], [100, 66], [6, 88], [-98, 74]];
  // drawn for her right eye (on the left of the page); the other is its mirror. Outer corner left.
  const eye = c => { const e = ell(0, 0, 84, 108, 0, 30); fill(c, e, '#0a0c26'); outline(c, e, 11); };
  const iris = c => fill(c, ell(0, 0, 46, 64, 0, 24), '#fffbe6');
  const lid = c => ink(c, spline([[-118, -34], [-70, 18], [0, 38], [70, 18], [118, -34]]), 26, { col: '#1c2456', t0: .2, t1: .2 });
  const brow = c => {};
  const lips = c => {};
  const mouth = c => { const o = ell(0, 0, 58, 78, 0, 28); fill(c, o, '#070616'); outline(c, o, 11); };
  const seam = c => { ink(c, spline([[-4, -92], [6, -30], [-5, 30], [3, 92]]), 11, { col: '#39407c' }); for (let i = 0; i < 6; i++) yarn(c, [[-25, -72 + i * 29], [24, -80 + i * 29]], 9, '#8d99cc', { seed: i, t0: .2, t1: .2 }); };
  const third = c => { const e = S([[0, -128], [44, -62], [60, 0], [44, 62], [0, 128], [-44, 62], [-60, 0], [-44, -62]]); G(c, e, GOLD, { size: 16, w: 10, base: .8 }); const q = S([[0, -98], [28, -46], [40, 0], [28, 46], [0, 98], [-28, 46], [-40, 0], [-28, -46]]); fill(c, q, '#0b0c28'); star(c, 0, 0, 86, '#fff8dc'); fill(c, ell(0, 0, 23, 23), '#ffffff'); outline(c, q, 7); };
  const tear = c => { yarn(c, spline([[0, 0], [10, 70], [-6, 150], [4, 236]]), 15, '#e6ecfa', { t0: .2, lo: .35 }); G(c, S([[4, 222], [30, 286], [26, 318], [4, 332], [-20, 318], [-24, 286]]), PEARL, { round: 1, size: 12, w: 8, sh: .2 }); K.hi(c, [[-8, 292], [-6, 274]], 6); };
  // ---- breaking
  const tuft = (c, x, y, r0, seed) => { const r = Rng(seed), o = []; for (let i = 0; i < 6; i++) { const a = r.r(0, TAU), d = r0 * r.r(.2, .75); o.push([x + Math.cos(a) * d, y + Math.sin(a) * d * .8, r0 * r.r(.42, .68)]); } for (const [X, Y, q] of o) fill(c, blob(X, Y, q + 5, q + 5, 9, .08, seed + X), INK); for (const [X, Y, q] of o) fill(c, blob(X, Y, q, q, 9, .08, seed + X), '#dfe5f6'); for (const [X, Y, q] of o) { fill(c, blob(X - q * .18, Y - q * .2, q * .66, q * .6, 9, .1, seed + Y), '#ffffff'); K.line(c, [[X - q * .5, Y + q * .5], [X, Y + q * .72], [X + q * .55, Y + q * .4]], 5, { col: '#9aa5d2', a: .8 }); } };
  const ragged = (path, w, seed) => { const r = Rng(seed), d = [], l = [], q = []; for (let i = 0; i < path.length - 1; i++) { const [a, b] = [path[i], path[i + 1]], n = Math.max(2, Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 26)); for (let k = 0; k < n; k++) d.push([lerp(a[0], b[0], k / n) + r.r(-7, 7), lerp(a[1], b[1], k / n) + r.r(-7, 7)]); } d.push(path[path.length - 1]); for (let i = 0; i < d.length; i++) { const A = d[Math.max(0, i - 1)], D = d[Math.min(d.length - 1, i + 1)], L = Math.hypot(D[0] - A[0], D[1] - A[1]) || 1, nx = -(D[1] - A[1]) / L, ny = (D[0] - A[0]) / L, u = i / (d.length - 1), k = w * (1 - Math.pow(u, 1.4)); l.push([d[i][0] + nx * k * r.r(.55, 1.15), d[i][1] + ny * k * r.r(.55, 1.15)]); q.push([d[i][0] - nx * k * r.r(.55, 1.15), d[i][1] - ny * k * r.r(.55, 1.15)]); } return [...l, ...q.reverse()]; };
  const rips = (c, all) => { for (const [e, col] of [[21, INK], [12, '#c4cce6'], [3, INK]]) for (const [p, w, sd] of all) fill(c, ragged(p, w + e, sd), col); for (const [p, w, sd] of all) paint(c, ragged(p, w, sd), { cols: ['#04030f', '#0c0926', '#1b1348', '#3b2a7c'], size: 22, seed: 3, tone: (x, y) => .28 + (n2(x / 40, y / 40) - .5) * .7, flow: () => 1.2 }); };
  const cross = (c, L) => { for (const [a, b, m] of L) yarn(c, spline([a, [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + m], b]), 11, '#e3e9f8', { t0: .1, t1: .1, seed: a[0] }); };
  const crack1 = c => { rips(c, [[[[244, -700], [200, -600], [250, -510], [190, -410], [222, -300]], 34, 3]]); cross(c, [[[176, -640], [276, -610], 14], [[190, -520], [292, -500], 16], [[164, -430], [246, -400], 12]]); tuft(c, 178, -566, 30, 4); tuft(c, 262, -452, 28, 6); };
  const crack2 = c => {
    rips(c, [[[[244, -700], [178, -585], [262, -470], [190, -330], [330, -215], [262, -60], [366, 90], [306, 236], [410, 400], [372, 540]], 58, 5], [[[190, -330], [70, -292], [-20, -352], [-130, -326]], 22, 6], [[[310, -200], [440, -214], [540, -130], [660, -156]], 32, 7], [[[360, 90], [490, 64], [590, 160]], 26, 8], [[[310, 240], [200, 306], [150, 430]], 24, 9]]);
    cross(c, [[[140, -560], [286, -510], 20], [[170, -400], [300, -350], 26], [[226, -160], [372, -120], 22], [[250, 30], [420, 20], 30], [[280, 150], [400, 220], 20], [[310, 340], [450, 300], 26]]); for (const [x, y, q, k] of [[196, -640, 34, 11], [238, -440, 38, 12], [330, -262, 36, 13], [246, -92, 34, 14], [380, 60, 36, 15], [288, 262, 34, 16], [418, 430, 36, 17], [470, -186, 24, 19]]) tuft(c, x, y, q, k); };
  // a mouthful gone from her rim
  const bite = (n, a, r, seed) => ({ n, b: (([x, y]) => [x - r - 90, y - r - 80, x + r + 90, y + r + 130])(at(a, R + 6)), p: at(a, R + 6), d: c => { const [x, y] = at(a, R + 6), q = Rng(seed), s = poly([...Array(15)].map((_, i) => { const t = i / 15 * TAU, k = i % 2 ? .82 : 1.06; return [x + Math.cos(t) * r * k * q.r(.9, 1.1), y + Math.sin(t) * r * k * q.r(.9, 1.1)]; }), seed, 3); ink(c, [...s, s[0]], 26, { closed: true }); fill(c, s, '#0c1130'); paint(c, s, { cols: NIGHT.slice(0, 4), size: 24, seed, tone: () => .25 }); for (let i = 0; i < 7; i++) { const t = a + 3.14 + (i / 6 - .5) * 2.7, [dx, dy] = at(t, r * .93); tuft(c, x + dx, y + dy, r * q.r(.2, .32), seed * 9 + i); } for (let i = 0; i < 3; i++) { const [dx, dy] = at(a + 3.14 + (i - 1) * .8, r * .8), L = q.r(90, 170); yarn(c, spline([[x + dx, y + dy], [x + dx * .8 + 8, y + dy + L * .4], [x + dx * .7 - 10, y + dy + L]]), 11, '#d3dbf0', { t1: .5, seed: i }); } } });

  // ---------------------------------------------------------------- what she wears
  const mantle = c => {
    const n = 26, s = []; for (let i = 0; i < n; i++) { const a = -Math.PI + (i / (n - 1)) * Math.PI * 1.36 - .565, r = R * 1.135 + (i % 2 ? 26 : -4); s.push(at(a, r)); } const top = spline(s), all = [...top, [520, 560], [0, 700], [-520, 560]];
    G(c, all, NIGHT, { size: 58, w: 15, sh: 0, seed: 5, flow: (x, y) => Math.atan2(y, x), tone: (x, y) => .3 + Math.sin(Math.atan2(y, x) * 26) * .16 - x / R * .1 - Math.hypot(x, y) / R * .06, n: .1 });
    for (let i = 1; i < n - 1; i += 2) { const [x, y] = s[i], k = .955; pearl(c, x * k, y * k, 17); } const r = Rng(6);
    yarn(c, spline(s.map(([x, y]) => [x * .915, y * .915])), 13, '#aeb9dc', { lo: .4 });
  };
  // half of the hanging night: pivot where it is pinned to her side, falls straight down
  const drape = c => {
    const s = S([[-110, -120], [40, -150], [190, -60], [236, 160], [228, 420], [262, 640], [240, 860], [190, 1010], [150, 880], [118, 1090], [66, 930], [30, 1130], [-14, 940], [-60, 1060], [-92, 880], [-140, 960], [-160, 700], [-120, 420], [-150, 160]]);
    G(c, s, NIGHT, { size: 46, w: 14, sh: .3, seed: 8, flow: (x, y) => 1.57 + Math.sin(y / 260) * .16, tone: (x, y) => .34 + Math.sin(x / 27 + Math.sin(y / 210) * 1.5) * .24 - y / 1100 * .12, n: .1, in: () => { const r = Rng(4); for (let i = 0; i < 5; i++) K.line(c, [[-90 + i * 66, -100], [-108 + i * 74, 300], [-96 + i * 70, 640], [-112 + i * 78, 1000]], 8, { col: '#05061a', a: .75 }); for (let i = 0; i < 17; i++) star(c, r.r(-120, 220), 40 + i * 52 + r.r(-20, 20), r.r(9, 20), i % 4 ? '#c6d4ff' : '#ffeec0', .95); } });
    for (let i = 0; i < 9; i++) { const x = -130 + i * 44, y = 930 + [40, 60, 120, 40, 150, 100, 40, 70, 30][i]; yarn(c, spline([[x, y - 60], [x + 8, y], [x - 8, y + 70 + (i % 3) * 24]]), 10, i % 3 ? '#7f8ec8' : '#d6def4', { t1: .5, seed: i }); }
  };
  const pin = (L, head) => c => { G(c, [[-10, 0], [-7, -L + 50], [7, -L + 50], [10, 0]], K.STEEL, { cyl: 1, w: 8, ang: 1.57, size: 12, sh: 0 }); K.hi(c, [[-3, -60], [-3, -L * .7]], 4); if (head === 'moon') { c.save(); c.translate(0, -L - 86); c.rotate(1.571); const q = crescent(118, .4, .8); G(c, q, GOLD, { round: 1, w: 12, size: 26 }); c.restore(); pearl(c, 0, -L + 50, 30); star(c, 0, -L - 96, 52, '#fff6d8'); } else { pearl(c, 0, -L, head, head > 40 ? PEARL : ['#2a3470', '#4a5cae', '#8ba2e4', '#dbe6ff', '#ffffff']); G(c, ell(0, -L + head + 8, 22, 11), GOLD, { size: 8, w: 6 }); } };
  // the broken necklace: red thread, pearls, and an end where the last bead should be
  const neck = c => { const p = spline([[0, 0], [60, 96], [150, 172], [262, 216], [350, 226]]); yarn(c, spline([[0, -20], [60, 96], [150, 172], [262, 216], [350, 226], [372, 250], [360, 300], [378, 344]]), 13, RED, { t1: .25 }); for (const [u, r] of [[.1, 24], [.27, 28], [.45, 32], [.64, 36], [.84, 41]]) { const [x, y] = p[Math.floor(u * (p.length - 1))]; pearl(c, x, y, r); } };
  const rayed = (r, col, a) => c => { glow(c, 0, 0, r, col, a); };
  const PINS = [[-78, 0], [-63, 1], [-49, 0], [-36, 1], [-24, 0], [-12, 1], [0, 2], [12, 1], [24, 0], [36, 1], [49, 0], [63, 1], [78, 0]].map(([d, k]) => { const a = -1.571 + d / 57.3, [x, y] = at(a, R * .9); return { use: `${B}.${['pin', 'pinb', 'pinm'][k]}`, p: [0, 0], at: [x, y], r: -d }; });
  const put = q => ({ ...q, at: q.at || q.p }), E = 285, EY = -34, U = (n, b, p, d, o = {}) => ({ n, b, p, d, ...o });
  const eyes = (n, b, p, d, x, y, r) => [{ n, b, p, d, at: [-x, y], r }, { use: `${B}.${n}`, p, at: [x, y], r: -r, f: 1 }];
  const list = [
    ...PINS.slice(0, 6), ...PINS.slice(7).reverse(), PINS[6],
    U('mantle', [-880, -880, 880, 720], [0, 0], mantle),
    U('drape', [-190, -170, 290, 1240], [0, 0], drape, { at: [R * .7, 60] }), { use: B + '.drape', p: [0, 0], at: [-R * .7, 60], f: 1 },
    U('neck', [-50, -40, 420, 370], [0, 0], neck, { at: [-R * .56, R * .84] }), { use: B + '.neck', p: [0, 0], at: [R * .56, R * .84], f: 1 },
    U('disc', [-R - 14, -R - 14, R + 14, R + 14], [0, 0], disc, { g: 5 }),
    bite('bite1', -2.62, 104, 3), bite('bite2', .72, 118, 5), bite('bite3', 2.42, 90, 8), bite('bite4', -.36, 84, 12), bite('bite0', -1.236, 62, 15),
    U('seam', [-36, -110, 36, 110], [0, 0], seam, { at: [0, -400] }),
    ...eyes('eye', [-196, -118, 196, 106], [0, 0], eye, E, EY, 7),
    U('iris.glow', [-170, -170, 170, 170], [0, 0], rayed(168, '#a9c8ff', .85), { at: [-E, EY] }), { use: B + '.iris.glow', p: [0, 0], at: [E, EY] },
    U('iris', [-76, -76, 76, 76], [0, 0], iris, { at: [-E, EY] }), { use: B + '.iris', p: [0, 0], at: [E, EY] },
    ...eyes('lid', [-262, -146, 206, 204], [0, -112], lid, E - 14, EY - 112, 7),
    ...eyes('brow', [-228, -66, 84, 74], [40, -20], brow, 118, -262, 0),
    U('lips', [-120, -50, 120, 66], [0, 0], lips, { at: [0, 372] }), U('mouth', [-102, -106, 102, 118], [0, 0], mouth, { at: [0, 372] }),
    U('crack1', [120, -744, 330, -270], [220, -716], crack1), U('crack2', [-140, -744, 716, 550], [220, -716], crack2),
    U('third.glow', [-330, -330, 330, 330], [0, 0], rayed(326, '#fff2c8', .8), { at: [0, -400] }), U('third', [-70, -138, 70, 138], [0, 0], third, { at: [0, -400] }),
    U('tear', [-34, -10, 40, 340], [0, 0], tear, { at: [-E - 6, EY + 70] }), { use: B + '.tear', p: [0, 0], at: [E + 6, EY + 70], f: 1 },
  ];
  sprite(B + '.pin', 130, 660, P, .5, 22 / 660, c => { c.translate(65, 638); pin(560, 46)(c); }); sprite(B + '.pinb', 110, 520, P, .5, 22 / 520, c => { c.translate(55, 498); pin(440, 34)(c); }); sprite(B + '.pinm', 290, 860, P, .5, 22 / 860, c => { c.translate(145, 838); pin(600, 'moon')(c); });
  K.cast(B, P, list.map(q => { const a = q.at || q.p; return { ...q, at: [a[0], a[1] - CY] }; }));

  // ---------------------------------------------------------------- her hands: long and pale as she is, a gold thimble on every finger. Fingers point down.
  const F = window.FIG41, FLESH = ['#4a4c86', '#8289bb', '#bfc3dd', '#ece6e6', '#fdf6e8', '#fffefa'];
  const palm = c => { const s = S([[-50, -176], [0, -182], [50, -176], [62, -112], [94, -44], [104, 40], [92, 118], [48, 142], [0, 148], [-48, 142], [-92, 118], [-112, 40], [-100, -30], [-64, -110]]); G(c, s, FLESH, { size: 30, w: 12, sh: .3, flow: (x, y) => 1.57 + x * .002, tone: (x, y) => .86 - (x + 90) / 200 * .42 }); for (const x of [-46, 0, 46]) ink(c, spline([[x * .7, 24], [x * .95, 70], [x * 1.05, 116]]), 7, { col: '#7178ae', a: .8 }); ink(c, spline([[-74, 20], [-40, -20], [-26, -80]]), 7, { col: '#7178ae', a: .7 }); K.hi(c, [[-84, -20], [-94, 36], [-84, 92]], 9); };
  const f1 = c => { const s = S([[-29, -34], [0, -42], [29, -34], [27, 50], [30, 120], [24, 168], [0, 178], [-24, 168], [-30, 120], [-26, 50]]); G(c, s, FLESH, { cyl: 1, size: 18, w: 11, ang: 1.57 }); for (const y of [128, 142]) K.line(c, [[-17, y - 4], [0, y + 4], [17, y - 4]], 5, { col: '#7178ae', a: .8 }); K.hi(c, [[-15, 0], [-15, 60], [-14, 108]], 6); };
  const f2 = c => { const s = S([[-25, -20], [0, -30], [25, -20], [23, 40], [22, 90], [-22, 90], [-23, 40]]); G(c, s, FLESH, { cyl: 1, size: 16, w: 10, ang: 1.57 }); const t = S([[-27, 66], [0, 58], [27, 66], [24, 118], [14, 176], [3, 244], [-4, 244], [-15, 176], [-25, 118]]); G(c, t, GOLD, { size: 13, w: 10, tone: (x, y) => .86 - Math.abs(x / 28 + .4) * .5 - (y - 60) / 900 }); ink(c, spline([[-26, 86], [0, 94], [26, 86]]), 5, { a: .8 }); K.hi(c, [[-12, 108], [-10, 154], [-4, 200]], 5); };
  const cuff = c => { const b = S([[-56, -232], [0, -242], [56, -232], [62, -176], [0, -164], [-62, -176]]); G(c, b, NIGHT, { size: 16, w: 10, base: .5 }); for (const x of [-42, -14, 14, 42]) pearl(c, x, -204, 13); };
  sprite(B + '_hand.palm', 320, 370, P, .5, 170 / 370, c => { c.translate(160, 200); palm(c); }); sprite(B + '_hand.f1', 112, 250, P, .5, 192 / 250, c => { c.translate(56, 58); f1(c); }); sprite(B + '_hand.f2', 104, 300, P, .5, 254 / 300, c => { c.translate(52, 46); f2(c); });
  sprite(B + '_hand.cuff', 390, 250, P, .5, 1 - 262 / 250 + 0, c => { c.translate(195, 262); cuff(c); });
  sprite(B + '_hand.halo', 640, 640, P, .5, .5, c => glow(c, 320, 320, 318, '#dfe8ff', .75));
  // the order the engine counts on: glow, five fingertips, five fingers, palm, cuff (thumb first)
  { const fx = [[-96, 30, -48], [-70, 118, -16], [-24, 138, -5], [24, 138, 5], [70, 118, 16]], o = [{ art: B + '_hand.halo', x: 0, y: 0 }, ]; for (const f of fx) { const a = f[2] / 57.3; o.push({ art: B + '_hand.f2', x: (f[0] + Math.sin(a) * 146) / P, y: -(f[1] + Math.cos(a) * 146) / P, r: f[2] }); } for (const f of fx) o.push({ art: B + '_hand.f1', x: f[0] / P, y: -f[1] / P, r: f[2] }); o.push({ art: B + '_hand.palm', x: 0, y: 0 }, { art: B + '_hand.cuff', x: 0, y: 0 }); rig(B + '_hand', o.map(q => ({ m: 'none', ...q }))); }

  // ---------------------------------------------------------------- the rest of her, which only the fight shows: a pale throat and arms, and a gown that falls until it is night.
  // Cloth hangs from the top of its picture straight down; the game bends it and lets it trail.
  const at110 = (n, w, h, d, g = 5) => sprite(`${B}_gown.${n}`, w, h, 110, .5, 1, c => { c.translate(w / 2, 0); d(c, w, h); }, g), PALE = ['#3c4684', '#7583bd', '#aebadf', '#dfe4f2', '#fbf6ea', '#ffffff'];
  const strew = (c, n, seed, x, y0, y1, r1 = 15) => { const r = Rng(seed); c.save(); c.globalCompositeOperation = 'source-atop'; for (let i = 0; i < n; i++) { const y = lerp(y0, y1, (i + r()) / n); star(c, r.r(-1, 1) * x(y), y, r.r(6, r1), i % 4 ? '#c6d4ff' : '#ffeec0', .95); } c.restore(); };
  // the skirt: two great fronts of night drawn back from an under-skirt of moonlight
  at110('skirt', 1240, 860, (c, W, H) => {
    const half = F.along([62, 96, 150, 212, 280, 352, 430, 512, 590]), out = y => half(y / 800), r = Rng(12);
    const inn = y => 14 + Math.pow(y / 800, 1.15) * 250, under = []; for (let y = 6; y <= 790; y += 16) under.push([-inn(y) - 30, y]); for (let i = 0; i <= 12; i++) { const u = i / 12; under.push([lerp(-inn(790) - 30, inn(790) + 30, u), 800 + (i % 2 ? 30 : -6)]); } for (let y = 790; y >= 6; y -= 16) under.push([inn(y) + 30, y]);
    F.drape(c, K.cw(under), y => -inn(y) - 30, y => inn(y) + 30, PALE, { n: 7, seed: 4, base: .72, amp: .5, right: .34, down: .22, size: 30, w: 0, y0: 0, y1: 800, lw: 6, line: '#39407c', drift: .02, sharp: .14 });
    for (const sd of [1, -1]) {
      const O = y => sd * out(y), I = y => sd * (inn(y) + Math.sin(y / 120 + sd) * 10), a = [], b = []; for (let y = 4; y <= 740; y += 16) { a.push([O(y), y]); b.push([I(y), y]); } const hem = [], N = 9; for (let i = 0; i <= N; i++) { const u = i / N; hem.push([lerp(O(745), I(745), u) + sd * 6, 800 + (i % 2 ? 46 : 0) - Math.sin(u * 3.1) * 14 + r.r(-8, 8)]); }
      const sh = K.cw([...a, ...hem, ...b.reverse()]), L = sd < 0 ? O : I, R_ = sd < 0 ? I : O;
      F.drape(c, sh, L, R_, NIGHT, { n: 5, seed: sd < 0 ? 5 : 9, base: sd < 0 ? .56 : .36, amp: .66, right: .3, down: .22, size: 34, w: 12, y0: 0, y1: 830, lw: 9, drift: .03, sharp: .12 });
      ink(c, b.filter(([, y]) => y > 20), 15, { t0: .1, t1: 0 }); ink(c, b.filter(([, y]) => y > 20), 9, { col: '#dfe5f2', t0: .1, t1: 0 });
      for (let y = 90; y < 760; y += 74) pearl(c, I(y), y, 10 + y / 130);
    }
    strew(c, 26, 7, y => out(y) * .92, 160, 800, 17);
  });
  // a length of train: night with its stars, that runs out into nothing
  for (let k = 0; k < 2; k++) at110('train' + k, 380, 1240, (c, W, H) => {
    const w = F.along([70, 120, 156, 172, 168, 150, 110]), O = y => -w(y / 1200) - n1(y / 160 + k * 9) * 16, I = y => w(y / 1200) + n1(y / 140 + 5 + k) * 16, a = [], b = []; for (let y = 4; y <= 1000; y += 18) { a.push([O(y), y]); b.push([I(y), y]); } const hem = []; for (let i = 0; i < 5; i++) { const u = i / 5; hem.push([lerp(O(1000), I(1000), u + .1), 1200 - [60, 0, 90, 20, 120][(i + k * 2) % 5]], [lerp(O(1000), I(1000), u + .2), 1030]); }
    F.drape(c, K.cw([...a, ...hem, ...b.reverse()]), O, I, NIGHT, { n: 4, seed: 3 + k * 4, base: k ? .52 : .38, amp: .7, right: .25, down: .1, size: 30, w: 11, y0: 0, y1: 1200, lw: 8, drift: .06, sharp: .12 }); strew(c, 17, 3 + k, y => 120, 80, 1100, 18); F.wash(c, 0, 640, 0, 1200, [[0, 'rgba(0,0,0,0)'], [1, 'rgba(0,0,0,1)']], W, H, -W / 2, 0, 'destination-out'); });
  // the wing of a sleeve: its top edge is sewn along the arm from the shoulder to the wrist, and it hangs
  at110('wing', 620, 760, (c, W, H) => {
    const L = y => -290 + y * .06, I = y => 290 - y * .1, top = [], hem = []; for (let x = -290; x <= 290; x += 20) top.push([x, 6]); const N = 9; for (let i = 0; i <= N; i++) { const u = i / N, d = lerp(700, 330, Math.pow(u, .8)); hem.push([lerp(-262, 255, u), d + (i % 2 ? 44 : -40)]); }
    F.drape(c, K.cw([...top, ...hem.reverse()]), L, I, NIGHT, { n: 9, seed: 6, base: .54, amp: .66, right: .1, down: .25, size: 28, w: 11, y0: 0, y1: 720, lw: 8, drift: .03, sharp: .12 }); strew(c, 20, 5, y => 240, 60, 620, 15);
  });
  at110('upper', 170, 330, (c, W, H) => { const w = F.along([56, 60, 52, 46, 50]), sh = K.cw([...[...Array(20)].map((_, i) => [-w(i / 19), 4 + i * 15.6]), ...[...Array(20)].map((_, i) => [w(1 - i / 19), 4 + (19 - i) * 15.6])]); F.drape(c, sh, y => -w(y / 300), y => w(y / 300), NIGHT, { n: 4, seed: 9, base: .62, amp: .6, right: .4, size: 20, w: 11, y0: 0, y1: 300, lw: 7, drift: .08 }); const cf = K.cw(S([[-58, 262], [0, 276], [58, 262], [62, 300], [0, 318], [-62, 300]])); G(c, cf, PALE, { size: 14, w: 9, base: .8 }); for (const x of [-36, 0, 36]) pearl(c, x, 291 + (x ? 0 : 5), 10); });
  // an arm, from the shoulder to the wrist
  at110('arm', 100, 620, (c, W, H) => { const w = F.along([24, 27, 23, 19, 17, 20, 18, 14, 12, 12]), s = K.cw(F.tube([[0, 2], [0, 300], [0, 618]], y => w(y))); paint(c, s, { cols: FLESH, size: 16, seed: 3, tone: (x, y) => .82 - (x + 22) / 44 * .5, flow: () => 1.57, bend: .1 }); outline(c, s, 9, { seed: 2 }); K.hi(c, [[-12, 60], [-13, 200], [-9, 280]], 6); K.hi(c, [[-9, 350], [-10, 450], [-6, 540]], 5); ink(c, spline([[13, 300], [5, 312], [-3, 306]]), 5, { col: '#7178ae' }); });
  // throat, bodice and a short cape; 0,0 is the pit of the throat
  sprite(B + '_gown.bust', 760, 760, 130, .5, 1 - 190 / 760, c => {
    c.translate(380, 190); const nk = S([[-44, -186], [44, -186], [38, -90], [52, -20], [60, 40], [-60, 40], [-52, -20], [-38, -90]]); G(c, nk, FLESH, { size: 24, w: 11, sh: .1, flow: () => 1.5, tone: (x, y) => .8 - (x + 60) / 130 * .4 - (y < -110 ? .3 : 0) });
    const wd = y => lerp(168, 112, smooth(100, 470, y)), bod = K.cw(S([[-170, 60], [0, 40], [170, 60], [164, 200], [136, 330], [114, 460], [112, 548], [0, 566], [-112, 548], [-114, 460], [-136, 330], [-164, 200]])); F.drape(c, bod, y => -wd(y), wd, NIGHT, { n: 6, seed: 3, base: .56, amp: .5, right: .4, down: 0, size: 22, w: 12, y0: 40, y1: 566, lw: 6, drift: 0 });
    const front = K.cw(S([[-44, 60], [44, 60], [36, 260], [28, 440], [22, 560], [-22, 560], [-28, 440], [-36, 260]])); F.drape(c, front, y => -44, y => 44, PALE, { n: 3, seed: 2, base: .74, amp: .4, right: .25, size: 16, w: 8, y0: 60, y1: 560, lw: 4, line: '#39407c', drift: 0 }); for (let y = 250; y < 550; y += 50) pearl(c, 0, y, 12);
    // the cape, pleated from the throat, its hem in points like the mantle's
    for (const sd of [1, -1]) { const cp = [[0, 10], [sd * 60, -6]], out = [[sd * 150, 18], [sd * 232, 66], [sd * 282, 140]]; const hem = []; for (let i = 0; i <= 10; i++) { const u = i / 10, a = lerp(.32, 1.52, u); hem.push([sd * Math.cos(a) * (318 - u * 60), -10 + Math.sin(a) * (300 - u * 40) * (.72 + u * .3) + (i % 2 ? 24 : -6)]); } const sh = K.cw([...spline([...cp, ...out], false, 8), ...spline(hem, false, 6)]);
      paint(c, sh, { cols: NIGHT, size: 24, seed: 4, layers: 3, tone: (x, y) => { const a = Math.atan2(y + 60, Math.abs(x) + 1); return (sd < 0 ? .62 : .4) + Math.sin(a * 26) * .26 - Math.hypot(x, y) / 900; }, flow: (x, y) => Math.atan2(y + 60, x) }); for (let i = 1; i < 10; i++) { const h = hem[i]; ink(c, [[h[0] * .3, 14 + h[1] * .16], [h[0] * .62, h[1] * .56], [h[0] * .93, h[1] * .92]], i % 2 ? 7 : 5, { col: i % 2 ? '#080a20' : '#8fa2de', a: .8, t0: .4, t1: .2 }); } outline(c, sh, 12, { seed: 3 }); ink(c, spline(hem.map(([x, y]) => [x * .92, y * .9]), false, 6), 8, { col: '#dfe5f2', t0: .05, t1: .05 }); for (let i = 1; i <= 9; i += 2) pearl(c, hem[i][0] * .97, hem[i][1] - 6, 11); }
    // a high collar of silver
    const cl = K.cw(S([[-92, -78], [-50, -58], [0, -46], [50, -58], [92, -78], [84, -10], [60, 34], [0, 52], [-60, 34], [-84, -10]])); F.drape(c, cl, y => -90, y => 90, PALE, { n: 8, seed: 4, base: .74, amp: .5, right: .35, size: 16, w: 11, y0: -78, y1: 52, lw: 6, line: '#39407c', drift: 0 }); pearl(c, 0, 44, 27);
  });

  // ---------------------------------------------------------------- threads (they tile sideways)
  sprite(B + '.silver', 256, 32, 300, .5, .5, c => yarn(c, spline([[-20, 16], [276, 16]]), 17, '#d3dbf0', { seed: 3, lo: .42, hi: .7 }), 4);
  sprite(B + '.braid', 384, 96, 300, .5, .5, c => { const w = (x, k) => 48 + Math.sin(x / 192 * TAU + k * TAU / 3) * 20; for (const seg of [0, 1, 2, 3, 4, 5, 6, 7, 8]) for (let k = 0; k < 3; k++) { const kk = (k + seg) % 3, x0 = seg * 64 - 80, pts = []; for (let x = x0; x <= x0 + 74; x += 4) pts.push([x, w(x, kk)]); if (Math.cos((x0 + 32) / 192 * TAU + kk * TAU / 3) < .6) yarn(c, pts, 34, ['#c3cce6', '#a3aed4', '#dde4f4'][kk], { seed: kk + 2, lo: .45, hi: .55, edge: .7 }); } }, 4);
  tiled(B + '.beam', 512, 128, 200, .5, .5, (c, W, H, T) => { const e = (y, sd) => { const p = []; for (let x = -20; x <= W + 200; x += 6) p.push([x, y + wave(x, W, sd, 4, 2, 6) * 5]); return p; }; const a = e(14, 1), b = e(114, 2); fill(c, [...a, ...b.slice().reverse()], '#9db6f2'); fill(c, [...e(30, 3), ...e(98, 4).reverse()], '#dbe8ff'); fill(c, [...e(46, 5), ...e(82, 6).reverse()], '#fffdf0'); for (let i = 0; i < 6; i++) { const y = [24, 38, 54, 72, 90, 104][i]; ink(c, e(y, 7 + i), i % 2 ? 4 : 6, { col: i % 2 ? '#ffffff' : '#6f8ad8', a: .75, t0: 0, t1: 0 }); } for (const q of [a, b]) ink(c, q, 9, { col: '#1c2560', t0: 0, t1: 0 }); }, 4);
  sprite(B + '.splat', 420, 300, 200, .5, .12, c => { c.translate(210, 264); const r = Rng(5), p = []; for (let i = 0; i <= 14; i++) { const a = Math.PI + i / 14 * Math.PI, k = i % 2 ? 1 : .46; p.push([Math.cos(a) * 180 * k * r.r(.8, 1), Math.sin(a) * 230 * k * r.r(.8, 1)]); } fill(c, p, '#cfdefe'); outline(c, p, 11); fill(c, p.map(([x, y]) => [x * .62, y * .62]), '#fffdf0'); }, 4);
  sprite(B + '.velvet', 512, 512, 128, .5, .5, c => { paint(c, [[0, 0], [512, 0], [512, 512], [0, 512]], { cols: ['#05061a', '#0a0d2a', '#131a44', '#202a62'], size: 46, seed: 4, tone: (x, y) => .4 + (n2(x / 60, y / 50) - .5) * .5, flow: (x, y) => .8 }); const r = Rng(9); for (let i = 0; i < 30; i++) star(c, r.r(10, 500), r.r(10, 500), r.r(5, 12), '#8fa4e8', .8); }, 5);

  // ---------------------------------------------------------------- the other shapes she takes: a crescent on a thread, a ring of light, and the tide she pulls up behind her
  // the crescent: rounded side to the right, horns to the left. The game hangs it by its middle and swings it
  sprite(B + '.scythe', 1000, 1000, 180, .5, .5, c => {
    c.translate(500, 500); const Q = 420, q = crescent(Q, .44, .86); G(c, q, SATIN, { size: 40, w: 0, sh: 0, flow: (x, y) => Math.atan2(y, x) + 1.57, tone: (x, y) => .62 + (Math.hypot(x, y) / Q - .72) * 1.1 + Math.sin(Math.hypot(x, y) / 16) * .03, n: .1, layers: 3 });
    clipTo(c, q, () => { hatch(c, q, { ang: 2.36, gap: 15, len: 52, w: 5, col: '#262c60', a: .5, where: (x, y) => clamp((y - 90) / 260) }); for (const k of [0, 1]) yarn(c, arc(Q - 13 - k * 27, -2.05, 2.05, 170), 27, k ? '#98a3cc' : '#cdd5ec', { seed: k + 3, lo: .42, hi: .6, edge: k ? .5 : .7 }); for (let i = -3; i <= 3; i++) star(c, ...at(i * .34, Q * .8), 15, '#4a5596'); });
    outline(c, q, 15, { seed: 4 }); ink(c, arc(Q - 58, -1.35, -.35, 30), 8, { col: '#ffffff', a: .75 }); for (const sd of [-1, 1]) { const [x, y] = at(sd * 1.98, Q * .985); pearl(c, x, y, 24); }
  }, 5);
  // the new moon: nothing but its edge
  sprite(B + '.ring', 1000, 1000, 180, .5, .5, c => { c.translate(500, 500); const r = Rng(7); for (let i = 0; i < 110; i++) { const a = i / 110 * TAU + r.r(-.02, .02), L = i % 5 ? r.r(10, 26) : r.r(32, 62); ink(c, [at(a, 431), at(a, 431 + L * .5), at(a, 431 + L)], r.r(4, 8), { col: i % 3 ? '#dbe6ff' : '#fff3d2', a: .85, t0: 0, t1: .95 }); } const o = arc(430, 0, TAU, 200); ink(c, o, 26, { col: '#8fa8f0', a: .5, closed: true }); ink(c, o, 15, { col: '#dbe6ff', closed: true }); ink(c, o, 7, { col: '#fffdf0', closed: true }); }, 4);
  // the top of the tide: rows of silver thread combed into waves, repeating sideways
  tiled(B + '.wave', 512, 160, 200, .5, .5, (c, W, H, T) => {
    const top = (k, y, h) => { const p = []; for (let x = -24; x <= W + 220; x += 6) { const u = ((x + k * 47) / 128 * TAU); p.push([x, y - Math.pow(.5 + .5 * Math.sin(u + Math.sin(u) * .55), 1.6) * h]); } return p; };
    [['#5f6fb0', 62, 40], ['#33407f', 92, 34], ['#1b2350', 124, 28]].forEach(([col, y, h], k) => { const p = top(k * 1.3, y, h); fill(c, [...p, [W + 220, H + 4], [-24, H + 4]], col); ink(c, p, 11, { t0: 0, t1: 0 }); ink(c, p.map(([x, Y]) => [x, Y + 1]), 6, { col: ['#f4f6ff', '#c3cde8', '#8d9ace'][k], t0: 0, t1: 0 }); ink(c, p.map(([x, Y]) => [x, Y + 13]), 3.5, { col: ['#c3cde8', '#8d9ace', '#5b6aa8'][k], a: .8, t0: 0, t1: 0 }); });
  });

  // the light round an eclipse, and the empty place in the rosary: an open gold clasp
  sprite(B + '.corona', 1300, 1300, 100, .5, .5, c => { c.translate(650, 650); const r = Rng(3), k = R / P * 100; for (let i = 0; i < 90; i++) { const a = i / 90 * TAU + r.r(-.03, .03), L = (i % 6 ? r.r(18, 60) : r.r(90, 170)); ink(c, [at(a, k - 4), at(a, k + L * .5), at(a, k + L)], r.r(5, 11), { col: i % 3 ? '#dbe6ff' : '#fff3d2', a: .85, t0: 0, t1: .95 }); } const o = arc(k + 3, 0, TAU, 160); ink(c, o, 12, { col: '#ffffff', t0: 0, t1: 0 }); }, 0);
  sprite(B + '.clasp', 260, 260, 200, .5, .5, c => { c.translate(130, 130); c.save(); c.globalAlpha = .8; K.halo(c, 0, 0, 128, '#ffe9b0', .7); c.restore(); for (const a of [.35, 3.5]) { const o = [...arc(78, a, a + 2.44, 24), ...arc(56, a, a + 2.44, 24).reverse()]; G(c, o, GOLD, { size: 12, w: 8, base: .8 }); } for (const s of [-1, 1]) yarn(c, spline([[s * 122, -8], [s * 98, 8], [s * 78, 0]]), 11, RED, { seed: s + 2 }); }, 4);
  // ---------------------------------------------------------------- what she throws
  const X = 'shot/selene_';
  sprite(X + 'crescent', 300, 300, 200, .5, .5, c => { c.translate(150, 150); const q = crescent(118, .44, .84); G(c, q, SILVER, { size: 20, w: 12, base: .85, flow: (x, y) => Math.atan2(y, x) + 1.57 }); for (let i = -2; i <= 2; i++) fill(c, ell(...at(i * .55, 92), 7, 7), '#28305f'); K.hi(c, arc(106, -1.3, .2, 12), 8); }, 5);
  sprite(X + 'star', 240, 240, 200, .5, .5, c => { c.translate(120, 120); const p = [...Array(10)].map((_, i) => at(i / 10 * TAU - 1.571, i % 2 ? 48 : 104)), s = poly(p, 3, 1.5, 14); G(c, s, GOLD, { size: 18, w: 11, base: .85 }); for (let i = 0; i < 5; i++) ink(c, [at(i / 5 * TAU - 1.571, 84), [0, 0]], 5, { col: '#8a6550', a: .8 }); fill(c, ell(0, 0, 15, 15), '#fffbe6'); outline(c, ell(0, 0, 15, 15), 5); K.hi(c, [[-12, -66], [-22, -34]], 7); }, 5);
  sprite(X + 'drop', 300, 180, 200, .5, .5, c => { const s = S([[284, 90], [262, 48], [212, 28], [150, 44], [80, 74], [14, 90], [80, 106], [150, 136], [212, 152], [262, 132]]); G(c, s, PEARL, { size: 18, w: 11, tone: (x, y) => .95 - Math.hypot((x - 220) / 90, (y - 70) / 70) * .4 }); K.hi(c, [[190, 58], [222, 50], [246, 62]], 9); }, 5);
  sprite(X + 'pool', 800, 170, 200, .5, .18, c => { const s = S([[14, 132], [70, 96], [150, 76], [230, 88], [310, 58], [400, 70], [490, 52], [580, 82], [660, 74], [740, 100], [788, 134], [680, 150], [400, 156], [130, 150]]); G(c, s, SILVER, { size: 24, w: 11, base: .85, ang: 0, sh: .15 }); K.hi(c, [[120, 104], [220, 104], [300, 86]], 9); K.hi(c, [[470, 82], [560, 98]], 7); for (const [x, y, r] of [[210, 60, 14], [520, 34, 18], [618, 56, 11]]) { fill(c, ell(x, y, r, r), '#f3f7ff'); outline(c, ell(x, y, r, r), 6); } }, 5);
  // the face for the hoop
  sprite('face/selene', 300, 300, 200, .5, .5, c => { c.beginPath(); c.arc(150, 150, 140, 0, TAU); c.clip(); fill(c, ell(150, 150, 142, 142), '#1c2659'); c.translate(150, 166); const k = 103 / R; c.scale(k, k); for (const q of [...PINS.slice(0, 6), ...PINS.slice(7), PINS[6]]) { c.save(); c.translate(...q.at); c.rotate(-q.r / 57.3); c.scale(.5, .5); (q.use.endsWith('pinm') ? pin(600, 'moon') : q.use.endsWith('pinb') ? pin(440, 34) : pin(560, 46))(c); c.restore(); } disc(c); c.save(); c.translate(0, -400); seam(c); c.restore();
    for (const s of [-1, 1]) { c.save(); c.translate(s * E, EY); lid(c); c.restore(); } c.translate(0, 372); lips(c); }, 5);
}
