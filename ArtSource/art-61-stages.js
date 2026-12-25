// Backdrops for the hardest fights: stage/<boss id>. One big simple shape in close tones, dark or middling behind the fighting band, so that boss, Bead and warnings stand out.
// 1600 x 900, stretched over the whole view by Scenery. The floor of an arena lies near y = 735; what is under it is hardly ever seen.
{
  const W = 1600, H = 900, T = Math.PI * 2;
  const rect = [[-20, -20], [W + 20, -20], [W + 20, H + 20], [-20, H + 20]];
  const arc = (x, y, rx, ry, a0, a1, n = 60) => Array.from({ length: n + 1 }, (_, i) => { const a = a0 + (a1 - a0) * i / n; return [x + Math.cos(a) * rx, y + Math.sin(a) * ry]; });
  const oval = (x, y, rx, ry = rx, n = 120) => arc(x, y, rx, ry, 0, T, n).slice(0, -1);
  /// the wall of colour: light = [x, y, reach] is where it is a little paler
  const wall = (c, cols, light, seed, flow = () => .15, size = 120) => paint(c, rect, { cols, size, seed, layers: 3, alpha: .42, bend: .3, flow, tone: (x, y) => 1 - clamp(Math.hypot((x - light[0]) * .8, y - light[1]) / light[2]) + (n2(x / 260, y / 200 + seed) - .5) * .22 });
  const body = (c, p, cols, tone, o = {}) => paint(c, p, { cols, tone, size: 80, layers: 3, alpha: .42, seed: 5, flow: () => 1.4, ...o });
  /// a drawn line, never black: a darker or paler tone of what it lies on
  const ln = (c, p, w, col, a = .5, o = {}) => ink(c, p.length > 12 ? p : spline(p, false, 6), w, { col, a, t0: .15, t1: .15, wob: .35, ...o });
  const rim = (c, p, w, col, a = .5, seed = 1) => ink(c, [...p, p[0], p[1]], w, { closed: true, col, a, wob: .4, seed });
  const edge = (c, col, a = .75) => { let g = c.createRadialGradient(W / 2, H * .47, H * .5, W / 2, H * .47, W * .62); g.addColorStop(0, css(col, 0)); g.addColorStop(1, css(col, a)); c.fillStyle = g; c.fillRect(0, 0, W, H); };
  const foot = (c, y, col, a = .6) => { const g = c.createLinearGradient(0, y, 0, H); g.addColorStop(0, css(col, 0)); g.addColorStop(1, css(col, a)); c.fillStyle = g; c.fillRect(0, y, W, H - y); };
  const stage = (id, fn) => sprite('stage/' + id, W, H, 100, .5, .5, c => fn(c, Rng(id.length * 31 + id.charCodeAt(0))), 0);

  // one tall glasshouse arch, bottle green
  stage('glassmoths', c => {
    wall(c, ['#0a1d1b', '#0f2a25', '#17382d'], [800, 380, 800], 3, () => 1.4);
    const arch = (k, y0 = 60) => [[800 - 430 * k, 960], [800 - 430 * k, 470], ...spline([[800 - 430 * k, 470], [800 - 380 * k, 300], [800 - 230 * k, 150 + 60 * (1 - k)], [800, y0 + 90 * (1 - k)]], false, 8), ...spline([[800, y0 + 90 * (1 - k)], [800 + 230 * k, 150 + 60 * (1 - k)], [800 + 380 * k, 300], [800 + 430 * k, 470]], false, 8), [800 + 430 * k, 960]];
    body(c, arch(1), ['#1b4336', '#25533f', '#30634a'], (x, y) => 1 - clamp(Math.hypot(x - 800, y - 330) / 620));
    const bar = '#0f2c27'; clipTo(c, arch(1), () => { for (const x of [-215, 0, 215]) ln(c, [[800 + x, 980], [800 + x, 120]], 11, bar, .75, { seed: x }); for (const y of [470, 690]) ln(c, [[350, y], [800, y - 3], [1250, y]], 11, bar, .75, { seed: y }); for (const s of [-1, 1]) { ln(c, arc(800, 470, 215, 330, -Math.PI / 2, s > 0 ? 0 : -Math.PI), 9, bar, .65); } });
    rim(c, arch(1), 20, bar, .85); rim(c, arch(1.07, 28), 5, '#3a6b50', .35); edge(c, '#061312'); foot(c, 640, '#071513', .55);
  });
  // one crystal, standing as tall as the hall
  stage('prismwarden', c => {
    wall(c, ['#4a2749', '#5c3359', '#6d4068'], [800, 380, 900], 5, () => -.35);
    const top = [760, 40], P = [top, [1010, 215], [1060, 960], [530, 960], [590, 190]], A = [top, [820, 270], [800, 960], [530, 960], [590, 190]], B = [top, [1010, 215], [1060, 960], [800, 960], [820, 270]], L = [top, [820, 270], [590, 190]];
    body(c, A, ['#6a4672', '#7a5583', '#8a6592'], (x, y) => .9 - (x - 540) / 500 - (y - 200) / 1400, { flow: () => 1.5 }); body(c, B, ['#4f345f', '#5a3e6b', '#664877'], (x, y) => .75 - (y - 200) / 1100, { flow: () => 1.6 }); body(c, L, ['#80608c', '#8f6d99'], () => .6, { flow: () => .3 });
    const E = (a, b, w, al) => ln(c, [a, [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2], b], w, '#b698ba', al); E(top, [820, 270], 5, .45); E([820, 270], [800, 960], 5, .4); E([590, 190], [820, 270], 4, .4); E([820, 270], [1010, 215], 4, .25); rim(c, P, 9, '#371f3e', .65); edge(c, '#251228'); foot(c, 660, '#2a142c', .55);
  });
  // one huge looking-glass with a single crack
  stage('reflection', c => {
    wall(c, ['#3d2240', '#4a2b4c', '#573557'], [800, 400, 900], 7, () => .9);
    const O = oval(800, 420, 560, 360); body(c, O, ['#6d4a6c', '#7e5b7c', '#906d8c'], (x, y) => .55 + (420 - y) / 1000 - (x - 800) / 1700, { flow: () => -.7 });
    clipTo(c, O, () => { for (const [x, w] of [[520, 70], [640, 26], [1120, 44]]) { c.globalAlpha = .1; fill(c, [[x + 260, 0], [x + 260 + w, 0], [x - 140 + w, 900], [x - 140, 900]], '#e6cfe0'); } c.globalAlpha = 1; const k = [[930, 40], [905, 130], [950, 215], [890, 330], [925, 420], [860, 520], [880, 610], [820, 800]]; ln(c, k.flatMap((p, i) => i ? [[(p[0] + k[i - 1][0]) / 2, (p[1] + k[i - 1][1]) / 2], p] : [p]), 7, '#40243f', .7); ln(c, [[890, 330], [800, 372], [730, 366]], 4, '#40243f', .55); ln(c, [[925, 420], [1010, 455], [1060, 520]], 4, '#40243f', .55); });
    rim(c, oval(800, 420, 578, 378), 30, '#331a36', .85); rim(c, oval(800, 420, 596, 396), 4, '#8a6687', .4); edge(c, '#1d0e20'); foot(c, 680, '#22112a', .5);
  });
  // one enormous bell
  stage('carillon', c => {
    wall(c, ['#33475a', '#405669', '#506778'], [800, 330, 950], 9, () => .1);
    const L = [[800, 20], [720, 40], [650, 110], [610, 230], [585, 380], [530, 520], [420, 640], [370, 690]], S = spline(L, false, 8), R = S.map(([x, y]) => [1600 - x, y]).reverse(), B = [...S, ...spline([[370, 690], [560, 735], [800, 748], [1040, 735], [1230, 690]], false, 8), ...R];
    body(c, B, ['#22313f', '#2a3b4a', '#344757'], (x, y) => .85 - Math.abs(x - 690) / 520, { flow: (x) => 1.57 + (800 - x) / 900 }); const sag = (y, w, d) => spline([[800 - w, y], [800 - w / 2, y + d * .8], [800, y + d], [800 + w / 2, y + d * .8], [800 + w, y]], false, 8);
    clipTo(c, B, () => { ln(c, sag(200, 200, 26), 7, '#486074', .5); ln(c, sag(222, 200, 27), 3, '#486074', .4); ln(c, sag(560, 320, 46), 9, '#486074', .5); ln(c, sag(590, 340, 48), 3, '#486074', .4); }); rim(c, B, 7, '#17232e', .6); body(c, oval(800, 792, 74, 62), ['#1d2a36', '#273644'], () => .5); edge(c, '#141f2a'); foot(c, 700, '#141f2a', .5);
  });
  // one slow wheel of wind
  stage('galeharrow', c => {
    wall(c, ['#62717c', '#74838c', '#87949a'], [800, 390, 950], 11, (x, y) => Math.atan2(y - 390, x - 800) + 1.75);
    const curl = (a0, w0, col, a) => { const P = [], Q = []; for (let i = 0; i <= 150; i++) { const t = i / 150, an = a0 + t * 5.4, r = 60 + 1050 * Math.pow(t, 1.35), w = w0 * (.12 + t) * Math.sin(Math.PI * Math.min(1, t * 1.06 + .02)) + 2; P.push([800 + Math.cos(an) * (r - w), 390 + Math.sin(an) * (r - w) * .62]); Q.push([800 + Math.cos(an) * (r + w), 390 + Math.sin(an) * (r + w) * .62]); } const s = [...P, ...Q.reverse()]; c.globalAlpha = a; fill(c, s, col); c.globalAlpha = 1; return P; };
    for (let i = 0; i < 3; i++) { const p = curl(i * T / 3 + .4, 105, '#5a6974', .42); ln(c, p, 4, '#4a5863', .35, { seed: i }); curl(i * T / 3 + 1.25, 34, '#929ea3', .24); } glow(c, 800, 390, 300, '#b3babb', .22); edge(c, '#33404b', .8); foot(c, 640, '#33404b', .55);
  });
  // one open book, tall as the hall
  stage('quill', c => {
    wall(c, ['#262042', '#2f284d', '#393159'], [800, 350, 900], 13, () => 1.3);
    for (const s of [1, -1]) { const X = x => 800 + x * s, P = [[X(0), 190], ...spline([[X(0), 190], [X(120), 120], [X(330), 104], [X(610), 150]], false, 8), ...spline([[X(610), 150], [X(622), 420], [X(618), 690]], false, 8), ...spline([[X(618), 690], [X(330), 640], [X(130), 660], [X(0), 740]], false, 8)]; body(c, P.map(([x, y]) => [x + 14 * s, y + 22]), ['#1c1735', '#221c3e'], () => .4); body(c, P, ['#4d4568', '#5b5276', '#696083'], (x, y) => .25 + clamp(Math.abs(x - 800) / 420) * .6 - (y > 560 ? .15 : 0), { flow: () => 0 });
      clipTo(c, P, () => { for (let i = 0; i < 8; i++) { const y = 225 + i * 48, e = i === 7 ? 360 : 545; ln(c, [[X(70), y + 6], [X(200), y - 28], [X(360), y - 30], [X(e), y - 10]], 6, '#3b3357', .42, { seed: i + s * 9 }); } const g = c.createLinearGradient(X(0), 0, X(130), 0); g.addColorStop(0, css('#1b1634', .8)); g.addColorStop(1, css('#1b1634', 0)); c.fillStyle = g; c.fillRect(Math.min(X(0), X(130)), 0, 130, H); }); rim(c, P, 6, '#1a1533', .6); }
    edge(c, '#120e26'); foot(c, 680, '#120e26', .5);
  });
  // one stain on the page, still running
  stage('inkwraith', (c, r) => {
    wall(c, ['#69698a', '#7a7a99', '#8d8ca7'], [800, 380, 950], 15, () => .05);
    const p = []; for (let i = 0; i < 48; i++) { const a = i / 48 * T, k = 1 + (n1(i * .55 + 3) - .5) * .13 + (i % 7 === 0 ? .05 : 0); p.push([800 + Math.cos(a) * 470 * k, 350 + Math.sin(a) * 300 * k]); } const S = spline(p, true, 8); const runs = [[560, 46, 760], [690, 24, 700], [905, 60, 860], [1075, 28, 660]]; const cols = ['#57567a', '#5f5e82', '#67668a'];
    for (const [x, w, y] of runs) { const q = spline([[x - w, 520], [x - w * .55, 620], [x - w * .5, y - w], [x, y], [x + w * .5, y - w], [x + w * .55, 620], [x + w, 520]], false, 6); body(c, q, cols, () => .5); rim(c, q, 3, '#4a496c', .3); } body(c, S, cols, (x, y) => clamp(Math.hypot((x - 800) * .64, y - 350) / 330) * .7, { flow: (x, y) => Math.atan2(y - 350, x - 800) }); rim(c, S.map(([x, y]) => [800 + (x - 800) * .985, 350 + (y - 350) * .985]), 12, '#4c4b70', .42);
    for (const [x, y, q] of [[1330, 190, 17], [1375, 235, 8], [255, 520, 13]]) fill(c, blob(x, y, q, q, 10, .1, x), '#5c5b80', .7); edge(c, '#35345a', .75); foot(c, 660, '#35345a', .5);
  });
  // one great hive with its mouth open
  stage('gnash', c => {
    wall(c, ['#1f240f', '#282e14', '#33391a'], [800, 330, 850], 17, () => .1);
    let prev = 0; const tiers = [[40, 150], [120, 270], [215, 370], [320, 445], [435, 490], [555, 500], [675, 470], [790, 400]]; for (const [i, [y, w]] of tiers.entries()) { const b = [...spline([[800 - w, y + 60], [800 - w * .97, y + 5], [800 - w * .6, y - 32], [800, y - 44], [800 + w * .6, y - 32], [800 + w * .97, y + 5], [800 + w, y + 60]], false, 8), ...spline([[800 + w, y + 60], [800 + w * .96, y + 116], [800, y + 150], [800 - w * .96, y + 116], [800 - w, y + 60]], false, 8)]; body(c, b, ['#363c1a', '#424921', '#4e5528'], (x, yy) => .85 - Math.abs(x - 760) / (w * 1.25) - (yy - y) / 420, { seed: i + 4, flow: () => 0 }); rim(c, b, 6, '#1d210d', .5, i); }
    const M = oval(800, 470, 165, 190); body(c, M, ['#22280f', '#2a3013'], () => .4); rim(c, M, 12, '#1d210d', .8); rim(c, oval(800, 470, 180, 206), 4, '#6b7238', .4); edge(c, '#0f1207'); foot(c, 660, '#0f1207', .55);
  });
  // one six-sided window of dull amber
  stage('stingercourt', c => {
    wall(c, ['#1d200e', '#262811', '#302f14'], [800, 380, 850], 19, () => .8);
    const hex = R => { const o = []; for (let i = 0; i < 6; i++) { const a = -Math.PI / 2 + i * T / 6, b = a + T / 6, A = [800 + Math.cos(a) * R, 390 + Math.sin(a) * R], B = [800 + Math.cos(b) * R, 390 + Math.sin(b) * R]; for (let k = 0; k < 8; k++) o.push([lerp(A[0], B[0], k / 8), lerp(A[1], B[1], k / 8)]); } return o; };
    body(c, hex(470), ['#2b2a10', '#343114'], () => .5); body(c, hex(405), ['#40361a', '#4d401c', '#5a4b20'], (x, y) => 1 - clamp(Math.hypot(x - 800, y - 390) / 460), { flow: (x, y) => Math.atan2(y - 390, x - 800) + 1.57 }); body(c, hex(215), ['#4f421c', '#5c4d21'], () => .6); for (let i = 0; i < 6; i++) { const a = -Math.PI / 2 + i * T / 6; ln(c, [215, 280, 340, 405].map(R => [800 + Math.cos(a) * R, 390 + Math.sin(a) * R]), 10, '#312a10', .7, { seed: i, t0: 0, t1: 0 }); }
    rim(c, hex(215), 9, '#312a10', .7); rim(c, hex(405), 14, '#1c1b0b', .85); rim(c, hex(470), 5, '#6b6230', .35); edge(c, '#0f1007'); foot(c, 670, '#0f1007', .5);
  });
  // northern lights over one bare ridge
  stage('rimehorn', c => {
    wall(c, ['#255468', '#30657a', '#3c7588'], [800, 300, 950], 21, () => 1.45);
    for (const [y, h, a, sd] of [[230, 260, .26, 1], [360, 300, .2, 4]]) for (let x = -10; x < W + 10; x += 5) { const Y = y + Math.sin(x / 260 + sd) * 85 + Math.sin(x / 97 + sd * 2) * 16, k = .55 + .45 * n1(x / 34 + sd * 20), g = c.createLinearGradient(0, Y - h, 0, Y + 60); g.addColorStop(0, css('#8fd0c8', 0)); g.addColorStop(.7, css('#86c6bf', a * k)); g.addColorStop(.86, css('#a5dacd', a * k * 1.3)); g.addColorStop(1, css('#a5dacd', 0)); c.fillStyle = g; c.fillRect(x, Y - h, 5.6, h + 60); }
    const R = [...spline([[-20, 600], [180, 566], [420, 590], [700, 530], [900, 480], [1080, 530], [1330, 600], [1620, 570]], false, 8), [1620, 920], [-20, 920]]; body(c, R, ['#1f4a5e', '#28586c', '#33667a'], (x, y) => .8 - (y - 500) / 330 - (x > 900 ? .28 : 0), { flow: () => .2 }); ln(c, R.slice(0, -2), 6, '#6fa5ad', .5); ln(c, [[900, 484], [930, 560], [915, 640], [960, 740]], 5, '#1d4356', .4); edge(c, '#123344'); foot(c, 680, '#123344', .5);
  });
  // one shut gate, taller than the snow
  stage('sentinel', c => {
    wall(c, ['#143344', '#1b4053', '#234c60'], [800, 340, 900], 23, () => 1.4);
    const A = k => [[800 - 400 * k, 960], [800 - 400 * k, 420], ...arc(800, 420, 400 * k, 340 * k, -Math.PI, 0, 50), [800 + 400 * k, 960]]; body(c, A(1.17), ['#122c3b', '#183646'], () => .5); rim(c, A(1.17), 5, '#3c6a7b', .4); body(c, A(1), ['#24485a', '#2c5568', '#366376'], (x, y) => .85 - (y - 150) / 900 - Math.abs(x - 700) / 1100); const d = '#143040';
    clipTo(c, A(1), () => { for (const x of [-300, -200, -100, 100, 200, 300]) ln(c, [[800 + x, 960], [800 + x + 3, 60]], 5, d, .5, { seed: x }); ln(c, [[800, 960], [800, 60]], 15, d, .9); for (const y of [300, 610]) { body(c, [[390, y], [1210, y], [1210, y + 46], [390, y + 46]], ['#1a3a4a', '#204454'], () => .5, { size: 40 }); ln(c, [[390, y], [800, y + 2], [1210, y]], 4, '#54818f', .4); } }); rim(c, A(1), 14, d, .85); for (const s of [-1, 1]) rim(c, oval(800 + s * 62, 480, 34, 40), 11, d, .8); edge(c, '#0a1c27'); foot(c, 680, '#0a1c27', .5);
  });
  // the warp, going up for ever
  stage('weaver', (c, r) => {
    wall(c, ['#2b2a31', '#3a3941', '#4c4a52'], [800, 470, 720], 25, () => 1.57); for (let i = 0; i <= 44; i++) { const u = (i - 22) / 22, x0 = 800 + u * 850, x1 = 800 + u * 770, near = i % 4 === 0, q = 1 - Math.abs(u) * .55; ln(c, [[x0, 940], [lerp(x0, x1, .3), 640], [lerp(x0, x1, .66), 300], [x1, -30]], near ? 7 : 3.2, near ? '#85828a' : '#6b6871', (near ? .5 : .42) * q, { seed: i, t0: 0, t1: .5 }); }
    const g = c.createLinearGradient(0, 0, 0, 380); g.addColorStop(0, css('#121117', .95)); g.addColorStop(1, css('#121117', 0)); c.fillStyle = g; c.fillRect(0, 0, W, 380); edge(c, '#121117', .8); foot(c, 660, '#17161c', .6);
  });
  // a black sea, and the moon with its back turned
  stage('selene', (c, r) => {
    wall(c, ['#0c1330', '#121b3e', '#19254d'], [800, 330, 800], 27, () => .1); glow(c, 800, 330, 640, '#5a6ca6', .3); const M = oval(800, 330, 335); body(c, M, ['#101a3c', '#16214a', '#1d2a57'], (x, y) => .5 + (y - 330) / 900 + (n2(x / 90, y / 80) - .5) * .6, { flow: (x, y) => Math.atan2(y - 330, x - 800) + 1.57 }); rim(c, M, 7, '#8d9dcb', .55); ink(c, arc(800, 330, 337, 337, -2.75, -.5, 90), 13, { col: '#a9b7dd', a: .5, t0: .5, t1: .5 });
    const sea = [[-20, 600], [W + 20, 600], [W + 20, H + 20], [-20, H + 20]]; body(c, sea, ['#070c20', '#0b122b', '#101936'], (x, y) => .75 - (y - 600) / 260 - Math.abs(x - 800) / 1100, { flow: () => 0, size: 60 }); ln(c, [[-20, 600], [400, 601], [800, 599], [1200, 601], [1620, 600]], 3, '#5c6c9d', .5); for (let i = 0; i < 26; i++) { const y = 610 + i * i * .42, w = 330 * (1 - i / 34) * r.r(.35, 1), x = 800 + r.r(-60, 60); ln(c, [[x - w, y], [x, y + 1.5], [x + w, y]], 3 + i * .12, '#5a699b', .36, { t0: .45, t1: .45, seed: i }); } edge(c, '#050917');
  });
  // an empty cocoon
  stage('hollowthread', (c, r) => {
    wall(c, ['#33294f', '#3f335e', '#4b3e6c'], [800, 380, 900], 29, () => 1.4);
    const eye = (k, j = 0) => { const L = spline([[800, 390 - 420 * k], [800 - 60 * k, 390 - 385 * k], [800 - 250 * k, 390 - 240 * k], [800 - 345 * k + j, 390], [800 - 260 * k, 390 + 240 * k], [800 - 70 * k, 390 + 385 * k], [800, 390 + 400 * k]], false, 8); return [...L, ...L.map(([x, y]) => [1600 - x + j, y]).reverse()]; }; body(c, eye(1.18), ['#2a2144', '#32284f', '#3b305b'], (x) => .6 - (x - 700) / 900); for (let i = 0; i < 26; i++) { const k = 1.03 + i * .006, y = 40 + i * 28; const w = 385 * Math.sqrt(Math.max(0, 1 - Math.pow((y - 390) / 470, 2))); clipTo(c, eye(1.18), () => ln(c, [[800 - w, y], [800 - w * .3, y + 34], [800 + w * .4, y + 26], [800 + w, y - 18]], 4, '#5c4d80', .38, { seed: i })); }
    body(c, eye(.9), ['#50456c', '#5c5079', '#695d86'], (x, y) => 1 - clamp(Math.hypot(x - 800, y - 390) / 420), { flow: () => 1.57 }); rim(c, eye(.9), 12, '#2a2144', .75); rim(c, eye(1.18), 5, '#6a5b90', .35); ln(c, [[800, -20], [806, 10], [798, 30]], 7, '#7a6d96', .6); edge(c, '#1a1230'); foot(c, 700, '#1a1230', .5);
  });
  // one tear in the dark cloth
  stage('unraveller', (c, r) => {
    wall(c, ['#1e0b28', '#290f35', '#341443'], [800, 390, 850], 31, () => 1.5); for (let i = 0; i < 40; i++) ln(c, [[i * 41, -10], [i * 41 + 8, 450], [i * 41 - 4, 910]], 2, '#40194f', .28, { seed: i }); glow(c, 800, 400, 660, '#8a3a94', .2);
    const mid = t => 960 - t * 330 + Math.sin(t * 7) * 30, w = t => 132 * Math.pow(Math.sin(Math.PI * clamp(t)), 1.25), L = [], R = [], ly = t => -60 + t * 900; for (let i = 0; i <= 12; i++) { const t = i / 12; L.push([mid(t) - w(t) * (1 + .16 * Math.sin(i * 2.1)), ly(t)]); R.push([mid(t) + w(t) * (1 + .16 * Math.cos(i * 1.7)), ly(t)]); } const l = spline(L, false, 8), q = spline(R, false, 8), lip = (p, s) => p.map(([x, y], i) => [x + s * (6 + 30 * n1(i * .035 + s * 7) * Math.sin(i / p.length * Math.PI)), y]);
    body(c, [...l, ...[...q].reverse()], ['#46184f', '#5a215f', '#6f2f74'], (x, y) => 1.05 - clamp(Math.abs(y - 400) / 430), { flow: () => 1.7 }); for (const [p, s] of [[l, -1], [q, 1]]) { fill(c, [...p, ...lip(p, s).reverse()], '#431b50', .95); ln(c, lip(p, s), 4, '#7f418a', .45); ln(c, p, 9, '#14061b', .8); }
    for (const t of [.3, .42, .54, .66]) { const y = ly(t), m = mid(t), k = w(t) + 44; ln(c, [[m - k, y - 18], [m, y + 16], [m + k, y + 4]], 6, '#17081f', .6, { t0: 0, t1: 0, seed: t * 90 }); ln(c, [[m - k, y - 21], [m, y + 12], [m + k, y]], 4, '#a06aa8', .5, { t0: 0, t1: 0, seed: t * 90 }); }
    edge(c, '#0e0414'); foot(c, 700, '#0e0414', .5);
  });
  // one low red sun and the dune it goes down behind
  stage('lintking', c => {
    wall(c, ['#4a2113', '#5b2a17', '#6b351d'], [800, 420, 900], 33, () => .05); const S = oval(800, 400, 345); body(c, S, ['#7a3b1d', '#8b4722', '#9a5429'], (x, y) => .9 - (y - 100) / 620, { flow: () => 0 }); rim(c, S, 6, '#a9673a', .4); for (const [y, h] of [[430, 9], [482, 14], [536, 20]]) clipTo(c, S, () => { c.globalAlpha = .55; fill(c, [[400, y], [1200, y + 5], [1200, y + h + 5], [400, y + h]], '#5b2a17'); c.globalAlpha = 1; });
    const D = [...spline([[-20, 640], [260, 616], [560, 560], [820, 530], [960, 566], [1200, 632], [1620, 610]], false, 8), [1620, 920], [-20, 920]]; body(c, D, ['#34160d', '#401c10', '#4c2314'], (x, y) => .8 - (y - 520) / 330 - (x > 850 ? .3 : 0), { flow: () => .15 }); ln(c, D.slice(0, -2), 5, '#8f4d28', .5); ln(c, [[840, 536], [800, 600], [860, 680], [800, 800]], 5, '#2b110a', .5); edge(c, '#200b06'); foot(c, 690, '#200b06', .5);
  });
  // one heap, higher than a house
  stage('hoarder', (c, r) => {
    wall(c, ['#3a1a18', '#48211c', '#562a20'], [800, 260, 850], 35, () => .1); const P = [...spline([[-20, 800], [180, 730], [390, 560], [560, 370], [700, 210], [800, 130], [890, 205], [1040, 390], [1220, 570], [1420, 725], [1620, 790]], false, 8), [1620, 920], [-20, 920]]; body(c, P, ['#553219', '#633d1c', '#734922'], (x, y) => .95 - (y - 130) / 640 - (x > 810 ? .3 : 0), { flow: (x) => x < 800 ? -.8 : .8 });
    clipTo(c, P, () => { for (let i = 0; i < 150; i++) { const y = 175 + r() * 600, k = (y - 130) * .92, x = 800 + r.r(-1, 1) * k, q = 13 + (y - 130) / 60; rim(c, oval(x, y, q, q * .42, 18), 2.6, x < 800 ? '#94683a' : '#432512', .34, i); } }); ln(c, P.slice(0, -2), 6, '#94683a', .4); edge(c, '#1b0a0a'); foot(c, 640, '#1b0a0a', .6);
  });
  // one circle, brushed on the dojo wall in a single stroke
  stage('rollmasters', (c, r) => {
    wall(c, ['#33231f', '#402c26', '#4d372e'], [800, 380, 900], 37, () => .03); for (const x of [150, 1450]) { body(c, [[x - 26, -20], [x + 26, -20], [x + 26, 920], [x - 26, 920]], ['#211512', '#2a1b17'], () => .5, { size: 40 }); } body(c, [[-20, 46], [1620, 46], [1620, 88], [-20, 88]], ['#211512', '#2a1b17'], () => .5, { size: 40 });
    for (let b = 0; b < 46; b++) { const u = b / 45, R = 292 + u * 92, a0 = -1.9 + r.r(-.03, .05), a1 = a0 + 5.72 + r.r(-.35, .1) * (u > .25 && u < .8 ? 1 : 1.8), wob = r.r(-3, 3); ink(c, arc(800, 395, R + wob, (R + wob) * .985, a0, a1, 130).map(([x, y], i) => [x, y + Math.sin(i / 21) * 3]), r.r(2.5, 6), { col: mix('#77594a', '#8c6b57', r()), a: r.r(.3, .62), t0: .03, t1: .3, wob: .5, seed: b }); } edge(c, '#180e0c'); foot(c, 680, '#180e0c', .5);
  });
  // a ring of light, very far away
  stage('firstbead', (c, r) => {
    wall(c, ['#120e30', '#19143e', '#211a4c'], [800, 380, 850], 39, (x, y) => Math.atan2(y - 380, x - 800) + 1.57); for (const [R, w, a] of [[352, 80, .1], [352, 44, .14], [352, 18, .22]]) { c.strokeStyle = css('#a98f7e', a); c.lineWidth = w; c.beginPath(); c.arc(800, 380, R, 0, T); c.stroke(); } rim(c, oval(800, 380, 352), 7, '#d0b38c', .55); rim(c, oval(800, 380, 392), 2.4, '#8a78a0', .4); rim(c, oval(800, 380, 316), 2.4, '#8a78a0', .3);
    for (let i = 0; i < 46; i++) { const a = r() * T, R = r.r(480, 900); fill(c, oval(800 + Math.cos(a) * R, 380 + Math.sin(a) * R * .7, r.r(1, 2.2), undefined, 8), '#9c90b8', r.r(.2, .5)); } edge(c, '#090620'); foot(c, 640, '#090620', .6);
  });
}
