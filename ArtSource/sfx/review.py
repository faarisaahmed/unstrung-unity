"""Sheets of old against new:  review.py outdir olddir name...   Writes sheet_N.png, each row a sound: the old one first, then every take."""
import sys, os, glob; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import numpy as np, matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt, lib as L, sheet as Sh
from multiprocessing import Pool
NEW = os.environ.get('SFX_OUT', L.HERE + '/../../Assets/Unstrung/Resources/Audio/Sfx')
def page(a):
    out, old, names = a; C = 10; fig, A = plt.subplots(-(-len(names) * 5 // C), C, figsize=(C * 2.0, -(-len(names) * 5 // C) * 1.5), squeeze=False); A = list(A.flat)
    for q in A: q.axis('off')
    for i, n in enumerate(names):
        o = f'{old}/{n}.ogg'; f = [o if os.path.exists(o) else None] + [p for p in [f'{NEW}/{n}.ogg'] + [f'{NEW}/{n}_{k}.ogg' for k in (2, 3, 4)] if os.path.exists(p)]
        for j, p in enumerate(f[:5]):
            if p: q = A[i * 5 + j]; q.axis('on'); x = L._read(p); Sh.draw(q, x[:int(L.SR * 4)], ('OLD ' if j == 0 else '') + n + (f' {j}' if j else ''))
    fig.tight_layout(pad=.35); fig.savefig(out, dpi=100); plt.close(fig)
if __name__ == '__main__':
    d, old, n = sys.argv[1], sys.argv[2], sys.argv[3:]; k = 12; os.makedirs(d, exist_ok=True)
    with Pool(4) as P: P.map(page, [(f'{d}/sheet_{i // k + 1}.png', old, n[i:i + k]) for i in range(0, len(n), k)])
