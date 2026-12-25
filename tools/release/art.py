"""Pictures for the two installers: art.py <out folder>. Needs Pillow."""
import sys, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
out = sys.argv[1]; root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'); U = os.path.join(root, 'Assets/Unstrung'); os.makedirs(out, exist_ok=True)
logo = Image.open(U + '/Resources/Art/ui/logo.png').convert('RGBA'); logo = logo.crop(logo.getbbox()); icon = Image.open(U + '/Icon/app.png').convert('RGBA')
font = lambda s: ImageFont.truetype(U + '/Resources/Fonts/IMFeENrm28P.ttf', s)
def night(w, h):
    top, low = (30, 22, 66), (104, 78, 142); im = Image.new('RGB', (w, h))
    for y in range(h): t = y / h; im.paste(tuple(int(a + (b - a) * t) for a, b in zip(top, low)), (0, y, w, y + 1))
    return im.convert('RGBA')
def fit(im, w): return im.resize((w, round(im.height * w / im.width)), Image.LANCZOS)

# the Mac window: 640 x 420 points, drawn at both sizes
for k in (1, 2):
    im = night(640 * k, 420 * k); l = fit(logo, 330 * k); im.alpha_composite(l, ((640 * k - l.width) // 2, 18 * k)); S = 4; o = Image.new('RGBA', (im.width * S, im.height * S)); d = ImageDraw.Draw(o); u = k * S
    import math
    pts = [((258 + 118 * t) * u, (240 + 9 * math.sin(t * 6.283)) * u) for t in [i / 40 for i in range(41)]]
    for c, w in (((40, 10, 20, 255), 11), ((206, 52, 60, 255), 7)):
        d.line(pts, fill=c, width=w * u, joint='curve'); d.line([(360 * u, 222 * u), (380 * u, 240 * u), (360 * u, 258 * u)], fill=c, width=w * u, joint='curve')
        for x, y in (pts[0], (360 * u, 222 * u), (360 * u, 258 * u), (380 * u, 240 * u)): r = w * u / 2; d.ellipse((x - r, y - r, x + r, y + r), fill=c)
    im.alpha_composite(o.resize(im.size, Image.LANCZOS)); d = ImageDraw.Draw(im)
    for y, s, t in ((338, 19, 'Drag UNSTRUNG onto Applications'), (364, 15, 'If your Mac blocks it the first time: System Settings, Privacy & Security, Open Anyway')): d.text((320 * k, y * k), t, font=font(s * k), fill=(246, 236, 220), anchor='ma')
    im.convert('RGB').save(f'{out}/dmg{"@2x" if k == 2 else ""}.png', dpi=(72 * k, 72 * k))
# the Windows welcome page, 164 x 314 (kept larger: Windows scales it)
im = night(492, 942); l = fit(logo, 440); im.alpha_composite(l, (26, 90)); i = fit(icon, 380); im.alpha_composite(i, (56, 420)); im.convert('RGB').save(out + '/side.bmp')
icon.save(out + '/app.ico', sizes=[(s, s) for s in (16, 24, 32, 48, 64, 128, 256)]); icon.save(out + '/app.icns')
