"""Ornaments and articulation. A note may carry marks (written by hand in bosses.py, or chosen here from what the tune is doing):
  ,  grace note from above     ;  grace note from below     =  two quick steps up into the note     ^  upper mordent     ~  lower mordent
  %  trill                     $  turn before moving on     a  leaning note from above, on the beat  '  short                _  held full
Everything is played with whole, clean notes of the scale in use at that moment: nothing ever moves between two pitches."""
import numpy as np
class V(float):
    """A note's weight, with its marks."""
    def __new__(c, v, m=''): s = float.__new__(c, v); s.m = m; return s
def marks(v): return getattr(v, 'm', '')
AGILE = {'solof2', 'solof3', 'solom2', 'fl', 'ob', 'cl', 'vn', 'va', 'vc', 'v1', 'bn', 'rec', 'tpm', 'solof', 'solom', 'piano', 'cel', 'celr', 'harp', 'charp', 'kal', 'dan', 'mar', 'vib', 'vibl', 'xyl', 'ssolo', 'cls', 'fls', 'obs', 'bns', 'glock', 'kcp'}
CALM = {'solof2', 'solof3', 'solom2', 'vib', 'vibl', 'harp', 'recb', 'hn1', 'tp', 'hns', 'hn', 'hnst', 'solom', 'solof', 'tb', 'chime'}      # grace notes yes, trills no
FAST = {'fl': .068, 'ob': .072, 'cl': .068, 'vn': .068, 'va': .074, 'vc': .08, 'bn': .08, 'piano': .066, 'cel': .072, 'xyl': .066, 'dan': .072, 'solof': .1, 'solof2': .1, 'solof3': .1, 'solom': .11, 'solom2': .11, 'hns': .095, 'hn1': .095, 'tb': .1, 'tp': .08}

class Scale:
    """Which notes are in use around a moment, and so which one lies next to a note."""
    def __init__(s, tr, L, unit):
        s.n = int(np.ceil(L / unit)); s.w = np.zeros((s.n, 12)); s.u = unit
        for k, evs in tr.items():
            for e in evs:
                for p in e[2]:
                    if isinstance(p, (int, float)): s.w[min(s.n - 1, int(e[0] // unit)), int(p) % 12] += min(e[1], unit)
        s.all = s.w.sum(0)
    def step(s, p, q, d):
        b = min(s.n - 1, max(0, int(q // s.u))); w = s.w[b] * 3 + s.w[max(0, b - 1)] + s.w[min(s.n - 1, b + 1)] + s.all * .06
        a, c = w[int(p + d) % 12], w[int(p + 2 * d) % 12]
        if a + c <= 0: return p + 2 * d if d > 0 else p - 1
        return p + d if a > c * .8 else p + 2 * d

def choose(E, st, sc, r, how, fierce, spb, again):
    """Marks for a tune that has none: how = how many (0..1). st(q) = weight of the step. again: this section was heard before, so it may be dressed more richly."""
    out = []; last = -99; beat = 4; k = how * (1.35 if again else 1.)
    for i, (q, l, ns, v) in enumerate(E):
        m = marks(v); pv = E[i - 1] if i else None; nx = E[i + 1] if i + 1 < len(E) else None; p = max(ns)
        if m or not k: out.append((q, l, ns, v)); last = q if m.strip("'_") else last; continue
        a = p - max(pv[2]) if pv and pv[0] + pv[1] > q - 1 else None; b = max(nx[2]) - p if nx and nx[0] <= q + l + 1 else None; sec = l * spb; strong = st(q) >= 1; far = (q - last) * spb > (1.1 if fierce else 1.5); c = ''; z = r.random()
        if far and sec > .24:
            if sec > 1.1 and b is not None and abs(b) <= 2 and strong and z < .55 * k: c = '%' if z < .3 * k else '$'
            elif sec > .75 and b is not None and 0 < abs(b) <= 4 and z < .45 * k: c = '$'
            elif sec > .6 and a is not None and a < 0 and strong and not fierce and z < .4 * k: c = 'a'
            elif a is not None and a >= 5 and sec > .3 and z < .55 * k: c = '='
            elif a == 0 and z < .7 * k: c = ','
            elif strong and a is not None and 0 < a <= 4 and z < .5 * k: c = ',' if z < .3 * k else '^'
            elif strong and a is not None and a < 0 and z < .5 * k: c = '~' if sec > .3 and z < .25 * k else ';'
            elif strong and a is None and z < .5 * k: c = ';' if r.random() < .5 else '='
        # short and long: notes that leap are let go, notes that step are joined
        if not c and l <= beat and sec < .55 and b is not None and (abs(b) >= 5 or (fierce and l <= 2 and abs(b) >= 3)) and r.random() < .7: c = "'"
        if c.strip("'"): last = q
        out.append((q, l, ns, V(v, c)))
    return out

def spell(m, p, t, e, up, dn, nm, room):
    """One written note as the notes that are played: [(start, end, pitch, how it joins (None = as the note itself would), accent)]. room: seconds free before it."""
    g = FAST.get(nm, .08); D = e - t; slow = nm in CALM; x = [(t, e, p, None, 0)]
    if '%' in m and (slow or D < .5): m = m.replace('%', '^' if D > .3 else ',')
    if '$' in m and (slow and nm[:4] != 'solo' or D < .55): m = m.replace('$', ',')
    if '^' in m and nm in ('hns', 'hn', 'hn1', 'tb', 'tp', 'hnst'): m = m.replace('^', ',')
    if '~' in m and nm in ('hns', 'hn', 'hn1', 'tb', 'tp', 'hnst'): m = m.replace('~', ';')
    if '%' in m:
        k = max(4, int((D - .16) / g)); k -= k % 2; h = (D - .16) / k; x = [(t, t + .16, p, None, .04)] + [(t + .16 + j * h, t + .16 + (j + 1) * h, up if j % 2 == 0 else p, 'slur', -.03 if j % 2 == 0 else 0) for j in range(k)]
        if D > .8: x[-2] = x[-2][:2] + (dn,) + x[-2][3:]
    elif '$' in m:
        s = e - min(.42 * D, 4 * g * 1.15); h = (e - s) / 4; x = [(t, s, p, None, 0)] + [(s + j * h, s + (j + 1) * h, y, 'slur', -.03) for j, y in enumerate((up, p, dn, p))]
    elif '^' in m or '~' in m: y = up if '^' in m else dn; g = min(g, D * .2); x = [(t, t + g, p, None, .04), (t + g, t + 2 * g, y, 'slur', 0), (t + 2 * g, e, p, 'slur', 0)]
    elif 'a' in m: h = min(.36 * D, .34); x = [(t, t + h, up, None, .06), (t + h, e, p, 'slur', -.03)]
    if (',' in m or ';' in m or '=' in m) and room > .05:
        L = [up] if ',' in m else [dn] if ';' in m else [dn2 for dn2 in (dn - 2 if dn == p - 1 else dn - (1 if (p - dn) == 2 else 2), dn)]
        g = min(g, room / len(L) * .8); s = t - g * len(L); x = [(s + j * g, s + (j + 1) * g, y, 'new' if j == 0 else 'slur', -.05) for j, y in enumerate(L)] + [(x[0][0], x[0][1], x[0][2], 'slur', x[0][4] + .02)] + x[1:]
    return x
