// Gnarlknot, the Tangled Warden: the Fray's lost knitting balled up round old needles and woken angry. Faces left.
{
  const K = window.K20, { S, G, ell } = K, B = 'boss/gnarlknot', P = 180;   // px per unit
  const VIO = '#5c4a96', PALE = '#8f7cc4', DEEP = '#35285f', RED = '#d8263a';
  // a pushed-through knitting needle: pivot at the end inside the ball, pointing up
  const needle = (n, L, col, knob) => sprite(`${B}.${n}`, 110, L + 60, P, .5, 30 / (L + 60), c => { const x = 55, y1 = L + 30; const s = [[x - 9, y1], [x - 9, 60], [x, knob ? 50 : 14], [x + 9, 60], [x + 9, y1]]; G(c, knob ? [[x - 9, y1], [x - 9, 46], [x + 9, 46], [x + 9, y1]] : s, col, { cyl: 1, w: 8, ang: 1.57, seed: L }); if (knob) { G(c, ell(x, 34, 25, 25), K.REDS, { round: 1, w: 8, seed: 3 }); K.hi(c, [[x - 13, 30], [x - 5, 19]], 6); } K.hi(c, [[x - 3, 90], [x - 3, L * .6]], 4); });
  needle('n1', 420, K.WOOD, 1); needle('n2', 470, K.STEEL, 0); needle('n3', 440, K.BRASS, 1); needle('n4', 400, K.STEEL, 0);
  // the great ball: many colours of lost yarn, wound wrong. This one turns.
  sprite(B + '.ball', 800, 800, P, .5, .5, c => {
    const C = 400, R = 338, r = Rng(11), ball = blob(C, C, R, R * .97, 30, .03, 6); fill(c, ball, '#160e30');
    clipTo(c, ball, () => {
      const W = 44; for (const [ang, v0, v1, bow, col] of [[.2, -1, 1, .12, DEEP], [1.2, -1, .1, -.4, '#4a3a80'], [-.8, .1, 1, .4, '#463072'], [.9, -.2, .62, .1, VIO], [-.3, -1, -.42, -.35, '#6d5aa8'], [-1.3, -.3, .2, .2, '#7c4a86'], [.5, .42, 1, .35, '#54448c'], [2.2, -.35, .05, -.18, PALE], [-.1, .1, .3, .3, RED], [1.75, .2, .42, .12, '#e0a458']]) {
        const n = Math.max(2, Math.round((v1 - v0) * R / (W * .92))), ca = Math.cos(ang), sa = Math.sin(ang), at = (x, y) => [C + x * ca - y * sa, C + x * sa + y * ca];
        const line = v => { const h = Math.sqrt(Math.max(.02, 1 - v * v)), q = []; for (let i = 0; i <= 16; i++) { const t = i / 8 - 1; q.push(at(t * h * R * 1.08, (v + bow * (1 - t * t) * h * .6 + Math.sin(t * 5 + v * 9) * .018) * R)); } return spline(q); };
        fill(c, [...line(v0 - .07), ...line(v1 + .07).reverse()], '#0d0b1c', .8); for (let i = 0; i < n; i++) yarn(c, line(lerp(v0, v1, (i + .5) / n)), W, mix(col, i % 2 ? '#1c1238' : '#b7a2dc', r.r(0, .22)), { seed: i + ang * 9, lo: .5, hi: .45, edge: .85 });
      }
    });
    outline(c, ball, 13, { seed: 2 });
    for (let i = 0; i < 11; i++) { const a = i * .571 + r.r(-.2, .2), x = C + Math.cos(a) * (R - 16), y = C + Math.sin(a) * (R - 16), t = a + r.r(-1.2, 1.2), L = r.r(40, 72); yarn(c, spline([[x, y], [x + Math.cos(t) * L * .5, y + Math.sin(t) * L * .5], [x + Math.cos(t + r.r(-1, 1)) * L, y + Math.sin(t + .4) * L]]), 19, r.p([VIO, PALE, '#7c4a86', RED]), { t1: .6, seed: i }); }
  }, 6);
  sprite(B + '.shade', 760, 760, P, .5, .5, c => { const C = 380, s = blob(C, C, 334, 324, 30, .02, 6); clipTo(c, s, () => { const g = c.createRadialGradient(C - 120, C - 150, 60, C - 40, C - 40, 420); g.addColorStop(0, 'rgba(255,214,190,.24)'); g.addColorStop(.4, 'rgba(180,140,220,.05)'); g.addColorStop(.7, 'rgba(20,8,50,.3)'); g.addColorStop(1, 'rgba(10,4,34,.86)'); c.fillStyle = g; c.fillRect(0, 0, 760, 760); }); }, 4);
  sprite(B + '.foot', 230, 170, P, .5, .1, c => { K.ball ? 0 : 0; const s = blob(115, 88, 92, 62, 18, .03, 3); fill(c, s, '#241a48'); clipTo(c, s, () => { for (let i = 0; i < 7; i++) yarn(c, spline([[10, 30 + i * 20], [115, 48 + i * 21], [220, 24 + i * 20]]), 23, i % 2 ? VIO : '#46387c', { seed: i }); }); outline(c, s, 11, { seed: 4 }); }, 4);
  // face: a flour-sack patch, sewn on in a temper
  sprite(B + '.patch', 470, 370, P, .5, .5, c => {
    const s = K.poly([[52, 70], [220, 38], [420, 66], [436, 200], [410, 314], [230, 334], [62, 306], [36, 190]], 5, 3, 30);
    G(c, s, ['#6d4a5e', '#a98379', '#dcb99a', '#f3dfbf', '#fff4dc'], { size: 26, seed: 6, w: 10, base: .62, in: () => { for (let i = 0; i < 20; i++) { ink(c, [[30 + i * 22, 30], [34 + i * 22, 345]], 2, { a: .16 }); ink(c, [[30, 34 + i * 17], [445, 36 + i * 17]], 2, { a: .16 }); } ink(c, spline([[60, 280], [150, 300], [260, 290], [420, 292]]), 40, { col: '#8d5a63', a: .3 }); } });
    const e = [[60, 90], [120, 62], [190, 48], [262, 48], [336, 56], [404, 78], [424, 142], [428, 214], [410, 284], [340, 318], [262, 328], [180, 324], [104, 308], [54, 250], [44, 170]]; for (let i = 0; i < e.length; i++) { const [x, y] = e[i], dx = x - 235, dy = y - 188, d = Math.hypot(dx, dy); yarn(c, [[x - dx / d * 20, y - dy / d * 20], [x + dx / d * 22 + (i % 3 - 1) * 5, y + dy / d * 22]], 12, RED, { seed: i, t0: .1, t1: .1 }); }
    
  }, 6);
  for (const [n, r, cols] of [['eye1', 60, ['#4a1230', '#a8301f', '#ef7a2a', '#ffc25a', '#fff0b0']], ['eye2', 48, ['#4a1230', '#9a3a2a', '#e08a3a', '#ffd07a', '#fff0c0']]]) sprite(`${B}.${n}`, r * 2 + 40, r * 2 + 40, P, .5, .5, c => { K.btn(c, r + 20, r + 20, r, cols, { th: RED, seed: r, w: 9 }); });
  sprite(B + '.eyes.glow', 380, 180, P, .5, .5, c => { glow(c, 100, 90, 88, '#ff7a30', .7); glow(c, 268, 86, 72, '#ff8a3a', .6); });
  sprite(B + '.mouth', 260, 170, P, .5, .9, c => { const s = S([[18, 24], [70, 14], [130, 18], [196, 12], [242, 28], [228, 92], [176, 140], [120, 150], [58, 126], [26, 78]]); G(c, s, ['#0a0616', '#1c0a24', '#3c0c2c', '#5c1534'], { w: 11, seed: 3, base: .4 }); for (let i = 0; i < 6; i++) yarn(c, spline([[38 + i * 36, 8], [42 + i * 36 + (i % 2 ? 9 : -7), 74], [44 + i * 33, 128 - Math.abs(i - 2.5) * 14]]), 12, i % 2 ? '#a81a30' : RED, { seed: i, t0: .05, t1: .15 }); }, 4);
  // what it was guarding: a scrap of Bead's own red, still beating
  sprite(B + '.heart', 200, 190, P, .5, .5, c => { K.ball(c, 100, 95, 66, '#e8303f', { seed: 5, w: 20 }); });
  sprite(B + '.heart.glow', 320, 320, P, .5, .5, c => glow(c, 160, 160, 155, '#ff4a3a', .75));
  sprite(B + '.tear', 330, 290, P, .5, .5, c => { const s = S([[40, 150], [80, 60], [170, 30], [260, 70], [296, 150], [250, 230], [160, 262], [80, 226]]); fill(c, s, '#0d0716'); outline(c, s, 12); const r = Rng(4); for (let i = 0; i < 16; i++) { const a = i / 16 * 6.283, x = 166 + Math.cos(a) * 122, y = 146 + Math.sin(a) * 108; yarn(c, spline([[x, y], [x - Math.cos(a) * 24, y - Math.sin(a) * 20], [x - Math.cos(a + .6) * 46, y - Math.sin(a + .5) * 34]]), 13, r.p([VIO, PALE, RED]), { t1: .7, seed: i }); } }, 4);
  sprite(B + '.fist', 270, 270, P, .5, .5, c => { K.ball(c, 135, 135, 108, '#7460b4', { seed: 7, w: 32 }); yarn(c, spline([[32, 104], [90, 142], [180, 144], [240, 106]]), 27, RED, { seed: 2 }); yarn(c, spline([[36, 134], [92, 172], [178, 174], [236, 138]]), 27, '#b81a32', { seed: 5 }); }, 4);
  // carried needle: pivot where the knot grips it, pointing left
  sprite(B + '.pin', 860, 90, P, .66, .5, c => { const y = 45; G(c, [[6, y + 1], [90, y - 12], [770, y - 14], [770, y + 14], [90, y + 12]], K.STEEL, { ang: 0, size: 14, w: 9, seed: 5, tone: (X, Y) => .78 - (Y - y) / 26, sh: 0 }); G(c, ell(800, y, 34, 36), K.REDS, { round: 1, w: 9 }); K.hi(c, [[120, y - 5], [520, y - 6]], 4); K.hi(c, [[782, y - 12], [796, y - 22]], 6); }, 3);
  sprite('thread/gnarl', 256, 32, 300, .5, .5, c => yarn(c, spline([[-20, 16], [276, 16]]), 17, '#7a68b8', { seed: 3 }), 4);
  sprite('face/gnarlknot', 300, 300, 200, .5, .5, c => {
    const o = ell(150, 150, 140, 140), k = .54; clipTo(c, o, () => {
      fill(c, o, '#1a1238'); const put = (n, x, y, q = 1) => { const v = draw(`${B}.${n}`), s = SPR[`${B}.${n}`]; c.drawImage(v, 150 + (x + .4) * P * k - s.w * s.px * k * q, 150 - (y - 2.12) * P * k - s.h * (1 - s.py) * k * q, s.w * k * q, s.h * k * q); };
      put('ball', 0, 2.02); put('shade', 0, 2.02); put('patch', -.52, 2.12); put('eyes.glow', -.55, 2.3); put('eye1', -1.02, 2.24); put('eye2', -.12, 2.26); put('mouth', -.6, 1.92, .92);
    }); outline(c, o, 7);
  }, 5);
  rig('boss/gnarlknot', [
    { art: B + '.n1', x: -.35, y: 2.3, r: 42 }, { art: B + '.n2', x: -.1, y: 2.4, r: 13 }, { art: B + '.n3', x: .2, y: 2.4, r: -16 }, { art: B + '.n4', x: .4, y: 2.2, r: -46 },
    { art: B + '.foot', x: -.62, y: 0, m: 'leg', a: 8, ph: 1.6, k: .9 }, { art: B + '.foot', x: .8, y: 0, m: 'leg', a: 8, ph: 4.7, k: .9 },
    { art: B + '.ball', x: 0, y: 2.02 }, { art: B + '.shade', x: 0, y: 2.02 }, { art: B + '.tear', x: .82, y: 1.55 }, { art: B + '.heart.glow', x: .82, y: 1.55, m: 'pulse', a: .12, s: 7 }, { art: B + '.heart', x: .82, y: 1.55, m: 'pulse', a: .1, s: 7 },
    { art: B + '.patch', x: -.52, y: 2.12 }, { art: B + '.eyes.glow', x: -.55, y: 2.3 }, { art: B + '.eye1', x: -1.02, y: 2.24, m: 'eye', a: .05 }, { art: B + '.eye2', x: -.12, y: 2.26, m: 'eye', a: .05 }, { art: B + '.mouth', x: -.6, y: 1.82, m: 'none', k: .92 },
    { art: B + '.foot', x: -1.15, y: -.02, m: 'leg', a: 8, ph: 0 }, { art: B + '.foot', x: .3, y: -.02, m: 'leg', a: 8, ph: 3.14 },
  ].map(p => ({ m: 'none', ...p })));
}
