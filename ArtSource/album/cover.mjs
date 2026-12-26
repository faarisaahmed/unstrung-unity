// node cover.mjs out.png      the album's cover, 2160 x 2160, painted with the game's own brushes (words are added by album.py)
import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
const here = path.join(path.dirname(fileURLToPath(import.meta.url)), '..'); const { default: puppeteer } = await import(process.env.PUPPETEER || '/Users/faaris/WORKSPACE/games/metroidvania/node_modules/puppeteer-core/lib/esm/puppeteer/puppeteer-core.js');
const b = await puppeteer.launch({ executablePath: '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', headless: 'new', protocolTimeout: 170000 }); const pg = await b.newPage(); pg.on('pageerror', e => console.log('ERR', e.message)); await pg.goto('about:blank');
for (const f of ['brush.js', ...fs.readdirSync(here).filter(f => f.startsWith('art-')).sort()]) await pg.addScriptTag({ content: fs.readFileSync(path.join(here, f), 'utf8') });
const s = await pg.evaluate(async () => {
  const T = window.STORY, { K } = T, { RED, ell } = K, N = 2160, cv = new OffscreenCanvas(N, N), c = cv.getContext('2d', { willReadFrequently: true }); c.lineJoin = c.lineCap = 'round';
  // the sky, brushed round the Moon
  const mx = 1080, my = 752, q = [[0, 0], [N, 0], [N, N], [0, N]];
  paint(c, q, { cols: ['#0c0a2a', '#201a56', '#43348a', '#7f5fae', '#cf96b8', '#ffd9b4'], size: 210, seed: 4, layers: 4, tone: (x, y) => 1.04 - Math.pow(Math.hypot((x - mx) / 1500, (y - my) / 1500), .8) + (n2(x / 380 + 3, y / 150 + 4) - .5) * .3, flow: (x, y) => Math.atan2(y - my, x - mx) + 1.57 + (n2(x / 420, y / 420) - .5) * .8, bend: .5 });
  const r = Rng(11); for (let i = 0; i < 95; i++) { const x = r.r(30, N - 30), y = r.r(30, 1350); if (Math.hypot(x - mx, y - my) < 640) continue; const big = r() < .2; T.star(c, x, y, big ? r.r(22, 36) : r.r(6, 14), '#eef2ff', r.r(.35, 1)); }
  for (let i = 0; i < 9; i++) T.beam(c, mx, my, .25 + i * .33, 1900, 80, 230, '#ffe6c8', .09);
  T.halo(c, mx, my, 100, .7);
  const wool = ['#2c2266', '#5d4a98', '#a07cb8', '#e0b4c4', '#ffe6d0']; T.cloud(c, 210, 1270, 980, 190, wool, 4, .85); T.cloud(c, 1960, 1240, 980, 190, wool, 9, .85);
  { const px = 86, w = px * 14, h = px * 18, im = new OffscreenCanvas(w, h), d = im.getContext('2d', { willReadFrequently: true }); d.lineJoin = d.lineCap = 'round'; T.rigIn(d, 'boss/selene', w / 2, h / 2 + px * 3.75, px, { skip: T.WHOLE }); T.relit(c, im, mx - w / 2, my - h / 2, { shine: .7 }); }
  // the hill and the last bead: in a room 1080 wide, drawn twice as large
  c.save(); c.scale(2, 2); const top = x => 850 - 118 * Math.exp(-Math.pow((x - 540) / 300, 2)) + Math.sin(x / 150) * 9;
  T.hill(c, top, ['#120c38', '#241a5c', '#453486', '#8162b4', '#dcaace'], 5, { deep: 330, lit: '#ffe2bc', la: .95, st: '#b99ad4', where: x => 1 - Math.abs((x % 1920) - 540) / 620, tone: (x, y) => .14 + .78 * clamp(1 - Math.hypot((x - 540) / 520, (y - top(540)) / 210)) });
  const X = 540, R = 76, Y = top(X) - R * .88, tr = []; for (let x = -30; x <= X - 44; x += 22) tr.push([x, top(x) - 3 + Math.sin(x / 40) * 6]); tr.push([X - 46, Y + 40]);
  ink(c, spline(tr).map(([x, y]) => [x + 3, y + 9]), 18, { col: '#120c38', a: .5, t0: 0, t1: 0 }); cord(c, spline(tr), 19, RED, { seed: 3 }); fill(c, ell(X + 6, top(X) + 8, 90, 12), '#120c38', .55); T.glow(c, X, Y, 300, '#ffc08a', .5); T.hero(c, X, Y, R, -.16);
  const f = x => 1050 - 26 * Math.sin(x / 210 + 1.1); for (const [x, L, a, h] of [[86, 300, .13, 22], [1010, 350, -.12, 25], [930, 190, .16, 16]]) T.pin(c, x, f(x) + 20, L, a, h, ['#0a0626', '#1a1048', '#342372', '#6246a8', '#cda8e2'], 10);
  const g = c.createLinearGradient(0, 800, 0, 1080); g.addColorStop(0, 'rgba(8,5,24,0)'); g.addColorStop(.55, 'rgba(8,5,24,.72)'); g.addColorStop(1, 'rgba(8,5,24,.93)'); c.fillStyle = g; c.fillRect(0, 800, 1080, 280);
  T.grass(c, f, 90, 8, '#070418', 26, 84, 0, 1080, '#e88aa0'); c.restore();
  T.dust(c, 60, 5, '#ffe9c8', 0, 900, N, 1900, .5);
  const l = draw('ui/logo'), w = 1500, h = w * l.height / l.width; c.drawImage(l, (N - w) / 2, 1560, w, h);
  const u = new Uint8Array(await (await cv.convertToBlob({ type: 'image/png' })).arrayBuffer()); let o = ''; for (let i = 0; i < u.length; i += 32768) o += String.fromCharCode(...u.subarray(i, i + 32768)); return btoa(o);
});
fs.writeFileSync(process.argv[2], Buffer.from(s, 'base64')); await b.close();
