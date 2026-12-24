// A ripple of cloth running along the floor. Points right (the way it travels); pale, so it can be tinted.
{
  sprite('shot/wave', 330, 230, 200, .5, .06, c => {
    const s = spline([[8, 216], [40, 190], [92, 120], [150, 54], [214, 26], [272, 48], [300, 92], [282, 122], [256, 104], [232, 92], [222, 118], [238, 168], [280, 204], [322, 216], [200, 222], [80, 222]], true);
    paint(c, s, { cols: ['#8f86a8', '#beb6cc', '#e6dfe6', '#fffaf0'], size: 26, seed: 4, tone: (x, y) => .95 - y / 260 + (x > 210 ? -.2 : .05), flow: (x, y) => -.9 + x / 260 });
    clipTo(c, s, () => { for (let i = 0; i < 6; i++) ink(c, spline([[30 + i * 26, 214], [90 + i * 24, 150 - i * 6], [160 + i * 16, 76 + i * 7], [226 + i * 8, 58 + i * 9]]), 4, { a: .38, t0: .3, t1: .3 }); });
    outline(c, s, 9, { seed: 2 }); yarn(c, spline([[16, 212], [60, 168], [106, 104], [158, 52], [214, 28], [268, 48]]), 13, '#ffffff', { t0: .4, t1: .2, seed: 3 });
    for (const [x, y, a] of [[300, 92, .6], [270, 48, -.3], [210, 24, -1]]) yarn(c, spline([[x, y], [x + 16, y - 12 + a * 8], [x + 24, y + a * 16]]), 8, '#ffffff', { t0: .1, t1: .6, seed: x });
  });
}
