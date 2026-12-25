"""python -I look.py <tune> ... -> out/score_<tune>.png (who plays which note when, as really handed out) and, for the ear that is not there: notes thrown into another octave than their neighbours,
strong beats where the tune rubs a semitone against the harmony, how often the hook comes back, how much the players have to do in each section."""
import math, os, re, sys; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, 'orch')); sys.path.insert(0, HERE)
import numpy as np, matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt; import orchestrate as O
COL = dict(lead='#ffd23f', counter='#ff8c42', arp='#5bc0eb', bells='#9bf6ff', ost='#7a8f3c', pad='#4a5a8a', choir='#c77dff', organ='#8d99ae', bass='#8b5e3c', bassline='#a0522d', stab='#ff4d6d'); N = 'C C# D Eb E F F# G Ab A Bb B'.split(); nm = lambda p: N[round(p) % 12] + str(round(p) // 12 - 1)
for id in sys.argv[1:]:
    sc = O.Score(id); T = sc.T; off = dict(intro=0, body=sc.I0 / O.SR); V = []; print('=====', id)
    for (role, dk), J in sc.jobs.items():
        for j in J:
            if j[0] == 'line': V += [(role, dk, off[j[1]] + n['t'], off[j[1]] + n['e'], n['p']) for n in j[2]]
            elif j[0] == 'hit' and role != 'drums': V.append((role, dk, off[j[1]] + j[2], off[j[1]] + j[2] + (j[5] or .25), j[3]))
    # written against played: one shift for the whole phrase, or did a note jump?
    t0 = 0; rows = []
    for si, name in enumerate(T['seq']):
        p = T['pats'][name]; st = 15 / T['bpm'] / p.get('pace', 1); rows.append((name, t0, t0 + p['len'] * st)); a = t0; t0 += p['len'] * st; L = p['len']; harm = [set() for _ in range(L)]; low = [None] * L
        for k, ev in p['tr'].items():
            role, how = sc.A['parts'][k]; how = how.get(name, how.get('*', '')) if isinstance(how, dict) else how
            if role in ('pad', 'choir', 'bassline', 'organ', 'ost', 'arp') and k not in ('web', 'run', 'high', 'over'):
                for q, l, ns, v in ev:
                    for x in range(q, min(L, q + max(l, 2 if role in ('ost', 'arp') else l))): harm[x] |= {n % 12 for n in ns}
            if role in ('lead', 'counter'):
                for i, part in enumerate(how.split('+')):
                    d = part.split('*')[0].split('@')[0]; got = sorted((t, pp) for r2, d2, t, e, pp in V if r2 == role and d2 == d and a - .06 <= t < t0 - .06); want = [(a + q * st, max(ns)) for q, l, ns, v in ev]; diff = []
                    for t, w in want:
                        c = [g for g in got if abs(g[0] - t) < .06 and (g[1] - w) % 12 == 0]
                        if c: diff.append(min(c, key=lambda g: abs(g[0] - t))[1] - w)
                    if diff and len(set(diff)) > 1 and part[0:3] != 'gl': m = max(set(diff), key=diff.count); print(f'  {name}/{k}/{part}: {sum(x != m for x in diff)} of {len(diff)} notes in another octave (rest {m:+d})')
                    ask = 12 * int((re.search(r'@(-?\d)', part) or [0, 0])[1]); real = max(set(diff), key=diff.count) if diff else ask
                    if real != ask: print(f'  {name}/{k}/{part}: plays the phrase {real:+d}, asked for {ask:+d} (written {nm(min(w for _, w in want))}-{nm(max(w for _, w in want))})')
                    if len(diff) < len(want): print(f'  {name}/{k}/{part}: {len(want) - len(diff)} notes missing')
        sc.beats = p.get('bars'); sc.unit = sc.beats[0][0] if sc.beats else 16; rub = []; strong = 0
        for k, ev in p['tr'].items():
            if sc.A['parts'][k][0] not in ('lead', 'counter') and k not in ('high', 'over'): continue
            for q, l, ns, v in ev:
                if sc.st(q) > 1 and l >= 2:
                    strong += 1; b = max(ns) % 12
                    if b not in harm[q] and any((b - h) % 12 in (1, 11) for h in harm[q]): rub.append(f'{k}@{q}:{nm(max(ns))} on ' + '/'.join(N[h] for h in sorted(harm[q])))
        L2 = [(k, e) for k, ev in p['tr'].items() if sc.A['parts'][k][0] in ('lead', 'counter') or k in ('high', 'over') for e in ev]; cl = 0; lst = []
        for i, (k, e) in enumerate(L2):
            for k2, f in L2[i + 1:]:
                if k2 != k and max(e[0], f[0]) < min(e[0] + e[1], f[0] + f[1]) and sc.st(max(e[0], f[0])) > 0 and min(e[0] + e[1], f[0] + f[1]) - max(e[0], f[0]) >= 2 and (max(e[2]) - max(f[2])) % 12 in (1, 11): cl += 1; lst.append(f'{max(e[0], f[0])}:{nm(max(e[2]))}/{nm(max(f[2]))}')
        print(f'  {name:6s} {rows[-1][1]:5.1f}s strong {strong:3d}, rubbing the harmony {len(rub)}: ' + '; '.join(rub[:9]) + (f' | two tunes a semitone apart {cl}: ' + ' '.join(lst[:10]) if cl else ''))
    tr = lambda n: [(k, sorted(ev)) for k, ev in T['pats'][n]['tr'].items() if sc.A['parts'][k][0] in ('lead', 'counter') and ev]; n0 = T['seq'][1]; src = [e for e in tr(n0)[0][1] if e[0] < 24][:5]; key = [(b[0] - a[0], max(b[2]) - max(a[2])) for a, b in zip(src, src[1:])]; found = []     # the hook: the first five notes of the first tune
    for (n, a, b) in rows:
        c = 0
        for k, ev in tr(n):
            for i in range(len(ev) - len(key)):
                g = [(y[0] - x[0], max(y[2]) - max(x[2])) for x, y in zip(ev[i:], ev[i + 1:i + len(key) + 1])]
                sim = [abs(p[1]) == abs(q[1]) or abs(abs(p[1]) - abs(q[1])) <= 1 and p[1] * q[1] > 0 for p, q in zip(g, key)]; beat = [abs(p[0] - q[0]) <= 2 or p[0] == 2 * q[0] for p, q in zip(g, key)]
                c += all(sim) and all(beat)
        found.append(f'{n}:{c}')
    print('  hook ' + ' '.join(nm(max(e[2])) for e in src) + ' comes back -> ' + ' '.join(found))
    fig, ax = plt.subplots(figsize=(26, 9), facecolor='#15161c'); ax.set_facecolor('#15161c')
    for role, dk, t, e, p in sorted(V, key=lambda v: v[0] in ('lead', 'counter')): ax.plot([t, max(e - .02, t + .03)], [p, p], color=COL.get(role, '#888'), lw=3.2 if role in ('lead', 'counter', 'choir') else 1.5, alpha=1 if role == 'lead' else .75, solid_capstyle='butt')
    for (role, dk), J in sc.jobs.items():
        if role == 'drums':
            for j in J:
                if j[0] == 'drum': ax.plot(off[j[1]] + j[2], 18 + hash(dk) % 8, '|', color='#dddddd', ms=3 + 7 * max(0, j[4]), alpha=.6)
    for name, a, b in rows: ax.axvline(a, color='#ffffff', lw=.8, alpha=.6); ax.text(a + .15, 103, name, color='w', fontsize=11)
    ax.set_xlim(0, t0); ax.set_ylim(16, 106); ax.set_yticks(range(24, 100, 12)); ax.set_yticklabels([f'C{o}' for o in range(1, 8)][:len(range(24, 100, 12))], color='w'); ax.tick_params(colors='w'); ax.grid(axis='y', alpha=.2); ax.set_title(id + '   ' + '  '.join(f'{k}' for k in COL), color='w'); fig.tight_layout(); fig.savefig(os.path.join(HERE, 'out', f'score_{id}.png'), dpi=60); plt.close(fig)
