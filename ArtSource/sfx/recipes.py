"""One recipe per sound. Every layer is a cut from a real recording; @snd says how many takes there are and how loud the sound sits in the game.
eff = loudness in play (dB, loudest 120 ms, K-weighted) at volume 1; the file is written so that eff is reached through the gain in GAIN."""
from lib import *
S = {}
GAIN = {'swing': .34, 'hit': .62, 'land': .34, 'jump': .22, 'dash': .42, 'hurt': .7, 'glint': .24, 'clink': .42, 'rustle': .4, 'blip': .16, 'talk': .14, 'tick': .2, 'slam': .85, 'bossRoar': .9, 'bossDie': .95, 'enemyDie': .6, 'mend': .6, 'potBreak': .55,
        'parry': .55, 'thrust': .6, 'whip': .6, 'screech': .5, 'menuOpen': .3, 'menuClose': .3, 'confirm': .4, 'charge': .4, 'mendStart': .3, 'roar': .9, 'chalk': .5, 'roll': .3}
def snd(name, n=1, eff=-22, **kw):
    def d(f): S[name] = (f, n, eff, kw); return f
    return d
def gain(name): return GAIN.get(name, GAIN['roar'] if name.startswith('roar_') else GAIN['roll'] if name.startswith('roll_') else GAIN['hit'] if name.startswith('hit_') else .5)
def mix(*parts):
    """parts: (sound, dB, seconds later); each is levelled by its loudest 60 ms first, so dB means what it says."""
    return layer(*[(nrms(p[0]),) + tuple(p[1:]) for p in parts])
def near(key, n, before, after, k=0, **kw):
    """A window round the nth loudest moment of a file, shaped so it starts and ends in silence."""
    x = load(key, k); E = events(x, **kw) or [(0, len(x) / SR)]; pk = sorted(((np.abs(x[int(a * SR):int(b * SR) + 1]).max(), a + np.abs(x[int(a * SR):int(b * SR) + 1]).argmax() / SR) for a, b in E), reverse=True); t = pk[n % len(pk)][1]
    a = max(0, t - before); return cut(x, a, t - a + after, min(.004, before * .5 + .0005), after * .6)
def at(key, t, dur, k=0, fi=.002, fo=None): return cut(load(key, k), t, dur, fi, fo)
V = lambda v, *a: a[v % len(a)]

# ---- the pieces nearly everything is made of ---------------------------------------------------------------------------------------------
BD = 'v:Membranophones/Struck Membranophones/Bass Drum 3 - Legacy/'; ST = 'v:Idiophones/Struck Idiophones/'
def bag(n, r=1., dur=.16): return pitch(near('b:0576', n, .004, dur), r)                              # a cloth bag dropped on a floor: Bead's own body
def boom(n=0, r=1., t=.3): return decay(strike(pitch(load(BD + V(n, 'bdrum_muted_fff_rr1.wav', 'bdrum_muted_fff_rr2.wav', 'bdrum_muted_ff_rr1.wav', 'bdrum_muted_mf_rr1.wav')), r)), t, .02)
def blast(n=0, r=1.): return strike(pitch(load(V(n, 'b:1806', 'b:1808', 'b:1807')), r))                       # a distant blast: a very short, very low push
def fist(n, r=1., dur=.12, top=3000): return lp(pitch(near('b:' + V(n, '2460', '2461', '2464', '2465', '2468', '2466'), 0, .003, dur), r), top)
def fall(n, r=1.): return strike(pitch(near('b:' + V(n, '2452', '2454', '2453', '2455'), 0, .006, .28), r), 14)
def whoosh(n, r=1., big=False): x = fade(unwhistle(pitch(near('b:0573' if big else 'b:0572', n, .11, .15), r)), .02, .05); return x if big else hp(hp(x, 170), 170)
def air(n, r=1.): x = load('b:' + V(n, '1796', '1801', '1795', '1800', '1798', '1797')); return fade(unwhistle(pitch(x, r)), .02, .08)
def upto(x, before): i = int(envdb(x, .01).argmax()); return fade(x[max(0, i - int(before * SR)):], .02, .1)          # start this long before the loudest moment
def flap(n, r=1.): return pitch(near('b:' + V(n, '1788', '1790', '1787', '1792', '1794', '1793'), 0, .05, .1, gap=.05), r)
def snap(n, r=1.): return pitch(near('b:' + V(n, '3424', '3425', '3423', '3422', '3421'), n // 5, .003, .05, gap=.03), r)      # one fibre of a rope letting go
def twig(n, r=1.): return pitch(near('b:1299', n, .002, .07, gap=.05), r)
def carrot(n, r=1.): return pitch(near('b:' + V(n, '1599', '1600', '1598'), n // 3, .003, .09, gap=.03), r)
def bone(n, r=1.): return pitch(near('b:' + V(n, '1408', '1409', '2594', '2595'), n // 4, .003, .1, gap=.04), r)
def stone(n, r=1., dur=.22): return pitch(near('b:1022', n, .004, dur), r)
def wood(n, r=1., dur=.1): return pitch(near('b:' + V(n, '1588', '1589', '1590', '1589', '1590'), n % 3 if n else 0, .003, dur), r)
def glass(n, r=1.): return strike(pitch(near('b:' + V(n, '1333', '1323', '1325', '1335'), 0, .003, .5), r), 12)
def shatter(n, r=1.): return pitch(near('b:' + V(n, '1123', '1122', '1121', '1591', '2039'), 0, .004, .55), r)
def tin(n, r=1., t=.18): return decay(pitch(near('b:' + V(n, '0246', '0247', '1773', '1777', '1771'), 0, .003, .3), r), t, .01)
def splash(n, r=1., dur=.5): return pitch(near('b:' + V(n, '1534', '1530', '1532', '1533', '1529'), 0, .01, dur), r)
def mud(n, r=1.): return pitch(load('p:25-CC0-mud-sfx/mud_%02d.ogg' % V(n, 4, 5, 8, 6, 3, 2)), r)
def leaves(n, dur=.3, r=1.): x = load('b:' + V(n, '1813', '1811', '1812', '1814')); return pitch(cut(x, V(n, .2, .6, .5, .8), dur, .008, dur * .6), r)
def cloth(n, dur=.25, r=1.):
    """A coat sleeve rubbed, slowed until it sounds like felt, over the soft flutter of a flag."""
    d = dur * .7 * r; x = clean(load('b:1104'), 16); y = pitch(cut(x, V(n, .35, 1.4, 2.6, 4.55, 5.07, 6.42), min(d, .45), .02, d * .5), .68 * r); f = cut(load('b:1789'), V(n, .35, 1.3, 1.95, 2.5), dur, .03, dur * .5); return lp(mix((y, 0), (hp(f, 150), -5)), 5200)
def tear(n, r=1.): return pitch(near('b:0013', n, .01, .16, gap=.06), r)
def rope(n, dur=.4, r=1.):
    """Cord pulled through cloth: the grain of it, without the whistle a taut line makes."""
    x = hp(hp(load('b:1821'), 480), 480); return pitch(cut(x, V(n, .35, .8, 1.25), dur, .03, dur * .5), .85 * r)
def creaks(n, dur=.45, r=1.): x = load('b:' + V(n, '3420', '3422', '3421', '3423')); return pitch(cut(x, V(n, .2, .15, .1, .3), dur, .03, dur * .3), r)
def debris(n, dur=.5): return pitch(near('b:1022', n + 3, .004, dur), 1.3)
HARP = 'o:VCSL/Chordophones/Composite Chordophones/Folk Harp/*_[A-G]*[2-4]_v2_*.wav'; CHIME = 'o:VCSL/Idiophones/Struck Idiophones/Hand Chimes/*[34]_r01*.wav'; PIANO = 'v:Chordophones/Zithers/Upright Piano, Knight/Sustains/*.wav'
GLOCK = 'o:VCSL/Idiophones/Struck Idiophones/Glockenspiel/glock_soft_[CG][456]*.wav'; KAL = 'v:Idiophones/Plucked Idiophones/Kalimba, Kenya/*_[A-F]*4_*.wav'; WINE = 'o:VCSL/Idiophones/Friction Idiophones/Wine Glasses/Sustains/Slow/*.wav'; BOWV = ST + 'Vibraphone/Bowed/*.wav'; PSAL = 'o:VCSL/Chordophones/Zithers/Psaltery, Bowed and Plucked/Pluck/*.wav'
D3, E3, A3, D4, E4, F4, G4, A4, D5, E5, F5, G5, A5, D6, E6, A6 = 50, 52, 57, 62, 64, 65, 67, 69, 74, 76, 77, 79, 81, 86, 88, 93
def ring(key, m, dur=1.5, top=None): x = note(key, m, dur); return lp(x, top) if top else x
def halo(m, dur, rise=.4, k=WINE): x = note(k, m); x = x[int(.4 * SR):int((.4 + dur) * SR)]; return fade(x, rise, dur * .55)        # a wet finger on a glass rim

# ---- Bead ------------------------------------------------------------------------------------------------------------------------------
@snd('swing', 4, -29, fi=.003)
def _(v): return shelf(lp(mix((whoosh(v * 2, V(v, 1., .94, 1.06, .97)), 0), (hp(cloth(v, .17, 1.25), 500), -7, .015), (hp(flap(v, 1.5), 500), -12, .04)), 7000), 3500, -4)
@snd('hit', 4, -21)
def _(v): return mix((bag(v, V(v, .95, 1., .9, 1.03), .11), 0), (boom(v, 1.25, .14), -5), (fist(v, .95, .06, 3800), -6), (hp(snap(v), 700), -17, .001), (hp(tear(v + 2, 1.2)[:2400], 900), -24, .006))
@snd('land', 4, -32)
def _(v): return lp(mix((lp(near('b:' + V(v, '1839', '1840', '1839', '1840'), v // 2, .005, .1), 900), 0), (bag(v + 4, V(v, 1.15, 1.08, 1.2, 1.12), .09), -4), (hp(cloth(v, .12, 1.2), 600), -20, .01)), 4200)
@snd('jump', 4, -34, fi=.003)
def _(v): return lp(mix((hp(bag(v + 1, 1.5, .06), 160), -2), (hp(strike(flap(v, V(v, 1.5, 1.6, 1.42, 1.55)), 14), 220), 0, .002), (strike(whoosh(v + 3, 1.5), 16), -5, .012)), 4600)
@snd('dash', 4, -27, fi=.003)
def _(v): return lp(mix((upto(air(v, V(v, 1.55, 1.4, 1.6, 1.5)), .055), 0), (hp(strike(flap(v + 1, 1.3), 14), 250), -5, .004), (hp(cloth(v, .22, 1.1), 700), -11, .02)), 6500)
@snd('dbljump', 3, -26, fi=.003)
def _(v): return lp(mix((hp(near('b:0840', v, .02, .12), 120), 0), (hp(near('b:0840', v + 1, .02, .16), 160), -4, .085), (whoosh(v + 5, 1.3), -5, .03)), 5200)
@snd('hang', 2, -28)
def _(v): return lp(mix((creaks(v, .2, .85), -4), (wood(v + 1, .8, .07), -2), (bag(v, 1.2, .08), 0)), 4500)
@snd('hook', 3, -26)
def _(v): return lp(mix((rope(v, .2, 1.4), -6), (whoosh(v + 7, 1.35), 0), (wood(v + 1, 1., .06), -5, .17), (hp(near('b:0054', v, .002, .06), 900), -10, .17), (snap(v), -10, .175)), 6500)
@snd('throw', 3, -26, fi=.003)
def _(v): return lp(mix((whoosh(v + 1, V(v, 1.1, 1., 1.18)), 0), (hp(flap(v + 2, 1.4), 200), -9, .03), (hp(cloth(v, .16, 1.2), 500), -9, .02)), 6500)
@snd('whip', 4, -20, fi=.003)
def _(v):
    w = fade(unwhistle(pitch(near('b:' + V(v, '1795', '1801', '1796', '1800'), 0, .16, .05), .8)), .06, .03); c = near('b:' + V(v, '2949', '2951', '2952', '2950'), 0, .002, .22); return lp(mix((w, -3), (decay(c, .34, .004), 0, .215), (bag(v, 1.1, .1), -6, .215), (boom(v, 1.5, .1), -11, .215)), 6800)
@snd('slash', 4, -21, fi=.003)
def _(v):
    b = load('b:' + V(v, '0327', '0331', '0328', '0332')); b = near('b:' + V(v, '0327', '0331', '0328', '0332'), 0, .09, .13); return shelf(mix((unwhistle(near('b:' + V(v, '0127', '0128', '0127', '0128'), 0, .1, .16)), 0), (hp(pitch(b, V(v, .95, .9, 1., .86)), 900), -9, .01), (tear(v, 1.1), -12, .06)), 6000, -5)
@snd('thrust', 3, -21, fi=.003)
def _(v): return shelf(mix((unwhistle(near('b:' + V(v, '1798', '1797', '1802'), 0, .1, .09)), 0), (hp(near('b:' + V(v, '0327', '0329', '0328'), 0, .08, .07), 1200), -12, .01), (wood(v, .75, .07), -6, .1), (snap(v), -13, .1)), 6500, -4)
@snd('hurt', 3, -16)
def _(v): return mix((boom(v, .95, .3), 0), (bag(v, .75, .16), 0), (lp(tear(v, .8), 6500), -6, .012), (fist(v, .8, .08, 2500), -4), (lp(near('o:Karoryfer_BigcatCello/Samples/noises/stuk%s.wav' % V(v, '07', '12', '08'), 0, .003, .3), 1800), -9, .004))
@snd('death', 1, -17)
def _(v):
    p = load('b:0554'); un = env(cut(p, .8, 2.2), [(0, .2), (.5, 1), (2.2, .05)]); c = env(bend(cut(load('o:Karoryfer_BigcatCello/Samples/sus/A2_mp_d.wav'), .3, 1.6), [(0, 1), (1, .72)]), [(0, 0), (.12, 1), (.6, .5), (1.2, .2), (2., 0)])
    return room(mix((boom(0, .85, .5), 0), (bag(0, .65, .2), -2), (rope(0, .7, .8), -8, .06), (hp(un, 200), -13, .15), (lp(c, 1400), -11, .1), (ring(HARP, D3 + 12, 1.8), -13, .45), (ring(HARP, A3, 1.8), -14, .8), (bag(3, 1.2, .1), -14, 1.05), (bag(5, 1.3, .1), -19, 1.3)), -17, .5)
@snd('swim', 3, -29)
def _(v): x = clean(load('b:0690')); a = V(v, 0, 1, 2); y = near('b:1579', V(v, 2, 5, 7), .03, .25); return lp(mix((lp(splash(v + 1, .8, .32), 2200), 0), (y, -8, .02), (whoosh(v, .8), -8)), 4200)
@snd('splash', 4, -21)
def _(v): return shelf(mix((splash(v, V(v, 1, .95, 1.05, .9), .5), 0), (lp(near('b:' + V(v, '1521', '1519', '1521', '1519'), 0, .01, .25), 600), -4)), 6000, -4)
@snd('parry', 3, -18)
def _(v): return lp(mix((decay(pitch(near(ST + 'Anvil/Anvil_Hit%s_v3_rr1_Mid.wav' % V(v, '2', '3', '1'), 0, .001, .9), V(v, .84, .8, .88)), .75), -2), (decay(pitch(load(ST + 'Brake Drum/BrakeDrum1_Hammer_v3_rr1_Mid.wav'), .8), .35), -7), (near('b:0402', v, .003, .2), -4), (boom(v, 1.1, .2), -4), (snap(v), -10)), 8500)
@snd('poundStart', 1, -25)
def _(v): return lp(mix((env(rope(1, .32, 1.1), [(0, .2), (.28, 1), (.32, 0)]), 0), (air(2, 1.3), -3), (creaks(1, .25, .9), -8, .06)), 5000)
@snd('pound', 2, -14)
def _(v): return mix((blast(v, .8), 0), (boom(v, .8, .4), 0), (bag(v, .6, .2), -2), (stone(v, .75), -6, .004), (fist(v, .7, .1), -5), (debris(v), -20, .06))
@snd('cometCharge', 1, -22)
def _(v):
    g = load('o:VSCO2CE/VSCO 1 Percussion/varMetal/Gong/gong_roll_medium_f.wav'); g = cut(g, 1.4, 1.5, .5, .35); return lp(mix((g, -2), (env(creaks(3, 1.2, .8), [(0, .1), (1.4, 1)]), -5), (env(rope(0, .7, .6), [(0, 0), (1, 1), (1.17, 0)]), -4, .3)), 6500)
@snd('comet', 1, -17)
def _(v):
    f = cut(load('b:1340'), .02, .8, .02, .5); return mix((air(4, .7), 0), (whoosh(1, .7, True), -2, .02), (f, -3, .03), (blast(0, .75), -3, .02), (near('b:2131', 0, .02, .3), -14, .05))
@snd('howl', 3, -20)
def _(v):
    c = load('o:Karoryfer_BigcatCello/Samples/sus/%s_f_d.wav' % V(v, 'C2', 'Eb2', 'C2')); c = bend(cut(c, V(v, .1, .1, .5), 1.0, .1, .5), [(0, .62), (.3, V(v, .9, .84, .8)), (1, .56)]); w = at('b:0155', V(v, 1., 4., 7.), 1.2, fi=.25, fo=.7); o = load('b:1400'); o = pitch(cut(o, V(v, .3, 5., .5), .6, .2, .38), .5)
    return room(lp(mix((lp(c, 2200), 0), (w, 0), (lp(o, 2400), -14, .05), (near('b:1543', 0, .1, .4), -8)), 5000), -14, .6)
@snd('shard', 2, -23)
def _(v): return lp(mix((whoosh(v + 4, 1.25), 0), (hp(pitch(load('b:' + V(v, '2126', '2123')), .95), 700), -6, .02), (glass(v + 1, .9)[:9000], -12, .02)), 9000)
@snd('grow', 1, -25)
def _(v): r = bend(rope(1, .5), [(0, 1.5), (1, .8)]); return lp(mix((r, 0), (creaks(2, .4, .9), -7), (lp(cloth(2, .4, .8), 2500), -5, .05), (bag(2, .9, .12), -3, .33)), 5000)
@snd('shrink', 1, -26)
def _(v): r = bend(rope(1, .42), [(0, .9), (1, 1.8)]); return lp(mix((r, 0), (creaks(1, .3, 1.3), -7), (cloth(0, .25, 1.4), -7, .03), (bag(6, 1.6, .07), -5, .24)), 6000)
@snd('magnet', 1, -23)
def _(v):
    pins = clean(load('b:0194')); p = cut(pins, .03, .5)[::-1]; g = pitch(cut(load('o:VCSL/Idiophones/Struck Idiophones/Gong 1/gong_2_mp.wav'), 0, .55, .01, .4), .9); return lp(mix((g, -7), (hp(p, 1500), -8), (tin(2, 1.1, .14), -3, .42), (near('b:0194', 3, .002, .2), -11, .46), (whoosh(3, .8, True), 0, .33), (bag(1, 1., .1), -3, .43)), 6500)
@snd('unravel', 1, -17)
def _(v):
    r = cut(load('b:1821'), 2.4, 1.7, .5, .1); return room(mix((r, -2), (env(creaks(3, 1.2, .8), [(0, .3), (1.3, 1)]), -9, .2), (blast(1, .7), 1, 1.55), (boom(1, .8, .5), 0, 1.55), (tear(0, .7), -4, 1.55), (cut(load('b:0013'), 3.3, .8, .01, .6), -10, 1.57), (fall(0, .8), -5, 1.56), (ring(HARP, D4, .9), -19, 1.6)), -15, .5)
@snd('tangleHit', 2, -23)
def _(v): return lp(mix((creaks(v, .22, .8), -4), (bag(v + 2, 1.05, .12), 0), (boom(v, 1.4, .1), -7), (snap(v + 3, .8), -8, .01)), 5000)
@snd('tangleFree', 1, -20)
def _(v): return room(mix((creaks(0, .5, 1.1), -6), (rope(0, .6, 1.1), 0, .25), (cloth(2, .45), -5, .4), (flap(1, 1.1), -4, .55), (ring(HARP, D4, 1.2), -9, .5), (ring(HARP, A4, 1.2), -10, .62), (ring(HARP, E5, 1.2), -11, .76)), -18, .4)

# ---- hits, by what is hit --------------------------------------------------------------------------------------------------------------------
@snd('hit_cloth', 4, -21)
def _(v): return mix((bag(v, V(v, .85, .9, .8, .94), .15), 0), (boom(v, 1.15, .16), -4), (fist(v + 1, .85, .07, 2600), -7), (lp(cloth(v, .16, 1.1), 5000), -15, .01), (snap(v), -20))
@snd('hit_metal', 4, -21)
def _(v): return lp(mix((tin(v, V(v, .9, .8, 1., .85), .13), 0), (bag(v, 1., .1), -2), (boom(v, 1.3, .14), -6), (decay(near(ST + 'Brake Drum/BrakeDrum%s_v3_rr1_Mid.wav' % V(v, '1_Hammer', '2_Hammer3', '1_YarnM', '2_Hammer3'), 0, .001, .3), .16), -9)), 7000)
@snd('hit_glass', 4, -21)
def _(v): return lp(mix((near('b:0320', v, .003, .13), 0), (decay(glass(v, V(v, .8, .85, .7, .75)), .14), -6), (bag(v + 1, 1.1, .08), -3), (hp(near('b:0771', v, .002, .1), 900), -14, .01)), 8500)
@snd('hit_shell', 4, -21)
def _(v): return lp(mix((wood(v, V(v, .62, .58, .66, .6), .09), 0), (near('b:' + V(v, '1598', '1599', '1600', '1598'), v, .003, .08, gap=.03), -7), (near(ST + 'Cajon/Cajon_hit1_*.wav', 0, .003, .12, k=v), -2), (boom(v, 1.3, .13), -6), (bag(v, 1.1, .07), -7)), 7000)
@snd('hit_bone', 4, -21)
def _(v): return lp(mix((decay(pitch(near(ST + 'Woodblock/wood_click_f*.wav', 0, .003, .12, k=v % 3), V(v, .62, .7, .57, .66)), .1), -4), (bone(v, V(v, .8, .9, .75, .85)), -3), (wood(v + 2, .8, .06), -3), (boom(v, 1.35, .13), -4), (bag(v, 1., .08), -4)), 7500)
@snd('hit_wood', 4, -21)
def _(v): return lp(mix((wood(v, V(v, .85, .8, .9, .76), .12), 0), (near('b:0536', v, .003, .14), -3), (boom(v, 1.3, .13), -6), (bag(v, 1.1, .07), -6), (twig(v, .9), -18, .008)), 6500)
@snd('hit_ink', 4, -21)
def _(v): m = 'p:25-CC0-mud-sfx/mud_%02d.ogg' % V(v, 4, 5, 8, 6); return lp(mix((pitch(near(m, 0, .003, .16), V(v, .85, .8, .75, .9)), 0), (bag(v, .8, .14), 0), (boom(v, 1.1, .15), -5), (lp(splash(v, .8, .16), 2500), -10, .01)), 5000)
@snd('hit_plant', 4, -21)
def _(v): return lp(mix((leaves(v, .16), -7), (bag(v, 1., .12), 0), (carrot(v, .7), -6), (twig(v + 1, .8), -9, .004), (boom(v, 1.25, .13), -6)), 7000)
@snd('bossHit', 4, -20)
def _(v): return mix((bag(v, V(v, .72, .68, .76, .7), .18), 0), (boom(v, .95, .26), -1), (fist(v, .8, .1, 3000), -4), (snap(v, .9), -13), (tear(v, .9), -18, .012))
@snd('enemyDie', 4, -19)
def _(v):
    d = near('b:0581', V(v, 3, 4, 5, 6), .003, .1, gap=.05); return mix((bag(v, .85, .15), 0), (boom(v, 1.1, .22), -3), (tear(v, V(v, 1, .92, 1.08, .96)), -4, .015), (lp(near('b:0551', v, .002, .06), 2500), -8), (cloth(v, .35, 1.1), -13, .06), (d, -18, V(v, .16, .19, .14, .21)), (d, -23, V(v, .27, .3, .24, .31)))
@snd('bonkWall', 3, -23)
def _(v): return lp(mix((bag(v, V(v, .9, .84, .95), .13), 0), (near('b:1025', v, .003, .14), -3), (boom(v, 1.2, .16), -5)), 3500)
@snd('bonkRock', 3, -21)
def _(v): return lp(mix((stone(v, V(v, 1., .92, 1.07), .16), 0), (bag(v, .9, .1), -3), (boom(v, 1.2, .14), -6), (debris(v, .25), -17, .03)), 6500)
@snd('clink', 4, -26)
def _(v): return lp(mix((decay(near(ST + 'Anvil/Anvil_Hit%s_v2_rr1_Mid.wav' % V(v, '3', '2', '1', '3'), 0, .001, .3), .16), -7), (decay(pitch(near('b:0403', V(v, 0, 1, 2, 3), .002, .16), V(v, .8, .86, .75, .82)), .12), -4), (wood(v, 1.1, .05), -2), (hp(near('b:0054', 0, .002, .05), 600), -8)), 7500)
@snd('glassHit', 4, -22)
def _(v): return lp(mix((glass(v, V(v, .9, .95, .8, .88)), -3), (decay(near('b:0320', v, .003, .2), .2), -1), (hp(near('b:0487', v, .002, .15), 500), -9)), 9000)
@snd('crystalBreak', 4, -18)
def _(v): return shelf(mix((shatter(v, V(v, .85, .8, .9, .88)), 0), (boom(v, 1.05, .22), -5), (hp(near('b:0771', v, .003, .4), 500), -8, .05), (hp(pitch(load('b:' + V(v, '2128', '2125', '2127', '2126')), .9), 500), -12, .13), (stone(v, .9, .1), -8)), 5500, -5)
@snd('iceCrack', 4, -20)
def _(v): return shelf(mix((cut(load('b:' + V(v, '2207', '2208', '2206', '2205')), V(v, .05, .24, .48, .5), V(v, .4, .3, .4, .4), .003, .2), 0), (stone(v, .7, .12), -5), (boom(v, 1.1, .18), -6), (creaks(v, .3, .55), -12, .03)), 6000, -5)
@snd('potBreak', 3, -21)
def _(v): return shelf(mix((near('b:' + V(v, '1643', '1645', '1646'), 0, .004, .32), 0), (wood(v, .8, .08), -5), (boom(v, 1.25, .14), -8), (hp(near('b:1650', 0, .004, .3), 400), -13, .07)), 6000, -5)
@snd('rockBreak', 3, -18)
def _(v): return mix((stone(v, .8, .35), 0), (boom(v, .9, .3), -1), (blast(v, .9), -5), (stone(v + 2, 1.1, .3), -6, .06), (debris(v), -10, .13), (bone(v, .6), -12))
@snd('slam', 4, -13)
def _(v): return mix((boom(v, V(v, .82, .78, .86, .8), .38), 0), (blast(v, V(v, .85, .9, .8, .87)), 0), (fall(v % 3, .8), -3), (fist(v, .75, .1, 3200), -5), (stone(v % 3, .7, .16), -8), (cloth(v % 3, .3, .8), -20, .05), (debris(v % 3, .4), -23, .08))
@snd('explode', 2, -14)
def _(v):
    f = cut(load('b:' + V(v, '1341', '1340')), .02, .9, .004, .7); return mix((blast(v, .7), 1), (boom(v, .7, .55), 0), (lp(f, 5000), -4, .01), (shatter(v + 1, .6), -18, .01), (stone(v, .7, .3), -9, .02), (debris(v, .7), -17, .15))
@snd('burst', 3, -20)
def _(v): return mix((lp(near('b:0551', v, .002, .07), 3500), -2), (bag(v, .8, .18), 0), (flap(v, .9), -4, .01), (tear(v, .9), -7, .01), (boom(v, 1., .2), -5), (cloth(v + 1, .3), -14, .05))

# ---- foes and warnings ------------------------------------------------------------------------------------------------------------------------
@snd('chalk', 4, -26)
def _(v):
    x = clean(load('b:3223'), 18); a, d = V(v, (.17, .3), (.94, .22), (1.42, .3), (1.66, .3)); y = cut(x, a, d, .012, .1); y = shelf(hp(lp(y, 6200), 500), 4200, -4); return mix((y, 0), (lp(cloth(v, .2, .8), 2500), -14), (lp(bag(v, 1.3, .05), 900), -13))
@snd('charge', 4, -27)
def _(v):
    r = V(v, .72, .66, .78, .7); a = creaks(v, .4, r); b = clean(load('b:0605')); b = pitch(cut(b, V(v, .6, 2.5, 4.5, 2.7), .4, .1, .1), .6); n = len(a) / SR
    return lp(mix((env(a, [(0, .15), (n * .8, 1), (n, .4)]), 0), (env(b, [(0, .1), (.55, 1), (.66, 0)]), -7), (env(rope(v, .4, .7), [(0, 0), (.5, 1), (.57, 0)]), -7)), 4500)
@snd('warn', 3, -26)
def _(v):
    t = lambda k, r: decay(lp(strike(pitch(near('o:VCSL/Membranophones/Struck Membranophones/Frame Drum/HDrum%s_HitMuted_v3_rr%d_Sum.wav' % (V(v, 'L', 'L', 'S'), 1 + k % 2), 0, .003, .16), r)), 1800), .16, .02)
    return mix((t(0, V(v, .9, .84, .74)), -3), (t(1, V(v, 1., .94, .82)), 0, .115), (wood(v, .7, .05), -9, .115), (snap(v), -13, .115))
@snd('leap', 3, -24, fi=.003)
def _(v): return lp(mix((lp(near('b:' + V(v, '1837', '1838', '1839'), 0, .01, .12), 1500), 0), (whoosh(v, .85, True), -1, .04), (flap(v, 1.), -4, .05), (cloth(v, .3, .9), -13, .06)), 5500)
@snd('drop', 3, -24)
def _(v): return lp(mix((twig(v, .8), -5), (snap(v, .8), -5, .004), (wood(v, .7, .07), -3), (bend(air(v, 1.2), [(0, 1.15), (1, .75)]), -1, .03)), 5500)
@snd('spit', 3, -24)
def _(v): x = clean(load('b:1245')); return lp(mix((near('b:0748', V(v, 1, 3, 5), .02, .12), -8), (fade(mud(v + 2, 1.35)[:int(.2 * SR)], .001, .1), 0, .01), (cut(x, V(v, .3, .62, 1.05), .14, .01, .09), -6), (whoosh(v, 1.3), -5, .02)), 5500)
@snd('buzz', 3, -25)
def _(v): x = clean(load('b:1000'), 12); y = cut(x, V(v, 2.2, 4.6, 7.4), .55, .06, .25); w = cut(clean(load('b:0797'), 12), V(v, 2.7, 3.2, 6.1), .55, .05, .25); return lp(mix((bend(y, [(0, V(v, .8, .74, .86)), (.4, V(v, 1.05, .96, 1.1)), (1, .8)]), -2), (bend(w, [(0, .8), (.5, 1.), (1, .7)]), 0)), 3800)
@snd('screech', 3, -20)
def _(v):
    d = load('b:' + V(v, '3209', '3210', '3208')); d = bend(cut(d, V(v, 1., 1.6, 2.2), .55, .03, .3), [(0, 1.25), (.35, 1.7), (1, 1.05)]); c = load('b:' + V(v, '1881', '1883', '1884')); c = bend(cut(c, .1, .6, .02, .35), [(0, .95), (.3, 1.2), (1, .85)]); m = pitch(cut(load('o:VCSL/Idiophones/Struck Idiophones/Suspended Cymbal 1/susCymb1_bow_17.wav'), 1.6, .5, .05, .35), .85)
    return room(shelf(lp(mix((c, 0), (d, -2), (m, -9), (near('b:1543', 0, .05, .3), -10)), 6500), 3500, -5), -17, .4)
@snd('phase', 3, -21)
def _(v):
    c = load(('o:VCSL/Idiophones/Struck Idiophones/Suspended Cymbal 1/susCymb1_scrape_1.wav', ST + 'Suspended Cymbal 2/susCymb2_scrape_2.wav', 'o:VSCO2CE/VSCO 1 Percussion/varMetal/Gong/gong_scrape_2.wav')[v]); r = lp(cut(c, .12, .55, .002, .3)[::-1], 5000)
    return room(lp(mix((r, -4), (cloth(v, .4, .7)[::-1], -2, .05), (air(v, .8), 0, .16), (lp(leaves(v, .4, .6), 2500), -10, .3)), 5000), -12, .6)
@snd('freezeBreath', 2, -22)
def _(v): x = load('b:1603'); b = cut(x, .56, .85, .08, .5); i = cut(load('b:' + V(v, '2206', '2205')), .2, .9, .05, .4); return shelf(mix((pitch(b, V(v, .8, .72)), 0), (pitch(load('b:1405')[int(2.0 * SR):int(3.1 * SR)], .85) * swell(int(round(1.1 * SR / .85)), .2, 1, 1.5)[:len(pitch(load('b:1405')[int(2.0 * SR):int(3.1 * SR)], .85))], -4), (hp(i, 900), -14, .1)), 5000, -5)
@snd('laser', 2, -22)
def _(v):
    w = load('o:VCSL/Idiophones/Friction Idiophones/Wine Glasses/Sustains/Fast/%s' % V(v, 'glass2_F#4_Fast_1_Main.wav', 'glass3_A#4_Fast_1_Main.wav')); w = cut(w, .5, .6, .02, .5); k = near('b:0832', v, .1, .3); return lp(mix((lp(k, 6000), -3), (fade(lp(w, 4000)[:int(.3 * SR)], .02, .22), -14), (near('b:0128', 0, .08, .25), 0), (glass(v + 1, .7), -9, .08), (blast(v, 1.), -5, .07)), 6500)
@snd('rustle', 4, -26, fi=.003)
def _(v): a = clean(load('b:1104'), 16); t, d = V(v, (.36, .45), (1.4, .4), (3.45, .3), (4.55, .35)); return shelf(lp(mix((lp(cut(a, t, d, .03, .2), 6500), -3), (cloth(v, .4), 0), (flap(v + 1, .9), -5, .06)), 7000), 3500, -4)
@snd('rest', 1, -23)
def _(v): return room(mix((cloth(2, .45, .8), -7), (bag(3, 1., .12), -8, .12), (ring(PIANO, D4, 2.6, 2200), 0, .3), (ring(PIANO, A4, 2.6, 2200), -3, .62), (ring(PIANO, E5, 2.6, 2400), -6, 1.0), (ring(HARP, D5, 2.), -9, 1.42)), -15, .6)

# ---- the world and what it gives -----------------------------------------------------------------------------------------------------------------
@snd('glint', 4, -31)
def _(v): return lp(mix((ring(KAL, V(v, D5, A5 - 12, E5, A5), .3), -3), (hp(glass(v + 1, 1.05)[:7000], 1500), -9), (ring(PSAL, V(v, D6, A5, E6, A5), .3, 6000), -9), (hp(near('b:0581', v, .002, .04, gap=.05), 500), -3)), 7000)
@snd('itemGet', 1, -21)
def _(v): return room(mix((cloth(0, .3), -14), (ring(HARP, D4, 2.4), 0, .06), (ring(HARP, A4, 2.4), -2, .2), (ring(HARP, D5, 2.4), -2, .34), (ring(HARP, E5, 2.2), -2, .5), (ring(HARP, A5, 2.), -4, .7), (ring(PSAL, A5, 1.8, 6500), -12, .7)), -13, .6)
@snd('abilityGet', 1, -19)
def _(v):
    g = cut(load('o:VCSL/Idiophones/Struck Idiophones/Gong 1/gong_p.wav'), 0, 3.6, .3, 2.6); s = cut(load('o:Karoryfer_BigcatCello/Samples/sus/A2_p_d.wav'), .2, 2.6, .8, 1.4); s2 = semi(cut(load('o:Karoryfer_BigcatCello/Samples/sus/C2_p_d.wav'), .2, 2.6, .8, 1.4), 2)
    h = [(ring(HARP, m, 3.), d, .3 + i * .17) for i, (m, d) in enumerate([(D4, 0), (A4, -1), (D5, -2), (E5, -2), (A5, -2), (D6, -4)])]; return room(mix((lp(g, 900), -5), (s, -9, .2), (s2, -9, .2), *h, (ring(PSAL, A5, 2.2, 6000), -9, 1.15), (ring(PSAL, D6, 2.2, 6000), -11, 1.42), (halo(A5, 1.6, .8), -19, .6), (ring(PIANO, D4, 3., 1800), -4, .28), (ring(PIANO, A4, 3., 1800), -8, .3)), -13, .7)
@snd('mend', 2, -22)
def _(v): return room(mix((creaks(v, .3, 1.2), -13), (rope(v, .4, 1.2), -9), (ring(PIANO, V(v, A4, D5), 1.8, 2200), -1, .1), (ring(HARP, V(v, D5, A5), 1.8), -2, .22), (ring(HARP, V(v, A5, D6), 1.6), -5, .36), (bag(3, 1.2, .08), -11, .1)), -15, .5)
@snd('mendStart', 1, -29)
def _(v): t = clean(load('b:0554')); return lp(mix((env(creaks(3, .9, 1.25), [(0, .3), (.7, 1)]), -5), (env(rope(0, .7, 1.05), [(0, .1), (.55, 1), (.67, 0)]), 0), (cloth(3, .5, .8), -8, .1), (bag(5, 1.4, .06), -8)), 4000)
@snd('beadling', 2, -22)
def _(v):
    b = near('b:2241', 9, .002, .6, gap=.03); m = V(v, (A4, D5, E5, A5), (D5, E5, A5, D6)); return room(mix((hp(b, 700), -19), *[(ring(KAL, k, 1.), -1 - i, .04 + i * .15) for i, k in enumerate(m)], *[(ring(HARP, k, 1.4), -5 - i, .045 + i * .15) for i, k in enumerate(m)], (bag(4, 1.5, .06), -9)), -14, .5)
@snd('secret', 1, -22)
def _(v): return room(mix((stone(4, .8, .2), -11), (ring(PIANO, D4, 2.4, 1800), -1, .1), (ring(PSAL, A4, 2.2, 5000), -4, .1), (ring(PSAL, D5, 2.2, 5000), -4, .42), (ring(PIANO, A4, 2.4, 2000), -3, .43), (ring(PSAL, E5, 2.4, 5000), -5, .8), (ring(HARP, E5, 2.2), -5, .81)), -11, .8)
@snd('unlock', 1, -20)
def _(v): k = load('b:1540'); return room(mix((cut(k, .55, .6, .004, .2), -3), (cut(k, 1.28, .3, .003, .15), 0, .55), (boom(2, 1., .3), -5, .56), (wood(0, .6, .12), -5, .56), (ring(HARP, D4, 1.7), -7, .66), (ring(HARP, A4, 1.7), -8, .78), (ring(HARP, D5, 1.6), -10, .9)), -17, .5)
@snd('lever', 1, -21)
def _(v): k = load('b:1540'); return mix((pitch(cut(load('b:3209'), 2.2, .35, .04, .1), .7), -8), (cut(k, 1.28, .3, .003, .15), 0, .3), (boom(3, 1.15, .2), -4, .3), (wood(1, .65, .1), -3, .3))
def slab(d): x = load('b:0580'); return lp(cut(x, V(d, 1.2, 4.2), 1.1, .1, .2), 3500)
@snd('gateOpen', 1, -20)
def _(v): return room(mix((stone(1, .7, .2), -4), (env(slab(0), [(0, .5), (.5, 1), (1.1, .3)]), -1, .04), (creaks(3, .7, .5), -10, .2), (fall(1, .8), -5, 1.05), (boom(1, .9, .3), -4, 1.06), (debris(2), -19, 1.1)), -18, .5)
@snd('gateClose', 1, -17)
def _(v): return room(mix((env(slab(1)[:int(.5 * SR)], [(0, .3), (.4, 1), (.5, .8)]), -5), (boom(0, .8, .42), 0, .44), (stone(0, .65, .3), -1, .44), (blast(0, .85), -3, .44), (tin(3, .6, .2), -13, .45), (debris(1), -18, .5)), -17, .5)
@snd('bell', 2, -20)
def _(v):
    b = load('b:3446'); c = pitch(cut(b, .03, 3.2, .001, 2.6), V(v, 1., .94)); return mix((c, 0), (decay(strike(pitch(load(ST + 'Brake Drum/BrakeDrum1_YarnM_v3_rr1_Mid.wav'), .7)), .3), -12, .008), (boom(1, 1.1, .2), -10, .008))

# ---- pages, buttons, purses ---------------------------------------------------------------------------------------------------------------------------
def finger(n, r=1.): return pitch(near('b:1427', n * 3 + 1, .003, .07, gap=.05), r)
@snd('tick', 4, -38)
def _(v): return lp(mix((finger(v, V(v, 1.5, 1.6, 1.42, 1.55)), 0), (hp(near('b:0581', v + 8, .002, .03, gap=.05), 400), -11)), 4000)
@snd('blip', 3, -37)
def _(v): return lp(mix((finger(v + 4, V(v, 1.2, 1.3, 1.25)), 0), (bag(v, 1.7, .05), -4), (hp(near('b:0613', v * 2, .002, .03), 700), -14)), 4000)
@snd('talk', 4, -37)
def _(v): return lp(mix((near('o:Karoryfer_HorsePulse/Samples/fx/fx_perc_%d_p_rr1.wav' % V(v, 1, 2, 3, 1), 0, .002, .07), 0), (finger(v + 7, V(v, 1.25, 1.1, 1.18, 1.32)), -2), (hp(cloth(v, .05, 1.2), 500), -17)), 2600)
@snd('confirm', 2, -32)
def _(v): return lp(mix((wood(v + 1, 1.1, .06), -2), (finger(v, 1.), 0), (snap(v, 1.2), -13, .045), (bag(v + 3, 1.4, .07), -3, .05)), 4500)
@snd('deny', 2, -32)
def _(v): return lp(mix((finger(v, .75), 0), (bag(v, 1., .08), -3), (finger(v + 2, .66), -2, .11), (bag(v + 1, .9, .08), -4, .11)), 1700)
@snd('menuOpen', 2, -33)
def _(v): p = near('b:' + V(v, '2216', '2212'), 0, .16, .12); return shelf(lp(mix((p, 0), (cloth(v, .3), -5), (bag(v, 1.3, .07), -7, .12)), 6000), 3000, -5)
@snd('menuClose', 2, -33)
def _(v): return lp(mix((near('b:' + V(v, '1412', '1411'), 0, .12, .1), 0), (cloth(v + 1, .2, 1.1), -9)), 3800)
@snd('buy', 2, -27)
def _(v): c = near('b:' + V(v, '0339', '0341'), 0, .003, .5); return lp(mix((bag(v, 1.2, .1), -2), (hp(c, 400), -4, .06), (near('b:0193', v + 2, .003, .12), -11, .16), (bag(v + 3, 1.1, .1), -5, .3)), 6000)
