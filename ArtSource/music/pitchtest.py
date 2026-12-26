"""Does anything slide?  python -I pitchtest.py -> every soloist and section plays leaps and steps, joined and separate, and the pitch is followed every 5 ms. A slide is time spent between two notes: more than 45 cents away from
both the note before and the note after. Also reads each instrument's tuning."""
import os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, 'orch')); sys.path.insert(0, HERE)
import band as B, orchestrate as O, pitch as P; from players import Hall; from concurrent.futures import ProcessPoolExecutor
def one(nm):
    lo, hi = O.RANGE[nm]; c = min(max((lo + hi) // 2, lo + 6), hi - 9); K = [c, c + 2, c + 7, c + 3, c + 4, c - 4, c + 8, c, c + 1]; N = []; t = .2
    for J in ('slur', 'bow', 'new'):
        for i, k in enumerate(K): N.append(dict(t=t, e=t + .5, p=k, join=J if i else 'new', last=False, acc=0)); t += .5
        t += .4
    h = Hall({'body': int((t + 1) * 48000)}); pl = B.DESK[nm][0]('test', nm); pl.line(h, 'body', N, lambda x: np.full(np.shape(x), .6) if np.ndim(x) else .6)
    x = h.t['body'][Hall.PRE:].mean(1); hop = 240; f, ap = P.yin(x, 48000, fmin=440 * 2 ** ((c - 7 - 69) / 12), fmax=440 * 2 ** ((c + 12 - 69) / 12), frame=2048 if c > 52 else 4096, hop=hop, thresh=.2); w = (2048 if c > 52 else 4096) / 2 / 48000; m = 69 + 12 * np.log2(np.where(f > 0, f, np.nan) / 440); T = np.arange(len(m)) * .005 + w
    worst = 0; tot = []; off = []; how = {}
    for i, n in enumerate(N):
        a = (T > n['t'] + .15) & (T < n['e'] - .08) & (ap < .2); 
        if a.any(): off.append(np.nanmedian(m[a] - n['p']) * 100)
        if i and N[i - 1]['e'] == n['t']:
            z = (T > n['t'] - .13) & (T < n['t'] + .22) & (ap < .12); q = N[i - 1]['p']; d = np.minimum(abs(m - q), abs(m - n['p'])); lo_, hi_ = sorted((q, n['p'])); s = z & (d > .45) & (m > lo_) & (m < hi_); tot.append(s.sum() * 5); how.setdefault(n['join'], []).append(int(tot[-1]))
    return f"{nm:7s} in between two notes: worst {max(tot):3.0f} ms, mean {np.mean(tot):4.1f} ms   tuning {np.median(off):+4.0f} c, worst note {max(off, key=abs):+4.0f} c" + (f'   {how}' if max(tot) > 25 else '')
if __name__ == '__main__':
    A = sys.argv[1:] or 'vc va vn v1 v2 vas vcs fl ob cl bn rec recb hn hns tp tpm tb tu chf chm psalb tv tva glass vibb solof solof2 solof3 solom solom2'.split()
    with ProcessPoolExecutor(5) as ex:
        for l in ex.map(one, A): print(l, flush=True)
