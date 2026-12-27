# How the tale, the powers and the map fit together (round of 2026-12-24)

**Rule: powers are earned.** Every power is a boss reward in `Resources/Data/bosses.txt`. None lie about in rooms.
Beating a keeper leaves a `Relic` (gates stay shut) -> painted memory (`ui/mem_<boss>`, words in `Scenes.Memories`) -> full card (`Hud.Power`) -> gates open.
If the game is quit before the relic is taken, it is there again next time (`Relic.Owed`).

- Fray order: cradle, loose, fall, nook, gallery, pit, **den (Gnarlknot: Dash)**, shrine (first dash gap), nook, hall, light, **tangle = the Shears chase (Backstitch)**, end.
- `Cutscene.cs`: the director. A scene is a coroutine in `Scenes.cs`; Escape skips. `Scenes.Off` is set by `Warp`/`Lab`, so tests never see them.
- `BeadThread.cs`: Backstitch, Snag, and Bead coming loose as Coats are lost.
- `Quest.cs`: the main road. The map's goal ring, the Tale tab and the corner note all read it.
- The Shears are a red herring: everyone says scissors cut the necklace. See "The story" below.
- `Resources/Data/map.txt` places rooms on the map. Fray, Dunes, Gardens and Frost sit 216 tiles further west than before.
- The map screen (`HudMap.cs`) is linen with the kingdoms sewn on in felt; walked rooms are cut into the felt, bought but unwalked ones are dashed. Its pictures are drawn from the rooms: after changing a room or `map.txt` run `python3 ArtSource/devtools/tools/mapdata.py`, then `node render.mjs map/r map/f map/p` in `ArtSource`.

## Yarn, second windings and locks (2026-12-26)

- `BeadYarn.cs`: everything Bead does with yarn pays some out (`Pay`). At nothing left there is a short grace, then Bead comes undone and dies.
- A power `x` can have a second winding `xUp` (`items.json`). It shares the first one's cell in the bag. Who leaves it: Petalmaw Taut Line, Brine Matron Wool-Gathering, The Reflection Cross Stitch, Galeharrow Ricochet, Frostbound Sentinel Chain Stitch, Glint Hoarder Drawstring, Stinger Court Coat Button.
- Saves from before that beat one of those bosses find the power waiting in its room (`Relic.Left`); nothing else is given twice.
- `Locks.cs`: `key U lock {"by":"glide","w":1,"h":3,"back":"left"}` hangs a doorway with felt; `"by":"shard"` on an item puts a hoop round it. `by` is the power that opens it. Only ever lock something optional, and run `Reach.World` afterwards.

Tests (`ArtSource/devtools/tools/u.sh eval 'return ...;'`): `Trial.Chase(slack, seed)`, `Trial.Gift("mossmother ...")`, `Reach.Area`, `Reach.World`, `duel.sh`, `roam.sh`.

## The story (2026-12-27)

**The question that pulls the player along: who broke the Moon's necklace?** Always call it "the necklace" (never "strand"), and Bead's end of it "red string". Don't say "clasp" before Quill.

- **What everyone knows** (`story.json` intro): the Moon leaks light. The Weaver caught the drips and strung them into a necklace, and the leaking stopped. One night it came apart. She has been going out ever since. Bead is the smallest bead, and nobody picked it up.
- **What happened:** the necklace was too heavy. The Moon said so once, at night, to nobody. Bead was the clasp at the back of her neck, and the only one near enough to hear, so Bead let go, and said sorry. The string stayed on, and it is the string that is putting her out, not the leaking.
- **The Weaver** told everyone it was her scissors. She sent them up to cut the string off and they couldn't, and they have gone for anything red ever since (the chase). She is making a new necklace with no clasp, and wants the six beads for it. She wound Bead's coat ("it goes a bit to the left").
- **Threadwisp** is the last light the Moon could spare, sent to fetch Bead. It turns up after Mossmother, Sporecap, 2 and 5 great beads (`Scenes.Visits`), lives in the town square, owns up outside the Loom, and is the "moonchild" on the last balcony.
- **Witnesses** (`Quest.Seen`, shown on the Tale page): Sporecap, Vitrius, Prism Warden, Carillon, Quill, Gnash, Rimehorn. Any order must work.
- **Everyone has a theory** (`Npcs.Night`): one answer before the truth, and another once Bead can say "It was me."
- **The choice** (Elder, Weaver, Threadwisp and the last aim all spell it out): close the necklace and stay for ever (A), or fetch the thread from under the Loom and cut the string (B). In B she goes right out, then comes back as a thin crescent: she waxes and wanes. C is the first bead the Weaver ever made, and becomes morning.
- **Voice:** plain, particular, a bit funny. No wise sayings, no "not X but Y", no sentence that could go on a poster. The Weaver is guilty and practical; the Elder got there late; the Tinsmith uses four words.
- Paintings 11 to 15 (`art-99-storyz.js`): the back of the Moon's neck, letting go, the string drinking, Bead and Threadwisp, the crescent. `HudMenus.Book` says which goes with which page.
