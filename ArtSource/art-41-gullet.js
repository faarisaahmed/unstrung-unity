// Gullet, the Cistern Leviathan: a gulper eel cut from old eveningwear. Velvet and laced satin, whalebone stays, a coin-purse clasp for jaws
// and a scrimshaw mask over a blind pearl. Head parts share one space: 160 px per unit, the head's centre at 0,0, facing left.
{
  const K = window.K20, { S, G, ell } = K, B = 'boss/gullet', r0 = Rng(5);
  const VEL = ['#0f0820', '#211338', '#3a2152', '#5d3a6e', '#94698f'], SAT = ['#57405f', '#937685', '#c9ad9f', '#ecd9bd', '#fdf3dc'], BONE = ['#6b5268', '#a98b85', '#dcc5a4', '#f6e8ca', '#fffbee'], TUL = ['#171038', '#2a2658', '#474a86', '#7d88b8'], SILK = ['#10061a', '#331038', '#6a2456', '#a8507a', '#e8a4ac'];
  const pin = (c, x, y, L, w, a, k = 1) => { const X = Math.cos(a), Y = Math.sin(a), n = [-Y * w / 2, X * w / 2], q = [[x - n[0], y - n[1]], [x + X * L * .55 - n[0] * .8, y + Y * L * .55 - n[1] * .8], [x + X * L, y + Y * L], [x + X * L * .55 + n[0] * .8, y + Y * L * .55 + n[1] * .8], [x + n[0], y + n[1]]]; fill(c, q, mix('#e9e4f0', '#8f8bb4', k)); ink(c, [[x + n[0] * .4, y + n[1] * .4], [x + X * L * .8, y + Y * L * .8]], w * .35, { col: '#565c8d', a: .8, t0: .1, t1: .6 }); ink(c, [[x - n[0] * .5, y - n[1] * .5], [x + X * L * .7 - n[0] * .4, y + Y * L * .7 - n[1] * .4]], w * .2, { col: '#ffffff', t1: .6 }); ink(c, [...q, q[0]], 4.5, { t0: 0, t1: 0 }); };
  const bar = (c, p, w, seed = 1) => { ink(c, p, w + 14, { t0: 0, t1: 0, wob: .05 }); ink(c, p, w, { col: '#b8722e', t0: 0, t1: 0, wob: .05 }); ink(c, p.map(([x, y]) => [x, y + w * .28]), w * .36, { col: '#6a3435', a: .8, t0: 0, t1: 0 }); ink(c, p.map(([x, y]) => [x, y - w * .16]), w * .3, { col: '#f3b548', t0: .05, t1: .05 }); ink(c, p.map(([x, y]) => [x, y - w * .27]), w * .13, { col: '#fff2bf', t0: .2, t1: .2, wob: .6, seed }); };
  const pearl = (c, x, y, r, stage = 0, w = 5) => { const s = blob(x, y, r, r, 12, .015, 3); G(c, s, stage > 2 ? ['#3a1f7a', '#7a4fc8', '#b48cf4', '#e6d2ff', '#ffffff'] : ['#3f6f90', '#7fb8c4', '#c2e9e4', '#f2fff6', '#ffffff'], { round: 1, w, sh: .25, size: Math.max(5, r * .5) }); K.hi(c, [[x - r * .5, y - r * .1], [x - r * .2, y - r * .55]], r * .22); };
  const thread = (c, p, w, col, o) => yarn(c, spline(p), w, col, o);
  const upper = spline([[190, 34], [60, 62], [-150, 74], [-380, 72], [-520, 54], [-600, 22]]), lower = spline([[176, 56], [60, 104], [-150, 122], [-370, 116], [-500, 92], [-572, 40]]);

  // the bone mask, three times: whole, cracked, and with the brow broken away
  const maskSh = n => S(n < 3 ? [[196, -96], [120, -206], [-60, -252], [-270, -204], [-450, -104], [-590, -14], [-628, 44], [-540, 40], [-410, 2], [-300, 34], [-170, -2], [-60, 24], [50, -26], [140, -40]] : [[120, -150], [60, -232], [-10, -204], [-60, -252], [-270, -204], [-450, -104], [-590, -14], [-628, 44], [-540, 40], [-410, 2], [-300, 34], [-206, 4], [-160, 40], [-104, -14], [-40, -20], [20, -86]]);
  const mask = n => c => {
    const s = maskSh(n); fill(c, s.map(([x, y]) => [x + 4, y + 15]), '#0a0618', .55);
    G(c, s, BONE, { size: 34, seed: 7, w: 12, base: .74, gy: .34, gx: -.1, in: () => {
      ink(c, spline([[-600, 40], [-440, 20], [-300, 50], [-160, 14], [0, 30], [180, -30]]), 46, { col: '#7d5a70', a: .4 }); hatch(c, s, { ang: 1.1, gap: 13, len: 34, w: 2.4, col: '#7d5a70', a: .5, where: (x, y) => clamp((y + 60 - x * -.12) / 130) });
      // scrimshaw: waves cut into the snout, a little moon over them
      for (let k = 0; k < 4; k++) for (let i = 0; i < 6 - k; i++) { const x = -500 + i * 46 + k * 34, y = -34 - k * 27 + (x + 500) * -.24; ink(c, spline([[x, y], [x + 14, y - 17], [x + 32, y - 14], [x + 34, y - 2], [x + 25, y - 1]]), 4, { col: '#5a3a5e', a: .85, t0: .1, t1: .4 }); }
      ink(c, B10ell(-262, -156, 24, 22, .9, 5.2), 5, { col: '#5a3a5e', a: .9 }); for (const [x, y] of [[-300, -140], [-226, -180], [-330, -116]]) K.line(c, [[x - 7, y], [x + 7, y]], 3, { col: '#5a3a5e' });
      ink(c, spline([[-560, 6], [-420, -78], [-240, -176], [-60, -224], [80, -190]]), 5, { col: '#8a6a74', a: .7 });
    } });
    // the socket under a heavy brow, nostril slots, and the stitches that hold bone to velvet
    fill(c, S([[-176, -74], [-140, -128], [-60, -142], [24, -116], [44, -76], [-20, -44], [-110, -40]]), '#0b0516'); ink(c, spline([[-196, -86], [-150, -146], [-60, -168], [40, -138], [70, -92]]), 20, { t0: .4, t1: .4 }); ink(c, spline([[-160, -154], [-70, -186], [30, -162]]), 8, { col: '#fffbee', a: .8, t0: .5, t1: .5 });
    for (const [x, y] of [[-548, -6], [-516, -28]]) ink(c, [[x - 12, y + 7], [x + 12, y - 7]], 9, { t0: .3, t1: .3 });
    for (const [x, y, a] of n < 3 ? [[150, -70, 0], [170, -112, -.2], [128, -170, -.8], [60, -218, -1.2]] : [[-290, 8, 1.4], [-60, -240, -1.4]]) { fill(c, blob(x, y, 9, 9, 8, .05), INK); thread(c, [[x, y], [x + Math.cos(a) * 24, y + Math.sin(a) * 24], [x + Math.cos(a) * 46, y + Math.sin(a) * 40]], 10, '#8fc4cc', { t1: .2 }); }
    const crack = (p, w) => { ink(c, spline(p, false, 6), w + 5, { col: '#fff6de', a: .8, t0: .1, t1: .5 }); ink(c, p, w, { t0: 0, t1: .5 }); };
    if (n > 1) { crack([[-20, -254], [-2, -206], [-34, -178], [-6, -146]], 11); crack([[-34, -178], [-90, -200], [-120, -188]], 7); crack([[-120, -44], [-150, -10], [-132, 14], [-160, 34]], 9); }
    if (n > 2) { crack([[-360, -154], [-330, -96], [-372, -64], [-350, -20], [-384, 4]], 10); crack([[-330, -96], [-280, -78], [-250, -92]], 7); crack([[-470, -92], [-452, -50], [-476, -22]], 8); }
  };
  const B10ell = (x, y, a, b, t0, t1) => spline([...Array(16)].map((_, i) => { const t = lerp(t0, t1, i / 15); return [x + Math.cos(t) * a, y + Math.sin(t) * b]; }));

  const crest = c => { // whalebone stays fanned back from the brow, tulle slung between them
    const T = [[250, -372], [404, -318], [500, -214], [520, -92]], O = [[60, -190], [112, -166], [150, -128], [176, -80]], mid = (i, k) => [lerp(O[i][0], T[i][0], k) - (i - 1.5) * -8 * Math.sin(k * 3.1), lerp(O[i][1], T[i][1], k) - 34 * Math.sin(k * 3.1)];
    const sh = [[40, -150]]; for (let i = 0; i < 4; i++) { sh.push(T[i]); if (i < 3) { const a = T[i], b = T[i + 1]; sh.push([lerp((a[0] + b[0]) / 2, 150, .3), lerp((a[1] + b[1]) / 2, -120, .3)]); } } sh.push([190, -40]); const m = S(sh);
    paint(c, m, { cols: TUL, size: 26, seed: 4, alpha: .7, tone: (x, y) => .3 + Math.hypot(x - 130, y + 110) / 620, flow: (x, y) => Math.atan2(y + 110, x - 130) }); clipTo(c, m, () => { for (let i = -20; i < 34; i++) { ink(c, [[i * 26, -400], [i * 26 + 300, 0]], 2, { col: '#a9b8de', a: .35 }); ink(c, [[i * 26 + 300, -400], [i * 26, 0]], 2, { col: '#a9b8de', a: .35 }); } }); outline(c, m, 9);
    for (let i = 0; i < 4; i++) { const p = spline([O[i], mid(i, .35), mid(i, .7), T[i]]); ink(c, p, 31, { t0: 0, t1: .5 }); ink(c, p, 19, { col: '#c7a98c', t0: 0, t1: .55 }); ink(c, p.map(([x, y]) => [x - 2, y - 3]), 7, { col: '#fff3dc', t0: .2, t1: .5 }); }
  };
  const ruff = c => { // a pleated collar hides the seam at the neck
    const n = 9; for (const [dx, k, cols] of [[34, 1, ['#0e1a3c', '#1c3a5e', '#2f6a80', '#5fa5a8']], [0, .93, ['#18385a', '#2c6b80', '#5aa6a8', '#a9dccb', '#e6f7e2']]]) for (let i = 0; i < n; i++) { const a0 = -1 + i * 2 / n, a1 = a0 + 2.5 / n, y0 = a0 * 208 * k, y1 = a1 * 208 * k, b = v => Math.sqrt(Math.max(0, 1 - v * v)) * 26, x = 238 + dx; G(c, S([[x - 34 - b(a0), y0], [x + 34 + b(a0) + (i % 2) * 12, y0 - 6], [x + 52 + b(a1), (y0 + y1) / 2], [x + 30, y1 + 5], [x - 38 - b(Math.min(1, a1)), y1], [x - 26, (y0 + y1) / 2]]), cols, { size: 13, seed: i + dx, w: 7, base: .72, gx: .34, gy: .5, ang: 0 }); }
    for (let i = 0; i < n; i++) K.hi(c, [[214, -186 + i * 43], [256, -190 + i * 43]], 4, '#f3fff0', .7);
  };
  const fin = c => { const o = [216, 116], n = 6, rib = i => { const a = .55 + i * .26, L = 262 - Math.abs(i - 2) * 24; return [o[0] + Math.cos(a) * L, o[1] + Math.sin(a) * L]; }; for (let i = n - 1; i >= 0; i--) { const a = rib(i - .35), b = rib(i + .75), m = rib(i + .2); const sh = B10.poly([o, a, [m[0] * 1.02, m[1] * 1.03], b], 2, i + 2); G(c, sh, i % 2 ? ['#0e1a3c', '#1c3a5e', '#2f6a80', '#5fa5a8'] : ['#18385a', '#2c6b80', '#5aa6a8', '#a9dccb'], { size: 18, seed: i, w: 8, base: .6, ang: .55 + i * .26, bend: .1 }); } G(c, blob(o[0], o[1], 34, 32, 12, .03), K.BRASS, { round: 1, w: 8 }); };
  const lining = c => { // what you see down its throat: pleated silk, drawn for a mouth open 52 degrees
    const o = [150, 46], A = 26 * Math.PI / 180, L = 742, p = (t, k = 1) => [o[0] - Math.cos(t * A) * L * k * (1 + .06 * (1 - t * t)), o[1] + Math.sin(t * A) * L * k], sh = [o]; for (let i = 0; i <= 20; i++) sh.push(p(i / 10 - 1)); sh.push(o);
    paint(c, sh, { cols: SILK, size: 30, seed: 4, layers: 4, tone: (x, y) => { const d = Math.hypot(x - o[0], y - o[1]) / L, t = Math.atan2(y - o[1], o[0] - x) / A; return d * .62 - .06 + Math.sin(t * 15) * .13 * d + t * .06; }, flow: (x, y) => Math.atan2(y - o[1], x - o[0]), bend: .05 });
    for (let i = -6; i <= 6; i++) ink(c, spline([p(i / 6.6, .16), p(i / 6.4, .6), p(i / 6.6, 1)]), 6, { col: '#1a0722', a: .8, t0: .6, t1: .1 }); for (let i = -6; i < 6; i++) ink(c, spline([p((i + .45) / 6.6, .55), p((i + .5) / 6.6, .98)]), 5, { col: '#ffc9c4', a: .55, t0: .7, t1: .2 });
    const g = c.createRadialGradient(...o, 60, ...o, 520); g.addColorStop(0, 'rgba(6,2,14,1)'); g.addColorStop(1, 'rgba(6,2,14,0)'); clipTo(c, sh, () => { c.fillStyle = g; c.fillRect(-700, -400, 900, 900); }); outline(c, sh, 8);
  };
  const sac = c => { // the gular pouch, full. The engine flattens it when it is empty.
    const s = S([[132, 96], [-40, 130], [-250, 140], [-440, 124], [-540, 84], [-520, 210], [-420, 330], [-250, 398], [-60, 380], [90, 270], [150, 160]]), t = [-190, 60];
    G(c, s, SILK, { size: 32, seed: 6, w: 12, tone: (x, y) => .74 - Math.hypot((x + 280) / 420, (y - 200) / 330) * .6 + Math.sin(Math.atan2(y - t[1], x - t[0]) * 17) * .1, flow: (x, y) => Math.atan2(y - t[1], x - t[0]) }); for (let i = 0; i < 9; i++) { const x = -470 + i * 70, m = -190 + (x + 190) * .75; ink(c, spline([[x, 130], [lerp(x, m, .4) - 10, 230], [m, 360 - Math.abs(x + 190) * .16]]), 6, { col: '#1a0722', a: .75, t0: .1, t1: .6 }); } K.hi(c, [[-470, 180], [-430, 262], [-350, 322]], 11, '#ffd9cf', .75);
  };
  const jaw = c => {
    const s = S([[204, 30], [150, 26], [40, 100], [-160, 120], [-380, 112], [-510, 86], [-580, 26], [-618, 34], [-612, 110], [-520, 168], [-330, 204], [-90, 204], [100, 168], [206, 104]]);
    for (let i = 0; i < 12; i++) { const x = 40 - i * 51, y = lower[Math.min(lower.length - 1, Math.round((176 - x) / 748 * lower.length))][1]; pin(c, x, y, 62 + (i % 3) * 22 + i * 3, 19, -1.75 + (i % 2) * .12, i % 2 ? .15 : 0); }
    G(c, s, VEL, { size: 26, seed: 8, w: 12, base: .52, ang: .1, in: () => { ink(c, spline([[180, 130], [0, 184], [-300, 190], [-540, 140]]), 20, { col: '#94698f', a: .45 }); } });
    bar(c, lower, 30, 3); K.stitch(c, spline([[150, 128], [-60, 166], [-300, 168], [-520, 132]]), 34, 19, 6, '#8fc4cc'); pearl(c, -90, 168, 0.01, 0, 0);
    G(c, blob(-580, 22, 37, 37, 14, .01), K.BRASS, { round: 1, w: 9 }); K.hi(c, [[-600, 12], [-588, -2]], 8);
  };
  const skull = c => {
    for (let i = 0; i < 12; i++) { const x = 70 - i * 52, y = 66 - Math.max(0, i - 9) * 16; pin(c, x, y, 70 + ((i + 1) % 3) * 24 + i * 2, 20, 1.74 - (i % 2) * .1, i % 2 ? 0 : .2); }
    const s = S([[300, 10], [282, -110], [170, -200], [-60, -224], [-290, -166], [-470, -66], [-600, 14], [-606, 60], [-400, 84], [-100, 86], [140, 70], [270, 96]]);
    G(c, s, VEL, { size: 30, seed: 3, w: 12, base: .56, ang: -.3, in: () => { for (let i = 0; i < 5; i++) for (let k = 0; k < 4; k++) { const x = 40 + i * 56 - k * 26, y = -160 + k * 60 + i * 12; ink(c, [[x, y], [x + 46, y + 32]], 3.5, { a: .7 }); ink(c, [[x + 46, y - 22], [x, y + 10]], 3.5, { a: .7 }); } ink(c, spline([[260, -90], [160, -178], [40, -206]]), 14, { col: '#b58ab0', a: .5 }); } });
    bar(c, upper, 32, 5); G(c, blob(-598, 72, 35, 35, 14, .01), K.BRASS, { round: 1, w: 9 }); K.hi(c, [[-618, 62], [-606, 48]], 8);
  };
  const eye = (c, hot) => { const s = blob(-72, -88, 43, 41, 16, .01, 2); G(c, s, hot ? ['#4a2a96', '#8a5fe0', '#c6a4ff', '#f0e2ff', '#ffffff'] : ['#4d7f9a', '#8fc6cc', '#d3f0e6', '#fbfff4', '#ffffff'], { round: 1, w: 8, sh: .3 }); ink(c, B10ell(-76, -90, 15, 17, .4, 5.6), 4, { col: hot ? '#5a2fb0' : '#6aa6b4', a: .8 }); K.hi(c, [[-98, -96], [-84, -114]], 9); };
  const hinge = c => { K.btn(c, 158, 48, 62, K.BRASS, { th: '#5aa6a8', w: 11 }); };

  const parts = [
    { n: 'crest', b: [20, -400, 550, -10], p: [120, -120], d: crest, m: 'sway', a: 3, s: 2.4 }, { n: 'fin', b: [120, 60, 500, 440], p: [216, 116], d: fin, m: 'sway', a: 9, s: 3.1 },
    { n: 'sac', b: [-560, 70, 170, 410], p: [150, 46], d: sac }, { n: 'lining', b: [-660, -320, 160, 410], p: [150, 46], d: lining }, { n: 'jaw', b: [-640, -120, 220, 230], p: [150, 46], d: jaw },
    { n: 'ruff', b: [150, -240, 370, 240], p: [240, 0], d: ruff }, { n: 'skull', b: [-650, -240, 312, 200], d: skull }, { n: 'mask1', b: [-650, -270, 250, 70], d: mask(1) }, { n: 'mask2', b: [-650, -270, 250, 70], d: mask(2) }, { n: 'mask3', b: [-650, -270, 250, 70], d: mask(3) },
    { n: 'eye.glow', b: [-190, -200, 50, 24], p: [-72, -88], d: c => glow(c, -72, -88, 116, '#bdf6ff', .8) }, { n: 'eye', b: [-130, -140, -14, -36], p: [-72, -88], d: c => eye(c, 0), m: 'eye', a: .05 }, { n: 'eye3', b: [-130, -140, -14, -36], p: [-72, -88], d: c => eye(c, 1), m: 'eye', a: .05 }, { n: 'hinge', b: [80, -30, 236, 126], p: [158, 48], d: hinge },
  ];
  K.cast(B, 160, parts);
  const head = (c, open, m = mask(1)) => { crest(c); fin(c); const jawAt = f => { c.save(); c.translate(150, 46); c.rotate(-open); c.translate(-150, -46); f(); c.restore(); }; c.save(); c.translate(150, 46); c.rotate(-open / 2); c.scale(1, Math.tan(open / 2) / Math.tan(.4538)); c.translate(-150, -46); lining(c); c.restore(); jawAt(() => jaw(c)); ruff(c); skull(c); m(c); eye(c, 0); hinge(c); };
  sprite('face/gullet', 300, 300, 200, .5, .5, c => { c.save(); c.translate(178, 134); c.scale(.258, .258); c.rotate(.12); head(c, .42); c.restore(); });

  // ---- the body, laid out straight: 3 px to a game pixel, head end at the left. Radius must match Gullet.Rad().
  const LEN = 2040, CY = 290, rad = u => (36 * Math.pow(Math.max(0, 1 - u), .62) + 4) * 3;
  const bodyArt = stage => c => {
    const r = Rng(40), top = [], bot = []; for (let x = 4; x <= LEN; x += 6) { const u = x / LEN; top.push([x, CY - rad(u) + wave(x, 4096, 5, 4, 8, 40) * 3]); bot.push([x, CY + rad(u) + wave(x, 4096, 9, 4, 8, 40) * 3]); }
    const at = (a, x) => a[clamp(Math.round((x - 4) / 6), 0, a.length - 1)][1], sh = [...top, [LEN + 4, CY], ...bot.slice().reverse()];
    // sail
    const n = 16, sp = [...Array(n)].map((_, i) => { const x = 70 + i * 112, u = x / LEN, torn = stage > 1 && [3, 7, 12].includes(i) || stage > 2 && [5, 9, 10].includes(i) ? .5 : 1, h = ((52 + 9 * Math.sin(i * 1.9)) * Math.pow(1 - u, .5) + 6) * 3 * torn; return { x, y: at(top, x), tx: x + h * .62, ty: at(top, x) - h }; });
    const m = [[sp[0].x - 40, sp[0].y + 30]]; sp.forEach((s, i) => { if (i) { const q = sp[i - 1], k = stage > 1 && i % 4 === 0 ? .85 : .42; const X = lerp((q.tx + s.tx) / 2, (q.x + s.x) / 2, k * .6), Y = lerp((q.ty + s.ty) / 2, (q.y + s.y) / 2, k); m.push([X, Y]); } m.push([s.tx, s.ty]); }); m.push([sp[n - 1].x + 90, sp[n - 1].y + 12]); const ms = spline(m); ms.push([sp[n - 1].x, sp[n - 1].y + 30]);
    paint(c, ms, { cols: stage > 2 ? ['#170a34', '#2e1660', '#54309a', '#9672d0'] : TUL, size: 26, seed: 5, alpha: .72, tone: (x, y) => .2 + (CY - 90 - y) / 210, flow: () => -1 }); clipTo(c, ms, () => { for (let i = -6; i < 96; i++) { ink(c, [[i * 24, 10], [i * 24 + 220, 260]], 1.8, { col: '#a9b8de', a: .32 }); ink(c, [[i * 24 + 220, 10], [i * 24, 260]], 1.8, { col: '#a9b8de', a: .32 }); } });
    if (stage > 1) { c.save(); c.globalCompositeOperation = 'destination-out'; for (const [x, k, w] of [[330, .5, 26], [690, .55, 34], [1130, .5, 24], ...(stage > 2 ? [[500, .6, 38], [900, .5, 32], [1370, .5, 20]] : [])]) fill(c, blob(x + 40, at(top, x) - 100 * Math.pow(1 - x / LEN, .5) * k * 1.3, w, w * 1.3, 9, .3, x), '#000'); c.restore(); }
    ink(c, m.slice(1, -1).length ? spline(m.slice(0, -1)) : ms, 7, { t0: .02, t1: .1 }); for (const s of sp) { const p = spline([[s.x - 6, s.y + 14], [lerp(s.x, s.tx, .5) - 8, lerp(s.y, s.ty, .5) - 5], [s.tx, s.ty]]); ink(c, p, 17, { t0: 0, t1: .5 }); ink(c, p, 9, { col: '#c7a98c', t0: 0, t1: .5 }); ink(c, p.map(([x, y]) => [x - 1, y - 1]), 3.4, { col: '#fff3dc', t0: .3, t1: .4 }); }
    // velvet above, laced satin below
    paint(c, sh, { cols: VEL, size: 26, seed: 6, layers: 4, tone: (x, y) => { const v = (y - CY) / rad(x / LEN); return .66 - Math.abs(v + .5) * .42 + (n2(x / 17, y / 15) - .5) * .16; }, flow: () => .06 });
    const seam = u => .16 + .05 * Math.sin(u * 30), sy = x => CY + rad(x / LEN) * seam(x / LEN), bel = []; for (let x = 0; x <= LEN - 40; x += 8) bel.push([x, sy(x)]); const bs = [...bel, ...bot.slice().reverse().map(([x, y]) => [x, y + 6])];
    clipTo(c, sh, () => {
      fill(c, bs.map(([x, y]) => [x, y - 9]), '#0b0618', .7); paint(c, bs, { cols: SAT, size: 20, seed: 9, layers: 3, tone: (x, y) => { const v = (y - CY) / rad(x / LEN); return .86 - (v - .16) * .78 + Math.sin(x / 9.5) * .05; }, flow: () => 1.5 });
      for (let x = 26, k = 0; x < LEN - 60; k++) { const w = 34 + 20 * (1 - x / LEN), R = rad(x / LEN); ink(c, spline([[x + 7, CY - R], [x - 7, CY - R * .2], [x - 8, CY + R * .4], [x + 9, CY + R]]), 5, { a: .62, t0: .1, t1: .1 }); ink(c, spline([[x + 13, CY - R * .9], [x, CY - R * .3], [x - 1, sy(x) - 6]]), 3, { col: '#b58ab0', a: .5 }); x += w; }
      ink(c, bel, 9, { t0: 0, t1: 0 });
      for (let x = 30, k = 0; x < LEN - 120; k++) { const q = 1 - x / LEN, w = 30 + 26 * q, a = 15 * q + 6, y = sy(x), y2 = sy(x + w), cr = stage > 1 && k % 7 === 3; if (!cr) for (const s of [-1, 1]) thread(c, [[x, y - a * s], [x + w / 2, (y + y2) / 2 + 2], [x + w, y2 + a * s]], 5 + 5 * q, stage > 2 ? '#8d6ad0' : '#7fc0c6', { seed: k, edge: .7 }); for (const s of [-1, 1]) { fill(c, blob(x, y + a * s, 5 + 4 * q, 5 + 4 * q, 9, .04), INK); ink(c, B10ell(x, y + a * s, 4 + 3 * q, 4 + 3 * q, 0, 6.3), 2.4, { col: '#f3b548', t0: 0, t1: 0 }); } x += w; }
      ink(c, top.map(([x, y]) => [x, y + rad(x / LEN) * .17]), 7, { col: stage > 2 ? '#a884e6' : '#8fb6d8', a: .5, t0: .02, t1: .3, wob: .7 });
      if (stage > 1) for (let i = 0; i < stage * 5; i++) { const x = r.r(60, LEN * .8), R = rad(x / LEN), L = R * r.r(.8, 1.7), w = r.r(12, 26) * (1.1 - x / LEN); ink(c, spline([[x, CY - R], [x + r.r(-6, 6), CY - R + L * .5], [x + r.r(-6, 6), CY - R + L]]), w, { col: '#0a0416', a: .85, t0: 0, t1: .4, seed: i }); fill(c, blob(x, CY - R + L, w * .5, w * .6, 9, .1), '#0a0416', .85); }
    });
    ink(c, top, 11, { t0: .01, t1: .06 }); ink(c, bot, 14, { t0: .01, t1: .06 });
    for (let x = 96; x < LEN - 260; x += 86) pearl(c, x, CY - rad(x / LEN) * .34, 15 * Math.pow(1 - x / LEN, .45) + 4, stage, 4.5);
  };
  for (const n of [1, 2, 3]) sprite(`${B}.body${n}`, 2048, 424, 96, 0, 0, bodyArt(n), 6);
  sprite(B + '.pearl.glow', 128, 128, 128, .5, .5, c => { glow(c, 64, 64, 62, '#ffffff', .9); fill(c, blob(64, 64, 13, 13, 10, .02), '#ffffff'); }, 0);
  // ---- the whip end of its tail: 4 px to a game pixel, root at the left
  const wr = u => 27 * 4 * Math.pow(1 - u, .8) + 16;
  sprite(B + '.whip', 920, 320, 128, 0, .5, c => {
    const Y = 165, t = [], b = []; for (let x = 0; x <= 912; x += 6) { t.push([x, Y - wr(x / 912)]); b.push([x, Y + wr(x / 912)]); } const sh = [...t, ...b.slice().reverse()];
    for (const s of [-1, 1]) for (let i = 0; i < 7; i++) { const x = 190 + i * 92, y = Y + s * wr(x / 912) * .8, L = 74 - i * 5; G(c, S([[x - 36, y], [x + 14, y + s * L * .7], [x + 62, y + s * L], [x + 50, y + s * L * .4], [x + 44, y]]), TUL, { size: 12, w: 7, seed: i }); }
    paint(c, sh, { cols: VEL, size: 24, seed: 3, layers: 4, tone: (x, y) => .68 - Math.abs((y - Y) / wr(x / 912) + .4) * .46, flow: () => 0 });
    clipTo(c, sh, () => { for (let i = 0; i < 17; i++) { const x = 18 + i * 53, R = wr(x / 912); ink(c, spline([[x + 9, Y - R], [x - 9, Y], [x + 9, Y + R]]), 5, { a: .65 }); } ink(c, t.map(([x, y]) => [x, y + 15]), 8, { col: '#b58ab0', a: .5, wob: .6 }); for (let i = 0; i < 12; i++) { const x = 24 + i * 70, a = wr(x / 912) * .34; for (const s of [-1, 1]) thread(c, [[x, Y - a * s], [x + 35, Y], [x + 70, Y + a * s * .9]], 12 - i * .5, '#7fc0c6', { seed: i, edge: .7 }); } });
    ink(c, t, 11, { t0: 0, t1: 0 }); ink(c, b, 14, { t0: 0, t1: 0 });
  }, 6);
  // the lure: a glass net-float with a little light shut in it, hung with silk
  sprite(B + '.lure', 250, 370, 160, .5, 1 - 130 / 370, c => {
    for (let i = 0; i < 7; i++) thread(c, [[125 + (i - 3) * 9, 184], [125 + (i - 3) * 19 + (i % 2 ? 8 : -8), 260], [125 + (i - 3) * 16, 352 - Math.abs(i - 3) * 16]], 9, i % 2 ? '#e0a458' : '#fff0c4', { t1: .5, seed: i });
    const g = blob(125, 126, 78, 78, 18, .008); paint(c, g, { cols: ['#b4522a', '#ec9438', '#ffcc62', '#fff0b4', '#ffffff'], size: 22, seed: 3, layers: 4, tone: (x, y) => 1.08 - Math.hypot(x - 122, y - 130) / 92, flow: (x, y) => Math.atan2(y - 126, x - 125) + 1.57 }); for (const s of [-1, 1]) for (const k of [.3, .9]) ink(c, spline([[125 - s * 8, 50], [125 + s * 74 * k, 104], [125 + s * 70 * k, 160], [125 + s * 8, 202]]), 5.5, { col: '#5a2436', t0: .05, t1: .05 }); outline(c, g, 10); K.hi(c, [[76, 116], [86, 86], [108, 70]], 10); K.disc(c, 125, 50, 34, 11, 16, K.BRASS, 3, 7);
  }, 4);
  sprite(B + '.lure.glow', 512, 512, 128, .5, .5, c => K.halo(c, 256, 256, 250, '#ffffff', .75), 0);

  // ---- water that is thread, and ink that is ink
  const WAT = ['#1d5a86', '#3f8db4', '#8ccbd8', '#d4f3ee', '#ffffff'];
  sprite(B + '.splash', 640, 460, 128, .5, 24 / 460, c => { const r = Rng(8); for (let i = 0; i < 34; i++) { const u = i / 33 * 2 - 1, a = u * .95 + r.r(-.08, .08), L = (400 - Math.abs(u) * 190) * r.r(.6, 1), x = 320 + u * 120, X = x + Math.sin(a) * L * .85, Y = 440 - Math.cos(a) * L, p = spline([[x, 450], [x + Math.sin(a) * L * .32, 450 - Math.cos(a) * L * .6], [X, Y], [X + u * 26 + 5, Y + 26]]), w = r.r(9, 19); ink(c, p, w + 7, { col: '#0f3355', t0: 0, t1: .4 }); ink(c, p, w, { col: r.p(WAT.slice(1)), t0: 0, t1: .4, seed: i }); } for (let i = 0; i < 16; i++) { const u = r.r(-1, 1), x = 320 + u * 270, y = 40 + Math.abs(u) * 190 + r.r(-20, 60), R = r.r(6, 14); G(c, blob(x, y, R, R * 1.15, 10, .03, i), WAT, { round: 1, w: 4.5, size: 6 }); } });
  sprite(B + '.ripple', 480, 84, 128, .5, .5, c => { for (const [k, w, a] of [[1, 9, 1], [.66, 6, .8], [.36, 4, .6]]) { const e = B10ell(240, 42, 222 * k, 30 * k, .15, 3.05), f = B10ell(240, 42, 222 * k, 30 * k, 3.3, 6.1); for (const q of [e, f]) { ink(c, q, w + 5, { col: '#0f3355', a: a * .7, t0: .3, t1: .3 }); ink(c, q, w, { col: '#e6fbf6', a, t0: .3, t1: .3, wob: .5 }); } } }, 0);
  const wave_ = (n, cols, line, foam) => sprite(B + n, 330, 340, 128, .5, 0, c => { // rolls left. Bottom of the picture is under the surface.
    const s = spline([[322, 340], [286, 250], [226, 150], [140, 66], [70, 44], [28, 74], [20, 122], [44, 150], [78, 128], [92, 150], [76, 220], [58, 340]]); fill(c, s, cols[1]);
    clipTo(c, s, () => { for (let i = 0; i < 13; i++) { const k = i / 12, p = spline([[lerp(66, 330, k), 350], [lerp(96, 296, k), 240], [lerp(104, 236, k), lerp(170, 150, k)], [lerp(96, 150, k), lerp(130, 60, k)], [lerp(66, 74, k), lerp(116, 38, k)], [lerp(40, 14, k), lerp(134, 84, k)]]); thread(c, p, 25, mix(cols[1 + i % 3], cols[0], .1 + k * .2), { seed: i, lo: .35, hi: .35, edge: .5 }); } }); ink(c, s, 12, { t0: 0, t1: 0, col: line });
    const r = Rng(3); for (let i = 0; i < 9; i++) { const p = [[30, 80], [48, 56], [78, 38], [112, 44], [146, 60], [18, 110], [176, 86], [38, 146], [204, 116]][i], R = r.r(13, 21); G(c, blob(p[0], p[1], R, R, 9, .08, i), foam, { round: 1, w: 5, size: 8 }); } });
  wave_('.wave', WAT, INK, ['#8ccbd8', '#d4f3ee', '#ffffff']); wave_('.wave3', ['#120828', '#2a1650', '#4e2f92', '#8d68d6'], INK, ['#5a3aa0', '#a684ea', '#eadcff']);
  sprite(B + '.jet', 256, 128, 128, .5, .5, c => { const r = Rng(6); for (let i = 0; i < 9; i++) { const y = 20 + i * 11, k = Math.abs(i - 4) / 4, a = r.r(-5, 5); ink(c, spline([[-20, y], [64, y + a], [128, y], [192, y - a], [276, y]]), 19, { col: mix('#1c517c', '#0d2744', k), t0: 0, t1: 0, wob: 0 }); } for (let i = 0; i < 7; i++) { const y = 32 + i * 10.6, k = Math.abs(i - 3) / 3, a = r.r(-6, 6); ink(c, spline([[-20, y], [64, y + a], [128, y], [192, y - a], [276, y]]), 10, { col: ['#ffffff', '#c8f0ee', '#7cc0d2', '#4794ba'][Math.round(k * 3)], t0: 0, t1: 0, wob: 0 }); } }, 4);
  sprite(B + '.ink', 170, 120, 128, .36, .5, c => { const s = S([[14, 60], [34, 22], [76, 14], [112, 38], [158, 58], [112, 80], [76, 106], [34, 98]]); G(c, s, ['#07030f', '#160a2c', '#331a62', '#7a56c4'], { round: 1, w: 8, size: 13 }); K.hi(c, [[36, 48], [54, 32], [78, 30]], 8, '#d9c6ff'); });
  sprite(B + '.puddle', 300, 90, 128, .5, .28, c => { const s = S([[10, 62], [50, 44], [92, 50], [128, 32], [176, 44], [224, 38], [262, 54], [292, 66], [228, 80], [120, 84], [40, 78]]); G(c, s, ['#07030f', '#160a2c', '#2b1656', '#5a3aa0'], { w: 8, size: 16, base: .5 }); K.hi(c, [[86, 60], [140, 48], [196, 56]], 5, '#cdb6ff'); });
  sprite(B + '.slick', 700, 420, 128, .5, 1, c => { const r = Rng(13); for (let pass = 0; pass < 2; pass++) for (let i = 0; i < 26; i++) { const x = r.r(80, 620), y = r.r(10, 330) * (1 - Math.abs(x - 350) / 700), R = r.r(44, 96); fill(c, blob(x, y + 30, R, R * .8, 12, .12, i), pass ? '#1a0c36' : '#080312', pass ? .35 : .85); } for (let i = 0; i < 12; i++) { const x = r.r(90, 560), y = r.r(40, 260); ink(c, spline([[x, y], [x + 30, y - 18], [x + 62, y - 6], [x + 66, y + 18], [x + 44, y + 24]]), 6, { col: '#7a56c4', a: .6, t0: .4, t1: .5 }); } ink(c, spline([[40, 14], [180, 8], [350, 14], [520, 8], [660, 14]]), 12, { col: '#8f6ae0', a: .9 }); fadeSides(c, 700, 420); });
  function fadeSides(c, W, H) { c.save(); c.globalCompositeOperation = 'destination-in'; const g = c.createLinearGradient(0, 0, W, 0); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(.13, 'rgba(0,0,0,1)'); g.addColorStop(.87, 'rgba(0,0,0,1)'); g.addColorStop(1, 'rgba(0,0,0,0)'); c.fillStyle = g; c.fillRect(0, 0, W, H); c.restore(); }
  // where the clasp shuts: teeth marks, facing left
  sprite(B + '.snap', 460, 300, 128, .5, .5, c => { for (const s of [-1, 1]) for (let i = 0; i < 8; i++) { const x = 60 + i * 48, y = 150 + s * (118 - Math.pow((i - 3.5) / 3.5, 2) * 46), L = 74 - Math.abs(i - 3.5) * 8, q = B10.poly([[x - 13, y], [x + 13, y], [x + 2, y - s * L]], 1, i + 2); fill(c, q, '#fff8e4'); ink(c, [...q, q[0]], 7, { t0: 0, t1: 0 }); } for (const s of [-1, 1]) ink(c, spline([[26, 150 + s * 86], [130, 150 + s * 130], [290, 150 + s * 134], [436, 150 + s * 90]]), 12, { col: '#fff8e4', t0: .4, t1: .4 }); }, 0);
  sprite(B + '.shard', 90, 110, 160, .5, .5, c => { G(c, B10.poly([[14, 30], [52, 8], [80, 44], [60, 100], [26, 82]], 2, 3), BONE, { w: 8, size: 12 }); });
}
