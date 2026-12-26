"""python check.py <out of album.py> [folder of .flac]     every file of the album: tags, cover, how it ends, the join where the tune comes round, loudness; and that the lossless tunes are the game's"""
import glob, io, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
import numpy as np, soundfile as sf
from mutagen.mp4 import MP4
from PIL import Image
sys.argv = [sys.argv[0], sys.argv[2] if len(sys.argv) > 2 else '', '', sys.argv[1]]; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import album as A
db = lambda v: 20 * np.log10(np.sqrt((np.asarray(v) ** 2).mean()) + 1e-9); bad = []
def look(job):
    kind, k = job; id, name, where = A.TRACKS[k]; p = os.path.join(A.OUT, kind, f'{k + 1:02d} {name}.m4a'); t = MP4(p); no = []
    want = {'\xa9nam': name, '\xa9ART': A.ARTIST, 'aART': A.ARTIST, '\xa9alb': A.ALBUM, '\xa9day': A.DATE, '\xa9gen': A.GENRE, '\xa9wrt': A.COMPOSER, 'trkn': (k + 1, len(A.TRACKS)), 'disk': (1, 1)}
    for q, v in want.items():
        if t[q] != [v]: no.append(f'{q} {t.get(q)}')
    if Image.open(io.BytesIO(bytes(t['covr'][0]))).size != (1500, 1500) or not t['\xa9cmt'][0].startswith(where): no.append('cover or comment')
    if t.info.codec != ('alac' if kind == 'lossless' else 'mp4a.40.2'): no.append(t.info.codec)
    r = subprocess.run(['ffmpeg', '-v', 'info', '-i', p, '-map', '0:a', '-af', 'ebur128=peak=true:framelog=quiet', '-ar', '48000', '-f', 'f32le', '-'], capture_output=True); x = np.frombuffer(r.stdout, '<f4').reshape(-1, 2); e = r.stderr.decode(); lufs = float(re.findall(r'I:\s+(-?[\d.]+) LUFS', e)[-1]); peak = float(re.findall(r'Peak:\s+(-?[\d.]+) dBFS', e)[-1])
    if db(x[-2400:]) > -55: no.append(f'ends loud {db(x[-2400:]):.0f}')
    if db(x[:48000 * 4]) < -60: no.append('starts silent')
    if peak > -.1: no.append(f'peak {peak}')
    if id not in A.ENDS:       # the album's second and third time round must go on exactly like the game's first and second
        a, L = (round(v * 48000) for v in A.LOOPS[id]); j = a + 2 * L; u, v = x[j - 2400:j + 2400], x[j - L - 2400:j - L + 2400]; d = db(u - v) - db(v)
        if d > -12: no.append(f'join {d:.0f} dB')
    if kind == 'lossless' and A.SRC:
        s = sf.read(os.path.join(A.SRC, id + '.flac'))[0]; g = sf.read(os.path.join(A.ROOT, 'Assets/Unstrung/Resources/Audio/Music', id + '.ogg'))[0]; d = db(s - g) - db(g) if s.shape == g.shape else 9
        if d > -9: no.append(f'not the tune in the game: {d:.0f} dB')
    return k, kind, lufs, peak, no
with ThreadPoolExecutor(6) as ex: R = sorted(ex.map(look, [(kind, k) for k in range(len(A.TRACKS)) for kind in ('m4a', 'lossless')]))
for k, kind, l, p, no in R:
    if no or kind == 'm4a': print(f'{k + 1:2d} {A.TRACKS[k][1]:24s} {l:6.1f} LUFS {p:5.1f} dB', kind if no else '', '; '.join(no))
print('files', len(R), 'with something wrong', sum(bool(r[4]) for r in R)); sys.exit(any(r[4] for r in R))
