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

Tests (`ArtSource/devtools/tools/u.sh eval 'return ...;'`): `Trial.Chase(slack, seed)`, `Trial.Gift("mossmother ...")`, `Reach.Area`, `Reach.World`, `duel.sh`, `roam.sh`.
