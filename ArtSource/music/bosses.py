"""Every boss's own music (THEMES.md says who they are and why it sounds like that). Written as text, like late.py; who plays what stands under each tune.
   python -I bosses.py  -> lists the tunes and points at notes that rub against their chord."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.path.insert(0, os.path.join(HERE, 'orch'))
import late; from late import M, H, R, P, D, fig, bass, pad, chop, land, end, V, marks; from arrangements import tune
late.TUNES = TUNES = {}
def Tune(id, bpm, swing=0): return late.Tune(id, bpm, swing)
T44 = [(16, (0, 4, 8, 12))]; T34 = [(12, (0, 4, 8))]; T68 = [(12, (0, 6))]; T98 = [(18, (0, 6, 12))]; T54 = [(20, (0, 4, 8, 12, 16))]
FIT = []
def up(T, k):
    for p in T.d['pats'].values():
        for e in (e for n in p['tr'].values() for e in n): e[2] = [x + k if not isinstance(x, str) else x for x in e[2]]
def fits(name, m, h):
    """Notes that stay should belong to their chord."""
    for q, l, ns, v in m.e:
        c = [x for x in h if x[0] <= q < x[0] + x[1]]
        if l >= 4 and c and not marks(v).strip("'_,;=^~$%"):
            for p in ns:
                if p % 12 not in c[0][2] and p % 12 != c[0][3]:
                    clash = any((p - x) % 12 in (1, 11) for x in c[0][2]); FIT.append(f"{name} step {q} ({l}): {late.midi and 'C C# D Eb E F F# G Ab A Bb B'.split()[p % 12]}{p // 12 - 1} over {[('C C# D Eb E F F# G Ab A Bb B'.split())[x] for x in c[0][2]]}{'  CLASH' if clash else ''}")
    return m
def echo(m, k): return R(k) + m[0:m.n - k]
def every(n, bar, **pats): return D(n, **{k: v for k, v in pats.items()})

# ==================================================================================================== Gnarlknot: two tunes tied up in each other, and neither can get out
def gnarlknot():
    id = 'boss_gnarlknot'; T = Tune(id, 168); U = 12
    a = M("D5;:4 E5:2 F5:2 G5 A5 | A5,:4 G5':2 F5:4 D5':2 | C5;:4 D5:2 E5 F5 G5 | E5^:4 C5':2 G4:4 C5':2 | D5;:4 E5:2 F5 G5 A5 | D6':2 C6 A5 G5 F5 G5 | A5,:2 G5 E5 C5 D5 E5 | D5!:6 D5':2 A4' -", U)
    a2 = a[0:72] + M("A5,:2 G5 E5 G5 E5 C#5 | D5!:6 D5':2 D5' -", U)
    h = H('Dm Dm C C Dm Dm C Dm', U); h2 = H('Dm Dm C C Dm Dm A Dm', U)
    low = M("D3':2 - A3' D3' - A3' | D3' - A3' D3' - F3' | C3' - G3' C3' - G3' | C3' - G3' C3' - E3' | D3' - A3' D3' - A3' | D3' - A3' D3' - A3' | C3' - G3' A3' - C#3' | D3' - A3' D3' - -", U)
    foot = D(12, thud='x.....x.....', tamb='....x.....x.', fing='x...x.x...x.')
    T.sec('intro', T68, fiddle=M("D5!+A4:6 - | D5!+A4:6 - | -:12 | -:4 A4':2 B4' C5' C#5' ", U), bun=M("-:6 D3!:4 A2':2 | -:6 D3!:4 A2':2 | D3':2 E3' F3' G3' F3' E3' | D3!:6 -", U), stamp=D(48, thud='x.....x.....x.....x.....x.....x.....x.....x.....', slap='......x...........x.............................', tamb='....................................x.x.x.x.x.x.'))
    T.sec('A', T68, fiddle=fits(id, a, h) + a2, bun=low * 2, stamp=foot * 16)
    # the knot: the same tune a bar behind itself, over a drone, in two keys' worth of tangle
    k = M("A4;:4 D5:2 E5 F5 D5 | G5,:4 F5:2 E5 D5 C5 | A4:4 D5:2 F5 E5 D5 | A5,:6 G5:2 F5 E5 | D5:4 F5:2 A5 G5 F5 | G5,:4 E5:2 C5 E5 G5 | F5:2 E5 D5 A4 C5 E5 | D5!:6 -", U)
    T.sec('B', T68, fiddle=k, bun=echo(k, 12).t(-24), third=(echo(k, 24)).t(-12), drone=M('D3+A3:96', None), low=M("D2:12 " * 8, None), stamp=foot * 8)
    b = M("F5,:4 E5:2 D5:4 A4':2 | Bb4:4 D5:2 F5:4 D5':2 | C5;:4 E5:2 G5:4 E5':2 | F5%:6 E5:2 D5 C5 | Bb4;:4 D5:2 F5:2 E5 D5 | C5:2 A4 C5 F5 E5 C5 | E5,:4 G5:2 E5 C#5 A4 | D5!:6 A4':2 B4' C#5'", U); hb = H('Dm Bb C F Bb F A Dm', U)
    T.sec('C', T68, 1.06, fiddle=fits(id, b, hb), bun=bass(hb, 'r..5..R..5..', 'C3'), under=pad(hb, 'A3', 'E4', 2), low=bass(hb, 'r.....5.....', 'C2'), stamp=foot * 4 + D(48, thud='x..x..x..x..', tamb='x.x.x.x.x.x.', ten='............x..x..x.x.x.' ))
    T.sec('A2', T68, 1.06, fiddle=a + a2, bun=low * 2, third=(echo(a, 12)).t(-12) + (echo(a2, 12)).t(-12), low=bass(h + [(q + 96, d, p, b) for q, d, p, b in h2], 'r.....5.....', 'C2'), stamp=D(192, thud='x.....x..x..', tamb='x.x.x.x.x.x.', fing='x.x.x.x.x.x.'))
    tune(id, 'hall', dict(intro=.8, A=.78, B=.76, C=.86, A2=.92), rub=.012, brass=0, sweep=0, orn=.5, fiddle=('lead', dict(A2='vn+fl@1*.5', **{'*': 'vn'})), bun=('lead', dict(A='bns', B='bn', C='bns+kcs1*.7', A2='bns+kcs1*.8', intro='bn')), third=('counter', 'cl'), under=('pad', 'low'), drone=('pad', 'duo'), low=('bass', 'pz'), stamp=('drums', 'hand'))

# ==================================================================================================== the Burrwarden: found a bit of light and wrapped itself round it. A heavy, kind waltz; every phrase begins on the note the last one ended on
def mossmother():
    id = 'boss_mossmother'; T = Tune(id, 116); U = 12
    a = M("C4;:8 F4:4 | A4,:8 G4:4 | F4:8 D4:4 | C4:10 -:2 | C4;:8 F4:4 | A4:8 C5:4 | Bb4,:8 G4:4 | A4:10 -:2 | A4;:8 C5:4 | D5:8 C5:4 | Bb4,:8 F4:4 | G4:10 -:2 | G4:8 Bb4:4 | A4:6 G4:2 F4:4 | E4;:8 G4:4 | F4:10 -:2", U)
    h = H('F F/A Dm F/C F F/A Gm F F Bb Bb C Gm F/C C7 F', U)
    b = M("F4;:8 A4:4 | D5,:8 C5:4 | Bb4:8 A4:4 | A4:10 -:2 | A4;:8 C5:4 | F5,:8 Eb5:4 | D5:8 C5:4 | C5:10 -:2 | C5;:8 Bb4:4 | Ab4,:8 F4:4 | G4:8 Bb4:4 | C5:10 -:2 | D5,:8 Bb4:4 | A4:6 G4:2 F4:4 | G4$:8 E4:4 | F4:10 -:2", U)
    hb = H('Dm Dm Gm Dm F F7 Bb C C7 Fm C7 F Bb F/C C7 F', U)
    oom = lambda c, p='r...........': bass(c, p, 'F1'); pah = lambda c: chop(c, '....x---o---', 'A3', 'E4', 3)
    T.sec('intro', T34, tu=M("F2!:10 -:2 | C2!:10 -:2 | F2:4 A2 C3 | F2!:10 -:2", U), pah=pah(H('F C7 F F', U)), feet=D(48, BD='x...........', tamb='....o...o...'))
    T.sec('A', T34, horn=fits(id, a, h), tu=oom(h), pah=pah(h), reeds=R(96) + M("F5,:4 E5 F5 | -:12 | D5:4 C5 D5 | E5:4 G5' E5' | D5:4 G5 Bb5 | C6,:4 A5 F5 | G5:2 F5 E5 D5 E5 C5 | F5':4 C5' F5'", U), feet=D(192, thud='x...........', tamb='....o...o...'))
    T.sec('B', T34, song=fits(id, b, hb), tu=oom(hb), hug=pad(hb, 'A3', 'F4', 3), harp=fig(hb, '..123454321.', 'F3', U), feet=D(192, thud='x...........'))
    # someone comes for the light: the same waltz with its fists up
    T.sec('A2', T34, 1.1, horn=a, tu=oom(h, 'r.......5...'), low=bass(h, 'r...r...r...', 'F1'), pah=chop(h, '....X---x---', 'A3', 'E4', 3), reeds=fig(h, '4.3.4.5.4.3.', 'F4', U), feet=D(192, BD='x...........', b='............x...........', c='....x...x...', tamb='..x...x...x.'))
    tune(id, 'hall', dict(intro=.72, A=.7, B=.72, A2=.9), rub=.04, brass=0, sweep=0, orn=.9, horn=('lead', dict(A2='hns+vc', **{'*': 'hn1'})), song=('lead', 'vc'), tu=('counter', 'tu'), reeds=('counter', dict(A2='cls', **{'*': 'cl'})), hug=('pad', 'low'), pah=('pad', 'low'), harp=('arp', 'harp'), low=('bassline', 'spic'), feet=('drums', 'hand'))

# ==================================================================================================== the Brass Beetle: a clockwork march. Its best bell was cast half a step flat and it is very proud of it
def brassbeetle():
    id = 'boss_brassbeetle'; T = Tune(id, 132); U = 16
    a = M("G4':2 C5' E5' G5' -:4 E5':2 G5' | F5,:2 E5 D5 C5 D5':4 G4' | G4':2 B4' D5' F5' -:4 D5':2 F5' | E5,:2 D5 C5 B4 C5':4 G4' | G4':2 C5' E5' G5' -:4 E5':2 G5' | A5,:2 G5 F5 E5 F5':4 A4' | A4':2 D5' F5' A5' G5 F5 D5 B4 | C5!':4 G4':2 G4' C5!':4 -", U)
    h = H('C C:8 G:8 G7 C C F Dm:8 G7:8 C', U)
    bell = M("-:8 B5!:8 | -:16 | -:8 B5!:8 | -:16 | -:8 B5!:8 | -:16 | -:16 | -:12 B5!:4", U)
    b = M("C5:4 F4:2 A4 C5:4 D5:2 C5 | Bb4,:4 G4 C5' - | C5:4 F4:2 A4 C5:4 F5 | E5,:2 D5 C5 Bb4 C5:8 | D5,:4 Bb4 D5:2 F5 D5 Bb4 | C5,:4 A4 C5:2 F5 C5 A4 | G4:2 A4 Bb4 C5 D5 C5 Bb4 G4 | F4!:4 C4':2 C4' F4!:4 -", U)
    hb = H('F Gm:8 C7:8 F C7 Bb F Gm:8 C7:8 F', U)
    c = M("C4!:4 Eb4:2 D4 C4':4 G3' | C4:4 D4:2 Eb4 F4':4 G4' | Ab4!:4 G4:2 F4 Eb4':4 C4' | D4:8 G3 | Eb4!:4 G4:2 F4 Eb4':4 Bb3' | Ab3:4 C4:2 Eb4 Ab4':4 C5' | B4!:4 D5:2 B4 G4':4 F4' | Eb4!:4 G4':2 G4' C4!:4 -", U)
    hc = H('Cm Cm Ab G Eb Ab G7 Cm', U); um = lambda c: bass(c, 'r.......5.......', 'C2'); pa = lambda c, p='....x.......x...': chop(c, p, 'E4', 'C5', 3)
    march = D(32, snr='x...x.x.x...x...x...x.x.x.xxx...', tri='....o.......o...', BD='o.......o.......'); tick = D(16, clav='x...o...x...o...')
    T.sec('intro', T44, wind=D(64, ratch='X.......X.......X...X...X.X.X.X.................................', tri2='................................................x...............', clav='................................x...o...x...o...x...o...x...o...'), bell=M("-:16 | -:16 | -:16 | -:8 B5!:8", U), um=R(32) + um(H('C G7', U)))
    T.sec('A', T44, toy=fits(id, a, h) * 2, bell=bell * 2, um=um(h) * 2, pa=pa(h) * 2, low=R(128) + bass(h, 'r...5...r...5...', 'C3'), wind=(tick * 8) + (march * 4))
    T.sec('B', T44, proud=fits(id, b, hb), bell=M("-:12 B5!:4 | -:16 | -:12 B5!:4 | -:16 | -:12 B5!:4 | -:16 | -:16 | -:8 B5!:8", U), um=um(hb), pa=pa(hb, '..x...x...x...x.'), pic=M("-:16 | -:8 G5':2 A5' Bb5' G5' | -:16 | -:8 G5:1 A5 Bb5 C6 D6 E6 F6 G6 | F6%:8 D6:4 Bb5 | C6%:8 A5:4 F5 | -:16 | -:8 A5':2 C6' F6':4", U), wind=march * 4)
    # somebody has wound it too far
    T.sec('C', T44, 1.12, big=fits(id, c, hc), um=bass(hc, 'r...5...r...5...', 'C2'), pa=pa(hc, 'x.x.x.x.x.x.x.x.'), bell=M("-:12 B5!:4 | " * 8, U), pic=fig(hc, '4.5.6.5.4.5.6.7.', 'C5', U), wind=D(128, snr='x.xxx.xxx.xxx.xx', BD='x...x...x...x...', anv='............x...', ratch='................................................................................................................X...X...X.X.X.X.'))
    T.sec('A2', T44, 1.12, toy=a, big=(R(8) + M("C4:4 E4:4", None) + R(112)), bell=bell, um=bass(h, 'r...5...r...5...', 'C2'), pa=pa(h, '..x...x...x...x.'), low=bass(h, 'r...5...r...5...', 'C3'), wind=D(128, snr='x...x.x.x.xxx.x.', BD='x.......x.......', cym='x' + '.' * 63, tri='....x.......x...'))
    tune(id, 'hall', dict(intro=.8, A=.76, B=.8, C=.9, A2=.92), rub=0.004, brass=0, sweep=0, orn=.3, toy=('lead', dict(A='tpm+xyl*.8', A2='tps+xyl@1*.8+fls')), proud=('lead', 'tp@-1+hns@-1'), big=('lead', 'tb+hns'), pic=('counter', 'fls'), bell=('bells', 'tub*1.7+glock*1.2'), um=('counter', 'tu'), pa=('arp', dict(A='bns+cls', **{'*': 'cls+obs'})), low=('bassline', 'pz'), wind=('drums', 'war'))

# ==================================================================================================== Petalmaw sings to you, very sweetly. Do not come closer
def petalmaw():
    id = 'boss_petalmaw'; T = Tune(id, 144); U = 12
    a = M("A4:6 B4:2 C5:4 | E5,:10 -:2 | D5:6 C5:2 B4:4 | C5:6 -:6 | F5a:6 E5:2 D5:4 | C5,:8 A4:4 | B4$:8 D5:4 | G#4:6 -:6 | A4:6 B4:2 C5:4 | E5,:10 -:2 | G5a:6 F5:2 E5:4 | F5:6 -:6 | F5,:6 E5:2 D5:4 | C5:4 E5 A5 | G#5$:8 B4:4 | A4:6 -:6", U)
    h = H('Am Am E7 Am Dm Am E7 E Am Am C7 F Dm Am E7 Am', U)
    snap = M("-:12 | -:12 | -:12 | -:6 E3+C4!:1 - E4+C5!:4 | -:12 | -:12 | -:12 | -:6 E3+B3!:1 - G#4+E5!:4 | -:12 | -:12 | -:12 | -:6 F3+C4!:1 - A4+F5!:4 | -:12 | -:12 | -:12 | -:6 A3+E4!:1 - C5+A5!:4", U)
    jaws = D(192, slap='.' * 44 + 'x...' + '.' * 44 + 'x...' + '.' * 44 + 'x...' + '.' * 44 + 'x...', clav='.' * 42 + 'x.x...' + '.' * 42 + 'x.x...' + '.' * 42 + 'x.x...' + '.' * 42 + 'x.x...')
    b = M("G5:6 E5:2 C5:4 | D5,:10 -:2 | F5:6 D5:2 B4:4 | C5:8 E5:4 | A5,:8 G5:4 | F5:4 A4 C5 | E5:4 D5 B4 | C5:6 -:6 | E5:6 C5:2 A4:4 | B4,:10 -:2 | D5:6 B4:2 G4:4 | A4:8 C5:4 | F5a:8 E5:4 | D5:4 F5 A5 | G#5$:8 E5:4 | E5:12", U)
    hb = H('C G G7 C Am F G7 C Am Em G Am F Dm E7 E', U)
    tune2 = M("A4!:4 C5:2 B4 A4':4 | E5!:4 G5:2 F5 E5':4 | D5!:4 F5:2 E5 D5':4 | C5:2 D5 E5 C5 A4':4 | F5!:4 A5:2 G5 F5':4 | E5!:4 C5':4 A4' | B4:2 C5 D5 E5 F5 G#5 | A5!:6 -:6", U); h2 = H('Am Am Dm Am F Am E7 Am', U)
    T.sec('intro', T34, harp=fig(H('Am E7 Am E7', U), '012345432345', 'A3', U), her=M("-:12 | -:12 | E5,:10 -:2 | G#4:6 -:6", U), jaws=D(48, slap='.' * 44 + 'x...', clav='.' * 42 + 'x.x...'), under=pad(H('Am E7 Am E7', U), 'C4', 'B4', 3))
    T.sec('A', T34, her=fits(id, a, h), snap=snap, harp=fig(h, '0..2.43.4.2.', 'A2', U), under=pad(h, 'C4', 'B4', 3), jaws=jaws)
    T.sec('B', T34, her=fits(id, b, hb), wind=M("-:12 | -:2 B5:2 D6 G6 F6 D6 | -:12 | -:4 G5 C6 | -:12 | -:12 | -:12 | -:4 E6:2 D6 C6 G5 | -:12 | -:2 G5:2 B5 E6 D6 B5 | -:12 | -:4 E5 A5 | -:12 | -:12 | -:12 | -:12", U), harp=fig(hb, '0.2345432.43', 'C3', U), low=bass(hb, 'r-----------', 'C2'), under=pad(hb, 'C4', 'B4', 3))
    # and there it is
    T.sec('C', T34, 1.42, bite=fits(id, tune2, h2) + tune2, chew=fig(h2, '0.01.10.0210', 'A2', U) * 2, gnaw=chop(h2, 'X---..x-x-..', 'A3', 'F4', 3) * 2, low=bass(h2, 'r...r.r...5.', 'A1') * 2, shriek=R(96) + M("E5:12 | G5 | F5 | E5 | A5 | A5 | G#5 | A5:6 -:6", U), jaws=D(192, slap='x...........', clav='..x.x.x...x.', b='x.......x...', tams='x.x.x.x.x.x.'))
    T.sec('A2', T34, 1.1, her=a, wind=echo(a, 4).t(12), harp=fig(h, '012343454321', 'A2', U), snap=snap, under=pad(h, 'C4', 'B4', 3), low=bass(h, 'r-------5---', 'A1'), jaws=jaws & D(192, thud='x...........', tri='........o...'))
    tune(id, 'act3', dict(intro=.6, A=.64, B=.68, C=.92, A2=.76), rub=.05, brass=0, sweep=0, orn=.4, her=('lead', 'solof'), wind=('counter', dict(A2='glass', B='fl')), snap=('stab', 'all'), bite=('lead', 'vn+v1*.8+ob*.8'), shriek=('counter', 'chf'), chew=('ost', 'spic'), gnaw=('pad', 'low'), harp=('arp', 'harp'), under=('pad', dict(A='glass', intro='glass', **{'*': 'low'})), low=('bass', dict(B='cbo', A2='cbo', C='pz')), jaws=('drums', 'hand'))

# ==================================================================================================== the Glassmoths: two sisters. One begins a sentence, the other ends it
def glassmoths():
    id = 'boss_glassmoths'; T = Tune(id, 150); U = 18
    one = M("F#5:4 B5:2 D6:4 C#6:2 B5:6 | -:18 | E5:4 A5:2 C#6:4 B5:2 A5:6 | -:18 | G5:4 B5:2 E6:4 D6:2 C#6:6 | -:18 | F#5:2 B5 D6 F#6 E6 D6 C#6 B5 A#5 | -:18", U)
    two = M("-:18 | D5%:10 C#5:2 B4:6 | -:18 | C#5%:10 B4:2 A4:6 | -:18 | E5%:10 D5:2 C#5 D5 E5 | -:18 | B4:6 F#5:4 D5:2 B4:6", U)
    h = H('Bm Bm A A Em Em F# Bm', U)
    b1 = M("D6,:12 A5:6 | B5:4 C#6:2 D6:12 | G5:12 B5:6 | A5:4 B5:2 A5:12 | F#6,:12 D6:6 | E6:4 D6:2 B5:12 | C#6$:12 E6:6 | D6:4 C#6:2 A#5:12", U); b2 = M("F#5:12 D5:6 | D5:4 E5:2 F#5:12 | D5:12 G5:6 | F#5:4 G5:2 F#5:12 | A5:12 F#5:6 | G5:4 F#5:2 D5:12 | E5:12 G5:6 | F#5:18", U); hb = H('D Bm G D D Em A F#', U)
    wing = lambda c, p='012345432345432123': fig(c, p, 'F#4', U)
    T.sec('intro', T98, wings=wing(H('Bm Bm F# F#', U), '0.2.4.5.4.2.3.2.1.'), pane=pad(H('Bm Bm F# F#', U), 'F#5', 'D6', 2), low=M('B1:36 | F#1:36', None), dust=D(72, tri2='x.................'))
    T.sec('A', T98, one=fits(id, one, h), two=fits(id, two, h), wings=wing(h, '0.2.4.5.4.2.3.2.1.'), low=bass(h, 'r-----5-----R-----', 'B1'), dust=D(144, tri='x...........o.....', fing='x...o.x...o.x...o.'))
    T.sec('B', T98, one=fits(id, b1, hb), two=fits(id, b2, hb), harp=wing(hb), pane=pad(hb, 'F#5', 'D6', 2), under=pad(hb, 'A3', 'F#4', 2), low=bass(hb, 'r-----------------', 'B1'))
    # both at once, wing against wing
    c1 = M("B5':2 A#5' B5' C#6 D6 C#6 B5 F#5 D5 | E6':2 D#6' E6' F#6 E6 D6 C#6 B5 A5 | D6:2 C#6 B5 A5 G5 F#5 E5 F#5 G5 | F#5':2 A#5' C#6' F#6:6 E6:2 D6 C#6 | B5':2 A#5' B5' D6 C#6 B5 F#6 E6 D6 | G6,:6 F#6:2 E6 D6 C#6 B5 A5 | A#5:2 C#6 E6 G6 F#6 E6 D6 C#6 A#5 | B5!:6 F#5':2 D5' F#5' B5!':2 - -", U)
    c2 = M("D5':2 F#5' B5' F#5:6 D5 | E5':2 A5' C#6' A5:6 E5 | G5:6 D5 B4 | A#4:2 C#5 F#5 A#5:12 | F#5':2 D5' F#5' B5:6 F#5 | B5:6 G5 E5 | F#5:6 C#5 E5 | D5!:6 D5':2 B4' D5' B4!':2 - -", U); hc = H('Bm A G F# Bm Em F#7 Bm', U)
    T.sec('C', T98, 1.14, one=c1 + c1, two=c2 + echo(c1, 6).t(-12)[0:126] + c2[126:144], wings=wing(hc, '0.1.2.3.2.1.2.1.0.') * 2, low=bass(hc, 'r.....5.....r.5.R.', 'B1') * 2, under=pad(hc, 'A3', 'F#4', 3) * 2, dust=D(288, fing='x.x.x.x.x.x.x.x.x.', tri='x.....x.....x.....', k='x.....x.....x.....', belt='x' + '.' * 143))
    tune(id, 'act3', dict(intro=.6, A=.68, B=.72, C=.88), eq=[('peak', 430, -1.5, 1.), ('hshelf', 6000, 2.5)], rub=.03, brass=0, sweep=0, orn=.6, one=('lead', 'fl'), two=('counter*1' and 'lead', 'vn'), wings=('arp', dict(C='cel*.8+harp', **{'*': 'cel'})), harp=('arp', 'charp'), pane=('pad', 'glass'), under=('pad', 'low'), low=('bass', dict(C='pz', **{'*': 'cbo'})), dust=('drums', 'hand'))

# ==================================================================================================== the Wickwidow: a lament over a bass that can only go down. She has sung it for every one of them
def wickwidow():
    id = 'boss_wickwidow'; T = Tune(id, 72); U = 12
    g = 'Gm D/F# Dm/F C/E Eb Cm/Eb D Gm'; h = H(g, U); ground = bass(h, 'r-----------', 'D2')
    v1 = M("D5a:8 C5:4 | A4:10 -:2 | F4:4 A4 D5 | E5a:8 C5:4 | G4:4 Bb4 Eb5 | C5,:8 G4:4 | A4$:8 F#4:4 | G4:10 -:2", U)
    v2 = M("G5a:6 F5:2 D5:4 | F#5,:8 D5:4 | F5a:6 E5:2 D5:4 | E5:4 G5:6 E5:2 | G5:4 Eb5 Bb4 | C5:4 Eb5 G5 | F#5$:8 D5:4 | G4:10 -:2", U)
    vc = M("G3:4 Bb3 D4 | C4a:8 A3:4 | A3:4 F3 D4 | G3a:8 C4:4 | Bb3:4 Eb4 G4 | Eb4a:8 C4:4 | D4$:8 C4:4 | Bb3:8 A3:4", U)
    drip = lambda c, p: fig(c, p, 'D5', U)
    T.sec('intro', T34, ground=bass(H('Gm D/F# Dm/F D', U), 'r-----------', 'D2'), drip=drip(H('Gm D/F# Dm/F D', U), '4.....2.....'))
    T.sec('A', T34, her=fits(id, v1, h), ground=ground, drip=drip(h, '4.....2...1.'))
    T.sec('B', T34, her=fits(id, v2, h), cello=fits(id, vc, h).t(-0), ground=ground, wax=pad(h, 'G3', 'Eb4', 3), drip=drip(h, '..4...3...2.'))
    # what she remembers: the major key, for eight bars
    hm = H('Bb F/A Gm Dm Eb Bb/D Cm D', U); mm = M("F5a:8 D5:4 | C5:4 F5 A4 | Bb4,:8 D5:4 | F5:8 -:4 | G5a:8 F5:2 Eb5 | D5:4 F5 Bb4 | C5,:4 Eb5 G5 | F#5:8 -:4", U)
    T.sec('C', T34, her=fits(id, mm, hm), harp=fig(hm, '0.2.3.4.3.2.', 'D3', U), ground=bass(hm, 'r-----------', 'D2'), wax=pad(hm, 'G3', 'Eb4', 3), reed=M("-:8 F4:4 | A4:12 | G4:4 F4 G4 | A4:8 D5:4 | Bb4:12 | F4:8 D4:4 | G4:12 | A4:8 C5:4", U))
    T.sec('D', T34, cello=v2.t(-12), her=M("-:12 | -:12 | A4:8 -:4 | C5a:8 -:4 | -:12 | Eb5a:8 C5:4 | A4:8 F#4:4 | G4:10 -:2", U), wax=pad(h, 'G3', 'Eb4', 3), ground=ground, drip=drip(h, '4.3.2.4.3.2.'), heart=D(96, thud='x...........'))
    tune(id, 'act3', dict(intro=.42, A=.48, B=.6, C=.62, D=.7), calm=1, rub=.12, orn=.7, her=('lead', 'solof2'), cello=('lead', dict(B='vc', D='vc')), reed=('counter', 'cl'), wax=('pad', dict(D='sec', **{'*': 'low'})), harp=('arp', 'harp'), drip=('bells', 'cel'), ground=('bass', dict(intro='cbo', A='cbo', **{'*': 'cb'})), heart=('drums', 'hand'))

# ==================================================================================================== the Ossuary Knight: still on guard. There has been nothing to guard for longer than anyone can say
def ossuary():
    id = 'boss_ossuaryknight'; T = Tune(id, 66); U = 16
    a = M("G3:6 Ab3:2 G3:4 C4 | Bb3a:6 Ab3:2 G3:8 | F3:6 G3:2 Ab3:4 C4 | G3,:10 -:6 | G3:6 Ab3:2 G3:4 Eb4 | D4a:6 C4:2 Bb3:8 | Ab3,:4 C4 F3 D3 | C3:10 -:6", U)
    h = H('Cm Eb Fm Cm Cm Gm Fm:8 G:8 Cm', U)
    horn = M("-:16 | -:16 | -:16 | -:4 C4:2 C4 G4:8 | -:16 | -:16 | -:16 | -:4 G3:2 G3 C4:8", U)
    b = M("Eb4:6 F4:2 G4:4 Eb4 | Ab4,:6 G4:2 F4:8 | Bb4a:6 Ab4:2 G4:4 Eb4 | F4:12 -:4 | Eb4:6 F4:2 G4:4 Bb4 | C5,:6 Bb4:2 Ab4:8 | G4a:6 F4:2 Eb4:4 D4 | Eb4:4 D4 B3 -", U); hb = H('Eb Ab:16/C Eb Bb Eb Ab Eb/G:8 Bb:8 Cm:8 G:8'.replace('Ab:16/C', 'Fm'), U)
    b = M("Eb4:6 F4:2 G4:4 Eb4 | Ab4,:6 G4:2 F4:8 | Bb4a:6 Ab4:2 G4:4 Eb4 | F4:12 -:4 | Eb4:6 F4:2 G4:4 Bb4 | C5,:6 Bb4:2 Ab4:8 | G4a:4 Eb4 F4 D4 | C4:4 Eb4 D4 -", U)
    walk = lambda c: bass(c, 'r-----..5-----..', 'G1'); step = D(32, thud='x..xx...x..xx...x..xx...x.x.x...'); mufl = D(32, ten2='o..oo...o..oo...o..oo...o.o.o...', thud='x.......x.......x.......x.......')
    T.sec('intro', T44, step=mufl, far=M("-:4 C4:2 C4 G4:8 | -:16", U), low=M('C2:16 | C2:16', U))
    T.sec('A', T44, cello=fits(id, a, h), far=horn, step=mufl * 4, low=walk(h))
    # the court as it was: candles lit, everybody still alive
    T.sec('B', T44, horn=fits(id, b, hb), harp=fig(hb, '0.2.3.4.5.4.3.2.', 'C3', U), under=pad(hb, 'G3', 'Eb4', 3), low=bass(hb, 'r---------------', 'G1'), chime=M("G5:16 | Ab5 | Bb5 | F5 | G5 | C6 | Bb5 | G5:8 D5", U))
    c = M("C5:6 D5:2 Eb5:4 C5 | G5a:6 F5:2 Eb5:8 | F5:6 Eb5:2 C5:4 Ab4 | G4:12 -:4 | C5:6 D5:2 Eb5:4 G5 | Ab5a:6 G5:2 F5:8 | Eb5,:4 C5 D5$ B4 | C5:12 -:4", U); hc = H('Cm Eb Fm G Cm Fm Cm/G:8 G:8 Cm', U)
    T.sec('C', T44, high=fits(id, c, hc), cello=M("C4:8 G3 | G3 Bb3 | Ab3 C4 | B3:12 -:4 | C4:8 Eb4 | F4 C4 | G3:8 F3 | Eb3:12 -:4", U), men=pad(hc, 'G3', 'Eb4', 3), low=walk(hc), step=D(128, BD='x.......x.......', ten='x..xx...x..xx...x..xx...x.x.x.xx'), bell=M("C4:16 " * 8, None).t(12))
    T.sec('A2', T44, cello=a, viola=M("C4:8 Eb4 | G4a:8 Eb4 | F4 C4 | Eb4:10 -:6 | Eb4:8 G4 | F4a:8 D4 | C4:8 B3 | C4:10 -:6", U), step=mufl * 4, low=walk(h), far=horn)
    tune(id, 'act3', dict(intro=.4, A=.46, B=.55, C=.76, A2=.52), calm=1, rub=.09, orn=.5, cello=('lead', 'vc'), horn=('lead', 'hn1'), high=('lead', 'ob+vn@0*.7'), viola=('counter', 'va'), far=('counter', 'hn1*.7'), under=('pad', 'low'), men=('choir', 'choir'), harp=('arp', 'harp'), chime=('bells', 'chime'), bell=('bells', 'tub'), low=('bass', dict(C='cb', **{'*': 'cbo'})), step=('drums', 'war'))

# ==================================================================================================== the Sporecap Elder: a lullaby for a whole wood, hummed into its beard
def sporecap():
    id = 'boss_sporecap'; T = Tune(id, 104); U = 12
    a = M("C5:6 A4:4 F4:2 | G4,:8 -:4 | A4:4 C5:2 D5:4 C5:2 | A4:8 -:4 | Bb4:6 G4:4 E4:2 | F4:6 A4 | G4:4 A4:2 B4:6 | C5~:8 -:4", U); h = H('F C F F C7 Dm G C', U)
    a2 = M("C5:6 A4:4 F4:2 | G4,:8 -:4 | A4:4 C5:2 F5:4 E5:2 | D5:8 -:4 | Bb4,:6 D5 | C5:4 A4:2 F4:6 | G4~:6 E4 | F4:8 -:4", U); h2 = H('F C F Bb Gm F C7 F', U)
    b = M("F5:6 E5:4 C5:2 | Db5,:8 -:4 | C5:6 Ab4:4 F4:2 | Eb4:8 -:4 | F4:4 Ab4:2 Db5:6 | C5:4 Bb4:2 Ab4:6 | G4:4 Bb4:2 E4:6 | F4:8 -:4", U); hb = H('F Bbm Fm Ab Db Fm C7 F', U)
    kal = lambda c, p='0.2.3.4.3.2.': fig(c, p, 'F4', U)
    T.sec('intro', T68, kal=kal(H('F F Bb C', U)), breath=pad(H('F F Bb C', U), 'A2', 'F3', 2))
    T.sec('A', T68, pipe=fits(id, a, h) + fits(id, a2, h2), kal=(kal(h) + kal(h2)), low=bass(h, 'r-----------', 'F1') + bass(h2, 'r-----------', 'F1'))
    T.sec('B', T68, pipe=fits(id, b, hb), hum=pad(hb, 'C3', 'Ab3', 3), kal=kal(hb, '0.2.4.3.2.1.'), low=bass(hb, 'r-----------', 'F1'), spores=M("-:6 C6:2 Eb6 Ab6 | -:12 | -:6 Ab5:2 C6 F6 | -:12 | -:12 | -:6 F6:2 C6 Ab5 | -:12 | -:12", U))
    # everybody is nearly asleep, and now it is much too loud to be a lullaby
    T.sec('C', T68, 1.16, hum=pad(h, 'C3', 'A3', 3) + pad(h2, 'C3', 'A3', 3), men=(a + a2).t(-12), pipe=echo(a + a2, 6), kal=kal(h, '012343212343') + kal(h2, '012343212343'), low=bass(h, 'r-----5-----', 'F1') + bass(h2, 'r-----5-----', 'F1'), root=D(192, thud='x.....o.....', log='....x.....x.', shaker='o.o.o.o.o.o.') if False else D(192, thud='x.....o.....', log='....x.....x.', tams='o...o.o...o.'))
    tune(id, 'title', dict(intro=.45, A=.55, B=.6, C=.78), calm=1, rub=.1, orn=.8, pipe=('lead', dict(C='rec', **{'*': 'recb'})), men=('lead', 'solom'), hum=('choir', 'choir'), breath=('pad', 'low'), kal=('arp', dict(C='kal+mar@-1*.8', **{'*': 'kal'})), spores=('bells', 'cel'), low=('bass', 'cbo'), root=('drums', 'hand'))

# ==================================================================================================== Hush: you will not hear it. Two notes, a heart, and a great deal of nothing
def hush():
    id = 'boss_hush'; T = Tune(id, 84); U = 16
    hoot = M("-:16 | A4:4 F#4:10 -:2 | -:16 | -:16 | A4:4 F#4:10 -:2 | -:8 A4;:2 F#4:6 | -:16 | -:16", U)
    heart = D(16, thud='x..o............'); mouse = M("-:16 | -:16 | -:8 F#4':1 G4' - F#4' - E4' - - | -:16 | -:16 | -:16 | F#4':1 - G4' A4' - G4' - F#4' -:8 | -:12 E4':1 D4' - -", U)
    cold = lambda c: pad(H(c, 32), 'F#3', 'D4', 2)
    T.sec('intro', T44, heart=heart * 4, air=cold('F#m F#m'))
    T.sec('A', T44, owl=hoot, mouse=mouse, heart=heart * 8, low=M('F#1:64 | D2:32 | C#2:32', None))
    b = M("F#4:6 G4:2 A4:8 | C5a:8 B4 | A4:6 F#4:2 G4:8 | F#4:12 -:4 | D5a:8 C5 | B4:4 A4 G4 F#4 | E4,:8 G4 | F#4:12 -:4", U); hb = H('F#hd C:8 G:8 Am:8 G:8 Bm D7 G Em F#sus4', U)
    T.sec('B', T44, reed=fits(id, b, hb), air=pad(hb, 'F#3', 'D4', 2), heart=heart * 8, low=bass(hb, 'r---------------', 'E1'), eyes=M("-:12 F#6:4 | -:16 | -:12 F#6:4 | -:16 | -:12 A6:4 | -:16 | -:12 G6:4 | -:16", U))
    # wings: no tune at all, only the air it moves
    T.sec('C', T44, 1.2, swoop=pad(H('F#m G F#m G Bm C Bm C', U), 'F#4', 'D5', 3), run=M("-:8 F#4:1 G4 A4 B4 C5 D5 E5 F#5 | G5':2 - - - - - - - | -:8 A4:1 B4 C5 D5 E5 F#5 G5 A5 | Bb5':2 - - - - - - - | -:4 B4:1 C5 D5 E5 F#5 G5 A5 B5 C6 B5 A5 G5 | F#5':2 - - - - - - - | F#5:1 G5 A5 G5 F#5 E5 D5 C5 B4 C5 D5 C5 B4 A4 G4 F#4 | -:16", U), low=M("F#1:16 G1 F#1 G1 B1 C2 B1 C2", None), heart=D(128, thud='x..o....x..o....', rub='x...............................'), owl=M("-:16 | -:16 | -:16 | -:16 | -:16 | -:16 | -:16 | A4!:4 F#4:10 -:2", U))
    T.sec('A2', T44, owl=hoot, far=echo(hoot, 6), heart=heart * 8, low=M('F#1:64 | D2:32 | C#2:32', None), mouse=mouse.t(0), eyes=M("-:16 | -:16 | -:16 | F#6:16 | -:16 | -:16 | -:16 | C#6:16", U))
    tune(id, 'act3', dict(intro=.32, A=.42, B=.5, C=.8, A2=.44), calm=1, rub=.06, orn=.3, owl=('lead', 'recb'), far=('counter', 'recb*.5'), reed=('lead', 'cl@-1'), mouse=('arp', 'pizz'), run=('arp', 'pizz+xyl*.6'), swoop=('pad', 'trem'), air=('pad', 'glass'), eyes=('bells', 'cel'), low=('bass', 'cbo'), heart=('drums', 'war'))

# ==================================================================================================== the Treadle Colossus: it was sewing when they left. The work song always stops one note early, where the thread ran out
def gearwright():
    id = 'boss_gearwright'; T = Tune(id, 124); U = 16
    a = M("A3:4 A3':2 C4' D4:4 E4 | E4,:4 D4:2 C4 D4:4 A3' | A3:4 A3':2 C4' D4:4 E4 | G4,:4 E4:2 D4 C4 B3 -:4 | A3:4 A3':2 C4' E4:4 G4 | A4,:4 G4:2 E4 G4:4 D4' | E4:4 D4:2 C4 D4:4 C4 | A3:4 C4:2 B3 G3 G#3 -:4", U); h = H('Am C:8 D:8 Am G Am C:8 G:8 Dm:8 F:8 Am:8 E:8', U)
    tread = '0.2.1.2.0.2.1.2.'; pedal = D(16, BD='x.......x.......', knock='x.x.x.x.x.x.x.x.'); iron = D(64, anv='.' * 60 + 'x...', brk='....x.......x...' * 4)
    b = M("C5:4 B4:2 A4 E5:8 | D5,:4 C5:2 B4 C5:8 | F5:4 E5:2 D5 C5:4 A4 | B4$:12 -:4 | C5:4 B4:2 A4 E5:8 | G5,:4 F5:2 E5 D5:8 | F5:4 E5:2 D5 C5:4 B4 | A4:4 B4 G#4 -", U); hb = H('Am G:8 C:8 F E Am G F:8 G:8 Am:8 E:8', U)
    T.sec('intro', T44, cog=fig(H('Am Am Am Am', U), tread, 'A2', U), foot=D(64, BD='x.......x.......', knock='................x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.', anv='.' * 60 + 'X...', ratch='x' + '.' * 63))
    T.sec('A', T44, men=fits(id, a, h) * 2, cog=fig(h, tread, 'A2', U) * 2, needle=R(128) + fig(h, '4.4.5.4.4.4.5.4.', 'E5', U), low=bass(h, 'r.......r.......', 'E1') * 2, foot=(pedal * 16) & (iron * 4))
    T.sec('B', T44, song=fits(id, b, hb), cog=fig(hb, '0...2...1...2...', 'A2', U), under=pad(hb, 'A3', 'F4', 3), low=bass(hb, 'r---------------', 'E1'), foot=D(128, knock='x...x...x...x...', tri2='............o...'))
    # the treadle runs away with itself
    T.sec('C', T44, 1.18, men=a, high=echo(a, 2).t(12), cog=fig(h, '0121012101210121', 'A2', U), needle=fig(h, '4545454545454545', 'E5', U), low=bass(h, 'r.r.r.r.r.r.r.r.', 'E1'), hit=M("A2+E3+A3!:2 -:14 | -:16 " * 3 + "| A2+E3+A3!:2 -:14 | -:12 E2+B2+E3!:4", U), foot=D(128, BD='x...x...x...x...', brk='....x.......x...', anv='............X...', s='....x.......x...', knock='xxxxxxxxxxxxxxxx'))
    T.sec('Z', T44, .9, cog=fig(H('Am Am', U), '0.2.1.2.0.2.1...', 'A2', U)[0:24] + R(8), foot=D(32, BD='x.......x...............X.......', knock='x.x.x.x.x...x...x.......x.......', anv='............................x...'))
    tune(id, 'hall', dict(intro=.74, A=.8, B=.72, C=.94, Z=.7), rub=0, brass=0, sweep=0, orn=.4, men=('lead', dict(C='solom+tb+hns*.8', **{'*': 'solom+tb*.6'})), high=('counter', 'cl'), song=('lead', 'va+solom2@-1*.7'), cog=('ost', dict(C='spic', **{'*': 'pluck'})), needle=('arp', 'xyl'), under=('pad', 'low'), low=('bassline', 'pz'), hit=('stab', 'all'), foot=('drums', 'war'))

# ==================================================================================================== the Tin Choir: seven tin voices, still singing the end of a shift that ended years ago. They sing every note of it themselves
def choir():
    U = 16; a = M("B4:4 F#4:2 B4 D5:4 C#5':2 B4' | A4,:6 F#4:2 A4:8 | B4:4 F#4:2 B4 D5:4 E5':2 D5' | C#5,:12 -:4 | D5:4 C#5:2 B4 A4:4 F#4 | G4:4 B4:2 D5 E5,:8 | D5:2 C#5 B4:4 C#5:2 B4 A#4:4 | B4:12 -:4", U); h = H('Bm D:8/F# A:8 Bm F# Bm G Em:8 F#:8 Bm'.replace('D:8/F# A:8', 'D'), U)
    low = M("B2:8 F#2 | D3 A2 | B2 D3 | F#3 C#3 | B2 F#2 | G2:8 B2 | E3:8 F#3 | B2:12 -:4", U)
    b = M("F#5,:6 E5:2 D5:4 C#5 | D5:4 B4:8 -:4 | E5a:6 D5:2 C#5:4 A4 | F#4:12 -:4 | G4:4 B4 E5:6 D5:2 | C#5:4 A4 F#5,:8 | E5:4 D5:2 C#5 B4:4 A#4 | B4:12 -:4", U); hb = H('D Bm A F#m Em F#m:8 F#:8 Em:8 F#:8 Bm', U)
    pip = D(16, clav='x.......x.......', tri2='x...............'); stomp = D(16, thud='x...x...x...x...', knock='..x...x...x...x.')
    def song(id, bpm, big):
        T = Tune(id, bpm)
        T.sec('intro', T44, bell=M("B4!:8 F#5 | B4 F#5", U), beat=D(32, clav='x...x...x...x...', tri2='x...............'))
        if not big:
            T.sec('A', T44, one=fits(id, a, h), beat=pip * 8, low=low)
            T.sec('A2', T44, one=a, two=echo(a, 8).t(-12), beat=(pip * 8) & (stomp * 8), low=low, hum=pad(h, 'B2', 'F#3', 2))
        # one after another, each entering while the last is still singing: seven of them by the end
        r = M("B4:4 C#5:2 D5 F#5:4 D5 | C#5:4 A4:2 B4 C#5:8 | B4:4 D5:2 F#5 E5:4 D5 | C#5:2 B4 A#4 C#5 B4:4 -", U); hr = H('Bm F#m Bm F#', U); rest = R(64)
        T.sec('B', T44, one=r + r + r, two=(R(64) + r + r).t(-0) if False else echo(r + r + r, 32).t(-12), three=echo(r + r + r, 64).t(0), hum=rest + pad(hr, 'B3', 'F#4', 3) + pad(hr, 'B3', 'F#4', 3), low=bass(hr * 1 + [(q + 64 * k, d, p, x) for k in (1, 2) for q, d, p, x in hr], 'r.......5.......', 'B1'), beat=(pip * 12) & (stomp * 12))
        T.sec('C', T44, **{**dict(one=fits(id, b, hb), high=pad(hb, 'F#4', 'D5', 2), hum=pad(hb, 'B2', 'F#4', 4), low=bass(hb, 'r-------5-------', 'B1'), beat=(stomp * 8) & D(128, tamb='....x.......x...', b='x.......x.......')), **(dict(chop=chop(hb, 'x..x..x.x..x..x.', 'B2', 'F#4', 4)) if big else {})})
        T.sec('D', T44, all=chop(h, 'x-..x.x-..x.x-..', 'B3', 'F#5', 4), one=a, low=bass(h, 'r...r...5...r...', 'B1'), beat=(stomp * 8) & D(128, b='x.......x...x...', tamb='x.x.x.x.x.x.x.x.'))
        tune(id, 'act3', dict(intro=.7, A=.7, A2=.76, B=.82, C=.86, D=.92), rub=.004, brass=0, sweep=0, orn=.4, one=('lead', dict(A='solom', D='solof+solom@-1', **{'*': 'solof'})), two=('counter', 'solom'), high=('choir', 'choir'), three=('counter', 'solof2'), hum=('choir', 'choir'), all=('choir', 'choir'), chop=('arp', 'pizz'), bell=('bells', 'tub'), low=('bass', dict(A='cbo', A2='pz', **{'*': 'pz'})), beat=('drums', 'war')); up(T, 3)      # the seven in the fight sing D F G A C
    song('boss_choir', 146.4, False); song('boss_choir_2', 169, True)
    # one voice, and six places in the song where somebody used to answer
    id = 'boss_choir_3'; T = Tune(id, 96)
    s = M("B4:4 F#4:2 B4 D5:4 C#5:2 B4 | A4,:8 -:8 | B4:4 F#4:2 B4 D5:4 E5:2 D5 | C#5,:8 -:8 | D5a:4 C#5:2 B4 A4:4 F#4 | G4:4 B4:2 D5 E5:8 | D5:2 C#5 B4:4 A#4:8 | B4:10 -:6", U)
    T.sec('intro', T44, bell=M("B4:16 | F#5:16", U)); T.sec('A', T44, one=s, bell=M("-:8 F#5:8 | -:8 A5 | -:8 F#5:8 | -:8 A#5 | -:16 | -:8 G5 | -:8 F#5 | -:8 B5:8", U)); T.sec('B', T44, one=fits(id, b, hb), hum=pad(hb, 'B2', 'D4', 2), bell=M("B4:16 | -:16 | A4:16 | -:16 | G4:16 | -:16 | E5:16 | B4:16", U)); T.sec('A2', T44, one=s, low=bass(h, 'r---------------', 'B1'))
    tune(id, 'act3', dict(intro=.36, A=.44, B=.56, A2=.5), calm=1, rub=.1, orn=.9, one=('lead', 'solof'), hum=('pad', 'low'), bell=('bells', 'tub'), low=('bass', 'cbo')); up(T, 3)

# ==================================================================================================== the Gullet: it swallowed the light of a whole lake and wants more. Five beats to a bar, because it always takes one too many
def gullet():
    id = 'boss_gullet'; T = Tune(id, 116); U = 20
    a = M("E2:6 F2:2 E2:4 B1':4 E2':4 | G2,:6 F2:2 E2:8 -:4 | E2:6 F2:2 G2:4 A2':4 G2' | F2:4 E2:2 D2 E2:8 -:4 | A2,:6 G2:2 F2:4 E2' D2' | C3:6 B2:2 G2:8 -:4 | B2:4 A2:2 G2 F2:4 D2' F2' | E2!:12 -:8", U)
    h = H('Em Em Em Em F C Dm Em', U); gulp = M("-:12 E3':2 D3' B2' G2' | -:20 | -:20 | -:12 E3':2 D3' C3' A2' | -:20 | -:12 G3':2 E3' C3' G2' | -:20 | -:12 B2':2 G2' F2' E2'", U)
    beat = D(20, BD='x.....x.....x.......', knock='............x.x.x.x.'); chew = lambda c: chop(c, 'x...x.x.x...x.x.x...', 'E3', 'B3', 3)
    b = M("B4:10 C5:6 B4:4 | A4,:12 E4:8 | G4a:10 A4:6 G4:4 | F4:12 -:8 | B4:10 D5:6 C5:4 | E5,:12 B4:8 | C5a:8 A4:4 F4:8 | E4:12 -:8", U); hb = H('Em Am Em F G Em F Em', U)      # what is still shining down there
    T.sec('intro', T54, tuba=M("E1!:16 -:4 | F1!:16 -:4", U).t(12), beat=D(40, BD='X...................X...................', gong='x.......................................', rub='....................x...................'))
    T.sec('A', T54, tuba=fits(id, a, h) + a, gulp=R(160) + gulp, chew=R(160) + chew(h), beat=beat * 16, low=bass(h, 'r.........r.........', 'E1') * 2)
    T.sec('B', T54, light=fits(id, b, hb), harp=fig(hb, '0.2.3.4.5.4.3.2.1.2.', 'E3', U), glow=pad(hb, 'E4', 'C5', 3), low=bass(hb, 'r-------------------', 'E1'), beat=D(160, thud='x...................'))
    T.sec('C', T54, 1.14, tuba=a, top=a.t(24), gulp=gulp, men=pad(h, 'G3', 'E4', 3), grind=fig(h, '0010201000102321.0.1'.replace('.', '0'), 'E2', U), low=bass(h, 'r...r.r.r...r.r.r...', 'E1'), beat=D(160, b='x.....x.....x.......', s='............x...x...', T='....................' * 3 + '............x.x.x.x.', gong='x' + '.' * 159))
    tune(id, 'act2', dict(intro=.9, A=.76, B=.62, C=.95), rub=.012, sweep=0, orn=.25, tuba=('lead', dict(A='tu+bn', C='tu+tb', intro='tu')), top=('lead', 'hns+tp'), gulp=('counter', 'bns+tbs'), light=('lead', 'chf+vibb*.7'), glow=('pad', 'glass'), harp=('arp', 'harp'), chew=('pad', 'low'), grind=('ost', 'spic'), men=('choir', 'choir'), low=('bassline', dict(B='pz', **{'*': 'spic'})), beat=('drums', 'war'))

# ==================================================================================================== the Brine Matron: mother of tides. A boat song, and then the sea
def brinematron():
    id = 'boss_brinematron'; T = Tune(id, 156); U = 12
    a = M("C#5;:6 B4:4 A4:2 | G#4:6 F#4 | A4;:4 B4:2 C#5:6 | B4:10 -:2 | D5a:6 C#5:4 B4:2 | A4:6 F#4 | G#4$:6 E#4 | F#4:10 -:2", U).t(0) if False else M("C#5;:6 B4:4 A4:2 | G#4:6 F#4 | A4;:4 B4:2 C#5:6 | B4:10 -:2 | D5a:6 C#5:4 B4:2 | A4:6 F#4 | G#4$:6 F4 | F#4:10 -:2", U)
    a2 = M("C#5;:6 B4:4 A4:2 | E5,:6 C#5 | F#5a:4 E5:2 D5:6 | C#5:10 -:2 | D5:4 F#5:2 B5:6 | A5,:4 G#5:2 F#5:6 | G#5$:6 F5 | F#5:10 -:2", U)
    h = H('F#m F#m F#m E Bm F#m C# F#m', U); h2 = H('F#m A D A Bm F#m C# F#m', U); wave = lambda c, p='012345654321': fig(c, p, 'F#2', U)
    b = M("A4:6 C#5:4 E5:2 | D5,:6 B4 | G#4:6 B4:4 D5:2 | C#5,:6 A4 | F#4:6 A4:4 D5:2 | C#5:4 B4:2 A4:6 | G#4:4 A4:2 B4:6 | G#4:10 -:2", U); hb = H('A Bm E A D F#m E C#', U)
    T.sec('intro', T68, wave=wave(H('F#m F#m C# C#', U)), low=M('F#1:24 | C#2:24', None), foam=D(48, swell='.' * 48))
    T.sec('A', T68, deep=fits(id, a, h).t(-12) + a2.t(-12), wave=wave(h) + wave(h2), low=bass(h + [(q + 96, d, p, x) for q, d, p, x in h2], 'r-----5-----', 'F#1'), gull=R(96) + M("-:12 | -:6 E5:2 G#5 A5 | -:12 | -:6 A5:2 G#5 E5 | -:12 | -:12 | -:12 | -:12", U))
    T.sec('B', T68, song=fits(id, b, hb), deep=M("A3:6 E3 | F#3 B3 | E3 G#3 | A3 E3 | D3 F#3 | A3 F#3 | E3 G#3 | C#3:10 -:2", U), wave=wave(hb, '0.2.4.5.4.2.'), under=pad(hb, 'A3', 'E4', 3), low=bass(hb, 'r-----------', 'F#1'))
    # the storm: three waves, each higher than the last
    s = M("F#5,:4 E5:2 C#5:4 A4:2 | B4:2 C#5 D5 C#5 B4 A4 | G#4:4 B4:2 E5:4 D5:2 | C#5:6! A4':2 C#5' E5' | F#5,:4 G#5:2 A5:4 F#5:2 | B5:2 A5 G#5 F#5 E5 D5 | C#5:2 F5 G#5 B5 G#5 F5 | F#5!:10 -:2", U); hs = H('F#m Bm E A F#m Bm C#7 F#m', U)
    T.sec('C', T68, 1.16, storm=fits(id, s, hs) + s, swirl=fig(hs, '012345432123', 'F#3', U) * 2, horn=R(96) + M("F#3:6 A3 | B3 D4 | E4 B3 | C#4 A3 | F#4 C#4 | D4 B3 | C#4 G#3 | F#3:12", U), low=bass(hs, 'r...r.r...5.', 'F#1') * 2, high=R(96) + pad(hs, 'F#4', 'C#5', 3), foam=D(192, T='x...........', b='......x.....', s='....x.....x.', cym='x' + '.' * 47, swell='.' * 96) )
    T.sec('A2', T68, song=a2, deep=M("F#3:6 A3 | A3 E3 | D3 F#3 | A3 E3 | B3 F#3 | A3 F#3 | C#3 G#3 | F#3:10 -:2", U), wave=wave(h2), low=bass(h2, 'r-----5-----', 'F#1'), foam=D(96, thud='x...........', rub='x' + '.' * 47))
    tune(id, 'act3', dict(intro=.62, A=.66, B=.7, C=.93, A2=.68), rub=.035, brass=0, sweep=0, orn=.7, deep=('lead', dict(B='', A2='', **{'*': 'vc'})), song=('lead', 'va+solof@0*.5'), storm=('lead', 'vn+v1*.8+fl*.6'), swirl=('ost', 'spic'), horn=('counter', 'hns+tb*.7'), gull=('counter', 'fl'), wave=('arp', 'charp'), under=('pad', 'low'), high=('choir', 'choir'), low=('bass', dict(C='cb', **{'*': 'cbo'})), foam=('drums', 'war'))

# ==================================================================================================== the Cinder Twins: a tango, danced much too close. If one of them falls the other goes on dancing, with the gaps left in
def cinder():
    id = 'boss_cindertwins'; T = Tune(id, 128); U = 16
    v = M("A4':2 D5;:4 E5':2 F5:2 E5 D5' A4' | C#5,:6 D5:2 E5:4 -:4 | -:16 | -:8 -:4 A4:2 C#5 | E5':2 G5;:4 F5':2 E5:2 F5 G5' E5' | F5,:6 E5:2 D5:4 -:4 | -:16 | -:16", U)
    c = M("-:16 | -:12 E5:2 F5 | G5,:2 F5 E5 D5 C#5' E5' G5' Bb5' | A5%:8 G5:2 F5 E5' C#5' | -:16 | -:12 D5:2 E5 | F5,:2 E5 D5 C5 Bb4:4 D5 | C#5$:8 A4:4 -", U); h = H('Dm A7 A7 A7 A7 Dm Bb A', U)
    tango = lambda c_: bass(c_, 'r-----5-R...5...', 'D2'); hab = lambda c_, p='....x-x-....x-x-': chop(c_, p, 'A3', 'F4', 3); foot = D(16, thud='x.....x.x...x...', snr='............o.oo', clav='......x.........')
    b1 = M("F5,:6 E5:2 D5:4 C5 | Bb4a:8 D5:8 | C5:6 Bb4:2 A4:4 F4 | G4:12 -:4 | Bb4:6 C5:2 D5:4 G5 | F5a:8 D5 | E5:4 F5:2 E5 C#5:4 E5 | D5:12 -:4", U); b2 = M("A4:8 F4 | G4 Bb4 | A4 F4 | D4:4 Bb3 E4 - | G4:8 Bb4 | A4 F4 | G4 E4 | F4:12 -:4", U).t(0); hb = H('Dm Gm F Gm:8 C:8 Gm Dm:8 Bb:8 A7 Dm', U)
    T.sec('intro', T44, bow=M("D4+A4!':2 -:4 D4+A4!':2 - - A4:2 C#5 | D4+F4!':2 -:4 D4+F4!':2 - - - -", U), tango=tango(H('Dm Dm', U)), foot=D(32, slap='x.....x.........x.....x.........', snr='............o.oo............x.xx'))
    T.sec('A', T44, v=v, c=c, tango=tango(h), hab=hab(h), foot=foot * 8)
    T.sec('B', T44, v=fits(id, b1, hb), c=fits(id, b2, hb), tango=tango(hb), harp=fig(hb, '0.2.3.4.5.4.3.2.', 'D3', U), foot=foot * 8)
    d1 = M("D5':2 F5' A5' D6:4 C6:2 Bb5 A5 | G5,:2 F5 E5 D5 C#5:4 A4' | Bb4':2 D5' G5' Bb5:4 A5:2 G5 F5 | E5%:8 C#5:2 E5 G5 Bb5 | A5':2 F5' D5' A5' F5' D5' A4' D5' | G5':2 E5' C#5' G5' E5' C#5' A4' C#5' | F5,:2 E5 D5 C#5 D5 F5 E5 C#5 | D5!':4 A4!':4 D5!:4 -", U); d2 = M("F4':2 A4' D5' F5:4 E5:2 D5 C5 | Bb4:4 G4 E4 A4' | D4':2 G4' Bb4' D5:4 C5:2 Bb4 A4 | G4:4 C#5 A4 E4 | F4':2 D4' F4' D5' A4' F4' D4' F4' | E4':2 C#4' E4' C#5' A4' E4' C#4' E4' | Bb4:4 G4 A4 G4 | F4!':4 E4!':4 F4!:4 -", U); hd = H('Dm A7 Gm A7 Dm A7 Gm:8 A7:8 Dm', U)
    T.sec('C', T44, 1.12, v=d1 * 2, c=d2 + echo(d1, 4).t(-12)[0:112] + M("F4!':4 E4!':4 F4!:4 -", U), tango=bass(hd, 'r.r.r.r.r...5...', 'D2') * 2, hab=hab(hd, 'x..x..x.x..x..x.') * 2, foot=D(256, BD='x.....x.x...x...', snr='x.xxx.xxx.xxx.xx', clav='x..x..x...x.x...', brk='............x...'))
    tune(id, 'hall', dict(intro=.84, A=.76, B=.74, C=.93), rub=.02, brass=0, sweep=0, orn=.5, v=('lead', dict(C='vn+v1*.6', **{'*': 'vn'})), c=('lead', 'cl'), bow=('pad', 'low'), tango=('bassline', dict(C='spic', **{'*': 'pz'})), hab=('pad', 'low'), harp=('arp', 'piano'), foot=('drums', 'war'))
    id = 'boss_cindertwins_2'; T = Tune(id, 76)
    T.sec('A', T44, v=v.accents(16, ()).v(1) if False else M("A4:2 D5;:4 E5:2 F5:2 E5 D5 A4 | C#5,:6 D5:2 E5:4 -:4 | -:16 | -:12 A4:2 C#5 | E5:2 G5;:4 F5:2 E5:2 F5 G5 E5 | F5a:6 E5:2 D5:4 -:4 | -:16 | -:16", U), harp=fig(h, '0...2...3...2...', 'D3', U), low=bass(h, 'r---------------', 'D2'), ash=M("-:16 | -:16 | -:4 E6:4 -:8 | -:16 | -:16 | -:16 | -:4 F6:4 -:8 | -:4 C#6:4 -:8", U))
    T.sec('B', T44, v=b1, under=pad(hb, 'A3', 'F4', 3), harp=fig(hb, '0.2.3.4.3.2.1.2.', 'D3', U), low=bass(hb, 'r---------------', 'D2'))
    T.sec('C', T44, 1.5, v=d1, under=pad(hd, 'A3', 'F4', 3), low=bass(hd, 'r.....5.r...5...', 'D2'), foot=D(128, thud='x.....x.x...x...', ten='............o.oo'))
    T.d['loop'] = 0; tune(id, 'act3', dict(A=.5, B=.62, C=.82), calm=1, rub=.09, orn=.8, v=('lead', 'vn'), under=('pad', dict(C='trem', **{'*': 'low'})), harp=('arp', 'piano'), low=('bass', dict(C='pz', **{'*': 'cbo'})), ash=('bells', 'cel'), foot=('drums', 'war'))

# ==================================================================================================== the Reflection: Bead's own tune, upside down, and a beat late
def reflection():
    id = 'boss_reflection'; T = Tune(id, 126); U = 16
    a = M("A4:4 D5 F5:2 E5 D5:4 | C5:2 D5 Bb4:4 F4:8 | A4:4 C5 F5:2 E5 F5 G5 | E5:8 C5:2 D5 E5:4 | F5:4 E5:2 D5 A5:4 G5:2 F5 | F5:4 D5 Bb4:2 C5 D5:4 | D5:4 Bb4:2 A4 G4:4 A4:2 Bb4 | A4:8 C#5:4 E5", U)
    N = [0, 2, 4, 5, 7, 9, 10]      # upside down inside the key: up becomes down, and it is still a tune
    def flip(p): k = (p // 12) * 7 + min(range(7), key=lambda i: abs(N[i] - p % 12)); k2 = 2 * (5 * 7 + 5 - 7) - k + 0; return (k2 // 7) * 12 + N[k2 % 7]
    m = P([[q, l, [flip(p) for p in ns], v] for q, l, ns, v in a.e], a.n); hm = H('Dm Am Dm F Dm C Gm A', U)
    # chords for the turned tune: found by listening to which one holds most of each bar
    import itertools
    names = 'Dm F Gm Bb C Am A7'.split(); best = []
    for b in range(8):
        w = {}
        for q, l, ns, v in m.e:
            if b * 16 <= q < b * 16 + 16: w[ns[0] % 12] = w.get(ns[0] % 12, 0) + l * (1.5 if q % 8 == 0 else 1)
        best.append(max(names, key=lambda n: sum(w.get(p, 0) for p in H(n, 16)[0][2]) - .4 * sum(x for p, x in w.items() if p not in H(n, 16)[0][2])))
    best[7] = 'A7'; hm = H(' '.join(best), U); ha = H('Dm Bb F C Dm Bb Gm A', U)
    rip = lambda c, p='0.2.3.4.5.4.3.2.': fig(c, p, 'D3', U)
    T.sec('intro', T44, self=M("A4:4 D5 F5:2 E5 D5:4 | -:16", U), other=R(4) + M("A4:4 E4 C4:2 D4 E4:4", None) + R(12), glass=M("A5+D6:32", None))
    T.sec('A', T44, self=m, other=echo(m, 4).t(12), glass=pad(hm, 'A5', 'F6', 2), low=bass(hm, 'r-------5-------', 'D2'), tick=D(128, tri2='x...............', fing='....o.......o...'))
    T.sec('B', T44, self=a, other=m.t(0), rip=rip(ha), low=bass(ha, 'r-------5-------', 'D2'), under=pad(ha, 'A3', 'F4', 2), tick=D(128, thud='x.......x.......', fing='..x...x...x...x.'))
    r = M("D5':2 A4' D5 F5 E5 D5 C5 A4 | Bb4':2 F4' Bb4 D5 C5 Bb4 A4 F4 | A4':2 F4' A4 C5 F5 E5 D5 C5 | E5':2 C5' G4 C5 E5 F5 G5 E5 | F5':2 D5' A4 D5 A5 G5 F5 D5 | F5':2 D5' Bb4 D5 F5 E5 D5 Bb4 | G5:2 F5 E5 D5 C#5 D5 E5 G5 | A5!:4 E5!' C#5!' A4!'", U)
    T.sec('C', T44, 1.18, self=r, other=echo(r, 4).t(-12), rip=rip(ha, '0123454301234543'), low=bass(ha, 'r...r...5...r...', 'D2'), under=pad(ha, 'A3', 'F4', 3), tick=D(128, k='x.......x.......', c='....x.......x...', fing='x.x.x.x.x.x.x.x.', cym='x' + '.' * 127))
    T.sec('D', T44, 1.18, both=a, self=m, other=echo(r, 4).t(12), rip=rip(ha, '0123454301234543'), low=bass(ha, 'r...r...5...r...', 'D2'), under=pad(ha, 'A3', 'F4', 3), tick=D(128, k='x.....x.x.......', c='....x.......x...', fing='x.x.x.x.x.x.x.x.', belt='x' + '.' * 127))
    tune(id, 'act3', dict(intro=.6, A=.66, B=.74, C=.88, D=.94), eq=[('peak', 430, -1.5, 1.), ('hshelf', 6000, 3.)], rub=.012, brass=0, sweep=0, orn=.45, self=('lead', 'piano'), other=('counter', dict(B='cel', C='vibl', D='celr', **{'*': 'vibl'})), both=('lead', 'vn+fl*.7'), glass=('pad', 'glass'), rip=('arp', 'harp'), under=('pad', 'low'), low=('bass', dict(A='cbo', B='cbo', **{'*': 'pz'})), tick=('drums', 'hand'))

# ==================================================================================================== Carillon: six bells in every order there is. The seventh is the cracked one; it rings when it feels like it
def carillon():
    id = 'boss_carillon'; T = Tune(id, 138); U = 24; six = [(24, (0, 4, 8, 12, 16, 20))]
    B = [late.midi(x) for x in 'C5 Bb4 Ab4 G4 F4 Eb4'.split()]
    def ring(rows, step=4, start=0):      # plain hunt: neighbours change places, then the inner ones
        o = list(range(6)); e = []; q = 0
        for r in range(rows + start):
            if r >= start: e += [[q + i * step, step, [B[k]], 1.35 if i == 0 else 1] for i, k in enumerate(o)]; q += 6 * step
            for i in (range(0, 5, 2) if r % 2 == 0 else range(1, 4, 2)): o[i], o[i + 1] = o[i + 1], o[i]
        return P(e, rows * 6 * step)
    a = M("Eb4:8 F4:4 G4:8 Eb4:4 | Ab4,:12 G4:8 -:4 | F4:8 G4:4 Ab4:8 C5:4 | Bb4:16 -:8 | C5a:8 Bb4:4 Ab4:8 G4:4 | F4:8 Ab4:4 G4:8 Eb4:4 | F4:8 G4:4 D4$:12 | Eb4:16 -:8", U); h = H('Eb Ab:12 Eb:12 Fm Eb Ab:12 Fm:12 Fm:12 Cm:12 Bb Eb', U)
    c = M("C4:8 D4:4 Eb4:8 G4:4 | Ab4,:12 F4:8 -:4 | D4:8 F4:4 Ab4:8 G4:4 | G4:16 -:8 | C5a:8 Bb4:4 Ab4:8 F4:4 | Eb4:8 G4:4 C5:8 Eb5:4 | D5:8 C5:4 B4$:12 | C5!:16 -:8", U); hc = H('Cm Fm G7b9 Cm Ab:12 Fm:12 Cm G Cm', U)
    crack = M("-:192", None)
    T.sec('intro', six, peal=ring(2), rope=D(48, thud='x...x...x...x...x...x...'))
    T.sec('A', six, peal=ring(8, start=2), horn=fits(id, a, h), low=bass(h, 'r-----------5-----------', 'Eb2'), rope=D(192, thud='x...........x...........'))
    T.sec('B', six, peal=ring(8, start=10), little=ring(16, 2, 4).t(24), horn=fits(id, c, hc), under=pad(hc, 'G3', 'Eb4', 3), low=bass(hc, 'r-------r---5-------r---', 'C2'), rope=D(192, thud='x...x...x...x...x...x...', ten='....x...x.......x...x...'))
    T.sec('C', six, 1.15, peal=ring(16, 2, 6), horn=a, high=c.t(12) if False else M("G5:8 F5:4 Eb5:8 G5:4 | C6:12 Bb5:8 -:4 | Ab5:8 Bb5:4 C6:8 Ab5:4 | G5:16 -:8 | Eb5:8 G5:4 Bb5:8 G5:4 | Ab5:8 C6:4 Eb5:8 G5:4 | Ab5:8 G5:4 F5:12 | G5:16 -:8", U), org=pad(h, 'Eb3', 'Eb4', 4), low=bass(h, 'r---5---r---5---r---5---', 'Eb1'), rope=D(192, BD='x...x...x...x...x...x...', s='....x...x.......x...x.x.', anv='x.......................'))
    # six bells stop. "That was seven."
    T.sec('Z', six, peal=ring(1) + R(24), seven=R(24) + M("F#4+C5!:24", None), rope=D(48, thud='x...x...x...x...x...x...', gong='........................x.......................'))
    tune(id, 'act3', dict(intro=.66, A=.68, B=.78, C=.93, Z=.6), rub=0, brass=0, sweep=0, orn=.5, peal=('lead', 'tub'), little=('bells', 'chime'), horn=('lead', dict(C='hns+tb*.7', **{'*': 'hns'})), high=('counter', 'tp+v1*.6'), under=('pad', 'org'), org=('organ', 'org'), seven=('bells', 'tub*1.6'), low=('bass', dict(A='org', **{'*': 'cb'})), rope=('drums', 'war'))

# ==================================================================================================== Galeharrow: wind, and no place in it to breathe
def galeharrow():
    id = 'boss_galeharrow'; T = Tune(id, 176); U = 12
    def gust(c, p): return fig(c, p, 'G4', U)
    h = H('Gm Gm F F Eb Eb D D', U); a = M("G4;:6 A4:2 Bb4 C5 | D5,:10 -:2 | C5:4 A4:2 F4:6 | A4:4 C5:2 F5:6 | Eb5a:6 D5:4 Bb4:2 | G4:6 Bb4:4 Eb5:2 | D5%:10 C5:2 | F#4:4 A4:2 D5:6", U)
    a2 = M("G5,:6 F5:2 D5 Bb4 | D5:10 -:2 | F5,:6 Eb5:2 C5 A4 | C5:10 -:2 | Eb5:4 G5:2 Bb5:6 | A5:4 G5:2 Eb5:6 | D5:4 F#5:2 A5:6 | G5!:10 -:2".replace('G5!:10', 'F#5!:10'), U)
    b = M("Bb5,:12 | A5:6 F5 | G5:12 | F5:6 D5 | Eb5:12 | D5:6 C5 | D5%:12 | -:12", U); hb = H('Gm F Eb Bb Cm F D D', U)
    T.sec('intro', T68, 1, gust=gust(H('Gm Gm D D', U), '012343212321'), sky=D(48, rub='x.......................x.......................', T='....................x.......................xxxx'), low=M('G1:24 | D2:24', None))
    T.sec('A', T68, reed=fits(id, a, h) + a2, gust=gust(h, '012343212321') * 2, low=bass(h, 'r.....r.....', 'G1') * 2, leaf=chop(h, '......x.x...', 'G3', 'D4', 3) * 2, sky=D(192, thud='x.....x.....', fing='..x.x...x.x.'))
    T.sec('B', T68, high=fits(id, b, hb), gust=gust(hb, '0.1.2.3.2.1.').t(-12), low=bass(hb, 'r-----------', 'G1'), air=pad(hb, 'G4', 'D5', 3), sky=D(96, rub='x' + '.' * 47, thud='x...........'))
    s = M("G5':2 F5 D5 Bb4' G4' Bb4' | D5':2 F5 G5 Bb5:6 | A5':2 G5 F5 C5' A4' C5' | F5:2 G5 A5 C6:6 | Bb5':2 G5 Eb5 Bb5' G5' Eb5' | G5:2 A5 Bb5 G5 Eb5 Bb4 | A4:2 C5 D5 F#5 A5 C6 | D6!:4 A5':2 F#5' D5' A4'", U)
    T.sec('C', T68, 1.14, high=fits(id, s, h) + s, gust=gust(h, '432101234543') * 2, reed=R(96) + a, low=bass(h, 'r.r.r.r.5.r.', 'G1') * 2, leaf=chop(h, 'x..x..x.x.x.', 'G3', 'D4', 3) * 2, sky=D(192, b='x.....x.....', s='....x.....x.', T='.' * 84 + 'x.x.x.xxxxxx', slap='X' + '.' * 95))
    tune(id, 'title', dict(intro=.7, A=.72, B=.72, C=.94), rub=.015, brass=0, sweep=1, orn=.7, reed=('lead', dict(C='hns@-1+ob', **{'*': 'ob'})), high=('lead', dict(B='fl', C='fl+vn+v1*.6')), gust=('arp', dict(C='fls+cls@-1+harp', **{'*': 'fls+harp'})), leaf=('pad', 'low'), air=('pad', 'trem'), low=('bassline', dict(C='spic', **{'*': 'pz'})), sky=('drums', 'war'))

# ==================================================================================================== Broodmother Gnash: "hush, grub, hush." She goes hungry so that they do not. Sevens, feet, and bones
def gnash():
    id = 'boss_gnash'; T = Tune(id, 158); U = 14; T78 = [(14, (0, 4, 8))]
    a = M("C3!:4 C3':2 -:2 Eb3!:4 -:2 | C3:4 Bb2:2 G2 Bb2:4 -:2 | C3!:4 C3':2 -:2 F3!:4 -:2 | Eb3:4 C3:2 Bb2 C3:4 -:2", U); lull = M("G4:4 Ab4 G4:6 | Eb4,:8 C4:6 | F4:4 G4 F4:6 | D4:8 -:6 | Eb4:4 F4 G4:6 | Ab4,:8 F4:6 | D4:4 Eb4 D4:6 | C4:8 -:6", U); hl = H('Cm Cm Fm G Cm Fm G Cm', U); h = H('Cm Bb:14 F Cm'.replace('Bb:14', 'Gm'), U)
    feet = D(14, BD='x.......x.....', fing='..x.x.x...x.x.', knock='x.x...x.x.x...'); bone = D(14, slit='x...x...x.....', slit3='..x...x...x.x.')
    snarl = M("C5':2 Eb5' C5' F#5;:2 G5' Eb5' C5' | Bb4':2 D5' Bb4' G5:4 F5':2 D5' | C5':2 F5' C5' Ab5;:4 G5':2 F5' | Eb5':2 D5 C5 Bb4 C5:6", U)
    T.sec('intro', T78, feet=D(56, BD='x.......x.....', knock='............................x.x...x.x.x...x.x...x.x.x...', ratch='..........................................x.............'), chant=R(28) + a[28:56])
    T.sec('A', T78, chant=a * 4, feet=(feet * 16) , bones=bone * 16, low=bass(h, 'r...r...r...5.', 'C2') * 4, brood=R(112) + snarl * 2)
    # what she sings them when it is over
    T.sec('B', T78, .8, mother=fits(id, lull, hl), nest=fig(hl, '0...2...4.3.2.', 'C4', U), under=pad(hl, 'G3', 'Eb4', 2), low=bass(hl, 'r-------------', 'C2'), feet=D(112, thud='x.......o.....'))
    T.sec('C', T78, 1.12, chant=a * 4, roar=(a * 2 + a.t(3) + a.t(5)).t(0) if False else a * 4, brood=snarl * 4, claw=fig(h, '00100120010123'.replace('3', '2'), 'C3', U) * 4, low=bass(h, 'r.r.r...r.r.5.', 'C2') * 4, feet=D(224, b='x.......x.....', s='....x.......x.', slit='x...x...x.....', slit3='..x...x...x.x.', clav='x.x.x.x.x.x.x.', T='.' * 210 + 'x.x.x.xxxxxxxx', gong='x' + '.' * 111))
    tune(id, 'act2', dict(intro=.8, A=.8, B=.62, C=.95), rub=.006, brass=0, sweep=0, orn=.4, chant=('lead', dict(A='chm+bn', C='chm+tb', intro='chm')), roar=('lead', 'tu'), brood=('counter', dict(A='cls', C='cls+obs+ssolo')), mother=('lead', 'solof3'), nest=('arp', 'kal'), claw=('ost', 'spic'), under=('pad', 'low'), bones=('drums', 'hand'), low=('bassline', dict(B='pz', A='pz', **{'*': 'spic'})), feet=('drums', 'war'))

# ==================================================================================================== the Lint King: a coronation march for a pile of fluff. Somebody has not dusted
def lintking():
    id = 'boss_lintking'; T = Tune(id, 112); U = 16
    a = M("Bb3:6 Bb3':2 D4:4 F4 | Bb4,:8 A4:2 G4 F4' D4' | Eb4:6 F4:2 G4:4 Eb4 | F4:8 -:4 F4:2 F4 | G4%:6 F4:2 Eb4:4 D4 | C4:6 D4:2 Eb4:4 C4 | D4,:2 C4 Bb3 A3 Bb3:4 C4 | Bb3!:8 -:8", U); h = H('Bb Bb Eb Bb:8 F:8 Eb Cm:8 F7:8 Bb:8 F7:8 Bb', U)
    # ah ... ah ... ah ...
    ah = M("-:8 C5+Eb5?:6 -:2 | -:8 D5+F5:6 -:2 | -:8 E5+Bb5:6 -:2 | -:8 -:8", U); choo = M("-:32 | -:16", None) + M("Bb1+F2+Bb2+D3+F3!:3 -:13", U)
    um = lambda c: bass(c, 'r...5...r...5...', 'Bb1'); pa = lambda c: chop(c, '..x...x...x...x.', 'F3', 'D4', 3); fan = M("-:16 | -:8 F5':2 F5':1 F5' Bb5':4 | -:16 | -:8 F5':1 F5' F5' F5' C6':4 | -:16 | -:16 | -:8 F5:1 G5 A5 Bb5 C6 D6 Eb6 F6 | Bb5!:8 -:8", U)
    b = M("D5%:4 C5:2 Bb4 F5:4 D5 | Eb5%:4 D5:2 C5 G5:4 Eb5 | F5:2 Eb5 D5 C5 D5:4 Bb4 | C5:4 A4 F4 - | D5%:4 C5:2 Bb4 F5:4 Bb5 | A5,:2 G5 F5 Eb5 D5:4 G5 | F5:2 Eb5 D5 C5 Bb4:2 C5 D5 A4 | Bb4!:8 -:8", U); hb = H('Bb Cm:8 Eb:8 Bb F Bb F:8 G:8 Bb:8 F7:8 Bb', U)
    T.sec('intro', T44, fan=M("Bb4!:3 F4':1 Bb4':2 D5' F5!:8 | Bb4+D5+F5!:12 -:4", U), drum=D(32, snr='x.......x.xxx.x.x...x...x.......', cym='x...............x...............', timp='x.......x.......x...............'))
    T.sec('A', T44, king=fits(id, a, h) * 2, um=um(h) * 2, pa=pa(h) * 2, fan=R(128) + fan, drum=D(256, snr='x...x.x.x...x...x...x.x.x.xxx.x.', BD='x.......x.......', cym='x' + '.' * 63))
    T.sec('S', T44, ah=ah, choo=choo, dust=R(48) + M("-:4 F6:1 E6 Eb6 D6 Db6 C6 B5 Bb5 A5 Ab5 G5 F5", U), drum=D(64, swell='.' * 36 + 'x' + '.' * 27, slap='.' * 48 + 'X' + '.' * 15, cym='.' * 48 + 'X' + '.' * 15, BD='.' * 48 + 'X' + '.' * 15, tri2='x.......' + '.' * 56))
    T.sec('B', T44, court=fits(id, b, hb), harp=fig(hb, '0.2.3.2.4.2.3.2.', 'Bb2', U), um=um(hb), drum=D(128, tamb='....o.......o...', tri='x...............'))
    T.sec('S2', T44, ah=ah, choo=choo, dust=R(48) + M("-:4 F6:1 E6 Eb6 D6 Db6 C6 B5 Bb5 A5 Ab5 G5 F5", U), drum=D(64, slap='.' * 48 + 'X.X.' + '.' * 12, cym='.' * 48 + 'X' + '.' * 15, BD='.' * 48 + 'X.X.' + '.' * 12, tri2='x.......' + '.' * 56))
    T.sec('A2', T44, 1.12, king=a, court=echo(b, 0) if False else M("F5':2 D5' Bb4' D5' F5':4 Bb5' | D5':2 F5' Bb5' F5' D5':4 Bb4' | G5':2 Eb5' Bb4' Eb5' G5':4 Bb5' | F5%:8 C5:4 A4 | G5':2 Eb5' G5' Bb5' Eb5:4 G5 | Eb5:2 F5 G5 Eb5 F5:4 Eb5 | D5:2 Eb5 F5 D5 C5:2 D5 Eb5 C5 | Bb4!:8 -:8", U), fan=fan, um=um(h), pa=pa(h), low=um(h), drum=D(128, snr='x.xxx.x.x.x.x.xx', BD='x...x...x...x...', cym='x' + '.' * 31, timp='x.......x.......'))
    tune(id, 'hall', dict(intro=.9, A=.78, S=.8, B=.66, S2=.86, A2=.94), rub=.006, brass=0, sweep=0, orn=.7, king=('lead', dict(A2='tb+hns+bn', **{'*': 'bn+tb*.8'})), court=('lead', dict(A2='ob+fl@1*.6', **{'*': 'ob'})), fan=('counter', dict(intro='tp+hns', **{'*': 'tps'})), um=('counter', 'tu'), pa=('arp', 'cls+hnst*.8'), ah=('pad', 'trem'), choo=('stab', 'all'), dust=('arp', 'xyl+fls'), harp=('arp', 'harp'), low=('bassline', 'pz'), drum=('drums', 'war'))

# ==================================================================================================== the Rollmaster Trio: Whirl, Carom and Vortice, three good-natured masters of a very small dojo. Five notes, passed round
def rollmasters():
    id = 'boss_rollmasters'; T = Tune(id, 140, swing=.35); U = 16
    p1 = M("D5;:4 E5:2 G5 A5':4 G5':2 E5' | D5,:4 B4:2 A4 B4:4 -", U); p2 = M("A4;:4 B4:2 D5 E5':4 D5':2 B4' | A4,:4 G4:2 E4 G4:4 -", U); p3 = M("G4':2 A4' B4' D5' E5' D5' B4' A4' | G4:2 B4 A4 G4 D4:4 -", U); h1 = H('G G D D G G'.replace('D D', 'Em Em'), U)
    w = M("-:16 | -:8 -:2 D5':2 E5' G5' | -:16 | -:8 -:2 A4':2 B4' D5' | -:16 | -:8 G4':2 A4' B4' D5'", U)
    step = D(16, slit='x.....x...x.....', slit3='..x.x...x...x.x.'); boom = D(16, thud='x.......x.x.....', tap='....x.......x...')
    b = M("B4;:4 D5:2 E5 G5:4 E5':2 D5' | E5,:8 D5:4 B4 | A4;:4 B4:2 D5 E5:4 D5':2 B4' | D5~:12 -:4 | E5:4 G5:2 A5 B5:4 A5':2 G5' | A5,:8 G5:4 E5 | D5:4 E5:2 G5 A4:4 B4 | G4:12 -:4", U); hb = H('G Em D G Em Am D G', U)
    T.sec('intro', T44, step=D(32, slit='x...x...x.x.x...x...............', thud='................x...............', gong='................x...............'), bow=M("-:16 | D5+G5:8 -:8", U))
    T.sec('A', T44, one=p1 + R(64), two=R(32) + p2 + R(32), three=R(64) + p3, wood=w, step=step * 6, low=bass(h1, 'r.....5...r.....', 'G1'))
    T.sec('A2', T44, one=p1 + p1 + p1.t(0), two=(p2 + p2 + p2).t(-12), three=R(32) + p3 + p3, step=(step & boom) * 6, low=bass(H('G Em:16 G Em:16 G G', U), 'r.....5...r.....', 'G1'), clap=D(96, tamb='....x.......x...'))
    T.sec('B', T44, one=fits(id, b, hb), wood=fig(hb, '0.2.1.3.2.4.3.1.', 'G3', U), low=bass(hb, 'r.....5...r.....', 'G1'), step=boom * 8, two=M("D4:8 G4 | G4 E4 | F#4 A4 | G4:12 -:4 | B4:8 G4 | E4 C5 | A4 F#4 | G4:12 -:4", U))
    c = M("G5':2 E5' D5' B4' E5' D5' B4' A4' | D5':2 B4' A4' G4' B4' A4' G4' E4' | G4:1 A4 B4 D5 E5 G5 A5 B5 D6':4 B5' | A5%:8 G5:2 E5 D5 B4", U); hc = H('G Em G D', U)
    T.sec('C', T44, 1.14, one=c + c, two=echo(c + c, 2).t(-12), three=(M("G3:4 D3':2 G3' B3:4 G3' | E3:4 B2':2 E3' G3:4 E3' | G3:4 D3':2 G3' B3:4 D4' | D3:4 A2':2 D3' F#3:4 A3'", U) * 2).t(12), wood=fig(hc, '0121323212132312', 'G3', U) * 2, low=bass(hc, 'r...5...r...5...', 'G1') * 2, step=((step & boom) * 8) & D(128, ten='x.x.x.xxx.x.x.xx', cym='x' + '.' * 63))
    tune(id, 'hall', dict(intro=.8, A=.72, A2=.8, B=.74, C=.92), rub=.004, brass=0, sweep=0, orn=.5, one=('lead', 'dan'), two=('lead', 'rec'), three=('lead', dict(C='mar+bns', **{'*': 'mar'})), wood=('arp', 'mar'), bow=('bells', 'chime'), clap=('drums', 'hand'), low=('bassline', 'pz'), step=('drums', 'hand'))

# ==================================================================================================== the Weaver made the strand, and it left her. A spinning wheel and one viola
def weaver():
    id = 'boss_weaver'; T = Tune(id, 168); U = 12
    a = M("E5;:4 B4:2 E5:6 | G5,:4 F#5:2 E5:6 | G5a:6 E5:2 C5 D5 | E5:10 -:2 | A5,:4 E5:2 A5:6 | C6:4 B5:2 A5:6 | B5a:6 A5:2 F#5 G5 | D#5:10 -:2", U).t(-12); h = H('Em Em C Em Am Am B7 B7', U); a2 = M("E5;:4 B4:2 E5:6 | G5,:4 F#5:2 E5:6 | G5:4 A5:2 B5:6 | C6:4 B5:2 G5:6 | A5,:6 C6:2 B5 A5 | G5:4 F#5:2 E5:6 | F#5$:6 D#5 | E5:10 -:2", U).t(-12); h2 = H('Em Em G C Am Em B7 Em', U)
    wheel = lambda c, p='012321012321': fig(c, p, 'E3', U)
    b = M("G4;:6 B4:4 D5:2 | C5:6 A4 | F#4:6 A4:4 C5:2 | B4a:6 G4 | E4:6 G4:4 C5:2 | B4:4 A4:2 G4:6 | F#4$:6 A4 | B4:10 -:2", U); hb = H('G Am D G C Em D#dim B'.replace('D#dim', 'B7'), U)
    T.sec('intro', T68, wheel=wheel(H('Em Em Em B7', U)), foot=D(48, knock='x.....o.....', ratch='.' * 48), low=M('E2:36 | B1:12', None))
    T.sec('A', T68, viola=fits(id, a, h) + fits(id, a2, h2), wheel=wheel(h) + wheel(h2), low=bass(h + [(q + 96, d, p, x) for q, d, p, x in h2], 'r-----5-----', 'E1'), foot=D(192, knock='x.....o.....'), under=R(96) + pad(h2, 'G3', 'E4', 2))
    T.sec('B', T68, viola=fits(id, b, hb), child=echo(b, 6).t(12), harp=fig(hb, '0.2.4.5.4.2.', 'G2', U), under=pad(hb, 'G3', 'E4', 2), low=bass(hb, 'r-----------', 'E1'))
    s = M("E5':2 B4' E5' G5:4 F#5':2 | E5:2 F#5 G5 B5:6 | C6,:2 B5 A5 G5 F#5 E5 | D#5:2 E5 F#5 B4:6 | A5':2 E5' A5' C6:4 B5':2 | A5:2 G5 F#5 E5:6 | F#5:2 A5 C6 B5 A5 F#5 | E5!:6 B4':2 E5' G5'", U); hs = H('Em Em Am B7 Am Em B7 Em', U)
    T.sec('C', T68, 1.12, tear=fits(id, s, hs) + s, viola=R(96) + a2, web=wheel(hs, '021232021232') * 2, under=pad(hs, 'G3', 'E4', 3) * 2, low=bass(hs, 'r.....5.r...', 'E1') * 2, foot=D(192, thud='x.....x.....', c='....x.....x.', knock='x.x.x.x.x.x.', tams='..x...x...x.'))
    tune(id, 'hall', dict(intro=.62, A=.68, B=.68, C=.9), rub=.03, brass=0, sweep=0, orn=.6, viola=('lead', dict(C='vc', **{'*': 'va'})), child=('counter', 'cel*.7'), tear=('lead', 'vn'), wheel=('arp', 'pizz'), web=('arp', 'pizz+charp*.8'), harp=('arp', 'harp'), under=('pad', dict(C='low', **{'*': 'low'})), low=('bass', dict(C='pz', **{'*': 'cbo'})), foot=('drums', 'war'))

# ==================================================================================================== Selene: the Moon, coming undone. She sings over her own tide
def selene():
    id = 'boss_selene'; T = Tune(id, 96); U = 16
    a = M("E4:3 A4 C5:2 E5:8 | F5a:6 E5:2 D5 C5 A4:4 | G4:3 C5 E5:4 G5:6 | G5a:6 F5:2 D5:4 B4 | E5:6 C5:2 A5,:8 | A5a:6 G5:2 F5:4 C5 | D5:4 F5 A5 G5:2 F5 | E5$:12 -:4", U); h = H('Am F C G Am F Dm E', U)
    b = M("C5a:8 B4:4 A4 | E5:12 -:4 | D5a:8 C5:4 B4 | C5:12 -:4 | F5a:8 E5:4 D5 | E5:4 G5 C5:8 | B4:4 D5 F5 E5:2 D5 | G#4:12 -:4", U); hb = H('Am C G Am Dm C E7 E', U)
    tide = lambda c, p='0123454321234321': fig(c, p, 'A2', U)
    T.sec('intro', T44, tide=tide(H('Am Am', U), '0.2.4.5.4.3.2.1.'), moon=M("A5:16 | E5:16", U))
    T.sec('A', T44, voice=fits(id, a, h), tide=tide(h, '0.2.3.4.5.4.3.2.'), low=bass(h, 'r---------------', 'E1'), moon=M("A5:16 | C6 | G5 | B5 | A5 | C6 | A5 | G#5", U))
    T.sec('B', T44, voice=fits(id, b, hb), cello=M("-:8 E3:4 A3 | G3:6 E3:2 C3:8 | -:8 D3:4 G3 | E3a:8 A3 | -:8 A3:4 F3 | G3:6 E3:2 C3:8 | D3:4 B2 G#3:8 | B3$:12 -:4", U), tide=tide(hb), low=bass(hb, 'r---------------', 'E1'), under=pad(hb, 'A3', 'E4', 3))
    # fear: the light comes off her in sheets
    s = M("A5':2 E5' A5' C6:4 B5:2 A5 G#5 | A5,:4 F5 C5' F5' | G5':2 E5' G5' C6:4 B5:2 A5 G5 | D6,:4 B5 G5' D5' | C6':2 A5' C6' E6:4 D6:2 C6 B5 | C6,:4 A5 F5' A5' | F5:2 A5 D6 F6 E6 D6 C6 A5 | B5%:8 G#5:4 E5'", U)
    T.sec('C', T44, 1.5, glare=fits(id, s, h) + s, voice=R(128) + M("E5:16 | F5 | G5 | G5 | E5:8 A5 | A5:16 | F5:8 A5 | G#5:16", U), tide=tide(h) * 2, low=bass(h, 'r...r...5...r...', 'E1') * 2, under=pad(h, 'A3', 'E4', 3) * 2, sea=D(256, b='x.......x.......', s='....x.......x...', T='.' * 112 + 'x.x.x.x.xxxxxxxx', cym='x' + '.' * 63, tri2='x.......x.......'))
    T.sec('A2', T44, voice=a, high=echo(a, 8), tide=tide(h, '0.2.3.4.5.4.3.2.'), low=bass(h, 'r---------------', 'E1'), sea=D(128, thud='x..x............'), under=pad(h, 'A3', 'E4', 2))
    tune(id, 'act3', dict(intro=.56, A=.62, B=.7, C=.94, A2=.7), rub=.04, brass=0, sweep=1, orn=.6, voice=('lead', dict(C='chf', **{'*': 'solof'})), high=('counter', 'fl*.8'), glare=('lead', 'vn+v1*.8'), cello=('counter', 'vc'), tide=('arp', 'charp'), moon=('bells', 'chime'), under=('pad', 'low'), low=('bass', dict(C='cb', **{'*': 'cbo'})), sea=('drums', 'war'))

# ==================================================================================================== the Hollow Thread: something that was never there, and learned to want. The first beat of every bar is missing
def hollow():
    id = 'boss_hollow'; T = Tune(id, 138); U = 16
    a = M("-:4 G4:4 C5:2 Eb5 D5':4 | -:4 C5,:8 G4:4 | -:4 Ab4:4 C5:2 F5 Eb5':4 | -:4 D5,:10 -:2 | -:4 G5:4 Eb5:2 C5 G4':4 | -:4 Ab5a:8 F5:4 | -:4 D5:2 F5 Eb5 D5 B4':4 | -:4 C5:10 -:2", U); h = H('Cm Cm Fm G Cm Fm G7 Cm', U)
    hole = D(16, k='....x.......x...', knock='......x.x.....x.'); void = lambda c: chop(c, '....x---x-..x-..', 'G3', 'Eb4', 3)
    b = M("-:4 Eb5:12 | -:4 Bb4:4 G4 Bb4 | -:4 C5a:12 | -:4 Ab4:4 F4 Ab4 | -:4 G4:4 C5 Eb5 | -:4 F5a:8 D5:4 | -:4 B4:4 D5 G5 | -:4 G4:12", U); hb = H('Eb Eb Ab Fm Cm Bb G7 G', U)
    T.sec('intro', T44, breath=M("-:4 C4+G4:12 | -:4 C4+Ab4:12", U), hole=D(32, k='....x...............x...........'))
    T.sec('A', T44, want=fits(id, a, h) + a, void=void(h) * 2, low=bass(h, '....r---r-..5-..', 'C2') * 2, hole=hole * 16, near=R(128) + M("-:16 | -:4 G5:2 Ab5 G5 F5 Eb5 D5 | -:16 | -:4 B5:2 C6 B5 G5 F5 D5 | -:16 | -:4 C6:2 Db6 C6 Ab5 F5 C5 | -:16 | -:4 G5:2 F5 Eb5 D5 C5:4", U))
    # it finds out what was on the first beat, and takes hold of it
    T.sec('B', T44, voice=fits(id, b, hb), harp=fig(hb, '..2.3.4.5.4.3.2.', 'C3', U), low=bass(hb, '....r-----------', 'C2'), breath=pad(hb, 'G3', 'Eb4', 3), hole=D(128, thud='....x...........'))
    c = M("C5!:4 G5':2 G5' Ab5:4 G5 | F#5!:4 G5:2 Eb5 C5:4 G4 | Ab4!:4 F5':2 F5' G5:4 F5 | E5!:4 F5:2 C5 Ab4:4 C5 | G5!:4 C6':2 C6' Eb6:4 D6 | C6!:4 Ab5:2 F5 C5:4 F5 | D5!:2 F5 Ab5 B5 D6 B5 Ab5 F5 | C6!:4 G5' C5!' -", U); hc = H('Cm Cm Fm Fm Cm Fm G7 Cm', U)
    T.sec('C', T44, 1.18, grip=c + c, claw=fig(hc, '0010210001021021', 'C3', U) * 2, void=pad(hc, 'G3', 'Eb4', 3) * 2, low=bass(hc, 'r.r.r.r.r.r.5.r.', 'C2') * 2, hole=D(256, b='x.......x.......', s='....x.......x...', knock='x.x.x.x.x.x.x.x.', T='.' * 112 + 'x.x.x.x.xxxxxxxx', gong='x' + '.' * 127))
    T.sec('Z', T44, breath=M("C4+G4!:4 -:12 | -:16", U), hole=D(32, b='x...............................', knock='............x.......x.......x...'))
    tune(id, 'act3', dict(intro=.5, A=.76, B=.64, C=.95, Z=.6), rub=.01, brass=0, sweep=0, orn=.4, want=('lead', 'cl+vibb*.7'), near=('counter', 'fls'), voice=('lead', 'va'), grip=('lead', 'tb@-1+hns@-1+v1*.8'), breath=('pad', 'glass'), void=('pad', 'low'), harp=('arp', 'harp'), claw=('ost', 'spic'), low=('bassline', dict(A='pz', B='pz', **{'*': 'spic'})), hole=('drums', 'war'))

# ==================================================================================================== the Unraveller: the shears. It does not hate anybody. It is simply how things end
def unraveller():
    id = 'boss_unraveller'; T = Tune(id, 164); U = 16
    a = M("D4!:6 Eb4:2 D4:4 A3' | D4:4 F4 Ab4!:6 G4:2 | F4:4 Eb4:2 D4 Eb4:4 C4' | D4:12 -:4 | D4!:6 Eb4:2 D4:4 A4' | Bb4,:4 A4:2 F4 Ab4!:8 | G4:4 Eb4:2 C#4 E4:4 A3' | D4!:10 -:6", U); h = H('Dm Ddim F:8 Cm:8 Dm Dm Bb7 A7 Dm', U)
    snip = D(16, brk='............x.x.', clav='x.......x.......'); cut = M("-:12 D6!':1 - D6!' - | " * 7 + "-:8 D6!':1 - D6!' - D6!' - D6!' -", U)
    fall = lambda ps: sum((M(' '.join(f"{n}:1" for n in p.split()), None) for p in ps), P([], 0))
    run = fall(["D6 C6 Bb5 A5 G5 F5 Eb5 D5 C5 Bb4 A4 G4 F4 Eb4 D4 -", "Ab5 G5 F5 E5 D5 C5 B4 Ab4 G4 F4 E4 D4 C4 B3 - -", "Eb6 D6 C6 Bb5 Ab5 G5 F5 Eb5 D5 C5 Bb4 Ab4 G4 - - -", "D6 C6 Bb5 A5 G5 F5 Eb5 D5 C5 Bb4 A4 G4 - - - -"])
    b = M("A4!:4 D5 F5:6 Eb5:2 | D5:4 Bb4 F4:8 | G4!:4 C5 Eb5:6 D5:2 | C5:4 A4 F4:8 | F4!:4 Bb4 D5:6 C5:2 | Bb4:4 G4 Eb4:8 | E4:4 G4 C#5:4 E5 | A5!:12 -:4", U); hb = H('Dm Bb Cm F Bb Eb A7 A', U)
    T.sec('intro', T44, blade=M("D3+A3+D4!:2 -:14 | -:16 | Eb3+Bb3+Eb4!:2 -:14 | -:16", U), snip=D(64, brk='X.X.............X.X.............X.X.............X.X.X.X.X.X.X.X.', anv='X...............................X...............................'), run=R(16) + run[0:16] + R(16) + run[32:48])
    T.sec('A', T44, blade2=fits(id, a, h) + a, drive=R(128) + fig(h, '0010012000100210', 'D3', U), pluck=fig(h, '0..0..0.0..0..0.', 'D3', U) + R(128), snip=(snip * 16) & D(256, k='x.....x...x.....'), cut=cut * 2, low=bass(h, 'r.....r...r.....', 'D2') * 2)
    # threads come undone, one line at a time
    T.sec('B', T44, song=fits(id, b, hb), run=R(16) + run[0:16] + R(16) + run[16:32] + R(16) + run[32:48] + R(16) + run[48:64], under=pad(hb, 'A3', 'F4', 3), low=bass(hb, 'r---------------', 'D2'), snip=D(128, brk='............x.x.', thud='x...............'))
    T.sec('C', T44, 1.1, blade2=a, song=b.t(12) if False else fig(h, '5---4---3---4---', 'D4', U), drive=fig(h, '0010012000100210', 'D3', U), run=run + run, men=pad(h, 'A3', 'F4', 3), cut=cut, low=bass(h, 'r.r.r.r.r.r.r.r.', 'D2'), snip=D(128, b='x.....x.x.......', s='....x.......x...', brk='x.x.........x.x.', T='.' * 112 + 'x.x.x.x.xxxxxxxx', cym='x' + '.' * 63, anv='x' + '.' * 63))
    T.sec('Z', T44, 1.1, run=run[0:16] + R(16), snip=D(32, brk='................X.......X.X.X...', slap='............................X...'))
    tune(id, 'hall', dict(intro=.9, A=.82, B=.78, C=.97, Z=.8), rub=.004, sweep=0, orn=.35, blade=('stab', 'all'), blade2=('lead', dict(A='tb+vc', C='tb+hns+tp@1*.7')), song=('lead', dict(B='ob+vn*.8', C='v1')), run=('arp', dict(C='ssolo+xyl', **{'*': 'ssolo'})), cut=('bells', 'xyl'), drive=('ost', 'spic'), pluck=('ost', 'pluck'), under=('pad', 'low'), men=('choir', 'choir'), low=('bassline', 'spic'), snip=('drums', 'war'))

# ==================================================================================================== the First Bead: the first light there ever was, alone so long that it only knows its own echo
def firstbead():
    id = 'boss_firstbead'; T = Tune(id, 120); U = 16
    a = M("A4:4 D5 F#5:2 E5 D5:4 | -:16 | C#5a:6 D5:2 E5:8 | -:16 | F#4:4 B4 D5:2 C#5 B4:4 | -:16 | G4:4 A4 B4 D5 | -:16", U); h = H('D D A A Bm Bm G A', U)
    far = echo(a, 16).t(12); beam = lambda c, p='0.2.3.4.5.4.3.2.': fig(c, p, 'D4', U)
    b = M("A4:4 D5 F#5:2 E5 D5:4 | D5:4 G5 Bb5:2 A5 G5:4 | G5:4 F#5 E5 C#5 | D5:12 -:4 | B4:4 E5 G5:2 F#5 E5:4 | F#5,:8 A5:4 F#5 | E5:4 D5 B4 E5 | C#5:12 -:4", U); hb = H('D Gm A D Em D/F# Em:8 E:8 A'.replace('Em:8 E:8', 'Em'), U)
    T.sec('intro', T44, first=M("A4:4 D5 F#5:8 | -:16", U), far=M("-:16 | A5:4 D6 F#6:8", U), glow=M("D5+A5:32", None))
    T.sec('A', T44, first=a, far=far, glow=pad(h, 'D5', 'A5', 2), low=bass(h, 'r---------------', 'D2'))
    T.sec('B', T44, first=fits(id, b, hb), beam=beam(hb), under=pad(hb, 'A3', 'F#4', 3), low=bass(hb, 'r-------5-------', 'D2'), pulse=D(128, thud='x...............', tri2='........o.......'))
    # too bright to look at
    s = M("A5':2 F#5' D5' A5:4 B5:2 A5 F#5 | G5':2 E5' C#5' G5:4 A5:2 G5 E5 | F#5':2 D5' B4' F#5:4 G5:2 F#5 D5 | E5:2 F#5 G5 A5 B5 C#6 D6 E6 | F#6,:4 D6 A5' F#5' | G5:2 A5 Bb5 D6 G6:4 D6 | E6:2 D6 C#6 B5 A5 G5 E5 C#5 | D6!:8 A5':2 F#5' D5' A4'", U); hs = H('D A Bm A D Gm A7 D', U)
    T.sec('C', T44, 1.2, light=fits(id, s, hs) + s, first=R(128) + M("A4:4 D5 F#5:2 E5 D5:4 | C#5:4 E5 A5:8 | B4:4 D5 F#5:8 | E5:8 A4 | A4:4 D5 F#5:2 E5 D5:4 | D5:4 G5 Bb5:8 | G5:4 E5 C#5 A4 | D5:12 -:4", U), beam=beam(hs, '0123454345434321') * 2, under=pad(hs, 'A3', 'F#4', 3) * 2, low=bass(hs, 'r...r...5...r...', 'D2') * 2, pulse=D(256, k='x.......x.......', c='....x.......x...', tri='x...x...x...x...', cym='x' + '.' * 63, T='.' * 240 + 'x.x.xxxxxxxxxxxx'))
    T.sec('D', T44, 1.2, sky=b, light=echo(b, 8).t(0), glow=pad(hb, 'D4', 'A4', 4), beam=beam(hb, '0123454345434321'), low=bass(hb, 'r-------5-------', 'D1'), pulse=D(128, b='x.......x.......', cym='x' + '.' * 31, tri='x...x...x...x...'))
    # and then nobody
    T.sec('Z', T44, first=M("A4:4 D5 F#5:8 | -:16 | A4:4 D5 E5:8 | -:16", U), far=M("-:16 | A5:4 D6 F#6:8 | -:16 | -:16", U), glow=M("D5+A5:32 | A4+E5:32", None))
    tune(id, 'act3', dict(intro=.42, A=.52, B=.66, C=.88, D=.96, Z=.42), eq=[('peak', 430, -1.5, 1.), ('hshelf', 6000, 2.5)], rub=.03, brass=1, sweep=1, orn=.7, first=('lead', dict(C='hns@-1', **{'*': 'piano+vibb*.6'})), far=('counter', 'cel*.7'), light=('lead', dict(C='vn+fl', D='chf')), sky=('lead', 'tp@-1+hns@-1+v1'), glow=('pad', dict(D='choir', **{'*': 'glass'})), beam=('arp', 'charp'), under=('pad', 'low'), low=('bass', dict(A='cbo', B='cbo', **{'*': 'cb'})), pulse=('drums', 'war'))

# ==== next

ALL = [f for f in list(globals().values()) if callable(f) and getattr(f, '__module__', '') == __name__ and f.__name__ not in ('Tune', 'fits', 'echo', 'every', 'up')]
if __name__ != '__main__':
    for f in ALL: f()
else:
    import traceback
    for f in ALL:
        try: f()
        except Exception as e: print('!!', f.__name__, str(e)[:260], '| line', [t.lineno for t in traceback.extract_tb(e.__traceback__) if t.name == f.__name__])
    for k, t in TUNES.items(): d = [t['pats'][n]['len'] * 15 / t['bpm'] / t['pats'][n]['pace'] for n in t['seq']]; print(f"{k:20s} intro {d[0]:.1f}s loop {sum(d[1:]):.1f}s  " + ' '.join(f'{n}:{x:.1f}' for n, x in zip(t['seq'], d)))
    print('\n'.join(FIT))
