"""Who sits where, how far away, and in what room. desk(name) makes the people; Mix puts them on the stage and in the hall."""
import math
import numpy as np
import dsp, mixer as X
from players import Player, Section, Hall, db, rng
SR = 48000
# name: maker(id), balance -1..1, depth (m), width, room against the instrument itself (dB), high-pass, shelf of air (dB above 5 kHz)
def one(pool, **k): return lambda id, nm: Player(nm, pool, id, **k)
def sec(pool, n, ens, ensdb, **k): return lambda id, nm: Section(id, nm, pool, n, ens, ensdb, **k)
DESK = {
    # soloists, near
    'vc': (one('vc', vib=15, rate=5.4, lag=.013), -.10, 3.2, .5, -4, 45, -1), 'va': (one('va', vib=14, rate=5.5, lag=.013), .14, 3.4, .5, -4, 110, -1), 'vn': (one('vn', vib=13, rate=5.7, lag=.013), -.22, 3.8, .5, -3, 170, -3),
    'fl': (one('fl', rangedb=22, vib=10, vibam=1.3, rate=5.1, lag=.01), -.08, 4.5, .4, -3, 200, 0), 'ob': (one('ob', rangedb=20, vib=9, vibam=.9, rate=5.3, lag=.01), .10, 4.5, .4, -3, 180, -1), 'cl': (one('cl', rangedb=24, vib=0, lag=.012), -.12, 4.5, .4, -3, 110, 0),
    'bn': (one('bn', rangedb=20, vib=5, vibam=.6, lag=.012), .16, 5, .4, -3, 50, 0), 'rec': (one('rec', rangedb=14, vib=9, vibam=1.4, rate=4.9, lag=.01), .10, 3.6, .4, -4, 200, -2), 'recb': (one('recb', rangedb=14, vib=7, vibam=1.2, rate=4.8, lag=.01), .10, 3.6, .4, -4, 120, -1),
    'hn': (sec('hn', 2, None, 0, rangedb=24, lag=.014, cents=3), -.32, 9, .6, 1, 60, 0), 'hns': (sec('hn', 4, None, 0, rangedb=24, lag=.016, cents=4), -.30, 9, .8, 0, 60, 0), 'hn1': (one('hn', rangedb=24, lag=.012), -.3, 8, .5, 1, 60, 0),
    'tp': (sec('tp', 2, None, 0, rangedb=24, lag=.012, cents=3), .22, 10, .5, -1, 120, -2), 'tb': (sec('tb', 3, None, 0, rangedb=24, lag=.014, cents=4), .42, 10, .6, -1, 45, -1), 'tu': (one('tu', rangedb=22, lag=.012), .40, 10, .4, -1, 28, 0),
    'psalb': (one('psalb', rangedb=16, vib=0, lag=.012), .28, 5, .6, 0, 180, -3),
    # sections: real single players over a quiet real section
    'v1': (sec('vn', 4, 'evn', -5, lag=.024, vib=11, wide=.3), -.42, 6, .9, 0, 170, -4), 'v2': (sec('vn', 3, 'evn', -7, lag=.028, vib=10, wide=.3), .36, 6.5, .9, 0, 170, -4), 'vas': (sec('va', 3, 'eva', -5, lag=.028, vib=11, wide=.28), .22, 6.5, .9, 0, 110, -3), 'vcs': (sec('vc', 3, 'evc', -4, lag=.026, vib=11, wide=.28), -.18, 6.5, .9, -1, 45, -2), 'cbs': (sec('cb', 2, 'ecb', -4, lag=.02, wide=.2), .06, 7, .6, -3, 28, 0),
    'tv': (one('tvn', lag=.03, rangedb=22), -.35, 7, .9, 1, 170, -5), 'tva': (one('tva', lag=.03, rangedb=22), .25, 7, .9, 1, 110, -4), 'tvc': (one('tvc', lag=.03, rangedb=22), -.15, 7, .9, 0, 45, -3),
    # choir
    'chf': (sec('chf', 2, None, 0, rangedb=20, lag=.06, cents=5, wide=.5), 0, 10, .9, 2, 150, -3), 'chm': (sec('chm', 2, None, 0, rangedb=20, lag=.06, cents=5, wide=.5), 0, 10, .9, 2, 90, -3),
    'solof': (one('solof', rangedb=15, vib=17, vibam=.5, rate=5.5, lag=.02, spread=2.2), .02, 3.6, .3, -1, 150, -1), 'solof2': (one('solof2', rangedb=15, vib=15, vibam=.5, rate=5.7, lag=.02, spread=2.2), -.2, 3.8, .3, -1, 150, -1), 'solof3': (one('solof3', rangedb=15, vib=12, vibam=.5, rate=5.3, lag=.02, spread=2.4), .25, 4, .3, 0, 150, -1),
    'solom': (one('solom', rangedb=16, vib=16, vibam=.5, rate=5.2, lag=.02, spread=2.2), 0, 3.8, .3, -1, 80, -1), 'solom2': (one('solom2', rangedb=16, vib=12, vibam=.5, rate=5., lag=.02, spread=2.2), .2, 4.2, .3, 0, 80, -1),
    'glass': (one('glass', rangedb=16, lag=.03), -.3, 7, .7, 2, 250, -4), 'vibb': (one('vibb', rangedb=16, lag=.03), .2, 6, .7, 0, 180, -4),
    'org': (one('org', rangedb=14, lag=.008), 0, 14, .9, 3, 60, -2), 'orgp': (one('orgp', rangedb=14, lag=.008), 0, 14, .7, 1, 30, 0),
    # plucked and struck
    'harp': (one('harp', rangedb=24, calm=-20), -.30, 4, .8, -4, 45, -1), 'charp': (one('charp', rangedb=24, calm=-20), -.34, 5, .8, -2, 40, 0), 'piano': (one('piano', rangedb=26, air=-4), .06, 4, .9, -5, 32, -3), 'kal': (one('kal', rangedb=20, spread=2.2, air=-4, calm=-26), .22, 4.5, .7, -3, 120, -8),
    'mar': (one('mar', rangedb=24, spread=2.6), .28, 5, .8, -3, 60, 0), 'vib': (one('vib', rangedb=22, spread=2.6), .2, 5, .7, -2, 120, 0), 'dan': (one('dan', rangedb=22, calm=-18), .24, 3.8, .6, -5, 90, -2), 'danv': (one('danv', rangedb=20), .24, 3.8, .6, -5, 90, -2), 'psal': (one('psal', rangedb=20), .3, 5, .6, -2, 180, -2),
    'chime': (one('chime', rangedb=20, calm=-24), -.18, 6, .7, 0, 180, -2), 'glock': (one('glock', rangedb=24, air=-3), .26, 8, .5, 1, 400, -6), 'cel': (one('cel', rangedb=22, spread=2.4), .22, 5, .7, -1, 150, -2), 'tub': (one('tub', rangedb=22), .3, 12, .6, 2, 90, -2),
    # short strings
    'kcs1': (one('kcs', rangedb=26, cents=-3, pan=-.45, colour=2.5, lag=-.004), -.15, 5, .9, -4, 45, 0), 'kcs2': (one('kcs', rangedb=26, cents=4, pan=0, colour=2.5, lag=.004), -.15, 5.5, .9, -4, 45, 0), 'kcs3': (one('kcs', rangedb=26, cents=0, pan=.4, colour=2.5, lag=.009), -.15, 6, .9, -3, 45, 0),
    'svc': (one('svc', rangedb=26, spread=2.6), -.18, 6.5, .9, -2, 45, 0), 'sva': (one('sva', rangedb=26, spread=2.6), .25, 6.5, .9, -2, 110, 0), 'svn': (one('svn', rangedb=26, spread=2.6), -.4, 6.5, .9, -2, 170, -2), 'ssolo': (one('ssolo', rangedb=26, spread=2.2, lag=.006), -.3, 5, .6, -3, 170, -3), 'scb': (one('scb', rangedb=26, spread=2.6), .08, 7, .6, -4, 28, 0),
    'pvc': (one('pvc', rangedb=24, spread=2.6), -.2, 5.5, .9, -3, 45, 0), 'pva': (one('pva', rangedb=24, spread=2.6), .24, 5.5, .9, -3, 110, 0), 'pvn': (one('pvn', rangedb=24, spread=2.6), -.36, 5.5, .9, -2, 170, 0), 'pcb': (one('pcb', rangedb=24, spread=2.6), .06, 6, .6, -5, 28, 0), 'kcp': (one('kcp', rangedb=22, spread=2.4), -.12, 3.6, .6, -5, 45, 0),
    'tbs': (one('tbs', rangedb=26, spread=3), .42, 10, .6, 0, 45, 0), 'tus': (one('tus', rangedb=26, spread=3), .4, 10, .5, 0, 28, 0), 'hnst': (one('hns', rangedb=26, spread=2.6), -.3, 10, .6, 1, 60, 0), 'tps': (one('tps', rangedb=26, spread=2.6), .22, 10, .6, 0, 120, -1),
    # drums
    'bd': (one('bd', rangedb=30, spread=.4), .04, 9, .7, -2, 26, 0), 'fd': (one('fd', rangedb=28, spread=.4), .22, 6, .7, -3, 40, 0), 'snare': (one('snare', rangedb=30, spread=.4), .3, 10, .6, 0, 90, -1), 'timp': (one('timp', rangedb=28, spread=4), .02, 11, .7, 1, 32, 0),
    'cymc': (one('cymc', rangedb=24, spread=.4), .3, 11, .7, 0, 250, -2), 'cymb': (one('cymb', rangedb=20, spread=.4), -.3, 11, .7, 1, 250, -3), 'cym': (one('cym', rangedb=26, spread=.4), .3, 11, .7, 0, 200, -2), 'gong': (one('gong', rangedb=24, spread=.4), -.1, 12, .7, 1, 30, -2), 'stuk': (one('stuk', rangedb=22, spread=.4, calm=-20), .2, 4, .6, -4, 60, 0), 'conga': (one('conga', rangedb=26, spread=.4), -.25, 6, .6, -3, 60, 0), 'log': (one('log', rangedb=26, spread=.4), .3, 6, .6, -3, 80, 0),
    # the late bosses' extras
    'anv': (one('anv', rangedb=22, spread=.4), .35, 9, .5, 0, 300, -3), 'brk': (one('brk', rangedb=22, spread=.4), -.35, 9, .5, 0, 200, -3), 'tri': (one('tri', rangedb=20, spread=.4), .4, 7, .5, 0, 500, -3), 'crash': (one('crash', rangedb=26, spread=.4), .1, 11, .8, 0, 200, -3), 'belt': (one('belt', rangedb=18, spread=.4), -.35, 7, .7, 0, 400, -3), 'clav': (one('clav', rangedb=22, spread=.4), .45, 5, .5, -2, 200, -2), 'cow': (one('cow', rangedb=22, spread=.4), -.4, 7, .5, -1, 200, -3), 'rub': (one('rub', rangedb=22, spread=.4), 0, 8, .7, 0, 30, 0),
    'guiro': (one('guiro', rangedb=20, spread=.4), .3, 5, .5, -2, 200, -2), 'ratch': (one('ratch', rangedb=20, spread=.4), -.2, 6, .5, -1, 150, -3), 'tamb': (one('tamb', rangedb=22, spread=.4), .35, 7, .5, -1, 300, -4), 'slap': (one('slap', rangedb=22, spread=.4), 0, 9, .6, 1, 120, -2), 'sleigh': (one('sleigh', rangedb=20, spread=.4), -.45, 7, .5, -1, 400, -4), 'slit': (one('slit', rangedb=24, spread=.4), -.35, 6, .6, -2, 60, 0), 'msn': (one('msn', rangedb=28, spread=.4), .3, 8, .5, -1, 120, -2), 'ten': (one('ten', rangedb=26, spread=.4), -.25, 8, .6, -1, 50, 0), 'fing': (one('fing', rangedb=18, spread=.4), .45, 6, .5, 0, 500, -3),
    'bns': (one('bns', rangedb=22, spread=2.6), .16, 5, .4, -3, 50, 0), 'cls': (one('cls', rangedb=22, spread=2.6), -.14, 4.8, .4, -3, 110, 0), 'obs': (one('obs', rangedb=22, spread=2.6), .12, 4.8, .4, -3, 180, -1), 'fls': (one('fls', rangedb=22, spread=2.6), -.1, 4.8, .4, -3, 200, 0), 'xyl': (one('xyl', rangedb=22, spread=4, calm=-16), .3, 6, .6, -1, 200, -4), 'tpm': (one('tpm', rangedb=18, vib=4, lag=.01, spread=2.6), .3, 5.5, .4, -2, 180, -3),
    'vibl': (one('vib', rangedb=22, spread=2.6), -.55, 5, .6, -2, 120, 0), 'celr': (one('cel', rangedb=22, spread=2.4), .55, 5, .6, -1, 150, -2),     # a mirror needs two sides
}
SPACE = {'title': [('hall', -4, 14), ('church', -13, 8)], 'hall': [('hall', -6, 12)], 'act2': [('hall', -6, 12), ('smallhall', -11, 6)], 'act3': [('hall', -3.5, 20), ('chapel', -7, 14), ('cathedral', -17, 34)]}

def on_stage(x, bal, depth, width, hp, air):
    st = dict(bal=bal, depth=depth, width=width); dry, _ = X.place(x, st, hp); g = 10 ** (0 / 20) / min(1.6, X.R_REF / max(depth, 1)); dry = dry * g   # loudness is set later; depth is only colour and time here
    return dsp.eq_chain(dry, [('hshelf', 5000, air)]) if air else dry
def room(send, space, n):
    out = np.zeros((n, 2), np.float32)
    for ir, lv, pre in SPACE[space]:
        w = X.reverb_return(send * db(lv), X.load_ir(ir), pre); k = min(n, len(w)); out[:k] += w[:k]
    return out
