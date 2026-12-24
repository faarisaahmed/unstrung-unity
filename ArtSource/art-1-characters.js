// Characters are drawn in parts so they can be jointed, squashed and rolled in the engine.
{
  const RED = '#d8263a';
  const S = 320, C = S / 2, R = 128;
  // Bead is a ball of thread somebody wound by hand, in a hurry: lumpy, a little squashed, strands slipping off the edge. There is no circle in it:
  // the outline is whatever the strands do. beadBall draws it round 0,0 at any size (the story pages and the map use it too).
  window.beadBall = (c, R, o = {}) => {
    const { seed = 9, w = R * .25, loose = 1, ink: K = R * .085, cols, mixes = ['#7c1130', '#f0483f'], slips = ['#d8263a', '#c21f36', '#a3162f'], end = RED, dark = '#22051a', heart = '#3a0820' } = o, r = Rng(seed), all = [];
    const rad = a => R * (1 + .045 * Math.sin(2 * a + .5) + .035 * Math.sin(3 * a + 2.2) + .02 * Math.sin(5 * a + 1));    // how far out the winding reaches, all the way round
    // each bundle is wound round its own axis (its angle on the page, its lean towards us) between two heights, so the strands really do go over the edge
    for (const [ph, lean, v0, v1, col] of (cols ? (q => q.map((b, i) => [...b.slice(0, 4), cols[i]])) : q => q)([[1.5, .15, -.95, .95, '#7d1030'], [.25, .5, -.55, .45, '#a3162f'], [2.5, -.35, -.2, .8, '#b81a34'], [-.75, .3, -.85, -.1, '#cc2138'], [-.2, -.28, -.42, .3, '#e8364a'], [1.95, .42, .12, .74, '#db2a3c']])) {
      const n = Math.max(3, Math.round((v1 - v0) * R / (w * .86))), N = [Math.cos(ph) * Math.cos(lean), Math.sin(ph) * Math.cos(lean), Math.sin(lean)], U = [-Math.sin(ph), Math.cos(ph), 0], V = [N[1] * U[2] - N[2] * U[1], N[2] * U[0] - N[0] * U[2], N[0] * U[1] - N[1] * U[0]], b = [];
      for (let k = 0; k < n; k++) {
        const v = lerp(v0, v1, (k + .5) / n) + r.r(-.015, .015), h = Math.sqrt(Math.max(.02, 1 - v * v)), tip = r.r(-.012, .012), fat = 1 + r.r(-.02, .05), pts = []; for (let q = 0; q < 72; q++) { const t = q / 72 * Math.PI * 2, d = v + tip * Math.sin(t), P = [0, 1, 2].map(m => N[m] * d + h * (Math.cos(t) * U[m] + Math.sin(t) * V[m])); pts.push(P); }
        let st = pts.findIndex((P, q) => P[2] > -.06 && pts[(q + 71) % 72][2] <= -.06); const run = []; if (st < 0) { if (pts[0][2] < 0) continue; st = 0; } for (let q = 0; q < 73; q++) { const P = pts[(st + q) % 72]; if (P[2] <= -.06) break; const m = rad(Math.atan2(P[1], P[0])) * (P[2] < .5 ? lerp(fat, 1, P[2] * 2) : 1); run.push([P[0] * m, P[1] * m]); }
        if (run.length > 4) b.push({ p: spline(run), w: w * r.r(.92, 1.1), col: mix(col, mixes[k % 2 ? 0 : 1], r.r(0, .2)), s: k + ph * 9 });
      }
      all.push(b);
    }
    // loops that slipped, and ends that worked themselves free
    const slip = !loose ? [] : [[-2.3, .34, .13], [.35, .26, .06], [2.2, .34, .08]].map(([a, sp, up], i) => { const P = (t, k) => { const m = rad(a + t); return [Math.cos(a + t) * m * k, Math.sin(a + t) * m * k]; }; return { p: spline([P(-sp, .86), P(-sp * .6, 1 + up * .5), P(0, 1 + up), P(sp * .55, 1 + up * .35), P(sp, .84)]), w: w * .5, col: slips[i], s: i + 3 }; });
    const ends = !loose ? [] : [[.45, .3], [2.5, .26], [3.75, .2]].map(([a, L], i) => { const m = rad(a), x = Math.cos(a) * m * .93, y = Math.sin(a) * m * .93, t = a + 1; return { p: spline([[x, y], [x + Math.cos(t) * L * R * .55, y + Math.sin(t) * L * R * .55], [x + Math.cos(t - .7) * L * R, y + Math.sin(t - .7) * L * R]]), w: w * .4, col: end, s: i + 5, t1: .7 }; });
    for (const l of [...slip, ...ends, ...all.flat()]) ink(c, l.p, l.w + K * 2, { t0: .04, t1: l.t1 || .04, wob: .12, seed: l.s, min: .5 });
    for (const l of [...slip, ...ends]) yarn(c, l.p, l.w, l.col, { seed: l.s, lo: .5, hi: .5, edge: 0, t1: l.t1 || 0 });
    fill(c, blob(0, 0, R * .8, R * .8, 12), heart);
    for (const b of all) { for (const l of b) ink(c, l.p, l.w + K * 1.15, { t0: .05, t1: .05, col: dark, seed: l.s }); for (const l of b) yarn(c, l.p, l.w, l.col, { seed: l.s, lo: .5, hi: .5, edge: .75, t0: .05, t1: .05 }); }
  };
  sprite('bead/wound', 380, 380, 300, .5, .5, c => { c.translate(190, 190); beadBall(c, R - 6); }, 6);                      // this whole sprite turns when Bead rolls
  // the light stays put while the thread turns underneath; it fades out before the edge, so it never draws a circle of its own
  sprite('bead/shade', S, S, 300, .5, .5, c => {
    let g = c.createRadialGradient(C - 40, C - 50, 8, C - 34, C - 42, R * .85); g.addColorStop(0, 'rgba(255,200,150,.3)'); g.addColorStop(.5, 'rgba(255,160,120,.1)'); g.addColorStop(1, 'rgba(255,150,120,0)'); c.fillStyle = g; c.fillRect(0, 0, S, S);
    g = c.createRadialGradient(C - 30, C - 38, R * .5, C, C, R * 1.02); g.addColorStop(0, 'rgba(30,6,50,0)'); g.addColorStop(.45, 'rgba(30,6,50,.22)'); g.addColorStop(.82, 'rgba(26,6,48,.5)'); g.addColorStop(1, 'rgba(24,6,46,0)'); c.save(); c.beginPath(); c.arc(C, C, R * 1.02, 0, 7); c.clip(); c.fillStyle = g; c.fillRect(0, 0, S, S); c.restore();
  }, 0);
  // the bits that never lie flat: Bead's cowlick. They stay on top and spring about. Pivot at the root.
  window.beadCurl = (c, cols = [RED, '#c21f36', '#a3162f']) => {
    const L = [[spline([[8, 8], [22, -14], [48, -26], [74, -20]]), 9, cols[2], .8], [spline([[-6, 8], [-6, -20], [-22, -40], [-44, -38], [-46, -20], [-30, -18]]), 10, cols[1], .5], [spline([[0, 10], [8, -28], [34, -54], [68, -56], [84, -40]]), 13, cols[0], .7]];
    for (const [p, w, , t1] of L) ink(c, p, w + 14, { t1, min: .45 }); for (const [p, w, col, t1] of L) yarn(c, p, w, col, { t1, seed: w, edge: .4 });
  };
  sprite('bead/curl', 200, 130, 300, .5, .15, c => { c.translate(100, 110); beadCurl(c); }, 5);
  // eyes: two plain black ovals, like holes in the wool, no pupils and no shine; the wool round them is a little paler so they read in the dark. Everything they say, they say by where they are and how far they are open.
  window.beadEye = (c, k = 1) => { c.save(); c.scale(k, k); c.save(); c.filter = 'blur(3px)'; fill(c, blob(0, 0, 25, 37, 12, .03, 3), '#ff9b7c', .28); c.restore(); fill(c, blob(0, 0, 17.5, 29.5, 12, .03, 2), '#0b0712'); c.restore(); };
  sprite('bead/eye', 112, 140, 300, .5, .5, c => { c.translate(56, 70); beadEye(c); }, 0);
  sprite('bead/lid', 112, 60, 300, .5, .5, c => { c.save(); c.filter = 'blur(3px)'; ink(c, spline([[30, 25], [56, 38], [82, 24]]), 17, { col: '#ff9b7c', a: .5, t0: .35, t1: .35 }); c.restore(); ink(c, spline([[30, 26], [56, 39], [82, 25]]), 10, { col: '#0b0712', t0: .35, t1: .35 }); }, 0);
  // the end of the thread is tied in a fat knot: that is what hits things
  sprite('thread/knot', 130, 130, 300, .5, .5, c => { cord(c, spline([[66, 66], [96, 40], [104, 70], [70, 74]]), 18, '#b41a33', { seed: 2 }); cord(c, spline([[60, 60], [34, 40], [26, 72], [58, 86]]), 18, '#b41a33', { seed: 5 }); cord(c, spline([[44, 88], [44, 52], [74, 38], [88, 62], [74, 90], [48, 88]]), 21, RED, { seed: 4 }); cord(c, spline([[46, 62], [66, 66], [86, 80]]), 19, '#e63a45', { seed: 7 }); for (const y of [54, 74]) cord(c, spline([[96, y], [112, y - 4], [124, y + 5]]), 7, RED, { t1: .6 }); }, 4);
  sprite('thread/red', 256, 32, 300, .5, .5, c => cord(c, spline([[-20, 16], [276, 16]]), 20, RED, { seed: 3, step: 256 / 21, even: 1, fuzz: 0 }), 4);
  // ---- Lintmite: a grudge made of fluff, one button eye sewn on
  const LW = 420, LH = 360, X = 210, Y = 185;
  sprite('lintmite/body', LW, LH, 300, .5, .42, c => {
    const r = Rng(12), o = []; for (let i = 0; i < 46; i++) { const a = i / 46 * Math.PI * 2, spike = i % 2 ? r.r(1.02, 1.17) : r.r(.86, .95), up = 1 + .12 * Math.max(0, -Math.sin(a)); o.push([X + Math.cos(a) * 132 * spike, Y + Math.sin(a) * 104 * spike * up]); } const sh = spline(o, true, 2.5);
    paint(c, sh, { cols: ['#1d1433', '#3b2553', '#74406a', '#b8657a', '#eda58f'], size: 30, seed: 8, layers: 4, alpha: .85, bend: .7, tone: (x, y) => { const dx = (x - X) / 140, dy = (y - Y) / 112; return .43 - dx * .22 - dy * .46 + (n2(x / 17, y / 15) - .5) * .32; }, flow: (x, y) => Math.atan2(y - Y, x - X) + .7 });
    for (let i = 0; i < 120; i++) { const a = r.r(0, 6.283), k = r.r(.25, 1), x = X + Math.cos(a) * 126 * k, y = Y + Math.sin(a) * 102 * k, L = r.r(16, 38), b = a + r.r(-.7, .7), li = -Math.cos(a) * .3 - Math.sin(a) * .6; ink(c, spline([[x, y], [x + Math.cos(b) * L * .6, y + Math.sin(b) * L * .6], [x + Math.cos(b + .5) * L, y + Math.sin(b + .5) * L]]), r.r(2, 4), { col: li > .1 ? r.p(['#f3b79b', '#d98283']) : r.p(['#20153a', '#51305c']), a: .85, t0: .1, t1: .9, seed: i }); }
    outline(c, sh, 7, { seed: 7 }); for (let i = 0; i < 26; i++) { const a = r.r(0, 6.283), x = X + Math.cos(a) * 128, y = Y + Math.sin(a) * 104, b = a + r.r(-.5, .5), L = r.r(14, 40); ink(c, spline([[x, y], [x + Math.cos(b) * L * .6, y + Math.sin(b) * L * .6], [x + Math.cos(b + r.r(-.9, .9)) * L, y + Math.sin(b + .3) * L]]), 5, { t0: 0, t1: .9, seed: i }); }
  }, 7);
  sprite('lintmite/face', 240, 170, 300, .5, .5, c => {   // one sewn button, one hollow; a crooked stitched mouth
    const e = blob(76, 74, 34, 37, 12, .04, 3); fill(c, e, '#0e0a1c'); fill(c, blob(66, 64, 11, 13, 9, .06), '#ffdf9e'); const b = blob(166, 70, 36, 35, 14, .02, 6); paint(c, b, { cols: ['#5c2b2e', '#a8552f', '#e79a45', '#ffd98a'], size: 13, tone: (x, y) => .55 - (x - 166) / 90 - (y - 70) / 70, flow: () => .6 }); outline(c, b, 7); outline(c, blob(166, 70, 25, 24, 12, .03), 3); for (const s of [-1, 1]) { ink(c, [[166 - 9, 70 - 9 * s], [166, 70], [166 + 9, 70 + 9 * s]], 6, { col: '#d8263a', t0: 0, t1: 0 }); } ink(c, spline([[30, 34], [62, 26], [104, 48]]), 9, { t0: .3, t1: .4 }); ink(c, spline([[64, 128], [96, 119], [128, 131], [170, 121]]), 6, { t0: .2, t1: .2 }); for (const [x, y] of [[80, 122], [104, 122], [128, 130], [150, 126]]) ink(c, [[x - 2, y - 11], [x, y], [x + 3, y + 11]], 4.5, { t0: .2, t1: .3 });
  }, 5);
  sprite('lintmite/leg', 70, 130, 300, .5, .92, c => { ink(c, spline([[34, 6], [22, 40], [44, 72], [30, 122]]), 15, { t0: 0, t1: .8 }); ink(c, spline([[31, 14], [23, 40], [38, 66]]), 3.4, { col: '#9a86c4', a: .9 }); }, 4);
}
