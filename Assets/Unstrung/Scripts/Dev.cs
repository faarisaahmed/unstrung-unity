using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Unstrung
{
    /// Dev mode: go anywhere, fight anyone, have everything. It keeps a thread of its own, so the three real ones are never touched.
    /// Builds made for the public (Setup.Release) are compiled without it.
    public static class Dev
    {
#if UNSTRUNG_RELEASE
        public const bool Allowed = false;
#else
        public const bool Allowed = true;
#endif
        const int Slot = 9; const string Room = "__dev";
        public static bool On, GatesOpen, FullEntrance, Fair, EndlessSpin; static string fight, fightRoom, atRoom; static Vector2Int at;
        public static bool Tapped { get { var k = Keyboard.current; return k != null && Application.isFocused && (k[Key.Backquote].wasPressedThisFrame || k[Key.F1].wasPressedThisFrame); } }
        public static string Fighting => fight;

        // ================================================================= in and out
        public static void Start(Game g)
        {
            bool fresh = !Save.Exists(Slot); g.save = Save.Load(Slot); On = GatesOpen = FullEntrance = Scenes.Off = true; Fair = EndlessSpin = false; fight = atRoom = null; if (fresh) { g.save.room = "town_square"; Everything(g); } Seen(g); Unfit(g.save);
            g.Jump(g.HasRoom(g.save.room) ? g.save.room : "town_square", () => g.hud.DevMenu());
        }
        /// Back to the title: everything as a player would have it.
        public static void Stop(Game g) { if (!On) return; On = Scenes.Off = EndlessSpin = g.god = Boxes.On = false; fight = null; }
        public static void Tick(Game g) { if (On && EndlessSpin) g.save.spin = g.save.maxSpin; }

        // ================================================================= places
        public static void Go(Game g, string room, Vector2Int tile) { fight = null; Void(g.save); Unfit(g.save); atRoom = room; at = tile; g.Jump(room, () => Land(g)); }
        static void Land(Game g) { if (atRoom != g.room.id) return; var p = Footing(g.room, at); if (p == null) return; g.bead.Place(p.Value.x, p.Value.y); g.bead.m.grounded = true; }
        /// The nearest place to a tile where Bead can stand.
        static Vector2? Footing(Room r, Vector2Int to)
        {
            Vector2? best = null; float bd = 1e9f; for (int x = 1; x < r.w - 1; x++) for (int y = 1; y < r.h - 1; y++)
            {
                if (r.At(x, y) != ' ' || !(Unstrung.Room.Solid(r.At(x, y + 1)) || r.At(x, y + 1) == '=')) continue; float d = (new Vector2Int(x, y) - to).sqrMagnitude; if (d >= bd) continue; var p = new Vector2(x * 32 + 4, y * 32 + 8); if (r.Blocked(p.x, p.y, 24, 23)) continue; bd = d; best = p;
            }
            return best;
        }
        /// After Bead unravels: straight back to the same fight, or the same spot.
        public static void Again(Game g) { if (fight != null && g.room.id == fightRoom && !g.save.Has("boss_" + fight)) Fight(g, fight, true); else { if (atRoom != g.room.id) atRoom = null; g.Jump(g.room.id, () => Land(g)); } }

        // ================================================================= bosses
        public static void Fight(Game g, string id, bool again = false)
        {
            var s = g.save; fight = id; s.flags["boss_" + id] = 0; if (!again) s.flags["met_" + id] = FullEntrance ? 0 : 1; Void(s); if (id == "selene" && s.Holds("voidThread")) { s.items["voidThread"] = 0; s.Set("dev_void"); }   // with it in the bag she turns into the Hollow Thread
            if (id == "rollmasters") s.Set("trio_ready"); Unfit(s); if (Fair) Fit(s, id); bool hollow = id == "hollowthread"; if (hollow) g.AddRoom(Room, "cradle_boss", "\"selene\"", "\"hollowthread\""); fightRoom = hollow ? "cradle_boss" : Quest.RoomOf(g, id); if (fightRoom == null) { Debug.LogError("no room for boss " + id); return; }
            g.Jump(hollow ? Room : fightRoom, () =>
            {
                if (hollow) { s.room = "cradle_boss"; s.seen.Remove(Room); } var b = g.ents.OfType<Boss>().FirstOrDefault(q => q.id == id); if (b == null) { Debug.LogError("boss is not at home: " + id); return; }
                g.bead.Place(Mathf.Clamp(b.cx - 300, b.arena.x + 40, b.arena.x + b.arena.w - 60), b.floorY - 24); g.bead.m.grounded = true; g.bead.m.facing = b.cx > g.bead.cx ? 1 : -1; g.After(.35f, () => { if (!b.dead && b.mode == "dormant") b.StartFight(); });
            });
        }
        public static Boss Now(Game g) { foreach (var e in g.ents) if (e is Boss b && !b.dead && b.mode == "fight") return b; return null; }
        /// Knocks a boss down to the start of its next act, or out if this is the last one.
        public static void NextAct(Game g) { var b = Now(g); if (b == null) return; int i = b.phase - 1; float goal = i < b.cfg.phases.Length ? b.maxHp * b.cfg.phases[i] : 0; b.Hurt(Mathf.Max(1, b.hp - goal + 1), 1, "spell"); }
        /// The Void Thread comes back after a fight it had to be left out of.
        static void Void(Save s) { if (!s.Has("dev_void")) return; s.flags["dev_void"] = 0; s.items["voidThread"] = 1; }

        // ================================================================= what Bead has
        public const int MaxPolish = 4, MaxRings = 6, MaxBearings = 3; public static readonly string[] Techniques = { "spin", "rebound", "cyclone" };
        public static void Everything(Game g)
        {
            var s = g.save; foreach (var a in DB.Items["abilities"].Map.Keys) s.abilities[a] = 1; foreach (var k in DB.Items["keys"].Map.Keys) s.items[k] = 1; foreach (var t in Techniques) s.techniques[t] = 1; foreach (var k in DB.Knots.Keys) if (!s.knots.Contains(k)) s.knots.Add(k);
            foreach (var a in "kilns mirror bellfry archive warrens frost".Split(' ')) s.items["greatBead_" + a] = 1; s.greatBeads = 6; s.notches = 11; s.marbles = 11; s.glints = 9999; Set(s, MaxPolish, MaxRings, MaxBearings);
            foreach (var f in "honed trio_ready pantheon4_clear sc_wake sc_warden sc_town sc_loom sc_truth sc_call1 sc_call3 sc_call6 tut_hurt tut_spin tut_buff tut_buffed".Split(' ')) s.Set(f); Full(g);
        }
        public static void Nothing(Game g) { var s = g.save; s.abilities = new Tally(); s.techniques = new Tally(); s.items = new Tally(); s.knots.Clear(); s.worn.Clear(); s.greatBeads = s.marbles = s.glints = 0; s.notches = 3; s.flags["honed"] = s.flags["dev_void"] = 0; Set(s, 0, 0, 0); Full(g); }
        static void Full(Game g) { g.Refresh(); g.save.hp = g.save.maxHp; g.save.spin = g.save.maxSpin; g.hud.Coats(1); }
        /// Everywhere counts as walked, so the whole map is drawn.
        static void Seen(Game g) { var s = g.save; foreach (var m in DB.Map.Values) { if (g.HasRoom(m.id) && !s.seen.Contains(m.id)) s.seen.Add(m.id); s.maps[m.area] = 1; s.Set("area_" + m.area); } }
        public static void Set(Save s, int polish, int rings, int bearings) { s.polish = polish; s.rings = rings; s.bearings = bearings; s.Set("dev_kept"); s.Set("dev_polish", polish); s.Set("dev_rings", rings); s.Set("dev_bearings", bearings); }
        public static void Adjust(Game g, int polish, int rings, int bearings) { static int Turn(int v, int top) => v < 0 ? top : v > top ? 0 : v; var s = g.save; Unfit(s); Set(s, Turn(s.polish + polish, MaxPolish), Turn(s.rings + rings, MaxRings), Turn(s.bearings + bearings, MaxBearings)); Full(g); }
        /// A fair fight: about the polish, Coats and Spin a player has by the time they meet this one.
        static void Fit(Save s, string id) { int n = DB.Bosses[id].I("polish"); s.polish = n; s.rings = n; s.bearings = n / 2; }
        static void Unfit(Save s) { if (s.Has("dev_kept")) { s.polish = s.flags["dev_polish"]; s.rings = s.flags["dev_rings"]; s.bearings = s.flags["dev_bearings"]; } }
    }
}
