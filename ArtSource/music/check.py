"""python -I check.py [game] -> for every tune: length and loop as before, loop seam in the finished file, loudness, peak, and whether bar for bar the same notes sound (chroma, old against new). 'game' checks the files in the game instead of out/."""
import os, sys, math, numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, 'orch')); import dsp; from scipy import signal
G = os.path.join(HERE, '../../Assets/Unstrung/Resources/Audio'); game = 'game' in sys.argv; ids = [a for a in sys.argv[1:] if a != 'game']
rd = lambda p: {l.split()[0]: tuple(float(q) for q in l.split()[1:]) for l in open(p).read().split('\n') if l.strip()}
old = rd(os.path.join(HERE, 'cache/old/loops.txt')); new = rd(os.path.join(G, 'loops.txt')) if game else {k: rd(os.path.join(HERE, 'out/loops', k))[k] for k in os.listdir(os.path.join(HERE, 'out/loops'))}
def chroma(m, sr, hop):
    f, t, Z = signal.stft(m, sr, nperseg=8192, noverlap=8192 - hop); k = (f > 65) & (f < 2200); P = np.abs(Z[k]) ** .7; mid = 69 + 12 * np.log2(f[k] / 440); C = np.zeros((12, P.shape[1])); np.add.at(C, np.round(mid).astype(int) % 12, P); dev = mid - np.round(mid); return C / (np.linalg.norm(C, axis=0) + 1e-9), P, dev
for id in ids or sorted({**old, **new}):
    if id not in new: print(id, 'missing'); continue
    x, sr = sf.read(os.path.join(G, 'Music', id + '.ogg') if game else os.path.join(HERE, 'out/ogg', id + '.ogg'), dtype='float32', always_2d=True); a, L = new[id]; bad = []; had = id in old; y = sf.read(os.path.join(HERE, 'cache/old', id + '.ogg'), dtype='float32', always_2d=True)[0] if had else x
    if had and max(abs(p - q) for p, q in zip(new[id], old[id])) > 2e-6: bad.append(f'LOOP {new[id]} was {old[id]}')
    if abs(len(x) - len(y)) > 2: bad.append(f'LENGTH {len(x) / sr:.3f} was {len(y) / sr:.3f}')
    seam = 0
    if len(x) / sr > a + 2 * L: i = round((a + 2 * L) * sr); j = round((a + L) * sr); n = len(x) - i - 2000; seam = 10 * math.log10(((x[i:i + n] - x[j:j + n]) ** 2).mean() / (x[j:j + n] ** 2).mean() + 1e-12)
    if not had:     # written later (late.py): there is no older version; instead, is the file as long as its loop says?
        if abs(len(x) / sr - a - 2 * L - 1) > .01: bad.append(f'LENGTH {len(x) / sr:.3f} for loop {a:.3f} + 2 x {L:.3f} + 1')
        print(f'{id:22s} lufs {dsp.lufs(x):6.1f} peak {dsp.true_peak_db(x):5.1f} seam {seam:5.0f} dB  intro {a:.2f}s loop {L:.2f}s ' + ' '.join(bad), flush=True); continue
    n = min(len(x), len(y), int((a + L) * sr)); c1, _, _ = chroma(x[:n].mean(1), sr, 4096); c2, _, _ = chroma(y[:n].mean(1), sr, 4096); w = max(1, int(2 * sr / 4096)); s = lambda c: np.array([c[:, k:k + w].sum(1) for k in range(0, c.shape[1] - w, w)]); u, v = s(c1), s(c2); u -= u.mean(1, keepdims=True); v -= v.mean(1, keepdims=True); r = (u * v).sum(1) / (np.linalg.norm(u, axis=1) * np.linalg.norm(v, axis=1) + 1e-9)
    print(f'{id:15s} lufs {dsp.lufs(x):6.1f} (was {dsp.lufs(y):6.1f}) peak {dsp.true_peak_db(x):5.1f} seam {seam:5.0f} dB  harmony likeness median {np.median(r):.2f} worst tenth {np.percentile(r, 10):.2f} lowest {r.min():.2f} at {r.argmin() * w * 4096 / sr:.0f}s ' + ' '.join(bad), flush=True)
