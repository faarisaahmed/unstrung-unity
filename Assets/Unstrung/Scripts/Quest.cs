using System;
using System.Collections.Generic;

namespace Unstrung
{
    /// The main road, one stretch at a time: what Bead is after, where that is, and the tale so far.
    public class Aim { public string title, line, room, told; public Func<Save, bool> done; }
    public static class Quest
    {
        static readonly string[] Great = { "kilns", "mirror", "bellfry", "archive", "warrens", "frost" };
        static Aim A(string title, string line, string room, string told, Func<Save, bool> done) => new Aim { title = title, line = line, room = room, told = told, done = done };
        static Aim Boss(string title, string line, string room, string boss, string told) => A(title, line, room, told, s => s.Has("boss_" + boss));
        public static readonly List<Aim> Road = new List<Aim>
        {
            Boss("Follow the red thread", "Something further in has the end of your thread wound round its fist.", "fray_den", "gnarlknot", "Bead woke at the bottom of the world, with a broken thread and nobody to ask. The Tangled Warden had hold of the other end. Bead made it let go."),
            A("Go up, toward the lamps", "The pebble's trick will carry you over the gap above Pip's nook. Past the hall there is a town.", "town_square", "The great Shears came down behind Bead, snipping, and Bead ran. They left a needle behind. Everyone says scissors cut the Moon's strand.", s => s.seen.Contains("town_square")),
            Boss("Under the well", "Mother Bobbin heard something in the Mossbell Hollows that clings to whatever falls. Go down the well.", "hollows_boss", "mossmother", "Below the town well the Burrwarden had closed round the first warm thing that fell on it, and never opened. It had been keeping a seed."),
            Boss("The greenhouse that eats light", "With sap you can climb the west shaft of the Hollows. The Glasswing Gardens are beyond the bellgate.", "gardens_boss", "petalmaw", "In the Gardens the Petalmaw had swallowed the moonlight so that it would not fade. It faded anyway."),
            Boss("A candle for everyone", "Somebody is lighting candles in the Tallow Catacombs, below the Hollows.", "catacombs_boss", "wickwidow", "The Wickwidow lit a candle for every bead that fell. Nobody had told her that some of them were alive."),
            Boss("Speak softly", "East of the Hollows, over the root bridge, the Hushwood is listening.", "hushwood_boss", "sporecap", "The Sporecap Elder said a strange thing about the night the beads came down: that they did not fall like things dropped. They fell like things let go."),
            Boss("The machine with no thread", "The Pinworks still runs. Its Colossus was built to sew something very large back together.", "bastion_boss", "gearwright", "The Weaver built the Treadle Colossus to mend the strand, and gave it a needle, and could not bear to give it thread."),
            Boss("What the water swallowed", "Something in the Brine Cistern drank the sea to hide a light in it.", "cistern_boss", "gullet", "Gullet hid a light in the drowned dark, because it could hear the Moon calling and thought she was angry."),
            A("Six great lights", "Six Great Beads fell and became six keepers: in the Kilns, the Mirrored Deep, the Bellfry, the Archive, the Warrens and the Reliquary. Any order you like.", null, "The six Great Beads came home, one after another. Each keeper remembered the same quiet night a little differently, and none of them remembered scissors.", s => s.greatBeads >= 6),
            Boss("The one who made the strand", "All six lights lean the same way now: down, under the heart of the Hollows, to the Loom.", "loom_boss", "weaver", "At the Loom, Bead learned what everyone had been too kind to say. The strand was never cut. It had a clasp, the last and smallest bead, and the clasp let go."),
            A("Go up", "She is at the top of the Moon's Cradle. She has been calling you by name.", "cradle_boss", "Bead went up.", s => s.endings.Count > 0),
            A("Whatever you like", "The thread is yours now. Tie it to anything.", null, "", s => false),
        };
        public static int At(Save s) { int i = 0; for (int k = 0; k < Road.Count; k++) if (Road[k].done(s)) i = k + 1; return Math.Min(i, Road.Count - 1); }
        public static Aim Now(Save s) => Road[At(s)];
        static readonly Dictionary<string, string> Keep = new Dictionary<string, string> { ["kilns"] = "vitrius", ["mirror"] = "prismwarden", ["bellfry"] = "carillon", ["archive"] = "quill", ["warrens"] = "gnash", ["frost"] = "rimehorn" };
        /// The rooms to mark on the map: one, or whichever keepers are left.
        public static List<string> Rooms(Game g) { var n = Now(g.save); var l = new List<string>(); if (n.room != null) l.Add(n.room); else if (g.save.greatBeads < 6) foreach (var a in Great) if (!g.save.items.Has("greatBead_" + a)) { string r = RoomOf(g, Keep[a]); if (r != null) l.Add(r); } for (int i = 0; i < l.Count; i++) if (!g.HasRoom(l[i])) { string b = Road[At(g.save)].room; l[i] = b != null && b.EndsWith("_boss") ? RoomOf(g, null, b.Split('_')[0]) ?? l[i] : l[i]; } return l; }
        public static string RoomOf(Game g, string boss, string area = null) { foreach (var id in g.RoomIds) foreach (var m in g.Plan(id).markers) if ((m.kind == "boss" || m.kind == "gnarlknot") && (boss != null ? (m.kind == "boss" ? m.j.S("id") : "gnarlknot") == boss : id.StartsWith(area + "_"))) return id; return null; }
        public static IEnumerable<string> Told(Save s) { int n = At(s); for (int i = 0; i < n; i++) if (Road[i].told != "" && Road[i].done(s)) yield return Road[i].told; }
    }
}
