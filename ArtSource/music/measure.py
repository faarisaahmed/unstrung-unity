"""python -I measure.py <tune> ... (after a render with STEMS=1) -> for every section: loudness; how far the tune stands above everybody else in the bands where it lives (dB, middle and worst fifth of the time);
how many of its written notes can be found as peaks in the finished mix; and how hard the piece begins. Whatever is negative twice needs another look."""
import math, os, sys; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, 'orch')); sys.path.insert(0, HERE)
import numpy as np, soundfile as sf, dsp, orchestrate as O; from scipy import signal
def bands(x, sr, hop):
    f, t, Z = signal.stft(x, sr, nperseg=4096, noverlap=4096 - hop, boundary='zeros'); P = np.abs(Z) ** 2; e = np.geomspace(90, 7000, 34); return np.array([P[(f >= a) & (f < max(b, a + 8))].sum(0) for a, b in zip(e, e[1:])]) + 1e-13
for id in sys.argv[1:]:
    Z = np.load(os.path.join(HERE, 'out/stems', id + '.npz')); sr = 24000; sc = O.Score(id); T = sc.T; full, s2 = sf.read(os.path.join(HERE, 'out/ogg', id + '.ogg'), dtype='float32', always_2d=True); m = full.mean(1); lens = dict(intro=sc.I0 // 2, body=sc.Ls // 2); lead, rest = [], []
    for seg in ('intro', 'body'):
        g = lambda want: sum((Z[k][:lens[seg]].astype(np.float32) for k in Z.files if k.endswith('_' + seg) and (k.split('_')[0] in ('lead',)) == want), np.zeros(lens[seg], np.float32)); lead.append(g(True)); rest.append(g(False))
    lead, rest = np.concatenate(lead), np.concatenate(rest); hop = 2048; A, B = bands(lead, sr, hop), bands(rest, sr, hop); on = A.sum(0) > np.percentile(A.sum(0), 95) * 10 ** -2.6; top = np.argsort(-A, 0)[:4]; snr = 10 * np.log10(np.take_along_axis(A, top, 0).sum(0) / np.take_along_axis(B, top, 0).sum(0))
    f, tt, X = signal.stft(m, s2, nperseg=8192, noverlap=8192 - 1024); X = np.abs(X); notes = [(({'intro': 0, 'body': sc.I0 / O.SR})[j[1]] + n['t'], n['e'] - n['t'], n['p']) for (r, dk), J in sc.jobs.items() if r in ('lead',) for j in J if j[0] == 'line' for n in j[2]] + [(({'intro': 0, 'body': sc.I0 / O.SR})[j[1]] + j[2], j[5] or .2, j[3]) for (r, dk), J in sc.jobs.items() if r == 'lead' for j in J if j[0] == 'hit']
    def seen(t, d, p):
        i = int((t + min(.09, d * .5)) * s2 / 1024); best = []
        for h in (1, 2, 3, 4):
            fc = 440 * 2 ** ((p - 69) / 12) * h; k = int(round(fc * 8192 / s2)); w = max(1, int(k * .015)); a = X[max(0, k - w):k + w + 1, i:i + 3].max(); nb = np.median(X[max(1, int(k * .84)):int(k * 1.19) + 2, i:i + 3]); best.append(20 * math.log10((a + 1e-9) / (nb + 1e-9)))
        return sorted(best)[-2] > 9
    a0 = 20 * math.log10(np.sqrt((full[:int(.4 * s2)] ** 2).mean()) + 1e-9); allr = 20 * math.log10(np.sqrt((full ** 2).mean())); pk = np.abs(m[:int(.25 * s2)]).max(); print(f'== {id}: first .4 s {a0 - allr:+.1f} dB against the whole, peak {20 * math.log10(pk):.1f} dBFS within .25 s, first sample {abs(m[0]):.4f}'); t = 0; row = []; X2 = full
    for name in T['seq']:
        p = T['pats'][name]; d = p['len'] * 15 / T['bpm'] / p.get('pace', 1); i, j = int(t * sr / hop), int((t + d) * sr / hop); o = on[i:j]; s = snr[i:j][o]; N = [n for n in notes if t - .05 <= n[0] < t + d - .05]; ok = np.mean([seen(*n) for n in N]) if N else float('nan'); y = full[int(t * s2):int((t + d) * s2)]; L = dsp.lufs(y if len(y) > 2 * s2 else np.tile(y, (4, 1)))
        row.append(f"{name:6s}{L:6.1f} LUFS  tune over the rest {np.median(s) if len(s) else float('nan'):+5.1f} / {np.percentile(s, 20) if len(s) else float('nan'):+5.1f} dB  playing {o.mean() * 100:3.0f}%  notes found {ok * 100:3.0f}% of {len(N)}"); t += d
    print('  ' + '\n  '.join(row), flush=True)
