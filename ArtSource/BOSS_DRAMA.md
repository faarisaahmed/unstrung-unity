# Making the late bosses events

The player's words: *"are the later game bosses actually difficult but cool? Skarrsinger Karmelita was a difficult fight but most of all super cool. Like the arena, the boss design, the music, her moves. Absolute Radiance was super cool with the intro and theme and a unique type of difficult. I want to make sure they aren't all just big Gurr the Outcasts that have a few unique moves but mostly stay on the floor and charge at you or use the moves in the same place. Look at Nosk with its unique intro and scary running and then it goes to the ceiling. Look at Winged Nosk how it actually flies, and some of the duo fights. It feels epic and sometimes a cool kind of scary, or just pure awe, or a unique kind of difficulty."*

Measured, most of our late bosses do good moves **standing in one spot**, and nearly all enter by standing up and roaring for 2.6 s. The art is new and good: keep it. The fight and the staging are what you rework.
Read first: `ArtSource/BOSSES.md` (tools, C# side, what "done" means), `Assets/Unstrung/Scripts/Boss.cs`, `BossStage.cs` (new: everything below), `Game.cs` around `Mood`, then your boss's class and `art-41-<id>.js`.

## What each boss must have
1. **An entrance nobody forgets**, its own idea, 4-8 s the first time (`staged = true, meet = seconds`, call `Reveal()` at the moment of the reveal: that is when roar, name and music come; before it there is silence and small sounds). When `Met`, `introTime` ≤ 2 s, straight to it. Dread, awe or a joke: pick one and commit. Something should already be wrong in the room while it is dormant (`Idle(dt)`).
2. **It travels.** It uses the whole room: floor, air, walls, ceiling, the background, off-screen and back. `Crawl(side, at, speed, ceil)`, `Drop`, `LeapTo`, `GlideTo`, `DashTo`. Moves start from different places and flow into each other: two- and three-part strings with a rhythm you can learn (hit, hit, *wait*, hit), not "walk, stop, one attack, stop". No idling: at most .5 s of plain standing between strings, except after a big one, which leaves a clear opening.
3. **The place changes.** At least one phase change alters the arena for good: the light (`Mood`), the camera (`Wide`), the ground (`Carve`: pits, ledges, pins, walls; always chalked ≥ 1 s first, always beatable with a normal jump, a dash and one mid-air jump), weather, water, something in the background coming forward. The phase change itself is a short show (1-2.5 s, boss untouchable, Bead free to move).
4. **One signature**: a move or passage people would describe to a friend. It asks for a skill the other bosses don't (climb while chased, ride something, fight it upside down, read it in the dark by its eyes, keep moving with a beam, use its own weapon against it).
5. **A last act** that is faster and stranger, not just "quicker timers".
6. **Hard and fair.** Every hit is chalked (≥ .35 s; ≥ .5 s for anything over a third of the arena), and hits where the drawing is. Danger comes from moves, not from bumping into a big body: set `Solid => false` when it is not attacking with its body. Damage 1 (2 only for the signature). No attack may be unavoidable from any place in the arena. Punishes exist: ≥ 1 s of opening every 8 s or so.

Do not copy another game's boss, name, pose or music. Those fights are the *level*, not the recipe.

## Measuring
`u.sh eval 'return Trial.Drama("<id>",<phase>,40);'` prints how much it is off the floor, how much of the arena it uses (24 cells), how long it stands still, side swaps. Add `,"/abs/out.png",1.5f` for a picture every 1.5 s: **that sheet should look like a different scene in every frame.** Aim: ≥ 10 cells, no cell over 35 %, `still` well under 60 % (hovering counts as still: let it sway). Don't game the number: jitter is ugly.
`duel.sh <id> 150 1` is a robot with perfect reflexes: aim at 5-12 hits a minute and 60-140 s. Then `soak.sh <id> 30 <1|2|3>` must be clean with 0.0 s outside, and `soak.sh <id> 90 1 false`.
`strip.sh <id> intro 0.3,1,2,3,4,5 /abs.png` for the entrance (it always plays the full first meeting there), and every new or changed move; phase changes too. Look at all of them with Read.

## Files
Work in `ArtSource/devtools/bosses/<Class>.cs` (copied from the real class just now; same file name) and load it with `boss.sh`. New drawings go in the boss's own `art-41-<id>.js` (new parts need the same look; read `ArtSource/GUIDE.md`), rendered with `art.sh`. Nothing else: not `Assets/**`, no git, no `play.sh`, no closing Unity; several of you share one running Editor, so keep each command under a minute, and wait 20 s and retry if it doesn't answer. Things you create (sprites, lights, lines) are removed in `Gone()` and at death; `Unstage()` puts cells, light and lens back by itself when the boss dies. If Bead dies the room is loaded afresh.
Standing rules from the player: true 2D and hand-drawn; plain simple eyes, no detailed faces; bosses are figures, never one plain shape; any words are plain and specific, no poetry, no triads.

## The plans (yours to better, not to shrink)
- **Hoarder**: a crocodile that *swims in treasure*. Entrance: an empty hall with a hill of gold; coins trickle; a jewel on the hill blinks; the whole hill stands up. It dives into the hoard and travels under it (a moving bulge, a crown like a fin), bursts out in arcs from below, death-rolls across the room throwing coins, clambers up the wall and slams down with its loot. Phase 2: it tips the vault, gold pours in, the floor rises in dunes and ledges; it surfs a great shield down them. Last act: its bag is empty and it is fast, small-minded and furious, stealing glints from Bead that can be knocked back out of it.
- **Rimehorn**: awe. A white-out; far away in the background a lantern moves, a stag the size of a hill walks across behind the trees, stops, turns its head; then the foreground. It gallops through the arena and *out of it*, comes back from the other side or leaps over from the background; antler sweeps; its hooves crack the lake: phase 2 the floor is floes over cold water that dip and drift. Last act: the storm takes the light and only the lantern in its antlers shows where it is.
- **Frostbound Sentinel**: a duel with a dancer in armour. Entrance: a row of frozen statues; one has warm eyes. Shield surfing, spear thrown and *leapt to*, spear vaults, spins, ice pillars it kicks and jumps off. Phase 2 it throws the shield away and the armour cracks off in plates; the stove inside is open, it is twice as quick and leaves fire on the ice. A rhythm fight: the player should want to hum it.
- **Archivist Quill**: turns the page and the *room is rewritten*: ledges, pins and walls drawn in ink and then real. Rides the library ladder along the shelves at speed, writes from up there, hangs upside down from the rail, throws a sentence that becomes a floor. Last act: crosses lines out, and the crossed-out part of the arena is gone for a while.
- **The Weaver**: enters hands first, out of the dark above, one after another, then the face, much too large. She moves along her threads all around the room, hangs head down, walks the ceiling on her hands. Her threads are ledges, walls and tripwires. Phase 2: the loom itself works (shuttles and heddles cross the room, floors lift). Last act: she stops attacking to kill and starts *weaving Bead in*: the free space shrinks thread by thread until Bead cuts it open.
- **Selene**: the ending. The moon comes down. Fear and pity together. She should be all over the sky: vanish and appear in other places, wane to a crescent that swings, turn new (dark) and be only a ring of light. Tides rise and the fight climbs. Keep her endings (`Break`, `OnFinish`) and the Hollow Thread hand-over working exactly.
- **The Unraveller**: the shears. It cuts the *picture*: the arena splits along a chalk line and the halves slide; it steps through its own cuts and comes out elsewhere, on the ceiling, behind, twice. Last act: it cuts the floor away and the fight falls, then goes on over nothing on scraps of ground.
- **Vitrius**: a glassblower in a working kiln. He walks through his own furnaces, swings on the chains, blows glass that becomes ledges, walls and lenses and then shatters; the floor glows where it is about to be too hot. Last act: his own body is molten and he throws himself about.
- **Prism Warden**: one white light split. In phase 2 it becomes coloured selves in different places that fight as a team (each colour one behaviour); mirrors hang in the room and beams turn corners; it steps out of mirrors, stands on walls. Last act: white again, everything at once but in a learnable round.
- **Petalmaw**: rooted, so the *room* is its body. Entrance: a pretty flower and a quiet room; Bead is already standing on it. Heads on long necks come from the floor, walls and ceiling, vines swing, the jaw is under the floor. Phase 2 it tears itself out by the roots and walks on them, up the walls. Last act: it blooms.
- **Inkwraith**: (being done by the lead) the scary one.

## The bar: the Inkwraith (done)
`Inkwraith.cs` + `InkwraithCrawl.cs`. It enters as Bead's own shadow, which walks on when Bead stops, stands up, opens two eyes, grows eight legs and goes up the wall while the lamps go out one by one. It has two bodies (one tall, one that runs round the inside edge of the room), hangs head down and swings like a clock weight, hides among false eyes in the dark, and drowns the floor for good in its last act. From 99 % standing still and 2-3 cells to 55 % and 14.
What that taught:
- `Mood()` below 1 also darkens the painted distance now, so .4 is dusk and .08 is night. Keep the first act bright (.9+), or the dark means nothing later. Give the boss its own lamp (`Art.Lamp(g.actors, colour, intensity, radius)`, killed in `Gone()`) and raise it as the room falls.
- `Wide(1.12f)` in `OnStart` keeps the ceiling in the picture.
- `strip.sh <id> @Method ...` runs any script of the class by name (phase changes: `@Dark`).
- A connecting move (run, leap, dive) before every standing move is what fixes "planted". The standing moves can stay as they were.

## Second wave (middle of the game: a little easier; 3-7 robot hits a minute, `meet` 4-6 s)
The player here has dash, perhaps a dash upward and a glide, but maybe no mid-air jump: every changed arena must be crossable without one.
- **Sporecap Elder**: rooted to one cell today. He sings the wood asleep: colours drain and Bead's world turns into the dream (`Mood`, floating caps as ledges, everything slow to fall). He travels by sinking under the moss and rising elsewhere, by riding a drifting cap like a parasol, by swinging on his bell rope. Last act: he falls asleep himself and the nightmare wakes up. Awe and unease, never loud.
- **Brine Matron**: water is her body. The tide comes in and goes out over the whole fight; she swims through it fast, leaps out like a whale across the arena, clings to the walls when it ebbs. Last act: the room is a storm.
- **The Treadle Colossus** (gearwright): a machine as big as the wall, and may stay so; but it must be *fought on*: hands that grab and carry, an arm Bead climbs, plates that move and become the floor, a needle bar that crosses the whole room. Phase 2 it walks out of the wall. Give it an entrance of size: the wall Bead is standing next to turns out to be it.
- **Ossuary Knight**: a duel by candlelight. He sits dead on his throne among real statues or bones; one candle after another lights itself. Goes through the bone walls, rides, throws his helmet, comes apart and together elsewhere.

## Third wave: fights that already move well, but walk in like everyone else
Their movement is good (numbers over the target), so keep the moves. They still need: point 1 (an entrance nobody forgets, its own idea), point 3 (at least one lasting change of the place, with light), point 4 (one signature if there is none), and a last act that feels like one. Do not lose what works.
- **Stinger Court**: a court is announced: a herald, a carpet, three thrones... and the smallest one is the queen. Three-way strings in which one of them always sets up the next.
- **Galeharrow**: the storm itself first: the wind tears the room, banners rip off, debris; the eye of it opens. Last act: the wind blows Bead round the arena.
- **Cinder Twins**: one flame alone, and its shadow moves by itself; the shadow is the other. When one falls, the other's grief changes the room.
- **Carillon**: the bell tolls from above in the dark, each stroke nearer; the arena shakes, dust falls; it drops through the ceiling. The strokes keep counting through the fight.
- **The Hollow Thread** (the true last fight, follows Selene without a break; keep the hand-over working): what is wrong is that Bead's own thread starts to pull.
- **The First Bead** (hidden, hardest): Bead's own kind, and first of all. Small. Quiet. No roar at all. Respect.
- **The Reflection**: a mirror that is a beat late.
- **Twin Glassmoths**, **Gnash**: beauty that turns; a brood that turns out to be a mother.

## Fourth wave
- **Wickwidow** (wickwidow, catacombs): she was in the dark all along: one small flame, then eight, then her. She spins with wax and light; she crawls ceiling and walls (`Crawl`), and what she blows out stays dark. Last act: only her own flames are left, and Bead must read her by them.
- **The Tin Choir** (choir, bastion): not a crowd standing in a row. A curtain, a conductor's tap, one voice, then all. They form shapes in the air, stack into a tower, wheel, fall apart, sing beams in chords from every side; losing one changes the song. Last act: the last voice sings alone and takes the whole stage.
- **The Hush** (hush, hushwood): moves well already; needs an entrance made of silence (all sound and colour goes out first), a lasting change of place, and a last act.
- **Gullet** (gullet, cistern): measure it; if it is planted, make it travel (pipes, drains, floor and ceiling); in any case an entrance and a change of place.
