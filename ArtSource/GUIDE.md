# Drawing for UNSTRUNG (Unity remake)

Approved look: **storybook ink and gouache, a sewing-box world at Hollow Knight's level of craft but its own identity.**
Thick breathing ink outlines (`#0d0b1c`), visible gouache strokes, warm light from the upper left, violet shadow on the
lower right, everything made of haberdashery: cloth, thread, buttons, pins, wax, wood, tin, felt. Never flat vector
shapes, never soft airbrush, never neon glow blobs, never grey mush. Red thread `#d8263a` belongs to Bead (the hero, a
ball of red thread) and to important things: use it sparingly. Shapes must read as a silhouette at 60 px.

Study `art-1-characters.js` (lintmite), `art-2-fray.js` (area kit, backgrounds, props) and `art-4-hud.js` before drawing. The user
loved those. Match them. **Look at your own output** (`Read` the sheet PNG) and redo anything weak; expect 2-3 passes.

## Tools
`node render.mjs --sheet /abs/out.png prefix [prefix...]` draws sprites whose names start with a prefix to
`Assets/Unstrung/Resources/Art/<name>.png`, plus a contact sheet. Always pass prefixes. Never run it with none. Several people render at
once; that is safe. Files `art-*.js` load in name order into one page; wrap each file in `{ ... }`. Only edit files you own.

`brush.js`: `sprite(name, w, h, ppu, pivotX, pivotY, c => {...}, grain)` (pivot 0..1, y from the bottom; canvas y goes down) ·
`tiled(name, W, H, ppu, px, py, (c, W, H, T) => ..)` seamless sideways (`T(x, x => draw)` repeats a thing across the seam; use `wave(x, W, seed, n, lo, hi)` for
repeating wobble) · `spline(pts, closed)` · `blob(x, y, rx, ry, n, jitter, seed)` · `fill(c, shape, col, a)` ·
`paint(c, shape, { cols, size, seed, tone: (x,y)=>0..1, flow: (x,y)=>angle })` gouache · `outline(c, shape, w)` · `ink(c, pts, w, { col, t0, t1, a })` pen line ·
`hatch(c, shape, { ang, gap, len, w, a, where })` · `yarn(c, pts, w, col, { t0, t1 })` twisted thread · `clipTo` · `glow` · `mix(a, b, t)` · `ramp(cols, t)` · `Rng(seed)` with `.r(a,b) .p(list) .i(a,b)`.
`paint` ramps go dark -> light, 4-6 colours, shifting hue (shadows violet or cool, lights warm).

World scale: 1 unit = 1 tile = 32 game px = about 78 screen px at 1600x900. Use ppu 300 for things up to 1.5 units, 200 to 3 units, 128 above that. Keep textures under 2048.

## Rigs: parts that move
`rig('foe/<id>', [ part, ... ])`, drawn back to front in list order. A part:
`{ art: 'foe/x.body', x: 0, y: .5, m: 'bob', a: .04, s: 6, ph: 0, k: 1, r: 0, f: 0 }`
x, y = where the part's pivot sits in units (y up, 0,0 = centre of the feet, or centre of the body for flyers) · `k` scale · `r` rest angle · `f: 1` mirror · `ph` phase · `m` motion:
`none` · `leg` swings `a` degrees while walking · `flap` always, `a` degrees at speed `s` · `sway` slow always · `spin` `a` deg/s · `roll` turns with distance · `bob` up/down `a` units ·
`look` slides up to `a` units towards Bead · `eye` blinks and looks (`a`) · `arm` cocks back `a` degrees in the wind-up, swings through on the attack · `jaw` opens `a` degrees in the wind-up and attack · `pulse` breathes by `a` · `wind` stretches flat then tall (crouch) by `a` in the wind-up.
**Everything faces LEFT**; the engine mirrors it. Put a part's pivot at its joint. Aim for 3-6 parts so it feels alive.
