// node mock.mjs area out.png [propA propB]  : stands in for the engine's camera (1600x900, 78px per unit)
import fs from 'node:fs'; const { default: puppeteer } = await import('/Users/faaris/WORKSPACE/games/metroidvania/node_modules/puppeteer-core/lib/esm/puppeteer/puppeteer-core.js');
const A = '/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Art/'; const [,, a, out, pa = 1, pb = 2] = process.argv;
const im = {}; for (const n of ['sky','moon','far','mid','near','top','side','under','corner','fill','tuft1','tuft2','tuft3','prop1','prop2','prop3','prop4','hang1','hang2','lamp']) { const f = A + a + '/' + n + '.png'; const g = a === 'fray' ? { prop1: 'spool', prop2: 'needle', prop3: 'thimble', prop4: 'button' }[n] : 0; const p = g ? A + 'fray/' + g + '.png' : f; if (fs.existsSync(p)) im[n] = 'data:image/png;base64,' + fs.readFileSync(p).toString('base64'); }
for (const n of ['wound','shade','eye','pupil']) im['bead/' + n] = 'data:image/png;base64,' + fs.readFileSync(A + 'bead/' + n + '.png').toString('base64');
const b = await puppeteer.launch({ executablePath: '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', headless: 'new' }); const pg = await b.newPage(); await pg.goto('about:blank'); pg.on('pageerror', e => console.log(e.message)); await pg.setViewport({ width: 1600, height: 900 });
const d = await pg.evaluate(async (im, pa, pb) => {
  const I = {}; for (const k in im) { const i = new Image(); i.src = im[k]; await i.decode(); I[k] = i; }
  const cv = document.createElement('canvas'); cv.width = 1600; cv.height = 900; const c = cv.getContext('2d'), U = 78, X = x => 800 + x * U, Y = y => 450 - y * U;
  const put = (n, x, y, ppu, px, py, k = 1, fx = 1) => { const i = I[n]; if (!i) return; const s = U / ppu * k; c.save(); c.translate(X(x), Y(y)); c.scale(s * fx, s); c.drawImage(i, -i.width * px, -i.height * (1 - py)); c.restore(); };
  put('sky', 0, 0, 100, .5, .5, 1.5); put('moon', 4.3, 1.7, 100, .5, .5, .86);
  for (const [n, y, s, x0] of [['far', -4, .92, -13], ['mid', -5, .88, -16], ['near', -5.4, .92, -12]]) { const w = I[n] ? I[n].width / 96 * s : 0; if (w) for (let k = 0; k < 3; k++) put(n, x0 + k * w, y, 96, 0, 0, s); }
  const G = -3.55; // ground line
  put('prop' + pa, -5.2, G, 128, .5, 0); put('prop' + pb, 3.4, G, 128, .5, 0);
  put('hang1', -2.6, 5.77, 128, .5, 1); put('hang2', 6.6, 5.77, 128, .5, 1); put('lamp', .6, 3.9, 128, .5, 1 - 24 / 330);
  c.fillStyle = c.createPattern(I.fill, 'repeat'); const rf = (x, y, w, h) => { c.fillRect(X(x), Y(y), w * U, h * U); };
  rf(-11, G, 22, 4); rf(7.4, -.9, 5, 6);  // floor and a raised block at the right
  // wall (outside points left)
  c.save(); c.beginPath(); c.rect(0, Y(-.9), 1600, (G + .02 - -.9) * -U); c.clip(); c.translate(X(7.4), Y(-.9)); c.rotate(-Math.PI / 2); const ss = U / 128; c.scale(ss, ss); c.drawImage(I.side, -900, -44); c.restore();
  const strip = (n, x0, x1, y, oy, u0) => { const i = I[n], s = U / 128; c.save(); c.beginPath(); c.rect(X(x0), 0, (x1 - x0) * U, 900); c.clip(); for (let k = -1; k < 3; k++) c.drawImage(i, X(x0) - u0 + k * i.width * s, Y(y) - oy * s, i.width * s, i.height * s); c.restore(); };
  strip('top', -11, 7.4, G, 130, 300); strip('top', 7.4, 12, -.9, 130, 700); put('corner', 7.4, -.9, 128, 96 / 420, 1 - 130 / 460);
  // floating slab at the left: ceiling + ledge
  rf(-11, 1.4, 4.4, 1.3); strip('under', -11, -6.6, .1, 170, 500); strip('top', -11, -6.6, 1.4, 130, 100); put('corner', -6.6, 1.4, 128, 96 / 420, 1 - 130 / 460, 1, -1);
  put('tuft1', -7.6, G - .02, 128, .5, 12 / 230, .7); put('tuft2', -1.6, G - .02, 128, .5, 12 / 230, .75); put('tuft3', 6, G - .02, 128, .5, 12 / 230, .7); put('tuft1', 9, -.92, 128, .5, 12 / 230, .7, -1);
  for (const x of [-.2, 1.5]) if (x < 1) { const R = 66 / 256 * 300 / U / 300 * 300 / 300; for (const n of ['wound', 'shade']) { const s = 66 / 256; c.drawImage(I['bead/' + n], X(x) - 160 * s, Y(G) - 33 - 160 * s, 320 * s, 320 * s); } for (const e of [-9, 11]) { const s = .24; c.drawImage(I['bead/eye'], X(x) + e + 6 - 56 * s, Y(G) - 38 - 70 * s, 112 * s, 140 * s); c.drawImage(I['bead/pupil'], X(x) + e + 8 - 40 * s, Y(G) - 37 - 50 * s, 80 * s, 100 * s); } }
  return cv.toDataURL('image/png').split(',')[1]; }, im, pa, pb);
fs.writeFileSync(out, Buffer.from(d, 'base64')); await b.close();
