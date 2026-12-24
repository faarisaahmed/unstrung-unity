"""Numbers for a finished folder, beside untouched recordings of the same kind of event.   check.py folder"""
import sys, os, glob, re; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, soundfile as sf, lib as L, recipes as R, roars
D = sys.argv[1]; bad = []; M = {}; tot = 0
for p in sorted(glob.glob(D + '/*.ogg')):
    n = os.path.basename(p)[:-4]; b = re.sub(r'_[2-4]$', '', n); x, sr = sf.read(p); tot += os.path.getsize(p); f = []
    if x.ndim != 1 or sr != 48000: f.append(f'format {x.shape} {sr}')
    if b not in R.S: f.append('no recipe'); eff = None
    else: eff = R.S[b][2]
    x = x if x.ndim == 1 else x.mean(1)
    m = L.measure(x); M.setdefault(b, []).append(m); loop = b.startswith('roll_')
    if m['peak'] > -.3: f.append(f"peak {m['peak']:.1f}")
    if abs(m['dc']) > .002: f.append(f"dc {m['dc']:.4f}")
    if m['lead'] > 3 and not loop: f.append(f"lead {m['lead']:.1f} ms")
    if eff is not None and abs(m['loud'] + 20 * np.log10(R.gain(b)) - eff) > 1.5: f.append(f"loudness off by {m['loud'] + 20 * np.log10(R.gain(b)) - eff:.1f}")
    pk = np.abs(x).max()
    if not loop and np.abs(x[-96:]).max() > .012 * pk: f.append('tail not silent')
    if not loop and np.abs(x[:4]).max() > .1 * pk: f.append('starts with a step')
    if loop:
        d = np.abs(np.diff(x)); j = abs(x[0] - x[-1]); s = lambda z: np.sqrt((z ** 2).mean()); f.append(f"seam step {j / np.percentile(d, 99):.2f} of p99, level {20 * np.log10(s(x[:4800]) / s(x[-4800:])):+.1f} dB") if j > np.percentile(d, 99.5) else None
    if f: bad.append((n, f))
print(len(sum(M.values(), [])), 'files', round(tot / 1e6, 2), 'MB'); [print('  ', n, '; '.join(f)) for n, f in bad]
row = lambda n, ms: print(f"{n:22}" + ''.join(f"{np.median([m[k] for m in ms]):9.{q}f}" for k, q in (('att', 1), ('d20', 2), ('cen', 0), ('crest', 1), ('low', 0), ('high', 0), ('flat', 3))))
print(f"{'':22}" + ''.join(f'{k:>9}' for k in ('attack', 'd20', 'centroid', 'crest', '%<200', '%>5k', 'noisiness')))
ref = {'punches': ['2460', '2461', '2464', '2465'], 'body falls': ['2452', '2453', '2454', '2455'], 'stick whooshes': ['1795', '1796', '1797', '1800'], 'glass clinks': ['1323', '1325', '1333'], 'wood knocks': ['1588', '1589', '1590']}
fam = {'hits': [n for n in M if n.startswith('hit') or n == 'bossHit'], 'slams': ['slam', 'pound'], 'swings': ['swing', 'throw', 'slash', 'thrust', 'dash'], 'glass': ['glassHit', 'hit_glass'], 'wood/ui': ['tick', 'blip', 'talk', 'confirm'], 'roars': [n for n in M if 'roar' in n.lower()]}
for k, v in ref.items(): row('REAL ' + k, [L.measure(R.near('b:' + i, 0, .12 if 'whoosh' in k else .003, .3)) for i in v])
for k, v in fam.items(): row('ours ' + k, sum((M[n] for n in v if n in M), []))
