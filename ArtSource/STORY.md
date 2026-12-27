# How the tale, the powers and the map fit together (round of 2026-12-24)

**Rule: powers are earned.** Every power is a boss reward in `Resources/Data/bosses.txt`. None lie about in rooms.
Beating a keeper leaves a `Relic` (gates stay shut) -> painted memory (`ui/mem_<boss>`, words in `Scenes.Memories`) -> full card (`Hud.Power`) -> gates open.
If the game is quit before the relic is taken, it is there again next time (`Relic.Owed`).

- Fray order: cradle, loose, fall, nook, gallery, pit, **den (Gnarlknot: Dash)**, shrine (first dash gap), nook, hall, light, **tangle = the Shears chase (Backstitch)**, end.
- `Cutscene.cs`: the director. A scene is a coroutine in `Scenes.cs`; Escape skips. `Scenes.Off` is set by `Warp`/`Lab`, so tests never see them.
- `BeadThread.cs`: Backstitch, Snag, and Bead coming loose as Coats are lost.
- `Quest.cs`: the main road. The map's goal ring, the Tale tab and the corner note all read it.
- The Shears are a red herring: everyone says the strand was cut. The Weaver tells the truth after her fight (Bead was the clasp, and let go).
- `Resources/Data/map.txt` places rooms on the map. Fray, Dunes, Gardens and Frost sit 216 tiles further west than before.
- The map screen (`HudMap.cs`) is linen with the kingdoms sewn on in felt; walked rooms are cut into the felt, bought but unwalked ones are dashed. Its pictures are drawn from the rooms: after changing a room or `map.txt` run `python3 ArtSource/devtools/tools/mapdata.py`, then `node render.mjs map/r map/f map/p` in `ArtSource`.

## Yarn, second windings and locks (2026-12-26)

- `BeadYarn.cs`: everything Bead does with yarn pays some out (`Pay`). At nothing left there is a short grace, then Bead comes undone and dies.
- A power `x` can have a second winding `xUp` (`items.json`). It shares the first one's cell in the bag. Who leaves it: Petalmaw Taut Line, Brine Matron Wool-Gathering, The Reflection Cross Stitch, Galeharrow Ricochet, Frostbound Sentinel Chain Stitch, Glint Hoarder Drawstring, Stinger Court Coat Button.
- Saves from before that beat one of those bosses find the power waiting in its room (`Relic.Left`); nothing else is given twice.
- `Locks.cs`: `key U lock {"by":"glide","w":1,"h":3,"back":"left"}` hangs a doorway with felt; `"by":"shard"` on an item puts a hoop round it. `by` is the power that opens it. Only ever lock something optional, and run `Reach.World` afterwards.

Tests (`ArtSource/devtools/tools/u.sh eval 'return ...;'`): `Trial.Chase(slack, seed)`, `Trial.Gift("mossmother ...")`, `Reach.Area`, `Reach.World`, `duel.sh`, `roam.sh`.
