"""Builds every sound effect of the game from recordings.   build.py [name ...]   (names may be globs; -j n processes)
Reads ArtSource/sfx/cache (see CREDITS.md for where each file comes from) and writes Assets/Unstrung/Resources/Audio/Sfx/*.ogg: name.ogg, name_2.ogg ..."""
import sys, os, fnmatch, json; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import warnings; warnings.filterwarnings('ignore')
import numpy as np, lib as L, recipes as R
try: import roars
except ImportError: pass
from multiprocessing import Pool
OUT = os.environ.get('SFX_OUT', L.HERE + '/../../Assets/Unstrung/Resources/Audio/Sfx')
def fname(n, v): return f'{OUT}/{n}.ogg' if v == 0 else f'{OUT}/{n}_{v + 1}.ogg'
def one(n):
    f, k, eff, kw = R.S[n]; L.USED.clear(); r = []; kw = dict(kw); loop = kw.pop('loop', False)
    for v in range(k):
        try:
            x = L.quiet_seam(f(v)) if loop else f(v); lu = eff - 20 * np.log10(R.gain(n))
            x = (L.limit(x * 10 ** ((lu - L.loud(x)) / 20)) if loop else L.finish(x, lu, **{**dict(tail=.12 if len(x) > L.SR else .05), **kw})); L.save(fname(n, v), x); m = L.measure(x); r.append((n if v == 0 else f'{n}_{v + 1}', round(eff - (lu - m['loud']), 1), {a: round(float(b), 3) for a, b in m.items()}))
        except Exception as e: import traceback; traceback.print_exc(); print('FAILED', n, v, e)
    return n, r, sorted(L.USED)
if __name__ == '__main__':
    a = sys.argv[1:]; j = 4
    if '-j' in a: i = a.index('-j'); j = int(a[i + 1]); del a[i:i + 2]
    names = [n for n in R.S if not a or any(fnmatch.fnmatch(n, p) for p in a)]; os.makedirs(OUT, exist_ok=True); os.makedirs(L.CACHE, exist_ok=True); reg = L.CACHE + '/built.json'; db = json.load(open(reg)) if os.path.exists(reg) else {}
    with Pool(j) as P:
        for n, r, u in P.imap_unordered(one, names):
            db[n] = dict(takes=r, sources=u)
            for t, e, m in r: print(f"{t:18} eff{e:6.1f} dur{m['dur']:5.2f} att{m['att']:6.1f}ms lead{m['lead']:4.1f} d20 {m['d20']:.2f} cen{m['cen']:6.0f} low{m['low']:3.0f}% hi{m['high']:3.0f}% crest{m['crest']:5.1f} pk{m['peak']:6.1f} flat{m['flat']:.2f}")
    json.dump(db, open(reg, 'w'), indent=0)
