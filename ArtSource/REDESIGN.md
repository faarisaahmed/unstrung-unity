# Boss redesign, round of 2026-12-24

The player loves the game but said: "move away from every boss being one plain shape ... look at the cool Hollow Knight and Silksong bosses, like Radiance, Grimm and Karmelita, they aren't just circles", the first boss "is ugly", and "work on hitboxes". Telegraphs are good. Original designs only: learn from how those bosses are built, never copy one.

Read `ArtSource/BOSSES.md` (tools, engine, your files, rules) and `ArtSource/GUIDE.md` first. All of it still holds except where this page differs.

## What makes a figure
- **Judge it as a black silhouette at 90 px tall.** You must see a head, a gesture and a direction, with air between the parts: under an arm, between legs, between cloak and body. If it reads as ball, lump, bell, box or egg, start again.
- One big idea in the outline, one long line of action through the whole body (a lean, an S, a crouch), one small-headed or long-limbed exaggeration. Big shape + medium + small, never an even spread of same-sized details round an edge.
- Real limbs that act: shoulders, elbows, hands or claws, necks, cloaks and trains that trail. Attacks are gestures of the whole body: wind up away, strike through, end open. An elegant pose at rest.
- Fewer, larger painted planes. Rich shadow, one light side, detail gathered at the face and hands and left quiet elsewhere. Keep the sewing-box materials and the boss's colours, name and character.
- Plain faces only: a mask with simple eye shapes. No pupils, no googly or cute button eyes, no realistic features, no bandanas. Nothing sexualised. True 2D, never 3D.
- Presence: most bosses stand 5 to 9 tiles tall (1 tile = 32 px = 1 unit). Bead is about 0.8. Check that it fits its real arena and that Bead can still get past or over it.

## Hitboxes follow the drawing
`Boss` now has `Shape()` (what can be hit, and what hurts on touch, shrunk a little), `Solid` (false = touching is harmless: reeling, opened up), `Limb(part, ax, ay, bx, by, r)` (boxes of half-size r px along a drawn part, from point a to b in that part's own units from its pivot) and `Lump(part, X, Y, W, H)`. Override `Shape()`; delete old `HurtBoxes/HitBoxes` overrides unless a phase truly needs them.
- Cover the body, head and thick limbs. Leave out capes, hair, antennae, glows, thin ornaments, and the air between parts.
- `cfg.w/h` is still the box that stands on the floor and meets walls. Keep it sensible for the torso.
- Weapon strikes use `hits.Add(..)`/`Zone` only while the weapon really moves, exactly where it is drawn, matching the chalk. Be a little generous to the player.
- `BOXES=true strip.sh ...` outlines them: green can be hit, red hurts, white Bead. Look at rest and at every strike.

## Why there is chalk
The dashed marks are tailor's chalk. The Weaver never cuts what she has not marked, and everything she made keeps her rule. So let the figure *cause* its mark where you can: a finger, blade tip or staff flicks or drags just as the chalk appears. Never remove a warning.

## Working
- FIRST copy the live class: `cp Assets/Unstrung/Scripts/Bosses/<Class>.cs ArtSource/devtools/bosses/<Class>.cs` (the copy already there is old). Work on the copy, load it with `boss.sh`. Art goes in the live `ArtSource/art-41-<id>.js`.
- Keep the fight: names of moves, timings, damage and phases stay roughly as they are. Change a move only where the new body needs it.
- The lead restarts the game now and then. If a tool fails, wait 20 s and try again; if your boss shows its old shape, run `art.sh` and `boss.sh` again. You share one Editor with others: single calls under a minute, no loops that hog it.
- Several people draw at once; never touch files that are not yours. Never commit.
- Finished = silhouette test passed, strips of every attack looked at, boxes looked at, `soak.sh <id> 45 <phase>` clean for each phase, `soak.sh <id> 90 1 false` with healthy numbers.
- Report under 150 words per boss, honest about what you did not check.
