"""People playing. A Player holds one instrument and plays one line: it chooses its recordings (never the one it just used, nor the one its neighbour
is using), slurs by letting two recordings follow the same finger from pitch to pitch, turns the bow when the bow runs out, starts vibrato
after the note has settled, speaks fast on short notes and slowly on soft long ones, and shapes loudness with the layer it picked, its gain and its brightness."""
import hashlib, math
import numpy as np
from scipy import signal
import pools as P
SR = 48000; H = 240; HS = H / SR
def rng(*a): return np.random.default_rng(int.from_bytes(hashlib.sha256('|'.join(map(str, a)).encode()).digest()[:8], 'little'))
def smooth(u): u = np.clip(u, 0, 1); return u * u * (3 - 2 * u)
def db(x): return 10 ** (x / 20)

def bend(y, pos):
    """y at 96 kHz read at the (fractional) places pos."""
    pos = pos[pos < len(y) - 4]; i = pos.astype(np.int64); f = (pos - i)[:, None].astype(np.float32); y0, y1, y2, y3 = y[np.maximum(i - 1, 0)], y[i], y[i + 1], y[i + 2]
    return ((((y3 - y0) * .5 + 1.5 * (y1 - y2)) * f + (y0 - 2.5 * y1 + 2 * y2 - .5 * y3)) * f + .5 * (y2 - y0)) * f + y1

class Take:
    """One recording being used for one note (or one bow of it)."""
    __slots__ = ('s', 't0', 'off', 'n', 'cents', 'gain', 'tilt')

def play(s, key, off, cents, gain, tilt):
    """Render: sample s sounding at `key` (float) from `off` seconds into it. cents, gain (linear), tilt (dB above 2 kHz) are curves every 5 ms."""
    m = len(gain); n = (m - 1) * H; t = np.arange(n) / H; k = np.arange(m); y = P.audio(s.path); c = np.interp(t, k, cents)
    pos = off * P.OS + np.concatenate([[0.], np.cumsum(2 * 2 ** ((key - s.key) / 12 + c / 1200))[:-1]]); z = bend(y, pos); g = np.interp(t[:len(z)], k, gain).astype(np.float32)[:, None] * db(s.gain)
    if np.abs(tilt).max() > .4:
        a = 1 - math.exp(-2 * math.pi * 1800 / SR); lo = signal.lfilter([a], [1, a - 1], z, axis=0).astype(np.float32); z = lo + (z - lo) * db(np.interp(t[:len(z)], k, tilt)).astype(np.float32)[:, None]
    return z * g

class Hall:
    """Two sheets of tape: the introduction and the body, each with room before it (PRE) and after it for things that ring on."""
    PRE = int(.8 * SR)
    def __init__(s, lens, tail=14.): s.t = {k: np.zeros((int(v) + Hall.PRE + int(tail * SR), 2), np.float32) for k, v in lens.items()}
    def add(s, seg, t, y, pan=None):
        if y.shape[1] == 1:
            if pan is None: y = np.repeat(y, 2, 1)
            else: y = y * np.array([[math.cos((pan + 1) * math.pi / 4), math.sin((pan + 1) * math.pi / 4)]], np.float32) * 1.414
        b = s.t[seg]; i = Hall.PRE + int(round(t * SR)); j = 0
        if i < 0: j = -i; i = 0
        n = min(len(y) - j, len(b) - i)
        if n > 0: b[i:i + n] += y[j:j + n]

CLICK = signal.butter(2, 3500, 'hp', fs=SR, output='sos')
RANGE = {}   # how many dB lie between nothing and everything
class Player:
    def __init__(s, name, pool, id, rangedb=26, vib=0, rate=5.4, cents=0., lag=0., pan=None, colour=0., own=None, glide=1., air=0., spread=1.6, vibam=.5, calm=None):
        s.name, s.pool, s.r, s.R, s.vib, s.rate, s.cents, s.lag, s.pan, s.glide, s.spread, s.vibam = name, P.pool(pool), rng(id, name), rangedb, vib, rate, cents, lag, pan, glide, spread, vibam; s.id = id; s.air = air; s.layer = None; s.calm = calm
        s.used = []; s.desk = own if own is not None else []   # desk: what the neighbours have in their hands
        q = rng(id, name, 'body'); s.body = [signal.butter(1, 1)] if False else None
        if colour:   # another instrument out of the same recordings: its own two or three resonances
            sos = []
            for f0, wd in ((q.uniform(280, 700), 1.1), (q.uniform(900, 1700), 1.3), (q.uniform(2200, 4200), 1.)): sos.append(peak(f0, q.normal(0, colour), wd))
            s.body = np.array(sos)
    def pick(s, key, d, tag=None, need=0., minlen=0., r=None):
        r = r or s.r; best = None
        for w in (s.spread, 3.2, 5.5, 14):
            C = [q for q in s.pool if abs(q.key - key) <= w]
            if C: break
        for q in C:
            a = abs(q.key - key); c = .35 * a ** 1.3 + 7 * max(0, abs(q.dyn - d) - .06) ** 1.2 + r.random() * .9
            if tag and q.tag != tag: c += .5
            if s.layer is not None and abs(q.dyn - s.layer) > .15: c += .9      # nobody changes their tone from one note to the next without a reason
            if q.path in s.used[-7:]: c += 1.2 + .45 * (7 - s.used[::-1].index(q.path))
            if any(q.path == x for x in s.desk[-14:]): c += 2.4
            if need: c += max(0, need - (q.end - q.body)) * .5
            if q.key < key - 2.5: c += .3
            if best is None or c < best[0]: best = (c, q)
        q = best[1]; s.used.append(q.path); s.desk.append(q.path); s.layer = q.dyn; return q

    # ------------------------------------------------------------------------------------------------ bowed, blown and sung lines
    def line(s, hall, seg, notes, dyn, soft=1., bowlen=None, legato=1.):
        """notes: dicts t, e (seconds), p, join in new|slur|bow (how it hangs on to the one before), last (end of a phrase), acc. dyn(t) -> 0..1"""
        if not notes: return
        N = []; key = (seg, round(notes[0]['t'], 3)); r = rng(s.id, s.name, *key); drift = Drift(r, s.lag)
        for i, n in enumerate(notes):   # one bow does not last for ever
            t, e = n['t'], n['e']; first = True; U = (bowlen or 5.2) * r.uniform(.72, 1.05); k = max(1, math.ceil((e - t) / U - .12)); cuts = [t + (e - t) * (j + r.uniform(-.13, .13) * (0 < j < k)) / k for j in range(k + 1)]
            for j in range(k):
                q = dict(n, t=cuts[j], e=cuts[j + 1], whole=(t, e), j=j, k=k)
                if j: q['join'] = 'turn'; q['acc'] = 0
                N.append(q)
        T = [q['t'] + (drift(q['t']) if q['join'] != 'turn' else 0) for q in N]; tag = None
        for i, q in enumerate(N):
            nx = N[i + 1] if i + 1 < len(N) else None; jn = nx['join'] if nx else 'new'; t0 = T[i]; t1 = T[i + 1] if nx and jn != 'new' else q['e'] + drift(q['e'])
            if nx: t1 = min(t1, T[i + 1])
            D = max(.05, t1 - t0); d0 = float(dyn(t0 + min(.25, D / 2))); d0 = min(1, max(.03, d0 + q.get('acc', 0))); key = q['p']; iv = abs(N[i - 1]['p'] - key) if i else 0
            smp = s.pick(key, d0, tag if q['join'] in ('slur',) else None, need=D, r=r); tag = smp.tag; ratio = 2 ** ((key - smp.key) / 12)
            # how it begins
            if q['join'] == 'slur': x = tr = s.glide * (.052 + .0065 * min(iv, 12)) * r.uniform(.85, 1.3) * (1.5 if iv in (3, 4, 5, 7) and D > .55 and r.random() < .3 * s.glide else 1); x = min(x, .45 * D, .45 * (T[i] - T[i - 1])); tr = x; pre = x / 2; off = smp.at(-3) + r.uniform(.04, .2); att = x
            elif q['join'] == 'turn': x = r.uniform(.12, .22) * soft ** .5; x = min(x, .4 * D); pre = x / 2; off = smp.at(-4) + r.uniform(0, .06); att = x; tr = 0
            else:
                want = np.clip(.10 + .30 * D * (1.15 - d0) * soft, .03, .55 if soft > 1 else .34) * (.55 if q['join'] == 'bow' else 1); body = smp.at(-3.5); on = smp.on; off = max(on, body - want * ratio); att = .012 if off <= on + .02 else min(want * .7, .16); say = max(0., (smp.at(-11) - off) / ratio); pre = min(.12, say * .75 + (att * .35 if off > on + .02 else 0)); tr = 0; x = 0
            # how it ends
            if jn == 'slur': nxiv = nx['p'] - key; D2 = nx['e'] - nx['t']; tail = .06; end = 'x'
            elif jn == 'turn': tail = .14; end = 'x'
            elif jn == 'bow': tail = r.uniform(.05, .09); end = 'lift'
            else: tail = float(np.clip(.09 + .16 * min(D, 1.6), .08, .34)) * (1.35 if q.get('last') else 1) * soft ** .5; end = 'ring'
            q['x'] = x; m = int(math.ceil((pre + D + tail + .1) / HS)) + 2; tt = np.arange(m) * HS - pre; at = t0 + tt
            room = (smp.end + .12 - off) / ratio - .02
            if room < pre + D + tail * .5:      # the recording is shorter than the note: start deeper is no help, so let it go gracefully (turns above keep this rare)
                off = max(smp.at(-6), off - max(0, (pre + D + tail * .5 - room) * ratio)); room = (smp.end + .2 - off) / ratio
            # loudness: the performer's curve, a small life of its own inside long notes, and the recording's own long wander taken half away
            W0, W1 = q['whole']; u = np.clip((at - W0) / max(.05, W1 - W0), 0, 1); L = W1 - W0; d = np.array(dyn(at)) + q.get('acc', 0) * np.exp(-np.maximum(tt, 0) / .22)
            if L > .7: amp = min(1, L / 2.2) * (.055 + .03 * r.random()); pk = .42 + .16 * r.random(); d = d + amp * (np.where(u < pk, np.sin(np.pi / 2 * u / pk), np.cos(np.pi / 2 * (u - pk) / (1 - pk))) - .45) - (.07 * u ** 3 if q.get('last') else 0)
            d = np.clip(d, .02, 1.05); lv = s.R * (d - 1); ei = np.clip(((off + (tt + pre) * ratio) * 100).astype(int), 0, len(smp.env) - 1); w = np.ones(61) / 61; ev = np.convolve(np.pad(np.clip(smp.env[ei], -9, 6), 30, mode='edge'), w, 'valid'); lv = lv - .55 * ev * smooth((tt - .25) / .5)
            g = db(lv)
            if q['join'] in ('slur', 'turn'): g = g * np.sin(np.pi / 2 * np.clip((tt + pre) / max(x, .01), 0, 1)) * (1 - (.1 if q['join'] == 'slur' else .16) * np.exp(-(tt / .05) ** 2))
            else: g = g * smooth((tt + pre) / max(att, .005))
            if end == 'x':
                x2 = s.glide * (.052 + .0065 * min(abs(nx['p'] - key), 12)) if jn == 'slur' else .17; x2 = min(x2, .45 * D, .45 * (nx['e'] - nx['t'])); g = g * np.cos(np.pi / 2 * np.clip((tt - D + x2 / 2) / x2, 0, 1))
            elif end == 'lift': g = g * (1 - smooth((tt - D + tail * .8) / tail))
            else: v = np.maximum(tt - D + tail * .35, 0) / tail; g = g * np.exp(-2.3 * v - 1.1 * v ** 2)
            # pitch: the hand
            c = np.full(m, s.cents + r.normal(0, 1.6)); c += wander(r, m) * 2.2
            if q['join'] == 'slur': c += (N[i - 1]['p'] - key) * 100 * (1 - smooth((tt + tr / 2) / max(tr, .01)))
            elif q['join'] == 'new' and s.glide > .5 and D > .3 and r.random() < .35: c -= r.uniform(8, 26) * np.exp(-np.maximum(tt, 0) / .05)
            if end == 'x' and jn == 'slur': c += nxiv * 100 * smooth((tt - D + x2 / 2) / x2)
            tilt = 11 * (d - smp.dyn) + s.air
            if s.vib and L > .32:
                need = max(0, s.vib * (.75 + .5 * float(np.clip(d0, 0, 1))) - smp.vib * .9)
                if need > 1:
                    wait = min(.16 + .12 * r.random(), L * .3); ramp = smooth((at - W0 - wait) / (.35 + .25 * r.random())) * (1 - .35 * smooth((u - .82) / .18)); ph = 2 * np.pi * np.cumsum(s.rate * (1 + .05 * wander(r, m)) * (1 + .05 * u)) * HS + r.random() * 6.3; sh = np.sin(ph) * ramp * (1 + .18 * wander(r, m)); c += need * sh; g = g * db(s.vibam * sh); tilt = tilt + 2 * s.vibam * np.sin(ph + .6) * ramp
            y = play(smp, key, off, c, g.astype(np.float64), np.clip(tilt, -14, 7))
            if s.body is not None: y = signal.sosfilt(s.body, y, axis=0).astype(np.float32)
            hall.add(seg, t0 - pre, y, s.pan)

    # ------------------------------------------------------------------------------------------------ struck, plucked and short
    def hit(s, hall, seg, t, key, d, dur=None, release=.25, pan=None, jitter=.006, tilt=0., semis=0):
        r = rng(s.id, s.name, seg, round(t, 3), round(key, 2)); d = float(np.clip(d, .03, 1)); smp = s.pick(key, d, r=r); ratio = 2 ** ((key - smp.key) / 12); n = (smp.n - smp.on) / ratio; n = min(n, 13.)
        if dur is not None: n = min(n, dur + release * 2.2)
        m = int(n / HS) + 1; tt = np.arange(m) * HS; g = np.full(m, db(s.R * (d - 1)))
        if dur is not None: g = g * np.exp(-3.2 * np.maximum(tt - dur, 0) / release)
        if m < 4: return
        g[-3:] *= [.6, .25, 0]; off = max(0., smp.on - .004); y = play(smp, key, off, np.full(m, s.cents + r.normal(0, 2)), g, np.full(m, float(np.clip(9 * (d - smp.dyn) + tilt + s.air, -16, 6)))); k = min(len(y), int((.0025 if off else .0008) * SR)); y[:k] *= (.5 - .5 * np.cos(np.pi * np.arange(k) / k)).astype(np.float32)[:, None]
        if s.calm is not None and len(y) > 4800:      # the click of nail on metal: these were recorded a hand's breadth away, nobody listens from there
            z = y[:min(len(y), int(.35 * SR))]; hi = signal.sosfiltfilt(CLICK, z, axis=0).astype(np.float32); over = 20 * math.log10((np.abs(hi).max() + 1e-9) / (np.abs(z).max() + 1e-9)) - s.calm
            if over > 0: k = len(z); w = (1 - smooth(np.arange(k) / k * 1.4 - .4)).astype(np.float32)[:, None]; z -= hi * w * (1 - db(-over))
        if s.body is not None: y = signal.sosfilt(s.body, y, axis=0).astype(np.float32)
        lead = max(0., min(.05, (smp.at(-9) - off) / ratio)); hall.add(seg, t + s.lag + r.normal(0, jitter) - lead, y, pan if pan is not None else s.pan)

def peak(f, g, bw):
    A = 10 ** (g / 40); w = 2 * math.pi * f / SR; al = math.sin(w) * math.sinh(math.log(2) / 2 * bw * w / math.sin(w)); a0 = 1 + al / A
    return [(1 + al * A) / a0, -2 * math.cos(w) / a0, (1 - al * A) / a0, 1, -2 * math.cos(w) / a0, (1 - al / A) / a0]
def wander(r, m):
    """A slow, aimless curve, about +-1."""
    k = max(2, int(m * HS / .35) + 3); p = r.normal(0, .7, k); return np.interp(np.linspace(0, k - 1, m), np.arange(k), np.convolve(np.pad(p, 1, mode='edge'), [.25, .5, .25], 'valid') * 1.3)
class Drift:
    """This player's own idea of where the beat is: always a little late or early, slowly changing, never twice the same."""
    def __init__(s, r, lag): s.r, s.lag, s.w, s.p = r, lag, r.uniform(.5, 2.2, 3), r.uniform(0, 6.3, 3)
    def __call__(s, t): return s.lag * .6 + s.lag * sum(math.sin(t * w + p) for w, p in zip(s.w, s.p)) / 2 + s.r.normal(0, .12 * abs(s.lag) + .003)

class Section:
    """A desk of players on one part, over a quiet recording of a whole section for the air between them."""
    def __init__(s, id, name, pool, n, ens=None, ensdb=-4, pan=0., wide=.25, lag=.022, cents=5., **kw):
        own = []; q = rng(id, name, 'seats'); s.p = [Player(f'{name}{i}', pool, id, cents=q.normal(0, cents), lag=lag * q.uniform(.5, 1.4) * (1 if i % 2 else -.55), pan=pan + wide * ((i / max(1, n - 1)) * 2 - 1), colour=2.2, own=own, rate=q.uniform(4.9, 6.), **kw) for i in range(n)]; s.g = db(-10 * math.log10(max(1, n)))
        s.e = Player(name + 'E', ens, id, cents=0, lag=lag * .5, pan=None, spread=2.6, **{k: v for k, v in kw.items() if k in ('rangedb', 'air')}) if ens else None; s.eg = db(ensdb)
    def line(s, hall, seg, notes, dyn, **kw):
        k = 0
        for p in s.p: tmp = Scaled(hall, s.g); p.line(tmp, seg, notes, dyn, **kw)
        if s.e: s.e.line(Scaled(hall, s.eg), seg, notes, dyn, **dict(kw, bowlen=8.5))
class Scaled:
    def __init__(s, h, g): s.h, s.g = h, g
    def add(s, seg, t, y, pan=None): s.h.add(seg, t, y * s.g, pan)
