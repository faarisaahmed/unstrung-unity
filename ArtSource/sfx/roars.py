"""One voice for every boss. Nothing here is an animal pretending: they are toys and sewing things, so most throats are bowed strings, brass, drums that were rubbed, doors and ropes, slowed down and made to breathe."""
from recipes import *
CEL = 'o:Karoryfer_BigcatCello/Samples/sus/'; BASS = 'o:VSCO2CE/Strings/Solo Contrabass/'; TBN = 'o:VSCO2CE/Brass/OldTrombone/'; TUBA = 'o:VSCO2CE/Brass/Tuba/sus/Tuba3_sus_'; DIDG = 'v:Aerophones/Lip Aerophones/Didgeridoo/Didgeridoo1_'
RUB = 'o:VCSL/Membranophones/Struck Membranophones/Bass Drum 2/bassdrum_rub'; CYM = 'o:VCSL/Idiophones/Struck Idiophones/Suspended Cymbal 1/susCymb1_'; GNG = 'o:VCSL/Idiophones/Struck Idiophones/Gong 1/'
def span(key, t, d, r=1., pts=None, fi=.05, fo=None, top=None):
    """d seconds (after varispeed) out of a long recording, with its own swell."""
    k = np.mean([p[1] for p in pts]) if pts else r; x = load(key) if isinstance(key, str) else key; x = x[int(t * SR):int((t + d * k) * SR)]; x = bend(x, pts) if pts else pitch(x, r); x = lp(x, top) if top else x; return fade(x, fi, fo or d * .45)
def cello(n, d, pts, t=.12, dyn='f', **k): return span(CEL + f'{n}_{dyn}_d.wav', t, d, pts=pts, **k)
def cat(n, d, pts): return span('b:' + V(n, '1881', '1882', '1883', '1884'), .03, min(d, .85 / np.mean([p[1] for p in pts])), pts=pts, fi=.04)
def wings(n, r=1., d=1.): return span('b:' + V(n, '2891', '2893', '2892', '2894'), .25, d, r, fi=.03)
def breath(n, r=1.): return pitch(load('b:' + V(n, '1543', '0287')), r)
SHAPE = {'bark': [(0, -7), (.05, 0), (.22, -1), (.5, -9), (1, -30)], 'moan': [(0, -14), (.14, 0), (.4, -4), (.7, -12), (1, -30)], 'swell': [(0, -22), (.3, -6), (.46, 0), (.62, -5), (1, -30)], 'rise': [(0, -24), (.45, -9), (.7, -1), (.76, 0), (.86, -10), (1, -30)],
         'two': [(0, -9), (.05, -1), (.2, -6), (.36, -17), (.43, -4), (.48, 0), (.66, -7), (1, -30)], 'three': [(0, -8), (.04, -3), (.17, -13), (.24, -2), (.36, -13), (.45, 0), (.65, -8), (1, -30)], None: [(0, 0), (1, 0)]}
def shaped(x, k): q = SHAPE[k]; return x * 10 ** (np.interp(np.linspace(0, 1, len(x)), [a for a, _ in q], [b for _, b in q]) / 20)
def roar(name, shape=None, sub=-3, **kw):
    def d(f): S['roar_' + name] = (lambda v: shelf(shelf(shaped(lp(f(), 8500), shape), 4500, -3), 85, sub, False), 1, -14, dict(tail=.25, fi=.002, **kw)); return f
    return d
OPEN = [(0, 500), (.18, 2600), (.5, 2200), (1, 450)]

@snd('bossRoar', 3, -14, tail=.25, fi=.002)
def _(v):
    p = [(0, V(v, .8, .74, .7)), (.2, V(v, 1., .92, .86)), (1, V(v, .7, .62, .6))]; c = cello(V(v, 'C1', 'Eb1', 'C1'), 1.5, p); g = shaken(c, load('b:3210')[int(2 * SR):int(3.5 * SR)], .7)
    return room(shaped(mix((mouth(g, OPEN), 0), (cat(v, 1.4, [(0, .7), (.3, .8), (1, .55)]), -3), (span(RUB + '7.wav', .6, 1.4, 1.1), -3), (breath(v, .6), -9), (boom(v, .8, .4), -5)), V(v, 'bark', 'moan', 'two')), -15, .6)
@snd('bossDie', 1, -12, tail=.6)
def _(v):
    g = cut(load(GNG + 'gong_f.wav'), 0, 3.6, .002, 2.8); c = cello('C1', 2.6, [(0, 1.), (.25, .92), (1, .5)]); u = env(span('b:0554', .8, 2.4, 1.1), [(0, 1), (2.4, .1)])
    return room(mix((boom(0, .72, .7), 0), (blast(0, .6), -1), (fall(0, .7), -4), (lp(g, 1800), -5), (mouth(shaken(c, load('b:3209')[int(.5 * SR):int(3.5 * SR)], .6), [(0, 2400), (.4, 1200), (1, 260)]), -3, .05), (tear(0, .6), -6, .03), (span('b:0013', 3.3, 1.3, .7, fo=1.), -12, .1), (hp(u, 200), -13, .5), (boom(1, .7, .6), -5, 1.15), (fall(2, .75), -7, 1.15), (debris(1), -17, 1.2), *[(bag(i, 1.2, .1), -15 - 2 * i, 1.6 + i * .23 - i * i * .012) for i in range(5)]), -14, .8)

@roar('gnarlknot', 'two')
def _():   # knitting balled round old needles: knots dragging over one another
    r = span('b:3426', 1.2, 1.7, .8); return room(mix((r, 0), (mouth(shaken(cello('C1', 1.6, [(0, .7), (.25, .9), (1, .6)]), r, .8), OPEN), 0, .05), (creaks(3, 1.3, .6), -6, .1), (span('b:0583', .3, 1.2, .8), -15, .2), (boom(0, .85, .4), -6, .05)), -17, .5)
@roar('mossmother', 'moan')
def _():   # a burr the size of a cottage: hooks tearing loose, dry stems
    d = span('b:3209', 1.2, 1.7, pts=[(0, .42), (.3, .6), (1, .38)]); return room(mix((mouth(d, OPEN), 0), (cat(1, 1.5, [(0, .6), (.4, .66), (1, .5)]), -2, .05), (leaves(0, 1., .6), -9), (span(RUB + '2.wav', 1., 1.6, 1.2), -4), *[(tear(i, .7), -12, .15 + i * .21) for i in range(4)]), -17, .5)
@roar('brassbeetle', 'bark')
def _():   # a grub inside an unfinished bell
    t = span(TBN + 'Buzz/Trombone_Buzz_F1_v2_1.wav', .05, 1.5, pts=[(0, .8), (.25, 1.), (1, .72)]); b = decay(pitch(near('b:0543', 0, .002, .5), .6), .5); return room(mix((mouth(through(t, b, .5), OPEN), 0), (span(GNG + 'gong_mf.wav', .02, 1.7, .9, fi=.05), -5), (cat(3, 1.2, [(0, .75), (1, .6)]), -7), (span('b:0543', .4, 1.2, .7), -15), (boom(1, .9, .3), -6)), -16, .5)
@roar('petalmaw', 'two')
def _():   # wet felt jaws, a throat of roots
    d = span(DIDG + 'BarkDown2_Main.wav', 0., 1.5, .8, fi=.02); return room(mix((d, 0), (cat(0, 1.3, [(0, .55), (.3, .7), (1, .45)]), -2, .04), (lp(span('b:0778', .5, 1.2, .55), 2500), -9), (mud(0, .5), -7, .08), (mud(2, .55), -9, .7), (leaves(1, .8, .5), -12, .2), (boom(2, .85, .35), -7)), -17, .5)
@roar('glassmoths', 'swell')
def _():   # two voices of wet glass that do not quite agree, and leaded wings
    w = 'o:VCSL/Idiophones/Friction Idiophones/Wine Glasses/Sustains/Fast/'; a = span(w + 'glass1_D#4_Fast_1_main.wav', .4, 1.6, pts=[(0, .47), (.3, .52), (1, .45)]); b = span(w + 'glass2_F#4_Fast_1_Main.wav', .4, 1.6, pts=[(0, .47), (.4, .5), (1, .44)])
    return room(mix((span(CYM + 'bow_17.wav', .9, 1.6, .7), 0), (shaken(a, wings(0, .8), .6), -8), (shaken(b, wings(1, .8), .6), -9, .06), (wings(2, .75, 1.3), -3), (cello('Eb2', 1.4, [(0, .9), (.3, 1.05), (1, .8)]), -9, .03), (near('b:0771', 1, .003, .3), -16, .05)), -14, .7)
@roar('wickwidow', 'moan')
def _():   # a widow's cry behind a veil: a cello sliding down, wax and breath
    c = cello('Gb2', 1.9, [(0, .92), (.18, 1.12), (.5, 1.02), (1, .7)]); c2 = cello('C2', 1.9, [(0, .92), (.2, 1.09), (.5, .99), (1, .72)]); return room(mix((mouth(c, [(0, 900), (.2, 3000), (1, 500)]), 0), (mouth(c2, [(0, 800), (.25, 2400), (1, 400)]), -4, .04), (span('b:1405', 1.95, 1.5, .7, fi=.08), -8), (span(BASS + 'SusNV/BKCtbss_SusNV_E0_v3_rr1.wav', .3, 1.7, .95), -4), (finger(2, .8), -16, .1), (finger(5, .8), -17, .32), (finger(8, .75), -18, .5)), -13, .8)
@roar('ossuaryknight', 'bark')
def _():   # bone in thimble plate: a hollow helm and what is left of a breath
    t = span(TUBA + 'A#0_v3_rr1_Mid.wav', .02, 1.5, pts=[(0, .9), (.2, 1.), (1, .8)]); h = decay(pitch(near('b:0247', 0, .002, .4), .5), .4); return room(mix((mouth(through(t, h, .45), OPEN), 0), (cat(2, 1.4, [(0, .62), (1, .5)]), -4), (breath(0, .5), -5, .02), *[(bone(i, .7), -8 - i, .06 + i * .13) for i in range(6)], (tin(0, .6, .3), -10), (boom(0, .85, .35), -6)), -15, .6)
@roar('sporecap', 'swell')
def _():   # the softest voice: an old priest woken, more yawn than roar
    y = span('b:1405', 1.95, 2., .52, fi=.15); return room(lp(mix((y, -2), (mouth(span(DIDG + 'Sus2_Main.wav', .8, 2., .9, fi=.4), [(0, 300), (.4, 900), (1, 250)]), 0), (cello('C1', 1.9, [(0, .8), (.4, .92), (1, .75)], dyn='mp', fi=.35), -4), (span(RUB + '2.wav', 2., 1.8, .9, fi=.3), -5), (lp(near('b:0551', 1, .002, .06), 900), -8, .95), (cloth(2, .5, .6), -13, 1.)), 2600), -13, .7)
@roar('hush')
def _():   # her beak is sewn shut: an owl's call held behind felt, and the air her wings move
    o = pitch(cut(load('b:3459'), .15, 1.05, .06, .3), .5); o2 = pitch(cut(load('b:1400'), .2, .9, .1, .5), .36); w = near('b:0573', 2, .11, .15); return room(mix((mouth(shaken(fade(o[:int(1.5 * SR)], .02, .9), creaks(2, .8, .5), .6), [(0, 350), (.4, 700), (1, 200)]), -8), (mouth(unwhistle(fade(o2[:int(1.5 * SR)], .02, 1.)), [(0, 700), (.4, 1500), (1, 250)]), -8, .1), (span('b:1543', 0, 1.1, .5), -5), (pitch(w, .5), 0, .05), (pitch(w, .46), -1, .55), (pitch(w, .43), -4, 1.05), (lp(creaks(2, .8, .5), 1500), -10, .3), (boom(3, .8, .3), -8, .1)), -12, .8)
@roar('gearwright', 'rise')
def _():   # a treadle sewing machine the size of a house, starting
    m = span('b:1115', 5., 2., pts=[(0, .35), (.6, .55), (1, .4)], fi=.15); d = span('b:0616', .1, 1.5, pts=[(0, .34), (.4, .42), (1, .3)]); return room(mix((m, -1), (mouth(d, [(0, 700), (.3, 2600), (1, 600)]), -5, .1), (mouth(span(TUBA + 'D#1_v3_rr1_Mid.wav', .02, 1.6, pts=[(0, .55), (.3, .7), (1, .5)]), OPEN), 0), (pitch(near('b:1540', 0, .003, .3), .55), -3), (tin(3, .5, .4), -7, .5), (pitch(near('b:1540', 1, .003, .3), .5), -5, 1.02), (boom(0, .75, .45), -5)), -15, .6)
@roar('choir', 'moan')
def _():   # seven tin masks and one breath: small reeds and bowed strings heard through a can
    can = decay(pitch(near('b:0667', 0, .002, .5), .8), .35); v = [span(note('o:VCSL/Aerophones/Edge-blown Aerophones/Baroque %s Recorder/Sustain/*.wav' % k, m), .05, 1.7, pts=[(0, .97), (.15, 1.), (.7, 1.), (1, .93)], fi=.09 + .02 * i) for i, (k, m) in enumerate([('Bass', 50), ('Bass', 57), ('Tenor', 62), ('Tenor', 63), ('Alto', 68)])]
    c = mix(*[(q, -2 * i, .02 * i) for i, q in enumerate(v)]); return room(mix((lp(through(shaken(c, breath(0, .5), .5), can, .75), 3600), -4), (through(cello('C2', 1.6, [(0, 1.08), (.2, 1.12), (1, 1.05)]), can, .5), 0), (through(cello('Eb2', 1.6, [(0, .9), (.2, .94), (1, .88)]), can, .5), -1), (cello('Eb1', 1.6, [(0, .9), (.2, .94), (1, .88)]), -3), (span('b:1405', 1.95, 1.2, .8), -9), (tin(0, .7, .4), -6), (tin(4, .6, .4), -8, .09), (boom(2, .9, .3), -8)), -12, .8)
@roar('gullet', 'moan')
def _():   # a leviathan in a cistern: a drum skin dragged with a wet thumb, water after it
    a = span(RUB + '12.wav', .8, 2., pts=[(0, .75), (.3, .95), (1, .55)]); return room(mix((a, 0), (span(RUB + '7.wav', .5, 2., .8), -1), (mouth(cello('C1', 1.8, [(0, .55), (.3, .7), (1, .45)]), OPEN), -4, .05), (span('b:1026', .5, 1.5, .5, top=2200), -13, .3), (splash(1, .6, .5), -8, .1), (splash(4, .5, .5), -12, .9), (boom(1, .7, .5), -5)), -11, .9)
@roar('brinematron', 'bark')
def _():   # leather, wet rope, a sea inside a shell
    l = span('b:3426', 6., 1.7, .6); sea = span('o:VCSL/Membranophones/Other Membranophones/Ocean Drum/OceanDrum_Sus_2_Mid.wav', 2., 2., .7, fi=.4, top=3000); return room(mix((l, -2), (mouth(shaken(span(TBN + 'Buzz/Trombone_Buzz_G1_v2_1.wav', .05, 1.6, pts=[(0, .55), (.3, .7), (1, .5)]), l, .7), OPEN), 0), (breath(0, .45), -4), (sea, -9), (splash(0, .7, .5), -9, .08), (near('b:0008', 0, .05, .2), -15, .3), (boom(2, .8, .4), -6)), -14, .7)
@roar('vitrius', 'swell')
def _():   # a furnace drawing breath through a glass body
    f = span('b:1341', .02, 1.7, .75, fi=.01, top=4000); t = span(TUBA + 'F1_v3_rr1_Mid.wav', .02, 1.6, pts=[(0, .5), (.25, .62), (1, .45)]); return room(mix((f, 0), (mouth(t, OPEN), -1, .03), (cat(1, 1.3, [(0, .6), (1, .48)]), -5), (pitch(load('b:1602')[int(.2 * SR):], .45), -5), (shatter(3, .6), -15, .5), (blast(1, .7), -3), (boom(1, .8, .4), -5)), -15, .6)
@roar('cindertwins', 'two')
def _():   # two halves of one fire: a low one and a high one, struck like a match
    m = near('b:0004', 0, .03, .9); return room(mix((m, -7), (near('b:2131', 0, .02, .4), -9, .02), (span('b:1340', .02, 1.3, .9, fi=.01, top=5000), -2), (mouth(cello('Eb1', 1.4, [(0, .8), (.2, 1.), (1, .7)]), OPEN), -1), (mouth(cello('A2', 1.3, [(0, .9), (.2, 1.12), (1, .75)]), [(0, 700), (.2, 3200), (1, 500)]), -5, .12), (cat(3, 1.2, [(0, .8), (.3, 1.), (1, .7)]), -4, .06), (blast(0, .8), -5)), -16, .5)
@roar('prismwarden', 'bark')
def _():   # a knight of jet glass: a bowed plate and a low horn
    h = span(TBN + 'Sustain/Trombone_Sustain_A#1_v4_1.wav', .02, 1.7, pts=[(0, .72), (.2, .8), (1, .66)]); return room(mix((mouth(h, OPEN), 0), (span(CYM + 'bow_20.wav', 1.6, 1.7, .6), -4), (span(CYM + 'bow_13.wav', 1.6, 1.6, .55), -5), (cello('Gb1', 1.6, [(0, .75), (.2, .84), (1, .66)]), -2), (glass(3, .55), -12, .02), (near('b:0402', 0, .003, .3), -7), (boom(0, .85, .4), -6)), -13, .7)
@roar('reflection')
def _():   # Bead's own small sounds, backwards and cold
    h = mix((tear(0, .7), 0), (bag(0, .6, .25), 0), (rope(0, .6, .7), -4)); r = np.concatenate([np.zeros(int(.35 * SR)), h])[::-1][:int(.9 * SR)]; c = cello('C3', 1.3, [(0, .7), (.3, .8), (1, .62)]); return room(mix((r, 0), (near('b:0402', 1, .003, .3), -3, .8), (mouth(c, [(0, 700), (.3, 2600), (1, 450)]), -2, .2), (span(CYM + 'bow_7.wav', .3, 1.3, .7), -8, .2), (whoosh(1, .6), -2, .7), (shatter(2, .7), -15, .8), (boom(1, 1., .3), -4, .8)), -11, .8)
@roar('carillon')
def _():   # the great bell wakes: iron groaning on its hawser, then the strike
    b = pitch(cut(load('b:3446'), .03, 1.15, .001, 1.), .5); return room(mix((mouth(span('b:0616', .1, 1.1, pts=[(0, .3), (.5, .4), (1, .33)]), [(0, 600), (.5, 2200), (1, 700)]), -5), (creaks(3, .9, .5), -9), (b, -1, .35), (mouth(span(TUBA + 'F1_v3_rr1_Mid.wav', .02, 1.7, pts=[(0, .55), (.3, .67), (1, .5)]), OPEN), 0, .3), (span(GNG + 'gong_f.wav', 0, 2., .8, fi=.01), -6, .35), (boom(0, .75, .5), -4, .35)), -14, .8)
@roar('galeharrow', 'swell')
def _():   # wind that learned to be a bird
    w = span('b:0155', 1., 1.9, pts=[(0, .8), (.35, 1.25), (1, .7)], fi=.25); o = span('b:1403', .35, 1.6, pts=[(0, .5), (.3, .66), (1, .42)], fi=.12); return room(mix((w, 0), (mouth(o, [(0, 900), (.3, 3200), (1, 700)]), -5), (mouth(cello('Eb2', 1.6, [(0, .8), (.3, 1.05), (1, .66)]), OPEN), -4, .05), (wings(1, .6, 1.5), -3), (breath(0, .6), -6), (span('b:0322', .15, .6, .5), -17, .4), (boom(3, .8, .4), -7)), -13, .8)
@roar('quill', 'bark')
def _():   # nine torn pages and a nib on dry paper
    p = [(pitch(near('b:' + V(i, '2212', '2215', '2216', '2214', '0362', '0363'), 0, .08, .2), .85), -5 - i % 3, .05 + i * .16) for i in range(7)]; return room(mix(*p, (span('b:3236', .3, 1.4, .6, top=4000), -8), (mouth(cello('Gb1', 1.6, [(0, .8), (.2, .95), (1, .7)]), [(0, 500), (.2, 2200), (1, 400)]), 0), (span(BASS + 'SusNV/BKCtbss_SusNV_G0_v3_rr1.wav', .2, 1.6, .9), -2), (span('b:1405', 1.95, 1.3, .7), -8), (near('b:1410', 0, .003, .15), -4, .02), (tear(1, .7), -10, 1.1), (boom(2, .9, .3), -8)), -15, .6)
@roar('inkwraith', 'two')
def _():   # a blot that learned to hate: a drain swallowing
    g = span('b:1026', 4.2, 1.7, .5, fi=.05, top=3000); g2 = span('b:1027', 3.8, 1.7, .42, fi=.05, top=2500); return room(mix((g, -1), (g2, -3, .1), (mouth(span(DIDG + 'BarkDown2_Main.wav', 0., 1.6, .62, fi=.03), OPEN), 0), (cat(2, 1.5, [(0, .5), (.4, .58), (1, .4)]), -3), (mud(4, .5), -7, .05), (mud(1, .5), -8, .6), (span(RUB + '7.wav', .7, 1.6, .9), -4)), -13, .7)
@roar('gnash', 'three')
def _():   # whalebone blades clacking, hunger under them
    j = [(pitch(near('b:' + V(i, '1588', '1589', '1590'), i % 3, .002, .1), .55 + .03 * (i % 4)), -6 - (i % 3), .02 + i * .075 + (i // 5) * .1) for i in range(12)]; d = span('b:3210', 1.6, 1.6, pts=[(0, .5), (.25, .72), (1, .42)]); return room(mix((mouth(d, [(0, 700), (.25, 3000), (1, 500)]), -1), (cat(0, 1.4, [(0, .62), (.3, .75), (1, .5)]), 0), (mouth(cello('C1', 1.5, [(0, .6), (.3, .75), (1, .5)]), OPEN), -2), *j, (span(RUB + '2.wav', .5, 1.5, 1.1), -5), (boom(0, .8, .4), -6)), -15, .6)
@roar('stingercourt', 'swell')
def _():   # three blades drawn, three pairs of wings
    b = [span('b:1000', t, 1.6, pts=[(0, a * .7), (.3, a), (1, a * .72)], fi=.12) for t, a in ((1.5, .62), (4., .78), (6.5, .94))]; return room(mix((b[0], 0), (b[1], -3, .1), (b[2], -6, .2), (span('b:0797', 5.5, 1.3, .7, fi=.1), -6, .05), *[(near('b:' + V(i, '0327', '0329', '0328'), 0, .1, .2), -13, .1 + i * .19) for i in range(3)], (cello('Eb1', 1.5, [(0, .8), (.25, 1.), (1, .75)]), -5), (boom(1, .9, .3), -8)), -16, .5)
@roar('rimehorn', 'moan')
def _():   # a frozen stag calling across snow
    s = span('b:3618', 1.7, 2., pts=[(0, .42), (.3, .52), (1, .36)], fi=.15); return room(mix((mouth(s, [(0, 900), (.35, 2600), (1, 500)]), -2), (mouth(cello('C2', 1.9, [(0, .62), (.3, .8), (1, .54)]), OPEN), 0), (breath(0, .5), -3), (cut(pitch(load('b:2206'), .6), .3, 1.2, .01, .6), -12, .3), (span(TUBA + 'A#0_v3_rr1_Mid.wav', .02, 1.7, .8), -4), (boom(1, .8, .4), -8)), -11, 1.)
@roar('sentinel', 'rise')
def _():   # an iron stove that kept its breath
    d = span('b:0616', .1, 1.7, pts=[(0, .26), (.4, .33), (1, .24)]); p = decay(pitch(near('b:0543', 1, .002, .5), .45), .5); t = span(TUBA + 'F1_v3_rr1_Mid.wav', .02, 1.7, pts=[(0, .42), (.3, .5), (1, .4)]); return room(mix((mouth(through(t, p, .5), OPEN), 0), (mouth(d, [(0, 500), (.4, 1800), (1, 500)]), -4), (breath(0, .42), -3, .05), (span('b:1341', .3, 1.5, .6, top=1500), -5), (cut(load('b:2207'), .05, .5, .003, .3), -14, .02), (cut(load('b:2208'), .22, .5, .003, .3), -15, .6), (boom(0, .7, .5), -4)), -14, .7)
@roar('weaver', 'swell', maxdur=2.8)
def _():   # who made the Strand: a loom, eight arms and a voice nobody has heard for an age
    v = [(cello(n, 2.1, [(0, a * .97), (.3, a), (.7, a), (1, a * .94)], dyn='mf', fi=.3), d, .05 * i) for i, (n, a, d) in enumerate([('C1', 1.122, 0), ('Gb1', 1.189, -2), ('C2', 1.122, -4), ('Eb2', 1.122, -7), ('Gb2', 1.189, -8)])]; k = [(pitch(near('b:' + V(i, '1588', '1590', '1589'), i % 3, .002, .1), .7), -13, .1 + i * .11 + .02 * (i % 3)) for i in range(8)]
    return room(mix(*[(mouth(x, [(0, 500), (.4, 2200), (1, 400)]), d, t) for x, d, t in v], (span(BASS + 'SusNV/BKCtbss_SusNV_E0_v3_rr1.wav', .3, 2.1, .89, fi=.2), -1), (span('b:3426', 9., 1.8, .5), -6), *k, (boom(0, .72, .5), -4)), -11, 1.)
@roar('selene', 'swell', maxdur=3.)
def _():   # the moon coming apart: satin, silver thread, a gong that swells instead of being struck
    g = span('o:VSCO2CE/VSCO 1 Percussion/varMetal/Gong/gong_roll_medium_f.wav', 1.6, 2.3, .8, fi=.5); c = [(mouth(cello(n, 2.2, [(0, a), (.35, a * 1.0), (1, a * .89)], fi=.25), [(0, 600), (.35, 2800), (1, 450)]), d, t) for n, a, d, t in (('C1', 1.122, 0, 0), ('Gb2', 1.189, -5, .06), ('C2', 1.122, -3, .03))]
    return room(mix((g, 0), *c, (span(CYM + 'bow_13.wav', 1.4, 2.1, .6, fi=.3), -7), (span('b:0013', 3.3, 1.5, .55, fo=1.1, top=4500), -13, .5), (ring(PIANO, D4, 2.2, 1500), -10, .25), (boom(0, .7, .6), -3, .25), (blast(0, .6), -5, .25)), -10, 1.1)
@roar('hollowthread', maxdur=2.8)
def _():   # nothing, wearing a face: the same breath in and out through a bored bead
    b = span('b:1405', 1.95, 1.4, .6, fi=.1); h = b[::-1]; w = span('b:0155', 5., 2.1, .55, fi=.4, top=1200); return room(mix((mouth(h, [(0, 300), (1, 1800)]), -3), (mouth(b, [(0, 1800), (1, 300)]), -2, 1.2), (w, -1), (span('b:1823', 1., 2., .55, fi=.3, top=2500), -6), (span(RUB + '7.wav', .3, 2.1, .62, fi=.2), 0, .15), (mouth(cello('Eb1', 1.9, [(0, .55), (.45, .62), (1, .45)]), [(0, 300), (.5, 1600), (1, 260)]), -2, .2), (glass(0, .4), -15, 1.15), (boom(1, .68, .6), -4, 1.15)), -9, 1.1)
@roar('unraveller', 'rise', maxdur=2.8)
def _():   # tailor's shears, slowed until they are a voice
    s = span('b:0008', .2, 1.7, .5, fi=.03); s2 = span('b:0008', 2.2, 1.7, .5, fi=.03); return room(mix((s, -2), (mouth(cello('C1', 1.9, [(0, .7), (.2, .8), (1, .45)]), OPEN), 0, .05), (span(BASS + 'SusNV/BKCtbss_SusNV_F#0_v3_rr1.wav', .2, 1.9, .8), -2), (span('b:0013', 3.3, 1.7, .5, fo=1.2, top=5000), -8, .25), (span('b:1405', 1.95, 1.4, .5)[::-1], -6), (span(CYM + 'scrape_1.wav', .1, 1.2, .6), -12, .8), (boom(0, .7, .5), -4, .05), (pitch(near('b:0008', 0, .003, .2), .5), -7, 1.45)), -11, .9)
@roar('lintking', 'three')
def _():   # a fat king of fluff, heard through his own fur
    g = span('b:0486', 0., 1.7, pts=[(0, .62), (.3, .72), (1, .55)]); return room(lp(mix((g, -1), (cat(1, 1.4, [(0, .55), (1, .45)]), -1), (mouth(span(TUBA + 'A#1_v3_rr1_Mid.wav', .02, 1.5, pts=[(0, .6), (.2, .74), (1, .55)]), OPEN), 0), (cloth(0, .8, .6), -7), (cloth(4, .8, .6), -9, .6), (bag(0, .55, .25), -2), (bag(2, .55, .25), -5, .9), (tin(1, .8, .15), -14, .05)), 2600), -18, .5)
@roar('hoarder', 'two')
def _():   # a coin purse that learned to eat
    c = [(near('b:0193', i, .003, .3), -13 - i % 3, .05 + i * .17) for i in range(7)]; return room(mix((mouth(span(TBN + 'Buzz/Trombone_Buzz_A#1_v2_1.wav', .05, 1.4, pts=[(0, .5), (.25, .66), (1, .45)]), OPEN), 0), (span(RUB + '7.wav', .5, 1.4, .9), -5), (cat(3, 1.4, [(0, .6), (.3, .72), (1, .5)]), -1), (span('b:0486', 1.8, 1.4, .7), -4), *[(pitch(x, .8), d, t) for x, d, t in c], (pitch(near('b:0575', 0, .003, .25), .7), -9, 1.3), (boom(2, .9, .3), -7)), -17, .5)
@roar('rollmasters')
def _():   # three old toys squaring up: wood, leather, wool; a top humming down
    w = span('b:1268', 1.8, 1.1, .8, fi=.05); return room(mix((wood(0, .6, .14), 0), (boom(3, 1.1, .2), -2), (fist(2, .7, .14), 0, .19), (boom(1, 1., .22), -1, .19), (bag(0, .7, .2), 0, .38), (boom(0, .85, .35), 0, .38), (span('b:1268', 2., 1.2, .7, fi=.1), -9, .1), (span(DIDG + 'Sus2_Main.wav', .8, 1.1, 1.05, fi=.15, top=1200), -11, .35), (whoosh(0, .6, True), -4, .3), (decay(cat(1, 1.1, [(0, .75), (1, .6)]), .9), -7, .38)), -17, .5)
@roar('firstbead', 'moan', maxdur=3.)
def _():   # before the Strand: a pearl that remembers every bell
    b = [(span(note(BOWV, m), .2, 2.3, 1., fi=.4), d, t) for m, d, t in ((52, -8, 0), (57, -9, .1))]; g = span(GNG + 'gong_f.wav', 0, 2.6, .7, fi=.12); return room(mix((g, 0), (mouth(cello('Eb1', 2.2, [(0, .9), (.3, .94), (1, .84)], fi=.2), OPEN), -1), (mouth(cello('A1', 2.2, [(0, .96), (.3, 1.), (1, .89)], fi=.25), OPEN), -4, .05), (span(TUBA + 'D#1_v3_rr1_Mid.wav', .02, 2., pts=[(0, .9), (.3, .94), (1, .84)], fi=.15), -3), *b, (pitch(cut(load('b:3446'), .03, 1.4, .001, 1.), .42), -8, .2), (boom(0, .68, .6), -3, .2), (blast(0, .6), -5, .2)), -10, 1.1)

# ---- rolling: seamless loops made of many small windows of a real surface, laid on a ring ----------------------------------------------------------------------
def ring_of(key, spans, T, grain=.16, dens=3., r=1., seed=1, top=None, low=None, quiet=False):
    """T seconds that end where they begin: grains wrap round, so there is no seam to hear."""
    rng = np.random.default_rng(seed); x = load(key); x = clean(x, 12) if quiet else x; x = pitch(x, r); x = lp(x, top) if top else x; x = hp(x, low) if low else x; N = int(T * SR); y = np.zeros(N); g = int(grain * SR); w = np.sqrt(np.hanning(g)); n = int(T / grain * dens); w = np.hanning(g)
    for i in range(n):
        a, b = spans[rng.integers(len(spans))]; s = int(rng.uniform(a, b) / r * SR); z = x[s:s + g]
        if len(z) < g: continue
        o = int((i + rng.uniform(-.3, .3)) * N / n) % N; k = (o + np.arange(g)) % N; y[k] += z * w * rng.uniform(.8, 1.15)
    return y
def turn(x, T, n, depth, seed=2):
    """The ball is not round: it leans once per turn. n whole turns fit the loop."""
    rng = np.random.default_rng(seed); t = np.arange(len(x)) / len(x) * 2 * np.pi; return x * (1 - depth / 2 + depth / 2 * (np.sin(n * t + .6 * np.sin(t + rng.uniform(0, 6))) + .25 * np.sin(2 * n * t + 1)))
def bumps(T, parts):
    y = np.zeros(int(T * SR))
    for x, db, t in parts: k = (int(t * SR) + np.arange(len(x))) % len(y); y[k] += nrms(x) * 10 ** (db / 20)
    return y
def loop(name, T): return lambda f: S.__setitem__('roll_' + name, (lambda v: f(T), 1, -36, dict(loop=True)))
@loop('cloth', 2.4)
def _(T): a = turn(ring_of('b:1104', [(.4, .7), (1.45, 1.75), (2.62, 2.95), (5.1, 5.35)], T, .14, 3, .5, 3, top=2000, low=120, quiet=True), T, 6, .7); return layer((nrms(a), -3), (bumps(T, [(lp(bag(i, 1.1, .1), 700), -5 - (i * 5) % 4, (i + .5) * T / 6 + .015 * (i % 3)) for i in range(6)]), 0))
@loop('stone', 2.4)
def _(T): a = turn(ring_of('b:1107', [(.1, .6), (1.05, 1.4)], T, .1, 3, .55, 4, top=3600, low=200, quiet=True), T, 7, .5); return layer((nrms(a), -4), (nrms(ring_of('b:0580', [(1.5, 4.), (5., 8.)], T, .12, 3, 1.1, 5, top=1500, low=90)), -5), (bumps(T, [(lp(stone(i, 1.2, .07), 1800), -8 - (i * 3) % 5, (i + .4) * T / 9 + .02 * (i % 4)) for i in range(9)]), 0))
@loop('wood', 2.4)
def _(T): a = turn(ring_of('b:1268', [(1.95, 2.2), (4., 4.3), (5.9, 6.2)], T, .15, 3, 1., 6, top=2200, low=80), T, 7, .5); return layer((nrms(a), 0), (bumps(T, [(lp(wood(i, .7, .06), 1500), -9 - (i * 3) % 4, (i + .3) * T / 7 + .02 * (i % 3)) for i in range(7)]), 0))
@loop('glass', 2.4)
def _(T):
    m = [(hp(near('b:2241', 12 + i, .002, .05, gap=.03), 300), -13 - (i * 5) % 7, (i * .381966) % 1 * T) for i in range(40)]; a = turn(ring_of('o:VCSL/Membranophones/Other Membranophones/Ocean Drum/OceanDrum_Sus_1_Mid.wav', [(2., 9.)], T, .2, 3, .8, 7, top=4500, low=250), T, 7, .4); b = [(decay(lp(near('b:0320', i, .003, .1), 1500), .08), -8 - i % 3, (i + .5) * T / 7) for i in range(7)]; return lp(layer((nrms(a), -7), (bumps(T, m), -3), (bumps(T, b), 0)), 6000)
@loop('snow', 2.4)
def _(T): a = turn(ring_of('b:2890', [(.4, .7), (1.5, 1.9), (2.7, 3.1), (3.9, 4.3)], T, .13, 3, .7, 8, top=4200, low=150, quiet=True), T, 6, .75); return layer((nrms(a), 0), (bumps(T, [(lp(bag(i, .9, .1), 500), -8 - (i * 5) % 4, (i + .5) * T / 6 + .015 * (i % 3)) for i in range(6)]), 0))
