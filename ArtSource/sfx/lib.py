"""Tools for cutting and dressing real recordings. Everything is mono float at 48 kHz.
A source is named  root:path  (globs allowed):  b: BigSoundBank number, v: VCSL, o: the shared MusicSamples folder, p: OpenGameArt packs."""
import os, glob, functools, numpy as np, soundfile as sf, soxr
from scipy import signal as sg
from scipy.ndimage import maximum_filter1d, minimum_filter1d, uniform_filter1d
SR = 48000
HERE = os.path.dirname(os.path.abspath(__file__)); CACHE = HERE + '/cache'
MUSIC = os.environ.get('MUSIC_SAMPLES', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'cache', 'MusicSamples'))
ROOT = {'b': CACHE + '/bigsoundbank', 'v': CACHE + '/vcsl', 'o': MUSIC, 'p': CACHE + '/packs'}
USED = set()   # every file a build really read, for CREDITS.md

def find(key):
    r, p = key.split(':', 1)
    if r == 'b': p += '.wav'
    q = ROOT[r] + '/' + p; f = [q] if os.path.exists(q) else sorted(glob.glob(q, recursive=True))
    if not f: raise SystemExit('no source ' + key)
    return f
@functools.lru_cache(256)
def _read(path):
    x, r = sf.read(path, dtype='float32', always_2d=True); x = x.astype(np.float64)
    m = x.mean(1)
    if x.shape[1] > 1:   # wide pairs cancel when summed: then keep the louder side
        e = (x ** 2).mean(0); k = int(e.argmax()); m = m if (m ** 2).mean() > .45 * e[k] else x[:, k]
    return soxr.resample(m, r, SR, 'HQ') if r != SR else m
def load(key, k=0):
    f = find(key)[k % len(find(key))]; USED.add(f); return _read(f).copy()

# ---- looking for events -------------------------------------------------------------------------------------------------
def envdb(x, win=.005):
    n = int(win * SR); return 10 * np.log10(uniform_filter1d(x * x, n) + 1e-12)
def events(x, gap=.09, floor=-42, rise=9, tail=30):
    """(start, end) in seconds of the separate knocks in a recording."""
    e = envdb(x); hop = 48; e = e[::hop]; top = e.max(); w = int(gap * 1000)
    back = minimum_filter1d(e, w, origin=w // 2 - 1 if w > 2 else 0); on = (e - back > rise) & (e > top + floor); out = []; i = 0
    while i < len(e):
        if on[i]:
            j = min(len(e), i + 60); p = i + int(e[i:j].argmax()); k = p
            while k < len(e) and e[k] > max(e[p] - tail, top + floor - 6):
                k += 1
                if k - p > w and k + 25 < len(e) and e[k:k + 25].max() > e[k - 25:k].max() + rise: break
            out.append((max(0, i - 4) / 1000, k / 1000)); i = max(k, p + w)
        else: i += 1
    return out
def ev(key, n=0, dur=None, pre=.003, k=0, **kw):
    """The nth loudest event (n as int) of a file."""
    x = load(key, k); E = events(x, **kw)
    if not E: E = [(0, len(x) / SR)]
    E = sorted(E, key=lambda s: -np.abs(x[int(s[0] * SR):int(s[1] * SR) + 1]).max()); a, b = E[n % len(E)]
    return cut(x, max(0, a - pre), dur or b - a + pre)
def cut(x, at, dur, fi=.0015, fo=None):
    y = x[int(at * SR):int((at + dur) * SR)].copy(); fo = min(dur * .35, .08) if fo is None else fo; return fade(y, fi, fo)

# ---- shaping -------------------------------------------------------------------------------------------------------------
def strike(x, db=22, pre=.002):
    """Start a knock where it really begins, so layered knocks land together."""
    e = envdb(x, .004); p = int(e.argmax()); q = np.nonzero(e[:p + 1] < e[p] - db)[0]; i = max(0, (q[-1] if len(q) else 0) - int(pre * SR)); return fade(x[i:], .001, 0)
def mouth(x, pts, slope=18.):
    """A low-pass that moves, like a throat opening and closing: pts = (0..1 of the length, Hz)."""
    n = 1024; f, t, Z = sg.stft(np.concatenate([x, np.zeros(n)]), SR, nperseg=n, noverlap=n * 3 // 4); c = np.exp(np.interp(t / (len(x) / SR), [p[0] for p in pts], [np.log(p[1]) for p in pts]))
    return sg.istft(Z * 10 ** (-np.maximum(0, np.log2(np.maximum(f[:, None], 1) / c[None])) * slope / 20), SR, nperseg=n, noverlap=n * 3 // 4)[1][:len(x)]
def shaken(x, by, k=.7, top=45):
    """Give x the stutter of another recording (a creak, a growl): its loudness follows by's."""
    e = lp(np.abs(by), top); e = np.interp(np.linspace(0, len(e) - 1, len(x)), np.arange(len(e)), e); s = uniform_filter1d(e, int(.25 * SR)) + 1e-6; return x * (1 - k + k * np.clip(e / s, 0, 2.5))
def fade(x, fi=.002, fo=.03):
    a, b = min(len(x), int(fi * SR)), min(len(x), int(fo * SR)); x = x.copy()
    if a: x[:a] *= np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    if b: x[-b:] *= np.cos(np.linspace(0, np.pi / 2, b)) ** 2
    return x
def hp(x, f, o=2): return sg.sosfilt(sg.butter(o, f, 'high', fs=SR, output='sos'), x)
def lp(x, f, o=2): return sg.sosfilt(sg.butter(o, f, 'low', fs=SR, output='sos'), x)
def bp(x, a, b, o=2): return lp(hp(x, a, o), b, o)
def _bq(x, b, a): return sg.lfilter(np.array(b) / a[0], np.array(a) / a[0], x)
def eq(x, f, db, q=1.):
    A = 10 ** (db / 40); w = 2 * np.pi * f / SR; al = np.sin(w) / 2 / q; c = -2 * np.cos(w)
    return _bq(x, [1 + al * A, c, 1 - al * A], [1 + al / A, c, 1 - al / A])
def shelf(x, f, db, high=True):
    A = 10 ** (db / 40); w = 2 * np.pi * f / SR; c = np.cos(w); al = np.sin(w) / 2 * 2 ** .5; s = 2 * A ** .5 * al; g = 1 if high else -1
    return _bq(x, [A * ((A + 1) + g * (A - 1) * c + s), -2 * g * A * ((A - 1) + g * (A + 1) * c), A * ((A + 1) + g * (A - 1) * c - s)],
               [(A + 1) - g * (A - 1) * c + s, 2 * g * ((A - 1) - g * (A + 1) * c), (A + 1) - g * (A - 1) * c - s])
def pitch(x, r):
    """Varispeed: r < 1 is lower and longer, like slowing the tape."""
    return x if r == 1 else soxr.resample(x, SR * r, SR, 'HQ') if False else soxr.resample(x, int(SR * r), SR, 'HQ')
def semi(x, s): return pitch(x, 2 ** (s / 12))
def bend(x, pts):
    """Varispeed that moves: pts = [(t 0..1 of the input, ratio)...]."""
    n = len(x); t = np.linspace(0, 1, n); r = np.interp(t, [p[0] for p in pts], [p[1] for p in pts]); pos = np.cumsum(1 / r); pos -= pos[0]
    m = int(pos[-1]); return np.interp(np.interp(np.arange(m), pos, np.arange(n)), np.arange(n), lp(x, min(20000, 20000 / max(1, r.max())), 4))
def stretch(x, k, win=.05):
    """Longer or shorter at the same pitch (WSOLA): for noise and bowed strings."""
    n = int(win * SR); h = n // 2; w = np.hanning(n); s = int(.012 * SR); m = int(len(x) * k); out = np.zeros(m + n); nrm = np.zeros(m + n); x = np.concatenate([x, np.zeros(n * 2 + s * 2)]); last = 0
    for o in range(0, m, h):
        a = int(o / k)
        if o:
            ref = x[last + h:last + h + h]; lo = max(0, a - s); z = x[lo:lo + 2 * s + h]
            c = sg.correlate(z, ref, 'valid', 'fft') / np.sqrt(np.convolve(z * z, np.ones(h), 'valid') + 1e-9); a = lo + int(c.argmax())
        out[o:o + n] += x[a:a + n] * w; nrm[o:o + n] += w; last = a
    return (out / np.maximum(nrm, .3))[:m]
def env(x, pts, curve=1.):
    """Multiply by a line through (seconds, level)."""
    t = np.arange(len(x)) / SR; return x * np.interp(t, [p[0] for p in pts], [p[1] for p in pts]) ** curve
def decay(x, t60, hold=0.):
    t = np.arange(len(x)) / SR; return x * 10 ** (-3 * np.maximum(0, t - hold) / t60)
def swell(n, peak=.5, a=2., b=2.):
    """0..1..0 over n samples: the shape of something passing by."""
    t = np.linspace(0, 1, n); return np.where(t < peak, (t / peak) ** a, ((1 - t) / (1 - peak)) ** b)
def sat(x, k):
    """Soft tape-like rounding: k in dB over full scale."""
    p = np.abs(x).max() + 1e-9; g = 10 ** (k / 20); return np.tanh(x / p * g) / np.tanh(g) * p
def soften(x, db=6, ms=4):
    """Take the point off a transient."""
    e = maximum_filter1d(np.abs(x), int(ms * SR / 1000)); f = uniform_filter1d(e, int(.05 * SR)); g = np.minimum(1, (f / (e + 1e-6) * 2)) ; g = np.maximum(g, 10 ** (-db / 20)); return x * uniform_filter1d(g, int(.002 * SR))
def clean(x, db=14, q=.12, at=None):
    """Turn the steady noise floor of a location recording down (spectral gate; the floor is learnt from its quietest moments)."""
    n = 2048; f, t, Z = sg.stft(np.concatenate([x, np.zeros(n)]), SR, nperseg=n, noverlap=n * 3 // 4); m = np.abs(Z)
    src = np.abs(sg.stft(at, SR, nperseg=n, noverlap=n * 3 // 4)[2]) if at is not None else m
    e = src.sum(0); k = e <= np.quantile(e, q); fl = uniform_filter1d(np.median(src[:, k], 1), 9) * 1.6 + 1e-9
    g = np.clip((m / fl[:, None] - 1) / 2.5, 10 ** (-db / 20), 1); g = uniform_filter1d(uniform_filter1d(g, 5, axis=0), 3, axis=1)
    return sg.istft(Z * g, SR, nperseg=n, noverlap=n * 3 // 4)[1][:len(x)]
def unwhistle(x, k=1.2, wide=.7, n=1024):
    """A thin stick sings as it cuts the air. Every bin that stands above its neighbourhood (within `wide` octaves) is pressed down to it: the air stays, the note goes."""
    L0 = len(x); f, _, Z = sg.stft(np.concatenate([x, np.zeros(n)]), SR, nperseg=n, noverlap=n * 7 // 8); m = np.log(np.abs(Z) + 1e-9); S = np.empty_like(m)
    for i in range(len(f)): a = int(max(1, min(i / 2 ** wide, i - 3))); b = int(max(i * 2 ** wide, i + 3)) + 1; S[i] = np.median(m[a:b], 0)
    y = sg.istft(Z * np.minimum(1, k * np.exp(S - m)), SR, nperseg=n, noverlap=n * 7 // 8)[1][:L0]; return y
def layer(*parts):
    """parts: (sound, gain dB, seconds later)."""
    n = max(len(p[0]) + int((p[2] if len(p) > 2 else 0) * SR) for p in parts); y = np.zeros(n)
    for p in parts: o = int((p[2] if len(p) > 2 else 0) * SR); y[o:o + len(p[0])] += p[0] * 10 ** ((p[1] if len(p) > 1 else 0) / 20)
    return y
def norm(x, pk=1.): return x * pk / (np.abs(x).max() + 1e-9)
def nrms(x, v=.1):
    """Level by the loudest 60 ms, so layers balance the way they are heard."""
    return x * v / (np.sqrt(uniform_filter1d(x * x, min(len(x), int(.06 * SR))).max()) + 1e-9)
@functools.lru_cache(8)
def _ir(t60):
    """A whip crack outdoors against a wall is as near to a perfect click as a recording gets: what follows it is the place itself. Its colour is evened out and it is shortened to taste."""
    y = np.zeros(int(1.0 * SR))
    for k, d in (('b:2949', 0), ('b:2952', .011)):
        x = load(k); i = int(np.abs(x).argmax()) + int(.006 * SR); z = x[i:i + int(.8 * SR)]; Z = np.fft.rfft(z, len(y)); m = uniform_filter1d(np.abs(Z), 400) + 1e-6; z = np.fft.irfft(Z / m, len(y)); y += np.roll(z, int(d * SR))
    y = decay(y[:int(t60 * 1.3 * SR)], t60 * 1.3); y = fade(hp(y, 140), .002, t60 * .4); return y / np.sqrt((y ** 2).sum())
def room(x, wet=-16, t60=.4, pre=.004, low=180, high=6000):
    y = lp(hp(sg.fftconvolve(x, _ir(t60)), low), high); return layer((x, 0), (y, wet, pre))
def through(x, body, amount=0.):
    """x heard through an object: convolved with the sound of that object being struck."""
    b = body / np.sqrt((body ** 2).sum()); y = sg.fftconvolve(x, b)[:len(x) + len(b) // 2]; return y if amount >= 1 else layer((nrms(x), 20 * np.log10(1 - amount + 1e-6)), (nrms(y), 20 * np.log10(amount + 1e-6)))

# ---- pitched instruments -------------------------------------------------------------------------------------------------
@functools.lru_cache(2048)
def f0(path):
    """The pitch that was really played (names in the libraries disagree about octaves)."""
    x = _read(path); i = int(np.argmax(envdb(x, .02))) + int(.05 * SR); x = x[i:i + int(.6 * SR)]; n = 1 << 17; w = x * np.hanning(len(x)); P = np.abs(np.fft.rfft(w, n)); f = np.fft.rfftfreq(n, 1 / SR); k = (f > 45) & (f < 5000); best = 0; fb = 0
    for q in np.geomspace(50, 4200, 1600):
        s = sum(P[int(round(q * h / f[1]))] * (.8 ** (h - 1)) for h in (1, 2, 3, 4) if q * h < 9000) - .6 * P[int(round(q * 1.5 / f[1]))]
        if s > best * 1.02: best, fb = s, q
    j = int(fb / f[1]); a = max(1, int(j * .985)); b = int(j * 1.015) + 2; return f[a + int(P[a:b].argmax())]
def note(key, midi, dur=None, pick=0):
    """The nearest recorded note of an instrument, moved the last step to equal temperament (A = 440)."""
    F = 440 * 2 ** ((midi - 69) / 12); c = sorted(find(key), key=lambda p: abs(np.log2(f0(p) / F))); p = c[pick]; USED.add(p); r = F / f0(p); x = pitch(_read(p).copy(), r); x = x[max(0, int(np.argmax(np.abs(x) > .03 * np.abs(x).max())) - 40):]
    return fade(x[:int(dur * SR)], .001, dur * .5) if dur else x

# ---- the last step -----------------------------------------------------------------------------------------------------------
def kweight(x): return shelf(hp(x, 45), 1700, 4)
def loud(x):
    """Loudness as the ear takes a short sound: the K-weighted loudest 120 ms, in dB."""
    y = kweight(np.concatenate([x, np.zeros(int(.12 * SR))])); return 10 * np.log10(uniform_filter1d(y * y, int(.12 * SR)).max() + 1e-12)
def limit(x, c=.89):
    p = np.abs(x).max()
    if p <= c: return x
    e = maximum_filter1d(np.abs(x), int(.004 * SR)); g = np.minimum(1, c / (e + 1e-9)); return np.clip(x * uniform_filter1d(g, int(.003 * SR)), -c, c)
def finish(x, lu, tail=.04, fi=.0008, low=30, peak=.89, thr=-54, maxdur=None):
    x = np.asarray(x, float); x = hp(x, low); a = np.abs(x); top = a.max(); on = np.nonzero(a > top * 10 ** (-26 / 20))[0]; i = max(0, on[0] - int(.0012 * SR)); x = x[i:]
    e = envdb(x, .02); keep = np.nonzero(e > e.max() + thr)[0][-1]; x = x[:keep + 1]
    if maxdur: x = x[:int(maxdur * SR)]
    x = fade(x, fi, min(tail, len(x) / SR * .4)); x = limit(x * 10 ** ((lu - loud(x)) / 20), peak)
    for _ in range(2):                                                     # very spiky knocks: shave the spike a little so the body reaches its level
        d = min(2.5, lu - loud(x))
        if d > .3: x = limit(x * 10 ** (d / 20), peak)
    return x
def quiet_seam(x):
    """Turn a ring of sound so that the join falls in its quietest, flattest instant."""
    e = uniform_filter1d(x * x, int(.01 * SR), mode='wrap') / (x * x).mean() + (np.abs(x - np.roll(x, 1)) + np.abs(x)) / np.abs(x).mean(); return np.roll(x, -int(e.argmin()))
def save(path, x):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with sf.SoundFile(path, 'w', SR, 1, format='OGG', subtype='VORBIS', compression_level=.4) as f:
        for i in range(0, len(x), 4096): f.write(x[i:i + 4096].astype(np.float32))

# ---- measuring ------------------------------------------------------------------------------------------------------------------
def measure(x):
    n0 = len(x); x = np.concatenate([x, np.zeros(max(0, 2048 - n0))]); e = envdb(x, .003); pk = e.max(); i10 = np.argmax(e > pk - 20); ipk = np.argmax(e > pk - 3); P = np.abs(np.fft.rfft(x * 1., max(8192, len(x)))) ** 2; f = np.fft.rfftfreq(max(8192, len(x)), 1 / SR); s = P.sum() + 1e-15
    e20 = np.nonzero(e > pk - 20)[0][-1]; Z = np.abs(sg.stft(x, SR, nperseg=2048, noverlap=1536)[2]) ** 2; w = Z.sum(0); lo = (Z[2:].min(0) if 0 else np.exp(np.log(Z[3:340] + 1e-12).mean(0)) / (Z[3:340].mean(0) + 1e-12)); flat = float((lo * w).sum() / (w.sum() + 1e-12))
    return dict(dur=n0 / SR, att=(ipk - i10) / SR * 1000, lead=np.argmax(np.abs(x) > np.abs(x).max() * .02) / SR * 1000, d20=e20 / SR, cen=(P * f).sum() / s, low=100 * P[f < 200].sum() / s, high=100 * P[f > 5000].sum() / s, crest=20 * np.log10(np.abs(x).max() / (np.sqrt((x ** 2).mean()) + 1e-9)), loud=loud(x), peak=20 * np.log10(np.abs(x).max() + 1e-9), flat=flat, dc=x.mean())
