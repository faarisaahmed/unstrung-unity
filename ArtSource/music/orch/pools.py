"""What we have to play with: every recorded note of every instrument, measured once (true pitch, loudness, how it speaks, how long it lasts,
how much the player shook it) and kept in cache/pools/*.json. A pool is a list of Smp; players.py picks from it note by note."""
import glob, json, math, os, re
from collections import OrderedDict
import numpy as np, soundfile as sf, soxr
from scipy import signal
import instruments as I, sampler as S
HERE = os.path.dirname(os.path.abspath(__file__)); CACHE = os.path.join(HERE, '..', 'cache'); PC = os.path.join(CACHE, 'pools'); LIB = I.LIB
TS = os.path.join(CACHE, 'tinysol'); VX = os.path.join(CACHE, 'vcsl_extra'); KS = os.path.join(LIB, 'Karoryfer_BigcatCello', 'Samples')
SR = 48000; OS = 96000

def key_of(nm, off=0):
    m = re.search(r'(?:^|[_\- ])([A-Ga-g])(#|b|s)?(-?\d)(?=[_\-. ])', nm)
    return None if not m else 'C D EF G A B'.index(m[1].upper()) + (m[2] in ('#', 's')) - (m[2] == 'b') + 12 * (int(m[3]) + 1) + off

class Smp:
    __slots__ = ('path', 'key', 'dyn', 'tag', 'gain', 'on', 'body', 'end', 'env', 'vib', 'n', 'L')
    def at(s, db):   # first moment (s) the note stands within db of its body
        i = int(np.argmax(s.env >= db)); return i * .01 if s.env[i] >= db else s.body

def _kw(f): return 1 / (1 + (90 / np.maximum(f, 1)) ** 4) * (1 + 1.5 * (f > 1500) * np.clip((f - 1500) / 1500, 0, 1))   # roughly how the ear weighs it (power)

def measure(path, key, kind):
    x, sr = sf.read(path, always_2d=True); m = x.mean(1); h = int(sr * .01); n = len(m) // h
    if n < 6: return None
    p = (m[:n * h].reshape(-1, h) ** 2).mean(1); e = np.convolve(p, np.ones(3) / 3, 'same'); pk = np.percentile(e, 97) + 1e-16; on = int(np.argmax(e > pk * 10 ** -2.4))
    if kind == 'sus':
        lo = on + 5; hi = n - int(np.argmax(e[::-1] > pk * .05)); mid = np.median(e[lo + (hi - lo) // 5: lo + (hi - lo) * 4 // 5 + 1]); b = on + int(np.argmax(e[on:] > mid * .5)); good = np.nonzero(np.convolve(e, np.ones(9) / 9, 'same') > mid * .4)[0]; end = int(good[-1]) if len(good) else hi
        a0, a1 = b, max(b + 30, min(end, b + 300))
    else:
        b = on + int(np.argmax(e[on:on + 40])); end = n - int(np.argmax(e[::-1] > pk * 1e-6)); a0, a1 = on, on + 35; mid = e[a0:a1].mean()
    seg = m[a0 * h:a1 * h]; X = np.abs(np.fft.rfft(seg * np.hanning(len(seg)))) ** 2; f = np.fft.rfftfreq(len(seg), 1 / sr); L = 10 * math.log10((X * _kw(f)).sum() / len(seg) ** 2 * 2 / .375 + 1e-16)
    cents = vib = 0.
    if key is not None:
        f0 = 440 * 2 ** ((key - 69) / 12); s2 = m[b * h:max(b * h + int(.25 * sr), min(end, b + 350) * h)] if kind == 'sus' else m[(on + 3) * h:(on + 3) * h + int(.7 * sr)]
        cents, vib = tune(s2, sr, f0)
    env = 10 * np.log10(np.convolve(p, np.ones(5) / 5, 'same') / (mid + 1e-16) + 1e-9)
    return dict(on=max(0, on - 1) * .01, body=b * .01, end=end * .01, L=L, c=cents, v=vib, env=[round(float(q), 1) for q in env[:1600]], n=len(m) / sr)

def tune(x, sr, f0):
    """How far (cents) the note really is from f0, and how wide it is shaken."""
    n = len(x)
    if n < sr * .08: return 0., 0.
    X = np.abs(np.fft.rfft(x * np.hanning(n), max(n, sr))); fr = np.fft.rfftfreq(max(n, sr), 1 / sr); tot = []; best = (0, 1, f0)
    for h in range(1, 9):
        w = (fr > f0 * h * .965) & (fr < f0 * h * 1.036)
        if not w.any(): continue
        i = np.argmax(X[w]); a = X[w][i]; tot.append((a, 1200 * math.log2(fr[w][i] / (f0 * h)))); best = max(best, (a, h, fr[w][i]))
    A = np.array(tot); c = float(np.sum(A[:, 0] * A[:, 1]) / (A[:, 0].sum() + 1e-12)); _, h, fc = best; t = np.arange(n) / sr
    z = signal.sosfiltfilt(signal.butter(2, min(16, .03 * fc), fs=sr, output='sos'), x * np.exp(-2j * np.pi * fc * t))[::int(sr * .005)]; d = 1200 * np.log2(np.maximum(1, fc + np.diff(np.unwrap(np.angle(z))) / (2 * np.pi * .005)) / (f0 * h))
    if len(d) < 60: return (c if abs(c) < 60 else 0.), 0.
    d = d[12:-12]; md = float(np.median(d)); w = min(len(d) // 2 * 2 - 1, 81); r = d - signal.savgol_filter(d, w, 1); r = r[np.abs(r) < 90]
    return (md if abs(md - c) < 25 else c) if abs(c) < 60 else 0., float(np.std(r) * 1.414) if len(r) else 0.

DY = dict(pp=.2, mf=.55, ff=.92, p=.15, mp=.4, f=.9, ppp=.1, fff=1., v1=.25, v2=.6, v3=.9, vl1=.2, vl2=.5, vl3=.9, soft=.25, med=.55, loud=.9)
def ts(fam, inst):
    out = []
    for p in sorted(glob.glob(os.path.join(TS, fam, inst, 'ordinario', '*.wav'))):
        q = os.path.basename(p)[:-4].split('-')
        if 'R100' in q[-1]: continue
        out.append((p, key_of('-' + q[2] + '-'), DY[q[3]], q[4]))
    return out
def kar(sub): return [(p, key_of(os.path.basename(p), 12), DY[re.search(r'_(pp|p|mp|mf|f)', os.path.basename(p))[1]] if '_p' in p.split('/')[-1] or '_m' in p.split('/')[-1] or '_f' in p.split('/')[-1] else .5, os.path.basename(p)[:-4].split('_')[-1][-1]) for p in sorted(glob.glob(os.path.join(KS, sub, '*.wav')))]
def sfz(*names, layers=None, filt=None, lo=0, hi=127):
    out = []
    for nm in names:
        si = I.load_source(I.Source(nm, region_filter=filt)); L = sorted({(r.lovel, r.hivel) for r in si.regions})
        for r in si.regions:
            k = r.keycenter - (r.tune + r.tune_fix) / 100
            if lo <= k <= hi: out.append((os.path.normpath(r.sample), k, (r.lovel + r.hivel) / 254 if len(L) > 1 else .5, f'rr{r.seq_position}'))
    return list({o[0]: o for o in out}.values())
def files(pat, off, dyn=r'_(vl?\d|soft|med|loud|pp|p|mp|mf|ff|f)(?=[_.\d])', drop=None):
    out = []
    for p in sorted(glob.glob(os.path.join(VX, pat))):
        b = os.path.basename(p); k = key_of(b, off); d = re.search(dyn, b)
        if k is None or (drop and re.search(drop, b)): continue
        out.append((p, k, DY.get(d[1], .5) if d else .5, 'rr' + (re.search(r'(?:rr|RR|_)(\d+)\.', b) or [0, '1'])[1]))
    return out
Z = 'VCSL/Chordophones/Zithers/'; ID = 'VCSL/Idiophones/'; VS, BV, BVX = I.VS, I.BV, I.BVX; SSO = I.SSO
POOLS = {   # name: (kind, how to find the files)
    'vn': ('sus', lambda: ts('Strings', 'Violin')), 'va': ('sus', lambda: ts('Strings', 'Viola')), 'vc': ('sus', lambda: ts('Strings', 'Violoncello')), 'cb': ('sus', lambda: ts('Strings', 'Contrabass')),
    'fl': ('sus', lambda: ts('Winds', 'Flute')), 'ob': ('sus', lambda: ts('Winds', 'Oboe')), 'cl': ('sus', lambda: ts('Winds', 'Clarinet_Bb')), 'bn': ('sus', lambda: ts('Winds', 'Bassoon')),
    'hn': ('sus', lambda: ts('Brass', 'Horn')), 'tp': ('sus', lambda: ts('Brass', 'Trumpet_C')), 'tb': ('sus', lambda: ts('Brass', 'Trombone')), 'tu': ('sus', lambda: ts('Brass', 'Bass_Tuba')),
    'kc': ('sus', lambda: kar('sus')), 'kcs': ('short', lambda: kar('staccato')), 'kcp': ('short', lambda: kar('pizzcato')),
    'vsolo': ('sus', lambda: sfz(VS + 'SViolinVib.sfz')),
    'evn': ('sus', lambda: sfz(VS + 'ViolinEnsSusVib.sfz')), 'eva': ('sus', lambda: sfz(VS + 'ViolaEnsSusVib.sfz')), 'evc': ('sus', lambda: sfz(VS + 'CelloEnsSusVib.sfz')), 'ecb': ('sus', lambda: sfz(VS + 'ContrabassSusVB.sfz', VS + 'ContrabassSusNV.sfz')),
    'tvn': ('sus', lambda: sfz(VS + 'ViolinEnsTrem.sfz')), 'tva': ('sus', lambda: sfz(VS + 'ViolaEnsTrem.sfz')), 'tvc': ('sus', lambda: sfz(VS + 'CelloEnsTrem.sfz')), 'tcb': ('sus', lambda: sfz(VS + 'ContrabassTrem.sfz')),
    'svn': ('short', lambda: sfz(VS + 'ViolinEnsSpic.sfz')), 'sva': ('short', lambda: sfz(VS + 'ViolaEnsSpic.sfz')), 'svc': ('short', lambda: sfz(VS + 'CelloEnsSpic.sfz')), 'scb': ('short', lambda: sfz(VS + 'ContrabassSpic.sfz')), 'ssolo': ('short', lambda: sfz(VS + 'SViolinSpic.sfz')),
    'pvn': ('short', lambda: sfz(VS + 'ViolinEnsPizz.sfz')), 'pva': ('short', lambda: sfz(VS + 'ViolaEnsPizz.sfz')), 'pvc': ('short', lambda: sfz(VS + 'CelloEnsPizz.sfz')), 'pcb': ('short', lambda: sfz(VS + 'ContrabassPizz.sfz')), 'psolo': ('short', lambda: sfz(VS + 'SViolinPizz.sfz')),
    'tbs': ('short', lambda: sfz(VS + 'TromboneStac.sfz')), 'tus': ('short', lambda: sfz(VS + 'TubaStac.sfz')), 'hns': ('short', lambda: sfz(VS + 'FHornStac.sfz')), 'tps': ('short', lambda: sfz(VS + 'TrumpetStac.sfz')),
    'hnm': ('sus', lambda: sfz(VS + 'FHornMute.sfz')), 'flv': ('sus', lambda: sfz(VS + 'FluteSusVib.sfz')),
    'rec': ('sus', lambda: sfz(BV + 'TenorRecorderSustain.sfz')), 'recb': ('sus', lambda: sfz(BV + 'BassRecorderSustain.sfz')), 'reca': ('sus', lambda: sfz(BV + 'AltoRecorderSustain.sfz')),
    'psalb': ('sus', lambda: sfz(BV + 'PsalteryLongBow.sfz')), 'psal': ('short', lambda: sfz(BV + 'PsalteryPluck.sfz')), 'glass': ('sus', lambda: sfz(BV + 'WineGlassesSlow.sfz')),
    'harp': ('ring', lambda: sfz(I.EW + 'Harp_Normal.sfz')), 'charp': ('ring', lambda: sfz(BV + 'ConcertHarp.sfz')),
    'chime': ('ring', lambda: sfz(BV + 'HandChimes.sfz')), 'glock': ('ring', lambda: sfz(BV + 'Glockenspiel.sfz')), 'tub': ('ring', lambda: sfz(BV + 'TubularBells.sfz')), 'cel': ('ring', lambda: sfz(SSO + 'Percussion/Celeste.sfz')),
    'piano': ('ring', lambda: files(Z + 'Upright Piano, Knight/Sustains/*.wav', 12)), 'piano2': ('ring', lambda: files('VSCO-2-CE/Keys/Upright Nr1/*.wav', 0)),
    'kal': ('ring', lambda: files(ID + 'Plucked Idiophones/Kalimba, Kenya/*.wav', 12) + files(ID + 'Plucked Idiophones/Kalimba, Tanzania/*.wav', 12)),
    'mar': ('ring', lambda: files(ID + 'Struck Idiophones/Marimba/*.wav', 12)), 'vib': ('ring', lambda: files(ID + 'Struck Idiophones/Vibraphone/Soft Mallets/*.wav', 12)), 'vibb': ('sus', lambda: files(ID + 'Struck Idiophones/Vibraphone/Bowed/*.wav', 12)),
    'org': ('sus', lambda: files('VCSL/Aerophones/Edge-blown Aerophones/Pipe Organ/Quiet/*.wav', 12)), 'orgp': ('sus', lambda: files('VCSL/Aerophones/Edge-blown Aerophones/Pipe Organ/Quiet Pedal/*.wav', 12)), 'orgl': ('sus', lambda: files('VCSL/Aerophones/Edge-blown Aerophones/Pipe Organ/Loud/*.wav', 12)),
    'dan': ('ring', lambda: files(Z + 'Dan Tranh/Normal/*.wav', 12)), 'danv': ('ring', lambda: files(Z + 'Dan Tranh/Vibrato/*.wav', 12)),
    'chf': ('sus', lambda: [(p, key_of('-' + os.path.basename(p).split('-')[-1]), .5, 'a') for p in sorted(glob.glob(os.path.join(LIB, SSO, 'Samples', 'Chorus', 'chorus-female-*')))]),
    'chm': ('sus', lambda: [(p, key_of('-' + os.path.basename(p).split('-')[-1]), .5, 'a') for p in sorted(glob.glob(os.path.join(LIB, SSO, 'Samples', 'Chorus', 'chorus-male-*')))]),
}
for _n, _w in dict(solof='female5', solof2='female8', solof3='female2', solom='male6', solom2='male3').items():     # singers who sing alone (voices.py); a new vowel now and then, like words
    POOLS[_n] = ('sus', lambda w=_w: [(p, float(q[1]), DY[q[2]] + .15 * (q[2] in ('p', 'pp')), q[0]) for p in sorted(glob.glob(os.path.join(CACHE, 'voices', w, '*.wav'))) for q in [os.path.basename(p).split('_')]])
def pc(*pats):   # drums: files relative to the libraries, each with the shelf (key) it stands on
    out = []
    for key, pat in pats:
        F = sorted(glob.glob(os.path.join(LIB, pat)))
        for p in F:
            b = os.path.basename(p); d = re.search(r'_(vl?\d|ppp|pp|p|mp|mf|fff|ff|f)(?=[_.\d])', b); v = d[1] if d else None
            if v and v[0] == 'v': m = max(int(re.search(r'_vl?(\d)', os.path.basename(q))[1]) for q in F if re.search(r'_vl?(\d)', os.path.basename(q))); dy = (int(v[-1]) - .5) / m
            else: dy = DY.get(v, .5)
            out.append((p, key, dy, 'rr'))
    return out
D1 = 'VSCO2CE/Percussion/'; D3 = 'VSCO2CE/VSCO 1 Percussion/'; D2 = 'VCSL/Membranophones/Struck Membranophones/'
POOLS.update({
    'bd': ('drum', lambda: pc((36, D1 + 'BDrumNewhit_v*'), (38, D2 + 'Bass Drum 2/bassdrum_hit_*'))),
    'fd': ('drum', lambda: pc((36, D2 + 'Frame Drum/HDrumL_Hit_*'), (37, D2 + 'Frame Drum/HDrumL_HitMuted_*'), (38, D2 + 'Frame Drum/HDrumL_Hand_*'), (40, D2 + 'Frame Drum/HDrumS_Hit_*'), (41, D2 + 'Frame Drum/HDrumS_HitMuted_*'), (42, D2 + 'Frame Drum/HDrumS_Hand_*'))),
    'snare': ('drum', lambda: pc((38, D2 + 'Snare Drum, Rope Tension/Low/RopeSnare_low_sn_Main*'), (37, D2 + 'Snare Drum, Rope Tension/Low/RopeSnare_low_ns_Main*'))),
    'timp': ('ring', lambda: sfz(VS + 'Timpani.sfz')),
    'cymc': ('drum', lambda: pc((36, 'VCSL/Idiophones/Struck Idiophones/Suspended Cymbal 1/susCymb1_cresc_2s.wav'), (37, 'VCSL/Idiophones/Struck Idiophones/Suspended Cymbal 1/susCymb1_cresc_4s.wav'))),
    'cymb': ('drum', lambda: pc((36, 'VCSL/Idiophones/Struck Idiophones/Suspended Cymbal 1/susCymb1_bow_*'))),
    'cym': ('drum', lambda: pc((36, 'VCSL/Idiophones/Struck Idiophones/Suspended Cymbal 1/susCymb1_hit_[fmp]*'))),
    'gong': ('drum', lambda: pc((36, D1 + 'gongHit_*'))),
    'stuk': ('drum', lambda: [(p, 36 + i % 4, .5, 'rr') for i, p in enumerate(sorted(glob.glob(os.path.join(KS, 'noises', 'stuk*'))))]),
    'conga': ('drum', lambda: pc((36, D1 + 'Conga-HitN_v*'), (38, D1 + 'Conga-Tap1_v*'))),
    # for the late bosses' themes: smiths' iron, coins, bones and scratches
    'anv': ('drum', lambda: pc((36, D1 + 'Anvil_Hit1_v*'))), 'brk': ('drum', lambda: pc((36, D1 + 'BrakeDrum1_Hammer_v*'))), 'tri': ('drum', lambda: pc((36, D1 + 'Triangle3-Hit_v*'), (37, D1 + 'Triangle6-Hit_v*'), (38, D1 + 'Triangle6-HitM_v*'))),
    'crash': ('drum', lambda: pc((36, D1 + 'cymbal-crash1_*'))), 'belt': ('drum', lambda: pc((36, D1 + 'BellTree_Stroke*'))), 'clav': ('drum', lambda: pc((36, D1 + 'Claves1_Hit_v*'))), 'cow': ('drum', lambda: pc((36, D1 + 'Cowbell1_Hit_v*'))), 'rub': ('drum', lambda: pc((36, D1 + 'bassdrum_rub*'))),
    'guiro': ('drum', lambda: pc((36, D1 + 'Guiro-Hit_v*'), (38, D1 + 'Guiro-Fast_v*'))), 'ratch': ('drum', lambda: pc((36, 'VCSL/Idiophones/Struck Idiophones/Ratchet/Ratchet*_Crank_*'))), 'tamb': ('drum', lambda: pc((36, D1 + 'Tamb1-Hit_v*'), (38, D1 + 'Tamb1-Shake_v*'))), 'slap': ('drum', lambda: pc((36, D3 + 'varWood/slapstick[123].wav'))),
    'sleigh': ('drum', lambda: pc((36, D1 + 'Sleighbells_Hit_v*'))), 'slit': ('drum', lambda: pc((36, D3 + 'varWood/log_drum/slitdrum0_*'), (38, D3 + 'varWood/log_drum/slitdrum1_*'), (40, D3 + 'varWood/log_drum/slitdrum2_*'), (42, D3 + 'varWood/log_drum/slitdrum3_*'))), 'msn': ('drum', lambda: pc((36, D1 + 'Snare2-HitSN_v*'))), 'ten': ('drum', lambda: pc((36, D3 + 'drums/tenor/tenor_lower/*'), (40, D3 + 'drums/tenor/tenor_higher/*'))), 'fing': ('drum', lambda: pc((36, D3 + 'varMetal/various/Fing_Cymb.wav'))),
    'bns': ('short', lambda: sfz(VS + 'BassoonStac.sfz')), 'cls': ('short', lambda: sfz(VS + 'ClarinetStac.sfz')), 'obs': ('short', lambda: sfz(VS + 'OboeStac.sfz')), 'fls': ('short', lambda: sfz(VS + 'FluteStac.sfz')), 'xyl': ('ring', lambda: sfz(VS + 'Xylophone.sfz')), 'tpm': ('sus', lambda: sfz(VS + 'TrumpetStraightMuteSus.sfz')),
    'log': ('drum', lambda: pc((36, D1 + 'LogDrumHi_MedM_v*'), (34, D1 + 'LogDrumLo_*'))),
})
_P = {}
def pool(name):
    if name in _P: return _P[name]
    kind, find = POOLS[name]; F = find(); os.makedirs(PC, exist_ok=True); cp = os.path.join(PC, name + '.json'); db = json.load(open(cp)) if os.path.exists(cp) else {}; dirty = False; out = []
    for path, key, dyn, tag in F:
        k = f'{path}|{round(key)}'
        if k not in db: db[k] = measure(path, None if kind == 'drum' else key, kind); dirty = True
        a = db[k]
        if a is None: continue
        if kind == 'sus' and (a['end'] - a['body'] < 1.2 or a['v'] > 60 and name[0] in 'vkcfoh' and name not in ('chf', 'chm')): continue
        s = Smp(); s.path, s.dyn, s.tag, s.on, s.body, s.end, s.vib, s.n, s.L = path, dyn, tag, a['on'], a['body'], a['end'], a['v'], a['n'], a['L']; s.env = np.array(a['env'], np.float32); s.key = key + a['c'] / 100 * (.7 if name in ('chf', 'chm') else 1); s.gain = 0; out.append(s)
    if dirty: json.dump(db, open(cp + f'.{os.getpid()}', 'w')); os.replace(cp + f'.{os.getpid()}', cp)
    if not out: raise SystemExit(f'pool {name}: nothing found')
    for d in {s.dyn for s in out}:    # every layer level with itself (a third of the natural slope from low to high kept), so that loud and soft are the performer's business
        G = [s for s in out if s.dyn == d]; K = np.array([s.key for s in G]); V = np.array([s.L for s in G]); fit = np.polyval(np.polyfit(K, V, 1), K) if len(set(np.round(K))) > 3 else np.full(len(K), V.mean())
        for s, f in zip(G, fit): s.gain = float(np.clip(-20 - s.L + np.clip(.33 * (f - fit.mean()), -4, 4), -30, 60))
    _P[name] = out; S.save_analysis(); return out

_audio = OrderedDict(); _bytes = 0
def audio(path):
    """The recording at 96 kHz (so that bending it stays clean), mono or stereo as it was."""
    global _bytes
    if path in _audio: _audio.move_to_end(path); return _audio[path]
    x, sr = sf.read(path, dtype='float32', always_2d=True); x = x[:, :2]
    if x.shape[1] == 2 and np.abs(x[:, 0] - x[:, 1]).max() < 1e-6: x = x[:, :1]
    y = soxr.resample(x, sr, OS, quality='HQ').astype(np.float32) if sr != OS else x; y = np.concatenate([y, np.zeros((8, y.shape[1]), np.float32)]); _audio[path] = y; _bytes += y.nbytes
    while _bytes > 1.1e9 and len(_audio) > 1: _, o = _audio.popitem(last=False); _bytes -= o.nbytes
    return y
if __name__ == '__main__':
    import sys
    for nm in sys.argv[1:] or POOLS:
        try: P = pool(nm)
        except BaseException as e: print(nm.ljust(7), 'FAILED', repr(e)[:200], flush=True); continue
        k = [s.key for s in P]; r = [abs(s.key - round(s.key)) * 100 for s in P]
        print(nm.ljust(7), len(P), f'keys {min(k):.0f}-{max(k):.0f} distinct {len(set(np.round(k)))} dyn {sorted({s.dyn for s in P})} off-tune med {np.median(r):.0f} max {max(r):.0f}c vib {np.median([s.vib for s in P]):.0f} body {np.median([s.body - s.on for s in P]):.2f} len {np.median([s.end for s in P]):.1f} L {np.median([s.L for s in P]):.0f}', flush=True)
