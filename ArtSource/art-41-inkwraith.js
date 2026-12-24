// Inkwraith: a bottle of ink that spilled over a shelf of stories and drank them all. A hunched, dripping hood of wet black yarn-ink, the broken neck of
// its bottle for a crown, pen nibs for claws, and a porcelain mask to hide behind. The body is painted flat; the engine bends it like something liquid. Faces left.
{
  const K = window.K20, { S, G, ell } = K, B = 'boss/inkwraith', P = 128, INKY = '#07060f', LILAC = '#9d92ee', PALE = '#cfc6ff', CREAM = '#f3e4c2';
  const WET = ['#04030a', '#0a0818', '#15112c', '#282150', '#51479a', '#9a8ff0'], PORC = ['#6b5f86', '#a79db4', '#d8cfd0', '#f2ebdf', '#ffffff'], STEEL = ['#2b2850', '#6a6f9c', '#b0b6d6', '#e9ecf8', '#ffffff'], GOLD = ['#3b1d2a', '#7a4a2a', '#c78c34', '#f0c25a', '#fff0b4'], GLASS = ['#1c3a5e', '#3d7a9c', '#7fc4d2', '#d2f6f2', '#ffffff'];
  // a shape of wet ink: pale rim outside, black inside, a thin inner light
  const wet = (c, s, w = 9, o = {}) => { ink(c, [...s, s[0], s[1]], w * 2.1, { col: INK, closed: true, wob: .2 }); ink(c, [...s, s[0], s[1]], w * 1.25, { col: o.rim || LILAC, closed: true, wob: .35 }); fill(c, s, INKY); if (o.tone !== 0) clipTo(c, s, () => { const b = K.box(s); paint(c, s, { cols: WET, size: o.size || 18, seed: o.seed || 1, layers: 2, alpha: .8, tone: (x, y) => .3 - (x - b.x) / b.w * .14 - (y - b.y) / b.h * .12, flow: o.flow || (() => 1.5) }); }); };
  const shine = (c, pts, w = 8, a = .8, col = PALE) => ink(c, spline(pts), w, { col, a, t0: .5, t1: .5 });
  const drop = (x, y, r, L) => S([[x, y - L], [x + r * .35, y - L * .4], [x + r, y], [x + r * .7, y + r * .75], [x, y + r], [x - r * .7, y + r * .75], [x - r, y], [x - r * .35, y - L * .4]]);

  // ------------------------------------------------------------------ the body: foot at 0,0
  const bodyS = S([[-330, 6], [-262, -40], [-196, -130], [-158, -270], [-150, -400], [-186, -510], [-242, -610], [-262, -720], [-226, -800], [-232, -900], [-206, -1000], [-140, -1078], [-40, -1118], [70, -1122], [168, -1100], [262, -1112], [338, -1066], [366, -990], [336, -1010], [286, -1030], [236, -1004], [214, -930], [228, -850], [270, -770], [276, -680], [236, -580], [182, -480], [152, -380], [164, -250], [206, -130], [274, -44], [340, 6], [160, 26], [0, 30], [-170, 26]]);
  const drawBody = c => {
    ink(c, [...bodyS, bodyS[0]], 34, { col: INK, closed: true, wob: .15 }); ink(c, [...bodyS, bodyS[0]], 20, { col: LILAC, closed: true, wob: .4 });
    paint(c, bodyS, { cols: WET, size: 30, seed: 5, layers: 3, alpha: .8, flow: (x, y) => 1.57 + x / 900 + Math.sin(y / 190) * .16, tone: (x, y) => .36 + Math.sin(x / 27 + Math.sin(y / 120) * 1.4) * .13 - x / 1500 - smooth(-500, 0, y) * .06 + smooth(-900, -1100, y) * .12 });
    clipTo(c, bodyS, () => {
      const r = Rng(4);
      // folds: ink running down over itself like wet yarn
      for (const q of [[[-190, -760], [-150, -600], [-96, -420], [-112, -200], [-190, -30]], [[-120, -700], [-96, -540], [-46, -380], [-52, -200], [-88, 0]], [[120, -720], [96, -540], [60, -380], [62, -200], [104, 0]], [[212, -760], [180, -590], [118, -420], [122, -210], [206, -30]], [[0, -690], [4, -500], [2, -300], [10, 0]]]) { ink(c, spline(q), 30, { col: '#030208', a: .85 }); ink(c, spline(q.map(([x, y]) => [x - 15, y])), 6, { col: '#6a5fc4', a: .75 }); }
      for (let i = 0; i < 26; i++) { const x = r.r(-230, 230), y = r.r(-820, -120), L = r.r(50, 190), w = r.r(3, 6.5); ink(c, spline([[x, y], [x * .92 + r.r(-8, 8), y + L * .5], [x * .85, y + L]]), w, { col: r.p(['#4b419a', '#7a6fd4', '#2f2765']), a: r.r(.4, .8) }); fill(c, blob(x * .85, y + L, w * 1.3, w * 1.7, 8), '#8f84e0', .6); }
      // the words it drowned
      c.textAlign = 'center'; for (const [t, x, y, s, a, al] of [['once', -118, -610, 50, -.3, .5], ['her name', 96, -520, 42, .24, .42], ['home', -8, -330, 48, -.12, .4], ['h', -150, -170, 60, .4, .38], ['&', 118, -250, 66, -.3, .4], ['the end', 20, -110, 46, .08, .42], ['a', 190, -80, 54, .5, .36], ['s', 166, -660, 50, .6, .4]]) { c.save(); c.translate(x, y); c.rotate(a); c.font = `italic ${s}px Georgia`; c.fillStyle = css('#b9aeff', al); c.fillText(t, 0, 0); c.restore(); }
      // the cave of the hood
      const cave = S([[-214, -800], [-222, -900], [-190, -1000], [-110, -1056], [-6, -1050], [70, -980], [92, -880], [58, -770], [-30, -706], [-140, -720]]); fill(c, cave, '#020106'); const e = spline([[92, -880], [70, -980], [-6, -1050], [-110, -1056], [-190, -1000], [-222, -900]]); ink(c, e, 17, { col: '#5a4fb4', t0: .3, t1: .3 }); ink(c, e.map(([x, y]) => [x + 3, y - 4]), 6, { col: PALE, t0: .4, t1: .4 });
      const g = c.createLinearGradient(0, -150, 0, 20); g.addColorStop(0, 'rgba(4,3,12,0)'); g.addColorStop(1, 'rgba(4,3,12,.8)'); c.fillStyle = g; c.fillRect(-400, -160, 800, 220);
    });
    fill(c, S([[-300, -2], [-200, -14], [0, -12], [200, -14], [306, -2], [250, 34], [0, 48], [-250, 34]]), INKY);
    // gloss, upper left
    shine(c, [[-196, -1012], [-136, -1072], [-44, -1104]], 13); shine(c, [[40, -1108], [120, -1104]], 8, .7); shine(c, [[-240, -720], [-222, -616], [-176, -520]], 12, .75); shine(c, [[-140, -380], [-146, -280], [-176, -170]], 9, .6); shine(c, [[250, -1098], [320, -1060], [350, -1006]], 7, .8);
    // things that sank in and never came out
    c.save(); c.translate(176, -424); c.rotate(.5); G(c, K.poly([[-46, -58], [44, -62], [50, 56], [-42, 62]], 4, 2.5, 20), ['#5d3f4e', '#a07a68', '#d9b98c', '#f2dfb2', '#fff6dc'], { size: 12, w: 8, seed: 3 }); for (let i = 0; i < 4; i++) ink(c, [[-28, -32 + i * 20], [26 - (i % 2) * 16, -34 + i * 20]], 5, { col: '#3a3568', a: .8, seed: i }); c.restore(); ink(c, spline([[128, -404], [160, -384], [196, -366]]), 34, { col: '#0a0818' });
    K.btn(c, -108, -470, 34, GOLD, { w: 7, th: '#d8263a' }); ink(c, [[60, -640], [104, -752]], 13, { t0: 0, t1: 0 }); ink(c, [[60, -640], [104, -752]], 6, { col: '#d3d9ee', t0: 0, t1: 0 }); G(c, blob(108, -760, 17, 17, 10), PORC, { round: 1, w: 6 });
  };
  const shell = S([[-190, -930], [-176, -1006], [-116, -1048], [-38, -1040], [24, -990], [42, -910], [22, -812], [-22, -728], [-76, -676], [-120, -690], [-164, -770], [-186, -850]]);
  const sockL = ell(-128, -888, 30, 42, 0, 20), sockR = ell(-14, -892, 34, 48, 0, 20);
  const drawMask = (c, torn) => {
    const cut = torn ? S([[-190, -930], [-176, -1006], [-116, -1048], [-88, -1046], [-104, -1000], [-70, -962], [-98, -930], [-66, -880], [-92, -834], [-58, -800], [-84, -756], [-52, -712], [-76, -676], [-120, -690], [-164, -770], [-186, -850]]) : shell;
    if (torn) fill(c, cut.map(([x, y]) => [x + 9, y + 5]), '#3a2f6a');
    G(c, cut, PORC, { size: 24, seed: 3, w: 15, sh: .42, tone: (x, y) => .9 - (x + 150) / 420 - smooth(-840, -680, y) * .16, flow: (x, y) => Math.atan2(y + 860, x + 80) + 1.57, in: () => {
    } });
    const crack = (q, w) => { ink(c, q, w, { t0: 0, t1: .6 }); }; if (!torn) { crack([[-40, -1040], [-52, -1010], [-36, -986], [-58, -952], [-44, -924]], 8); crack([[-36, -986], [-10, -976], [2, -958]], 6); } crack([[-176, -800], [-148, -804], [-134, -784], [-116, -786]], 6);
    for (const [s, x, y] of torn ? [[sockL, -128, -888]] : [[sockL, -128, -888], [sockR, -14, -896]]) { fill(c, s, '#04030a'); outline(c, s, 9); }
    K.hi(c, [[-170, -944], [-158, -996], [-110, -1030]], 10); if (!torn) K.hi(c, [[-64, -1036], [-34, -1030]], 7);
  };
  const eyeArt = (c, x, y, r) => { const e = ell(x, y, r * .62, r * .9, 0, 24); fill(c, e, '#fff6ea'); outline(c, e, r * .14); };
  K.cast(B, P, [
    { n: 'halo.glow', b: [-560, -1420, 560, -300], p: [0, -860], d: c => glow(c, 0, -860, 555, '#8f84ff', .5), g: 0 },
    { n: 'pool', b: [-440, -70, 440, 74], p: [0, 0], d: c => { const s = S([[-418, 2], [-330, -28], [-190, -34], [-40, -46], [150, -40], [300, -32], [420, -4], [350, 26], [190, 40], [40, 56], [-160, 46], [-330, 32]]); wet(c, s, 9, { flow: () => 0, seed: 3 }); shine(c, [[-330, -8], [-210, -22], [-70, -28]], 9); shine(c, [[180, -20], [270, -14]], 6, .6); shine(c, [[60, 36], [170, 28]], 5, .5); } },
    { n: 'body', b: [-380, -1170, 400, 50], p: [0, 0], d: drawBody },
    // the neck of the bottle it came out of
    { n: 'crown', b: [-190, -170, 190, 90], p: [0, 0], at: [60, -1086], d: c => {
      const s = K.poly([[-150, 40], [-158, -40], [-134, -120], [-104, -50], [-74, -86], [-46, -30], [-12, -146], [28, -36], [60, -76], [88, -28], [126, -132], [158, -36], [150, 40], [76, 62], [0, 68], [-76, 62]], 7, 1.5, 22); c.save(); c.globalAlpha = .92; G(c, s, GLASS, { size: 18, w: 12, seed: 6, tone: (x, y) => .62 - x / 420 - y / 300 + Math.sin(x / 16) * .1 }); c.restore();
      const l = ell(0, 40, 156, 30, 0, 30); ink(c, l, 34, { closed: true, wob: .1 }); ink(c, [...l, l[0], l[1]], 21, { col: '#4a94ac', closed: true, wob: .1 }); ink(c, l.slice(2, 40).map(([x, y]) => [x, y + 3]), 8, { col: '#a9e6ea', a: .8 }); ink(c, l.slice(38, 78).map(([x, y]) => [x, y - 3]), 6, { col: '#eafffb' }); K.hi(c, [[-134, 10], [-140, -40], [-130, -86]], 9, '#ffffff', .95); K.hi(c, [[-14, -20], [-14, -70], [-10, -112]], 7, '#ffffff', .9); K.hi(c, [[122, 0], [124, -50], [126, -96]], 6, '#ffffff', .8);
      // its label, by a thread
      ink(c, spline([[96, 40], [116, 56], [122, 70]]), 7, { col: '#d8263a', t0: 0, t1: 0 });
    } },
    { n: 'label', b: [-70, -20, 80, 190], p: [0, 0], at: [180, -1020], m: 'sway', a: 8, s: 1.8, d: c => { ink(c, spline([[0, -6], [6, 24], [2, 50]]), 7, { col: '#d8263a', t0: 0, t1: 0 }); const s = K.poly([[-48, 62], [4, 34], [58, 60], [62, 166], [30, 158], [8, 172], [-20, 160], [-52, 168]], 4, 2, 18); G(c, s, ['#5d3f4e', '#a07a68', '#d9b98c', '#f2dfb2', '#fff6dc'], { size: 14, w: 9 }); c.font = 'italic bold 50px Georgia'; c.textAlign = 'center'; c.fillStyle = '#2a2048'; c.fillText('Ink', 4, 124); fill(c, blob(2, 56, 7, 7, 8), INK); } },
    { n: 'mask', b: [-215, -1070, 70, -650], p: [-80, -860], d: c => drawMask(c, 0) },
    { n: 'maskb', b: [-215, -1070, 70, -650], p: [-80, -860], d: c => drawMask(c, 1) },
    { n: 'look.glow', b: [-215, -1000, 80, -780], p: [-80, -860], d: c => { for (const [x, y] of [[-128, -888], [-14, -896]]) { glow(c, x, y, 58, '#b8a4ff', .8); fill(c, blob(x, y, 15, 17, 12), '#f2ecff'); fill(c, blob(x, y, 5, 13, 8), '#3a2c86'); } }, g: 0 },
    { n: 'big.glow', b: [-150, -150, 150, 150], p: [0, 0], at: [-6, -884], d: c => { glow(c, 0, 0, 148, '#ff8fd6', .7); eyeArt(c, 0, 0, 84, '#ff6fc4', 1); }, g: 2 },
  ]);
  sprite(B + '.eye.glow', 150, 130, 128, .5, .5, c => { glow(c, 75, 65, 64, '#b39cff', .6); eyeArt(c, 75, 65, 42, '#8a6cff'); }, 2);
  // ------------------------------------------------------------------ what it reaches with
  // a limb lying down, shoulder at the left: the engine draws it along a curve
  sprite(B + '.limb', 1024, 176, 128, 0, .5, c => {
    const t = [], b = []; for (let i = 0; i <= 50; i++) { const x = -10 + i * 21; t.push([x, 40 + (n1(i * .5) - .5) * 14]); b.push([x, 124 + (n1(i * .45 + 9) - .5) * 14]); } const s = [...spline(t), ...spline(b.slice().reverse())]; const r = Rng(8);
    for (let i = 0; i < 9; i++) { const x = 60 + i * 108 + r.r(-20, 20), L = r.r(14, 34); const d = drop(x, 126 + L, r.r(8, 13), L + 12); ink(c, [...d, d[0]], 10, { closed: true, col: LILAC }); fill(c, d, INKY); }
    for (const q of [t, b]) { ink(c, spline(q), 30, { t0: 0, t1: 0 }); ink(c, spline(q), 17, { col: LILAC, t0: 0, t1: 0, wob: .4 }); } paint(c, s, { cols: WET, size: 22, seed: 2, layers: 3, tone: (x, y) => .34 - (y - 82) / 230 + Math.sin(x / 34 + y / 11) * .12, flow: (x, y) => .18 + Math.sin(x / 80) * .1 });
    clipTo(c, s, () => { for (let i = 0; i < 26; i++) { const x = i * 42 - 20; ink(c, spline([[x, 126], [x + 26, 86], [x + 62, 40]]), 8, { col: '#030208', a: .75 }); ink(c, spline([[x + 12, 108], [x + 30, 82], [x + 52, 56]]), 4, { col: '#6a5fc4', a: .7 }); } }); for (let i = 0; i < 6; i++) shine(c, [[40 + i * 165, 56], [90 + i * 165, 52], [150 + i * 165, 57]], 8, .75);
  }, 6);
  const nib = (c, a, L, w, x0 = 0, y0 = 0) => { c.save(); c.translate(x0, y0); c.rotate(a); const s = S([[10, -w * .5], [-L * .22, -w * .62], [-L * .5, -w * .56], [-L * .8, -w * .2], [-L, 0], [-L * .8, w * .2], [-L * .5, w * .56], [-L * .22, w * .62], [10, w * .5]]); G(c, s, STEEL, { size: 12, w: 10, tone: (x, y) => .86 - y / w * .5 + x / L * .1, sh: .3, in: () => fill(c, S([[-L * .66, -w], [-L * .72, 0], [-L * .66, w], [-L * 1.1, w], [-L * 1.1, -w]]), INKY) }); ink(c, [[-L * .32, 0], [-L * .96, 0]], 5, { t0: 0 }); fill(c, blob(-L * .32, 0, 7, 7, 9), INK); K.hi(c, [[-L * .1, -w * .34], [-L * .4, -w * .34], [-L * .62, -w * .2]], 5); const b = S([[24, -w * .6], [-L * .1, -w * .7], [-L * .1, w * .7], [24, w * .6]]); G(c, b, GOLD, { size: 8, w: 8 }); c.restore(); };
  // a hand of five nibs, pointing left. Pivot at the wrist
  const hand = (c, x, y, open) => { c.save(); c.translate(x, y); for (const [a, L, px, py] of [[-.95 * open, 96, -16, -34], [-.42 * open, 132, -38, -26], [0, 146, -48, 0], [.42 * open, 130, -38, 26], [1.05 * open, 88, -12, 36]]) { ink(c, [[0, 0], [px - 20, py]], 46, { t0: 0, t1: 0 }); nib(c, -a, L, 38, px - 26, py); } wet(c, S([[44, -40], [0, -54], [-44, -44], [-62, 0], [-44, 46], [0, 54], [44, 40], [60, 0]]), 9, { flow: () => .2, seed: 4 }); shine(c, [[20, -34], [-14, -38], [-40, -22]], 8); for (const q of [[[0, 46], 26], [[-34, 40], 16]]) { const d = drop(q[0][0], q[0][1] + q[1], 9, q[1]); ink(c, [...d, d[0]], 8, { closed: true, col: LILAC }); fill(c, d, INKY); } c.restore(); };
  sprite(B + '.hand', 330, 330, 128, 226 / 330, .5, c => hand(c, 226, 165, 1), 5);
  sprite(B + '.spike', 90, 210, 128, .5, 40 / 210, c => { c.translate(45, 160); c.rotate(1.5708); nib(c, 0, 140, 46); }, 5);
  // ------------------------------------------------------------------ what it leaves about
  sprite(B + '.ripple', 460, 120, 128, .5, .5, c => { const s = S([[20, 62], [90, 42], [170, 38], [230, 14], [296, 36], [370, 42], [440, 62], [360, 84], [230, 96], [100, 84]]); wet(c, s, 9, { flow: () => 0 }); for (const x of [170, 292]) { glow(c, x, 56, 30, '#b8a4ff', .8); fill(c, S([[x - 17, 56], [x, 48], [x + 17, 55], [x, 64]]), '#f2ecff'); } shine(c, [[96, 56], [140, 50]], 7); }, 4);
  sprite(B + '.splash', 640, 640, 128, .5, 60 / 640, c => { const r = Rng(6), p = [[40, 596]]; for (let i = 0; i < 9; i++) { const u = i / 8, x = 90 + u * 460, h = 150 + Math.sin(u * 3.1416) * 380 * (i % 2 ? .58 : 1), l = (u - .5) * 130; p.push([x + l - 12, 580 - h], [x + l + 12, 580 - h + 5]); if (i < 8) p.push([x + 30 + l * .4, 580 - h * .3]); } p.push([600, 596], [320, 616]); wet(c, spline(p, true), 11, { size: 26 }); for (let i = 0; i < 7; i++) { const x = 140 + i * 60; shine(c, [[x, 540], [x + (x - 320) * .1, 440], [x + (x - 320) * .22, 360 + Math.abs(i - 3) * 34]], 8, .6); } for (let i = 0; i < 12; i++) { const a = r.r(-2.7, -.45), d = r.r(330, 500), q = r.r(9, 19), x = 320 + Math.cos(a) * d * .62, y = 570 + Math.sin(a) * d; fill(c, blob(x, y, q + 6, q + 6, 10), LILAC); fill(c, blob(x, y, q, q, 10), INKY); } }, 4);
  sprite(B + '.bubble', 90, 90, 128, .5, .5, c => { const s = blob(45, 45, 32, 32, 14, .02); ink(c, [...s, s[0]], 15, { closed: true }); ink(c, [...s, s[0]], 8, { col: LILAC, closed: true }); fill(c, s, '#15112c', .85); shine(c, [[26, 42], [32, 28], [46, 23]], 7, .95, '#ffffff'); }, 2);
  // a drip gathering on the ceiling: hangs down from its pivot
  sprite(B + '.gather', 150, 190, 128, .5, 176 / 190, c => { const s = S([[4, -10], [30, 22], [52, 42], [58, 84], [50, 124], [75, 166], [100, 124], [92, 84], [98, 42], [120, 22], [146, -10]]); wet(c, s, 9); shine(c, [[60, 116], [58, 128], [66, 146]], 7, .95); }, 4);
  // the flood's surface: repeats
  tiled(B + '.flood', 768, 260, 128, .5, 200 / 260, (c, W, H, T) => { const a = x => 46 + wave(x, W, 3, 5, 1, 7) * 17, t = []; for (let x = -10; x <= W + 190; x += 7) t.push([x, a(x)]); ink(c, t, 30, { t0: 0, t1: 0 }); ink(c, t, 17, { col: LILAC, t0: 0, t1: 0, wob: .35 }); fill(c, [...t, [W + 200, 262], [-20, 262]], INKY); ink(c, t.map(([x, y]) => [x, y + 24]), 6, { col: '#5a4fb4', t0: 0, t1: 0, a: .8 }); const r = Rng(6); c.textAlign = 'center'; for (const [w, x, y] of [['once', 90, 118], ['little', 262, 150], ['thread', 440, 112], ['home', 610, 152], ['never', 160, 200], ['again', 520, 208]]) T(x, X => { c.font = 'italic 40px Georgia'; c.fillStyle = 'rgba(185,174,255,.42)'; c.fillText(w, X, y); }); for (let i = 0; i < 8; i++) { const X = r.r(0, W), q = r.r(7, 15), y = a(X) - r.r(4, 14); T(X, x => { fill(c, blob(x, y, q + 5, q + 5, 10), LILAC); fill(c, blob(x, y, q, q, 10), INKY); }); } }, 4);
  // what it spits. Shots turn to face the way they fly: nose to the right
  sprite('shot/inkwraith_drop', 170, 90, 160, 110 / 170, .5, c => { c.translate(110, 45); c.rotate(-1.5708); const s = drop(0, 0, 28, 92); wet(c, s, 7, { size: 10 }); shine(c, [[-14, 4], [-12, -14], [-5, -32]], 7, .95); }, 3);
  sprite('shot/inkwraith_gob', 240, 200, 160, .55, .5, c => { const s = S([[210, 100], [190, 146], [138, 168], [86, 152], [40, 160], [66, 126], [14, 104], [62, 78], [36, 40], [92, 50], [142, 30], [192, 54]]); wet(c, s, 9, { size: 16 }); shine(c, [[106, 60], [142, 48], [172, 60]], 8, .9); for (const [x, y] of [[150, 88], [150, 122]]) { glow(c, x, y, 24, '#b8a4ff', .8); fill(c, blob(x, y, 9, 7, 10), '#f2ecff'); } }, 3);
  // ------------------------------------------------------------------ portrait
  sprite('face/inkwraith', 300, 300, 200, .5, .5, c => { trace(c, ell(150, 150, 140, 140)); c.closePath(); c.clip(); fill(c, ell(150, 150, 150, 150), '#4a58ac'); glow(c, 100, 90, 170, '#e8b868', .5); c.translate(188, 582); c.scale(.5, .5); c.translate(0, 0); drawBody(c); drawMask(c, 0); for (const [x, y] of [[-128, -888], [-14, -896]]) { glow(c, x, y, 70, '#b8a4ff', .85); fill(c, blob(x, y, 15, 17, 12), '#f2ecff'); fill(c, blob(x, y, 5, 13, 8), '#3a2c86'); } }, 5);
}
