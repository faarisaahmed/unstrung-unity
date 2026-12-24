// node mock.mjs area out.png  : composes a pretend screen from rendered PNGs
import fs from 'node:fs'; const { default: puppeteer } = await import('/Users/faaris/WORKSPACE/games/metroidvania/node_modules/puppeteer-core/lib/esm/puppeteer/puppeteer-core.js');
const A = '/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Art/'; const [a, out, cx = '0'] = process.argv.slice(2);
const meta = Object.fromEntries(fs.readFileSync(A + 'art.txt', 'utf8').split('\n').map(l => { const [n, p, x, y] = l.split(' '); return [n, [+p, +x, +y]]; }));
const want = ['top', 'side', 'under', 'corner', 'fill', 'tuft1', 'tuft2', 'tuft3', 'sky', 'moon', 'far', 'mid', 'near', 'prop1', 'prop2', 'prop3', 'prop4', 'hang1', 'hang2', 'lamp'].map(n => a + '/' + n).concat(['bead/wound', 'bead/shade', 'bead/eye', 'bead/pupil', 'tile/plank', 'tile/plankend', 'tile/pins', 'tile/hook', 'tile/surface', 'tile/deep', 'tile/patch1', 'tile/crack2', 'tile/crystal1', 'tile/copper1', 'tile/ice1', 'tile/half1', 'lintmite/body', 'lintmite/face']);
const im = {}; for (const n of want) { let f = A + n + '.png'; if (fs.existsSync(f)) im[n] = 'data:image/png;base64,' + fs.readFileSync(f).toString('base64'); }
const b = await puppeteer.launch({ executablePath: '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', headless: 'new', protocolTimeout: 170000 }); const pg = await b.newPage(); pg.on('pageerror', e => console.log(e.message));
const d = await pg.evaluate(async (im, meta, a, cx) => {
  const I = {}; for (const n in im) { const i = new Image(); i.src = im[n]; await i.decode(); I[n] = i; }
  const cv = document.createElement('canvas'); cv.width = 1600; cv.height = 900; const c = cv.getContext('2d'), U = 78, X = x => 800 + x * U, Y = y => 450 - y * U;
  const put = (n, x, y, s = 1, fx = 1, rot = 0, al = 1) => { const i = I[n]; if (!i) return; const [p, px, py] = meta[n]; const k = U / p * s; c.save(); c.globalAlpha = al; c.translate(X(x), Y(y)); c.rotate(rot); c.scale(k * fx, k); c.drawImage(i, -px * i.width, -(1 - py) * i.height); c.restore(); };
  const strip = (n, x0, x1, y, s = 1, off = 0) => { const i = I[n]; if (!i) return; const [p, , py] = meta[n]; const w = i.width / p * s; c.save(); c.beginPath(); c.rect(X(x0), 0, (x1 - x0) * U, 900); c.clip(); for (let x = -40 - off; x < 40; x += w) c.drawImage(i, X(x), Y(y) - (1 - py) * i.height * U / p * s, w * U + .6, i.height * U / p * s); c.restore(); };
  const S = n => a + '/' + n;
  put(S('sky'), 0, 0, 1.5); put(S('moon'), 4.3, 1.7, .86); strip(S('far'), -20, 20, -4, .92, 3 + cx * .1); strip(S('mid'), -20, 20, -5, .88, 11 + cx * .4); strip(S('near'), -20, 20, -5.4, .92, 6 + cx * .8);
  const G = -2.9, solid = (x0, x1, y0, y1) => { c.save(); c.beginPath(); c.rect(X(x0), Y(y0), (x1 - x0) * U, (y0 - y1) * U); c.fillStyle = c.createPattern(I[S('fill')], 'repeat'); c.fill(); c.restore(); };
  const wall = (x, y0, y1, s) => { const i = I[S('side')]; c.save(); c.beginPath(); c.rect(X(s > 0 ? x - 3 : x - 1), Y(y0), 4 * U, (y0 - y1) * U); c.clip(); c.translate(X(x), Y(y0)); c.rotate(s * Math.PI / 2); const k = U / 128; c.scale(s < 0 ? -k : k, k); c.scale(s < 0 ? 1 : 1, 1); const L = (y0 - y1) * 128; for (let q = 0; q < L; q += 2048) c.drawImage(i, s < 0 ? q : q, -44); c.restore(); };
  // ceiling, left wall, ground, floating block
  put(S('hang1'), 1.2, 5.1, .9); put(S('hang2'), -4.6, 5.0, .8);
  put(S('prop1'), -5.2, G, 1); put(S('prop2'), -.9, G, 1); put(S('prop3'), 3.1, G, 1); put(S('prop4'), 5.9, G, 1);
  solid(-11, 5.2 + 6, 7, 5.2); strip(S('under'), -11, 11, 5.2);
  solid(-11, -9, 7, -6); wall(-9, 7, G, 1);
  solid(-11, 7.4, G, -7); wall(7.4, G, -7, 1); strip(S('top'), -9.4, 7.4, G); put(S('corner'), 7.4, G, 1, -1);
  solid(-3.3, .7, .35, -.65); strip(S('under'), -3.3, .7, -.65); wall(-3.3, .35, -.65, -1); wall(.7, .35, -.65, 1); strip(S('top'), -3, .4, .35); put(S('corner'), -3.3, .35, 1, 1); put(S('corner'), .7, .35, 1, -1);
  let q = 7; const r = () => (q = q * 16807 % 2147483647) / 2147483647; for (let x = -8; x < 7; x += .7 + r() * 1.9) put(S('tuft' + (r() < .16 ? 3 : r() < .5 ? 1 : 2)), x, G - .02, .42 + r() * .4, r() < .5 ? -1 : 1); put(S('tuft1'), -2.2, .33, .6); put(S('tuft2'), -.2, .33, .7);
  put(S('lamp'), -3.9, 3.6, 1); put(S('lamp'), 4.6, 3.9, .9);
  const bead = (x, y) => { put('bead/wound', x, y, 1, 1, .4); put('bead/shade', x, y); for (const s of [-1, 1]) { put('bead/eye', x + .12 + s * .13, y + .05, .8); put('bead/pupil', x + .16 + s * .13, y + .04, .8); } }; bead(1.6, G + .42); bead(-1.2, .77);
  put('lintmite/body', -6.9, G + .55, .9); put('lintmite/face', -6.95, G + .6, .9);
  put('tile/plankend', 2.6, 1.6); strip('tile/plank', 2.9, 5.2, 1.6); put('tile/plankend', 5.5, 1.6, 1, -1);
  return cv.toDataURL('image/png').split(',')[1];
}, im, meta, a, +cx); fs.writeFileSync(out, Buffer.from(d, 'base64')); await b.close();
