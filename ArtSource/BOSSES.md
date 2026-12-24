# Porting a boss to UNSTRUNG (Unity 2D, C#)

The browser game had 33 boss fights in JavaScript with canvas art. The remake keeps each fight's **identity, moves, numbers and
phases**, but gives it **new art in the approved hand-drawn look** and this engine's polish. The player asked for a game "at Hollow
Knight's level" that is "1000x better" than the old one, and has said the approved look is beautiful. Bosses are what they will
remember. The bar is `Assets/Unstrung/Scripts/Bosses/Gnarlknot.cs` + `ArtSource/art-40-gnarlknot.js`: read both first, all of it.

Root: `/Users/faaris/WORKSPACE/games/unstrung-unity` (below: `$U`). Old game (READ ONLY, never write there): `/Users/faaris/WORKSPACE/games/metroidvania`
(`src/bosses/<area>.js`, base class `src/bosses/boss.js`, design rules `docs/BOSS_DESIGN.md`). Lore, if you need the character: `docs/LORE.md`.

## You own exactly these files, per boss
- `$U/ArtSource/art-41-<id>.js`: its drawings (wrap in `{ ... }`; sprites `boss/<id>.<part>`, rig `boss/<id>`, `face/<id>`, extra shots `shot/<id>_<name>`)
- `$U/ArtSource/devtools/bosses/<ClassName>.cs`: the fight. NOT under Assets (that would restart the shared game). It is merged later.
Touch nothing else. If the engine seems to need a change, find a way inside your class; if there is truly none, describe it in your report. No git.
Several of you work at once in one shared running game. Never stop, restart or recompile it, never call `play.sh`, `cc.sh`, `unity` or AssetDatabase yourself.
If a tool answers with a connection error, wait 20 s and try again.

## Tools (`$U/ArtSource/devtools/tools/`)
- `art.sh /abs/sheet.png boss/<id> face/<id> shot/<id>`: draws your sprites, makes a contact sheet to look at, loads them into the running game. Prefix must be yours.
- `python3 rig.py /abs/out.png [--pose tele|strike] boss/<id>:WxH`: the assembled puppet, big and at game size, with its collision box.
- `boss.sh ../bosses/<Class>.cs`: compiles your class privately and loads it into the running game (prints compile errors, or `loaded <id>`).
- `strip.sh <id> <attack> <t1,t2,..> /abs/out.png [phase] [dx] [cols]`: screenshots of one move at those seconds after it starts. attack may also be `""` (asleep), `intro`, `stagger`, `die`.
- `soak.sh <id> [sec] [phase] [god]`: a long simulated fight, takes seconds: mix of attacks, stuck scripts, time outside the arena, errors. `false` as 4th: Bead can be hit and the boss can die.
Put scratch files in `$U/ArtSource/devtools/work/<id>/`. Look at every picture with Read. Everything runs in seconds; keep commands short.

## The C# side
`[BossId("<id>")] public class X : Boss` in `namespace Unstrung`. Read `$U/Assets/Unstrung/Scripts/Boss.cs`, `Ent.cs`, `Shot.cs` (`Opt`), `Rig.cs`, `Fx.cs`, `Art.cs`, `Palette.cs`, `Room.cs`. Mostly 1:1 with the JS:
- `*gen()` → `IEnumerator`; `yield 0.5` → `yield return .5f`; `yield` → `yield return null` (one 1/60 s frame); `yield* this.x()` → `yield return X()`; what a script returned → `result`. **Waits are divided by speedMul**; frame loops are not, so loops over a duration step by `1/60f * speedMul` or compare with `T / speedMul`, as in the JS.
- `cfg`: `new BossCfg { id, music, w, h, stagger, .. }`. Leave hp, name, title and reward blank: they come from `Resources/Data/bosses.txt`. Same music id as the JS.
- `attackList()` → `Attacks()` yielding `new Attack(name, Fn, weight, () => cond)`; `this.chain('a')` → `Chain("a")`; `this.interrupt(gen)` → `Interrupt(gen)`; `onPhase/onHurt/onDeath/onInterrupt/introUpdate/idle` → `OnPhase/OnHurt/OnDeath/OnInterrupt/IntroUpdate/Idle`; `hurtboxes()/hitboxes()` → override `HurtBoxes()/HitBoxes()` (never throw when dead); `this.hits.push` → `hits.Add` (cleared each step; add from Think or scripts that run every frame).
- `fire/fireAt/fireRing/zone/shockwave/yank/arcVel/warn` → `Fire/FireAt/FireRing/Zone/Shockwave/Yank/ArcVel/Warn, WarnFloor, WarnLine, WarnCircle`. Every hit needs its chalk warning, matching the real hitbox, ≥ .35 s.
- `Fx.Burst(x, y, n, color, speed, size, life, shape, glow, angle, spread)`; nicer ones: `Fluff` (cotton), `Bits` (felt scraps), `Spark`, `Dust`, `Ring`, `Slash`. `Shake(px)`, `g.HitStop`, `g.SlowMo`, `Sfx(name, vol, pitch)`: only names found in `$U/Assets/Unstrung/Resources/Audio/Sfx`.
- `summon(...)` → `Summon("<foe id>", tx, ty)`. A minion that only existed inside the boss file: make it a small `Mob`/`Foe`/`Shot` in your class file.
- Units: sim is in pixels, y DOWN, 32 px = 1 tile = 1 Unity unit; `U.W(px, py)` gives world. In fights the camera shows about 29 × 16 tiles. Angles in Fx/shots are sim angles (−π/2 is up); Unity rotations are counter-clockwise degrees.
- Endings: `game.app.ending('A')` → `g.Ending("A")`. Save flags `save.Set/Has`. Things the boss creates (LineRenderers, sprites, Light2D) must be removed in `Gone()`.
- `Draw(dt)` runs every rendered frame after the rig has posed: move parts there (`rig["part"].localRotation = ..`, `rig.Sprite("part").enabled/.color`), and draw threads with `Art.Thread(parent, width, order)` (LineRenderer) and `Art.Put(parent, sprite, order, pos, scale, rot, lit)`. Ease pose values toward targets like Gnarlknot does; nothing should snap. The base already mirrors (art faces LEFT), squashes, flashes on hit, blinks. `faceTurns = false` for things that never turn.
- Allocate nothing big per frame. Null-safe: the script may be interrupted at any yield; `OnInterrupt` must restore every flag you set.
- Compact, readable code like Gnarlknot.cs. Port numbers faithfully (speeds, timings, sizes), then fix what plays badly. Anything the old fight did that was dull ("same move but faster", a plain leap+shockwave) you may improve in its spirit.

## The art side
Read `$U/ArtSource/GUIDE.md`, `art-1-characters.js`, `art-20-a-kit.js` (`window.K20`), and your area's kit `art-10-<area>.js` so the boss belongs to its place. Then draw.
- Storybook ink and gouache, **a sewing-box world**: everything is made of cloth, yarn, buttons, pins, wax, wood, tin, felt, beads, glass. Translate the old creature into those materials; keep its name, silhouette idea, colours and the parts its moves use. The old canvas art is only a hint of the idea.
- Big and intimidating, one clear focal point (face, mask, eye, core), a silhouette you would know at 60 px, value contrast against its room (check it in the real arena). Size: art should fill or exceed its collision box; ppu 128-200, no texture over 2048.
- 8-20 parts with pivots at the joints, so that limbs, jaw, cape, tail, weapon really move. **Every attack must read as a pose**: a clear wind-up, a strike, an opened-up recovery. Weapons and limbs must visibly reach where the hit is.
- Each phase changes how it looks (torn, cracked, lit, unmasked). Asleep, stagger and death have their own pose.
- Shots, minions and hazards it uses are drawn too (existing art: `orb glob needle flame feather shard wave`).
- `face/<id>`: 300×300, ppu 200, pivot centre: its head, filling a circle 280 px across. Hung in a hoop in the Hall of Echoes and shown in the journal.
- Red thread `#d8263a` belongs to Bead: a small accent at most.

## Done means
1. You looked at strips of **every attack** (wind-up, strike, recovery), of each phase, asleep, intro, stagger and death, in its real arena, and fixed what was ugly, unreadable, detached, upside down, clipped into the floor, mirrored wrongly, or where the picture does not match the chalk.
2. `soak.sh <id> 60 <p>` for every phase: "clean", every attack appears, nothing stuck, 0.0 s outside; and `soak.sh <id> 90 1 false` ends with it dead or healthy numbers (Bead there is a clumsy robot).
3. Report in under 200 words per boss: files, moves kept/changed, anything you could not check, engine wishes. No code in the report.
