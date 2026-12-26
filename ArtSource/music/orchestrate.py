"""UNSTRUNG's own tunes (tunes.json, note for note), handed out to people with real instruments and played.
    python -I orchestrate.py <tune> ...   -> out/ogg/<tune>.ogg, out/<tune>.png and a loop line in out/loops/<tune>     (./all.sh <tune> ... does several and copies them into the game)
    python -I orchestrate.py --only lead,pad <tune>  -> out/solo/<tune>_<roles>.wav: some of the parts alone, dry balance kept, for looking at
arrangements.py says who plays what; orch/players.py how they play; orch/band.py where they sit; orch/pools.py which recordings they have."""
import json, math, os, re, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, 'orch')); sys.path.insert(0, HERE)
import numpy as np, soundfile as sf
from scipy import signal
import dsp, orn, band as B, players as Y
from players import Hall, db, rng, smooth
from arrangements import S, SIT, FIERCE, TRIM, RUB
import bosses
SR = 48000; TUNES = json.load(open(os.path.join(HERE, 'tunes.json'))); TUNES.update(bosses.TUNES)
# where each instrument sings best (not merely where it can play)
RANGE = dict(vc=(36, 76), va=(48, 82), vn=(55, 91), fl=(60, 95), ob=(59, 87), cl=(50, 87), bn=(35, 70), rec=(60, 86), recb=(53, 77), hn=(41, 73), hns=(41, 74), hn1=(41, 73), tp=(54, 84), tb=(36, 69), tu=(29, 58), v1=(55, 93), v2=(55, 88), vas=(48, 82), vcs=(36, 74), cbs=(28, 50),
             chf=(65, 86), chm=(41, 67), psalb=(69, 91), glass=(70, 90), vibb=(55, 89), org=(36, 96), orgp=(29, 66), tv=(55, 88), tva=(48, 84), tvc=(36, 76), kal=(50, 97), mar=(41, 96), vib=(53, 89), harp=(28, 95), charp=(24, 103), piano=(21, 108), dan=(46, 88), danv=(46, 88), psal=(69, 91), chime=(58, 98), glock=(77, 109), cel=(60, 106), tub=(58, 80),
             pvc=(36, 60), pva=(48, 74), pvn=(55, 88), pcb=(28, 55), kcp=(36, 74), scb=(28, 55), svc=(36, 70), sva=(48, 84), svn=(55, 88), ssolo=(55, 96), kcs1=(36, 84), kcs2=(36, 84), kcs3=(36, 84), tbs=(34, 66), tus=(29, 58), hnst=(38, 74), tps=(53, 84), bns=(34, 68), cls=(50, 86), obs=(58, 86), fls=(67, 92), xyl=(65, 105), tpm=(56, 83), vibl=(53, 89), celr=(60, 106), solof=(58, 82), solof2=(58, 81), solof3=(58, 81), solom=(46, 68), solom2=(46, 68))
RING = {'harp', 'charp', 'piano', 'kal', 'mar', 'vib', 'dan', 'danv', 'psal', 'chime', 'glock', 'cel', 'tub', 'kcp', 'xyl', 'vibl', 'celr'}; SHORT = {'ssolo', 'bns', 'cls', 'obs', 'fls', 'tbs', 'tps', 'hnst', 'kcs1', 'svn', 'sva'}     # SHORT: a tune in little strokes
def fit(p, d):
    lo, hi = RANGE[d]
    while p < lo: p += 12
    while p > hi: p -= 12
    return p if p >= lo else None

# drums with a name of their own (tunes.json may use them beside k b s c h r x o t T): which desk, which shelf, how much under the line
EXTRA = dict(gong=[('gong', 36, .02)], crash=[('crash', 36, -.04)], cym=[('cym', 36, -.05)], anv=[('anv', 36, -.02)], brk=[('brk', 36, -.05)], tri=[('tri', 36, -.12)], tri2=[('tri', 37, -.12)], trim=[('tri', 38, -.14)], belt=[('belt', 36, -.06)], clav=[('clav', 36, -.12)], cow=[('cow', 36, -.16)], rub=[('rub', 36, 0)], guiro=[('guiro', 36, -.08)], scratch=[('guiro', 38, -.1)], ratch=[('ratch', 36, -.05)],
             tamb=[('tamb', 36, -.12)], tams=[('tamb', 38, -.16)], slap=[('slap', 36, -.25)], sleigh=[('sleigh', 36, -.14)], slit=[('slit', 36, -.06)], slit2=[('slit', 38, -.06)], slit3=[('slit', 40, -.08)], slit4=[('slit', 42, -.08)], snr=[('msn', 36, -.08)], ten=[('ten', 36, -.02)], ten2=[('ten', 40, -.06)], fing=[('fing', 36, -.1)], knock=[('stuk', 36, -.16)], knock2=[('stuk', 38, -.2)], log=[('log', 36, -.1)], log2=[('log', 34, -.04)],
             BD=[('bd', 36, .1), ('bd', 38, .02)], thud=[('bd', 36, -.12)], TIMP=[('timp', 0, .08)], timp=[('timp', 0, -.06)], conga=[('conga', 36, -.06)], tap=[('conga', 38, -.12)])

class Clock:
    """Steps (sixteenths) to seconds. Inside every section the pulse leans forward and holds back like people do, but each section is exactly as long as written."""
    def __init__(s, lens, spb, amount, phrase, id):
        s.x = [0.]; s.y = [0.]; q = 0; many = isinstance(spb, list); SPB, PH = spb, phrase
        for i, L in enumerate(lens):
            if many: spb, phrase = SPB[i], PH[i]
            n = L * 4; u = np.arange(n) / 4 + .125; r = rng(id, 'clock', L, i % 2); ph = (u % phrase) / phrase; bar = (u % (phrase / 4)) / (phrase / 4); last = u >= L - phrase
            w = 1 + amount * (1.0 * smooth((ph - .86) / .14) + .55 * np.exp(-ph / .02) * (u > 1) - .35 * np.sin(np.pi * ph) + .7 * last * smooth((ph - .9) / .1) + .12 * np.cos(2 * np.pi * bar)) + amount * .16 * np.interp(u, np.linspace(0, L, max(3, L // 8)), r.normal(0, 1, max(3, L // 8)))
            c = np.concatenate([[0], np.cumsum(w)]) / w.sum() * L * spb; s.x += list(q + np.arange(1, n + 1) / 4); s.y += list(s.y[-1] + c[1:]); q += L
    def __call__(s, step): return float(np.interp(step, s.x, s.y)) + max(0, step - s.x[-1]) * (s.y[-1] / s.x[-1]) + min(0, step) * (s.y[-1] / s.x[-1])

class Curve:
    """A performer's loudness: points in seconds, rounded off."""
    def __init__(s, pts, w=.35):
        pts = sorted(pts); t = np.array([p[0] for p in pts]); v = np.array([p[1] for p in pts]); g = np.arange(t[0] - 1, t[-1] + 3, .05); y = np.interp(g, t, v); k = np.hanning(int(w / .05) * 2 + 3); k /= k.sum(); h = len(k) // 2; s.g, s.y = g, np.convolve(np.pad(y, h, mode='edge'), k, 'valid')
    def __call__(s, t): return np.interp(t, s.g, s.y)

class Score:
    def __init__(s, id):
        s.id = id; T = s.T = TUNES[id]; A = s.A = S[id]; seq, pats = T['seq'], T['pats']; lens = [pats[n]['len'] for n in seq]; unit = 16 if all(l % 16 == 0 for l in lens) else 12 if all(l % 12 == 0 for l in lens) else 4; per = unit // 4
        own = any('bars' in p or 'pace' in p for p in pats.values()); unit = pats[seq[0]]['bars'][0][0] if own and 'bars' in pats[seq[0]] else unit; per = unit / 4 if own else per; s.bar = round(per * 60 * SR / T['bpm']); s.unit = unit; spb = s.bar / SR / unit; s.fierce = id.startswith('boss') and not A['calm']; s.brass = A.get('brass', 1); s.beats = None; s.loop = not T['once']; k = T['loop'] if s.loop else 0; rub = A['rub']; ph = unit * 4
        s.I0 = sum(lens[:k]) // unit * s.bar; s.Ls = sum(lens[k:]) // unit * s.bar; s.jobs = {}; s.heard = set(); s.spb = spb; s.own = own; us = [pats[n]['bars'][0][0] if 'bars' in pats[n] else unit for n in seq]; sp = [60 / T['bpm'] / 4 / pats[n].get('pace', 1) for n in seq]
        if own: s.I0 = round(sum(a * b for a, b in zip(lens[:k], sp)) * SR); s.Ls = round(sum(a * b for a, b in zip(lens[k:], sp[k:])) * SR)     # sections with their own metre and pace (tunes.json: 'bars', 'pace')
        for seg, ids in (('intro', range(0, k)), ('body', range(k, len(seq)))):
            if not len(ids): continue
            clk = Clock([lens[i] for i in ids], [sp[i] for i in ids] if own else spb, rub, [us[i] * 4 for i in ids] if own else ph, id); at = 0; assert abs(clk.y[-1] - (s.I0 if seg == 'intro' else s.Ls) / SR) < .001, (id, seg, clk.y[-1])
            for si in ids:
                if own: s.unit, s.spb = us[si], sp[si]
                s.section(seg, si, seq[si], at, lens[si], clk); at += lens[si]
    def job(s, role, desk, kind, *a): s.jobs.setdefault((role, desk), []).append((kind, *a))
    def level(s, si): v = s.A['levels']; return v[s.T['seq'][si]] if isinstance(v, dict) else v[min(si, len(v) - 1)]
    def st(s, q):
        """How heavy a step is: 3 the bar, 2 its half, 1 a beat, 0 an eighth, -1 between. Tunes with 'bars' say where their beats are: [[length, [beats]], ...], repeated."""
        if s.beats is None: return 3 if q % s.unit == 0 else 2 if q % (s.unit // 2) == 0 else 1 if q % 4 == 0 else 0 if q % 2 == 0 else -1
        a = q % sum(n for n, _ in s.beats)
        for n, b in s.beats:
            if a < n: return 3 if a == 0 else 2 if a in b else 0 if a % 2 == 0 else -1
            a -= n
    def section(s, seg, si, name, at, L, clk):
        T, A = s.T, s.A; pat = T['pats'][name]; s.beats = pat.get('bars'); lev = s.level(si); sw = T['swing']; s.seg, s.si, s.at, s.L, s.lev, s.clk = seg, si, at, L, lev, clk; s.sec = lambda q: clk(at + q + (sw if int(q) % 2 and q == int(q) else 0)); s.root = sorted((e[0], min(e[2])) for k in pat['tr'] if (A['parts'].get(k) or ('',))[0] in ('bass', 'bassline') for e in pat['tr'][k])
        todo = []
        for key, evs in pat['tr'].items():
            if not evs: continue
            role, how = A['parts'][key]; how = how[min(si, len(how) - 1)] if isinstance(how, list) else how.get(name, how.get('*', '')) if isinstance(how, dict) else how
            if not how: continue
            full = pat.get('lens', {}).get(key) or pat['len']; E = [(e[0] + r * full, e[1], e[2], orn.V(e[3], e[4] if len(e) > 4 else '')) for r in range(max(1, math.ceil(L / full))) for e in evs if e[0] + r * full < L]; E.sort(key=lambda e: e[0]); todo.append((role, E, how))
        s.scale = orn.Scale({i: E for i, (_, E, _) in enumerate(todo)}, L, s.unit / 2 if s.unit % 2 == 0 else s.unit)
        for role, E, how in todo: getattr(s, role)(E, how)
        if s.fierce and si and A.get('sweep', 1) and lev > s.level(si - 1) + .03: s.job('drums', 'cymc', 'peak', seg, clk(at), 37, lev * .38)

    # ------------------------------------------------------------------------------------------ tunes
    def arch(s, q):   # four bars breathe as one, and the second four go a little further than the first
        P = s.unit * 4; x = (q % P) / P; return .07 * math.sin(math.pi * min(1, x * 1.12)) + (.02 if (q // P) % 2 else 0) - .03
    def lead(s, E, how, role='lead', base=0.):
        P = [re.split('[*@]', w)[0] for w in how.split('+')]; can = [i for i, w in enumerate(P) if w in orn.AGILE and w not in orn.CALM] or [i for i, w in enumerate(P) if w in orn.AGILE or w in orn.CALM]; me = can[0] if can else -1      # one of them dresses the tune up, the others play it plain
        tune = tuple(max(e[2]) for e in E); again = tune in s.heard; s.heard.add(tune); F = orn.choose(E, s.st, s.scale, rng(s.id, 'orn', s.si, role, len(E)), s.A['orn'], s.fierce, s.spb, again)
        for i, nm in enumerate(how.split('+')): s.voice(F, nm, role, base, i, i == me)
    def counter(s, E, how): s.lead(E, how, 'counter', -.07)
    def voice(s, E, nm, role, base=0., idx=0, dress=False):
        nm, _, o = nm.partition('@'); nm, _, g = nm.partition('*') if '*' in nm else (nm, '', ''); o, _, g2 = o.partition('*'); g = float(g or g2 or 1); o = int(o or 0) * 12; tops = [max(e[2]) for e in E]; lo, hi = RANGE[nm]
        while min(tops) + o < lo and max(tops) + o + 12 <= hi + 2: o += 12     # the whole phrase moves by an octave, never one note of it
        while max(tops) + o > hi and min(tops) + o - 12 >= lo - 2: o -= 12
        big, small = max(tops), min(tops); bl = base + 20 * math.log10(g) / 26; r = rng(s.id, nm, s.si, role)
        if nm in RING or nm in SHORT:
            for i, (q, l, ns, v) in enumerate(E):
                for j, p in enumerate(sorted(ns) if idx == 0 and nm in ('piano', 'harp') else [max(ns)]):
                    k = fit(p + o, nm)
                    if k is None: continue
                    top = p == max(ns); d = s.lev * .8 + .06 + bl + s.arch(q) * 1.2 + (p - small) / max(1, big - small) * .1 - .05 + (v - 1) * .16 + (.03 if q % s.unit == 0 else -.03 if q % 2 else 0) - (0 if top else .14) + r.normal(0, .018)
                    t = s.sec(q) + j * .012 + (.012 if top and len(ns) > 1 else 0); e = s.sec(q + l); m = orn.marks(v) if top else ''; X = [(t, e, k, None, 0)]
                    if dress and m: X = orn.spell(m, k, t, max(e, t + .05), k + s.scale.step(p, q, 1) - p, k + s.scale.step(p, q, -1) - p, nm, t - (s.sec(E[i - 1][0]) if i else t - .3))
                    for a, b, kk, _, ac in X:
                        du = (b - a) * (.45 if "'" in m else 1); s.job(role, nm, 'hit', s.seg, a, kk, d + ac - (.03 if len(X) > 1 and b - a < .12 else 0), max(.35 if len(X) == 1 and "'" not in m else .12, du * (1.25 if nm == 'piano' else 2)) if nm not in SHORT else None if nm in ('ssolo', 'svn', 'sva') else min(.5, du * .9), .45 if nm == 'piano' and len(X) == 1 else .7 if nm not in SHORT and len(X) == 1 else .2 if nm not in SHORT else .1)
            return
        N = []; pts = []; P4 = s.unit * 4; bowed = nm in ('vc', 'va', 'vn', 'v1', 'v2', 'vas', 'vcs'); run = 0.; short = s.spb * 4 < .5
        for i, (q, l, ns, v) in enumerate(E):
            p = fit(max(ns) + o, nm)
            if p is None: continue
            t, e = s.sec(q), s.sec(q + l); pv = E[i - 1] if i else None; nx = E[i + 1] if i + 1 < len(E) else None; joined = bool(pv) and abs(pv[0] + pv[1] - q) < .01 and N; nj = bool(nx) and abs(nx[0] - q - l) < .01
            if not joined or q % P4 == 0 or (q % (P4 // 2) == 0 and pv[1] >= 6 and not s.fierce): jn = 'new'
            elif max(pv[2]) == max(ns) or v > 1.15: jn = 'bow'
            elif run + (e - t) > (1.5 if short else 2.7) and (s.st(q) > 0): jn = 'bow'
            else: jn = 'slur'
            if s.fierce and jn == 'slur' and l >= 3 and pv[1] >= 3 and nm not in ('chf', 'chm') and r.random() < .6: jn = 'bow'
            if jn == 'slur' and nm not in ('chf', 'chm') and abs(max(pv[2]) - max(ns)) >= 5: jn = 'bow'      # a leap is taken with a fresh stroke
            m = orn.marks(v); pm = orn.marks(pv[3]) if pv else ''
            if joined and "'" in pm: jn = 'new'
            endp = not nj or (q + l) % P4 == 0 or ((q + l) % (P4 // 2) == 0 and l >= 6 and not s.fierce)
            if endp and nj: e -= min(.30, (e - t) * .16)      # breath
            elif endp and not nj and l <= 4 and not s.fierce: e += .04
            if "'" in m: e = t + max(.09, (e - t) * .52)
            run = 0 if jn != 'slur' else run + e - t; ac = (v - 1) * .22 if v > 1 else (v - 1) * .15; e = max(e, t + .07); X = [(t, e, p, None, 0)]
            if dress and m.strip("'_"): X = orn.spell(m, p, t, e, p + s.scale.step(max(ns), q, 1) - max(ns), p + s.scale.step(max(ns), q, -1) - max(ns), nm, t - (N[-1]['t'] if N else t - .3) - .05)
            for x, (a, b, k, j, c) in enumerate(X):
                if x == 0 and a < t and N: N[-1]['e'] = min(N[-1]['e'], a)
                N.append(dict(t=a, e=b, p=k, join=jn if x == 0 else j, last=endp and x == len(X) - 1, acc=(ac if b - a > .12 or len(X) == 1 else ac * .5) + c))
            x = s.lev * .86 + .05 + bl + s.arch(q) * 1.35 + (max(ns) - small) / max(1, big - small) * .11 - .055; pts += [(t, x), ((t + e) / 2, x + (.02 if l >= 8 else 0))]
            if endp: pts.append((e, x - .07))
        if N: s.job(role, nm, 'line', s.seg, N, Curve(pts), 1. if s.fierce else 1.12)

    # ------------------------------------------------------------------------------------------ figures
    def arp(s, E, how, role='arp', base=-.07):
        for part in how.split('+'):
            nm, _, thin = part.partition('/'); nm, _, g = nm.partition('*'); nm, _, o = nm.partition('@'); o = int(o or 0) * 12; bl = base + (20 * math.log10(float(g)) / 24 if g else 0); r = rng(s.id, part, s.si); P = s.unit * 4; tune = role == 'bells' and nm in orn.AGILE and len(E) > 1 and sum(len(e[2]) for e in E) < len(E) * 1.3
            for i, (q, l, ns, v) in enumerate(orn.choose(E, s.st, s.scale, rng(s.id, 'orn', s.si, role, len(E)), s.A['orn'], s.fierce, s.spb, s.si > 2) if tune else E):
                if thin and l <= 1 and q % int(thin): continue
                for j, p in enumerate(sorted(ns)):
                    if nm == 'pizz': dk = 'pvc' if p + o < 54 else 'pva' if p + o < 66 else 'pvn'; own = 'kcp' if p + o < 62 else None
                    else: dk, own = nm, None
                    k = fit(p + o, dk)
                    if k is None: continue
                    x = (q % P) / P; d = s.lev * .78 + .05 + bl + .06 * math.sin(math.pi * x) + {3: .07, 2: .035, 1: 0, 0: -.045, -1: -.08}[s.st(q)] + (p - 60) * .0015 + (v - 1) * .14 + r.normal(0, .022)
                    t = s.sec(q) + j * (.006 if nm == 'pizz' else .034 if l >= 4 and len(ns) > 2 and s.spb * l > .45 else .018); ring = s.sec((q // s.unit + 1) * s.unit) - s.sec(q); dur = None if nm in ('kal', 'mar', 'psal', 'pizz', 'chime', 'glock', 'cel', 'xyl', 'celr') or nm in SHORT else max(.35, ring + .12)
                    m = orn.marks(v).strip("'_%a") if tune else ''
                    if m:      # a bell's grace notes, damped at once
                        for a, b, kk, _, _ in orn.spell(m, k, t, max(s.sec(q + l), t + .1), k + s.scale.step(p, q, 1) - p, k + s.scale.step(p, q, -1) - p, nm, t - (s.sec(E[i - 1][0]) if i else t - .3)):
                            if abs(a - t) > .001 or b - a < .12: s.job(role, dk, 'hit', s.seg, a, kk, d - (.05 if b - a < .12 else .02), .1 if b - a < .12 else dur, .22 if b - a < .12 else .5)
                        if '^' in m or '~' in m: continue      # those have struck the note itself already
                    s.job(role, dk, 'hit', s.seg, t, k, d, dur, .5)
                    if own: s.job(role, own, 'hit', s.seg, t + .004, k, d - .02, None, .5)
    def bells(s, E, how):
        for part in how.split('+'):
            nm = part.split('*')[0].split('@')[0]
            if nm in RING: s.arp(E, part, 'bells', -.08)
            else: s.voice(E, part, 'bells', -.1)
    def ost(s, E, how):
        """Sixteenths that drive: three solo cellists who never play the same stroke twice, a real section behind them, and the weight of the bar in the bow arm."""
        r = rng(s.id, 'ost', s.si, s.at); P = s.unit * 4
        for i, (q, l, ns, v) in enumerate(E):
            for p in ns:
                t = s.sec(q); d = s.lev * .82 - .02 + .07 * math.sin(math.pi * (q % P) / P) + {3: .11, 2: .06, 1: .03, 0: -.05, -1: -.09}[s.st(q)] + (v - 1) * .18 + r.normal(0, .025); du = min((s.sec(q + l) - t) * .95, .5)
                if l >= 6: s.job('ost', 'vcs' if p < 58 else 'vas' if p < 66 else 'v2', 'line', s.seg, [dict(t=t, e=t + (s.sec(q + l) - t) * .95, p=p, join='new', last=True, acc=.05)], Curve([(t, d), (t + 1, d)]), 1.); continue
                if how == 'pluck': dk = [('kcp', 0), ('pvc' if p < 54 else 'pva' if p < 66 else 'pvn', 0)]
                elif how == 'mar': dk = [('mar', .02), ('kcs1', -.1)] if p < 72 else [('mar', 0)]
                elif how == 'bees': dk = [('sva' if p < 72 else 'svn', -.06), ('ssolo' if i % 2 else 'kcs2', -.16)]
                elif how == 'trem': continue
                else: dk = [('kcs1', .02), ('kcs2', 0), ('kcs3', -.02)] + ([('svc', .0)] if p < 56 else [('sva', .02)] if p < 67 else [('svn', 0), ('sva', -.03)])
                for n, a in dk:
                    if n[:3] == 'kcs' and p > 74 or RANGE[n][0] > p: continue
                    k = fit(p, n); s.job('ost', n, 'hit', s.seg, t, k, d + a, du if n[:3] == 'kcs' or n == 'mar' else None, .09)
        if how == 'trem':
            H = []     # a tremolo is one long shaking bow, not sixteen little notes: hold each pitch as long as the figure stays near it
            for q, l, ns, v in E:
                p = max(ns); b = q // (s.unit // 2)
                if H and H[-1][3] == b and True: H[-1][1] = q + l; H[-1][2].append(p); continue
                H.append([q, q + l, [p], b])
            for vi, pickp in enumerate((max, min)):
                N = []; 
                for a, b, ps, _ in H:
                    p = pickp(ps)
                    if N and N[-1]['p'] == p: N[-1]['e'] = s.sec(b); continue
                    N.append(dict(t=s.sec(a), e=s.sec(b), p=p, join='slur' if N else 'new', last=False, acc=0))
                for n in range(len(N) - 1): N[n]['e'] = N[n + 1]['t']
                d = s.lev * .8 - .04; s.job('ost', 'tv' if vi == 0 else 'tva', 'line', s.seg, N, Curve([(s.sec(q), d + .09 * math.sin(math.pi * (q % P) / P)) for q in range(0, s.L + 1, 8)]), 1.)

    # ------------------------------------------------------------------------------------------ harmony
    def lines(s, E, k):
        """Chords become k singable lines: each takes the nearest free note, and a note that stays is simply held."""
        V = [[] for _ in range(k)]; prev = None
        for q, l, ns, v in E:
            c = sorted(set(ns)); c = c[:k] if len(c) >= k else c + [None] * (k - len(c))
            for j, p in enumerate(c):
                if p is None: continue
                L = V[j]
                if L and L[-1][2] == p and abs(L[-1][1] - q) < .01 and l >= 4: L[-1][1] = q + l
                else: L.append([q, q + l, p, v])
        return V
    def pad(s, E, how, role='pad'):
        if how[0] == '=': return s.lead(E, how[1:], 'lead')
        if sum(len(e[2]) for e in E) / len(E) < 1.3 and how not in ('org',): return s.lead(E, dict(low='va', trio='va', sec='vas', full='v1').get(how, 'cl'), 'counter', -.05)
        avg = sum(e[1] for e in E) / len(E)
        if avg < 4 and how not in ('org',): return s.chop(E)
        w = dict(trio=['vc', 'va', 'vn'], low=['vcs', 'vas'], sec=['vcs', 'vas', 'v2'], full=['vcs', 'vas', 'v2', 'v1'], trem=['tvc', 'tva', 'tv'], ww=['bn', 'cl', 'cl'], glass=['vcs', 'glass', 'vibb'], org=['org'] * 5, duo=['vc', 'va'], brass=['tb', 'tb', 'hns'], choir=['chm', 'chm', 'chf'])[how]
        n3 = max(len(set(e[2])) for e in E); k = min(len(w), n3); V = s.lines(E, max(k, min(3, n3)) if how != 'org' else n3)
        if how in ('low', 'duo') and len(V) >= 3: V = [V[0], V[2] if s.si % 2 else V[1]]     # two voices: the ground of the chord and one colour, the tune supplies the rest
        for j, L in enumerate(V):
            dk = w[min(j, len(w) - 1)]; o = 0
            if not L: continue
            if j == 0 and dk in ('vcs', 'vc', 'tvc', 'bn', 'tb') and min(x[2] for x in L) >= 55: o = -12     # opened out: the lowest voice goes down to where a cello is a cello
            if how == 'full' and j == 0 and False: o = 0
            s.hold(L, dk, o, role, soft=1.6)
        if how == 'full' and len(V) == 3: s.hold(V[2], 'v1', 12, role, soft=1.8, lev=-.12)
        if s.fierce and s.brass and s.lev > .8 and avg >= 8 and how != 'org': s.hold(V[0], 'tb', -12 if V[0][0][2] > 52 else 0, role, soft=1.2, lev=-.05)
    def hold(s, L, dk, o, role, soft=1.5, lev=0., q0=None):
        N = []; pts = []; P = s.unit * 4; r = rng(s.id, dk, s.si, o)
        lo, hi = RANGE[dk]; ps = [x[2] for x in L]
        while min(ps) + o < lo: o += 12
        while max(ps) + o > hi and min(ps) + o - 12 >= lo: o -= 12
        for i, (a, b, p, v) in enumerate(L):
            p = fit(p + o, dk)
            if p is None: continue
            jn = bool(N) and abs(L[i - 1][1] - a) < .01; brk = a % P == 0 and r.random() < .5; iv = abs(N[-1]['p'] - p) if N else 0; t, e = s.sec(a), s.sec(b)
            N.append(dict(t=t, e=e if i + 1 < len(L) else e - .05, p=p, join='new' if not jn or (brk and iv > 2) else 'bow' if iv > 4 or iv == 0 or r.random() < .25 else 'slur', last=b % P == 0, acc=(v - 1) * .15 if v > 1.1 else 0))
            for q in np.arange(a, b, 4): pts.append((s.sec(q), s.lev * .74 + .02 + lev + 1.5 * s.arch(q) + (.05 if (q // s.unit) % 2 == 0 else -.02) + .02 * math.sin(q * .13 + o)))
        if N and not s.loop and s.si == len(s.T['seq']) - 1 and N[-1]['e'] - N[-1]['t'] > 1.5: t, e = N[-1]['t'], N[-1]['e']; x = [v for q, v in pts if q >= t][:1] or [s.lev * .74]; pts = [q for q in pts if q[0] < t] + [(t, x[0]), (t + (e - t) * .3, x[0]), (e + .3, x[0] - .5)]; N[-1]['e'] = e + .6      # the very last chord is let go slowly
        if N: s.job(role, dk, 'line', s.seg, N, Curve(pts, .8), soft)
    def chop(s, E):
        """Short chords: off-the-string strokes, and the longer ones pressed."""
        for q, l, ns, v in E:
            for j, p in enumerate(sorted(ns)):
                t = s.sec(q); d = s.lev * .8 + (.06 if s.st(q) > 1 else -.03) + (v - 1) * .15; dk = 'svc' if p < 55 else 'sva' if p < 66 else 'svn'
                if l >= 4: s.job('pad', 'vcs' if p < 55 else 'vas' if p < 66 else 'v2', 'line', s.seg, [dict(t=t, e=t + (s.sec(q + l) - t) * .85, p=fit(p, 'vas' if 55 <= p < 66 else 'vcs' if p < 55 else 'v2'), join='new', last=True, acc=.08)], Curve([(t, d), (t + 1, d - .1)]), .7)
                else: s.job('pad', dk, 'hit', s.seg, t + j * .004, fit(p, dk), d, None, .1); s.job('pad', f'kcs{j % 3 + 1}', 'hit', s.seg, t + j * .003, fit(p, 'kcs1'), d - .05, (s.sec(q + l) - t) * .7, .08)
    def stab(s, E, how):
        """Everybody at once, short: tuba and trombones below, horns and trumpets above, the strings with them."""
        for q, l, ns, v in E:
            t = s.sec(q); d = s.lev * .84 + (v - 1) * .3; du = min(1.6, (s.sec(q + l) - t) * .9)
            for j, p in enumerate(sorted(ns)):
                for dk, k, o in [('tus', fit(p, 'tus'), 0)] * (j == 0) + [('tbs' if p < 55 else 'hnst' if p < 67 else 'tps', p, 0), ('svc' if p < 55 else 'sva' if p < 66 else 'svn', p, -.02), ('kcs1' if j % 2 else 'kcs2', p, -.06)]:
                    k = fit(k, dk)
                    if k is not None: s.job('stab', dk, 'hit', s.seg, t + j * .002, k, d + o, None if dk[0] == 's' else min(du, .7), .12)
    def choir(s, E, how='choir', role='choir'):
        short = sum(e[1] for e in E) / len(E) < 4; mono = sum(len(e[2]) for e in E) / len(E) < 1.3
        if mono and not short: return s.lead(E, how if how != 'choir' else 'chf', role, -.03)
        if short:
            for q, l, ns, v in E:
                for j, p in enumerate(sorted(ns)):
                    dk = 'chf' if p >= 67 else 'chm'; t = s.sec(q); s.job(role, dk, 'line', s.seg, [dict(t=t, e=s.sec(q + l) - .02, p=fit(p, dk), join='new', last=True, acc=(v - 1) * .2)], Curve([(t, s.lev * .85), (t + 1, s.lev * .8)]), .5)
                if v > 1.1 and s.lev > .75: k = fit(min(ns) - 12, 'tbs'); s.job(role, 'tbs', 'hit', s.seg, s.sec(q), k, s.lev * .8, .3, .12)
            return
        for j, L in enumerate(s.lines(E, max(len(set(e[2])) for e in E))):
            if L: m = sum(x[2] for x in L) / len(L); s.hold(L, 'chf' if m >= 66.5 else 'chm', 0, role, soft=1.9)
    def organ(s, E, how): 
        if sum(len(e[2]) for e in E) / len(E) < 1.3: return s.lead(E, how, 'organ')
        if how in ('org', 'ww', 'trio', 'low', 'sec', 'glass'): return s.pad(E, how, 'organ')
        s.lead(E, how, 'organ')

    # ------------------------------------------------------------------------------------------ the floor
    def bass(s, E, how):
        for w in how.split('+'):
            if w in ('pz', 'pn', 'harp'):
                dk = dict(pz='pcb', pn='piano', harp='harp')[w]
                for q, l, ns, v in E:
                    p = min(ns); k = fit(p, dk) if w == 'pz' else p if p >= 33 else p + 12; reps = [0] if l < 12 or s.lev < .5 else [0, s.unit * 5 // 8] if s.unit == 16 else [0]
                    for a in reps:
                        if a >= l: continue
                        d = s.lev * .8 + (.0 if a == 0 else -.1); s.job('bass', dk, 'hit', s.seg, s.sec(q + a), k + (0 if a == 0 or w != 'pz' else 0), d, None if w == 'pz' else max(.5, s.sec(q + l) - s.sec(q + a)), .5)
                        if w == 'pz': s.job('bass', 'kcp', 'hit', s.seg, s.sec(q + a) + .003, fit(p + 12, 'kcp'), d - .08, None, .5)
                continue
            L = []
            for q, l, ns, v in E:
                p = min(ns)
                if L and L[-1][2] == p and abs(L[-1][1] - q) < .01 and L[-1][1] - L[-1][0] < s.unit * 2: L[-1][1] = q + l
                else: L.append([q, q + l, p, v])
            for dk, o, a in dict(cb=[('cbs', 0, .02), ('vcs', 12, -.10)], cbo=[('cbs', 0, 0)], vc=[('vcs', 12, 0)], org=[('orgp', 0, 0), ('cbs', 0, -.12)], solo=[('vc', 12, 0)])[w]: s.hold([list(x) for x in L], dk, o, 'bass', soft=1.5, lev=a)
            if s.fierce and s.brass and s.lev > .85: s.hold([list(x) for x in L], 'tu', 0, 'bass', soft=1.2, lev=-.06)
    def on8(s, q): return q % 8 == 0 if s.beats is None else s.st(q) > 1
    def bassline(s, E, how):
        P = s.unit * 4
        for q, l, ns, v in E:
            for p in ns:
                t = s.sec(q); d = s.lev * .82 + (.08 if q % s.unit == 0 else .03 if s.on8(q) else -.04) + (v - 1) * .18 + .04 * math.sin(math.pi * (q % P) / P); du = s.sec(q + l) - t
                if how == 'pz':
                    k = fit(p, 'pcb'); s.job('bassline', 'pcb', 'hit', s.seg, t, k, d, None, .4); s.job('bassline', 'kcp' if s.on8(q) else 'pvc', 'hit', s.seg, t + .004, fit(p + 12, 'kcp') if p + 12 < 60 else p, d - .07, None, .4)
                elif l >= 6:
                    for dk, o, a in (('cbs', 0, .02), ('vcs', 12, -.08)) + ((('tu', 0, -.1),) if s.fierce and s.brass and s.lev > .8 else ()): s.job('bassline', dk, 'line', s.seg, [dict(t=t, e=t + du * .94, p=fit(p + o, dk), join='new', last=True, acc=.06)], Curve([(t, d + a - .03), (t + du * .5, d + a), (t + du, d + a - .08)]), .8)
                else:
                    s.job('bassline', 'scb', 'hit', s.seg, t, fit(p, 'scb'), d, None, .1); k = fit(p + 12 if p < 48 else p, 'kcs1')
                    for n, a in (('kcs1', -.04), ('kcs3', -.07)): s.job('bassline', n, 'hit', s.seg, t, k, d + a, min(du * .95, .5), .09)
                    if s.fierce and s.lev > .76 and (q % s.unit == 0 or v > 1.15 and s.lev > .85 and s.on8(q)) and s.brass: s.job('bassline', 'tus', 'hit', s.seg, t, fit(p, 'tus'), d - .08, min(du * 1.2, .5), .12); s.job('bassline', 'tbs', 'hit', s.seg, t, fit(p + 12 if p < 38 else p, 'tbs'), d - .12, min(du * 1.2, .5), .12)

    # ------------------------------------------------------------------------------------------ drums
    def drums(s, E, how='war'):
        r = rng(s.id, 'drums', s.si, s.at)
        for q, l, ns, v in E:
            t = s.sec(q); a = (v - 1) * .2 + (.05 if q % s.unit == 0 else 0); lv = s.lev * .84 + a; ro = [p for (x, p) in s.root if x <= q + .01]; root = ro[-1] if ro else 38
            while root < 38: root += 12
            while root > 49: root -= 12
            def hit(dk, k, off, **kw): s.job('drums', dk, 'drum', s.seg, t, k, lv + off + r.normal(0, .02), kw.get('dur'), .2)
            if s.A['orn'] and how != 'wood' and t > .3:      # flams and drags: a stick that comes a hair before the other, two before the heavy ones
                f = [k for k in ns if k in ('s', 'c', 'snr', 'ten', 'b')]
                if f and (v > 1.1 and r.random() < .75 or q % (s.unit * 4) >= s.unit * 4 - 4 and r.random() < .5):
                    dk, kk = dict(s=('fd', 40), c=('fd', 41), snr=('msn', 36), ten=('ten', 36), b=('fd', 40))[f[0]]
                    for i, g in enumerate((.034, .085) if v > 1.2 and r.random() < .5 else (.034,)): s.job('drums', dk, 'drum', s.seg, t - g, kk, lv - .22 - .04 * i + r.normal(0, .02), None, .2)
            for k in ns:
                if k in EXTRA:
                    for dk, ky, off in EXTRA[k]: hit(dk, root if dk == 'timp' else ky, off)
                    continue
                if k == 'swell': s.job('drums', 'cymc', 'peak', s.seg, t, 37, lv - .3); continue
                if how == 'wood':
                    if k in 'hrx': hit('stuk', 36 + int(r.integers(4)), -.12 if q % 4 else -.02)
                    elif k in 'kb': hit('stuk', 36, .04); hit('fd', 37, -.1)
                    elif k in 'sc': hit('stuk', 38, .02); hit('log', 36, -.18)
                    elif k == 'o': hit('fd', 40, -.1)
                    else: hit('timp', root, -.1)
                    continue
                war = s.fierce or how == 'war'
                if k == 'k': hit('bd', 36, -.02 if war else -.18); hit('fd', 36, .0 if war else -.02)
                elif k == 'b': hit('bd', 36, .06); hit('bd', 38, -.04) if war else None; hit('timp', root, -.04) if war else None
                elif k == 's': hit('fd', 38 if not war else 36, .04); hit('fd', 40, .02); hit('snare', 38, -.16) if war and s.lev > .7 else None
                elif k == 'c': hit('fd', 40, .02)
                elif k in 'hr': hit('fd', 42 if q % 4 == 0 else 41, -.13 - (.05 if q % 2 else 0)); hit('conga', 38, -.2) if how == 'hand' and q % 4 == 2 else None
                elif k == 'x': hit('fd', 41, -.2)
                elif k == 'o': hit('fd', 40, -.1); hit('conga', 36, -.08) if how == 'hand' else None
                elif k == 't': hit('timp', root + (7 if root < 43 else -5), -.02); hit('fd', 36, -.08)
                elif k == 'T': hit('timp', root, .04); hit('bd', 38, -.06)

# ---------------------------------------------------------------------------------------------------- playing and mixing
EVEN = {'lead', 'counter', 'arp', 'pad', 'choir', 'organ', 'bells', 'bass'}; EVEN_DB = 20.; TRIMS = []
class OnTime:
    """For a tune that a fight counts on (grid=1): the drum is heard on the step, not started on it. Puts the stroke where it reaches a quarter of its height."""
    def __init__(s, h, t): s.h, s.t = h, t
    def add(s, seg, t, y, pan=None):
        x = np.abs(y[:int(.06 * SR)]).max(1); s.h.add(seg, s.t - int(np.argmax(x >= x.max() * .25)) / SR, y, pan)
def far(dep, wid):
    """Samples from a player's place to the listener."""
    x = np.zeros((SR // 2, 2), np.float32); x[4800] = 1; y = np.abs(B.on_stage(x, 1, dep, wid, 0, 0)).max(1); return max(0, int(np.argmax(y > y.max() * .5)) - 4800)
def perform(sc, only=None):
    lens = {'body': sc.Ls}
    if sc.I0: lens['intro'] = sc.I0
    stems = {}
    for (role, dk), J in sorted(sc.jobs.items()):
        if only and role not in only: continue
        mk, bal, dep, wid, wet, hp, air = B.DESK[dk]; pl = mk(sc.id, f'{role}/{dk}'); h = Hall(lens)
        for j in sorted(J, key=lambda j: (j[1], j[2] if j[0] != 'line' else j[2][0]['t'])):
            if j[0] == 'line': pl.line(h, j[1], j[2], j[3], soft=j[4])
            elif j[0] == 'hit': _, seg, t, k, d, dur, rel = j; pl.hit(h, seg, t, k, d, dur, rel, pan=(k - 62) / 60 if dk in ('piano', 'harp', 'charp', 'mar', 'vib') else None)
            elif j[0] == 'drum': _, seg, t, k, d, dur, rel = j; pl.hit(OnTime(h, t) if sc.A.get('grid') else h, seg, t, k + float(rng(t, k).normal(0, .22)) if dk != 'timp' else k, d, None, rel)
            elif j[0] == 'peak': _, seg, t, k, d = j; smp = [q for q in pl.pool if q.key == k][0]; up = int(np.argmax(smp.env)) * .01 - smp.on; pl.hit(h, seg, t - up - .12, k, d, up + .3, 1.6)
        st = stems.setdefault(role, {}); trim = 1.
        if role in EVEN:     # recordings come at every loudness: a line marked the same is as loud on the piano as on the cello
            D = [(j[3](np.array([(n['t'] + n['e']) / 2]))[0], n['e'] - n['t']) for j in J if j[0] == 'line' for n in j[2]] + [(j[4], .5) for j in J if j[0] == 'hit']; w = sum(l for _, l in D); m = math.sqrt(sum(l * db(2 * EVEN_DB * d) for d, l in D) / w); a = active(np.concatenate([x[Hall.PRE:] for x in h.t.values()])); trim = db(float(np.clip(-15 - EVEN_DB + 20 * math.log10(m) - a, -14, 14))); TRIMS.append(f'{role}/{dk}{20 * math.log10(trim):+.0f}')
        for seg, x in h.t.items():
            x *= trim
            y = B.on_stage(x, bal, dep, wid, hp, air)
            if sc.A.get('grid'): k = far(dep, wid); y = np.concatenate([y[k:], np.zeros_like(y[:k])])      # nobody waits for the sound to cross the stage either
            a = st.setdefault(seg, [np.zeros_like(y), np.zeros_like(y)]); a[0] += y; a[1] += y * db(wet)
        del h
    return stems

def active(x):
    """Loudness of a part while it is playing, not averaged with its rests."""
    n = SR // 2; m = np.sqrt(np.mean(x[:len(x) // n * n].reshape(-1, n, 2) ** 2, axis=(1, 2)) + 1e-14); on = m > m.max() * .1
    if not on.any(): return -99
    y = x[:len(on) * n][np.repeat(on, n)]; return dsp.lufs(y if len(y) > SR else np.tile(y, (4, 1)))

def riding(env, I, L, slope, free):
    """A slow hand on the fader. env: level every tenth of a second of [intro][body]; the body's curve closes on itself so that the loop stays exact."""
    on = env > env.max() * .05; med = np.median(env[I:][on[I:]]) if on[I:].any() else 1; n = 25; w = np.exp(-(np.arange(-n, n + 1) / 9.) ** 2); w /= w.sum()
    def g(e, mode): p = np.convolve(np.pad(e ** 2, n, mode=mode), w, 'valid'); o = 10 * np.log10(p / med ** 2 + 1e-6); a = -np.sign(o) * np.maximum(np.abs(o) - free, 0) * slope; a = np.clip(a, -9, 5); return np.convolve(np.pad(a, n, mode=mode), w, 'valid')
    b = g(env[I:], 'wrap' if L else 'edge')
    if not I: return b
    a = g(env[:I], 'edge'); m = min(25, I); u = smooth(np.linspace(0, 1, m)); a[-m:] = a[-m:] * (1 - u) + b[0] * u; return np.concatenate([a, b])
def levels(x):
    h = SR // 10; n = len(x) // h; return np.sqrt((x[:n * h].reshape(n, h, 2) ** 2).mean((1, 2)) + 1e-14)
def gain(curve, n, t0=0., wrap=0.):
    """The fader's curve (dB, ten a second) as gain for n samples from t0 seconds; past `wrap` seconds it starts again."""
    t = t0 + np.arange(n) / SR
    if wrap: k = len(curve); per = wrap; tt = np.where(t < 0, t + per, t) % per; xp = (np.arange(-1, k + 1) + .5) * .1; xp[-1] = per + .05; fp = np.r_[curve[-1], curve, curve[0]]; return db(np.interp(tt, xp, fp)).astype(np.float32)[:, None]
    return db(np.interp(t, (np.arange(len(curve)) + .5) * .1, curve)).astype(np.float32)[:, None]

RIDE = dict(stab=.1, lead=.3, counter=.3, arp=.35, pad=.3, choir=.3, organ=.3, bells=.3, bass=.35, bassline=.2, ost=.15, drums=.1)
def assemble(sc, segs, extra=SR):
    """[intro][body][body][a breath more] out of the two sheets, everything ringing over the joins."""
    P = Hall.PRE; n = sc.I0 + sc.Ls * (2 if sc.loop else 1) + (extra if sc.loop else 5 * SR); out = np.zeros((n, 2), np.float32)
    def put(x, at):
        a = at - P; j = max(0, -a); a = max(0, a); m = min(len(x) - j, n - a)
        if m > 0: out[a:a + m] += x[j:j + m]
    if 'intro' in segs: put(segs['intro'], 0)
    for k in range(3 if sc.loop else 1): put(segs['body'], sc.I0 + k * sc.Ls)
    return out

def produce(id, out, only=None):
    T0 = time.time(); sc = Score(id); st = perform(sc, only); sit = FIERCE if sc.fierce or id in ('bastion', 'kilns') else SIT; P = Hall.PRE; info = {}; STM = {}; sumd, sums = {}, {}; hall = S[id]['space']; tr = TRIM.get(id, {})
    for role, segs in st.items():
        d = {k: v[0] for k, v in segs.items()}; body = d['body'][P:P + sc.Ls].copy(); tl = d['body'][P + sc.Ls:]
        if sc.loop: k = min(len(tl), len(body)); body[:k] += tl[:k]
        e = np.concatenate([levels(d['intro'][P:P + sc.I0]) if 'intro' in d else np.zeros(0), levels(body)]); nI = sc.I0 // (SR // 10) if 'intro' in d else 0; g = riding(e, nI, sc.loop, RIDE[role], 1.5); gb = g[nI:]; quiet = sc.own and 'intro' in d and body.max() < 1e-5      # a part that only opens the piece: judge it there, and leave its fader alone
        if quiet: g = np.zeros_like(g); gb = g[nI:]
        a = active(d['intro'][P:P + sc.I0]) if quiet else active(body * gain(gb, len(body), 0, sc.Ls / SR if sc.loop else 0)); G = db(np.clip(-20 + sit[role] + tr.get(role, 0) - a, -30, 30)) if a > -80 else 0; info[role] = (round(a, 1), round(20 * math.log10(G + 1e-9), 1))
        for seg, (dry, send) in segs.items():
            if seg == 'body': c = gain(gb, len(dry), -P / SR, sc.Ls / SR if sc.loop else 0)
            else: tt = np.arange(len(dry)) / SR - P / SR; q = np.concatenate([g[:nI], np.tile(gb, 1)]); c = gain(q, len(dry), -P / SR)
            dry *= c * G; send *= c * G
            if os.environ.get('STEMS'): STM[role, seg] = dry.copy()
            if seg in sumd: sumd[seg] += dry; sums[seg] += send
            else: sumd[seg], sums[seg] = dry, send
    if os.environ.get('STEMS'):     # every part by itself, small and mono, for measure.py
        os.makedirs(os.path.join(HERE, 'out', 'stems'), exist_ok=True); np.savez(os.path.join(HERE, 'out', 'stems', id), **{f'{r}_{g}': signal.resample_poly(sc_dry[P:].mean(1), 1, 2).astype(np.float16) for (r, g), sc_dry in STM.items()})
    del st; dry = assemble(sc, sumd); send = assemble(sc, sums); whole = dry + B.room(send, hall, len(dry)); del dry, send, sumd, sums
    # a gentle hand at the end: out of the mud, a little air, then as loud as the old music was, with the peaks caught softly
    whole = dsp.eq_chain(whole, S[id].get('eq') or [('peak', 2600, 1.5, .9)] * (sit is FIERCE) + [('hpf', 28), ('peak', 290, -2.5, .8), ('hshelf', 3500, 2.), ('hshelf', 8000, 2.)]); I, L = sc.I0, sc.Ls
    fr, pw = signal.welch(whole.mean(1), SR, nperseg=8192); oct = lambda f: 10 * math.log10(pw[(fr > f / 1.41) & (fr < f * 1.41)].sum() / pw.sum()); warm, mid = oct(250), oct(500)      # everybody here likes to sit around middle C: make room
    cut = [('peak', f, -min(4., 1.6 * (v + 4.8)), 1.) for f, v in ((245, warm), (490, mid)) if v > -4.8]
    if cut: whole = dsp.eq_chain(whole, cut)
    nI = I // (SR // 10); g = riding(np.concatenate([levels(whole[:I]), levels(whole[I + L:I + 2 * L] if sc.loop else whole)]), nI, sc.loop, .2 if sit is FIERCE else .38, 3.)
    if sc.loop:
        c1 = gain(g[nI:], len(whole) - I, 0, L / SR); whole[I:] *= c1
        if I: whole[:I] *= gain(np.r_[g[:nI], g[nI]], I)
    else: whole *= gain(g, len(whole))
    m, d = whole.mean(1), dsp.apply((whole[:, :1] - whole[:, 1:]) / 2, dsp.hpf(130))[:, 0]; d *= min(1, 10 ** (-5.5 / 20) * float(np.sqrt((m ** 2).mean() / ((d ** 2).mean() + 1e-12)))); whole = np.stack([m + d, m - d], 1).astype(np.float32); del m, d
    target = OLD.get(id, -15.5 if sit is FIERCE else -16.5); pk = 0
    for _ in range(3): whole *= db(target - dsp.lufs(whole[:I + 2 * L if sc.loop else len(whole)])); p = dsp.true_peak_db(whole); pk = max(pk, p); whole = whole * dsp.limiter_gain(whole, -1.7)[:, None] if p > -1.5 else whole
    if sc.own: whole[:96] *= smooth(np.arange(96) / 96).astype(np.float32)[:, None]      # these begin with a blow on the first sample: two milliseconds of grace, or it would click
    if sc.loop: whole = whole[:I + 2 * L + SR]
    else:
        n = I + L + 5 * SR; whole = whole[:n]; f = int(1.5 * SR); whole[-f:] *= (np.cos(np.linspace(0, np.pi / 2, f)) ** 1.5).astype(np.float32)[:, None]
    os.makedirs(out, exist_ok=True); w = np.clip(whole, -1, 1)
    if only: sf.write(os.path.join(out, f"{id}_{'-'.join(only)}.wav"), w, SR)
    else:
        with sf.SoundFile(os.path.join(out, id + '.ogg'), 'w', SR, 2, format='OGG', subtype='VORBIS', compression_level=.35) as f:
            for i in range(0, len(w), 65536): f.write(w[i:i + 65536])
        ld = os.path.join(HERE, 'out', 'loops'); os.makedirs(ld, exist_ok=True); open(os.path.join(ld, id), 'w').write(f'{id} {I / SR:.6f} {L / SR:.6f}' if sc.loop else f'{id} 0.000000 {len(w) / SR:.6f}')
    seam = 10 * math.log10(float(((whole[I + 2 * L:I + 2 * L + SR] - whole[I + L:I + L + SR]) ** 2).mean() / ((whole[I + L:I + L + SR] ** 2).mean() + 1e-12)) + 1e-16) if sc.loop else 0
    print(f"{id}: {len(w) / SR:.1f}s lufs {dsp.lufs(whole):.1f} peak {dsp.true_peak_db(whole):.1f} (caught {max(0, pk + 1.7):.1f}) seam {seam:.0f} dB took {time.time() - T0:.0f}s | " + ' '.join(f'{r} {a}{b:+}' for r, (a, b) in info.items()) + ' | ' + ' '.join(TRIMS), flush=True); TRIMS.clear()
OLD = {}
try: OLD = json.load(open(os.path.join(HERE, 'loudness.json')))      # what each tune measured before, so that nothing jumps out
except OSError: pass

if __name__ == '__main__':
    a = sys.argv[1:]; only = a[1].split(',') if a and a[0] == '--only' else None
    for id in a[2:] if only else a: produce(id, os.path.join(HERE, 'out', 'solo' if only else 'ogg'), only)
