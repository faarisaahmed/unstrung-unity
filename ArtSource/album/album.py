"""python album.py <folder of .flac> <cover.png from cover.mjs> <out>     makes the soundtrack: <out>/m4a (AAC) and <out>/lossless (Apple Lossless), named, numbered and with the cover inside.
Needs macOS (afconvert) and: pip install mutagen pillow numpy soundfile"""
import json, os, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
import numpy as np, soundfile as sf
from mutagen.mp4 import MP4, MP4Cover
from PIL import Image, ImageDraw, ImageFilter, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); SRC, COVER, OUT = sys.argv[1:4]
ALBUM, ARTIST, COMPOSER, DATE, GENRE = 'UNSTRUNG (Original Soundtrack)', 'faarisaahmed', 'faarisaahmed with Claude', '2026-12-26', 'Soundtrack'
THANKS = 'Recordings: TinySOL (Ircam, CC BY 4.0), VocalSet singers (CC BY 4.0), Sonatina Symphonic Orchestra (CC Sampling Plus 1.0), Etherealwinds Harp II (CC BY 4.0), VSCO 2 CE and VCSL (CC0), solo cello by Kamila Borowiak, halls from OpenAIR (CC BY 4.0). Full credits come with the album.'
TRACKS = [[x.strip() for x in l.split('|')] for l in open(os.path.join(HERE, 'tracks.txt')) if l.strip() and l[0] != '#']
LOOPS = {a: (float(b), float(c)) for a, b, c in (l.split() for l in open(os.path.join(ROOT, 'Assets/Unstrung/Resources/Audio/loops.txt')) if l.strip())}
sys.path[:0] = [os.path.join(HERE, '../music'), os.path.join(HERE, '../music/orch')]; import bosses; TUNES = {**json.load(open(os.path.join(ROOT, 'ArtSource/music/tunes.json'))), **bosses.TUNES}; ENDS = {'victory', 'ending_a', 'ending_b'}      # these were written with an end

def cover():
    i = Image.open(COVER).convert('RGB'); f = ImageFont.truetype(os.path.join(ROOT, 'Assets/Unstrung/Resources/Fonts/IMFeENsc28P.ttf'), 86); t = 'Original Soundtrack'; gap = 9
    m = Image.new('L', i.size, 0); d = ImageDraw.Draw(m); x = (i.width - sum(f.getlength(c) + gap for c in t) + gap) / 2
    for c in t: d.text((x, 2036), c, font=f, fill=255); x += f.getlength(c) + gap
    i.paste((6, 4, 20), (0, 5), m.filter(ImageFilter.GaussianBlur(9))); i.paste((248, 232, 212), (0, 0), m)
    i.resize((3000, 3000), Image.LANCZOS).save(os.path.join(OUT, 'cover.jpg'), quality=93, subsampling=0); i.resize((1500, 1500), Image.LANCZOS).save(os.path.join(OUT, 'inside.jpg'), quality=92, subsampling=0)

def tail(id):
    """In the game a tune goes round for ever. Here it goes round twice, then plays on into the third time and dies away."""
    x, sr = sf.read(os.path.join(SRC, id + '.flac'), dtype='float64', always_2d=True)
    if id not in ENDS:
        a, L = (round(v * sr) for v in LOOPS[id]); n = round((8 if id.startswith('boss') else 11) * sr); x = np.concatenate([x[:a + 2 * L], x[a + L:a + L + n]]); x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n))[:, None] ** 2
    else: n = round(.6 * sr); x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n))[:, None] ** 2
    return x, sr

def one(k):
    id, name, where = TRACKS[k]; x, sr = tail(id); w = os.path.join(OUT, f'{id}.wav'); sf.write(w, x * GAIN, sr, subtype='PCM_24'); file = f'{k + 1:02d} {name}.m4a'
    for kind, how in (('m4a', ['-d', 'aac', '-b', '256000', '-s', '2', '-q', '127']), ('lossless', ['-d', 'alac'])):
        p = os.path.join(OUT, kind, file); subprocess.run(['afconvert', w, p, '-f', 'm4af', *how], check=True); t = MP4(p); t.add_tags() if t.tags is None else None
        t['\xa9nam'] = name; t['\xa9ART'] = t['aART'] = ARTIST; t['\xa9alb'] = ALBUM; t['\xa9wrt'] = COMPOSER; t['\xa9day'] = DATE; t['\xa9gen'] = GENRE; t['trkn'] = [(k + 1, len(TRACKS))]; t['disk'] = [(1, 1)]; t['tmpo'] = [round(TUNES[id]['bpm'])]
        t['cprt'] = f'\xa9 2026 {ARTIST}'; t['\xa9cmt'] = f'{where}.\n\n{THANKS}'; t['stik'] = [1]; t['covr'] = [MP4Cover(open(os.path.join(OUT, 'inside.jpg'), 'rb').read(), imageformat=MP4Cover.FORMAT_JPEG)]; t.save()
    os.remove(w); return f'{k + 1:2d}  {name}  {int(len(x) / sr) // 60}:{int(len(x) / sr) % 60:02d}'

if __name__ == '__main__':
    for d in ('m4a', 'lossless'): os.makedirs(os.path.join(OUT, d), exist_ok=True)
    missing = [t[0] for t in TRACKS if not os.path.exists(os.path.join(SRC, t[0] + '.flac'))]; assert not missing, missing; assert {t[0] for t in TRACKS} == set(LOOPS), 'a tune is missing from tracks.txt'
    cover()
    with ThreadPoolExecutor(4) as ex:      # one gain for the whole album: quiet places stay quieter than fights
        GAIN = 10 ** (-1.2 / 20) / max(ex.map(lambda t: np.abs(sf.read(os.path.join(SRC, t[0] + '.flac'))[0]).max(), TRACKS)); print('gain', round(20 * np.log10(GAIN), 2), 'dB'); names = list(ex.map(one, range(len(TRACKS)))); os.remove(os.path.join(OUT, 'inside.jpg')); print('\n'.join(names))
