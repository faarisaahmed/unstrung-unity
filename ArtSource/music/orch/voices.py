"""Solo singers for bosses who sing. Cuts single held vowels out of VocalSet (CC BY 4.0: 20 singers, scales and long notes), takes the wobble out of each one's
pitch, and makes it long enough to hold.   python -I orch/voices.py -> cache/voices/<singer>/<vowel>_<midi>_<loudness>_<n>.wav"""
import glob, os, re, sys
import numpy as np, soundfile as sf
from scipy import signal
from concurrent.futures import ProcessPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import pitch as P, instruments as I
SRC = os.path.join(I.LIB, '_built', 'VocalSet', 'slices'); OUT = os.path.join(HERE, '..', 'cache', 'voices'); LEN = 5.
WHO = dict(female5='aou', female8='aou', female2='aou', female7='aou', male6='aou', male3='aou'); LOUD = dict(pp='pp', slow_piano='p', straight='mp', slow_forte='mf', forte='f')
def f0(x, sr, near):
    y = signal.resample_poly(x, 1, 2) if sr > 30000 else x; r = sr / len(x) * len(y); h = int(r * .005); f, ap = P.yin(y, r, fmin=near * .8, fmax=near * 1.25, frame=2048, hop=h, thresh=.15); f = np.where(np.isfinite(f) & (f > 0), f, near); return signal.medfilt(f, 5)
def make(p):
    m = re.match(r'(f?e?male\d+)_(scale|long)_(.+)_([aeiou])_(\d+)_(\d+)\.wav', os.path.basename(p)); who, _, how, v, k, i = m.groups(); k = int(k)
    if how not in LOUD: return None
    x, sr = sf.read(p); x = x if x.ndim == 1 else x.mean(1); near = 440 * 2 ** ((k - 69) / 12)
    if len(x) < .42 * sr: return None
    # a straight pitch: read the tape faster or slower wherever the voice wandered
    for turn in range(3):
        f = f0(x, sr, near); med = float(np.median(f)); t = (np.arange(len(f)) * .005 + .0213) * sr; f = np.where(np.abs(np.log2(f / med)) < .27, f, med); F = np.interp(np.arange(len(x)), t, signal.savgol_filter(f, min(len(f) // 2 * 2 - 1, 5), 1)); dev = 1200 * np.log2(F / med)
        if turn == 0 and np.percentile(np.abs(dev), 85) > 80: return None
        pos = np.cumsum(med / F) if False else np.cumsum(F / med); pos -= pos[0]; n = int(pos[-1]); src = np.interp(np.arange(n), pos, np.arange(len(x))); j = np.clip(src.astype(int), 1, len(x) - 3); u = src - j; a, b, c, d = x[j - 1], x[j], x[j + 1], x[j + 2]; x = (((d - a) * .5 + 1.5 * (b - c)) * u + (a - 2.5 * b + 2 * c - .5 * d)) * u * u + .5 * (c - a) * u + b
    # begin where the voice has arrived on its note
    f = f0(x, sr, near); dv = np.abs(1200 * np.log2(f / med)); ok = np.convolve(dv < 30, np.ones(8), 'valid') >= 8
    if not ok.any(): return None
    x = x[int((np.argmax(ok) * .005 + .012) * sr):]; z = int(.03 * sr); x[:z] *= np.sin(np.linspace(0, np.pi / 2, z)) ** 2
    if len(x) < .4 * sr or np.percentile(np.abs(1200 * np.log2(f0(x, sr, near) / med)), 90) > 28: return None
    e = np.sqrt(signal.fftconvolve(x ** 2, np.hanning(int(.12 * sr)) / np.hanning(int(.12 * sr)).sum(), 'same') + 1e-12); lvl = np.median(e); lo = int(np.argmax(e > lvl * .7)) + int(.05 * sr); hi = len(x) - int(np.argmax(e[::-1] > lvl * .75)) - int(.05 * sr)
    if hi - lo < .24 * sr: return None
    x = x * (lvl / np.maximum(e, lvl * .5)) ** .85; T = sr / med; X = int(min(.11 * sr, (hi - lo) * .33)); out = x[:hi].copy(); r = np.random.default_rng(k + int(i)); w = np.sin(np.linspace(0, np.pi / 2, X)) ** 2
    while len(out) < LEN * sr:      # goes round inside the steady part, each time joined where the waves agree
        tail = out[-X:]; room = hi - lo - X - int(.12 * sr); s0 = lo + int(r.uniform(0, max(1, room * .5))); best = max(range(s0, s0 + int(T) + 1), key=lambda s: float(tail @ x[s:s + X]))
        out = np.concatenate([out[:-X], tail * (1 - w) + x[best:best + X] * w, x[best + X:hi]])
    out = out[:int(LEN * sr)]; z = int(.15 * sr); out[-z:] *= np.linspace(1, 0, z); out *= .3 / (np.abs(out).max() + 1e-9); q = os.path.join(OUT, who); os.makedirs(q, exist_ok=True); key = 69 + 12 * np.log2(med / 440); sf.write(os.path.join(q, f'{v}_{key:.2f}_{LOUD[how]}_{i}.wav'), out, sr); return who, v, round(key)
if __name__ == '__main__':
    F = [p for p in sorted(glob.glob(os.path.join(SRC, '*.wav'))) if (m := re.match(r'(f?e?male\d+)_.*_([aeiou])_\d+_\d+\.wav', os.path.basename(p))) and m[2] in WHO.get(m[1], '')]
    with ProcessPoolExecutor(5) as ex: R = [x for x in ex.map(make, F, chunksize=8) if x]
    for w in WHO:
        for v in WHO[w]: k = sorted(x[2] for x in R if x[:2] == (w, v)); print(w, v, len(k), sorted(set(k)))
