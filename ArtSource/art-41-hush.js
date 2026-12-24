// Hush: a great night-felt owl with a bone heart for a face and her beak sewn shut. Feathers are blades of felt on steel needles; claws are upholsterer's hooks. Faces left.
{
  const K = window.K20, { S, G, ell } = K, B = 'boss/hush', P = 150;
  const NIGHT = ['#06050e', '#110f24', '#211e40', '#3d3966', '#7a72a4', '#cfc8e8'], COV = ['#0d0b1c', '#1f1c3c', '#38335f', '#5f5890', '#a199c8', '#e6e0f6'], BONE = ['#5a4a72', '#a393ab', '#d9ccd0', '#f7eee4', '#fffdf6'], SIL = '#cdc6ea', GOLD = '#ffe9ae', HOOK = ['#3a2c4c', '#8a6a5c', '#cfa56c', '#f7dfa8', '#fffbe6'];
  // a feather: felt blade on a steel quill, barred, with a soft fringe at the end (that is why she makes no sound). Grows from x,y along ang
  const plume = (c, x, y, L, ang, w, o = {}) => {
    const { seed = 1, cols = NIGHT, bars = 2, fringe = 1, lw = 9, curve = .1 } = o, r = Rng(seed), C = Math.cos(ang), Q = Math.sin(ang), at = (u, v) => { const X = u * L, Y = v * w + Math.sin(u * 3.14) * L * curve; return [x + X * C - Y * Q, y + X * Q + Y * C]; };
    if (fringe) for (let i = -5; i <= 5; i++) { const v = i * .085, u = 1 - Math.abs(v) * .5; ink(c, [at(u - .06, v), at(u + .03, v * 1.12), at(u + .07 + r.r(0, .035), v * 1.25)], 4.5, { col: '#8e86b8', t0: 0, t1: .6, seed: i + 9 }); }
    const sh = S([at(0, -.24), at(.3, -.46), at(.68, -.52), at(.92, -.34), at(1.01, 0), at(.92, .36), at(.66, .52), at(.3, .44), at(0, .24)]);
    G(c, sh, cols, { size: 13, seed, w: lw, sh: .18, flow: () => ang + .25, tone: (X, Y) => { const u = ((X - x) * C + (Y - y) * Q) / L, v = (-(X - x) * Q + (Y - y) * C) / w; return .3 + u * .24 - v * .22; }, in: () => { for (let k = 0; k < bars; k++) { const u = .9 - k * .2; ink(c, spline([at(u - .03, -.6), at(u + .02, 0), at(u - .03, .6)]), L * .05, { col: k ? '#5f5890' : SIL, t0: 0, t1: 0, a: k ? .8 : .85 }); } for (const s of [-1, 1]) for (let k = 0; k < 7; k++) ink(c, [at(.2 + k * .1, 0), at(.27 + k * .1, s * .42)], 2.4, { a: .5 }); } });
    ink(c, [at(0, 0), at(.5, 0), at(.96, 0)], 7, { t0: 0, t1: .3 }); ink(c, [at(.02, -.01), at(.5, -.01), at(.93, 0)], 3.4, { col: '#e6e9f6', t0: 0, t1: .4 });
  };
  // one row of felt scallops
  const scales = (c, pts, r, cols, seed = 1, mark = 1) => pts.forEach(([x, y, a = 1.57], i) => { const C = Math.cos(a), Q = Math.sin(a), at = (u, v) => [x + (u * C - v * Q) * r, y + (u * Q + v * C) * r]; G(c, S([at(-.7, -.8), at(.3, -.82), at(.92, -.4), at(1.05, 0), at(.92, .4), at(.3, .82), at(-.7, .8)]), cols, { size: r * .4, seed: seed + i, w: 7, sh: .22, tone: (X, Y) => .66 - ((X - x) * C + (Y - y) * Q) / r * .16 - (X - x) / r * .1 }); if (mark) ink(c, spline([at(.5, -.42), at(.74, 0), at(.5, .42)]), 5, { col: SIL, a: .85, t0: .3, t1: .3 }); });
  // ------------------------------------------------------------------ wings: the left one; the right is its mirror. Pivots: shoulder, wrist
  sprite(B + '.arm', 560, 520, P, 480 / 560, 1 - 130 / 520, c => {
    const bone = u => [480 - u * 380, 130 - Math.sin(u * 2.3) * 62];
    for (let i = 0; i < 8; i++) { const u = .98 - i * .125, [x, y] = bone(u); plume(c, x, y + 20, 290 - i * 8, 1.57 + (u - .35) * .42, 74, { seed: i + 3, curve: -.03 }); }
    for (const [k, r, cols] of [[92, 42, NIGHT], [48, 38, COV]]) scales(c, [...Array(9)].map((_, i) => { const u = .98 - i * .115, [x, y] = bone(u); return [x + (k === 48 ? 14 : 0), y + k, 1.57 + (u - .4) * .4]; }), r, cols, k);
    const top = [...Array(9)].map((_, i) => bone(i / 8)), e = spline(top); G(c, [...e.map(([x, y]) => [x, y - 24]), ...e.map(([x, y]) => [x, y + 30]).reverse()], COV, { size: 14, w: 10, seed: 6, tone: (x, y) => .7 - (y - 80) / 260 }); yarn(c, e.map(([x, y]) => [x, y - 18]), 15, SIL, { seed: 4, t0: .05, t1: .05 }); G(c, ell(102, 88, 33, 34), COV, { round: 1, w: 9 }); K.btn(c, 102, 88, 20, K.STEEL, { w: 5 });
  }, 5);
  sprite(B + '.hand', 640, 620, P, 540 / 640, 1 - 130 / 620, c => {
    for (let i = 0; i < 8; i++) { const a = 1.5 + i * .205, u = i / 7; plume(c, 540 - u * 34 + 10, 130 + 10 - u * 26, 300 + Math.sin(u * 2.2) * 165, a, 72 - u * 8, { seed: i + 21, bars: 3, curve: -.05 }); }
    scales(c, [...Array(6)].map((_, i) => { const a = 1.5 + i * .27; return [540 + Math.cos(a) * 92, 126 + Math.sin(a) * 92, a]; }), 42, NIGHT, 30); scales(c, [...Array(5)].map((_, i) => { const a = 1.55 + i * .32; return [544 + Math.cos(a) * 44, 124 + Math.sin(a) * 44, a]; }), 36, COV, 40);
    const e = spline([[566, 108], [505, 92], [420, 96], [318, 124]]); G(c, [...e.map(([x, y]) => [x, y - 14]), ...e.map(([x, y], i) => [x, y + 30 * (1 - i / e.length * .7)]).reverse()], COV, { size: 12, w: 9, seed: 7 }); yarn(c, e.map(([x, y]) => [x, y - 10]), 14, SIL, { seed: 5, t1: .4 }); G(c, ell(544, 112, 30, 30), COV, { round: 1, w: 9 }); K.btn(c, 544, 112, 19, K.STEEL, { w: 5 });
  }, 5);
  sprite(B + '.tail', 460, 360, P, .5, 1 - 40 / 360, c => { for (const i of [-2, 2, -1, 1, 0]) plume(c, 230 + i * 20, 30, 270 - Math.abs(i) * 14, 1.57 - i * .22, 78, { seed: i + 50, curve: 0 }); }, 5);
  // hip, shin and four upholstery needles. Pivot: the hip
  sprite(B + '.leg', 300, 400, P, .5, 1 - 40 / 400, c => {
    const hook = (x, y, a, L, k) => { const C = Math.cos(a), Q = Math.sin(a), at = (u, v) => [x + u * C - v * Q, y + u * Q + v * C], p = spline([at(0, 0), at(L * .45, -L * .24 * k), at(L * .85, -L * .1 * k), at(L, L * .34 * k)]); ink(c, p, 34, { t0: 0, t1: .75 }); ink(c, p, 20, { col: '#aeb6d6', t0: 0, t1: .8 }); ink(c, p.map(([X, Y]) => [X - 3, Y - 3]), 7, { col: '#ffffff', t0: .1, t1: .8 }); };
    hook(178, 262, .35, 76, 1); yarn(c, spline([[150, 150], [152, 210], [150, 262]]), 36, '#8a7a9c', { seed: 3, lo: .55 }); for (const [a, L] of [[2.65, 122], [2.05, 128], [1.35, 118]]) hook(150, 262, a, L, a > 1.6 ? -1 : 1); G(c, ell(150, 262, 30, 24), K.PLUM, { round: 1, w: 8 });
    for (let i = 0; i < 5; i++) plume(c, 106 + i * 22, 40, 150 - Math.abs(i - 2) * 16, 1.57 - (i - 2) * .12, 54, { seed: i + 60, bars: 1, curve: 0, lw: 8 });
  }, 5);
  // ------------------------------------------------------------------ body: a barrel of felt scales, breast paler
  sprite(B + '.body', 520, 640, P, .5, .5, c => {
    const s = S([[260, 30], [384, 70], [466, 200], [474, 360], [420, 500], [330, 588], [250, 610], [170, 584], [88, 494], [46, 356], [56, 200], [140, 72]]); G(c, s, NIGHT, { size: 26, seed: 3, w: 13, sh: .5, in: () => {
      const r = 46; for (let j = 8; j >= 0; j--) for (let i = -4; i <= 4; i++) { const x = 236 + i * 58 + (j % 2) * 29, y = 60 + j * 62, d = Math.hypot((x - 225) / 150, (y - 300) / 260); G(c, S([[x - r * .8, y - 30], [x - r * .84, y + 14], [x - r * .4, y + 44], [x, y + 52], [x + r * .4, y + 44], [x + r * .84, y + 14], [x + r * .8, y - 30]]), d < 1 ? ['#1f1c3c', '#4a4470', '#8a82ac', '#c9c0dc', '#f4eef8'] : COV, { size: 15, w: 7, seed: i + j * 9, sh: .2, tone: (X, Y) => (d < 1 ? .72 - d * .3 : .42) - (Y - y) / 260 - (X - 200) / 900 }); if (d < 1) { ink(c, spline([[x - 13, y + 8], [x, y + 28], [x + 13, y + 8]]), 9, { col: '#2a2550', t0: .3, t1: .3 }); } else ink(c, spline([[x - 16, y + 24], [x, y + 34], [x + 16, y + 24]]), 4.5, { col: '#8e86b8', a: .8 }); }
      const g = c.createLinearGradient(140, 0, 500, 0); g.addColorStop(0, 'rgba(6,4,18,0)'); g.addColorStop(.55, 'rgba(6,4,18,.1)'); g.addColorStop(1, 'rgba(6,4,18,.72)'); c.fillStyle = g; c.fillRect(0, 0, 520, 640); const h = c.createLinearGradient(0, 20, 0, 230); h.addColorStop(0, 'rgba(6,4,18,.85)'); h.addColorStop(1, 'rgba(6,4,18,0)'); c.fillStyle = h; c.fillRect(0, 0, 520, 240);
    } }); outline(c, s, 13, { seed: 5 });
  }, 5);
  // ------------------------------------------------------------------ head
  sprite(B + '.head', 520, 500, P, .5, .5, c => {
    for (let i = 0; i < 22; i++) { const a = i / 22 * 6.283 + .1; plume(c, 260 + Math.cos(a) * 130, 250 + Math.sin(a) * 124, 100, a, 52, { seed: i + 70, bars: 1, curve: 0, lw: 8 }); }
    G(c, blob(260, 250, 196, 184, 18, .02, 3), NIGHT, { size: 22, w: 11, seed: 6, tone: (x, y) => .62 - (x - 260) / 700 - (y - 250) / 620, flow: (x, y) => Math.atan2(y - 250, x - 260) }); for (let i = 0; i < 30; i++) { const a = i / 30 * 6.283; ink(c, [[260 + Math.cos(a) * 176, 250 + Math.sin(a) * 166], [260 + Math.cos(a) * 192, 250 + Math.sin(a) * 181]], 6, { col: SIL, t0: 0, t1: .4, a: .8 }); }
  }, 5);
  // swept-back horns of felt. Pivot: the root
  sprite(B + '.ear', 230, 330, P, .4, 50 / 330, c => { for (const [a, L, w, s] of [[-1.05, 210, 64, 1], [-1.62, 190, 62, 2], [-1.32, 262, 78, 3]]) plume(c, 90, 290, L, a, w, { seed: s + 90, bars: 2, curve: .07 }); G(c, ell(92, 288, 44, 30), COV, { w: 9, round: 1 }); }, 5);
  const heart = (k = 1, dy = 0) => [[200, 118], [250, 62], [330, 58], [384, 130], [372, 240], [312, 336], [244, 396], [200, 424], [156, 396], [88, 336], [28, 240], [16, 130], [70, 58], [150, 62]].map(([x, y]) => [200 + (x - 200) * k, 230 + (y - 230) * k + dy]);
  // the face: a heart cut from bone, sewn on all round. Wells for eyes, running down like tears
  sprite(B + '.mask', 400, 460, P * 1.12, .5, .5, c => {
    const s = S(heart()); G(c, s, BONE, { size: 24, w: 13, seed: 8, sh: .3, tone: (x, y) => .95 - (x - 90) / 620 - (y - 60) / 700 - Math.abs(x - 200) / 900, flow: (x, y) => Math.atan2(y - 210, x - 200), in: () => {
      for (let i = 0; i < 26; i++) { const a = i / 26 * 6.283 + .1; if (Math.sin(a) < -.75) continue; ink(c, [[200 + Math.cos(a) * 92, 214 + Math.sin(a) * 92], [200 + Math.cos(a) * 170, 214 + Math.sin(a) * 176]], 4, { col: '#8d7c9e', a: .55, t0: .2, t1: .5, seed: i }); }
      fill(c, S([[200, 110], [222, 200], [232, 330], [200, 420], [168, 330], [178, 200]]), '#fffdf6', .5);
    } });
    const q = S(heart(.88)); K.stitch(c, [...q, q[0]], 25, 14, 6, '#6f5f94'); 
    for (const d of [-1, 1]) { const X = x => 200 + d * x, w = S([[X(24), 214], [X(44), 172], [X(92), 138], [X(146), 132], [X(158), 172], [X(140), 232], [X(104), 268], [X(76), 320], [X(66), 350], [X(56), 306], [X(34), 260]]); fill(c, w, '#0b0718'); outline(c, w, 8, { seed: d + 3 }); ink(c, spline([[X(40), 164], [X(90), 122], [X(156), 112]]), 17, { t0: .4, t1: .5 }); ink(c, spline([[X(150), 236], [X(118), 272], [X(92), 318]]), 5, { col: '#8d7c9e', a: .8 }); }
    K.hi(c, [[36, 150], [60, 86], [104, 74]], 10, '#ffffff', .9);
  }, 5);
  // the beak, sewn shut
  sprite(B + '.gape', 170, 220, P, .5, .9, c => { const s = S([[85, 20], [130, 44], [146, 110], [112, 180], [85, 202], [58, 180], [24, 110], [40, 44]]); G(c, s, ['#06040a', '#170a24', '#34163c', '#5a2a4a'], { w: 9, size: 13, sh: 0, tone: (x, y) => .1 + smooth(110, 200, y) * .5 }); for (const [x, l] of [[62, 26], [108, 22]]) fill(c, S([[x - 7, 34], [x + 7, 34], [x, 34 + l]]), '#f7eee4'); }, 3);
  sprite(B + '.beak', 150, 190, P, .5, .9, c => { const s = S([[75, 18], [108, 40], [112, 88], [94, 138], [78, 172], [64, 140], [40, 90], [42, 40]]); G(c, s, HOOK, { size: 11, w: 10, seed: 4, tone: (x, y) => .95 - (x - 50) / 110 - y / 700 }); ink(c, spline([[76, 40], [80, 90], [78, 150]]), 4, { a: .5 }); K.hi(c, [[56, 50], [54, 84], [62, 114]], 7); fill(c, ell(60, 52, 4, 6), INK); fill(c, ell(92, 52, 4, 6), INK); }, 4);
  sprite(B + '.sew', 210, 170, P, .5, .5, c => { for (let i = 0; i < 4; i++) { const y = 34 + i * 34; yarn(c, spline([[34 + i * 9, y - 9], [105, y + 6], [176 - i * 9, y - 7]]), 11, i % 2 ? '#8e80c0' : '#b9aee2', { seed: i, t0: .06, t1: .06 }); for (const x of [34 + i * 9, 176 - i * 9]) fill(c, blob(x, y - 8, 6, 6, 8), INK); } yarn(c, spline([[70, 26], [100, 78], [140, 148]]), 9, '#b9aee2', { seed: 9 }); }, 3);
  sprite(B + '.snap', 260, 250, P, .5, .8, c => { for (const [x, a, L, s] of [[58, 1.9, 84, 1], [70, 1.7, 130, 2], [80, 2.2, 60, 3], [196, 1.3, 90, 4], [184, 1.5, 150, 5], [176, 1.1, 60, 6]]) yarn(c, spline([[x, 34 + s * 7], [x + Math.cos(a) * L * .5 + 6, 40 + s * 7 + Math.sin(a) * L * .5], [x + Math.cos(a) * L, 34 + s * 7 + Math.sin(a) * L]]), 10, s % 2 ? '#8e80c0' : '#b9aee2', { t1: .5, seed: s }); }, 3);
  // pin-heads, burning a long way in
  sprite(B + '.eye', 80, 80, P, .5, .5, c => { const s = blob(40, 40, 23, 25, 14, .02); fill(c, blob(40, 40, 29, 31, 14, .02), '#7a4a2a'); G(c, s, ['#c98a3a', GOLD, '#fff6d8', '#ffffff'], { w: 0, sh: 0, size: 7, tone: (x, y) => 1.05 - Math.hypot(x - 36, y - 36) / 36 }); fill(c, blob(40, 41, 7, 9, 8), '#1a0c1a'); }, 2);
  sprite(B + '.lash', 150, 100, P, .5, .5, c => { fill(c, S([[14, 40], [74, 26], [136, 34], [128, 66], [76, 82], [24, 72]]), '#cbbccb'); ink(c, spline([[14, 44], [74, 84], [136, 40]]), 11, { t0: .2, t1: .2 }); for (let i = 0; i < 4; i++) ink(c, [[36 + i * 26, 60 + (i % 3 ? 14 : 6)], [32 + i * 28, 84 + (i % 3 ? 8 : 0)]], 7, { t0: 0, t1: .6 }); }, 3);
  sprite(B + '.eyes', 460, 260, P, .5, .5, c => { for (const x of [150, 310]) { glow(c, x, 130, 70, '#ffd98a', .6); fill(c, blob(x, 130, 24, 26, 14, .02), '#fff1c4'); fill(c, blob(x, 131, 7, 10, 8), '#5a2a1a'); } }, 0);
  sprite(B + '.eyes.glow', 460, 260, P, .5, .5, c => { for (const x of [150, 310]) glow(c, x, 130, 60, '#ffd98a', .6); }, 0);
  // cracks let the dark out
  sprite(B + '.crack1', 400, 460, P * 1.12, .5, .5, c => { for (const [p, w] of [[[[356, 70], [318, 98], [336, 130], [300, 158]], 16], [[[372, 210], [330, 226], [318, 262]], 12], [[[336, 130], [370, 150]], 9]]) ink(c, p, w, { t0: .1, t1: .7 }); fill(c, S([[352, 66], [394, 92], [392, 132], [364, 112]]), '#0b0718'); }, 0);
  sprite(B + '.crack2', 400, 460, P * 1.12, .5, .5, c => { for (const [p, w] of [[[[186, 112], [204, 150], [184, 178], [208, 214]], 15], [[[92, 330], [132, 322], [140, 350], [176, 356]], 14], [[[30, 238], [70, 246], [82, 286]], 12], [[[204, 150], [236, 160]], 8]]) ink(c, p, w, { t0: .1, t1: .7 }); fill(c, S([[20, 232], [52, 248], [58, 300], [34, 276]]), '#0b0718'); fill(c, S([[70, 326], [100, 344], [124, 382], [96, 362]]), '#0b0718'); }, 0);
  // ------------------------------------------------------------------ what she throws, and what she is in the dark
  sprite(B + '.quill', 460, 150, 300, .5, .5, c => { c.translate(0, 10); ink(c, [[440, 65], [330, 65]], 20, { t0: .9, t1: 0 }); ink(c, [[446, 65], [330, 65]], 10, { col: '#eef0fb', t0: .9, t1: 0 }); plume(c, 372, 65, -330, 0, -112, { seed: 5, bars: 0, curve: 0, lw: 11, cols: ['#4a4470', '#8f86b8', '#c6bddf', '#efe9f8', '#ffffff'] }); for (const x of [90, 150, 210]) ink(c, spline([[x + 14, 16], [x - 6, 65], [x + 14, 114]]), 17, { col: '#2a2550', t0: .25, t1: .25 }); ink(c, [[372, 65], [60, 65]], 6, { t1: .4 }); G(c, ell(356, 65, 20, 19), K.STEEL, { w: 7, round: 1 }); }, 4);
  sprite(B + '.down', 120, 160, 200, .5, .5, c => plume(c, 60, 18, 118, 1.57, 58, { seed: 4, bars: 2, lw: 7 }), 3);
  const put = (c, n, x, y, r = 0, f = 1, k = 1) => { const q = SPR[B + '.' + n], im = draw(B + '.' + n), z = 100 / q.ppu * k; c.save(); c.translate(x, y); c.rotate(-r * Math.PI / 180); c.scale(z * f, z); c.drawImage(im, -q.px * q.w, -(1 - q.py) * q.h); c.restore(); };
  const wing = (c, x, y, a, h, f) => { const t = a * Math.PI / 180, wx = -2.53, wy = .29, X = wx * Math.cos(t) - wy * Math.sin(t), Y = wx * Math.sin(t) + wy * Math.cos(t); put(c, 'hand', x + f * X * 100, y - Y * 100, f * (a + h), f); put(c, 'arm', x, y, f * a, f); };
  sprite(B + '.shade', 1160, 760, 100, .5, 1 - 400 / 760, c => {
    c.save(); c.translate(580, 400); c.scale(.74, .74); c.translate(-580, -400); put(c, 'tail', 620, 520, 20); put(c, 'leg', 500, 500, -50, 1, 1.1); put(c, 'leg', 600, 520, -38, 1, 1.1); put(c, 'body', 580, 420); wing(c, 500, 340, -20, -8, 1); wing(c, 670, 340, -20, -8, -1); put(c, 'ear', 640, 170, -20); put(c, 'ear', 500, 170, 14, -1); put(c, 'head', 565, 250); put(c, 'mask', 555, 255, 0, 1, .98); c.restore();
    c.globalCompositeOperation = 'source-atop'; c.fillStyle = 'rgba(16,8,38,.9)'; c.fillRect(0, 0, 1160, 760); const g = c.createRadialGradient(560, 380, 100, 560, 380, 600); g.addColorStop(0, 'rgba(90,60,160,.0)'); g.addColorStop(1, 'rgba(150,120,220,.5)'); c.fillStyle = g; c.fillRect(0, 0, 1160, 760); c.globalCompositeOperation = 'source-over'; put(c, 'eyes', 561, 298, 0, 1, .54);
  }, 3);
  // the dark she brings: clear round Bead, night beyond
  sprite(B + '.dark', 1000, 1000, 14, .5, .5, c => { const g = c.createRadialGradient(500, 500, 40, 500, 500, 134); g.addColorStop(0, 'rgba(7,4,20,0)'); g.addColorStop(.35, 'rgba(7,4,20,.28)'); g.addColorStop(.75, 'rgba(7,4,20,.86)'); g.addColorStop(1, 'rgba(7,4,20,1)'); c.fillStyle = g; c.fillRect(0, 0, 1000, 1000); }, 0);
  // the chalk curve she is about to fly: a ribbon, tiling along x
  sprite(B + '.chalk', 256, 128, 100, .5, .5, c => {
    c.fillStyle = 'rgba(226,218,255,.09)'; c.fillRect(0, 8, 256, 112); const r = Rng(7);
    for (let i = -4; i < 9; i++) { const x = i * 32; c.save(); c.globalAlpha = .42; ink(c, spline([[x, 116], [x + 44, 66], [x + 92, 12]]), 6, { col: '#efeaff', t0: .2, t1: .2, seed: ((i % 8) + 8) % 8 + 2 }); c.restore(); }
    for (const y of [10, 118]) { c.strokeStyle = '#ffffff'; c.lineCap = 'butt'; for (const [w, o, d] of [[7, 0, 1.6], [3, 4, 2.6]]) { c.lineWidth = w; c.globalAlpha = w > 5 ? .95 : .5; c.beginPath(); for (let x = -4; x <= 260; x += 4) { const Y = y + (y < 60 ? o : -o) + Math.sin(x / 256 * 6.283 * 3 + y) * d; x < 0 ? c.moveTo(x, Y) : c.lineTo(x, Y); } c.stroke(); } c.globalAlpha = 1; }
  }, 0);
  sprite(B + '.gust', 700, 160, 100, .5, .5, c => { const r = Rng(5); for (let i = 0; i < 13; i++) { const y = 20 + i * 10, x = r.r(10, 150); ink(c, spline([[x, y], [lerp(x, 690, .5), y + r.r(-12, 12)], [r.r(500, 690), y + r.r(-8, 8)]]), r.r(4, 9), { col: i % 3 ? '#e6e0f6' : '#8e86b8', a: .8, t0: .5, t1: .3, seed: i }); } }, 2);
  rig(B, [
    { art: B + '.tail', x: .15, y: 1.35 }, { art: B + '.leg', x: .55, y: 1.25, f: 1 }, { art: B + '.leg', x: -.55, y: 1.25 }, { art: B + '.body', x: .05, y: 2.45 },
    { art: B + '.hand', x: 3.6, y: 3.4, f: 1 }, { art: B + '.arm', x: 1.05, y: 3.15, f: 1 }, { art: B + '.hand', x: -3.6, y: 3.4 }, { art: B + '.arm', x: -1.05, y: 3.15 },
    { art: B + '.ear', x: .75, y: 5.05, r: -24 }, { art: B + '.ear', x: -1.0, y: 5.05, r: 18, f: 1 }, { art: B + '.head', x: -.15, y: 4.2 },
    { art: B + '.mask', x: -.22, y: 4.12 }, { art: B + '.crack1', x: -.22, y: 4.12 }, { art: B + '.crack2', x: -.22, y: 4.12 }, { art: B + '.eyes.glow', x: -.26, y: 4.32 }, { art: B + '.eye', x: -.79, y: 4.32, m: 'look', a: .07 }, { art: B + '.eye', x: .27, y: 4.32, m: 'look', a: .07 }, { art: B + '.lash', x: -.8, y: 4.3 }, { art: B + '.lash', x: .34, y: 4.3, f: 1 },
    { art: B + '.gape', x: -.23, y: 3.98 }, { art: B + '.beak', x: -.23, y: 4.16 }, { art: B + '.sew', x: -.23, y: 3.6 }, { art: B + '.snap', x: -.23, y: 3.8 },
  ].map(p => ({ m: 'none', ...p })));
  sprite('face/hush', 300, 300, 200, .5, .5, c => { const ci = ell(150, 150, 140, 140, 0, 40); fill(c, ci, '#3a1238'); clipTo(c, ci, () => { glow(c, 150, 120, 180, '#cd7f9d', .55); put(c, 'body', 158, 330); put(c, 'ear', 212, 70, -24); put(c, 'ear', 86, 70, 18, -1); put(c, 'head', 152, 158, 0, 1, .82); put(c, 'mask', 146, 164, 0, 1, .86); for (const x of [98, 190]) put(c, 'eye', x, 146, 0, 1, .95); put(c, 'beak', 145, 160, 0, 1, .86); put(c, 'sew', 145, 212, 0, 1, .86); }); outline(c, ci, 9); }, 4);
}
