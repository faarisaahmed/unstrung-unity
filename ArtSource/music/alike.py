"""Which of the bosses' themes sound alike?  python -I alike.py [tune ...] -> compares the finished files: colour (32 bands, average and movement), how busy, how loud from moment to moment, which notes. 1 = the same piece, 0 = as far apart as two of them usually are."""
import os, sys, numpy as np, soundfile as sf; from scipy import signal; from concurrent.futures import ProcessPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); D = os.path.join(HERE, 'out/ogg')
def f(a):
    d, id = a; x, sr = sf.read(os.path.join(d, id + '.ogg'), always_2d=True); lp = [float(v) for v in open(os.path.join(HERE, 'out/loops', id)).read().split()[1:]] if d == D else [0, len(x) / sr]; x = x[int(lp[0] * sr):int((lp[0] + lp[1]) * sr)].mean(1); fr, t, Z = signal.stft(x, sr, nperseg=4096, noverlap=2048); P = np.abs(Z) ** 2; e = np.geomspace(50, 14000, 33)
    B = np.array([P[(fr >= a) & (fr < b)].sum(0) + 1e-12 for a, b in zip(e, e[1:])]); L = 10 * np.log10(B); L -= 10 * np.log10(B.sum(0)); fl = np.maximum(0, np.diff(10 * np.log10(B + 1e-9), axis=1)).mean(0); g = 10 * np.log10(B.sum(0)); k = (fr > 100) & (fr < 2000); c = np.zeros(12); np.add.at(c, np.round(69 + 12 * np.log2(fr[k] / 440)).astype(int) % 12, P[k].sum(1) ** .5); c /= np.linalg.norm(c)
    ac = np.correlate(fl - fl.mean(), fl - fl.mean(), 'full')[len(fl) - 1:][:120]; ac /= ac[0]; return id, np.r_[L.mean(1) / 5, L.std(1) / 5, fl.mean() * 2, fl.std() * 2, np.percentile(g, [10, 50, 90]) / 8, c * 3, ac[5:] * 1.2]
if __name__ == '__main__':
    d = os.path.join(HERE, sys.argv[2]) if sys.argv[1:2] == ['--dir'] else D; ids = (sys.argv[3:] if sys.argv[1:2] == ['--dir'] else sys.argv[1:]) or sorted(k[:-4] for k in os.listdir(d) if k.startswith('boss') and k.endswith('.ogg'))
    with ProcessPoolExecutor(5) as ex: F = dict(ex.map(f, [(d, i) for i in ids]))
    X = np.array([F[i] for i in ids]); A = np.linalg.norm(X[:, None] - X[None], axis=2); np.fill_diagonal(A, np.nan); print('median distance', round(float(np.nanmedian(A)), 2), ' smallest', round(float(np.nanmin(A)), 2))
    done = set()
    for i, j in sorted(((i, j) for i in range(len(ids)) for j in range(i)), key=lambda p: A[p])[:14]: print(f'{A[i, j]:.2f}  {ids[i]} / {ids[j]}')
