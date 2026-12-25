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
  const eye = c => { const e = spline([[-98, -34], [-62, -66], [0, -80], [60, -70], [94, -42], [84, 14], [46, 62], [-2, 78], [-52, 60], [-88, 14]], true); fill(c, e, '#120e34'); outline(c, e, 7); ink(c, spline([[-136, -8], [-104, -34], [-62, -68], [0, -84], [62, -74], [104, -42]]), 24, { col: '#120e34', t0: .35, t1: .4 }); };
  const iris = c => fill(c, ell(0, 0, 40, 46, 0, 24), '#fffbe6');
  const lid = c => ink(c, spline([[-118, -34], [-70, 18], [0, 38], [70, 18], [118, -34]]), 26, { col: '#1c2456', t0: .2, t1: .2 });
  const brow = c => {};
  const lips = c => {};
  const mouth = c => { const o = ell(0, 0, 58, 78, 0, 28); fill(c, o, '#070616'); outline(c, o, 11); };
  const seam = c => { ink(c, spline([[-4, -92], [6, -30], [-5, 30], [3, 92]]), 11, { col: '#39407c' }); for (let i = 0; i < 6; i++) yarn(c, [[-25, -72 + i * 29], [24, -80 + i * 29]], 9, '#8d99cc', { seed: i, t0: .2, t1: .2 }); };
  const third = c => { star(c, 0, 0, 122, '#fff3cf'); for (const a of [.785, 2.356]) ink(c, [[-Math.cos(a) * 46, -Math.sin(a) * 46], [0, 0], [Math.cos(a) * 46, Math.sin(a) * 46]], 12, { col: '#fff3cf', t0: .5, t1: .5 }); fill(c, ell(0, 0, 25, 25), '#ffffff'); };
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
    const s = S([[-110, -120], [40, -150], [190, -60], [232, 160], [240, 420], [258, 640], [262, 860], [250, 1010], [196, 1068], [130, 1104], [60, 1118], [-14, 1102], [-80, 1066], [-140, 1010], [-158, 860], [-150, 700], [-128, 420], [-140, 160]]);
    G(c, s, NIGHT, { size: 46, w: 12, sh: .22, seed: 8, flow: (x, y) => 1.57 + Math.sin(y / 260) * .16, tone: (x, y) => .32 + Math.sin(x / 27 + Math.sin(y / 210) * 1.5) * .2 + smooth(500, 1100, y) * .3, n: .1, in: () => { const r = Rng(4); for (let i = 0; i < 5; i++) K.line(c, [[-90 + i * 66, -100], [-108 + i * 74, 300], [-96 + i * 70, 640], [-112 + i * 78, 1100]], 6, { col: '#0b0d30', a: .7 }); for (let i = 0; i < 17; i++) star(c, r.r(-120, 220), 40 + i * 58 + r.r(-20, 20), r.r(9, 20), i % 4 ? '#dcd8ff' : '#ffeec0', .95); } });
    const h = spline([[-134, 1000], [-80, 1050], [-14, 1086], [60, 1102], [130, 1088], [192, 1052], [240, 1000]]); yarn(c, h, 12, '#cfd3ee', { lo: .4 }); for (let i = 0; i <= 8; i++) { const [x, y] = h[Math.round(i / 8 * (h.length - 1))]; pearl(c, x, y + 12, 13); }
  };
  const pin = (L, head) => c => { G(c, [[-10, 0], [-7, -L + 50], [7, -L + 50], [10, 0]], K.STEEL, { cyl: 1, w: 8, ang: 1.57, size: 12, sh: 0 }); K.hi(c, [[-3, -60], [-3, -L * .7]], 4); if (head === 'moon') { c.save(); c.translate(0, -L - 86); c.rotate(1.571); const q = crescent(118, .4, .8); G(c, q, GOLD, { round: 1, w: 12, size: 26 }); c.restore(); pearl(c, 0, -L + 50, 30); star(c, 0, -L - 96, 52, '#fff6d8'); } else { pearl(c, 0, -L, head, head > 40 ? PEARL : ['#2a3470', '#4a5cae', '#8ba2e4', '#dbe6ff', '#ffffff']); G(c, ell(0, -L + head + 8, 22, 11), GOLD, { size: 8, w: 6 }); } };
  // the broken necklace: red thread, pearls, and an end where the last bead should be
  const neck = c => { const p = spline([[0, 0], [60, 96], [150, 172], [262, 216], [350, 226]]); yarn(c, spline([[0, -20], [60, 96], [150, 172], [262, 216], [350, 226], [366, 236]]), 13, RED, { t1: .2 }); for (const [u, r] of [[.1, 24], [.27, 28], [.45, 32], [.64, 36], [.84, 41]]) { const [x, y] = p[Math.floor(u * (p.length - 1))]; pearl(c, x, y, r); } };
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
    U('third.glow', [-330, -330, 330, 330], [0, 0], rayed(326, '#fff2c8', .8), { at: [0, -400] }), U('third', [-136, -138, 136, 138], [0, 0], third, { at: [0, -400] }),
    U('tear', [-34, -10, 40, 340], [0, 0], tear, { at: [-E - 6, EY + 70] }), { use: B + '.tear', p: [0, 0], at: [E + 6, EY + 70], f: 1 },
  ];
  sprite(B + '.pin', 130, 660, P, .5, 22 / 660, c => { c.translate(65, 638); pin(560, 46)(c); }); sprite(B + '.pinb', 110, 520, P, .5, 22 / 520, c => { c.translate(55, 498); pin(440, 34)(c); }); sprite(B + '.pinm', 290, 860, P, .5, 22 / 860, c => { c.translate(145, 838); pin(600, 'moon')(c); });
  K.cast(B, P, list.map(q => { const a = q.at || q.p; return { ...q, at: [a[0], a[1] - CY] }; }));

  // ---------------------------------------------------------------- her hands: long gloves of moon-silk. Fingers point down; the game bends each finger as one soft curve.
  const F = window.FIG41, NV = ['#0d0b2c', '#211c5a', '#40388e', '#7067bb', '#aea6e0', '#e2dcf6'], MO = ['#5a558f', '#9490c0', '#cbc7e0', '#efe9ec', '#fff8ea', '#fffdf7'], LINE = '#2c2766', tint = k => NV.map((q, i) => mix(q, MO[i], k));
  // a width given by a few values, run through as one even curve
  const prof = l => { const p = spline(l.map((v, i) => [i * 100, v]), false, 4), e = p[p.length - 1][0]; return u => { const x = clamp(u) * e; let i = 0, j = p.length - 1; while (j - i > 1) { const m = (i + j) >> 1; p[m][0] <= x ? i = m : j = m; } return lerp(p[i][1], p[j][1], clamp((x - p[i][0]) / Math.max(1e-6, p[j][0] - p[i][0]))); }; };
  const SEAM = '#8a85b8', silver = (c, p, w = 6, o = {}) => { ink(c, p, w + 5, { col: LINE, t0: .06, t1: .06, wob: .08, a: .75, ...o }); ink(c, p, w, { col: '#fffaf0', t0: .06, t1: .06, wob: .1, ...o }); };
  const fadeTo = (c, x0, y0, x1, y1, stops, W, H, ox) => F.wash(c, x0, y0, x1, y1, stops.map(([t, a]) => [t, `rgba(0,0,0,${1 - a})`]), W, H, ox, 0, 'destination-out');
  const palm = c => {
    const s = S([[-27, -190], [0, -194], [27, -190], [31, -140], [42, -84], [56, -20], [66, 46], [68, 92], [56, 124], [20, 138], [-20, 138], [-58, 122], [-72, 84], [-74, 30], [-66, -30], [-46, -90], [-31, -140]]);
    G(c, s, MO, { size: 26, w: 9, sh: 0, flow: (x, y) => 1.57 + x * .003, tone: (x, y) => .84 - (x + 70) / 150 * .3 - (y < -120 ? .08 : 0) });
    for (const [x, k] of [[-22, .7], [2, 1], [26, .8]]) ink(c, spline([[x * .62, -40 * k], [x * .9, 30], [x * 1.15, 92]]), 5, { col: SEAM, a: .75, t0: .5, t1: .4 }); K.hi(c, [[-56, -20], [-62, 30], [-58, 80]], 6);
  };
  // the root is open: the glove runs on into the palm without a line
  sprite(B + '_hand.palm', 200, 370, P, .5, 160 / 370, c => { c.translate(100, 210); palm(c); }, 4);
  for (const [n, w, h, ws] of [['finger', 80, 440, [28, 26, 24.5, 23.5, 22, 20, 17.5, 14, 8]], ['thumb', 84, 330, [31, 29, 27, 25, 22, 17, 9]]]) sprite(`${B}_hand.${n}`, w, h, P, .5, 1, c => {
    c.translate(w / 2, 0); const H = h - 12, W = prof(ws), L = [], R_ = []; for (let y = 2; y <= H - 8; y += 6) { const k = W(y / H); L.push([-k, y]); R_.push([k, y]); } const tip = [[-ws[ws.length - 1] * .62, H - 2], [0, H + 3], [ws[ws.length - 1] * .62, H - 2]], s = [...L, ...spline([L[L.length - 1], ...tip, R_[R_.length - 1]]), ...R_.slice().reverse()];
    paint(c, s, { cols: MO, size: 13, seed: 3, tone: (x, y) => .84 - (x + 18) / 38 * .36 + .1 * smooth(.6, 1, y / H), flow: () => 1.57, bend: .08 });
    const edge = [...L.slice(5), ...spline([L[L.length - 1], ...tip, R_[R_.length - 1]]), ...R_.slice(5).reverse()]; ink(c, edge, 8, { t0: .04, t1: .04, wob: .14 }); K.hi(c, [[-7, 40], [-8, H * .4], [-5, H * .82]], 5); for (const u of [.4, .72]) ink(c, spline([[-W(u) * .6, H * u - 3], [0, H * u + 3], [W(u) * .6, H * u - 3]]), 3.5, { col: SEAM, a: .6 });
    F.wash(c, 0, 0, 0, 34, [[0, 'rgba(0,0,0,1)'], [1, 'rgba(0,0,0,0)']], w, 34, -w / 2, 0, 'destination-out'); }, 4);
  // a bracelet of pearls, where the glove meets the hand
  sprite(B + '_hand.cuff', 200, 130, P, .5, 1 - 262 / 130 + 0, c => { c.translate(100, 262); const p = spline([[-29, -190], [0, -178], [29, -190]]); ink(c, p, 9, { t0: 0, t1: 0 }); for (let i = 0; i <= 4; i++) { const [x, y] = p[Math.round(i / 4 * (p.length - 1))]; pearl(c, x, y, 9.5); } }, 4);
  sprite(B + '_hand.halo', 640, 640, P, .5, .5, c => glow(c, 320, 320, 318, '#e6e2ff', .6));
  // the order the engine counts on: glow, palm, bracelet
  rig(B + '_hand', ['halo', 'palm', 'cuff'].map(n => ({ m: 'none', art: `${B}_hand.${n}`, x: 0, y: 0 })));

  // ---------------------------------------------------------------- the rest of her, which only the fight shows: a gown the colour of the sky, that turns to moonlight and then to tide as it falls.
  // Cloth hangs from the top of its picture straight down; the game bends it and lets it trail.
  const at110 = (n, w, h, d, g = 5) => sprite(`${B}_gown.${n}`, w, h, 110, .5, 1, c => { c.translate(w / 2, 0); d(c, w, h); }, g);
  const strew = (c, n, seed, x, y0, y1, r1 = 15) => { const r = Rng(seed); c.save(); c.globalCompositeOperation = 'source-atop'; for (let i = 0; i < n; i++) { const y = lerp(y0, y1, (i + r()) / n); star(c, r.r(-1, 1) * x(y), y, r.r(5, r1), i % 4 ? '#f1ecff' : '#ffeec0', .9); } c.restore(); };
  const silk = (c, sh, L, R_, cols, o) => F.drape(c, K.cw(sh), L, R_, cols, { amp: .3, right: .24, down: .04, sharp: .06, lw: 4.5, line: LINE, w: 0, size: 26, ...o });
  // the skirt: narrow to the knee, then it opens like a wave going up a beach. Four veils, each paler than the one it lies on.
  at110('skirt', 1240, 860, (c, W, H) => {
    const half = prof([60, 86, 108, 124, 142, 170, 218, 296, 416, 580]), out = y => half(y / 806), L = y => -out(y), R_ = y => out(y);
    const cut = (yl, yr, sag) => { const e = []; for (let i = 0; i <= 40; i++) { const u = i / 40, y0 = lerp(yl, yr, u * u * (3 - 2 * u)), y = y0 + Math.sin(u * Math.PI) * sag + Math.sin(u * 15 + yl) * (3 + y0 / 70), hw = out(Math.min(806, y)); e.push([lerp(-hw, hw, u), Math.min(842, y)]); } return e; };
    const body = e => { const l = [], r = []; for (let y = 2; y < e[0][1]; y += 12) l.push([L(y), y]); for (let y = 2; y < e[40][1]; y += 12) r.push([R_(y), y]); return [...l, ...e, ...r.reverse()]; };
    const T = [[792, 792, 34, 1, 13, 7], [610, 470, 96, .74, 9, 4], [330, 520, 74, .4, 7, 8], [330, 176, 58, .1, 5, 3]];
    T.forEach(([yl, yr, sag, k, n, seed], i) => {
      const e = cut(yl, yr, sag), sh = body(e), y1 = Math.max(yl, yr) + sag; if (i) { c.save(); c.globalCompositeOperation = 'source-atop'; for (const [d, a] of [[34, .1], [22, .14], [11, .2]]) fill(c, sh.map(([x, y]) => [x, y + d]), '#1a1550', a); c.restore(); }
      silk(c, sh, L, R_, tint(k), { n, seed, base: i ? .55 : .74, amp: i ? .34 : .26, y0: 0, y1, size: 30 - i * 3, tone: (u, v) => .2 * smooth(.55, 1, v) - (i ? 0 : .12 * (1 - v)) });
      silver(c, e, i ? 7 : 9, { t0: .02, t1: .02 }); K.stitch(c, e.map(([x, y]) => [x * .985, y - 20]), 21, 11, 3.4, i > 1 ? '#c8c0f0' : '#a9a2d6', 0); if (i) for (let j = 3; j < 40; j += 4) pearl(c, e[j][0], e[j][1] + 7, 6.5 + (j % 8 ? 0 : 2.5));
    });
    // surf along the hem: loose curls of silver thread
    { const e = cut(792, 792, 34); c.save(); c.globalCompositeOperation = 'source-atop'; for (let j = 1; j < 14; j++) { const [x, y] = e[Math.min(40, j * 3)], q = 20 + (j * 7 % 5) * 4, p = []; for (let t = 0; t <= 22; t++) { const a = -2.6 + t * .33, r = q * (1 - t / 27); p.push([x + Math.cos(a) * r * 1.25, y - 50 - (j % 3) * 14 + Math.sin(a) * r]); } ink(c, spline([[x - 74, y - 34], [x - 44, y - 48 - (j % 3) * 9], ...p]), 5, { col: '#a59fd4', a: .85, t0: .5, t1: .3, seed: j }); } c.restore(); }
    for (const s of [L, R_]) { const p = []; for (let y = 2; y <= 800; y += 12) p.push([s(y), y]); ink(c, p, 9, { t0: 0, t1: .05 }); }
    strew(c, 20, 7, y => out(y) * .85, 60, 470, 13);
  });
  // a length of train: the last of the gown, spread out over the floor like the edge of the sea
  for (let k = 0; k < 2; k++) at110('train' + k, 400, 1240, (c, W, H) => {
    const w = prof([14, 34, 74, 118, 146, 140, 96, 30]), O = y => -w(y / 1200) - Math.sin(y / 118 + k * 2) * 13, I = y => w(y / 1200) + Math.sin(y / 96 + 1 + k * 3) * 13, a = [], b = []; for (let y = 4; y <= 1196; y += 14) { a.push([O(y), y]); b.push([I(y), y]); }
    silk(c, [...a, ...b.slice().reverse()], O, I, tint(k ? .42 : .18), { n: 6, seed: 3 + k * 4, base: k ? .66 : .56, amp: .36, right: .1, down: 0, size: 26, y0: 0, y1: 1200, drift: .07 }); for (const e of [a, b]) silver(c, e, 7, { t0: 0, t1: .3 }); for (const e of [a, b]) K.stitch(c, e.map(([x, y]) => [x * .88, y]), 24, 12, 3.4, '#b3acdf', 0); strew(c, 11, 3 + k, y => 120, 80, 900, 14);
    fadeTo(c, 0, 420, 0, 1210, [[0, 1], [.4, .7], [.75, .28], [1, 0]], W, H, -W / 2); });
  // the wing of a sleeve: its top edge is sewn along the arm from the shoulder to the wrist. It is short at the shoulder and falls longest from the elbow.
  at110('wing', 620, 760, (c, W, H) => {
    const dep = prof([70, 150, 300, 480, 640, 716, 660, 470, 250, 120]), X = u => lerp(-298, 298, u), e = []; for (let i = 0; i <= 60; i++) { const u = i / 60; e.push([X(u), dep(u) + Math.sin(u * 21) * 7]); } const top = []; for (let i = 0; i <= 30; i++) top.push([X(i / 30), 3]); const L = y => -298 + y * .16, R_ = y => 298 - y * .16;
    silk(c, [...top, ...e.slice().reverse()], L, R_, tint(.12), { n: 11, seed: 6, base: .5, amp: .34, right: .06, down: -.12, y0: 0, y1: 720, size: 24, drift: .02, lw: 4 });
    // paler and paler toward its edge, like shallow water
    c.save(); c.globalCompositeOperation = 'source-atop'; for (const [k, a] of [[.52, .14], [.66, .18], [.79, .22], [.9, .26]]) { const b = e.map(([x, y]) => [x, y * k + Math.sin(x / 40) * 6]); fill(c, [...b, [320, 760], [-320, 760]], '#ece4fa', a); ink(c, b, 3.4, { col: '#f6f0ff', a: .5, t0: .1, t1: .1 }); } c.restore();
    silver(c, e, 7, { t0: .02, t1: .02 }); for (let i = 6; i < 60; i += 6) pearl(c, e[i][0], e[i][1] + 5, 7); strew(c, 16, 5, y => 230, 40, 420, 12);
    fadeTo(c, 0, 120, 0, 720, [[0, 1], [1, .74]], W, H, -W / 2);
  });
  // the veil that hangs from behind her head to the floor
  at110('veil', 460, 1300, (c, W, H) => {
    const w = prof([70, 128, 160, 176, 190, 206, 214]), O = y => -w(y / 1290) - Math.sin(y / 150) * 8, I = y => w(y / 1290) + Math.sin(y / 130 + 2) * 8, a = [], b = []; for (let y = 3; y <= 1240; y += 14) { a.push([O(y), y]); b.push([I(y), y]); } const h = []; for (let i = 0; i <= 24; i++) { const u = i / 24; h.push([lerp(O(1240), I(1240), u), 1240 + Math.sin(u * Math.PI) * 34 + Math.sin(u * 19) * 6]); }
    silk(c, [...a, ...h, ...b.slice().reverse()], O, I, tint(.06), { n: 8, seed: 11, base: .42, amp: .32, right: .1, down: -.16, y0: 0, y1: 1280, size: 28, drift: .03, lw: 4 }); for (const e of [a, h, b]) silver(c, e, 5, { t0: 0, t1: 0 }); strew(c, 34, 8, y => w(y / 1290) * .85, 30, 1180, 17); fadeTo(c, 0, 100, 0, 1290, [[0, .96], [.55, .7], [1, .2]], W, H, -W / 2);
  });
  // the close sleeve over the shoulder, gathered into a silver band
  at110('upper', 170, 330, (c, W, H) => { const w = prof([44, 52, 50, 44, 38, 34, 32]), sh = [...[...Array(20)].map((_, i) => [-w(i / 19), 2 + i * 15.6]), ...[...Array(20)].map((_, i) => [w(1 - i / 19), 2 + (19 - i) * 15.6])]; silk(c, sh, y => -w(y / 300), y => w(y / 300), tint(.05), { n: 4, seed: 9, base: .56, amp: .3, right: .34, size: 18, y0: 0, y1: 300, w: 9, drift: .06, lw: 4 }); const b = spline([[-34, 286], [0, 298], [34, 286]]); silver(c, b, 9, { t0: 0, t1: 0 }); for (const u of [.12, .5, .88]) { const [x, y] = b[Math.round(u * (b.length - 1))]; pearl(c, x, y + 1, 8); } });
  // an arm in its glove, from the shoulder to the wrist
  at110('arm', 100, 620, (c, W, H) => { const w = prof([25, 26, 24, 22, 20, 20, 21, 20, 18, 17, 16.5]), s = K.cw(F.tube([[0, 2], [0, 300], [0, 618]], y => w(y))); paint(c, s, { cols: MO, size: 15, seed: 3, tone: (x, y) => .84 - (x + 20) / 40 * .38, flow: () => 1.57, bend: .08 }); outline(c, s, 7, { seed: 2 }); K.hi(c, [[-9, 330], [-10, 450], [-8, 560]], 5); for (const y of [318, 334, 352]) ink(c, spline([[-13, y], [0, y + 7], [14, y - 2]]), 3.5, { col: SEAM, a: .7 }); });
  // throat, shoulders and bodice; 0,0 is the pit of the throat
  sprite(B + '_gown.bust', 760, 760, 130, .5, 1 - 190 / 760, c => {
    c.translate(380, 190); const nk = S([[-34, -186], [34, -186], [28, -110], [32, -50], [62, -10], [80, 30], [-80, 30], [-62, -10], [-32, -50], [-28, -110]]); G(c, nk, MO, { size: 20, w: 8, sh: 0, flow: () => 1.5, tone: (x, y) => .82 - (x + 40) / 90 * .32 - (y < -110 ? .34 : 0) });
    const hw = prof([70, 168, 146, 122, 106, 88, 72, 62, 64, 84]), bod = S([[-30, -44], [0, -36], [30, -44], [64, -12], [118, 10], [166, 44], [186, 92], [170, 130], [134, 150], [122, 206], [102, 290], [76, 384], [62, 456], [78, 540], [40, 566], [0, 588], [-40, 566], [-78, 540], [-62, 456], [-76, 384], [-102, 290], [-122, 206], [-134, 150], [-170, 130], [-186, 92], [-166, 44], [-118, 10], [-64, -12]]);
    silk(c, bod, y => -hw((y + 40) / 620), y => hw((y + 40) / 620), tint(.04), { n: 7, seed: 3, base: .56, amp: .2, right: .2, y0: -40, y1: 580, size: 20, w: 7, lw: 3.4, drift: 0 });
    // silver thread worked over it: long stems that meet at the waist, a moon for every night between them
    for (const s of [-1, 1]) { silver(c, spline([[s * 104, 176], [s * 84, 260], [s * 50, 360], [s * 22, 470], [s * 6, 560]]), 4.5, { t0: .3, t1: .2 }); silver(c, spline([[s * 58, 190], [s * 44, 280], [s * 22, 380], [s * 6, 480]]), 3.4, { t0: .4, t1: .3 }); for (const [x, y, r] of [[96, 214, 15], [76, 290, 13], [51, 364, 11], [33, 430, 9]]) { const e = spline([[s * x, y], [s * (x - 8), y - r * 1.4], [s * (x - 22), y - r * 1.7], [s * (x - 18), y - 2], [s * x, y]]); fill(c, e, '#efe9f6', .9); ink(c, e, 2.6, { col: LINE, t0: 0, t1: 0, a: .8 }); } }
    for (let i = 0; i < 5; i++) { const y = 214 + i * 54, r = 17 - i * 2, k = Math.abs(i - 2), o = ell(0, y, r, r); fill(c, o, '#17123f'); clipTo(c, o, () => fill(c, ell((i < 2 ? -1 : 1) * r * [0, .62, 1.12][k], y, r * 1.04, r * 1.04), '#fff6e0')); ink(c, [...o, o[0]], 4, { col: '#e8e2f8', closed: true }); }
    // the crescent she wears round her shoulders, with a fringe of pearls
    const A = [], I = []; for (let i = 0; i <= 44; i++) { const a = lerp(-.1, Math.PI + .1, i / 44); A.push([Math.cos(a) * 158, -14 + Math.sin(a) * 146]); I.push([Math.cos(a) * 153, -34 + Math.sin(a) * 96]); }
    for (let i = 4; i <= 40; i += 3) { const [x, y] = A[i], l = 16 + Math.sin(i / 44 * Math.PI) * 26; ink(c, [[x, y], [x, y + l]], 3.4, { col: '#e8e2f8', t0: 0, t1: 0 }); pearl(c, x, y + l + 5, i === 22 ? 12 : 7.5); }
    const cr = K.cw([...A, ...I.slice().reverse()]); paint(c, cr, { cols: tint(.66), size: 18, seed: 4, tone: (x, y) => .88 - (x + 170) / 340 * .3 - (y > 90 ? .08 : 0), flow: (x, y) => Math.atan2(y + 20, x) + 1.57 }); outline(c, cr, 8, { seed: 3 }); K.stitch(c, A.slice(2, -2).map(([x, y]) => [x * .945, -14 + (y + 14) * .93]), 17, 9, 3.2, '#8d86c4', 0); for (let i = -3; i <= 3; i++) { const a = 1.571 + i * .36; star(c, Math.cos(a) * 146, -20 + Math.sin(a) * 112, i ? 9 : 14, '#fffaf0'); }
    // a girdle of pearls, with a clasp
    const gd = spline([[-70, 474], [-36, 500], [0, 512], [36, 500], [70, 474]]); ink(c, gd, 12, { t0: 0, t1: 0, col: LINE }); for (let i = 0; i <= 10; i++) { const [x, y] = gd[Math.round(i / 10 * (gd.length - 1))]; pearl(c, x, y, 8); } c.save(); c.translate(0, 516); c.rotate(1.57); G(c, crescent(27, .44, .84), GOLD, { round: 1, w: 6, size: 10 }); c.restore(); pearl(c, 0, 512, 10);
  });

  // ---------------------------------------------------------------- threads (they tile sideways)
  sprite(B + '.silver', 256, 32, 300, .5, .5, c => yarn(c, spline([[-20, 16], [276, 16]]), 17, '#d3dbf0', { seed: 3, lo: .42, hi: .7 }), 4);
  sprite(B + '.braid', 384, 96, 300, .5, .5, c => { const w = (x, k) => 48 + Math.sin(x / 192 * TAU + k * TAU / 3) * 20; for (const seg of [0, 1, 2, 3, 4, 5, 6, 7, 8]) for (let k = 0; k < 3; k++) { const kk = (k + seg) % 3, x0 = seg * 64 - 80, pts = []; for (let x = x0; x <= x0 + 74; x += 4) pts.push([x, w(x, kk)]); if (Math.cos((x0 + 32) / 192 * TAU + kk * TAU / 3) < .6) yarn(c, pts, 34, ['#c3cce6', '#a3aed4', '#dde4f4'][kk], { seed: kk + 2, lo: .45, hi: .55, edge: .7 }); } }, 4);
  // the moonbeam: a soft body, a white heart, and three silver threads plaited through it
  tiled(B + '.beam', 512, 128, 200, .5, .5, (c, W, H, T) => { const e = (y, sd, k = 4) => { const p = []; for (let x = -20; x <= W + 200; x += 6) p.push([x, y + wave(x, W, sd, 4, 2, 6) * k]); return p; }, band = (a, b, col, al, sd) => fill(c, [...e(a, sd), ...e(b, sd + 1).reverse()], col, al); band(9, 119, '#8f86e0', .75, 1); band(20, 108, '#c4bcf6', .85, 3); band(33, 95, '#f0eaff', .95, 5); band(45, 83, '#fffdf2', 1, 7); for (let k = 0; k < 3; k++) { const p = []; for (let x = -20; x <= W + 200; x += 5) p.push([x, 64 + Math.sin(x / W * TAU * 2 + k * TAU / 3) * 43]); ink(c, p, 9, { col: '#8279d2', a: .7, t0: 0, t1: 0 }); ink(c, p, 5, { col: '#ffffff', t0: 0, t1: 0 }); } for (const y of [9, 119]) ink(c, e(y, y), 5, { col: '#3b3488', a: .8, t0: 0, t1: 0 }); }, 3);
  // a soft line of light, to be tinted: beams, tails and trails wear it
  tiled(B + '.soft', 64, 128, 200, .5, .5, (c, W, H) => { const g = c.createLinearGradient(0, 0, 0, H); for (let i = 0; i <= 12; i++) { const u = i / 12, v = Math.pow(Math.sin(u * Math.PI), 2); g.addColorStop(u, `rgba(255,255,255,${v.toFixed(3)})`); } c.fillStyle = g; c.fillRect(0, 0, W + 400, H); }, 0);
  // a flower of light that opens where her light touches the floor
  sprite(B + '.splat', 460, 330, 200, .5, .1, c => { c.translate(230, 300); const pet = (a, L, w, col, k) => { const q = (u, s) => { const r = L * u, y = s * w * Math.sin(Math.PI * Math.pow(u, .8)), b = a + (a + 1.571) * .22 * u; return [Math.cos(b) * r - Math.sin(b) * y, Math.sin(b) * r + Math.cos(b) * y]; }, p = []; for (let i = 0; i <= 12; i++) p.push(q(i / 12, 1)); for (let i = 12; i >= 0; i--) p.push(q(i / 12, -1)); fill(c, p, col, k); ink(c, p, 6, { col: '#5b52ac', closed: true, a: .85 }); ink(c, [q(.12, 0), q(.5, 0), q(.88, 0)], 4, { col: '#ffffff', a: .9, t0: .4, t1: .6 }); }; for (const [a, L, w, col] of [[-2.95, 190, 26, '#b4abf0'], [-.19, 190, 26, '#b4abf0'], [-2.5, 218, 32, '#cfc8fa'], [-.64, 218, 32, '#cfc8fa'], [-2.03, 244, 34, '#e9e4ff'], [-1.11, 244, 34, '#e9e4ff'], [-1.571, 272, 36, '#fffaf0']]) pet(a, L, w, col, .95); fill(c, ell(0, -10, 40, 20), '#ffffff'); }, 4);
  // lace: the sky's own doily, that opens behind her when she lets go
  sprite(B + '.lace', 1300, 1300, 100, .5, .5, c => {
    c.translate(650, 650); const L = (p, w, a = 1, col = '#f4efff') => ink(c, p, w, { col, a, t0: 0, t1: 0, wob: .1 }), ring = (r, w, a) => L(arc(r, 0, TAU, 160), w, a), n = 16;
    ring(150, 4, .8); ring(262, 5, .85); ring(274, 2.6, .7); ring(430, 5, .9); ring(442, 2.6, .7);
    for (let i = 0; i < n; i++) { const a = i / n * TAU, h = TAU / n / 2, P_ = (da, r) => at(a + da, r);
      L(spline([P_(-h, 150), P_(-h * .5, 214), P_(0, 262), P_(h * .5, 214), P_(h, 150)]), 3.4, .85); L([P_(0, 150), P_(0, 262)], 2.4, .5); L(spline([P_(-h, 274), P_(-h * .92, 350), P_(0, 430), P_(h * .92, 350), P_(h, 274)]), 4, .9); L(spline([P_(-h * .5, 274), P_(-h * .5, 330), P_(0, 384), P_(h * .5, 330), P_(h * .5, 274)]), 2.8, .7); L(spline([P_(-h, 442), P_(-h * .85, 530), P_(0, 596), P_(h * .85, 530), P_(h, 442)]), 5, .95); L(spline([P_(-h * .6, 442), P_(-h * .5, 500), P_(0, 552), P_(h * .5, 500), P_(h * .6, 442)]), 2.8, .7);
      { const [x, y] = P_(0, 492); c.save(); c.translate(x, y); c.rotate(a + 1.57); fill(c, crescent(19, .44, .84), '#fff6dc'); c.restore(); } star(c, ...P_(0, 620), 22, '#fff6dc'); star(c, ...P_(h, 318), 15, '#fff6dc', .9); fill(c, ell(...P_(h, 442), 8, 8), '#fffaf0'); }
    for (let i = 0; i < 4; i++) star(c, ...at(i / 4 * TAU, 80), 30, '#fff6dc'); }, 0);
  // the light behind her head
  sprite(B + '.aura', 900, 900, 50, .5, .5, c => { glow(c, 450, 450, 448, '#8f84f0', .7); glow(c, 450, 450, 360, '#d9b8f4', .5); const r = Rng(4); c.translate(450, 450); for (let i = 0; i < 44; i++) { const a = i / 44 * TAU, L = i % 2 ? 330 : 390; ink(c, [at(a, 232), at(a, (232 + L) / 2), at(a, L * r.r(.92, 1.06))], i % 2 ? 3 : 5, { col: '#fff4de', a: .34, t0: .1, t1: .9 }); } }, 0);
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
  tiled(B + '.wave', 1024, 220, 200, .5, .5, (c, W, H, T) => {
    const top = (k, y, h, n) => { const p = []; for (let x = -24; x <= W + 220; x += 5) { const u = (x / W * n + k * .31) * TAU; p.push([x + Math.sin(u) * 9, y - Math.pow(.5 + .5 * Math.sin(u + Math.sin(u) * .7), 1.7) * h - Math.sin(x / W * TAU * 2 + k) * 7]); } return p; };
    [[['#8f87d8', '#5b53ac', '#3a3488'], 78, 46, 5], [['#6d64c0', '#3f3890', '#28226a'], 118, 42, 6], [['#443d98', '#262064', '#17123f'], 160, 34, 7]].forEach(([cols, y, h, n], k) => {
      const p = top(k * 1.3, y, h, n), g = c.createLinearGradient(0, y - h, 0, y + 90); cols.forEach((q, i) => g.addColorStop(i / 2, q)); trace(c, [...p, [W + 230, H + 4], [-34, H + 4]]); c.closePath(); c.fillStyle = g; c.fill();
      for (const [d, w, a] of [[16, 4, .6], [30, 3, .4], [46, 2.6, .25]]) ink(c, p.map(([x, Y]) => [x + d * .2, Y + d]), w, { col: '#d9d3ff', a: a * (1 - k * .2), t0: 0, t1: 0 }); ink(c, p, 10, { t0: 0, t1: 0, col: '#17123f' }); ink(c, p.map(([x, Y]) => [x, Y + 2]), 6, { col: ['#fffaf0', '#dcd6fa', '#a49ce0'][k], t0: 0, t1: 0 });
      for (let i = 0; i < n; i++) { const u = (.25 - k * 1.3 * .31 + i) / n * W, r = 15 - k * 2; T(((u % W) + W) % W, x => { const s = []; for (let t = 0; t <= 20; t++) { const a = -2.3 + t * .34, q = r * (1 - t / 25); s.push([x + 9 + Math.cos(a) * q, y - h + 26 + Math.sin(a) * q]); } ink(c, s, 4, { col: '#fffaf0', a: .9 - k * .25, t0: .3, t1: .3 }); }); } });
  });
  // the light round an eclipse, and the empty place in the rosary: an open gold clasp
  sprite(B + '.corona', 1300, 1300, 100, .5, .5, c => { c.translate(650, 650); const r = Rng(3), k = R / P * 100; for (let i = 0; i < 90; i++) { const a = i / 90 * TAU + r.r(-.03, .03), L = (i % 6 ? r.r(18, 60) : r.r(90, 170)); ink(c, [at(a, k - 4), at(a, k + L * .5), at(a, k + L)], r.r(5, 11), { col: i % 3 ? '#dbe6ff' : '#fff3d2', a: .85, t0: 0, t1: .95 }); } const o = arc(k + 3, 0, TAU, 160); ink(c, o, 12, { col: '#ffffff', t0: 0, t1: 0 }); }, 0);
  sprite(B + '.clasp', 260, 260, 200, .5, .5, c => { c.translate(130, 130); c.save(); c.globalAlpha = .8; K.halo(c, 0, 0, 128, '#ffe9b0', .7); c.restore(); for (const a of [.35, 3.5]) { const o = [...arc(78, a, a + 2.44, 24), ...arc(56, a, a + 2.44, 24).reverse()]; G(c, o, GOLD, { size: 12, w: 8, base: .8 }); } for (const s of [-1, 1]) yarn(c, spline([[s * 122, -8], [s * 98, 8], [s * 78, 0]]), 11, RED, { seed: s + 2 }); }, 4);
  // ---------------------------------------------------------------- what she throws
  const X = 'shot/selene_';
  sprite(X + 'crescent', 300, 300, 200, .5, .5, c => { c.translate(150, 150); const q = crescent(118, .44, .84); G(c, q, SILVER, { size: 20, w: 12, base: .85, flow: (x, y) => Math.atan2(y, x) + 1.57 }); for (let i = -2; i <= 2; i++) fill(c, ell(...at(i * .55, 92), 7, 7), '#28305f'); K.hi(c, arc(106, -1.3, .2, 12), 8); }, 5);
  sprite(X + 'star', 280, 280, 200, .5, .5, c => { c.translate(140, 140); const p = []; for (let i = 0; i < 16; i++) p.push(at(i / 16 * TAU - 1.571, i % 2 ? 40 : i % 4 ? 66 : 126)); const s = K.cw(poly(p, 3, .6, 14)); G(c, s, ['#c98f5e', '#f0c783', '#ffe7ae', '#fff6da', '#fffdf4'], { size: 16, w: 9, sh: 0, tone: (x, y) => 1.05 - Math.hypot(x, y) / 150 }); fill(c, ell(0, 0, 25, 25), '#ffffff'); for (let i = 0; i < 4; i++) ink(c, [at(i / 4 * TAU - 1.571, 100), at(i / 4 * TAU - 1.571, 30)], 5, { col: '#ffffff', a: .9, t0: .6, t1: .2 }); }, 4);
  // one of the pins from her crown, let fall: it points along +x, and its pivot is near the point
  sprite(X + 'pin', 700, 110, P, 1 - 60 / 700, .5, c => { c.translate(700 - 16, 55); c.rotate(-1.571); pin(610, 40)(c); G(c, [[-9, -70], [0, 6], [9, -70]], K.STEEL, { cyl: 1, w: 7, size: 9, sh: 0 }); }, 4);
  sprite(X + 'drop', 300, 180, 200, .5, .5, c => { const s = S([[284, 90], [262, 48], [212, 28], [150, 44], [80, 74], [14, 90], [80, 106], [150, 136], [212, 152], [262, 132]]); G(c, s, PEARL, { size: 18, w: 11, tone: (x, y) => .95 - Math.hypot((x - 220) / 90, (y - 70) / 70) * .4 }); K.hi(c, [[190, 58], [222, 50], [246, 62]], 9); }, 5);
  sprite(X + 'pool', 800, 170, 200, .5, .18, c => { const s = S([[14, 132], [70, 96], [150, 76], [230, 88], [310, 58], [400, 70], [490, 52], [580, 82], [660, 74], [740, 100], [788, 134], [680, 150], [400, 156], [130, 150]]); G(c, s, SILVER, { size: 24, w: 11, base: .85, ang: 0, sh: .15 }); K.hi(c, [[120, 104], [220, 104], [300, 86]], 9); K.hi(c, [[470, 82], [560, 98]], 7); for (const [x, y, r] of [[210, 60, 14], [520, 34, 18], [618, 56, 11]]) { fill(c, ell(x, y, r, r), '#f3f7ff'); outline(c, ell(x, y, r, r), 6); } }, 5);
  // the face for the hoop
  sprite('face/selene', 300, 300, 200, .5, .5, c => { c.beginPath(); c.arc(150, 150, 140, 0, TAU); c.clip(); fill(c, ell(150, 150, 142, 142), '#1c2659'); c.translate(150, 166); const k = 103 / R; c.scale(k, k); for (const q of [...PINS.slice(0, 6), ...PINS.slice(7), PINS[6]]) { c.save(); c.translate(...q.at); c.rotate(-q.r / 57.3); c.scale(.5, .5); (q.use.endsWith('pinm') ? pin(600, 'moon') : q.use.endsWith('pinb') ? pin(440, 34) : pin(560, 46))(c); c.restore(); } disc(c); c.save(); c.translate(0, -400); seam(c); c.restore();
    for (const s of [-1, 1]) { c.save(); c.translate(s * E, EY); lid(c); c.restore(); } c.translate(0, 372); lips(c); }, 5);
}
