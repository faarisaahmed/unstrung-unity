// A pinch of cotton: round tufts pulled out of one another, wisps coming loose, hardly any line. These fly on every landing and every hit.
{
  for (const v of [0, 1, 2]) { const s0 = SPR['fx/puff' + v]; sprite('fx/puff' + v, 150, 150, s0 ? s0.ppu : 150, .5, .5, c => { const r = Rng(31 + v * 7), T = []; const n = 6 + v; for (let i = 0; i < n; i++) { const a = i / n * 6.283 + r.r(-.25, .25), d = r.r(20, 27); T.push([75 + Math.cos(a) * d, 75 + Math.sin(a) * d * .82, r.r(17, 26)]); } T.push([75, 73, 31]);
    for (const [x, y, R] of T) fill(c, blob(x, y, R + 3.2, R + 3.2, 14, .05, x), '#6c5f8c', .75);
    for (const [x, y, R] of T) paint(c, blob(x, y, R, R, 14, .05, x), { cols: ['#a898bc', '#cfc3d4', '#ece4ea', '#ffffff'], size: 13, seed: x | 0, layers: 3, tone: (X, Y) => 1.02 - (Y - 40) / 105 - (X - 40) / 420, flow: (X, Y) => Math.atan2(Y - y, X - x) + 1.4 });
    for (let i = 0; i < 9; i++) { const a = r.r(0, 6.283), R = r.r(34, 44), q = spline([[75 + Math.cos(a) * R, 75 + Math.sin(a) * R * .86], [75 + Math.cos(a + .3) * (R + 9), 75 + Math.sin(a + .3) * (R + 7) * .9], [75 + Math.cos(a + .7) * (R + 13), 75 + Math.sin(a + .7) * (R + 9) * .9]]); ink(c, q, 3, { col: i % 3 ? '#fbf6f8' : '#8d7fa8', t0: .1, t1: .9, a: .85 }); }
    for (let i = 0; i < 3; i++) { const [x, y, R] = T[(i * 2 + v) % n]; ink(c, spline([[x - R * .5, y + R * .1], [x, y - R * .4], [x + R * .45, y], [x + R * .1, y + R * .3]]), 2.6, { col: '#8d7fa8', a: .7 }); } }, 3); }
}
