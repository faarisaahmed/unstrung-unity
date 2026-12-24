"""UNSTRUNG's own tunes (tunes.json, note for note) scored for a small real orchestra and rendered with recorded instruments.
    python -I orchestrate.py <tune> ...      -> ../../Assets/Unstrung/Resources/Audio/Music/<tune>.ogg and a line in out/loops/<tune>
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, 'orch'))
from fractions import Fraction
import numpy as np, soundfile as sf
import dsp, instruments as I, render as R
from score import Cue
SR = 48000; TUNES = json.load(open(os.path.join(HERE, 'tunes.json')))

# ---------------------------------------------------------------- who plays what
# role: lead (a list, one entry per section of the tune), arp, pad, choir, winds, bass, bassline, ost, bells, drums
# an instrument is "name:articulation@octaves"
S = {}
def tune(id, space='hall', levels=None, **parts): S[id] = dict(space=space, levels=levels, parts=parts)
VL = 'vln1:sus+vln2:sus'
tune('title', 'title', [.4, .5, .62, .82, .66], harp=('arp', 'harp:concert'), piano=('lead', ['', 'ob:sus', 'cl:sus+fl:sus', VL + '+hn:sus@-1', VL + '+fl:sus@1']), strings='pad', bass='bass', bells=('bells', 'glock:hit'), choir='choir')
tune('fray', 'title', [.36, .46, .64, .52], celesta=('bells', 'glock:hit'), harp=('arp', 'harp:concert'), piano=('lead', ['', 'cl:sus', 'vln_solo:sus+vc_solo:sus@-1', 'fl:susvib']), strings='pad', bass='bass')
tune('town', 'hall', [.45, .55, .68, .62], guitar=('arp', 'harp:pluck'), bass=('bassline', 'pizz'), lead=('lead', ['', 'recorder_t:sus', 'vln_solo:sus', 'recorder_t:sus+cl:sus@-1']), piano=('counter', 'fl:susvib'), strings='pad')
tune('hollows', 'act2', [.4, .5, .66, .56], pizz=('arp', 'pizz'), cello=('lead', ['vc_solo:sus', 'vc_solo:sus', 'vc_solo:sus+cl:sus', 'vc_solo:sus']), bell=('bells', 'chimes:hit'), bass='bass', pad='pad')
tune('gardens', 'title', [.42, .55, .7, .62], harp=('arp', 'harp:concert'), flute=('lead', ['', 'fl:susvib', 'fl:susvib+' + VL, 'fl:susvib+ob:sus@-1']), strings='pad', bass='bass', drums='drums', piano=('counter', 'cl:sus'))
tune('catacombs', 'act3', [.4, .5, .64, .56], harp=('arp', 'harp:pluck'), organ='winds', choir='choir', bass='bass', celesta=('bells', 'chimes:hit'))
tune('hushwood', 'title', [.36, .45, .58, .5], kalimba=('arp', 'harp:pluck'), pad='pad', flute=('lead', ['', 'altoflute:sus', 'altoflute:sus+vla:sus@-1', 'altoflute:sus']), bass='bass', marimba=('arp', 'pizz'))
tune('bastion', 'hall', [.55, .66, .82, .76], marimba='ost', drums='drums', strings='pad', lead=('lead', ['', 'hn:sus', 'tpt:sus+hn:sus@-1', 'hn:sus+' + VL]), bass=('bassline', 'spic'))
tune('cistern', 'act3', [.36, .46, .58, .5], ep=('lead', ['', 'chimes:hit+cl:sus', 'fl:sus+chimes:hit', 'altoflute:sus+chimes:hit']), keys=('arp', 'harp:concert'), cel=('bells', 'glock:hit'), str='pad', sub='bass')
tune('kilns', 'hall', [.55, .64, .72, .84, .76], saw='ost', str=('lead', ['', 'hn:sus', 'hn:sus+' + VL, 'tpt:sus@-1+' + VL, 'hn:sus+' + VL]), choir='choir', dr='drums')
tune('mirror', 'act3', [.36, .46, .6, .5], cel=('bells', 'glock:hit'), bell=('arp', 'chimes:hit'), harp=('arp', 'harp:concert'), choir='choir', sub='bass')
tune('bellfry', 'title', [.42, .55, .72, .64], fl=('lead', ['', 'fl:susvib', 'fl:susvib+vln1:sus', 'fl:susvib+ob:sus@-1']), str='pad', bell=('bells', 'chimes:hit'), harp=('arp', 'harp:concert'), bass='bass')
tune('archive', 'act2', [.42, .52, .64, .56], pno=('lead', ['', 'cl:sus', 'ob:sus+psaltery:pluck', 'cl:sus+vla:pizz@-1']), harp=('arp', 'harp:concert'), org='winds', tick='drums')
tune('warrens', 'act2', [.5, .56, .64, .74, .68], buzz='ost', bass=('bassline', 'pizz'), str='pad', lead=('lead', ['', 'bcl:sus', 'ob:sus@0+bcl:sus@-1', 'vln_solo:sus', 'ob:sus+vc_solo:sus@-1']), tick='drums')
tune('frost', 'act3', [.36, .46, .62, .5], cel=('bells', 'glock:hit'), vln=('lead', ['', 'vln_solo:sus', VL, 'vln_solo:sus+fl:sus']), str='pad', choir='choir', sub='bass')
tune('loom', 'act3', [.36, .48, .62, .54], harp=('arp', 'harp:concert'), choirLo='choir', choirHi=('lead', ['', 'choir_s:oo', 'choir_s:ah+' + VL, 'choir_s:oo+vln_solo:sus']), bell=('bells', 'chimes:hit'), bass='bass')
tune('dunes', 'hall', [.5, .58, .66, .76, .7], kal=('lead', ['', 'recorder_t:sus', 'recorder_t:sus+lyre:pluck', 'ob:sus+lyre:pluck', 'recorder_t:sus+fl:sus']), mar=('arp', 'lyre:pluck'), pizz=('arp', 'pizz'), bass=('bassline', 'pizz'), drums='drums')
tune('unwoven', 'act3', [.32, .4, .52, .44], padA=('pad', 'harm'), padB='choir', piano=('arp', 'harp:concert'), bell=('bells', 'chimes:hit'), sub='bass')
tune('cradle', 'title', [.42, .52, .62, .84, .7], piano=('lead', ['', 'cl:sus', 'vln_solo:sus', VL + '+hn:sus@-1', 'fl:susvib+' + VL]), harp=('arp', 'harp:concert'), strings='pad', choir='choir', bass='bass', drums='drums')
tune('echoes', 'act3', [.4, .5, .66, .56, .4], organ='winds', choir='choir', bell=('bells', 'tubular:hit'), bass='bass', drums='drums')
tune('boss_gnarlknot', 'hall', [.7, .78, .92, .86], strings='ost', piano=('lead', ['', VL, 'hn:sus@-1+' + VL, 'tpt:sus@-1+' + VL]), drums='drums', bass=('bassline', 'spic'), choir='choir')
tune('boss', 'hall', [.7, .8, .94, .88], strings='ost', choir=('lead', ['', 'choir_s:ah+hn:sus@-1', 'choir_s:ah+hn:sus@-1', 'choir_s:ah+hn:sus@-1']), lead=('lead', ['', VL, 'tpt:sus+' + VL, 'hn:sus@-1+' + VL]), drums='drums', bass=('bassline', 'spic'))
tune('boss_mid', 'hall', [.7, .78, .84, .92, .95, .88], stac='ost', str=('lead', ['', VL, VL + '+hn:sus@-1', 'tpt:sus+' + VL, 'tpt:sus+' + VL, 'hn:sus@-1+' + VL]), choir='choir', bass=('bassline', 'spic'), dr='drums')
tune('boss_keeper', 'hall', [.66, .78, .84, .92, .96, .5, .9], hero=('lead', ['hn:sus', 'hn:sus', 'hn:sus+' + VL, 'tpt:sus+' + VL, 'tpt:sus+' + VL, 'vc_solo:sus', 'hn:sus+' + VL]), ost='ost', choir='choir', sub='bass', dr='drums')
tune('boss_optional', 'hall', [.66, .76, .84, .9, .94, .5, .88], harp=('arp', 'harp:concert'), str=('lead', ['', VL, 'hn:sus@-1+' + VL, 'tpt:sus+' + VL, VL + '+fl:sus', 'ob:sus', 'hn:sus@-1+' + VL]), pizz='ost', bass=('bassline', 'spic'), dr='drums')
tune('boss_weaver', 'hall', [.66, .78, .84, .94, .7, .9], harp=('arp', 'harp:concert'), pluck='ost', strings=('lead', ['', VL, VL + '+hn:sus@-1', 'tpt:sus+' + VL, 'vc:sus', 'hn:sus@-1+' + VL]), choir='choir', bass=('bassline', 'spic'), drums='drums')
tune('boss_selene', 'act3', [.6, .76, .86, .92, .5, .9], choir='choir', str='ost', lead=('lead', ['', VL, 'fl:sus+' + VL, 'tpt:sus+' + VL, 'vln_solo:sus', 'hn:sus@-1+' + VL]), bell=('bells', 'tubular:hit'), bass=('bassline', 'spic'), drums='drums')
tune('boss_hollow', 'hall', [.7, .82, .88, .94, .8, .92], lead=('lead', ['', VL, 'hn:sus@-1+' + VL, 'tpt:sus+' + VL, 'tbn:sus@-1', 'tpt:sus@-1+' + VL]), str=('ost', 'trem'), choir='choir', bass=('bassline', 'spic'), drums='drums')
tune('boss_unraveller', 'hall', [.7, .8, .88, .86, .94, .96], pluck='ost', lead=('lead', ['', 'ob:sus+vln1:sus', 'tpt:sus+' + VL, 'hn:sus@-1+' + VL, 'tbn:sus@-1+' + VL, 'tpt:sus+' + VL]), str='pad', bass=('bassline', 'spic'), drums='drums')
tune('boss_firstbead', 'act3', [.6, .78, .86, .9, .94, .94], choir='choir', str='ost', lead=('lead', ['', VL, 'hn:sus@-1+' + VL, 'tpt:sus+' + VL, 'fl:sus+' + VL, 'tpt:sus@-1+' + VL]), cel=('bells', 'glock:hit'), bass=('bassline', 'spic'), drums='drums')
tune('victory', 'hall', [.8], bell=('bells', 'glock:hit'), strings=('lead', ['hn:sus+' + VL]), harp=('arp', 'harp:concert'), bass='bass', choir='choir')
tune('ending_a', 'title', [.36, .48, .64, .74, .5], piano=('lead', ['vc_solo:sus', 'vc_solo:sus', 'ob:sus', 'vc_solo:sus', 'cl:sus']), harp=('arp', 'harp:concert'), pad='pad', vln=('counter', 'vln_solo:sus'), bass='bass')
tune('ending_b', 'title', [.45, .6, .74, .92, .7], harp=('arp', 'harp:concert'), flute=('lead', ['', 'fl:susvib', 'fl:susvib+ob:sus@-1', 'fl:susvib+hn:sus@-2', 'fl:susvib']), strings=('counter', VL), choir='choir', bass='bass', drums='drums')
tune('credits', 'title', [.42, .52, .58, .72, .56, .78, .6], piano=('lead', ['', 'cl:sus', 'ob:sus', 'vln_solo:sus', 'cl:sus', 'hn:sus', 'vc_solo:sus']), harp=('arp', 'harp:concert'), strings='pad', flute=('counter', 'fl:susvib'), bass='bass', drums='drums')

# how loud each family sits against the tune (dB, measured on the finished stems)
SIT = dict(lead=0, counter=-4, arp=-7.5, pad=-9, choir=-8, winds=-6, bass=-8.5, bassline=-6.5, ost=-5.5, bells=-11, drums=-8)
FIERCE = dict(SIT, ost=-4, drums=-4.5, bassline=-5, choir=-6, pad=-8)

LIM = {('vla', 'sus'): (48, 86), ('vc', 'harm'): (60, 97), ('vla', 'harm'): (72, 108), ('vln2', 'harm'): (79, 120), ('vln1', 'harm'): (79, 120)}   # what was really recorded, where that is less than the instrument can play
def fit(p, inst, art=''):
    lo, hi = LIM.get((inst, art)) or I.get(inst).range
    while p < lo: p += 12
    while p > hi: p -= 12
    return p if p >= lo else None

class Parts:
    """One orchestral desk per (role, instrument), made the first time somebody has something for it to play."""
    def __init__(s, cue, id): s.cue, s.id, s.t, s.dyn = cue, id, {}, {}
    def __call__(s, role, inst, art, key='', **kw):
        k = f'{role}/{inst}:{art}{key}'
        if k not in s.t: s.t[k] = s.cue.track(k, inst, art, stem=role, humanize_ms={'ost': 5, 'drums': 4, 'arp': 9}.get(role, 8), vel_jitter=5, **kw)
        return s.t[k]

def desk(name):
    a, _, o = name.partition('@'); i, _, art = a.partition(':'); return i, art or 'sus', int(o or 0) * 12

def build(id):
    T, A = TUNES[id], S[id]; seq, pats = T['seq'], T['pats']; fierce = id.startswith('boss')
    lens = [pats[n]['len'] for n in seq]; unit = 16 if all(l % 16 == 0 for l in lens) else 12 if all(l % 12 == 0 for l in lens) else 4
    meter = {16: '4/4', 12: '3/4', 4: '1/4'}[unit]; per = unit // 4; bpm = Fraction(per * 60 * SR, round(per * 60 * SR / T['bpm'])); bars = sum(lens) // unit; loop = not T['once']
    c = Cue('un_' + id, bpm=bpm, meter=meter, bars=bars, category='soundtrack', loop=loop, intro_bars=sum(lens[:T['loop']]) // unit if loop else 0, space=A['space'], tail_s=None if loop else 5); P = Parts(c, id); at = 0
    for si, name in enumerate(seq):
        pat, L, lev = pats[name], lens[si], A['levels'][min(si, len(A['levels']) - 1)]; base = 18 + 96 * lev
        for key, evs in pat['tr'].items():
            if not evs: continue
            role = A['parts'].get(key)
            if role is None: raise SystemExit(f'{id}: nobody plays {key}')
            role, how = role if isinstance(role, tuple) else (role, None); span = max(e[0] + e[1] for e in evs)
            full = T_len(id, name, key); reps = max(1, math.ceil(L / full)) if full < L else 1
            E = [(e[0] + r * full, e[1], e[2], e[3]) for r in range(reps) for e in evs if e[0] + r * full < L]
            sw = T['swing']; pos = lambda s: at / 4 + (s + (sw if s % 2 else 0)) / 4
            if role in ('lead', 'counter'):
                names = (how[min(si, len(how) - 1)] if isinstance(how, list) else how) or 'cl:sus'
                for d, nm in enumerate(names.split('+')): melody(P, role, nm, E, pos, base + (6 if role == 'lead' else -2), d, L)
            elif role == 'arp': arp(P, how, E, pos, base - 6, L)
            elif role == 'bells': bells(P, how, E, pos, base - 8)
            elif role == 'pad': pad(P, how or 'sus', E, pos, base - 8, fierce)
            elif role == 'choir': choir(P, E, pos, base - 2, lev)
            elif role == 'winds': winds(P, E, pos, base - 2)
            elif role == 'bass': bass(P, E, pos, base - 2)
            elif role == 'bassline': bassline(P, how, E, pos, base, fierce)
            elif role == 'ost': ost(P, how or 'spic', E, pos, base, fierce)
            elif role == 'drums': drums(P, E, pos, base, fierce, evs)
        if fierce and si: sweep(P, at / 4, base)
        at += L
    for k, tr in P.t.items():     # one dynamics curve per desk, from the marks collected on the way
        pts = P.dyn.get(k)
        if pts:
            pts.sort(); tr.dyn([(t, max(16, min(122, v))) for t, v in pts])
    return c

def T_len(id, name, key):
    e = TUNES[id]['pats'][name]; n = e.get('lens', {}).get(key); return n or e['len']
def mark(P, role, inst, art, key, *pts): P.dyn.setdefault(f'{role}/{inst}:{art}{key}', []).extend(pts)

def melody(P, role, nm, E, pos, lev, d, L):
    inst, art, o = desk(nm); tr = P(role, inst, art, f'#{d}'); one = I.get(inst).arts[art].kind != 'sustain'; line = []
    for s, l, ns, v in E:
        top = max(ns); p = fit(top + o, inst); line.append((s, l, p, v, top))
        if len(ns) > 1 and d == 0:
            for q in sorted(ns)[:-1]:
                w = fit(q, 'vla'); P(role, 'vla', 'sus', '#under').note(w, pos(s), l / 4 * .97)
                mark(P, role, 'vla', 'sus', '#under', (pos(s), lev - 14))
    # whole-line octave: never let the fit fold one note of a phrase away from its neighbours
    ps = [x[4] for x in line]; lo, hi = I.get(inst).range; shift = o
    while min(ps) + shift < lo and max(ps) + shift + 12 <= hi + 2: shift += 12
    while max(ps) + shift > hi and min(ps) + shift - 12 >= lo - 2: shift -= 12
    big = max(ps); small = min(ps)
    for i, (s, l, p, v, top) in enumerate(line):
        q = top + shift
        if not lo <= q <= hi: q = fit(q, inst)
        if q is None: continue
        nx = line[i + 1] if i + 1 < len(line) else None; joined = nx and nx[0] == s + l; brk = not joined or (s + l) % 64 == 0; dur = l / 4
        if brk and dur >= .5: dur -= min(.22, dur * .12)
        ends = brk and l >= 4; slur = bool(joined and not brk and nx[4] != top and abs(nx[4] - top) <= 9)
        tr.note(q, pos(s), max(.12, dur), accent=(v - 1) * 26 if v > 1 else (v - 1) * 20, slur=slur and not one, shape='messa' if l >= 8 and not one else None)
        # the phrase breathes: up with the tune, fuller in the middle of four bars, easing off at the end
        x = (s % 64) / 64; arch = math.sin(math.pi * min(1, x * 1.15)) * 9; climb = (top - small) / max(1, big - small) * 10 - 5; mark(P, role, inst, art, f'#{d}', (pos(s), lev + arch + climb - (5 if ends else 0)))

def arp(P, how, E, pos, lev, L):
    if how == 'pizz':
        for s, l, ns, v in E:
            for p in ns:
                inst = 'vc' if p < 53 else 'vla' if p < 66 else 'vln2'; q = fit(p, inst); P('arp', inst, 'pizz').note(q, pos(s), .5, accent=8 if s % 8 == 0 else (v - 1) * 20); mark(P, 'arp', inst, 'pizz', '', (pos(s), lev + 6 * math.sin(math.pi * (s % 32) / 32)))
        return
    inst, art, o = desk(how)
    for s, l, ns, v in E:
        for j, p in enumerate(sorted(ns)):
            q = fit(p + o, inst)
            if q is None: continue
            # a hand rolling over the strings: the first note of each figure leans, the rest fall away under it
            P('arp', inst, art).note(q, pos(s) + j * .02, max(l, 4) / 4, accent=9 if s % 16 == 0 else 4 if s % 8 == 0 else (v - 1) * 20 - (3 if s % 2 else 0)); mark(P, 'arp', inst, art, '', (pos(s), lev + 7 * math.sin(math.pi * ((s % 32) / 32)) + (q - 60) * .12))

def bells(P, how, E, pos, lev):
    inst, art, o = desk(how)
    for s, l, ns, v in E:
        for p in ns: P('bells', inst, art).note(fit(p + o, inst), pos(s), max(1, l / 4), accent=(v - 1) * 20); mark(P, 'bells', inst, art, '', (pos(s), lev))

def spread(ns, table):
    """Hand the notes of a chord to the desks, low to high, each in its own range."""
    ns = sorted(set(ns)); k = len(table); n = len(ns); out = []
    for i, p in enumerate(ns): out.append((table[min(k - 1, i if n >= k else i + (k - n) * (i > 0))], p))
    return out

def swell(P, role, inst, art, key, s0, l, lev, pos):
    for f, v in ((0, -5), (.45, 4), (1, -4)): mark(P, role, inst, art, key, (pos(s0) + l / 4 * f * .98, lev + v * min(1, l / 12)))

def pad(P, art, E, pos, lev, fierce):
    for i, (s, l, ns, v) in enumerate(E):
        joined = i + 1 < len(E) and E[i + 1][0] == s + l
        for inst, p in spread(ns, ['vc', 'vla', 'vln2', 'vln1'] if len(ns) > 3 else ['vc', 'vla', 'vln2'] if len(ns) > 2 else ['vla', 'vln2']):
            q = fit(p, inst, art); P('pad', inst, art).note(q, pos(s), l / 4 * (1 if joined else .96), slur=joined and l >= 4 and art == 'sus'); swell(P, 'pad', inst, art, '', s, l, lev, pos)
        if fierce and l >= 8:
            lo = min(ns); q = fit(lo - 12, 'tbn'); P('pad', 'tbn', 'sus').note(q, pos(s), l / 4 * .95); swell(P, 'pad', 'tbn', 'sus', '', s, l, lev - 8, pos)

def choir(P, E, pos, lev, loud):
    art = 'ah' if loud > .6 else 'oo'
    for i, (s, l, ns, v) in enumerate(E):
        joined = i + 1 < len(E) and E[i + 1][0] == s + l
        for p in sorted(set(ns)):
            inst = 'choir_b' if p < 50 else 'choir_t' if p < 60 else 'choir_a' if p < 68 else 'choir_s'; q = fit(p, inst); P('choir', inst, art).note(q, pos(s), l / 4 * (1 if joined else .95), slur=False, accent=(v - 1) * 18); swell(P, 'choir', inst, art, '', s, l, lev, pos)

def winds(P, E, pos, lev):
    for i, (s, l, ns, v) in enumerate(E):
        for p in sorted(set(ns)):
            inst = 'bcl' if p < 48 else 'bsn' if p < 60 else 'cl' if p < 74 else 'fl'; q = fit(p, inst); P('winds', inst, 'sus').note(q, pos(s), l / 4 * .97); swell(P, 'winds', inst, 'sus', '', s, l, lev, pos)

def bass(P, E, pos, lev):
    for i, (s, l, ns, v) in enumerate(E):
        joined = i + 1 < len(E) and E[i + 1][0] == s + l
        for p in ns:
            P('bass', 'cb', 'sus').note(fit(p, 'cb'), pos(s), l / 4 * (1 if joined else .96)); swell(P, 'bass', 'cb', 'sus', '', s, l, lev, pos); P('bass', 'vc', 'sus').note(fit(p + 12, 'vc'), pos(s), l / 4 * (1 if joined else .96)); swell(P, 'bass', 'vc', 'sus', '', s, l, lev - 8, pos)

def bassline(P, art, E, pos, lev, fierce):
    for s, l, ns, v in E:
        for p in ns:
            a = 12 if s % 8 == 0 else (v - 1) * 24
            if l >= 6:
                P('bassline', 'cb', 'sus').note(fit(p, 'cb'), pos(s), l / 4 * .95); mark(P, 'bassline', 'cb', 'sus', '', (pos(s), lev - 4)); P('bassline', 'vc', 'sus').note(fit(p + 12, 'vc'), pos(s), l / 4 * .95); mark(P, 'bassline', 'vc', 'sus', '', (pos(s), lev - 10))
            else:
                P('bassline', 'cb', art).note(fit(p, 'cb'), pos(s), max(.2, l / 4 * .9), accent=a); mark(P, 'bassline', 'cb', art, '', (pos(s), lev)); P('bassline', 'vc', art).note(fit(p + 12, 'vc'), pos(s), max(.2, l / 4 * .9), accent=a); mark(P, 'bassline', 'vc', art, '', (pos(s), lev - 4))
            if fierce and lev > 88 and s % 16 == 0: P('bassline', 'btbn_v', 'stac').note(fit(p, 'btbn_v'), pos(s), .4); mark(P, 'bassline', 'btbn_v', 'stac', '', (pos(s), lev - 8))

def ost(P, art, E, pos, lev, fierce):
    for s, l, ns, v in E:
        for p in ns:
            inst = 'vc' if p < 55 else 'vla' if p < 64 else 'vln2'; q = fit(p, inst); n = art if l < 5 else 'sus'; a = 14 if s % 16 == 0 else 8 if s % 4 == 0 else (v - 1) * 24 - 3
            P('ost', inst, n).note(q, pos(s), max(.2, l / 4 * .9), accent=a); mark(P, 'ost', inst, n, '', (pos(s), lev - 4 + 5 * math.sin(math.pi * (s % 64) / 64)))

def drums(P, E, pos, lev, fierce, evs):
    lows = 40
    for s, l, ns, v in E:
        t = pos(s); a = (v - 1) * 26 + (6 if s % 16 == 0 else 0)
        for k in ns:
            def hit(inst, p, off, art='hit'): P('drums', inst, art).note(p, t, .5, accent=a); mark(P, 'drums', inst, art, '', (t, lev + off))
            if k == 'k': hit('bd', 36, -8); hit('framedrum', 36, -4)
            elif k == 'b': hit('bd', 36, 0); hit('timp', 38, -10) if fierce else None
            elif k == 's': hit('framedrum', 38, 0); hit('snare_rope', 37, -12) if fierce or lev > 80 else None
            elif k == 'c': hit('framedrum', 40, -2)
            elif k in 'hr': hit('framedrum', 42 if s % 4 == 0 else 41, -16)
            elif k == 'x': hit('framedrum', 41, -20)
            elif k == 'o': hit('framedrum', 40, -10)
            elif k == 't': hit('timp', 45, -6)
            elif k == 'T': hit('timp', 38, -2)

def sweep(P, t, lev):
    """A cymbal swells into every new section of a fight."""
    if t > 3: P('drums', 'suscym', 'hit').note(39, t - 2, 2, dyn=lev - 26); mark(P, 'drums', 'suscym', 'hit', '', (t - 2, lev - 26))

# ---------------------------------------------------------------- the desk
def active_lufs(x):
    """Loudness of a part while it is playing, not averaged with its rests."""
    n = SR // 2; m = np.sqrt(np.mean(x[:len(x) // n * n].reshape(-1, n, 2) ** 2, axis=(1, 2)) + 1e-14); on = m > m.max() * .1
    if not on.any(): return -99
    k = np.repeat(on, n); y = x[:len(k)][k]; return dsp.lufs(y if len(y) > SR else np.tile(y, (4, 1)))

TRIM = dict(town=dict(lead=-2.5)); EVEN = dict(town=dict(lead=.6))   # the town's recorder stood in front of everyone
RIDE = dict(lead=.72, counter=.97, arp=.6, pad=.55, choir=.6, winds=.6, bells=.6, bass=.4, bassline=.35, ost=.35, drums=.25)
def ride(segs, slope, free=1.5, key=None):
    """A hand on the fader: where a part swells past its own usual level, ease it back, slowly. {segment: samples} -> the same, with the loop still closing on itself."""
    hop = SR // 10; env = {k: np.sqrt((x[:len(x) // hop * hop].reshape(-1, hop, 2) ** 2).mean((1, 2)) + 1e-14) for k, x in segs.items()}; main = 'loop' if 'loop' in segs else 'full'; e = env[main]; on = e > e.max() * .1
    if not on.any(): return segs
    med = np.median(e[on]); n = 25; w = np.exp(-(np.arange(-n, n + 1) / 9.) ** 2); w /= w.sum(); out = {}; g = {}
    for k, v in env.items():
        wrap = k == 'loop'; sm = lambda a: np.convolve(np.pad(a, n, mode='wrap' if wrap and len(a) > n else 'edge'), w, 'valid'); over = 20 * np.log10(np.sqrt(sm(v ** 2)) / med + 1e-9); g[k] = sm(-np.clip(over - free, 0, 14) * slope)
    if 'intro' in g and 'loop' in g: m = min(20, len(g['intro'])); u = np.linspace(0, 1, m); g['intro'][-m:] = g['intro'][-m:] * (1 - u) + g['loop'][0] * u
    for k, x in segs.items():
        t = np.arange(len(x)) / hop - .5; a = g[k]; pos = np.arange(len(a)); G = np.interp(t, np.r_[-1, pos, len(a)], np.r_[a[-1], a, a[0]] if k == 'loop' else np.r_[a[0], a, a[-1]]); out[k] = x * (10 ** (G / 20)).astype(np.float32)[:, None]
    return out

def produce(id, out):
    c = build(id); rep = R.render_cue(c, write=False); segs = rep['_segs']; main = 'loop' if 'loop' in segs else 'full'; sit = FIERCE if id.startswith('boss') or id in ('bastion', 'kilns') else SIT; g = {}
    for r in list(segs[main]):
        q = ride({k: v[r] for k, v in segs.items() if r in v}, RIDE.get(r, .5))
        if r in EVEN.get(id, {}): q = ride(q, EVEN[id][r], .5)
        for k, x in q.items(): segs[k][r] = x
    lead = [r for r in segs[main] if r == 'lead'] or ['arp']; ref = -20
    for r, x in segs[main].items(): a = active_lufs(x); g[r] = 10 ** ((ref + sit[r] - (0 if 'lead' in segs[main] else sit[lead[0]]) - a) / 20) if a > -80 else 1
    for r in g: g[r] = min(g[r], 10 ** (dict(lead=6, counter=2, drums=4, bells=5).get(r, 6) / 20))   # a quiet part stays a quiet part: never drag its room noise up with it
    for r, db in TRIM.get(id, {}).items(): g[r] *= 10 ** (db / 20)
    mix = {k: sum(x * g[r] for r, x in v.items()) for k, v in segs.items()}
    mix = ride(mix, .4, 2)
    if c.loop:
        body = mix['loop']; intro_n = rep.get('intro_samples', 0) - len(body) if 'intro' in mix else 0; first = mix['intro'] if 'intro' in mix else body; whole = np.concatenate([first, body, body[:SR]])
    else: whole, intro_n, body = mix['full'], 0, mix['full']
    # a gentle shelf of air, then level: as loud as the old music was, with the peaks caught softly
    whole = dsp.eq_chain(whole.astype(np.float32), [('hpf', 28), ('lshelf', 110, 2.5), ('peak', 330, -2.5, .7), ('peak', 2600, 1.2, .8), ('hshelf', 8000, 2.5)])
    # width: the low notes sit in the middle, and the sides never outweigh it (a hall, not a hole)
    m, d = whole.mean(1), dsp.apply((whole[:, 0] - whole[:, 1])[:, None] / 2, dsp.hpf(140))[:, 0]; d = d * min(1, 10 ** (-7 / 20) * float(np.sqrt((m ** 2).mean() / ((d ** 2).mean() + 1e-12)))); whole = np.stack([m + d, m - d], 1).astype(np.float32); target = -15.5 if sit is FIERCE else -16.5; whole = whole * 10 ** ((target - dsp.lufs(whole)) / 20)
    pk = dsp.true_peak_db(whole)
    if pk > -1.5: whole = whole * dsp.limiter_gain(whole, -1.7)[:, None]
    if not c.loop: n = min(len(whole), SR); whole[-n:] *= np.linspace(1, 0, n, dtype=np.float32)[:, None] ** 2
    os.makedirs(out, exist_ok=True); p = os.path.join(out, id + '.ogg'); w = np.clip(whole, -1, 1)
    with sf.SoundFile(p, 'w', SR, 2, format='OGG', subtype='VORBIS', compression_level=.35) as f:
        for i in range(0, len(w), 65536): f.write(w[i:i + 65536])
    ld = os.path.join(HERE, 'out', 'loops'); os.makedirs(ld, exist_ok=True); open(os.path.join(ld, id), 'w').write(f'{id} {intro_n / SR:.6f} {len(body) / SR if c.loop else 0:.6f}' if c.loop else f'{id} 0.000000 {len(whole) / SR:.6f}')
    R.spectrogram(whole, os.path.join(HERE, 'out', id + '.png'), id)
    bad = {k: (v['warnings'][:3], len(v['range_violations']), len(v['stretch_warnings'])) for k, v in rep['tracks'].items() if v['warnings'] or v['range_violations']}
    gr = pk - dsp.true_peak_db(whole)
    print(f"{id}: {len(whole) / SR:.1f}s lufs {dsp.lufs(whole):.1f} peak {dsp.true_peak_db(whole):.1f} (caught {gr:.1f}) seam {rep.get('seam_residual_db')} took {rep['render_seconds']}s | gains " + ' '.join(f'{r}{20 * math.log10(v):+.0f}' for r, v in g.items()) + (f' | odd {bad}' if bad else ''), flush=True)

if __name__ == '__main__':
    out = os.path.join(HERE, 'out', 'ogg')
    for a in sys.argv[1:]: produce(a, out)
