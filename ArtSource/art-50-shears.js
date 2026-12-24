// The Shears: the Weaver's own scissors, dropped long ago and still tidying. Plus the needle they leave, map marks, and the app's icon.
{
  const K = window.K20, { G, S, ell, hi } = K, RED = '#d8263a';
  // One half: blade to the left of the rivet, bow (finger loop) to the right and below. The other half is this one turned over.
  const W = 1560, H = 640, PX = 850, PY = 250;
  const half = (n, flip) => sprite('boss/shears.' + n, W, H, 180, PX / W, flip ? PY / H : 1 - PY / H, c => {
    if (flip) { c.translate(0, H); c.scale(1, -1); }
    // the arm and its bow, black japanned iron with brass showing where hands wore it
    const IRON = ['#120d26', '#241c44', '#3d3266', '#5f5490', '#9a8ec4'];
    const arm = S([[PX - 60, PY - 44], [PX + 60, PY - 46], [PX + 190, PY + 10], [PX + 330, PY + 74], [PX + 344, PY + 128], [PX + 200, PY + 96], [PX + 60, PY + 52], [PX - 60, PY + 40]]); G(c, arm, IRON, { w: 13, seed: 4, size: 26 });
    const bx = PX + 490, by = PY + 170, out = ell(bx, by, 196, 150, .22, 30, .012, 5), inn = ell(bx + 6, by + 4, 122, 84, .22, 26, .02, 8);
    c.save(); const p = new Path2D(); for (const q of [out, inn]) { q.forEach(([x, y], i) => i ? p.lineTo(x, y) : p.moveTo(x, y)); p.closePath(); } c.clip(p, 'evenodd'); G(c, out, IRON, { w: 0, seed: 9, size: 28, round: 1 }); hi(c, [[bx - 150, by - 60], [bx - 60, by - 118], [bx + 50, by - 122]], 13, '#c9bdf0', .8); hi(c, [[bx - 40, by + 112], [bx + 70, by + 116], [bx + 140, by + 60]], 9, '#d99a4a', .75); c.restore(); outline(c, out, 13, { seed: 3 }); outline(c, inn, 11, { seed: 6 });
    // the blade: ground bright along the edge, chipped, a dark spine
    const blade = K.poly([[PX + 50, PY - 60], [PX - 110, PY - 84], [PX - 420, PY - 74], [PX - 700, PY - 36], [PX - 822, PY + 12], [PX - 640, PY + 17], [PX - 604, PY + 9], [PX - 566, PY + 20], [PX - 300, PY + 24], [PX - 262, PY + 12], [PX - 226, PY + 26], [PX + 40, PY + 40]], 4, 2, 30);
    G(c, blade, ['#2a2550', '#4e5488', '#8d95c0', '#d3d9ee', '#ffffff'], { w: 13, seed: 12, size: 24, ang: .06, bend: .1, tone: (x, y) => .28 + (y - PY + 84) / 108 * .62 });
    clipTo(c, blade, () => { ink(c, spline([[PX + 30, PY - 18], [PX - 300, PY - 26], [PX - 690, PY - 2]]), 6, { col: '#373066', a: .8, t0: .2, t1: .5 }); for (let i = 0; i < 9; i++) { const x = PX - 60 - i * 82; ink(c, [[x, PY + 24], [x - 14, PY - 6]], 3.5, { col: '#6f78ab', a: .6, t0: .5, t1: .8 }); } const g = c.createLinearGradient(0, PY - 84, 0, PY + 26); g.addColorStop(0, 'rgba(30,12,64,.55)'); g.addColorStop(.6, 'rgba(30,12,64,0)'); c.fillStyle = g; c.fillRect(0, 0, W, H); });
    hi(c, [[PX - 40, PY + 26], [PX - 200, PY + 17], [PX - 280, PY + 15]], 6); hi(c, [[PX - 330, PY + 16], [PX - 460, PY + 12], [PX - 560, PY + 12]], 6);
    // cut ends of every colour caught round the arm
    [['#8f7cc4', 0], [RED, 34], ['#e0a458', 62], [RED, 88]].forEach(([col, d], i) => { const x = PX + 110 + d, y = PY - 26 + d * .46; yarn(c, spline([[x - 14, y - 8], [x + 6, y + 40], [x - 12, y + 92]]), 24, col, { seed: i }); }); for (let i = 0; i < 4; i++) { const x = PX + 118 + i * 30, y = PY + 62 + i * 14; yarn(c, spline([[x, y], [x - 12 + i * 9, y + 60], [x + 14 - i * 12, y + 110 + i * 12]]), 17, [RED, '#8f7cc4', RED, '#e0a458'][i], { seed: 4 + i, t1: .5 }); }
  }, 6);
  half('low', 1); half('top', 0);
  sprite('boss/shears.rivet', 170, 170, 180, .5, .5, c => { const o = ell(85, 85, 62, 62, 0, 22, .015, 2); G(c, o, K.BRASS, { w: 12, round: 1, size: 16 }); ink(c, spline([[48, 98], [85, 85], [122, 70]]), 13, { t0: .7, t1: .7 }); hi(c, [[52, 66], [66, 48], [88, 42]], 7); }, 5);

  // A curved mending needle with a doubled thread: what Backstitch looks like in the hand
  sprite('item/stitch', 300, 300, 300, .5, .5, c => {
    yarn(c, spline([[70, 236], [40, 196], [70, 160], [120, 176], [150, 214], [196, 214], [222, 172], [196, 128], [226, 84]]), 19, RED, { seed: 2, t0: .5 });
    const n = S([[60, 62], [84, 48], [150, 92], [206, 156], [252, 246], [186, 182], [126, 122], [70, 88]]); G(c, n, K.STEEL, { w: 10, size: 14, ang: .8 }); hi(c, [[96, 70], [150, 112], [196, 164]], 6);
    const e = ell(84, 70, 15, 7, .75); fill(c, e, '#120c24'); yarn(c, spline([[40, 96], [66, 84], [86, 68], [112, 40], [150, 34]]), 15, RED, { seed: 6, t1: .5 });
  }, 5);
  sprite('fx/needlepin', 120, 260, 200, .5, .5, c => { const n = S([[60, 236], [50, 180], [47, 70], [52, 32], [60, 20], [68, 32], [73, 70], [70, 180]]); G(c, n, K.STEEL, { w: 9, size: 12, ang: 1.5 }); const e = ell(60, 54, 6, 15); fill(c, e, '#120c24'); hi(c, [[55, 90], [55, 170]], 5); yarn(c, spline([[24, 92], [44, 72], [60, 54], [84, 60], [98, 88]]), 13, RED, { seed: 3, t0: .4, t1: .5 }); }, 4);

  const M = (n, d) => sprite('map/' + n, 100, 100, 200, .5, .5, c => { c.translate(50, 50); d(c); }, 3);
  M('goal', c => { const o = ell(0, 0, 36, 36, 0, 26, .02); ink(c, [...o, o[0]], 17); yarn(c, [...o, ...o.slice(0, 3)], 10, RED, { seed: 2 }); const s = []; for (let i = 0; i < 8; i++) { const a = i * Math.PI / 4 - Math.PI / 2, r = i % 2 ? 9 : 24; s.push([Math.cos(a) * r, Math.sin(a) * r]); } G(c, K.poly(s, 3, .4, 9), ['#a0593f', '#f3b548', '#ffe99c', '#fffbe0'], { w: 6, size: 9 }); });
  M('note', c => { const n = S([[-3, 40], [-7, 4], [7, 4], [3, 40]]); G(c, n, K.STEEL, { w: 6, size: 6 }); G(c, ell(0, -14, 22, 21), K.TEAL, { w: 7, round: 1, size: 10 }); hi(c, [[-11, -18], [-4, -26]], 5); });
  M('loose', c => { yarn(c, spline([[-34, 6], [-14, -4], [2, 8], [20, -2]]), 13, '#f0c27a', { seed: 1, t0: .3 }); yarn(c, spline([[18, -2], [30, -12], [40, -8]]), 7, '#f0c27a', { t1: .5 }); yarn(c, spline([[18, 0], [32, 6], [38, 16]]), 7, '#f0c27a', { t1: .5 }); });

  // ---- the icon: Bead at night, on a rounded square of midnight cloth
  sprite('icon/app', 1024, 1024, 100, .5, .5, c => {
    const R = 186, x0 = 100, w = 824; const sq = new Path2D(); { const n = 5, C = 512, a = w / 2; for (let i = 0; i <= 360; i++) { const t = i * Math.PI / 180, ct = Math.cos(t), st = Math.sin(t), X = C + a * Math.sign(ct) * Math.abs(ct) ** (2 / n), Y = C + a * Math.sign(st) * Math.abs(st) ** (2 / n); i ? sq.lineTo(X, Y) : sq.moveTo(X, Y); } sq.closePath(); }
    c.save(); c.shadowColor = 'rgba(0,0,0,.42)'; c.shadowBlur = 30; c.shadowOffsetY = 14; c.fillStyle = '#1b1440'; c.fill(sq); c.restore();
    c.save(); c.clip(sq); const g = c.createLinearGradient(0, x0, 0, x0 + w); g.addColorStop(0, '#2c2466'); g.addColorStop(.55, '#4a3486'); g.addColorStop(1, '#8a4c8c'); c.fillStyle = g; c.fillRect(0, 0, 1024, 1024);
    const all = K.poly([[80, 80], [944, 80], [944, 944], [80, 944]], 2, 1, 60); c.globalAlpha = .5; paint(c, all, { cols: ['#1d1650', '#33287a', '#5a3f98', '#8c5aa6', '#c47fa6'], size: 60, seed: 5, layers: 2, alpha: .5, tone: (x, y) => .1 + (y - 100) / 824 * .55 + Math.max(0, 1 - Math.hypot(x - 512, y - 400) / 430) * .42, flow: (x, y) => Math.atan2(y - 400, x - 512) + 1.57 }); c.globalAlpha = 1;
    // the Moon behind, pale and big
    glow(c, 512, 400, 430, '#ffe8c4', .6); const m = ell(512, 392, 282, 282, 0, 120, 0, 3); G(c, m, ['#d9b4b8', '#f0d3ba', '#ffe9c4', '#fff3d6', '#fff9ea'], { w: 0, round: 1, size: 64, sh: .1, seed: 7, ang: .3 });
    clipTo(c, m, () => { for (const [x, y, r] of [[676, 330, 44], [330, 300, 30], [300, 400, 18], [724, 440, 20], [590, 186, 22]]) { fill(c, ell(x, y, r, r * .9, 0, 20, .05), '#dcb4b4', .5); } });
    // the ground is a fold of violet cloth; the thread runs over it and up out of the picture
    const hill = S([[-60, 790], [120, 752], [320, 744], [520, 756], [720, 750], [900, 742], [1090, 760], [1090, 1100], [-60, 1100]]); G(c, hill, ['#1a1140', '#2d1f60', '#4a3486', '#6f50a6', '#a57cc4'], { w: 16, size: 44, ang: .1, seed: 8, tone: (x, y) => .8 - (y - 740) / 190 * .7 }); K.stitch(c, spline([[40, 836], [240, 826], [430, 834], [640, 838], [830, 830], [1000, 836]]), 54, 34, 11, '#cda9dc');
    yarn(c, spline([[400, 742], [320, 772], [240, 748], [170, 776], [60, 762]]), 40, RED, { seed: 5 });
    const put = (n, x, y, k, a = 0) => { const s = SPR[n], cv = draw(n); c.save(); c.translate(x, y); c.rotate(a); c.scale(k, k); c.drawImage(cv, -s.w * s.px, -s.h * (1 - s.py)); c.restore(); };
    const bx = 522, by = 548, k = 1.84; fill(c, ell(bx + 10, 786, 250, 26), '#120a30', .55); put('bead/curl', bx - 6, by - 206, k * 1.15, -.1); put('bead/wound', bx, by, k, .25); put('bead/shade', bx, by, k); for (const s of [0, 1]) put('bead/eye', bx + 14 + s * 128, by + 6, k * (s ? 1.2 : 1.26));
    const r2 = c.createLinearGradient(0, x0, 0, x0 + w); r2.addColorStop(0, 'rgba(255,240,220,.55)'); r2.addColorStop(.3, 'rgba(255,240,220,0)'); c.lineWidth = 9; c.strokeStyle = r2; c.stroke(sq); c.restore();
  }, 3);
}
