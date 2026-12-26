"""The late bosses' own themes, written down as text. python -I late.py -> puts them into tunes.json beside the older tunes (which it never touches; if dump.mjs is ever run again, run this after it).
Melody: "Bb2:6 E3 Eb3:2" = note:sixteenths (the length stays until changed), '-' rest, '!' leaned on, '?' soft, ornaments as in orch/orn.py, '|' bar line (checked). Chords: "Bbm:20 F7". Figures: one sign a step, digits = chord notes counted from the bottom, '-' held, '.' rest.
Bass: r root, R octave above, 5 fifth above, 4 fifth below, d the tritone. Drums: x hit, X hard, o soft; names are explained in orchestrate.py (drums, EXTRA)."""
import itertools, json, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, 'orch')); from orn import V, marks; MARKS = ",;=^~%$a'_"; L = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}
Q = {'': (0, 4, 7), 'm': (0, 3, 7), '7': (0, 4, 7, 10), 'm7': (0, 3, 7, 10), 'M7': (0, 4, 7, 11), 'mM7': (0, 3, 7, 11), 'dim': (0, 3, 6), 'dim7': (0, 3, 6, 9), 'hd': (0, 3, 6, 10), 'sus4': (0, 5, 7), 'sus2': (0, 2, 7), '6': (0, 4, 7, 9), 'm6': (0, 3, 7, 9), '5': (0, 7), '7b9': (0, 4, 10, 1), 'b5': (0, 4, 6), 'add9': (0, 4, 7, 2), 'm9': (0, 3, 7, 2), '+': (0, 4, 8), 'x': (0, 6)}
def pc(s): return (L[s[0]] + s.count('#') - s[1:].count('b')) % 12
def midi(s): m = re.fullmatch(r'([A-G])([#b]*)(-?\d)', s); return L[m[1]] + m[2].count('#') - m[2].count('b') + 12 * (int(m[3]) + 1)
class P:
    def __init__(s, e, n): s.e, s.n = [list(x) for x in e], n
    def __add__(s, o): return P(s.e + [[a + s.n, b, c, d] for a, b, c, d in o.e], s.n + o.n)
    def __mul__(s, k): return sum((s for _ in range(k - 1)), s)
    def __radd__(s, o): return s if o == 0 else NotImplemented
    def t(s, k): return P([[a, b, [p + k for p in c], d] for a, b, c, d in s.e], s.n)
    def v(s, k): return P([[a, b, c, k] for a, b, c, d in s.e], s.n)
    def __getitem__(s, z): i, j = z.start or 0, z.stop or s.n; return P([[a - i, min(b, j - a), c, d] for a, b, c, d in s.e if i <= a < j], j - i)
    def mirror(s, axis): return P([[a, b, [2 * axis - p for p in c], d] for a, b, c, d in s.e], s.n)
    def accents(s, U, on, hard=1.35, soft=.8): return P([[a, b, c, hard if a % U in on else soft] for a, b, c, d in s.e], s.n)
    def slow(s, k): return P([[a * k, b * k, c, d] for a, b, c, d in s.e], s.n * k)
    def __and__(s, o): assert s.n == o.n, (s.n, o.n); return P(sorted(s.e + o.e, key=lambda e: e[0]), s.n)
def R(n): return P([], n)
def M(txt, U=None):
    e = []; q = 0; d = 4
    for w in txt.split():
        if w == '|': assert not U or q % U == 0, f'bar line at {q} (bar {U}): {txt[:300]}'; continue
        v = 1; w, _, x = w.partition(':')
        if x[-1:] in ('!', '?'): w += x[-1]; x = x[:-1]
        if x: d = int(x)
        m = ''.join(c for c in w if c in MARKS); w = ''.join(c for c in w if c not in MARKS)
        if '!' in w or '?' in w: v = 1.35 if '!' in w else .55; w = w.replace('!', '').replace('?', '')
        if m: v = V(v, m)
        if w != '-': e.append([q, d, [midi(x) for x in w.split('+')], v])
        q += d
    assert not U or q % U == 0, f'{q} steps do not fill bars of {U}: {txt[:300]}'; return P(e, q)
def H(txt, U):
    out = []; q = 0
    for w in txt.split():
        w, _, d = w.partition(':'); d = int(d or U); w, _, b = w.partition('/'); m = re.fullmatch(r'([A-G][#b]?)(.*)', w); r = pc(m[1]); out.append((q, d, [(r + i) % 12 for i in Q[m[2]]], pc(b) if b else r)); q += d
    return out
def end(h): return h[-1][0] + h[-1][1]
def ladder(pcs, base): return [p for p in range(base, base + 60) if p % 12 in pcs]
def fig(h, pat, base, U=None, free=False, v=1):
    """free: the figure runs on over the chords' and bars' heads."""
    base = midi(base) if isinstance(base, str) else base; pat = pat.replace(' ', ''); e = []
    for q, d, pcs, b in h:
        lad = ladder(pcs, base); i = 0
        while i < d:
            c = pat[(q + i) % len(pat)] if free or len(pat) % (U or len(pat)) == 0 else pat[i % len(pat)]
            if c not in '.-':
                k = 1
                while i + k < d and pat[(q + i + k) % len(pat)] == '-': k += 1
                e.append([q + i, k, [lad[int(c)]], v])
            i += 1
    return P(e, end(h))
def bass(h, pat, lo='E1'):
    lo = midi(lo); pat = pat.replace(' ', ''); e = []
    for q, d, pcs, b in h:
        r = lo + (b - lo) % 12; i = 0
        while i < d:
            c = pat[(q + i) % len(pat)]
            if c not in '.-':
                k = 1
                while i + k < d and pat[(q + i + k) % len(pat)] == '-': k += 1
                e.append([q + i, k, [r + {'r': 0, 'R': 12, '5': 7, '4': -5, 'd': 6}[c]], 1])
            i += 1
    return P(e, end(h))
def pad(h, lo, hi, n=3, v=1, cut=0):
    lo, hi = midi(lo), midi(hi); e = []; prev = None
    for q, d, pcs, b in h:
        want = pcs[:n] if len(pcs) <= n else ([pcs[0], pcs[1], pcs[3]] if n == 3 else pcs[:n]); k = min(n, len(set(want))); best = None
        for wider in range(0, 13, 2):
            if best: break
            for c in itertools.combinations([p for p in range(lo - wider, hi + wider + 1) if p % 12 in want], n if n <= len(want) else len(want)):
                if len({p % 12 for p in c}) < k: continue
                gaps = [y - x for x, y in zip(c, c[1:])]; cost = sum(max(0, g - 9) * 2 + (3 if g < 3 else 0) for g in gaps) + (sum(abs(x - y) for x, y in zip(c, prev)) if prev and len(prev) == len(c) else abs(sum(c) / len(c) - (lo + hi) / 2)) + sum(max(0, lo - p) + max(0, p - hi) for p in c) * 2
                if best is None or cost < best[0]: best = (cost, c)
        prev = best[1]; e.append([q, d - cut, list(prev), v])
    return P(e, end(h))
def chop(h, pat, lo, hi, n=3): 
    """The chords in short strokes."""
    big = pad(h, lo, hi, n); pat = pat.replace(' ', ''); e = []
    for q, d, c, v in big.e:
        i = 0
        while i < d:
            if pat[(q + i) % len(pat)] in 'xXo':
                k = 1
                while i + k < d and pat[(q + i + k) % len(pat)] == '-': k += 1
                e.append([q + i, k, c, {'x': 1, 'X': 1.35, 'o': .55}[pat[(q + i) % len(pat)]]])
            i += 1
    return P(e, big.n)
def land(n, soft=False): return D(n, BD='x' + '.' * (n - 1), cym=('o' if soft else 'x') + '.' * (n - 1))     # the return of the first section after the climax comes down on something
def D(n, **pats):
    e = []
    for k, t in pats.items():
        t = t.replace(' ', '').replace('|', ''); assert n % len(t) == 0 or len(t) > n, (k, len(t), n)
        e += [[q, 1, [k], {'x': 1, 'X': 1.35, 'o': .55}[t[q % len(t)]]] for q in range(n) if t[q % len(t)] in 'xXo']
    return P(sorted(e, key=lambda e: e[0]), n)
TUNES = {}
class Tune:
    def __init__(s, id, bpm, swing=0): s.d = TUNES[id] = dict(bpm=bpm, vol=.75, swing=swing, inst={}, seq=[], loop=1, once=False, pats={}); s.id = id
    def sec(s, name, bars, pace=1, split=None, **tr):
        if split: a, b, at = split; s.sec(a, bars, pace, **{k: v[0:at] for k, v in tr.items()}); return s.sec(b, bars, pace, **{k: v[at:v.n] for k, v in tr.items()})     # one stretch written down, two sections with their own loudness and players
        n = {k: v.n for k, v in tr.items()}; assert len(set(n.values())) == 1, (s.id, name, n)
        s.d['seq'].append(name); s.d['pats'][name] = dict(len=next(iter(n.values())), tr={k: [[a, b, c, float(d)] + ([marks(d)] if marks(d) else []) for a, b, c, d in v.e] for k, v in tr.items()}, lens=n, bars=[[a, list(b)] for a, b in bars], pace=pace)
        for k in tr: s.d['inst'].setdefault(k, {})

# ==================================================================================================== Inkwraith: something in the walls
def inkwraith():
    T = Tune('boss_inkwraith', 138); U = 20; five = [(20, (0, 6, 12, 16))]; four = [(16, (0, 6, 12))]
    # the crooked tune: up a tritone, then sliding back down
    hook = M('Bb2:6 E3 Eb3:4 Db3 | C3:6 Gb3 F3:4 Eb3 | Bb2:6 E3 G3:4 Gb3 | F3:10 -:10 | Bb2:6 E3 Eb3:4 Db3 | C3:6 Gb3 F3:4 Eb3 | E3:6 Db3 C3:4 A2 | Bb2:12 -:8', U)
    shade = M('G4:6 Db4 Gb4:4 F4 | Eb4:6 C4 Ab3:4 C4 | Db4:6 G4 E4:4 Eb4 | C4:10 -:10 | G4:6 Db4 Gb4:4 F4 | Eb4:6 C4 Ab3:4 C4 | G4:6 E4 Eb4:4 C4 | Db4:12 -:8', U)
    # what runs in the walls: bursts, then nothing
    run = M('-:2 Bb3:1 B3 Db4 D4 -:6 Db4:1 D4 E4 F4 -:4 | -:6 F4:1 E4 D4 Db4 B3 Bb3 -:4 Bb3:1 - Bb3 - | E4:1 F4 E4 D4 -:8 Bb3:1 B3 Db4 D4 E4 F4 G4 Ab4 | -:20 | -:2 Bb3:1 B3 Db4 D4 -:6 F4:1 E4 D4 Db4 -:4 | -:6 E4:1 F4 G4 Ab4 G4 F4 -:4 Bb4:1 - Bb4 - | -:2 Ab4:1 G4 F4 E4 D4 Db4 -:4 B3:1 Bb3 B3 Db4 D4 E4 F4 G4 | -:12 -:4 Bb3:1 B3 Bb3 -', U)
    h = H('Bbdim Cdim Bbdim7 F:10 F5:10 Bbdim Cdim Edim:12 F:8 Bbdim', U)
    T.sec('intro', five, lead=M('Bb2:20! | -:20 | E3:10! Eb3:4 Db3:4 -:2 | -:20', U), hit=M('Bb1+Bb2+E3+F3:3! -:17 | -:20 | Bb1+E3+G3+Db4:3! -:17 | -:20', U), trem=M('Bb3+E4+F4:20 | -:20 | Bb3+Db4+G4:14? -:6 | -:20', U), low=M('Bb1:16! -:4 | -:20 | Bb1:14! -:6 | -:20', U),
          run=R(20) + M('-:8 Bb3:1 B3 Db4 D4 -:2 E4:1 F4 G4 Ab4 -:2 | -:12 F4:1 E4 D4 Db4 B3 Bb3 -:2 | -:2 Bb3:1 B3 -:4 Bb3:1 B3 Db4 D4 -:8', U), tap=D(80, BD='X...................|....................|X...................|....................', gong='X...................|....................|....................|....................', slap='X...................|....................|X...................|....................', knock='....................|..x.x...............|....................|x...............o...', rub='....................|x...................|....................|....................', TIMP='X...................|....................|X...................|....................'))
    T.sec('A', five, lead=hook, run=run, low=bass(H('Bbdim Cdim Bbdim F Bbdim Cdim Edim Bbdim', U), 'r.....d.....r.......')[0:70] + R(10) + bass(H('Bbdim Cdim Edim Bbdim', U), 'r.....d.....r.......')[0:66] + R(14),
          tap=D(160, knock='..x.x.......x.x.....|......x.x.x.....x.x.|x.x.........x.x.x.x.|.................x.x|..x.x.......x.x.....|......x.x.x.....x.x.|..x.x.x.....x.x.x...|................x.x.', clav='............o.......|....................|......o.............|....................|............o.......|....................|......o.............|....................', thud='x.....x.....x.......|x.....x.....x.......|x.....x.....x.......|x...................|x.....x.....x.......|x.....x.....x.......|x.....x.....x.......|x...................'))
    creep = fig(h, '0.01.00.10..0.2.1.0.', 'Bb2', U)
    T.sec('A2', five, lead=hook, shade=shade, run=run, creep=creep[0:70] + R(10) + creep[80:152] + R(8), trem=pad(h, 'Bb3', 'F4', 2)[0:70] + R(10) + pad(h, 'Bb3', 'F4', 2)[80:152] + R(8), low=bass(h, 'r.....d.....r...r...')[0:70] + R(10) + bass(h, 'r.....d.....r...r...')[80:152] + R(8),
          tap=D(160, k='x.....x.....x.....x.|x.....x.....x.......|x.....x.....x.....x.|X...................|x.....x.....x.....x.|x.....x.....x.......|x.....x.....x...x...|X...................', c='............x...x...|............x...x...|............x...x...|....................|............x...x...|............x...x...|............x...x...|....................', knock='..x.x...x...........|..x.x...x.x.......x.|..x.x...x...........|..................xx|..x.x...x...........|..x.x...x.x.......x.|x.x.x.x.x.x.x.x.x.x.|................xxx.'))
    box = M('Bb5:6 E5 F5:4 Gb5 | -:20 | A5:6 Eb5 E5:4 F5 | -:20 | Ab5:6 D5 Eb5:4 E5 | G5:6 Db5 D5:4 Eb5 | F5:4 E5 Eb5 D5 Db5 | -:20', U)     # the same tune, small, high and upside down
    T.sec('B', five, box=box, trem=R(120) + M('Bb3+E4:20 | B3+F4:20', U), low=R(80) + M('Bb1:20 | A1:20 | Ab1:20 | G1:4 - F1:4! F1:4! F1:4!', U), run=M('-:20 | -:4 Bb3:1 B3 Db4 D4 -:12 | -:20 | -:2 F4:1 E4 D4 Db4 B3 Bb3 -:12 | -:12 Bb3:1 B3 Db4 D4 -:4 | -:12 E4:1 F4 G4 Ab4 -:4 | -:2 Bb3:1 B3 Db4 D4 E4 F4 -:2 E4:1 F4 G4 Ab4 Bb4 Ab4 -:4 | Bb3:1 B3 Db4 D4 E4 F4 G4 Ab4 Bb4 Ab4 G4 F4 E4 F4 G4 Ab4 Bb4 B4 Db5 D5', U),
          tap=D(160, knock='....................|x.x...............x.|....................|...........x.x.......|..x.x.........x.x...|x.x...x.x.....x.x...|x.x.x.x...x.x.x.x...|x.x.x.x.x.x.x.x.x.x.', rub='....................|....................|....................|............x.......|....................|....................|....................|....................', T='....................|....................|....................|....................|....................|....................|........x.x.x.x.x.x.|x.x.x.x.x.xxxxxxxxxx', swell='.' * 160) & D(160, thud='x...................|....................|x...................|....................|x...................|x...................|x.....x.....x.......|x.....x.....x...x...'))
    # panic: the hook loses its last beat and climbs by minor thirds
    U = 16; bit = M('Bb3:6 E4 Eb4:2 Db4 | C4:6 Gb4 F4:2 Eb4', U); hc = H('Bbdim Cdim Dbdim Ebdim Edim F#dim Gdim Adim Gb Cdim Bbdim F Gb F:8 Cdim:8 Adim7 F7', U)
    chase = bit + bit.t(3) + bit.t(6) + bit.t(9) + M('Bb4:6 E5 Eb5:2 Db5 | C5:6 Gb5 F5:2 Eb5 | Bb4:6 E5 G5:2 Gb5 | F5:12 E5:4 | Eb5:6 D5 Db5:4 | C5:6 B4 Bb4:4 | A4:4 C5 Eb5 Gb5 | F5:4! F5! F5! -', U).t(-0)
    T.sec('C', four, 1.16, chase=chase, creep=fig(hc, '0010201000102321', 'Bb2', U)[0:252] + R(4), run=fig(hc, '....0123....3210', 'Bb4', U)[0:252] + R(4), choir=pad(hc, 'C4', 'G4', 3)[0:252] + R(4), low=bass(hc, 'r.r.r.R.r.r.r.R.')[0:252] + R(4),
          tap=D(256, k='x.....x.....x...', s='....x.......x...', h='..x...x.x.x...xx', knock='.x.x....x.x.....') )
    U = 20; h2 = H('Bbdim Cdim Bbdim7 F', U)
    T.sec('', five, split=('D', 'Z', 80), chase=(hook[0:70] + R(10)).t(24) + R(80), lead=(hook[0:80] + M('-:20 | Bb2:6 E3 Eb3:4 Db3 | C3:6 E3 Eb3:4 Db3 | Bb2:8 -:12', U)), creep=fig(h2, '0010.0100.1200102010', 'Bb2', U)[0:70] + R(90), choir=pad(h2, 'Bb3', 'G4', 3)[0:70] + R(90), low=bass(h2, 'r.r.r.r.r.r.r.R.r.R.')[0:70] + R(90),
          run=fig(h2, '..0123......3210....', 'Bb4', U)[0:70] + R(10) + M('-:20 | -:6 Bb3:1 B3 Db4 D4 -:10 | -:6 F4:1 E4 D4 Db4 -:10 | -:20', U), tap=D(160, k='X.....x.....x...x...|X.....x.....x...x...|X.....x.....x...x...|X.....x.............|....................|....................|....................|....................', s='......x.....x...x...|......x.....x...x...|......x.....x...x...|......x.............|....................|....................|....................|....................', gong='X...................|....................|....................|....................|....................|....................|....................|....................', slap='....................|....................|....................|........X...........|....................|....................|....................|....................', knock='....................|....................|....................|....................|............x.x.....|....................|..x.x...............|............x.x...xx'))

# ==================================================================================================== Rimehorn: a horn over the gallop
def rimehorn():
    T = Tune('boss_rimehorn', 150); U = 12; six = [(12, (0, 6))]
    tune = M('B3:4 F#4:2 B4:6 | A4:4 F#4:2 D4:6 | E4:4 G4:2 F#4:4 E4:2 | F#4:12 | B3:4 F#4:2 B4:6 | A4:4 D5:2 C#5:6 | B4:4 G4:2 E4:4 G4:2 | F#4:12', U); more = M('D5:6 C#5:4 A4:2 | B4:6 F#4 | G4:4 A4:2 B4:4 C#5:2 | D5:6 A4 | B4:4 G4:2 E4:4 F#4:2 | G4:6 F#4:4 E4:2 | F#4:4 E4:2 C#4:6 | B3:12', U)
    ha = H('Bm D Em Bm Bm A Em F#m', U); hb = H('D Bm G D Em G F#m Bm', U); gal = '0-012-1-012-'; canter = 'r---r-5---r-'; hoof = dict(k='x...x.x...x.', h='..xx....xx..')
    T.sec('intro', six, lead=M('B3:4! F#4:2! B4:6! | A4:4! F#4:2! D4:6! | F#4:12 | -:12 | B3:4 F#4:2 B4:6 | C#5:12 | - | -', U), hit=M('B1+F#2+B2+F#3:4! -:20 | -:72', None), choir=M('B3+D4+F#4:12 | A3+D4+F#4 | B3+C#4+F#4:24 | B3+D4+F#4:12 | A3+C#4+E4 | G3+B3+E4 | A#3+C#4+F#4', U), ice=M('-:12 | -:12 | -:12 | B5:4 F#5:2 B4:6 | -:12 | - | - | -', U), gallop=R(48) + fig(H('Bm A Em F#', U), gal, 'F#3', U), low=M('B1:24 | B1:24', None) + bass(H('Bm A Em F#', U), canter),
          drums=D(96, BD='X...........|............|x...........|............|x...........|............|x...........|............', gong='X' + '.' * 95, cym='X' + '.' * 95, TIMP='X...........x' + '.' * 83, slap='X' + '.' * 95, T='.' * 84 + 'x.x.xxxxxxxx') & (R(48) + D(48, k='x...x.x...x.', r='..xx....xx..')))
    snow = fig(ha, '6-----5---4-', 'B4', U); snow2 = fig(hb, '6-----5---4-', 'B4', U)
    T.sec('A1', six, lead=tune, gallop=fig(ha, gal, 'F#3', U), ice=snow, low=bass(ha, canter), drums=D(96, **hoof) & land(96))
    T.sec('A2', six, lead=more, gallop=fig(hb, gal, 'F#3', U), ice=snow2, choir=pad(hb, 'A3', 'F#4', 3), low=bass(hb, canter), drums=D(96, **hoof, s='......x.....'))
    h1 = H('G A Bm F#m G A D A', U); h2 = H('G A Bm D Em F#m G F#', U)
    T.sec('B1', six, song=M('B4:9 A4:3 | C#5:9 B4:3 | D5:6 F#5 | E5:4 D5:2 C#5:6 | B4:9 A4:3 | C#5:6 E5 | D5:12 | C#5:12', U), gallop=fig(h1, gal, 'F#3', U), ice=fig(h1, '5.4.3.4.3.2.', 'B4', U), choir=pad(h1, 'A3', 'F#4', 3), low=bass(h1, 'r-----5-----'), drums=D(96, k='x.....x.....', h='..xx....xx..'))
    T.sec('B2', six, song=M('D5:9 C#5:3 | E5:9 D5:3 | F#5:6 B5 | A5:4 F#5:2 D5:6 | E5:4 G5:2 B5:6 | A5:4 F#5:2 C#5:6 | D5:6 B4 | A#4:12', U), gallop=fig(h2, gal, 'F#3', U), ice=fig(h2, '5.4.3.4.3.2.', 'B4', U), choir=pad(h2, 'A3', 'F#4', 3), low=bass(h2, canter), drums=D(96, k='x...x.x...x.', h='..xx....xx..', s='......x.....')[0:84] + D(12, T='x.x.xxxxxxxx'))
    # the white-out: everything stops but the lantern
    T.sec('S', six, .86, far=M('-:12 | B3:4 F#4:2 B4:18~ | -:12 | A4:4 F#4:2 D4:18 | -:12 | -:12'.replace('~', ''), U), choir=M('B3+C#4+F#4:36 | A3+D4+F#4:36 | F#3+B3+E4:12 | A3+C#4+E4:12', U), ice=M('F#6:6 C#6 | -:12 | B5:6 F#5 | A5:6 D6 | -:12 | F#5:6 A5 | G5:4 B5:2 E5:6 | -:12', U), glass=M('B4+F#5:36 | A4+D5:36 | -:24', U), low=M('B1:36 | F#1:36 | G1:12 | A1:12', U), drums=D(96, rub='x' + '.' * 95, T='.' * 78 + 'x.x.x.xxxxxxxxxxxx', swell='.' * 84 + '.' * 12))
    k = 3; hc1 = H('Dm F Gm Dm Dm C Bb A', U); hc2 = H('F Dm Bb F Gm Bb Am A', U); des = M('F5:12 | C5 | D5:6 Bb4 | A4:12 | D5 | E5 | F5:6 D5 | E5:12', U); des2 = M('A5:12 | F5 | D5 | C5 | Bb4:6 D5 | F5:12 | E5 | E5:6 C#5', U)
    T.sec('C1', six, 1.04, lead=tune.t(k)[0:72] + M('Bb4:4 D5:2 F5:4 D5:2 | E5:12', U), gallop=fig(hc1, '001210010121'.replace('001210010121', '0-012-1-0121'), 'A3', U), choir=des, mass=pad(hc1, 'A3', 'F4', 3), low=bass(hc1, 'r---r-R---r-'), ice=fig(hc1, '6.5.4.5.4.3.', 'A4', U), drums=D(96, b='x.....x.....', s='....x.....x.', h='..xx....xx..', cym='X' + '.' * 95))
    T.sec('C2', six, 1.04, lead=more.t(k)[0:72] + M('A4:4 G4:2 E4:6 | E4:4 A4:2 C#5:6', U), gallop=fig(hc2, '0-012-1-0121', 'A3', U), choir=des2, mass=pad(hc2, 'A3', 'F4', 3), low=bass(hc2, 'r---r-R---r-'), ice=fig(hc2, '6.5.4.5.4.3.', 'A4', U), drums=D(96, b='x.....x.....', s='....x.....x.', h='..xx....xx..', cym='X' + '.' * 47)[0:84] + D(12, T='x.x.x.xxxxxx', b='x.....x.....'))
    hd = H('Bm G Em Bm G A Em F#', U)
    T.sec('D', six, split=('D', 'D9', 84), lead=M('B3:4! F#4:2! B4:6! | A4:4 F#4:2 D4:6 | E4:4 G4:2 F#4:4 E4:2 | F#4:12 | B3:4! F#4:2! B4:6! | A4:4 D5:2 C#5:6 | B4:4 G4:2 E4:4 G4:2 | F#4:12', U), gallop=fig(hd, gal, 'F#3', U), choir=M('F#5:12 | D5 | E5:6 G5 | F#5:12 | G5 | E5 | E5:6 B4 | C#5:4 -:8', U), mass=pad(hd, 'A3', 'F#4', 3)[0:84] + R(12), ice=fig(hd, '6-----5---4-', 'B4', U), low=bass(hd, canter), drums=D(84, b='x.....x.....', s='......x.....', h='..xx....xx..', gong='X' + '.' * 83) + D(12, **hoof).v(.7))     # the last bar rides on alone, or the return would be a hole

# ==================================================================================================== Frostbound Sentinel: three three three three two two
# The fight is danced to this one: FrostboundSentinel.cs reads the clip's position in sixteenths of .0909091 s. So: 165, sixteen to the bar, no pace changes, first bar on the first sample (grid=1 in arrangements.py),
# and the guard, struck on 0 3 6 9 12 14 of every bar there is. Nobody may be louder than the guard between those steps.
def sentinel():
    T = Tune('boss_sentinel', 165); U = 16; dance = [(16, (0, 3, 6, 9, 12, 14))]; A = dance[0][1]; G = 'x..x..x..x..x.x.'
    tune = M('G4:3 D5:6 C5:3 Bb4:2 A4 | Bb4:6 G4:3 A4:3 F#4:2 D4 | G4:3 D5:6 F5:3 Eb5:2 D5 | C5:3 D5:13 | G4:3 D5:6 C5:3 Bb4:2 A4 | Bb4:3 Eb5:6 D5:3 C5:2 Bb4 | A4:3 C5:6 Bb4:3 A4:2 F#4 | G4:16', U)
    h = H('Gm Gm:9 D:7 Eb D Gm Eb D7 Gm', U)
    low4 = M('Bb3:6 Bb3:3 A3:3 G3:2 F#3 | G3:6 D4:3 F#4:3 D4:2 A3 | Bb3:6 G3:3 C4:3 Bb3:2 G3 | F#4:3 A4:13 | Bb3:6 Bb3:3 A3:3 G3:2 F#3 | G3:6 G4:3 F4:3 Eb4:2 D4 | F#4:6 A4:3 G4:3 F#4:2 D4 | Bb3:16', U)
    def guard(n, hard='X..x..X..x..X.x.', **more): return D(n, **{**dict(ten=hard, k=G, c=G, knock=G, tamb='x..o..o..o..o.o.'), **more})     # skin for the body, wood and jingles so that small speakers have it too
    st = 'G2+D3+G3+Bb3'; se = 'Eb2+Bb2+G3+Bb3'; sd = 'D2+A2+F#3+C4'; f = lambda c: f'{c}:3! {c}! {c}! {c}! {c}:2! {c}!'
    T.sec('intro', dance, stamp=M(f'{f(st)} | {st}:3! -:13 | {f(se)} | {sd}:3! -:13', U), lead=M('G4:3! D5:6! C5:3! Bb4:2! A4! | G4:6! D5:1 C5 Bb4 A4 Bb4 C5 D5 Eb5 F5 G5 | G4:3! D5:6! F5:3! Eb5:2! D5! | D5:3! A4:1 Bb4 C5 D5 Eb5 F#5 G5 A5 Bb5 C6 D6:3', U),
          low=M(f'{f("G1")} | G1:6! G1:3 G1 G1:2 G1 | {f("Eb1")} | D1:6! D1:3 D1 D1:2 D1', U).t(12), drums=guard(64, BD=G, slap='X' + '.' * 31, cym='X' + '.' * 31, s='.' * 48 + '...x.....x..x.x.'))
    T.sec('A1', dance, lead=tune, pluck=fig(h, '0..2..1..2..1.2.', 'G3', U), low=bass(h, 'r-.5-.r-.5-.r.5.'), drums=guard(128) & D(128, cym='o' + '.' * 127))
    T.sec('A2', dance, lead=tune, second=low4, pluck=fig(h, '0.12.10.12.12.1.', 'G3', U), low=bass(h, 'r-.5-.r-.5-.R.5.'), drums=guard(128))
    hb = H('Bb F Gm Eb Eb Cm D7 D', U)
    T.sec('B', dance, lead=M('D5:9 F5:7 | C5:9 A4:7 | Bb4:9 D5:7 | G4:16 | G5:9 F5:3 Eb5:4 | Eb5:6 C5:3 G5:7 | F#5:6 Eb5:3 C5:7 | A4:6 D5:10', U), reply=M('Bb3:9 D4:7 | A3:9 F4:7 | G3:9 Bb3:7 | G3:3 C4 Eb4 G4:7 | Eb4:9 Bb3:7 | C4:9 Eb4:7 | A3:6 C4:3 A3:7 | F#4:16', U), under=pad(hb, 'F3', 'D4', 3), pluck=fig(hb, '0.23.24.32.43.2.', 'Bb3', U), low=bass(hb, 'r-....r-....r.5.'), drums=guard(128))
    # they circle each other
    T.sec('S', dance, lead=M('-:16 | -:16 | C5:3 Bb4 A4 G4:7 | -:16 | -:16 | Eb5:3 D5 C5 Bb4:7 | A4:3 Bb4 C5 D5 Eb5:2 F#5 | A5:16!', U), pluck=M('G3:3 D4:6 C4:3 Bb3:2 A3 | -:16 | -:16 | G3:3 D4:6 F4:3 Eb4:2 D4 | -:16 | -:16 | D3:3 D3 D3 D3 D3:2 D3 | D3:3 A3 D4 F#4 A4:2 C5', U), low=M('G1:3 -:13 | -:16 | Eb2:3 -:13 | -:16 | C2:3 -:13 | -:16 | D2:3 D2 D2 D2 D2:2 D2 | D2:3 D2 D2 D2 D2:2 D2', U).t(12),
          drums=guard(96, hard=G) + guard(32, s='................|...x..x..x..x.x.', T='................|X..x..x..x..X.X.'))
    hc = H('Gm Gm:9 D:7 Eb D Gm Eb D7 Gm:12 E:4', U); war = dict(BD=G, k='x.....x.....x...', s='...x.....x....x.')     # no pickups: they were clearer than the steps they led to
    fire = M('G4:1 Bb4 D5 G5 D5 Bb4 D5 G5 D5 C5 D5 Eb5 D5 C5 Bb4 A4 | Bb4 D5 G5 D5 Bb4 D5 G4 Bb4 D5 A4 D5 F#5 D5 A4 F#4 A4 | G4 Bb4 Eb5 G5 Eb5 Bb4 G4 Bb4 Eb5 F5 Eb5 D5 Eb5 G5 D5 Bb4 | F#5 D5 A4 D5 A4 F#4 A4 D5 F#5 A5 F#5 D5 E5 F#5 G5 A5 | Bb5 G5 D5 G5 D5 Bb4 D5 G5 Bb5 A5 G5 F#5 G5 D5 Bb4 D5 | Eb5 G5 Bb5 G5 Eb5 Bb4 Eb5 G5 Bb5 D5 F5 Bb5 C5 Eb5 Bb4 Eb5 | F#5 A5 C6 A5 F#5 D5 C5 D5 F#5 Bb5 A5 G5 A5 F#5 D5 C5', U)
    T.sec('C', dance, fire=(fire + M('Bb4:1 D5 G5 Bb5 G5 D5 Bb4 D5 G5 Bb5 G5 D5 G#5 B5 D6 B5', U)).accents(U, A), stamp=chop(hc, 'X..x..x.........', 'G3', 'D4')[0:64] + R(64), tuneb=R(64) + tune[64:112] + M('G4:12 -:4', U), drive=fig(hc, '0.10.20.10.20.1.', 'D3', U), low=bass(hc, 'r..r..r..r..R.r.'), drums=guard(128, **war))
    ha = H('Am Am:9 E:7 F E Am F E7 Am', U)
    T.sec('D1', dance, tuneb=tune.t(2), fire=(fire.t(2) + M('C5:1 E5 A5 C6 A5 E5 C5 E5 A5 C6 B5 A5 G5 A5 B5 C6', U)).accents(U, A), mass=pad(ha, 'A3', 'F4', 3), drive=fig(ha, '0.10.20.10.20.1.', 'E3', U), low=bass(ha, 'r..r..r..r..R.r.'), drums=guard(128, **war, cym='X' + '.' * 127))
    hz = H('F G Am Am F E D D7', U)
    T.sec('D2', dance, tuneb=M(f'A4:3 E5:6 D5:3 C5:2 B4 | B4:6 G4:3 A4:3 B4:2 D5 | C5:3 E5:6 A5:3 G5:2 E5 | E5:16 | A4:3 E5:6 G5:3 F5:2 E5 | E5:3 G#5:6 F5:3 E5:2 D5 | F#5:6 D5:3 F#5:3 G5:2 A5 | {f("D5")}', U),
          fire=M('A4:1 C5 F5 C5 F5 A5 F5 C5 A4 D5 F5 A5 C5 E5 D5 G5 | B4 D5 G5 D5 G5 B5 G5 D5 B4 D5 G5 B5 D5 G5 B5 D5 | C5 E5 A5 E5 A5 C6 A5 E5 C5 E5 A5 C6 B5 G5 C6 A5 | A5 G5 E5 C5 E5 G5 A5 E5 C5 A4 C5 E5 A5 B5 C6 D6 | C6 A5 F5 A5 F5 C5 F5 A5 C6 G5 A5 C6 F5 A5 E5 A5 | G#5 B5 E5 B5 G#5 E5 G#5 B5 E5 D5 F5 B5 E5 G#5 D5 G#5 | A5 F#5 D5 F#5 A5 D6 A5 F#5 D5 F#5 A5 D6 B5 D6 C6 A5 | D6:3 D6 D6 D6 D6:2 D6', U).accents(U, A), mass=pad(hz, 'A3', 'F4', 3), drive=fig(hz, '0.10.20.10.20.1.', 'D3', U), low=bass(hz, 'r..r..r..r..R.r.'), drums=guard(112, **war, cym='X' + '.' * 111) + guard(16, s=G, b=G))
    # the guard goes up again: down from the height to where the viola waits
    he = H('Gm Eb Cm D7', U)
    T.sec('E', dance, lead=M('G5:9 F5:3 Eb5:2 D5 | Eb5:9 D5:3 C5:2 Bb4 | C5:9 Bb4:3 A4:2 G4 | F#4:16', U), second=M('Bb4:16 | G4:16 | Eb4:16 | -:3 D4:3 Eb4 D4 C4:2 A3', U), mass=pad(he, 'F3', 'D4', 3)[0:32] + R(32), pluck=fig(he, '0..2..1..2..1.2.', 'G3', U), low=bass(he, 'r-.5-.r-.5-.r.5.'), drums=guard(64, cym='X' + '.' * 63))

# ==================================================================================================== Archivist Quill: a waltz that will not stay written
def quill():
    T = Tune('boss_quill', 186); U = 12; three = [(12, (0, 4, 8))]
    a = M('G5:2 F#5 G5 Ab5 G5:4 | C6:4 Eb5:8 | F5:2 E5 F5 G5 F5:4 | B5:4 D5:8 | Eb5:2 D5 Eb5 F5 G5:4 | Ab5:4 C6 Ab5 | G5:4 F5:2 Eb5 D5:4 | C5:8 -:4', U); b = M('G5:2 F#5 G5 Ab5 G5:4 | C6:4 Eb5:8 | F5:2 E5 F5 G5 F5:4 | B5:4 D5:8 | Eb5:2 D5 Eb5 F5 G5:4 | Ab5:4 F5 D5 | B4:4 D5:2 F5 Ab5:4 | G5:4! -:8', U)
    ha = H('Cm Cm G7 G7 Cm Ab G7 Cm', U); hb = H('Cm Cm G7 G7 Cm Fm G7 G7', U); um = 'r---........'; pah = '....x-..x-..'
    def wal(h): return dict(um=bass(h, um, 'G1'), pah=chop(h, pah, 'C4', 'Ab4'))
    T.sec('intro', three, lead=M('C6:4! C6! C6! | Ab5:1! G5 F5 Eb5 D5 C5 B4 Ab4 G4 F4 Eb4 D4 | C4:12! | -:12 | G5:2 F#5 G5 Ab5 G5:4 | -:12 | G5:2 F#5 G5 Ab5 G5:4 | -:12', U), wind=M('Eb5:4! Eb5! Eb5! | -:12 | -:12 | - | - | G5:2 F#5 G5 Ab5 G5:4 | -:12 | G4:2 B4 D5 F5 Ab5 B5', U), hit=M('C2+G2+C3+Eb3:4! C2+G2+C3+Eb3! C2+G2+C3+Eb3! | -:24 | -:60', U),
          um=M('C2:4! C2! C2! | -:12 | C2:12! | -:12 | C2:4 -:8 | C2:4 -:8 | B1:4 -:8 | G1:4 -:8', U), pah=R(48) + chop(H('Cm Cm G7 G7', U), pah, 'C4', 'Ab4'), drums=D(96, BD='X...X...X...|............|X...........|............|x...........|x...........|x...........|x...........', cym='X' + '.' * 95, knock='.' * 36 + 'o...o...o...' + '....o...o...' * 4, scratch='.' * 24 + 'x' + '.' * 71))
    T.sec('A1', three, lead=a, **wal(ha), drums=D(96, thud='x...........', tamb='....o...o...'))
    T.sec('A2', three, lead=b, wind=M('-:24 | -:8 F5:2 G5 | D5:4 B4 G4 | -:12 | -:4 C5 Eb5 | -:12 | -:12', U), **{k: v for k, v in wal(hb).items()}, drums=D(96, thud='x...........', tamb='....x...x...', knock='............|..........o.'))
    T.sec('X1', [(8, (0, 4)), (12, (0, 4, 8))], wild=M('F#5:1! F5 E5 D#5 D5 C#5 C5 B4 | -:4 G#4:2 B#4 D#5 F#5', None), drums=D(20, scratch='x...................', ratch='x...................', slap='........o...........', BD='........X...........'))
    hc = H('C#m A F#m G# C#m E D G#', U); hd = H('C#m A F#m G#7 E D G#7 C#m', U)
    T.sec('B1', three, song=M('E5:8 D#5:4 | C#5:8 A4:4 | A4:4 C#5 F#5 | D#5:12 | E5:8 F#5:4 | G#5:8 B4:4 | A5:4 F#5 D5 | B#4:12', U), scrib=fig(hc, '........3456', 'C#4', U), um=bass(hc, um, 'G#1'), pah=chop(hc, pah, 'C#4', 'A4'), drums=D(96, thud='x...........', tri='....o...o...'))
    T.sec('B2', three, song=M('E5:8 D#5:4 | C#5:8 E5:4 | F#5:4 A5 C#6 | B#5:8 G#5:4 | G#5:8 E5:4 | F#5:4 D5 A4 | G#4:4 B#4 D#5 | C#5:12', U), scrib=fig(hd, '..23456765..', 'C#4', U), low2=M('C#4:12 | C#4 | A3 | D#4:8 F#4:4 | E4:8 B3:4 | A3:12 | B#3 | C#4', U), um=bass(hd, um, 'G#1'), pah=chop(hd, pah, 'C#4', 'A4'), drums=D(96, thud='x...........', tamb='....x...x...'))
    T.sec('X2', [(8, (0, 4))], wild=M('C#6:1! C6 B5 Bb5 A5 Ab5 G5 F#5', None), drums=D(8, scratch='x.......', slap='o.......'))
    he = H('Am Am E7 E7 Am F E7 E7', U)
    T.sec('C', three, .84, wrong=a.t(-27)[0:84] + M('G#2:4 B2 D3', U), pah=chop(he, '....x...x...', 'A3', 'F4'), um=bass(he, 'r-..........', 'G1'), wind=M('-:12 | -:8 C6:2 B5 | -:12 | -:8 B5:2 G#5 | -:12 | -:8 C6:2 A5 | -:12 | -:12', U), drums=D(96, knock='o...o...o...', guiro='............|........x...'))
    # rewritten four times, a semitone higher each time, and each time the last beat is crossed out
    cut = a[0:44]; hx = H('Cm Cm G7 G7:8', U); alter = [(12, (0, 4, 8))] * 3 + [(8, (0, 4))]
    def shift(h, k): return [(q, d, [(p + k) % 12 for p in c], (r + k) % 12) for q, d, c, r in h]
    for k, nm in enumerate(('R1', 'R2', 'R3', 'R4')):
        hk = shift(hx, k); x = dict(lead=cut.t(k), um=bass(hk, um, 'G1'), pah=chop(hk, pah, 'C4', 'Bb4'))
        if k: x['wind'] = cut.t(k)
        if k > 1: x['drive'] = fig(hk, '0.1.2.1.2.1.', 'G3', U)
        T.sec(nm, alter, 1 + .05 * k, **x, drums=D(44, thud='x...........' * 3 + 'x.......', tamb='....x...x...' * 3 + '....x...', scratch='.' * 40 + 'x...', slap='.' * 40 + 'o...') if k < 2 else D(44, k='x...........' * 3 + 'x.......', s='....x...x...' * 3 + '....x...', scratch='.' * 40 + 'x...', slap='.' * 40 + 'o...'))
    T.sec('X3', three, 1.15, lead=M('G4:1 A4 B4 C5 D5 E5 F5 G5 F5 E5 D5 C5 | B4 C5 D5 E5 F5 G5 Ab5 Bb5 Ab5 G5 F5 E5 | D5 E5 F5 G5 Ab5 Bb5 B5 C6 D6 C6 B5 Ab5 | G5:4! G5! -', U), um=M('G1:12 | G1 | G1 | G1:4! G1! -', U), pah=R(24) + M('F4+B4+D5:4 F4+B4+D5 F4+B4+D5 | F4+B4+D5! F4+B4+D5! -', U), drums=D(48, T='x...........|x.....x.....|x...x...x...|x...x.......', s='............|............|....x...x.x.|xxxxxxxx....', swell='.' * 48))
    big = dict(b='x...........', s='....x...x...', tamb='....x...x...')
    T.sec('E1', three, 1.06, lead=a, wind=a, slow=M('Eb4:12 | G4:8 Eb4:4 | D4:12 | F4:8 D4:4 | C4:12 | Eb4:8 C4:4 | B3:8 D4:4 | C4:12', U), drive=fig(ha, '0.1.2.1.2.1.', 'G3', U), choir=pad(ha, 'B3', 'Ab4', 3), um=bass(ha, 'r---5---5---', 'G1'), drums=D(96, **big, cym='X' + '.' * 95))
    he2 = H('Cm Cm Db G7 Cm Fm G7 Cm', U)
    T.sec('E2', three, 1.06, lead=M('G5:2 F#5 G5 Ab5 G5:4 | C6:4 Eb5:8 | F5:2 E5 F5 G5 Ab5:4 | B5:4 D5:8 | Eb5:2 D5 Eb5 F5 G5:4 | Ab5:4 C6 F5 | G5:4 D5:2 F5 B4:4 | C5:4! C6! -', U), wind=M('G5:2 F#5 G5 Ab5 G5:4 | C6:4 Eb5:8 | F5:2 E5 F5 G5 Ab5:4 | B5:4 D5:8 | Eb5:2 D5 Eb5 F5 G5:4 | Ab5:4 C6 F5 | G5:4 D5:2 F5 B4:4 | C5:4! C6! -', U), slow=M('Eb4:12 | C4:8 G4:4 | F4:8 Ab4:4 | G4:12 | C5:8 G4:4 | F4:8 Ab4:4 | G4:4 F4 D4 | Eb4:8 -:4', U), drive=fig(he2, '0.1.2.1.2.1.', 'G3', U)[0:92] + R(4), choir=pad(he2, 'B3', 'Ab4', 3)[0:92] + R(4), um=bass(he2, 'r---5---5---', 'G1'), drums=D(96, **big))
    T.sec('Z', three, 1.0, lead=M('G5:2 F#5 G5 Ab5 G5:4 | -:12 | F#5:2 F5 F#5 G5 F#5:4 | -:12', U), wind=M('-:12 | G4:2 F#4 G4 Ab4 G4:4 | -:12 | F5:2 E5 F5 G5 Ab5 B5', U), um=M('C2:4 -:8 | C2:4 -:8 | B1:4 -:8 | G1:4 -:8', U), pah=chop(H('Cm Cm G7 G7', U), pah, 'C4', 'Ab4'), drums=D(48, thud='x...........', knock='....o...o...', scratch='.' * 24 + 'x' + '.' * 23))

# ==================================================================================================== Vitrius: the hammer and the heat
def vitrius():
    T = Tune('boss_vitrius', 104); U = 16; four = [(16, (0, 4, 8, 12))]
    tune = M('F3:4! F3:2 Ab3 Gb3:4 F3 | C4:6 Bb3:2 Ab3:4 - | F3:4! F3:2 Ab3 Gb3:4 F3 | Eb3:6 E3:2 F3:4 - | F3:4! Ab3:2 C4 Db4:4 C4 | Eb4:6 Db4:2 C4:4 - | Db4:4 C4:2 Bb3 Ab3:4 Gb3 | F3:12 -:4', U)
    h = H('Fm Ab Fm Eb:8 Fm:8 Db Ab Gb Fm', U); forge = dict(k='x..x..x...x.....', anv='....x.......x..x', brk='..x...x...x...x.')
    heat = '4321432143214321'; men = M('-:28 F3+C4:2! F3+C4:2! | -:28 F3+C4:2! F3+C4:2! | -:28 Ab3+Eb4:2! Ab3+Eb4:2! | -:28 F3+C4:2! F3+C4:2!', None)
    T.sec('intro', four, lead=M('F3:6! F3! F3:4! | F3:16! | -:16 | -:16', U), hit=M('F1+C2+F2+C3:6! F1+C2+F2+C3! F1+C2+F2+C3:4! | F1+C2+F2+C3:4! -:12 | -:32', U), glow=R(32) + fig(H('Fm Gb', U), '2.1.3.2.4.3.5.4.', 'F4', U), glass=R(24) + M('F4+C5:8 | F4+Ab4+C5:16 | Gb4+Bb4+C5:16', None), low=M('F1:6! F1! F1:4! | F1:16! | F1:16 | Gb1:16', U), drums=D(64, BD='X.....X.....X...|X...............|................|................', anv='X.....X.....X...|X...............|....x.......x...|....x..x....x.xx', brk='X.....X.....X...|X...............|................|..x...x...x...x.', rub='................|x...............|................|................', k='................|................|x.........x.....|x..x..x...x.....', gong='X' + '.' * 63))
    T.sec('A1', four, lead=tune, heat=fig(h, heat, 'F4', U), low=bass(h, 'r--r--r---r-r-5-'), men=men, drums=D(128, **forge) & land(128))
    T.sec('A2', four, lead=tune, bright=M('C4:8 Bb3:4 Ab3 | Eb4:8 -:8 | C4:8 Db4:4 C4 | Bb3:8 Ab3:4 - | Db4:4 F4 Ab4:4 F4 | Ab4:6 Bb4:2 Ab4:4 - | Gb4:4 Eb4:2 Db4 C4:4 Bb3 | Ab3:12 -:4', U), heat=fig(h, '4354324343543243', 'F4', U), grind=fig(h, '0.00.00.00.01.0.', 'F3', U), low=bass(h, 'r--r--r---r-r-5-'), men=men, drums=D(128, **forge, s='....x.......x...'))
    hb = H('DbM7 Eb/Db Cm7 Fm DbM7 Eb GbM7 C7', U)
    T.sec('B', four, .94, melt=M('F4:6 G4:2 Ab4:8 | Bb4:6 Ab4:2 G4:8 | Eb4:6 F4:2 G4:8 | C5:4 Ab4:12 | F4:6 G4:2 Ab4:4 C5 | Eb5:6 Db5:2 Bb4:8 | Db5:6 Bb4:2 F4:8 | E4:8 G4:4 Bb4', U), heat=fig(hb, '3.2.4.3.5.4.3.2.', 'F4', U), glass=pad(hb, 'C4', 'C5', 3), under=pad(hb, 'F3', 'C4', 2), low=bass(hb, 'r---------------'), drums=D(128, tri='....o.......o...', thud='x.........x.....')[0:112] + D(16, T='x...x...x.x.xxxx', anv='....x...x...x.xx'))
    top = M('F3:4! F3:2 Ab3 Gb3:4 F3 | C4:6 Bb3:2 Ab3:4 C4 | F4:4! F4:2 Ab4 Gb4:4 F4 | Eb4:6 E4:2 F4:8 | F4:4 Ab4:2 C5 Db5:4 C5 | Eb5:6 Db5:2 C5:4 Ab4 | Db5:4 C5:2 Bb4 Ab4:4 Gb4 | E4:4 G4 Bb4 Db5', U); hc = H('Fm Ab Fm Eb:8 Fm:8 Db Ab Gb C7b9', U)
    T.sec('C', four, 1.12, lead=top[0:32] + R(96), top=R(32) + top[32:128], chase=R(8) + M('F3:4 F3:2 Ab3 Gb3:4 F3 C4:6 Bb3:2 Ab3:4 - Ab3 F3:2 Ab3 G3:4 Eb3 F3:8 F3 F3:4 Ab3:2 Ab3 F3:4 Ab3 Ab3:6 Bb3:2 Bb3:4 - Bb3:4 Ab3:2 Gb3 Db3:4 Db3 C3:4 E3', None), grind=fig(hc, '0010012000100121', 'F3', U), choir=pad(hc, 'G3', 'F4', 3), low=bass(hc, 'r.rrr.R.r.rrr.R.'), heat=fig(hc, '4354324354324345', 'F4', U), drums=D(128, k='x..x..x.x..x..x.', s='....x.......x...', anv='..x...x...x...xx', brk='x...x...x...x...'))
    hd = H('Fm Db Gb Fm:8 C7:8', U)
    T.sec('D', four, 1.12, lead=M('F4:4! F4:2 Ab4 Gb4:4 F4 | F5:6! Eb5:2 Db5:4 Ab4 | Db5:4! C5:2 Bb4 Ab4:4 Gb4 | F4:4! F4! E4:2! E4! -:4', U), chase=M('C4:8 Bb3:4 Ab3 | Ab3:8 F3 | Bb3:8 Db4:4 Bb3 | Ab3:4! Ab3! Bb3:2! Bb3! -:4', U), grind=fig(hd, '0010012000100121', 'F3', U)[0:60] + R(4), choir=pad(hd, 'G3', 'F4', 3)[0:60] + R(4), low=bass(hd, 'r.rrr.R.r.rrr.R.')[0:60] + R(4), heat=fig(hd, '4354324354324345', 'F4', U)[0:60] + R(4), drums=D(48, k='x..x..x.x..x..x.', s='....x.......x...', anv='..x...x...x...xx', brk='x...x...x...x...') + D(16, BD='X...X...X.X.....', anv='X...X...X.X.....', brk='X...X...X.X.....', slap='..........X.....'))

# ==================================================================================================== Prism Warden: a tune and its reflection
def prismwarden():
    T = Tune('boss_prismwarden', 140); U = 16; pal = [(16, (0, 6, 10))]; ax = midi('B4')      # B dorian reads the same upside down about B; the bar, 3+2+3, reads the same backwards
    tune = M('B4:3 D5 F#5:4 E5:3 C#5 | B4:16 | F#5:3 A5 C#6:4 B5:3 A5 | E5:16 | D5:3 F#5 A5:4 F#5:3 E5 | E5:16 | D5:3 C#5 B4:4 D5:3 C#5 | B4:16', U); h = H('Bm E F#m A D C#m Bm E', U)
    late = R(16) + tune.mirror(ax) + tune.mirror(ax); refl = P([[a, b, c, d] for a, b, c, d in late.e], late.n); first, second = refl[0:128], refl[128:256]
    pa = '0123432112343210'; tick = dict(k='x.....x...x.....', h='..x.x...x...x.x.', c='......x.........')
    T.sec('intro', pal, wall=M('B2+F#3+B3+F#4:28! -:4 | E3+B3+E4+G#4:16 | F#3+B3+C#4+F#4:16', U), burst=M('B6:1! A6 F#6 E6 D6 C#6 B5 A5 F#5 E5 D5 C#5 B4:4 | -:16 | B4:1 C#5 D5 E5 F#5 A5 B5 C#6 D6 E6 F#6 A6 B6:4 | -:16', U), burst2=M('B3:1! C#4 E4 F#4 G#4 A4 B4 C#5 E5 F#5 G#5 A5 B5:4 | -:16 | B5:1 A5 G#5 F#5 E5 C#5 B4 A4 G#4 F#4 E4 C#4 B3:4 | -:16', U), hit=M('B1+F#2+B2+F#3:4! -:60', None), low=M('B1:28! -:4 | E1:16 | F#1:16', None).t(12), drums=D(64, BD='X' + '.' * 63, crash='X' + '.' * 63, gong='X' + '.' * 63, tri='................|....x.....x.....|................|....x.....x.....', c='.' * 48 + 'x.....x...x..xxx'))
    T.sec('A1', pal, lead=tune, mirror=first, mote=fig(h, pa, 'B3', U), low=bass(h, 'r-....5...r-....'), drums=D(128, thud='x.....x...x.....', tri='......o.........') & land(128))
    T.sec('A2', pal, lead=tune, mirror=second, mote=fig(h, pa, 'B3', U), choir=pad(h, 'A3', 'F#4', 3), pulse=fig(h, '0.00.01.2.10.00.', 'E3', U), low=bass(h, 'r-..r-5-..r-..r-'), drums=D(128, **tick))
    slow = tune[0:64].slow(2); hb = H('Bm:32 E:32 F#m:32 A:32', U); sl = (R(32) + slow.mirror(ax))[0:128]
    T.sec('B', pal, .96, aug=slow, aug2=sl, pipes=pad(hb, 'E3', 'B3', 3), glow=fig(hb, '0.2.4.5.6.5.4.2.', 'B3', U), low=bass(hb, 'r' + '-' * 31), choir=R(64) + pad(H('F#m:32 A:32', U), 'A3', 'F#4', 3), drums=D(128, tri='................|......o.........')[0:112] + D(16, T='x.....x...x.x.xx', swell='................'))
    # every colour takes one bar, right way up or upside down
    m1 = tune[0:16]; m2 = m1.mirror(ax); m3 = tune[32:48]; m4 = m3.mirror(ax); m5 = tune[64:80]; m6 = m5.mirror(ax); m7 = tune[96:112]; m8 = m7.mirror(ax)
    row = [m1, m2, m3, m4, m5, m6, m7, m8]; who = ['c1', 'c2', 'c3', 'c4', 'c1', 'c2', 'c3', 'c4']; tr = {k: P([], 0) for k in ('c1', 'c2', 'c3', 'c4')}
    for i in range(8):
        for k in tr: tr[k] = tr[k] + (row[i] if who[i] == k else row[i - 1][0:16] and P([[0, 6, [row[i - 1].e[-1][2][0]], .55]], 16) if who[i - 1] == k and i % 4 == 0 and False else R(16))
    T.sec('C', pal, 1.04, **tr, pulse=fig(h, '0.00102.02010010', 'E3', U), low=bass(h, 'r.r.r.R...r.r.R.'), pipes=pad(h, 'E3', 'B3', 3), drums=D(128, k='x.....x...x.....', s='......x.......x.', h='..x.x...x.x.x.xx', tamb='x.....x...x.....'))
    T.sec('D1', pal, 1.06, lead=tune, mirror=first, wall=pad(h, 'E3', 'B4', 4), pulse=fig(h, '0010202010201001', 'E3', U), mote=fig(h, pa, 'B4', U), low=bass(h, 'r.r.r.R.r.r.r.R.'), drums=D(128, b='x.....x...x.....', s='......x.......x.', h='..x.x...x.x.x.xx', crash='X' + '.' * 127))
    hz = H('Bm E F#m A D C#m G F#', U); fin = M('B4:3 D5 F#5:4 E5:3 C#5 | B4:16 | F#5:3 A5 C#6:4 B5:3 A5 | E5:16 | F#5:3 A5 D6:4 C#6:3 A5 | G#5:16 | B5:3 A5 G5:4 A5:3 B5 | A#5:6! F#5:4! C#5:6!', U)
    T.sec('D2', pal, 1.06, lead=fin, mirror=second[0:16] + first[16:80] + M('G#4:3 E4 B3:4 C#4:3 E4 | D4:3 E4 G4:4 E4:3 D4 | C#4:6! F#4:4! A#4:6!', U), choir=M('F#5:16 | E5 | C#5 | E5 | F#5 | E5 | D5 | C#5', U), wall=pad(hz, 'E3', 'B4', 4), pulse=fig(hz, '0010202010201001', 'E3', U), mote=fig(hz, pa, 'B4', U), low=bass(hz, 'r.r.r.R.r.r.r.R.'), drums=D(112, b='x.....x...x.....', s='......x.......x.', h='..x.x...x.x.x.xx') + D(16, BD='X.....X...X.....', s='x.....x...x.x.xx', cym='X...............'))

# ==================================================================================================== Glint Hoarder: a crocodile counts its money
def hoarder():
    T = Tune('boss_hoarder', 104, .16); U = 16; four = [(16, (0, 4, 8, 12))]
    tune = M('C3:4! G3:3 Ab3:1 G3:4 E3 | F3:2 E3 Db3:4 C3 - | C3:4! G3:3 Ab3:1 Bb3:4 G3 | Ab3:2 G3 F3:4 E3:2 F3 G3:4 | C4:4! Bb3:3 Ab3:1 G3:4 E3 | F3:2 G3 Ab3:4 G3 - | F3:4 E3:3 Db3:1 C3:2 Db3 E3:4 | C3:8 -:8', U); h = H('C Db:8 C:8 C Fm:8 C:8 C Fm:8 C:8 Db:8 C:8 C', U)
    flick = M('-:16 | -:12 C5:1 Db5 E5 G5 | -:16 | -:16 | -:16 | -:12 G5:1 E5 Db5 C5 | -:16 | -:8 C6:1 Bb5 Ab5 G5 F5 E5 Db5 C5', U); stomp = dict(k='x......xx.......', s='....x.......x...', tamb='....x..x....x.x.'); coin = dict(trim='..............x.', fing='............o...', sleigh='......o.........')
    T.sec('intro', four, lead=M('C3:14! -:2 | -:16 | Db3:4! E3:3 F3:1 G3:8! | Ab3:2 G3 F3 E3 Db3:4 C3', U), hit=M('C2+G2+C3+E3:4! -:4 C2+G2+C3+E3:4! -:4 | -:16 | Db2+Ab2+F3:4! -:12 | -:16', U), dan=M('-:8 C6:1 Bb5 Ab5 G5 F5 E5 Db5 C5 | -:4 C5:1 E5 G5 C6 -:8 | -:16 | -:8 C5:1 Db5 E5 F5 G5 Ab5 Bb5 C6', U), low=M('C2:6! -:2 C2:6! -:2 | -:16 | Db2:6! -:10 | Db2:8 C2:8', U), drums=D(64, BD='X.......X.......|................|X.......x.......|x......xx.......', slap='o.......o.......|................|o...............|................', belt='X...............|........x.......|................|................', trim='................|x.x..x..x.xx.x..|................|..x.x..x..x.....', fing='................|....x......x....|................|................', s='................|................|....x.......x...|....x.......x.xx', gong='X' + '.' * 63))
    strum = fig(h, '..2...3...2.4.3.', 'G3', U)
    T.sec('A1', four, lead=tune, dan=flick, strum=strum, low=bass(h, 'r-....r-r---5---', 'G1'), drums=D(128, **stomp, **coin) & land(128))
    T.sec('A2', four, lead=tune, dan=flick, strum=strum, brag=M('G4:4 -:4 E4:4 G4 | Ab4:2 G4 F4:4 E4 - | G4:4 -:4 D5:4 Bb4 | C5:2 Bb4 Ab4:4 G4:2 F4 E4:4 | G4:4 G4:3 F4:1 E4:4 C5 | Ab4:2 Bb4 C5:4 Bb4 - | Ab4:4 G4:3 F4:1 E4:2 F4 G4:4 | E4:8 -:8', U), grind=fig(h, '0..0..0.0..0..1.', 'G3', U), low=bass(h, 'r-....r-r---5---', 'G1'), drums=D(128, **stomp, **coin, h='..x...x...x...xx'))
    hb = H('Fm Fm C C Db Db C C', U)
    T.sec('B', four, .94, zither=M('F5:3 G5:1 Ab5:4 G5:2 F5 C5:4 | F5:2 Ab5 C6:4 Bb5:2 Ab5 F5:4 | G5:3 Ab5:1 G5:2 F5 E5:4 C5 | E5:2 F5 G5:8 -:4 | Db5:3 F5:1 Ab5:4 G5:2 F5 Db5:4 | F5:2 E5 Db5:4 F5 Db5 | E5:2 F5 G5 Bb5 G5 F5 E5 Db5 | C5:8 -:8', U), grunt=M('-:16 | -:12 C3:2 Db3 | -:16 | -:12 G3:2 E3 | -:16 | -:12 Ab2:2 A2 | -:16 | -:8 C3:2 Db3 E3 G3', U), under=pad(hb, 'G3', 'E4', 3), low=bass(hb, 'r-......r-..5-..', 'G1'), drums=D(128, o='x......x..x.....', x='..x.x...x...x.x.', trim='....x..x......x.', fing='............x...', sleigh='x...............')[0:112] + D(16, belt='x...............', trim='x.x.x.x.xxxxxxxx', T='........x.x.xxxx'))
    # it grabs: the head of the tune over and over, each time from a little higher
    g = lambda a, b, c: M(f'{a}:4! {b}:3 {c}:1', None); hc = H('C C Db Db C C Fm Fm C C Db Db C:16 G5:12 C5:4', 8); grab = g('C3', 'G3', 'Ab3') + g('C3', 'G3', 'Bb3') + g('Db3', 'Ab3', 'Bb3') + g('Db3', 'Ab3', 'C4') + g('E3', 'G3', 'Ab3') + g('E3', 'Bb3', 'C4') + g('F3', 'C4', 'Db4') + g('F3', 'C4', 'Eb4') + g('G3', 'C4', 'Db4') + g('G3', 'C4', 'E4') + g('Ab3', 'Db4', 'E4') + g('Ab3', 'Db4', 'F4') + M('G4:2 F4 E4 Db4 C4 Bb3 Ab3 G3 | F3 E3 Db3 C3 -:8', U)
    T.sec('C', four, 1.12, grab=grab, dan=fig(hc, '..23..34..45..32', 'C5', U)[0:104] + R(24), grind=fig(hc, '0010010000100101', 'G3', U)[0:104] + R(24), low=bass(hc, 'r.r...r.r.r...r.', 'G1')[0:104] + R(24), drums=D(96, k='x...x...x...x...', s='....x.......x...', h='..xx..xx..xx..xx', tamb='x.x.x.x.x.x.x.x.') + D(32, trim='x.x.x.x.x.x.x.x.|x.xx....x....x..', k='x.......x.......|x...............'))
    T.sec('D', four, 1.02, boast=tune[0:112].t(12) + M('C4:4! C4! C4! -', U), brag=M('E4:8 E4:4 G4 | Ab4:2 G4 F4:4 E4 - | E4:8 G4:4 Bb4 | C5:2 Bb4 Ab4:4 G4:2 Ab4 Bb4:4 | E5:8 E5:4 C5 | Ab4:2 Bb4 C5:4 Bb4 - | Ab4:4 G4:3 F4:1 E4:2 F4 G4:4 | E4:4! E4! E4! -', U), dan=flick, grind=fig(h, '0010010010100101', 'G3', U)[0:112] + R(16), choir=pad(h, 'G3', 'F4', 3)[0:112] + M('G3+C4+E4:2! -:2 G3+C4+E4:2! -:2 G3+C4+E4:2! -:6', None), low=bass(h, 'r.r...r.r-r-5-5.', 'G1')[0:112] + M('C2:4! C2! C2! -', None), drums=D(112, b='x.......x.......', k='......x...x.....', s='....x.......x...', tamb='..x.x.x...x.x.x.', trim='..............x.', h='..x...x...x...xx', cym='X' + '.' * 111) + D(16, BD='X...X...X.......', slap='o...o...o.......', belt='........x.......'))

# ==================================================================================================== Stinger Court: three small persons of importance
def stinger():
    T = Tune('boss_stingercourt', 144); U = 16; two = [(16, (0, 4, 8, 12))]
    a1 = M('Bb4:3! B4:1 C5:2 Eb5 D5 C5 Bb4:4', U); a2 = M('Eb5:3! E5:1 F5:2 Ab5 G5 F5 Eb5:4', U); a3 = M('G5:2! Gb5 F5 E5 F5:3 G5:1 Ab5:4', U); b1 = M('C5:3! C#5:1 D5:2 F5 Eb5 D5 C5:4', U); b2 = M('F5:3! F#5:1 G5:2 Bb5 Ab5 G5 F5:4', U); b3 = M('Ab5:2! G5 Gb5 F5 E5 F5 D5:4', U); r = R(16)
    end1 = M('Bb4:2 C5 D5 F5 Eb5:4 -', U); end2 = M('D5:2 Eb5 F5 Ab5 G5:4 -', U); end3 = M('F4:2 Ab4 Bb4 D5 Bb4:4 -', U); fin1 = M('Eb5:4 Bb4 Eb5 -', U); fin2 = M('G5:4 D5 G5 -', U); fin3 = M('Bb4:4 F4 Bb4 -', U)
    h = H('Eb Ab Bb7 Bb7:8 Eb:8 Cm Fm Bb7 Eb', U); march = dict(snr='x...x.xxx...x.x.', thud='x.......x.......')
    whole = a1 + a2 + a3 + end2 + b1 + b2 + b3 + fin1
    buzz = '0101010101010101'
    T.sec('intro', two, one=M('Bb4:3! B4:1! C5:2! Eb5! D5:8! | -:16 | -:8 C5:3 C#5:1 D5:2 F5 | Bb4:4! -:12', U), two=M('Eb5:3! E5:1! F5:2! Ab5! G5:8! | -:8 Eb5:3 E5:1 F5:2 Ab5 | -:16 | D5:4! -:12', U), three=M('G4:3! G#4:1! Ab4:2! C5! B4:8! | Bb4:3 B4:1 C5:2 Eb5 -:8 | -:16 | F5:4! -:12', U), hit=M('Eb2+Bb2+G3:4! -:4 G2+D3+G3+B3:8! | -:48', U), bees=M('-:16 | -:16', U) + P([[i, 1, [midi('Bb3') + i % 2], .55 if i < 16 else 1] for i in range(28)], 32), low=M('Eb2:8! G1:8! | -:16 | -:16 | Bb1:8! Bb1:4 -:4', U), drums=D(64, BD='X.......X.......|................|................|X...............', crash='X' + '.' * 63, snr='x..xx.x.x.x.x.xx|x...x...........|x...x...x...x...|X..xx.x.x.x.xxxx', tri='................|........x.......|................|................'))
    T.sec('A1', two, one=a1 + r + r + end1 + b1 + r + r + fin1, two=r + a2 + r + end2 + r + b2 + r + fin2, three=r + r + a3 + end3 + r + r + b3 + fin3, low=bass(h, 'r-..5-..r-..5-..', 'G1'), oom=chop(h, '..x...x...x...x.', 'G3', 'Eb4'), drums=D(128, **march) & land(128))
    long2 = M('G4:8 Eb4 | -:32 | -:16 | G4:8 Eb4 | -:32 | -:16', U)
    T.sec('A2', two, one=r + a2.t(-0) + r + end1 + r + b2 + r + fin1, two=r + r + a3 + end2 + r + r + b3 + fin2, three=a1 + r + r + end3 + b1 + r + r + fin3, bees=fig(h, buzz, 'G3', U), low=bass(h, 'r-..5-..r-..5-R-', 'G1'), oom=chop(h, '..x...x...x...x.', 'G3', 'Eb4'), drums=D(128, snr='x...x.xxx...xxxx', k='x.......x.......', tamb='....x.......x...'))
    # the court bows: a round
    p1 = M('Eb5:8 C5:4 G4 | C5:8 Eb5 | Ab4:8 C5 | B4:16', U); p2 = M('G5:6 F5:2 Eb5:4 G5 | Ab5:6 G5:2 Eb5:4 C5 | F5:6 Eb5:2 C5:4 F5 | D5:8 G5', U); p3 = M('C5:2 D5 Eb5 C5 G4 C5 D5 Eb5 | C5 Eb5 Ab4 C5 Bb4 C5 Eb5 C5 | Ab4 C5 F5 Eb5 C5 Bb4 Ab4 C5 | B4 D5 G4 B4 D5 F5 Eb5 D5', U); hr = H('Cm Ab Fm G Cm Ab Fm G Cm Ab Fm G', U); z = R(64)
    T.sec('B', two, .94, one=z + z + p1, two=p1 + p2 + p3, three=z + p1 + p2, harp=fig(hr, '0-2-3-2-4-3-2-1-', 'G3', U), under=R(64) + pad(H('Cm Ab Fm G Cm Ab Fm G', U), 'G3', 'D4', 2), low=bass(hr, 'r-------5-------', 'G1'), drums=D(192, tri='x...............', tap='....o.......o...')[0:128] + D(64, snr='o...o.ooo...o.o.', tri='x...............')[0:48] + D(16, snr='x...x.xxxxxxxxxx'))
    # the swarm: they talk over each other, a semitone higher every half bar
    f = M('Bb4:3! B4:1 C5:2 Eb5', None); s8 = R(8); order = [('one', 0), ('two', 1), ('three', 2), ('one', 3), ('two', 4), ('three', 5), ('one', 4), ('two', 5), ('three', 6), ('two', 7), ('three', 8), ('two', 9)]; w = {k: P([], 0) for k in ('one', 'two', 'three')}
    for nm, k in order:
        for q in w: w[q] = w[q] + (f.t(k) if q == nm else s8)
    tail = dict(one=M('F5:4! E5! F5! E5! | F5:4! -:12', U), two=M('Ab5:4! G5! Ab5! G5! | Bb5:4! -:12', U), three=M('D5:4! Db5! D5! Db5! | D5:4! -:12', U)); names = 'Eb E F Gb G Ab G Ab A Bb B C'.split(); hs = H(' '.join(names) + ' Bb7:16 Bb7:16', 8)
    T.sec('C', two, 1.08, **{k: w[k] + tail[k] for k in w}, bees=P([[i, 1, [midi('G3') + (0, 1, 2, 3, 4, 5, 4, 5, 6, 7, 8, 9)[i // 8] + i % 2], 1] for i in range(96)] + [[96 + i, 1, [midi('F4') + i % 2], 1] for i in range(16)], 128), low=bass(hs, 'r.r.r.r.', 'G1')[0:116] + R(12), drums=D(112, k='x.......', s='....x...', snr='x.xxx.xx') + D(16, BD='X...............', s='X...............', snr='........xxxxxxxx'))
    hi = M('G5:8 Bb5 | C6 Eb5 | F5 Ab5 | D5 G5 | G5 Eb5 | C6 Ab5 | Bb5 Ab5 | G5:12 -:4', U); patter = M('Eb4:2 G4 Bb4 G4 Bb4 G4 Eb4 G4 | Ab4 C5 Eb5 C5 Eb5 C5 Ab4 C5 | Bb4 D5 F5 D5 Bb4 D5 Ab4 D5 | F4 Ab4 Bb4 D5 Bb4 G4 Bb4 G4 | G4 C5 G4 C5 Eb5 C5 G4 C5 | Ab4 C5 F5 C5 Ab4 C5 F5 C5 | Bb4 D5 F5 D5 Bb4 Ab4 F4 D4 | Eb4 G4 Bb4 G4 Eb4:4 -', U); fest = dict(k='x...x...x...x...', s='....x.......x...', snr='x.xxx.xxx.xxx.xx', tamb='....x.......x...')
    T.sec('D1', two, 1.03, one=whole, two=hi, three=patter, bees=fig(h, buzz, 'G3', U), mass=pad(h, 'G3', 'Eb4', 3), low=bass(h, 'r-R-5-R-r-R-5-R-', 'G1'), drums=D(128, **fest, crash='X' + '.' * 127))
    hh = [(q, d, [(p + 1) % 12 for p in c], (b + 1) % 12) for q, d, c, b in h]
    last = (a1 + a2 + a3 + end2 + b1 + b2 + b3).t(1) + M('E5:4! E5! E5! -', U)
    T.sec('D2', two, 1.03, one=last, two=whole.t(1)[0:112].t(0) + M('G#5:4! G#5! G#5! -', U), three=patter.t(1)[0:112] + M('B4:4! B4! B4! -', U), high=hi.t(1)[0:112] + M('G#5:4! B5! G#5! -', U), bees=fig(hh, buzz, 'G3', U)[0:112] + R(16), mass=pad(hh, 'G3', 'E4', 3), low=bass(hh, 'r-R-5-R-r-R-5-R-', 'G1')[0:112] + M('E2:4! E2! B1! -', None), drums=D(112, **fest) + D(16, BD='X...X...X.......', s='x...x...x.......', crash='........X.......'))

# ==================================================================================================== The Weaver, last act: the loop is drawn tighter
def weaver2():
    T = Tune('boss_weaver_2', 150); cell = M('- G5:1 - F#5 - E5 - B4'.replace('- G5:1', '-:1 G5'), None); low = M('E3:1 - B3 - E4 - B3 - G4 - B3 - E4 - B3 -', None)
    def web(n): return (cell * (n // 8 + 1))[0:n]
    def warp(h, n): return fig(h, '0.2.3.2.4.2.3.2.', 'E3', None, True)
    sink = 'Em Em/D# Em/D C#hd CM7 Am B7 B7'.split()
    T.sec('intro', [(16, (0, 4, 8, 12))], strings=M('E4:16! | F4:16 | F#4:16 | G4:8 A4:4 B4', 16), hit=M('E1+B1+E2+B2+G3:6! -:58', None).t(12), web=R(16) + web(48), harp=M('E6:1! B5 G5 E5 B4 G4 E4 B3 E4:2 -:6', None) + warp(H('Em Em B7', 16), 48), choir=M('E4+G4+B4:16! | F4+G4+B4:16 | F#4+A4+B4:16 | G4+B4+E5:8 F#4+A4+B4:8', 16), low=M('E2:16! | E2 | D2 | B1:8 B1', 16), drums=D(64, BD='X' + '.' * 63, gong='X' + '.' * 63, cym='X' + '.' * 63, knock='................|x.......x.......|x...x...x...x...|x.x.x.x.x.x.x.x.', T='.' * 56 + 'x.x.xxxx'))
    G = {16: (M('E5:3 B4 E5:2 G5:4 F#5:2 E5', 16), 'A5:3 E5 A5:2 C6:4 B5:2 A5 | B5:6 A5:2 F#5:4 Eb5 | Eb5:4 F#5 B5:8'), 14: (M('E5:3 B4 E5:2 G5 F#5 E5', 14), 'A5:3 E5 A5:2 C6 B5 A5 | B5:4 A5:2 F#5:4 Eb5 | Eb5:4 F#5 B5:6'), 12: (M('E5:3 B4 G5:2 F#5 E5', 12), 'A5:3 E5 C6:2 B5 A5 | B5:4 A5:2 F#5 Eb5:4 | F#5:4 B5:8'), 10: (M('E5:3 B4 G5:2 F#5', 10), 'A5:3 E5 C6:2 B5 | B5:4 F#5:2 Eb5:4 | F#5:4 B5:6')}
    kit = {16: dict(k='x.......x..x....', h='....x.......x.x.'), 14: dict(k='x.......x.....', s='....x.........', h='..x...x...x.x.'), 12: dict(k='x.....x.....', s='....x.....x.', h='..x.x.x.x.x.'), 10: dict(k='x.....x...', s='...x....x.', h='.x..x.x..x')}; beat = {16: (0, 6, 8, 12), 14: (0, 6, 8), 12: (0, 6, 8), 10: (0, 6)}
    for n in (16, 14, 12, 10):
        m, tail = G[n]; h = H(' '.join(sink), n); bp = {16: 'r.r.R.r.r.r.R.r.', 14: 'r.r.R.r.r.R.r.', 12: 'r.r.R.r.R.r.', 10: 'r.rR..r.R.'}[n]
        x = dict(strings=m * 5 + M(tail, n), web=web(n * 8), harp=warp(h, n * 8), low=bass(h, bp, 'B1'), drums=D(n * 8, **kit[n], knock='x.' + '.' * (n - 2)) & (land(n * 8) if n == 16 else R(n * 8)))
        if n < 16: x['choir'] = pad(h, 'B3', 'A4', 3)
        T.sec(f'T{n}', [(n, beat[n])], **x)
    t8 = M('E5:3 B4 E5:2 | E5:3 B4 G5:2', 8); h8 = H('Em:16 Em/D#:16 Em/D:16 C#hd:16 CM7:16 Am:16 B7:16 B7:16', 16); rise = M('G4:16 | B4 | D5 | E5 | G5 | A5 | B5 | D#6:8 B5:4 -', None)
    T.sec('T8', [(8, (0, 3, 6))], strings=t8 * 5 + M('E5:3 C5 E5:2 | E5:3 C5 A5:2', 8) + M('A5:3 F#5 D#5:2 | A5:3 F#5 B5:2 | A5:3! F#5! D#5:2! | B5:4! -:4', 8), rise=rise, web=web(124) + R(4), harp=warp(h8, 128)[0:124] + R(4), choir=pad(h8, 'B3', 'A4', 3)[0:124] + R(4), low=bass(h8, 'r.rR.rr.', 'B1')[0:124] + R(4), drums=D(120, k='x..x..x.', s='...x..x.', h='.xx.xx.x') + D(8, BD='X.......', slap='X.......'))
    # one thread is cut
    T.sec('cut', [(16, (0, 4, 8, 12))], .9, solo=M('-:4 G4 C5 E5:2 D5 | C5:4 B4 A4:8 | F#4:4 B4 D5:2 C#5 B4:4 | A4:4 G4 F#4:8', None)[0:64], harp=M('E3:1 - B3 - E4 - G4 -:9 | C3:1 - G3 - C4 - E4 -:9 | B2:1 - F#3 - B3 - D4 -:9 | B2:1 - F#3 - A3 - D#4 -:9', None), choir=R(32) + M('F#4+B4:16 | F#4+A4+B4:16', 16), low=M('-:16 | C2:16 | B1 | B1', 16), drums=D(64, tri='x' + '.' * 63, T='.' * 52 + 'x.x.xxxxxxxx', swell='.' * 64))
    hr = H('C D Bm Em C D Esus4/B B', 16); theme = M('G4:4 C5 E5:2 D5 C5:4 | F#4:8 A4 | F#4:4 B4 D5:2 C#5 B4:4 | G4:8 E4 | G4:4 C5 E5:2 D5 C5:4 | D5:8 A4 | E5:16 | Eb5:16', 16)
    full = dict(k='x..x....x..x....', s='....x.......x...', h='..x...x...x...xx')
    T.sec('B', [(16, (0, 4, 8, 12))], strings=theme, high=theme[0:48] + M('G4:16', 16) + theme[64:128], web=web(128), harp=warp(hr, 128), choir=pad(hr, 'A3', 'G4', 3), grip=fig(hr, '0010201000102010', 'E3', 16), low=bass(hr, 'r.r.R.r.r.r.R.r.', 'B1'), drums=D(112, **full, cym='X' + '.' * 111) + D(16, b='x.......x.......', s='x.x.x.x.xxxxxxxx'))
    ha = H('Em C Am B Em C Am:8 B:8 Em', 16); orig = M('E5:3 B4 E5:2 G5:4 F#5:2 E5 | G5:6 E5:2 C5:4 D5:2 E5 | A5:3 E5 A5:2 C6:4 B5:2 A5 | B5:6 A5:2 F#5:4 Eb5 | E5:3 B4 E5:2 G5:4 F#5:2 E5 | G5:4 A5:2 B5 C6:4 B5:2 G5 | A5:4 C6 B5 Eb5 | E5:4! E5! E5:2! - E5:4!', 16); over = M('B5:16 | G5:8 C6 | A5:16 | F#5:8 B5 | B5:16 | E5:8 G5 | E5:8 F#5 | G5:16', 16)
    T.sec('E', [(16, (0, 4, 8, 12))], 1.04, strings=orig, over=over, web=web(128), harp=warp(ha, 128), choir=pad(ha, 'A3', 'G4', 3), grip=fig(ha, '0010201000102010', 'E3', 16), low=bass(ha, 'r.r.R.r.r.r.R.r.', 'B1'), drums=D(112, k='x..x..x.x..x..x.', s='....x.......x...', h='..x.x.x...x.x.xx') + D(16, BD='X...X...X...X...', s='x...x...x...xxxx'))

# ==================================================================================================== Selene, last act: what the title was about
def selene2():
    T = Tune('boss_selene_2', 80); U = 16; four = [(16, (0, 4, 8, 12))]
    ti = M('A4:4 D5 F5:2 E5 D5:4 | C5:2 D5 Bb4:4 F4:8 | A4:4 C5 F5:2 E5 F5 G5 | E5:8 C5:2 D5 E5:4 | F5:4 E5:2 D5 A5:4 G5:2 F5 | F5:4 D5 Bb4:2 C5 D5:4 | D5:4 Bb4:2 A4 G4:4 A4:2 Bb4 | A4:8 C#5:4 E5', U); tb = M('D5:4 F5 Bb5:2 A5 G5 F5 | A5:8 F5:2 G5 A5:4 | G5:4 E5 C5:2 D5 E5 G5 | F5:6 E5:2 D5:8 | D5:4 F5 Bb5:2 A5 G5 F5 | C6:4 A5 F5:2 G5 A5:4 | Bb5:4 A5:2 G5 D5:4 G5 | A5:16', U)     # the title's melody, both halves
    h = H('Dm Bb F C Dm Bb Gm A', U); hb = H('Bb F C Dm Bb F Gm A', U); wave = '0123454301234543'; heart = dict(thud='x..x............', timp='........x.......')
    T.sec('intro', four, cello=M('D5:6! C5:2 A4:4 E4 | Bb4:4 G4 A4:8', U), choir=M('D4+F4+A4+D5:12! C#4+E4+A4:4 | D4+G4+Bb4:8 C#4+E4+A4:8', U), high=M('A5:12! G5:4 | F5:8 E5', U), bell=M('D5:16! | A4:16', U), low=M('D2:12! A1:4 | G1:8 A1', U), hit=M('D2+A2+D3+F3:6! -:26', None), harp=M('-:8 D5:1 A4 F4 D4 A3 F3 D3 A2 | -:16', U), trem=pad(H('Dm:12 A:4 Gm:8 A:8', U), 'A3', 'F4', 3), drums=D(32, BD='X...............|x.......x.......', gong='X' + '.' * 31, cym='X' + '.' * 31, TIMP='X...........x...|................', T='................|........x.x.xxxx'))
    T.sec('A', four, cello=ti, harp=fig(h, wave, 'D3', U), trem=pad(h, 'A3', 'F4', 2), choir=R(64) + pad(H('Dm Bb Gm A', U), 'A3', 'F4', 3), low=bass(h, 'r---------------'), drums=D(128, **heart) & land(128, True))
    T.sec('B', four, voice=tb, cello2=M('F4:6 G4:2 F4:4 D4 | C4:8 A4:4 C5 | E4:6 F4:2 G4:4 C5 | A4:8 F4 | F4:6 G4:2 Bb4:8 | A4:8 C5 | D5:4 Bb4 G4 D4 | E4:8 C#4', U), harp=fig(hb, wave, 'D3', U), trem=pad(hb, 'A3', 'F4', 3), bell=M('D5:16 | A4 | G4 | F4 | D5 | C5 | D5 | C#5', U), low=bass(hb, 'r-------r-------'), drums=D(112, b='x..............x', timp='........x..x....', s='....o.......o...') + D(16, b='x.......x...x...', T='....x.x.....xxxx'))
    hc = H('D Bm G A D Bb C A', U); hope = M('A4:8 D5 | F#5 E5:4 D5 | D5:4 B4 D5 G5 | E5:8 A5 | F#5 A5 | D6:6 C6:2 Bb5:8 | C6:6 Bb5:2 G5:8 | A5:16', U)      # her own hope, from the first fight, at half the speed
    T.sec('C', four, .96, hope=hope, harp=fig(hc, '0.2.3.4.5.4.3.2.', 'D3', U), under=pad(hc, 'F#3', 'E4', 3), celesta=M('-:12 F#6:2 E6 | -:12 D6:2 B5 | -:12 D6:2 B5 | -:12 C#6:2 E6 | -:12 F#6:2 E6 | -:16 | -:16 | -:16', U), choir=R(80) + pad(H('Bb C A', U), 'A3', 'F4', 3), low=bass(hc, 'r---------------'), drums=D(80, tri='x' + '.' * 79) + D(48, thud='x.......x.......', T='................|................|....x...x.x.xxxx'))
    her = M('A4:3 D5 F5:2 A5:8 | Bb5:6 A5:2 G5 F5 D5:4 | C5:3 F5 A5:4 C6:6 | C6:6 Bb5:2 G5:4 E5 | A5:6 F5:2 D6:8 | D6:6 C6:2 Bb5:4 F5 | G5:4 Bb5 D6 C6:2 Bb5 | A5:6 G5:2 E5:4 A5', U)
    T.sec('D', four, 1.04, voice=her, tutti=ti[0:112] + M('A4:8 -:8', U), harp=fig(h, '0123454354323454', 'D3', U), sea=fig(h, '0010201000102010', 'D3', U)[0:120] + R(8), mass=pad(h, 'A3', 'F4', 3)[0:112] + pad(H('A:8', 8), 'A3', 'F4', 3) + R(8), bell=M('D5:16 | D5 | C5 | C5 | D5 | D5 | D5 | C#5', U), low=bass(h, 'r-----r-r---r---'), drums=D(112, b='x.......x.....x.', s='....x.......x...', h='..x...x...x...xx', cym='X' + '.' * 63 + 'X' + '.' * 47) + D(16, b='x...x...........', T='..x...x.x.......', thud='........x...x...'))     # the wave runs out before the cello begins again

for f in (inkwraith, rimehorn, sentinel, quill, vitrius, prismwarden, hoarder, stinger, weaver2, selene2): f()
if __name__ == '__main__':
    p = os.path.join(HERE, 'tunes.json'); raw = open(p).read(); cut = raw.find(',"boss_inkwraith":'); raw = raw[:cut] + '}' if cut > 0 else raw.rstrip(); assert raw.endswith('}'); add = json.dumps(TUNES, separators=(',', ':')); new = raw[:-1] + ',' + add[1:]; json.loads(new); open(p + '.tmp', 'w').write(new); os.replace(p + '.tmp', p)
    for k, t in TUNES.items(): d = [t['pats'][n]['len'] * 15 / t['bpm'] / t['pats'][n]['pace'] for n in t['seq']]; print(f"{k:20s} intro {d[0]:.1f}s loop {sum(d[1:]):.1f}s  " + ' '.join(f'{n}:{x:.1f}' for n, x in zip(t['seq'], d)))
