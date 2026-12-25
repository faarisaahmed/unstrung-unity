"""prepare.py <project copy>: PC picture formats want sides that divide by four, and Unity cannot change a size while importing.
Resizes the larger pictures that don't fit, by a pixel or two. Run it on a COPY of the project, never on the real one. Needs Pillow."""
import sys, os, glob
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
root = os.path.abspath(sys.argv[1]); assert not os.path.exists(root + '/.git'), 'this is the real project, not a copy'
def fit(p):
    i = Image.open(p); w, h = i.size
    if w * h < 128 * 128 or (w % 4 == 0 and h % 4 == 0): return 0
    i.convert('RGBA').resize(((w + 2) // 4 * 4, (h + 2) // 4 * 4), Image.LANCZOS).save(p, compress_level=1); return 1
if __name__ == '__main__':
    with ProcessPoolExecutor() as e: print(sum(e.map(fit, glob.glob(root + '/Assets/Unstrung/Resources/Art/**/*.png', recursive=True), chunksize=16)), 'pictures resized')
