"""mapdata.py: run after rooms or map.txt change, then `cd ArtSource; node render.mjs map/r map/f map/p`.
Writes ArtSource/mapdata.js (the rooms, for art-46-map.js to draw) and Data/maptags.txt (where each kingdom's name can be sewn without covering a room)."""
import glob, os, re, collections, json
R = os.path.abspath(os.path.dirname(__file__) + '/../../..'); P = R + '/Assets/Unstrung/Resources/'
spots = {}
for l in open(P + 'Data/map.txt'):
    p = l.split()
    if len(p) == 6: spots[p[0]] = (p[1], *map(int, p[2:]))
rooms = {}
for f in glob.glob(P + 'Rooms/*.txt'):
    for blk in re.split(r'^room ', open(f).read(), flags=re.M)[1:]:
        L = blk.split('\n'); i = L.index('tiles'); rooms[L[0].split()[0]] = ([x for x in L[i + 1:] if x], re.findall(r'^door (\S)', blk, re.M))
with open(R + '/ArtSource/mapdata.js', 'w') as o:
    o.write('// made by devtools/tools/mapdata.py\nwindow.MAPROOMS = {\n')
    for id, (a, x, y, w, h) in spots.items():
        if id not in rooms: continue
        g, d = rooms[id]; q = [''.join('+' if c in d and (i in (0, w - 1) or j in (0, h - 1)) else '#' if c in '#BGCMI*' else c if c in '=~!/\\' else '.' for i, c in enumerate(l)) for j, l in enumerate(g)]
        o.write(json.dumps(id) + ':' + json.dumps([a, x, y, w, h, q], separators=(',', ':')) + ',\n')
    o.write('};\n')
    look = {m[0]: m[1] for m in re.findall(r'^look/(\w+) (.*)$', open(P + 'Art/rigs.txt').read(), re.M)}; o.write('window.MAPWET = ' + json.dumps({a: [json.loads(v).get('water', '#3f6fa8'), json.loads(v).get('acid', '#1c1838')] for a, v in look.items()}) + ';\n')
names = {j['id']: j['name'] for j in map(json.loads, filter(None, open(P + 'Data/areas.txt').read().split('\n')))}
G = 9; T = 13; boxes = [(x - G, y - G, x + w + G, y + h + G) for a, x, y, w, h in spots.values()]; placed = []
by = collections.defaultdict(list)
for a, x, y, w, h in spots.values(): by[a].append((x, y, x + w, y + h))
free = lambda r: not any(r[0] < b[2] and b[0] < r[2] and r[1] < b[3] and b[1] < r[3] for b in boxes + placed)
with open(P + 'Data/maptags.txt', 'w') as o:
    for a, v in sorted(by.items(), key=lambda k: -len(k[1])):
        x0, y0, x1, y1 = min(b[0] for b in v), min(b[1] for b in v), max(b[2] for b in v), max(b[3] for b in v); W = len(names[a]) * T * .56 + 26; H = T + 5; best = None
        for y in range(y0 - 40, y1 + 40, 3):
            for x in range(x0 - 60, x1 + 60, 4):
                r = (x - W / 2, y - H / 2, x + W / 2, y + H / 2)
                near = min(max(b[0] - r[2], r[0] - b[2], 0) + max(b[1] - r[3], r[1] - b[3], 0) for b in v); s = near * 3 + abs(x - (x0 + x1) / 2) * .5 + abs(y - (y0 + y1) / 2) * .35
                if (best is None or s < best[0]) and free(r): best = (s, x, y, r)
        s, x, y, r = best; placed.append(r); o.write(f'{a} {x} {y} {(x0 + x1) // 2} {(y0 + y1) // 2}\n'); print(a, names[a], round(s), x, y)
