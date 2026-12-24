// node render.mjs music <id> <gainTo> | sfx    -> wav files + json metadata
import puppeteer from '/Users/faaris/WORKSPACE/games/metroidvania/node_modules/puppeteer-core/lib/esm/puppeteer/puppeteer-core.js';
import fs from 'node:fs';
const [mode, id] = process.argv.slice(2);
const OUT = '/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/work/audio/';
const browser = await puppeteer.launch({ executablePath: '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', headless: 'new', protocolTimeout: 170000 });
const page = await browser.newPage();
page.on('pageerror', e => console.log('ERR', e.message));
await page.goto('http://localhost:8123/tools/blank.html', { timeout: 150000, waitUntil: 'domcontentloaded' });
await page.evaluate(() => {
  window.setup = async (secs, rate) => {
    const { AudioEngine } = await import('/src/audio/engine.js');
    const ctx = new OfflineAudioContext(2, Math.ceil(rate * secs), rate);
    const e = new AudioEngine();
    window.AudioContext = function () { return ctx; };
    e.init();
    e.master.gain.value = 0.8; e.musicBus.gain.value = 0.8; e.sfxBus.gain.value = 0.9;
    return { ctx, e };
  };
  window.wav = (buf, n) => {
    const L = buf.getChannelData(0), R = buf.getChannelData(1); n = Math.min(n, L.length);
    const dv = new DataView(new ArrayBuffer(44 + n * 4)); const s = (o, t) => [...t].forEach((c, i) => dv.setUint8(o + i, c.charCodeAt(0)));
    s(0, 'RIFF'); dv.setUint32(4, 36 + n * 4, true); s(8, 'WAVEfmt '); dv.setUint32(16, 16, true); dv.setUint16(20, 1, true); dv.setUint16(22, 2, true);
    dv.setUint32(24, buf.sampleRate, true); dv.setUint32(28, buf.sampleRate * 4, true); dv.setUint16(32, 4, true); dv.setUint16(34, 16, true); s(36, 'data'); dv.setUint32(40, n * 4, true);
    let peak = 0;
    for (let i = 0; i < n; i++) { const a = L[i], b = R[i]; peak = Math.max(peak, Math.abs(a), Math.abs(b)); dv.setInt16(44 + i * 4, Math.max(-1, Math.min(1, a)) * 32767, true); dv.setInt16(46 + i * 4, Math.max(-1, Math.min(1, b)) * 32767, true); }
    const u = new Uint8Array(dv.buffer); let out = ''; for (let i = 0; i < u.length; i += 32768) out += String.fromCharCode.apply(null, u.subarray(i, i + 32768));
    return { b64: btoa(out), peak };
  };
});
if (mode === 'music') {
  const info = await page.evaluate(async (id) => { const { compile } = await import('/src/audio/music.js'); const { TRACKS } = await import('/src/audio/tracks/index.js'); const song = TRACKS[id], pats = compile(song), spb = 60 / song.bpm / 4; const lens = {}; for (const k of new Set(song.seq)) lens[k] = pats[k].length * spb; return { seq: song.seq, loop: song.loop ?? 0, lens }; }, id);
  const todo = Object.keys(info.lens), work = async (pg) => { while (todo.length) { const name = todo.shift(), t = Date.now();
    const r = await pg.evaluate(async (id, name) => {
      const { compile } = await import('/src/audio/music.js'); const { TRACKS } = await import('/src/audio/tracks/index.js');
      const song = TRACKS[id], pat = compile(song)[name], spb = 60 / song.bpm / 4, STEPS = 32, rate = 44100, tail = 5, N = Math.ceil((pat.length * spb + tail) * rate); const L = new Float32Array(N), R = new Float32Array(N);
      for (let s0 = 0; s0 < pat.length; s0 += STEPS) {   // short slices: the graph stays small, tails are summed
        const { ctx, e } = await setup(STEPS * spb + tail, rate); const g = ctx.createGain(); g.gain.value = song.vol ?? 0.8; g.connect(e.musicBus);
        for (let step = s0; step < Math.min(pat.length, s0 + STEPS); step++) for (const [inst, tr] of Object.entries(pat.tracks)) { const def = song.inst[inst], local = step % tr.length, t = (step - s0) * spb + 0.005;
          for (const ev of tr.events) { if (ev.step !== local) continue; if (def.type === 'drums') for (const d of ev.notes) e.drum(d, t, ev.vel, g, def); else for (const m of ev.notes) e.note(def.type, m, t, ev.len * spb * (def.legato ?? 0.95), ev.vel, g, def); } }
        const b = await ctx.startRendering(), l = b.getChannelData(0), q = b.getChannelData(1), o = Math.round(s0 * spb * rate); for (let i = 0; i < l.length && o + i < N; i++) { L[o + i] += l[i]; R[o + i] += q[i]; }
      }
      const u = new Uint8Array(new Float32Array([...[L], ...[R]].flatMap(a => 0)).buffer); const all = new Float32Array(N * 2); for (let i = 0; i < N; i++) { all[i * 2] = L[i]; all[i * 2 + 1] = R[i]; } const by = new Uint8Array(all.buffer); let out = ''; for (let i = 0; i < by.length; i += 32768) out += String.fromCharCode.apply(null, by.subarray(i, i + 32768)); return btoa(out);
    }, id, name);
    fs.writeFileSync(OUT + id + '.' + name + '.f32', Buffer.from(r, 'base64')); console.log(id, name, info.lens[name].toFixed(1) + 's in', ((Date.now() - t) / 1000).toFixed(1)); } };
  await work(page); fs.writeFileSync(OUT + id + '.json', JSON.stringify(info));
} else {
  const names = fs.readFileSync('/Users/faaris/WORKSPACE/games/metroidvania/src/audio/sfx.js', 'utf8').match(/case '[a-zA-Z]+'/g).map(s => s.slice(6, -1));
  const rs = await page.evaluate(async (names) => { const { SFX } = await import('/src/audio/sfx.js'); const out = [];
    for (const n of names) { const { ctx, e } = await setup(3.2, 44100); const fx = new SFX(e); fx.play(n, 1); const buf = await ctx.startRendering();
      const L = buf.getChannelData(0), R = buf.getChannelData(1); let pk = 1e-6; for (let i = 0; i < L.length; i++) pk = Math.max(pk, Math.abs(L[i]), Math.abs(R[i])); const kk = 0.7 / pk; for (let i = 0; i < L.length; i++) { L[i] *= kk; R[i] *= kk; } let end = L.length - 1; while (end > 2000 && Math.abs(L[end]) < 0.006 && Math.abs(R[end]) < 0.006) end--;
      const N = Math.min(L.length, end + 400); for (let i = 0; i < 400; i++) { L[N - 1 - i] *= i / 400; R[N - 1 - i] *= i / 400; }
      out.push({ n, secs: +(N / 44100).toFixed(2), ...wav(buf, N) }); } return out; }, names);
  fs.mkdirSync(OUT + 'sfx', { recursive: true });
  for (const r of rs) fs.writeFileSync(OUT + 'sfx/' + r.n + '.wav', Buffer.from(r.b64, 'base64'));
  console.log(rs.length, 'sfx', rs.filter(r => r.peak < 0.02 || r.peak > 0.99).map(r => r.n + ':' + r.peak.toFixed(2)).join(' '));
}
await browser.close();
